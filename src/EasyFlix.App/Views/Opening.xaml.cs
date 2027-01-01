using System.Windows;
using System.Windows.Controls;
using EasyFlix.App.Infrastructure;

namespace EasyFlix.App.Views;

/// <summary>The EasyFlix sign, shown while the library opens. Less than a second of light, then it rests.</summary>
public partial class Opening : UserControl
{
    public Opening()
    {
        InitializeComponent();
        if (!Motion.On) return;

        var (light, left, right, dot, words) = (new Pose(Light), new Pose(Left), new Pose(Right), new Pose(Dot), new Pose(Words));
        light.Set(size: 0.9);
        left.Set(-90, 26);
        right.Set(90, -30);
        dot.Set(16, -4);
        words.Set(y: 4);
        foreach (var part in new[] { Light, (UIElement)Left, Right }) part.Opacity = 0;
        Loaded += (_, _) =>
        {
            light.To(ms: 500);
            Motion.Play(Light, OpacityProperty, 1, 500);
            left.To(ms: 460, delay: 120);
            Motion.Play(Left, OpacityProperty, 0.5, 460, 120);
            right.To(ms: 500, delay: 180);
            Motion.Play(Right, OpacityProperty, 0.42, 500, 180);
            dot.To(ms: 420, delay: 300);
            words.To(ms: 360, delay: 280);
        };
    }
}
