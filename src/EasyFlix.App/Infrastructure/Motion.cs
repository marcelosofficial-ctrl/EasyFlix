using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace EasyFlix.App.Infrastructure;

/// <summary>
/// All movement in EasyFlix. Every animation starts from the value on screen, so a new one can take over halfway.
/// With Windows "animation effects" off, fades stay and position and size change at once.
/// </summary>
public static class Motion
{
    public const int PressMs = 120;
    public const int ChromeMs = 220;
    public const int FocusMs = 260;
    public const int StartMs = 240;

    private static readonly IEasingFunction Small = Frozen(new QuinticEase { EasingMode = EasingMode.EaseOut });
    // For things that travel. It sets off more gently, so the first frame does not look like a jump.
    private static readonly KeySpline Travel = Frozen(new KeySpline(0.32, 0.72, 0, 1));

    // For the pieces of a scene: off at once, then a long quiet landing.
    private static readonly KeySpline Arrive = Frozen(new KeySpline(0.16, 1, 0.3, 1));

    static Motion() => SystemParameters.StaticPropertyChanged += (_, e) =>
    {
        if (e.PropertyName == nameof(SystemParameters.ClientAreaAnimation)) Changed?.Invoke();
    };

    public static event Action? Changed;

    public static bool On => SystemParameters.ClientAreaAnimation;

    /// <summary>Decoration such as the poster light also needs a graphics card.</summary>
    public static bool Rich => On && RenderCapability.Tier >> 16 >= 2 && !SystemParameters.HighContrast;

    /// <summary>The opening is in front of the library. What changes behind it is in its place at once: it would only slow it down.</summary>
    public static bool Covered { get; set; }

    public static void Fade(UIElement element, double to, int ms = ChromeMs, Action? done = null)
        => Run(element, UIElement.OpacityProperty, to, ms, Small, done);

    public static void Move(TranslateTransform transform, DependencyProperty axis, double to, int ms = ChromeMs)
        => RunOrSet(transform, axis, to, ms);

    public static void Scale(ScaleTransform transform, double to, int ms)
    {
        RunOrSet(transform, ScaleTransform.ScaleXProperty, to, ms);
        RunOrSet(transform, ScaleTransform.ScaleYProperty, to, ms);
    }

    public static void Set(IAnimatable target, DependencyProperty property, double value)
    {
        target.BeginAnimation(property, null);
        ((DependencyObject)target).SetValue(property, value);
    }

    /// <summary>Carries something across the window to another place and size.</summary>
    public static void Fly(ScaleTransform size, TranslateTransform place, double width, double height, Point to, int ms)
    {
        foreach (var (target, property, value) in new (IAnimatable, DependencyProperty, double)[]
        {
            (size, ScaleTransform.ScaleXProperty, width), (size, ScaleTransform.ScaleYProperty, height),
            (place, TranslateTransform.XProperty, to.X), (place, TranslateTransform.YProperty, to.Y)
        })
        {
            var animation = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(ms) };
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(value, KeyTime.FromPercent(1), Travel));
            target.BeginAnimation(property, animation);
        }
    }

    /// <summary>One piece of a scene, from where it is now. With animations off it is in its place at once, and only fades.</summary>
    public static void Play(IAnimatable target, DependencyProperty property, double to, int ms, int delay = 0, KeySpline? curve = null, Action? done = null)
    {
        var fades = property == UIElement.OpacityProperty;
        if (Covered || (!On && !fades))
        {
            Set(target, property, to);
            done?.Invoke();
            return;
        }

        var animation = new DoubleAnimationUsingKeyFrames
        {
            BeginTime = TimeSpan.FromMilliseconds(On ? delay : 0),
            Duration = TimeSpan.FromMilliseconds(On ? ms : ChromeMs)
        };
        animation.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromPercent(1), curve ?? Arrive));
        if (done is not null) animation.Completed += (_, _) => done();
        target.BeginAnimation(property, animation);
    }

    /// <summary>
    /// Waits until what was just built has been drawn. The time that takes would otherwise be cut from the start of
    /// the animation that follows.
    /// </summary>
    public static async Task Drawn()
    {
        for (var frame = 0; frame < 2; frame++)
        {
            var drawn = new TaskCompletionSource();
            void Next(object? sender, EventArgs e)
            {
                CompositionTarget.Rendering -= Next;
                drawn.TrySetResult();
            }
            CompositionTarget.Rendering += Next;
            await drawn.Task;
        }
    }

    /// <summary>A new page fades in and rises a little.</summary>
    public static async void Enter(FrameworkElement page)
    {
        if (page.RenderTransform is not TranslateTransform rise || rise.IsFrozen)
            page.RenderTransform = rise = new TranslateTransform();
        Set(rise, TranslateTransform.YProperty, On ? 8 : 0);
        Set(page, UIElement.OpacityProperty, 0);
        // Building a page takes a frame or two. Started before that, half of the movement would be over unseen.
        await Drawn();
        Fade(page, 1);
        Move(rise, TranslateTransform.YProperty, 0);
    }

    private static void RunOrSet(IAnimatable target, DependencyProperty property, double to, int ms)
    {
        if (On) Run(target, property, to, ms, Small, null);
        else Set(target, property, to);
    }

    private static void Run(IAnimatable target, DependencyProperty property, double to, int ms, IEasingFunction easing, Action? done)
    {
        if (Covered)
        {
            Set(target, property, to);
            done?.Invoke();
            return;
        }

        var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = easing };
        if (done is not null) animation.Completed += (_, _) => done();
        target.BeginAnimation(property, animation);
    }

    private static T Frozen<T>(T easing) where T : Freezable
    {
        easing.Freeze();
        return easing;
    }
}

/// <summary>Place, turn and size of one piece of a scene.</summary>
public sealed class Pose
{
    private readonly ScaleTransform _size = new(1, 1);
    private readonly RotateTransform _turn = new();
    private readonly TranslateTransform _place = new();

    public Pose(UIElement piece)
    {
        piece.RenderTransform = new TransformGroup { Children = { _size, _turn, _place } };
        piece.RenderTransformOrigin = new Point(0.5, 0.5);
    }

    public void Set(double x = 0, double y = 0, double turn = 0, double size = 1)
    {
        foreach (var (target, property, value) in Parts(x, y, turn, size)) Motion.Set(target, property, value);
    }

    public void To(double x = 0, double y = 0, double turn = 0, double size = 1, int ms = 600, int delay = 0, KeySpline? curve = null)
    {
        foreach (var (target, property, value) in Parts(x, y, turn, size)) Motion.Play(target, property, value, ms, delay, curve);
    }

    private (IAnimatable, DependencyProperty, double)[] Parts(double x, double y, double turn, double size) =>
    [
        (_place, TranslateTransform.XProperty, x), (_place, TranslateTransform.YProperty, y), (_turn, RotateTransform.AngleProperty, turn),
        (_size, ScaleTransform.ScaleXProperty, size), (_size, ScaleTransform.ScaleYProperty, size)
    ];
}

/// <summary>Shrinks its content a little while <see cref="IsDown"/> is true.</summary>
public sealed class Pressable : Border
{
    public static readonly DependencyProperty IsDownProperty = DependencyProperty.Register(
        nameof(IsDown), typeof(bool), typeof(Pressable), new PropertyMetadata(false, (d, _) => ((Pressable)d).Update()));

    private readonly ScaleTransform _scale = new(1, 1);

    public Pressable()
    {
        RenderTransform = _scale;
        RenderTransformOrigin = new Point(0.5, 0.5);
    }

    public bool IsDown { get => (bool)GetValue(IsDownProperty); set => SetValue(IsDownProperty, value); }

    private void Update() => Motion.Scale(_scale, IsDown && Motion.On ? 0.97 : 1, Motion.PressMs);
}

/// <summary>A layer that fades in while <see cref="Shown"/> is true, such as a hover or selection fill.</summary>
public sealed class Reveal : Border
{
    public static readonly DependencyProperty ShownProperty = DependencyProperty.Register(
        nameof(Shown), typeof(bool), typeof(Reveal), new PropertyMetadata(false, (d, _) => ((Reveal)d).Update()));

    public Reveal()
    {
        Opacity = 0;
        IsHitTestVisible = false;
    }

    public bool Shown { get => (bool)GetValue(ShownProperty); set => SetValue(ShownProperty, value); }

    private void Update()
    {
        if (IsLoaded) Motion.Fade(this, Shown ? 1 : 0, Motion.PressMs);
        else Motion.Set(this, OpacityProperty, Shown ? 1 : 0);
    }
}

/// <summary>Menus and lists grow out of the edge they belong to.</summary>
public sealed class GrowIn : Decorator
{
    private readonly ScaleTransform _scale = new(1, 1);

    public GrowIn()
    {
        RenderTransform = _scale;
        RenderTransformOrigin = new Point(0.5, 0);
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) return;
            Motion.Set(this, OpacityProperty, 0);
            Motion.Set(_scale, ScaleTransform.ScaleXProperty, Motion.On ? 0.96 : 1);
            Motion.Set(_scale, ScaleTransform.ScaleYProperty, Motion.On ? 0.96 : 1);
            Motion.Fade(this, 1, 150);
            Motion.Scale(_scale, 1, 150);
        };
    }
}

/// <summary>Breathes slowly while visible: something is happening, but nobody knows how long it takes.</summary>
public sealed class Pulse : Decorator
{
    public Pulse() => IsVisibleChanged += (_, _) =>
    {
        if (!IsVisible || !Motion.On)
        {
            Motion.Set(this, OpacityProperty, 1);
            return;
        }

        BeginAnimation(OpacityProperty, new DoubleAnimation(0.25, 1, TimeSpan.FromMilliseconds(900))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
    };
}
