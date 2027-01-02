using System.Windows.Controls;
using System.Windows.Media;
using EasyFlix.App.Infrastructure;

namespace EasyFlix.App.Views;

/// <summary>EASYFLIX in white light with the colours of the opening at its edges. Decoration: a screen reader knows the name from the window.</summary>
public partial class NameInLight : Viewbox
{
    public NameInLight()
    {
        InitializeComponent();
        if (!Motion.Covered) return;
        // The opening takes light apart, and so it finds the name.
        Motion.Set(Cool, TranslateTransform.XProperty, -110);
        Motion.Set(Warm, TranslateTransform.XProperty, 110);
        Motion.Set(White, OpacityProperty, 0.2);
    }

    /// <summary>The opening is gone: the light comes together again.</summary>
    public void Join()
    {
        Motion.Play(Cool, TranslateTransform.XProperty, 0, 900);
        Motion.Play(Warm, TranslateTransform.XProperty, 0, 900);
        Motion.Play(White, OpacityProperty, 1, 900);
    }
}
