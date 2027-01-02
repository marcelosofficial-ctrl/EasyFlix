using System.Globalization;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Services;

public sealed record LibraryCopy(string Path, DateOnly Date);

/// <summary>Copies of the library file that EasyFlix makes by itself, next to the library.</summary>
public sealed class LibraryCopies(string libraryPath)
{
    private const int Kept = 7;
    private readonly string _folder = Path.Combine(Path.GetDirectoryName(libraryPath)!, "copies");

    /// <summary>One copy a day, and one before the first folder check of a new version.</summary>
    public async Task MakeAsync(DateOnly today, string version, CancellationToken cancellationToken = default)
    {
        var target = Path.Combine(_folder, $"{today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} {version}.db");
        if (File.Exists(target)) return;
        Directory.CreateDirectory(_folder);
        var unfinished = Path.Combine(_folder, "unfinished.tmp");
        try
        {
            File.Delete(unfinished);
            await new CatalogStore(libraryPath).BackupAsync(unfinished, cancellationToken);
            if (!IsGood(unfinished)) throw new InvalidDataException("The copy of the library cannot be read.");
            File.Move(unfinished, target);
        }
        finally
        {
            File.Delete(unfinished);
        }
        foreach (var old in All().Skip(Kept)) File.Delete(old.Path);
    }

    /// <summary>The newest copy that can be read.</summary>
    public LibraryCopy? Newest() => All().FirstOrDefault(copy => IsGood(copy.Path));

    public static bool IsGood(string path)
    {
        try
        {
            // Without the pool, so the file can be moved right after.
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA quick_check(1);";
            if (command.ExecuteScalar() is not "ok") return false;
            command.CommandText = "SELECT COUNT(*) FROM MediaTitle;";
            command.ExecuteScalar();
            return true;
        }
        catch (SqliteException)
        {
            return false;
        }
    }

    /// <summary>Puts the library file aside, never deletes it, and uses the copy or, without one, a new library.</summary>
    public void PutBack(LibraryCopy? copy)
    {
        PutAside(libraryPath, "damaged");
        if (copy is not null) File.Copy(copy.Path, libraryPath);
    }

    /// <returns>Where the library is now.</returns>
    internal static string PutAside(string libraryPath, string why)
    {
        SqliteConnection.ClearAllPools();
        var aside = Path.Combine(Path.GetDirectoryName(libraryPath)!, $"easyflix {why} {DateTime.Now:yyyy-MM-dd HH-mm-ss-fff}.db");
        // The two other files hold the newest changes of this library. They would spoil the next one.
        foreach (var end in new[] { "", "-wal", "-shm" })
            if (File.Exists(libraryPath + end)) File.Move(libraryPath + end, aside + end);
        return aside;
    }

    private IEnumerable<LibraryCopy> All()
        => (Directory.Exists(_folder) ? Directory.GetFiles(_folder, "*.db") : [])
            .Select(path => DateOnly.TryParseExact(Path.GetFileName(path).Split(' ')[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? new LibraryCopy(path, date) : null)
            .OfType<LibraryCopy>()
            .OrderByDescending(copy => copy.Date).ThenByDescending(copy => File.GetLastWriteTimeUtc(copy.Path));
}
