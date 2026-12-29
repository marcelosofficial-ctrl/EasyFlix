using System.Windows;
using System.Windows.Automation;

namespace EasyFlix.App;

/// <summary>The one confirmation window. Everything else is a page or a short message.</summary>
public partial class AppDialog : Window
{
    private AppDialog(Window? owner, string title, string body, string verb)
    {
        InitializeComponent();
        Title = title;
        Question.Text = title;
        Explanation.Text = body;
        Yes.Content = verb;
        AutomationProperties.SetHelpText(this, body);
        if (owner is { IsLoaded: true }) Owner = owner;
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }

    /// <summary>Asks before something happens. With <paramref name="careful"/> the Enter key means Cancel.</summary>
    public static bool Ask(Window? owner, string title, string body, string verb, bool careful = false)
    {
        var dialog = new AppDialog(owner, title, body, verb);
        var first = careful ? dialog.No : dialog.Yes;
        first.IsDefault = true;
        dialog.Loaded += (_, _) => first.Focus();
        return dialog.ShowDialog() == true;
    }

    public static void Tell(Window? owner, string title, string body)
    {
        var dialog = new AppDialog(owner, title, body, "OK");
        dialog.No.Visibility = Visibility.Collapsed;
        dialog.Yes.IsDefault = dialog.Yes.IsCancel = true;
        dialog.Loaded += (_, _) => dialog.Yes.Focus();
        dialog.ShowDialog();
    }

    private void Yes_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
