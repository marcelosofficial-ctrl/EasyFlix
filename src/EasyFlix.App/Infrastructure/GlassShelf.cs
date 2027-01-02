using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace EasyFlix.App.Infrastructure;

/// <summary>The empty shelf of liquid glass, to the right of the words on a page that has nothing to show yet.</summary>
public sealed class GlassShelf : Canvas
{
    private readonly Image _picture = new();

    public GlassShelf()
    {
        ClipToBounds = true;
        IsHitTestVisible = false;
        Children.Add(_picture);
        SizeChanged += (_, _) => Arrange();
        IsVisibleChanged += (_, _) => Read();
    }

    /// <summary>How far the words beside it stand in from the edge.</summary>
    public double Aside { get; set; }

    public void Show(bool shown)
    {
        Visibility = shown && !SystemParameters.HighContrast ? Visibility.Visible : Visibility.Collapsed;
        Arrange();
    }

    /// <summary>The opening is gone, or the picture has just been read.</summary>
    public void LightUp() => Motion.Play(_picture, OpacityProperty, 1, 900);

    private void Arrange()
    {
        var size = Math.Max(1, Math.Max(ActualHeight / 812, (ActualWidth - Aside - 527) / 760));
        _picture.Width = 1220 * size;
        SetLeft(_picture, Aside + 527 - 420 * size);
        SetTop(_picture, -10 * size);
    }

    private async void Read()
    {
        if (!IsVisible)
        {
            // 9 MB that no other page needs.
            _picture.Source = null;
            return;
        }

        Motion.Set(_picture, OpacityProperty, 0);
        var picture = await Task.Run(() =>
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri("pack://application:,,,/Assets/Shelf.jpg");
            image.EndInit();
            image.Freeze();
            return image;
        });
        if (!IsVisible) return;
        _picture.Source = picture;
        if (Motion.Covered) Motion.Set(_picture, OpacityProperty, 0.35);
        else LightUp();
    }
}
