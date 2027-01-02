using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

/// <summary>Loads a picture and returns where it is kept, or null if there is none.</summary>
/// <param name="role">Null for a poster, "backdrop" for a wide picture, or any other name for a small copy.</param>
public delegate Task<string?> SavePicture(string titleId, string? role, Uri? picture, CancellationToken cancellationToken);

/// <param name="Unsure">Titles that wait for the user to choose.</param>
/// <param name="Failed">Titles that could not be asked for. They are tried again next time.</param>
public sealed record LookupResult(int Tried, int Updated, int Unsure, int Failed)
{
    /// <summary>Two shows turned out to be one, so the folders should be checked again.</summary>
    public bool NeedsCheck { get; init; }

    /// <summary>Ratings that were read again, or for the first time.</summary>
    public int Rated { get; init; }
}

/// <summary>Finds pictures and descriptions for the titles of the library and remembers what it asked.</summary>
public sealed class TitleFinder(CatalogStore catalog, OnlineTitles online, SavePicture save)
{
    private const int AtOnce = 4, FailuresUntilItStops = 5;
    private static readonly TimeSpan Rest = TimeSpan.FromDays(30);
    private static readonly DateTimeOffset Answered = DateTimeOffset.MaxValue;
    private readonly CatalogMetadataStore _store = new(catalog);

    public static bool IsDue(CatalogTitleSummary title, TitleLookup? last, bool knowsMovies, bool again, DateTimeOffset now)
    {
        if (HomeVideo.IsMatch(title.DisplayTitle) || last?.Tried == Answered) return false;
        var isComplete = HasPoster(title) && title.Description.Length > 0 && (title.Kind != MediaKind.Movie || !string.IsNullOrWhiteSpace(title.BackdropPath));
        if (isComplete && last is not { IsGuess: true }) return false;
        return again || last?.Tried is not { } tried || now - tried > Rest || (title.Kind == MediaKind.Movie && knowsMovies && !last.AskedMovies);
    }

    /// <param name="again">Asks for titles too that were asked for in the last 30 days.</param>
    /// <param name="progress">Called after each title with how many are done and how many there are.</param>
    public async Task<LookupResult> FindAsync(
        IReadOnlyList<CatalogTitleSummary> titles, bool again = false, Action<int, int>? progress = null, DateTimeOffset? now = null, CancellationToken cancellationToken = default)
    {
        var time = now ?? DateTimeOffset.UtcNow;
        var lookups = await _store.LoadLookupsAsync(cancellationToken);
        var due = titles.Where(title => IsDue(title, lookups.GetValueOrDefault(title.Id), online.KnowsMovies, again, time)).ToArray();
        int tried = 0, updated = 0, unsure = 0, failed = 0, failedInARow = 0;

        foreach (var lost in await _store.LoadLostPicturesAsync(cancellationToken))
        {
            try
            {
                if (await save(lost.TitleId, lost.IsBackdrop ? "backdrop" : null, lost.Source, cancellationToken) is not { } path) continue;
                await _store.MovePictureAsync(lost, path, cancellationToken);
                updated++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                failed++;
                if (++failedInARow >= FailuresUntilItStops) break;
            }
        }

        await Parallel.ForEachAsync(due, new ParallelOptions { MaxDegreeOfParallelism = AtOnce, CancellationToken = cancellationToken }, async (title, token) =>
        {
            // Without internet there is no point in going through a whole library.
            if (Volatile.Read(ref failedInARow) >= FailuresUntilItStops) return;
            try
            {
                var answer = await FindOneAsync(title, lookups.GetValueOrDefault(title.Id) is { IsGuess: true }, time, token);
                Interlocked.Exchange(ref failedInARow, 0);
                if (answer.Sure is not null) Interlocked.Increment(ref updated);
                else if (answer.Choices.Count > 0) Interlocked.Increment(ref unsure);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !token.IsCancellationRequested)
            {
                Interlocked.Increment(ref failed);
                Interlocked.Increment(ref failedInARow);
            }
            var done = Interlocked.Increment(ref tried);
            progress?.Invoke(done, due.Length);
        });

        var rated = 0;
        var pages = (await _store.LoadPagesToRateAsync(time - Rest, cancellationToken)).Where(online.CanRate);
        await Parallel.ForEachAsync(pages, new ParallelOptions { MaxDegreeOfParallelism = AtOnce, CancellationToken = cancellationToken }, async (page, token) =>
        {
            if (Volatile.Read(ref failedInARow) >= FailuresUntilItStops) return;
            try
            {
                await _store.SaveRatingAsync(page, await online.RatingAsync(page, token), time, token);
                Interlocked.Exchange(ref failedInARow, 0);
                Interlocked.Increment(ref rated);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !token.IsCancellationRequested)
            {
                // The one from last time stays.
                Interlocked.Increment(ref failedInARow);
            }
        });
        return new(tried, updated, unsure, failed) { NeedsCheck = updated > 0 && await _store.HasDoubleShowsAsync(cancellationToken), Rated = rated };
    }

    private async Task<OnlineAnswer> FindOneAsync(CatalogTitleSummary title, bool isGuess, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var details = await catalog.LoadTitleDetailsAsync(title.Id, cancellationToken);
        var looksLikeAFilm = title.Kind != MediaKind.Movie || title.Year is not null || title.Quality != "Video"
            || details?.MovieFiles.Any(file => FolderNames.IsInMoviesFolder(file.Path, file.RootPath)) != false;
        var askedMovies = online.KnowsMovies;
        var answer = await online.FindAsync(title.Kind, MetadataSearchAliasBuilder.Build(title, details), title.Year, looksLikeAFilm, cancellationToken);
        if (answer.Sure is { } sure)
        {
            await ApplyAsync(title.Id, sure, answer.Confidence, isGuess, isGuess || !HasPoster(title), isGuess || string.IsNullOrWhiteSpace(title.BackdropPath), false, cancellationToken);
            await _store.SaveLookupAsync(title.Id, now, askedMovies, MetadataMatchPolicy.Spelling(sure, title.DisplayTitle), sure.Year, [], cancellationToken);
        }
        else
        {
            await _store.SaveLookupAsync(title.Id, now, askedMovies, null, null, answer.Choices, cancellationToken);
        }
        return answer;
    }

    public async Task<IReadOnlyList<string>> UnsureTitlesAsync(CancellationToken cancellationToken = default)
        => (await _store.LoadLookupsAsync(cancellationToken)).Where(item => item.Value.IsUnsure).Select(item => item.Key).ToArray();

    public Task<IReadOnlyList<OnlineTitle>> ChoicesAsync(string titleId, CancellationToken cancellationToken = default) => _store.LoadChoicesAsync(titleId, cancellationToken);

    public Task<IReadOnlyList<OnlineTitle>> SearchAsync(MediaKind kind, string words, CancellationToken cancellationToken = default) => online.SearchAsync(kind, words, cancellationToken);

    /// <summary>The user's word is final: name, year, picture and description come from this title.</summary>
    public async Task ChooseAsync(string titleId, OnlineTitle chosen, CancellationToken cancellationToken = default)
    {
        await ApplyAsync(titleId, chosen, 1, true, true, true, true, cancellationToken);
        await _store.SaveLookupAsync(titleId, Answered, true, chosen.Title, chosen.Year, [], cancellationToken);
    }

    public Task NoneOfTheseAsync(string titleId, CancellationToken cancellationToken = default)
        => _store.SaveLookupAsync(titleId, Answered, true, null, null, [], cancellationToken);

    private async Task ApplyAsync(
        string titleId, OnlineTitle found, double confidence, bool replaces, bool wantsPoster, bool wantsBackdrop, bool isChosen, CancellationToken cancellationToken)
    {
        var poster = wantsPoster ? await save(titleId, null, found.Poster, cancellationToken) : null;
        var backdrop = wantsBackdrop ? await save(titleId, "backdrop", found.Backdrop, cancellationToken) : null;
        await _store.ApplyAsync(new CatalogMetadataUpdate(
            titleId, found.Year, found.Description, poster, found.Provider, found.ProviderId, found.Page.ToString(), found.Poster?.ToString(), confidence,
            backdrop, found.Backdrop?.ToString()) { Replaces = replaces, IsChosen = isChosen, Rating = found.Rating }, cancellationToken);
    }

    private static bool HasPoster(CatalogTitleSummary title)
        => !string.IsNullOrWhiteSpace(title.ArtworkPath)
            // Small pictures that were taken over from ReelShelf.
            && !title.ArtworkPath.EndsWith("-legacy.png", StringComparison.OrdinalIgnoreCase)
            && !title.ArtworkPath.EndsWith("-legacy.ico", StringComparison.OrdinalIgnoreCase);
}
