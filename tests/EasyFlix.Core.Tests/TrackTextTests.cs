using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class TrackTextTests
{
    [Theory]
    [InlineData("en", "English")]
    [InlineData("eng", "English")]
    [InlineData("ger", "German")]
    [InlineData("chi", "Chinese")]
    [InlineData("nld", "Dutch")]
    [InlineData("dut", "Dutch")]
    [InlineData("pl", "Polish")]
    [InlineData("qzz", "QZZ")]
    [InlineData(null, "Unknown language")]
    public void Language_IsWrittenOut(string? code, string expected) => Assert.Equal(expected, TrackText.Language(code));

    [Fact]
    public void Audio_NamesLanguageAndSpeakers()
        => Assert.Equal(
            ["English, stereo", "Japanese, 5.1", "French, mono", "German"],
            TrackText.Audio([new(1, "en", 2), new(2, "ja", 6), new(3, "fr", 1), new(4, "de")]));

    [Fact]
    public void Tracks_ThatWouldReadTheSame_AreNumbered()
        => Assert.Equal(
            ["English, stereo", "English, stereo (2)", "English, stereo (3)"],
            TrackText.Audio([new(1, "en", 2), new(2, "en", 2), new(3, "en", 2)]));

    [Fact]
    public void Subtitles_SayWhereTheyComeFrom()
        => Assert.Equal(
            ["English", "English (2)", "Japanese, separate file", "English, generated", "English, translated"],
            TrackText.Subtitles([
                new("en", "embedded", null, 2), new("en", "embedded", null, 3), new("ja", "external", "a.srt"),
                new("en", "generated", "b.srt"), new("en", "translated", "c.srt")]));
}
