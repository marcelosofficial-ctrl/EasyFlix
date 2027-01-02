using System.Windows;
using System.Windows.Media;
using EasyFlix.Core.Brand;
using static EasyFlix.App.Views.OpeningPaint;

namespace EasyFlix.App.Views;

/// <summary>Draws one moment of the opening. What happens when is decided in <see cref="OpeningScript"/>.</summary>
public sealed class OpeningPicture
{
    private const int Beams = 3;
    private const double HazeLight = 0.3, HazeMs = 160;

    private static readonly Color[] LineColors = [.. Mark.Lines.Select(line => At(Spectrum, line.Index / (Mark.Lines.Count - 1.0)))];
    private static readonly Brush DarkBrush = Solid(Dark);
    private static readonly Color HazeColor = Color.FromRgb(0x6A, 0x5C, 0xF0);

    private readonly Dictionary<(int Line, int Color, int Split, int Light), Brush> _bars = [];
    private readonly Dictionary<(int Line, int Color, int Split, int Light), Brush> _beams = [];
    private readonly Dictionary<(int Line, int Color, int Split, int Light), Brush> _fans = [];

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
        if (dive < HazeMs) to.DrawEllipse(Glow(HazeColor, HazeLight * (1 - dive / HazeMs)), null, aim, mark * 2.6, mark * 2.1);
        DrawThreads(to, all, aim, mark, camera);
    }

    /// <summary>Only the mark, on whatever is behind it.</summary>
    public void DrawStill(DrawingContext to, Size size)
    {
        var (aim, mark) = Place(size);
        foreach (var line in Mark.Lines) to.DrawGeometry(Solid(LineColors[line.Index]), null, Shape(aim, mark, line));
    }

    private static (Point Aim, double Mark) Place(Size size)
        => (new Point(Math.Round(size.Width / 2), Math.Round(size.Height / 2)), 196 * Math.Min(size.Width / 1360, size.Height / 860));

    /// <summary>The lines run in from the left. Each comes as loose colours that join into its own.</summary>
    private void DrawMark(DrawingContext to, Point aim, double mark, double ms)
    {
        to.DrawEllipse(Glow(HazeColor, HazeLight * OpeningScript.Drawn(0, ms / 2)), null, aim, mark * 2.6, mark * 2.1);
        foreach (var line in Mark.Lines)
        {
            var drawn = OpeningScript.Drawn(line.Index, ms);
            if (drawn <= 0) continue;
            var loose = 1 - drawn;
            if (loose > 0.01)
                for (var color = 0; color < Prism.Length; color++)
                {
                    // The colours arrive at different times, so the front of the line is a small rainbow.
                    var end = line.Left + (line.Right - line.Left) * Math.Min(1, drawn + loose * 0.5 * color / Prism.Length);
                    var start = line.Left - 1.1 * loose * (1 + 0.5 * color / Prism.Length);
                    to.DrawRectangle(Kept(_bars, 0, color, 1, 0.55 * drawn, Bar), null, new Rect(aim.X + start * mark, aim.Y + (line.Top + line.Height * color / Prism.Length) * mark, (end - start) * mark, line.Height / Prism.Length * mark));
                }
            var shape = Shape(aim, mark, line);
            to.PushClip(new RectangleGeometry(new Rect(aim.X + line.Left * mark, aim.Y - mark, (Mark.Tip - line.Left) * mark * drawn, 2 * mark)));
            to.DrawGeometry(Kept(_bars, line.Index, 0, 0, drawn, Bar), null, shape);
            if (OpeningScript.Shine(line.Index, ms) is > 0 and var shine) to.DrawGeometry(Solid(Colors.White, 0.45 * shine), null, shape);
            to.Pop();
        }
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
    /// Every thread is the front edge of beams that reach back into the picture. The camera flies between them, and
    /// what comes close is taken apart into its colours: narrow where the light goes in, wide where it comes out.
    /// What has come very close is thin like a veil, so it never covers the library.
    /// </summary>
    private void DrawThreads(DrawingContext to, Rect all, Point aim, double mark, double camera)
    {
        var apart = Math.Min(1, camera / 0.5);
        var index = 0;
        foreach (var thread in Mark.Threads.OrderByDescending(thread => thread.Depth))
        {
            index++;
            if (OpeningScript.Near(thread.Depth, camera) is not { } near) continue;
            var veil = Math.Clamp(1 - Math.Log(near / 2.5) / Math.Log(14), 0, 1);
            if (veil <= 0) continue;
            var split = OpeningScript.Split(near);
            // Far away nobody can tell six colours from three.
            var colors = split < 0.05 ? 1 : split < 0.6 ? Prism.Length / 2 : Prism.Length;
            var back = (1 + thread.Depth) / (1 + thread.Depth + 0.9 * apart - camera);
            var (left, right) = (thread.Left - 0.25 * apart * Mark.Scatter(thread.Line + 40), thread.Right + 0.5 * apart * Mark.Scatter(thread.Line * 7 + 60));
            var height = thread.Height * near * mark * (1 - 0.45 * apart) * (1 + 2.6 * split);
            var middle = (thread.Top + thread.Height / 2) * near * mark;
            if (aim.Y + middle - height / 2 > all.Bottom + 400 || aim.Y + middle + height / 2 < all.Top - 400) continue;
            var side = Math.Sign(middle);

            for (var color = 0; color < colors && apart > 0.05 && index % 2 == 0; color++)
            {
                // Red is bent least and stays outside.
                var bent = 0.5 - (color + 0.5) / colors;
                var (front, far) = (aim.Y + middle + side * height * bent, aim.Y + (thread.Top + thread.Height / 2) * back * mark);
                var beams = new StreamGeometry();
                using (var path = beams.Open())
                    for (var beam = 0; beam < Beams; beam++)
                    {
                        var place = left + (right - left) * (beam + 0.6 * Mark.Scatter(thread.Line * 5 + beam + index)) / Beams;
                        var wide = (right - left) * (0.1 + 0.3 * Mark.Scatter(thread.Line * 3 + beam * 7)) / Beams;
                        var step = wide * (1 + 2.2 * split) / colors;
                        var from = place + (place < 0 ? -1 : 1) * step * (colors - 1 - 2 * color) / 2;
                        path.BeginFigure(new Point(aim.X + (from - step / 2) * near * mark, front), true, true);
                        path.PolyLineTo([new Point(aim.X + (from + step / 2) * near * mark, front), new Point(aim.X + (place + wide / 3) * back * mark, far), new Point(aim.X + (place - wide / 3) * back * mark, far)], false, false);
                    }
                to.DrawGeometry(Kept(_beams, side < 0 ? thread.Line : thread.Line + LineColors.Length, color * (Prism.Length / colors), split, veil * apart, Beam), null, Frozen(beams));
            }
            to.DrawRectangle(Kept(_fans, side < 0 ? thread.Line : thread.Line + LineColors.Length, 0, split, veil, Fan), null,
                new Rect(aim.X + left * near * mark, aim.Y + middle - height / 2, (right - left) * near * mark, height));
        }
    }

    /// <summary>A line of the mark with its slanted end, and the tip on the middle one.</summary>
    private static StreamGeometry Shape(Point aim, double mark, MarkLine line)
    {
        var (top, bottom) = (line.Top, line.Top + line.Height);
        Point Place(double x, double y) => new(aim.X + x * mark, aim.Y + y * mark);
        Point End(double y) => Place(line.IsArm ? Mark.Edge(y) : Mark.Spine, y);
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(Place(line.Left, top), true, true);
            path.LineTo(End(top), false, false);
            if (top < 0 && bottom > 0) path.LineTo(End(0), false, false);
            path.PolyLineTo([End(bottom), Place(line.Left, bottom)], false, false);
        }
        return Frozen(shape);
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

    private static Brush Beam(int line, int color, double split, double light)
    {
        var shade = Colour(line, color, split);
        return Frozen(Outwards([new(With(shade, 0.55 * light), 0), new(With(shade, 0), 1)], line));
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
