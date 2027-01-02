using EasyFlix.Core.Services;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

public sealed class CatalogBackupTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("easyflix-backup-").FullName;

    // An import from the command line starts with the backup. Every write after it used to fail.
    [Fact]
    public async Task AfterABackup_TheLibraryCanStillBeChanged()
    {
        var library = Path.Combine(_folder, "easyflix.db");
        var backup = Path.Combine(_folder, "backup.db");
        await new CatalogStore(library).MarkRootOfflineAsync(@"D:\Movies");
        SqliteConnection.ClearAllPools(); // as in a new process

        var store = new CatalogStore(library);
        await store.BackupAsync(backup);
        await store.MarkRootOfflineAsync(@"E:\Shows");

        Assert.Equal(2, (await store.LoadRootSummariesAsync()).Count);
        Assert.Equal(@"D:\Movies", Assert.Single(await new CatalogStore(backup).LoadRootSummariesAsync()).Path);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }
}
