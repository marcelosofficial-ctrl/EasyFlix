using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EasyFlix.App.Infrastructure;
using EasyFlix.Core.Models;

namespace EasyFlix.App.Views;

/// <summary>The room goes dark and the poster stands in the light of the projector while the player opens.</summary>
public partial class LightsDown : UserControl
{
    /// <summary>How long the player waits for the lights. A click or a key starts it at once.</summary>
    public const int HeadStartMs = 900;

    public LightsDown(CatalogTitleSummary title, string line)
    {
        InitializeComponent();
        PosterName.Text = title.DisplayTitle;
        Line = line;
        Motion.Set(Dark, OpacityProperty, 0);
        var (beam, poster) = (new ScaleTransform(0.3, 1, 230, 0), new Pose(Poster));
        Beam.RenderTransform = beam;
        poster.Set(y: 26);
        Art.Settled += () => Beam.Fill = new LinearGradientBrush(Tint(0x57), Tint(0), 90);
        Art.Path = title.ArtworkPath;
        Loaded += async (_, _) =>
        {
            await Motion.Drawn();
            Motion.Play(Dark, OpacityProperty, 1, 700);
            Motion.Play(Poster, OpacityProperty, 1, 600, 150);
            poster.To(ms: 800, delay: 150);
            Motion.Play(Beam, OpacityProperty, 1, 700, 350);
            Motion.Play(beam, ScaleTransform.ScaleXProperty, 1, 1100, 350);
            Motion.Play(Words, OpacityProperty, 1, 400, 450);
        };
    }

    public string Line { get => Words.Text; set => Words.Text = value; }

    private Color Tint(byte strength)
    {
        var color = Art.Paper;
        color.A = strength;
        return color;
    }
}
