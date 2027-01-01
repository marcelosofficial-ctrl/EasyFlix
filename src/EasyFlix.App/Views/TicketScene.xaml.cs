using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EasyFlix.App.Infrastructure;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

/// <summary>One ticket up close: fresh out of the printer after a film, or taken from the wall to write on.</summary>
public partial class TicketScene : UserControl
{
    private readonly BrowseWindow _shell;
    private readonly TicketBook _book;
    private readonly Ticket _ticket;
    private readonly bool _isFresh;
    private bool _closed;

    public TicketScene(BrowseWindow shell, TicketBook book, Ticket ticket, bool isFresh)
    {
        InitializeComponent();
        (_shell, _book, _ticket, _isFresh) = (shell, book, ticket, isFresh);
        Card.Ticket = ticket;
        Card.MakeLarge();
        Slot.Visibility = isFresh ? Visibility.Visible : Visibility.Hidden;
        Keep.Content = isFresh ? "Keep the ticket" : "Done";
        Details.Visibility = !isFresh && ticket.TitleId is not null ? Visibility.Visible : Visibility.Collapsed;
        Remove.Visibility = isFresh ? Visibility.Collapsed : Visibility.Visible;
        Loaded += async (_, _) => await ArriveAsync();
    }

    private async Task ArriveAsync()
    {
        var (card, buttons) = (new Pose(Card), new Pose(Buttons));
        if (Motion.On)
        {
            card.Set(y: _isFresh ? -237 : 24, size: _isFresh ? 1 : 0.94);
            buttons.Set(y: 14);
            Window.ClipToBounds = _isFresh;
        }
        foreach (var part in new UIElement[] { Ground, Slot, Buttons }) Motion.Set(part, OpacityProperty, 0);
        if (!_isFresh) Motion.Set(Card, OpacityProperty, 0);
        Card.NoteBox.Focus();
        Card.NoteBox.CaretIndex = Card.NoteBox.Text.Length;
        await Motion.Drawn();

        Motion.Play(Ground, OpacityProperty, 1, _isFresh ? 500 : 260);
        Motion.Play(Slot, OpacityProperty, 1, 300);
        Motion.Play(Card, OpacityProperty, 1, 260);
        // A printer pulls at an even pace, unlike everything else here.
        if (_isFresh) card.To(ms: 1300, delay: 300, curve: Printer);
        else card.To(ms: 420);
        buttons.To(ms: 500, delay: _isFresh ? 1400 : 60);
        Motion.Play(Buttons, OpacityProperty, 1, 400, _isFresh ? 1400 : 60);
    }

    private static readonly System.Windows.Media.Animation.KeySpline Printer = new(0.3, 0.7, 0.2, 1);

    /// <summary>Saves what was written, however the ticket is put away.</summary>
    public async Task CloseAsync()
    {
        if (_closed) return;
        _closed = true;
        IsHitTestVisible = false;
        var note = Card.NoteBox.Text;
        _shell.CloseScene(this);
        if (note == _ticket.Note) return;
        try
        {
            await _book.WriteAsync(_ticket.Id, note);
            _shell.TicketsChanged();
        }
        catch (Exception ex)
        {
            _shell.Say("The note could not be saved. " + ex.Message);
        }
    }

    private async void Ground_Click(object sender, MouseButtonEventArgs e) => await CloseAsync();

    private async void Keep_Click(object sender, RoutedEventArgs e)
    {
        await CloseAsync();
        if (_isFresh) _shell.ShowPage(AppPage.History);
    }

    private async void Details_Click(object sender, RoutedEventArgs e)
    {
        await CloseAsync();
        _shell.OpenTicketTitle(_ticket);
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (_closed) return;
        _closed = true;
        _shell.CloseScene(this);
        try
        {
            await _book.RemoveAsync(_ticket.Id);
            _shell.TicketsChanged();
            _shell.Say($"The ticket for {_ticket.Title} was removed.", "Undo", async () =>
            {
                try
                {
                    await _book.BringBackAsync(_ticket);
                    _shell.TicketsChanged();
                }
                catch (Exception ex) { _shell.Say("It could not be brought back. " + ex.Message); }
            });
        }
        catch (Exception ex)
        {
            _shell.Say("The ticket could not be removed. " + ex.Message);
        }
    }
}
