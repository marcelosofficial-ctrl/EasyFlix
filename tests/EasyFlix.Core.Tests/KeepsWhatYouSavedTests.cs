using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Xunit;

namespace EasyFlix.Core.Tests;

/// <summary>Favorites, pictures and places stay when a title gets a better name or a file moves.</summary>
public sealed class KeepsWhatYouSavedTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "EasyFlixKeeps-" + Guid.NewGuid().ToString("N"));
    private readonly string _films;
    private readonly CatalogStore _store;
    private readonly CatalogMetadataStore _metadata;

    public KeepsWhatYouSavedTests()
    {
        _films = Directory.CreateDirectory(Path.Combine(_temp, "Films")).FullName;
        _store = new CatalogStore(Path.Combine(_temp, "catalog", "easyflix.db"));
        _metadata = new CatalogMetadataStore(_store);
    }

    [Fact]
    public async Task ABetterNameKeepsFavoritePicturesAndPlace()
    {
        var file = Touch("Blade.Runner.1982.Final.Cut.1080p.mkv", 10);
        var old = await SaveAsReadBefore("Blade Runner Final Cut", "1982", file);
        await _store.SetTitleFavoriteAsync(old, true);
        await _store.SavePlaybackProgressAsync(CatalogIdentity.FileId(file), 1200, 7000);
        await _metadata.ApplyAsync(Found(old, "1982") with { Provider = "own", ArtworkPath = @"C:\art\own.jpg" });
        await MakeMatchesManual();

        await CheckFolders();

        var title = Assert.Single(await _store.LoadTitleSummariesAsync());
        Assert.Equal("Blade Runner", title.DisplayTitle);
        Assert.Contains(title.Id, await _store.LoadFavoriteTitleIdsAsync());
        Assert.Equal(@"C:\art\own.jpg", title.ArtworkPath);
        Assert.Equal("About the film.", title.Description);
        Assert.Equal(1200, (await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(file)))!.Value.PositionSeconds);
    }

    [Fact]
    public async Task APictureFoundForAWrongNameIsNotCarriedOver()
    {
        var file = Touch("Blade Runner 2049.mkv", 10);
        var old = await SaveAsReadBefore("Blade Runner", "1982", file);
        await _store.SetTitleFavoriteAsync(old, true);
        await _metadata.ApplyAsync(Found(old, "1982"));

        await CheckFolders();

        var title = Assert.Single(await _store.LoadTitleSummariesAsync());
        Assert.Equal("Blade Runner 2049", title.DisplayTitle);
        Assert.Contains(title.Id, await _store.LoadFavoriteTitleIdsAsync());
        Assert.Null(title.ArtworkPath);
    }

    [Fact]
    public async Task FilmsThatWereOneTitleBeforeDoNotShareItsPicture()
    {
        var one = Touch("Sisu.mkv", 10);
        var two = Touch("Sisu 2.mkv", 20);
        var old = await SaveAsReadBefore("Sisu", "2022", one, two);
        await _metadata.ApplyAsync(Found(old, "2022"));

        await CheckFolders();

        var titles = await _store.LoadTitleSummariesAsync();
        Assert.Equal(["Sisu", "Sisu 2"], titles.Select(title => title.DisplayTitle));
        Assert.Null(titles[1].ArtworkPath);
    }

    [Theory]
    [InlineData("Star Trek", "Star Trek Picard")]
    [InlineData("Star Trek Picard", "Star Trek")]
    [InlineData("Law & Order", "Law & Order SVU")]
    [InlineData("Law & Order SVU", "Law & Order")]
    [InlineData("Wars", "Clone Wars")]
    public async Task SeriesWithSimilarNamesStayApart(string known, string other)
    {
        Episodes(known);
        await CheckFolders();
        await _metadata.ApplyAsync(Found(Assert.Single(await _store.LoadTitleSummariesAsync()).Id, null));
        Episodes(other);

        await CheckFolders();

        Assert.Equal(new[] { known, other }.Order(), (await _store.LoadTitleSummariesAsync()).Select(title => title.DisplayTitle).Order());
    }

    [Theory]
    [InlineData("Interstellar (2014).mkv", "Interstellar.2014.1080p.mkv")]
    [InlineData("Interstellar (2014).mkv", @"Space\Interstellar (2014).mkv")]
    [InlineData("intrstellar.mkv", "Interstellar (2014).mkv")]
    public async Task ARenamedOrMovedFileKeepsItsPlaceAndFavorite(string before, string after)
    {
        var file = Touch(before, 10);
        Touch("Another (2001).mkv", 20);
        await CheckFolders();
        await _store.SavePlaybackProgressAsync(CatalogIdentity.FileId(file), 1200, 7000);
        await _store.SetTitleFavoriteAsync(await TitleOf(file), true);
        var added = (await Find("Inte", "intr")).AddedUtc;

        var moved = Path.Combine(_films, after);
        Directory.CreateDirectory(Path.GetDirectoryName(moved)!);
        File.Move(file, moved);
        await CheckFolders();

        var title = await Find("Inte");
        Assert.Equal(2, (await _store.LoadTitleSummariesAsync()).Count);
        Assert.Equal(CatalogAvailability.Online, title.Availability);
        Assert.Equal(1200, (await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(moved)))!.Value.PositionSeconds);
        Assert.Null(await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(file)));
        Assert.Contains(title.Id, await _store.LoadFavoriteTitleIdsAsync());
        Assert.Equal(added, title.AddedUtc);
        Assert.Single((await _store.LoadTitleDetailsAsync(title.Id))!.MovieFiles);
    }

    [Fact]
    public async Task ADriveWithANewLetterKeepsThePlaces()
    {
        var file = Touch("Heat (1995).mkv", 10);
        await CheckFolders();
        await _store.SavePlaybackProgressAsync(CatalogIdentity.FileId(file), 600, 9000);

        var renamed = Path.Combine(_temp, "Films on another drive");
        Directory.Move(_films, renamed);
        await CheckFolders(_films, renamed);

        Assert.Equal(600, (await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(Path.Combine(renamed, "Heat (1995).mkv"))))!.Value.PositionSeconds);
        var title = Assert.Single(await _store.LoadTitleSummariesAsync());
        Assert.Single((await _store.LoadTitleDetailsAsync(title.Id))!.MovieFiles);
    }

    [Fact]
    public async Task FilesThatLookTheSameNeverSwapPlaces()
    {
        var one = Touch("One (2001).mkv", 10);
        var two = Touch("Two (2002).mkv", 10);
        await CheckFolders();
        await _store.SavePlaybackProgressAsync(CatalogIdentity.FileId(one), 600, 9000);

        File.Move(one, Path.Combine(_films, "Three (2003).mkv"));
        File.Move(two, Path.Combine(_films, "Four (2004).mkv"));
        await CheckFolders();

        Assert.Null(await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(Path.Combine(_films, "Three (2003).mkv"))));
        Assert.Null(await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(Path.Combine(_films, "Four (2004).mkv"))));
        Assert.Equal(600, (await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(one)))!.Value.PositionSeconds);
    }

    [Fact]
    public async Task ACopyOfAFileTakesNothingFromIt()
    {
        var file = Touch("Heat (1995).mkv", 10);
        await CheckFolders();
        await _store.SavePlaybackProgressAsync(CatalogIdentity.FileId(file), 600, 9000);

        File.Copy(file, Path.Combine(_films, "Heat (1995) copy.mkv"));
        await CheckFolders();

        Assert.Equal(600, (await _store.LoadPlaybackProgressAsync(CatalogIdentity.FileId(file)))!.Value.PositionSeconds);
    }

    [Fact]
    public async Task ADrivePulledDuringTheCheckIsNotConnectedInsteadOfEmpty()
    {
        Touch("Heat (1995).mkv", 10);
        await CheckFolders();

        var pull = new Act(text => { if (text.StartsWith("Scanning", StringComparison.Ordinal)) Directory.Move(_films, _films + " pulled"); });
        var summary = await new CatalogReconciler(_store).ReconcileAsync(new ScanOptions([_films], [], ""), pull);

        Assert.Equal(1, summary.RootsOffline);
        Assert.Equal(CatalogAvailability.Offline, Assert.Single(await _store.LoadTitleSummariesAsync()).Availability);
    }

    private sealed class Act(Action<string> action) : IProgress<string>
    {
        public void Report(string value) => action(value);
    }

    private static CatalogMetadataUpdate Found(string titleId, string? year)
        => new(titleId, year, "About the film.", @"C:\art\found.jpg", "tvmaze", "77", "https://example.com/77", null, 0.95);

    private Task<CatalogReconcileSummary> CheckFolders(params string[] folders)
        => new CatalogReconciler(_store).ReconcileAsync(new ScanOptions(folders.Length == 0 ? [_films] : folders, [], ""));

    private async Task<CatalogTitleSummary> Find(params string[] starts)
        => Assert.Single(await _store.LoadTitleSummariesAsync(), title => starts.Any(start => title.DisplayTitle.StartsWith(start, StringComparison.OrdinalIgnoreCase)));

    private async Task<string> TitleOf(string file)
    {
        foreach (var title in await _store.LoadTitleSummariesAsync())
            if ((await _store.LoadTitleDetailsAsync(title.Id))!.MovieFiles.Any(item => item.Path == file)) return title.Id;
        throw new InvalidOperationException(file);
    }

    private async Task<string> SaveAsReadBefore(string name, string? year, params string[] files)
    {
        var id = CatalogIdentity.TitleId(MediaKind.Movie, name, year);
        await _store.ReplaceOnlineRootAsync(new CatalogRootSnapshot(
            _films,
            [new CatalogTitleRecord(id, MediaKind.Movie, name, name, year, "", "Video", null, null)],
            [],
            [],
            files.Select(file => new CatalogFileRecord(CatalogIdentity.FileId(file), id, null, null, _films, file, "Video", 1, null)).ToArray()));
        return id;
    }

    private async Task MakeMatchesManual()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={_store.DatabasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE ProviderMatch SET IsManual = 1;";
        await command.ExecuteNonQueryAsync();
    }

    private void Episodes(string series)
    {
        foreach (var number in new[] { 1, 2 })
            Touch(Path.Combine(series, "Season 1", $"{series} - S01E0{number}.mkv"), 100 + series.Length * 10 + number);
    }

    private string Touch(string name, int size)
    {
        var path = Path.Combine(_films, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[size]);
        File.SetLastWriteTimeUtc(path, new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc));
        return path;
    }

    public void Dispose() => TestDatabase.Delete(_temp, _store.DatabasePath);
}
