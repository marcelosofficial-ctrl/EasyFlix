using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Services;

/// <param name="Failed">Shortcuts Windows did not accept. The others were still made.</param>
public sealed record ApplySummary(int Created, int Updated, int Skipped, int Missing, int Failed, string LogPath);

public sealed class ShortcutLibraryService
{
    public ApplySummary Apply(IEnumerable<LibraryAction> plan, string libraryPath, CancellationToken cancellationToken = default)
    {
        var log = new List<(string SourcePath, string ShortcutPath, string Status)>();
        foreach (var action in plan)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string status;
            try { status = Apply(action); }
            catch (Exception ex) when (ex is COMException or ArgumentException or IOException or UnauthorizedAccessException) { status = "Failed: " + ex.Message; }
            log.Add((action.Item.SourcePath, action.ShortcutPath, status));
        }

        var logFolder = Path.Combine(libraryPath, ".reelshelf", "logs");
        Directory.CreateDirectory(logFolder);
        var logPath = Path.Combine(logFolder, $"apply-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        File.WriteAllText(logPath, JsonSerializer.Serialize(log.Select(row => new { row.SourcePath, row.ShortcutPath, row.Status }), new JsonSerializerOptions { WriteIndented = true }));
        int Count(string status) => log.Count(row => row.Status.StartsWith(status));
        return new ApplySummary(Count("Created"), Count("Updated"), Count("Current"), Count("MissingTarget"), Count("Failed"), logPath);
    }

    private static string Apply(LibraryAction action)
    {
        MediaItem item = action.Item;
        if (!File.Exists(item.SourcePath) && !Directory.Exists(item.SourcePath)) return "MissingTarget";

        Directory.CreateDirectory(Path.GetDirectoryName(action.ShortcutPath)!);
        var existed = File.Exists(action.ShortcutPath);
        var before = existed ? WindowsShortcut.Load(action.ShortcutPath) : null;
        var wanted = new WindowsShortcut(
            item.SourcePath,
            item.IsFolder ? item.SourcePath : Path.GetDirectoryName(item.SourcePath)!,
            $"EasyFlix: {item.SuggestedName}",
            File.Exists(item.ArtworkPath) ? item.ArtworkPath : before?.Icon);
        if (wanted == before) return "Current";
        wanted.Save(action.ShortcutPath);
        return existed ? "Updated" : "Created";
    }
}
