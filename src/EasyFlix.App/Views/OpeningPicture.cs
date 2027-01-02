using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EasyFlix.Core.Brand;
using static EasyFlix.App.Views.OpeningPaint;

namespace EasyFlix.App.Views;

/// <summary>Draws one moment of the opening. What happens when is decided in <see cref="OpeningScript"/>.</summary>
public sealed class OpeningPicture
{
    private static readonly Color[] LineColors = [.. Mark.Lines.Select(line => At(Spectrum, line.Index / (Mark.Lines.Count - 1.0)))];
    private static readonly Brush DarkBrush = Solid(Dark);
    private static readonly Color Violet = Color.FromRgb(0xA7, 0x9D, 0xFF);
    private const double PlayHeight = 1.275;

    private readonly Dictionary<(int Line, int Color, int Split, int Light), Brush> _bars = [];
    // The play button of glass from docs/design/logo/glass.html, resting and with its lines shining into the glass.
    private readonly BitmapSource _play = Read("Play"), _lit = Read("PlayLit");
    private readonly Dictionary<(int Line, int Color, int Split, int Light), Brush> _halos = [];
    private readonly Dictionary<(int Line, int Color, int Split, int Light), Brush> _fans = [];
    private readonly Dictionary<(int Line, int Color, int Split, int Light), Brush> _plays = [];

    /// <param name="ms">Since the first picture.</param>
    /// <param name="left">When the camera set off, if it has.</param>
    public void Draw(DrawingContext to, Size size, double ms, double? left)
    {
        var all = new Rect(size);
        var (aim, mark) = Place(size);
        if (left is null || ms < left)
        {
            to.DrawRectangle(DarkBrush, null, all);
            DrawMark(to, aim, mark, ms);
            return;
        }

        var dive = ms - left.Value;
        var camera = OpeningScript.Camera(dive);
        if (OpeningScript.Near(0, camera) is { } near) DrawDark(to, all, aim, mark, near, dive);
        DrawLight(to, aim, mark, left.Value, OpeningScript.LightLeft(dive));
        DrawLightOfDive(to, aim, mark, camera, dive);
        DrawThreads(to, all, aim, mark, camera);
        DrawPlayOfDive(to, aim, mark, camera, dive, left.Value);
    }

    /// <summary>Only the play button, on whatever is behind it.</summary>
    public void DrawStill(DrawingContext to, Size size)
    {
        var (aim, mark) = Place(size);
        to.DrawImage(_play, Around(aim, mark));
    }

    private static (Point Aim, double Mark) Place(Size size)
        => (new Point(Math.Round(size.Width / 2), Math.Round(size.Height / 2)), 196 * Math.Min(size.Width / 1360, size.Height / 860));

    /// <summary>The place of the two pictures. In both of them the lines lie where the lines of the mark do.</summary>
    private static Rect Around(Point aim, double mark) => new(aim.X - 0.437 * mark, aim.Y - PlayHeight / 2 * mark, 1.143 * mark, PlayHeight * mark);

    private static BitmapSource Read(string name)
    {
        using var file = Application.GetResourceStream(new Uri($"/EasyFlix;component/Assets/{name}.png", UriKind.Relative)).Stream;
        return Frozen(BitmapFrame.Create(file, BitmapCreateOptions.None, BitmapCacheOption.OnLoad));
    }

    /// <summary>The lines run in from the left as loose colours, and where one has arrived the glass is there.</summary>
    private void DrawMark(DrawingContext to, Point aim, double mark, double ms)
    {
        DrawLight(to, aim, mark, ms);
        foreach (var line in Mark.Lines)
        {
            var drawn = OpeningScript.Drawn(line.Index, ms);
            var loose = 1 - drawn;
            if (drawn <= 0 || loose <= 0.01) continue;
            for (var color = 0; color < Prism.Length; color++)
            {
                // The colours arrive at different times, so the front of the line is a small rainbow.
                var end = line.Left + (line.Right - line.Left) * Math.Min(1, drawn + loose * 0.5 * color / Prism.Length);
                var start = line.Left - 1.1 * loose * (1 + 0.5 * color / Prism.Length);
                to.DrawRectangle(Kept(_bars, 0, color, 1, 0.55 * drawn, Bar), null, new Rect(aim.X + start * mark, aim.Y + (line.Top + line.Height * color / Prism.Length) * mark, (end - start) * mark, line.Height / Prism.Length * mark));
            }
        }
        DrawLineByLine(to, _play, aim, mark, line => Math.Pow(OpeningScript.Drawn(line, ms), 2));
        DrawLineByLine(to, _lit, aim, mark, line => OpeningScript.Light(line, ms));
    }

    /// <summary>A picture of the play button, as much of it at each line as that line says.</summary>
    private static void DrawLineByLine(DrawingContext to, BitmapSource picture, Point aim, double mark, Func<int, double> shown)
    {
        var parts = Mark.Lines.Select(line => shown(line.Index)).ToArray();
        if (parts.Max() < 0.01) return;
        var whole = parts.Min() > 0.99;
        if (!whole) to.PushOpacityMask(Frozen(new LinearGradientBrush(new GradientStopCollection(Mark.Lines.Select(line => new GradientStop(With(Colors.White, parts[line.Index]), 0.5 + (line.Top + line.Height / 2) / PlayHeight))), 90)));
        to.DrawImage(picture, Around(aim, mark));
        if (!whole) to.Pop();
    }

    /// <summary>
    /// The lines that shine light the dark room from where they are: one soft glow that wanders with them, cool on one
    /// side and warm on the other.
    /// </summary>
    private static void DrawLight(DrawingContext to, Point aim, double mark, double ms, double left = 1)
    {
        // A little light always stays in the middle, and the camera sets off into it.
        var sum = 0.22 * OpeningScript.Drawn(Mark.Lines.Count - 1, ms);
        var place = sum * (Mark.Lines.Count - 1) / 2;
        foreach (var line in Mark.Lines)
        {
            var light = OpeningScript.Light(line.Index, ms);
            (sum, place) = (sum + light, place + light * line.Index);
        }
        if (sum * left < 0.01) return;
        place /= sum;
        var (strength, colour) = (Math.Min(1, sum) * left, At(Spectrum, place / (Mark.Lines.Count - 1)));
        var from = new Point(aim.X, aim.Y + (place / (Mark.Lines.Count - 1) - 0.5) * mark);
        to.DrawEllipse(Glow(colour, 0.5 * strength), null, from, mark * 4.6, mark * 3.1);
        to.DrawEllipse(Glow(Mix(colour, Prism[4], 0.6), 0.36 * strength), null, new(from.X, from.Y - 0.16 * mark), mark * 1.9, mark * 0.62);
        to.DrawEllipse(Glow(Mix(colour, Prism[0], 0.6), 0.36 * strength), null, new(from.X, from.Y + 0.16 * mark), mark * 1.9, mark * 0.62);
    }

    /// <summary>The camera flies into a soft light, and through the rim of the glass, which breaks into its colours as it passes.</summary>
    private static void DrawLightOfDive(DrawingContext to, Point aim, double mark, double camera, double dive)
    {
        var light = OpeningScript.DiveLight(dive);
        if (OpeningScript.Near(0, camera) is not { } near) return;
        // Close to the camera there is nothing left to see but a blur.
        var seen = Math.Clamp(1 - Math.Log(near) / Math.Log(12), 0, 1);
        to.DrawEllipse(Glow(Violet, 0.42 * light * seen), null, aim, mark * (2.2 + near), mark * (1.5 + near));
        var split = OpeningScript.Split(near);
        // The six colours overlap, so the rim is one band and not six outlines. Together they are as light as the rim was.
        var step = 0.022 * split;
        for (var color = 0; color < Prism.Length && near < 12; color++)
            to.DrawGeometry(null, new Pen(Solid(Mix(Violet, Prism[color], Math.Min(1, 2 * split)), (0.08 + 0.3 * split) * seen), 1.4 + 1.6 * step * near * mark), Glass(aim, mark * near * (1 + step * (2.5 - color)), Mark.Glass));
    }

    /// <summary>The play button lights up as the camera comes close, and clears: then its lines and the library are behind it.</summary>
    private void DrawPlayOfDive(DrawingContext to, Point aim, double mark, double camera, double dive, double since)
    {
        if (OpeningScript.Near(0, camera) is not { } near) return;
        var seen = 1 - Math.Log(near) / Math.Log(2.4);
        if (seen <= 0) return;
        to.DrawRectangle(Kept(_plays, 0, 0, 0, seen, (_, _, _, light) => Frozen(new ImageBrush(_play) { Opacity = light })), null, Around(aim, mark * near));
        DrawLineByLine(to, _lit, aim, mark * near, line => OpeningScript.Light(line, since) * OpeningScript.LightLeft(dive) * seen);
        to.DrawRectangle(Kept(_plays, 1, 0, 0, 0.65 * seen * OpeningScript.DiveLight(dive), (_, _, _, light) => Frozen(new ImageBrush(_lit) { Opacity = light })), null, Around(aim, mark * near));
    }

    private static StreamGeometry Glass(Point aim, double mark, double grown)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
            for (var i = 0; i < Mark.Corners.Count; i++)
            {
                var (before, here, after) = (Mark.Corners[(i + Mark.Corners.Count - 1) % Mark.Corners.Count], Mark.Corners[i], Mark.Corners[(i + 1) % Mark.Corners.Count]);
                Point Beside((double X, double Y) from, (double X, double Y) to)
                {
                    var along = new Vector(to.X - from.X, to.Y - from.Y);
                    along.Normalize();
                    return new(aim.X + (here.X + along.Y * grown) * mark, aim.Y + (here.Y - along.X * grown) * mark);
                }
                if (i == 0) path.BeginFigure(Beside(before, here), true, true);
                else path.LineTo(Beside(before, here), true, false);
                path.ArcTo(Beside(here, after), new Size(grown * mark, grown * mark), 0, false, SweepDirection.Clockwise, true, false);
            }
        return Frozen(shape);
    }

    /// <summary>The dark room around the way in. Each piece reaches a little under the next one, so no seams show.</summary>
    private static void DrawDark(DrawingContext to, Rect all, Point aim, double mark, double near, double dive)
    {
        void Piece(double left, double top, double right, double bottom)
        {
            (left, top, right, bottom) = (Math.Max(left, all.Left), Math.Max(top, all.Top), Math.Min(right, all.Right), Math.Min(bottom, all.Bottom));
            if (right > left && bottom > top) to.DrawRectangle(DarkBrush, null, new Rect(left, top, right - left, bottom - top));
        }
        var high = aim.Y - 0.5 * near * mark;
        Piece(all.Left, all.Top, all.Right, high + 1);
        Piece(all.Left, 2 * aim.Y - high, all.Right, all.Bottom);
        foreach (var row in Mark.Opening(near, dive))
        {
            var top = aim.Y + row.Top * mark;
            Piece(all.Left, top, aim.X + row.Left * mark, top + row.Height * mark + 1);
            Piece(aim.X + row.Right * mark, top, all.Right, top + row.Height * mark + 1);
        }
    }

    /// <summary>
    /// The camera flies between the threads, and what comes close is taken apart into its colours.
    /// What has come very close is thin like a veil, so it never covers the library.
    /// </summary>
    private void DrawThreads(DrawingContext to, Rect all, Point aim, double mark, double camera)
    {
        var apart = Math.Min(1, camera / 0.5);
        foreach (var thread in Mark.Threads.OrderByDescending(thread => thread.Depth))
        {
            if (OpeningScript.Near(thread.Depth, camera) is not { } near) continue;
            var veil = Math.Clamp(1 - Math.Log(near / 2.5) / Math.Log(14), 0, 1);
            if (veil <= 0) continue;
            var split = OpeningScript.Split(near);
            var (left, right) = (thread.Left - 0.25 * apart * Mark.Scatter(thread.Line + 40), thread.Right + 0.5 * apart * Mark.Scatter(thread.Line * 7 + 60));
            var height = thread.Height * near * mark * (1 - 0.45 * apart) * (1 + 2.6 * split);
            var middle = (thread.Top + thread.Height / 2) * near * mark;
            if (aim.Y + middle - height / 2 > all.Bottom + 400 || aim.Y + middle + height / 2 < all.Top - 400) continue;
            var side = Math.Sign(middle);

            // What is close shines into the air around it.
            if (split > 0.05)
                to.DrawRectangle(Kept(_halos, thread.Line, 0, split, 0.34 * split * veil, Halo), null,
                    new Rect(aim.X + left * near * mark, aim.Y + middle - 2.6 * height, (right - left) * near * mark, 5.2 * height));
            to.DrawRectangle(Kept(_fans, side < 0 ? thread.Line : thread.Line + LineColors.Length, 0, split, veil, Fan), null,
                new Rect(aim.X + left * near * mark, aim.Y + middle - height / 2, (right - left) * near * mark, height));
        }
    }

    private static Color Colour(int line, int color, double split) => Mix(LineColors[line % LineColors.Length], Prism[color], 0.9 * split);

    private static Brush Bar(int line, int color, double split, double light) => Solid(Colour(line, color, split), light);

    /// <summary>The front edge of a thread: its colours side by side, and the light itself in the middle of them.</summary>
    private static Brush Fan(int line, int color, double split, double light)
    {
        if (split <= 0) return Solid(Colour(line, 0, 0), light);
        var stops = new GradientStopCollection { new(With(Colour(line, 0, split), light * (1 - split)), 0) };
        for (var i = 0; i < Prism.Length; i++)
            stops.Add(new(With(Mix(Colour(line, i, split), Colors.White, 0.55 * split * (1 - Math.Abs(i - 2.5) / 2.5)), light), (i + 0.5) / Prism.Length));
        stops.Add(new(With(Colour(line, Prism.Length - 1, split), light * (1 - split)), 1));
        return Frozen(Outwards(stops, line));
    }

    private static Brush Halo(int line, int color, double split, double light)
    {
        var shade = Colour(line, color, 0);
        return Frozen(new LinearGradientBrush([new(With(shade, 0), 0), new(With(shade, 0.35 * light), 0.28), new(With(shade, light), 0.5), new(With(shade, 0.35 * light), 0.72), new(With(shade, 0), 1)], 90));
    }

    /// <summary>Begins at the side away from the middle of the picture: on top for what is above it, and below for the rest.</summary>
    private static LinearGradientBrush Outwards(GradientStopCollection stops, int line)
        => line < LineColors.Length ? new(stops, new Point(0, 0), new Point(0, 1)) : new(stops, new Point(0, 1), new Point(0, 0));

    // Brushes are kept in steps of colour and light, so a picture needs hardly any new ones.
    private static Brush Kept(Dictionary<(int, int, int, int), Brush> kept, int line, int color, double split, double light, Func<int, int, double, double, Brush> make)
    {
        var (apart, step) = ((int)Math.Round(split * 8), (int)Math.Round(Math.Clamp(light, 0, 1) * 24));
        if (!kept.TryGetValue((line, color, apart, step), out var brush)) kept[(line, color, apart, step)] = brush = make(line, color, apart / 8.0, step / 24.0);
        return brush;
    }
}
