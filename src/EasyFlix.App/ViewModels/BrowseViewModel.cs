using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.Services;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.ViewModels;

public sealed record ContinueWatchingItem(CatalogTitleSummary Title, PlaybackProgressEntry Progress)
{
    public string MediaFileId => Progress.MediaFileId;

    public double ProgressPercent
        => Progress.DurationSeconds is > 0
            ? Math.Clamp(Progress.PositionSeconds / Progress.DurationSeconds.Value * 100, 0, 100)
            : 0;

    public string Caption
    {
        get
        {
            var left = PlaybackText.TimeLeft(Progress.PositionSeconds, Progress.DurationSeconds);
            var episode = Title.Kind == MediaKind.Movie ? string.Empty : PlaybackText.Context(Progress.ContextLabel);
            return episode.Length == 0 ? left : $"{episode}, {left}";
        }
    }

    public string Spoken => $"Play {Title.DisplayTitle}, {Caption}";
}

public sealed record UpNextItem(CatalogTitleSummary Title, UpNextEntry Next)
{
    public string MediaFileId => Next.MediaFileId;
    public double ProgressPercent => 0;
    public string Caption => PlaybackText.Context(Next.ContextLabel);
    public string Spoken => $"Play {Title.DisplayTitle}, {Caption}";
}

/// <param name="Problem">Why something was not added, or null.</param>
public sealed record FoldersAdded(int Folders, int Titles, string? Problem);

public sealed class BrowseViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly CatalogStore _store = new(CatalogLocation.DatabasePath);
    private readonly LocalCatalogRefreshService _localRefresh;
    private readonly CatalogMetadataEnrichmentService _metadataEnrichment;
    private readonly AppSettingsService _settings = new();
    private readonly CancellationTokenSource _lifetime = new();
    private IReadOnlyList<CatalogTitleSummary> _allTitles = [];
    private IReadOnlySet<string> _favoriteTitleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private bool _metadataBusy;
    private LibraryChangeMonitor? _changeMonitor;
    private IReadOnlyList<string> _monitoredRoots = [];
    private ScanOptions? _scanOptions;
    private string _searchText = string.Empty;
    private string _selectedSection = "Home";
    private LibrarySort _sort;
    private LibraryShow _show;
    private CatalogTitleSummary? _hero;
    private IReadOnlyList<CatalogTitleSummary> _heroCandidates = [];
    private bool _knowsHistory;
    private bool _isBusy;
    private bool _checkAgain;
    private bool _followsProgress;
    private Task _checking = Task.CompletedTask;
    private string? _metadataProgress;
    private string? _toolActivity;

    public BrowseViewModel()
    {
        _localRefresh = new LocalCatalogRefreshService(_store);
        _metadataEnrichment = new CatalogMetadataEnrichmentService(_store);
        _store.ProgressChanged += Store_ProgressChanged;
    }

    // Continue watching and Up next follow the player. It saves every few seconds, from its own thread.
    private void Store_ProgressChanged()
    {
        if (_followsProgress) return;
        _followsProgress = true;
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(async () =>
        {
            _followsProgress = false;
            try
            {
                await RefreshContinueWatchingAsync(_lifetime.Token);
                await RefreshUpNextAsync(_lifetime.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    public CatalogStore Store => _store;

    /// <summary>Something finished that the user should know about.</summary>
    public event Action<string>? Said;

    public IReadOnlyList<ContinueWatchingItem> ContinueWatchingTitles { get; private set; } = [];
    public IReadOnlyList<UpNextItem> UpNextTitles { get; private set; } = [];
    public IReadOnlyList<CatalogTitleSummary> RecentTitles { get; private set; } = [];
    public IReadOnlyList<CatalogTitleSummary> MovieTitles { get; private set; } = [];
    public IReadOnlyList<CatalogTitleSummary> TvTitles { get; private set; } = [];
    public IReadOnlyList<CatalogTitleSummary> AnimeTitles { get; private set; } = [];

    /// <summary>What the library page shows now: one section, or search results.</summary>
    public IReadOnlyList<CatalogTitleSummary> BrowseTitles { get; private set; } = [];

    public LibrarySort Sort
    {
        get => _sort;
        set
        {
            if (_sort == value) return;
            _sort = value;
            RebuildVisibleState();
        }
    }

    public LibraryShow Show
    {
        get => _show;
        set
        {
            if (_show == value) return;
            _show = value;
            RebuildVisibleState();
        }
    }

    public bool HasTitles => _allTitles.Count > 0;
    public string? AllCount => Count(_ => true);
    public string? MovieCount => Count(title => title.Kind == MediaKind.Movie);
    public string? TvCount => Count(title => title.Kind == MediaKind.TvShow);
    public string? AnimeCount => Count(title => title.Kind == MediaKind.Anime);
    public string? FavoriteCount => Count(title => _favoriteTitleIds.Contains(title.Id));

    public bool IsFavorite(string titleId) => _favoriteTitleIds.Contains(titleId);

    private string? Count(Func<CatalogTitleSummary, bool> which)
        => _allTitles.Count(which) is > 0 and var count ? count.ToString("N0") : null;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value) return;
            _searchText = value;
            OnPropertyChanged();
            RebuildVisibleState();
        }
    }

    public string SelectedSection
    {
        get => _selectedSection;
        private set
        {
            if (_selectedSection == value) return;
            _selectedSection = value;
            OnPropertyChanged();
            RebuildVisibleState();
        }
    }

    /// <summary>Changes when the library page shows something else, and not when its titles are merely updated.</summary>
    public string PageKey => IsSearchActive ? "?" + SearchText.Trim() : $"{SelectedSection} {Sort} {Show}";

    public string PageTitle => IsSearchActive ? $"Results for “{SearchText.Trim()}”" : SelectedSection switch
    {
        "All" => "Library",
        "TV" => "TV Shows",
        _ => SelectedSection
    };

    public string PageCount => BrowseTitles.Count switch { 0 => string.Empty, 1 => "1 title", var count => $"{count:N0} titles" };

    public bool IsSearchActive => !string.IsNullOrWhiteSpace(SearchText);
    public bool ShowSearchEmptyState => IsSearchActive && BrowseTitles.Count == 0;
    public bool IsHome => !IsSearchActive && SelectedSection == "Home";

    /// <summary>The quiet line in the sidebar while EasyFlix works in the background.</summary>
    public string? Activity => _metadataProgress ?? _toolActivity ?? (IsBusy ? "Checking folders" : null);

    public CatalogTitleSummary? Hero
    {
        get => _hero;
        private set
        {
            if (ReferenceEquals(_hero, value)) return;
            _hero = value;
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<CatalogTitleSummary> Featured => _heroCandidates;

    public void ShowHero(CatalogTitleSummary title) => Hero = title;

    public void ShowNextHero()
    {
        if (_heroCandidates.Count < 2) return;
        var index = Array.FindIndex([.. _heroCandidates], title => title.Id == Hero?.Id);
        Hero = _heroCandidates[(index + 1) % _heroCandidates.Count];
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value) return;
            _isBusy = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Activity));
        }
    }

    public async Task InitializeAsync()
    {
        await _store.InitializeAsync(_lifetime.Token);

        await ReloadCatalogViewAsync(_lifetime.Token, includePersonalized: false);
    }

    public async Task HydratePersonalizedStartupAsync()
        => await RefreshPersonalizedStateAsync(_lifetime.Token);

    public async Task ReconcileAfterStartupAsync()
    {
        try
        {
            await Task.Delay(300, _lifetime.Token);
            await MakeTodaysCopyAsync();
            await ReconcileAndReloadAsync();
            StartChangeMonitor();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
    }

    private async Task MakeTodaysCopyAsync()
    {
        if (!HasTitles) return;
        try
        {
            await Task.Run(() => new LibraryCopies(_store.DatabasePath)
                .MakeAsync(DateOnly.FromDateTime(DateTime.Now), MediaIntakeGuide.GetProductVersion(), _lifetime.Token), _lifetime.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Said?.Invoke("EasyFlix could not make today's copy of your library. " + exception.Message);
        }
    }

    public async Task RefreshAsync()
    {
        await ReconcileAndReloadAsync();
        StartChangeMonitor();
    }

    public async Task ReloadAfterExternalImportAsync()
    {
        _scanOptions = await _localRefresh.BuildScanOptionsAsync(_lifetime.Token);
        await ReloadCatalogViewAsync(_lifetime.Token);
        ArtworkCache.Clear();
        StartChangeMonitor();
    }

    public void SelectSection(string section)
    {
        if (section is not ("Home" or "All" or "Favorites" or "Movies" or "TV" or "Anime")) return;
        // A leftover "Not connected" choice would make the next section look empty.
        if (SelectedSection != section) _show = LibraryShow.Everything;
        SelectedSection = section;
    }

    /// <summary>The folder check that is running, or the last one.</summary>
    public Task Checking => _checking;

    /// <summary>Adds folders to the library and looks through them.</summary>
    /// <param name="confirm">Asked once it is sure that something can be added.</param>
    public async Task<FoldersAdded> AddFoldersAsync(IReadOnlyList<string> paths, Func<bool>? confirm = null)
    {
        var settings = _settings.Load();
        IReadOnlyList<string> folders = [.. (await FoldersToScanAsync()).SourceRoots];
        IReadOnlyList<string> removed = LibraryFolders.Parse(settings.RemovedRoots);
        var problems = new List<string>();
        foreach (var path in paths)
        {
            var added = LibraryFolders.Add(folders, removed, path);
            if ((added.Problem ?? await Task.Run(() => WhyEmpty(path))) is { } problem) problems.Add(problem);
            else (folders, removed) = (added.Folders, added.Removed);
        }

        var all = problems.Count == 0 ? null : string.Join(Environment.NewLine, problems);
        if (problems.Count == paths.Count || confirm?.Invoke() == false) return new(0, 0, all);

        _settings.Save(settings with { SourceRoots = LibraryFolders.Format(folders), RemovedRoots = LibraryFolders.Format(removed) });
        var before = _allTitles.Count;
        await RefreshAsync();
        return new(paths.Count - problems.Count, Math.Max(0, _allTitles.Count - before), all);
    }

    public Task<ScanOptions> FoldersToScanAsync() => _localRefresh.BuildScanOptionsAsync(_lifetime.Token);

    /// <summary>The folders of the library, in the order of their names.</summary>
    public async Task<IReadOnlyList<CatalogRootSummary>> LoadFoldersAsync()
    {
        var folders = (await FoldersToScanAsync()).SourceRoots;
        var known = await _store.LoadRootSummariesAsync(_lifetime.Token);
        return folders
            .Select(folder => known.FirstOrDefault(root => root.Path.Equals(folder, StringComparison.OrdinalIgnoreCase)) ?? new(folder, false, 0, 0, 0))
            .OrderBy(folder => folder.Path, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    /// <summary>Takes a folder out of the library. Its files and what EasyFlix knows about them stay.</summary>
    /// <returns>Brings the folder back.</returns>
    public async Task<Func<Task>> RemoveFolderAsync(string path)
    {
        var before = _settings.Load();
        var (folders, removed) = LibraryFolders.Remove([.. (await FoldersToScanAsync()).SourceRoots], LibraryFolders.Parse(before.RemovedRoots), path);
        await SaveFoldersAsync(settings => settings with { SourceRoots = LibraryFolders.Format(folders), RemovedRoots = LibraryFolders.Format(removed) });
        return () => SaveFoldersAsync(settings => settings with { SourceRoots = before.SourceRoots, RemovedRoots = before.RemovedRoots });
    }

    public IReadOnlyList<string> SkippedFolders => LibraryFolders.Parse(_settings.Load().ExcludedPaths);

    /// <returns>Why the folder can't be skipped, or null when it now is.</returns>
    public async Task<string?> SkipFolderAsync(string path)
    {
        var skipped = SkippedFolders;
        if (LibraryFolders.WhyNotSkip([.. (await FoldersToScanAsync()).SourceRoots], skipped, path) is { } problem) return problem;
        await SaveFoldersAsync(settings => settings with { ExcludedPaths = LibraryFolders.Format([.. skipped, PathSafety.Normalize(path)]) });
        return null;
    }

    public Task StopSkippingAsync(string path)
        => SaveFoldersAsync(settings => settings with { ExcludedPaths = LibraryFolders.Format(SkippedFolders.Where(folder => folder != path)) });

    private async Task SaveFoldersAsync(Func<AppSettings, AppSettings> change)
    {
        _settings.Save(change(_settings.Load()));
        await RefreshAsync();
    }

    public async Task<bool> CanAddFolderAsync(string path)
        => Directory.Exists(path)
            && LibraryFolders.Add([.. (await FoldersToScanAsync()).SourceRoots], [], path).Added;

    private static string? WhyEmpty(string path)
    {
        if (!Directory.Exists(path))
            return Directory.Exists(Path.GetPathRoot(path)) ? $"{path} can't be found." : $"The drive of {path} is not connected.";
        return MediaScanner.HasVideos(path) ? null : $"EasyFlix found no videos in {path}.";
    }

    /// <summary>Checks the folders and says how it went. For when the user asks; the automatic checks stay quiet.</summary>
    public async Task CheckNowAsync()
    {
        _lastProblem = null;
        await RefreshAsync();
        if (_lastProblem is not null) return;
        var away = _allTitles.Count(title => title.Availability != CatalogAvailability.Online);
        Said?.Invoke($"Folders checked. {Titles(_allTitles.Count)}{(away > 0 ? $", {away:N0} not connected" : string.Empty)}.");
    }

    private static string Titles(int count) => count == 1 ? "1 title" : $"{count:N0} titles";

    private string? _lastProblem;

    private Task ReconcileAndReloadAsync()
    {
        // A change that arrives during a check gets its own check right after, instead of being missed.
        if (IsBusy)
        {
            _checkAgain = true;
            return _checking;
        }
        return _checking = CheckFoldersAsync();
    }

    private async Task CheckFoldersAsync()
    {
        IsBusy = true;
        try
        {
            do
            {
                _checkAgain = false;
                // Titles show up folder by folder, not only when the last drive is done.
                var result = await _localRefresh.RefreshAsync(cancellationToken: _lifetime.Token, folderSaved: () => ReloadCatalogViewAsync(_lifetime.Token));
                _scanOptions = result.ScanOptions;
                await ReloadCatalogViewAsync(_lifetime.Token);
                if (result.Legacy is { ImportedNow: true } legacy)
                    Said?.Invoke($"Your earlier library was brought over: {Titles(legacy.Result.CanonicalTitles)}.");
            }
            while (_checkAgain);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _lastProblem = ex.Message;
            Said?.Invoke("EasyFlix could not check your folders. " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task SyncMetadataAsync(CancellationToken cancellationToken = default)
    {
        if (_metadataBusy)
        {
            Said?.Invoke("EasyFlix is already looking for artwork.");
            return;
        }

        _metadataBusy = true;
        try
        {
            await _metadataEnrichment.ClearWeakAutomaticArtworkAsync(cancellationToken);
            await ReloadCatalogViewAsync(cancellationToken);

            ShowMetadataProgress("Looking for artwork");
            var progress = new Progress<string>();
            var attemptedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var totalAttempted = 0;
            var totalUpdated = 0;
            var totalNoMatch = 0;
            var totalProviderFailures = 0;
            var totalArtworkFailures = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                var visiblePriority = RecentTitles
                    .Concat(MovieTitles.Take(12))
                    .Concat(TvTitles.Take(12))
                    .Concat(AnimeTitles.Take(12))
                    .Select((title, index) => new { title.Id, Index = index })
                    .GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.Min(item => item.Index), StringComparer.OrdinalIgnoreCase);

                var targets = _allTitles
                    .Where(title =>
                        NeedsMetadataSync(title)
                        && (title.Kind != MediaKind.Movie || _metadataEnrichment.HasMovieProviderConfigured)
                        && !attemptedIds.Contains(title.Id))
                    .OrderBy(title => visiblePriority.TryGetValue(title.Id, out var rank) ? rank : int.MaxValue)
                    .ThenByDescending(title => title.Availability == CatalogAvailability.Online)
                    .ThenBy(title => title.DisplayTitle, StringComparer.OrdinalIgnoreCase)
                    .Take(16)
                    .ToArray();

                if (targets.Length == 0) break;

                foreach (var title in targets)
                    attemptedIds.Add(title.Id);

                var result = await _metadataEnrichment.EnrichAsync(
                    targets,
                    progress,
                    cancellationToken);

                totalAttempted += result.Attempted;
                totalUpdated += result.Updated;
                totalNoMatch += result.NoMatch;
                totalProviderFailures += result.ProviderFailures;
                totalArtworkFailures += result.ArtworkFailures;

                if (result.Updated > 0)
                {
                    await ReloadCatalogViewAsync(cancellationToken);
                    ArtworkCache.Clear();
                }

                ShowMetadataProgress($"Looking for artwork, {totalAttempted:N0} checked");

                await Task.Delay(100, cancellationToken);
            }

            await ReloadCatalogViewAsync(cancellationToken);

            var skippedMovies = _metadataEnrichment.HasMovieProviderConfigured
                ? 0
                : _allTitles.Count(title =>
                    title.Kind == MediaKind.Movie
                    && NeedsMetadataSync(title));

            var message = totalUpdated > 0 ? $"{Titles(totalUpdated)} updated." : "Nothing new was found.";
            if (totalNoMatch > 0) message += $" No sure match for {totalNoMatch:N0}.";
            if (totalProviderFailures + totalArtworkFailures is > 0 and var failed) message += $" {failed:N0} could not be loaded. Try again later.";
            if (skippedMovies > 0) message += $" {Count(skippedMovies)} a TMDB key. Add it in Settings.";
            Said?.Invoke(message);

            static string Count(int movies) => movies == 1 ? "1 movie needs" : $"{movies:N0} movies need";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Said?.Invoke("EasyFlix stopped looking for artwork. " + ex.Message);
        }
        finally
        {
            _metadataBusy = false;
            ShowMetadataProgress(null);
        }
    }

    public void ShowToolActivity(string? text)
    {
        _toolActivity = text;
        OnPropertyChanged(nameof(Activity));
    }

    private void ShowMetadataProgress(string? text)
    {
        _metadataProgress = text;
        OnPropertyChanged(nameof(Activity));
    }

    private async Task ReloadCatalogViewAsync(CancellationToken cancellationToken, bool includePersonalized = true)
    {
        // Sorted by name; LibraryView keeps this order for equal titles.
        _allTitles = (await _store.LoadTitleSummariesAsync(cancellationToken))
            .Where(title =>
                title.Availability == CatalogAvailability.Online
                || !MediaScanner.IsIgnoredCameraClip(title.DisplayTitle))
            .OrderBy(title => title.DisplayTitle, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        var online = LibraryView.Arrange(_allTitles, show: LibraryShow.Ready, sort: LibrarySort.RecentlyAdded);
        Set(RecentTitles, online.Take(18), list => RecentTitles = list, nameof(RecentTitles));
        Set(MovieTitles, HomeShelf(MediaKind.Movie), list => MovieTitles = list, nameof(MovieTitles));
        Set(TvTitles, HomeShelf(MediaKind.TvShow), list => TvTitles = list, nameof(TvTitles));
        Set(AnimeTitles, HomeShelf(MediaKind.Anime), list => AnimeTitles = list, nameof(AnimeTitles));
        foreach (var name in new[] { nameof(HasTitles), nameof(AllCount), nameof(MovieCount), nameof(TvCount), nameof(AnimeCount) })
            OnPropertyChanged(name);
        if (includePersonalized)
            await RefreshPersonalizedStateAsync(cancellationToken);
        else
            RebuildHeroCandidates(new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase));

        RebuildVisibleState();
    }

    private IEnumerable<CatalogTitleSummary> HomeShelf(MediaKind kind)
        => LibraryView.Arrange(_allTitles, kind, sort: LibrarySort.Newest)
            .OrderBy(title => title.Availability != CatalogAvailability.Online)
            .Take(30);

    /// <summary>Replaces a list only when it shows something else, so shelves keep their place and focus.</summary>
    private void Set(IReadOnlyList<CatalogTitleSummary> before, IEnumerable<CatalogTitleSummary> after,
        Action<IReadOnlyList<CatalogTitleSummary>> store, string name)
    {
        var list = after.ToArray();
        if (LibraryView.SameTitles(before, list)) return;
        store(list);
        OnPropertyChanged(name);
    }

    private async Task RefreshPersonalizedStateAsync(CancellationToken cancellationToken)
    {
        await RefreshFavoritesAsync(cancellationToken);
        await RefreshContinueWatchingAsync(cancellationToken);
        await RefreshUpNextAsync(cancellationToken);

        var watchedTitleIds = (await _store.LoadPlaybackHistoryAsync(1000, cancellationToken))
            .Select(entry => entry.TitleId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        RebuildHeroCandidates(watchedTitleIds);
        _knowsHistory = true;
    }

    private void RebuildHeroCandidates(IReadOnlySet<string> watchedTitleIds)
    {
        var picks = LibraryView.Featured(_allTitles, watchedTitleIds, DateOnly.FromDateTime(DateTime.Now), 5).ToList();

        // The title on screen stays, whatever a folder check finds. Only the first look at the history may replace it.
        var current = _allTitles.FirstOrDefault(title => title.Id == Hero?.Id && title.Availability == CatalogAvailability.Online);
        if (current is not null && _knowsHistory && picks.All(title => title.Id != current.Id))
            picks[^1] = current;

        Set(_heroCandidates, picks, list => _heroCandidates = list, nameof(Featured));
        Hero = _heroCandidates.FirstOrDefault(title => title.Id == Hero?.Id) ?? _heroCandidates.FirstOrDefault();
    }

    public async Task RefreshFavoritesAsync(CancellationToken cancellationToken = default)
    {
        _favoriteTitleIds = (await _store.LoadFavoriteTitleIdsAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        RebuildVisibleState();
    }

    public async Task RefreshContinueWatchingAsync(CancellationToken cancellationToken = default)
    {
        var entries = await _store.LoadContinueWatchingAsync(20, cancellationToken);
        var titlesById = _allTitles.ToDictionary(
            title => title.Id,
            StringComparer.OrdinalIgnoreCase);

        var items = entries
            .Where(entry => titlesById.ContainsKey(entry.TitleId))
            .Select(entry => new ContinueWatchingItem(titlesById[entry.TitleId], entry))
            .ToArray();
        if (items.SequenceEqual(ContinueWatchingTitles, SameCard)) return;
        ContinueWatchingTitles = items;
        OnPropertyChanged(nameof(ContinueWatchingTitles));
    }

    public async Task RefreshUpNextAsync(CancellationToken cancellationToken = default)
    {
        var entries = await _store.LoadUpNextAsync(20, cancellationToken);
        var titlesById = _allTitles.ToDictionary(
            title => title.Id,
            StringComparer.OrdinalIgnoreCase);

        var items = entries
            .Where(entry => titlesById.ContainsKey(entry.TitleId))
            .Select(entry => new UpNextItem(titlesById[entry.TitleId], entry))
            .ToArray();
        if (items.SequenceEqual(UpNextTitles, SameNext)) return;
        UpNextTitles = items;
        OnPropertyChanged(nameof(UpNextTitles));
    }

    private static readonly IEqualityComparer<ContinueWatchingItem> SameCard = EqualityComparer<ContinueWatchingItem>.Create(
        (a, b) => a!.Caption == b!.Caption && a.MediaFileId == b.MediaFileId && LibraryView.SameTitles([a.Title], [b.Title]));

    private static readonly IEqualityComparer<UpNextItem> SameNext = EqualityComparer<UpNextItem>.Create(
        (a, b) => a!.Caption == b!.Caption && a.MediaFileId == b.MediaFileId && LibraryView.SameTitles([a.Title], [b.Title]));

    public async Task SetFavoriteAsync(string titleId, bool favorite)
    {
        await _store.SetTitleFavoriteAsync(titleId, favorite, _lifetime.Token);
        await RefreshFavoritesAsync(_lifetime.Token);
    }

    private static bool NeedsMetadataSync(CatalogTitleSummary title)
        => string.IsNullOrWhiteSpace(title.Description)
            || string.IsNullOrWhiteSpace(title.ArtworkPath)
            || IsLegacyArtwork(title.ArtworkPath)
            || (title.Kind == MediaKind.Movie && string.IsNullOrWhiteSpace(title.BackdropPath));

    private static bool IsLegacyArtwork(string? path)
        => !string.IsNullOrWhiteSpace(path)
            && (path.EndsWith("-legacy.png", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith("-legacy.ico", StringComparison.OrdinalIgnoreCase));

    private void StartChangeMonitor()
    {
        var roots = _scanOptions?.SourceRoots
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray()
            ?? [];

        if (_changeMonitor is not null
            && roots.SequenceEqual(_monitoredRoots, StringComparer.OrdinalIgnoreCase))
            return;

        _changeMonitor?.Dispose();
        _changeMonitor = null;
        _monitoredRoots = roots;

        if (roots.Length == 0)
            return;

        _changeMonitor = new LibraryChangeMonitor(roots);
        _changeMonitor.Changed += (_, _) =>
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher is null) return;
            _ = dispatcher.InvokeAsync(() => _ = ReconcileAndReloadAsync());
        };
    }
    private void RebuildVisibleState()
    {
        IEnumerable<CatalogTitleSummary> selected = SelectedSection switch
        {
            "Favorites" => _allTitles.Where(title => _favoriteTitleIds.Contains(title.Id)),
            "Movies" => _allTitles.Where(title => title.Kind == MediaKind.Movie),
            "TV" => _allTitles.Where(title => title.Kind == MediaKind.TvShow),
            "Anime" => _allTitles.Where(title => title.Kind == MediaKind.Anime),
            _ => _allTitles
        };

        BrowseTitles = IsSearchActive
            ? LibraryView.Arrange(_allTitles, sort: Sort, query: SearchText)
            : LibraryView.Arrange(selected, show: Show, sort: Sort);
        OnPropertyChanged(nameof(PageTitle));
        OnPropertyChanged(nameof(PageCount));
        OnPropertyChanged(nameof(IsSearchActive));
        OnPropertyChanged(nameof(ShowSearchEmptyState));
        OnPropertyChanged(nameof(IsHome));
        OnPropertyChanged(nameof(FavoriteCount));
        OnPropertyChanged(nameof(BrowseTitles));
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _changeMonitor?.Dispose();
        _lifetime.Dispose();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
