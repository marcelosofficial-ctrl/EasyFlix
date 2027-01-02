using System.Globalization;
using System.Text.Json;
using EasyFlix.Core.Models;
using Microsoft.Data.Sqlite;

namespace EasyFlix.Core.Services;

public sealed record CatalogMetadataUpdate(
    string TitleId,
    string? Year,
    string Description,
    string? ArtworkPath,
    string Provider,
    string ProviderId,
    string ProviderUrl,
    string? ArtworkSourceUrl,
    double Confidence,
    string? BackdropPath = null,
    string? BackdropSourceUrl = null)
{
    /// <summary>Takes the place of what is there, instead of only filling what is missing.</summary>
    public bool Replaces { get; init; }

    /// <summary>The user said that this is the one.</summary>
    public bool IsChosen { get; init; }

    public double? Rating { get; init; }
}

/// <param name="Tried">When it was last looked up. In the far future once the user has answered.</param>
/// <param name="AskedMovies">Whether there was a key for the film source then.</param>
/// <param name="IsGuess">True if its picture comes from a match that is not sure enough.</param>
public sealed record TitleLookup(DateTimeOffset? Tried, bool AskedMovies, bool IsUnsure, bool IsGuess);

public sealed record LostPicture(string TitleId, bool IsBackdrop, Uri Source, string Path);

public sealed class CatalogMetadataStore(CatalogStore catalogStore)
{
    public async Task ApplyAsync(
        CatalogMetadataUpdate update,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(update.TitleId))
            throw new ArgumentException("Title id is required.", nameof(update));
        if (string.IsNullOrWhiteSpace(update.Provider))
            throw new ArgumentException("Provider is required.", nameof(update));
        if (string.IsNullOrWhiteSpace(update.ProviderId))
            throw new ArgumentException("Provider id is required.", nameof(update));
        if (update.Confidence is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(update));

        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        var now = DateTimeOffset.UtcNow.ToString("O");

        await ExecuteAsync(connection, transaction, """
            UPDATE MediaTitle
            SET Year = CASE
                    WHEN (Year IS NULL OR Year = '') AND $year IS NOT NULL AND $year <> '' THEN $year
                    ELSE Year
                END,
                Kind = CASE WHEN Kind = $tv AND $provider = 'AniList' THEN $anime ELSE Kind END,
                Description = CASE
                    WHEN (Description = '' OR $replaces) AND $description <> '' THEN $description
                    ELSE Description
                END,
                ArtworkPath = CASE
                    WHEN $replaces THEN $artworkPath
                    WHEN $artworkPath IS NOT NULL
                         AND $artworkPath <> ''
                         AND (
                             ArtworkPath IS NULL
                             OR ArtworkPath = ''
                             OR ArtworkPath LIKE '%-legacy.png'
                             OR ArtworkPath LIKE '%-legacy.ico'
                         )
                    THEN $artworkPath
                    ELSE ArtworkPath
                END,
                BackdropPath = CASE
                    WHEN $replaces THEN $backdropPath
                    WHEN $backdropPath IS NOT NULL
                         AND $backdropPath <> ''
                         AND (BackdropPath IS NULL OR BackdropPath = '')
                    THEN $backdropPath
                    ELSE BackdropPath
                END,
                UpdatedUtc = $now
            WHERE Id = $titleId;
            """, cancellationToken,
            ("$year", update.Year),
            ("$description", update.Description ?? string.Empty),
            ("$artworkPath", update.ArtworkPath),
            ("$backdropPath", update.BackdropPath),
            ("$replaces", update.Replaces ? 1 : 0),
            ("$provider", update.Provider), ("$tv", (int)MediaKind.TvShow), ("$anime", (int)MediaKind.Anime),
            ("$now", now),
            ("$titleId", update.TitleId));

        if (update.Replaces)
            await ExecuteAsync(connection, transaction, """
                DELETE FROM ProviderMatch WHERE TitleId = $titleId;
                DELETE FROM ArtworkAsset WHERE TitleId = $titleId;
                """, cancellationToken, ("$titleId", update.TitleId));

        var providerMatchId = update.TitleId + ":" + update.Provider.Trim().ToLowerInvariant();
        await ExecuteAsync(connection, transaction, """
            INSERT INTO ProviderMatch(
                Id, TitleId, Provider, ProviderId, ProviderUrl, Confidence, IsManual, UpdatedUtc)
            VALUES($id, $titleId, $provider, $providerId, $providerUrl, $confidence, $chosen, $now)
            ON CONFLICT(Id) DO UPDATE SET
                ProviderId = excluded.ProviderId,
                ProviderUrl = excluded.ProviderUrl,
                Confidence = excluded.Confidence,
                IsManual = excluded.IsManual,
                UpdatedUtc = excluded.UpdatedUtc;
            """, cancellationToken,
            ("$id", providerMatchId),
            ("$titleId", update.TitleId),
            ("$provider", update.Provider),
            ("$providerId", update.ProviderId),
            ("$providerUrl", update.ProviderUrl),
            ("$confidence", update.Confidence),
            ("$chosen", update.IsChosen ? 1 : 0),
            ("$now", now));

        // "None" from a fresh answer counts as asked. A title the user chose can come from a list that was saved before there were ratings.
        if (update.Rating is not null || !update.IsChosen) await SaveRatingAsync(connection, transaction, update.ProviderUrl, update.Rating, now, cancellationToken);

        if (!string.IsNullOrWhiteSpace(update.ArtworkPath))
        {
            await ExecuteAsync(connection, transaction, """
                INSERT INTO ArtworkAsset(Id, TitleId, Kind, SourceUrl, LocalPath, Width, Height)
                VALUES($id, $titleId, 'poster', $sourceUrl, $localPath, NULL, NULL)
                ON CONFLICT(Id) DO UPDATE SET
                    SourceUrl = excluded.SourceUrl,
                    LocalPath = excluded.LocalPath;
                """, cancellationToken,
                ("$id", update.TitleId + ":poster"),
                ("$titleId", update.TitleId),
                ("$sourceUrl", update.ArtworkSourceUrl),
                ("$localPath", update.ArtworkPath));
        }

        if (!string.IsNullOrWhiteSpace(update.BackdropPath))
        {
            await ExecuteAsync(connection, transaction, """
                INSERT INTO ArtworkAsset(Id, TitleId, Kind, SourceUrl, LocalPath, Width, Height)
                VALUES($id, $titleId, 'backdrop', $sourceUrl, $localPath, NULL, NULL)
                ON CONFLICT(Id) DO UPDATE SET
                    SourceUrl = excluded.SourceUrl,
                    LocalPath = excluded.LocalPath;
                """, cancellationToken,
                ("$id", update.TitleId + ":backdrop"),
                ("$titleId", update.TitleId),
                ("$sourceUrl", update.BackdropSourceUrl),
                ("$localPath", update.BackdropPath));
        }

        transaction.Commit();
    }

    /// <summary>What was asked for each title, and whether its picture was only a guess.</summary>
    public async Task<IReadOnlyDictionary<string, TitleLookup>> LoadLookupsAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.Id, l.TriedUtc, COALESCE(l.AskedMovies, 0), COALESCE(l.Choices, '') <> '',
                EXISTS(SELECT 1 FROM ProviderMatch p WHERE p.TitleId = t.Id)
                AND NOT EXISTS(SELECT 1 FROM ProviderMatch p WHERE p.TitleId = t.Id AND (p.IsManual = 1 OR p.Confidence >= $sure))
                AND NOT EXISTS(SELECT 1 FROM ArtworkAsset a WHERE a.TitleId = t.Id AND a.Kind IN ('poster-manual', 'backdrop-manual'))
            FROM MediaTitle t LEFT JOIN LookupState l ON l.TitleId = t.Id;
            """;
        command.Parameters.AddWithValue("$sure", MetadataMatchPolicy.SureConfidence);
        var result = new Dictionary<string, TitleLookup>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            result[reader.GetString(0)] = new(
                reader.IsDBNull(1) ? null : DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture),
                reader.GetBoolean(2), reader.GetBoolean(3), reader.GetBoolean(4));
        return result;
    }

    /// <param name="title">How the title is called and written from now on, or null to keep what the files say.</param>
    /// <param name="choices">The titles to choose from, or none.</param>
    public async Task SaveLookupAsync(
        string titleId, DateTimeOffset tried, bool askedMovies, string? title, string? year, IReadOnlyList<OnlineTitle> choices, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, """
            INSERT INTO LookupState(TitleId, TriedUtc, AskedMovies, Title, Year, Choices)
            SELECT Id, $tried, $asked, $title, $year, $choices FROM MediaTitle WHERE Id = $id
            ON CONFLICT(TitleId) DO UPDATE SET
                TriedUtc = excluded.TriedUtc,
                AskedMovies = excluded.AskedMovies,
                Title = COALESCE(excluded.Title, LookupState.Title),
                Year = COALESCE(excluded.Year, LookupState.Year),
                Choices = excluded.Choices;
            UPDATE MediaTitle SET
                DisplayTitle = COALESCE($title, DisplayTitle),
                SortTitle = COALESCE($title, SortTitle),
                Year = COALESCE($year, Year)
            WHERE Id = $id;
            """, cancellationToken,
            ("$id", titleId), ("$tried", tried.ToString("O", CultureInfo.InvariantCulture)), ("$asked", askedMovies ? 1 : 0), ("$title", title), ("$year", year),
            ("$choices", choices.Count == 0 ? string.Empty : JsonSerializer.Serialize(choices)));
        transaction.Commit();
    }

    public async Task<IReadOnlyList<OnlineTitle>> LoadChoicesAsync(string titleId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Choices FROM LookupState WHERE TitleId = $id;";
        command.Parameters.AddWithValue("$id", titleId);
        return await command.ExecuteScalarAsync(cancellationToken) is string { Length: > 0 } choices ? JsonSerializer.Deserialize<OnlineTitle[]>(choices) ?? [] : [];
    }

    /// <summary>Pages of titles in the library whose rating was not read since then.</summary>
    public async Task<IReadOnlyList<Uri>> LoadPagesToRateAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT p.ProviderUrl FROM ProviderMatch p LEFT JOIN Rating r ON r.Page = p.ProviderUrl
            WHERE (p.IsManual = 1 OR p.Confidence >= $sure) AND p.TitleId IN (SELECT TitleId FROM MediaFile) AND (r.Page IS NULL OR r.AskedUtc < $since);
            """;
        command.Parameters.AddWithValue("$sure", MetadataMatchPolicy.SureConfidence);
        command.Parameters.AddWithValue("$since", since.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        var pages = new List<Uri>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            if (!reader.IsDBNull(0) && Uri.TryCreate(reader.GetString(0), UriKind.Absolute, out var page)) pages.Add(page);
        return pages;
    }

    /// <param name="score">Null if there is none. That is remembered too, so it is not asked every time.</param>
    public async Task SaveRatingAsync(Uri page, double? score, DateTimeOffset asked, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await SaveRatingAsync(connection, transaction, page.OriginalString, score, asked.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture), cancellationToken);
        transaction.Commit();
    }

    private static Task SaveRatingAsync(SqliteConnection connection, SqliteTransaction transaction, string page, double? score, string asked, CancellationToken cancellationToken)
        => ExecuteAsync(connection, transaction, """
            INSERT INTO Rating(Page, Score, AskedUtc) VALUES($page, $score, $asked)
            ON CONFLICT(Page) DO UPDATE SET Score = excluded.Score, AskedUtc = excluded.AskedUtc;
            """, cancellationToken, ("$page", page), ("$score", score), ("$asked", asked));

    /// <summary>Pictures from the internet whose file is gone, although the drive is there.</summary>
    public async Task<IReadOnlyList<LostPicture>> LoadLostPicturesAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.TitleId, a.Kind, a.SourceUrl, a.LocalPath FROM ArtworkAsset a JOIN MediaTitle t ON t.Id = a.TitleId
            WHERE a.Kind IN ('poster', 'backdrop') AND a.LocalPath IN (t.ArtworkPath, t.BackdropPath) AND a.SourceUrl LIKE 'https://%';
            """;
        var lost = new List<LostPicture>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            if (reader.GetString(3) is var path && Path.IsPathFullyQualified(path) && !File.Exists(path) && Directory.Exists(Path.GetPathRoot(path)))
                lost.Add(new(reader.GetString(0), reader.GetString(1) == "backdrop", new Uri(reader.GetString(2)), path));
        return lost;
    }

    public async Task MovePictureAsync(LostPicture lost, string path, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, """
            UPDATE ArtworkAsset SET LocalPath = $path WHERE TitleId = $id AND LocalPath = $old;
            UPDATE MediaTitle SET ArtworkPath = $path WHERE Id = $id AND ArtworkPath = $old;
            UPDATE MediaTitle SET BackdropPath = $path WHERE Id = $id AND BackdropPath = $old;
            """, cancellationToken, ("$path", path), ("$old", lost.Path), ("$id", lost.TitleId));
        transaction.Commit();
    }

    /// <summary>True if two shows turned out to be the same one. The next folder check makes one card of them.</summary>
    public async Task<bool> HasDoubleShowsAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(
                SELECT 1 FROM ProviderMatch p JOIN MediaTitle t ON t.Id = p.TitleId
                WHERE t.Kind <> $movie AND (p.IsManual = 1 OR p.Confidence >= $sure) AND EXISTS(SELECT 1 FROM MediaFile f WHERE f.TitleId = t.Id AND f.Availability = $online)
                GROUP BY p.Provider, p.ProviderId HAVING COUNT(DISTINCT t.Id) > 1);
            """;
        command.Parameters.AddWithValue("$movie", (int)MediaKind.Movie);
        command.Parameters.AddWithValue("$online", (int)CatalogAvailability.Online);
        command.Parameters.AddWithValue("$sure", MetadataMatchPolicy.SureConfidence);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken)) == 1;
    }

    /// <summary>Gives a home video the picture taken out of it, unless it has one.</summary>
    public async Task SaveFrameAsync(string titleId, string picture, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, "UPDATE MediaTitle SET ArtworkPath = $picture WHERE Id = $id AND COALESCE(ArtworkPath, '') = '';",
            cancellationToken, ("$picture", picture), ("$id", titleId));
        transaction.Commit();
    }

    private async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        await catalogStore.InitializeAsync(cancellationToken);
        return await catalogStore.OpenAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object? Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
