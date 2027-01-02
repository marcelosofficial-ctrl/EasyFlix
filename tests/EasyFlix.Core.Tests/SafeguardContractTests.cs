namespace EasyFlix.Core.Tests;

/// <summary>Faults found in the final review. The window itself can't run in these tests, so they hold on to the code.</summary>
public sealed class SafeguardContractTests
{
    private static string Between(string text, string from, string to)
    {
        var start = text.IndexOf(from, StringComparison.Ordinal);
        var end = text.IndexOf(to, start + 1, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, $"{from} was not found");
        return text[start..end];
    }

    [Fact]
    public void GoingBackFromATitle_KeepsTheSearchItWasOpenedFrom()
    {
        var back = Between(RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs"), "private bool GoBack()", "// ---- A title above the page");

        Assert.True(back.IndexOf("CloseTitle(restore: true)", StringComparison.Ordinal) < back.IndexOf("ClearSearch()", StringComparison.Ordinal));
    }

    [Fact]
    public void EscapeInATableCell_BelongsToTheCell()
    {
        var keys = Between(RepositoryRoot.Read("src", "EasyFlix.App", "BrowseWindow.xaml.cs"), "private void BrowseWindow_PreviewKeyDown", "private bool GoBack()");

        Assert.Contains("e.Key == Key.Escape && !IsEditingCell", keys);
    }

    [Fact]
    public void AnUnexpectedError_IsShownInsteadOfClosingTheWindow()
    {
        var app = RepositoryRoot.Read("src", "EasyFlix.App", "App.xaml.cs");

        Assert.Contains("DispatcherUnhandledException +=", app);
        Assert.Contains("EasyFlix could not start", app);
    }

    // Windows also looks for ffprobe and ffmpeg in the current folder, and that can be a folder of downloads.
    [Fact]
    public void HelperPrograms_AreNeverTakenFromTheCurrentFolder()
    {
        var start = Between(RepositoryRoot.Read("src", "EasyFlix.App", "App.xaml.cs"), "private async void App_Startup", "new BrowseWindow()");

        Assert.Contains("Environment.SetEnvironmentVariable(\"NoDefaultCurrentDirectoryInExePath\", \"1\");", start);

        // EasyFlix looks for the players itself, and an entry like "." in PATH also means the current folder.
        var players = RepositoryRoot.Read("src", "EasyFlix.App", "Services", "PlaybackSettingsService.cs");
        Assert.Equal(2, players.Split("if (!Path.IsPathFullyQualified(path)) return;").Length - 1);
    }

    // Saved entries are applied again at every folder check, so one that fails must not stop the others.
    [Fact]
    public void OneEntryOfAPreparedListThatFails_DoesNotStopTheRest()
    {
        var service = RepositoryRoot.Read("src", "EasyFlix.App", "Services", "MediaIntakeManifestService.cs");
        var apply = Between(service, "public async Task<MediaIntakeManifestReport> ApplyDocumentAsync", "private static");

        Assert.Contains("catch (Exception ex) when (", apply);
    }

    // It stops at names outside the PC's code page, such as Japanese or Arabic ones.
    [Theory]
    [InlineData("MediaIntakeManifestService.cs")]
    [InlineData("LegacyLibraryImportCoordinator.cs")]
    [InlineData("ShortcutLibraryService.cs")]
    public void Shortcuts_AreNotReadOrWrittenThroughWindowsScriptHost(string file)
    {
        Assert.DoesNotContain("WScript.Shell", RepositoryRoot.Read("src", "EasyFlix.App", "Services", file));
    }

    [Fact]
    public void ThePreparedListReader_TakesTheSameFilesAsTheDoubleClick()
    {
        var service = RepositoryRoot.Read("src", "EasyFlix.App", "Services", "MediaIntakeManifestService.cs");

        Assert.Contains("!MediaHandoffLaunchContract.IsTextList(path)", service);
        Assert.DoesNotContain("Add Media Center", service);
    }
}
