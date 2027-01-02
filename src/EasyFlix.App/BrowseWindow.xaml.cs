using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.ViewModels;
using EasyFlix.App.Views;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App;

public enum AppPage { Home, Pick, Library, Movies, Tv, Anime, Favorites, AddMedia, History, Settings }

/// <summary>The one window: sidebar, search, the current page, an opened title above it, and short messages.</summary>
public partial class BrowseWindow : Window
{
    private readonly BrowseViewModel _viewModel = new();
    private TicketBook _tickets = null!;
    private HomePage _home = null!;
    private PickPage _pick = null!;
    private LibraryPage _library = null!;
    private AddMediaPage _addMedia = null!;
    private HistoryPage _history = null!;
    private SettingsPage _settings = null!;
    private readonly DispatcherTimer _messageTimer = new() { Interval = TimeSpan.FromSeconds(6) };
    private Action? _messageAction;
    private FrameworkElement? _openedFrom;
    private AppPage _page = AppPage.Home;
    private bool _startupInitialized;
    private readonly OpeningCue _opening;
    private readonly Border _cover = new();
    private readonly TaskCompletionSource _openingEnded = new();

    /// <summary>At first there is only the opening in the window. The rest is built behind it, in <see cref="Build"/>.</summary>
    public BrowseWindow()
    {
        Style = (Style)FindResource("AppWindow");
        Title = "EasyFlix";
        (MinWidth, MinHeight) = (720, 520);
        var screen = SystemParameters.WorkArea;
        Width = Math.Max(MinWidth, Math.Min(1360, screen.Width * 0.94));
        Height = Math.Max(MinHeight, Math.Min(860, screen.Height * 0.94));
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 40, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0, 0, 0, 1),
            CornerRadius = default, UseAeroCaptionButtons = false
        });

        Motion.Covered = Motion.Rich;
        _opening = new OpeningCue
        {
            StandsStill = !Motion.Covered,
            LibraryIsSeen = () => Dispatcher.BeginInvoke(() => _cover.IsHitTestVisible = false),
            Ended = () => Dispatcher.BeginInvoke(EndOpening)
        };
        _cover.SetResourceReference(Border.BackgroundProperty, "Canvas");
        _cover.Child = new OwnThread { Content = () => new Opening(_opening) };
        AutomationProperties.SetName(_cover.Child, "Opening your library");
        Content = _cover;

        SourceInitialized += (_, _) => WindowChromeService.PaintBlackFirst(this);
        ContentRendered += BrowseWindow_ContentRendered;
        PreviewKeyDown += BrowseWindow_PreviewKeyDown;
        PreviewMouseDown += (_, _) => _opening.Skipped = true;
        Closed += (_, _) => _viewModel.Dispose();
    }

    private void Build()
    {
        InitializeComponent();
        // The opening goes on above everything. It does not notice that it moved.
        Grid.SetColumnSpan(_cover, 2);
        Shell.Children.Add(_cover);
        DataContext = _viewModel;
        _tickets = new TicketBook(_viewModel.Store);
        _home = new HomePage(this, _viewModel);
        _pick = new PickPage(this, _viewModel);
        _library = new LibraryPage(this, _viewModel);
        _addMedia = new AddMediaPage(this, _viewModel);
        _history = new HistoryPage(this, _viewModel);
        _settings = new SettingsPage(this, _viewModel);
        PageHost.Child = _home;

        _viewModel.Said += message => Say(message);
        _viewModel.NeedsAnswer += count => Say(count == 1 ? "EasyFlix is not sure about 1 title." : $"EasyFlix is not sure about {count:N0} titles.", "Show", () =>
        {
            ShowPage(AppPage.Library);
            _viewModel.Show = LibraryShow.Unsure;
        });
        _viewModel.PropertyChanged += (_, e) => 
        {
            if (e.PropertyName == nameof(BrowseViewModel.Activity)) ShowActivity();
            // An empty library opens on the question where the movies are, and turns into Home once there are some.
            else if (e.PropertyName == nameof(BrowseViewModel.HasTitles) && _page == AppPage.Home && !_viewModel.IsSearchActive) Place(PageFor(_page), animate: false);
        };
        ShowActivity();
        _messageTimer.Tick += (_, _) => { if (!Message.IsMouseOver && !Message.IsKeyboardFocusWithin) HideMessage(); };
        PreviewMouseDown += (_, e) => { if (e.ChangedButton == MouseButton.XButton1 && GoBack()) e.Handled = true; };
        SizeChanged += (_, _) => FitWidth();
        StateChanged += (_, _) => ShowMaximizeState();
        TitleBar.Attach(this, Shell, MaximizeButton);
        FitWidth();
        ShowMaximizeState();
        Dispatcher.BeginInvoke(() => MoveMarker(animate: false), DispatcherPriority.Loaded);

        _viewModel.Store.TicketPrinted += ticket => Dispatcher.BeginInvoke(() =>
        {
            _printed = ticket;
            if (IsActive) ShowPrintedTicket();
        });
        // The film covers this window. The lights stay down until someone comes back.
        Deactivated += (_, _) => _isAway = true;
        Activated += (_, _) =>
        {
            if (_isAway) LightsUp();
            _isAway = false;
            ShowPrintedTicket();
        };
    }

    public BrowseViewModel Library => _viewModel;

    /// <summary>True once the library is open.</summary>
    public bool IsReady { get; private set; }

    private async void BrowseWindow_ContentRendered(object? sender, EventArgs e)
    {
        if (_startupInitialized)
            return;

        _startupInitialized = true;

        Build();
        await _viewModel.InitializeAsync();
        IsReady = true;

        _ = Dispatcher.BeginInvoke(
            new Action(async () =>
            {
                try
                {
                    await _viewModel.HydratePersonalizedStartupAsync();
                }
                finally
                {
                    ShowWayIn();
                }
                // Looking through the folders would make the opening stutter.
                await _openingEnded.Task;
                await _viewModel.ReconcileAfterStartupAsync();
            }),
            DispatcherPriority.ContextIdle);
    }

    /// <summary>The library is behind the opening now, which opens the way to it as soon as its scene allows.</summary>
    private async void ShowWayIn()
    {
        if (!Motion.Covered)
        {
            _cover.IsHitTestVisible = false;
            Motion.Fade(_cover, 0, Motion.StartMs, EndOpening);
            return;
        }
        // Still there for the mouse: nobody should click on something they cannot see yet.
        _cover.Background = Brushes.Transparent;
        await Motion.Drawn();
        _opening.LibraryIsDrawn = true;
        // Whatever happens to the opening, the library must not stay behind it.
        await Task.WhenAny(_openingEnded.Task, Task.Delay(3000));
        EndOpening();
    }

    private void EndOpening()
    {
        if (_cover.Child is null) return;
        Motion.Covered = false;
        _cover.Visibility = Visibility.Collapsed;
        _cover.Child = null;
        _openingEnded.TrySetResult();
        Brand.Join();
        _addMedia.LightUp();
    }

    // ---- Pages ----

    public void ShowPage(AppPage page)
    {
        if (page == AppPage.Pick && _page != AppPage.Pick) _pick.Forget();
        CloseTitle(restore: false);
        ClearSearch(focus: false);
        _page = page;
        var section = page switch { AppPage.Pick => "Home", AppPage.Library => "All", AppPage.Tv => "TV", _ => page.ToString() };
        var changed = _viewModel.SelectedSection != section || PageHost.Child != PageFor(page);
        _viewModel.SelectSection(section);
        if (page == AppPage.Home) _home.ScrollToTop();
        Place(PageFor(page), animate: changed);
        // Picking a film belongs to Home.
        foreach (var item in NavItems()) item.IsChecked = Equals(item.Tag, (page == AppPage.Pick ? AppPage.Home : page).ToString());
        MoveMarker(animate: true);
    }

    private UserControl PageFor(AppPage page) => page switch
    {
        AppPage.Home when _viewModel.HasTitles => _home,
        AppPage.Pick => _pick,
        AppPage.Home or AppPage.AddMedia => _addMedia,
        AppPage.History => _history,
        AppPage.Settings => _settings,
        _ => _library
    };

    private void Place(UserControl page, bool animate)
    {
        if (PageHost.Child == page && !animate) return;
        var hadFocus = PageHost.IsKeyboardFocusWithin;
        PageHost.Child = page;
        ShowSearch();
        Motion.Enter(page);
        if (hadFocus) Dispatcher.BeginInvoke(() => page.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Loaded);
    }

    /// <summary>The library with the newest files first, for "12 titles added".</summary>
    public void ShowNewest()
    {
        ShowPage(AppPage.Library);
        _library.ShowNewestFirst();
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
        BrandSign.Visibility = rail ? Visibility.Visible : Visibility.Collapsed;
        foreach (var item in NavItems()) item.ToolTip = rail ? item.Content : null;
        Search.Width = ActualWidth < 900 ? 200 : 248;
    }

    private void ShowActivity() => Activity.Visibility = _viewModel.Activity is null ? Visibility.Hidden : Visibility.Visible;

    // ---- Search ----

    private void ShowSearch()
        => Search.Visibility = !IsTitleOpen && (PageHost.Child == _home || PageHost.Child == _library) ? Visibility.Visible : Visibility.Collapsed;

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var typed = SearchBox.Text.Length > 0;
        SearchClear.Visibility = typed ? Visibility.Visible : Visibility.Collapsed;
        SearchKeys.Visibility = typed ? Visibility.Collapsed : Visibility.Visible;
        if (_viewModel.SearchText == SearchBox.Text) return;

        CloseTitle(restore: false);
        _viewModel.SearchText = SearchBox.Text;
        Place(_viewModel.IsSearchActive ? _library : PageFor(_page), animate: false);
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
        // Alt+Tab and the volume keys are not for EasyFlix.
        var isForWindows = e.Key is Key.System or Key.LeftAlt or Key.RightAlt or Key.VolumeUp or Key.VolumeDown or Key.VolumeMute;
        if (_cover.Child is not null)
        {
            if (isForWindows) return;
            _opening.Skipped = true;
            e.Handled = _cover.IsHitTestVisible;
        }
        else if (SceneHost.Child is LightsDown)
        {
            if (isForWindows) return;
            LightsUp();
            e.Handled = true;
        }
        else if (SceneHost.Child is TicketScene ticket)
        {
            if (e.Key is not (Key.Escape or Key.BrowserBack)) return;
            _ = ticket.CloseAsync();
            e.Handled = true;
        }
        else if (e.Key is Key.K or Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            CloseTitle(restore: false);
            if (!Search.IsVisible) ShowPage(AppPage.Library);
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.BrowserBack || (e.SystemKey == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt))
        {
            e.Handled = GoBack();
        }
        else if (e.Key == Key.Escape && !IsEditingCell && Keyboard.FocusedElement is not (ComboBoxItem or MenuItem or ComboBox { IsDropDownOpen: true }))
        {
            e.Handled = GoBack();
        }
    }

    /// <summary>In a table, Escape takes back what was typed.</summary>
    private static bool IsEditingCell
    {
        get
        {
            var part = Keyboard.FocusedElement as DependencyObject;
            while (part is Visual and not DataGridCell) part = VisualTreeHelper.GetParent(part);
            return part is DataGridCell { IsEditing: true };
        }
    }

    /// <summary>One step back: close the title, leave the search it may have come from, or return to Home.</summary>
    private bool GoBack()
    {
        if (IsTitleOpen) CloseTitle(restore: true);
        else if (SearchBox.Text.Length > 0) ClearSearch();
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
        ShowSearch();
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
        ShowSearch();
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

    // ---- Scenes over the whole window ----

    private readonly DispatcherTimer _lightsTimer = new() { Interval = TimeSpan.FromSeconds(8) };
    private TaskCompletionSource? _curtain;
    private Ticket? _printed;
    private bool _isAway;

    /// <summary>Darkens the room before a film. Returns when the player should start. Without animations that is at once.</summary>
    public async Task LightsDownAsync(CatalogTitleSummary title, string line)
    {
        if (!Motion.On || SystemParameters.HighContrast) return;
        ShowScene(new LightsDown(title, line));
        Announce(line);
        _lightsTimer.Tick -= LightsTimer_Tick;
        _lightsTimer.Tick += LightsTimer_Tick;
        _lightsTimer.Start();
        _curtain = new TaskCompletionSource();
        await Task.WhenAny(_curtain.Task, Task.Delay(Views.LightsDown.HeadStartMs));
    }

    public void LightsUp()
    {
        _lightsTimer.Stop();
        _curtain?.TrySetResult();
        if (SceneHost.Child is LightsDown scene) CloseScene(scene);
    }

    // No player came to the front, so nobody is watching yet.
    private void LightsTimer_Tick(object? sender, EventArgs e)
    {
        _lightsTimer.Stop();
        if (!_isAway) LightsUp();
    }

    private void SceneHost_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (SceneHost.Child is LightsDown) LightsUp();
    }

    private void ShowPrintedTicket()
    {
        if (_printed is not { } ticket) return;
        _printed = null;
        ShowTicket(ticket, isFresh: true);
    }

    public void ShowTicket(Ticket ticket, bool isFresh = false)
    {
        // A second film that ends meanwhile does not take away the ticket someone is writing on. It is in History.
        if (SceneHost.Child is TicketScene { IsHitTestVisible: true }) return;
        LightsUp();
        _ticketFrom = Keyboard.FocusedElement as FrameworkElement;
        ShowScene(new TicketScene(this, _tickets, ticket, isFresh));
        if (isFresh) Announce($"Your ticket for {ticket.Title}. Who was there?");
    }

    private FrameworkElement? _ticketFrom;

    private void ShowScene(UserControl scene)
    {
        SceneHost.Child = scene;
        SceneHost.Visibility = Visibility.Visible;
        SceneHost.IsHitTestVisible = true;
        Motion.Set(SceneHost, OpacityProperty, 1);
    }

    public void CloseScene(UserControl scene)
    {
        if (SceneHost.Child != scene) return;
        SceneHost.IsHitTestVisible = false;
        if (scene is TicketScene && _ticketFrom?.Focus() != true) PageHost.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        Motion.Fade(SceneHost, 0, done: () =>
        {
            if (SceneHost.Child != scene) return;
            SceneHost.Child = null;
            SceneHost.Visibility = Visibility.Collapsed;
        });
    }

    public void TicketsChanged() => _history.TicketsChanged();

    public void OpenTicketTitle(Ticket ticket)
    {
        if (ticket.TitleId is { } id && _viewModel.TitleOf(id) is { } title) OpenTitle(title, ticket.MediaFileId);
        else Say($"{ticket.Title} is no longer in your library.");
    }

    public void ShowPlaybackSettings()
    {
        ShowPage(AppPage.Settings);
        _settings.ShowPlayers();
    }

    public Task ChooseFoldersAsync() => _addMedia.ChooseAsync();

    // ---- Dropping files on the window ----

    private bool _dragging;

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        var files = e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = files ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
        if (!files || _dragging || e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        _dragging = true;
        var dropped = DroppedMedia.Read(paths);
        DropText.Text = dropped switch
        {
            { List: not null } => "Drop to import this list",
            { Video: not null } => "Drop to add the folder of this video",
            { Folders.Count: 1 } => "Drop to add this folder",
            { Folders.Count: > 1 } => $"Drop to add {dropped.Folders.Count} folders",
            _ => "EasyFlix can add folders, videos and prepared lists"
        };
        DropCard.Visibility = dropped is { List: null, Folders.Count: 0 } ? Visibility.Collapsed : Visibility.Visible;
        Motion.Fade(DropHint, 1, 150);
    }

    // Also raised when the pointer goes from one control to the next; then the drag continues right away.
    private void Window_DragLeave(object sender, DragEventArgs e)
    {
        _dragging = false;
        Dispatcher.BeginInvoke(() => { if (!_dragging) Motion.Fade(DropHint, 0, 150); }, DispatcherPriority.Background);
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        _dragging = false;
        Motion.Fade(DropHint, 0, 150);
        e.Handled = true;
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        // The program the files come from waits until this returns, so questions come afterwards.
        Dispatcher.BeginInvoke(async () => await AddDroppedAsync(DroppedMedia.Read(paths)));
    }

    private async Task AddDroppedAsync(DroppedMedia dropped)
    {
        Activate();
        if (dropped.List is { } list)
        {
            ShowPage(AppPage.AddMedia);
            await _addMedia.ImportAsync(list);
        }
        else if (dropped.Folders.Count == 0)
        {
            Say("EasyFlix can add folders, videos and prepared lists.");
        }
        else
        {
            var onPage = _addMedia.IsVisible && dropped.Video is null;
            await _addMedia.AddAsync(dropped.Folders, onPage ? null : Ask);
        }

        bool Ask() => AppDialog.Ask(this,
            dropped.Video is not null ? "Add the folder of this video?" : dropped.Folders.Count == 1 ? "Add this folder?" : $"Add {dropped.Folders.Count} folders?",
            (dropped.Video is not null ? $"EasyFlix adds whole folders. {dropped.Video} is in:\n" : string.Empty)
            + string.Join("\n", dropped.Folders) + "\n\nYour files stay exactly as they are.",
            dropped.Folders.Count == 1 ? "Add folder" : "Add folders");
    }

    // ---- Short messages ----

    /// <summary>Says what happened, at the bottom of the window and to a screen reader.</summary>
    public void Say(string message, string? action = null, Action? run = null)
    {
        // In the dark room the line under the poster says it. Something to answer turns the lights on.
        if (SceneHost.Child is LightsDown { } room)
        {
            if (action is null)
            {
                room.Line = message;
                Announce(message);
                return;
            }
            LightsUp();
        }

        MessageText.Text = message;
        MessageAction.Content = action;
        MessageAction.Visibility = action is null ? Visibility.Collapsed : Visibility.Visible;
        _messageAction = run;
        Message.Visibility = Visibility.Visible;
        Motion.Enter(Message);
        _messageTimer.Stop();
        _messageTimer.Start();
        Announce(message);
    }

    /// <summary>Only for screen readers.</summary>
    public void Announce(string message)
        => (UIElementAutomationPeer.FromElement(this) ?? UIElementAutomationPeer.CreatePeerForElement(this))?.RaiseNotificationEvent(
            AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.MostRecent, message, "easyflix-message");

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
