using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using EasyFlix.App.Infrastructure;
using EasyFlix.Core.Services;

namespace EasyFlix.App.Views;

/// <summary>Tickets pinned to a wall, each a little crooked. They straighten under the pointer.</summary>
public sealed class TicketRack : Panel
{
    public static readonly DependencyProperty TicketsProperty = DependencyProperty.Register(
        nameof(Tickets), typeof(IReadOnlyList<Ticket>), typeof(TicketRack), new PropertyMetadata(null, (d, _) => ((TicketRack)d).Fill()));

    private static readonly double[] Turns = [-1.3, 0.9, -0.5, 1.2, -0.8, 0.6, -1, 1.1, -0.4];
    private const double TicketHeight = 158, Gap = 26, RowGap = 22, LeastWidth = 262;

    public IReadOnlyList<Ticket>? Tickets { get => (IReadOnlyList<Ticket>?)GetValue(TicketsProperty); set => SetValue(TicketsProperty, value); }

    private void Fill()
    {
        InternalChildren.Clear();
        var place = 0;
        foreach (var ticket in Tickets ?? [])
        {
            var (turn, delay) = (Turns[place % Turns.Length], place * 50);
            place++;
            var card = new TicketCard { Ticket = ticket, Height = TicketHeight };
            var button = new Button { Style = (Style)FindResource("PictureButton"), Content = card, Tag = ticket };
            AutomationProperties.SetName(button, string.Join(", ", new[]
            {
                "Ticket", ticket.Title, ticket.SeenUtc.LocalDateTime.ToString("d MMMM yyyy", CultureInfo.InvariantCulture), ticket.Note
            }.Where(part => part.Length > 0)));
            var pose = new Pose(button);
            pose.Set(turn: turn);
            button.MouseEnter += (_, _) => pose.To(y: Motion.On ? -6 : 0, ms: 220);
            button.MouseLeave += (_, _) => pose.To(turn: turn, ms: 220);
            // Dealt onto the wall as soon as poster and paper are there.
            button.Opacity = 0;
            card.Settled += Arrive;
            InternalChildren.Add(button);

            void Arrive()
            {
                card.Settled -= Arrive;
                if (Motion.On) pose.Set(y: 34, turn: turn * 3);
                pose.To(turn: turn, delay: delay);
                Motion.Play(button, OpacityProperty, 1, 400, delay);
            }
        }
    }

    protected override Size MeasureOverride(Size room)
    {
        var (columns, width) = Fit(room.Width);
        foreach (UIElement ticket in InternalChildren) ticket.Measure(new Size(width, TicketHeight));
        var rows = (InternalChildren.Count + columns - 1) / columns;
        return new Size(0, Math.Max(0, rows * (TicketHeight + RowGap) - RowGap) + 8);
    }

    protected override Size ArrangeOverride(Size size)
    {
        var (columns, width) = Fit(size.Width);
        for (var i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Arrange(new Rect(i % columns * (width + Gap), 4 + i / columns * (TicketHeight + RowGap), width, TicketHeight));
        return size;
    }

    private static (int Columns, double Width) Fit(double room)
    {
        if (double.IsInfinity(room)) return (1, LeastWidth);
        var columns = Math.Clamp((int)((room + Gap) / (LeastWidth + Gap)), 1, 3);
        return (columns, Math.Min(360, (room - (columns - 1) * Gap) / columns));
    }
}
