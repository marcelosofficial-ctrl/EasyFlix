using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

/// <summary>"Pick for me" only offers films that can play right now and fit the evening.</summary>
public sealed class FilmPickerTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "EasyFlixPicker-" + Guid.NewGuid().ToString("N"));
    private readonly string _media;
    private readonly CatalogStore _store;
    private readonly Dictionary<string, double?> _lengths = [];
    private int _measured;

    public FilmPickerTests()
    {
        _media = Directory.CreateDirectory(Path.Combine(_temp, "media")).FullName;
        _store = new CatalogStore(Path.Combine(_temp, "catalog", "easyflix.db"));
    }

    [Fact]
    public async Task OnlyFilmsThatCanPlayArePicked()
    {
        await AddAsync(("Vesper (2022).mkv", 84), ("Gone (2001).mkv", 90), ("VID_20240715_142530.mp4", 1), ("Show/Season 1/Show.S01E01.mkv", 40));
        await ExecuteAsync("UPDATE MediaFile SET Availability = 1 WHERE Path LIKE '%Gone%';");
        for (var round = 0; round < 12; round++) Assert.Equal("Vesper (2022).mkv", await PickAsync(null, null));
    }

    [Fact]
    public async Task TheFilmFitsTheTime()
    {
        await AddAsync(("Short (2001).mkv", 84), ("Long (2002).mkv", 140), ("Longer (2003).mkv", 171), ("Unreadable (2004).mkv", null));
        for (var round = 0; round < 12; round++) Assert.Equal("Short (2001).mkv", await PickAsync(90, null));
        Assert.Null(await PickAsync(60, null));
    }

    [Fact]
    public async Task ALengthIsMeasuredOnce()
    {
        await AddAsync(("Short (2001).mkv", 84), ("Long (2002).mkv", 140), ("Unreadable (2004).mkv", null));
        Assert.Null(await PickAsync(60, null));
        Assert.Equal(3, _measured);
        Assert.Null(await PickAsync(60, null));
        Assert.Equal(3, _measured);
    }

    [Fact]
    public async Task ShufflingAgainBringsAnotherFilmIfThereIsOne()
    {
        await AddAsync(("One (2001).mkv", 84), ("Two (2002).mkv", 85));
        var first = await new FilmPicker(_store, Measure).PickAsync(null, null);
        for (var round = 0; round < 12; round++) Assert.NotEqual(first!.TitleId, (await new FilmPicker(_store, Measure).PickAsync(null, first.TitleId))!.TitleId);

        // With a limit that only the last one fits, the last one is right again.
        Assert.Equal("One (2001).mkv", await PickAsync(84.5, CatalogIdentity.TitleId(MediaKind.Movie, "One", "2001")));
    }

    private async Task<string?> PickAsync(double? minutes, string? not)
        => await new FilmPicker(_store, Measure).PickAsync(minutes * 60, not) is { } film ? Path.GetFileName(film.Path) : null;

    private Task<double?> Measure(string path, CancellationToken cancellationToken)
    {
        _measured++;
        return Task.FromResult(_lengths[Path.GetFileName(path)] * 60);
    }

    private async Task AddAsync(params (string Name, double? Minutes)[] files)
    {
        foreach (var (name, minutes) in files)
        {
            var path = Path.Combine(_media, name.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, [1]);
            _lengths[Path.GetFileName(path)] = minutes;
        }
        await _store.ReplaceOnlineRootAsync(new CatalogSnapshotBuilder().BuildRoot(_media, await new MediaScanner().ScanAsync(new ScanOptions([_media], [], _temp))));
    }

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
