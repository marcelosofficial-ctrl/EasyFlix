namespace EasyFlix.Core.Services;

/// <summary>How much black a picture needs before white text on it can be read. Most pictures need little or none.</summary>
public static class PictureShade
{
    // Large text needs 3:1 against the brightest spot: (1.05 / 3) - 0.05. Smaller text also stands on the page's own gradients.
    private const double Brightest = 0.30;

    /// <param name="pixels">A tiny copy of the picture, four bytes each: blue, green, red, unused.</param>
    /// <returns>0 for none, 1 for black.</returns>
    public static double For(ReadOnlySpan<byte> pixels)
    {
        double most = 0;
        for (var i = 0; i + 3 < pixels.Length; i += 4)
        {
            var shade = most;
            while (Light(pixels[i + 2], pixels[i + 1], pixels[i], shade) > Brightest) shade += 0.01;
            most = shade;
        }

        return most;
    }

    internal static double Light(byte red, byte green, byte blue, double shade)
        => 0.2126 * Linear(red, shade) + 0.7152 * Linear(green, shade) + 0.0722 * Linear(blue, shade);

    private static double Linear(byte value, double shade)
    {
        var part = value / 255d * (1 - shade);
        return part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
    }
}
