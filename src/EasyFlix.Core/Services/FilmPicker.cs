using EasyFlix.Core.Models;

namespace EasyFlix.Core.Services;

/// <param name="Seconds">How long it is, or null when nothing on this PC can tell.</param>
public sealed record PickedFilm(string TitleId, string MediaFileId, string Path, double? Seconds);

/// <summary>Chooses a film for tonight: one that can play right now and is not too long.</summary>
/// <param name="measure">Reads the length of a file in seconds. Each file is measured once.</param>
public sealed class FilmPicker(CatalogStore store, Func<string, CancellationToken, Task<double?>> measure)
{
    /// <param name="longest">In seconds, or null for any length.</param>
    /// <param name="notTitleId">The one that was picked before. It only comes again if nothing else fits.</param>
    public async Task<PickedFilm?> PickAsync(double? longest, string? notTitleId, CancellationToken cancellationToken = default)
    {
        await store.InitializeAsync(cancellationToken);
        await using var connection = await store.OpenAsync(cancellationToken);
        var films = new List<(PickedFilm Film, bool IsMeasured)>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = $"""
                SELECT t.Id, f.Id, MIN(f.Path), COALESCE(p.DurationSeconds, l.Seconds), p.DurationSeconds IS NOT NULL OR l.MediaFileId IS NOT NULL
                FROM MediaFile f
                JOIN MediaTitle t ON t.Id = f.TitleId
                LEFT JOIN PlaybackProgress p ON p.MediaFileId = f.Id
                LEFT JOIN FileLength l ON l.MediaFileId = f.Id AND l.SizeBytes IS f.SizeBytes
                WHERE {CatalogStore.IsFilm} AND f.Availability = {(int)CatalogAvailability.Online} AND {store.Shown(command, "f")}
                GROUP BY t.Id;
                """;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                films.Add((new PickedFilm(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetDouble(3)), reader.GetBoolean(4)));
        }

        var order = films.Where(film => !HomeVideo.IsMatch(film.Film.Path)).ToArray();
        Random.Shared.Shuffle(order);
        foreach (var (film, isMeasured) in order.OrderBy(film => film.Film.TitleId == notTitleId))
        {
            if (longest is not null && isMeasured && !(film.Seconds <= longest)) continue;
            if (!File.Exists(film.Path)) continue;
            var found = isMeasured ? film : film with { Seconds = await measure(film.Path, cancellationToken) };
            if (!isMeasured)
            {
                using var transaction = connection.BeginTransaction();
                await CatalogStore.ExecuteAsync(connection, transaction, """
                    INSERT OR REPLACE INTO FileLength(MediaFileId, SizeBytes, Seconds) SELECT Id, SizeBytes, $seconds FROM MediaFile WHERE Id = $id;
                    """, cancellationToken, ("$id", found.MediaFileId), ("$seconds", found.Seconds));
                transaction.Commit();
            }

            if (longest is null || found.Seconds <= longest) return found;
        }

        return null;
    }
}
