using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EasyFlix.App.Infrastructure;

/// <summary>Extra settings the control styles in Theme/Controls.xaml understand.</summary>
public static class Look
{
    /// <summary>A character of the icon font, shown before the text.</summary>
    public static readonly DependencyProperty IconProperty = Register<string?>("Icon", null);

    public static readonly DependencyProperty IconSizeProperty = Register("IconSize", 16d);

    /// <summary>The fill that fades in under the pointer.</summary>
    public static readonly DependencyProperty HoverProperty = Register<Brush?>("Hover", null);

    /// <summary>Grey text in an empty field.</summary>
    public static readonly DependencyProperty HintProperty = DependencyProperty.RegisterAttached("Hint", typeof(string), typeof(Look), new PropertyMetadata((d, _) =>
    {
        // A password field does not tell its style that it is empty, so IsOn does.
        if (d is PasswordBox field) field.PasswordChanged += (_, _) => SetIsOn(field, field.Password.Length > 0);
    }));

    /// <summary>The small number at the end of a sidebar item.</summary>
    public static readonly DependencyProperty CountProperty = Register<string?>("Count", null);

    /// <summary>Set by a style while its item is the chosen one, so a fill can fade in.</summary>
    public static readonly DependencyProperty IsOnProperty = Register("IsOn", false);

    /// <summary>True while the sidebar only shows icons.</summary>
    public static readonly DependencyProperty RailProperty = DependencyProperty.RegisterAttached(
        "Rail", typeof(bool), typeof(Look), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static string? GetIcon(DependencyObject d) => (string?)d.GetValue(IconProperty);
    public static void SetIcon(DependencyObject d, string? value) => d.SetValue(IconProperty, value);
    public static double GetIconSize(DependencyObject d) => (double)d.GetValue(IconSizeProperty);
    public static void SetIconSize(DependencyObject d, double value) => d.SetValue(IconSizeProperty, value);
    public static Brush? GetHover(DependencyObject d) => (Brush?)d.GetValue(HoverProperty);
    public static void SetHover(DependencyObject d, Brush? value) => d.SetValue(HoverProperty, value);
    public static string? GetHint(DependencyObject d) => (string?)d.GetValue(HintProperty);
    public static void SetHint(DependencyObject d, string? value) => d.SetValue(HintProperty, value);
    public static string? GetCount(DependencyObject d) => (string?)d.GetValue(CountProperty);
    public static void SetCount(DependencyObject d, string? value) => d.SetValue(CountProperty, value);
    public static bool GetIsOn(DependencyObject d) => (bool)d.GetValue(IsOnProperty);
    public static void SetIsOn(DependencyObject d, bool value) => d.SetValue(IsOnProperty, value);
    public static bool GetRail(DependencyObject d) => (bool)d.GetValue(RailProperty);
    public static void SetRail(DependencyObject d, bool value) => d.SetValue(RailProperty, value);

    private static DependencyProperty Register<T>(string name, T value)
        => DependencyProperty.RegisterAttached(name, typeof(T), typeof(Look), new PropertyMetadata(value));
}
