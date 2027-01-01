namespace EasyFlix.Core.Services;

/// <summary>Splits a poster wall into rows, so the list only has to draw the rows on screen.</summary>
public static class PosterGrid
{
    public static (int Columns, double Gap) Fit(double width, double card = 168, double minGap = 14)
    {
        if (!double.IsFinite(width) || width < card * 2 + minGap)
            return (1, 0);

        var columns = (int)((width + minGap) / (card + minGap));
        return (columns, (width - columns * card) / (columns - 1));
    }

    /// <summary>Where to scroll so the same titles stay in view when the number of columns changes. Rounding to rows would lose the place.</summary>
    public static double KeepPlace(double offset, int before, int after) => offset * before / after;

    /// <summary>True for a row that is made in advance, above or below what the list shows.</summary>
    public static bool IsAway(int row, double rowHeight, double offset, double viewport)
        => rowHeight > 0 && viewport > 0 && ((row + 1) * rowHeight <= offset || row * rowHeight >= offset + viewport);

    public static IReadOnlyList<IReadOnlyList<T>> Rows<T>(IReadOnlyList<T> items, int columns)
        => items.Chunk(Math.Max(1, columns)).ToArray();
}
