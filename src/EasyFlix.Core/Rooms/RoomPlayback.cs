using System.Collections.Concurrent;

namespace EasyFlix.Core.Rooms;

/// <summary>Something the person did in the player itself.</summary>
public enum RoomPlayerAct { Paused, Played, Jumping, Jumped, Stalled, Flows }

/// <summary>What a player must be able to do to stay in step.</summary>
public interface IRoomPlayer
{
    bool IsOpen { get; }
    /// <summary>The place in seconds, as exact as the player knows it. Null while there is none.</summary>
    Task<double?> PlaceAsync(CancellationToken cancellationToken);
    Task PauseAsync(bool pause, CancellationToken cancellationToken);
    /// <summary>Jumps exactly there and returns when the picture is there.</summary>
    Task JumpAsync(double place, CancellationToken cancellationToken);
    Task SpeedAsync(double speed, CancellationToken cancellationToken);
    /// <summary>Only what the person did. What EasyFlix told the player is not reported.</summary>
    event Action<RoomPlayerAct>? Acted;
}

/// <summary>Keeps one open player where the room is, and tells the room when the person pauses or jumps.</summary>
public sealed class RoomPlayback(RoomClient room, IRoomPlayer player)
{
    private const double Look = 250;
    private const double AskedFor = 2_000;
    // Less than one picture of a film, so nobody stays one picture behind.
    private const double SamePicture = 0.02;
    private const double StalledFor = 1_500;
    private const double DragAtMost = 5_000;
    private const int Looks = 3;

    private readonly ConcurrentQueue<RoomPlayerAct> _acts = new();
    private readonly SemaphoreSlim _wake = new(0);
    private readonly RoomSteering _steering = new();
    private readonly Queue<double> _drifts = new();
    private bool _paused = true;
    private bool _landing;
    private bool _toldStall;
    private double? _stalledSince;
    private double _handsOffUntil;
    private double _speed = 1;
    private long _seq = -1;
    private int _placed;
    private (long Seq, double Until)? _asked;
    private volatile bool _refused;

    /// <summary>How far this player is from the room in seconds, for the information in the player. Null when unknown.</summary>
    public double? Drift { get; private set; }

    /// <summary>The person pressed something only the host may do.</summary>
    public event Action? NotAllowed;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        player.Acted += OnActed;
        room.Changed += OnNews;
        try
        {
            while (player.IsOpen && room.State != RoomLineState.Over)
            {
                var wait = await StepAsync(cancellationToken);
                await _wake.WaitAsync(TimeSpan.FromMilliseconds(Math.Clamp(wait, 1, 1_000)), cancellationToken);
            }
        }
        finally
        {
            player.Acted -= OnActed;
            room.Changed -= OnNews;
        }
    }

    private void OnActed(RoomPlayerAct act)
    {
        _acts.Enqueue(act);
        _wake.Release();
    }

    private void OnNews(RoomNews news)
    {
        if (news.Kind == "no") _refused = true;
        if (news.Kind is "anchor" or "welcome" or "film" or "no") _wake.Release();
    }

    /// <returns>How many milliseconds until the next look.</returns>
    private async Task<double> StepAsync(CancellationToken cancellationToken)
    {
        if (room.View is not { } view || !room.Clock.Ready) return 50;
        while (_acts.TryDequeue(out var act)) await ListenAsync(act, view, cancellationToken);
        await TellStallAsync();
        // While the person looks for a place, pulling them back would be a fight.
        if (RoomClient.Now < _handsOffUntil) return 20;

        var anchor = view.Anchor;
        if (_refused) (_refused, _asked) = (false, null);
        if (_asked is { } asked)
        {
            // The person already sees what they did. The room is about to agree, so nothing is undone meanwhile.
            if (anchor.Seq <= asked.Seq && RoomClient.Now < asked.Until) return 20;
            _asked = null;
        }
        if (anchor.Seq != _seq) (_seq, _placed) = (anchor.Seq, 0);

        var early = anchor.At - room.Clock.RoomTime(RoomClient.Now);
        if (!anchor.Playing || early > 0)
        {
            await HoldAsync(anchor.Place, cancellationToken);
            return anchor.Playing ? Math.Min(Look, Math.Max(1, anchor.At - room.Clock.RoomTime(RoomClient.Now))) : Look;
        }

        if (_paused)
        {
            _paused = false;
            await player.PauseAsync(false, cancellationToken);
            Forget();
        }
        if (_stalledSince is not null || await LookAsync(anchor, view.Film?.Length, cancellationToken) is not { } drift) return Look;

        if (_landing)
        {
            _landing = false;
            _steering.Landed(drift);
        }
        _drifts.Enqueue(drift);
        if (_drifts.Count > Looks) _drifts.Dequeue();
        // A player only knows its place to the nearest picture, so the middle of three looks counts.
        if (_drifts.Count < Looks && Math.Abs(drift) < 1) return Look / 2;
        Drift = _drifts.Order().ElementAt(_drifts.Count / 2);

        var step = _steering.Decide(Drift.Value, _speed, RoomClient.Now);
        if (step.Kind == RoomStepKind.Jump)
        {
            await SpeedAsync(1, cancellationToken);
            var place = anchor.PlaceAt(room.Clock.RoomTime(RoomClient.Now), view.Film?.Length) + _steering.JumpLead;
            await player.JumpAsync(place, cancellationToken);
            _landing = true;
            Forget();
            return 1;
        }
        if (step.Kind == RoomStepKind.Speed) await SpeedAsync(step.Speed, cancellationToken);
        return Look;
    }

    private async Task ListenAsync(RoomPlayerAct act, RoomView view, CancellationToken cancellationToken)
    {
        switch (act)
        {
            case RoomPlayerAct.Stalled:
                _stalledSince ??= RoomClient.Now;
                return;
            case RoomPlayerAct.Flows:
                _stalledSince = null;
                Forget();
                return;
            case RoomPlayerAct.Jumping:
                _handsOffUntil = RoomClient.Now + DragAtMost;
                return;
            case RoomPlayerAct.Jumped:
                _handsOffUntil = 0;
                break;
            case RoomPlayerAct.Paused:
                _paused = true;
                break;
            case RoomPlayerAct.Played:
                _paused = false;
                break;
        }
        if (view.Me is not { Control: true })
        {
            // The next step puts the player back where the others are.
            Forget();
            _placed = 0;
            NotAllowed?.Invoke();
            return;
        }
        if (await player.PlaceAsync(cancellationToken) is not { } place) return;
        _asked = (view.Anchor.Seq, RoomClient.Now + AskedFor);
        Forget();
        await (act switch
        {
            RoomPlayerAct.Paused => room.PauseAsync(place),
            RoomPlayerAct.Played => room.PlayAsync(place),
            _ => room.JumpAsync(place)
        });
    }

    private async Task TellStallAsync()
    {
        var stalled = _stalledSince is { } since && RoomClient.Now - since > StalledFor;
        if (stalled == _toldStall) return;
        _toldStall = stalled;
        await room.StalledAsync(stalled);
    }

    // Paused at the same picture as everyone else.
    private async Task HoldAsync(double place, CancellationToken cancellationToken)
    {
        if (!_paused)
        {
            _paused = true;
            await player.PauseAsync(true, cancellationToken);
        }
        await SpeedAsync(1, cancellationToken);
        Forget();
        Drift = await player.PlaceAsync(cancellationToken) - place;
        // Two tries are enough: another cut of the film, or the very end of one, may not have exactly this picture.
        if (Drift is { } off && Math.Abs(off) > SamePicture && _placed++ < 2) await player.JumpAsync(place, cancellationToken);
    }

    private async Task<double?> LookAsync(RoomAnchor anchor, double? length, CancellationToken cancellationToken)
    {
        var before = RoomClient.Now;
        var place = await player.PlaceAsync(cancellationToken);
        var middle = (before + RoomClient.Now) / 2;
        return place - anchor.PlaceAt(room.Clock.RoomTime(middle), length);
    }

    private async Task SpeedAsync(double speed, CancellationToken cancellationToken)
    {
        if (_speed == speed) return;
        _speed = speed;
        await player.SpeedAsync(speed, cancellationToken);
    }

    private void Forget() => _drifts.Clear();
}
