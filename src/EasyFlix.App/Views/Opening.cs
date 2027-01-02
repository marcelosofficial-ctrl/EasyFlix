using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using EasyFlix.Core.Brand;

namespace EasyFlix.App.Views;

/// <summary>What the window and its opening tell each other. Each of them runs on a thread of its own.</summary>
public sealed class OpeningCue
{
    private volatile bool _libraryIsDrawn;
    private volatile bool _skipped;

    /// <summary>Windows is set to no animations or to high contrast, or the PC has no graphics card: one picture, no dive.</summary>
    public bool StandsStill { get; init; }

    /// <summary>The library is on the screen behind the opening, so the way to it may open.</summary>
    public bool LibraryIsDrawn { get => _libraryIsDrawn; set => _libraryIsDrawn = value; }

    /// <summary>Someone pressed a key or the mouse.</summary>
    public bool Skipped { get => _skipped; set => _skipped = value; }

    /// <summary>The library can be seen. Raised on the thread of the opening, like <see cref="Ended"/>.</summary>
    public Action? LibraryIsSeen { get; init; }

    public Action? Ended { get; init; }
}

/// <summary>
/// The opening, drawn picture by picture over the library. Nothing waits for it: it stays on its first scene until the
/// library is there, and then opens the way to it.
/// </summary>
public sealed class Opening : FrameworkElement
{
    private const double SkipMs = 120;
    private const double StillFrom = OpeningScript.DiveAt - 60;

    private readonly OpeningCue _cue;
    private readonly OpeningPicture _picture = new();
    private readonly DrawingVisual _visual = new();
    private readonly Stopwatch _clock = new();
    private bool _begun;
    private bool _practised;
    private double? _left;
    private double? _skipped;

    public Opening(OpeningCue cue)
    {
        _cue = cue;
        AddVisualChild(_visual);
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;

    protected override Size ArrangeOverride(Size size)
    {
        if (_cue.StandsStill)
        {
            using var to = _visual.RenderOpen();
            _picture.DrawStill(to, size);
        }
        else if (!_begun) CompositionTarget.Rendering += Next;
        _begun = true;
        return size;
    }

    private void Next(object? sender, EventArgs e)
    {
        // The first picture takes longest, and the clock starts with it.
        var ms = _clock.Elapsed.TotalMilliseconds;
        if (_cue.LibraryIsDrawn && _left is null && _skipped is null)
        {
            if (_cue.Skipped) _skipped = ms;
            else if (ms >= OpeningScript.DiveAt) _left = ms;
            if (_left is not null || _skipped is not null) _cue.LibraryIsSeen?.Invoke();
        }
        else if (_cue.Skipped && _left is not null) _skipped ??= ms;

        if (ms >= _left + OpeningScript.DiveMs || ms >= _skipped + SkipMs)
        {
            CompositionTarget.Rendering -= Next;
            using (_visual.RenderOpen()) { }
            _cue.Ended?.Invoke();
            return;
        }

        using (var to = _visual.RenderOpen())
        {
            if (_skipped is { } since) to.PushOpacity(1 - (ms - since) / SkipMs);
            _picture.Draw(to, RenderSize, ms, _left);
        }
        _clock.Start();
        if (!_practised && ms > StillFrom) Practise();
    }

    /// <summary>
    /// The first picture of the way in takes longer than the others, because its code has never run. That happens
    /// here, where nothing moves that could stutter.
    /// </summary>
    private void Practise()
    {
        _practised = true;
        using var nowhere = new DrawingVisual().RenderOpen();
        for (var dive = 10.0; dive < OpeningScript.DiveMs; dive += 50) _picture.Draw(nowhere, RenderSize, StillFrom + dive, StillFrom);
    }
}
