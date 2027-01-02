using System.Diagnostics;
using System.Globalization;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using EasyFlix.Core.Rooms;
using Xunit.Abstractions;

namespace EasyFlix.Core.Tests;

/// <summary>Skipped, and said so, on a PC without Node. The room is JavaScript, and these tests run the real one.</summary>
public sealed class NodeFactAttribute : FactAttribute
{
    public NodeFactAttribute()
    {
        if (!(Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator).Any(folder => folder.Length > 0 && File.Exists(Path.Combine(folder.Trim('"'), "node.exe"))))
            Skip = "Node is not installed.";
    }
}

/// <summary>
/// Both ends together: real EasyFlix clients, the real code of the room on this PC, and a stand-in for mpv on a real pipe.
/// The stand-ins run a little too fast or too slow, need time to jump, and know their place only to the nearest picture.
/// </summary>
public abstract class RoomTogether
{
    // At 24 pictures a second, with a little room for rounding.
    protected const double OnePicture = 0.043;
    protected static readonly RoomFilm Film = new("movie:1", "Night Ferry", 2026, null, null, null, 5400);

    protected static async Task StayInStepAsync(ITestOutputHelper output, int delay, int uneven)
    {
        await using var night = await Night.OpenAsync(delay, uneven);
        var mika = await night.EnterAsync("Mika", rate: 1.003, host: true);
        await mika.Room.ShowAsync(Film);
        var kai = await night.EnterAsync("Kai", rate: 0.997);
        var rin = await night.EnterAsync("Rin", rate: 1.0);
        Player[] all = [mika, kai, rin];

        mika.Mpv.PressPause(false);
        await UntilAsync(() => all.All(one => !one.Mpv.Paused), 3_000, "everyone plays");
        await Task.Delay(4_000);
        var apart = new List<double>();
        for (var i = 0; i < 40; i++)
        {
            apart.Add(Spread(all));
            await Task.Delay(50);
        }
        var typical = apart.Order().ElementAt(apart.Count / 2);
        output.WriteLine($"apart while playing: typical {typical * 1000:0} ms, worst {apart.Max() * 1000:0} ms");
        Assert.InRange(typical, 0, 0.1);

        // One of them pauses. Their own picture must not move, and the others stop at the same place.
        var clock = Stopwatch.StartNew();
        mika.Mpv.PressPause(true);
        var place = mika.Mpv.Place;
        await UntilAsync(() => all.All(one => one.Mpv.Paused), 3_000, "everyone is paused");
        output.WriteLine($"pause reached everyone after {clock.ElapsedMilliseconds} ms");
        Assert.InRange(clock.ElapsedMilliseconds, 0, 300 + delay + uneven);
        await UntilAsync(() => Spread(all) < OnePicture, 3_000, "all at the same picture");
        Assert.Equal(place, mika.Mpv.Place, 1);
        for (var again = 0; again < 3; again++)
        {
            mika.Mpv.PressPause(false);
            await UntilAsync(() => all.All(one => !one.Mpv.Paused), 3_000, "everyone plays again");
            await Task.Delay(300);
            mika.Mpv.PressPause(true);
            await UntilAsync(() => all.All(one => one.Mpv.Paused) && Spread(all) < OnePicture, 3_000, "all at the same picture again");
        }

        // And a jump, with one of the players on its way for longer than the others.
        rin.Mpv.JumpTakes = 700;
        mika.Mpv.PressJump(1800);
        await UntilAsync(() => all.All(one => Math.Abs(one.Mpv.Place - 1800) < 0.06), 4_000, "everyone jumped");
        mika.Mpv.PressPause(false);
        await UntilAsync(() => all.All(one => !one.Mpv.Paused) && Spread(all) < 0.1, 6_000, "in step again");
    }

    protected static double Spread(IReadOnlyCollection<Player> players)
    {
        var places = players.Select(player => player.Mpv.Place).ToArray();
        return places.Max() - places.Min();
    }

    protected static async Task UntilAsync(Func<bool> done, int within, string what)
    {
        var clock = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(clock.ElapsedMilliseconds < within, $"Not within {within} ms: {what}.");
            await Task.Delay(5);
        }
    }

    protected sealed record Player(RoomClient Room, FakeMpv Mpv, RoomPlayback Playback);

    /// <summary>One movie night: the room in Node, and everyone in it.</summary>
    protected sealed class Night : IAsyncDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly List<(Player Player, MpvRoomPlayer Steered, Task Running)> _all = [];
        private Process _node = null!;
        private RoomPass _pass = null!;
        public Uri Service { get; private set; } = null!;

        public static async Task<Night> OpenAsync(int delay = 5, int uneven = 5)
        {
            var folder = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(folder, "room", "local.mjs"))) folder = Path.GetDirectoryName(folder) ?? throw new FileNotFoundException("room/local.mjs");
            var night = new Night
            {
                _node = Process.Start(new ProcessStartInfo("node", [Path.Combine(folder, "room", "local.mjs"), "0", $"{delay}", $"{uneven}"]) { RedirectStandardOutput = true, RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true })!
            };
            night.Service = new(await night._node.StandardOutput.ReadLineAsync() ?? throw new IOException("The room did not start."));
            using var http = new HttpClient();
            night._pass = await RoomClient.OpenAsync(http, night.Service);
            return night;
        }

        public async Task<Player> EnterAsync(string name, double rate = 1, bool host = false)
        {
            var room = new RoomClient(Service, host ? _pass : _pass with { Host = null }, name, "otter");
            var mpv = new FakeMpv(rate);
            var steered = await MpvRoomPlayer.ConnectAsync(mpv.PipeName);
            var playback = new RoomPlayback(room, steered);
            room.Start();
            var player = new Player(room, mpv, playback);
            _all.Add((player, steered, Task.Run(() => playback.RunAsync(_stop.Token))));
            await UntilAsync(() => room.State == RoomLineState.Here && room.Clock.Ready, 5_000, name + " is in");
            return player;
        }

        // What a broken connection looks like: the socket dies without a goodbye.
        public Task CutAsync(RoomClient room)
        {
            var socket = typeof(RoomClient).GetField("_socket", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(room);
            ((System.Net.WebSockets.ClientWebSocket)socket!).Abort();
            return Task.CompletedTask;
        }

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            foreach (var (player, steered, running) in _all)
            {
                await running.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                await player.Room.DisposeAsync();
                await steered.DisposeAsync();
                await player.Mpv.DisposeAsync();
            }
            _node.StandardInput.Close();
            await _node.WaitForExitAsync(new CancellationTokenSource(3_000).Token);
            _node.Dispose();
        }
    }

    /// <summary>Speaks the part of mpv's pipe language that EasyFlix uses, and plays nothing.</summary>
    protected sealed class FakeMpv : IAsyncDisposable
    {
        private const double Picture = 1 / 23.976;
        private readonly NamedPipeServerStream _pipe;
        private readonly SemaphoreSlim _writing = new(1, 1);
        private readonly Task _serving;
        private readonly object _gate = new();
        private readonly double _rate;
        private StreamWriter? _writer;
        private double _from;
        private double _since = RoomClient.Now;
        private double _speed = 1;
        private bool _paused = true;

        public FakeMpv(double rate)
        {
            _rate = rate;
            _pipe = new(PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            _serving = Task.Run(ServeAsync);
        }

        public string PipeName { get; } = "easyflix-test-" + Guid.NewGuid().ToString("N");
        public int JumpTakes { get; set; } = 120;
        public bool LandsEarlyOnce { get; set; }
        public bool Paused { get { lock (_gate) return _paused; } }
        public double Place { get { lock (_gate) return _from + (_paused ? 0 : (RoomClient.Now - _since) / 1000 * _speed * _rate); } }

        public void PressPause(bool pause)
        {
            Set(() => _paused = pause);
            _ = TellAsync(new { @event = "property-change", id = 1, name = "pause", data = pause });
        }

        public void Stall(bool on) => _ = TellAsync(new { @event = "property-change", id = 2, name = "paused-for-cache", data = on });

        public void PressJump(double place) => _ = JumpAsync(place);

        private void Set(Action change)
        {
            lock (_gate)
            {
                (_from, _since) = (Place, RoomClient.Now);
                change();
            }
        }

        private async Task JumpAsync(double place)
        {
            await TellAsync(new { @event = "seek" });
            await Task.Delay(JumpTakes);
            Set(() => _from = LandsEarlyOnce ? place - Picture : place);
            LandsEarlyOnce = false;
            await TellAsync(new { @event = "playback-restart" });
        }

        private async Task ServeAsync()
        {
            try
            {
                await _pipe.WaitForConnectionAsync();
                using var reader = new StreamReader(_pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
                _writer = new(_pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
                while (await reader.ReadLineAsync() is { } line)
                {
                    using var document = JsonDocument.Parse(line);
                    var command = document.RootElement.GetProperty("command");
                    var id = document.RootElement.GetProperty("request_id").GetInt32();
                    object? data = null;
                    switch (command[0].GetString())
                    {
                        case "get_property":
                            data = Math.Floor(Place / Picture) * Picture;
                            break;
                        case "seek":
                            _ = JumpAsync(command[1].GetDouble());
                            break;
                        case "observe_property":
                            await TellAsync(new { @event = "property-change", id = command[1].GetInt32(), name = command[2].GetString(), data = command[2].GetString() == "pause" && Paused });
                            break;
                        case "set_property" when command[1].GetString() == "pause":
                            PressPause(command[2].GetBoolean());
                            break;
                        case "set_property" when command[1].GetString() == "speed":
                            var speed = command[2].GetDouble();
                            Set(() => _speed = speed);
                            break;
                    }
                    await TellAsync(new { data, request_id = id, error = "success" });
                }
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException) { }
        }

        private async Task TellAsync<T>(T letter)
        {
            if (_writer is null) return;
            await _writing.WaitAsync();
            try { await _writer.WriteLineAsync(JsonSerializer.Serialize(letter)); }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException) { }
            finally { _writing.Release(); }
        }

        public async ValueTask DisposeAsync()
        {
            await _pipe.DisposeAsync();
            await _serving;
        }
    }
}

// Each class runs next to the others, so waiting for real time does not add up.
public sealed class RoomTogetherGoodLineTests(ITestOutputHelper output) : RoomTogether
{
    [NodeFact]
    public Task InStep_OnAGoodConnection() => StayInStepAsync(output, delay: 5, uneven: 5);
}

public sealed class RoomTogetherUnevenLineTests(ITestOutputHelper output) : RoomTogether
{
    [NodeFact]
    public Task InStep_OnASlowAndUnevenConnection() => StayInStepAsync(output, delay: 20, uneven: 60);
}

public sealed class RoomTogetherTests : RoomTogether
{
    [NodeFact]
    public async Task WithoutTheRight_TheFilmGoesOnWhereTheOthersAre()
    {
        await using var night = await Night.OpenAsync();
        var mika = await night.EnterAsync("Mika", host: true);
        await mika.Room.ShowAsync(Film);
        var kai = await night.EnterAsync("Kai");
        var refused = 0;
        kai.Playback.NotAllowed += () => refused++;
        mika.Mpv.PressPause(false);
        await UntilAsync(() => !kai.Mpv.Paused, 3_000, "playing");
        await Task.Delay(1_000);

        kai.Mpv.PressPause(true);
        await UntilAsync(() => refused == 1 && !kai.Mpv.Paused, 2_000, "plays again");
        kai.Mpv.PressJump(3000);
        await UntilAsync(() => refused == 2 && Spread([mika, kai]) < 0.1, 6_000, "back in step");
        Assert.False(mika.Mpv.Paused);
        Assert.InRange(mika.Mpv.Place, 0, 60);
    }

    [NodeFact]
    public async Task SomeoneWhoJoinsLate_StartsWhereTheOthersAre()
    {
        await using var night = await Night.OpenAsync();
        var mika = await night.EnterAsync("Mika", host: true);
        await mika.Room.ShowAsync(Film);
        await mika.Room.JumpAsync(2400);
        await mika.Room.PlayAsync(2400);
        await UntilAsync(() => mika.Mpv is { Paused: false, Place: > 2400 }, 4_000, "the host plays");
        var kai = await night.EnterAsync("Kai");
        await UntilAsync(() => !kai.Mpv.Paused && Spread([mika, kai]) < 0.1, 6_000, "in step");
    }

    [NodeFact]
    public async Task AfterABreak_TheSamePersonComesBackByItself()
    {
        await using var night = await Night.OpenAsync();
        var mika = await night.EnterAsync("Mika", host: true);
        var kai = await night.EnterAsync("Kai");
        var me = kai.Room.View!.You;
        await night.CutAsync(kai.Room);
        await UntilAsync(() => kai.Room.State != RoomLineState.Here, 3_000, "the line is down");
        await UntilAsync(() => kai.Room.State == RoomLineState.Here && mika.Room.View!.People is [_, { Here: true }], 6_000, "back again");
        Assert.Equal(me, kai.Room.View!.You);
    }

    [NodeFact]
    public async Task AMadeUpLink_IsOverAtOnce()
    {
        await using var night = await Night.OpenAsync();
        await using var room = new RoomClient(night.Service, new(new string('a', 64), new string('b', 22)), "Kai", "otter");
        room.Start();
        await UntilAsync(() => room.State == RoomLineState.Over, 3_000, "over");
        Assert.Equal("This link no longer works. Ask for a new one.", room.Ending);
    }

    [NodeFact]
    public async Task APlayerThatLandsOnePictureEarly_IsPutRight()
    {
        await using var night = await Night.OpenAsync();
        var mika = await night.EnterAsync("Mika", host: true);
        await mika.Room.ShowAsync(Film);
        var kai = await night.EnterAsync("Kai");
        kai.Mpv.LandsEarlyOnce = true;
        // The start of picture 14,400, where landing early is less than 0.05 seconds off.
        await mika.Room.JumpAsync(600.6016);
        await UntilAsync(() => !kai.Mpv.LandsEarlyOnce && mika.Mpv.Place > 600 && Spread([mika, kai]) < 0.01, 3_000, "the same picture");
    }

    [NodeFact]
    public async Task AFilmThatStalls_StopsEveryoneUntilItFlows()
    {
        await using var night = await Night.OpenAsync();
        var mika = await night.EnterAsync("Mika", host: true);
        await mika.Room.ShowAsync(Film);
        var kai = await night.EnterAsync("Kai");
        mika.Mpv.PressPause(false);
        await UntilAsync(() => !kai.Mpv.Paused && !mika.Mpv.Paused, 3_000, "playing");
        kai.Mpv.Stall(true);
        await UntilAsync(() => mika.Mpv.Paused && mika.Room.View!.People[1].Waiting, 3_000, "the others wait");
        kai.Mpv.Stall(false);
        await UntilAsync(() => !mika.Mpv.Paused && !kai.Mpv.Paused && Spread([mika, kai]) < 0.1, 4_000, "it goes on");
    }

    [NodeFact]
    public async Task Removed_IsOverWithASentence_AndTheHostGetsANewLink()
    {
        await using var night = await Night.OpenAsync();
        var mika = await night.EnterAsync("Mika", host: true);
        var kai = await night.EnterAsync("Kai");
        var old = mika.Room.Link;
        await mika.Room.RemoveAsync(kai.Room.View!.You);
        await UntilAsync(() => kai.Room.State == RoomLineState.Over && mika.Room.Link != old, 3_000, "removed");
        Assert.Equal("The host removed you from this movie night.", kai.Room.Ending);
        await using var again = new RoomClient(night.Service, RoomLink.Read(night.Service, old)!, "Kai", "otter");
        again.Start();
        await UntilAsync(() => again.State == RoomLineState.Over, 3_000, "the old link is dead");
        Assert.Equal("This link no longer works. Ask for a new one.", again.Ending);
    }
}
