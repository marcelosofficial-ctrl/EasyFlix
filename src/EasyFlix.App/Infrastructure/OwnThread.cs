using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using System.Windows.Threading;

namespace EasyFlix.App.Infrastructure;

/// <summary>Shows something that moves from a thread of its own, so it stays smooth while the window is busy.</summary>
public sealed class OwnThread : FrameworkElement
{
    private readonly HostVisual _host = new();
    private volatile FrameworkElement? _content;
    private volatile bool _stopped;
    private bool _started;
    private Size _size;

    public OwnThread()
    {
        AddVisualChild(_host);
        Loaded += (_, _) =>
        {
            if (_started) return;
            _started = true;
            var thread = new Thread(Run) { IsBackground = true, Name = "Moving picture" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start((Content, VisualTreeHelper.GetDpi(this)));
        };
        Unloaded += (_, _) =>
        {
            // Moved to another place in the window, and not gone.
            if (PresentationSource.FromVisual(this) is not null) return;
            _stopped = true;
            _content?.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        };
    }

    /// <summary>Makes what to show, on the other thread. It cannot be clicked, and it starts to move when it gets its size.</summary>
    public required Func<FrameworkElement> Content { get; init; }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _host;
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    protected override Size ArrangeOverride(Size size)
    {
        _size = size;
        _content?.Dispatcher.BeginInvoke(Fit);
        return size;
    }

    private void Run(object? start)
    {
        var (make, dpi) = ((Func<FrameworkElement>, DpiScale))start!;
        using var target = new VisualTarget(_host);
        var content = make();
        VisualTreeHelper.SetRootDpi(content, dpi);
        target.RootVisual = content;
        _content = content;
        if (_stopped) return;
        Fit();
        Dispatcher.Run();
    }

    private void Fit()
    {
        _content!.Measure(_size);
        _content.Arrange(new Rect(_size));
    }
}
