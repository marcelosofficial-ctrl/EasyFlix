using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Services;

/// <summary>What belongs to a library but is kept outside its file, each list one path per line.</summary>
public sealed record LibraryBelongings(string Folders, string Skipped, string Removed, string? PreparedLists = null);

/// <param name="Now">Where the folder is on this PC, or null if it is not connected.</param>
public sealed record FolderHere(string Before, string? Now);

public sealed record IncomingLibrary(string File, int Titles, DateTimeOffset Saved, IReadOnlyList<FolderHere> Folders, LibraryBelongings Belongings);

/// <summary>Takes a whole library to another PC: the library with its pictures in one file. Keys stay where they are.</summary>
public sealed class LibraryFile(string libraryPath, string pictureFolder)
{
    public const string Ending = ".easyflixlibrary";
    private const int NewestKnownVersion = 1;
    private const string Library = "library.db", Lists = "library.json", Pictures = "pictures/";

    // Every PC keeps its pictures in a folder that ends like this, whatever the user is called.
    private const string PictureHome = @"\EasyFlix\artwork\";
    private static readonly string[] PictureTypes = [".jpg", ".jpeg", ".png", ".webp", ".ico", ".bmp", ".gif"];

    private readonly string _looked = libraryPath + ".looked";
    private readonly string _waiting = libraryPath + ".waiting";

    public async Task SaveAsync(string path, LibraryBelongings belongings, CancellationToken cancellationToken = default)
    {
        string copy = libraryPath + ".saving", unfinished = path + ".unfinished";
        try
        {
            File.Delete(copy);
            File.Delete(unfinished);
            await new CatalogStore(libraryPath).BackupAsync(copy, cancellationToken);
            await Task.Run(() =>
            {
                string[] paths;
                using (var library = Open(copy))
                    paths = [.. PathColumns(library).SelectMany(column => Read(library, $"SELECT DISTINCT {column.Name} FROM {column.Table} WHERE {column.Name} IS NOT NULL;")).Select(row => row[0])];
                var pictures = paths.Where(path => PictureTypes.Contains(Path.GetExtension(path).ToLowerInvariant()))
                    .Select(picture => (Path: picture, Name: PictureName(picture)))
                    .Where(picture => picture.Name is not null && File.Exists(picture.Path))
                    .DistinctBy(picture => picture.Name, StringComparer.OrdinalIgnoreCase);
                using var zip = ZipFile.Open(unfinished, ZipArchiveMode.Create);
                zip.CreateEntryFromFile(copy, Library, CompressionLevel.Fastest);
                using (var lists = zip.CreateEntry(Lists).Open()) JsonSerializer.Serialize(lists, belongings);
                foreach (var picture in pictures)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    zip.CreateEntryFromFile(picture.Path, Pictures + picture.Name!.Replace('\\', '/'), CompressionLevel.NoCompression);
                }
            }, cancellationToken);
            File.Move(unfinished, path, overwrite: true);
        }
        finally
        {
            File.Delete(copy);
            File.Delete(unfinished);
        }
    }

    /// <summary>Looks into a file made by <see cref="SaveAsync"/>, or into a bare library. The library on this PC is not touched.</summary>
    /// <param name="drives">The drives of this PC. A folder can have another letter here.</param>
    /// <exception cref="InvalidDataException">It is not a library this version can use. The message is for the user.</exception>
    public Task<IncomingLibrary> OpenAsync(string path, IReadOnlyList<string> drives, CancellationToken cancellationToken = default) => Task.Run(() =>
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_looked)!);
            Forget(_looked);
            var (saved, belongings) = IsZip(path) ? Unpack(path) : Copy(path);
            using var library = Open(_looked);
            // A bare library can come with a second file that holds its newest changes.
            Read(library, "PRAGMA journal_mode = DELETE;");
            // EasyFlix makes neither of these, and both could run commands by themselves.
            if (Number(library, "SELECT COUNT(*) FROM sqlite_master WHERE type IN ('trigger', 'view');") > 0 || Read(library, "PRAGMA quick_check(1);")[0][0] != "ok")
                throw new InvalidDataException(NotALibrary);
            if (Number(library, "SELECT MAX(Version) FROM SchemaInfo;") > NewestKnownVersion)
                throw new InvalidDataException("This library was made by a newer EasyFlix. Update EasyFlix on this PC first.");

            var removed = LibraryFolders.Parse(belongings.Removed);
            var folders = LibraryFolders.Effective(LibraryFolders.Parse(belongings.Folders), [.. Read(library, "SELECT Path FROM LibraryRoot;").Select(row => row[0])], removed);
            return new IncomingLibrary(path, (int)Number(library, "SELECT COUNT(DISTINCT TitleId) FROM MediaFile WHERE Availability <> 2;"), saved,
                [.. folders.Select(folder => new FolderHere(folder, WhereIsIt(library, folder, folders, drives)))], belongings);
        }
        catch (Exception problem) when (problem is SqliteException or JsonException)
        {
            throw new InvalidDataException(NotALibrary, problem);
        }
    }, cancellationToken);

    /// <summary>Gets everything ready. The library itself changes places at the next start, when nobody uses it.</summary>
    public Task AcceptAsync(IncomingLibrary incoming, CancellationToken cancellationToken = default) => Task.Run(() =>
    {
        if (IsZip(incoming.File)) UnpackPictures(incoming.File, cancellationToken);
        var moved = incoming.Folders.Where(folder => folder.Now is not null && folder.Now != folder.Before).OrderByDescending(folder => folder.Before.Length).ToArray();
        using (var library = Open(_looked))
        {
            using var transaction = library.BeginTransaction();
            var ids = Read(library, "SELECT Id, Path FROM MediaFile;").Where(file => Here(file[1]) != file[1]).ToDictionary(file => file[0], file => CatalogIdentity.FileId(Here(file[1])));
            foreach (var (table, column) in PathColumns(library)) Change(library, table, column, Here);
            Change(library, "MediaFile", "Id", id => ids.GetValueOrDefault(id, id));
            foreach (var (table, column) in Columns(library, "= 'MediaFileId'")) Change(library, table, column, id => ids.GetValueOrDefault(id, id));
            transaction.Commit();
        }

        var lists = incoming.Belongings;
        File.WriteAllText(_waiting + ".json", JsonSerializer.Serialize(new LibraryBelongings(
            ListHere(lists.Folders), ListHere(lists.Skipped), ListHere(lists.Removed), PreparedHere(lists.PreparedLists))));
        File.Move(_looked, _waiting, overwrite: true);

        // Empty means that the picture did not come along. Then EasyFlix looks for one again.
        string Here(string path)
        {
            if (PictureName(path) is { } name) return File.Exists(Path.Combine(pictureFolder, name)) ? Path.Combine(pictureFolder, name) : string.Empty;
            return moved.FirstOrDefault(folder => IsIn(path, folder.Before)) is { } folder
                ? Path.TrimEndingDirectorySeparator(Path.Combine(folder.Now!, path[folder.Before.Length..].TrimStart('\\')))
                : path;
        }

        string ListHere(string list) => LibraryFolders.Format(LibraryFolders.Parse(list).Select(Here));

        string? PreparedHere(string? json)
        {
            if (json is null || JsonNode.Parse(json) is not { } lists) return null;
            Visit(lists);
            return lists.ToJsonString();

            void Visit(JsonNode node)
            {
                if (node is JsonArray array)
                    for (var i = 0; i < array.Count; i++) { if (Text(array[i]) is { } text) array[i] = Here(text); else if (array[i] is { } child) Visit(child); }
                else if (node is JsonObject entry)
                {
                    // Shortcuts on the desktop of the other PC.
                    entry.Remove("shortcutPaths");
                    foreach (var (name, value) in entry.ToArray()) { if (Text(value) is { } text) entry[name] = Here(text); else if (value is not null) Visit(value); }
                }
            }

            static string? Text(JsonNode? node) => node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
        }
    }, cancellationToken);

    /// <summary>Call this before the library is opened. The library from before is kept next to it, with its lists.</summary>
    /// <returns>The lists of the new library, or null if none is waiting.</returns>
    /// <exception cref="IOException">Another EasyFlix uses the library. Nothing has changed.</exception>
    public LibraryBelongings? TakeIn(LibraryBelongings current)
    {
        if (!File.Exists(_waiting)) return null;
        var lists = JsonSerializer.Deserialize<LibraryBelongings>(File.ReadAllText(_waiting + ".json"))!;
        if (File.Exists(libraryPath))
            File.WriteAllText(Path.ChangeExtension(LibraryCopies.PutAside(libraryPath, "before"), ".json"), JsonSerializer.Serialize(current));
        File.Move(_waiting, libraryPath);
        File.Delete(_waiting + ".json");
        return lists;
    }

    // ---- The file ----

    private const string NotALibrary = "This file is not an EasyFlix library, or it is damaged.";

    private static bool IsZip(string path)
    {
        using var file = File.OpenRead(path);
        return file.ReadByte() == 'P' && file.ReadByte() == 'K';
    }

    private (DateTimeOffset, LibraryBelongings) Unpack(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        if (zip.GetEntry(Library) is not { } library || zip.GetEntry(Lists) is not { } lists) throw new InvalidDataException(NotALibrary);
        library.ExtractToFile(_looked);
        using var json = lists.Open();
        return (library.LastWriteTime, JsonSerializer.Deserialize<LibraryBelongings>(json) ?? throw new InvalidDataException(NotALibrary));
    }

    private (DateTimeOffset, LibraryBelongings) Copy(string path)
    {
        File.Copy(path, _looked);
        if (File.Exists(path + "-wal")) File.Copy(path + "-wal", _looked + "-wal");
        var lists = Path.ChangeExtension(path, ".json");
        return (File.GetLastWriteTime(path), (File.Exists(lists) ? JsonSerializer.Deserialize<LibraryBelongings>(File.ReadAllText(lists)) : null) ?? new("", "", ""));
    }

    private void UnpackPictures(string path, CancellationToken cancellationToken)
    {
        using var zip = ZipFile.OpenRead(path);
        foreach (var entry in zip.Entries.Where(entry => entry.FullName.StartsWith(Pictures, StringComparison.Ordinal)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var picture = Path.GetFullPath(Path.Combine(pictureFolder, entry.FullName[Pictures.Length..]));
            if (!PictureTypes.Contains(Path.GetExtension(picture).ToLowerInvariant()) || !IsIn(picture, pictureFolder) || File.Exists(picture)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(picture)!);
            entry.ExtractToFile(picture);
        }
    }

    private static void Forget(string library)
    {
        foreach (var end in new[] { "", "-wal", "-shm", "-journal" }) File.Delete(library + end);
    }

    // ---- Paths ----

    private static bool IsIn(string path, string folder)
        => path.Equals(folder, StringComparison.OrdinalIgnoreCase) || path.StartsWith(folder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);

    private static string? PictureName(string path)
        => path.IndexOf(PictureHome, StringComparison.OrdinalIgnoreCase) is >= 0 and var start ? path[(start + PictureHome.Length)..] : null;

    /// <summary>The same folder, here or on another drive, where the most of some of its files are.</summary>
    private static string? WhereIsIt(SqliteConnection library, string folder, IReadOnlyList<string> folders, IReadOnlyList<string> drives)
    {
        var places = folder.Length > 2 && folder[1] == ':' ? drives.Select(drive => Path.TrimEndingDirectorySeparator(Path.Combine(drive, folder[3..]))) : [];
        var files = Read(library, "SELECT Path FROM MediaFile WHERE RootPath = $folder AND Availability <> 2 ORDER BY Id LIMIT 20;", ("$folder", folder))
            .Select(row => Path.GetRelativePath(folder, row[0])).ToArray();
        return places.Where(place => !folders.Contains(place, StringComparer.OrdinalIgnoreCase)).Prepend(folder)
            .Select(place => (Place: place, Found: files.Count(file => File.Exists(Path.Combine(place, file)))))
            .Where(place => place.Found > 0 || (place.Place == folder && Directory.Exists(folder)))
            .OrderByDescending(place => place.Found).Select(place => place.Place).FirstOrDefault();
    }

    // ---- The library inside ----

    private static SqliteConnection Open(string path)
    {
        // Without the pool, so the file can be moved right after. Ids change in several tables, so the links are off.
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false, ForeignKeys = false }.ToString());
        connection.Open();
        return connection;
    }

    private static List<string[]> Read(SqliteConnection library, string sql, params (string Name, object Value)[] values)
    {
        using var command = library.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value);
        using var reader = command.ExecuteReader();
        var rows = new List<string[]>();
        while (reader.Read()) rows.Add([.. Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? string.Empty : reader.GetString(i))]);
        return rows;
    }

    private static long Number(SqliteConnection library, string sql) => long.TryParse(Read(library, sql)[0][0], out var number) ? number : 0;

    private static (string Table, string Name)[] PathColumns(SqliteConnection library) => Columns(library, "LIKE '%Path'");

    /// <summary>Asked from the file itself, because older versions had fewer tables.</summary>
    private static (string Table, string Name)[] Columns(SqliteConnection library, string like)
        => [.. Read(library, $"SELECT t.name, c.name FROM sqlite_master t JOIN pragma_table_info(t.name) c WHERE t.type = 'table' AND c.name {like};").Select(row => (Quote(row[0]), Quote(row[1])))];

    private static string Quote(string name) => '"' + name.Replace("\"", "\"\"") + '"';

    private static void Change(SqliteConnection library, string table, string column, Func<string, string> change)
    {
        // In two steps, because two drives can have swapped their letters. No path and no id starts with a question mark.
        foreach (var row in Read(library, $"SELECT rowid, {column} FROM {table} WHERE {column} IS NOT NULL;"))
            if (change(row[1]) is var value && value != row[1])
                Read(library, $"UPDATE {table} SET {column} = '?' || $value WHERE rowid = $row;", ("$value", value), ("$row", long.Parse(row[0])));
        Read(library, $"UPDATE {table} SET {column} = NULLIF(substr({column}, 2), '') WHERE {column} LIKE '?%';");
    }
}
