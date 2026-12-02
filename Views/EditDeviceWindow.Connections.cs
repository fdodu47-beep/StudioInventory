using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Anschlüsse &amp; Studio-Plan im Geräte-Editor (ab 1.30.0): ob das Gerät im Studio-Plan erscheint, seine Funktion
/// (normales Gerät, Patchbay, Mischpult, Audio-Interface, MIDI-Router), die eigenen Audio-Ein-/Ausgänge und MIDI-Anschlüsse
/// und mit welchem Anschluss welches Geräts sie verbunden sind. Alles wird erst mit „Speichern“ übernommen.
/// </summary>
public partial class EditDeviceWindow
{
    private const string NormalRole = "Normales Gerät";

    /// <summary>Ein eigener Anschluss im Editor.</summary>
    private sealed class PortEdit
    {
        public DevicePort Port;
        public long? PeerDevice;
        public long? PeerPort;            // &lt; 0: im Editor neu angelegter Anschluss am anderen Gerät
        public TextBox NameBox;
        public ComboBox SignalBox, DeviceBox, PortBox, ConnectorBox;
        public TextBlock Path;
        public FrameworkElement Row;
    }

    /// <summary>Im Editor angelegter Anschluss an einem anderen Gerät (wird beim Speichern erzeugt).</summary>
    private sealed record PendingPeer(long TempId, long DeviceId, string Kind, string Name);

    private StudioGraph _graph;
    private readonly List<PortEdit> _ports = new();
    private readonly List<PendingPeer> _pending = new();
    private long _tempId;
    private List<DeviceChoice> _peerChoices = new();
    private CheckBox _planBox;
    private bool _planTouched;
    private ComboBox _roleBox;
    private TextBox _midiChannelBox, _hubCount1, _hubCount2;
    private ComboBox _hubSocketBox;
    private StackPanel _portsHost, _hubPanel;
    private readonly Dictionary<string, StackPanel> _groups = new();
    private readonly Dictionary<string, FrameworkElement> _groupHeads = new();
    private bool _connLoading;

    private long OwnId => _existing?.Device.Id ?? 0;
    private string OriginalRole => _existing?.Device.RoutingRole ?? "";

    private void BuildConnections()
    {
        try { _graph = StudioGraph.Load(); }
        catch { _graph = new StudioGraph(new List<Device>(), new List<DevicePort>(), new List<Cable>()); }
        _peerChoices = new List<DeviceChoice> { new() { Id = null, Name = "–" } };
        _peerChoices.AddRange(_graph.PlanDevices().Where(d => d.Id != OwnId)
            .Select(d => new DeviceChoice { Id = d.Id, Name = string.IsNullOrEmpty(d.RoutingRole) ? d.Name : $"{d.Name}  ·  {Loc.T(d.RoutingRole)}" }));

        ConnectionsPanel.Children.Clear();

        // Zeile 1: im Studio-Plan anzeigen · Funktion · MIDI-Kanal
        var top = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        _planBox = new CheckBox { Content = Loc.T("Im Studio-Plan anzeigen"), VerticalAlignment = VerticalAlignment.Center,
            IsChecked = _existing?.Device.PlanVisible ?? Device.PlanDefault(CategoryBox.SelectedItem as string) };
        _planBox.Click += (_, _) => { _planTouched = true; UpdateConnVisibility(); };
        top.Children.Add(_planBox);
        var roleLabel = new TextBlock { Text = Loc.T("Funktion"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        Grid.SetColumn(roleLabel, 2);
        top.Children.Add(roleLabel);
        _roleBox = new ComboBox { Height = 36, ItemsSource = new[] { NormalRole }.Concat(RoutingRoles.All).ToList(),
            SelectedItem = string.IsNullOrEmpty(OriginalRole) ? NormalRole : OriginalRole };
        Grid.SetColumn(_roleBox, 3);
        top.Children.Add(_roleBox);
        var chLabel = new TextBlock { Text = Loc.T("MIDI-Kanal"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        Grid.SetColumn(chLabel, 5);
        top.Children.Add(chLabel);
        _midiChannelBox = new TextBox { Text = _existing?.Device.MidiChannel ?? "", Tag = Loc.T("z. B. 1, 1–4 oder Omni"), Height = 36 };
        Grid.SetColumn(_midiChannelBox, 6);
        top.Children.Add(_midiChannelBox);
        ConnectionsPanel.Children.Add(top);

        // Studio-Plan-Gerät: Anzahl der nummerierten Anschlüsse
        _hubPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
        var hubRow = new WrapPanel();
        _hubCount1 = new TextBox { Width = 80, Height = 36, Margin = new Thickness(10, 0, 24, 0) };
        _hubCount2 = new TextBox { Width = 80, Height = 36, Margin = new Thickness(10, 0, 0, 0) };
        var l1 = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        var l2 = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        hubRow.Children.Add(l1); hubRow.Children.Add(_hubCount1); hubRow.Children.Add(l2); hubRow.Children.Add(_hubCount2);
        // Buchsen aller nummerierten Anschlüsse (für den Kabelabgleich, ab 1.33.0)
        var socketLabel = new TextBlock { Text = Loc.T("Buchsen"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24, 0, 10, 0) };
        var socketList = new List<string> { Loc.T("– wie bisher –") };
        socketList.AddRange(Plugs.AudioSockets);
        socketList.AddRange(PortKinds.MidiConnectors);
        socketList.AddRange(PortKinds.UsbHostTypes);
        _hubSocketBox = new ComboBox { Width = 190, Height = 36, ItemsSource = socketList, SelectedIndex = 0, ToolTip = Loc.T("Gilt für alle nummerierten Anschlüsse dieses Geräts") };
        hubRow.Children.Add(socketLabel);
        hubRow.Children.Add(_hubSocketBox);
        if (OwnId > 0 && OriginalRole.Length > 0)
        {
            var (hk1, _) = HubPorts.Kinds(OriginalRole);
            var cur = _graph.PortsOf(OwnId, hk1).Select(p => PortKinds.IsMidi(p.Kind) || PortKinds.IsUsb(p.Kind) ? p.Signal : p.Connector).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));
            if (cur != null && socketList.Contains(cur)) _hubSocketBox.SelectedItem = cur;
        }
        _hubPanel.Children.Add(hubRow);
        _hubPanel.Children.Add(new TextBlock { Text = Loc.T("Die Belegung der nummerierten Anschlüsse bearbeitest du im Studio-Plan. Weitere Anschlüsse (z. B. MIDI am Mischpult) lassen sich unten ergänzen."),
            Style = (Style)FindResource("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        ConnectionsPanel.Children.Add(_hubPanel);
        void FillHub(bool reset)
        {
            var role = Role;
            var (k1, k2) = HubPorts.Kinds(role);
            var own = OwnId > 0 && role == OriginalRole ? _graph.PortsOf(OwnId).ToList() : new List<DevicePort>();
            (string a, string b, int d1, int d2) = role switch
            {
                RoutingRoles.Patchbay => ("Punkte (je oben Eingang, unten Ausgang)", "", 24, 0),
                RoutingRoles.Mixer => ("Eingangskanäle", "Ausgänge (Main, Aux …)", 16, 4),
                RoutingRoles.MidiRouter => ("MIDI-Eingänge", "MIDI-Ausgänge", 4, 8),
                RoutingRoles.UsbHub => ("Upstream-Anschlüsse (zum Rechner)", "USB-Ports", 1, 7),
                _ => ("Eingänge", "Ausgänge", 2, 4)
            };
            l1.Text = Loc.T(a);
            l2.Text = Loc.T(b);
            l2.Visibility = _hubCount2.Visibility = role == RoutingRoles.Patchbay ? Visibility.Collapsed : Visibility.Visible;
            if (reset || _hubCount1.Text.Length == 0)
            {
                int c1 = own.Count(p => p.Kind == k1), c2 = own.Count(p => p.Kind == k2);
                _hubCount1.Text = (c1 > 0 ? c1 : d1).ToString();
                _hubCount2.Text = (c2 > 0 ? c2 : d2).ToString();
            }
        }
        _roleBox.SelectionChanged += (_, _) =>
        {
            if (Role.Length > 0) { _planBox.IsChecked = true; FillHub(true); }
            UpdateConnVisibility();
        };
        if (Role.Length > 0) FillHub(true);

        // eigene Anschlüsse
        _portsHost = new StackPanel();
        ConnectionsPanel.Children.Add(_portsHost);
        _portsHost.Children.Add(new TextBlock
        {
            Text = Loc.T("Lege die Buchsen des Geräts an und wähle, womit sie verbunden sind. Dasselbe Kabel erscheint beim anderen Gerät und im Studio-Plan."),
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 4, 0, 6)
        });
        foreach (var kind in PortKinds.All) _groups[kind] = Group(kind);

        if (OwnId > 0)
            foreach (var p in _graph.PortsOf(OwnId).OrderBy(p => Array.IndexOf(PortKinds.All, p.Kind)).ThenBy(p => p.Number))
            {
                if (HubPorts.IsNumbered(OriginalRole, p.Kind)) continue;   // verwaltet der Studio-Plan
                var peer = _graph.Peer(p);
                AddPortRow(new PortEdit { Port = p.Clone(), PeerDevice = peer?.DeviceId, PeerPort = peer?.Id });
            }
        UpdateConnVisibility();
    }

    private string Role => _roleBox?.SelectedItem as string is { } r && r != NormalRole ? r : "";

    /// <summary>Kategorie geändert: Vorgabe für „Im Studio-Plan anzeigen“ anpassen (Eurorack-Module standardmäßig nicht).</summary>
    private void UpdatePlanDefault()
    {
        if (_planBox == null || _planTouched || (_existing != null && _existing.Device.PlanSetting != -1)) return;
        _planBox.IsChecked = Device.PlanDefault(CategoryBox.SelectedItem as string) || Role.Length > 0 || _ports.Count > 0;
        UpdateConnVisibility();
    }

    private void UpdateConnVisibility()
    {
        if (_portsHost == null) return;
        bool on = _planBox.IsChecked == true;
        _hubPanel.Visibility = on && Role.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _portsHost.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        // nummerierte Anschlüsse eines Studio-Plan-Geräts werden im Studio-Plan bearbeitet
        foreach (var (kind, panel) in _groups)
        {
            var vis = HubPorts.IsNumbered(Role, kind) ? Visibility.Collapsed : Visibility.Visible;
            panel.Visibility = vis;
            if (_groupHeads.TryGetValue(kind, out var h)) h.Visibility = vis;
        }
    }

    private StackPanel Group(string kind)
    {
        var head = new Grid { Margin = new Thickness(0, 10, 0, 6) };
        head.Children.Add(new TextBlock { Text = Loc.T(PortKinds.Title(kind)), FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
        var adds = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var panel = new StackPanel();
        void Btn(string text, Action click)
        {
            var b = new Button { Style = (Style)FindResource("LinkButton"), Tag = "", Content = Loc.T(text), Margin = new Thickness(16, 0, 0, 0) };
            b.Click += (_, _) => click();
            adds.Children.Add(b);
        }
        switch (kind)
        {
            case PortKinds.AudioOut:
            case PortKinds.AudioIn:
                const string mono = "Line mono";
                Btn(kind == PortKinds.AudioOut ? "Ausgang" : "Eingang", () => NewPorts(kind, null, mono));
                Btn("Stereo-Paar L/R", () =>
                {
                    var pre = kind == PortKinds.AudioOut ? "Out" : "In";
                    NewPorts(kind, new[] { pre + " L", pre + " R" }, mono);
                });
                Btn("mehrere …", () =>
                {
                    var n = TextPrompt.Ask(this, "Mehrere Anschlüsse", Loc.T("Wie viele? Sie werden fortlaufend nummeriert."), "8");
                    if (int.TryParse(n?.Trim(), out var count) && count is > 0 and <= 64)
                    {
                        int start = NextNumber(kind);
                        NewPorts(kind, Enumerable.Range(start, count).Select(i => PortKinds.DefaultName(kind, i)).ToArray(), mono);
                    }
                });
                break;
            case PortKinds.MidiOut:
                Btn("MIDI Out", () => NewPorts(kind, new[] { "MIDI Out" }, PortKinds.MidiConnectors[0]));
                Btn("MIDI Thru", () => NewPorts(kind, new[] { "MIDI Thru" }, PortKinds.MidiConnectors[0]));
                Btn("USB-MIDI", () => NewPorts(kind, new[] { "USB-MIDI Out" }, PortKinds.MidiConnectors[4]));
                break;
            case PortKinds.UsbDevice:
                Btn("USB-B", () => NewPorts(kind, null, "USB-B"));
                Btn("USB-C", () => NewPorts(kind, null, "USB-C"));
                break;
            case PortKinds.UsbHost:
                Btn("USB-Port", () => NewPorts(kind, null, "USB-A"));
                Btn("mehrere …", () =>
                {
                    var n = TextPrompt.Ask(this, "Mehrere Anschlüsse", Loc.T("Wie viele? Sie werden fortlaufend nummeriert."), "4");
                    if (int.TryParse(n?.Trim(), out var count) && count is > 0 and <= 64)
                    {
                        int start = NextNumber(kind);
                        NewPorts(kind, Enumerable.Range(start, count).Select(i => PortKinds.DefaultName(kind, i)).ToArray(), "USB-A");
                    }
                });
                break;
            default:
                Btn("MIDI In", () => NewPorts(kind, new[] { "MIDI In" }, PortKinds.MidiConnectors[0]));
                Btn("USB-MIDI", () => NewPorts(kind, new[] { "USB-MIDI In" }, PortKinds.MidiConnectors[4]));
                break;
        }
        head.Children.Add(adds);
        _groupHeads[kind] = head;
        _portsHost.Children.Add(head);
        _portsHost.Children.Add(panel);
        return panel;
    }

    private int NextNumber(string kind) =>
        _ports.Where(p => p.Port.Kind == kind).Select(p => p.Port.Number).DefaultIfEmpty(0).Max() + 1;

    private void NewPorts(string kind, string[] names, string signal)
    {
        names ??= new[] { PortKinds.DefaultName(kind, NextNumber(kind)) };
        foreach (var n in names)
            AddPortRow(new PortEdit { Port = new DevicePort { Id = --_tempId, DeviceId = OwnId, Kind = kind, Number = NextNumber(kind), Name = n, Signal = signal } });
    }

    private void AddPortRow(PortEdit e)
    {
        var panel = _groups[e.Port.Kind];
        _ports.Add(e);
        bool isOut = PortKinds.IsOut(e.Port.Kind);
        var wanted = PortKinds.Counterpart(e.Port.Kind);

        var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(PortKinds.IsMidi(e.Port.Kind) || PortKinds.IsUsb(e.Port.Kind) ? 0.7 : 1.3, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        e.NameBox = new TextBox { Text = e.Port.Name, Height = 36, Tag = Loc.T("Bezeichnung, z. B. Out L") };
        g.Children.Add(e.NameBox);
        var signals = PortKinds.Signals(e.Port.Kind).ToList();
        if (!string.IsNullOrWhiteSpace(e.Port.Signal) && !signals.Contains(e.Port.Signal)) signals.Insert(0, e.Port.Signal);
        e.SignalBox = new ComboBox { Height = 36, ItemsSource = signals, SelectedItem = string.IsNullOrWhiteSpace(e.Port.Signal) ? null : e.Port.Signal };
        e.SignalBox.ToolTip = Loc.T(PortKinds.IsMidi(e.Port.Kind) || PortKinds.IsUsb(e.Port.Kind) ? "Buchse" : "Art des Signals");
        if (PortKinds.IsMidi(e.Port.Kind) || PortKinds.IsUsb(e.Port.Kind))
        {
            Grid.SetColumn(e.SignalBox, 2);
            g.Children.Add(e.SignalBox);
        }
        else
        {
            // Audio: Art des Signals und Buchse (für den Kabelabgleich, ab 1.33.0)
            var pair = new Grid();
            pair.ColumnDefinitions.Add(new ColumnDefinition());
            pair.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            pair.ColumnDefinitions.Add(new ColumnDefinition());
            pair.Children.Add(e.SignalBox);
            var sockets = Plugs.AudioSockets.ToList();
            if (!string.IsNullOrWhiteSpace(e.Port.Connector) && !sockets.Contains(e.Port.Connector)) sockets.Insert(0, e.Port.Connector);
            e.ConnectorBox = new ComboBox { Height = 36, ItemsSource = sockets, SelectedItem = string.IsNullOrWhiteSpace(e.Port.Connector) ? null : e.Port.Connector,
                ToolTip = Loc.T("Buchse (für den Kabelabgleich)"), Tag = Loc.T("Buchse") };
            Grid.SetColumn(e.ConnectorBox, 2);
            pair.Children.Add(e.ConnectorBox);
            Grid.SetColumn(pair, 2);
            g.Children.Add(pair);
        }
        var arrow = new TextBlock { Text = isOut ? "→" : "←", FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        arrow.SetResourceReference(TextBlock.ForegroundProperty, "AccentSoftBrush");
        Grid.SetColumn(arrow, 3);
        g.Children.Add(arrow);

        var devs = _peerChoices.ToList();
        if (e.PeerDevice is long pd && devs.All(c => c.Id != pd)) devs.Add(new DeviceChoice { Id = pd, Name = _graph.DeviceName(pd) });
        e.DeviceBox = new ComboBox { Height = 36, ItemsSource = devs };
        Loc.SetSkip(e.DeviceBox, true);
        Grid.SetColumn(e.DeviceBox, 4);
        g.Children.Add(e.DeviceBox);
        e.PortBox = new ComboBox { Height = 36 };
        Loc.SetSkip(e.PortBox, true);
        Grid.SetColumn(e.PortBox, 6);
        g.Children.Add(e.PortBox);

        var rm = new Button { Style = (Style)FindResource("RowRemove"), ToolTip = Loc.T("Anschluss entfernen") };
        Grid.SetColumn(rm, 7);
        g.Children.Add(rm);

        e.Path = new TextBlock { FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
        e.Path.SetResourceReference(TextBlock.ForegroundProperty, "AccentSoftBrush");
        Loc.SetSkip(e.Path, true);
        Grid.SetRow(e.Path, 1);
        Grid.SetColumn(e.Path, 4);
        Grid.SetColumnSpan(e.Path, 3);
        g.Children.Add(e.Path);

        void FillPorts()
        {
            var list = e.PeerDevice is long id ? _graph.ChoicesFor(id, wanted, e.Port.Id) : new List<PortChoice>();
            // im Editor schon gewählte/angelegte Anschlüsse markieren
            var mine = _ports.Where(x => x != e && x.PeerDevice == e.PeerDevice).Select(x => x.PeerPort).ToHashSet();
            list = list.Select(c => c.Id is long cid && mine.Contains(cid) ? new PortChoice { Id = c.Id, Text = c.Text.Split("  ·  ")[0] + "  ·  " + Loc.T("hier schon gewählt"), Free = false } : c).ToList();
            foreach (var pp in _pending.Where(p => p.DeviceId == e.PeerDevice && p.Kind == wanted))
                list.Insert(Math.Max(0, list.Count - 1), new PortChoice { Id = pp.TempId, Text = pp.Name + "  ·  " + Loc.T("neu"), Free = !mine.Contains(pp.TempId) });
            e.PortBox.ItemsSource = list;
            e.PortBox.SelectedItem = list.FirstOrDefault(c => c.Id == e.PeerPort);
        }
        void UpdatePath()
        {
            DevicePort peer = e.PeerPort is long pid && _graph.PortById.TryGetValue(pid, out var pp) ? pp : null;
            string text = "";
            if (peer != null)
            {
                // Weg ab dem gewählten Anschluss weiterverfolgen (auch wenn das Kabel noch nicht gespeichert ist)
                var chain = isOut ? NextStations(peer, true) : NextStations(peer, false);
                text = chain.Count == 0 ? "" : Loc.T(isOut ? "Weiter:" : "Kommt von:") + "  " + StudioGraph.Arrow(chain, isOut);
                if (_graph.IsSeparated(peer)) text = Loc.T("Patchbay-Punkt getrennt – oben und unten sind nicht verbunden");
            }
            e.Path.Text = text;
            e.Path.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        _connLoading = true;
        e.DeviceBox.SelectedItem = devs.FirstOrDefault(c => c.Id == e.PeerDevice) ?? devs[0];
        FillPorts();
        UpdatePath();
        _connLoading = false;

        e.DeviceBox.SelectionChanged += (_, _) =>
        {
            if (_connLoading) return;
            _connLoading = true;
            try
            {
                e.PeerDevice = (e.DeviceBox.SelectedItem as DeviceChoice)?.Id;
                e.PeerPort = null;
                FillPorts();
                var list = (List<PortChoice>)e.PortBox.ItemsSource;
                var pick = list.FirstOrDefault(c => c.Id != null && c.Free);
                if (pick == null && e.PeerDevice is long id && list.All(c => c.CreatesNew))
                {
                    // Gerät hat noch keinen passenden Anschluss: beim Speichern einen anlegen
                    var pp = new PendingPeer(--_tempId, id, wanted, PortKinds.DefaultName(wanted, 1));
                    _pending.Add(pp);
                    FillPorts();
                    pick = ((List<PortChoice>)e.PortBox.ItemsSource).FirstOrDefault(c => c.Id == pp.TempId);
                }
                e.PeerPort = pick?.Id;
                e.PortBox.SelectedItem = pick;
                UpdatePath();
            }
            finally { _connLoading = false; }
        };
        e.PortBox.DropDownOpened += (_, _) =>
        {
            _connLoading = true;
            try { FillPorts(); } finally { _connLoading = false; }
        };
        e.PortBox.SelectionChanged += (_, _) =>
        {
            if (_connLoading || e.PortBox.SelectedItem is not PortChoice c) return;
            _connLoading = true;
            try
            {
                if (c.CreatesNew && e.PeerDevice is long id)
                {
                    int next = _graph.PortsOf(id, wanted).Select(x => x.Number).DefaultIfEmpty(0).Max() + 1 + _pending.Count(p => p.DeviceId == id && p.Kind == wanted);
                    var name = TextPrompt.Ask(this, "Neuer Anschluss", Loc.F("Bezeichnung des neuen Anschlusses an „{0}“:", _graph.DeviceName(id)), PortKinds.DefaultName(wanted, next));
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        var pp = new PendingPeer(--_tempId, id, wanted, name.Trim());
                        _pending.Add(pp);
                        e.PeerPort = pp.TempId;
                    }
                    FillPorts();
                }
                else e.PeerPort = c.Id;
                UpdatePath();
            }
            finally { _connLoading = false; }
        };
        rm.Click += (_, _) => { _ports.Remove(e); panel.Children.Remove(g); };
        e.Row = g;
        panel.Children.Add(g);
        if (_planBox != null && _planBox.IsChecked != true && !_planTouched) { _planBox.IsChecked = true; UpdateConnVisibility(); }
    }

    /// <summary>Stationen jenseits des gewählten Anschlusses (über Patchbays).</summary>
    private List<string> NextStations(DevicePort peer, bool forward)
    {
        if (_graph.Role(peer.DeviceId) != RoutingRoles.Patchbay || _graph.IsSeparated(peer)) return new List<string>();
        var twinKind = peer.Kind == PortKinds.AudioIn ? PortKinds.AudioOut : PortKinds.AudioIn;
        var twin = _graph.PortsOf(peer.DeviceId, twinKind).FirstOrDefault(x => x.Number == peer.Number);
        if (twin == null) return new List<string>();
        var list = new List<string> { _graph.Station(peer) };
        list.AddRange(forward ? _graph.Downstream(twin) : _graph.Upstream(twin));
        return list.Count > 1 ? list : new List<string>();
    }

    /// <summary>Vor dem Speichern: doppelt gewählte Anschlüsse verhindern, Umstecken bestätigen lassen.</summary>
    private bool ConfirmConnections()
    {
        if (_portsHost == null) return true;
        foreach (var e in _ports) { e.Port.Name = e.NameBox.Text.Trim(); }
        if (_ports.Where(e => e.PeerPort != null).GroupBy(e => e.PeerPort).Any(g => g.Count() > 1))
        {
            ErrorText.Text = Loc.T("Ein Anschluss ist doppelt ausgewählt.");
            return false;
        }
        if (Role.Length > 0 && (!int.TryParse(_hubCount1.Text.Trim(), out var n1) || n1 < 1 || n1 > 256
                                || (Role != RoutingRoles.Patchbay && (!int.TryParse(_hubCount2.Text.Trim(), out var n2) || n2 < 0 || n2 > 256))))
        {
            ErrorText.Text = Loc.T("Anzahl der Anschlüsse: bitte eine Zahl von 1 bis 256.");
            return false;
        }
        var taken = new List<string>();
        foreach (var e in _ports.Where(e => e.PeerPort is > 0))
        {
            var peer = _graph.PortById.GetValueOrDefault(e.PeerPort.Value);
            var occ = peer == null ? null : _graph.Peer(peer);
            if (occ != null && occ.DeviceId != OwnId) taken.Add($"• {_graph.FullLabel(peer)}: {_graph.FullLabel(occ)}");
        }
        if (OwnId > 0 && OriginalRole.Length > 0 && Role != OriginalRole)
        {
            var q = Role.Length == 0
                ? Loc.F("„{0}“ aus dem Studio-Plan nehmen? Die nummerierten Anschlüsse und ihre Kabel werden gelöscht.", _existing.Device.Name)
                : Loc.F("Funktion von „{0}“ ändern? Nicht mehr passende Anschlüsse und ihre Kabel werden gelöscht.", _existing.Device.Name);
            if (Dlg.Show(this, q, "Studio-Plan", MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK) return false;
        }
        if (taken.Count == 0) return true;
        return Dlg.Show(this, Loc.T("Diese Anschlüsse sind schon mit einem anderen Gerät verbunden und werden umgesteckt:") + "\n\n" + string.Join("\n", taken),
                   "Anschlüsse & Studio-Plan", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;
    }

    /// <summary>Studio-Plan-Einstellungen, Anschlüsse und Kabel des Geräts speichern.</summary>
    private void SaveConnections(long id)
    {
        if (_portsHost == null) return;
        try
        {
            if ((_midiChannelBox.Text ?? "").Trim() != (_existing?.Device.MidiChannel ?? ""))
                App.Db.SetMidiChannel(id, _midiChannelBox.Text.Trim());

            // im Studio-Plan anzeigen: bleibt „automatisch“, solange es der Vorgabe entspricht
            bool on = _planBox.IsChecked == true;
            int old = _existing?.Device.PlanSetting ?? -1;
            int setting = old == -1 && on == Device.PlanDefault(CategoryBox.SelectedItem as string) ? -1 : on ? 1 : 0;
            if (setting != old) App.Db.SetPlanVisible(id, setting);

            // Funktion
            var role = Role;
            if (role.Length == 0 && OriginalRole.Length > 0) App.Db.RemoveHub(id);
            else if (role.Length > 0)
            {
                int.TryParse(_hubCount1.Text.Trim(), out var n1);
                int.TryParse(_hubCount2.Text.Trim(), out var n2);
                if (role != OriginalRole && OriginalRole.Length > 0) App.Db.RemoveHub(id);
                App.Db.SetupHub(id, role, n1, n2);
                if (_hubSocketBox?.SelectedIndex > 0 && _hubSocketBox.SelectedItem is string sock)
                {
                    var (k1, k2) = HubPorts.Kinds(role);
                    if (PortKinds.IsMidi(k1) || PortKinds.IsUsb(k1))
                    {
                        foreach (var p in App.Db.GetPorts(id).Where(p => p.Kind == k1 || p.Kind == k2)) { p.Signal = sock; App.Db.UpdatePort(p); }
                    }
                    else App.Db.SetConnectorForKinds(id, new[] { k1, k2 }, sock);
                }
            }

            // eigene Anschlüsse (nummerierte des Studio-Plans bleiben unberührt)
            var keep = App.Db.GetPorts(id).Where(p => HubPorts.IsNumbered(role, p.Kind)).ToList();
            var mine = _ports.Where(e => !HubPorts.IsNumbered(role, e.Port.Kind)).ToList();
            foreach (var e in mine)
            {
                e.Port.Name = e.NameBox.Text.Trim();
                e.Port.Signal = e.SignalBox.SelectedItem as string ?? "";
                if (e.ConnectorBox != null) e.Port.Connector = e.ConnectorBox.SelectedItem as string ?? "";
                if (e.Port.Name.Length == 0) e.Port.Name = PortKinds.DefaultName(e.Port.Kind, e.Port.Number);
            }
            App.Db.SavePorts(id, keep.Concat(mine.Select(e => e.Port)).ToList());

            // neu angelegte Anschlüsse an anderen Geräten
            var peerMap = new Dictionary<long, long>();
            foreach (var pp in _pending.Where(p => mine.Any(e => e.PeerPort == p.TempId)))
            {
                int next = App.Db.GetPorts(pp.DeviceId).Where(x => x.Kind == pp.Kind).Select(x => x.Number).DefaultIfEmpty(0).Max() + 1;
                peerMap[pp.TempId] = App.Db.AddPort(new DevicePort { DeviceId = pp.DeviceId, Kind = pp.Kind, Number = next, Name = pp.Name,
                    Signal = PortKinds.IsMidi(pp.Kind) ? PortKinds.MidiConnectors[0] : "" });
            }

            // Kabel: erst alle eigenen lösen, dann neu stecken
            foreach (var e in mine) App.Db.Disconnect(e.Port.Id);
            foreach (var e in mine)
            {
                if (e.PeerPort is not long pid) continue;
                if (pid < 0 && !peerMap.TryGetValue(pid, out pid)) continue;
                if (PortKinds.IsOut(e.Port.Kind)) App.Db.Connect(e.Port.Id, pid);
                else App.Db.Connect(pid, e.Port.Id);
            }
        }
        catch (Exception ex)
        {
            Dlg.Show(this, Loc.F("Die Anschlüsse konnten nicht gespeichert werden:\n{0}", ex.Message), "Anschlüsse & Studio-Plan", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
