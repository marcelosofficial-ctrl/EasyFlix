using EasyFlix.Core;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

public sealed class LibraryFoldersTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "easyflix-folders-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Effective_LeavesOutRemovedFoldersInAnySpelling()
    {
        Assert.Equal([@"D:\Shows"], LibraryFolders.Effective([], [@"D:\Movies", @"D:\Shows"], [@"d:\movies\"]));
    }

    [Fact]
    public void Effective_KeepsTheSpellingTheCatalogAlreadyUses()
    {
        Assert.Equal([@"D:\Movies", @"E:\New"], LibraryFolders.Effective([@"d:\movies\", @"E:\New"], [@"D:\Movies"], []));
    }

    [Fact]
    public void RemovedFolder_CanBeAddedBackInAnotherSpelling()
    {
        var gone = LibraryFolders.Remove([@"D:\Movies"], [], @"d:\movies\");
        Assert.Empty(gone.Folders);
        Assert.Equal([@"D:\Movies"], gone.Removed);

        var back = LibraryFolders.Add(gone.Folders, gone.Removed, @"D:\MOVIES");
        Assert.True(back.Added);
        Assert.Empty(back.Removed);
        Assert.Equal([@"D:\Movies"], back.Folders);
    }

    [Theory]
    [InlineData(@"D:\Movies", @"d:\movies\", @"D:\Movies is already added.")]
    [InlineData(@"D:\Movies", @"D:\Movies\Kids", @"Already covered by D:\Movies.")]
    [InlineData(@"D:\Movies\Kids", @"D:\Movies", @"This includes D:\Movies\Kids, which is already added. Remove that one first.")]
    public void Add_ExplainsWhyAFolderIsRefused(string existing, string added, string problem)
    {
        var result = LibraryFolders.Add([existing], [], added);

        Assert.False(result.Added);
        Assert.Equal(problem, result.Problem);
        Assert.Equal([existing], result.Folders);
    }

    [Fact]
    public void Add_DoesNotConfuseFoldersThatStartWithTheSameWord()
    {
        Assert.True(LibraryFolders.Add([@"D:\Movies"], [], @"D:\Movies 4K").Added);
    }

    [Fact]
    public void ParseAndFormat_KeepFolderNamesThatContainASemicolon()
    {
        string[] folders = [@"D:\Movies; old", @"\\nas\films"];

        Assert.Equal(folders, LibraryFolders.Parse(LibraryFolders.Format(folders)));
        Assert.Equal([@"D:\A", @"E:\B"], LibraryFolders.Parse(@"D:\A; E:\B"));
        Assert.Empty(LibraryFolders.Parse(null));
    }

    [Fact]
    public async Task HiddenRoot_HidesItsTitlesEverywhereAndLosesNothing()
    {
        var first = Path.Combine(_folder, "First");
        var second = Path.Combine(_folder, "Second");
        var store = new CatalogStore(Path.Combine(_folder, "catalog.db"));
        var movie = await AddMovieAsync(store, first, "Harbor Lights");
        await AddMovieAsync(store, second, "Paper Moons");
        await store.SetTitleFavoriteAsync(movie.TitleId, true);
        await store.SavePlaybackProgressAsync(movie.FileId, 600, 6000);

        store.HiddenRoots = [first.ToUpperInvariant() + Path.DirectorySeparatorChar];

        Assert.Equal("Paper Moons", Assert.Single(await store.LoadTitleSummariesAsync()).DisplayTitle);
        Assert.Empty((await store.LoadTitleDetailsAsync(movie.TitleId))!.MovieFiles);
        Assert.Empty(await store.LoadContinueWatchingAsync());
        Assert.Empty(await store.LoadPlaybackHistoryAsync());
        Assert.Null(await store.LoadLatestResumableProgressForTitleAsync(movie.TitleId));

        store.HiddenRoots = [];

        Assert.Equal(2, (await store.LoadTitleSummariesAsync()).Count);
        Assert.Single((await store.LoadTitleDetailsAsync(movie.TitleId))!.MovieFiles);
        Assert.Equal(600, Assert.Single(await store.LoadContinueWatchingAsync()).PositionSeconds);
        Assert.True(await store.IsTitleFavoriteAsync(movie.TitleId));
    }

    [Fact]
    public async Task HiddenRoot_KeepsATitleThatIsAlsoSomewhereElse()
    {
        var first = Path.Combine(_folder, "First");
        var second = Path.Combine(_folder, "Second");
        var store = new CatalogStore(Path.Combine(_folder, "catalog.db"));
        await AddMovieAsync(store, first, "Harbor Lights");
        var movie = await AddMovieAsync(store, second, "Harbor Lights");
        await store.MarkRootOfflineAsync(first);

        store.HiddenRoots = [first];

        var title = Assert.Single(await store.LoadTitleSummariesAsync());
        Assert.Equal(CatalogAvailability.Online, title.Availability);
        Assert.Null(title.RequiredRootPath);
        Assert.Equal(movie.FileId, Assert.Single((await store.LoadTitleDetailsAsync(title.Id))!.MovieFiles).Id);
    }

    [Fact]
    public async Task RootSummaries_CountTitlesAndReportDisconnectedFolders()
    {
        var first = Path.Combine(_folder, "First");
        var second = Path.Combine(_folder, "Second");
        var store = new CatalogStore(Path.Combine(_folder, "catalog.db"));
        await AddMovieAsync(store, first, "Harbor Lights");
        await AddMovieAsync(store, second, "Paper Moons");
        await store.MarkRootOfflineAsync(second);

        var roots = await store.LoadRootSummariesAsync();

        Assert.Equal(
            [new CatalogRootSummary(first, true, 1, 0, 0), new CatalogRootSummary(second, false, 1, 0, 0)],
            roots);
    }

    private static async Task<(string TitleId, string FileId)> AddMovieAsync(CatalogStore store, string root, string name)
    {
        var path = Path.Combine(root, name + ".mkv");
        var titleId = CatalogIdentity.TitleId(MediaKind.Movie, name, "2020");
        var fileId = CatalogIdentity.FileId(path);
        await store.ReplaceOnlineRootAsync(new CatalogRootSnapshot(
            root,
            [new CatalogTitleRecord(titleId, MediaKind.Movie, name, name, "2020", "", "1080p", null, null)],
            [],
            [],
            [new CatalogFileRecord(fileId, titleId, null, null, root, path, "1080p", 1, DateTimeOffset.UtcNow)]));
        return (titleId, fileId);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }
}
