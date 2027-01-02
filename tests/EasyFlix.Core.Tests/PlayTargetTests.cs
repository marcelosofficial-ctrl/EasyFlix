using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class PlayTargetTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "easyflix-play-" + Guid.NewGuid().ToString("N"));
    private readonly CatalogStore _store;
    private const string Title = "show-1";

    public PlayTargetTests() => _store = new CatalogStore(Path.Combine(_folder, "catalog.db"));

    [Fact]
    public async Task ProgressOfATitle_IsListedPerFile()
    {
        await AddShowAsync();
        await _store.SavePlaybackProgressAsync("f1", 2400, 2400);
        await _store.SavePlaybackProgressAsync("f2", 600, null);

        var progress = await _store.LoadTitleProgressAsync(Title);

        Assert.Equal(2, progress.Count);
        Assert.Equal((2400d, (double?)2400d), progress["f1"]);
        Assert.Equal((600d, (double?)null), progress["f2"]);
        Assert.Empty(await _store.LoadTitleProgressAsync("another-title"));
    }

    [Fact]
    public async Task ChangedProgress_IsAnnouncedAfterItIsSaved()
    {
        await AddShowAsync();
        var seen = new List<int>();
        _store.ProgressChanged += () => seen.Add(_store.LoadTitleProgressAsync(Title).GetAwaiter().GetResult().Count);

        await _store.SavePlaybackProgressAsync("f1", 600, 2400);
        await _store.SavePlaybackProgressAsync("f2", 600, 2400);
        await _store.DeletePlaybackProgressAsync("f1");
        await _store.DeleteAllPlaybackProgressAsync();

        Assert.Equal([1, 2, 1, 0], seen);
    }

    [Fact]
    public async Task FirstTime_PlaysTheFirstEpisode()
    {
        await AddShowAsync();
        Assert.Equal("f1", await _store.LoadPlayTargetAsync(Title));
    }

    [Fact]
    public async Task HalfWatchedEpisode_IsPickedAgain()
    {
        await AddShowAsync();
        await _store.SavePlaybackProgressAsync("f2", 600, 2400);
        Assert.Equal("f2", await _store.LoadPlayTargetAsync(Title));
    }

    [Fact]
    public async Task EpisodeOpenedForAMoment_IsPickedAgain()
    {
        await AddShowAsync();
        await _store.SavePlaybackProgressAsync("f3", 10, 2400);
        Assert.Equal("f3", await _store.LoadPlayTargetAsync(Title));
    }

    [Fact]
    public async Task FinishedEpisode_ContinuesWithTheNextOne()
    {
        await AddShowAsync();
        await _store.SavePlaybackProgressAsync("f2", 2400, 2400);
        Assert.Equal("f3", await _store.LoadPlayTargetAsync(Title));
    }

    [Fact]
    public async Task FinishedLastEpisode_StartsAgain()
    {
        await AddShowAsync();
        await _store.SavePlaybackProgressAsync("f3", 2400, 2400);
        Assert.Equal("f1", await _store.LoadPlayTargetAsync(Title));
    }

    [Fact]
    public async Task NothingConnected_PicksNothing()
    {
        await AddShowAsync();
        await _store.MarkRootOfflineAsync(_folder);
        Assert.Null(await _store.LoadPlayTargetAsync(Title));
        Assert.Null(await _store.LoadPlayTargetAsync("unknown"));
    }

    [Fact]
    public async Task AddedTime_StaysTheSameAfterAnotherFolderCheck()
    {
        await AddShowAsync();
        var first = Assert.Single(await _store.LoadTitleSummariesAsync());
        await Task.Delay(20);
        await AddShowAsync();
        var second = Assert.Single(await _store.LoadTitleSummariesAsync());

        Assert.NotEqual(first.UpdatedUtc, second.UpdatedUtc);
        Assert.NotEqual(default, first.AddedUtc);
        Assert.Equal(first.AddedUtc, second.AddedUtc);
        Assert.Equal(new DateTimeOffset(2024, 5, 3, 0, 0, 0, TimeSpan.Zero), second.NewestFileUtc);
    }

    private Task AddShowAsync() => _store.ReplaceOnlineRootAsync(new CatalogRootSnapshot(
        _folder,
        [new CatalogTitleRecord(Title, MediaKind.TvShow, "Harbor Lights", "Harbor Lights", null, "", "1080p", null, null)],
        [new CatalogSeasonRecord("s1", Title, 1, "Season 1")],
        [.. Enumerable.Range(1, 3).Select(n => new CatalogEpisodeRecord($"e{n}", Title, "s1", n, $"Part {n}", $"0{n}|part {n}.mkv"))],
        [.. Enumerable.Range(1, 3).Select(n => new CatalogFileRecord(
            $"f{n}", Title, "s1", $"e{n}", _folder, Path.Combine(_folder, $"part {n}.mkv"), "1080p", 1,
            new DateTimeOffset(2024, 5, n, 0, 0, 0, TimeSpan.Zero)))]));

    public void Dispose() => TestDatabase.Delete(_folder, Path.Combine(_folder, "catalog.db"));
}
