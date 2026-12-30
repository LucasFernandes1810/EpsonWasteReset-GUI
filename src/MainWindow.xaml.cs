using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace EwrGui;

/// <summary>A way to reach a printer, with the ewr arguments that select it. The label follows the language.</summary>
public sealed record Target(Func<string> Label, params string[] Args)
{
    public override string ToString() => Label();
}

public sealed record BackupRow(string Date, string Model, string Serial, string Target, string Name, string Path, bool IsDump = false);

public partial class MainWindow : Window
{
    static readonly Target UsbAuto = new(() => T("usb.auto"));

    Engine? _engine;
    CancellationTokenSource? _cancel;
    bool _busy, _writing, _switching, _databaseChecked;
    Task? _firstSearch;
    Action _status = () => { };
    Action _view = () => { };
    JsonObject? _info;
    Release? _newer;

    public MainWindow()
    {
        InitializeComponent();
        LanguageBox.SelectedIndex = Array.IndexOf(Lang.Codes, Lang.Code);
        ThemeBox.SelectedIndex = Math.Max(0, Array.IndexOf(Theme.Modes, App.Settings.Theme));
        ChannelBox.SelectedIndex = Experimental ? 1 : 0;
        SetHeaders();
        ShowView(() => AddText("first", "P"));
        SetStatus("s.starting");
    }

    static string T(string key) => Lang.T(key);
    static string T(string key, params object?[] args) => Lang.T(key, args);

    // ----------------------------------------------------- language and theme

    /// <summary>Kept as an action, so a language change can say the same thing again.</summary>
    void SetStatus(string key, params object?[] args)
    {
        _status = () => StatusText.Text = args.Length == 0 ? T(key) : T(key, args);
        _status();
    }

    void ShowView(Action draw)
    {
        _view = () => { StatusPanel.Children.Clear(); draw(); };
        _view();
    }

    void OnSource(object? sender, EventArgs e) => Theme.TitleBar(this);

    void OnLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _switching || LanguageBox.SelectedIndex < 0) return;
        var auto = ModelIsAuto;
        var model = ModelBox.Text;
        _switching = true;
        try
        {
            Lang.Use(Lang.Codes[LanguageBox.SelectedIndex]);
            App.Settings.Language = Lang.Code;
            App.Settings.Save();

            SetHeaders();
            // A closed ComboBox keeps the old text until its selection changes.
            foreach (var box in new[] { PatternBox, LevelBox, GroupBox, ThemeBox, ChannelBox, PrinterBox }) Reselect(box);
            ModelBox.ItemsSource = ModelBox.Items.Cast<string>().Skip(1).Prepend(T("auto")).ToList();
            if (auto) ModelBox.SelectedIndex = 0;
            else ModelBox.Text = model;
            if (_engine is not null) LoadBackups();
            RenderInfo();
            _view();
            _status();
            ShowUpdate();
        }
        finally { _switching = false; }
    }

    void ShowUpdate()
    {
        UpdateBar.Visibility = _newer is null ? Visibility.Collapsed : Visibility.Visible;
        if (_newer is not null) UpdateText.Text = _newer.IsInterface ? T(InterfaceText(_newer), _newer.Version, Updates.Interface)
            : T("update.text", _newer.Version, _engine!.Version) + (_newer.Url is null ? " " + T("update.manual") : "");
        UpdateButton.Visibility = _newer?.Url is null ? Visibility.Collapsed : Visibility.Visible;
        UpdateButton.Content = T(_newer is { IsReturn: true } ? "update.return.now" : "update.now");
    }

    static string InterfaceText(Release release) =>
        release.IsReturn ? "update.return" : release.IsExperimental ? "update.experimental" : "update.interface";

    static bool Experimental => App.Settings.Channel is { } channel ? channel == "experimental" : Updates.IsExperimental;

    async Task CheckUpdatesAsync()
    {
        var experimental = Experimental;
        // The interface first: its setup brings an engine along.
        var newer = await Updates.NewInterfaceAsync(experimental) ?? await Updates.NewEngineAsync(_engine!.Version);
        if (experimental != Experimental) return; // changed meanwhile: the later check answers
        _newer = newer;
        ShowUpdate();
    }

    async void OnChannel(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _switching || ChannelBox.SelectedIndex < 0) return;
        App.Settings.Channel = ChannelBox.SelectedIndex == 1 ? "experimental" : "stable";
        App.Settings.Save();
        _newer = null; // it belonged to the other channel
        ShowUpdate();
        SetStatus("stage.update");
        await CheckUpdatesAsync();
        if (!_busy) SetStatus(_newer is null ? "s.noupdate" : "s.update");
    }

    async void OnUpdate(object sender, RoutedEventArgs e)
    {
        if (_busy || _newer is not { Url: not null } release) return;
        if (release.IsInterface && !Dialog.Ask(this, T(release.IsReturn ? "update.return.q" : "update.q"),
            T("update.closing", release.Version) + (release.IsExperimental ? "\n\n" + T("update.risk") : ""),
            T(release.IsReturn ? "update.return.now" : "update.now"))) return;
        var cancel = Begin("s.updating", acts: false);
        string? problem;
        try
        {
            var progress = new Progress<double>(percent => { Bar.IsIndeterminate = percent >= 100; Bar.Maximum = 100; Bar.Value = percent; });
            problem = release.IsInterface ? await Updates.StartSetupAsync(release, progress, cancel)
                : await Updates.InstallEngineAsync(release, _engine!.Folder, progress, cancel);
        }
        finally { End(); }

        if (problem == "s.cancelled")
        {
            SetStatus(problem);
            return;
        }
        if (problem is not null)
        {
            SetStatus("s.failed");
            ShowError(T(problem) + "\n\n" + T("update.kept", release.IsInterface ? Updates.Interface : _engine!.Version));
            return;
        }
        if (release.IsInterface)
        {
            Application.Current.Shutdown();
            return;
        }
        _newer = null;
        ShowUpdate();
        _databaseChecked = false; // the release brought its own database, maybe an older one
        LoadModels();
        await SearchAsync(quiet: true); // also reads the new version for the title
        Dialog.Show(this, T("ready.title"), T("update.done", release.Version));
    }

    void OnUpdatePage(object sender, RoutedEventArgs e) => OpenFolder(_newer!.Page);

    void OnUpdateClose(object sender, RoutedEventArgs e)
    {
        _newer = null;
        ShowUpdate();
    }

    static void Reselect(ComboBox box)
    {
        var index = box.SelectedIndex;
        box.SelectedIndex = -1;
        box.Items.Refresh();
        box.SelectedIndex = index;
    }

    void OnTheme(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _switching || ThemeBox.SelectedIndex < 0) return;
        App.Settings.Theme = Theme.Modes[ThemeBox.SelectedIndex];
        App.Settings.Save();
        Theme.Use(App.Settings.Theme);
    }

    void SetHeaders()
    {
        string[] backups = ["col.date", "model", "col.serial", "col.type", "col.file"];
        for (var i = 0; i < backups.Length; i++) BackupGrid.Columns[i].Header = T(backups[i]);
        InfoGrid.Columns[0].Header = T("col.item");
        InfoGrid.Columns[1].Header = T("col.value");
        Title = $"EWR {_engine?.Version} - {T("app")} (EWR-GUI {Updates.Interface})".Replace("  ", " ");
    }

    // ---------------------------------------------------------------- setup

    async void OnLoaded(object sender, RoutedEventArgs e)
    {
        PrinterBox.ItemsSource = new[] { UsbAuto };
        PrinterBox.SelectedIndex = 0;
        ModelBox.ItemsSource = new[] { T("auto") };
        ModelBox.SelectedIndex = 0;

        var exe = Engine.Locate();
        if (exe is null)
        {
            ConnectionPanel.IsEnabled = Tabs.IsEnabled = false;
            SetStatus("s.noengine");
            ShowError(T("noengine"));
            return;
        }

        _engine = new Engine(exe);
        _engine.Log += line => Dispatcher.BeginInvoke(() => { LogBox.AppendText(line + Environment.NewLine); LogBox.ScrollToEnd(); });
        _engine.Progress += message => Dispatcher.BeginInvoke(() => ShowProgress(message));
        LoadModels();
        LoadBackups();
        // Reading the status may cut this search short, so its button stays available.
        _firstSearch = SearchAsync(quiet: true);
        if (_busy) StatusButton.IsEnabled = true;
        await _firstSearch;
        await CheckUpdatesAsync();
    }

    void LoadModels()
    {
        try
        {
            using var file = File.OpenRead(Path.Combine(_engine!.Folder, "database.json"));
            using var db = JsonDocument.Parse(file);
            var names = db.RootElement.GetProperty("models").EnumerateObject().Select(m => m.Name)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase);
            ModelBox.ItemsSource = new[] { T("auto") }.Concat(names).ToList();
            ModelBox.SelectedIndex = 0;
        }
        catch (Exception e) when (e is IOException or JsonException or KeyNotFoundException or InvalidOperationException or UnauthorizedAccessException)
        {
            LogBox.AppendText(T("log.models", e.Message) + Environment.NewLine);
        }
    }

    // -------------------------------------------------------------- running

    /// <summary>One engine run at a time. Only runs that do not act on the printer can be cancelled.</summary>
    async Task<EngineResult?> RunAsync(string statusKey, bool acts, IEnumerable<string> args)
    {
        if (_busy || _engine is null) return null;
        var cancel = Begin(statusKey, acts);
        try
        {
            var result = await _engine.RunAsync(args, cancel);
            // Let queued progress updates land before the final text.
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            SetStatus(result.Ok ? "s.done" : result.Code == "cancelled" ? "s.cancelled" : "s.failed");
            SetHeaders();
            return result;
        }
        finally { End(); }
    }

    CancellationToken Begin(string statusKey, bool acts)
    {
        _busy = true;
        _writing = acts;
        _cancel = new CancellationTokenSource();
        SetIdle(false);
        SetStatus(statusKey);
        Bar.IsIndeterminate = true;
        Bar.Visibility = Visibility.Visible;
        CancelButton.Visibility = acts ? Visibility.Collapsed : Visibility.Visible;
        return _cancel.Token;
    }

    void End()
    {
        _busy = _writing = false;
        _cancel?.Dispose();
        _cancel = null;
        Bar.Visibility = Visibility.Hidden;
        CancelButton.Visibility = Visibility.Collapsed;
        SetIdle(true);
    }

    void SetIdle(bool idle) =>
        ConnectionPanel.IsEnabled = StatusButton.IsEnabled = WasteButton.IsEnabled = InkButton.IsEnabled = MaintenancePanel.IsEnabled =
            BackupButtons.IsEnabled = InfoButton.IsEnabled = FatalButton.IsEnabled = ChannelBox.IsEnabled = UpdateBar.IsEnabled = idle;

    void ShowProgress(JsonObject message)
    {
        if (!_busy) return;
        if (Lang.Has("stage." + message.Str("stage"))) SetStatus("stage." + message.Str("stage"));
        if (message.Num("index") is { } index && message.Num("total") is > 0 and { } total)
        {
            Bar.IsIndeterminate = false;
            Bar.Maximum = total;
            Bar.Value = index;
        }
        else Bar.IsIndeterminate = true;
    }

    string[] TargetArgs() => (PrinterBox.SelectedItem as Target ?? UsbAuto).Args;

    IEnumerable<string> ReadArgs(params string[] command)
    {
        IEnumerable<string> args = command.Concat(TargetArgs());
        return ModelIsAuto ? args : args.Concat(["--model", ModelBox.Text.Trim()]);
    }

    bool ModelIsAuto => ModelBox.Text.Trim() is var text && (text.Length == 0 || text == T("auto"));

    void OnCancel(object sender, RoutedEventArgs e) => _cancel?.Cancel();

    void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_writing)
        {
            e.Cancel = true;
            Dialog.Show(this, T("busy.title"), T("busy.body"));
            return;
        }
        _cancel?.Cancel();
    }

    void ShowError(string text) => Dialog.Show(this, T("failed.title"), text);

    bool Failed(EngineResult result)
    {
        if (result.Ok) return false;
        if (result.Code != "cancelled") ShowError(Texts.Error(result));
        return true;
    }

    // ----------------------------------------------------------- connection

    async void OnSearch(object sender, RoutedEventArgs e) => await SearchAsync(quiet: false);

    async Task SearchAsync(bool quiet)
    {
        var result = await RunAsync("s.search", false, ["--list", "--no-update"]);
        if (result is null || result.Code == "cancelled") return;

        var usb = result.Data.Items("interfaces").ToList();
        var net = result.Data.Items("network_printers").ToList();
        var models = usb.Select(i => i.Str("model_match")).Where(m => m is not null).Distinct().ToList();
        var auto = models.Count > 0 ? UsbAuto with { Label = () => $"{T("usb.auto")}: {string.Join(", ", models)}" } : UsbAuto;

        var items = new List<Target> { auto };
        // --interface disables the engine's fallback, so it is offered only as an alternative.
        if (usb.Count > 1)
            items.AddRange(usb.Select(i => new Target(() => T("usb.n", i.Num("index"), i.Str("model_match") ?? T("unknown.model")),
                "--interface", $"{i.Num("index")}")));
        items.AddRange(net.Select(n => new Target(() => $"{T("net", n.Str("address"))}: {n.Str("model_match") ?? n.Str("reported_model") ?? "Epson"}",
            "--ip", n.Str("address")!)));

        PrinterBox.ItemsSource = items;
        PrinterBox.SelectedItem = usb.Count == 0 && net.Count == 1 ? items[^1] : auto;

        if (result.Ok)
            SetStatus("s.found", usb.Count, net.Count);
        else if (result.Code == "device_not_found" && quiet)
            SetStatus("s.notfound");
        else
            Failed(result);
    }

    void OnAddIp(object sender, RoutedEventArgs e)
    {
        if (!IPAddress.TryParse(IpBox.Text.Trim(), out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            ShowError(T("ip.bad"));
            return;
        }
        var target = new Target(() => T("net", ip), "--ip", ip.ToString());
        PrinterBox.ItemsSource = PrinterBox.Items.Cast<Target>().Where(t => !t.Args.SequenceEqual(target.Args)).Append(target).ToList();
        PrinterBox.SelectedItem = target;
    }

    // What is on screen belongs to the printer it was read from.
    void OnTargetChanged(object sender, SelectionChangedEventArgs e)
    {
        PageButton.IsEnabled = PrinterIp() is not null;
        if (!IsLoaded || _busy || _switching) return;
        ClearStatus("stale.target");
        _info = null;
        RenderInfo();
    }

    // --------------------------------------------------------------- status

    async void OnStatus(object sender, RoutedEventArgs e) => await StatusAsync();

    async Task StatusAsync()
    {
        // The search only reads, so it can be stopped at any point.
        var early = _firstSearch is { IsCompleted: false };
        if (early)
        {
            StatusButton.IsEnabled = false;
            _cancel?.Cancel();
            await _firstSearch!;
        }

        var result = await ReadStatusAsync();
        // Nothing was read over USB and the search had been cut short: the printer may be on the network.
        if (early && result is { Ok: false, Code: not "cancelled" })
        {
            await SearchAsync(quiet: true);
            if (TargetArgs().Length > 0) result = await ReadStatusAsync();
        }
        if (result is null) return;
        if (Failed(result)) ClearStatus("stale.failed");
        else ShowView(() => RenderStatus(result.Data));
    }

    /// <summary>Only the first reading looks for a newer database: the engine waits for the network before the printer.</summary>
    async Task<EngineResult?> ReadStatusAsync()
    {
        var update = UpdateBox.IsChecked == true && !_databaseChecked;
        var args = ReadArgs("--status");
        var result = await RunAsync("s.reading", false, update ? args : args.Append("--no-update"));
        if (update && result is { Code: not "cancelled" }) _databaseChecked = true;
        return result;
    }

    void ClearStatus(string key) => ShowView(() => AddText(key, "P"));

    void AddText(string text, string style) =>
        StatusPanel.Children.Add(new TextBlock { Text = T(text), Style = (Style)FindResource(style) });

    void AddGauge(string label, double? percent, string text, string brush)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        var bar = new ProgressBar
        {
            Height = 14, Maximum = 100, Value = Math.Clamp(percent ?? 0, 0, 100), BorderThickness = new Thickness(0),
        };
        bar.SetResourceReference(ForegroundProperty, brush);
        bar.SetResourceReference(BackgroundProperty, "Track");
        System.Windows.Automation.AutomationProperties.SetName(bar, $"{label}: {text}");
        var value = new TextBlock { Text = text, Margin = new Thickness(12, 0, 0, 0) };
        Grid.SetColumn(bar, 1);
        Grid.SetColumn(value, 2);
        grid.Children.Add(new TextBlock { Text = label });
        grid.Children.Add(bar);
        grid.Children.Add(value);
        StatusPanel.Children.Add(grid);
    }

    void RenderStatus(JsonObject data)
    {
        var printer = data["printer"];
        AddText($"Epson {data.Str("model")}", "H");
        AddText(DescribePrinter(printer), "P");

        AddText("pads.h", "H");
        var pads = data.Items("pads").ToList();
        foreach (var pad in pads)
        {
            var percent = pad.Num("percent");
            var color = percent >= 100 ? "Bad" : percent >= 80 ? "Warn" : "Good";
            AddGauge(Texts.Pad(pad.Str("kind"), pad.Str("name")), percent,
                percent is null ? T("pads.nolimit", pad.Num("used")) : T("pads.value", percent, pad.Num("used"), pad.Num("max")), color);
        }
        if (pads.Count == 0)
            AddText(data.Num("pads_total") > 0 ? "pads.silent"
                : "pads.none", "P");
        foreach (var pad in data.Items("reset_covers").Where(p => p["readable"]?.GetValue<bool>() == false))
            AddText(T("pads.covered", Texts.Pad(pad.Str("kind"), pad.Str("name"))), "P");

        var inks = printer.Items("inks").ToList();
        if (inks.Count == 0) return;
        AddText("inks.h", "H");
        foreach (var ink in inks)
        {
            var level = ink.Num("level");
            AddGauge(Texts.Color(ink.Str("color")), level, level is null ? T("ink.none", Texts.State(ink.Str("status"))) : $"{level}%",
                (ink.Str("color") ?? "").ToLowerInvariant() switch
                {
                    var c when c.Contains("black") => "C.black",
                    var c when c.Contains("cyan") => "C.cyan",
                    var c when c.Contains("magenta") => "C.magenta",
                    var c when c.Contains("yellow") => "C.yellow",
                    _ => "C.other",
                });
        }
    }

    static string DescribePrinter(JsonNode? printer)
    {
        if (printer is null) return T("p.none");
        var text = T("p.state", printer.Str("state") is { } state ? Texts.State(state) : T("none"));
        if (printer.Str("error") is { Length: > 0 } error) text += ". " + T("p.error", Texts.State(error));
        if (printer.Str("serial") is { Length: > 0 } serial) text += ". " + T("p.serial", serial);
        if (printer.Num("maintenance_box") is { } box) text += ". " + T("p.box", box);
        return text;
    }

    // ---------------------------------------------------------------- reset

    async void OnResetWaste(object sender, RoutedEventArgs e) => await ResetAsync(ink: false);
    async void OnResetInk(object sender, RoutedEventArgs e) => await ResetAsync(ink: true);

    async Task ResetAsync(bool ink)
    {
        string[] kind = ink ? ["--cartridge"] : [];
        var target = TargetArgs();

        // The confirmation shows a plan read from this printer a moment ago.
        var plan = await RunAsync("s.plan", false, ReadArgs(["--dry-run", "--no-update", .. kind]));
        if (plan is null || Failed(plan)) return;
        if (plan.Data.Str("model") is not { } model)
        {
            ShowError(T("r.nomodel"));
            return;
        }
        ShowView(() => RenderStatus(plan.Data));

        var body = new StringBuilder(T("r.head", model, PrinterBox.SelectedItem, DescribePrinter(plan.Data["printer"])) + "\n\n");
        if (ink)
            body.Append(T("r.ink") + "\n\n");
        else
        {
            foreach (var pad in plan.Data.Items("pads"))
                body.Append($"• {Texts.Pad(pad.Str("kind"), pad.Str("name"))}: {(pad.Num("percent") is { } p ? $"{p}%" : $"{pad.Num("used")}")}\n");
            body.Append("\n" + T("r.waste") + "\n\n");
        }
        if (plan.Data["planned_writes"] is JsonArray writes)
            body.Append(T("r.count", writes.Count) + " ");
        body.Append(T("r.tail"));

        if (!Dialog.Ask(this, T(ink ? "r.q.ink" : "r.q.waste"), body.ToString(), T("yes"), T("no")))
        {
            SetStatus("s.nothing");
            return;
        }

        // The confirmed model is named, so a different printer stops the run.
        var result = await RunAsync("s.resetting", true, [.. target, "--model", model, .. kind, "--yes", "--no-update"]);
        FinishWrite(result, T("r.done"));
    }

    void FinishWrite(EngineResult? result, string done)
    {
        if (result is null) return;
        LoadBackups();
        var backup = result.Data["backup"].Str("file");
        ClearStatus("stale.changed");
        if (!result.Ok)
        {
            ShowError(Texts.Error(result) + (backup is null ? "" : "\n\n" + T("backup.file", backup)));
            return;
        }

        var check = result.Data["verification"];
        var ran = check?["ran"]?.GetValue<bool>() ?? false;
        var unread = check.Num("unread") ?? 0;
        if (result.Data["writes"].Num("total") == 0)
            done = T("r.same");
        else if (!ran || unread > 0)
            done = T("r.partial");
        Dialog.Show(this, T("ready.title"), $"{done}\n\n{T("r.power")}"
            + (backup is null ? "" : "\n\n" + T("backup.file", backup)));
    }

    // ---------------------------------------------------------- maintenance

    async void OnNozzle(object sender, RoutedEventArgs e)
    {
        var pattern = (ComboBoxItem)PatternBox.SelectedItem;
        string[] command = pattern.Tag is string variant ? ["--nozzle-check", variant] : ["--nozzle-check"];
        await MaintainAsync(T("nozzle.q"), T("nozzle.body", pattern.Content, T(pattern.Tag is null ? "nozzle.p" : "nozzle.alt")),
            T("nozzle.ok"), null, command);
    }

    async void OnClean(object sender, RoutedEventArgs e)
    {
        var level = (ComboBoxItem)LevelBox.SelectedItem;
        var group = (ComboBoxItem)GroupBox.SelectedItem;
        await MaintainAsync(T("clean.q"), T("clean.body", level.Content, group.Content),
            T("clean.ok"), null, "--head-clean", (string)level.Tag, "--clean-group", (string)group.Tag);
    }

    async void OnPowerClean(object sender, RoutedEventArgs e) =>
        await MaintainAsync(T("charge.q"), T("charge.body"), T("yes"), T("no"), "--power-clean");

    async Task MaintainAsync(string title, string body, string action, string? decline, params string[] command)
    {
        if (!Dialog.Ask(this, title, T("maint.body", PrinterBox.SelectedItem, ModelBox.Text, body), action, decline)) return;
        var result = await RunAsync("s.working", true, ReadArgs(command).Concat(["--yes", "--no-update"]));
        if (result is null) return;
        ClearStatus("stale.changed");
        if (Failed(result)) return;
        Dialog.Show(this, T("ready.title"), T("maint.done"));
    }

    // -------------------------------------------------------------- backups

    void LoadBackups()
    {
        var rows = new List<(DateTimeOffset When, BackupRow Row)>();
        string[] folders = [Path.Combine(_engine!.Folder, "backups"),
            Path.Combine(Settings.Folder, "backups")];
        foreach (var file in folders.Where(Directory.Exists).SelectMany(f => Directory.EnumerateFiles(f, "*.json")))
        {
            try
            {
                var backup = JsonNode.Parse(File.ReadAllText(file));
                if (backup.Str("format") != "ewr-backup") continue;
                DateTimeOffset.TryParse(backup.Str("created"), out var when);
                rows.Add((when, new BackupRow(when.LocalDateTime.ToString("g", Lang.Culture), backup.Str("model") ?? "", backup!["printer"].Str("serial") ?? "",
                    backup.Str("target") switch { var t when Lang.Has("target." + t) => T("target." + t), var t => t ?? "" },
                    Path.GetFileName(file), file)));
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
            {
                LogBox.AppendText(T("backup.skipped", file, e.Message) + Environment.NewLine);
            }
        }
        foreach (var file in Directory.EnumerateFiles(_engine.Folder, "ewr_dump_*.txt"))
        {
            try
            {
                rows.Add(ReadDump(file));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                LogBox.AppendText(T("backup.skipped", file, e.Message) + Environment.NewLine);
            }
        }
        BackupGrid.ItemsSource = rows.OrderByDescending(r => r.When).Select(r => r.Row).ToList();
    }

    static (DateTimeOffset, BackupRow) ReadDump(string file)
    {
        var copy = EepromCopy.Load(file);
        return (copy.When, new BackupRow(copy.Date, copy.Model, copy.Serial, T(copy.Partial ? "target.partial" : "target.dump"),
            Path.GetFileName(file), file, IsDump: true));
    }

    /// <summary>Opens the selected EEPROM copy, or the newest one.</summary>
    void OnView(object sender, RoutedEventArgs e)
    {
        List<EepromCopy> copies;
        try
        {
            copies = Directory.EnumerateFiles(_engine!.Folder, "ewr_dump_*.txt").Select(EepromCopy.Load)
                .Where(c => c.Values.Count > 0).OrderByDescending(c => c.When).ToList();
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException)
        {
            ShowError(x.Message);
            return;
        }
        if (copies.Count == 0)
        {
            ShowError(T("ee.empty"));
            return;
        }
        var first = copies.FirstOrDefault(c => c.Path == (BackupGrid.SelectedItem as BackupRow)?.Path) ?? copies[0];
        new EepromWindow(copies, first, Path.Combine(_engine.Folder, "database.json")) { Owner = this }.ShowDialog();
    }

    async void OnDump(object sender, RoutedEventArgs e)
    {
        if (TargetArgs().Contains("--ip"))
        {
            ShowError(T("dump.usb"));
            return;
        }
        var result = await RunAsync("s.dump", false, ReadArgs("--dump", "--full", "--no-update"));
        if (result is null) return;
        LoadBackups();
        if (Failed(result)) return;
        Dialog.Show(this, T("ready.title"), T("dump.done", result.Data.Num("answered"), Path.Combine(_engine!.Folder, result.Data.Str("file") ?? "")));
    }

    void OnRefreshBackups(object sender, RoutedEventArgs e) => LoadBackups();

    async void OnRestore(object sender, RoutedEventArgs e)
    {
        if (BackupGrid.SelectedItem is not BackupRow row)
        {
            ShowError(T("backup.pick"));
            return;
        }
        string[] args = ["--restore", row.Path, .. TargetArgs(), "--no-update"];
        var plan = await RunAsync("s.checkbackup", false, args.Append("--dry-run"));
        if (plan is null || Failed(plan)) return;

        var body = T("backup.body", row.Model, row.Serial.Length > 0 ? row.Serial : T("none"), row.Date, PrinterBox.SelectedItem);
        if (row.IsDump) body += "\n\n" + T("dump.restore");
        if (!Dialog.Ask(this, T("backup.q"), body, T("backup.ok")))
        {
            SetStatus("s.nothing");
            return;
        }
        FinishWrite(await RunAsync("s.restoring", true, args.Append("--yes")), T("backup.done"));
    }

    void OnOpenBackups(object sender, RoutedEventArgs e)
    {
        var folder = BackupGrid.SelectedItem is BackupRow row ? Path.GetDirectoryName(row.Path)! : Path.Combine(_engine!.Folder, "backups");
        OpenFolder(Directory.Exists(folder) ? folder : _engine!.Folder);
    }

    // ---------------------------------------------------------- information

    async void OnInfo(object sender, RoutedEventArgs e) => await ReadInfoAsync();

    async void OnFatal(object sender, RoutedEventArgs e)
    {
        // Always read again: an error may have happened since the last reading.
        if (await ReadInfoAsync() && _info is { } data)
            new FatalWindow(new FatalErrors(data, InfoSource(data))) { Owner = this }.ShowDialog();
    }

    InfoBytes InfoSource(JsonObject info) => new(Path.Combine(_engine!.Folder, "database.json"), info.Str("model") ?? "");

    async Task<bool> ReadInfoAsync()
    {
        var result = await RunAsync("s.reading", false, ReadArgs("--info", "--no-update"));
        if (result is null) return false;
        _info = result.Ok ? result.Data : null;
        if (_info is not null) InfoSource(_info).Fix(_info);
        RenderInfo();
        return !Failed(result);
    }

    /// <summary>The address of the selected network printer; null over USB, which has no web page to open.</summary>
    IPAddress? PrinterIp() =>
        TargetArgs() is ["--ip", var address] && IPAddress.TryParse(address, out var ip) ? ip : null;

    void OnPrinterPage(object sender, RoutedEventArgs e)
    {
        if (PrinterIp() is { } ip) OpenFolder($"http://{ip}/");
    }

    void RenderInfo()
    {
        InfoGrid.ItemsSource = null;
        if (_info is not { } data) return;
        var rows = new List<KeyValuePair<string, string>>
        {
            new(T("model"), data.Str("model") ?? T("none")),
            new(T("info.serial"), data.Str("serial") ?? T("none")),
            new("Firmware", data.Str("firmware") ?? T("none")),
        };
        rows.AddRange(data.Items("counters").Select(c => KeyValuePair.Create(Texts.Counter(c.Str("key")), c.Num("value")?.ToString("N0", Lang.Culture) ?? T("unread"))));
        if (data.Items("fatal_errors").ToList() is { Count: > 0 } fatal)
            rows.Add(new(T("info.fatal"), fatal.Count(f => f.Num("code") is > 0).ToString(Lang.Culture)));
        InfoGrid.ItemsSource = rows;
    }

    // ------------------------------------------------------------------ log

    void OnCopyLog(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(LogBox.Text.Length > 0 ? LogBox.Text : " "); }
        catch (System.Runtime.InteropServices.COMException) { ShowError(T("log.clipboard")); }
    }

    void OnOpenFolder(object sender, RoutedEventArgs e) => OpenFolder(_engine!.Folder);

    void OnProjectPage(object sender, RoutedEventArgs e) => OpenFolder("https://github.com/LucasFernandes1810/EpsonWasteReset-GUI");

    static void OpenFolder(string folder) => Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })?.Dispose();
}
