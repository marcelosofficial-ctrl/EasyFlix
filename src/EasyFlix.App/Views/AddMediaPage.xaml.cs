using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using EasyFlix.App.Infrastructure;
using EasyFlix.App.Services;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;
using Microsoft.Win32;

namespace EasyFlix.App.Views;

/// <summary>A place EasyFlix found by itself.</summary>
/// <param name="IsMain">The likeliest answer on the page.</param>
public sealed record PlaceRow(MoviePlace Place, bool IsMain);

/// <summary>One question: where are your movies? Also what an empty library opens on, next to the shelf they will fill.</summary>
public partial class AddMediaPage : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly BrowseViewModel _library;
    private readonly HandoffFileAssociationService _listFiles = new();
    private bool _busy;
    private bool _problem;
    private Task<IReadOnlyList<MoviePlace>>? _search;
    private IReadOnlyList<MoviePlace> _places = [];

    public AddMediaPage(BrowseWindow shell, BrowseViewModel library)
    {
        InitializeComponent();
        _shell = shell;
        _library = library;
        Guide.ItemsSource = MediaIntakeGuide.Sections;
        _library.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(BrowseViewModel.RecentTitles) && _new > 0) ShowNew(_new); };
        SizeChanged += (_, _) => Arrange();
        IsVisibleChanged += async (_, _) =>
        {
            if (IsVisible)
            {
                // Again on every visit: a drive may have been plugged in.
                if (_search is not { IsCompleted: false }) _search = Task.Run(LookForMovies);
                await PrepareAsync();
            }
            else if (!_shell.IsTitleOpen) ShowNew(0);
        };
    }

    /// <summary>The opening is gone.</summary>
    public void LightUp() => Motion.Play(Shelf, OpacityProperty, 1, 900);

    private bool IsFirst => !_library.HasTitles;

    private async Task PrepareAsync()
    {
        ListRow.Visibility = IsFirst ? Visibility.Collapsed : Visibility.Visible;
        if (!_busy) Show(null);
        OpensLists.IsChecked = Environment.ProcessPath is { } exe && _listFiles.IsRegistered(exe);
        if (_search is null) return;
        var places = new List<MoviePlace>();
        foreach (var place in await _search)
            if (places.Count < 3 && await _library.CanAddFolderAsync(place.Folder)) places.Add(place);
        _places = places;
        Places.ItemsSource = places.Select((place, i) => new PlaceRow(place, IsFirst && i == 0)).ToArray();
        Motion.Set(Places, OpacityProperty, 0);
        Motion.Fade(Places, 1);
        Arrange();
    }

    /// <summary>Only names and sizes are read, and nothing of it leaves the PC.</summary>
    private static IReadOnlyList<MoviePlace> LookForMovies()
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        string[] folders = [Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")];
        var drives = DriveInfo.GetDrives().Where(drive => drive.DriveType is DriveType.Fixed or DriveType.Removable && drive.IsReady).Select(drive => drive.Name);
        return MoviePlaces.Find(folders, [.. drives], patience.Token);
    }

    /// <summary>An empty library shows its shelf, with the words beside it. Later the page is a plain list of ways to add more.</summary>
    private void Arrange()
    {
        static Visibility If(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
        var (first, looking) = (IsFirst, _search is { IsCompleted: false });
        var offers = !_busy && !_problem && (looking || _places.Count > 0);
        ShelfPlace.Visibility = If(first && !SystemParameters.HighContrast);
        DropHere.Visibility = If(!first || !offers);
        Looking.Visibility = If(first && offers && looking);
        Places.Visibility = If(_places.Count > 0 && !_busy && (!first || offers && !looking));
        Elsewhere.Visibility = If(first && offers);
        Moving.Visibility = If(first && !_busy);
        Places.Margin = new Thickness(0, first ? 24 : 14, 0, 0);

        Heading.Text = first ? "Your movies\ngo here." : "Where are your movies?";
        Heading.FontSize = first ? 46 : 42;
        Heading.LineHeight = first ? 50 : 56;
        About.Margin = new Thickness(1, first ? 14 : 8, 0, 0);
        About.Text = !first ? "Choose the folder or drive you keep them in. EasyFlix finds the movies, shows and anime inside, and leaves your files exactly as they are."
            : _busy ? "The shelf fills up in a moment. Your files stay exactly as they are."
            : looking || _places.Count == 0 ? "Choose the folder or drive you keep them in. Your files stay exactly as they are."
            : _places.Count == 1 ? "EasyFlix found a place on this PC. Add it and the shelf fills up. Your files stay exactly as they are."
            : $"EasyFlix found {(_places.Count == 2 ? "two" : "three")} places on this PC. Add one and the shelf fills up. Your files stay exactly as they are.";

        // In a large window the words move in from the edge, and the shelf grows with the height.
        var aside = Math.Max(0, (ActualWidth - 1152) * 0.18);
        Words.Width = first ? 512 : double.NaN;
        Words.HorizontalAlignment = first ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
        Words.VerticalAlignment = first ? VerticalAlignment.Top : VerticalAlignment.Center;
        Words.Margin = first ? new Thickness(18 + aside, Math.Max(56, ActualHeight * 0.24), 0, 48) : new Thickness(0, 64, 0, 48);
        var size = Math.Max(1, Math.Max(ActualHeight / 812, (ActualWidth - aside - 527) / 760));
        Shelf.Width = 1220 * size;
        Canvas.SetLeft(Shelf, aside + 527 - 420 * size);
        Canvas.SetTop(Shelf, -10 * size);
        if (first && Shelf.Source is null)
        {
            Shelf.Source = new BitmapImage(new Uri("pack://application:,,,/Assets/Shelf.jpg"));
            if (Motion.Covered) Shelf.Opacity = 0.35;
        }
    }

    /// <summary>The question, or what is in the way of the last answer.</summary>
    private void Show(string? problem)
    {
        Working.Visibility = Visibility.Collapsed;
        Ask.Visibility = Visibility.Visible;
        AskIcon.Text = problem is null ? "\uE8B7" : "\uE7BA";
        AskIcon.SetResourceReference(ForegroundProperty, problem is null ? "AccentSoft" : "Warn");
        AskText.Text = problem ?? "Drop a folder here";
        Choose.Content = problem is null ? "Choose folder" : "Choose another folder";
        _problem = problem is not null;
        Arrange();
    }

    private void Work(string text)
    {
        Ask.Visibility = Visibility.Collapsed;
        Working.Visibility = Visibility.Visible;
        WorkingText.Text = text;
        Arrange();
    }

    // ---- Folders ----

    /// <param name="ask">Asks before the folders are added. Not needed when the user chose them on this page.</param>
    public async Task AddAsync(IReadOnlyList<string> folders, Func<bool>? ask = null)
    {
        if (_busy)
        {
            _shell.Say("EasyFlix is still busy with the last one.");
            return;
        }

        _busy = true;
        var first = !_library.HasTitles;
        FoldersAdded? result = null;
        string? problem;
        try
        {
            Work(folders.Count == 1 ? $"Looking through {NameOf(folders[0])}" : $"Looking through {folders.Count} folders");
            result = await _library.AddFoldersAsync(folders, ask);
            problem = result.Problem;
        }
        catch (Exception ex)
        {
            problem = "This folder could not be added. " + ex.Message;
        }
        finally
        {
            _busy = false;
        }

        Show(problem);
        if (problem is not null && !IsVisible) _shell.Say(problem);
        if (result is not { Folders: > 0 }) return;
        if (first && _library.HasTitles) _shell.ShowPage(AppPage.Home);
        else await PrepareAsync();
        ShowNew(result.Titles);
        if (problem is not null) return;
        if (result.Titles == 0) _shell.Say("The folder was added. Nothing in it was new.");
        else _shell.Say(result.Titles == 1 ? "1 title added." : $"{result.Titles:N0} titles added.", first ? null : "Show", _shell.ShowNewest);
    }

    private async void BringIn_Click(object sender, RoutedEventArgs e) => await LibraryMove.BringInAsync(_shell);

    private int _new;

    private void ShowNew(int count)
    {
        _new = count;
        NewOnes.ItemsSource = _library.RecentTitles.Take(count).ToArray();
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Button { DataContext: CatalogTitleSummary title } card) _shell.OpenTitle(title, from: card);
    }

    private static string NameOf(string folder) => Path.GetFileName(folder.TrimEnd('\\')) is { Length: > 0 } name ? name : folder;

    private async void Choose_Click(object sender, RoutedEventArgs e) => await ChooseAsync();

    public async Task ChooseAsync()
    {
        var dialog = new OpenFolderDialog { Title = "Choose the folder with your movies", Multiselect = true };
        if (dialog.ShowDialog(_shell) == true) await AddAsync(dialog.FolderNames);
    }

    private async void Place_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Button { DataContext: PlaceRow row }) await AddAsync([row.Place.Folder]);
    }

    // ---- Prepared lists ----

    private async void List_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a prepared list",
            Filter = "Prepared lists (*.easyflixhandoff;*.txt;*.json)|*.easyflixhandoff;*.txt;*.json|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(_shell) == true) await ImportAsync(dialog.FileName);
    }

    /// <summary>Shows what a prepared list would do, and does it after a yes.</summary>
    public async Task ImportAsync(string path)
    {
        if (_busy)
        {
            _shell.Say("EasyFlix is still busy with the last one.");
            return;
        }

        _busy = true;
        try
        {
            Work($"Reading {Path.GetFileName(path)}");
            await _library.Checking;
            var import = new MediaIntakeExecutionService(_library.Store);
            var preview = await Task.Run(() => import.Preview(path));
            if (!preview.CanImport)
            {
                AppDialog.Tell(_shell, "This list can't be imported yet", Lines(preview.Errors, 10));
                return;
            }

            var entries = preview.Manifest.Entries.Count;
            var about = $"{Count(preview.NewEntries, "new entry", "new entries")}, {Count(preview.Updates, "update", "updates")}. All files and pictures in the list were found."
                + (preview.Warnings.Count > 0 ? "\n\nPlease check:\n" + Lines(preview.Warnings, 6) : string.Empty)
                + "\n\nEasyFlix makes a backup of your library first and checks every entry afterwards. It does not go online.";
            if (!AppDialog.Ask(_shell, $"Import {Count(entries, "entry", "entries")}?", about, "Import")) return;

            var outcome = await import.ExecuteAsync(path, new Progress<string>(Work));
            await _library.ReloadAfterExternalImportAsync();
            var report = outcome.Command.ReportPath;
            Action? open = report is null ? null : () => Process.Start(new ProcessStartInfo(report) { UseShellExecute = true });
            if (outcome.Command.Success)
            {
                _shell.Say($"{Count(entries, "entry", "entries")} imported and checked.", open is null ? null : "Open report", open);
                return;
            }

            var missed = outcome.VerificationReport?.Results.Where(item => !item.Applied).Select(item => $"{item.Title}: {item.Reason}").ToArray() ?? [];
            AppDialog.Tell(_shell, "The import did not finish",
                (missed.Length > 0 ? Lines(missed, 10) : outcome.Message)
                + (outcome.BackupDirectory is null ? string.Empty : $"\n\nBackup from before the import:\n{outcome.BackupDirectory}")
                + (report is null ? string.Empty : $"\n\nReport:\n{report}"));
        }
        catch (Exception ex)
        {
            AppDialog.Tell(_shell, "This list could not be imported", ex.Message);
        }
        finally
        {
            _busy = false;
            Show(null);
        }
    }

    private static string Count(int number, string one, string many) => number == 1 ? "1 " + one : $"{number:N0} {many}";

    private static string Lines(IReadOnlyCollection<string> lines, int most)
        => string.Join("\n", lines.Take(most).Select(line => "\u2022 " + line)) + (lines.Count > most ? $"\nand {lines.Count - most:N0} more" : string.Empty);

    private void CopyInstructions_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(MediaIntakeGuide.BuildAiHandoff());
            _shell.Say("Instructions copied. Paste them into an AI chat.");
        }
        catch (Exception ex)
        {
            _shell.Say("The instructions could not be copied. " + ex.Message);
        }
    }

    private void SaveInstructions_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save the instructions",
            FileName = "EasyFlix_Media_Intake_AI_Handoff.txt",
            DefaultExt = ".txt",
            Filter = "Text file (*.txt)|*.txt"
        };
        if (dialog.ShowDialog(_shell) != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, MediaIntakeGuide.BuildAiHandoff(), new UTF8Encoding(false));
            _shell.Say("Instructions saved.");
        }
        catch (Exception ex)
        {
            _shell.Say("The instructions could not be saved. " + ex.Message);
        }
    }

    private void OpensLists_Click(object sender, RoutedEventArgs e)
    {
        var on = OpensLists.IsChecked == true;
        try
        {
            if (Environment.ProcessPath is not { } exe) return;
            if (on) _listFiles.Register(exe);
            else _listFiles.Unregister();
            _shell.Say(on ? "A double click on a .easyflixhandoff file now imports it." : ".easyflixhandoff files no longer open with EasyFlix.");
        }
        catch (Exception ex)
        {
            OpensLists.IsChecked = !on;
            _shell.Say("Windows did not accept this change. " + ex.Message);
        }
    }
}
