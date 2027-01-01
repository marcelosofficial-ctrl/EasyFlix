namespace EasyFlix.Core.Services;

/// <summary>The paper of a ticket: a light tint of the poster's strongest colour, always light enough for dark ink.</summary>
public static class TicketPaper
{
    public static readonly (byte Red, byte Green, byte Blue) Ink = (0x15, 0x0D, 0x18);
    public static readonly (byte Red, byte Green, byte Blue) Plain = (0xE9, 0xE4, 0xDA);

    private const int Hues = 12;
    private const double LeastColour = 0.03;

    /// <param name="pixels">A tiny copy of the poster, four bytes each: blue, green, red, unused.</param>
    public static (byte Red, byte Green, byte Blue) For(ReadOnlySpan<byte> pixels)
    {
        // Averaging everything would turn a red and blue poster into mud, so the strongest group of hues wins.
        Span<double> strength = stackalloc double[Hues];
        Span<double> sum = stackalloc double[Hues];
        for (var i = 0; i + 3 < pixels.Length; i += 4)
        {
            int blue = pixels[i], green = pixels[i + 1], red = pixels[i + 2];
            var most = Math.Max(red, Math.Max(green, blue));
            double colour = most - Math.Min(red, Math.Min(green, blue));
            if (colour == 0) continue;
            var hue = most == red ? (green - blue) / colour : most == green ? 2 + (blue - red) / colour : 4 + (red - green) / colour;
            // The first group reaches from 15 degrees below red to 15 above.
            var place = (hue * 2 + Hues + 0.5) % Hues;
            strength[(int)place] += colour;
            sum[(int)place] += colour * place;
        }

        var best = 0;
        double all = 0;
        for (var i = 0; i < Hues; i++)
        {
            all += strength[i];
            if (strength[i] > strength[best]) best = i;
        }

        if (pixels.Length < 4 || all / 255 / (pixels.Length / 4) < LeastColour) return Plain;
        var tint = (sum[best] / strength[best] - 0.5 + Hues) % Hues / 2;
        var paper = Tint(tint, 0.70);
        for (var light = 0.72; Contrast(paper, Ink) < 7.5; light += 0.02) paper = Tint(tint, light);
        return paper;
    }

    public static double Contrast((byte Red, byte Green, byte Blue) paper, (byte Red, byte Green, byte Blue) ink)
        => (PictureShade.Light(paper.Red, paper.Green, paper.Blue, 0) + 0.05) / (PictureShade.Light(ink.Red, ink.Green, ink.Blue, 0) + 0.05);

    /// <param name="hue">0 to 6: red, yellow, green, cyan, blue, magenta.</param>
    private static (byte Red, byte Green, byte Blue) Tint(double hue, double light)
    {
        var reach = 0.55 * (1 - Math.Abs(2 * light - 1)) / 2;
        byte Part(double from) => (byte)Math.Round(255 * (light + reach * Math.Clamp(Math.Abs((hue + from) % 6 - 3) * 2 - 3, -1, 1)));
        return (Part(0), Part(4), Part(2));
    }
}
