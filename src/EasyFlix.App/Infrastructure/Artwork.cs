using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Infrastructure;

/// <summary>
/// A picture that fills its slot: rounded, centred, cropped. It is read away from the interface thread and only as
/// large as it is shown. A tall poster in a wide slot is shown whole over a soft, enlarged copy of itself.
/// </summary>
public sealed class Artwork : FrameworkElement
{
    public static readonly DependencyProperty PathProperty = Register<string?>(nameof(Path), null);
    public static readonly DependencyProperty FallbackProperty = Register<string?>(nameof(Fallback), null);
    public static readonly DependencyProperty GrayProperty = Register(nameof(Gray), false);
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
        nameof(Radius), typeof(double), typeof(Artwork), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty AnchorProperty = DependencyProperty.Register(
        nameof(Anchor), typeof(double), typeof(Artwork), new FrameworkPropertyMetadata(0.5, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SoftOnlyProperty = DependencyProperty.Register(
        nameof(SoftOnly), typeof(bool), typeof(Artwork), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty UnderTextProperty = DependencyProperty.Register(
        nameof(UnderText), typeof(bool), typeof(Artwork), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FailedProperty = DependencyProperty.Register(
        nameof(Failed), typeof(bool), typeof(Artwork), new PropertyMetadata(false));

    private static readonly DependencyProperty SweepProperty = DependencyProperty.Register(
        "Sweep", typeof(double), typeof(Artwork), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    private CancellationTokenSource? _loading;
    private ArtworkPicture? _picture;
    private (int Width, int Height) _asked;

    public Artwork()
    {
        IsHitTestVisible = false;
        Loaded += (_, _) =>
        {
            ArtworkCache.Cleared += Reload;
            Load();
        };
        Unloaded += (_, _) =>
        {
            ArtworkCache.Cleared -= Reload;
            Forget();
        };
    }

    /// <summary>Raised when the picture, or the fact that there is none, is on screen.</summary>
    public event Action? Settled;

    public string? Path { get => (string?)GetValue(PathProperty); set => SetValue(PathProperty, value); }
    /// <summary>Used when <see cref="Path"/> is empty or cannot be read.</summary>
    public string? Fallback { get => (string?)GetValue(FallbackProperty); set => SetValue(FallbackProperty, value); }
    public bool Gray { get => (bool)GetValue(GrayProperty); set => SetValue(GrayProperty, value); }
    public double Radius { get => (double)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }
    /// <summary>Where a poster shown whole stands in a wide slot: 0 is left, 1 is right.</summary>
    public double Anchor { get => (double)GetValue(AnchorProperty); set => SetValue(AnchorProperty, value); }
    /// <summary>For a background next to its own poster: shows the soft copy without the poster on top.</summary>
    public bool SoftOnly { get => (bool)GetValue(SoftOnlyProperty); set => SetValue(SoftOnlyProperty, value); }
    /// <summary>Darkens a bright picture just enough for the title and the window buttons on top of it.</summary>
    public bool UnderText { get => (bool)GetValue(UnderTextProperty); set => SetValue(UnderTextProperty, value); }
    /// <summary>The colour of a ticket for this picture.</summary>
    public Color Paper
    {
        get
        {
            var (red, green, blue) = _picture?.Paper ?? TicketPaper.Plain;
            return Color.FromRgb(red, green, blue);
        }
    }

    /// <summary>True when there is no readable picture, so the card can show the name instead.</summary>
    public bool Failed { get => (bool)GetValue(FailedProperty); private set => SetValue(FailedProperty, value); }

    /// <summary>Shows the picture of another slot until its own size is read, so nothing blinks between the two.</summary>
    public void StartFrom(Artwork other)
    {
        _picture ??= other._picture;
        InvalidateVisual();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        if (IsLoaded) Load();
    }

    protected override void OnRender(DrawingContext context)
    {
        if (_picture is not { } picture || RenderSize.Width <= 0) return;

        var slot = new Rect(RenderSize);
        if (Radius > 0) context.PushClip(new RectangleGeometry(slot, Radius, Radius));
        else context.PushClip(new RectangleGeometry(slot));
        var sweep = (double)GetValue(SweepProperty);
        if (sweep != 0) context.PushTransform(new TranslateTransform(sweep * slot.Width, 0));
        if (picture.Soft is { } soft)
        {
            context.DrawImage(soft, Cover(soft, slot));
            context.DrawRectangle(Dim, null, slot);
            if (!SoftOnly) context.DrawImage(picture.Sharp, Inside(picture.Sharp, slot, Anchor));
        }
        else
        {
            context.DrawImage(picture.Sharp, Cover(picture.Sharp, slot));
        }
        if (UnderText && picture.Shade > 0) context.DrawRectangle(Frozen(Color.FromArgb((byte)(picture.Shade * 255), 0, 0, 0)), null, slot);
        if (sweep != 0) context.Pop();
        context.Pop();
    }

    private static readonly Brush Dim = Frozen(Color.FromArgb(0x66, 0, 0, 0));

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Rect Cover(BitmapSource image, Rect slot) => Centre(image, slot, Math.Max);
    private static Rect Inside(BitmapSource image, Rect slot, double anchor)
    {
        var place = Centre(image, slot, Math.Min);
        place.X = (slot.Width - place.Width) * anchor;
        return place;
    }

    private static Rect Centre(BitmapSource image, Rect slot, Func<double, double, double> pick)
    {
        var scale = pick(slot.Width / image.PixelWidth, slot.Height / image.PixelHeight);
        var size = new Size(image.PixelWidth * scale, image.PixelHeight * scale);
        return new Rect(new Point((slot.Width - size.Width) / 2, (slot.Height - size.Height) / 2), size);
    }

    private void Reload()
    {
        _asked = default;
        Load();
    }

    private void Forget()
    {
        _loading?.Cancel();
        _loading = null;
        _picture = null;
        _asked = default;
    }

    private async void Load()
    {
        if (RenderSize.Width <= 0 || RenderSize.Height <= 0) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        // Large slots change size with the window, so they are read in steps instead of for every pixel.
        var wanted = (Step(RenderSize.Width * dpi.DpiScaleX), Step(RenderSize.Height * dpi.DpiScaleY));
        if (wanted == _asked) return;

        _loading?.Cancel();
        _loading = null;
        _asked = wanted;
        var paths = new[] { Path, Fallback }.Where(path => !string.IsNullOrWhiteSpace(path)).Distinct().ToArray();
        var gray = Gray;
        foreach (var path in paths)
        {
            if (ArtworkCache.Find(path!, wanted, gray) is not { } ready) continue;
            Show(ready, fade: false);
            return;
        }

        if (paths.Length == 0)
        {
            Show(null, fade: false);
            return;
        }

        var loading = _loading = new CancellationTokenSource();
        try
        {
            foreach (var path in paths)
            {
                if (await ArtworkCache.ReadAsync(path!, wanted, gray, loading.Token) is not { } read) continue;
                if (loading.IsCancellationRequested) return;
                Show(read, fade: _picture is null);
                if (ArtworkCache.IsNew(path!)) Sweep();
                return;
            }

            if (!loading.IsCancellationRequested) Show(null, fade: false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>A poster that was just found slides over the name that stood in for it.</summary>
    private void Sweep()
    {
        if (!Motion.On) return;
        Motion.Set(this, OpacityProperty, 1);
        Motion.Set(this, SweepProperty, -1.1);
        Motion.Play(this, SweepProperty, 0, 800);
    }

    private void Show(ArtworkPicture? picture, bool fade)
    {
        _picture = picture;
        Failed = picture is null;
        Motion.Set(this, OpacityProperty, fade ? 0 : 1);
        InvalidateVisual();
        if (fade) Motion.Fade(this, 1);
        Settled?.Invoke();
    }

    private static int Step(double pixels) => pixels <= 480 ? (int)Math.Ceiling(pixels) : (int)Math.Ceiling(pixels / 320) * 320;

    private static DependencyProperty Register<T>(string name, T value)
        => DependencyProperty.Register(name, typeof(T), typeof(Artwork), new PropertyMetadata(value, (d, _) =>
        {
            var artwork = (Artwork)d;
            artwork.Forget();
            artwork.InvalidateVisual();
            if (artwork.IsLoaded) artwork.Load();
        }));
}

/// <param name="Soft">A tiny copy that fills the slot behind a picture that should not be cropped.</param>
/// <param name="Shade">How much black white text on this picture needs.</param>
/// <param name="Paper">The colour of a ticket for it.</param>
public sealed record ArtworkPicture(BitmapSource Sharp, BitmapSource? Soft, double Shade, (byte Red, byte Green, byte Blue) Paper)
{
    public long Bytes => Size(Sharp) + (Soft is null ? 0 : Size(Soft));
    private static long Size(BitmapSource image) => (long)image.PixelWidth * image.PixelHeight * Math.Max(8, image.Format.BitsPerPixel) / 8;
}

/// <summary>Recently shown pictures, limited by memory. Pictures on screen are kept by the screen itself.</summary>
public static class ArtworkCache
{
    private const long Limit = 96 * 1024 * 1024;
    private static readonly Lock Gate = new();
    private static readonly LinkedList<(string Key, ArtworkPicture Picture)> Recent = [];
    private static readonly Dictionary<string, LinkedListNode<(string Key, ArtworkPicture Picture)>> Index = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SemaphoreSlim Readers = new(Math.Clamp(Environment.ProcessorCount / 2, 2, 4));
    private static readonly HashSet<string> New = new(StringComparer.OrdinalIgnoreCase);
    private static long _bytes;

    /// <summary>Raised on the interface thread after <see cref="Clear"/>, so visible pictures are read again.</summary>
    public static event Action? Cleared;

    /// <summary>Call after EasyFlix itself has replaced picture files.</summary>
    public static void Clear()
    {
        lock (Gate)
        {
            Recent.Clear();
            Index.Clear();
            _bytes = 0;
        }
        Cleared?.Invoke();
    }

    /// <summary>Call for a picture that was just found online, so it makes an entrance the first time it is shown.</summary>
    public static void Announce(string path)
    {
        lock (Gate) New.Add(path);
    }

    public static bool IsNew(string path)
    {
        lock (Gate) return New.Remove(path);
    }

    public static ArtworkPicture? Find(string path, (int, int) size, bool gray)
    {
        lock (Gate)
        {
            if (!Index.TryGetValue(Key(path, size, gray), out var node)) return null;
            Recent.Remove(node);
            Recent.AddFirst(node);
            return node.Value.Picture;
        }
    }

    public static Task<ArtworkPicture?> ReadAsync(string path, (int Width, int Height) size, bool gray, CancellationToken cancel)
        => Task.Run(async () =>
        {
            await Readers.WaitAsync(cancel);
            try
            {
                cancel.ThrowIfCancellationRequested();
                if (Find(path, size, gray) is { } ready) return ready;
                var picture = Read(path, size.Width, size.Height, gray);
                if (picture is not null) Keep(Key(path, size, gray), picture);
                return picture;
            }
            finally
            {
                Readers.Release();
            }
        }, cancel);

    private static void Keep(string key, ArtworkPicture picture)
    {
        lock (Gate)
        {
            if (Index.ContainsKey(key)) return;
            Index[key] = Recent.AddFirst((key, picture));
            _bytes += picture.Bytes;
            while (_bytes > Limit && Recent.Count > 1)
            {
                var oldest = Recent.Last!;
                Recent.RemoveLast();
                Index.Remove(oldest.Value.Key);
                _bytes -= oldest.Value.Picture.Bytes;
            }
        }
    }

    private static string Key(string path, (int Width, int Height) size, bool gray) => $"{path}|{size.Width}x{size.Height}|{gray}";

    private static ArtworkPicture? Read(string path, int width, int height, bool gray)
    {
        try
        {
            // Read to memory first, so the file is never locked while EasyFlix or the user replaces it.
            using var file = new MemoryStream(File.ReadAllBytes(path));
            var decoder = BitmapDecoder.Create(file, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            var frame = decoder.Frames.OrderByDescending(image => image.PixelWidth).First();

            var small = IsSmallIcon(path);
            var whole = small || (frame.PixelHeight > frame.PixelWidth && width > height);
            var fitWidth = (double)width / frame.PixelWidth;
            var fitHeight = (double)height / frame.PixelHeight;
            var sharp = Resize(file, frame, whole ? Math.Min(fitWidth, fitHeight) : Math.Max(fitWidth, fitHeight), gray);
            var tiny = Tiny(sharp, 24).Pixels;
            return new ArtworkPicture(sharp, whole ? Soften(sharp) : null, PictureShade.For(tiny), TicketPaper.For(tiny));
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or NotSupportedException
            or ArgumentException or InvalidOperationException or OverflowException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    /// <summary>Pictures brought over from the earlier library are small square icons, so they are shown whole.</summary>
    private static bool IsSmallIcon(string path)
        => path.EndsWith("-legacy.png", StringComparison.OrdinalIgnoreCase) || path.EndsWith("-legacy.ico", StringComparison.OrdinalIgnoreCase);

    private static BitmapSource Resize(MemoryStream file, BitmapFrame frame, double scale, bool gray)
    {
        BitmapSource image;
        if (frame.Decoder.Frames.Count > 1)
        {
            image = scale < 1 ? new TransformedBitmap(frame, new ScaleTransform(scale, scale)) : frame;
        }
        else
        {
            file.Position = 0;
            var picture = new BitmapImage();
            picture.BeginInit();
            picture.CacheOption = BitmapCacheOption.OnLoad;
            picture.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            picture.StreamSource = file;
            if (scale < 1) picture.DecodePixelWidth = Math.Max(1, (int)Math.Ceiling(frame.PixelWidth * scale));
            picture.EndInit();
            image = picture;
        }

        if (gray) image = new FormatConvertedBitmap(image, PixelFormats.Gray8, null, 0);
        return Solid(image);
    }

    /// <summary>A strongly blurred small copy. It is blurred once here, so nothing has to be blurred while drawing.</summary>
    private static BitmapSource Soften(BitmapSource image)
    {
        const int tinyWidth = 14, scale = 6;
        const double softness = 0.9;
        var (from, width, height) = Tiny(image, tinyWidth);

        var (outWidth, outHeight) = (width * scale, height * scale);
        var to = new byte[outWidth * outHeight * 4];
        for (var y = 0; y < outHeight; y++)
        for (var x = 0; x < outWidth; x++)
        {
            var (atX, atY) = ((x + 0.5) / scale - 0.5, (y + 0.5) / scale - 0.5);
            double blue = 0, green = 0, red = 0, total = 0;
            for (var row = (int)Math.Floor(atY) - 1; row <= (int)Math.Floor(atY) + 2; row++)
            for (var column = (int)Math.Floor(atX) - 1; column <= (int)Math.Floor(atX) + 2; column++)
            {
                var weight = Math.Exp(-((column - atX) * (column - atX) + (row - atY) * (row - atY)) / (2 * softness * softness));
                var pixel = (Math.Clamp(row, 0, height - 1) * width + Math.Clamp(column, 0, width - 1)) * 4;
                blue += from[pixel] * weight;
                green += from[pixel + 1] * weight;
                red += from[pixel + 2] * weight;
                total += weight;
            }
            var target = (y * outWidth + x) * 4;
            (to[target], to[target + 1], to[target + 2]) = ((byte)(blue / total), (byte)(green / total), (byte)(red / total));
        }

        var soft = BitmapSource.Create(outWidth, outHeight, 96, 96, PixelFormats.Bgr32, null, to, outWidth * 4);
        soft.Freeze();
        return soft;
    }

    private static (byte[] Pixels, int Width, int Height) Tiny(BitmapSource image, int width)
    {
        var scale = Math.Min(1, (double)width / image.PixelWidth);
        var tiny = new FormatConvertedBitmap(new TransformedBitmap(image, new ScaleTransform(scale, scale)), PixelFormats.Bgr32, null, 0);
        var pixels = new byte[tiny.PixelWidth * tiny.PixelHeight * 4];
        tiny.CopyPixels(pixels, tiny.PixelWidth * 4, 0);
        return (pixels, tiny.PixelWidth, tiny.PixelHeight);
    }

    /// <summary>A finished copy in memory that any thread may use.</summary>
    private static BitmapSource Solid(BitmapSource image)
    {
        var copy = new CachedBitmap(image, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        copy.Freeze();
        return copy;
    }
}
