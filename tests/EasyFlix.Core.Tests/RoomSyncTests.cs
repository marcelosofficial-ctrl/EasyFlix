using System.Text.Json;
using EasyFlix.Core.Rooms;

namespace EasyFlix.Core.Tests;

/// <summary>The arithmetic of staying in step. The room reads the same vectors.json in JavaScript.</summary>
public sealed class RoomSyncTests
{
    private static readonly JsonElement Vectors = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "vectors.json"))).RootElement;

    public static TheoryData<string> Names(string list)
        => new(Vectors.GetProperty(list).EnumerateArray().Select(item => item.GetProperty("name").GetString()!));

    private static JsonElement Vector(string list, string name)
        => Vectors.GetProperty(list).EnumerateArray().Single(item => item.GetProperty("name").GetString() == name);

    [Theory]
    [MemberData(nameof(Names), "places")]
    public void Place_IsTheSameAsInTheRoom(string name)
    {
        var v = Vector("places", name);
        var anchor = new RoomAnchor(v.GetProperty("playing").GetBoolean(), v.GetProperty("place").GetDouble(), v.GetProperty("at").GetDouble(), 1);
        double? length = v.TryGetProperty("length", out var value) ? value.GetDouble() : null;
        Assert.Equal(v.GetProperty("expected").GetDouble(), anchor.PlaceAt(v.GetProperty("now").GetDouble(), length), 6);
    }

    [Theory]
    [MemberData(nameof(Names), "steering")]
    public void Steering_FollowsTheSharedTable(string name)
    {
        var v = Vector("steering", name);
        var step = new RoomSteering().Decide(v.GetProperty("drift").GetDouble(), v.GetProperty("speed").GetDouble(), now: 100_000);
        Assert.Equal(v.GetProperty("expected").GetString(), step.Kind.ToString().ToLowerInvariant());
        if (v.TryGetProperty("value", out var speed)) Assert.Equal(speed.GetDouble(), step.Speed);
    }

    [Fact]
    public void Clock_TrustsTheFastestAnswer()
    {
        var clock = new RoomClock();
        Assert.False(clock.Ready);
        // The room is 5,000 ms ahead. Slow answers are lopsided: all the delay on the way back.
        clock.Add(sent: 0, got: 5_010, back: 5_010, now: 120);
        clock.Add(sent: 1_000, got: 6_010, back: 6_010, now: 1_020);
        clock.Add(sent: 2_000, got: 7_010, back: 7_010, now: 2_220);
        Assert.True(clock.Ready);
        Assert.Equal(5_000, clock.Ahead, 3);
        Assert.Equal(20, clock.RoundTrip, 3);
        Assert.Equal(13_000, clock.RoomTime(8_000), 3);
    }

    [Fact]
    public void Clock_ForgetsOldAnswers_SoADriftingPcStaysRight()
    {
        var clock = new RoomClock();
        clock.Add(0, 5_001, 5_001, 2);
        for (var i = 1; i <= 8; i++) clock.Add(i * 60_000, i * 60_000 + 5_100, i * 60_000 + 5_100, i * 60_000 + 40);
        Assert.Equal(5_080, clock.Ahead, 3);
    }

    [Theory]
    [InlineData(100, 50, 50, 90)]
    [InlineData(0, 10, 30, 15)]
    [InlineData(0, double.NaN, 5, 10)]
    public void Clock_IgnoresAnswersThatCannotBe(double sent, double got, double back, double now)
    {
        var clock = new RoomClock();
        clock.Add(sent, got, back, now);
        Assert.False(clock.Ready);
    }

    [Fact]
    public void Steering_LearnsHowLongAJumpTakes()
    {
        var steering = new RoomSteering();
        Assert.Equal(RoomStepKind.Jump, steering.Decide(-3, 1, now: 0).Kind);
        // It landed 0.4 s late, so the next jump aims 0.4 s further.
        steering.Landed(-0.4);
        var before = steering.JumpLead;
        Assert.InRange(before, 0.3, 0.6);
        steering.Landed(-20);
        Assert.InRange(steering.JumpLead, before, 2);
        steering.Landed(20);
        Assert.InRange(steering.JumpLead, 0, 2);
    }

    [Fact]
    public void Steering_DoesNotJumpAgainBeforeTheLastJumpHasLanded()
    {
        var steering = new RoomSteering();
        Assert.Equal(RoomStepKind.Jump, steering.Decide(-3, 1, now: 0).Kind);
        Assert.Equal(RoomStepKind.Stay, steering.Decide(-3, 1, now: 400).Kind);
        Assert.Equal(RoomStepKind.Jump, steering.Decide(-3, 1, now: 2_100).Kind);
    }

    [Fact]
    public void Steering_KeepsAnAnswerForNonsense()
        => Assert.Equal(RoomStepKind.Stay, new RoomSteering().Decide(double.NaN, 1, 0).Kind);
}
