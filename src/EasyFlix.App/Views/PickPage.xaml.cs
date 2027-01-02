using System.Windows;
using System.Windows.Controls;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.Services;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

/// <summary>"What do we watch?" The posters are shuffled, and one film that can play right now comes forward.</summary>
public partial class PickPage : UserControl
{
    private const int HandMs = 460;
    private const int RiseMs = 600;
    private readonly BrowseWindow _shell;
    private readonly BrowseViewModel _library;
    private readonly FilmPicker _picker;
    private CancellationTokenSource? _round;
    private PickedFilm? _film;

    public PickPage(BrowseWindow shell, BrowseViewModel library)
    {
        InitializeComponent();
        _shell = shell;
        _library = library;
        _picker = new FilmPicker(library.Store, VideoLength.ReadAsync);
        IsVisibleChanged += async (_, _) =>
        {
            // Coming back from the film it picked, it still shows that film.
            if (!IsVisible) _round?.Cancel();
            else if (!_shell.IsTitleOpen && (_film is null || Result.Visibility != Visibility.Visible)) await ShuffleAsync();
        };
    }

    /// <summary>A new visit starts with a new shuffle.</summary>
    public void Forget() => _film = null;

    private double? Longest => Lengths.Children.OfType<RadioButton>().First(chip => chip.IsChecked == true).Tag is string seconds ? double.Parse(seconds) : null;

    private async Task ShuffleAsync()
    {
        _round?.Cancel();
        var stop = (_round = new CancellationTokenSource()).Token;
        Result.Visibility = Visibility.Hidden;
        Motion.Set(Wait, OpacityProperty, 0);
        var hadFocus = Result.IsKeyboardFocusWithin;
        try
        {
            var picking = _picker.PickAsync(Longest, _film?.TitleId, stop);
            // Most of the time it is known at once. Lengths that were never read take a moment longer.
            await Task.WhenAny(picking, Task.Delay(250, stop));
            stop.ThrowIfCancellationRequested();

            var films = _library.Films.OrderByDescending(film => !string.IsNullOrWhiteSpace(film.ArtworkPath)).ToArray();
            var faces = films.Take(Math.Max(7, films.Count(film => !string.IsNullOrWhiteSpace(film.ArtworkPath)))).ToArray();
            Random.Shared.Shuffle(faces);
            var cards = Lay(faces.Take(7).ToArray());
            await Motion.Drawn();

            var order = Enumerable.Range(0, cards.Length).ToArray();
            for (var hand = 0; Motion.On && cards.Length > 1 && (hand < 3 || !picking.IsCompleted); hand++)
            {
                if (hand == 3) Motion.Fade(Wait, 1);
                Fan(cards, order);
                await Task.Delay(HandMs, stop);
                Random.Shared.Shuffle(order);
            }

            var film = await picking;
            stop.ThrowIfCancellationRequested();
            Motion.Fade(Wait, 0);
            if (film is null || _library.TitleOf(film.TitleId) is not { } title) ShowNone(cards);
            else
            {
                _film = film;
                ShowFilm(cards, title, film.Seconds);
            }
            if (!hadFocus) return;
            // The focus ring does not follow a button that is still rising.
            if (Motion.On) await Task.Delay(RiseMs + 40, stop);
            (PlayThis.IsVisible ? PlayThis : Again).Focus();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _shell.Say("No film could be picked. " + ex.Message);
        }
    }

    private (ContentControl Card, Pose Pose)[] Lay(CatalogTitleSummary[] titles)
    {
        Table.Children.Clear();
        return titles.Select((title, i) =>
        {
            var card = new ContentControl
            {
                Content = title, ContentTemplate = (DataTemplate)FindResource("Card"), Focusable = false,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = Motion.On ? 0 : 1
            };
            var pose = new Pose(card);
            pose.Set(y: 40, turn: i - titles.Length / 2);
            Table.Children.Add(card);
            return (card, pose);
        }).ToArray();
    }

    private static void Fan((ContentControl Card, Pose Pose)[] cards, int[] order)
    {
        for (var place = 0; place < order.Length; place++)
        {
            var (card, pose) = cards[order[place]];
            var at = place - (order.Length - 1) / 2d;
            Panel.SetZIndex(card, place);
            Motion.Play(card, OpacityProperty, 1, 200);
            pose.To(at * 118, at * at * 7 + 20, at * 5, ms: 520, delay: place * 20);
        }
    }

    private void ShowFilm((ContentControl Card, Pose Pose)[] cards, CatalogTitleSummary title, double? seconds)
    {
        var chosen = Array.FindIndex(cards, card => ((CatalogTitleSummary)card.Card.Content).Id == title.Id);
        if (chosen < 0)
        {
            // The one at the bottom of the pile becomes the film. It is covered, so nobody sees it change.
            chosen = Array.FindIndex(cards, card => Panel.GetZIndex(card.Card) == 0);
            cards[chosen].Card.Content = title;
        }

        Clear(cards, chosen);
        Panel.SetZIndex(cards[chosen].Card, cards.Length);
        Motion.Play(cards[chosen].Card, OpacityProperty, 1, 200);
        cards[chosen].Pose.To(y: -8, size: 1.18);

        FilmTitle.Title = title.DisplayTitle;
        Facts.Text = string.Join("  \u00b7  ", new[] { title.Year, title.KindLabel, seconds is { } length ? PlaybackText.Duration(length) : null, title.RatingText }
            .Where(fact => !string.IsNullOrWhiteSpace(fact)));
        PlayThis.Visibility = Visibility.Visible;
        Again.Content = "Shuffle again";
        Rise();
        _shell.Announce($"{title.DisplayTitle}, {Facts.Text}");
    }

    private void ShowNone((ContentControl Card, Pose Pose)[] cards)
    {
        Clear(cards, -1);
        FilmTitle.Title = Longest is null ? "Nothing to pick" : "Nothing that short";
        Facts.Text = Longest is null ? "No film in your library can play right now. Connect its drive, or add a folder." : "No film of this length can play right now. Try a longer evening.";
        PlayThis.Visibility = Visibility.Collapsed;
        Again.Content = "Try again";
        Rise();
        _shell.Announce(Facts.Text);
    }

    private static void Clear((ContentControl Card, Pose Pose)[] cards, int except)
    {
        for (var i = 0; i < cards.Length; i++)
        {
            if (i == except) continue;
            var at = i - cards.Length / 2;
            cards[i].Pose.To(at * 118, 520, at * 9, ms: 520, delay: i * 30);
            Motion.Play(cards[i].Card, OpacityProperty, 0, 380, i * 30);
        }
    }

    private void Rise()
    {
        var pose = new Pose(Result);
        if (Motion.On) pose.Set(y: 14);
        Motion.Set(Result, OpacityProperty, 0);
        Result.Visibility = Visibility.Visible;
        pose.To(ms: RiseMs - 200, delay: 200);
        Motion.Play(Result, OpacityProperty, 1, RiseMs - 200, 200);
    }

    private async void Length_Checked(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) await ShuffleAsync();
    }

    private async void Again_Click(object sender, RoutedEventArgs e) => await ShuffleAsync();

    private void Back_Click(object sender, RoutedEventArgs e) => _shell.ShowPage(AppPage.Home);

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        if (_film is { } film && _library.TitleOf(film.TitleId) is { } title) _shell.OpenTitle(title, film.MediaFileId, play: true, from: PlayThis);
    }
}
