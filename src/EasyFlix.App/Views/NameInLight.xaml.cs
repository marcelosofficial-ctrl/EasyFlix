using System.Windows.Controls;
using System.Windows.Media;
using EasyFlix.App.Infrastructure;

namespace EasyFlix.App.Views;

/// <summary>EASYFLIX in white light with the colours of the opening at its edges. Decoration: a screen reader knows the name from the window.</summary>
public partial class NameInLight : Canvas
{
    private const double Apart = 14, Edge = 1;

    public NameInLight()
    {
        InitializeComponent();
        if (!Motion.Covered) return;
        // The opening takes light apart, and so it finds the name.
        Motion.Set(Cool, TranslateTransform.XProperty, -Apart);
        Motion.Set(Warm, TranslateTransform.XProperty, Apart);
        Motion.Set(White, OpacityProperty, 0.2);
    }

    /// <summary>The opening is gone: the light comes together again.</summary>
    public void Join()
    {
        Motion.Play(Cool, TranslateTransform.XProperty, -Edge, 900);
        Motion.Play(Warm, TranslateTransform.XProperty, Edge, 900);
        Motion.Play(White, OpacityProperty, 1, 900);
    }
}
