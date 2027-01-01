using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using EasyFlix.Core.Models;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Infrastructure;

/// <summary>One row of posters. Its cards are kept and only get new titles, so scrolling builds nothing.</summary>
public sealed class PosterRow : Panel
{
    public static readonly DependencyProperty TitlesProperty = DependencyProperty.Register(
        nameof(Titles), typeof(IReadOnlyList<CatalogTitleSummary>), typeof(PosterRow),
        new PropertyMetadata(null, (d, _) => ((PosterRow)d).Fill()));

    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.RegisterAttached(
        "Columns", typeof(int), typeof(PosterRow),
        new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsArrange));

    public const double CardWidth = 168;

    // All cards are equally high, so a row that is still empty already has its size.
    private static double _cardHeight;
    private int _filled;

    // Rows out of sight that still need cards.
    private static readonly Queue<PosterRow> Waiting = [];
    private static bool _isFilling;

    public IReadOnlyList<CatalogTitleSummary>? Titles
    {
        get => (IReadOnlyList<CatalogTitleSummary>?)GetValue(TitlesProperty);
        set => SetValue(TitlesProperty, value);
    }

    public static int GetColumns(DependencyObject element) => (int)element.GetValue(ColumnsProperty);
    public static void SetColumns(DependencyObject element, int value) => element.SetValue(ColumnsProperty, value);

    protected override Size MeasureOverride(Size available)
    {
        var height = 0d;
        foreach (UIElement card in InternalChildren)
        {
            card.Measure(new Size(CardWidth, double.PositiveInfinity));
            height = Math.Max(height, card.DesiredSize.Height);
        }
        height = _cardHeight = Math.Max(height, _cardHeight);
        // Ask for little and use what the page gives. A row that asked for the full width would keep it when the window shrinks.
        return new Size(CardWidth, height);
    }

    protected override Size ArrangeOverride(Size size)
    {
        // Spare width goes into the gaps, so the right edge always lines up.
        var columns = GetColumns(this);
        var step = columns > 1 ? (size.Width - CardWidth) / (columns - 1) : 0;
        for (var i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Arrange(new Rect(i * step, 0, CardWidth, size.Height));
        return size;
    }

    private void Fill()
    {
        _filled = 0;
        if (!IsAway())
        {
            while (FillNext()) { }
            return;
        }

        foreach (UIElement card in InternalChildren) card.Visibility = Visibility.Hidden;
        if (!Waiting.Contains(this)) Waiting.Enqueue(this);
        FillWaiting();
    }

    /// <summary>A card takes up to half a frame, so there is never more than one between two frames.</summary>
    private static async void FillWaiting()
    {
        if (_isFilling) return;
        _isFilling = true;
        while (Waiting.TryPeek(out var row))
        {
            await Motion.NextFrame();
            await Dispatcher.Yield(DispatcherPriority.Background);
            if (row.FillNext()) row.UpdateLayout();
            else Waiting.Dequeue();
        }
        _isFilling = false;
    }

    /// <summary>Returns false when the row is complete.</summary>
    private bool FillNext()
    {
        var titles = Titles ?? [];
        if (_filled >= titles.Count)
        {
            for (var i = titles.Count; i < InternalChildren.Count; i++) InternalChildren[i].Visibility = Visibility.Collapsed;
            return false;
        }

        if (_filled == InternalChildren.Count)
            InternalChildren.Add(new ContentPresenter { ContentTemplate = (DataTemplate)FindResource("PosterCard") });
        var card = (ContentPresenter)InternalChildren[_filled];
        card.Content = titles[_filled++];
        card.Visibility = Visibility.Visible;
        return true;
    }

    private bool IsAway()
    {
        DependencyObject? parent = this;
        while (parent is not (null or VirtualizingStackPanel)) parent = VisualTreeHelper.GetParent(parent);
        return _cardHeight > 0 && parent is VirtualizingStackPanel list && DataContext is PosterRowItem item
            && PosterGrid.IsAway(item.Index, _cardHeight + Margin.Top + Margin.Bottom, list.VerticalOffset, list.ViewportHeight);
    }
}

public sealed class PosterRowItem : INotifyPropertyChanged
{
    public int Index { get; init; }

    public IReadOnlyList<CatalogTitleSummary> Titles
    {
        get;
        set
        {
            if (LibraryView.SameTitles(field, value)) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Titles)));
        }
    } = [];

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Changes rows in place, so the list keeps its scroll position and focus.</summary>
    public static void Update(ObservableCollection<PosterRowItem> rows, IReadOnlyList<CatalogTitleSummary> titles, int columns)
    {
        var wanted = PosterGrid.Rows(titles, columns);
        while (rows.Count > wanted.Count) rows.RemoveAt(rows.Count - 1);
        for (var i = 0; i < wanted.Count; i++)
        {
            if (i < rows.Count) rows[i].Titles = wanted[i];
            else rows.Add(new PosterRowItem { Index = i, Titles = wanted[i] });
        }
    }
}

/// <summary>A list of cards. Screen readers get the cards themselves, without a nameless item around each one.</summary>
public class CardList : ItemsControl
{
    protected override AutomationPeer OnCreateAutomationPeer() => new ListPeer(this);

    private sealed class ListPeer(CardList owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
        protected override string GetClassNameCore() => nameof(CardList);

        public override object GetPattern(PatternInterface pattern)
        {
            if (pattern != PatternInterface.Scroll || SmoothScroll.FindViewer(Owner) is not { } viewer) return base.GetPattern(pattern);
            var peer = CreatePeerForElement(viewer);
            peer.EventsSource = this;
            return peer.GetPattern(pattern);
        }
    }
}

/// <summary>Texts of a title card, for templates.</summary>
public sealed class SpokenName(Func<CatalogTitleSummary, string> text) : System.Windows.Data.IValueConverter
{
    public static readonly SpokenName Converter = new(title => CardText.Spoken(title));
    public static readonly SpokenName Caption = new(title => CardText.Caption(title));
    public static readonly SpokenName Taken = new(title => HomeVideo.TakenOn(title.DisplayTitle)?.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is CatalogTitleSummary title ? text(title) : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => System.Windows.Data.Binding.DoNothing;
}
