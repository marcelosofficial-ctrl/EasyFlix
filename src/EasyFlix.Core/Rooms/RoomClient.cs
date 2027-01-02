using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;

namespace EasyFlix.Core.Rooms;

public enum RoomLineState { Joining, Here, ComingBack, Over }

/// <summary>The line to one room. Joins, keeps the clock right, and comes back by itself when the internet drops.</summary>
public sealed class RoomClient : IAsyncDisposable
{
    private const int Version = 1;
    private const int LongestLetter = 64 * 1024;
    private const int TimesAtJoin = 8;
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan AnswerWithin = TimeSpan.FromSeconds(10);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Uri _service;
    private readonly CancellationTokenSource _stop = new();
    private readonly SemaphoreSlim _sending = new(1, 1);
    private RoomPass _pass;
    private (string Name, string Picture) _me;
    private ClientWebSocket? _socket;
    private Task? _running;

    public RoomClient(Uri service, RoomPass pass, string name, string picture)
    {
        _service = service;
        _pass = pass;
        _me = (name, picture);
    }

    /// <summary>A clock that only goes forward, in milliseconds. The time of day of a PC can be wrong or jump.</summary>
    public static double Now => Stopwatch.GetTimestamp() * 1000d / Stopwatch.Frequency;

    public RoomView? View { get; private set; }
    public RoomClock Clock { get; private set; } = new();
    public RoomLineState State { get; private set; } = RoomLineState.Joining;

    /// <summary>Why it is over, as a sentence to show. Null while it is not.</summary>
    public string? Ending { get; private set; }

    /// <summary>The link to share, as long as this PC knows the key.</summary>
    public string? Link => _pass.Key is { } key ? RoomLink.Write(_service, _pass.Room, key) : null;

    /// <summary>Something changed. Comes on a background thread.</summary>
    public event Action<RoomNews>? Changed;

    public static async Task<RoomPass> OpenAsync(HttpClient http, Uri service, CancellationToken cancellationToken = default)
    {
        using var answer = await http.PostAsJsonAsync(new Uri(service, "/api/rooms"), new { v = Version }, cancellationToken);
        if ((int)answer.StatusCode == 429) throw new InvalidOperationException("Too many movie nights were opened today. Try again later.");
        if (!answer.IsSuccessStatusCode) throw new InvalidOperationException("The movie night service is not answering. Try again in a minute.");
        var opened = await answer.Content.ReadFromJsonAsync<RoomPass>(Json, cancellationToken);
        return opened is { Room.Length: > 0, Key.Length: > 0, Host.Length: > 0 } ? opened : throw new InvalidOperationException("The movie night service gave an answer EasyFlix does not understand.");
    }

    public void Start() => _running ??= Task.Run(() => RunAsync(_stop.Token));

    public Task PlayAsync(double place) => SendAsync(new { t = "play", place });
    public Task PauseAsync(double place) => SendAsync(new { t = "pause", place });
    public Task JumpAsync(double place) => SendAsync(new { t = "jump", place });
    public Task StalledAsync(bool on) => SendAsync(new { t = "stalled", on });
    public Task ShowAsync(RoomFilm film) => SendAsync(new { t = "film", film });
    public Task AnnounceNextAsync(RoomFilm film) => SendAsync(new { t = "next", film });
    public Task StayAsync() => SendAsync(new { t = "stay" });
    public Task LetEveryoneAsync(bool on) => SendAsync(new { t = "everyone", on });
    public Task LetAsync(string person, bool on) => SendAsync(new { t = "right", person, on });
    public Task AskAsync() => SendAsync(new { t = "ask" });
    public Task RemoveAsync(string person) => SendAsync(new { t = "remove", person });
    public Task LockAsync(bool on) => SendAsync(new { t = "lock", on });
    public Task EndAsync() => SendAsync(new { t = "end" });

    public Task RenameAsync(string name, string picture)
    {
        _me = (name, picture);
        return SendAsync(new { t = "profile", name, picture });
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var lostAt = Now;
        var tries = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            var wasHere = false;
            try
            {
                using var socket = new ClientWebSocket();
                _socket = socket;
                socket.Options.CollectHttpResponseDetails = true;
                wasHere = await VisitAsync(socket, cancellationToken);
                if (Meaning(socket.CloseStatusDescription) is { } why)
                {
                    Finish(why);
                    return;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }
            catch (WebSocketException) when (_socket?.HttpStatusCode == HttpStatusCode.NotFound)
            {
                Finish(Meaning("link")!);
                return;
            }
            catch (Exception ex) when (ex is WebSocketException or HttpRequestException or IOException or OperationCanceledException or InvalidOperationException) { wasHere = State == RoomLineState.Here; }

            if (wasHere) (lostAt, tries) = (Now, 0);
            if (Now - lostAt > GiveUpAfter.TotalMilliseconds)
            {
                Finish("The connection to the movie night was lost.");
                return;
            }
            Become(View is null ? RoomLineState.Joining : RoomLineState.ComingBack);
            var pause = Math.Min(15, Math.Pow(2, tries++)) * (0.75 + Random.Shared.NextDouble() / 2);
            try { await Task.Delay(TimeSpan.FromSeconds(pause), cancellationToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task<bool> VisitAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        using var visit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var address = new UriBuilder(new Uri(_service, $"/api/rooms/{_pass.Room}/socket")) { Scheme = _service.Scheme == Uri.UriSchemeHttps ? "wss" : "ws" }.Uri;
        using (var hurry = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            hurry.CancelAfter(AnswerWithin);
            await socket.ConnectAsync(address, hurry.Token);
        }
        Clock = new();
        await SendAsync(new { t = "hello", v = Version, key = _pass.Key, host = _pass.Host, session = _pass.Session, name = _me.Name, picture = _me.Picture });

        Task? timing = null;
        try
        {
            while (await ReadAsync(socket, cancellationToken) is { } text)
            {
                var got = Now;
                using var letter = Parse(text);
                if (letter?.RootElement is not { ValueKind: JsonValueKind.Object } root) continue;
                if (root.TryGetProperty("t", out var kind) && kind.ValueKind == JsonValueKind.String && kind.ValueEquals("time"))
                {
                    if (Milliseconds(root, "sent") is { } sent && Milliseconds(root, "got") is { } arrived && Milliseconds(root, "back") is { } back) Clock.Add(sent, arrived, back, got);
                    continue;
                }
                if (RoomLetters.Apply(View, root) is not { } applied) continue;

                View = applied.View;
                if (applied.News.Kind == "welcome")
                {
                    if (root.TryGetProperty("session", out var session)) _pass = _pass with { Session = session.GetString() };
                    timing ??= KeepTimeAsync(visit.Token);
                    Become(RoomLineState.Here);
                }
                if (applied.News is { Kind: "link", Key: { Length: 22 } key }) _pass = _pass with { Key = key };
                Changed?.Invoke(applied.News);
            }
        }
        finally
        {
            await visit.CancelAsync();
            if (timing is not null) await timing.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
        return timing is not null;
    }

    // Eight times at the start, then once a minute, for everyone at the same moment, so the room can sleep in between.
    private async Task KeepTimeAsync(CancellationToken cancellationToken)
    {
        try
        {
            for (var i = 0; i < TimesAtJoin; i++)
            {
                await SendAsync(new { t = "time", sent = Now });
                await Task.Delay(120, cancellationToken);
            }
            while (true)
            {
                var wait = 60_000 - Clock.RoomTime(Now) % 60_000;
                await Task.Delay(TimeSpan.FromMilliseconds(Math.Max(1_000, wait)), cancellationToken);
                await SendAsync(new { t = "time", sent = Now });
            }
        }
        catch (OperationCanceledException) { }
    }

    // A letter that can't be sent is lost on purpose: after coming back, the room tells where everything is.
    private async Task SendAsync<T>(T letter)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(letter, Json);
        await _sending.WaitAsync();
        try
        {
            if (_socket is { State: WebSocketState.Open } socket) await socket.SendAsync(bytes, WebSocketMessageType.Text, true, _stop.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { }
        finally { _sending.Release(); }
    }

    private static async Task<string?> ReadAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        using var letter = new MemoryStream();
        while (true)
        {
            var part = await socket.ReceiveAsync(buffer, cancellationToken);
            if (part.MessageType == WebSocketMessageType.Close) return null;
            letter.Write(buffer, 0, part.Count);
            if (letter.Length > LongestLetter) throw new IOException("Too long.");
            if (part.EndOfMessage) return System.Text.Encoding.UTF8.GetString(letter.GetBuffer(), 0, (int)letter.Length);
        }
    }

    private static JsonDocument? Parse(string text)
    {
        try { return JsonDocument.Parse(text); }
        catch (JsonException) { return null; }
    }

    private static double? Milliseconds(JsonElement from, string name)
        => from.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    // Words that mean it is over. Everything else is a broken connection, and EasyFlix tries again.
    private static string? Meaning(string? why) => why switch
    {
        "link" => "This link no longer works. Ask for a new one.",
        "ended" => "This movie night is over.",
        "full" => "This movie night is full. Ten people fit in.",
        "locked" => "The host is not letting anyone else in right now.",
        "removed" => "The host removed you from this movie night.",
        "elsewhere" => "You joined this movie night from another window.",
        "version" => "This movie night needs a newer EasyFlix.",
        _ => null
    };

    private void Finish(string ending)
    {
        Ending = ending;
        Become(RoomLineState.Over);
    }

    private void Become(RoomLineState state)
    {
        if (State == state) return;
        State = state;
        Changed?.Invoke(new("line"));
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            // A proper goodbye, so the others see at once that this person left.
            if (_socket is { State: WebSocketState.Open } socket)
            {
                using var hurry = new CancellationTokenSource(1_000);
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, hurry.Token);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { }
        await _stop.CancelAsync();
        if (_running is not null) await _running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }
}
