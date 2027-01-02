using System.Runtime.Versioning;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

[SupportedOSPlatform("windows")]
public sealed class WindowsShortcutTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("easyflix-shortcut-").FullName;

    // The script object of Windows, used before, stopped at the first path outside the code page of the PC.
    [Theory]
    [InlineData("Copper Sun (2010)")]
    [InlineData("مدينة الضوء (2018)")]
    [InlineData("静かな海の記憶 (2019)")]
    public void KeepsEveryAlphabet(string title)
    {
        var target = Directory.CreateDirectory(Path.Combine(_folder, title)).FullName;
        var file = Path.Combine(_folder, title + ".lnk");
        var shortcut = new WindowsShortcut(target, _folder, $"EasyFlix: {title}", Path.Combine(target, "cover.ico"));

        shortcut.Save(file);

        Assert.Equal(shortcut, WindowsShortcut.Load(file));
    }

    [Fact]
    public void WithoutAnIcon_ReadsBackWithoutOne()
    {
        var file = Path.Combine(_folder, "plain.lnk");
        new WindowsShortcut(_folder, _folder, "EasyFlix: plain", null).Save(file);

        Assert.Null(WindowsShortcut.Load(file).Icon);
    }

    [Fact]
    public void Repair_WritesOnlyWhatIsMissingOrDifferent()
    {
        var file = Path.Combine(_folder, "new folder", "静かな海 (2020).lnk");
        var shortcut = new WindowsShortcut(_folder, _folder, "EasyFlix: 静かな海", Path.Combine(_folder, "cover.ico"));

        Assert.Equal(ShortcutChange.Created, shortcut.Repair(file));
        Assert.Equal(ShortcutChange.None, shortcut.Repair(file));
        // A list may write a folder in other capitals than Windows does.
        var capitals = shortcut with { Target = _folder.ToUpperInvariant(), WorkingDirectory = _folder.ToUpperInvariant() };
        capitals.Repair(file);
        Assert.Equal(ShortcutChange.None, capitals.Repair(file));
        shortcut.Repair(file);
        // Without a picture of its own it keeps the one the shortcut has.
        Assert.Equal(ShortcutChange.None, (shortcut with { Icon = null }).Repair(file));
        Assert.Equal(ShortcutChange.Updated, (shortcut with { Description = "EasyFlix: Low Tide" }).Repair(file));
        Assert.Equal(shortcut with { Description = "EasyFlix: Low Tide" }, WindowsShortcut.Load(file));
    }

    // The path can come from a prepared list. A slip there must not replace a video.
    [Fact]
    public void Repair_NeverWritesOverAnotherKindOfFile()
    {
        var video = Path.Combine(_folder, "Low Tide.mkv");
        File.WriteAllText(video, "video");

        Assert.Throws<ArgumentException>(() => new WindowsShortcut(_folder, _folder, "EasyFlix", null).Repair(video));
        Assert.Equal("video", File.ReadAllText(video));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
