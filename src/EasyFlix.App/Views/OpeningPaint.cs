using System.Windows;
using System.Windows.Media;

namespace EasyFlix.App.Views;

/// <summary>The colours of the mark and of a prism, and brushes that can be used from every thread.</summary>
internal static class OpeningPaint
{
    public static readonly Color Dark = Color.FromRgb(0x05, 0x06, 0x0A);
    public static readonly Color[] Spectrum =
    [
        Color.FromRgb(0x35, 0xD3, 0xFF), Color.FromRgb(0x3D, 0x7B, 0xFF), Color.FromRgb(0x7B, 0x6C, 0xFF), Color.FromRgb(0xB1, 0x4D, 0xFF),
        Color.FromRgb(0xFF, 0x4F, 0xD8), Color.FromRgb(0xFF, 0x2E, 0x88), Color.FromRgb(0xFF, 0xB2, 0x3E)
    ];

    /// <summary>White light taken apart, from the side that is bent least.</summary>
    public static readonly Color[] Prism =
    [
        Color.FromRgb(0xFF, 0x2A, 0x4D), Color.FromRgb(0xFF, 0x9A, 0x2E), Color.FromRgb(0xF4, 0xF0, 0x6A),
        Color.FromRgb(0x3C, 0xF2, 0xB4), Color.FromRgb(0x2E, 0xA8, 0xFF), Color.FromRgb(0x8A, 0x4D, 0xFF)
    ];

    public static Color At(Color[] colors, double place)
    {
        var i = Math.Min((int)(place * (colors.Length - 1)), colors.Length - 2);
        return Mix(colors[i], colors[i + 1], place * (colors.Length - 1) - i);
    }

    public static Color Mix(Color from, Color to, double share)
    {
        byte Part(byte a, byte b) => (byte)Math.Round(a + (b - a) * share);
        return Color.FromRgb(Part(from.R, to.R), Part(from.G, to.G), Part(from.B, to.B));
    }

    public static Color With(Color color, double light) => Color.FromArgb((byte)(255 * Math.Clamp(light, 0, 1)), color.R, color.G, color.B);

    public static SolidColorBrush Solid(Color color, double light = 1) => Frozen(new SolidColorBrush(With(color, light)));

    public static RadialGradientBrush Glow(Color color, double light) => Frozen(new RadialGradientBrush(
        [new GradientStop(With(color, light), 0), new GradientStop(With(color, light * 0.3), 0.45), new GradientStop(With(color, 0), 1)]));

    public static T Frozen<T>(T thing) where T : Freezable
    {
        thing.Freeze();
        return thing;
    }
}
