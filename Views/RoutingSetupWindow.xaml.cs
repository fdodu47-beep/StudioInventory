using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Gerät als Patchbay / Mischpult / Audio-Interface / MIDI-Router einrichten oder die Anzahl der Anschlüsse ändern.</summary>
public partial class RoutingSetupWindow : Window
{
    private readonly Device _existing;
    public long DeviceId { get; private set; }
    public bool Removed { get; private set; }

    private sealed record RoleItem(string Role)
    {
        public override string ToString() => Role;
    }

    public RoutingSetupWindow(Device existing = null)
    {
        InitializeComponent();
        _existing = existing;
        RoleBox.ItemsSource = RoutingRoles.All.Select(r => new RoleItem(r)).ToList();

        if (existing != null)
        {
            TitleText.Text = existing.RoutingRole + " bearbeiten";
            RoleBox.SelectedItem = ((List<RoleItem>)RoleBox.ItemsSource).First(r => r.Role == existing.RoutingRole);
            RoleBox.IsEnabled = false;
            DeviceBox.ItemsSource = new List<DeviceChoice> { new() { Id = existing.Id, Name = existing.Name } };
            DeviceBox.SelectedIndex = 0;
            DeviceBox.IsEnabled = false;
            RemoveButton.Visibility = Visibility.Visible;
            var slots = App.Db.GetSlots(existing.Id);
            var (t1, t2) = Types(existing.RoutingRole);
            Count1Box.Text = slots.Count(s => s.SlotType == t1).ToString();
            Count2Box.Text = existing.RoutingRole == RoutingRoles.Patchbay
                ? (existing.RoutingColumns > 0 ? existing.RoutingColumns : 24).ToString()
                : slots.Count(s => s.SlotType == t2).ToString();
        }
        else
        {
            var devices = App.Db.GetDevices()
                .Where(d => string.IsNullOrEmpty(d.RoutingRole) && d.Status != Catalog.StatusSold)
                .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(d => new DeviceChoice { Id = d.Id, Name = d.IsWishlist ? d.Name + "  (Wishlist)" : d.Name })
                .ToList();
            devices.Insert(0, new DeviceChoice { Id = null, Name = "➕  Neues Gerät anlegen …" });
            DeviceBox.ItemsSource = devices;
            RoleBox.SelectedIndex = 0;
        }
        if (existing != null) UpdateLabels(fillDefaults: false);
    }

    private static (string, string) Types(string role) => role switch
    {
        RoutingRoles.Patchbay => (SlotTypes.Patch, null),
        RoutingRoles.Mixer => (SlotTypes.Channel, SlotTypes.Output),
        RoutingRoles.MidiRouter => (SlotTypes.MidiIn, SlotTypes.MidiOut),
        _ => (SlotTypes.Input, SlotTypes.Output)
    };

    private string Role => (RoleBox.SelectedItem as RoleItem)?.Role ?? RoutingRoles.Patchbay;

    private void Role_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded && _existing != null) return;
        UpdateLabels(fillDefaults: true);
        if (_existing == null) PreselectDevice();
    }

    /// <summary>Passendes vorhandenes Gerät vorschlagen (z. B. das Audio-Interface).</summary>
    private void PreselectDevice()
    {
        if (DeviceBox.ItemsSource is not List<DeviceChoice> list) return;
        var cat = Role switch
        {
            RoutingRoles.Interface => "audio-interface",
            RoutingRoles.Mixer => "mix",
            RoutingRoles.Patchbay => "patch",
            _ => "midi"
        };
        var all = App.Db.GetDevices();
        var match = list.FirstOrDefault(c => c.Id.HasValue &&
            all.FirstOrDefault(d => d.Id == c.Id)?.Category?.ToLowerInvariant().Contains(cat) == true);
        DeviceBox.SelectedItem = match ?? list[0];
        Device_Changed(DeviceBox, null);
    }

    private void Device_Changed(object sender, SelectionChangedEventArgs e)
    {
        NewDevicePanel.Visibility = DeviceBox.SelectedItem is DeviceChoice { Id: null } && _existing == null
            ? Visibility.Visible : Visibility.Collapsed;
        if (_existing == null && DeviceBox.SelectedItem is DeviceChoice { Id: { } id })
        {
            var d = App.Db.GetDevice(id);
            // bekannte Geräte: sinnvolle Vorgaben
            if (d != null && d.Name.Contains("UMC204", StringComparison.OrdinalIgnoreCase)) { Count1Box.Text = "2"; Count2Box.Text = "4"; }
            if (d != null && d.Name.Contains("XR18", StringComparison.OrdinalIgnoreCase)) { Count1Box.Text = "18"; Count2Box.Text = "8"; }
        }
    }

    private void UpdateLabels(bool fillDefaults)
    {
        (string l1, string l2, string d1, string d2, string hint) = Role switch
        {
            RoutingRoles.Patchbay => ("Anzahl Punkte", "Punkte pro Reihe", "48", "24",
                "Jeder Punkt hat oben (Rückseite) die Quelle und unten das Ziel. Übliche Größen: 48 Punkte in 2 Reihen à 24."),
            RoutingRoles.Mixer => ("Eingangskanäle", "Ausgänge (Main, Aux, Subgruppen)", "16", "4",
                "Pro Kanal wird die Quelle eingetragen, pro Ausgang das Ziel."),
            RoutingRoles.MidiRouter => ("MIDI-Eingänge", "MIDI-Ausgänge", "4", "8",
                "Pro Eingang das sendende Gerät, pro Ausgang das empfangende Gerät; Routen und Kanäle als Notiz."),
            _ => ("Eingänge", "Ausgänge", "2", "4", "Pro Eingang die Quelle, pro Ausgang das Ziel.")
        };
        Count1Label.Text = l1;
        Count2Label.Text = l2;
        HintText.Text = hint;
        if (fillDefaults) { Count1Box.Text = d1; Count2Box.Text = d2; }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(Count1Box.Text.Trim(), out var n1) || n1 < 1 || n1 > 256)
        { ErrorText.Text = $"„{Count1Label.Text}“: bitte eine Zahl von 1 bis 256."; return; }
        if (!int.TryParse(Count2Box.Text.Trim(), out var n2) || n2 < 0 || n2 > 256)
        { ErrorText.Text = $"„{Count2Label.Text}“: bitte eine Zahl von 0 bis 256."; return; }

        var role = Role;
        long id;
        if (_existing != null) id = _existing.Id;
        else if (DeviceBox.SelectedItem is DeviceChoice { Id: { } sel }) id = sel;
        else
        {
            var name = NameBox.Text.Trim();
            if (name.Length == 0) { ErrorText.Text = "Bitte das Modell des neuen Geräts angeben."; NameBox.Focus(); return; }
            var category = role == RoutingRoles.Mixer ? "Mixer" : role;
            var dev = new Device
            {
                Name = name,
                Manufacturer = ManufacturerBox.Text.Trim(),
                Category = category,
                Status = Catalog.StatusInventory,
                InventoryId = App.Db.NextInventoryId(Catalog.PrefixFor(category, Catalog.StatusInventory)),
            };
            id = App.Db.SaveDevice(dev, new List<SpecEntry>(), new List<DeviceLink>(), new List<FirmwareEntry>());
        }

        var (t1, t2) = Types(role);
        var slots = App.Db.GetSlots(id).Where(s => s.SlotType == t1 || s.SlotType == t2).ToList();
        int cols = role == RoutingRoles.Patchbay ? n2 : 0;
        int want2 = role == RoutingRoles.Patchbay ? 0 : n2;

        var lost = slots.Where(s => (s.SlotType == t1 && s.Number > n1) || (s.SlotType == t2 && s.Number > want2)).Where(s => !s.IsEmpty).ToList();
        if (lost.Count > 0 && Dlg.Show($"{lost.Count} belegte Einträge fallen durch die kleinere Anzahl weg. Trotzdem übernehmen?",
                "Studio-Plan", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

        var result = new List<RoutingSlot>();
        result.AddRange(Fill(slots, id, t1, n1, role));
        if (t2 != null) result.AddRange(Fill(slots, id, t2, want2, role));

        App.Db.SetRoutingRole(id, role, cols);
        App.Db.SaveSlots(id, result);
        DeviceId = id;
        DialogResult = true;
    }

    private static IEnumerable<RoutingSlot> Fill(List<RoutingSlot> existing, long deviceId, string type, int count, string role)
    {
        for (int i = 1; i <= count; i++)
        {
            var s = existing.FirstOrDefault(x => x.SlotType == type && x.Number == i);
            yield return s ?? new RoutingSlot
            {
                DeviceId = deviceId,
                SlotType = type,
                Number = i,
                Label = DefaultLabel(type, i, role),
                Mode = type == SlotTypes.Patch ? RoutingRoles.PatchModes[1] : type is SlotTypes.MidiIn or SlotTypes.MidiOut ? RoutingRoles.MidiConnectors[0] : "",
            };
        }
    }

    private static string DefaultLabel(string type, int i, string role) => type switch
    {
        SlotTypes.Input => "Eingang " + i,
        SlotTypes.Output when role == RoutingRoles.Mixer => i switch { 1 => "Main L", 2 => "Main R", _ => "Aux " + (i - 2) },
        SlotTypes.Output => "Ausgang " + i,
        _ => ""
    };

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Dlg.Show($"„{_existing.Name}“ aus dem Studio-Plan entfernen? Die eingetragene Belegung wird gelöscht – das Gerät selbst bleibt erhalten.",
                "Studio-Plan", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        App.Db.SetRoutingRole(_existing.Id, "", 0);
        Removed = true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
