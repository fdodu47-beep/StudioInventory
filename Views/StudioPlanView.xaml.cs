using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Studio-Plan (ab 1.30.0 mit Anschlüssen je Gerät): Belegung von Patchbay, Mischpult, Audio-Interface und MIDI-Router.
/// Jede Verbindung führt von einem Ausgang zu einem Eingang (Gerät · Anschluss) und wird sofort gespeichert; dieselben
/// Kabel erscheinen im Geräte-Editor beider Geräte. Dazu MIDI-Kanäle und die Verbindungssuche „Wo hängt …?“.
/// </summary>
public partial class StudioPlanView : UserControl
{
    private const string TabMidi = "#midi";
    private const string TabConnections = "#connections";

    private static string _lastTab;          // beim Wiederöffnen dieselbe Ansicht zeigen
    private string _tab;
    private StudioGraph _g;
    private List<DeviceChoice> _choices = new();

    // Bearbeitung
    private Device _current;
    private readonly HashSet<DevicePort> _dirty = new();
    private readonly List<(Device Device, TextBox Box, string Original)> _midiEdits = new();
    private ContentControl _overviewHost;
    private TextBlock _summary;
    private bool _loading;

    public StudioPlanView()
    {
        InitializeComponent();
        LoadData();
        var hubs = Hubs().ToList();
        _tab = _lastTab != null && (_lastTab.StartsWith("#") || hubs.Any(d => d.Id.ToString() == _lastTab))
            ? _lastTab
            : hubs.FirstOrDefault()?.Id.ToString() ?? TabMidi;
        BuildTabs();
        ShowTab();
    }

    private void LoadData()
    {
        _g = StudioGraph.Load();
        _choices = new List<DeviceChoice> { new() { Id = null, Name = "–" } };
        _choices.AddRange(_g.PlanDevices().Select(d => new DeviceChoice
        {
            Id = d.Id,
            Name = d.Category == Catalog.EurorackCategory ? "Eurorack: " + d.Name : d.Name
        }));
    }

    private IEnumerable<Device> Hubs() => _g.Devices.Values.Where(d => !string.IsNullOrEmpty(d.RoutingRole))
        .OrderBy(d => Array.IndexOf(RoutingRoles.All, d.RoutingRole)).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase);

    // ------------------------------------------------------------ Reiter

    private void BuildTabs()
    {
        Tabs.Children.Clear();
        foreach (var d in Hubs())
            Tabs.Children.Add(TabButton(d.Id.ToString(), RoutingRoles.Glyph(d.RoutingRole), d.Name, d.RoutingRole));
        Tabs.Children.Add(TabButton(TabRacks, "\uE945", "Racks & Strom", null));
        Tabs.Children.Add(TabButton(TabMidi, "", "MIDI-Kanäle", null));
        Tabs.Children.Add(TabButton(TabConnections, "", "Wo hängt …?", null));
    }

    private Button TabButton(string key, string glyph, string text, string sub)
    {
        var b = new Button
        {
            Style = (Style)FindResource(key == _tab ? "PrimaryButton" : "SecondaryButton"),
            Tag = glyph,
            Content = sub == null ? text : $"{text}  ·  {Loc.T(sub)}",
            Margin = new Thickness(0, 0, 10, 10),
        };
        if (sub != null) Loc.SetSkip(b, true);
        b.Click += (_, _) =>
        {
            if (_tab == key) return;
            SaveIfDirty();
            _tab = key;
            BuildTabs();
            ShowTab();
        };
        return b;
    }

    private void ShowTab()
    {
        _lastTab = _tab;
        Body.Children.Clear();
        _current = null;
        _dirty.Clear();
        _midiEdits.Clear();
        PdfButton.Visibility = _tab == TabConnections ? Visibility.Collapsed : Visibility.Visible;

        if (_tab == TabMidi) { ShowMidi(); return; }
        if (_tab == TabRacks) { ShowRacks(); return; }
        if (_tab == TabConnections) { ShowConnections(); return; }
        if (long.TryParse(_tab, out var id) && _g.Devices.TryGetValue(id, out var dev) && !string.IsNullOrEmpty(dev.RoutingRole)) { ShowRouting(dev); return; }

        Body.Children.Add(Card(new TextBlock
        {
            Text = "Noch kein Gerät im Studio-Plan. Mit „Gerät hinzufügen …“ eine Patchbay, ein Mischpult, das Audio-Interface oder einen MIDI-Router aufnehmen.",
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap
        }));
    }

    /// <summary>Ansicht neu aufbauen und die Scroll-Position behalten.</summary>
    private void Rerender()
    {
        var off = Scroller.VerticalOffset;
        LoadData();
        ShowTab();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Scroller.ScrollToVerticalOffset(off)));
    }

    // ------------------------------------------------------------ Patchbay / Mischpult / Interface / MIDI-Router

    private void ShowRouting(Device dev)
    {
        _current = dev;

        var head = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        _summary = new TextBlock { Style = (Style)FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center };
        Loc.SetSkip(_summary, true);
        _summary.Text = Summary(dev);
        head.Children.Add(_summary);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(Link("", "Anzahl ändern / entfernen …", (_, _) => EditSetup(dev)));
        actions.Children.Add(Link("", "Gerät öffnen", (_, _) => { SaveIfDirty(); MainWindow.Instance.OpenDevice(dev.Id); }));
        head.Children.Add(actions);
        Body.Children.Add(head);

        _overviewHost = new ContentControl();
        Body.Children.Add(_overviewHost);
        RefreshOverview();

        if (dev.RoutingRole == RoutingRoles.Patchbay)
        {
            var panel = new StackPanel();
            panel.Children.Add(SectionHeader("Belegung der Punkte", ""));
            panel.Children.Add(Muted("Oben steckt die Quelle (ein Ausgang), unten das Ziel (ein Eingang). Änderungen werden sofort gespeichert."));
            panel.Children.Add(HeaderRow(true, "Oben: Quelle (Gerät · Ausgang)", "Unten: Ziel (Gerät · Eingang)", "Modus"));
            var tops = _g.PortsOf(dev.Id, PortKinds.AudioIn).ToList();
            foreach (var top in tops)
            {
                var bottom = _g.PortsOf(dev.Id, PortKinds.AudioOut).FirstOrDefault(p => p.Number == top.Number);
                panel.Children.Add(PatchRow(top, bottom));
            }
            Body.Children.Add(Card(panel));
        }
        else
        {
            foreach (var (kind, title, other, signal) in Sections(dev))
            {
                var list = _g.PortsOf(dev.Id, kind).ToList();
                if (list.Count == 0) continue;
                var panel = new StackPanel();
                panel.Children.Add(SectionHeader(title, ""));
                panel.Children.Add(HeaderRow(false, other, "", signal));
                foreach (var p in list) panel.Children.Add(PortRow(p));
                Body.Children.Add(Card(panel));
            }
            Body.Children.Add(Muted("Änderungen werden sofort gespeichert.", new Thickness(4, 12, 0, 0)));
        }
    }

    private IEnumerable<(string Kind, string Title, string Other, string Signal)> Sections(Device dev)
    {
        var main = dev.RoutingRole switch
        {
            RoutingRoles.Mixer => new[]
            {
                (PortKinds.AudioIn, "Eingangskanäle", "Quelle (Gerät · Ausgang)", "Signal"),
                (PortKinds.AudioOut, "Ausgänge", "Ziel (Gerät · Eingang)", "Art"),
            },
            RoutingRoles.MidiRouter => new[]
            {
                (PortKinds.MidiIn, "MIDI-Eingänge", "Quelle (Gerät · MIDI Out)", "Buchse"),
                (PortKinds.MidiOut, "MIDI-Ausgänge", "Ziel (Gerät · MIDI In)", "Buchse"),
            },
            RoutingRoles.UsbHub => new[]
            {
                (PortKinds.UsbHost, "USB-Ports", "Angeschlossenes Gerät (USB)", "Buchse"),
                (PortKinds.UsbDevice, "Upstream (zum Rechner)", "Rechner / übergeordneter Hub", "Buchse"),
            },
            _ => new[]
            {
                (PortKinds.AudioIn, "Eingänge", "Quelle (Gerät · Ausgang)", "Signal"),
                (PortKinds.AudioOut, "Ausgänge", "Ziel (Gerät · Eingang)", "Art"),
            }
        };
        foreach (var s in main) yield return s;
        // weitere eigene Anschlüsse (z. B. MIDI am Mischpult)
        foreach (var k in PortKinds.All.Where(k => main.All(m => m.Item1 != k)))
            yield return (k, PortKinds.Title(k), PortKinds.IsUsb(k) ? "Verbunden mit (Gerät · USB)" : PortKinds.IsOut(k) ? "Ziel (Gerät · Eingang)" : "Quelle (Gerät · Ausgang)",
                PortKinds.IsMidi(k) || PortKinds.IsUsb(k) ? "Buchse" : "Signal");
    }

    private string Summary(Device dev)
    {
        var name = string.IsNullOrWhiteSpace(dev.Manufacturer) || dev.Name.StartsWith(dev.Manufacturer, StringComparison.OrdinalIgnoreCase) ? dev.Name : dev.Manufacturer + " " + dev.Name;
        string count;
        if (dev.RoutingRole == RoutingRoles.Patchbay)
        {
            var tops = _g.PortsOf(dev.Id, PortKinds.AudioIn).ToList();
            int used = tops.Count(t => _g.CableAt(t) != null || _g.CableAt(_g.PortsOf(dev.Id, PortKinds.AudioOut).FirstOrDefault(b => b.Number == t.Number)) != null);
            count = Loc.F("{0} Punkte (je oben Eingang, unten Ausgang), davon {1} belegt", tops.Count, used);
        }
        else
        {
            var ports = _g.PortsOf(dev.Id).ToList();
            count = Loc.F("{0} Anschlüsse, davon {1} verbunden", ports.Count, ports.Count(p => _g.CableAt(p) != null));
        }
        return $"{Loc.T(dev.RoutingRole)}  ·  {name}  ·  {count}" + (dev.IsWishlist ? "  ·  " + Loc.T("(Wishlist – Planung)") : "");
    }

    private static readonly double[] PatchCols = { 48, 1.0, 1.35, 1.0, 1.35, 1.0, 1.1, 1.2 };
    private static readonly double[] PortCols = { 64, 1.1, 1.6, 1.2, 1.0, 1.5 };

    private static Grid ColumnsGrid(double[] widths)
    {
        var g = new Grid();
        foreach (var w in widths)
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w > 10 ? new GridLength(w) : new GridLength(w, GridUnitType.Star) });
        return g;
    }

    private Grid HeaderRow(bool patch, string first, string second, string mode)
    {
        var g = ColumnsGrid(patch ? PatchCols : PortCols);
        g.Margin = new Thickness(0, 4, 0, 6);
        void Add(int col, string text, int span = 1)
        {
            var t = new TextBlock { Text = text, Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(col == 0 ? 6 : 0, 0, 0, 0) };
            Grid.SetColumn(t, col);
            Grid.SetColumnSpan(t, span);
            g.Children.Add(t);
        }
        Add(0, "Nr.");
        Add(1, "Bezeichnung");
        Add(2, first, 2);
        if (patch) { Add(4, second, 2); Add(6, mode); Add(7, "Notiz"); }
        else { Add(4, mode); Add(5, "Notiz"); }
        return g;
    }

    // ---- Zeilen

    private StackPanel PatchRow(DevicePort top, DevicePort bottom)
    {
        var outer = new StackPanel();
        outer.Children.Add(new Border { Height = 1, Background = (Brush)FindResource("DividerBrush") });
        var g = ColumnsGrid(PatchCols);
        g.Margin = new Thickness(0, 6, 0, 6);
        g.Children.Add(new TextBlock { Text = top.Number.ToString(), FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });

        var label = Box(top.Name, "Bezeichnung", 1, g);
        label.TextChanged += (_, _) =>
        {
            top.Name = label.Text.Trim(); _dirty.Add(top);
            if (bottom != null) { bottom.Name = top.Name; _dirty.Add(bottom); }
        };
        label.LostFocus += (_, _) => FlushText();

        AddEndpoint(g, top, 2, null);
        if (bottom != null) AddEndpoint(g, bottom, 4, null);

        var mode = new ComboBox { Height = 34, Margin = new Thickness(0, 0, 8, 0), ItemsSource = RoutingRoles.PatchModes, SelectedItem = RoutingRoles.PatchModes.Contains(top.Mode) ? top.Mode : null };
        Grid.SetColumn(mode, 6);
        g.Children.Add(mode);
        mode.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            top.Mode = mode.SelectedItem as string ?? "";
            App.Db.UpdatePort(top);
            _g = StudioGraph.Load();
            RefreshOverview();
        };

        var notes = Box(top.Notes, "Notiz", 7, g, 0);
        notes.TextChanged += (_, _) => { top.Notes = notes.Text.Trim(); _dirty.Add(top); };
        notes.LostFocus += (_, _) => FlushText();
        outer.Children.Add(g);
        return outer;
    }

    private StackPanel PortRow(DevicePort p)
    {
        var outer = new StackPanel();
        outer.Children.Add(new Border { Height = 1, Background = (Brush)FindResource("DividerBrush") });
        var g = ColumnsGrid(PortCols);
        g.Margin = new Thickness(0, 6, 0, 6);
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var nr = new TextBlock { Text = _g.PortLabel(p, false), FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        Loc.SetSkip(nr, true);
        g.Children.Add(nr);

        var label = Box(p.Name, "Bezeichnung", 1, g);
        label.TextChanged += (_, _) => { p.Name = label.Text.Trim(); _dirty.Add(p); };
        label.LostFocus += (_, _) => FlushText();

        var path = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        path.SetResourceReference(TextBlock.ForegroundProperty, "AccentSoftBrush");
        Loc.SetSkip(path, true);
        Grid.SetRow(path, 1);
        Grid.SetColumn(path, 2);
        Grid.SetColumnSpan(path, 4);
        g.Children.Add(path);
        AddEndpoint(g, p, 2, path);

        var signals = PortKinds.Signals(p.Kind).ToList();
        if (!string.IsNullOrWhiteSpace(p.Signal) && !signals.Contains(p.Signal)) signals.Insert(0, p.Signal);
        var sig = new ComboBox { Height = 34, Margin = new Thickness(0, 0, 8, 0), ItemsSource = signals, SelectedItem = string.IsNullOrWhiteSpace(p.Signal) ? null : p.Signal };
        Grid.SetColumn(sig, 4);
        g.Children.Add(sig);
        sig.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            p.Signal = sig.SelectedItem as string ?? "";
            App.Db.UpdatePort(p);
        };

        var notes = Box(p.Notes, PortKinds.IsMidi(p.Kind) ? "Route / Kanäle / Filter" : "Notiz", 5, g, 0);
        notes.TextChanged += (_, _) => { p.Notes = notes.Text.Trim(); _dirty.Add(p); };
        notes.LostFocus += (_, _) => FlushText();
        outer.Children.Add(g);
        return outer;
    }

    private TextBox Box(string text, string hint, int col, Grid g, double right = 8)
    {
        var b = new TextBox { Text = text ?? "", Height = 34, Tag = hint, Margin = new Thickness(0, 0, right, 0) };
        Grid.SetColumn(b, col);
        g.Children.Add(b);
        return b;
    }

    /// <summary>Gerät- und Anschlussauswahl für das andere Ende des Kabels an <paramref name="own"/>.</summary>
    private void AddEndpoint(Grid g, DevicePort own, int col, TextBlock path)
    {
        var wanted = PortKinds.Counterpart(own.Kind);
        var devBox = new ComboBox { Height = 34, Margin = new Thickness(0, 0, 6, 0), ItemsSource = _choices.Where(c => c.Id != own.DeviceId).ToList() };
        var portBox = new ComboBox { Height = 34, Margin = new Thickness(0, 0, 10, 0) };
        Loc.SetSkip(devBox, true);
        Loc.SetSkip(portBox, true);
        Grid.SetColumn(devBox, col);
        Grid.SetColumn(portBox, col + 1);
        g.Children.Add(devBox);
        g.Children.Add(portBox);

        void FillPorts(long? keep)
        {
            var dev = (devBox.SelectedItem as DeviceChoice)?.Id;
            var list = dev is long id ? _g.ChoicesFor(id, wanted, own.Id) : new List<PortChoice>();
            portBox.ItemsSource = list;
            portBox.SelectedItem = keep is long k ? list.FirstOrDefault(c => c.Id == k) : null;
        }
        void UpdatePath()
        {
            if (path == null) return;
            var chain = PortKinds.IsOut(own.Kind) ? _g.Downstream(own) : _g.Upstream(own);
            path.Text = chain.Count > 1 ? StudioGraph.Arrow(chain.Skip(1).ToList(), PortKinds.IsOut(own.Kind)) : "";
            path.Visibility = path.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        _loading = true;
        var peer = _g.Peer(own);
        devBox.SelectedItem = ((List<DeviceChoice>)devBox.ItemsSource).FirstOrDefault(c => c.Id == peer?.DeviceId)
                              ?? (peer != null ? AddMissingChoice(devBox, peer.DeviceId) : ((List<DeviceChoice>)devBox.ItemsSource)[0]);
        FillPorts(peer?.Id);
        UpdatePath();
        _loading = false;

        devBox.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            _loading = true;
            try
            {
                if (devBox.SelectedItem is not DeviceChoice { Id: long id })
                {
                    App.Db.Disconnect(own.Id);
                    FillPorts(null);
                    AfterChange(false);
                    UpdatePath();
                    return;
                }
                FillPorts(null);
                var list = (List<PortChoice>)portBox.ItemsSource;
                var pick = list.FirstOrDefault(c => c.Id != null && c.Free);
                if (pick == null && list.All(c => c.CreatesNew))
                {
                    // Gerät hat noch keinen passenden Anschluss: einen anlegen
                    var np = new DevicePort { DeviceId = id, Kind = wanted, Number = 1, Name = PortKinds.DefaultName(wanted, 1) };
                    App.Db.AddPort(np);
                    _g = StudioGraph.Load();
                    FillPorts(np.Id);
                    pick = ((List<PortChoice>)portBox.ItemsSource).FirstOrDefault(c => c.Id == np.Id);
                }
                if (pick?.Id is long pid)
                {
                    portBox.SelectedItem = pick;
                    Plug(own, pid);
                    AfterChange(false);
                }
                else App.Db.Disconnect(own.Id);
                UpdatePath();
            }
            finally { _loading = false; }
        };
        portBox.DropDownOpened += (_, _) =>
        {
            _loading = true;
            try { FillPorts((portBox.SelectedItem as PortChoice)?.Id); }
            finally { _loading = false; }
        };
        portBox.SelectionChanged += (_, _) =>
        {
            if (_loading || portBox.SelectedItem is not PortChoice choice) return;
            _loading = true;
            try
            {
                if (choice.CreatesNew)
                {
                    var devId = (devBox.SelectedItem as DeviceChoice)?.Id;
                    if (devId is not long id) return;
                    int next = _g.PortsOf(id, wanted).Select(x => x.Number).DefaultIfEmpty(0).Max() + 1;
                    var name = TextPrompt.Ask(Window.GetWindow(this), "Neuer Anschluss",
                        Loc.F("Bezeichnung des neuen Anschlusses an „{0}“:", _g.DeviceName(id)), PortKinds.DefaultName(wanted, next));
                    if (string.IsNullOrWhiteSpace(name)) { FillPorts(_g.Peer(own)?.Id); return; }
                    var np = new DevicePort { DeviceId = id, Kind = wanted, Number = next, Name = name.Trim() };
                    App.Db.AddPort(np);
                    _g = StudioGraph.Load();
                    FillPorts(np.Id);
                    Plug(own, np.Id);
                    AfterChange(false);
                }
                else if (choice.Id is long pid)
                {
                    Plug(own, pid);
                    AfterChange(!choice.Free);
                }
                UpdatePath();
            }
            finally { _loading = false; }
        };
    }

    private DeviceChoice AddMissingChoice(ComboBox box, long deviceId)
    {
        // verbundenes Gerät, das sonst nicht im Studio-Plan erscheint (z. B. ausgeblendet)
        var c = new DeviceChoice { Id = deviceId, Name = _g.DeviceName(deviceId) };
        var list = ((List<DeviceChoice>)box.ItemsSource).ToList();
        list.Add(c);
        box.ItemsSource = list;
        return c;
    }

    private void Plug(DevicePort own, long otherId)
    {
        if (PortKinds.IsOut(own.Kind)) App.Db.Connect(own.Id, otherId);
        else App.Db.Connect(otherId, own.Id);
    }

    /// <summary>Nach einer Änderung an Kabeln: Übersicht aktualisieren; wurde umgesteckt, die ganze Ansicht neu aufbauen.</summary>
    private void AfterChange(bool replugged)
    {
        FlushText();
        if (replugged)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Rerender));
            return;
        }
        _g = StudioGraph.Load();
        RefreshOverview();
    }

    private void FlushText()
    {
        foreach (var p in _dirty) App.Db.UpdatePort(p);
        if (_dirty.Count > 0) { _dirty.Clear(); _g = StudioGraph.Load(); RefreshOverview(); }
    }

    // ---- Übersicht (Frontansicht)

    private void RefreshOverview()
    {
        if (_current == null || _overviewHost == null) return;
        _overviewHost.Content = OverviewCard(_current);
        if (_summary != null) _summary.Text = Summary(_current);
    }

    private Border OverviewCard(Device dev)
    {
        var panel = new StackPanel();
        panel.Children.Add(SectionHeader("Übersicht", RoutingRoles.Glyph(dev.RoutingRole)));

        if (dev.RoutingRole == RoutingRoles.Patchbay)
        {
            var tops = _g.PortsOf(dev.Id, PortKinds.AudioIn).ToList();
            var bottoms = _g.PortsOf(dev.Id, PortKinds.AudioOut).ToDictionary(p => p.Number, p => p);
            int perBand = Math.Min(24, Math.Max(1, tops.Count));
            for (int start = 0; start < tops.Count; start += perBand)
            {
                var band = tops.Skip(start).Take(perBand).ToList();
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
                for (int i = 0; i < perBand; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                for (int i = 0; i < 3; i++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                AddRowLabel(grid, 1, "Oben", "Eingänge ←");
                AddRowLabel(grid, 2, "Unten", "Ausgänge →");
                for (int i = 0; i < band.Count; i++)
                {
                    var top = band[i];
                    bottoms.TryGetValue(top.Number, out var bottom);
                    var brush = ModeBrush(top.Mode);
                    var num = new TextBlock { Text = top.Number.ToString(), FontSize = 11.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 3),
                        Foreground = _g.CableAt(top) != null || _g.CableAt(bottom) != null ? brush : Brushes2.Grey };
                    Grid.SetColumn(num, i + 1);
                    grid.Children.Add(num);
                    var c1 = PatchCell(top, brush, true);
                    Grid.SetRow(c1, 1); Grid.SetColumn(c1, i + 1);
                    grid.Children.Add(c1);
                    if (bottom != null)
                    {
                        var c2 = PatchCell(bottom, brush, false);
                        Grid.SetRow(c2, 2); Grid.SetColumn(c2, i + 1);
                        grid.Children.Add(c2);
                    }
                }
                panel.Children.Add(new Border
                {
                    Background = (Brush)FindResource("ImageBgBrush"), BorderBrush = (Brush)FindResource("CardBorderBrush"),
                    BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 8, 6, 6),
                    Margin = new Thickness(0, 0, 0, 8), Child = grid
                });
            }
            var legend = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            foreach (var m in RoutingRoles.PatchModes) legend.Children.Add(LegendItem(ModeBrush(m), m));
            panel.Children.Add(legend);
        }
        else
        {
            foreach (var (kind, title, _, _) in Sections(dev))
            {
                var list = _g.PortsOf(dev.Id, kind).ToList();
                if (list.Count == 0) continue;
                panel.Children.Add(new TextBlock { Text = title, Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 6, 0, 6) });
                var wrap = new WrapPanel();
                foreach (var s in list) wrap.Children.Add(StripCell(s));
                panel.Children.Add(wrap);
            }
        }
        return Card(panel);
    }

    private void AddRowLabel(Grid grid, int row, string title, string sub)
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 6, 0) };
        sp.Children.Add(new TextBlock { Text = title, FontSize = 12.5, FontWeight = FontWeights.SemiBold });
        sp.Children.Add(new TextBlock { Text = sub, FontSize = 10.5, Foreground = (Brush)FindResource("TextMutedBrush") });
        Grid.SetRow(sp, row);
        grid.Children.Add(sp);
    }

    private static Brush ModeBrush(string mode) => mode switch
    {
        "Normalisiert" => Brushes2.Info,
        "Halb-normalisiert" => Brushes2.Accent,
        "Durchgeschleift (Thru)" => Brushes2.Warning,
        "Getrennt" => Brushes2.Grey,
        _ => Brushes2.Grey
    };

    private Border PatchCell(DevicePort p, Brush modeBrush, bool top)
    {
        var peer = _g.Peer(p);
        bool used = peer != null;
        var sp = new StackPanel();
        var t1 = new TextBlock { Text = used ? _g.DeviceName(peer.DeviceId, true) : "", FontSize = 10, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        var t2 = new TextBlock { Text = used ? _g.PortLabel(peer, false) : "", FontSize = 10, Foreground = (Brush)FindResource("TextMutedBrush"), TextTrimming = TextTrimming.CharacterEllipsis };
        Loc.SetSkip(sp, true);
        sp.Children.Add(t1);
        sp.Children.Add(t2);
        var what = top ? Loc.F("Punkt {0} oben", p.Number) : Loc.F("Punkt {0} unten", p.Number);
        var tip = what + (string.IsNullOrWhiteSpace(p.Name) ? "" : $" „{p.Name}“") + "\n"
                  + (used ? (top ? "← " : "→ ") + _g.FullLabel(peer) : Loc.T("frei"));
        if (top && !string.IsNullOrWhiteSpace(p.Mode)) tip += "\n" + Loc.T(p.Mode);
        return new Border
        {
            Margin = new Thickness(2), Padding = new Thickness(4, 3, 3, 4), MinHeight = 40, CornerRadius = new CornerRadius(5),
            BorderThickness = new Thickness(1), BorderBrush = used ? modeBrush : (Brush)FindResource("CardBorderBrush"),
            Background = (Brush)FindResource("InputBrush"), ToolTip = tip, Child = sp
        };
    }

    private Border StripCell(DevicePort p)
    {
        bool isOut = PortKinds.IsOut(p.Kind);
        var chain = isOut ? _g.Downstream(p, true) : _g.Upstream(p, true);
        var peer = _g.Peer(p);
        bool used = peer != null;
        var sp = new StackPanel();
        Loc.SetSkip(sp, true);
        sp.Children.Add(new TextBlock { Text = _g.PortLabel(p, false), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = used ? Brushes2.Accent : Brushes2.Grey });
        sp.Children.Add(new TextBlock { Text = p.Name, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 4) });
        sp.Children.Add(new TextBlock
        {
            Text = used ? (isOut ? "→ " : "← ") + _g.FullLabel(peer, true) : Loc.T("frei"),
            FontSize = 11, TextWrapping = TextWrapping.Wrap, MaxHeight = 30, Foreground = (Brush)FindResource("TextBrush")
        });
        if (chain.Count > 1)
            sp.Children.Add(new TextBlock { Text = StudioGraph.Arrow(chain.Skip(1).ToList(), isOut), FontSize = 10.5, TextWrapping = TextWrapping.Wrap, MaxHeight = 28, Foreground = (Brush)FindResource("TextMutedBrush"), Margin = new Thickness(0, 2, 0, 0) });
        if (!string.IsNullOrWhiteSpace(p.Signal))
            sp.Children.Add(new TextBlock { Text = Loc.T(p.Signal), FontSize = 10.5, Foreground = Brushes2.Grey, Margin = new Thickness(0, 3, 0, 0) });
        var tip = _g.PortLabel(p) + "\n" + (used ? (isOut ? "→ " : "← ") + string.Join(isOut ? " → " : " ← ", isOut ? _g.Downstream(p) : _g.Upstream(p)) : Loc.T("frei"))
                  + (string.IsNullOrWhiteSpace(p.Notes) ? "" : "\n" + p.Notes);
        return new Border
        {
            Width = 150, MinHeight = 96, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(9, 7, 9, 7), CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1), BorderBrush = used ? Brushes2.Accent : (Brush)FindResource("CardBorderBrush"),
            Background = (Brush)FindResource("InputBrush"), ToolTip = tip, Child = sp
        };
    }

    // ---- Speichern

    /// <summary>Offene Texteingaben sichern (beim Reiterwechsel oder Verlassen der Seite). Kabel werden sofort gespeichert.</summary>
    public void SaveIfDirty(bool force = false)
    {
        FocusHelper.ClearFocusSafe(this);
        foreach (var p in _dirty) App.Db.UpdatePort(p);
        _dirty.Clear();
        foreach (var (d, box, original) in _midiEdits)
        {
            var v = box.Text.Trim();
            if (v != original) App.Db.SetMidiChannel(d.Id, v);
        }
    }

    private void EditSetup(Device dev)
    {
        SaveIfDirty();
        var w = new RoutingSetupWindow(dev) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        Refresh(w.Removed ? null : dev.Id.ToString());
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        SaveIfDirty();
        var w = new RoutingSetupWindow { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Refresh(w.DeviceId.ToString());
    }

    private void Refresh(string tab)
    {
        LoadData();
        _tab = tab ?? Hubs().FirstOrDefault()?.Id.ToString() ?? TabMidi;
        BuildTabs();
        ShowTab();
    }

    // ------------------------------------------------------------ MIDI-Kanäle

    /// <summary>„1“, „1-4“, „1, 3, 10“, „alle“/„omni“ → Kanäle 1–16.</summary>
    public static HashSet<int> ParseChannels(string text)
    {
        var set = new HashSet<int>();
        var t = (text ?? "").Trim().ToLowerInvariant();
        if (t.Length == 0) return set;
        if (t.Contains("alle") || t.Contains("omni") || t.Contains("all")) { for (int i = 1; i <= 16; i++) set.Add(i); return set; }
        foreach (var part in t.Split(new[] { ',', ';', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var p = part.Replace('–', '-');
            var range = p.Split('-');
            if (range.Length == 2 && int.TryParse(range[0], out var a) && int.TryParse(range[1], out var b))
                for (int i = Math.Max(1, Math.Min(a, b)); i <= Math.Min(16, Math.Max(a, b)); i++) set.Add(i);
            else if (int.TryParse(p, out var n) && n is >= 1 and <= 16) set.Add(n);
        }
        return set;
    }

    private static bool IsMidiCandidate(Device d)
    {
        if (d.IsWishlist || d.Status == Catalog.StatusSold) return false;
        if (MaintenanceKinds.IsStringInstrument(d)) return false;
        var c = (d.Category ?? "").ToLowerInvariant();
        return !(c.Contains("kabel") || c.Contains("kopfhörer") || c.Contains("zubehör") || c.Contains("lautsprecher") || c.Contains("monitor"));
    }

    private void ShowMidi()
    {
        var withChannel = _g.Devices.Values.Where(d => !string.IsNullOrWhiteSpace(d.MidiChannel)).ToList();
        var map = Enumerable.Range(1, 16).ToDictionary(i => i, _ => new List<Device>());
        foreach (var d in withChannel)
            foreach (var ch in ParseChannels(d.MidiChannel)) map[ch].Add(d);

        // Übersicht 1–16
        var over = new StackPanel();
        over.Children.Add(SectionHeader("Belegung der MIDI-Kanäle", ""));
        var grid = new UniformGrid { Columns = 8 };
        for (int ch = 1; ch <= 16; ch++)
        {
            var list = map[ch];
            var brush = list.Count > 1 ? Brushes2.Warning : list.Count == 1 ? Brushes2.Accent : (Brush)FindResource("CardBorderBrush");
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Kanal " + ch, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = list.Count > 0 ? brush : Brushes2.Grey });
            sp.Children.Add(new TextBlock
            {
                Text = list.Count == 0 ? "frei" : string.Join("\n", list.Select(d => d.Name)),
                FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
                Foreground = list.Count == 0 ? (Brush)FindResource("TextMutedBrush") : (Brush)FindResource("TextBrush")
            });
            if (list.Count > 1)
                sp.Children.Add(new TextBlock { Text = "mehrfach belegt", FontSize = 10.5, Foreground = Brushes2.Warning, Margin = new Thickness(0, 3, 0, 0) });
            grid.Children.Add(new Border
            {
                Margin = new Thickness(3), Padding = new Thickness(9, 7, 9, 8), MinHeight = 78, CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1), BorderBrush = brush, Background = (Brush)FindResource("InputBrush"), Child = sp
            });
        }
        over.Children.Add(grid);
        over.Children.Add(new TextBlock
        {
            Text = "Mehrfachbelegung kann gewollt sein (z. B. Layer). Orange markiert sie nur zur Kontrolle.",
            Style = (Style)FindResource("Muted"), FontSize = 12.5, Margin = new Thickness(3, 8, 0, 0)
        });
        Body.Children.Add(Card(over));

        // Bearbeitung
        var edit = new StackPanel();
        edit.Children.Add(SectionHeader("Empfangskanal je Gerät", ""));
        edit.Children.Add(new TextBlock
        {
            Text = "Eingabe z. B. „1“, „10“, „1-4“, „1, 3“ oder „alle“. Leer = kein MIDI-Empfang bzw. nicht erfasst.",
            Style = (Style)FindResource("Muted"), Margin = new Thickness(0, 0, 0, 10), TextWrapping = TextWrapping.Wrap
        });
        var midiDevices = _g.Ports.Where(p => PortKinds.IsMidi(p.Kind)).Select(p => p.DeviceId).ToHashSet();
        var candidates = _g.Devices.Values.Where(d => (IsMidiCandidate(d) && d.PlanVisible) || midiDevices.Contains(d.Id) || !string.IsNullOrWhiteSpace(d.MidiChannel))
            .OrderBy(d => d.Category == Catalog.EurorackCategory).ThenBy(d => d.Category).ThenBy(d => d.Name).ToList();
        foreach (var d in candidates)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            var name = new TextBlock { Text = d.Name, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            var cat = new TextBlock { Text = d.Category, Foreground = (Brush)FindResource("TextMutedBrush"), VerticalAlignment = VerticalAlignment.Center };
            var box = new TextBox { Text = d.MidiChannel, Height = 34, Tag = "Kanal" };
            Grid.SetColumn(cat, 1);
            Grid.SetColumn(box, 2);
            row.Children.Add(name);
            row.Children.Add(cat);
            row.Children.Add(box);
            edit.Children.Add(row);
            _midiEdits.Add((d, box, d.MidiChannel ?? ""));
        }
        var save = new Button { Style = (Style)FindResource("PrimaryButton"), Tag = "", Content = "MIDI-Kanäle speichern", HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        save.Click += (_, _) => { SaveIfDirty(); LoadData(); ShowTab(); Toast.Show("MIDI-Kanäle gespeichert."); };
        edit.Children.Add(save);
        Body.Children.Add(Card(edit));
    }

    // ------------------------------------------------------------ Wo hängt …?

    private void ShowConnections()
    {
        var panel = new StackPanel();
        panel.Children.Add(SectionHeader("Wo ist ein Gerät angeschlossen?", ""));
        var pick = new ComboBox { Height = 40, MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = _choices.Where(c => c.Id != null).ToList() };
        Loc.SetSkip(pick, true);
        var result = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        pick.SelectionChanged += (_, _) =>
        {
            result.Children.Clear();
            if (pick.SelectedItem is not DeviceChoice { Id: { } id }) return;
            var list = ConnectionsOf(id);
            if (list.Count == 0)
            {
                result.Children.Add(new TextBlock { Text = "Für dieses Gerät sind noch keine Anschlüsse eingetragen. Im Geräte-Editor unter „Anschlüsse & Studio-Plan“ anlegen.", Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap });
                return;
            }
            foreach (var c in list)
            {
                var g = new Grid { Margin = new Thickness(0, 0, 0, 2) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.6, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var cells = new[] { c.Direction, c.OwnPort, c.Where, c.Detail };
                for (int i = 0; i < cells.Length; i++)
                {
                    var t = new TextBlock { Text = cells[i], FontSize = 14, Margin = new Thickness(0, 8, 10, 8), TextWrapping = TextWrapping.Wrap,
                        Foreground = i == 0 ? Brushes2.Accent : i == 3 || c.Where == Loc.T("nicht verbunden") ? (Brush)FindResource("TextMutedBrush") : (Brush)FindResource("TextBrush") };
                    if (i > 0) Loc.SetSkip(t, true);
                    Grid.SetColumn(t, i);
                    g.Children.Add(t);
                }
                result.Children.Add(new Border { Height = 1, Background = (Brush)FindResource("DividerBrush") });
                result.Children.Add(g);
            }
        };
        panel.Children.Add(pick);
        panel.Children.Add(result);
        Body.Children.Add(Card(panel));

        // Nicht verkabelte Geräte
        var connected = new HashSet<long>(_g.Ports.Where(p => _g.CableAt(p) != null).Select(p => p.DeviceId));
        var open = _g.PlanDevices().Where(d => string.IsNullOrEmpty(d.RoutingRole) && !d.IsWishlist && !connected.Contains(d.Id)).ToList();
        var p2 = new StackPanel();
        p2.Children.Add(SectionHeader("Noch nicht im Studio-Plan verkabelt", ""));
        var names = new TextBlock
        {
            Text = open.Count == 0 ? Loc.T("Alle Geräte sind mindestens einmal verbunden.") : string.Join("  ·  ", open.Select(d => d.Name)),
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, LineHeight = 22
        };
        Loc.SetSkip(names, true);
        p2.Children.Add(names);
        p2.Children.Add(Muted("Ausgeblendete Geräte (z. B. Eurorack-Module) fehlen hier; im Geräte-Editor lässt sich „Im Studio-Plan anzeigen“ einschalten.", new Thickness(0, 10, 0, 0)));
        Body.Children.Add(Card(p2));
    }

    private List<ConnectionInfo> ConnectionsOf(long id)
    {
        var list = new List<ConnectionInfo>();
        foreach (var p in _g.PortsOf(id).OrderBy(p => Array.IndexOf(PortKinds.All, p.Kind)).ThenBy(p => p.Number))
        {
            bool isOut = PortKinds.IsOut(p.Kind);
            var chain = isOut ? _g.Downstream(p) : _g.Upstream(p);
            var peer = _g.Peer(p);
            list.Add(new ConnectionInfo
            {
                Direction = Loc.T(p.Kind switch
                {
                    PortKinds.AudioOut => "Ausgang →",
                    PortKinds.AudioIn => "Eingang ←",
                    PortKinds.MidiOut => "MIDI Out →",
                    PortKinds.UsbHost => "USB-Port →",
                    PortKinds.UsbDevice => "USB ←",
                    _ => "MIDI In ←"
                }),
                OwnPort = _g.PortLabel(p),
                Where = peer == null ? Loc.T("nicht verbunden")
                        : string.Join(isOut ? " → " : " ← ", new[] { _g.FullLabel(peer) }.Concat(chain.Skip(1))),
                Detail = string.Join("  ·  ", new[] { Loc.T(p.Signal ?? ""), _g.CableAt(p)?.Notes, p.Notes }.Where(x => !string.IsNullOrWhiteSpace(x)))
            });
        }
        return list;
    }

    // ------------------------------------------------------------ PDF

    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        SaveIfDirty();
        if (_tab == TabMidi)
        {
            var devices = App.Db.GetDevices().Where(d => !string.IsNullOrWhiteSpace(d.MidiChannel)).ToList();
            PdfExporter.ExportMidiChannels(devices, ParseChannels);
            return;
        }
        if (_tab == TabRacks)
        {
            PdfExporter.ExportRacks(App.Db.GetRacks(), App.Db.GetPowerStrips(), App.Db.GetDevices().Where(d => d.Status != Catalog.StatusSold).ToList());
            return;
        }
        if (_current == null) return;
        var g = StudioGraph.Load();
        if (g.Devices.TryGetValue(_current.Id, out var dev)) PdfExporter.ExportRouting(dev, g);
    }

    // ------------------------------------------------------------ Bausteine

    private Border Card(UIElement content) => new()
    {
        Style = (Style)FindResource("Card"), Padding = new Thickness(22, 16, 22, 18), Margin = new Thickness(0, 16, 0, 0), Child = content
    };

    private TextBlock Muted(string text, Thickness? margin = null) => new()
    {
        Text = text, Style = (Style)FindResource("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = margin ?? new Thickness(0, 0, 0, 8)
    };

    private StackPanel SectionHeader(string text, string glyph)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        sp.Children.Add(new TextBlock { Style = (Style)FindResource("Icon"), Text = glyph, FontSize = 20, Foreground = (Brush)FindResource("AccentSoftBrush"), Margin = new Thickness(0, 0, 14, 0) });
        sp.Children.Add(new TextBlock { Style = (Style)FindResource("H2"), Text = text });
        return sp;
    }

    /// <summary>Symbolknopf (Stift, Papierkorb …) mit Tooltip – ab 1.37.0 statt Text-Links „Bearbeiten“/„Löschen“.</summary>
    private Button IconAction(string glyph, string tooltip, RoutedEventHandler click)
    {
        var b = new Button { Style = (Style)FindResource("IconButton"), Content = glyph, ToolTip = Loc.T(tooltip), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        b.Click += click;
        return b;
    }

    private Button Link(string glyph, string text, RoutedEventHandler click)
    {
        var b = new Button { Style = (Style)FindResource("LinkButton"), Tag = glyph, Content = text, FontSize = 13, Margin = new Thickness(18, 0, 0, 0) };
        b.Click += click;
        return b;
    }

    private static StackPanel LegendItem(Brush brush, string text)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 18, 0) };
        sp.Children.Add(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(3), BorderBrush = brush, BorderThickness = new Thickness(2), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(new TextBlock { Text = text, FontSize = 12, Foreground = Brushes2.Grey, VerticalAlignment = VerticalAlignment.Center });
        return sp;
    }
}

internal static class FocusHelper
{
    /// <summary>Fokus aus Eingabefeldern nehmen, damit gebundene Werte übernommen werden.</summary>
    public static void ClearFocusSafe(DependencyObject scope)
    {
        try
        {
            if (System.Windows.Input.Keyboard.FocusedElement is TextBox tb)
                tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }
        catch { }
    }
}
