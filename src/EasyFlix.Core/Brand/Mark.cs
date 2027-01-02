namespace EasyFlix.Core.Brand;

/// <param name="Right">Where the line ends at its middle. The slanted end runs along <see cref="Mark.Edge"/>.</param>
public sealed record MarkLine(int Index, double Top, double Height, double Left, double Right, bool IsArm);

/// <summary>A part of a line, at a depth of its own. Seen from the front all of them together are the mark.</summary>
public sealed record MarkThread(int Line, double Top, double Height, double Left, double Right, double Depth);

public readonly record struct MarkRow(double Top, double Height, double Left, double Right);

/// <summary>
/// The EasyFlix mark: an E of eleven lines whose arms end on a play. Its height is 1, and 0,0 is the place the opening
/// flies into. Construction: docs/design/logo/README.md.
/// </summary>
public static class Mark
{
    public const double Left = -0.40;
    public const double Spine = Left + 0.25;
    public const double Tip = Spine + 0.80;

    private const int Count = 11;
    private const double Line = 0.72;
    private const double Step = 1 / (Count - 1 + Line);
    private const int ThreadsPerLine = 6;
    private const double Deepest = 2.3;
    private const int Rows = 44;

    /// <summary>The play button of glass around the lines is this triangle, grown by <see cref="Glass"/> so its corners are round.</summary>
    public static IReadOnlyList<(double X, double Y)> Corners { get; } = [(-0.22, -0.436), (0.50, 0), (-0.22, 0.436)];

    public const double Glass = 0.18;

    public static IReadOnlyList<MarkLine> Lines { get; } = [.. Enumerable.Range(0, Count).Select(i =>
    {
        var (top, height, arm) = (i * Step - 0.5, Step * Line, i % 4 != 3);
        return new MarkLine(i, top, height, Left, arm ? Edge(top + height / 2) : Spine, arm);
    })];

    public static IReadOnlyList<MarkThread> Threads { get; } = [.. Lines.SelectMany(line => Enumerable.Range(0, ThreadsPerLine).Select(part =>
    {
        var height = line.Height / ThreadsPerLine;
        var top = line.Top + part * height;
        // More of them in front than far away.
        var depth = Deepest * Math.Pow(Scatter(line.Index * ThreadsPerLine + part), 1.4);
        return new MarkThread(line.Index, top, height, line.Left, line.IsArm ? Edge(top + height / 2) : Spine, depth);
    }))];

    /// <summary>The side of the play at this height.</summary>
    public static double Edge(double y) => Spine + (Tip - Spine) * Math.Max(0, 1 - Math.Abs(y) / 0.5);

    /// <summary>
    /// The hole in the dark through which the library is seen. It begins as the outline of the mark. Its rows run out
    /// to the sides at different speeds, so its edge is made of lines too.
    /// </summary>
    public static IEnumerable<MarkRow> Opening(double near, double ms)
    {
        var loose = Math.Min(1, ms / 90);
        for (var i = 0; i < Rows; i++)
        {
            var (top, height) = ((double)i / Rows - 0.5, 1.0 / Rows);
            var (left, right) = (Left * (1 + loose * 1.6 * Scatter(i + 200)), Edge(top + height / 2));
            yield return new MarkRow(top * near, height * near, left * near, (right + loose * 0.9 * Scatter(i + 300)) * near);
        }
    }

    /// <summary>Evenly spread numbers from 0 to 1 that look random and are the same on every start.</summary>
    public static double Scatter(int i) => i * 0.6180339887498949 % 1;
}
