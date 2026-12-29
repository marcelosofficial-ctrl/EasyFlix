using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

internal static class TestDatabase
{
    /// <summary>
    /// Closes the connections to one test's own database and deletes its folder.
    /// Never ClearAllPools: that also closes connections other tests are using at that moment.
    /// </summary>
    public static void Delete(string folder, string databasePath)
    {
        using var plain = new SqliteConnection($"Data Source={databasePath}");
        using var store = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString());
        SqliteConnection.ClearPool(plain);
        SqliteConnection.ClearPool(store);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }
}
