using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Anschlüsse im Studio-Plan direkt im Geräte-Editor (ab 1.29.0): Audio-Ausgänge und -Eingänge des Geräts mit
/// Patchbay, Mischpult oder Audio-Interface verbinden, MIDI-In/-Out mit dem MIDI-Router und den MIDI-Kanal setzen.
/// Gespeichert wird in der Belegung der Studio-Plan-Geräte – der Studio-Plan zeigt dieselben Verbindungen.
/// </summary>
public partial class EditDeviceWindow
{
    /// <summary>Eine Verbindung im Editor: eigener Anschluss ↔ Anschluss eines Studio-Plan-Geräts.</summary>
    private sealed class ConnRow
    {
        public bool Outgoing;            // true: Gerät sendet (Audio-Out bzw. MIDI-Out) – false: Gerät empfängt
        public bool Midi;
        public string OwnPort = "";
        public long? HubId;
        public string SlotType = "";
        public int Number;
        // Steuerelemente
        public TextBox PortBox;
        public ComboBox HubBox, SlotBox;
    }

    private sealed record SlotChoice(string Type, int Number, string Text, bool Free)
    {
        public override string ToString() => Text;
    }

    private readonly List<ConnRow> _conn = new();
    private List<Device> _hubs = new();
    private Dictionary<long, List<RoutingSlot>> _hubSlots = new();
    private Dictionary<long, string> _deviceNames = new();
    private TextBox _midiChannelBox;
    private StackPanel _audioOutPanel, _audioInPanel, _midiPanel;

    // Welche Anschlüsse eines Studio-Plan-Geräts passen
    private static readonly string[] AudioReceives = { SlotTypes.Patch, SlotTypes.Channel, SlotTypes.Input };  // Gerät sendet Audio dorthin
    private static readonly string[] AudioFeeds = { SlotTypes.Patch, SlotTypes.Output };                      // Gerät empfängt Audio von dort
    private static string[] SlotTypesFor(bool outgoing, bool midi) =>
        midi ? new[] { outgoing ? SlotTypes.MidiIn : SlotTypes.MidiOut } : outgoing ? AudioReceives : AudioFeeds;

    private long OwnId => _existing?.Device.Id ?? 0;

    private void BuildConnections()
    {
        try
        {
            var all = App.Db.GetDevices();
            _deviceNames = all.ToDictionary(d => d.Id, d => d.Name);
            _hubs = all.Where(d => !string.IsNullOrEmpty(d.RoutingRole) && d.Id != OwnId)
                       .OrderBy(d => Array.IndexOf(RoutingRoles.All, d.RoutingRole)).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            _hubSlots = App.Db.GetSlots().GroupBy(s => s.DeviceId).ToDictionary(g => g.Key, g => g.ToList());
        }
        catch { _hubs = new(); }

        ConnectionsPanel.Children.Clear();
        if (_hubs.Count == 0)
        {
            ConnectionsPanel.Children.Add(new TextBlock
            {
                Text = Loc.T("Noch keine Patchbay, kein Mischpult, Interface oder MIDI-Router im Studio-Plan. Lege sie dort an (Studio-Plan → „Gerät einrichten“), dann lassen sich die Anschlüsse hier auswählen."),
                Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, FontSize = 13
            });
            return;
        }

        bool anyAudio = _hubs.Any(h => h.RoutingRole != RoutingRoles.MidiRouter);
        bool anyMidi = _hubs.Any(h => h.RoutingRole == RoutingRoles.MidiRouter);

        // vorhandene Verbindungen dieses Geräts aus der Belegung lesen
        if (OwnId > 0)
            foreach (var (hubId, slots) in _hubSlots)
            {
                if (!_hubs.Any(h => h.Id == hubId)) continue;
                foreach (var s in slots)
                {
                    bool midi = SlotTypes.IsMidi(s.SlotType);
                    if (s.SourceDeviceId == OwnId && SlotTypesFor(true, midi).Contains(s.SlotType))
                        _conn.Add(new ConnRow { Outgoing = true, Midi = midi, OwnPort = s.SourcePort, HubId = hubId, SlotType = s.SlotType, Number = s.Number });
                    if (s.TargetDeviceId == OwnId && SlotTypesFor(false, midi).Contains(s.SlotType))
                        _conn.Add(new ConnRow { Outgoing = false, Midi = midi, OwnPort = s.TargetPort, HubId = hubId, SlotType = s.SlotType, Number = s.Number });
                }
            }

        ConnectionsPanel.Children.Add(new TextBlock
        {
            Text = Loc.T("Mit welchem Anschluss von Patchbay, Mischpult, Interface oder MIDI-Router ist das Gerät verbunden? Die Angaben erscheinen auch im Studio-Plan."),
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 0, 0, 10)
        });

        if (anyAudio)
        {
            _audioOutPanel = Group("Audio-Ausgänge des Geräts", "Ausgang verbinden", true, false, "z. B. Out L/R");
            _audioInPanel = Group("Audio-Eingänge des Geräts", "Eingang verbinden", false, false, "z. B. Audio In");
        }
        if (anyMidi)
        {
            _midiPanel = Group("MIDI", null, false, true, null);
            var addRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            var addIn = new Button { Style = (Style)FindResource("LinkButton"), Tag = "", Content = Loc.T("MIDI-In verbinden"), Margin = new Thickness(0, 0, 18, 0) };
            addIn.Click += (_, _) => AddRow(new ConnRow { Outgoing = false, Midi = true, OwnPort = "MIDI In" }, _midiPanel);
            var addOut = new Button { Style = (Style)FindResource("LinkButton"), Tag = "", Content = Loc.T("MIDI-Out verbinden") };
            addOut.Click += (_, _) => AddRow(new ConnRow { Outgoing = true, Midi = true, OwnPort = "MIDI Out" }, _midiPanel);
            addRow.Children.Add(addIn);
            addRow.Children.Add(addOut);
            ConnectionsPanel.Children.Add(addRow);
        }
        // MIDI-Kanal (auch ohne MIDI-Router sinnvoll)
        var ch = new Grid { Margin = new Thickness(0, 6, 0, 4) };
        ch.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        ch.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
        ch.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ch.Children.Add(new TextBlock { Text = Loc.T("MIDI-Kanal"), VerticalAlignment = VerticalAlignment.Center, FontSize = 14 });
        _midiChannelBox = new TextBox { Text = _existing?.Device.MidiChannel ?? "", Tag = Loc.T("z. B. 1, 1–4 oder Omni"), Height = 36 };
        Grid.SetColumn(_midiChannelBox, 1);
        ch.Children.Add(_midiChannelBox);
        var hint = new TextBlock { Text = Loc.T("Mehrere Kanäle mit Komma oder Bereich; die Übersicht „MIDI-Kanäle“ im Studio-Plan zeigt Überschneidungen."),
            Style = (Style)FindResource("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        Grid.SetColumn(hint, 2);
        ch.Children.Add(hint);
        ConnectionsPanel.Children.Add(ch);

        foreach (var r in _conn.ToList())
        {
            _conn.Remove(r);
            AddRow(r, r.Midi ? _midiPanel : r.Outgoing ? _audioOutPanel : _audioInPanel);
        }
    }

    private StackPanel Group(string title, string addText, bool outgoing, bool midi, string portHint)
    {
        var head = new Grid { Margin = new Thickness(0, 6, 0, 6) };
        head.Children.Add(new TextBlock { Text = Loc.T(title), FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
        if (addText != null)
        {
            var add = new Button { Style = (Style)FindResource("LinkButton"), Tag = "", Content = Loc.T(addText), HorizontalAlignment = HorizontalAlignment.Right };
            var panelRef = new StackPanel();
            add.Click += (_, _) => AddRow(new ConnRow { Outgoing = outgoing, Midi = midi, OwnPort = "" }, panelRef);
            head.Children.Add(add);
            ConnectionsPanel.Children.Add(head);
            ConnectionsPanel.Children.Add(panelRef);
            return panelRef;
        }
        ConnectionsPanel.Children.Add(head);
        var p = new StackPanel();
        ConnectionsPanel.Children.Add(p);
        return p;
    }

    private string HubName(Device h) => $"{h.Name}  ·  {Loc.T(h.RoutingRole)}";

    private string SlotText(RoutingSlot s, bool outgoing)
    {
        string kind = s.SlotType switch
        {
            SlotTypes.Patch => Loc.F(outgoing ? "Punkt {0} oben (Eingang)" : "Punkt {0} unten (Ausgang)", s.Number),
            SlotTypes.Channel => Loc.F("Kanal {0}", s.Number),
            SlotTypes.Input => Loc.F("Eingang {0}", s.Number),
            SlotTypes.Output => Loc.F("Ausgang {0}", s.Number),
            SlotTypes.MidiIn => Loc.F("MIDI In {0}", s.Number),
            SlotTypes.MidiOut => Loc.F("MIDI Out {0}", s.Number),
            _ => s.Number.ToString()
        };
        if (!string.IsNullOrWhiteSpace(s.Label)) kind += "  ·  " + s.Label;
        var occ = outgoing ? s.SourceDeviceId : s.TargetDeviceId;
        if (occ is long o && o != OwnId && _deviceNames.TryGetValue(o, out var n)) kind += "  ·  " + Loc.F("belegt: {0}", n);
        else if (occ is long o2 && o2 != OwnId) kind += "  ·  " + Loc.T("belegt");
        return kind;
    }

    private void AddRow(ConnRow r, StackPanel panel)
    {
        if (panel == null) return;
        _conn.Add(r);
        var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        r.PortBox = new TextBox { Text = r.OwnPort, Height = 36, Tag = r.Midi ? (r.Outgoing ? "MIDI Out" : "MIDI In") : Loc.T(r.Outgoing ? "Eigener Ausgang, z. B. Out L/R" : "Eigener Eingang, z. B. Audio In") };
        g.Children.Add(r.PortBox);
        var arrow = new TextBlock { Text = r.Outgoing ? "→" : "←", FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        arrow.SetResourceReference(TextBlock.ForegroundProperty, "AccentSoftBrush");
        Grid.SetColumn(arrow, 1);
        g.Children.Add(arrow);

        var types = SlotTypesFor(r.Outgoing, r.Midi);
        var hubs = _hubs.Where(h => _hubSlots.TryGetValue(h.Id, out var sl) && sl.Any(s => types.Contains(s.SlotType))).ToList();
        r.HubBox = new ComboBox { Height = 36, ItemsSource = hubs.Select(h => new DeviceChoice { Id = h.Id, Name = HubName(h) }).ToList() };
        Loc.SetSkip(r.HubBox, true);
        Grid.SetColumn(r.HubBox, 2);
        g.Children.Add(r.HubBox);
        r.SlotBox = new ComboBox { Height = 36 };
        Loc.SetSkip(r.SlotBox, true);
        Grid.SetColumn(r.SlotBox, 4);
        g.Children.Add(r.SlotBox);

        void FillSlots()
        {
            var hubId = (r.HubBox.SelectedItem as DeviceChoice)?.Id;
            r.HubId = hubId;
            var list = hubId is long id && _hubSlots.TryGetValue(id, out var sl)
                ? sl.Where(s => types.Contains(s.SlotType)).Select(s => new SlotChoice(s.SlotType, s.Number, SlotText(s, r.Outgoing),
                    (r.Outgoing ? s.SourceDeviceId : s.TargetDeviceId) is not long occ || occ == OwnId)).ToList()
                : new List<SlotChoice>();
            r.SlotBox.ItemsSource = list;
            r.SlotBox.SelectedItem = list.FirstOrDefault(c => c.Type == r.SlotType && c.Number == r.Number)
                                     ?? list.FirstOrDefault(c => c.Free) ?? list.FirstOrDefault();   // erster freier Anschluss
        }
        // durchgehender Signalweg unter der Zeile, z. B. „→ Mischpult · K5“
        var path = new TextBlock { FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
        path.SetResourceReference(TextBlock.ForegroundProperty, "AccentSoftBrush");
        Loc.SetSkip(path, true);
        Grid.SetRow(path, 1);
        Grid.SetColumn(path, 2);
        Grid.SetColumnSpan(path, 3);
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.Children.Add(path);
        void UpdatePath()
        {
            var all = _hubSlots.Values.SelectMany(x => x).ToList();
            var slot = r.HubId is long h && _hubSlots.TryGetValue(h, out var sl) ? sl.FirstOrDefault(x => x.SlotType == r.SlotType && x.Number == r.Number) : null;
            string Name(long id) => _deviceNames.TryGetValue(id, out var n) ? n : "?";
            var text = slot == null || r.Midi ? "" :
                r.Outgoing ? SignalPath.Arrow(SignalPath.Downstream(slot, all, Name), true)
                           : SignalPath.Arrow(SignalPath.Upstream(slot, all, Name), false);
            if (slot != null && slot.SlotType == SlotTypes.Patch && slot.Mode == "Getrennt") text = Loc.T("Patchbay-Punkt getrennt – oben und unten sind nicht verbunden");
            path.Text = text.Length == 0 ? "" : Loc.T(r.Outgoing ? "Weiter:" : "Kommt von:") + "  " + text;
            path.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
        r.HubBox.SelectionChanged += (_, _) => { FillSlots(); UpdatePath(); };
        r.SlotBox.SelectionChanged += (_, _) =>
        {
            if (r.SlotBox.SelectedItem is SlotChoice c) { r.SlotType = c.Type; r.Number = c.Number; }
            UpdatePath();
        };
        r.HubBox.SelectedItem = ((List<DeviceChoice>)r.HubBox.ItemsSource).FirstOrDefault(c => c.Id == r.HubId)
                                ?? ((List<DeviceChoice>)r.HubBox.ItemsSource).FirstOrDefault();

        var rm = new Button { Style = (Style)FindResource("RowRemove"), ToolTip = Loc.T("Verbindung entfernen") };
        rm.Click += (_, _) => { _conn.Remove(r); panel.Children.Remove(g); };
        Grid.SetColumn(rm, 5);
        g.Children.Add(rm);
        panel.Children.Add(g);
    }

    /// <summary>Vor dem Speichern: Anschlüsse, die schon ein anderes Gerät nutzt, nur nach Rückfrage überschreiben.</summary>
    private bool ConfirmConnections()
    {
        var taken = new List<string>();
        foreach (var r in _conn)
        {
            if (r.HubId is not long hub || !_hubSlots.TryGetValue(hub, out var sl)) continue;
            var s = sl.FirstOrDefault(x => x.SlotType == r.SlotType && x.Number == r.Number);
            var occ = r.Outgoing ? s?.SourceDeviceId : s?.TargetDeviceId;
            if (occ is long o && o != OwnId && o > 0)
                taken.Add($"• {SlotText(s, r.Outgoing).Split("  ·  ")[0]} ({_hubs.FirstOrDefault(h => h.Id == hub)?.Name}): {(_deviceNames.TryGetValue(o, out var n) ? n : "?")}");
        }
        var dup = _conn.Where(r => r.HubId != null).GroupBy(r => (r.HubId, r.SlotType, r.Number, r.Outgoing)).Any(g => g.Count() > 1);
        if (dup)
        {
            ErrorText.Text = Loc.T("Ein Anschluss ist doppelt ausgewählt.");
            return false;
        }
        if (taken.Count == 0) return true;
        return Dlg.Show(this, Loc.T("Diese Anschlüsse sind schon mit einem anderen Gerät verbunden und werden umgesteckt:") + "\n\n" + string.Join("\n", taken),
                   "Anschlüsse im Studio-Plan", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;
    }

    /// <summary>Verbindungen in die Belegung der Studio-Plan-Geräte schreiben und den MIDI-Kanal speichern.</summary>
    private void SaveConnections(long id)
    {
        if (ConnectionsPanel.Children.Count == 0) return;
        try
        {
            if (_midiChannelBox != null && (_midiChannelBox.Text ?? "").Trim() != (_existing?.Device.MidiChannel ?? ""))
                App.Db.SetMidiChannel(id, _midiChannelBox.Text.Trim());

            var changedHubs = new HashSet<long>();
            // alte Verbindungen dieses Geräts lösen
            foreach (var (hub, slots) in _hubSlots)
                foreach (var s in slots)
                {
                    bool midi = SlotTypes.IsMidi(s.SlotType);
                    if (s.SourceDeviceId == id && id > 0 && SlotTypesFor(true, midi).Contains(s.SlotType)) { s.SourceDeviceId = null; s.SourcePort = ""; changedHubs.Add(hub); }
                    if (s.TargetDeviceId == id && id > 0 && SlotTypesFor(false, midi).Contains(s.SlotType)) { s.TargetDeviceId = null; s.TargetPort = ""; changedHubs.Add(hub); }
                }
            // neue setzen
            foreach (var r in _conn)
            {
                if (r.HubId is not long hub || !_hubSlots.TryGetValue(hub, out var sl)) continue;
                var s = sl.FirstOrDefault(x => x.SlotType == r.SlotType && x.Number == r.Number);
                if (s == null) continue;
                var port = (r.PortBox?.Text ?? r.OwnPort).Trim();
                if (r.Outgoing) { s.SourceDeviceId = id; s.SourcePort = port; }
                else { s.TargetDeviceId = id; s.TargetPort = port; }
                changedHubs.Add(hub);
            }
            foreach (var hub in changedHubs) App.Db.SaveSlots(hub, _hubSlots[hub]);
        }
        catch (Exception ex)
        {
            Dlg.Show(this, "Die Anschlüsse konnten nicht gespeichert werden:\n" + ex.Message, "Anschlüsse im Studio-Plan", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
