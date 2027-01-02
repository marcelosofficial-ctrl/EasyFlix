namespace EasyFlix.Core.Rooms;

/// <summary>Where the film is in a room: this place at this room time, in milliseconds.</summary>
public sealed record RoomAnchor(bool Playing, double Place, double At, long Seq)
{
    public double PlaceAt(double roomTime, double? length = null)
    {
        var place = Place + (Playing ? Math.Max(0, roomTime - At) / 1000 : 0);
        return length is > 0 ? Math.Min(place, length.Value) : place;
    }
}

/// <summary>
/// How far the clock of the room is ahead of this PC. Takes the fastest of the last eight answers:
/// the shorter the way, the less it can be lopsided. Fed with a steady clock, so a wrong time of day does not matter.
/// </summary>
public sealed class RoomClock
{
    private const int Kept = 8;
    private readonly Queue<(double Ahead, double RoundTrip)> _answers = new();

    public bool Ready => _answers.Count > 0;
    public double Ahead { get; private set; }
    public double RoundTrip { get; private set; }

    public void Add(double sent, double got, double back, double now)
    {
        var roundTrip = now - sent - (back - got);
        if (!double.IsFinite(roundTrip) || !double.IsFinite(got) || roundTrip < 0 || back < got) return;

        _answers.Enqueue((((got - sent) + (back - now)) / 2, roundTrip));
        if (_answers.Count > Kept) _answers.Dequeue();
        (Ahead, RoundTrip) = _answers.MinBy(answer => answer.RoundTrip);
    }

    public double RoomTime(double now) => now + Ahead;
}

public enum RoomStepKind { Stay, Speed, Jump }

public readonly record struct RoomStep(RoomStepKind Kind, double Speed = 1);

/// <summary>Decides how a player gets back in step. Drift is its own place minus the place of the room, in seconds.</summary>
public sealed class RoomSteering
{
    private const double Noticed = 0.06;
    private const double Close = 0.02;
    private const double Far = 0.5;
    private const double Faster = 1.05;
    private const double Slower = 0.95;
    private const double BetweenJumps = 2_000;
    private const double LongestLead = 2;

    private double _lastJump = double.NegativeInfinity;

    /// <summary>A jump takes time, and the film goes on meanwhile. So it aims this many seconds further.</summary>
    public double JumpLead { get; private set; } = 0.1;

    public RoomStep Decide(double drift, double speed, double now)
    {
        if (!double.IsFinite(drift)) return new(RoomStepKind.Stay);
        if (Math.Abs(drift) > Far)
        {
            if (now - _lastJump < BetweenJumps) return new(RoomStepKind.Stay);
            _lastJump = now;
            return new(RoomStepKind.Jump);
        }

        // Goes on until it is really close, otherwise the speed would change all the time at the edge.
        if (speed > 1) return new(RoomStepKind.Speed, drift < -Close ? Faster : 1);
        if (speed < 1) return new(RoomStepKind.Speed, drift > Close ? Slower : 1);
        return Math.Abs(drift) <= Noticed ? new(RoomStepKind.Stay) : new(RoomStepKind.Speed, drift < 0 ? Faster : Slower);
    }

    /// <summary>Tells how far off the last jump landed.</summary>
    public void Landed(double drift)
    {
        if (double.IsFinite(drift)) JumpLead = Math.Clamp(JumpLead - drift, 0, LongestLead);
    }
}
