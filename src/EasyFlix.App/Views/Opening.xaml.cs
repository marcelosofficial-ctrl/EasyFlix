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

        var (left, right, dot, words) = (new Pose(Left), new Pose(Right), new Pose(Dot), new Pose(Words));
        left.Set(-90, 26);
        right.Set(90, -30);
        dot.Set(16, -4);
        words.Set(y: 4);
        Left.Opacity = Right.Opacity = 0;
        SizeChanged += Play;

        void Play(object sender, SizeChangedEventArgs e)
        {
            SizeChanged -= Play;
            left.To(ms: 460, delay: 120);
            Motion.Play(Left, OpacityProperty, 0.5, 460, 120);
            right.To(ms: 500, delay: 180);
            Motion.Play(Right, OpacityProperty, 0.42, 500, 180);
            dot.To(ms: 420, delay: 300);
            words.To(ms: 360, delay: 280);
        }
    }
}
