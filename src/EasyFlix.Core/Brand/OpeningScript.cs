namespace EasyFlix.Core.Brand;

/// <summary>
/// The opening as numbers, in milliseconds since its first picture: light comes together as the mark, and the camera
/// flies into it. The dive begins when the library is open, and not before <see cref="DiveAt"/>.
/// </summary>
public static class OpeningScript
{
    public const double DiveAt = 400;
    public const double DiveMs = 560;
    private const double LineMs = 250;
    private const double LineStep = 14;
    private const double ShineFrom = 900;
    private const double ShineMs = 1700;
    /// <summary>How far the camera flies. The mark is 1 away from it at the start, and its deepest line 3.3.</summary>
    private const double Flight = 3.4;

    /// <summary>How much of a line is there, from 0 to 1. The lines run in one after the other.</summary>
    public static double Drawn(int line, double ms) => 1 - Math.Pow(1 - Math.Clamp((ms - line * LineStep) / LineMs, 0, 1), 3);

    /// <summary>A soft shine that runs down the mark while a large library takes its time. A quick start never shows it.</summary>
    public static double Shine(int line, double ms)
    {
        if (ms < ShineFrom) return 0;
        var place = (ms - ShineFrom) % ShineMs / ShineMs * (Mark.Lines.Count + 8) - 4;
        return Math.Pow(Math.Max(0, 1 - Math.Abs(line - place) / 2.5), 2);
    }

    /// <summary>Where the camera is. It sets off at once and keeps getting faster.</summary>
    public static double Camera(double dive) => Flight * Math.Pow(Math.Clamp(dive / DiveMs, 0, 2), 1.25);

    /// <summary>How many times larger something looks from there. Nothing once the camera has passed it.</summary>
    public static double? Near(double depth, double camera) => 1 + depth - camera is > 0.004 and var left ? (1 + depth) / left : null;

    /// <summary>How far the colours of a line have come apart, like light behind a prism. The closer, the further.</summary>
    public static double Split(double near) => Math.Clamp(Math.Log(near) / Math.Log(6), 0, 1);
}
