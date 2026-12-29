using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class PosterGridTests
{
    [Fact]
    public void Fit_PutsTheLeftoverWidthIntoTheGaps()
    {
        var (columns, gap) = PosterGrid.Fit(1080);

        Assert.Equal(6, columns);
        Assert.Equal(1080, columns * 168 + (columns - 1) * gap, 3);
    }

    [Theory]
    [InlineData(100, 1)]
    [InlineData(0, 1)]
    [InlineData(double.NaN, 1)]
    [InlineData(double.PositiveInfinity, 1)]
    [InlineData(168, 1)]
    [InlineData(350, 2)]
    [InlineData(349, 1)]
    public void Fit_NeverReturnsLessThanOneColumn(double width, int columns)
    {
        var fit = PosterGrid.Fit(width);

        Assert.Equal(columns, fit.Columns);
        Assert.True(fit.Gap >= 0);
    }

    [Fact]
    public void Rows_KeepOrderAndPutTheRestInTheLastRow()
    {
        var rows = PosterGrid.Rows(Enumerable.Range(0, 7).ToArray(), 3);

        Assert.Equal([3, 3, 1], rows.Select(row => row.Count));
        Assert.Equal(Enumerable.Range(0, 7), rows.SelectMany(row => row));
        Assert.Empty(PosterGrid.Rows(Array.Empty<int>(), 3));
    }
}
