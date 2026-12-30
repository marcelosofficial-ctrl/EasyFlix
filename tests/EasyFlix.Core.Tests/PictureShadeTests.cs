using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class PictureShadeTests
{
    [Fact]
    public void For_LeavesDarkPicturesAlone() => Assert.Equal(0, PictureShade.For(Pixels((20, 24, 60), (90, 60, 40))));

    [Theory]
    [InlineData(255, 255, 255)]
    [InlineData(235, 240, 250)]
    [InlineData(159, 148, 248)]
    [InlineData(255, 230, 0)]
    public void For_MakesLargeWhiteTextReadableOnTheBrightestSpot(byte red, byte green, byte blue)
    {
        var shade = PictureShade.For(Pixels((10, 10, 10), (red, green, blue), (30, 30, 30)));

        Assert.True(Contrast(red, green, blue, shade) >= 3, $"{Contrast(red, green, blue, shade):0.00}:1");
        Assert.True(Contrast(red, green, blue, shade - 0.03) < 3, "darker than needed");
    }

    private static double Contrast(byte red, byte green, byte blue, double shade)
    {
        double Linear(byte value) => Math.Pow((value * (1 - shade) / 255 + 0.055) / 1.055, 2.4);
        return 1.05 / (0.2126 * Linear(red) + 0.7152 * Linear(green) + 0.0722 * Linear(blue) + 0.05);
    }

    private static byte[] Pixels(params (byte Red, byte Green, byte Blue)[] colors)
        => [.. colors.SelectMany(color => new[] { color.Blue, color.Green, color.Red, (byte)0 })];
}
