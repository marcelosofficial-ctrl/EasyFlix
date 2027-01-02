using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace EasyFlix.App.Infrastructure;

/// <summary>
/// The picture on a card. Under the pointer it lifts and a soft light follows the pointer.
/// The shadow and the light are only created for a poster that has been pointed at.
/// </summary>
public sealed class PosterLight : Grid
{
    private readonly ScaleTransform _lift = new(1, 1);
    private readonly TranslateTransform _spot = new();
    private Border? _shadow;
    private Canvas? _light;
    private ButtonBase? _card;

    public PosterLight()
    {
        RenderTransform = _lift;
        RenderTransformOrigin = new Point(0.5, 0.5);
        Loaded += (_, _) => Follow(FindCard());
        Unloaded += (_, _) => Follow(null);
    }

    private ButtonBase? FindCard()
    {
        DependencyObject? parent = this;
        while (parent is not (null or ButtonBase)) parent = VisualTreeHelper.GetParent(parent);
        return parent as ButtonBase;
    }

    private void Follow(ButtonBase? card)
    {
        if (_card is not null)
        {
            _card.MouseEnter -= Enter;
            _card.MouseMove -= Point;
            _card.MouseLeave -= Leave;
        }

        _card = card;
        if (card is null) return;
        card.MouseEnter += Enter;
        card.MouseMove += Point;
        card.MouseLeave += Leave;
    }

    private void Enter(object sender, MouseEventArgs e)
    {
        if (!Motion.Rich) return;
        if (_light is null) Build();
        Point(sender, e);
        SetZIndex(this, 1);
        Motion.Scale(_lift, 1.035, 160);
        Motion.Fade(_shadow!, 1, 160);
        Motion.Fade(_light!, 1, 160);
    }

    private void Point(object sender, MouseEventArgs e)
    {
        var at = e.GetPosition(this);
        _spot.X = at.X - ActualWidth;
        _spot.Y = at.Y - ActualWidth;
    }

    private void Leave(object sender, MouseEventArgs e)
    {
        if (_light is null) return;
        Motion.Scale(_lift, 1, 160);
        Motion.Fade(_shadow!, 0, 160);
        Motion.Fade(_light, 0, 160);
    }

    private void Build()
    {
        // The cache draws the shadow once; after that only its opacity changes.
        _shadow = new Border
        {
            Opacity = 0, IsHitTestVisible = false, CornerRadius = new CornerRadius(9), Background = Brushes.Black,
            CacheMode = new BitmapCache(), Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 8, Direction = 270, Opacity = 0.6 }
        };
        Children.Insert(0, _shadow);

        var spot = new Ellipse { Width = ActualWidth * 2, Height = ActualWidth * 2, RenderTransform = _spot };
        spot.SetResourceReference(Shape.FillProperty, "PointerLight");
        _light = new Canvas
        {
            Opacity = 0, IsHitTestVisible = false,
            Clip = new RectangleGeometry(new Rect(RenderSize), 9, 9), Children = { spot }
        };
        Children.Add(_light);
    }
}
