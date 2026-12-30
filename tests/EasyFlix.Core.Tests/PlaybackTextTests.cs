using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class PlaybackTextTests
{
    [Theory]
    [InlineData(5100, 6000, "15 min left")]
    [InlineData(0, 3840, "1 h 4 min left")]
    [InlineData(0, 7200, "2 h left")]
    [InlineData(0, 3595, "1 h left")]
    [InlineData(5990, 6000, "Less than a minute left")]
    [InlineData(9000, 6000, "Less than a minute left")]
    public void TimeLeft_IsShortAndRounded(double position, double duration, string expected)
        => Assert.Equal(expected, PlaybackText.TimeLeft(position, duration));

    [Fact]
    public void TimeLeft_FallsBackToThePositionWhenTheLengthIsUnknown()
        => Assert.Equal("Resume at 51:40", PlaybackText.TimeLeft(3100, null));

    [Theory]
    [InlineData(10, 6000d, "", 0)]
    [InlineData(3000, 6000d, "50 min left", 50)]
    [InlineData(3000, null, "Resume at 50:00", 0)]
    [InlineData(5950, 6000d, "Watched", 100)]
    [InlineData(6000, 6000d, "Watched", 100)]
    public void State_SaysHowFarSomeoneGot(double position, double? duration, string text, double percent)
        => Assert.Equal((text, percent), PlaybackText.State(position, duration));

    [Theory]
    [InlineData(5, "0:05")]
    [InlineData(3100, "51:40")]
    [InlineData(3723, "1:02:03")]
    [InlineData(double.NaN, "0:00")]
    public void Position_ReadsLikeAPlayerClock(double seconds, string expected)
        => Assert.Equal(expected, PlaybackText.Position(seconds));

    [Theory]
    [InlineData(6120, "1 h 42 min")]
    [InlineData(2700, "45 min")]
    [InlineData(20, "1 min")]
    public void Duration_IsInHoursAndMinutes(double seconds, string expected)
        => Assert.Equal(expected, PlaybackText.Duration(seconds));

    [Theory]
    [InlineData("2026-12-29T08:00", "Today")]
    [InlineData("2026-12-28T23:59", "Yesterday")]
    [InlineData("2026-12-24T12:00", "Thursday")]
    [InlineData("2026-12-22T12:00", "22 December")]
    [InlineData("2025-12-29T12:00", "29 December 2025")]
    public void Day_IsSaidTheWayPeopleSayIt(string day, string expected)
        => Assert.Equal(expected, PlaybackText.Day(DateTime.Parse(day), new DateTime(2026, 12, 29, 21, 0, 0)));

    [Theory]
    [InlineData("Season 1 | E01  Pilot", "Season 1, E01 Pilot")]
    [InlineData("Specials", "Specials")]
    [InlineData(null, "")]
    public void Context_ReadsAsOneLine(string? label, string expected)
        => Assert.Equal(expected, PlaybackText.Context(label));
}
