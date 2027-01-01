using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

/// <summary>A film that was watched to the end leaves one ticket, and the ticket outlives the file.</summary>
public sealed class TicketBookTests : IDisposable
{
    private const double Length = 6000;
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "EasyFlixTickets-" + Guid.NewGuid().ToString("N"));
    private readonly string _media;
    private readonly CatalogStore _store;
    private readonly TicketBook _book;
    private readonly List<Ticket> _printed = [];

    public TicketBookTests()
    {
        _media = Directory.CreateDirectory(Path.Combine(_temp, "media")).FullName;
        _store = new CatalogStore(Path.Combine(_temp, "catalog", "easyflix.db"));
        _store.TicketPrinted += _printed.Add;
        _book = new TicketBook(_store);
    }

    [Fact]
    public async Task AFinishedFilmLeavesOneTicket()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        await WatchAsync(film, 100, 3000, 5650, 5720, 5800, 6000);

        var ticket = Assert.Single(await _book.LoadAsync());
        Assert.Equal(("Vesper", "2022", "", film), (ticket.Title, ticket.Year, ticket.Note, ticket.MediaFileId));
        Assert.InRange(ticket.SeenUtc, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow);
        Assert.Equal(ticket.Id, Assert.Single(_printed).Id);
    }

    [Fact]
    public async Task LookingAtTheLastMinutesAgainPrintsNothing()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        await WatchAsync(film, 3000, 5800, 5000, 5800);
        Assert.Single(await _book.LoadAsync());
    }

    [Fact]
    public async Task WatchingItAgainAnotherDayPrintsASecondOne()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        await WatchAsync(film, 3000, 5800);
        await ExecuteAsync("UPDATE Ticket SET SeenUtc = '2026-12-01T20:00:00.0000000+00:00';");
        await WatchAsync(film, 10, 3000, 5800);
        Assert.Equal(2, (await _book.LoadAsync()).Count);
    }

    [Fact]
    public async Task SkippingToTheEndOrMarkingItAsWatchedIsNotAnEvening()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        await WatchAsync(film, 6000);
        await _store.DeletePlaybackProgressAsync(film);
        await WatchAsync(film, 100, 6000);
        Assert.Empty(await _book.LoadAsync());
    }

    [Theory]
    [InlineData("Some Show/Season 1/Some.Show.S01E01.mkv")]
    [InlineData("VID_20240715_142530.mp4")]
    public async Task EpisodesAndHomeVideosLeaveNone(string name)
    {
        var file = await AddAsync(name);
        await WatchAsync(file, 3000, 5800);
        Assert.Empty(await _book.LoadAsync());
        Assert.Empty(_printed);
    }

    [Fact]
    public async Task ANoteStaysAndARemovedTicketCanComeBack()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        await WatchAsync(film, 3000, 5800);
        var ticket = _printed.Single();
        await _book.WriteAsync(ticket.Id, "  with Ana,\r\nsecond time  ");
        ticket = Assert.Single(await _book.LoadAsync());
        Assert.Equal("with Ana, second time", ticket.Note);

        await _book.RemoveAsync(ticket.Id);
        Assert.Empty(await _book.LoadAsync());
        await _book.BringBackAsync(ticket);
        Assert.Equal(ticket, Assert.Single(await _book.LoadAsync()));
    }

    [Fact]
    public async Task ATicketOutlivesItsFileAndFollowsAMove()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        await WatchAsync(film, 3000, 5800);
        File.Move(Path.Combine(_media, "Vesper (2022).mkv"), Path.Combine(_media, "Vesper.2022.1080p.mkv"));
        await ScanAsync();
        await _store.FollowMovedFilesAsync();
        var moved = CatalogIdentity.FileId(Path.Combine(_media, "Vesper.2022.1080p.mkv"));
        Assert.Equal(moved, Assert.Single(await _book.LoadAsync()).MediaFileId);

        await ExecuteAsync("PRAGMA foreign_keys = ON; DELETE FROM MediaTitle;");
        var ticket = Assert.Single(await _book.LoadAsync());
        Assert.Equal(("Vesper", "2022"), (ticket.Title, ticket.Year));
    }

    [Fact]
    public async Task ClearingTheHistoryTakesTheTicketsToo()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        await WatchAsync(film, 3000, 5800);
        await _store.DeleteAllPlaybackProgressAsync();
        Assert.Empty(await _book.LoadAsync());
    }

    [Fact]
    public async Task AnOlderLibraryGetsTicketsForTheFilmsThatWereFinished()
    {
        var film = await AddAsync("Vesper (2022).mkv");
        var half = await AddAsync("Dune (1984).mkv");
        var show = await AddAsync("Some Show/Season 1/Some.Show.S01E01.mkv");
        await WatchAsync(film, 6000);
        await WatchAsync(half, 3000);
        await WatchAsync(show, 6000);
        await ExecuteAsync("DROP TABLE Ticket; UPDATE PlaybackProgress SET UpdatedUtc = '2026-12-24T20:30:00.0000000+00:00';");

        var later = new TicketBook(new CatalogStore(_store.DatabasePath));
        var ticket = Assert.Single(await later.LoadAsync());
        Assert.Equal(("Vesper", new DateTimeOffset(2026, 12, 24, 20, 30, 0, TimeSpan.Zero)), (ticket.Title, ticket.SeenUtc));

        // Only once: a ticket that was thrown away does not return.
        await later.RemoveAsync(ticket.Id);
        Assert.Empty(await new TicketBook(new CatalogStore(_store.DatabasePath)).LoadAsync());
    }

    private async Task WatchAsync(string file, params double[] places)
    {
        foreach (var place in places) await _store.SavePlaybackProgressAsync(file, place, Length);
    }

    private async Task<string> AddAsync(string name)
    {
        var path = Path.Combine(_media, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, new byte[name.Length * 10]);
        await ScanAsync();
        return CatalogIdentity.FileId(path);
    }

    private async Task ScanAsync()
        => await _store.ReplaceOnlineRootAsync(new CatalogSnapshotBuilder().BuildRoot(_media, await new MediaScanner().ScanAsync(new ScanOptions([_media], [], _temp))));

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={_store.DatabasePath}");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    public void Dispose() => TestDatabase.Delete(_temp, _store.DatabasePath);
}
