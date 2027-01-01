using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace EasyFlix.App.Infrastructure;

/// <summary>The title of a film in tall capitals, as large as its place allows.</summary>
public sealed class PosterTitle : Decorator
{
    private readonly TextBlock _text = new()
    {
        // Rounding to whole pixels could make the last line a hair too tall for its place, and it would vanish.
        UseLayoutRounding = false, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, LineStackingStrategy = LineStackingStrategy.BlockLineHeight
    };

    public PosterTitle()
    {
        Child = _text;
        _text.SetResourceReference(TextBlock.FontFamilyProperty, "TitleFont");
        SetResourceReference(TextElement.ForegroundProperty, "Text");
    }

    public string Title
    {
        get;
        set
        {
            field = value;
            _text.Text = value.ToUpperInvariant();
            // A screen reader may spell capitals.
            AutomationProperties.SetName(_text, value);
            InvalidateMeasure();
        }
    } = string.Empty;

    public AutomationHeadingLevel Level { set => AutomationProperties.SetHeadingLevel(_text, value); }
    public double Largest { get; set; } = 124;
    public double Smallest { get; set; } = 34;
    public int Lines { get; set; } = 2;

    protected override Size MeasureOverride(Size room)
    {
        // Japanese letters are about twice as wide and need more air between two lines.
        var isWide = _text.Text.Any(letter => letter >= '\u2E80');
        var weight = isWide ? FontWeights.Bold : FontWeights.Normal;
        var size = isWide ? Math.Max(Smallest, Largest * 0.6) : Largest;
        while (size > Smallest && !Fits(size)) size = Math.Max(Smallest, size * 0.92);
        (_text.FontSize, _text.FontWeight, _text.LineHeight) = (size, weight, Line(size));
        // A name that is still too long ends with dots.
        _text.MaxHeight = Lines * Line(size) + 1;
        return base.MeasureOverride(room);

        double Line(double at) => Math.Ceiling(at * (isWide ? 1.16 : 0.94));

        bool Fits(double at)
        {
            if (double.IsInfinity(room.Width)) return true;
            var text = new FormattedText(_text.Text, CultureInfo.InvariantCulture, FlowDirection, new Typeface(_text.FontFamily, FontStyles.Normal, weight, FontStretches.Normal),
                at, Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip) { LineHeight = Line(at) };
            if (text.MinWidth > room.Width) return false;
            text.MaxTextWidth = Math.Max(1, room.Width);
            return text.Height <= Math.Min(room.Height, Lines * Line(at)) + 1;
        }
    }
}
