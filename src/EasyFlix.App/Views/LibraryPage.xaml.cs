using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

/// <summary>Library, Movies, TV Shows, Anime, Favorites and search results.</summary>
public partial class LibraryPage : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly BrowseViewModel _library;
    private readonly ObservableCollection<PosterRowItem> _rows = [];
    private string _shownPage = string.Empty;

    public LibraryPage(BrowseWindow shell, BrowseViewModel library)
    {
        InitializeComponent();
        _shell = shell;
        DataContext = _library = library;
        SortMenu.SelectedIndex = (int)library.Sort;
        ShowMenu.SelectedIndex = (int)library.Show;
        Wall.ItemsSource = _rows;
        Wall.SizeChanged += (_, _) => Fit();
        library.PropertyChanged += Library_Changed;
    }

    /// <summary>Puts the keyboard on the card of a title again, for example after its details close.</summary>
    public bool FocusTitle(string id)
    {
        Wall.UpdateLayout();
        return FindCard(Wall, id)?.Focus() == true;
    }

    public void ShowNewestFirst() => SortMenu.SelectedIndex = (int)LibrarySort.RecentlyAdded;

    public FrameworkElement? CardOf(string id) => FindCard(Wall, id);

    private void Library_Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(BrowseViewModel.BrowseTitles) or nameof(BrowseViewModel.PageTitle))) return;
        if (_shownPage != _library.PageKey)
        {
            _shownPage = _library.PageKey;
            SortMenu.Visibility = ShowMenu.Visibility = _library.IsSearchActive ? Visibility.Collapsed : Visibility.Visible;
            Count.Margin = new Thickness(_library.IsSearchActive ? 1 : 16, 0, 0, 0);
            if (SmoothScroll.FindViewer(Wall) is { } viewer)
            {
                SmoothScroll.Stop(viewer);
                viewer.ScrollToTop();
            }
        }
        UnsureChoice.Visibility = _library.HasUnsure ? Visibility.Visible : Visibility.Collapsed;
        ShowMenu.SelectedIndex = (int)_library.Show;
        Fill();
    }

    private void Fit()
    {
        var columns = PosterGrid.Fit(Wall.ActualWidth - Wall.Padding.Left - Wall.Padding.Right, PosterRow.CardWidth).Columns;
        var before = PosterRow.GetColumns(Wall);
        if (columns == before) return;

        var viewer = SmoothScroll.FindViewer(Wall);
        var offset = viewer?.VerticalOffset ?? 0;
        PosterRow.SetColumns(Wall, columns);
        Fill();
        if (offset > 0) viewer!.ScrollToVerticalOffset(PosterGrid.KeepPlace(offset, before, columns));
    }

    private void Fill()
    {
        var focused = Wall.IsKeyboardFocusWithin ? (Keyboard.FocusedElement as FrameworkElement)?.DataContext as CatalogTitleSummary : null;
        PosterRowItem.Update(_rows, _library.BrowseTitles, PosterRow.GetColumns(Wall));
        if (focused is not null) Dispatcher.BeginInvoke(() => FocusTitle(focused.Id), DispatcherPriority.Loaded);

        var empty = _library.BrowseTitles.Count == 0;
        Empty.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        // Where titles will go one day. A search or a filter without results is no empty shelf.
        var waits = empty && _library is { ShowSearchEmptyState: false, Show: LibraryShow.Everything };
        Shelf.Show(waits);
        if (!empty) return;
        Empty.HorizontalAlignment = waits ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        (EmptyTitle.Text, EmptyText.Text, EmptyAction.Content) = _library switch
        {
            { ShowSearchEmptyState: true } => ("No titles match your search.", "Try fewer letters, a year, or a kind such as “anime”.", "Clear search"),
            { Show: LibraryShow.NotConnected } => ("Everything is connected.", "Titles on an unplugged drive show up here.", "Show everything"),
            { Show: LibraryShow.Ready } => ("Nothing is ready to play.", "Connect the drive your files are on.", "Show everything"),
            { SelectedSection: "Favorites" } => ("No favorites yet.", "Press the heart on a title to keep it here.", "Browse library"),
            _ => ("Nothing here yet.", "Add a folder with your files. EasyFlix sorts them for you.", "Add media")
        };
    }

    private void Sort_Changed(object sender, SelectionChangedEventArgs e) => _library.Sort = (LibrarySort)SortMenu.SelectedIndex;

    private void Show_Changed(object sender, SelectionChangedEventArgs e) => _library.Show = (LibraryShow)ShowMenu.SelectedIndex;

    private void EmptyAction_Click(object sender, RoutedEventArgs e)
    {
        if (_library.ShowSearchEmptyState) _shell.ClearSearch();
        else if (_library.Show != LibraryShow.Everything) ShowMenu.SelectedIndex = 0;
        else _shell.ShowPage(_library.SelectedSection == "Favorites" ? AppPage.Library : AppPage.AddMedia);
    }

    private void Card_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Button { DataContext: CatalogTitleSummary title } card)
            _shell.OpenTitle(title, from: card);
    }

    private static FrameworkElement? FindCard(DependencyObject parent, string id)
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is Button { IsVisible: true, DataContext: CatalogTitleSummary title } button && title.Id == id) return button;
            if (FindCard(child, id) is { } found) return found;
        }
        return null;
    }
}
