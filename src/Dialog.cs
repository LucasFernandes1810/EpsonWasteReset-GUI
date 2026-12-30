using System.Windows;
using System.Windows.Controls;

namespace EwrGui;

/// <summary>A themed message, or a question whose safe answer is the default and which can ask for a typed word.</summary>
public sealed class Dialog : Window
{
    Dialog(string title, string body, string? action, string? word, string? decline)
    {
        Title = title;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "Panel");
        SetResourceReference(ForegroundProperty, "Ink");
        SourceInitialized += (_, _) => Theme.TitleBar(this);
        FontSize = 13;

        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new ScrollViewer
        {
            MaxHeight = 420, Margin = new Thickness(0, 12, 0, 16), VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock { Text = body, TextWrapping = TextWrapping.Wrap, LineHeight = 20 },
        });

        var ok = new Button { Content = action, Style = (Style)Application.Current.FindResource("DangerButton"), IsEnabled = word is null, Margin = new Thickness(0) };
        ok.Click += (_, _) => DialogResult = true;
        var no = new Button { Content = decline ?? Lang.T(action is null ? "ok" : "cancel"), IsCancel = true, IsDefault = true };

        if (word is not null)
        {
            panel.Children.Add(new TextBlock { Text = Lang.T("type", word), Margin = new Thickness(0, 0, 0, 5) });
            var box = new TextBox { Padding = new Thickness(5), Margin = new Thickness(0, 0, 0, 16) };
            System.Windows.Automation.AutomationProperties.SetName(box, Lang.T("type.name"));
            box.TextChanged += (_, _) => ok.IsEnabled = string.Equals(box.Text.Trim(), word, StringComparison.CurrentCultureIgnoreCase);
            panel.Children.Add(box);
        }

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(no);
        if (action is not null) buttons.Children.Add(ok);
        panel.Children.Add(buttons);
        Content = panel;
    }

    public static bool Ask(Window owner, string title, string body, string action, string? word = null, string? decline = null) =>
        new Dialog(title, body, action, word, decline) { Owner = owner }.ShowDialog() == true;

    public static void Show(Window owner, string title, string body) =>
        new Dialog(title, body, null, null, null) { Owner = owner }.ShowDialog();
}
