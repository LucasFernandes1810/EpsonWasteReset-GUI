using System.Windows;

namespace EwrGui;

/// <summary>Shows the fatal errors already read from the printer; it does not talk to it.</summary>
public partial class FatalWindow : Window
{
    public FatalWindow(FatalErrors errors)
    {
        InitializeComponent();
        string[] headers = ["fatal.kind", "fatal.slot", "fatal.code", "fatal.meaning"];
        for (var i = 0; i < headers.Length; i++) Table.Columns[i].Header = Lang.T(headers[i]);
        Table.ItemsSource = errors.Rows;
        Table.Visibility = errors.Rows.Count > 0 ? Visibility.Visible : Visibility.Hidden;
        Summary.Text = !errors.Known ? Lang.T("fatal.nowhere")
            : errors.Rows.Count == 0 ? Lang.T("fatal.none", errors.Model)
            : Lang.T("fatal.p", errors.Model);
        Note.Text = errors.Likely ? Lang.T("fatal.likely", errors.Model) : "";
    }

    void OnSource(object? sender, EventArgs e) => Theme.TitleBar(this);
}
