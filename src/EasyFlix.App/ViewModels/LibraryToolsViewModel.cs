using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Data;
using EasyFlix.App.Services;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.ViewModels;

/// <summary>Works on the files themselves: subtitles, covers and Windows shortcuts. Videos are never changed.</summary>
public sealed class LibraryToolsViewModel : INotifyPropertyChanged
{
    private readonly BrowseViewModel _library;
    private readonly MediaScanner _scanner = new();
    private readonly LibraryPlanner _planner = new();
    private readonly ShortcutLibraryService _shortcuts = new();
    private readonly ArtworkCacheService _artwork = new();
    private readonly MediaProbeService _probe = new();
    private readonly SubDlSubtitleService _subDl = new();
    private readonly OpenSubtitlesService _openSubtitles = new();
    private readonly LocalSubtitleService _localSubtitles = new();
    private readonly SecretStore _secrets = new();
    private readonly AppSettingsService _settings = new();
    private CancellationTokenSource? _running;
    private string _shortcutFolder;
    private string _searchText = string.Empty;
    private string _status = string.Empty;
    private IReadOnlyList<string>? _listed;
    private bool _selecting;

    public LibraryToolsViewModel(BrowseViewModel library)
    {
        _library = library;
        _shortcutFolder = _settings.Load().LibraryPath;
        Files = CollectionViewSource.GetDefaultView(_items);
        foreach (var group in new[] { nameof(MediaItem.LibrarySection), nameof(MediaItem.SeriesGroup) })
            Files.GroupDescriptions.Add(new PropertyGroupDescription(group));
        Files.Filter = Matches;
    }

    private readonly ObservableCollection<MediaItem> _items = [];

    public ICollectionView Files { get; }
    public static IReadOnlyDictionary<MediaKind, string> Kinds { get; } = new Dictionary<MediaKind, string>
    {
        [MediaKind.Movie] = "Movie", [MediaKind.TvShow] = "TV Show", [MediaKind.Anime] = "Anime"
    };
    public bool IsBusy => _running is not null;
    public bool CanRun => !IsBusy && _items.Any(item => item.IsSelected);
    public bool IsSearching => !string.IsNullOrWhiteSpace(SearchText);

    public string EmptyText => _listed is null || !Files.IsEmpty ? string.Empty : _items.Count == 0 ? "No videos found in your folders." : "No files match your search.";

    public string Selection => _items.Count == 0 ? string.Empty : $"{_items.Count(item => item.IsSelected):N0} of {_items.Count:N0} selected";

    public string Status
    {
        get => _status;
        private set
        {
            if (_status == value) return;
            _status = value;
            Changed();
        }
    }

    /// <summary>Where the shortcuts go.</summary>
    public string ShortcutFolder
    {
        get => _shortcutFolder;
        set
        {
            _shortcutFolder = value;
            _settings.Save(_settings.Load() with { LibraryPath = value });
            Changed();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value) return;
            _searchText = value;
            Changed();
            Changed(nameof(IsSearching));
            Files.Refresh();
            Changed(nameof(EmptyText));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Select(IEnumerable<MediaItem> items, bool selected)
    {
        _selecting = true;
        foreach (var item in items) item.IsSelected = selected;
        _selecting = false;
        SelectionChanged();
    }

    public void SelectAll(bool selected) => Select(_items, selected);

    private void SelectionChanged()
    {
        Changed(nameof(Selection));
        Changed(nameof(CanRun));
    }

    public void Cancel()
    {
        if (_running is null) return;
        Status = "Stopping after the current file";
        _running.Cancel();
    }

    // ---- Steps ----

    /// <summary>Lists the files the first time, and again when the folders changed.</summary>
    public async Task ScanIfNeededAsync()
    {
        var folders = (await _library.FoldersToScanAsync()).SourceRoots;
        if (!IsBusy && _listed?.SequenceEqual(folders) != true) await ScanAsync();
    }

    public Task ScanAsync() => RunAsync("Looking through your folders", "The files could not be listed.", "Stopped. Nothing was changed.", async cancel =>
    {
        var options = await _library.FoldersToScanAsync();
        var found = await _scanner.ScanAsync(options, cancellationToken: cancel);
        foreach (var item in _items) item.PropertyChanged -= Item_Changed;
        _items.Clear();
        foreach (var item in found)
        {
            item.PropertyChanged += Item_Changed;
            _items.Add(item);
        }
        _listed = [.. options.SourceRoots];
        Changed(nameof(EmptyText));
        Status = found.Count == 0 ? string.Empty : "Ready. Choose what to work on, then run a step.";
    }, changesFiles: false);

    public Task CheckSubtitlesAsync() => RunAsync("Checking subtitles", "The subtitles could not be checked. This needs FFprobe, which comes with FFmpeg.",
        "Stopped. Nothing was changed.", async cancel =>
    {
        var selected = Selected();
        for (var index = 0; index < selected.Length; index++)
        {
            cancel.ThrowIfCancellationRequested();
            var item = selected[index];
            Status = $"Checking subtitles, {index + 1:N0} of {selected.Length:N0}: {NameOf(item)}";
            item.SubtitleStatus = (await _probe.AuditAsync(item, cancellationToken: cancel)).Summary;
        }
        Status = $"Subtitles checked for {Items(selected.Length)}. Nothing was changed.";
    }, changesFiles: false);

    public Task FindCoversAsync() => RunAsync("Looking for covers", "The search for covers stopped.", "Stopped. Covers found so far were kept.", async cancel =>
    {
        var selected = Selected();
        for (var index = 0; index < selected.Length; index++)
        {
            cancel.ThrowIfCancellationRequested();
            var item = selected[index];
            Status = $"Looking for covers, {index + 1:N0} of {selected.Length:N0}: {NameOf(item)}";
            await _artwork.SearchAndCacheAsync(item, ShortcutFolder, cancel);
            await Task.Delay(200, cancel);
        }
        Status = $"Looked for covers for {Items(selected.Length)}. The Cover column shows how sure each match is.";
    });

    public async Task DownloadSubtitlesAsync()
    {
        var subDlKey = _secrets.Get(SecretStore.SubDlApiKey);
        var open = OpenSubtitlesAccount();
        if (string.IsNullOrWhiteSpace(subDlKey) && open is null)
        {
            Tell("A key is needed first", "Add a SubDL key or an OpenSubtitles account under Artwork and subtitles.");
            return;
        }
        if (!Ask("Download missing subtitles?",
            "EasyFlix looks for missing English and Japanese subtitles on the services you set up, SubDL first. It only takes checked SRT files, no machine translations, and never replaces subtitles you have.",
            "Download")) return;

        await RunAsync("Looking for subtitles", "The subtitle search stopped.", "Stopped. Subtitles found so far were kept.", async cancel =>
        {
            var selected = Selected();
            var (first, second) = await DownloadAsync(selected, subDlKey, open, string.Empty, cancel);
            if (first is null && second is null)
                throw new InvalidOperationException("The subtitle services could not be reached, or they did not accept your key.");
            Status = Results(first, second) + (first?.RateLimited == true || second?.RateLimited == true ? ". A service reached its limit for today" : string.Empty) + ".";
        });
    }

    public async Task MakeSubtitlesAsync()
    {
        var selected = Selected();
        if (!Ask($"Make missing subtitles for {Items(selected.Length)}?",
            $"{ModelText()} This can take hours and keeps the processor busy. EasyFlix writes English subtitles from English audio and Japanese from Japanese audio. It doesn't translate, because tests found mistakes that changed the meaning. Subtitles you have are never replaced.",
            "Make subtitles")) return;

        await RunAsync("Making subtitles", "The subtitles could not be made.", "Stopped. Finished subtitles were kept. Run it again to go on.",
            async cancel => Status = Results(await _localSubtitles.GenerateMissingAsync(selected, Skipped(), Progress(), cancel)) + ".");
    }

    public async Task CreateShortcutsAsync()
    {
        if (!HasShortcutFolder()) return;
        IReadOnlyList<LibraryAction> plan;
        try
        {
            plan = _planner.BuildPlan(_items, ShortcutFolder);
        }
        catch (Exception ex)
        {
            Tell("The shortcuts could not be planned", ex.Message);
            return;
        }
        if (!Ask($"Create or update {plan.Count:N0} {(plan.Count == 1 ? "shortcut" : "shortcuts")}?",
            $"They go to {ShortcutFolder}. Shortcuts whose video moved are repaired. Your videos are not moved, renamed or changed.", "Create")) return;

        await RunAsync("Creating shortcuts", "The shortcuts could not be created.", "Stopped. Finished shortcuts were kept.",
            async cancel => Status = Results(await Task.Run(() => _shortcuts.Apply(plan, ShortcutFolder, cancel))) + ".");
    }

    public async Task RunAllAsync()
    {
        if (!HasShortcutFolder()) return;
        var selected = Selected();
        var videos = selected.Sum(item => Math.Max(item.VideoCount, 1));
        var gone = selected.Count(item => item.IsFolder ? !Directory.Exists(item.SourcePath) : !File.Exists(item.SourcePath));
        var subDlKey = _secrets.Get(SecretStore.SubDlApiKey);
        var open = OpenSubtitlesAccount();
        var hasService = !string.IsNullOrWhiteSpace(subDlKey) || open is not null;
        if (!Ask($"Run all steps for {Items(selected.Length)}?",
            $"That is {videos:N0} {(videos == 1 ? "video" : "videos")}{(gone > 0 ? $". {gone:N0} can't be reached right now" : string.Empty)}.\n\n"
            + "1. Find covers\n"
            + (hasService ? "2. Download missing English and Japanese subtitles\n" : "2. Check the subtitles you have (no download, because no subtitle service is set up)\n")
            + "3. Make the ones still missing on this computer\n"
            + $"4. Create and repair shortcuts in {ShortcutFolder}\n\n"
            + $"{ModelText()} Step 3 can take hours and keeps the processor busy. The computer stays awake, and you can stop and go on later. Your videos and the subtitles you have are never changed.",
            "Run all steps")) return;

        await RunAsync("Running all steps", "The run stopped.", "Stopped. Finished covers, subtitles and shortcuts were kept.", async cancel =>
        {
            var covers = 0;
            var coversFailed = 0;
            for (var index = 0; index < selected.Length; index++)
            {
                cancel.ThrowIfCancellationRequested();
                var item = selected[index];
                Status = $"Step 1 of 4: covers, {index + 1:N0} of {selected.Length:N0}: {NameOf(item)}";
                try
                {
                    await _artwork.SearchAndCacheAsync(item, ShortcutFolder, cancel);
                    if (!string.IsNullOrWhiteSpace(item.ArtworkPath)) covers++;
                }
                catch (OperationCanceledException) { throw; }
                catch { item.ArtworkStatus = "Search failed"; coversFailed++; }
                await Task.Delay(200, cancel);
            }

            var canProbe = await MediaProbeService.IsAvailableAsync(cancellationToken: cancel);
            SubtitleRunSummary? first = null, second = null;
            var uncheckedItems = 0;
            if (canProbe && hasService)
            {
                (first, second) = await DownloadAsync(selected, subDlKey, open, "Step 2 of 4: ", cancel);
            }
            else if (canProbe)
            {
                for (var index = 0; index < selected.Length; index++)
                {
                    cancel.ThrowIfCancellationRequested();
                    var item = selected[index];
                    Status = $"Step 2 of 4: subtitles, {index + 1:N0} of {selected.Length:N0}: {NameOf(item)}";
                    try
                    {
                        item.SubtitleStatus = (await _probe.AuditAsync(item, cancellationToken: cancel)).Summary;
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { item.SubtitleStatus = "Check failed"; uncheckedItems++; }
                }
            }
            else
            {
                foreach (var item in selected) item.SubtitleStatus = "Needs FFprobe";
                uncheckedItems = selected.Length;
            }

            cancel.ThrowIfCancellationRequested();
            LocalSubtitleSummary? made = null;
            if (canProbe && await LocalSubtitleService.IsFfmpegAvailableAsync(cancel))
            {
                try
                {
                    Status = "Step 3 of 4: making subtitles";
                    made = await _localSubtitles.GenerateMissingAsync(selected, Skipped(), Progress("Step 3 of 4: "), cancel);
                }
                catch (OperationCanceledException) { throw; }
                catch { Status = "Step 3 of 4: subtitles could not be made here. Going on."; }
            }

            cancel.ThrowIfCancellationRequested();
            Status = "Step 4 of 4: shortcuts";
            var shortcuts = await Task.Run(() => _shortcuts.Apply(_planner.BuildPlan(selected, ShortcutFolder), ShortcutFolder, cancel));
            Status = string.Join(". ", new[]
            {
                $"{covers:N0} {(covers == 1 ? "cover" : "covers")} ready" + (coversFailed > 0 ? $", {coversFailed:N0} failed" : string.Empty),
                uncheckedItems > 0 ? $"Subtitles of {Items(uncheckedItems)} could not be checked" : null,
                first is null && second is null ? null : Results(first, second),
                made is null ? "No subtitles made on this computer" : Results(made),
                Results(shortcuts)
            }.OfType<string>()) + ".";
        });
    }

    // ---- Shared by the steps ----

    private async Task RunAsync(string name, string problem, string stopped, Func<CancellationToken, Task> step, bool changesFiles = true)
    {
        if (_running is not null) return;
        using var running = _running = new CancellationTokenSource();
        Status = name;
        Ran(name);
        try
        {
            await step(running.Token);
        }
        catch (OperationCanceledException)
        {
            Status = stopped;
        }
        catch (Exception ex)
        {
            Status = problem;
            Tell(problem, ex.Message);
        }
        finally
        {
            _running = null;
            Ran(null);
        }

        if (changesFiles) await _library.RefreshAsync();

        void Ran(string? activity)
        {
            _library.ShowToolActivity(activity);
            Changed(nameof(IsBusy));
            SelectionChanged();
        }
    }

    /// <summary>SubDL first, then OpenSubtitles. One that can't be reached does not stop the other.</summary>
    private async Task<(SubtitleRunSummary? SubDl, SubtitleRunSummary? OpenSubtitles)> DownloadAsync(
        IReadOnlyList<MediaItem> selected, string? subDlKey, OpenSubtitlesCredentials? account, string step, CancellationToken cancel)
    {
        SubtitleRunSummary? first = null, second = null;
        if (!string.IsNullOrWhiteSpace(subDlKey))
        {
            Status = step + "looking on SubDL";
            try { first = await _subDl.DownloadMissingAsync(selected, Skipped(), subDlKey, maximumDownloads: 45, Progress(step), cancel); }
            catch (OperationCanceledException) { throw; }
            catch { Status = step + "SubDL can't be reached"; }
        }
        if (account is not null)
        {
            Status = step + "looking on OpenSubtitles";
            try { second = await _openSubtitles.DownloadMissingAsync(selected, Skipped(), account, maximumDownloads: 20, Progress(step), cancel); }
            catch (OperationCanceledException) { throw; }
            catch { Status = step + "OpenSubtitles can't be reached"; }
        }
        return (first, second);
    }

    private static string Results(SubtitleRunSummary? first, SubtitleRunSummary? second)
    {
        int Sum(Func<SubtitleRunSummary, int> of) => (first is null ? 0 : of(first)) + (second is null ? 0 : of(second));
        return $"{Sum(run => run.Installed):N0} subtitles added from {Sum(run => run.Searches):N0} searches"
            + (Sum(run => run.Rejected) is > 0 and var rejected ? $", {rejected:N0} not good enough" : string.Empty)
            + (Sum(run => run.Deferred) is > 0 and var deferred ? $", {deferred:N0} searched recently and left out" : string.Empty);
    }

    private static string Results(LocalSubtitleSummary made)
        => $"{made.Generated:N0} subtitles made on this computer, {made.Skipped:N0} already there"
            + (made.DraftTranslationsPaused > 0 ? $", {made.DraftTranslationsPaused:N0} would need a translation" : string.Empty)
            + (made.JapaneseUnavailable > 0 ? $", {made.JapaneseUnavailable:N0} without Japanese audio" : string.Empty)
            + (made.Failed > 0 ? $", {made.Failed:N0} failed" : string.Empty);

    private static string Results(ApplySummary shortcuts)
        => $"{shortcuts.Created:N0} shortcuts created, {shortcuts.Updated:N0} repaired, {shortcuts.Skipped:N0} already right"
            + (shortcuts.Missing > 0 ? $", {shortcuts.Missing:N0} not connected" : string.Empty)
            + (shortcuts.Failed > 0 ? $", {shortcuts.Failed:N0} failed (see {shortcuts.LogPath})" : string.Empty);

    private static string NameOf(MediaItem item) => item.SeriesGroup.Length > 0 ? $"{item.SeriesTitle}, {item.SuggestedName}" : item.SuggestedName;

    private static string Items(int count) => count == 1 ? "1 item" : $"{count:N0} items";

    private static string ModelText() => LocalSubtitleService.IsModelReady
        ? "The speech model is ready."
        : "The speech model (about 460 MB) is downloaded once.";

    private MediaItem[] Selected() => _items.Where(item => item.IsSelected).ToArray();

    private string[] Skipped() => LibraryFolders.Parse(_settings.Load().ExcludedPaths);

    private Progress<string> Progress(string step = "") => new(message => { if (IsBusy) Status = step + message; });

    private void Item_Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MediaItem.IsSelected) && !_selecting) SelectionChanged();
    }

    private bool Matches(object value)
        => value is not MediaItem item || !IsSearching
            || new[] { item.SuggestedName, item.OriginalName, item.SourcePath, item.SeriesTitle }
                .Any(text => text.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

    private bool HasShortcutFolder()
    {
        try
        {
            if (Path.IsPathFullyQualified(ShortcutFolder)) return true;
        }
        catch (ArgumentException)
        {
        }
        Tell("Choose a shortcut folder first", "EasyFlix needs to know where the shortcuts should go.");
        return false;
    }

    private OpenSubtitlesCredentials? OpenSubtitlesAccount()
    {
        var key = _secrets.Get(SecretStore.OpenSubtitlesApiKey);
        var username = _secrets.Get(SecretStore.OpenSubtitlesUsername);
        var password = _secrets.Get(SecretStore.OpenSubtitlesPassword);
        return string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)
            ? null
            : new OpenSubtitlesCredentials(key, username, password);
    }

    private static bool Ask(string title, string body, string verb) => AppDialog.Ask(Application.Current.MainWindow, title, body, verb);

    private static void Tell(string title, string body) => AppDialog.Tell(Application.Current.MainWindow, title, body);

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
