using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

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
    /// <summary>Zielpreis aus einer Telegram-Nachricht – wird nicht durch den Shop-Preis ersetzt.</summary>
    private double? _presetPrice;
    public bool Deleted { get; private set; }
    public bool StartLookup { get; private set; }

    private DownloadedImage _thomannImage;
    private bool _thomannBusy;
    private bool _fromClipboard;

    public EditDeviceWindow(DeviceDetails existing, string presetStatus = null, string presetCategory = null, string thomannUrl = null,
        string presetName = null, double? presetPrice = null)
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

        BuildConnections();
        BuildRack();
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

            ThomannPanel.Visibility = Visibility.Visible;
            BuildShopSearch();
            // Liegt ein Shop-Link in der Zwischenablage, wird er automatisch übernommen und abgerufen
            // Wunsch vom Handy (Telegram, ab 1.36.0): Name und Zielpreis vorbelegen, Zwischenablage nicht auswerten
            if (!string.IsNullOrWhiteSpace(presetName)) NameBox.Text = presetName;
            if (presetPrice.HasValue) PriceBox.Text = presetPrice.Value.ToString("N2", Fmt.UI);
            _presetPrice = presetPrice;
            bool fromPhone = presetName != null || presetPrice.HasValue;
            var fromClipboard = false;
            if (string.IsNullOrWhiteSpace(thomannUrl) && !fromPhone)
            {
                thomannUrl = ShopClipboard.Url();
                fromClipboard = thomannUrl.Length > 0;
            }
            if (!string.IsNullOrWhiteSpace(thomannUrl))
            {
                ThomannUrlBox.Text = thomannUrl;
                if (Shops.IsWebUrl(thomannUrl))
                    Loaded += (_, _) =>
                    {
                        _fromClipboard = fromClipboard;
                        ThomannFetch_Click(this, new RoutedEventArgs());
                    };
            }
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
            PriceBox.Text = d.Price.HasValue ? d.Price.Value.ToString("N2", Fmt.UI) : "";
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

        Loaded += (_, _) =>
        {
            if (thomannUrl != null && !Shops.IsWebUrl(thomannUrl)) ThomannUrlBox.Focus();
            else NameBox.Focus();
        };
    }

    // ------------------------------------------------------------ Inventar-ID

    private void InventoryBox_TextChanged(object sender, RoutedEventArgs e)
    {
        if (!_settingId && _ready) _idTouched = true;
    }

    private void CategoryOrStatus_Changed(object sender, RoutedEventArgs e)
    {
        UpdatePlanDefault();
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

    // ------------------------------------------------------------ Favoriten-Shops: Suche nach dem Gerätenamen

    private void BuildShopSearch()
    {
        ShopSearchPanel.Children.Clear();
        var favs = Shops.Favorites.ToList();
        ShopSearchPanel.Visibility = favs.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (favs.Count == 0) return;
        ShopSearchPanel.Children.Add(new TextBlock { Text = "Noch kein Link? Suchen:", Style = (Style)FindResource("Muted"), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        foreach (var shop in favs)
        {
            var b = new Button { Style = (Style)FindResource("LinkButton"), Content = $"Bei {shop.Name} suchen", FontSize = 12.5, Margin = new Thickness(0, 0, 16, 0), ToolTip = "Sucht den eingetragenen Gerätenamen im Shop – Link der Produktseite dann kopieren" };
            var s = shop;
            b.Click += (_, _) =>
            {
                var q = string.Join(" ", new[] { ManufacturerBox.Text, NameBox.Text }.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()).Trim();
                if (NameBox.Text.Trim().Length > 0 && ManufacturerBox.Text.Trim().Length > 0 && NameBox.Text.StartsWith(ManufacturerBox.Text.Trim(), StringComparison.OrdinalIgnoreCase)) q = NameBox.Text.Trim();
                if (q.Length == 0) { ThomannStatus.Text = "Bitte zuerst Name oder Hersteller eingeben."; NameBox.Focus(); return; }
                Shell.Open(Shops.SearchLink(s, q));
            };
            ShopSearchPanel.Children.Add(b);
        }
    }

    /// <summary>Beim Zurückkehren ins Fenster (z. B. nach dem Kopieren eines Links im Browser) den Link übernehmen.</summary>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (ThomannPanel.Visibility != Visibility.Visible || _thomannBusy) return;
        var url = ShopClipboard.Url();
        if (url.Length > 0 && !string.Equals(url, _lastClipboardUrl, StringComparison.OrdinalIgnoreCase) && !string.Equals(url, ThomannUrlBox.Text.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            _lastClipboardUrl = url;
            ThomannUrlBox.Text = url;
            _fromClipboard = true;
            ThomannFetch_Click(this, new RoutedEventArgs());
        }
    }

    private string _lastClipboardUrl;

    // ------------------------------------------------------------ Aus einem Shop übernehmen

    private void ThomannUrl_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { e.Handled = true; ThomannFetch_Click(sender, e); }
    }

    private async void ThomannFetch_Click(object sender, RoutedEventArgs e)
    {
        if (_thomannBusy) return;
        var url = ThomannUrlBox.Text.Trim();
        if (!Shops.IsWebUrl(url))
        {
            ThomannStatus.Text = "Bitte den Link zu einer Produktseite einfügen (z. B. von Thomann oder Music Store).";
            ThomannUrlBox.Focus();
            return;
        }
        _thomannBusy = true;
        ThomannFetchButton.IsEnabled = false;
        ThomannStatus.Text = "Lade Produktseite …";
        Mouse.OverrideCursor = Cursors.AppStarting;
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var p = await ShopImport.FetchAsync(url, cts.Token);
            Apply(p);

            _thomannImage = null;
            ThomannImageBorder.Visibility = Visibility.Collapsed;
            foreach (var img in p.ImageUrls.Take(3))
            {
                ThomannStatus.Text = "Lade Produktfoto …";
                _thomannImage = await OnlineLookup.DownloadImageAsync(img, cts.Token);
                if (_thomannImage != null) break;
            }
            if (_thomannImage != null)
            {
                ThomannImage.Source = _thomannImage.Preview;
                ThomannImageBorder.Visibility = Visibility.Visible;
            }

            var found = new List<string>();
            if (p.Price.HasValue) found.Add("Preis");
            if (p.Specs.Count > 0) found.Add($"{p.Specs.Count} technische Daten");
            if (_thomannImage != null) found.Add("Foto");
            ThomannStatus.Text = p.FromPage
                ? "Übernommen: Name, Hersteller" + (found.Count > 0 ? ", " + string.Join(", ", found) : "") + ". Bitte prüfen und speichern."
                : "Die Produktseite ließ sich nicht lesen (" + p.Problem + "). Name und Hersteller wurden aus dem Link abgeleitet – "
                  + "„Nach dem Speichern online recherchieren“ ergänzt Bild, Daten und Preis.";
            if (p.FromPage && !Shops.IsShopUrl(url))
                ThomannStatus.Text += " Tipp: Diesen Shop unter Einstellungen → Shops eintragen, dann werden kopierte Links automatisch übernommen.";
            if (_fromClipboard)
            {
                ThomannStatus.Text = "Link aus der Zwischenablage übernommen. " + ThomannStatus.Text;
                _fromClipboard = false;
            }
            LookupAfterSave.IsChecked = !p.FromPage;
        }
        catch (OperationCanceledException)
        {
            ThomannStatus.Text = "Abruf abgebrochen (Zeitüberschreitung).";
        }
        catch (Exception ex)
        {
            ThomannStatus.Text = "Abruf fehlgeschlagen: " + ex.Message;
        }
        finally
        {
            Mouse.OverrideCursor = null;
            ThomannFetchButton.IsEnabled = true;
            _thomannBusy = false;
        }
    }

    /// <summary>Übernimmt die gelesenen Daten ins Formular (vorhandene Eingaben werden ersetzt).</summary>
    /// <summary>Neues Gerät aus einer Rechnungsposition vorbelegen (Name, Hersteller, Kategorie, Preis, Kaufdaten).</summary>
    public void PrefillFromInvoice(ParsedInvoice inv, InvoiceItem item, double? price, bool takeWarranty)
    {
        var known = App.Db.GetDevices().Select(d => d.Manufacturer).Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(m => m.Length).ToList();
        var man = known.FirstOrDefault(m => item.Name.StartsWith(m + " ", StringComparison.OrdinalIgnoreCase))
                  ?? item.Name.Split(' ').FirstOrDefault() ?? "";
        var p = new ShopProduct
        {
            Name = item.Name.TrimEnd(' ', '…'), Manufacturer = man, Price = price,
            Description = item.Text, ArticleNumber = inv.Vendor == "Thomann" ? item.ArticleNumber : ""
        };
        p.Category = ShopImport.GuessCategory(p);
        if (string.IsNullOrEmpty(p.Category)) p.Category = "Sonstiges";
        Apply(p);
        if (item.Text.Length > 0)
            DescriptionBox.Text = item.Text.Length > 600 ? item.Text[..600].Trim() + " …" : item.Text;
        if (inv.Vendor == "Amazon" && item.ArticleNumber.Length > 0 && !_specs.Any(r => r.A == "ASIN"))
            _specs.Add(new EditRow { A = "ASIN", B = item.ArticleNumber });
        if (item.IsBStock && !_specs.Any(r => r.A == "Zustand")) _specs.Add(new EditRow { A = "Zustand", B = "B-Stock" });
        PurchaseDateBox.Text = inv.DisplayDate;
        DealerBox.Text = inv.Dealer;
        if (takeWarranty && DateTime.TryParseExact(inv.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            WarrantyBox.Text = Fmt.Date(d.AddMonths(inv.WarrantyMonths));
        ThomannPanel.Visibility = Visibility.Collapsed;
        LookupAfterSave.IsChecked = false;
        TitleText.Text = "Neues Gerät aus " + inv.Title;
    }

    private void Apply(ShopProduct p)
    {
        if (!string.IsNullOrWhiteSpace(p.Name)) NameBox.Text = p.Name;
        if (!string.IsNullOrWhiteSpace(p.Manufacturer)) ManufacturerBox.Text = p.Manufacturer;
        if (p.Price.HasValue && !_presetPrice.HasValue) PriceBox.Text = p.Price.Value.ToString("N2", Fmt.UI);

        if (!string.IsNullOrWhiteSpace(p.Category))
        {
            if (CategoryBox.ItemsSource is List<string> cats && !cats.Contains(p.Category))
            {
                cats.Add(p.Category);
                CategoryBox.ItemsSource = null;
                CategoryBox.ItemsSource = cats;
            }
            CategoryBox.SelectedItem = p.Category;
        }
        if (p.Category == Catalog.EurorackCategory) ModuleTypeBox.SelectedItem = "Eurorack";

        var desc = p.Features.Count > 0 && p.Specs.Count > 0
            ? string.Join("\n", p.Features.Take(12).Select(f => "• " + f))
            : p.Description;
        if (!string.IsNullOrWhiteSpace(desc)) DescriptionBox.Text = desc;

        if (p.Specs.Count > 0)
        {
            foreach (var empty in _specs.Where(r => string.IsNullOrWhiteSpace(r.A) && string.IsNullOrWhiteSpace(r.B)).ToList()) _specs.Remove(empty);
            foreach (var (k, v) in p.Specs.Take(30))
                if (!_specs.Any(r => string.Equals(r.A, k, StringComparison.OrdinalIgnoreCase))) _specs.Add(new EditRow { A = k, B = v });
        }
        var shop = string.IsNullOrWhiteSpace(p.ShopName) ? "Thomann" : p.ShopName;
        var artKey = shop + "-Artikelnr.";
        if (!string.IsNullOrWhiteSpace(p.ArticleNumber) && !_specs.Any(r => r.A == artKey))
            _specs.Add(new EditRow { A = artKey, B = p.ArticleNumber });

        if (!string.IsNullOrWhiteSpace(p.Url))
        {
            foreach (var empty in _links.Where(r => string.IsNullOrWhiteSpace(r.B)).ToList()) _links.Remove(empty);
            if (!_links.Any(r => string.Equals(r.B, p.Url, StringComparison.OrdinalIgnoreCase)))
                _links.Insert(0, new EditRow { A = $"Bei {shop} ansehen", B = p.Url });
        }

        // gekauft (nicht Wunsch): Händler vorbelegen
        if ((StatusBox.SelectedItem as string) != Catalog.StatusWishlist && string.IsNullOrWhiteSpace(DealerBox.Text))
            DealerBox.Text = shop;
    }

    // ------------------------------------------------------------ Kauf & Garantie

    private void PurchaseDate_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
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

        if (!ConfirmConnections()) return;
        if (!ConfirmRack()) return;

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

        SaveConnections(SavedId);
        SaveRack(SavedId);
        StartLookup = _existing == null && LookupAfterSave.IsChecked == true;

        // Produktfoto aus dem Shop speichern
        if (_existing == null && _thomannImage != null)
        {
            try
            {
                var path = FileStore.SaveImageBytes(SavedId, _thomannImage.Bytes, _thomannImage.Extension);
                App.Db.AddImage(SavedId, path);
            }
            catch { /* Bild ist optional */ }
        }
        DialogResult = true;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_existing == null) return;
        var r = Dlg.Show($"„{_existing.Device.Name}“ wirklich löschen?\n\nBilder, Dokumente, Firmware-Einträge und Links dieses Geräts werden ebenfalls entfernt.",
            "Gerät löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (r != MessageBoxResult.Yes) return;
        App.Db.DeleteDevice(_existing.Device.Id);
        Deleted = true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
