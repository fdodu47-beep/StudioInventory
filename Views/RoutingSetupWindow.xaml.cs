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
            var (k1, k2) = HubPorts.Kinds(existing.RoutingRole);
            var ports = App.Db.GetPorts(existing.Id);
            Count1Box.Text = ports.Count(p => p.Kind == k1).ToString();
            Count2Box.Text = ports.Count(p => p.Kind == k2).ToString();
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
            RoutingRoles.UsbHub => "usb",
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
            RoutingRoles.Patchbay => ("Anzahl Punkte", "", "24", "24",
                "Jeder Punkt hat oben einen Eingang (Quelle) und unten einen Ausgang (Ziel). Eine Patchbay mit 48 Buchsen je Seite hat 24 Punkte."),
            RoutingRoles.Mixer => ("Eingangskanäle", "Ausgänge (Main, Aux, Subgruppen)", "16", "4",
                "Pro Kanal wird die Quelle eingetragen, pro Ausgang das Ziel."),
            RoutingRoles.UsbHub => ("Upstream-Anschlüsse (zum Rechner)", "USB-Ports", "1", "7",
                "Pro USB-Port das angeschlossene Gerät; der Upstream-Anschluss führt zum Rechner oder zu einem übergeordneten Hub."),
            RoutingRoles.MidiRouter => ("MIDI-Eingänge", "MIDI-Ausgänge", "4", "8",
                "Pro Eingang das sendende Gerät, pro Ausgang das empfangende Gerät; Routen und Kanäle als Notiz."),
            _ => ("Eingänge", "Ausgänge", "2", "4", "Pro Eingang die Quelle, pro Ausgang das Ziel.")
        };
        Count1Label.Text = l1;
        Count2Label.Text = l2;
        ((FrameworkElement)Count2Box.Parent).Visibility = Role == RoutingRoles.Patchbay ? Visibility.Hidden : Visibility.Visible;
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

        var (k1, k2) = HubPorts.Kinds(role);
        if (role == RoutingRoles.Patchbay) n2 = n1;
        int lost = App.Db.CountUsedAbove(id, k1, n1) + App.Db.CountUsedAbove(id, k2, n2);
        if (lost > 0 && Dlg.Show($"{lost} belegte oder beschriftete Anschlüsse fallen durch die kleinere Anzahl weg. Trotzdem übernehmen?",
                "Studio-Plan", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

        App.Db.SetupHub(id, role, n1, n2);
        DeviceId = id;
        DialogResult = true;
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Dlg.Show($"„{_existing.Name}“ aus dem Studio-Plan entfernen? Die nummerierten Anschlüsse und ihre Kabel werden gelöscht – das Gerät selbst bleibt erhalten.",
                "Studio-Plan", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        App.Db.RemoveHub(_existing.Id);
        Removed = true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
