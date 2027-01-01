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

    // Windows makes a maximized window a little too large first, so a wall goes from 6 to 7 columns and back at once.
    [Fact]
    public void KeepPlace_ComesBackToTheSamePlaceAfterAnotherNumberOfColumns()
    {
        var seven = PosterGrid.KeepPlace(offset: 420, before: 6, after: 7);

        Assert.Equal(360, seven, precision: 6);
        Assert.Equal(420, PosterGrid.KeepPlace(seven, before: 7, after: 6), precision: 6);
    }

    [Fact]
    public void Rows_KeepOrderAndPutTheRestInTheLastRow()
    {
        var rows = PosterGrid.Rows(Enumerable.Range(0, 7).ToArray(), 3);

        Assert.Equal([3, 3, 1], rows.Select(row => row.Count));
        Assert.Equal(Enumerable.Range(0, 7), rows.SelectMany(row => row));
        Assert.Empty(PosterGrid.Rows(Array.Empty<int>(), 3));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)] // half of it still shows
    [InlineData(3, true)]
    [InlineData(9, true)]
    public void ARowOutOfSightCanTakeItsTime(int row, bool away)
        => Assert.Equal(away, PosterGrid.IsAway(row, rowHeight: 300, offset: 0, viewport: 750));

    [Fact]
    public void ARowInSightIsNeverLeftForLater()
    {
        Assert.True(PosterGrid.IsAway(3, rowHeight: 300, offset: 1200, viewport: 750));
        Assert.False(PosterGrid.IsAway(3, rowHeight: 300, offset: 1100, viewport: 750));
        // Before the first layout nobody knows what is in sight.
        Assert.False(PosterGrid.IsAway(9, rowHeight: 0, offset: 0, viewport: 750));
        Assert.False(PosterGrid.IsAway(9, rowHeight: 300, offset: 0, viewport: 0));
    }
}
