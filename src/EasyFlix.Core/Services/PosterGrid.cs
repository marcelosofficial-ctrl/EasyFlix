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

    public static IReadOnlyList<IReadOnlyList<T>> Rows<T>(IReadOnlyList<T> items, int columns)
        => items.Chunk(Math.Max(1, columns)).ToArray();
}
