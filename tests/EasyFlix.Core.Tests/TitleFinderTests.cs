using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

/// <summary>Pictures come by themselves, once, and never over something the user chose.</summary>
public sealed class TitleFinderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("easyflix-finder-").FullName;
    private readonly FakeInternet _internet = new();
    private readonly CatalogStore _catalog;
    private readonly List<string> _saved = [];
    private string? _key = "test";
    private bool _picturesBroken;
    private string? _pictures;

    public TitleFinderTests() => _catalog = new CatalogStore(Path.Combine(_folder, "catalog.db"));

    [Fact]
    public async Task ASureTitleGetsPictureTextAndTheRightSpelling()
    {
        _internet.Movies = [FakeInternet.Movie(693134, "Dune: Part Two", 2024, 7000)];
        await AddAsync("Dune Part Two (2024).mkv");

        Assert.Equal(new LookupResult(1, 1, 0, 0), await FindAsync());

        await ScanAsync(); // a folder check must not undo the spelling
        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Equal(("Dune: Part Two", "2024", "About it."), (title.DisplayTitle, title.Year, title.Description));
        Assert.Equal("https://image.tmdb.org/t/p/w780/p693134.jpg", title.ArtworkPath);
    }

    [Fact]
    public async Task ATitleIsAskedOnlyOnceAMonth()
    {
        await AddAsync("Nobody Knows This (2020).mkv");
        await FindAsync();
        var asked = _internet.Asked.Count;
        Assert.NotEqual(0, asked);

        Assert.Equal(0, (await FindAsync()).Tried);
        Assert.Equal(asked, _internet.Asked.Count);
        Assert.Equal(1, (await FindAsync(again: true)).Tried);
        Assert.Equal(1, (await FindAsync(now: DateTimeOffset.UtcNow.AddDays(31))).Tried);
    }

    [Fact]
    public async Task AFilmIsAskedAgainOnceThereIsAKey()
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        await AddAsync("Dune (1984).mkv");
        _key = null;
        Assert.Equal(0, (await FindAsync()).Updated);

        _key = "test";
        Assert.Equal(1, (await FindAsync()).Updated);
    }

    [Fact]
    public async Task AHomeVideoKeepsAPictureOfItselfAndNeverLosesOneTheUserChose()
    {
        await AddAsync("VID_20240715_142530.mp4");
        var id = Assert.Single(await _catalog.LoadTitleSummariesAsync()).Id;
        var store = new CatalogMetadataStore(_catalog);

        await store.SaveFrameAsync(id, @"C:\artwork\one-frame.jpg");
        Assert.True(Assert.Single(await _catalog.LoadTitleSummariesAsync()).IsPhoto);

        await store.SaveFrameAsync(id, @"C:\artwork\two-frame.jpg");
        Assert.Equal(@"C:\artwork\one-frame.jpg", Assert.Single(await _catalog.LoadTitleSummariesAsync()).ArtworkPath);
    }

    [Fact]
    public async Task HomeVideosAreNeverSent()
    {
        await AddAsync("VID_20240715_142530.mp4");
        Assert.Equal(0, (await FindAsync(again: true)).Tried);
        Assert.Empty(_internet.Asked);
    }

    [Fact]
    public async Task FolderNamesOfThePersonAreNotSent()
    {
        await AddAsync(@"Anna private\Old phone\Dune (1984).mkv");
        await FindAsync();
        Assert.NotEmpty(_internet.Asked);
        Assert.All(_internet.Asked, asked => Assert.DoesNotContain("private", asked));
        Assert.All(_internet.Asked, asked => Assert.DoesNotContain("phone", asked));
    }

    [Fact]
    public async Task AnUnsureTitleWaitsForAnAnswer()
    {
        _internet.Movies = [FakeInternet.Movie(438631, "Dune", 2021, 12000), FakeInternet.Movie(841, "Dune", 1984, 3000)];
        await AddAsync(@"Movies\Dune.mkv");
        var finder = Finder();

        Assert.Equal(new LookupResult(1, 0, 1, 0), await FindAsync());
        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Null(title.ArtworkPath);
        Assert.Equal([title.Id], await finder.UnsureTitlesAsync());

        var choices = await finder.ChoicesAsync(title.Id);
        Assert.Equal(["2021", "1984"], choices.Select(choice => choice.Year));
        await finder.ChooseAsync(title.Id, choices[1]);

        await ScanAsync();
        title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Equal(("1984", "https://image.tmdb.org/t/p/w780/p841.jpg"), (title.Year, title.ArtworkPath));
        Assert.Empty(await finder.UnsureTitlesAsync());
        Assert.Empty(await finder.ChoicesAsync(title.Id));
        Assert.Equal(0, (await FindAsync(again: true, now: DateTimeOffset.UtcNow.AddYears(1))).Tried);
    }

    [Fact]
    public async Task NoneOfTheseIsNotAskedAgain()
    {
        _internet.Movies = [FakeInternet.Movie(438631, "Dune", 2021, 12000), FakeInternet.Movie(841, "Dune", 1984, 3000)];
        await AddAsync(@"Movies\Dune.mkv");
        await FindAsync();
        var id = Assert.Single(await _catalog.LoadTitleSummariesAsync()).Id;

        await Finder().NoneOfTheseAsync(id);

        Assert.Empty(await Finder().UnsureTitlesAsync());
        Assert.Equal(0, (await FindAsync(again: true, now: DateTimeOffset.UtcNow.AddYears(1))).Tried);
    }

    [Fact]
    public async Task AChosenTitleCanBeChangedToAnotherOne()
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        await AddAsync("Dune (1984).mkv");
        await FindAsync();
        var id = Assert.Single(await _catalog.LoadTitleSummariesAsync()).Id;
        _internet.Movies = [FakeInternet.Movie(11, "Jodorowsky's Dune", 2014, 300)];

        var found = Assert.Single(await Finder().SearchAsync(MediaKind.Movie, "Jodorowsky"));
        await Finder().ChooseAsync(id, found);

        await ScanAsync();
        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Equal((id, "Jodorowsky's Dune", "2014", "https://image.tmdb.org/t/p/w780/p11.jpg"), (title.Id, title.DisplayTitle, title.Year, title.ArtworkPath));
    }

    [Fact]
    public async Task APictureThatCouldNotBeLoadedIsTriedAgain()
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        await AddAsync("Dune (1984).mkv");
        _picturesBroken = true;
        Assert.Equal(new LookupResult(1, 0, 0, 1), await FindAsync());

        _picturesBroken = false;
        Assert.Equal(1, (await FindAsync()).Updated);
    }

    [Fact]
    public async Task WithoutInternetItStopsSoonAndForgetsNothing()
    {
        await AddAsync([.. Enumerable.Range(1, 40).Select(number => $"Film {(char)('A' + number % 26)}{number * 7} ({1950 + number}).mkv")]);
        _internet.Broken = true;

        var result = await FindAsync();

        Assert.Equal(0, result.Updated);
        Assert.InRange(result.Tried, 1, 12);
        Assert.Equal(result.Tried, result.Failed);
        _internet.Broken = false;
        Assert.Equal(40, (await FindAsync()).Tried);
    }

    [Fact]
    public async Task APictureThatWasOnlyGuessedIsReplacedByTheRightOne()
    {
        // 1.4.0 took the film of another year when the name was the same.
        await AddAsync("Dune (1984).mkv");
        var id = Assert.Single(await _catalog.LoadTitleSummariesAsync()).Id;
        await new CatalogMetadataStore(_catalog).ApplyAsync(new(id, "1984", "The other film.", "wrong.png", "TMDB", "438631", "https://example.invalid", null, .85, "wrong-wide.png"));
        Assert.Equal(1, (await FindAsync(again: true)).Tried);
        Assert.Equal("wrong.png", Assert.Single(await _catalog.LoadTitleSummariesAsync()).ArtworkPath);

        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        Assert.Equal(1, (await FindAsync(again: true)).Updated);

        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Equal(("About it.", "https://image.tmdb.org/t/p/w780/p841.jpg", null), (title.Description, title.ArtworkPath, title.BackdropPath));
    }

    [Fact]
    public async Task APictureOfTheUserStays()
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        await AddAsync("Dune (1984).mkv");
        await ExecuteAsync("UPDATE MediaTitle SET ArtworkPath = 'mine.png';");

        await FindAsync();

        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Equal(("mine.png", "About it."), (title.ArtworkPath, title.Description));
        Assert.Empty(_saved);
    }

    [Fact]
    public async Task AShowThatTurnsOutToBeAnimeStaysAnime()
    {
        _internet.Shows = "[" + FakeInternet.Show(48945, "Cyberpunk: Edgerunners", 2022, 98, "Anime") + "]";
        _internet.Anime = FakeInternet.AnimeList(FakeInternet.Series(120377, "Cyberpunk: Edgerunners", 2022, 424954));
        await AddAsync("Cyberpunk Edgerunners S01E01.mkv", "Cyberpunk Edgerunners S02 Season 2 1080p WEBRip x265.mkv");
        Assert.Equal(MediaKind.TvShow, Assert.Single(await _catalog.LoadTitleSummariesAsync()).Kind);

        Assert.Equal(1, (await FindAsync()).Updated);

        await ScanAsync();
        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Equal((MediaKind.Anime, "Cyberpunk: Edgerunners"), (title.Kind, title.DisplayTitle));
        Assert.Equal([1, 2], (await _catalog.LoadTitleDetailsAsync(title.Id))!.Seasons.Select(season => season.SeasonNumber));
    }

    [Fact]
    public async Task OneShowUnderTwoNamesBecomesOneCard()
    {
        // "Shingeki no Kyojin" is the Japanese name of "Attack on Titan".
        _internet.Anime = FakeInternet.AnimeList(FakeInternet.Series(16498, "Attack on Titan", 2013, 950000, other: "Shingeki no Kyojin"));
        await AddAsync("[SubsPlease] Shingeki no Kyojin - 01 (1080p).mkv", @"Anime\Attack on Titan S02E01.mkv", @"Anime\Attack on Titan S02E02.mkv");
        var before = await _catalog.LoadTitleSummariesAsync();
        Assert.Equal(2, before.Count);
        var japanese = before.Single(title => title.DisplayTitle.StartsWith("Shingeki"));
        await _catalog.SetTitleFavoriteAsync(japanese.Id, true);

        Assert.True((await FindAsync()).NeedsCheck);

        await ScanAsync();
        await ScanAsync(); // and it stays one
        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        Assert.Equal([1, 2], (await _catalog.LoadTitleDetailsAsync(title.Id))!.Seasons.Select(season => season.SeasonNumber));
        Assert.Contains(title.Id, await _catalog.LoadFavoriteTitleIdsAsync());
        Assert.False((await FindAsync(again: true)).NeedsCheck);
    }

    [Fact]
    public async Task APictureFileThatIsGoneIsLoadedAgainEvenForAChosenTitle()
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000)];
        await AddAsync("Dune (1984).mkv");
        _pictures = Path.Combine(_folder, "artwork");
        await FindAsync();
        var title = Assert.Single(await _catalog.LoadTitleSummariesAsync());
        await Finder().ChooseAsync(title.Id, (await Finder().SearchAsync(MediaKind.Movie, "Dune"))[0]);
        Assert.Equal(0, (await FindAsync()).Updated);
        Assert.True(File.Exists(title.ArtworkPath));

        File.Delete(title.ArtworkPath!);
        var asked = _internet.Asked.Count;
        Assert.Equal(1, (await FindAsync()).Updated);

        Assert.True(File.Exists(Assert.Single(await _catalog.LoadTitleSummariesAsync()).ArtworkPath));
        Assert.Equal(asked, _internet.Asked.Count); // its address is known, so nothing is looked up
    }

    [Theory]
    [InlineData("Dune (1984).mkv", "TMDB")]
    [InlineData(@"Breaking Bad\Breaking Bad S01E01.mkv", "TVmaze")]
    [InlineData(@"Cowboy Bebop\Cowboy Bebop S01E01.mkv", "AniList")]
    public async Task ARatingIsKeptOnThisPc(string file, string source)
    {
        HasRatings("8.4", "84");
        await AddAsync(file);
        await FindAsync();
        Assert.DoesNotContain(_internet.Asked, asked => asked.Contains("/shows/") || asked.Contains("/3/movie/") || asked.Contains("Media(id")); // it came with the first answer

        _internet.Broken = true;
        var title = Assert.Single(await new CatalogStore(_catalog.DatabasePath).LoadTitleSummariesAsync());
        Assert.Equal((8.4, source, $"\u2605 8.4 on {source}"), (title.Rating, title.RatingSource, title.RatingText));
        Assert.Equal(8.4, (await _catalog.LoadTitleDetailsAsync(title.Id))!.Title.Rating);
    }

    [Theory]
    [InlineData("Dune (1984).mkv", """{"vote_average":8.4,"vote_count":3000}""", "https://api.themoviedb.org/3/movie/841?")]
    [InlineData(@"Breaking Bad\Breaking Bad S01E01.mkv", """{"rating":{"average":8.4}}""", "https://api.tvmaze.com/shows/169")]
    [InlineData(@"Cowboy Bebop\Cowboy Bebop S01E01.mkv", """{"data":{"Media":{"averageScore":84}}}""", "https://graphql.anilist.co/")]
    public async Task ALibraryFromAnOlderVersionGetsItsRatingsOnce(string file, string answer, string address)
    {
        HasRatings("null", "null");
        await AddAsync(file);
        await FindAsync();
        var id = Assert.Single(await _catalog.LoadTitleSummariesAsync()).Id;
        await ExecuteAsync("DELETE FROM Rating;");
        (_internet.One, var asked) = (answer, _internet.Asked.Count);

        Assert.Equal(1, (await FindAsync()).Rated);

        Assert.StartsWith(address, Assert.Single(_internet.Asked.Skip(asked)));
        Assert.Equal(8.4, Assert.Single(await _catalog.LoadTitleSummariesAsync()).Rating);
        Assert.Equal(0, (await FindAsync()).Rated);
        Assert.Equal(asked + 1, _internet.Asked.Count);
        Assert.Equal(id, Assert.Single(await _catalog.LoadTitleSummariesAsync()).Id);
    }

    [Fact]
    public async Task ARatingIsReadAgainAfterAMonthAndStaysWithoutInternet()
    {
        HasRatings("8.4", "84");
        await AddAsync("Dune (1984).mkv");
        await FindAsync();

        _internet.Broken = true;
        Assert.Equal(0, (await FindAsync(now: DateTimeOffset.UtcNow.AddDays(31))).Rated);
        Assert.Equal(8.4, Assert.Single(await _catalog.LoadTitleSummariesAsync()).Rating);

        (_internet.Broken, _internet.One) = (false, """{"vote_average":7.9,"vote_count":3100}""");
        Assert.Equal(1, (await FindAsync(now: DateTimeOffset.UtcNow.AddDays(31))).Rated);
        Assert.Equal(7.9, Assert.Single(await _catalog.LoadTitleSummariesAsync()).Rating);
    }

    [Fact]
    public async Task AHandfulOfVotesIsNoRating()
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3, "10")];
        _internet.One = """{"vote_average":10,"vote_count":3}""";
        await AddAsync("Dune (1984).mkv");
        await FindAsync();
        Assert.Null(Assert.Single(await _catalog.LoadTitleSummariesAsync()).RatingText);

        var asked = _internet.Asked.Count;
        await FindAsync();
        Assert.Equal(asked, _internet.Asked.Count); // "none" is an answer too
    }

    [Fact]
    public async Task AnotherTitleBringsItsOwnRating()
    {
        HasRatings("8.4", "84");
        await AddAsync("Dune (1984).mkv");
        await FindAsync();
        var id = Assert.Single(await _catalog.LoadTitleSummariesAsync()).Id;
        _internet.Movies = [FakeInternet.Movie(11, "Jodorowsky's Dune", 2014, 300, "7.7")];

        await Finder().ChooseAsync(id, Assert.Single(await Finder().SearchAsync(MediaKind.Movie, "Jodorowsky")));
        Assert.Equal(7.7, Assert.Single(await _catalog.LoadTitleSummariesAsync()).Rating);
    }

    [Fact]
    public async Task WithoutAKeyNoFilmRatingIsAskedFor()
    {
        HasRatings("null", "null");
        await AddAsync("Dune (1984).mkv");
        await FindAsync();
        await ExecuteAsync("DELETE FROM Rating;");
        (_key, var asked) = (null, _internet.Asked.Count);
        await FindAsync();
        Assert.Equal(asked, _internet.Asked.Count);

        (_key, _internet.One) = ("test", """{"vote_average":8.4,"vote_count":3000}""");
        Assert.Equal(1, (await FindAsync()).Rated);
    }

    private void HasRatings(string outOfTen, string outOfHundred)
    {
        _internet.Movies = [FakeInternet.Movie(841, "Dune", 1984, 3000, outOfTen)];
        _internet.Shows = $"[{FakeInternet.Show(169, "Breaking Bad", 2008, 99, rating: outOfTen)}]";
        _internet.Anime = FakeInternet.AnimeList(FakeInternet.Series(1, "Cowboy Bebop", 1998, 90000, score: outOfHundred));
    }

    private TitleFinder Finder() => new(_catalog, new OnlineTitles(new HttpClient(_internet), () => _key) { Pause = TimeSpan.Zero }, SaveAsync);

    private async Task<LookupResult> FindAsync(bool again = false, DateTimeOffset? now = null)
        => await Finder().FindAsync(await _catalog.LoadTitleSummariesAsync(), again, now: now);

    private Task<string?> SaveAsync(string titleId, string? role, Uri? picture, CancellationToken cancellationToken)
    {
        if (picture is null) return Task.FromResult<string?>(null);
        if (_picturesBroken) throw new HttpRequestException("Gone.");
        _saved.Add(picture.ToString());
        if (_pictures is not null)
        {
            var file = Path.Combine(Directory.CreateDirectory(_pictures).FullName, Path.GetFileName(picture.LocalPath));
            File.WriteAllBytes(file, [1]);
            return Task.FromResult<string?>(file);
        }
        return Task.FromResult<string?>(picture.ToString());
    }

    private async Task AddAsync(params string[] names)
    {
        foreach (var name in names)
        {
            var path = Path.Combine(_folder, "media", name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, [1]);
        }
        await ScanAsync();
    }

    private async Task ScanAsync()
    {
        var root = Path.Combine(_folder, "media");
        var items = await new MediaScanner().ScanAsync(new ScanOptions([root], [], _folder));
        await _catalog.ReplaceOnlineRootAsync(new CatalogSnapshotBuilder().BuildRoot(root, items));
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={_catalog.DatabasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
    }
}
