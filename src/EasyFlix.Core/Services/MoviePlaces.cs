using System.IO.Enumeration;

namespace EasyFlix.Core.Services;

/// <summary>A folder or a whole drive that looks like someone's movies.</summary>
/// <param name="More">There was no time to count all of them.</param>
public sealed record MoviePlace(string Folder, int Videos, bool More = false)
{
    private string Drive => "Drive " + Path.GetPathRoot(Folder)!.TrimEnd('\\', ':');
    private bool IsDrive => Path.GetPathRoot(Folder) == Folder;

    public string Name => IsDrive ? Drive : Path.GetFileName(Folder);

    public string About
    {
        get
        {
            var where = IsDrive ? "The whole drive" : Folder.AsSpan(2).StartsWith(@"\Users\", StringComparison.OrdinalIgnoreCase) ? "Your Windows folder" : Drive;
            return $"{where} · {(More ? "more than " : string.Empty)}{(Videos == 1 ? "1 video" : $"{Videos:N0} videos")}";
        }
    }
}

/// <summary>
/// Looks for the places where the movies probably are, so a new owner only has to say yes. It reads names and sizes,
/// opens no file, and nothing of it leaves the PC.
/// </summary>
public static class MoviePlaces
{
    /// <summary>Shorter ones are clips from a phone, trailers and the insides of games.</summary>
    private const long SmallestFilm = 50L * 1024 * 1024;
    /// <summary>With more folders than this the whole drive is the easier answer.</summary>
    private const int MostFolders = 3;

    private static readonly HashSet<string> NotForFilms = new(StringComparer.OrdinalIgnoreCase)
    {
        "Windows", "Windows.old", "Program Files", "Program Files (x86)", "ProgramData", "Users", "AppData", "$Recycle.Bin", "System Volume Information",
        "Recovery", "PerfLogs", "SteamLibrary", "steamapps", "XboxGames", "Epic Games", "GOG Games", "Riot Games", "Games", "node_modules"
    };

    /// <param name="folders">Folders that are a place of their own, like the Videos folder of Windows.</param>
    /// <param name="drives">Drives whose folders are looked through.</param>
    public static IReadOnlyList<MoviePlace> Find(IReadOnlyList<string> folders, IReadOnlyList<string> drives, CancellationToken cancellationToken = default)
    {
        var found = folders.Select(Look).ToList();
        foreach (var drive in drives)
        {
            var inside = Read(drive, deep: false, folders: true, cancellationToken)
                .Where(folder => !folders.Contains(folder, StringComparer.OrdinalIgnoreCase)).Select(Look).Where(place => place.Videos > 0).ToArray();
            var loose = Read(drive, deep: false, folders: false, cancellationToken).Count();
            var isOne = (loose > 0 || inside.Length > MostFolders) && !Directory.Exists(Path.Combine(drive, "Windows"));
            if (isOne)
            {
                MoviePlace[] parts = [.. inside, .. found.Where(place => PathSafety.IsSameOrDescendant(place.Folder, drive))];
                found.Add(new(drive, loose + parts.Sum(place => place.Videos), parts.Any(place => place.More)));
            }
            else found.AddRange(inside);
        }

        return [.. found.Where(place => place.Videos > 0 && !found.Any(other => other != place && PathSafety.IsSameOrDescendant(place.Folder, other.Folder)))
            .OrderByDescending(place => place.Videos)];

        MoviePlace Look(string folder) => new(folder, Read(folder, deep: true, folders: false, cancellationToken).Count(), cancellationToken.IsCancellationRequested);
    }

    /// <summary>The films in a folder, or the folders in it that may hold some. What cannot be read is left out.</summary>
    private static IEnumerable<string> Read(string folder, bool deep, bool folders, CancellationToken cancellationToken)
    {
        bool MayHoldFilms(ref FileSystemEntry entry)
            => !cancellationToken.IsCancellationRequested && !entry.FileName.StartsWith(".") && !NotForFilms.Contains(entry.FileName.ToString());

        if (!Directory.Exists(folder)) return [];
        return new FileSystemEnumerable<string>(folder, (ref FileSystemEntry entry) => entry.ToFullPath(), new EnumerationOptions
        {
            RecurseSubdirectories = deep,
            MaxRecursionDepth = 8,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint
        })
        {
            ShouldRecursePredicate = MayHoldFilms,
            ShouldIncludePredicate = (ref FileSystemEntry entry) => entry.IsDirectory
                ? folders && MayHoldFilms(ref entry)
                : !folders && entry.Length >= SmallestFilm && entry.FileName.ToString() is var name && MediaNameParser.IsVideo(name) && !MediaScanner.IsIgnoredCameraClip(name)
        };
    }
}
