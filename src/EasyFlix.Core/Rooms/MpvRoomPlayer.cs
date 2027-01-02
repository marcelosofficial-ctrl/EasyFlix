using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace EasyFlix.Core.Rooms;

/// <summary>An mpv that is already open, steered over its own pipe next to the one that saves the place.</summary>
public sealed class MpvRoomPlayer : IRoomPlayer, IAsyncDisposable
{
    private static readonly TimeSpan AnswerWithin = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan JumpWithin = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan DragEnds = TimeSpan.FromMilliseconds(200);

    private readonly NamedPipeClientStream _pipe;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _writing = new(1, 1);
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> _waiting = new();
    private readonly Task _listening;
    private volatile TaskCompletionSource? _jump;
    private volatile bool _open = true;
    private bool? _pause;
    private bool? _stalls;
    private bool _personJumps;
    private int _jumps;
    private int _last;

    private MpvRoomPlayer(NamedPipeClientStream pipe)
    {
        _pipe = pipe;
        _reader = new(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
        _writer = new(pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
        _listening = Task.Run(ListenAsync);
    }

    public bool IsOpen => _open;
    public event Action<RoomPlayerAct>? Acted;

    public static async Task<MpvRoomPlayer> ConnectAsync(string pipeName, CancellationToken cancellationToken = default)
    {
        var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        try { await pipe.ConnectAsync(5_000, cancellationToken); }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
        var player = new MpvRoomPlayer(pipe);
        await player.AskAsync(cancellationToken, "observe_property", 1, "pause");
        await player.AskAsync(cancellationToken, "observe_property", 2, "paused-for-cache");
        return player;
    }

    public async Task<double?> PlaceAsync(CancellationToken cancellationToken)
        => await AskAsync(cancellationToken, "get_property", "time-pos/full") is { ValueKind: JsonValueKind.Number } place ? place.GetDouble() : null;

    public async Task PauseAsync(bool pause, CancellationToken cancellationToken)
    {
        _pause = pause;
        await AskAsync(cancellationToken, "set_property", "pause", pause);
    }

    public async Task SpeedAsync(double speed, CancellationToken cancellationToken) => await AskAsync(cancellationToken, "set_property", "speed", speed);

    public async Task JumpAsync(double place, CancellationToken cancellationToken)
    {
        var there = _jump = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await AskAsync(cancellationToken, "seek", Math.Max(0, place), "absolute+exact");
            await there.Task.WaitAsync(JumpWithin, cancellationToken);
        }
        catch (TimeoutException) { }
        finally { _jump = null; }
    }

    /// <returns>The answer, or null when mpv refused, is gone or is too slow.</returns>
    private async Task<JsonElement?> AskAsync(CancellationToken cancellationToken, params object[] command)
    {
        if (!_open) return null;
        var id = Interlocked.Increment(ref _last);
        var answer = _waiting[id] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await _writing.WaitAsync(cancellationToken);
            try { await _writer.WriteLineAsync(JsonSerializer.Serialize(new { command, request_id = id }).AsMemory(), cancellationToken); }
            finally { _writing.Release(); }
            var root = await answer.Task.WaitAsync(AnswerWithin, cancellationToken);
            return root.TryGetProperty("error", out var error) && error.ValueEquals("success") && root.TryGetProperty("data", out var data) ? data : null;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or ObjectDisposedException) { return null; }
        finally { _waiting.TryRemove(id, out _); }
    }

    private async Task ListenAsync()
    {
        try
        {
            while (await _reader.ReadLineAsync() is { } line)
            {
                using var document = JsonDocument.Parse(line);
                var root = document.RootElement;
                if (root.TryGetProperty("event", out var kind)) OnEvent(kind.GetString(), root);
                else if (root.TryGetProperty("request_id", out var id) && id.TryGetInt32(out var number) && _waiting.TryGetValue(number, out var waiting)) waiting.TrySetResult(root.Clone());
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or ObjectDisposedException or InvalidOperationException) { }
        finally
        {
            _open = false;
            _jump?.TrySetResult();
            foreach (var waiting in _waiting.Values) waiting.TrySetException(new IOException("mpv closed."));
        }
    }

    private void OnEvent(string? kind, JsonElement root)
    {
        switch (kind)
        {
            case "seek":
                if (_jump is not null) break;
                _personJumps = true;
                Acted?.Invoke(RoomPlayerAct.Jumping);
                break;
            case "playback-restart":
                _jump?.TrySetResult();
                if (_personJumps) _ = SayJumpedAsync(Interlocked.Increment(ref _jumps));
                _personJumps = false;
                break;
            case "property-change" when root.TryGetProperty("data", out var data) && data.ValueKind is JsonValueKind.True or JsonValueKind.False:
                var on = data.ValueKind == JsonValueKind.True;
                if (root.GetProperty("name").ValueEquals("pause")) Changes(ref _pause, on, RoomPlayerAct.Paused, RoomPlayerAct.Played);
                else Changes(ref _stalls, on, RoomPlayerAct.Stalled, RoomPlayerAct.Flows);
                break;
        }
    }

    // The first report only says how it is, and a change EasyFlix asked for is no news.
    private void Changes(ref bool? known, bool now, RoomPlayerAct on, RoomPlayerAct off)
    {
        var before = known;
        known = now;
        if (before is not null && before != now) Acted?.Invoke(now ? on : off);
    }

    // Dragging the bar jumps many times a second. Only the last one counts.
    private async Task SayJumpedAsync(int jump)
    {
        await Task.Delay(DragEnds);
        if (jump == Volatile.Read(ref _jumps)) Acted?.Invoke(RoomPlayerAct.Jumped);
    }

    public async ValueTask DisposeAsync()
    {
        _open = false;
        await _pipe.DisposeAsync();
        await _listening;
    }
}
