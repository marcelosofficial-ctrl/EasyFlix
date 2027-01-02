using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Services;

public sealed record MediaIntakeRuntimeOptions(
    string? IntakeRoot = null,
    AppSettings? SettingsOverride = null,
    string? HistoricalManifestPath = null,
    bool EnableLegacyImport = true);
public sealed record LocalCatalogRefreshResult(
    ScanOptions ScanOptions,
    CatalogReconcileSummary? Summary,
    LegacyLibraryBridgeResult? Legacy);

public sealed class LocalCatalogRefreshService
{
    private readonly CatalogStore _store;
    private readonly AppSettingsService _settingsService = new();
    private readonly AppSettings? _settingsOverride;
    private readonly CatalogReconciler _reconciler;
    private readonly HistoricalCatalogBootstrapService _historicalBootstrap;
    private readonly LegacyLibraryImportCoordinator? _legacyLibrary;
    private readonly MediaIntakeManifestService _mediaIntake;

    public LocalCatalogRefreshService(CatalogStore store, MediaIntakeRuntimeOptions? runtimeOptions = null)
    {
        runtimeOptions ??= new MediaIntakeRuntimeOptions();
        _store = store;
        _settingsOverride = runtimeOptions.SettingsOverride;
        _reconciler = new CatalogReconciler(store);
        _historicalBootstrap = new HistoricalCatalogBootstrapService(store, runtimeOptions.HistoricalManifestPath);
        _legacyLibrary = runtimeOptions.EnableLegacyImport
            ? new LegacyLibraryImportCoordinator(store)
            : null;
        _mediaIntake = new MediaIntakeManifestService(store, runtimeOptions.IntakeRoot);
        ApplyRemovedFolders(LoadSettings());
    }

    private AppSettings LoadSettings() => _settingsOverride ?? _settingsService.Load();

    // Runs before the first catalog read, so a removed folder never flashes up at startup.
    private string[] ApplyRemovedFolders(AppSettings settings)
    {
        var removed = LibraryFolders.Parse(settings.RemovedRoots);
        _store.HiddenRoots = removed;
        _store.SkippedFolders = LibraryFolders.Parse(settings.ExcludedPaths);
        return removed;
    }

    /// <summary>A prepared list names its files on purpose, so a folder the user once removed comes back with them.</summary>
    /// <returns>The folders that came back.</returns>
    public IReadOnlyList<string> BringBackFoldersOf(IReadOnlyCollection<string> files)
    {
        if (_settingsOverride is not null) return [];
        var settings = _settingsService.Load();
        var removed = LibraryFolders.Parse(settings.RemovedRoots);
        var left = LibraryFolders.Restore(removed, files);
        if (left.Count < removed.Length) _settingsService.Save(settings with { RemovedRoots = LibraryFolders.Format(left) });
        return removed.Except(left).ToArray();
    }

    public async Task<ScanOptions> BuildScanOptionsAsync(CancellationToken cancellationToken = default)
    {
        var settings = LoadSettings();
        await _store.InitializeAsync(cancellationToken);
        var roots = LibraryFolders.Effective(
            LibraryFolders.Parse(settings.SourceRoots),
            await _store.LoadKnownRootPathsAsync(cancellationToken),
            ApplyRemovedFolders(settings));

        return new ScanOptions(
            roots,
            LibraryFolders.Parse(settings.ExcludedPaths),
            settings.LibraryPath);
    }

    public async Task<LocalCatalogRefreshResult> RefreshAsync(
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default,
        Func<Task>? folderSaved = null)
    {
        var scanOptions = await BuildScanOptionsAsync(cancellationToken);
        await _historicalBootstrap.ImportIfPresentAsync(cancellationToken);

        CatalogReconcileSummary? summary = null;
        if (scanOptions.SourceRoots.Count > 0)
            summary = await _reconciler.ReconcileAsync(scanOptions, progress, cancellationToken, folderSaved);

        LegacyLibraryBridgeResult? legacy = null;
        if (_legacyLibrary is not null)
            legacy = await _legacyLibrary.ApplyOrImportDefaultAsync(cancellationToken);
        await _mediaIntake.ApplySavedAsync(cancellationToken);
        return new(scanOptions, summary, legacy);
    }
}
