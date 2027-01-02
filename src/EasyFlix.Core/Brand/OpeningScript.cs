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
    private const double FlareMs = 60;
    private const double FadeMs = 105;
    private const double WaveFrom = 470;
    private const double WaveMs = 1700;
    /// <summary>How far the camera flies. The mark is 1 away from it at the start, and its deepest line 3.3.</summary>
    private const double Flight = 3.4;

    /// <summary>How much of a line is there, from 0 to 1. The lines run in one after the other.</summary>
    public static double Drawn(int line, double ms) => 1 - Math.Pow(1 - Math.Clamp((ms - line * LineStep) / LineMs, 0, 1), 3);

    /// <summary>
    /// How brightly a line shines into the glass, from 0 to 1. It flares up as it arrives. While a large library takes
    /// its time, waves of light run down the mark.
    /// </summary>
    public static double Light(int line, double ms)
    {
        var since = ms - line * LineStep;
        if (since <= 0) return 0;
        var flare = 0.2 * (since < FlareMs ? since / FlareMs : Math.Exp((FlareMs - since) / FadeMs));
        if (ms < WaveFrom) return flare;
        var place = (ms - WaveFrom) % WaveMs / WaveMs * (Mark.Lines.Count + 5) - 3;
        return Math.Max(flare, Math.Pow(Math.Max(0, 1 - Math.Abs(line - place) / 2.3), 1.5));
    }

    /// <summary>How much of the glow from before is left once the camera has set off.</summary>
    public static double LightLeft(double dive) => Soft(Math.Clamp(1 - dive / 180, 0, 1));

    /// <summary>The light the camera flies through. It swells once and is gone before the last line is.</summary>
    public static double DiveLight(double dive)
        => Soft(dive < 120 ? Math.Max(0, dive / 120) : Math.Clamp(1 - (dive - 120) / (DiveMs - 160), 0, 1));

    private static double Soft(double share) => share * share * (3 - 2 * share);

    /// <summary>Where the camera is. It sets off at once and keeps getting faster.</summary>
    public static double Camera(double dive) => Flight * Math.Pow(Math.Clamp(dive / DiveMs, 0, 2), 1.25);

    /// <summary>How many times larger something looks from there. Nothing once the camera has passed it.</summary>
    public static double? Near(double depth, double camera) => 1 + depth - camera is > 0.004 and var left ? (1 + depth) / left : null;

    /// <summary>How far the colours of a line have come apart, like light behind a prism. The closer, the further.</summary>
    public static double Split(double near) => Math.Clamp(Math.Log(near) / Math.Log(6), 0, 1);
}
