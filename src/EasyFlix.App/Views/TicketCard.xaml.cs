using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EasyFlix.App.Infrastructure;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

/// <summary>A paper ticket in the colour of its poster. Large ones have a line to write on.</summary>
public partial class TicketCard : UserControl
{
    public static readonly DependencyProperty TicketProperty = DependencyProperty.Register(
        nameof(Ticket), typeof(Ticket), typeof(TicketCard), new PropertyMetadata(null, (d, _) => ((TicketCard)d).Show()));

    private double _notch = 9;

    public TicketCard()
    {
        InitializeComponent();
        NoteBox.MaxLength = TicketBook.LongestNote;
        Art.Settled += () =>
        {
            if (!SystemParameters.HighContrast && !Art.Failed) Paper.Background = new SolidColorBrush(Art.Paper);
            Settled?.Invoke();
        };
    }

    /// <summary>Raised when the poster and the colour of the paper are there.</summary>
    public event Action? Settled;

    public Ticket? Ticket { get => (Ticket?)GetValue(TicketProperty); set => SetValue(TicketProperty, value); }

    public void MakeLarge()
    {
        _notch = 13;
        Words.Margin = new Thickness(30, 22, 26, 18);
        (FilmTitle.Largest, FilmTitle.Smallest) = (62, 30);
        Date.FontSize = 14.5;
        Writing.Visibility = Visibility.Visible;
        Note.Visibility = Visibility.Collapsed;
        Show();
    }

    private void Show()
    {
        if (Ticket is not { } ticket) return;
        var large = Writing.Visibility == Visibility.Visible;
        FilmTitle.Title = ticket.Title;
        Date.Text = ticket.SeenUtc.LocalDateTime.ToString(large ? "dddd d MMMM yyyy, HH:mm" : "d MMMM yyyy", CultureInfo.InvariantCulture);
        Note.Text = NoteBox.Text = ticket.Note;
        Paper.SetResourceReference(BackgroundProperty, "Paper");
        Art.Path = ticket.ArtworkPath;
    }

    private void Paper_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var (width, height) = (e.NewSize.Width, e.NewSize.Height);
        var tear = Math.Round(width * 0.74);
        Geometry shape = new RectangleGeometry(new Rect(e.NewSize), 8, 8);
        foreach (var edge in new[] { 0, height })
            shape = Geometry.Combine(shape, new EllipseGeometry(new Point(tear, edge), _notch, _notch), GeometryCombineMode.Exclude, null);
        Paper.Clip = Outline.Data = shape;
        (Tear.Y1, Tear.Y2) = (_notch + 6, height - _notch - 4);
    }
}
