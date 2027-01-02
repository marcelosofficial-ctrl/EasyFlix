using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using EasyFlix.App.Services;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.ViewModels;

public sealed record AudioTrackChoice(AudioStreamInfo Stream, string Label);
public sealed record SubtitleTrackChoice(CatalogSubtitleStreamInfo? Track, string Label);
public sealed record DetailsSeason(string Label, IReadOnlyList<PlayableEntry> Entries);

/// <summary>One row: an episode, or one file of a movie.</summary>
public sealed class PlayableEntry(CatalogMediaFileSummary file, string number, string name, string? note, string? problem) : INotifyPropertyChanged
{
    public CatalogMediaFileSummary File => file;
    public string Number => number;
    public string Name => name;
    /// <summary>What tells two files of the same thing apart: quality and size.</summary>
    public string? Note => note;
    /// <summary>Why it cannot play, or null.</summary>
    public string? Problem => problem;
    public string State { get; private set; } = problem ?? string.Empty;
    public double Percent { get; private set; }
    public double? ResumeAt { get; private set; }
    public double? Duration { get; private set; }
    public string Spoken => string.Join(", ", new[] { Name, Note, State }.Where(part => !string.IsNullOrEmpty(part)));

    public void SetProgress((double Position, double? Duration)? progress)
    {
        var (text, percent) = progress is { } saved ? PlaybackText.State(saved.Position, saved.Duration) : (string.Empty, 0);
        (State, Percent, Duration) = (problem ?? text, percent, progress?.Duration);
        ResumeAt = progress is { } place && PlaybackProgressPolicy.IsContinueWatching(place.Position, place.Duration) ? place.Position : null;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class TitleDetailsViewModel(CatalogStore store, CatalogTitleSummary title) : INotifyPropertyChanged
{
    private readonly CatalogMediaProbeService _probe = new();
    private CancellationTokenSource? _reading;
    private PlayableEntry? _selectedEntry;

    public CatalogTitleSummary Title { get; private set; } = title;

    public void Show(CatalogTitleSummary title)
    {
        Title = title;
        OnPropertyChanged(nameof(Facts));
    }
    public IReadOnlyList<DetailsSeason> Seasons { get; private set; } = [];
    public IPlaybackLauncher Player { get; private set; } = Players.Create(store);

    public PlayableEntry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (ReferenceEquals(_selectedEntry, value)) return;
            _selectedEntry = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedEntry));
            NotifyPlay();
            _ = InspectSelectedAsync();
        }
    }

    public bool HasSelectedEntry => SelectedEntry is not null;
    public bool CanPlay => Seasons.Count == 0 ? Title.Availability == CatalogAvailability.Online : SelectedEntry is { Problem: null };
    public bool CanStartOver => CanPlay && SelectedEntry?.ResumeAt is not null;
    public string PlayLabel => SelectedEntry is { Problem: null, ResumeAt: { } place } ? $"Resume at {PlaybackText.Position(place)}" : "Play";
    public string? Problem => Seasons.Count == 0 ? null : SelectedEntry is null ? "No file belongs to this title any more." : SelectedEntry.Problem;

    public string Facts => string.Join("  \u00b7  ", (Title.Kind == MediaKind.Movie
        ? new[] { Title.Year, Title.KindLabel, RunningTime, Title.RatingText }
        : [Title.Year, Count(Title.SeasonCount, "season"), Count(Title.EpisodeCount, "episode"), Title.RatingText]).Where(fact => !string.IsNullOrWhiteSpace(fact)));

    private string? RunningTime { get; set; }

    // ---- Tracks ----

    public IReadOnlyList<AudioTrackChoice> AudioTracks { get; private set; } = [];
    public IReadOnlyList<SubtitleTrackChoice> SubtitleTracks { get; private set; } = [];
    public AudioTrackChoice? SelectedAudio { get; set; }
    public SubtitleTrackChoice? SelectedSubtitle { get; set; }

    public bool HasTracks => AudioTracks.Count > 0 || SubtitleTracks.Count > 1;
    public bool CanChooseTracks => HasTracks && Player.SupportsAudioSelection && Player.SupportsSubtitleSelection;
    public bool ListsTracks => HasTracks && !CanChooseTracks;
    public string AudioText => AudioTracks.Count == 0 ? "None" : string.Join("\n", AudioTracks.Select(track => track.Label));
    public string SubtitleText => SubtitleTracks.Count < 2 ? "None" : string.Join("\n", SubtitleTracks.Skip(1).Select(track => track.Label));
    public string? TrackProblem { get; private set; }
    public bool IsReading { get; private set; }
    private string? _tracksOf;

    public string PlayerNote => (Player.SupportsProgressTracking
        ? $"Plays in {Player.Name}. EasyFlix saves your place."
        : $"Plays in {Player.Name}. EasyFlix can't save your place there. It can with VLC or mpv.")
        + (ListsTracks ? $" Choose audio and subtitles in {(Player.SupportsProgressTracking ? Player.Name : "the player")}." : string.Empty);

    public async Task LoadAsync(string? mediaFileId)
    {
        var details = await Task.Run(() => store.LoadTitleDetailsAsync(Title.Id));
        var progress = await store.LoadTitleProgressAsync(Title.Id);
        mediaFileId ??= await store.LoadPlayTargetAsync(Title.Id);

        // Looking up every file can take a while on a network drive.
        var seasons = await Task.Run(() => details is null ? [] : Build(details));
        foreach (var entry in seasons.SelectMany(season => season.Entries))
            if (progress.TryGetValue(entry.File.Id, out var saved)) entry.SetProgress(saved);

        if (details is not null) Title = details.Title;
        Seasons = seasons;
        var all = seasons.SelectMany(season => season.Entries).ToArray();
        SelectedEntry = all.FirstOrDefault(entry => string.Equals(entry.File.Id, mediaFileId, StringComparison.OrdinalIgnoreCase))
            ?? all.FirstOrDefault(entry => entry.Problem is null) ?? all.FirstOrDefault();
        OnPropertyChanged(string.Empty);
    }

    private static IReadOnlyList<DetailsSeason> Build(CatalogTitleDetails details)
    {
        if (details.MovieFiles.Count > 0)
            return [new(details.MovieFiles.Count == 1 ? "File" : "Versions",
                details.MovieFiles.Select(file => new PlayableEntry(file, "", Path.GetFileNameWithoutExtension(file.Path), About(file), ProblemOf(file))).ToArray())];

        var filled = details.Seasons.Where(season => season.Episodes.Count > 0).ToArray();
        return filled.SelectMany(season =>
        {
            var twice = season.Episodes.GroupBy(episode => (episode.EpisodeNumber, episode.DisplayTitle)).Where(same => same.Count() > 1).Select(same => same.Key).ToHashSet();
            return EpisodeRanges.Split(season.Episodes, episode => episode.EpisodeNumber).Select(part => new DetailsSeason(
                part.Range.Length == 0 ? season.Label : filled.Length == 1 ? part.Range : $"{season.Label}, {part.Range}",
                part.Items.Select(episode => new PlayableEntry(
                    episode.File, episode.EpisodeNumber?.ToString() ?? "", episode.DisplayTitle,
                    twice.Contains((episode.EpisodeNumber, episode.DisplayTitle)) ? About(episode.File) : null, ProblemOf(episode.File))).ToArray()));
        }).ToArray();
    }

    private static string? ProblemOf(CatalogMediaFileSummary file)
        => CardText.Problem(file.Availability, file.RootPath) ?? (File.Exists(file.Path) ? null : "File not found");

    private static string About(CatalogMediaFileSummary file)
        => file.SizeBytes is not > 0 ? file.Quality : $"{file.Quality}, {(file.SizeBytes >= 1L << 30 ? $"{file.SizeBytes.Value / (double)(1L << 30):0.0} GB" : $"{Math.Max(1, file.SizeBytes.Value >> 20)} MB")}";

    private static string? Count(int count, string word) => count switch { 0 => null, 1 => $"1 {word}", _ => $"{count:N0} {word}s" };

    public async Task RefreshProgressAsync()
    {
        var progress = await store.LoadTitleProgressAsync(Title.Id);
        foreach (var entry in Seasons.SelectMany(season => season.Entries))
            entry.SetProgress(progress.TryGetValue(entry.File.Id, out var saved) ? saved : null);
        NotifyPlay();
    }

    /// <summary>Reads the tracks of the selected file. Only the newest request may show its result.</summary>
    public async Task InspectSelectedAsync()
    {
        StopReading();
        var reading = _reading = new CancellationTokenSource();
        if (SelectedEntry is not { Problem: null, File: var file })
        {
            ShowTracks(null, [], [], null);
            return;
        }

        // The tracks of the file before stay in view until the new ones are known.
        IsReading = true;
        NotifyTracks();

        try
        {
            // Moving through the list with the arrow keys should not start a read for every row.
            await Task.Delay(120, reading.Token);
            if (!await CatalogMediaProbeService.IsAvailableAsync(cancellationToken: reading.Token))
            {
                ShowTracks(file, [], [], "Install FFmpeg to see audio and subtitle tracks here. Playing works without it.");
                return;
            }

            // Not on the thread of the window: the folder may be on a slow drive, and the first name of a language takes long.
            var (found, length, audio, subtitles) = await Task.Run(async () =>
            {
                var tracks = _probe.InspectAsync(file.Path, cancellationToken: reading.Token);
                var time = Title.Kind == MediaKind.Movie ? await CatalogMediaProbeService.DurationAsync(file.Path, cancellationToken: reading.Token) : null;
                var streams = await tracks;
                return (streams, time, TrackText.Audio(streams.AudioStreams), TrackText.Subtitles(streams.SubtitleTracks));
            }, reading.Token);
            if (reading.IsCancellationRequested) return;

            RunningTime = length is { } time ? PlaybackText.Duration(time.TotalSeconds) : null;
            OnPropertyChanged(nameof(Facts));
            ShowTracks(file,
                found.AudioStreams.Zip(audio, (stream, label) => new AudioTrackChoice(stream, label)).ToArray(),
                [new(null, "Off"), .. found.SubtitleTracks.Zip(subtitles, (track, label) => new SubtitleTrackChoice(track, label))],
                null);
            await Task.Run(() => store.SaveStreamSnapshotAsync(file.Id, found));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (!reading.IsCancellationRequested) ShowTracks(file, [], [], "The tracks of this file could not be read. Playing may still work.");
        }
    }

    public void StopReading() => _reading?.Cancel();

    private void ShowTracks(CatalogMediaFileSummary? file, IReadOnlyList<AudioTrackChoice> audio, IReadOnlyList<SubtitleTrackChoice> subtitles, string? problem)
    {
        (_tracksOf, IsReading) = (file?.Id, false);
        (AudioTracks, SubtitleTracks, TrackProblem) = (audio, subtitles, problem);
        (SelectedAudio, SelectedSubtitle) = (audio.FirstOrDefault(), subtitles.FirstOrDefault());
        NotifyTracks();
    }

    public PlaybackSelection BuildPlaybackSelection(double? resumeAt, double? duration)
        => _tracksOf == SelectedEntry?.File.Id
            ? new(SelectedAudio?.Stream.Index, SelectedSubtitle?.Track, SelectedSubtitle is not null, resumeAt, duration)
            : new(null, null, false, resumeAt, duration);

    /// <summary>Looks again, because a player may have been installed or chosen since the page was opened.</summary>
    public IPlaybackLauncher FindPlayer()
    {
        Player = Players.Create(store);
        NotifyTracks();
        return Player;
    }

    private void NotifyPlay()
    {
        foreach (var name in new[] { nameof(CanPlay), nameof(CanStartOver), nameof(PlayLabel), nameof(Problem) }) OnPropertyChanged(name);
    }

    private void NotifyTracks()
    {
        foreach (var name in new[] { nameof(AudioTracks), nameof(SubtitleTracks), nameof(SelectedAudio), nameof(SelectedSubtitle), nameof(CanChooseTracks),
            nameof(ListsTracks), nameof(AudioText), nameof(SubtitleText), nameof(TrackProblem), nameof(IsReading), nameof(PlayerNote) }) OnPropertyChanged(name);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
