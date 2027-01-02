using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class TicketPaperTests
{
    [Theory]
    [InlineData(200, 30, 20, "red")]
    [InlineData(20, 40, 160, "blue")]
    [InlineData(30, 120, 60, "green")]
    [InlineData(250, 250, 250, "none")]
    [InlineData(3, 3, 3, "none")]
    public void ThePaperHasTheColourOfThePosterAndDarkInkCanBeReadOnIt(byte red, byte green, byte blue, string strongest)
    {
        // Most of a poster is often black, which says nothing about its colour.
        var pixels = Enumerable.Range(0, 40).SelectMany(index => index < 30 ? new byte[] { 4, 4, 4, 255 } : [blue, green, red, 255]).ToArray();
        var (r, g, b) = TicketPaper.For(pixels);

        Assert.True(TicketPaper.Contrast((r, g, b), TicketPaper.Ink) >= 7, $"{r},{g},{b}");
        Assert.Equal(strongest, Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)) < 24 ? "none" : r >= g && r >= b ? "red" : g >= b ? "green" : "blue");
    }

    [Fact]
    public void APosterWithoutPixelsGetsPlainPaper()
        => Assert.Equal(TicketPaper.Plain, TicketPaper.For([]));
}
