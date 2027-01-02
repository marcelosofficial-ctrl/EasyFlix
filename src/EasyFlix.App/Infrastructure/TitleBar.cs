using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace EasyFlix.App.Infrastructure;

/// <summary>What Windows does for a normal title bar and a drawn one has to do itself.</summary>
internal sealed class TitleBar
{
    private const int HitTest = 0x0084, FrameMove = 0x00A0, FrameDown = 0x00A1, FrameUp = 0x00A2, FrameLeave = 0x02A2;
    private const int ClientMove = 0x0200, SidewaysWheel = 0x020E;
    private const int MaximizeButton = 9;

    private readonly Window _window;
    private readonly FrameworkElement _root;
    private readonly Button _maximize;

    private TitleBar(Window window, FrameworkElement root, Button maximize)
    {
        (_window, _root, _maximize) = (window, root, maximize);
        HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)!.AddHook(Listen);
        window.StateChanged += (_, _) => window.Dispatcher.BeginInvoke(FitMaximized, DispatcherPriority.Loaded);
        window.DpiChanged += (_, _) => window.Dispatcher.BeginInvoke(FitMaximized, DispatcherPriority.Loaded);
        FitMaximized();
    }

    /// <summary>Call once the window is loaded, so this answers before WindowChrome does.</summary>
    public static void Attach(Window window, FrameworkElement root, Button maximize) => _ = new TitleBar(window, root, maximize);

    public static void ToggleMaximize(Window window)
    {
        if (window.WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(window);
        else SystemCommands.MaximizeWindow(window);
    }

    private IntPtr Listen(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (message)
        {
            // Windows 11 opens its snap menu over whatever says it is the maximize button.
            case HitTest when IsOverMaximize(lParam):
                handled = true;
                return MaximizeButton;
            case FrameMove when wParam == MaximizeButton:
                if (!Look.GetIsOn(_maximize))
                {
                    Look.SetIsOn(_maximize, true);
                    var track = new TrackMouse { Size = Marshal.SizeOf<TrackMouse>(), Flags = 0x12, Window = handle };
                    TrackMouseEvent(ref track);
                }
                break;
            case FrameMove or FrameLeave or ClientMove:
                Look.SetIsOn(_maximize, false);
                break;
            case FrameDown when wParam == MaximizeButton:
                handled = true;
                break;
            case FrameUp when wParam == MaximizeButton:
                handled = true;
                Look.SetIsOn(_maximize, false);
                ToggleMaximize(_window);
                break;
            // WPF does not pass on sideways scrolling from touchpads and tilting wheels.
            case SidewaysWheel when Shelf.Pointed is { } shelf:
                handled = true;
                shelf.Push((short)((long)wParam >> 16));
                break;
        }
        return IntPtr.Zero;
    }

    private bool IsOverMaximize(IntPtr lParam)
    {
        if (!_maximize.IsVisible) return false;
        var at = _maximize.PointFromScreen(new Point((short)((long)lParam & 0xFFFF), (short)((long)lParam >> 16)));
        return new Rect(_maximize.RenderSize).Contains(at);
    }

    /// <summary>A maximized window reaches a few pixels past the screen. The content must not.</summary>
    private void FitMaximized()
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        var handle = new WindowInteropHelper(_window).Handle;
        if (_window.WindowState != WindowState.Maximized
            || !GetWindowRect(handle, out var window)
            || !GetMonitorInfo(MonitorFromWindow(handle, 2), ref info))
        {
            _root.Margin = default;
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(_window);
        _root.Margin = new Thickness(
            Math.Max(0, info.Work.Left - window.Left) / dpi.DpiScaleX, Math.Max(0, info.Work.Top - window.Top) / dpi.DpiScaleY,
            Math.Max(0, window.Right - info.Work.Right) / dpi.DpiScaleX, Math.Max(0, window.Bottom - info.Work.Bottom) / dpi.DpiScaleY);
    }

    [StructLayout(LayoutKind.Sequential)] private struct Box { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Box Screen, Work; public int Flags; }
    [StructLayout(LayoutKind.Sequential)] private struct TrackMouse { public int Size, Flags; public IntPtr Window; public int HoverTime; }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Box box);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, int flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern bool TrackMouseEvent(ref TrackMouse track);
}
