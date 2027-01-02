using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.Core.Tests;

/// <summary>
/// Reads names.tsv: a file, its kind (M, T or A), its title, and its year or its season and episode.
/// All files lie in one library, once added as one folder and once folder by folder, as people do both.
/// </summary>
public sealed class NameListTests(NameListTests.Shelf shelf) : IClassFixture<NameListTests.Shelf>
{
    public static TheoryData<string, bool> Names()
    {
        var data = new TheoryData<string, bool>();
        foreach (var line in Shelf.Lines)
        {
            data.Add(line, false);
            data.Add(line, true);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void ReadsTheName(string line, bool folderByFolder)
    {
        var want = line.Split('\t');
        Assert.Equal(string.Join(" | ", want[1], Plain(want[2]), string.Join(" ", want[3..]).Trim()), shelf.Read(want[0], folderByFolder));
    }

    /// <summary>Capital letters and punctuation are a matter of taste.</summary>
    private static string Plain(string title)
        => string.Join(' ', new string(title.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public sealed class Shelf : IDisposable
    {
        public static readonly string[] Lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "names.tsv")).Where(line => line.Length > 0).ToArray();

        private readonly string _root = Path.Combine(Path.GetTempPath(), "EasyFlixNames-" + Guid.NewGuid().ToString("N"), "Shelf");
        private readonly Dictionary<(string Path, bool FolderByFolder), string> _read = [];

        public Shelf()
        {
            foreach (var line in Lines)
            {
                var path = Path.Combine(_root, line.Split('\t')[0].Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, [0]);
            }
            Add(_root, false);
            foreach (var folder in Directory.GetDirectories(_root)) Add(folder, true);
        }

        public string Read(string path, bool folderByFolder)
            => _read.GetValueOrDefault((PathSafety.Normalize(Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar))), folderByFolder), "not found");

        private void Add(string root, bool folderByFolder)
        {
            var snapshot = new CatalogSnapshotBuilder().BuildRoot(root, new MediaScanner().ScanAsync(new ScanOptions([root], [], root)).GetAwaiter().GetResult());
            var titles = snapshot.Titles.ToDictionary(title => title.Id);
            var seasons = snapshot.Seasons.ToDictionary(season => season.Id);
            var episodes = snapshot.Episodes.ToDictionary(episode => episode.Id);
            foreach (var file in snapshot.Files)
            {
                var title = titles[file.TitleId];
                var number = file.EpisodeId is null
                    ? title.Year
                    : $"{seasons[file.SeasonId!].SeasonNumber?.ToString() ?? "-"} {episodes[file.EpisodeId].EpisodeNumber?.ToString() ?? "-"}";
                var kind = title.Kind switch { MediaKind.Movie => "M", MediaKind.TvShow => "T", _ => "A" };
                _read[(file.Path, folderByFolder)] = $"{kind} | {Plain(title.DisplayTitle)} | {number}";
            }
        }

        public void Dispose() => Directory.Delete(Path.GetDirectoryName(_root)!, recursive: true);
    }
}
