using EasyFlix.Core.Services;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

public sealed class LibraryCopiesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("easyflix-copies-").FullName;
    private readonly string _library;
    private readonly LibraryCopies _copies;

    public LibraryCopiesTests()
    {
        _library = Path.Combine(_folder, "easyflix.db");
        _copies = new LibraryCopies(_library);
    }

    [Fact]
    public async Task OneCopyADayAndOnePerVersion_TheNewestSevenStay()
    {
        await SaveFolderAsync(@"D:\Movies");
        for (var day = 1; day <= 9; day++) await _copies.MakeAsync(new DateOnly(2027, 1, day), "1.4.0");
        await _copies.MakeAsync(new DateOnly(2027, 1, 9), "1.4.0");
        await _copies.MakeAsync(new DateOnly(2027, 1, 9), "1.5.0");

        Assert.Equal(
            ["2027-01-04 1.4.0.db", "2027-01-05 1.4.0.db", "2027-01-06 1.4.0.db", "2027-01-07 1.4.0.db", "2027-01-08 1.4.0.db", "2027-01-09 1.4.0.db", "2027-01-09 1.5.0.db"],
            Directory.GetFiles(Path.Combine(_folder, "copies")).Select(Path.GetFileName).Order());
    }

    [Fact]
    public async Task ACopyBringsBackADamagedLibrary_AndTheDamagedFileIsKept()
    {
        await SaveFolderAsync(@"D:\Movies");
        await _copies.MakeAsync(new DateOnly(2027, 1, 1), "1.5.0");
        await File.WriteAllTextAsync(Path.Combine(_folder, "copies", "2027-01-02 1.5.0.db"), "not a library");
        await DamageAsync();

        Assert.False(LibraryCopies.IsGood(_library));
        var newest = _copies.Newest();
        Assert.Equal(new DateOnly(2027, 1, 1), newest!.Date);
        _copies.PutBack(newest);

        Assert.Equal(@"D:\Movies", Assert.Single(await new CatalogStore(_library).LoadRootSummariesAsync()).Path);
        Assert.Equal("damaged", await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(_folder, "easyflix damaged *.db"))));
    }

    [Fact]
    public async Task WithoutACopy_TheDamagedFileMakesRoomForANewLibrary()
    {
        await File.WriteAllTextAsync(_library, "damaged");

        Assert.Null(_copies.Newest());
        _copies.PutBack(null);

        Assert.Empty(await new CatalogStore(_library).LoadRootSummariesAsync());
        Assert.Single(Directory.GetFiles(_folder, "easyflix damaged *.db"));
    }

    [Fact]
    public async Task ADamagedLibraryNeverReplacesAGoodCopy()
    {
        await SaveFolderAsync(@"D:\Movies");
        await _copies.MakeAsync(new DateOnly(2027, 1, 1), "1.5.0");
        await DamageAsync();

        await Assert.ThrowsAnyAsync<Exception>(() => _copies.MakeAsync(new DateOnly(2027, 1, 2), "1.5.0"));

        Assert.Single(Directory.GetFiles(Path.Combine(_folder, "copies")));
    }

    private async Task SaveFolderAsync(string folder) => await new CatalogStore(_library).MarkRootOfflineAsync(folder);

    private async Task DamageAsync()
    {
        SqliteConnection.ClearAllPools();
        await File.WriteAllTextAsync(_library, "damaged");
        // The newest changes are in this file. SQLite would repair the library from it.
        File.Delete(_library + "-wal");
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }
}
