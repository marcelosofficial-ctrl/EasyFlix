using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.Services;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

/// <summary>One title: what it is, its episodes or files, and playing it.</summary>
public partial class DetailsPage : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly BrowseViewModel _library;
    private readonly CatalogStore _store;
    private readonly TitleDetailsViewModel _viewModel;
    private readonly string? _mediaFileId;
    private readonly ScaleTransform _posterSize = new(1, 1);
    private readonly TranslateTransform _posterPlace = new();
    private PosterLight? _card;
    private bool _starting, _refreshing, _leaving;

    public DetailsPage(BrowseWindow shell, BrowseViewModel library, CatalogTitleSummary title, string? mediaFileId)
    {
        InitializeComponent();
        _shell = shell;
        _library = library;
        _store = library.Store;
        _mediaFileId = mediaFileId;
        DataContext = _viewModel = new TitleDetailsViewModel(_store, title);
        Poster.RenderTransform = new TransformGroup { Children = { _posterSize, _posterPlace } };

        // Everything the card already knew is on the page at once. Files and tracks follow.
        ShowTitle(title);
        Heart.IsChecked = library.IsFavorite(title.Id);
        Files.Visibility = Playback.Visibility = Visibility.Hidden;

        _viewModel.PropertyChanged += ViewModel_Changed;
        _store.ProgressChanged += Store_ProgressChanged;
        SizeChanged += (_, _) => Fit();
        PreviewKeyDown += (_, e) => { if (e is { IsRepeat: true, Key: Key.Enter or Key.Space }) e.Handled = true; };
    }

    private void ShowTitle(CatalogTitleSummary title)
    {
        Heading.Title = PosterName.Text = title.DisplayTitle;
        Quality.Text = title.Quality;
        QualityMark.Visibility = string.IsNullOrWhiteSpace(title.Quality) || title.Quality == "Video" ? Visibility.Collapsed : Visibility.Visible;
        About.Text = title.Description;
        About.Visibility = string.IsNullOrWhiteSpace(title.Description) ? Visibility.Collapsed : Visibility.Visible;
        Art.Gray = title.Availability != CatalogAvailability.Online;
        Art.Path = title.ArtworkPath;
        Backdrop.Fallback = title.ArtworkPath;
        Backdrop.Path = title.BackdropPath;
    }

    public string TitleId => _viewModel.Title.Id;

    // ---- Coming and going ----

    private FrameworkElement[] Parts => [Ground, Scene, Words, PosterShadow, Lower, BackButton];

    /// <summary>The poster grows from its card to its place here while the rest fades in.</summary>
    public async Task OpenAsync(FrameworkElement? card)
    {
        // The second click of a double click must not press something on this page.
        IsHitTestVisible = false;
        Viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        UpdateLayout();
        foreach (var part in Parts) Motion.Set(part, OpacityProperty, 0);
        PlayButton.Focus();

        var flies = false;
        if (PlaceOf(card) is { } from)
        {
            flies = true;
            if (Child<Artwork>(_card!) is { } picture) Art.StartFrom(picture);
            _card!.Visibility = Visibility.Hidden;
            var slot = PosterSlot.TranslatePoint(default, this);
            Motion.Set(_posterSize, ScaleTransform.ScaleXProperty, from.Width / PosterSlot.Width);
            Motion.Set(_posterSize, ScaleTransform.ScaleYProperty, from.Height / PosterSlot.Height);
            Motion.Set(_posterPlace, TranslateTransform.XProperty, from.X - slot.X);
            Motion.Set(_posterPlace, TranslateTransform.YProperty, from.Y - slot.Y);
        }
        else
        {
            Motion.Set(Poster, OpacityProperty, 0);
        }

        await Motion.Drawn();
        if (_leaving) return;
        if (flies) Motion.Fly(_posterSize, _posterPlace, 1, 1, default, Motion.FocusMs);
        else Motion.Fade(Poster, 1, Motion.FocusMs);
        // The page behind is covered before the words come, so two titles are never readable at once.
        const int cover = 90;
        Motion.Fade(Ground, 1, cover * 2);
        await Task.Delay(cover);
        if (_leaving) return;
        foreach (var part in Parts)
            if (part != Ground) Motion.Fade(part, 1, Motion.FocusMs - cover);
        await Task.Delay(Motion.FocusMs - cover);
        if (_leaving) return;
        IsHitTestVisible = true;
        Viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
    }

    /// <summary>The same way back, from wherever the opening had come to.</summary>
    public void Close(FrameworkElement? card, Action done)
    {
        _leaving = true;
        IsHitTestVisible = false;
        Viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        _viewModel.StopReading();
        if (_card is not null) _card.Visibility = Visibility.Visible;
        if (Viewer.VerticalOffset < 60 && PlaceOf(card) is { } to)
        {
            _card!.Visibility = Visibility.Hidden;
            var slot = PosterSlot.TranslatePoint(default, this);
            Motion.Fly(_posterSize, _posterPlace, to.Width / PosterSlot.Width, to.Height / PosterSlot.Height, new Point(to.X - slot.X, to.Y - slot.Y), Motion.ChromeMs);
        }
        else
        {
            Motion.Fade(Poster, 0);
        }

        foreach (var part in Parts)
            if (part != Ground) Motion.Fade(part, 0, 110);
        Motion.Fade(Ground, 0, done: () =>
        {
            Release();
            done();
        });
    }

    /// <summary>Lets go of everything outside this page. Safe to call twice.</summary>
    public void Release()
    {
        _leaving = true;
        _viewModel.StopReading();
        _store.ProgressChanged -= Store_ProgressChanged;
        _card?.ClearValue(VisibilityProperty);
        _card = null;
    }

    /// <summary>Where the poster of a card is on this page, if there is one in view and motion is on.</summary>
    private Rect? PlaceOf(FrameworkElement? card)
    {
        if (!Motion.On || card is not { IsLoaded: true } || Child<PosterLight>(card) is not { } picture) return null;
        if (picture.ActualHeight < picture.ActualWidth || !card.IsVisible) return null;
        var place = picture.TransformToVisual((Visual)Parent).TransformBounds(new Rect(picture.RenderSize));
        if (!place.IntersectsWith(new Rect(RenderSize))) return null;
        _card = picture;
        return place;
    }

    private static T? Child<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if ((child as T ?? Child<T>(child)) is { } found) return found;
        }
        return null;
    }

    // ---- Content ----

    /// <param name="opened">The rows are made once the poster has landed, so they cannot make it stutter.</param>
    public async Task LoadAsync(Task opened)
    {
        await _viewModel.LoadAsync(_mediaFileId);
        await opened;
        if (_leaving) return;
        var seasons = _viewModel.Seasons;
        SeasonTabs.ItemsSource = seasons;
        var tabs = _viewModel.Title.Kind != MediaKind.Movie && seasons.Count > 1;
        SeasonTabs.Visibility = tabs ? Visibility.Visible : Visibility.Collapsed;
        FilesHeading.Visibility = tabs || seasons.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        FilesHeading.Text = seasons.FirstOrDefault()?.Label;
        NameList(seasons.FirstOrDefault()?.Label);

        var chosen = _viewModel.SelectedEntry;
        SeasonTabs.SelectedItem = seasons.FirstOrDefault(season => chosen is not null && season.Entries.Contains(chosen));
        EntryList.SelectedItem = chosen;
        Files.Visibility = Visibility.Visible;
        Motion.Enter(Files);
        ShowPlayback();

        if (await _library.Finder.ChoicesAsync(TitleId) is { Count: > 0 } choices && !_leaving)
            await AskWhichAsync(choices, "Your choice brings the poster, the name and the description. Your file stays as it is.");
    }

    // ---- Which one is it? ----

    public sealed record TitleChoice(OnlineTitle Title, string? Picture)
    {
        public string Facts => Title.Year is null ? Title.Provider : $"{Title.Year}  \u00b7  {Title.Provider}";
        public string Spoken => $"{Title.Title}, {Title.Year}, from {Title.Provider}";
    }

    private async Task AskWhichAsync(IReadOnlyList<OnlineTitle> titles, string note)
    {
        var pictures = await Task.WhenAll(titles.Select(async title =>
        {
            try { return await _library.Pictures.SaveAsync(TitleId, null, title.Poster); }
            catch (Exception exception) { Debug.WriteLine(exception); return null; }
        }));
        if (_leaving) return;
        ShowWhich(titles.Zip(pictures, (title, picture) => new TitleChoice(title, picture)).ToArray(), note);
    }

    private void ShowWhich(TitleChoice[] choices, string note)
    {
        Choices.ItemsSource = choices;
        WhichNote.Text = note;
        if (Which.Visibility == Visibility.Visible) return;
        Which.Visibility = Visibility.Visible;
        Motion.Enter(Which);
    }

    private async void WrongTitle_Click(object sender, RoutedEventArgs e)
    {
        OtherName.Text = _viewModel.Title.DisplayTitle;
        // The answer takes a moment, and another name can be typed meanwhile.
        ShowWhich([], string.Empty);
        Which.BringIntoView();
        OtherName.Focus();
        OtherName.SelectAll();
        await FindOtherAsync();
        Which.BringIntoView();
    }

    private async void FindOther_Click(object sender, RoutedEventArgs e) => await FindOtherAsync();

    private async void OtherName_KeyDown(object sender, KeyEventArgs e)
    {
        if (e is not { Key: Key.Enter, IsRepeat: false }) return;
        e.Handled = true;
        await FindOtherAsync();
    }

    private async Task FindOtherAsync()
    {
        var words = OtherName.Text.Trim();
        if (words.Length == 0 || !FindOther.IsEnabled) return;
        FindOther.IsEnabled = false;
        WhichNote.Text = $"Looking for \u201c{words}\u201d.";
        try
        {
            var found = await _library.Finder.SearchAsync(_viewModel.Title.Kind, words);
            await AskWhichAsync(found, found.Count > 0 ? "Your choice brings the poster, the name and the description. Your file stays as it is."
                : _viewModel.Title.Kind == MediaKind.Movie && !_library.HasMovieKey ? "Nothing found. Movies need a free TMDB key. You can add it in Settings."
                : $"Nothing found for \u201c{words}\u201d. Try another name.");
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            await AskWhichAsync([], "The search did not work. Check your internet connection and try again.");
        }
        finally
        {
            FindOther.IsEnabled = true;
        }
    }

    private async void Choice_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not TitleChoice choice) return;
        try
        {
            Which.IsEnabled = false;
            await _library.ChooseAsync(TitleId, choice.Title);
            if (_leaving || _library.TitleOf(TitleId) is not { } title) return;
            HideWhich();
            ShowTitle(title);
            _viewModel.Show(title);
            Motion.Set(Art, OpacityProperty, 0);
            Motion.Fade(Art, 1, Motion.FocusMs);
        }
        catch (Exception ex)
        {
            _shell.Say("This could not be changed. " + ex.Message);
        }
        finally
        {
            Which.IsEnabled = true;
        }
    }

    private async void NoneOfThese_Click(object sender, RoutedEventArgs e)
    {
        HideWhich();
        try
        {
            // Closing a search the user opened is not an answer about the title.
            if ((await _library.Finder.ChoicesAsync(TitleId)).Count > 0) await _library.NoneOfTheseAsync(TitleId);
        }
        catch (Exception ex)
        {
            _shell.Say("Your answer could not be saved. " + ex.Message);
        }
    }

    private void HideWhich()
    {
        Which.Visibility = Visibility.Collapsed;
        PlayButton.Focus();
    }

    // Shown in one piece once the tracks are known, so nothing in it moves afterwards.
    private void ShowPlayback()
    {
        if (Playback.IsVisible || _viewModel.IsReading || Files.Visibility != Visibility.Visible) return;
        Playback.Visibility = Visibility.Visible;
        Motion.Enter(Playback);
    }

    private void NameList(string? name)
        => System.Windows.Automation.AutomationProperties.SetName(EntryList, name ?? "Files");

    private void Season_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (SeasonTabs.SelectedItem is not DetailsSeason season) return;
        EntryList.ItemsSource = season.Entries;
        NameList(season.Label);
        // Play always means the row that is marked, so another season marks its first episode that is left to watch.
        EntryList.SelectedItem = _viewModel.SelectedEntry is { } chosen && season.Entries.Contains(chosen)
            ? chosen
            : season.Entries.FirstOrDefault(entry => entry is { Problem: null, Percent: < 100 }) ?? season.Entries[0];
    }

    private void Entry_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (EntryList.SelectedItem is PlayableEntry entry) _viewModel.SelectedEntry = entry;
    }

    private void ViewModel_Changed(object? sender, PropertyChangedEventArgs e)
    {
        ProblemLine.Visibility = _viewModel.Problem is null ? Visibility.Collapsed : Visibility.Visible;
        TrackProblem.Visibility = _viewModel.TrackProblem is null ? Visibility.Collapsed : Visibility.Visible;
        Tracks.Opacity = _viewModel.IsReading ? 0.45 : 1;
        ShowPlayback();
    }

    // The player saves the place every few seconds, from its own thread.
    private void Store_ProgressChanged()
    {
        if (_refreshing) return;
        _refreshing = true;
        Dispatcher.BeginInvoke(async () =>
        {
            _refreshing = false;
            try { await _viewModel.RefreshProgressAsync(); }
            catch (Exception ex) { Debug.WriteLine(ex); }
        }, DispatcherPriority.Background);
    }

    private void Fit()
    {
        // On a narrow window, playback goes above the list, so it is not below hundreds of episodes.
        var narrow = ActualWidth < 860;
        Grid.SetRow(Playback, narrow ? 0 : 1);
        Grid.SetColumn(Playback, narrow ? 0 : 1);
        Playback.Margin = narrow ? new Thickness(0, 0, 0, 28) : new Thickness(36, 6, 0, 0);
        Playback.HorizontalAlignment = narrow ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
        PosterSlot.Visibility = ActualWidth < 620 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Viewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource != Viewer) return;
        TopShade.Opacity = Math.Min(1, Viewer.VerticalOffset / 160);
        Parallax.Y = Motion.On ? Viewer.VerticalOffset * 0.35 : 0;
    }

    // ---- Playing ----

    public Task PlayAsync() => LaunchSelectedAsync(resume: true);

    private async void Play_Click(object sender, RoutedEventArgs e) => await PlayAsync();

    private async void PlayRow_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not PlayableEntry entry) return;
        EntryList.SelectedItem = entry;
        await PlayAsync();
    }

    private async void Entry_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) await PlayAsync();
    }

    private async void Entry_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        await PlayAsync();
    }

    private async void StartOver_Click(object sender, RoutedEventArgs e)
    {
        if (await ClearSelectedProgressAsync(null)) await LaunchSelectedAsync(resume: false);
    }

    private async Task LaunchSelectedAsync(bool resume)
    {
        // A double click asks twice, and mpv needs a moment to open.
        if (_starting || _viewModel.SelectedEntry is not { } entry) return;
        _starting = true;
        try
        {
            if (entry.Problem is not null || !await Task.Run(() => File.Exists(entry.File.Path)))
            {
                _shell.Say(Players.FileGone);
                return;
            }

            var player = _viewModel.FindPlayer();
            var from = resume ? entry.ResumeAt : null;
            await _shell.LightsDownAsync(_viewModel.Title, from is { } place && player.SupportsResume
                ? $"Lights down. Going on at {PlaybackText.Position(place)} in {player.Name}."
                : $"Lights down. Starting in {player.Name}.");
            var result = await player.LaunchAsync(
                entry.File.Path, entry.File.Id, _viewModel.BuildPlaybackSelection(from, entry.Duration));
            if (result.Started) _shell.Say(result.Message);
            else _shell.Say(result.Message, "Choose player", _shell.ShowPlaybackSettings);
        }
        catch (Exception ex)
        {
            _shell.LightsUp();
            _shell.Say("This file could not be played. " + ex.Message);
        }
        finally
        {
            _starting = false;
        }
    }

    // ---- The other buttons ----

    private void Back_Click(object sender, RoutedEventArgs e) => _shell.CloseTitle(restore: true);

    private void Player_Click(object sender, RoutedEventArgs e) => _shell.ShowPlaybackSettings();

    private async void Heart_Click(object sender, RoutedEventArgs e)
    {
        var next = Heart.IsChecked == true;
        try
        {
            await _library.SetFavoriteAsync(TitleId, next);
        }
        catch (Exception ex)
        {
            Heart.IsChecked = !next;
            _shell.Say("The favorite could not be saved. " + ex.Message);
        }
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        More.ContextMenu!.PlacementTarget = More;
        More.ContextMenu.IsOpen = true;
    }

    private async void MarkWatched_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedEntry is not { Problem: null, File: var file }) return;
        try
        {
            if (!await CatalogMediaProbeService.IsAvailableAsync())
            {
                _shell.Say("FFprobe is required to mark a file watched without playing it.");
                return;
            }

            var duration = await CatalogMediaProbeService.DurationAsync(file.Path);
            if (duration is null || duration.Value.TotalSeconds <= 0)
            {
                _shell.Say("The length of this file could not be read, so nothing was changed.");
                return;
            }

            var durationSeconds = duration.Value.TotalSeconds;
            await _store.SavePlaybackProgressAsync(file.Id, durationSeconds, durationSeconds);
            _shell.Say("Marked watched.");
        }
        catch (Exception ex)
        {
            _shell.Say("This could not be marked watched. " + ex.Message);
        }
    }

    // Works for a file on an unplugged drive too: only the saved place goes.
    private async void MarkUnwatched_Click(object sender, RoutedEventArgs e)
        => await ClearSelectedProgressAsync("Marked unwatched.");

    private async Task<bool> ClearSelectedProgressAsync(string? message)
    {
        if (_viewModel.SelectedEntry?.File is not { } file) return false;
        try
        {
            await _store.DeletePlaybackProgressAsync(file.Id);
            if (message is not null) _shell.Say(message);
            return true;
        }
        catch (Exception ex)
        {
            _shell.Say("The saved place could not be cleared. " + ex.Message);
            return false;
        }
    }

    private void OpenLocation_Click(object sender, RoutedEventArgs e)
    {
        var file = _viewModel.SelectedEntry?.File;
        if (file is null)
        {
            _shell.Say("Select a file or episode first.");
            return;
        }

        if (!File.Exists(file.Path))
        {
            _shell.Say("This file is currently unavailable. Reconnect its drive or restore the file, then check your folders again.");
            return;
        }

        var start = new ProcessStartInfo("explorer.exe") { UseShellExecute = true };
        start.ArgumentList.Add("/select,");
        start.ArgumentList.Add(file.Path);
        Process.Start(start);
    }
}
