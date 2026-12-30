using System.Windows;
using System.Windows.Controls;

namespace EwrGui;

public sealed record EepromRow(int Number, string Address, string Before, string After, string Purpose, bool Changed);

/// <summary>Shows a saved EEPROM copy, or what changed between two. Works on files only: the printer is never touched.</summary>
public partial class EepromWindow : Window
{
    readonly string _database;
    List<EepromRow> _rows = [];
    readonly IReadOnlyList<EepromCopy> _copies;
    bool _ready;

    public EepromWindow(IReadOnlyList<EepromCopy> copies, EepromCopy first, string database)
    {
        _database = database;
        _copies = copies;
        InitializeComponent();
        CopyBox.ItemsSource = copies;
        CopyBox.SelectedItem = first;
        ListOthers();
    }

    void OnSource(object? sender, EventArgs e) => Theme.TitleBar(this);
    void OnCopy(object sender, SelectionChangedEventArgs e)
    {
        if (_ready) ListOthers();
    }

    void OnOther(object sender, SelectionChangedEventArgs e) => Compare();
    void OnFilter(object sender, RoutedEventArgs e) => Filter();
    void OnFind(object sender, TextChangedEventArgs e) => Filter();

    /// <summary>A copy is never offered for comparison with itself.</summary>
    void ListOthers()
    {
        var picked = OtherBox.SelectedItem as EepromCopy;
        _ready = false;
        OtherBox.ItemsSource = _copies.Where(c => !ReferenceEquals(c, CopyBox.SelectedItem)).Cast<object>().Prepend(Lang.T("ee.none")).ToList();
        OtherBox.SelectedItem = picked;
        if (OtherBox.SelectedIndex < 0) OtherBox.SelectedIndex = 0;
        _ready = true;
        Compare();
    }

    void Compare()
    {
        if (!_ready || CopyBox.SelectedItem is not EepromCopy copy) return;
        var other = OtherBox.SelectedItem as EepromCopy;
        // Whichever was picked first, the older copy is the "before".
        var (before, after) = other is null || copy.When <= other.When ? (copy, other) : (other, copy);

        var purposes = before.Purposes(_database);
        IEnumerable<int> addresses = after is null ? before.Values.Keys : before.Values.Keys.Union(after.Values.Keys).Order();
        _rows = addresses.Select(address =>
        {
            var old = before.Values.GetValueOrDefault(address);
            var now = after?.Values.GetValueOrDefault(address);
            return new EepromRow(address, $"0x{address:X4} ({address})", Show(old), after is null ? "" : Show(now),
                purposes.GetValueOrDefault(address, ""), old is not null && now is not null && old != now);
        }).ToList();

        Table.Columns[0].Header = Lang.T("ee.address");
        Table.Columns[1].Header = after is null ? Lang.T("col.value") : before.Date;
        Table.Columns[2].Header = after?.Date;
        Table.Columns[2].Visibility = after is null ? Visibility.Collapsed : Visibility.Visible;
        Table.Columns[3].Header = Lang.T("ee.purpose");
        ChangedBox.IsEnabled = after is not null;

        if (after is null)
            Summary.Text = Lang.T("ee.read", before.Read, before.Values.Count);
        else
        {
            var changed = _rows.Count(r => r.Changed);
            var skipped = _rows.Count(r => before.Values.GetValueOrDefault(r.Number) is null || after.Values.GetValueOrDefault(r.Number) is null);
            Summary.Text = (changed == 0 ? Lang.T("ee.same") : Lang.T("ee.differ", changed))
                + (skipped > 0 ? " " + Lang.T("ee.skipped", skipped) : "")
                + (before.Model != after.Model || before.Serial.Length > 0 && after.Serial.Length > 0 && before.Serial != after.Serial
                    ? "\n" + Lang.T("ee.others") : "");
        }
        Filter();
    }

    static string Show(int? value) => value is { } v ? $"0x{v:X2} ({v})" : Lang.T("unread");

    void Filter()
    {
        if (!_ready) return;
        var text = FindBox.Text.Trim();
        var number = EepromCopy.Number(text);
        var changedOnly = OtherBox.SelectedItem is EepromCopy && ChangedBox.IsChecked == true;
        Table.ItemsSource = _rows.Where(r => (!changedOnly || r.Changed)
            && (text.Length == 0 || (number is { } n ? r.Number == n : r.Purpose.Contains(text, StringComparison.CurrentCultureIgnoreCase)))).ToList();
    }
}
