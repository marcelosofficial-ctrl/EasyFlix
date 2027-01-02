using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using EasyFlix.App.Services;
using EasyFlix.App.ViewModels;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

/// <summary>Artwork and subtitles: the update button, the keys, and what this computer can do by itself.</summary>
public partial class ProviderSettings : UserControl
{
    private static readonly string[] AllKeys =
    [
        SecretStore.TmdbApiKey, SecretStore.SubDlApiKey, SecretStore.OpenSubtitlesUsername, SecretStore.OpenSubtitlesPassword, SecretStore.OpenSubtitlesApiKey
    ];

    private readonly SecretStore _keys = new();
    private BrowseWindow _shell = null!;
    private BrowseViewModel _library = null!;

    public ProviderSettings() => InitializeComponent();

    public void Attach(BrowseWindow shell, BrowseViewModel library)
    {
        _shell = shell;
        _library = library;
        IsVisibleChanged += async (_, _) =>
        {
            if (!IsVisible) return;
            ShowKeys();
            LooksOnline.IsChecked = _library.LooksOnline;
            var ffprobe = await MediaProbeService.IsAvailableAsync();
            var ffmpeg = await LocalSubtitleService.IsFfmpegAvailableAsync();
            FfprobeState.Text = (ffprobe, ffmpeg) switch { (true, true) => "Ready", (false, false) => "Not found", (true, false) => "FFmpeg not found", _ => "FFprobe not found" };
            WhisperState.Text = LocalSubtitleService.IsModelReady ? "Ready" : "Downloads 460 MB on first use";
        };
    }

    private void ShowKeys()
    {
        bool Has(params string[] names) => names.All(_keys.Has);
        TmdbState.Text = Has(SecretStore.TmdbApiKey) ? "Key saved" : "No key yet. It's free, and movies need it for posters and descriptions.";
        SubDlState.Text = Has(SecretStore.SubDlApiKey) ? "Key saved" : "No key yet";
        OpenSubtitlesState.Text = Has(SecretStore.OpenSubtitlesUsername, SecretStore.OpenSubtitlesPassword, SecretStore.OpenSubtitlesApiKey)
            ? "Account saved"
            : AllKeys[2..].Any(_keys.Has) ? "Not complete. It needs username, password and key." : "No account yet";
        Forget.IsEnabled = AllKeys.Any(_keys.Has);
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
        => await _library.LookUpAsync(asked: true);

    private void LooksOnline_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _library.LooksOnline = LooksOnline.IsChecked == true;
        }
        catch (Exception ex)
        {
            LooksOnline.IsChecked = _library.LooksOnline;
            _shell.Say("This could not be saved. " + ex.Message);
        }
    }

    private async void SaveTmdb_Click(object sender, RoutedEventArgs e)
    {
        var typed = TmdbKey.Password.Length > 0;
        Save("TMDB key saved.", (SecretStore.TmdbApiKey, TmdbKey));
        if (!typed) return;
        if (!await _library.IsMovieKeyGoodAsync())
        {
            TmdbState.Text = "TMDB does not accept this key. Copy it again and save it.";
            _shell.Say("TMDB does not accept this key.");
            return;
        }
        _ = _library.LookUpAsync();
    }

    private void SaveSubDl_Click(object sender, RoutedEventArgs e) => Save("SubDL key saved.", (SecretStore.SubDlApiKey, SubDlKey));

    private void SaveOpenSubtitles_Click(object sender, RoutedEventArgs e) => Save("OpenSubtitles account saved.",
        (SecretStore.OpenSubtitlesUsername, OpenUsername), (SecretStore.OpenSubtitlesPassword, OpenPassword), (SecretStore.OpenSubtitlesApiKey, OpenKey));

    private void Save(string done, params (string Name, PasswordBox Box)[] fields)
    {
        var filled = fields.Where(field => !string.IsNullOrWhiteSpace(field.Box.Password)).ToArray();
        if (filled.Length == 0)
        {
            fields[0].Box.Focus();
            return;
        }

        try
        {
            foreach (var (name, box) in filled)
            {
                _keys.Set(name, box.Password);
                box.Clear();
            }
            _shell.Say(done);
        }
        catch (Exception ex)
        {
            _shell.Say("This could not be saved. " + ex.Message);
        }
        ShowKeys();
    }

    private void Forget_Click(object sender, RoutedEventArgs e)
    {
        if (!AppDialog.Ask(_shell, "Remove all saved keys?", "EasyFlix forgets the keys for TMDB, SubDL and OpenSubtitles. Pictures and subtitles you already have stay.", "Remove keys", careful: true)) return;
        try
        {
            foreach (var name in AllKeys) _keys.Set(name, null);
            _shell.Say("Your keys were removed.");
        }
        catch (Exception ex)
        {
            _shell.Say("The keys could not be removed. " + ex.Message);
        }
        ShowKeys();
    }

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo((string)((FrameworkElement)sender).Tag) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _shell.Say("Your browser could not be opened. " + ex.Message);
        }
    }
}
