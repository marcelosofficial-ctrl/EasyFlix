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

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
