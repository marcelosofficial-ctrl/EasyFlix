using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using EasyFlix.App.Services;
using EasyFlix.Core.Services;

namespace EasyFlix.App;

public partial class App : Application
{
    private const uint AttachParentProcess = 0xFFFFFFFF;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(uint dwProcessId);

    private async void App_Startup(object sender, StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        // Windows would also look for ffprobe and ffmpeg in the current folder, which can be a folder of downloads.
        Environment.SetEnvironmentVariable("NoDefaultCurrentDirectoryInExePath", "1");

        if (MediaHandoffLaunchContract.IsImportInvocation(e.Args))
        {
            PrepareCliOutput();
            var result = await RunImportHandoffCliAsync(e.Args);
            var exitCode = MediaImportCommandContract.GetExitCode(result);
            Console.Write(MediaImportCommandContract.FormatFinalBlock(result));
            Environment.ExitCode = exitCode;
            Shutdown(exitCode);
            return;
        }

        DispatcherUnhandledException += ShowProblem;
        WindowChromeService.Enable();
        UseWindowsColors();
        SystemParameters.StaticPropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(SystemParameters.HighContrast)) UseWindowsColors();
        };

        // A message before the first window must not end the program when it closes.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        LibraryMove.TakeIn();

        var browse = new BrowseWindow();
        MainWindow = browse;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        browse.Show();
    }

    /// <summary>An error nobody expected must not close the window without a word.</summary>
    private void ShowProblem(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        if (MainWindow is BrowseWindow { IsReady: true } window)
        {
            window.Say("Something went wrong. " + e.Exception.Message);
            return;
        }

        if (File.Exists(CatalogLocation.DatabasePath) && !LibraryCopies.IsGood(CatalogLocation.DatabasePath)) RepairLibrary();
        else
            AppDialog.Tell(MainWindow, "EasyFlix could not start",
                $"{e.Exception.Message}\n\nYour videos and your library are not affected. Close other EasyFlix windows and try again.");
        Shutdown(1);
    }

    private void RepairLibrary()
    {
        var copies = new LibraryCopies(CatalogLocation.DatabasePath);
        var copy = copies.Newest();
        var yes = copy is null
            ? AppDialog.Ask(MainWindow, "Your library file is damaged",
                "Your videos are not affected. There is no copy of the library on this PC, but EasyFlix can build a new one from your folders. "
                + "Favorites and history start empty. The damaged file is kept.", "Build a new library", careful: true)
            : AppDialog.Ask(MainWindow, "Your library file is damaged",
                $"Your videos are not affected. EasyFlix has a copy from {copy.Date:D}. Favorites and places saved after that are missing. "
                + "The damaged file is kept.", "Use the copy");
        if (!yes) return;
        try
        {
            copies.PutBack(copy);
            System.Diagnostics.Process.Start(Environment.ProcessPath!);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            AppDialog.Tell(MainWindow, "The library could not be replaced", $"{exception.Message}\n\nClose other EasyFlix windows and try again.");
        }
    }

    private void UseWindowsColors()
    {
        var source = new Uri(SystemParameters.HighContrast ? "Theme/HighContrast.xaml" : "Theme/Colors.xaml", UriKind.Relative);
        if (Resources.MergedDictionaries[0].Source != source)
            Resources.MergedDictionaries[0] = new ResourceDictionary { Source = source };
    }

    private static async Task<MediaImportCommandResult> RunImportHandoffCliAsync(string[] args)
    {
        if (!MediaHandoffLaunchContract.TryGetImportPath(args, out var sourcePath))
        {
            return new MediaImportCommandResult(
                MediaImportFailureKind.Validation,
                "ARGUMENTS",
                0,
                0,
                0,
                null);
        }

        try
        {
            var store = new CatalogStore(CatalogLocation.DatabasePath);
            var execution = new MediaIntakeExecutionService(store);
            return (await execution.ExecuteAsync(sourcePath!)).Command;
        }
        catch
        {
            return new MediaImportCommandResult(
                MediaImportFailureKind.Internal,
                "INTERNAL",
                0,
                0,
                0,
                null);
        }
    }

    private static void PrepareCliOutput()
    {
        try
        {
            if (!Console.IsOutputRedirected)
                _ = AttachConsole(AttachParentProcess);

            var output = Console.OpenStandardOutput();
            if (output != Stream.Null)
                Console.SetOut(new StreamWriter(output, new UTF8Encoding(false)) { AutoFlush = true });

            var error = Console.OpenStandardError();
            if (error != Stream.Null)
                Console.SetError(new StreamWriter(error, new UTF8Encoding(false)) { AutoFlush = true });
        }
        catch
        {
            // The final execution report remains the durable fallback for automation.
        }
    }
}