using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using FUStudioInventar.Models;

namespace FUStudioInventar.Views;

public partial class EditDeviceWindow : Window
{
    private readonly DeviceDetails _existing;
    private readonly ObservableCollection<EditRow> _specs = new();
    private readonly ObservableCollection<EditRow> _firmware = new();
    private readonly ObservableCollection<EditRow> _links = new();
    private bool _idTouched;
    private bool _settingId;
    private bool _ready;

    public long SavedId { get; private set; }
    public bool Deleted { get; private set; }
    public bool StartLookup { get; private set; }

    public EditDeviceWindow(DeviceDetails existing, string presetStatus = null, string presetCategory = null)
    {
        InitializeComponent();
        _existing = existing;

        // Dialog an kleine Bildschirme / hohe Skalierung anpassen
        var wa = SystemParameters.WorkArea;
        Height = Math.Min(Height, wa.Height - 24);
        Width = Math.Min(Width, wa.Width - 24);
        MinHeight = Math.Min(MinHeight, Height);
        MinWidth = Math.Min(MinWidth, Width);

        var cats = Catalog.Categories.ToList();
        foreach (var c in App.Db.GetDevices().Select(d => d.Category).Distinct())
            if (!string.IsNullOrWhiteSpace(c) && !cats.Contains(c)) cats.Add(c);
        CategoryBox.ItemsSource = cats;
        StatusBox.ItemsSource = Catalog.Statuses;
        ModuleTypeBox.ItemsSource = Catalog.ModuleTypes;

        SpecsList.ItemsSource = _specs;
        FirmwareList.ItemsSource = _firmware;
        LinksList.ItemsSource = _links;

        if (existing == null)
        {
            TitleText.Text = presetStatus == Catalog.StatusWishlist ? "Neuer Wunsch" : "Neues Gerät";
            Title = TitleText.Text;
            DeleteButton.Visibility = Visibility.Collapsed;
            LookupAfterSave.Visibility = Visibility.Visible;
            CategoryBox.SelectedItem = presetCategory ?? "Synthesizer";
            StatusBox.SelectedItem = presetStatus ?? Catalog.StatusInventory;
            ModuleTypeBox.SelectedItem = presetCategory == Catalog.EurorackCategory ? "Eurorack" : "Tischgerät";
            _specs.Add(new EditRow());
            _links.Add(new EditRow { A = "Herstellerseite" });
            _ready = true;
            SuggestId();
        }
        else
        {
            var d = existing.Device;
            TitleText.Text = "Gerät bearbeiten";
            Title = "Bearbeiten – " + d.Name;
            NameBox.Text = d.Name;
            ManufacturerBox.Text = d.Manufacturer;
            _settingId = true;
            InventoryBox.Text = d.InventoryId;
            _settingId = false;
            _idTouched = true;
            CategoryBox.SelectedItem = d.Category;
            StatusBox.SelectedItem = d.Status;
            if (!Catalog.ModuleTypes.Contains(d.ModuleType) && !string.IsNullOrWhiteSpace(d.ModuleType))
                ModuleTypeBox.ItemsSource = Catalog.ModuleTypes.Append(d.ModuleType).ToList();
            ModuleTypeBox.SelectedItem = d.ModuleType;
            PriceBox.Text = d.Price.HasValue ? d.Price.Value.ToString("N2", Fmt.De) : "";
            HpBox.Text = d.Hp?.ToString(CultureInfo.InvariantCulture) ?? "";
            CaseBox.Text = d.CaseName;
            DescriptionBox.Text = d.Description;
            SerialBox.Text = d.SerialNumber;
            PurchaseDateBox.Text = Fmt.FlexDate(d.PurchaseDate);
            DealerBox.Text = d.Dealer;
            WarrantyBox.Text = Fmt.FlexDate(d.WarrantyUntil);
            foreach (var s in existing.Specs) _specs.Add(new EditRow { A = s.Key, B = s.Value });
            foreach (var f in existing.Firmware) _firmware.Add(new EditRow { A = f.Component, B = f.Version, C = f.State });
            foreach (var l in existing.Links) _links.Add(new EditRow { A = l.Title, B = l.Url });
            _ready = true;
        }

        Loaded += (_, _) => NameBox.Focus();
    }

    // ------------------------------------------------------------ Inventar-ID

    private void InventoryBox_TextChanged(object sender, RoutedEventArgs e)
    {
        if (!_settingId && _ready) _idTouched = true;
    }

    private void CategoryOrStatus_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        // Wunsch → gekauft: neue ID vorschlagen
        if (_existing != null && _existing.Device.IsWishlist && (StatusBox.SelectedItem as string) != Catalog.StatusWishlist
            && InventoryBox.Text.StartsWith("WL-", StringComparison.OrdinalIgnoreCase))
            _idTouched = false;
        if (!_idTouched) SuggestId();
        if ((CategoryBox.SelectedItem as string) == Catalog.EurorackCategory && _existing == null)
            ModuleTypeBox.SelectedItem = "Eurorack";
    }

    private void SuggestId()
    {
        var prefix = Catalog.PrefixFor(CategoryBox.SelectedItem as string ?? "", StatusBox.SelectedItem as string ?? "");
        _settingId = true;
        InventoryBox.Text = App.Db.NextInventoryId(prefix, _existing?.Device.Id ?? 0);
        _settingId = false;
    }

    // ------------------------------------------------------------ Zeilen

    private void AddSpec_Click(object sender, RoutedEventArgs e) => _specs.Add(new EditRow());
    private void AddFirmware_Click(object sender, RoutedEventArgs e) => _firmware.Add(new EditRow { A = _firmware.Count == 0 ? "Firmware" : "", C = "Aktuell" });
    private void AddLink_Click(object sender, RoutedEventArgs e) => _links.Add(new EditRow());

    private static EditRow RowOf(object sender) => (sender as FrameworkElement)?.DataContext as EditRow;
    private void RemoveSpec_Click(object sender, RoutedEventArgs e) { if (RowOf(sender) is { } r) _specs.Remove(r); }
    private void RemoveFirmware_Click(object sender, RoutedEventArgs e) { if (RowOf(sender) is { } r) _firmware.Remove(r); }
    private void RemoveLink_Click(object sender, RoutedEventArgs e) { if (RowOf(sender) is { } r) _links.Remove(r); }

    // ------------------------------------------------------------ Kauf & Garantie

    private void PurchaseDate_LostFocus(object sender, RoutedEventArgs e)
    {
        if (Fmt.TryParseFlexDate(PurchaseDateBox.Text, out var stored) && stored.Length > 0)
            PurchaseDateBox.Text = Fmt.FlexDate(stored);
    }

    private void Warranty2_Click(object sender, RoutedEventArgs e) => SetWarrantyYears(2);
    private void Warranty3_Click(object sender, RoutedEventArgs e) => SetWarrantyYears(3);
    private void Warranty5_Click(object sender, RoutedEventArgs e) => SetWarrantyYears(5);

    private void SetWarrantyYears(int years)
    {
        if (!Fmt.TryParseFlexDate(PurchaseDateBox.Text, out var stored) || stored.Length == 0)
        {
            ErrorText.Text = "Bitte zuerst das Kaufdatum eintragen.";
            PurchaseDateBox.Focus();
            return;
        }
        ErrorText.Text = "";
        var p = stored.Split('-');
        int y = int.Parse(p[0], CultureInfo.InvariantCulture) + years;
        WarrantyBox.Text = p.Length switch
        {
            3 => Fmt.FlexDate($"{y:0000}-{p[1]}-{p[2]}".Replace($"{y:0000}-02-29", $"{y:0000}-02-28")),
            2 => Fmt.FlexDate($"{y:0000}-{p[1]}"),
            _ => y.ToString(CultureInfo.InvariantCulture)
        };
    }

    // ------------------------------------------------------------ Speichern / Löschen

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var name = NameBox.Text.Trim();
        if (name.Length == 0) { ErrorText.Text = "Bitte einen Gerätenamen eingeben."; NameBox.Focus(); return; }

        if (!Fmt.TryParsePrice(PriceBox.Text, out var price)) { ErrorText.Text = "Preis ist ungültig."; PriceBox.Focus(); return; }

        int? hp = null;
        if (!string.IsNullOrWhiteSpace(HpBox.Text))
        {
            var hpText = HpBox.Text.Replace("HP", "", StringComparison.OrdinalIgnoreCase).Trim();
            if (!int.TryParse(hpText, out var hpVal) || hpVal <= 0 || hpVal > 200) { ErrorText.Text = "HP muss eine ganze Zahl sein."; HpBox.Focus(); return; }
            hp = hpVal;
        }

        if (!Fmt.TryParseFlexDate(PurchaseDateBox.Text, out var purchase))
        { ErrorText.Text = "Kaufdatum ungültig (z. B. 15.04.2025, 04.2025 oder 2025)."; PurchaseDateBox.Focus(); return; }
        if (!Fmt.TryParseFlexDate(WarrantyBox.Text, out var warranty))
        { ErrorText.Text = "Garantiedatum ungültig (z. B. 15.04.2028)."; WarrantyBox.Focus(); return; }

        var d = _existing?.Device ?? new Device();
        d.SerialNumber = SerialBox.Text.Trim();
        d.PurchaseDate = purchase;
        d.Dealer = DealerBox.Text.Trim();
        d.WarrantyUntil = warranty;
        d.Name = name;
        d.Manufacturer = ManufacturerBox.Text.Trim();
        d.InventoryId = InventoryBox.Text.Trim();
        d.Category = CategoryBox.SelectedItem as string ?? "Sonstiges";
        d.Status = StatusBox.SelectedItem as string ?? Catalog.StatusInventory;
        d.ModuleType = ModuleTypeBox.SelectedItem as string ?? "";
        d.Price = price;
        d.Hp = hp;
        d.CaseName = CaseBox.Text.Trim();
        d.Description = DescriptionBox.Text.Trim();

        SavedId = App.Db.SaveDevice(d,
            _specs.Select(r => new SpecEntry { Key = r.A, Value = r.B }),
            _links.Select(r => new DeviceLink { Title = r.A, Url = r.B }),
            _firmware.Select(r => new FirmwareEntry { Component = r.A, Version = r.B, State = r.C }));

        StartLookup = _existing == null && LookupAfterSave.IsChecked == true;
        DialogResult = true;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_existing == null) return;
        var r = MessageBox.Show($"„{_existing.Device.Name}“ wirklich löschen?\n\nBilder, Dokumente, Firmware-Einträge und Links dieses Geräts werden ebenfalls entfernt.",
            "Gerät löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (r != MessageBoxResult.Yes) return;
        App.Db.DeleteDevice(_existing.Device.Id);
        Deleted = true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
