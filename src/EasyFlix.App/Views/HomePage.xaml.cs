using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;

namespace EasyFlix.App.Views;

public partial class HomePage : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly BrowseViewModel _library;
    private readonly DispatcherTimer _nextPick = new() { Interval = TimeSpan.FromSeconds(12) };
    private Grid _front, _back;
    private string? _shown;

    public HomePage(BrowseWindow shell, BrowseViewModel library)
    {
        InitializeComponent();
        _shell = shell;
        DataContext = _library = library;
        (_front, _back) = (LayerA, LayerB);
        foreach (var layer in new[] { LayerA, LayerB })
            ((Artwork)layer.Children[0]).Settled += () => { if (layer == _back) Swap(); };

        library.PropertyChanged += Library_Changed;
        _nextPick.Tick += (_, _) => { if (MayChange) library.ShowNextHero(); };
        _nextPick.Start();
        Unloaded += (_, _) => _nextPick.Stop();
        Loaded += (_, _) => _nextPick.Start();
        ShowFeature();
    }

    /// <summary>The feature waits while someone is reading it, has paused it, or has turned animations off.</summary>
    private bool MayChange => IsVisible && Motion.On && Pause.IsChecked != true && _shell.IsActive && !_shell.IsTitleOpen
        && !Feature.IsMouseOver && !Feature.IsKeyboardFocusWithin && Viewer.VerticalOffset < Feature.Height / 2;

    public void ScrollToTop()
    {
        SmoothScroll.Stop(Viewer);
        Viewer.ScrollToTop();
    }

    private void Library_Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(BrowseViewModel.Hero) or nameof(BrowseViewModel.Featured)) ShowFeature();
        else if (e.PropertyName == nameof(BrowseViewModel.FavoriteCount)) ShowHeart();
    }

    private void ShowFeature()
    {
        var title = _library.Hero;
        Feature.Visibility = title is null ? Visibility.Collapsed : Visibility.Visible;
        if (!ReferenceEquals(Dots.ItemsSource, _library.Featured)) Dots.ItemsSource = _library.Featured;
        Picks.Visibility = _library.Featured.Count > 1 ? Visibility.Visible : Visibility.Hidden;
        if (title is null) return;

        FeatureTitle.Title = title.DisplayTitle;
        PickButton.Visibility = _library.Films.Any() ? Visibility.Visible : Visibility.Collapsed;
        FeatureFacts.Text = string.Join("  \u00b7  ", new[] { title.Year, title.KindLabel, title.Kind == MediaKind.Movie ? null : Seasons(title) }
            .Where(fact => !string.IsNullOrWhiteSpace(fact)));
        FeatureQuality.Text = title.Quality;
        QualityMark.Visibility = string.IsNullOrWhiteSpace(title.Quality) || title.Quality == "Video" ? Visibility.Collapsed : Visibility.Visible;
        FeatureText.Text = title.Description;
        FeatureText.Visibility = string.IsNullOrWhiteSpace(title.Description) ? Visibility.Collapsed : Visibility.Visible;
        ShowHeart();
        Dispatcher.BeginInvoke(MarkDot, DispatcherPriority.Loaded);

        if (_shown == title.Id) return;
        if (_shown is not null)
        {
            Motion.Set(Words, OpacityProperty, 0);
            Motion.Fade(Words, 1);
            _nextPick.Stop();
            _nextPick.Start();
        }

        // The hidden layer reads the new picture first and is faded in when it is ready.
        var next = (Artwork)_back.Children[0];
        var (path, poster) = (title.BackdropPath, title.ArtworkPath);
        if (_shown is null) next = (Artwork)_front.Children[0];
        _shown = title.Id;
        var same = next.Path == path && next.Fallback == poster;
        next.Fallback = poster;
        next.Path = path;
        if (same && next.Parent == _back) Swap();
    }

    private void Swap()
    {
        (_front, _back) = (_back, _front);
        var old = _back;
        Panel.SetZIndex(_front, 1);
        Panel.SetZIndex(old, 0);
        Motion.Fade(_front, 1, done: () => { if (old == _back) Motion.Set(old, OpacityProperty, 0); });
    }

    private static string? Seasons(CatalogTitleSummary title)
        => title.SeasonCount switch { 0 => null, 1 => "1 season", var count => $"{count} seasons" };

    private void ShowHeart()
    {
        if (_library.Hero is not { } title) return;
        Heart.IsChecked = _library.IsFavorite(title.Id);
    }

    private void MarkDot()
    {
        for (var i = 0; i < Dots.Items.Count; i++)
            if (Dots.ItemContainerGenerator.ContainerFromIndex(i) is ContentPresenter item
                && VisualTreeHelper.GetChildrenCount(item) > 0 && VisualTreeHelper.GetChild(item, 0) is RadioButton dot)
                dot.IsChecked = ((CatalogTitleSummary)Dots.Items[i]).Id == _library.Hero?.Id;
    }

    private void Dot_Checked(object sender, RoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is CatalogTitleSummary title) _library.ShowHero(title);
    }

    private void Feature_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _nextPick.Stop();
        _nextPick.Start();
    }

    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        if (_library.Hero is { } title) await _shell.PlayTitleAsync(title);
    }

    private void Pick_Click(object sender, RoutedEventArgs e) => _shell.ShowPage(AppPage.Pick);

    private void Details_Click(object sender, RoutedEventArgs e)
    {
        if (_library.Hero is { } title) _shell.OpenTitle(title, from: DetailsButton);
    }

    private async void Heart_Click(object sender, RoutedEventArgs e)
    {
        if (_library.Hero is { } title) await _library.SetFavoriteAsync(title.Id, Heart.IsChecked == true);
    }

    private void Card_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not Button card) return;
        var play = (string?)card.Tag == "Play";
        switch (card.DataContext)
        {
            case CatalogTitleSummary title: _shell.OpenTitle(title, from: card); break;
            case ContinueWatchingItem item: _shell.OpenTitle(item.Title, item.MediaFileId, play, card); break;
            case UpNextItem item: _shell.OpenTitle(item.Title, item.MediaFileId, play, card); break;
        }
    }

    private void Viewer_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Feature.Height = Math.Clamp(Viewer.ActualHeight * 0.58, 360, 680);
        // What is left of the feature above facts, text and buttons, clear of search and window buttons.
        FeatureTitle.MaxHeight = Feature.Height - 250;
    }

    // ---- The first look ----

    /// <summary>Keeps the shelves back until <see cref="Deal"/>, so no row pushes another one away in sight.</summary>
    public void Hold()
    {
        Motion.Set(Shelves, OpacityProperty, 0);
        Motion.Set(Words, OpacityProperty, 0);
    }

    /// <summary>The title rises, and the posters are dealt onto the shelves one after the other.</summary>
    public async void Deal()
    {
        UpdateLayout();
        var cards = Shelves.Children.OfType<Shelf>().Where(shelf => shelf.IsVisible).Take(2)
            .SelectMany(shelf => Enumerable.Range(0, shelf.Items.Count).Select(shelf.ItemContainerGenerator.ContainerFromIndex))
            .OfType<UIElement>().ToArray();
        var hands = cards.Select(card => new Pose(card)).ToArray();
        for (var i = 0; i < cards.Length && Motion.On; i++)
        {
            hands[i].Set(y: 120, turn: 7);
            Motion.Set(cards[i], OpacityProperty, 0);
        }

        var words = new Pose(Words);
        if (Motion.On) words.Set(y: 18);
        await Motion.Drawn();
        words.To(ms: 500);
        Motion.Play(Words, OpacityProperty, 1, 500);
        Motion.Play(Shelves, OpacityProperty, 1, 300);
        for (var i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            hands[i].To(ms: 700, delay: i * 60);
            // Once it lies there the card is an ordinary one again.
            Motion.Play(card, OpacityProperty, 1, 400, i * 60);
        }
    }

    private void Viewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource != Viewer) return;
        var past = Math.Clamp(Viewer.VerticalOffset / Feature.Height, 0, 1);
        TopShade.Opacity = Math.Min(1, Viewer.VerticalOffset / 160);
        Parallax.Y = Motion.On ? Viewer.VerticalOffset * 0.35 : 0;
        Art.Opacity = Motion.On ? 1 - past * 0.8 : 1;
    }
}
