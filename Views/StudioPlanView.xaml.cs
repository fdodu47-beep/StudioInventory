using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Studio-Plan: Belegung von Patchbay, Mischpult, Audio-Interface und MIDI-Router, MIDI-Kanäle und Verbindungssuche.</summary>
public partial class StudioPlanView : UserControl
{
    private const string TabMidi = "#midi";
    private const string TabConnections = "#connections";

    private static string _lastTab;          // beim Wiederöffnen dieselbe Ansicht zeigen
    private string _tab;
    private List<Device> _devices = new();
    private Dictionary<long, Device> _byId = new();
    private List<DeviceChoice> _choices = new();

    // Bearbeitung
    private Device _current;
    private List<RoutingSlot> _slots = new();
    private string _snapshot = "";
    private readonly List<(Device Device, TextBox Box, string Original)> _midiEdits = new();

    public StudioPlanView()
    {
        InitializeComponent();
        LoadData();
        var routing = _devices.Where(d => !string.IsNullOrEmpty(d.RoutingRole)).ToList();
        _tab = _lastTab != null && (_lastTab.StartsWith("#") || routing.Any(d => d.Id.ToString() == _lastTab))
            ? _lastTab
            : routing.FirstOrDefault()?.Id.ToString() ?? TabMidi;
        BuildTabs();
        ShowTab();
    }

    private void LoadData()
    {
        _devices = App.Db.GetDevices();
        _byId = _devices.ToDictionary(d => d.Id);
        _choices = new List<DeviceChoice> { new() { Id = null, Name = "–" } };
        _choices.AddRange(_devices
            .Where(d => !d.IsWishlist && d.Status != Catalog.StatusSold && d.Category != Catalog.EurorackCategory)
            .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new DeviceChoice { Id = d.Id, Name = d.Name }));
        // Eurorack als ein Eintrag je Gehäuse ist nicht möglich (kein Gerät) – Module bleiben einzeln wählbar, aber am Ende
        _choices.AddRange(_devices
            .Where(d => !d.IsWishlist && d.Status != Catalog.StatusSold && d.Category == Catalog.EurorackCategory)
            .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new DeviceChoice { Id = d.Id, Name = "Eurorack: " + d.Name }));
        // Geräte mit Rolle (auch Wishlist, z. B. geplantes Mischpult) immer wählbar
        foreach (var d in _devices.Where(d => !string.IsNullOrEmpty(d.RoutingRole) && _choices.All(c => c.Id != d.Id)))
            _choices.Add(new DeviceChoice { Id = d.Id, Name = d.Name });
    }

    private string NameOf(long? id) => id.HasValue && _byId.TryGetValue(id.Value, out var d) ? d.Name : "";

    // ------------------------------------------------------------ Reiter

    private void BuildTabs()
    {
        Tabs.Children.Clear();
        foreach (var d in _devices.Where(d => !string.IsNullOrEmpty(d.RoutingRole))
                                  .OrderBy(d => Array.IndexOf(RoutingRoles.All, d.RoutingRole)).ThenBy(d => d.Name))
            Tabs.Children.Add(TabButton(d.Id.ToString(), RoutingRoles.Glyph(d.RoutingRole), d.Name, d.RoutingRole));
        Tabs.Children.Add(TabButton(TabMidi, "", "MIDI-Kanäle", null));
        Tabs.Children.Add(TabButton(TabConnections, "", "Wo hängt …?", null));
    }

    private Button TabButton(string key, string glyph, string text, string sub)
    {
        var b = new Button
        {
            Style = (Style)FindResource(key == _tab ? "PrimaryButton" : "SecondaryButton"),
            Tag = glyph,
            Content = sub == null ? text : $"{text}  ·  {sub}",
            Margin = new Thickness(0, 0, 10, 10),
        };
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
        _slots = new List<RoutingSlot>();
        _midiEdits.Clear();
        PdfButton.Visibility = _tab == TabConnections ? Visibility.Collapsed : Visibility.Visible;

        if (_tab == TabMidi) { ShowMidi(); return; }
        if (_tab == TabConnections) { ShowConnections(); return; }
        if (long.TryParse(_tab, out var id) && _byId.TryGetValue(id, out var dev)) { ShowRouting(dev); return; }

        Body.Children.Add(Card(new TextBlock
        {
            Text = "Noch kein Gerät im Studio-Plan. Mit „Gerät hinzufügen“ eine Patchbay, ein Mischpult, das Audio-Interface oder einen MIDI-Router aufnehmen.",
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap
        }));
    }

    // ------------------------------------------------------------ Patchbay / Mischpult / Interface / MIDI-Router

    private void ShowRouting(Device dev)
    {
        _current = dev;
        _slots = App.Db.GetSlots(dev.Id);
        foreach (var s in _slots) s.Choices = _choices;
        _snapshot = Snapshot();

        // Kopf mit Aktionen
        var head = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        var info = new TextBlock
        {
            Style = (Style)FindResource("Muted"),
            Text = Summary(dev),
            VerticalAlignment = VerticalAlignment.Center
        };
        head.Children.Add(info);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(Link("", "Anzahl ändern / entfernen …", (_, _) => EditSetup(dev)));
        actions.Children.Add(Link("", "Gerät öffnen", (_, _) => { SaveIfDirty(); MainWindow.Instance.OpenDevice(dev.Id); }));
        head.Children.Add(actions);
        Body.Children.Add(head);

        // Übersicht
        Body.Children.Add(OverviewCard(dev));

        // Bearbeitung
        foreach (var (type, title, srcHead, tgtHead, modeHead) in Sections(dev.RoutingRole))
        {
            var list = _slots.Where(s => s.SlotType == type).ToList();
            if (list.Count == 0) continue;
            var panel = new StackPanel();
            panel.Children.Add(SectionHeader(title, ""));
            panel.Children.Add(HeaderRow(srcHead, tgtHead, modeHead));
            panel.Children.Add(new ItemsControl { ItemsSource = list, ItemTemplate = (DataTemplate)FindResource("SlotRow") });
            Body.Children.Add(Card(panel));
        }

        var save = new Button { Style = (Style)FindResource("PrimaryButton"), Tag = "", Content = "Belegung speichern", HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        save.Click += (_, _) => { SaveIfDirty(force: true); Dlg.Show("Belegung gespeichert.", "Studio-Plan", MessageBoxButton.OK, MessageBoxImage.Information); };
        Body.Children.Add(save);
    }

    private static IEnumerable<(string Type, string Title, string Src, string Tgt, string Mode)> Sections(string role) => role switch
    {
        RoutingRoles.Patchbay => new[] { (SlotTypes.Patch, "Belegung der Punkte", "Oben: Quelle (Gerät · Ausgang)", "Unten: Ziel (Gerät · Eingang)", "Modus") },
        RoutingRoles.Mixer => new[]
        {
            (SlotTypes.Channel, "Eingangskanäle", "Quelle (Gerät · Ausgang)", "", "Signal"),
            (SlotTypes.Output, "Ausgänge", "", "Ziel (Gerät · Eingang)", "Art"),
        },
        RoutingRoles.MidiRouter => new[]
        {
            (SlotTypes.MidiIn, "MIDI-Eingänge", "Quelle (Gerät · MIDI Out)", "", "Anschluss"),
            (SlotTypes.MidiOut, "MIDI-Ausgänge", "", "Ziel (Gerät · MIDI In)", "Anschluss"),
        },
        _ => new[]
        {
            (SlotTypes.Input, "Eingänge", "Quelle (Gerät · Ausgang)", "", "Signal"),
            (SlotTypes.Output, "Ausgänge", "", "Ziel (Gerät · Eingang)", "Art"),
        }
    };

    private string Summary(Device dev)
    {
        int used = _slots.Count(s => s.SourceDeviceId != null || s.TargetDeviceId != null);
        return $"{dev.RoutingRole}  ·  {(string.IsNullOrWhiteSpace(dev.Manufacturer) || dev.Name.StartsWith(dev.Manufacturer, StringComparison.OrdinalIgnoreCase) ? dev.Name : dev.Manufacturer + " " + dev.Name)}  ·  {_slots.Count} Anschlüsse, davon {used} verbunden"
               + (dev.IsWishlist ? "  ·  (Wishlist – Planung)" : "");
    }

    private Grid HeaderRow(string src, string tgt, string mode)
    {
        var g = new Grid { Margin = new Thickness(0, 4, 0, 6) };
        foreach (var w in new[] { 64.0, 1.1, 1.5, 1.0, 1.5, 1.0, 1.2, 1.4 })
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w > 10 ? new GridLength(w) : new GridLength(w, GridUnitType.Star) });
        void Add(int col, string text, int span = 1)
        {
            var t = new TextBlock { Text = text, Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(col == 0 ? 6 : 0, 0, 0, 0) };
            Grid.SetColumn(t, col);
            Grid.SetColumnSpan(t, span);
            g.Children.Add(t);
        }
        Add(0, "Nr.");
        Add(1, "Bezeichnung");
        if (src.Length > 0) Add(2, src, 2);
        if (tgt.Length > 0) Add(4, tgt, 2);
        Add(6, mode);
        Add(7, "Notiz");
        return g;
    }

    // ---- Übersicht (Frontansicht)

    private Border OverviewCard(Device dev)
    {
        var panel = new StackPanel();
        panel.Children.Add(SectionHeader("Übersicht", RoutingRoles.Glyph(dev.RoutingRole)));

        if (dev.RoutingRole == RoutingRoles.Patchbay)
        {
            var points = _slots.Where(s => s.SlotType == SlotTypes.Patch).OrderBy(s => s.Number).ToList();
            int cols = dev.RoutingColumns > 0 ? dev.RoutingColumns : Math.Min(24, Math.Max(1, points.Count));
            var grid = new UniformGrid { Columns = cols };
            foreach (var p in points) grid.Children.Add(PatchCell(p));
            panel.Children.Add(new Border
            {
                Background = (Brush)FindResource("ImageBgBrush"), BorderBrush = (Brush)FindResource("CardBorderBrush"),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(6), Child = grid
            });
            var legend = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            foreach (var m in RoutingRoles.PatchModes) legend.Children.Add(LegendItem(ModeBrush(m), m));
            panel.Children.Add(legend);
        }
        else
        {
            foreach (var (type, title, _, _, _) in Sections(dev.RoutingRole))
            {
                var list = _slots.Where(s => s.SlotType == type).OrderBy(s => s.Number).ToList();
                if (list.Count == 0) continue;
                panel.Children.Add(new TextBlock { Text = title, Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 6, 0, 6) });
                var wrap = new WrapPanel();
                foreach (var s in list) wrap.Children.Add(StripCell(s));
                panel.Children.Add(wrap);
            }
        }
        return Card(panel);
    }

    private static Brush ModeBrush(string mode) => mode switch
    {
        "Normalisiert" => Brushes2.Info,
        "Halb-normalisiert" => Brushes2.Accent,
        "Durchgeschleift (Thru)" => Brushes2.Warning,
        "Getrennt" => Brushes2.Grey,
        _ => Brushes2.Grey
    };

    private string Endpoint(long? id, string port)
    {
        var n = NameOf(id);
        if (n.Length == 0) return port ?? "";
        return string.IsNullOrWhiteSpace(port) ? n : $"{n} · {port}";
    }

    private Border PatchCell(RoutingSlot p)
    {
        bool used = p.SourceDeviceId != null || p.TargetDeviceId != null || !string.IsNullOrWhiteSpace(p.Label);
        var top = Endpoint(p.SourceDeviceId, p.SourcePort);
        var bottom = Endpoint(p.TargetDeviceId, p.TargetPort);
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = p.Number.ToString(), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = used ? ModeBrush(p.Mode) : Brushes2.Grey, HorizontalAlignment = HorizontalAlignment.Center });
        sp.Children.Add(new TextBlock { Text = p.Label, FontSize = 10.5, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 2) });
        sp.Children.Add(new TextBlock { Text = top.Length > 0 ? "↑ " + top : "", FontSize = 9.5, Foreground = (Brush)FindResource("TextMutedBrush"), TextTrimming = TextTrimming.CharacterEllipsis });
        sp.Children.Add(new TextBlock { Text = bottom.Length > 0 ? "↓ " + bottom : "", FontSize = 9.5, Foreground = (Brush)FindResource("TextMutedBrush"), TextTrimming = TextTrimming.CharacterEllipsis });
        return new Border
        {
            Margin = new Thickness(2), Padding = new Thickness(4, 4, 4, 5), MinHeight = 74, CornerRadius = new CornerRadius(5),
            BorderThickness = new Thickness(1), BorderBrush = used ? ModeBrush(p.Mode) : (Brush)FindResource("CardBorderBrush"),
            Background = (Brush)FindResource("InputBrush"),
            ToolTip = $"Punkt {p.Number}{(string.IsNullOrWhiteSpace(p.Label) ? "" : " – " + p.Label)}\nOben: {(top.Length > 0 ? top : "–")}\nUnten: {(bottom.Length > 0 ? bottom : "–")}\n{p.Mode}"
                      + (string.IsNullOrWhiteSpace(p.Notes) ? "" : "\n" + p.Notes),
            Child = sp
        };
    }

    private Border StripCell(RoutingSlot s)
    {
        var other = s.ShowSource ? Endpoint(s.SourceDeviceId, s.SourcePort) : Endpoint(s.TargetDeviceId, s.TargetPort);
        bool used = other.Length > 0;
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = s.NumberText, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = used ? Brushes2.Accent : Brushes2.Grey });
        sp.Children.Add(new TextBlock { Text = s.Label, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 4) });
        sp.Children.Add(new TextBlock { Text = used ? (s.ShowSource ? "← " : "→ ") + other : "frei", FontSize = 11, TextWrapping = TextWrapping.Wrap, MaxHeight = 30, Foreground = (Brush)FindResource("TextMutedBrush") });
        if (!string.IsNullOrWhiteSpace(s.Mode))
            sp.Children.Add(new TextBlock { Text = s.Mode, FontSize = 10.5, Foreground = Brushes2.Grey, Margin = new Thickness(0, 3, 0, 0) });
        return new Border
        {
            Width = 132, MinHeight = 92, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(9, 7, 9, 7), CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1), BorderBrush = used ? Brushes2.Accent : (Brush)FindResource("CardBorderBrush"),
            Background = (Brush)FindResource("InputBrush"),
            ToolTip = $"{s.NumberText} {s.Label}\n{(s.ShowSource ? "Quelle" : "Ziel")}: {(used ? other : "–")}" + (string.IsNullOrWhiteSpace(s.Notes) ? "" : "\n" + s.Notes),
            Child = sp
        };
    }

    // ---- Speichern

    private string Snapshot() => string.Join("\n", _slots.Select(s =>
        $"{s.SlotType}|{s.Number}|{s.Label}|{s.SourceDeviceId}|{s.SourcePort}|{s.TargetDeviceId}|{s.TargetPort}|{s.Mode}|{s.Notes}"));

    /// <summary>Ungespeicherte Änderungen sichern (beim Reiterwechsel, Verlassen der Seite oder per Knopf).</summary>
    public void SaveIfDirty(bool force = false)
    {
        // Fokus vom aktiven Eingabefeld nehmen, damit dessen Wert übernommen wird
        FocusHelper.ClearFocusSafe(this);
        if (_current != null)
        {
            var snap = Snapshot();
            if (force || snap != _snapshot)
            {
                App.Db.SaveSlots(_current.Id, _slots);
                _snapshot = snap;
            }
        }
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
        var routing = _devices.Where(d => !string.IsNullOrEmpty(d.RoutingRole)).ToList();
        _tab = tab ?? routing.FirstOrDefault()?.Id.ToString() ?? TabMidi;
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
        var withChannel = _devices.Where(d => !string.IsNullOrWhiteSpace(d.MidiChannel)).ToList();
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
        var candidates = _devices.Where(d => IsMidiCandidate(d) || !string.IsNullOrWhiteSpace(d.MidiChannel))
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
        save.Click += (_, _) => { SaveIfDirty(); LoadData(); ShowTab(); };
        edit.Children.Add(save);
        Body.Children.Add(Card(edit));
    }

    // ------------------------------------------------------------ Wo hängt …?

    private void ShowConnections()
    {
        var allSlots = App.Db.GetSlots();
        var panel = new StackPanel();
        panel.Children.Add(SectionHeader("Wo ist ein Gerät angeschlossen?", ""));
        var pick = new ComboBox { Height = 40, MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = _choices.Where(c => c.Id != null).ToList() };
        var result = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        pick.SelectionChanged += (_, _) =>
        {
            result.Children.Clear();
            if (pick.SelectedItem is not DeviceChoice { Id: { } id }) return;
            var list = ConnectionsOf(id, allSlots);
            if (list.Count == 0)
            {
                result.Children.Add(new TextBlock { Text = "Für dieses Gerät ist noch keine Verbindung eingetragen.", Style = (Style)FindResource("Muted") });
                return;
            }
            foreach (var c in list)
            {
                var g = new Grid { Margin = new Thickness(0, 0, 0, 2) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var cells = new[] { c.Direction, c.OwnPort, c.Where, c.Detail };
                for (int i = 0; i < cells.Length; i++)
                {
                    var t = new TextBlock { Text = cells[i], FontSize = 14, Margin = new Thickness(0, 8, 10, 8), TextWrapping = TextWrapping.Wrap,
                        Foreground = i == 0 ? Brushes2.Accent : i == 3 ? (Brush)FindResource("TextMutedBrush") : (Brush)FindResource("TextBrush") };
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
        var connected = new HashSet<long>(allSlots.SelectMany(s => new[] { s.SourceDeviceId, s.TargetDeviceId }).Where(x => x.HasValue).Select(x => x.Value));
        foreach (var d in _devices.Where(d => !string.IsNullOrEmpty(d.RoutingRole))) connected.Add(d.Id);
        var open = _devices.Where(d => IsMidiCandidate(d) && d.Category != Catalog.EurorackCategory && !connected.Contains(d.Id))
                           .OrderBy(d => d.Name).ToList();
        var p2 = new StackPanel();
        p2.Children.Add(SectionHeader("Noch nicht im Studio-Plan verkabelt", ""));
        p2.Children.Add(new TextBlock
        {
            Text = open.Count == 0 ? "Alle Geräte sind mindestens einmal verbunden." : string.Join("  ·  ", open.Select(d => d.Name)),
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, LineHeight = 22
        });
        Body.Children.Add(Card(p2));
    }

    private List<ConnectionInfo> ConnectionsOf(long id, List<RoutingSlot> all)
    {
        var list = new List<ConnectionInfo>();
        foreach (var s in all)
        {
            var host = NameOf(s.DeviceId);
            var place = s.SlotType == SlotTypes.Patch ? $"{host} · Punkt {s.Number}" : $"{host} · {s.NumberText}";
            if (!string.IsNullOrWhiteSpace(s.Label)) place += $" „{s.Label}“";
            if (s.SourceDeviceId == id)
                list.Add(new ConnectionInfo
                {
                    Direction = SlotTypes.IsMidi(s.SlotType) ? "MIDI Out →" : "Ausgang →",
                    OwnPort = string.IsNullOrWhiteSpace(s.SourcePort) ? "–" : s.SourcePort,
                    Where = place + (s.SlotType == SlotTypes.Patch ? " (oben)" : "")
                            + (SignalPath.Downstream(s, all, x => NameOf(x)) is { Count: > 0 } down ? "  " + SignalPath.Arrow(down, true) : ""),
                    Detail = string.Join("  ·  ", new[] { s.Mode, s.Notes }.Where(x => !string.IsNullOrWhiteSpace(x)))
                });
            if (s.TargetDeviceId == id)
                list.Add(new ConnectionInfo
                {
                    Direction = SlotTypes.IsMidi(s.SlotType) ? "MIDI In ←" : "Eingang ←",
                    OwnPort = string.IsNullOrWhiteSpace(s.TargetPort) ? "–" : s.TargetPort,
                    Where = place + (s.SlotType == SlotTypes.Patch ? " (unten)" : "")
                            + (SignalPath.Upstream(s, all, x => NameOf(x)) is { Count: > 0 } up ? "  " + SignalPath.Arrow(up, false) : ""),
                    Detail = string.Join("  ·  ", new[] { s.Mode, s.Notes }.Where(x => !string.IsNullOrWhiteSpace(x)))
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
        if (_current == null) return;
        var dev = App.Db.GetDevice(_current.Id);
        var names = App.Db.GetDevices().ToDictionary(d => d.Id, d => d.Name);
        PdfExporter.ExportRouting(dev, App.Db.GetSlots(dev.Id), names);
    }

    // ------------------------------------------------------------ Bausteine

    private Border Card(UIElement content) => new()
    {
        Style = (Style)FindResource("Card"), Padding = new Thickness(22, 16, 22, 18), Margin = new Thickness(0, 16, 0, 0), Child = content
    };

    private StackPanel SectionHeader(string text, string glyph)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        sp.Children.Add(new TextBlock { Style = (Style)FindResource("Icon"), Text = glyph, FontSize = 20, Foreground = (Brush)FindResource("AccentSoftBrush"), Margin = new Thickness(0, 0, 14, 0) });
        sp.Children.Add(new TextBlock { Style = (Style)FindResource("H2"), Text = text });
        return sp;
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
