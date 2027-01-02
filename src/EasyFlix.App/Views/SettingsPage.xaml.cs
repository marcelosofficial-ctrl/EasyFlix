using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.Services;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Microsoft.Win32;

namespace EasyFlix.App.Views;

/// <param name="File">The program, when there is one.</param>
public sealed record PlayerRow(string Name, string About, string Website, string? File, bool InUse)
{
    public override string ToString() => Name;

    public bool IsFound => File is not null;
    public string Place => File ?? "Not found on this computer";
}

public sealed class FolderContents : IValueConverter
{
    public static readonly FolderContents Converter = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is CatalogRootSummary folder ? LibraryFolders.Contents(folder) : string.Empty;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class ShortPath : IValueConverter
{
    public static readonly ShortPath Converter = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is string path ? LibraryFolders.Short(path) : string.Empty;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Folders, player, keys and library tools.</summary>
public partial class SettingsPage : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly BrowseViewModel _library;
    private readonly PlaybackSettingsService _players = new();
    private readonly LibraryTools _tools;

    public SettingsPage(BrowseWindow shell, BrowseViewModel library)
    {
        _shell = shell;
        _library = library;
        InitializeComponent();
        Keys.Attach(shell, library);
        _tools = new LibraryTools(shell, library) { Visibility = Visibility.Collapsed };
        Panels.Children.Add(_tools);
        FoldersTab.IsChecked = true;
        Version.Text = "EasyFlix " + MediaIntakeGuide.GetProductVersion();
        IsVisibleChanged += (_, _) => { if (IsVisible) ShowFolders(); };
        library.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(BrowseViewModel.IsBusy)) return;
            CheckNow.IsEnabled = !library.IsBusy;
            if (IsVisible) ShowFolders();
        };
    }

    public void ShowPlayers() => PlaybackTab.IsChecked = true;

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        var chosen = e.OriginalSource == PlaybackTab ? Playback : e.OriginalSource == KeysTab ? Keys : e.OriginalSource == ToolsTab ? _tools
            : e.OriginalSource == MoveTab ? Move : (FrameworkElement)Folders;
        foreach (FrameworkElement panel in Panels.Children) panel.Visibility = panel == chosen ? Visibility.Visible : Visibility.Collapsed;
        if (chosen == Playback) ShowPlayerRows();
        Motion.Enter(chosen);
    }

    // ---- Folders ----

    private async void ShowFolders()
    {
        try
        {
            var folders = await _library.LoadFoldersAsync();
            if (FolderRows.ItemsSource is not IReadOnlyList<CatalogRootSummary> before || !before.SequenceEqual(folders)) FolderRows.ItemsSource = folders;
            NoFolders.Visibility = folders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (SkippedRows.ItemsSource is not IReadOnlyList<string> skipped || !skipped.SequenceEqual(_library.SkippedFolders)) SkippedRows.ItemsSource = _library.SkippedFolders;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _shell.Say("Your folders could not be read. " + ex.Message);
        }
    }

    private async void AddFolder_Click(object sender, RoutedEventArgs e) => await _shell.ChooseFoldersAsync();

    private void FolderMenu_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.ContextMenu!.DataContext = button.DataContext;
        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.IsOpen = true;
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CatalogRootSummary folder }) Open(folder.Path);
    }

    private async void RemoveFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: CatalogRootSummary folder }) return;
        await TryAsync("The folder could not be removed.", async () =>
        {
            var bringBack = await _library.RemoveFolderAsync(folder.Path);
            AddFolder.Focus();
            _shell.Say($"{LibraryFolders.Short(folder.Path)} was removed from EasyFlix.", "Undo", async () => await TryAsync("The folder could not be brought back.", bringBack));
        });
    }

    private async void CheckNow_Click(object sender, RoutedEventArgs e) => await _library.CheckNowAsync();

    private async void SkipFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose a folder EasyFlix should skip" };
        if (dialog.ShowDialog(_shell) != true) return;
        await TryAsync("The folder could not be saved.", async () =>
        {
            if (await _library.SkipFolderAsync(dialog.FolderName) is { } problem) _shell.Say(problem);
            else _shell.Say($"{LibraryFolders.Short(dialog.FolderName)} is skipped from now on.");
        });
    }

    private async void StopSkipping_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: string folder }) return;
        SkipFolder.Focus();
        await TryAsync("The folder could not be saved.", () => _library.StopSkippingAsync(folder));
    }

    // ---- Player ----

    private void ShowPlayerRows()
    {
        var saved = _players.Load();
        var mpv = File.Exists(saved.MpvPath) ? saved.MpvPath : PlaybackSettingsService.FindMpvExecutable();
        var vlc = File.Exists(saved.VlcPath) ? saved.VlcPath : PlaybackSettingsService.FindVlcExecutable();
        var used = Players.Create(_library.Store).Name;
        PlayerRows.ItemsSource = new PlayerRow[]
        {
            new("mpv", "Remembers your place and lets you pick audio and subtitles before you start.", "https://mpv.io/installation/", mpv, used == "mpv"),
            new("VLC", "Remembers your place. You pick audio and subtitles in VLC.", "https://www.videolan.org/vlc/", vlc, used == "VLC")
        };
        PlayerHeading.Text = $"EasyFlix plays with {used}";
        PlayerNote.Text = mpv is null && vlc is null
            ? "Install VLC or mpv, both are free. EasyFlix then finds it by itself and remembers where you stopped."
            : "EasyFlix found this by itself. You can change it here.";
    }

    private void UsePlayer_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PlayerRow { File: { } file } player }) Use(player.Name, file);
    }

    private void FindPlayer_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: PlayerRow player }) return;
        var program = player.Name.ToLowerInvariant() + ".exe";
        var dialog = new OpenFileDialog { Title = $"Choose {program}", Filter = $"{player.Name} ({program})|{program}|Programs (*.exe)|*.exe" };
        if (dialog.ShowDialog(_shell) == true) Use(player.Name, dialog.FileName);
    }

    private void Use(string player, string file)
    {
        try
        {
            // The first saved player wins, so mpv is left out when VLC is chosen.
            _players.Save(player == "mpv" ? new(file, _players.Load().VlcPath) : new(null, file));
            ShowPlayerRows();
            _shell.Say($"EasyFlix now plays with {player}.");
        }
        catch (Exception ex)
        {
            _shell.Say("The player could not be saved. " + ex.Message);
        }
    }

    private void GetPlayer_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PlayerRow player }) Open(player.Website);
    }

    private void Open(string place)
    {
        try
        {
            Process.Start(new ProcessStartInfo(place) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _shell.Say($"{place} could not be opened. {ex.Message}");
        }
    }

    // ---- Move and update ----

    private async void SaveLibrary_Click(object sender, RoutedEventArgs e) => await WhileOffAsync(SaveLibrary, () => LibraryMove.SaveAsync(_shell));

    private async void BringIn_Click(object sender, RoutedEventArgs e) => await WhileOffAsync(BringIn, () => LibraryMove.BringInAsync(_shell));

    private static async Task WhileOffAsync(Button button, Func<Task> action)
    {
        button.IsEnabled = false;
        try { await action(); }
        finally { button.IsEnabled = true; }
    }

    private static readonly Lazy<HttpClient> Internet = new(() => new HttpClient());
    private NewVersion? _newVersion;

    private async void Update_Click(object sender, RoutedEventArgs e) => await WhileOffAsync(Update, async () =>
    {
        try
        {
            if (_newVersion is null) await AskForUpdateAsync();
            else if (_newVersion.Installer is null) Open(_newVersion.Page.AbsoluteUri);
            else await InstallAsync(_newVersion);
        }
        catch (Exception problem) when (problem is HttpRequestException or TaskCanceledException)
        {
            UpdateNote.Text = "GitHub could not be reached. Check your internet and try again.";
        }
        catch (Exception problem) when (problem is IOException or InvalidDataException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            UpdateNote.Text = problem.Message;
        }
    });

    private async Task AskForUpdateAsync()
    {
        UpdateNote.Text = "Looking for a new version.";
        _newVersion = await UpdateCheck.AskAsync(Internet.Value, typeof(SettingsPage).Assembly.GetName().Version!);
        UpdateNote.Text = _newVersion is null ? "You have the newest version." : $"EasyFlix {_newVersion.Name} is ready. Your library stays as it is.";
        if (_newVersion is not null) Update.Content = _newVersion.Installer is null ? "Open its page" : "Download";
    }

    private async Task InstallAsync(NewVersion version)
    {
        var shown = -1;
        var installer = await UpdateCheck.DownloadAsync(Internet.Value, version, Path.Combine(Path.GetTempPath(), "EasyFlix update"), done =>
        {
            if ((int)(done * 100) is var percent && percent == shown) return;
            shown = percent;
            UpdateNote.Text = $"Downloading, {percent} %";
        });
        UpdateNote.Text = $"EasyFlix {version.Name} is downloaded and is the published file.";
        if (!AppDialog.Ask(_shell, $"Install EasyFlix {version.Name}?", "EasyFlix closes for this. Your library, your settings and your videos stay as they are.", "Close and install")) return;
        // The installer waits until this window is gone.
        Process.Start(new ProcessStartInfo(installer) { UseShellExecute = true, Arguments = $"--parent-pid {Environment.ProcessId}" });
        Application.Current.Shutdown();
    }

    private async Task TryAsync(string problem, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _shell.Say($"{problem} {ex.Message}");
        }
    }
}
