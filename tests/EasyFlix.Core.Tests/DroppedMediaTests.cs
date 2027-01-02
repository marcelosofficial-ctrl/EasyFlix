using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

public sealed class DroppedMediaTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "easyflix-drop-" + Guid.NewGuid().ToString("N"));

    private static DroppedMedia Read(params string[] paths) => DroppedMedia.Read(paths, path => !Path.HasExtension(path));

    [Fact]
    public void Folder_IsOfferedAsItIs()
    {
        var dropped = Read(@"D:\Movies");

        Assert.Equal([@"D:\Movies"], dropped.Folders);
        Assert.Null(dropped.Video);
    }

    [Fact]
    public void Video_OffersTheFolderItIsIn()
    {
        var dropped = Read(@"D:\Movies\Ember Road.mkv");

        Assert.Equal([@"D:\Movies"], dropped.Folders);
        Assert.Equal("Ember Road.mkv", dropped.Video);
    }

    [Fact]
    public void SeveralItems_AreJoinedIntoTheFewestFolders()
        => Assert.Equal([@"D:\Movies", @"E:\Shows"],
            Read(@"D:\Movies\Kids", @"D:\Movies", @"D:\Movies\a.mp4", @"E:\Shows", @"e:\shows\").Folders);

    [Theory]
    [InlineData("batch.easyflixhandoff")]
    [InlineData("batch.TXT")]
    [InlineData("batch.json")]
    public void PreparedList_IsRecognized(string name)
    {
        var dropped = Read(@"C:\Lists\" + name);

        Assert.Equal(@"C:\Lists\" + name, dropped.List);
        Assert.Empty(dropped.Folders);
    }

    [Theory]
    [InlineData(@"C:\a.pdf")]
    [InlineData(@"C:\a.txt", @"C:\b.txt")]
    public void AnythingElse_IsNothingToAdd(params string[] paths)
    {
        var dropped = Read(paths);

        Assert.Empty(dropped.Folders);
        Assert.Null(dropped.List);
    }

    [Fact]
    public void HasVideos_LooksInsideSubfolders()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "Kids", "Old"));
        File.WriteAllText(Path.Combine(_folder, "notes.txt"), "");
        Assert.False(MediaScanner.HasVideos(_folder));

        File.WriteAllText(Path.Combine(_folder, "Kids", "Old", "film.MKV"), "");
        Assert.True(MediaScanner.HasVideos(_folder));
    }

    [Fact]
    public void Restore_BringsBackOnlyTheFoldersThatHoldTheseFiles()
        => Assert.Equal([@"E:\Shows"],
            LibraryFolders.Restore([@"D:\Movies", @"E:\Shows"], [@"d:\movies\Ember Road\a.mkv", @"D:\Movies 2\b.mkv"]));

    [Theory]
    [InlineData("", new string[0])]
    [InlineData(@"D:\Movies is back in EasyFlix.", new[] { @"D:\Movies" })]
    [InlineData("2 folders are back in EasyFlix.", new[] { @"D:\Movies", @"E:\Shows" })]
    public void BackAgain_SaysWhichFolderCameBack(string expected, string[] folders)
        => Assert.Equal(expected, LibraryFolders.BackAgain(folders));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }
}
