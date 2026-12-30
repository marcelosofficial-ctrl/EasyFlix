using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class EpisodeRangesTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(150)]
    public void Split_KeepsAnOrdinarySeasonWhole(int count)
        => Assert.Equal(count, Assert.Single(EpisodeRanges.Split(Episodes(1, count), number => number)).Items.Count);

    [Fact]
    public void Split_MakesHundredsOfALongSeason()
    {
        var parts = EpisodeRanges.Split(Episodes(1, 1015), number => number);

        Assert.Equal(["1 to 100", "101 to 200"], parts.Take(2).Select(part => part.Range));
        Assert.Equal("1001 to 1015", parts[^1].Range);
        Assert.Equal(Episodes(1, 1015), parts.SelectMany(part => part.Items));
    }

    [Fact]
    public void Split_UsesTheRealEpisodeNumbers()
        => Assert.Equal("517 to 616", EpisodeRanges.Split(Episodes(517, 300), number => number)[0].Range);

    [Fact]
    public void Split_CountsWhenEpisodesHaveNoNumber()
        => Assert.Equal(["1 to 100", "101 to 160"], EpisodeRanges.Split(Episodes(1, 160), _ => null).Select(part => part.Range));

    private static int[] Episodes(int first, int count) => [.. Enumerable.Range(first, count)];
}
