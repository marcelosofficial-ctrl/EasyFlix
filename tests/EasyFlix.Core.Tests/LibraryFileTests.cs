using System.IO.Compression;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Tests;

/// <summary>A library goes into one file and comes out on another PC, where the drives can have other letters.</summary>
public sealed class LibraryFileTests : IDisposable
{
    private readonly string _temp = Directory.CreateTempSubdirectory("easyflix-move-").FullName;
    private readonly string _file;
    private readonly Pc _old;
    private readonly Pc _new;

    public LibraryFileTests()
    {
        _file = Path.Combine(_temp, "My library" + LibraryFile.Ending);
        _old = new Pc(Path.Combine(_temp, "old"));
        _new = new Pc(Path.Combine(_temp, "new"));
    }

    [Fact]
    public async Task TheFileHoldsTheLibraryAndItsPictures_AndNothingElse()
    {
        await FillAsync(_old, Path.Combine(_temp, "D", "Movies"));
        // Keys lie in the folder above the pictures. They belong to this PC.
        File.WriteAllText(Path.Combine(_old.Home, "EasyFlix", "secrets.json"), "key");
        File.WriteAllText(Path.Combine(_old.Pictures, "unused.jpg"), "unused");

        await _old.File.SaveAsync(_file, _old.Lists);

        using var zip = ZipFile.OpenRead(_file);
        Assert.Equal(["library.db", "library.json", "pictures/manual/vesper-manual.png", "pictures/vesper.jpg"], zip.Entries.Select(entry => entry.FullName).Order());
        Assert.Equal([_file], Directory.GetFiles(_temp));
        Assert.Equal(["easyflix.db", "easyflix.db-shm", "easyflix.db-wal"], Directory.GetFiles(Path.GetDirectoryName(_old.Library)!).Select(Path.GetFileName).Order());
    }

    [Fact]
    public async Task OnAnotherPcWithAnotherDriveLetter_NothingTheUserMadeIsLost()
    {
        var before = Path.Combine(_temp, "D", "Movies");
        var drive = Path.Combine(_temp, "E");
        var now = Path.Combine(drive, before[3..]);
        await FillAsync(_old, before);
        await _old.File.SaveAsync(_file, _old.Lists with
        {
            Skipped = Path.Combine(before, "Extras"), Removed = @"Q:\Old",
            PreparedLists = $$"""{"version":1,"entries":[{"title":"Vesper","mediaPaths":[{{Json(Path.Combine(before, "Vesper (2022).mkv"))}}],"shortcutPaths":["C:\\Users\\old\\Desktop\\Vesper.lnk"]}]}"""
        });
        Directory.CreateDirectory(Path.GetDirectoryName(now)!);
        Directory.Move(before, now);
        // Another disk format can change the dates, so they must not matter.
        foreach (var video in Directory.GetFiles(now)) File.SetLastWriteTimeUtc(video, DateTime.UtcNow.AddHours(-9));

        var found = await _new.File.OpenAsync(_file, [drive]);
        Assert.Equal((2, new FolderHere(before, now)), (found.Titles, Assert.Single(found.Folders)));
        await _new.File.AcceptAsync(found);
        var lists = _new.File.TakeIn(new("", "", ""))!;

        Assert.Equal((now, Path.Combine(now, "Extras"), @"Q:\Old"), (lists.Folders, lists.Skipped, lists.Removed));
        Assert.Contains(Json(Path.Combine(now, "Vesper (2022).mkv")), lists.PreparedLists);
        Assert.DoesNotContain(".lnk", lists.PreparedLists);

        var store = new CatalogStore(_new.Library);
        await new CatalogReconciler(store).ReconcileAsync(new ScanOptions([now], [], null!));
        var titles = await store.LoadTitleSummariesAsync();
        Assert.Equal(["Iron Orchard", "Vesper"], titles.Select(title => title.DisplayTitle).Order());
        Assert.All(titles, title => Assert.Equal(CatalogAvailability.Online, title.Availability));
        var vesper = titles.Single(title => title.DisplayTitle == "Vesper");
        Assert.Equal(Path.Combine(_new.Pictures, "vesper.jpg"), vesper.ArtworkPath);
        Assert.Equal("poster", File.ReadAllText(vesper.ArtworkPath!));
        Assert.Equal(Path.Combine(_new.Pictures, "manual", "vesper-manual.png"), vesper.BackdropPath);
        Assert.True(await store.IsTitleFavoriteAsync(vesper.Id));
        var iron = (await store.LoadTitleDetailsAsync(titles.Single(title => title != vesper).Id))!.MovieFiles.Single();
        Assert.Equal(1234, (await store.LoadPlaybackProgressAsync(iron.Id))!.Value.PositionSeconds);
        var ticket = Assert.Single(await new TicketBook(store).LoadAsync());
        Assert.Equal("Lena and Tom", ticket.Note);
        Assert.Equal((await store.LoadTitleDetailsAsync(vesper.Id))!.MovieFiles.Single().Id, ticket.MediaFileId);
        Assert.Equal(0L, await ScalarAsync(_new.Library, "SELECT COUNT(*) FROM pragma_foreign_key_check;"));
        Assert.Equal(1L, await ScalarAsync(_new.Library, "SELECT COUNT(*) FROM LibraryRoot;"));
    }

    [Fact]
    public async Task TwoDrivesThatSwappedLettersDoNotMix()
    {
        string one = Path.Combine(_temp, "1"), two = Path.Combine(_temp, "2"), aside = Path.Combine(_temp, "3");
        await _old.AddAsync(one, "Vesper (2022).mkv", 11);
        await _old.AddAsync(two, "Iron Orchard (2019).mkv", 12);
        await _old.File.SaveAsync(_file, new($"{one}\n{two}", "", ""));
        var found = await _new.File.OpenAsync(_file, []);
        Directory.Move(one, aside);
        Directory.Move(two, one);
        Directory.Move(aside, two);

        await _new.File.AcceptAsync(found with { Folders = [new(one, two), new(two, one)] });
        _new.File.TakeIn(new("", "", ""));

        Assert.Equal(
            [Path.Combine(one, "Iron Orchard (2019).mkv"), Path.Combine(two, "Vesper (2022).mkv")],
            (await PathsAsync(_new.Library)).Order());
        Assert.Equal(0L, await ScalarAsync(_new.Library, "SELECT COUNT(*) FROM pragma_foreign_key_check;"));
        foreach (var (id, path) in await FilesAsync(_new.Library)) Assert.Equal(CatalogIdentity.FileId(path), id);
    }

    [Fact]
    public async Task AFolderThatIsNotConnectedStaysAsItIs_AndAFolderOfTheSameNameIsNotTaken()
    {
        var before = Path.Combine(_temp, "D", "Movies");
        var drive = Path.Combine(_temp, "E");
        await FillAsync(_old, before);
        await _old.File.SaveAsync(_file, _old.Lists);
        Directory.Move(before, Path.Combine(_temp, "unplugged"));
        // Same place on another drive, other films.
        Directory.CreateDirectory(Path.Combine(drive, before[3..]));

        var found = await _new.File.OpenAsync(_file, [drive]);

        Assert.Equal(new FolderHere(before, null), Assert.Single(found.Folders));
        await _new.File.AcceptAsync(found);
        Assert.Equal(before, _new.File.TakeIn(new("", "", ""))!.Folders);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("empty")]
    [InlineData("zip")]
    [InlineData("database")]
    [InlineData("cut")]
    [InlineData("newer")]
    [InlineData("trigger")]
    public async Task AWrongFileIsRefusedAndChangesNothing(string kind)
    {
        await FillAsync(_old, Path.Combine(_temp, "D", "Movies"));
        await _new.AddAsync(Path.Combine(_temp, "here"), "Copper Sun (2010).mkv", 9);
        switch (kind)
        {
            case "text": await File.WriteAllTextAsync(_file, "Vesper, Iron Orchard"); break;
            case "empty": await File.WriteAllTextAsync(_file, ""); break;
            case "zip": using (var zip = ZipFile.Open(_file, ZipArchiveMode.Create)) zip.CreateEntry("holiday.jpg"); break;
            case "database": await RunAsync(_file, "CREATE TABLE Songs(Id TEXT);"); break;
            case "cut":
                await _old.File.SaveAsync(_file, _old.Lists);
                await File.WriteAllBytesAsync(_file, (await File.ReadAllBytesAsync(_file))[..4000]);
                break;
            case "newer":
                await new CatalogStore(_old.Library).BackupAsync(_file);
                await RunAsync(_file, "INSERT INTO SchemaInfo VALUES (2, '');");
                break;
            case "trigger":
                await new CatalogStore(_old.Library).BackupAsync(_file);
                await RunAsync(_file, "CREATE TRIGGER t AFTER UPDATE ON MediaTitle BEGIN DELETE FROM MediaTitle; END;");
                break;
        }

        await Assert.ThrowsAsync<InvalidDataException>(() => _new.File.OpenAsync(_file, []));

        Assert.Null(_new.File.TakeIn(new("", "", "")));
        Assert.Equal("Copper Sun", Assert.Single(await new CatalogStore(_new.Library).LoadTitleSummariesAsync()).DisplayTitle);
    }

    [Fact]
    public async Task PicturesCanOnlyLandInThePictureFolder()
    {
        await FillAsync(_old, Path.Combine(_temp, "D", "Movies"));
        await _old.File.SaveAsync(_file, _old.Lists);
        using (var zip = ZipFile.Open(_file, ZipArchiveMode.Update))
            foreach (var name in new[] { "pictures/../../evil.jpg", "pictures/C:/evil.jpg", "pictures/evil.exe", "evil.jpg" })
                zip.CreateEntry(name);

        await _new.File.AcceptAsync(await _new.File.OpenAsync(_file, []));

        Assert.Equal(["vesper-manual.png", "vesper.jpg"], Directory.GetFiles(_new.Home, "*", SearchOption.AllDirectories).Where(path => !path.Contains("catalog")).Select(Path.GetFileName).Order());
        Assert.Empty(Directory.GetFiles(_temp, "evil*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task ALibraryInUseWaits_ThenItIsPutAsideAndCanComeBack()
    {
        var movies = Path.Combine(_temp, "D", "Movies");
        await FillAsync(_old, movies);
        await _old.File.SaveAsync(_file, _old.Lists);
        var here = Path.Combine(_temp, "here");
        await _new.AddAsync(here, "Copper Sun (2010).mkv", 9);
        await _new.File.AcceptAsync(await _new.File.OpenAsync(_file, []));
        var lists = new LibraryBelongings(here, "", "", """{"version":1,"entries":[]}""");

        await using (var user = new SqliteConnection($"Data Source={_new.Library};Pooling=False"))
        {
            await user.OpenAsync();
            new SqliteCommand("SELECT COUNT(*) FROM MediaTitle;", user).ExecuteScalar();
            Assert.ThrowsAny<IOException>(() => _new.File.TakeIn(lists));
            Assert.Equal("Copper Sun", Assert.Single(await new CatalogStore(_new.Library).LoadTitleSummariesAsync()).DisplayTitle);
        }

        Assert.Equal(movies, _new.File.TakeIn(lists)!.Folders);
        Assert.Equal(2, (await new CatalogStore(_new.Library).LoadTitleSummariesAsync()).Count);
        Assert.Null(_new.File.TakeIn(lists));

        var aside = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(_new.Library)!, "easyflix before *.db"));
        await _new.File.AcceptAsync(await _new.File.OpenAsync(aside, []));
        Assert.Equal(lists, _new.File.TakeIn(new("", "", "")));
        Assert.Equal("Copper Sun", Assert.Single(await new CatalogStore(_new.Library).LoadTitleSummariesAsync()).DisplayTitle);
    }

    [Fact]
    public async Task TheBareLibraryOfAnOlderVersionWorksToo_AndLostPicturesAreLookedForAgain()
    {
        await FillAsync(_old, Path.Combine(_temp, "D", "Movies"));
        var bare = Path.Combine(_temp, "easyflix.db");
        await new CatalogStore(_old.Library).BackupAsync(bare);
        await RunAsync(bare, "DROP TABLE Ticket; DROP TABLE LookupState; DROP TABLE FileLength;");

        var found = await _new.File.OpenAsync(bare, []);
        await _new.File.AcceptAsync(found);
        _new.File.TakeIn(new("", "", ""));

        var titles = await new CatalogStore(_new.Library).LoadTitleSummariesAsync();
        Assert.Equal(2, titles.Count);
        Assert.All(titles, title => Assert.Null(title.ArtworkPath));
        Assert.True(File.Exists(bare));
    }

    [Fact]
    public async Task SavingTheLibrary_WaitsWhenTheFileIsBusyForAMoment()
    {
        await FillAsync(_old, Path.Combine(_temp, "D", "Movies"));
        var (busy, copy) = (Path.Combine(_temp, "busy.db"), Path.Combine(_temp, "copy.db"));
        await new CatalogStore(_old.Library).BackupAsync(busy);

        await using var other = new SqliteConnection($"Data Source={busy};Pooling=False");
        await other.OpenAsync();
        await new SqliteCommand("BEGIN EXCLUSIVE;", other).ExecuteNonQueryAsync();
        var saving = Task.Run(() => new CatalogStore(busy).BackupAsync(copy));
        await Task.Delay(300);
        await new SqliteCommand("COMMIT;", other).ExecuteNonQueryAsync();
        await saving;

        Assert.Equal(2, (await new CatalogStore(copy).LoadTitleSummariesAsync()).Count);
    }

    /// <summary>Two films, one seen to the end with a note and a picture, one started.</summary>
    private static async Task FillAsync(Pc pc, string folder)
    {
        var vesper = await pc.AddAsync(folder, "Vesper (2022).mkv", 11);
        var iron = await pc.AddAsync(folder, "Iron Orchard (2019).mkv", 12);
        var store = new CatalogStore(pc.Library);
        foreach (var second in new double[] { 3000, 5800 }) await store.SavePlaybackProgressAsync(vesper, second, 6000);
        await store.SavePlaybackProgressAsync(iron, 1234, 6000);
        var book = new TicketBook(store);
        await book.WriteAsync(Assert.Single(await book.LoadAsync()).Id, "Lena and Tom");
        var title = (await store.LoadTitleSummariesAsync()).Single(title => title.DisplayTitle == "Vesper").Id;
        await store.SetTitleFavoriteAsync(title, true);
        File.WriteAllText(Path.Combine(pc.Pictures, "vesper.jpg"), "poster");
        File.WriteAllText(Path.Combine(pc.Pictures, "manual", "vesper-manual.png"), "wide");
        await RunAsync(pc.Library, $"UPDATE MediaTitle SET ArtworkPath = '{Path.Combine(pc.Pictures, "vesper.jpg")}', BackdropPath = '{Path.Combine(pc.Pictures, "manual", "vesper-manual.png")}' WHERE Id = '{title}';");
    }

    private static string Json(string text) => System.Text.Json.JsonSerializer.Serialize(text);

    private static async Task<IReadOnlyList<string>> PathsAsync(string library) => (await FilesAsync(library)).Select(file => file.Path).ToArray();

    private static async Task<IReadOnlyList<(string Id, string Path)>> FilesAsync(string library)
    {
        await using var connection = new SqliteConnection($"Data Source={library};Pooling=False");
        await connection.OpenAsync();
        await using var reader = await new SqliteCommand("SELECT Id, Path FROM MediaFile;", connection).ExecuteReaderAsync();
        var files = new List<(string, string)>();
        while (await reader.ReadAsync()) files.Add((reader.GetString(0), reader.GetString(1)));
        return files;
    }

    private static async Task<object?> ScalarAsync(string library, string sql)
    {
        await using var connection = new SqliteConnection($"Data Source={library};Pooling=False");
        await connection.OpenAsync();
        return await new SqliteCommand(sql, connection).ExecuteScalarAsync();
    }

    private static async Task RunAsync(string library, string sql) => await ScalarAsync(library, sql);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_temp, recursive: true);
    }

    private sealed class Pc
    {
        public Pc(string home)
        {
            Home = home;
            Pictures = Path.Combine(home, "EasyFlix", "artwork");
            Library = Path.Combine(home, "EasyFlix", "catalog", "easyflix.db");
            Directory.CreateDirectory(Path.Combine(Pictures, "manual"));
            File = new LibraryFile(Library, Pictures);
        }

        public string Home { get; }
        public string Pictures { get; }
        public string Library { get; }
        public LibraryFile File { get; }
        public LibraryBelongings Lists { get; private set; } = new("", "", "");

        public async Task<string> AddAsync(string folder, string name, int size)
        {
            Directory.CreateDirectory(folder);
            var video = Path.Combine(folder, name);
            await System.IO.File.WriteAllBytesAsync(video, new byte[size]);
            await new CatalogReconciler(new CatalogStore(Library)).ReconcileAsync(new ScanOptions([folder], [], null!));
            Lists = Lists with { Folders = folder };
            return CatalogIdentity.FileId(video);
        }
    }
}
