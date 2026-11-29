using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using Microsoft.Win32;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Software anlegen / bearbeiten.</summary>
public partial class SoftwareEditWindow : Window
{
    private readonly Software _sw;
    private readonly bool _isNew;
    private readonly ObservableCollection<EditRow> _links = new();
    private readonly List<SoftwareDocument> _docs = new();
    private readonly List<string> _pendingDocs = new();
    private readonly List<long> _removedDocs = new();
    private readonly Dictionary<string, CheckBox> _pcs = new();
    private readonly List<long> _deviceIds = new();
    private readonly List<SoftwareInstaller> _installers = new();
    private List<DeviceChoice> _allDevices = new();
    private bool _renderingDevices;

    /// <summary>Verknüpfte Geräte als Chips (× entfernt), darunter Auswahl zum Hinzufügen.</summary>
    private void RenderDevices()
    {
        _renderingDevices = true;
        DeviceChips.Children.Clear();
        foreach (var id in _deviceIds)
        {
            var name = _allDevices.FirstOrDefault(d => d.Id == id)?.Name ?? App.Db.GetDevice(id)?.Name ?? "?";
            var chip = new Border { Style = (Style)FindResource("Chip"), Margin = new Thickness(0, 0, 8, 6), Padding = new Thickness(10, 4, 4, 4) };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Text = name, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center });
            var x = new Button { Style = (Style)FindResource("IconButton"), Content = "\uE711", FontSize = 10, Width = 24, Height = 24, Margin = new Thickness(6, 0, 0, 0), ToolTip = Loc.T("Verknüpfung entfernen") };
            var devId = id;
            x.Click += (_, _) => { _deviceIds.Remove(devId); RenderDevices(); };
            sp.Children.Add(x);
            chip.Child = sp;
            DeviceChips.Children.Add(chip);
        }
        DeviceChips.Visibility = _deviceIds.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        var choices = new List<DeviceChoice> { new() { Id = null, Name = _deviceIds.Count == 0 ? "– kein Gerät (hinzufügen …) –" : "+ weiteres Gerät hinzufügen …" } };
        choices.AddRange(_allDevices.Where(d => d.Id is long i && !_deviceIds.Contains(i)));
        DeviceBox.ItemsSource = choices;
        DeviceBox.SelectedIndex = 0;
        _renderingDevices = false;
    }

    private void DeviceBox_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_renderingDevices || DeviceBox.SelectedItem is not DeviceChoice { Id: long id }) return;
        _deviceIds.Add(id);
        Dispatcher.BeginInvoke(new Action(RenderDevices));
    }

    /// <param name="id">0 = neue Software</param>
    /// <param name="deviceId">optional: bei neuer Software direkt mit diesem Gerät verknüpfen</param>
    public SoftwareEditWindow(long id, long? deviceId = null, string installer = null, string name = null, string version = null)
    {
        InitializeComponent();
        _sw = id > 0 ? App.Db.GetSoftware(id) : null;
        _isNew = _sw == null;
        var s = _sw ?? new Software
        {
            DeviceId = deviceId,
            InstallerPath = installer ?? "",
            Name = name ?? "",
            Version = version ?? "",
            Status = "Aktiv",
            InstalledOn = ""
        };

        TitleText.Text = _isNew ? "Neue Software" : s.Name;
        DeleteButton.Visibility = _isNew ? Visibility.Collapsed : Visibility.Visible;

        TypeBox.ItemsSource = SoftwareCatalog.Types;
        FormatBox.ItemsSource = WithCurrent(SoftwareCatalog.Formats, s.Format);
        StatusBox.ItemsSource = SoftwareCatalog.Statuses;
        LicenseTypeBox.ItemsSource = SoftwareCatalog.LicenseTypes;
        ManagerBox.ItemsSource = WithCurrent(SoftwareCatalog.Managers, s.LicenseManager);

        if (s.DeviceIds.Count == 0 && s.DeviceId is long dev0) s.DeviceIds.Add(dev0);
        _deviceIds.AddRange(s.DeviceIds);
        _allDevices = App.Db.GetDevices()
            .Where(d => !d.IsWishlist && (d.Status != Catalog.StatusSold || s.DeviceIds.Contains(d.Id)))
            .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new DeviceChoice { Id = d.Id, Name = d.Name }).ToList();
        RenderDevices();

        var installed = SoftwareView.InstalledList(s).ToList();
        foreach (var pc in SoftwareCatalog.Computers.Concat(installed).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            bool here = string.Equals(pc, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
            var cb = new CheckBox
            {
                Content = here ? pc + "  (dieser Rechner)" : pc,
                Tag = pc,
                Margin = new Thickness(0, 4, 26, 4),
                // neue Software: aktuellen Rechner vorbelegen
                IsChecked = installed.Contains(pc, StringComparer.OrdinalIgnoreCase) || (_isNew && here)
            };
            _pcs[pc] = cb;
            PcPanel.Children.Add(cb);
        }

        NameBox.Text = s.Name;
        ManufacturerBox.Text = s.Manufacturer;
        VersionBox.Text = s.Version;
        TypeBox.SelectedItem = SoftwareCatalog.Types.Contains(s.Type) ? s.Type : "Sonstiges";
        FormatBox.SelectedItem = Pick(FormatBox, s.Format);
        StatusBox.SelectedItem = SoftwareCatalog.Statuses.Contains(s.Status) ? s.Status : "Aktiv";
        CategoryBox.Text = s.Category;

        ManagerBox.SelectedItem = Pick(ManagerBox, s.LicenseManager);
        LicenseTypeBox.SelectedItem = SoftwareCatalog.LicenseTypes.Contains(s.LicenseType) ? s.LicenseType : "Kauf";
        ActUsedBox.Text = s.ActivationsUsed?.ToString(CultureInfo.InvariantCulture) ?? "";
        ActTotalBox.Text = s.ActivationsTotal?.ToString(CultureInfo.InvariantCulture) ?? "";
        KeyHidden.Password = s.LicenseKey;
        KeyBox.Text = s.LicenseKey;
        AccountBox.Text = s.AccountEmail;
        TransferableBox.IsChecked = s.Transferable;
        RenewalBox.Text = Fmt.FlexDate(s.SubscriptionRenewal);
        AboCostBox.Text = s.SubscriptionCostYear?.ToString("0.00", Fmt.UI) ?? "";
        NoticeBox.Text = s.CancelNoticeDays?.ToString(CultureInfo.InvariantCulture) ?? "";

        PurchaseBox.Text = Fmt.FlexDate(s.PurchaseDate);
        DealerBox.Text = s.Dealer;
        PriceBox.Text = s.Price?.ToString("0.00", Fmt.UI) ?? "";
        UpdatesBox.Text = Fmt.FlexDate(s.FreeUpdatesUntil);

        InstallPathBox.Text = s.InstallPath;
        SizeBox.Text = s.SizeGb?.ToString("0.##", Fmt.UI) ?? "";
        _installers.AddRange(s.Installers.Select(i => new SoftwareInstaller
            { Id = i.Id, Path = i.Path, PlatformOverride = i.PlatformOverride, Version = i.Version, AddedAt = i.AddedAt }));
        if (_installers.Count == 0 && !string.IsNullOrWhiteSpace(s.InstallerPath)) _installers.Add(new SoftwareInstaller { Path = s.InstallerPath });
        RenderInstallers();
        DownloadBox.Text = s.DownloadUrl;
        RequirementsBox.Text = s.Requirements;
        NotesBox.Text = s.Notes;

        if (!_isNew)
        {
            foreach (var l in App.Db.GetSoftwareLinks(s.Id)) _links.Add(new EditRow { A = l.Title, B = l.Url });
            _docs.AddRange(App.Db.GetSoftwareDocuments(s.Id));
        }
        LinksList.ItemsSource = _links;
        _links.CollectionChanged += (_, _) => NoLinks.Visibility = _links.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        NoLinks.Visibility = _links.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RenderDocs();
        UpdateAbo();

        // nie höher als der freie Bildschirm, damit die Fußleiste mit „Speichern“ sichtbar bleibt
        var wa = SystemParameters.WorkArea;
        MaxHeight = wa.Height;
        if (Height > wa.Height - 16) Height = wa.Height - 16;

        Loaded += (_, _) => { NameBox.Focus(); NameBox.CaretIndex = NameBox.Text.Length; };
    }

    // ------------------------------------------------------------ Auswahllisten (leerer Eintrag = „–“)

    private const string None = "–";

    private static List<string> WithCurrent(IEnumerable<string> items, string current)
    {
        var list = new List<string> { None };
        list.AddRange(items.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (!string.IsNullOrWhiteSpace(current) && !list.Contains(current)) list.Add(current.Trim());
        return list;
    }

    private static string Pick(ComboBox box, string value) =>
        string.IsNullOrWhiteSpace(value) ? None : value.Trim();

    private static string Value(ComboBox box) =>
        box.SelectedItem is string v && v != None ? v : "";

    // ------------------------------------------------------------ Lizenz

    private void LicenseType_Changed(object sender, SelectionChangedEventArgs e) => UpdateAbo();

    private void UpdateAbo()
    {
        if (AboPanel == null) return;
        AboPanel.Visibility = (LicenseTypeBox.SelectedItem as string) == "Abo" ? Visibility.Visible : Visibility.Collapsed;
    }

    private string CurrentKey => KeyBox.Visibility == Visibility.Visible ? KeyBox.Text : KeyHidden.Password;

    private void ShowKey_Click(object sender, RoutedEventArgs e)
    {
        if (KeyBox.Visibility == Visibility.Visible)
        {
            KeyHidden.Password = KeyBox.Text;
            KeyBox.Visibility = Visibility.Collapsed;
            KeyHidden.Visibility = Visibility.Visible;
            ShowKeyButton.Content = "";
        }
        else
        {
            KeyBox.Text = KeyHidden.Password;
            KeyHidden.Visibility = Visibility.Collapsed;
            KeyBox.Visibility = Visibility.Visible;
            ShowKeyButton.Content = "";
        }
    }

    private void CopyKey_Click(object sender, RoutedEventArgs e)
    {
        var k = CurrentKey;
        if (string.IsNullOrWhiteSpace(k)) return;
        try { Clipboard.SetText(k); ErrorText.Foreground = (Brush)FindResource("TextMutedBrush"); ErrorText.Text = "Schlüssel kopiert"; }
        catch { /* Zwischenablage belegt */ }
    }

    // ------------------------------------------------------------ Installation

    private void BrowseInstaller_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = Loc.T("Installer auswählen"),
            Multiselect = true,
            Filter = Loc.T("Installer (*.exe;*.msi;*.zip;*.iso;*.dmg;*.pkg;*.deb;*.AppImage)|*.exe;*.msi;*.zip;*.iso;*.dmg;*.pkg;*.deb;*.AppImage|Alle Dateien (*.*)|*.*")
        };
        var last = _installers.LastOrDefault()?.Path;
        var start = !string.IsNullOrWhiteSpace(last) ? Path.GetDirectoryName(last) : Services.FileLibrary.Software;
        try { if (start != null && Directory.Exists(start)) dlg.InitialDirectory = Path.GetFullPath(start); } catch { }
        if (dlg.ShowDialog(this) != true) return;
        foreach (var f in dlg.FileNames)
        {
            if (_installers.Any(i => string.Equals(i.Path, f, StringComparison.OrdinalIgnoreCase))) continue;
            _installers.Add(new SoftwareInstaller { Path = f, AddedAt = DateTime.Now });
            // Version aus dem Dateinamen übernehmen, wenn noch leer (z. B. OXI_Desktop_v2.1.0_Installer.exe)
            if (string.IsNullOrWhiteSpace(VersionBox.Text))
            {
                var m = System.Text.RegularExpressions.Regex.Match(Path.GetFileName(f), @"v?(\d+\.\d+(?:\.\d+){0,2})");
                if (m.Success) VersionBox.Text = m.Groups[1].Value;
            }
        }
        RenderInstallers();
    }

    /// <summary>Installer-Liste: Datei, Plattform (änderbar), Version, Explorer, Entfernen.</summary>
    private void RenderInstallers()
    {
        InstallersPanel.Children.Clear();
        foreach (var inst in _installers.OrderBy(i => InstallerPlatforms.Order(i.Platform)).ThenBy(i => i.FileName, StringComparer.CurrentCultureIgnoreCase))
        {
            var i = inst;
            var g = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var open = new Button { Style = (Style)FindResource("LinkButton"), HorizontalAlignment = HorizontalAlignment.Left, ToolTip = i.Path };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Style = (Style)FindResource("Icon"), Text = "\uE896", Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = i.FileName, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            var info = new List<string>();
            if (!string.IsNullOrWhiteSpace(i.VersionText)) info.Add("v" + i.VersionText.TrimStart('v', 'V'));
            if (i.Id == 0 && !Services.FileLibrary.IsInLibrary(i.Path)) info.Add("wird beim Speichern abgelegt");
            else if (!File.Exists(i.Path)) info.Add("Datei fehlt");
            if (info.Count > 0)
                sp.Children.Add(new TextBlock { Text = "   " + string.Join("  ·  ", info), Style = (Style)FindResource("Muted"), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center });
            open.Content = sp;
            open.Click += (_, _) => { if (File.Exists(i.Path)) Shell.ShowInExplorer(i.Path); else ShowError("Installer nicht gefunden."); };
            g.Children.Add(open);

            var box = new ComboBox { Width = 170, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                ToolTip = Loc.T("Plattform (an Endung bzw. Dateiname erkannt, änderbar)") };
            foreach (var pl in InstallerPlatforms.All) box.Items.Add(new ComboBoxItem { Content = Loc.T(InstallerPlatforms.Name(pl)), Tag = pl });
            box.SelectedIndex = Array.IndexOf(InstallerPlatforms.All, i.Platform) is var ix and >= 0 ? ix : 3;
            box.SelectionChanged += (_, _) =>
            {
                var pl = (box.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
                i.PlatformOverride = pl == InstallerPlatforms.Detect(i.Path) ? "" : (pl.Length == 0 ? "-" : pl);
            };
            Grid.SetColumn(box, 1);
            g.Children.Add(box);

            var ex = new Button { Style = (Style)FindResource("IconButton"), Content = "\uE838", ToolTip = Loc.T("Im Explorer zeigen"), Margin = new Thickness(6, 0, 0, 0) };
            ex.Click += (_, _) => { if (File.Exists(i.Path)) Shell.ShowInExplorer(i.Path); else ShowError("Installer nicht gefunden."); };
            Grid.SetColumn(ex, 2);
            g.Children.Add(ex);

            var rm = new Button { Style = (Style)FindResource("RowRemove"), ToolTip = Loc.T("Aus der Liste entfernen (die Datei bleibt erhalten)") };
            rm.Click += (_, _) => { _installers.Remove(i); RenderInstallers(); };
            Grid.SetColumn(rm, 3);
            g.Children.Add(rm);
            InstallersPanel.Children.Add(g);
        }
        NoInstallers.Visibility = _installers.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OpenDownload_Click(object sender, RoutedEventArgs e)
    {
        var u = DownloadBox.Text.Trim();
        if (u.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Shell.Open(u);
    }

    // ------------------------------------------------------------ Links

    private void AddLink_Click(object sender, RoutedEventArgs e) => _links.Add(new EditRow());

    private void RemoveLink_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is EditRow r) _links.Remove(r);
    }

    // ------------------------------------------------------------ Dokumente

    private void AddDoc_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = Loc.T("Beleg / Dokument hinzufügen"), Multiselect = true, Filter = Loc.T("Alle Dateien (*.*)|*.*") };
        if (dlg.ShowDialog(this) != true) return;
        _pendingDocs.AddRange(dlg.FileNames);
        RenderDocs();
    }

    private void RenderDocs()
    {
        DocsPanel.Children.Clear();
        foreach (var d in _docs.Where(d => !_removedDocs.Contains(d.Id)))
            DocsPanel.Children.Add(DocRow(d.Title, d.DocType, d.Path, () => { _removedDocs.Add(d.Id); RenderDocs(); }));
        foreach (var p in _pendingDocs.ToList())
            DocsPanel.Children.Add(DocRow(Path.GetFileName(p), GuessDocType(p) + " · wird beim Speichern abgelegt", p, () => { _pendingDocs.Remove(p); RenderDocs(); }));
        NoDocs.Visibility = DocsPanel.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private UIElement DocRow(string title, string type, string path, Action remove)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var open = new Button { Style = (Style)FindResource("LinkButton"), HorizontalAlignment = HorizontalAlignment.Left, ToolTip = path };
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(new TextBlock { Style = (Style)FindResource("Icon"), Text = "", Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        sp.Children.Add(new TextBlock { Text = "   " + type, Style = (Style)FindResource("Muted"), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center });
        open.Content = sp;
        open.Click += (_, _) => { if (File.Exists(path)) Shell.Open(path); else ShowError("Datei nicht gefunden."); };
        g.Children.Add(open);
        var rm = new Button { Style = (Style)FindResource("RowRemove") };
        rm.Click += (_, _) => remove();
        Grid.SetColumn(rm, 2);
        g.Children.Add(rm);
        return g;
    }

    private static string GuessDocType(string file)
    {
        var l = Path.GetFileName(file).ToLowerInvariant();
        if (l.Contains("rechnung") || l.Contains("invoice") || l.Contains("receipt") || l.Contains("beleg") || l.Contains("order")) return "Rechnung";
        if (l.Contains("licen") || l.Contains("lizenz") || l.Contains("serial") || l.EndsWith(".key")) return "Lizenz";
        if (l.Contains("manual") || l.Contains("handbuch") || l.Contains("anleitung") || l.Contains("guide")) return "Handbuch";
        return "Dokument";
    }

    // ------------------------------------------------------------ Speichern

    private void ShowError(string msg)
    {
        ErrorText.Foreground = (Brush)FindResource("DangerBrush");
        ErrorText.Text = msg;
    }

    private static bool TryInt(string t, out int? v)
    {
        v = null;
        t = (t ?? "").Trim();
        if (t == "") return true;
        if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) && i >= 0) { v = i; return true; }
        return false;
    }

    private static bool TryDate(string t, out string stored)
    {
        stored = "";
        t = (t ?? "").Trim();
        return t == "" || Fmt.TryParseFlexDate(t, out stored);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name == "") { ShowError("Bitte einen Namen eingeben."); NameBox.Focus(); return; }
        if (!Fmt.TryParsePrice(PriceBox.Text, out var price)) { ShowError("Preis ist keine gültige Zahl."); PriceBox.Focus(); return; }
        if (!Fmt.TryParsePrice(AboCostBox.Text, out var aboCost)) { ShowError("Abo-Kosten sind keine gültige Zahl."); AboCostBox.Focus(); return; }
        if (!Fmt.TryParsePrice(SizeBox.Text, out var size)) { ShowError("Größe ist keine gültige Zahl."); SizeBox.Focus(); return; }
        if (!TryInt(ActUsedBox.Text, out var used) || !TryInt(ActTotalBox.Text, out var total)) { ShowError("Aktivierungen bitte als ganze Zahlen."); return; }
        if (!TryInt(NoticeBox.Text, out var notice)) { ShowError("Kündigungsfrist bitte in Tagen."); NoticeBox.Focus(); return; }
        if (!TryDate(PurchaseBox.Text, out var purchase)) { ShowError("Kaufdatum nicht erkannt (TT.MM.JJJJ)."); PurchaseBox.Focus(); return; }
        if (!TryDate(UpdatesBox.Text, out var updates)) { ShowError("Datum „Updates bis“ nicht erkannt."); UpdatesBox.Focus(); return; }
        if (!TryDate(RenewalBox.Text, out var renewal)) { ShowError("Verlängerungsdatum nicht erkannt."); RenewalBox.Focus(); return; }

        var s = _sw ?? new Software();
        s.Name = name;
        s.Manufacturer = ManufacturerBox.Text.Trim();
        s.Version = VersionBox.Text.Trim();
        s.Type = TypeBox.SelectedItem as string ?? "Sonstiges";
        s.Format = Value(FormatBox);
        s.Status = StatusBox.SelectedItem as string ?? "Aktiv";
        s.Category = CategoryBox.Text.Trim();
        s.DeviceIds = _deviceIds.Distinct().ToList();
        s.DeviceId = s.DeviceIds.Count > 0 ? s.DeviceIds[0] : null;

        s.LicenseManager = Value(ManagerBox);
        s.LicenseType = LicenseTypeBox.SelectedItem as string ?? "Kauf";
        s.LicenseKey = CurrentKey.Trim();
        s.AccountEmail = AccountBox.Text.Trim();
        s.ActivationsUsed = used;
        s.ActivationsTotal = total;
        s.Transferable = TransferableBox.IsChecked == true;
        s.SubscriptionRenewal = renewal;
        s.SubscriptionCostYear = aboCost;
        s.CancelNoticeDays = notice;

        s.PurchaseDate = purchase;
        s.Dealer = DealerBox.Text.Trim();
        s.Price = price;
        s.FreeUpdatesUntil = updates;

        s.InstalledOn = string.Join(",", _pcs.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key));
        s.InstallPath = InstallPathBox.Text.Trim();
        s.SizeGb = size;
        var installers = new List<SoftwareInstaller>();
        foreach (var i in _installers)
        {
            var path = (i.Path ?? "").Trim().Trim('"');
            if (path.Length > 0 && File.Exists(path) && !Services.FileLibrary.IsInLibrary(path))
            {
                try { path = Services.FileLibrary.Place(path, Services.FileLibrary.KindSoftware); }
                catch (Exception ex) { ShowError("Installer konnte nicht in den Ordner Software kopiert werden: " + ex.Message); return; }
            }
            installers.Add(new SoftwareInstaller { Path = path, PlatformOverride = i.PlatformOverride, Version = i.Version, AddedAt = i.AddedAt });
        }
        s.Installers = installers;
        s.InstallerPath = ""; // Haupt-Installer bestimmt die Datenbank aus der Liste
        s.DownloadUrl = DownloadBox.Text.Trim();
        s.Requirements = RequirementsBox.Text.Trim();
        s.Notes = NotesBox.Text.TrimEnd();

        var links = _links.Where(l => !string.IsNullOrWhiteSpace(l.B))
            .Select(l => new SoftwareLink { Title = string.IsNullOrWhiteSpace(l.A) ? l.B.Trim() : l.A.Trim(), Url = l.B.Trim() });

        try
        {
            var id = App.Db.SaveSoftware(s, links);
            foreach (var d in _removedDocs) App.Db.RemoveSoftwareDocument(d);
            foreach (var src in _pendingDocs)
            {
                var type = GuessDocType(src);
                var dest = Services.FileLibrary.Place(src, Services.FileLibrary.KindForSoftwareDoc(type));
                App.Db.AddSoftwareDocument(new SoftwareDocument { SoftwareId = id, Title = Path.GetFileName(dest), Path = dest, DocType = type, AddedAt = DateTime.Now });
            }
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ShowError("Speichern fehlgeschlagen: " + ex.Message);
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_sw == null) return;
        var r = Dlg.Show($"„{_sw.Name}“ wirklich löschen?\n\nLinks und Beleg-Einträge werden ebenfalls entfernt (die Dateien selbst bleiben in Rechnungen, Manuals bzw. Software).",
            "Software löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (r != MessageBoxResult.Yes) return;
        App.Db.DeleteSoftware(_sw.Id);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
