using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using EasyFlix.Core.Services;
using Microsoft.Win32;

namespace EasyFlix.App.Services;

/// <summary>Saves the library to one file and brings one in, for another PC.</summary>
public static class LibraryMove
{
    private const string Filter = $"EasyFlix library (*{LibraryFile.Ending})|*{LibraryFile.Ending}";
    private static readonly AppSettingsService Settings = new();
    private static readonly LibraryFile Library = new(CatalogLocation.DatabasePath, CatalogArtworkCacheService.Folder);

    public static async Task SaveAsync(BrowseWindow shell)
    {
        var dialog = new SaveFileDialog { Title = "Save library to a file", Filter = Filter, FileName = $"EasyFlix {DateTime.Now:yyyy-MM-dd}{LibraryFile.Ending}" };
        if (dialog.ShowDialog(shell) != true) return;
        try
        {
            shell.Say("Saving your library.");
            await Library.SaveAsync(dialog.FileName, Belongings());
            shell.Say("Your library is saved. Copy the file to the other PC and bring it in there.", "Show file", () => Process.Start("explorer.exe", $"/select,\"{dialog.FileName}\""));
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            shell.Say("Your library could not be saved. " + problem.Message);
        }
    }

    public static async Task BringInAsync(BrowseWindow shell)
    {
        var dialog = new OpenFileDialog { Title = "Bring a library in", Filter = Filter + "|Library of an older EasyFlix (easyflix*.db)|easyflix*.db" };
        if (dialog.ShowDialog(shell) != true) return;
        try
        {
            shell.Say("Looking into the file.");
            var found = await Library.OpenAsync(dialog.FileName, [.. DriveInfo.GetDrives().Where(drive => drive.IsReady).Select(drive => drive.Name)]);
            if (!AppDialog.Ask(shell, "Bring this library in?", About(found), "Bring it in")) return;
            shell.Say("Bringing your library in.");
            await Library.AcceptAsync(found);
            Process.Start(Environment.ProcessPath!);
            Application.Current.Shutdown();
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            shell.Say("The library could not be brought in. " + problem.Message);
        }
    }

    /// <summary>Call this before the library is opened.</summary>
    public static void TakeIn()
    {
        try
        {
            if (WithPatience() is not { } lists) return;
            Settings.Save(Settings.Load() with { SourceRoots = lists.Folders, ExcludedPaths = lists.Skipped, RemovedRoots = lists.Removed });
            // The lists of the library from before are in the file next to it.
            Directory.CreateDirectory(MediaIntakeManifestService.IntakeRoot);
            if (lists.PreparedLists is null) File.Delete(MediaIntakeManifestService.SavedManifestPath);
            else File.WriteAllText(MediaIntakeManifestService.SavedManifestPath, lists.PreparedLists);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or JsonException)
        {
            AppDialog.Tell(null, "The library could not be brought in yet", $"{problem.Message}\n\nClose other EasyFlix windows and start EasyFlix again.");
        }
    }

    // The window that asked for this may still be closing.
    private static LibraryBelongings? WithPatience()
    {
        for (var tries = 0; ; tries++)
        {
            try { return Library.TakeIn(Belongings()); }
            catch (IOException) when (tries < 25) { Thread.Sleep(200); }
        }
    }

    private static LibraryBelongings Belongings()
    {
        var settings = Settings.Load();
        var lists = MediaIntakeManifestService.SavedManifestPath;
        return new(settings.SourceRoots, settings.ExcludedPaths, settings.RemovedRoots, File.Exists(lists) ? File.ReadAllText(lists) : null);
    }

    private static string About(IncomingLibrary found)
    {
        var text = $"It has {(found.Titles == 1 ? "1 title" : $"{found.Titles:N0} titles")} and was saved on {found.Saved.LocalDateTime:D}.";
        foreach (var folder in found.Folders.Where(folder => folder.Now is not null && folder.Now != folder.Before).Take(4))
            text += $"\n\n{LibraryFolders.Short(folder.Before)} is {LibraryFolders.Short(folder.Now!)} on this PC.";
        var away = found.Folders.Where(folder => folder.Now is null).Select(folder => LibraryFolders.Short(folder.Before)).ToArray();
        if (away.Length > 0)
            text += $"\n\nNot connected: {string.Join(", ", away.Take(3))}{(away.Length > 3 ? $" and {away.Length - 3} more" : string.Empty)}. Connect it later, or add the folder again if it has moved.";
        return text + "\n\nEasyFlix starts again with this library. The one on this PC is kept next to it, not deleted.";
    }
}
