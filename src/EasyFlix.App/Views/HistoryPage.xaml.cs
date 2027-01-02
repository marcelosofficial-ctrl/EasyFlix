using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

public sealed record HistoryDay(string Name);

/// <summary>The newest tickets, or all of them.</summary>
public sealed class TicketWall(IReadOnlyList<Ticket> all, bool isWhole) : IEquatable<TicketWall>
{
    private const int Few = 9;

    public IReadOnlyList<Ticket> Shown { get; } = isWhole ? all : all.Take(Few).ToArray();
    public bool HasMore => Shown.Count < all.Count;
    public string More => $"Show all {all.Count:N0} tickets";

    public bool Equals(TicketWall? other) => other is not null && HasMore == other.HasMore && More == other.More && Shown.SequenceEqual(other.Shown);
    public override bool Equals(object? other) => Equals(other as TicketWall);
    public override int GetHashCode() => Shown.Count;
}

public sealed record HistoryRow(CatalogTitleSummary Title, PlaybackProgressEntry Entry)
{
    public string Context => PlaybackText.Context(Entry.ContextLabel) is { Length: > 0 } episode ? episode : CardText.Caption(Title);
    public string State => PlaybackText.State(Entry.PositionSeconds, Entry.DurationSeconds).Text;
    public double Percent => PlaybackText.State(Entry.PositionSeconds, Entry.DurationSeconds).Percent;
    public string Spoken => $"{Title.DisplayTitle}, {Context}, {State}";
}

/// <summary>The room for a row: the width of the page without its margins.</summary>
public sealed class RowWidth : IValueConverter
{
    public static readonly RowWidth Converter = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is double width ? Math.Max(0, width - 72) : 0d;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>The tickets of finished films, and what was played, newest first.</summary>
public partial class HistoryPage : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly CatalogStore _store;
    private readonly ObservableCollection<object> _shown = [];
    private readonly TicketBook _book;
    private IReadOnlyList<HistoryRow> _all = [];
    private IReadOnlyList<Ticket> _tickets = [];
    private bool _reloading, _allTickets;

    public HistoryPage(BrowseWindow shell, BrowseViewModel library)
    {
        _shell = shell;
        _store = library.Store;
        _book = new TicketBook(_store);
        InitializeComponent();
        // Not in the XAML: an attached event on a control of this project breaks the other handlers in the template.
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(Ticket_Click));
        Rows.ItemsSource = _shown;
        IsVisibleChanged += async (_, _) => { if (IsVisible) await ReloadAsync(); };
        // A player saves every few seconds, from its own thread.
        _store.ProgressChanged += () => Dispatcher.BeginInvoke(async () => { if (IsVisible) await ReloadAsync(); }, DispatcherPriority.Background);
    }

    private async Task ReloadAsync()
    {
        if (_reloading) return;
        _reloading = true;
        try
        {
            var titles = (await _store.LoadTitleSummariesAsync()).ToDictionary(title => title.Id, StringComparer.OrdinalIgnoreCase);
            _all = (await _store.LoadPlaybackHistoryAsync(1000))
                .Where(entry => titles.ContainsKey(entry.TitleId))
                .Select(entry => new HistoryRow(titles[entry.TitleId], entry))
                .ToArray();
            _tickets = await _book.LoadAsync();
            Show();
        }
        catch (Exception ex)
        {
            _shell.Say("The history could not be read. " + ex.Message);
        }
        finally
        {
            _reloading = false;
        }
    }

    private void Filter_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (IsInitialized) Show();
    }

    private void Show()
    {
        var rows = _all.Where(row => Filter.SelectedIndex switch
        {
            1 => PlaybackProgressPolicy.IsContinueWatching(row.Entry.PositionSeconds, row.Entry.DurationSeconds),
            2 => PlaybackProgressPolicy.IsCompleted(row.Entry.PositionSeconds, row.Entry.DurationSeconds),
            _ => true
        }).ToArray();
        var now = DateTime.Now;
        var next = rows.GroupBy(row => PlaybackText.Day(row.Entry.UpdatedUtc.LocalDateTime, now))
            .SelectMany(day => day.Cast<object>().Prepend(new HistoryDay(day.Key)))
            .ToArray();
        var hasWall = _tickets.Count > 0 && Filter.SelectedIndex != 1;
        if (hasWall) next = [new TicketWall(_tickets, _allTickets), .. next];

        // Only what changed is replaced, so the place and the focus stay.
        var focused = Rows.IsKeyboardFocusWithin && Keyboard.FocusedElement is Button { DataContext: HistoryRow row } button
            ? (Id: row.Entry.MediaFileId, Index: _shown.IndexOf(row), Name: button.Name)
            : default;
        for (var i = 0; i < next.Length; i++)
        {
            if (i >= _shown.Count) _shown.Add(next[i]);
            else if (!_shown[i].Equals(next[i])) _shown[i] = next[i];
        }
        while (_shown.Count > next.Length) _shown.RemoveAt(_shown.Count - 1);
        if (focused.Id is not null) Dispatcher.BeginInvoke(() => FocusRow(focused.Id, focused.Index, focused.Name), DispatcherPriority.Loaded);

        Count.Text = rows.Length switch { 0 => string.Empty, 1 => "1 video", var count => $"{count:N0} videos" };
        ClearAll.Visibility = _all.Count + _tickets.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Empty.Visibility = next.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Shelf.Show(next.Length == 0);
        (EmptyTitle.Text, EmptyText.Text) = _all.Count == 0
            ? ("Nothing played yet.", "What you watch with mpv or VLC shows up here, with the place you stopped.")
            : Filter.SelectedIndex == 1 ? ("Nothing in progress.", "Movies and episodes you stopped halfway show up here.") : ("Nothing watched to the end yet.", "Finished movies and episodes show up here.");
    }

    /// <summary>The same row again, or the one that took its place.</summary>
    private void FocusRow(string id, int index, string name)
    {
        var row = _shown.OfType<HistoryRow>().FirstOrDefault(item => item.Entry.MediaFileId == id)
            ?? _shown.Skip(index).OfType<HistoryRow>().FirstOrDefault()
            ?? _shown.OfType<HistoryRow>().LastOrDefault();
        if (row is null || Rows.ItemContainerGenerator.ContainerFromItem(row) is not DependencyObject container || Find(container) is not { } button) Filter.Focus();
        else button.Focus();

        Button? Find(DependencyObject parent)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is Button found && found.Name == name) return found;
                if (Find(child) is { } deeper) return deeper;
            }
            return null;
        }
    }

    public async void TicketsChanged()
    {
        if (IsVisible) await ReloadAsync();
    }

    private void Ticket_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Button { Tag: Ticket ticket }) _shell.ShowTicket(ticket);
    }

    private void AllTickets_Click(object sender, RoutedEventArgs e)
    {
        _allTickets = true;
        Show();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: HistoryRow row } button) _shell.OpenTitle(row.Title, row.Entry.MediaFileId, from: button);
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: HistoryRow row }) return;
        try
        {
            await _store.DeletePlaybackProgressAsync(row.Entry.MediaFileId);
            _shell.Say($"{row.Title.DisplayTitle} was removed from your history.", "Undo", async () =>
            {
                try { await _store.RestorePlaybackProgressAsync(row.Entry); }
                catch (Exception ex) { _shell.Say("It could not be brought back. " + ex.Message); }
            });
        }
        catch (Exception ex)
        {
            _shell.Say("It could not be removed. " + ex.Message);
        }
    }

    private async void ClearAll_Click(object sender, RoutedEventArgs e)
    {
        if (!AppDialog.Ask(_shell, "Clear your whole history?",
            "EasyFlix forgets what you watched and every place you stopped, also for drives that are not connected. Continue watching and Up next start empty, and your tickets and the notes on them go too. This can't be undone.",
            "Clear history", careful: true)) return;
        try
        {
            await _store.DeleteAllPlaybackProgressAsync();
            _shell.Say("Your history is empty.");
        }
        catch (Exception ex)
        {
            _shell.Say("The history could not be cleared. " + ex.Message);
        }
    }
}
