using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace EasyFlix.App.Infrastructure;

/// <summary>A titled row of cards that scrolls sideways. It is not shown while it is empty.</summary>
public sealed class Shelf : CardList
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(Shelf), new PropertyMetadata(string.Empty));

    private ScrollViewer? _viewer;
    private ButtonBase? _back, _next;
    private double _touchpad = double.NaN;

    public Shelf() => MouseLeave += (_, _) => _touchpad = double.NaN;

    /// <summary>The shelf under the pointer. The window sends sideways wheel and touchpad movement here.</summary>
    public static Shelf? Pointed => Find(Mouse.DirectlyOver as DependencyObject);

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public void Push(double pixels)
    {
        if (_viewer is null) return;
        // The viewer reports its new offset only after layout, so quick steps add up here.
        var from = double.IsNaN(_touchpad) ? _viewer.HorizontalOffset : _touchpad;
        _touchpad = Math.Clamp(from + pixels, 0, _viewer.ScrollableWidth);
        SmoothScroll.Stop(_viewer);
        _viewer.ScrollToHorizontalOffset(_touchpad);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _viewer = (ScrollViewer)GetTemplateChild("Viewer");
        _back = (ButtonBase)GetTemplateChild("Back");
        _next = (ButtonBase)GetTemplateChild("Next");
        _back.Click += (_, e) => Turn(e, -1);
        _next.Click += (_, e) => Turn(e, 1);
        _viewer.ScrollChanged += (_, _) => ShowArrows();
        ShowArrows();
    }

    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) return;
        e.Handled = true;
        Push(-e.Delta);
    }

    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        Visibility = HasItems ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Shelf? Find(DependencyObject? element)
    {
        while (element is not (null or Shelf))
            element = element is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);
        return element as Shelf;
    }

    private void Turn(RoutedEventArgs e, int direction)
    {
        e.Handled = true;
        _touchpad = double.NaN;
        SmoothScroll.ToHorizontal(_viewer!, _viewer!.HorizontalOffset + direction * _viewer.ViewportWidth * 0.8);
    }

    private void ShowArrows()
    {
        _back!.IsEnabled = _viewer!.HorizontalOffset > 1;
        _next!.IsEnabled = _viewer.HorizontalOffset < _viewer.ScrollableWidth - 1;
        _back.Visibility = _next.Visibility = _viewer.ScrollableWidth > 1 ? Visibility.Visible : Visibility.Hidden;
    }
}
