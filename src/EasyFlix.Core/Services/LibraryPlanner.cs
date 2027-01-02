using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

public sealed record LibraryAction(MediaItem Item, string ShortcutPath, bool AlreadyExists);

public sealed class LibraryPlanner
{
    public IReadOnlyList<LibraryAction> BuildPlan(IEnumerable<MediaItem> items, string libraryPath)
    {
        var root = Path.GetFullPath(libraryPath);
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return items.Where(item => item.IsSelected).Select(item =>
        {
            var category = item.Kind switch
            {
                MediaKind.Anime => "Anime Series",
                MediaKind.TvShow => "TV Shows",
                _ => string.Empty
            };
            var folder = string.IsNullOrEmpty(category) ? root : Path.Combine(root, category);
            var name = string.IsNullOrWhiteSpace(item.SuggestedName) ? item.OriginalName : item.SuggestedName;
            // Every show has a "Season 01".
            if (item.SeriesGroup.Length > 0 && !name.Contains(item.SeriesTitle, StringComparison.OrdinalIgnoreCase)) name = $"{item.SeriesTitle} {name}";
            var safeName = string.Concat(name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
            var shortcut = Path.Combine(folder, safeName + ".lnk");
            for (var copy = 2; !taken.Add(shortcut); copy++) shortcut = Path.Combine(folder, $"{safeName} ({copy}).lnk");
            return new LibraryAction(item, shortcut, File.Exists(shortcut));
        }).ToArray();
    }
}
