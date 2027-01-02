using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class LibraryViewTests
{
    private static readonly CatalogTitleSummary[] Titles =
    [
        Title("amelie", "Amélie", MediaKind.Movie, "2001", day: 1),
        Title("harbor", "Harbor Lights", MediaKind.TvShow, null, day: 3),
        Title("paper", "Paper Moons", MediaKind.Movie, "2019", day: 2, CatalogAvailability.Offline),
        Title("silver", "Silver Tide", MediaKind.Anime, "2023", day: 2, CatalogAvailability.Missing)
    ];

    [Fact]
    public void Arrange_KeepsTheGivenTitleOrder()
        => Assert.Equal(["amelie", "harbor", "paper", "silver"], Ids());

    [Fact]
    public void Arrange_ShowsOnlyOneKindOrOnlyFavorites()
    {
        Assert.Equal(["amelie", "paper"], Ids(kind: MediaKind.Movie));
        Assert.Equal(["harbor"], Ids(only: new HashSet<string> { "harbor", "gone" }));
    }

    [Fact]
    public void Arrange_SplitsReadyFromNotConnected()
    {
        Assert.Equal(["amelie", "harbor"], Ids(show: LibraryShow.Ready));
        Assert.Equal(["paper", "silver"], Ids(show: LibraryShow.NotConnected));
    }

    [Fact]
    public void Arrange_SortsNewestFirstAndPutsUnknownYearsLast()
    {
        Assert.Equal(["silver", "paper", "amelie", "harbor"], Ids(sort: LibrarySort.Newest));
        Assert.Equal(["harbor", "silver", "paper", "amelie"], Ids(sort: LibrarySort.RecentlyAdded));
    }

    [Theory]
    [InlineData("amelie", "amelie")]
    [InlineData("  LIGHTS harbor ", "harbor")]
    [InlineData("anime 2023", "silver")]
    [InlineData("nothing here", null)]
    public void Arrange_FindsWordsInAnyOrderWithoutAccents(string query, string? expected)
        => Assert.Equal(expected is null ? [] : [expected], Ids(query: query));

    [Fact]
    public void SameTitles_IgnoresTheTimeOfTheLastFolderCheck()
    {
        var checkedAgain = Titles.Select(title => title with { UpdatedUtc = DateTimeOffset.UtcNow }).ToArray();

        Assert.True(LibraryView.SameTitles(Titles, checkedAgain));
        Assert.False(LibraryView.SameTitles(Titles, Titles[..3]));
        Assert.False(LibraryView.SameTitles(Titles, [Titles[0] with { ArtworkPath = "new.jpg" }, .. Titles[1..]]));
    }

    [Fact]
    public void CountTitles_CountsASeriesOnceHoweverManySeasonsItHas()
    {
        MediaItem[] items =
        [
            Item("Harbor Lights S01", "Harbor Lights", MediaKind.TvShow),
            Item("Harbor Lights S02", "harbor lights", MediaKind.TvShow),
            Item("Night Bus", "", MediaKind.TvShow),
            Item("Paper Moons", "", MediaKind.Movie)
        ];

        Assert.Equal(2, LibraryView.CountTitles(items, MediaKind.TvShow));
        Assert.Equal(1, LibraryView.CountTitles(items, MediaKind.Movie));
        Assert.Equal(0, LibraryView.CountTitles(items, MediaKind.Anime));
    }

    [Fact]
    public void Featured_PrefersUnwatchedTitlesThatCanFillTheScreen()
    {
        CatalogTitleSummary[] titles =
        [
            Art("bare", null, null, ""), Art("poster", "p.jpg", null, "Words"), Art("wide", "p.jpg", "b.jpg", "Words"),
            Art("seen", "p.jpg", "b.jpg", "Words"), Art("VID_20240715_142530", "p.jpg", null, "Words"), Art("away", "p.jpg", "b.jpg", "Words") with { Availability = CatalogAvailability.Offline }
        ];

        var picks = LibraryView.Featured(titles, new HashSet<string> { "seen" }, new DateOnly(2026, 12, 29), 5);

        Assert.Equal(["wide", "poster", "bare", "seen", "VID_20240715_142530"], picks.Select(title => title.Id));
    }

    [Fact]
    public void Featured_StaysTheSameAllDayAndChangesOverDays()
    {
        var titles = Enumerable.Range(0, 40).Select(n => Art($"t{n}", "p.jpg", "b.jpg", "Words")).ToArray();
        string Pick(int day) => string.Join(' ', LibraryView.Featured(titles, new HashSet<string>(), new DateOnly(2026, 12, day), 5).Select(title => title.Id));

        Assert.Equal(Pick(1), Pick(1));
        Assert.Equal(5, Pick(1).Split(' ').Length);
        Assert.True(Enumerable.Range(1, 7).Select(Pick).Distinct().Count() > 5);
    }

    private static CatalogTitleSummary Art(string id, string? poster, string? wide, string description)
        => new(id, MediaKind.Movie, id, "2020", description, "", poster, wide, CatalogAvailability.Online, 0, 0, default);

    private static IEnumerable<string> Ids(
        MediaKind? kind = null,
        IReadOnlySet<string>? only = null,
        LibraryShow show = LibraryShow.Everything,
        LibrarySort sort = LibrarySort.Title,
        string? query = null)
        => LibraryView.Arrange(Titles, kind, only, show, sort, query).Select(title => title.Id);

    private static CatalogTitleSummary Title(
        string id, string name, MediaKind kind, string? year, int day, CatalogAvailability availability = CatalogAvailability.Online)
        => new(id, kind, name, year, "", "1080p", null, null, availability, 0, 0, default)
        {
            AddedUtc = new DateTimeOffset(2026, 1, day, 0, 0, 0, TimeSpan.Zero),
            NewestFileUtc = new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero).AddYears(id == "silver" ? 1 : 0)
        };

    private static MediaItem Item(string name, string series, MediaKind kind) => new()
    {
        SourcePath = @"D:\" + name, SourceRoot = @"D:\", OriginalName = name, Quality = "1080p",
        SeriesTitle = series, Kind = kind, SuggestedName = name
    };
}
