using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using EasyFlix.App.Services;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;
using Microsoft.Win32;

namespace EasyFlix.App.Views;

/// <summary>The height of the page without its margins, but never too little for a few rows.</summary>
public sealed class TableHeight : IValueConverter
{
    public static readonly TableHeight Converter = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is double height ? Math.Max(440, height - 52) : 440d;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Covers, subtitles and shortcuts for the files themselves: one button for everything, the single steps in a menu.</summary>
public partial class LibraryTools : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly LibraryToolsViewModel _tools;
    private readonly SubtitleJobStore _log = new();

    public LibraryTools(BrowseWindow shell, BrowseViewModel library)
    {
        _shell = shell;
        DataContext = _tools = new LibraryToolsViewModel(library);
        InitializeComponent();
        FilesTab.IsChecked = true;
        IsVisibleChanged += async (_, _) => { if (IsVisible) await _tools.ScanIfNeededAsync(); };
        _tools.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(LibraryToolsViewModel.IsBusy)) return;
            var hadFocus = RunAll.IsKeyboardFocusWithin || OneStep.IsKeyboardFocusWithin || Stop.IsKeyboardFocusWithin;
            Stop.Visibility = _tools.IsBusy ? Visibility.Visible : Visibility.Collapsed;
            RunAll.Visibility = OneStep.Visibility = _tools.IsBusy ? Visibility.Collapsed : Visibility.Visible;
            if (hadFocus) (_tools.IsBusy ? Stop : OneStep).Focus();
            if (!_tools.IsBusy && LogTab.IsChecked == true) ShowLog();
        };
        shell.Closed += (_, _) => _tools.Cancel();
    }

    private void View_Checked(object sender, RoutedEventArgs e)
    {
        var log = e.OriginalSource == LogTab;
        FileBar.Visibility = FileTable.Visibility = log ? Visibility.Collapsed : Visibility.Visible;
        LogBar.Visibility = LogTable.Visibility = log ? Visibility.Visible : Visibility.Collapsed;
        if (log) ShowLog();
    }

    // ---- Steps ----

    private void OneStep_Click(object sender, RoutedEventArgs e)
    {
        OneStep.ContextMenu!.DataContext = _tools;
        OneStep.ContextMenu.PlacementTarget = OneStep;
        OneStep.ContextMenu.IsOpen = true;
    }

    private async void RunAll_Click(object sender, RoutedEventArgs e) => await _tools.RunAllAsync();
    private async void FindCovers_Click(object sender, RoutedEventArgs e) => await _tools.FindCoversAsync();
    private async void CheckSubtitles_Click(object sender, RoutedEventArgs e) => await _tools.CheckSubtitlesAsync();
    private async void DownloadSubtitles_Click(object sender, RoutedEventArgs e) => await _tools.DownloadSubtitlesAsync();
    private async void MakeSubtitles_Click(object sender, RoutedEventArgs e) => await _tools.MakeSubtitlesAsync();
    private async void CreateShortcuts_Click(object sender, RoutedEventArgs e) => await _tools.CreateShortcutsAsync();
    private async void Scan_Click(object sender, RoutedEventArgs e) => await _tools.ScanAsync();
    private void Stop_Click(object sender, RoutedEventArgs e) => _tools.Cancel();

    // ---- Files ----

    private IEnumerable<MediaItem> Rows => FileTable.SelectedItems.OfType<MediaItem>();

    private void SelectAll_Click(object sender, RoutedEventArgs e) => _tools.SelectAll(true);
    private void SelectNone_Click(object sender, RoutedEventArgs e) => _tools.SelectAll(false);
    private void SelectRows_Click(object sender, RoutedEventArgs e) => _tools.Select(Rows, true);
    private void LeaveRows_Click(object sender, RoutedEventArgs e) => _tools.Select(Rows, false);

    private void ShowFile_Click(object sender, RoutedEventArgs e) => ShowFile(Rows.FirstOrDefault());

    private void Files_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        // A name or a kind is edited with a double click. Anywhere else in the row it shows the file.
        for (var part = e.OriginalSource as DependencyObject; part is Visual && part is not DataGrid; part = VisualTreeHelper.GetParent(part))
        {
            if (part is DataGridCell { Column: { IsReadOnly: true }, DataContext: MediaItem item }) ShowFile(item);
        }
    }

    private void Table_KeyDown(object sender, KeyEventArgs e)
    {
        // Arrow keys move inside a table. Tab leaves it, or it would stop at every cell.
        if (e.Key == Key.Tab && e.OriginalSource is DataGridCell or ToggleButton)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) (LogTab.IsChecked == true ? LogTab : FilesTab).Focus();
            else ChangeShortcuts.Focus();
            e.Handled = true;
            return;
        }
        if (e.Key != Key.Space || e.OriginalSource is not DataGridCell || Rows.FirstOrDefault() is not { } first) return;
        _tools.Select(Rows, !first.IsSelected);
        e.Handled = true;
    }

    private void ShowFile(MediaItem? item)
    {
        if (item is null) return;
        if (!File.Exists(item.SourcePath) && !Directory.Exists(item.SourcePath)) _shell.Say("This file can't be reached right now. Connect its drive and try again.");
        else Explore(item.SourcePath, select: !item.IsFolder);
    }

    // ---- Shortcut folder and log ----

    private void ChangeShortcuts_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose the folder for the shortcuts" };
        if (dialog.ShowDialog(_shell) == true) _tools.ShortcutFolder = dialog.FolderName;
    }

    private void OpenShortcuts_Click(object sender, RoutedEventArgs e)
    {
        if (Directory.Exists(_tools.ShortcutFolder)) Explore(_tools.ShortcutFolder);
        else _shell.Say("This folder does not exist yet. EasyFlix makes it with the first shortcut.");
    }

    private void ShowLog()
    {
        var events = _log.ReadRecent();
        LogTable.ItemsSource = events;
        LogSummary.Text = events.Count == 0
            ? "No subtitles were added or made yet."
            : $"{events.Count:N0} latest entries, {events.Count(item => item.Status is "Installed" or "Generated"):N0} added, {events.Count(item => item.Status == "Failed"):N0} failed";
    }

    private void OpenLog_Click(object sender, RoutedEventArgs e)
    {
        if (Directory.Exists(_log.Folder)) Explore(_log.Folder);
        else _shell.Say("There is no log yet.");
    }

    private void Explore(string path, bool select = false)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", select ? $"/select,\"{path}\"" : $"\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _shell.Say("The folder could not be opened. " + ex.Message);
        }
    }
}
