using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.ViewModels;
using EasyFlix.App.Views;
using EasyFlix.Core.Models;

namespace EasyFlix.App;

public enum AppPage { Home, Library, Movies, Tv, Anime, Favorites, AddMedia, History, Settings }

/// <summary>The one window: sidebar, search, the current page, an opened title above it, and short messages.</summary>
public partial class BrowseWindow : Window
{
    private readonly BrowseViewModel _viewModel = new();
    private readonly HomePage _home;
    private readonly LibraryPage _library;
    private readonly DispatcherTimer _messageTimer = new() { Interval = TimeSpan.FromSeconds(6) };
    private Action? _messageAction;
    private FrameworkElement? _openedFrom;
    private AppPage _page = AppPage.Home;
    private bool _startupInitialized;

    public BrowseWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        var screen = SystemParameters.WorkArea;
        Width = Math.Max(MinWidth, Math.Min(1360, screen.Width * 0.94));
        Height = Math.Max(MinHeight, Math.Min(860, screen.Height * 0.94));

        _home = new HomePage(this, _viewModel);
        _library = new LibraryPage(this, _viewModel);
        PageHost.Child = _home;

        _viewModel.Said += message => Say(message);
        _viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(BrowseViewModel.Activity)) ShowActivity(); };
        ShowActivity();
        _messageTimer.Tick += (_, _) => { if (!Message.IsMouseOver && !Message.IsKeyboardFocusWithin) HideMessage(); };
        ContentRendered += BrowseWindow_ContentRendered;
        PreviewKeyDown += BrowseWindow_PreviewKeyDown;
        PreviewMouseDown += (_, e) => { if (e.ChangedButton == MouseButton.XButton1 && GoBack()) e.Handled = true; };
        SizeChanged += (_, _) => FitWidth();
        StateChanged += (_, _) => ShowMaximizeState();
        Loaded += (_, _) =>
        {
            TitleBar.Attach(this, Shell, MaximizeButton);
            MoveMarker(animate: false);
        };
        Closed += (_, _) => _viewModel.Dispose();
    }

    public BrowseViewModel Library => _viewModel;

    private async void BrowseWindow_ContentRendered(object? sender, EventArgs e)
    {
        if (_startupInitialized)
            return;

        _startupInitialized = true;

        // Let WPF paint the dark branded startup surface before catalog
        // initialization performs any synchronous work on the UI thread.
        await Dispatcher.Yield(DispatcherPriority.Background);
        await _viewModel.InitializeAsync();

        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(Motion.StartMs))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        fade.Completed += (_, _) => StartupOverlay.Visibility = Visibility.Collapsed;
        StartupOverlay.IsHitTestVisible = false;
        StartupOverlay.BeginAnimation(OpacityProperty, fade);

        _ = Dispatcher.BeginInvoke(
            new Action(async () =>
            {
                await _viewModel.HydratePersonalizedStartupAsync();
                await _viewModel.ReconcileAfterStartupAsync();
            }),
            DispatcherPriority.ContextIdle);
    }

    // ---- Pages ----

    public void ShowPage(AppPage page)
    {
        if (page is AppPage.AddMedia or AppPage.History or AppPage.Settings)
        {
            OpenOldWindow(page);
            return;
        }

        CloseTitle(restore: false);
        ClearSearch(focus: false);
        _page = page;
        var section = page switch { AppPage.Library => "All", AppPage.Tv => "TV", _ => page.ToString() };
        var changed = _viewModel.SelectedSection != section;
        _viewModel.SelectSection(section);
        if (page == AppPage.Home) _home.ScrollToTop();
        Place(page == AppPage.Home ? _home : _library, animate: changed);
        foreach (var item in NavItems()) item.IsChecked = Equals(item.Tag, page.ToString());
        MoveMarker(animate: true);
    }

    // Until these three have their pages.
    private void OpenOldWindow(AppPage page)
    {
        foreach (var item in NavItems()) item.IsChecked = Equals(item.Tag, _page.ToString());
        if (page == AppPage.AddMedia) new MediaIntakeWindow { Owner = this }.ShowDialog();
        else if (page == AppPage.History) History_Click(this, new RoutedEventArgs());
        else
        {
            var menu = new ContextMenu { PlacementTarget = Sidebar, Placement = System.Windows.Controls.Primitives.PlacementMode.Mouse };
            foreach (var (name, open) in new (string, RoutedEventHandler)[] { ("Folders", Setup_Click), ("Library tools", Library_Click), ("Update artwork", async (_, _) => await _viewModel.SyncMetadataAsync()) })
            {
                var item = new MenuItem { Header = name };
                item.Click += open;
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        }
    }

    private async void History_Click(object sender, RoutedEventArgs e)
    {
        new PlaybackHistoryWindow(_viewModel.Store) { Owner = this }.ShowDialog();
        await _viewModel.RefreshFavoritesAsync();
        await _viewModel.RefreshContinueWatchingAsync();
        await _viewModel.RefreshUpNextAsync();
    }

    private async void Setup_Click(object sender, RoutedEventArgs e)
    {
        new FirstRunWindow { Owner = this }.ShowDialog();
        await _viewModel.RefreshAsync();
    }

    private async void Library_Click(object sender, RoutedEventArgs e)
    {
        new LibraryMaintenanceWindow { Owner = this }.ShowDialog();
        await _viewModel.RefreshAsync();
    }

    private void Place(UserControl page, bool animate)
    {
        if (PageHost.Child == page && !animate) return;
        PageHost.Child = page;
        Motion.Enter(page);
    }

    // Screen readers select an item without clicking it, and a click on the current item closes an open title.
    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (PageOf(e) is { } page && page != _page) ShowPage(page);
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (PageOf(e) is { } page) ShowPage(page);
    }

    private static AppPage? PageOf(RoutedEventArgs e)
        => e.OriginalSource is RadioButton { Tag: string name } && Enum.TryParse<AppPage>(name, out var page) ? page : null;

    private IEnumerable<RadioButton> NavItems()
        => ((DockPanel)Sidebar.Children[1]).Children.OfType<StackPanel>().SelectMany(group => group.Children.OfType<RadioButton>());

    private void Sidebar_SizeChanged(object sender, SizeChangedEventArgs e) => MoveMarker(animate: false);

    private void MoveMarker(bool animate)
    {
        if (NavItems().FirstOrDefault(item => item.IsChecked == true) is not { IsLoaded: true } chosen) return;
        var y = chosen.TranslatePoint(default, Sidebar).Y;
        if (animate) Motion.Move(MarkerPlace, TranslateTransform.YProperty, y);
        else Motion.Set(MarkerPlace, TranslateTransform.YProperty, y);
    }

    private void FitWidth()
    {
        var rail = ActualWidth < 1100;
        SidebarColumn.Width = new GridLength(rail ? 64 : 208);
        Look.SetRail(Sidebar, rail);
        Brand.Visibility = ActivityText.Visibility = rail ? Visibility.Collapsed : Visibility.Visible;
        foreach (var item in NavItems()) item.ToolTip = rail ? item.Content : null;
        Search.Width = ActualWidth < 900 ? 200 : 248;
    }

    private void ShowActivity() => Activity.Visibility = _viewModel.Activity is null ? Visibility.Hidden : Visibility.Visible;

    // ---- Search ----

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var typed = SearchBox.Text.Length > 0;
        SearchClear.Visibility = typed ? Visibility.Visible : Visibility.Collapsed;
        SearchKeys.Visibility = typed ? Visibility.Collapsed : Visibility.Visible;
        if (_viewModel.SearchText == SearchBox.Text) return;

        CloseTitle(restore: false);
        _viewModel.SearchText = SearchBox.Text;
        Place(_viewModel.IsHome ? _home : _library, animate: false);
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        SearchBox.Focus();
    }

    public void ClearSearch(bool focus = true)
    {
        SearchBox.Text = string.Empty;
        if (focus) SearchBox.Focus();
    }

    // ---- Going back ----

    private void BrowseWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.K or Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            CloseTitle(restore: false);
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.BrowserBack || (e.SystemKey == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt))
        {
            e.Handled = GoBack();
        }
        else if (e.Key == Key.Escape && Keyboard.FocusedElement is not (ComboBoxItem or MenuItem or ComboBox { IsDropDownOpen: true }))
        {
            e.Handled = GoBack();
        }
    }

    /// <summary>One step back: leave the search, close the title, or return to Home.</summary>
    private bool GoBack()
    {
        if (SearchBox.Text.Length > 0) ClearSearch();
        else if (IsTitleOpen) CloseTitle(restore: true);
        else if (_page != AppPage.Home) ShowPage(AppPage.Home);
        else return false;
        return true;
    }

    // ---- A title above the page ----

    public DetailsPage? OpenedTitle { get; private set; }

    public bool IsTitleOpen => OpenedTitle is not null;

    public async Task PlayTitleAsync(CatalogTitleSummary title)
    {
        var target = await _viewModel.Store.LoadPlayTargetAsync(title.Id);
        OpenTitle(title, target, play: true);
    }

    public async void OpenTitle(CatalogTitleSummary title, string? mediaFileId = null, bool play = false, FrameworkElement? from = null)
    {
        (TitleHost.Child as DetailsPage)?.Release();
        var details = OpenedTitle = new DetailsPage(this, _viewModel, title, mediaFileId);
        _openedFrom = from;
        TitleHost.Child = details;
        TitleHost.Visibility = Visibility.Visible;
        PageHost.IsHitTestVisible = false;
        Search.Visibility = Visibility.Collapsed;
        var opened = details.OpenAsync(from);
        _ = HidePageOnceCovered(opened, details);
        try
        {
            await details.LoadAsync(opened);
            if (play && OpenedTitle == details) await details.PlayAsync();
        }
        catch (Exception ex)
        {
            if (OpenedTitle == details) Say("The files of this title could not be read. " + ex.Message);
        }
    }

    private async Task HidePageOnceCovered(Task opened, DetailsPage details)
    {
        await opened;
        if (OpenedTitle == details) PageHost.Visibility = Visibility.Hidden;
    }

    /// <param name="restore">Go back to the page and the card the title was opened from. Otherwise another page is about to show.</param>
    public void CloseTitle(bool restore)
    {
        if (OpenedTitle is not { } details) return;
        OpenedTitle = null;
        PageHost.Visibility = Visibility.Visible;
        PageHost.IsHitTestVisible = true;
        Search.Visibility = Visibility.Visible;
        if (!restore)
        {
            details.Release();
            Remove();
            return;
        }

        PageHost.UpdateLayout();
        var card = _openedFrom is { IsVisible: true } from && (from.DataContext is not CatalogTitleSummary shown || shown.Id == details.TitleId)
            ? from
            : PageHost.Child == _library ? _library.CardOf(details.TitleId) : null;
        details.Close(card, done: Remove);
        if (card?.Focus() != true) PageHost.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));

        void Remove()
        {
            if (TitleHost.Child != details) return;
            TitleHost.Child = null;
            TitleHost.Visibility = Visibility.Collapsed;
        }
    }

    public void ShowPlaybackSettings()
    {
        new PlaybackSettingsWindow { Owner = this }.ShowDialog();
        OpenedTitle?.RefreshPlayer();
    }

    // ---- Short messages ----

    /// <summary>Says what happened, at the bottom of the window and to a screen reader.</summary>
    public void Say(string message, string? action = null, Action? run = null)
    {
        MessageText.Text = message;
        MessageAction.Content = action;
        MessageAction.Visibility = action is null ? Visibility.Collapsed : Visibility.Visible;
        _messageAction = run;
        Message.Visibility = Visibility.Visible;
        Motion.Enter(Message);
        _messageTimer.Stop();
        _messageTimer.Start();
        (UIElementAutomationPeer.FromElement(this) ?? UIElementAutomationPeer.CreatePeerForElement(this))?.RaiseNotificationEvent(
            AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.MostRecent, message, "easyflix-message");
    }

    private void HideMessage()
    {
        _messageTimer.Stop();
        Motion.Fade(Message, 0, done: () => { if (!_messageTimer.IsEnabled) Message.Visibility = Visibility.Collapsed; });
    }

    private void MessageAction_Click(object sender, RoutedEventArgs e)
    {
        HideMessage();
        _messageAction?.Invoke();
    }

    private void MessageClose_Click(object sender, RoutedEventArgs e) => HideMessage();

    // ---- Window buttons ----

    private void ShowMaximizeState()
    {
        var full = WindowState == WindowState.Maximized;
        Look.SetIcon(MaximizeButton, full ? "\uE923" : "\uE922");
        AutomationProperties.SetName(MaximizeButton, full ? "Restore" : "Maximize");
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
    private void Maximize_Click(object sender, RoutedEventArgs e) => TitleBar.ToggleMaximize(this);
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
