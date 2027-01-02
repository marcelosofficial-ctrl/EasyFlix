using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EasyFlix.App.Infrastructure;

/// <summary>Where a poster stands. Without one it is a card of liquid glass: something goes here.</summary>
public sealed class GlassCard : Border
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(GlassCard), new PropertyMetadata(string.Empty, (card, _) => ((GlassCard)card).Fill()));
    public static readonly DependencyProperty IsEmptyProperty = DependencyProperty.Register(
        nameof(IsEmpty), typeof(bool), typeof(GlassCard), new PropertyMetadata(false, (card, _) => ((GlassCard)card).Fill()));

    public GlassCard()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        SetResourceReference(BackgroundProperty, "NameCard");
    }

    /// <summary>The same title always gets the same of the four cards, and a row of titles does not look copied.</summary>
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public bool IsEmpty { get => (bool)GetValue(IsEmptyProperty); set => SetValue(IsEmptyProperty, value); }
    public bool Wide { get; set; }

    // It stays glass afterwards, so a poster that was just found slides over it and not over a gray card.
    private void Fill()
    {
        if (IsEmpty) SetResourceReference(BackgroundProperty, Wide ? "GlassCardWide" : $"GlassCard{(Title ?? string.Empty).Sum(letter => letter) % 4}");
    }
}
