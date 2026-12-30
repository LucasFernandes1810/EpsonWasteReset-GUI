using System.Windows;
using System.Windows.Controls;

namespace EwrGui;

/// <summary>A themed message, or a question whose safe answer is the default.</summary>
public sealed class Dialog : Window
{
    Dialog(string title, string body, string? action, string? decline)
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

        var ok = new Button { Content = action, Style = (Style)Application.Current.FindResource("DangerButton"), Margin = new Thickness(0) };
        ok.Click += (_, _) => DialogResult = true;
        var no = new Button { Content = decline ?? Lang.T(action is null ? "ok" : "cancel"), IsCancel = true, IsDefault = true };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(no);
        if (action is not null) buttons.Children.Add(ok);
        panel.Children.Add(buttons);
        Content = panel;
    }

    public static bool Ask(Window owner, string title, string body, string action, string? decline = null) =>
        new Dialog(title, body, action, decline) { Owner = owner }.ShowDialog() == true;

    public static void Show(Window owner, string title, string body) =>
        new Dialog(title, body, null, null) { Owner = owner }.ShowDialog();
}
