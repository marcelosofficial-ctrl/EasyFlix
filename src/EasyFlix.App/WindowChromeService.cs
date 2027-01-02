using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace EasyFlix.App;

internal static class WindowChromeService
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeLegacy = 19;
    private const int DwmwaWindowCornerPreference = 33;
    private static bool _enabled;

    public static void Enable()
    {
        if (_enabled)
            return;

        _enabled = true;
        EventManager.RegisterClassHandler(
            typeof(Window),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnWindowLoaded));
    }

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Window window)
            return;

        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
                return;

            var enabled = 1;
            if (DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkModeLegacy, ref enabled, sizeof(int));

            // Windows 11 rounds normal windows itself, but not ones without a frame. Older versions ignore this.
            var round = 2;
            if (window.WindowStyle == WindowStyle.None)
                DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref round, sizeof(int));
        }
        catch
        {
        }
    }

    /// <summary>Until its first picture arrives a window shows what Windows painted into it. That is the black of the app, not a grey.</summary>
    public static void PaintBlackFirst(Window window)
    {
        const int eraseBackground = 0x0014;
        var black = CreateSolidBrush(0x0A0605);
        HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)!.AddHook((IntPtr handle, int message, IntPtr paper, IntPtr _, ref bool handled) =>
        {
            if (message != eraseBackground || !GetClientRect(handle, out var all)) return IntPtr.Zero;
            FillRect(paper, ref all, black);
            handled = true;
            return 1;
        });
    }

    private struct Box { public int Left, Top, Right, Bottom; }

    [DllImport("gdi32.dll")] private static extern IntPtr CreateSolidBrush(int color);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out Box box);
    [DllImport("user32.dll")] private static extern int FillRect(IntPtr paper, ref Box box, IntPtr brush);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attribute,
        ref int value,
        int valueSize);
}
