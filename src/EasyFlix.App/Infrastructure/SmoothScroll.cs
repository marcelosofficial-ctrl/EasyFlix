using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace EasyFlix.App.Infrastructure;

/// <summary>
/// Mouse wheel notches glide. Touchpads send many small steps and are followed directly.
/// Set on a ScrollViewer or on a list that contains one.
/// </summary>
public static class SmoothScroll
{
    private const double PixelsPerLine = 40;

    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(SmoothScroll), new PropertyMetadata(false, (d, e) =>
        {
            if ((bool)e.NewValue) ((UIElement)d).PreviewMouseWheel += OnWheel;
            else ((UIElement)d).PreviewMouseWheel -= OnWheel;
        }));

    private static readonly DependencyProperty VerticalProperty = Position("Vertical", (viewer, y) => viewer.ScrollToVerticalOffset(y));
    private static readonly DependencyProperty HorizontalProperty = Position("Horizontal", (viewer, x) => viewer.ScrollToHorizontalOffset(x));

    // Where the current glide ends. NaN when nothing is moving.
    private static readonly DependencyProperty TargetProperty = DependencyProperty.RegisterAttached(
        "Target", typeof(double), typeof(SmoothScroll), new PropertyMetadata(double.NaN));

    public static bool GetEnabled(DependencyObject element) => (bool)element.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject element, bool value) => element.SetValue(EnabledProperty, value);

    public static void ToHorizontal(ScrollViewer viewer, double x, int ms = Motion.FocusMs)
        => Glide(viewer, HorizontalProperty, viewer.HorizontalOffset, Math.Clamp(x, 0, viewer.ScrollableWidth), ms);

    /// <summary>Stops a glide, for example before a page jumps back to its top.</summary>
    public static void Stop(ScrollViewer viewer)
    {
        viewer.BeginAnimation(VerticalProperty, null);
        viewer.BeginAnimation(HorizontalProperty, null);
        viewer.SetValue(TargetProperty, double.NaN);
    }

    public static ScrollViewer? FindViewer(DependencyObject element)
    {
        if (element is ScrollViewer viewer) return viewer;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            if (FindViewer(VisualTreeHelper.GetChild(element, i)) is { } found) return found;
        return null;
    }

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        // Shift scrolls a shelf sideways. An open menu is a window of its own and scrolls itself.
        if (e.Handled || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)
            || FindViewer((DependencyObject)sender) is not { ScrollableHeight: > 0 } viewer
            || e.OriginalSource is not Visual source
            || PresentationSource.FromVisual(source) != PresentationSource.FromVisual(viewer))
            return;

        e.Handled = true;
        var lines = SystemParameters.WheelScrollLines;
        var step = e.Delta / 120d * (lines < 0 ? viewer.ViewportHeight : lines * PixelsPerLine);
        if (!Motion.On || e.Delta % 120 != 0)
        {
            Stop(viewer);
            viewer.ScrollToVerticalOffset(viewer.VerticalOffset - step);
            return;
        }

        var target = (double)viewer.GetValue(TargetProperty);
        Glide(viewer, VerticalProperty, viewer.VerticalOffset,
            Math.Clamp((double.IsNaN(target) ? viewer.VerticalOffset : target) - step, 0, viewer.ScrollableHeight), 180);
    }

    private static void Glide(ScrollViewer viewer, DependencyProperty property, double from, double to, int ms)
    {
        if (!Motion.On)
        {
            Stop(viewer);
            Land();
            return;
        }

        viewer.SetValue(TargetProperty, to);
        var glide = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        glide.Completed += (_, _) =>
        {
            if ((double)viewer.GetValue(TargetProperty) != to) return;
            viewer.SetValue(TargetProperty, double.NaN);
            Land();
        };
        viewer.BeginAnimation(property, glide);

        void Land()
        {
            viewer.SetValue(property, to);
            viewer.ClearValue(property);
        }
    }

    private static DependencyProperty Position(string name, Action<ScrollViewer, double> scroll)
        => DependencyProperty.RegisterAttached(name, typeof(double), typeof(SmoothScroll),
            new PropertyMetadata(double.NaN, (d, e) =>
            {
                if (e.NewValue is double value && !double.IsNaN(value)) scroll((ScrollViewer)d, value);
            }));
}
