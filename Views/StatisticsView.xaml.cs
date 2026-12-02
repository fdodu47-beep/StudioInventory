using System.Text;
using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class StatisticsView : UserControl
{
    private List<Device> _all = new();

    public StatisticsView()
    {
        InitializeComponent();
        Load();
    }

    private List<Device> Inventory => _all.Where(d => !d.IsWishlist && d.Status != Catalog.StatusSold).ToList();

    private void Load()
    {
        _all = App.Db.GetDevices();
        var inv = Inventory;
        var wish = _all.Where(d => d.IsWishlist).ToList();

        double total = inv.Sum(d => d.Price ?? 0);
        TotalValue.Text = Fmt.Price(total);
        DeviceCount.Text = inv.Count.ToString();
        // Marktwert: recherchierter Wert, sonst Anschaffungspreis
        int withMarket = inv.Count(d => d.MarketValue.HasValue);
        AvgValue.Text = Fmt.Price(inv.Sum(d => d.MarketValue ?? d.Price ?? 0));
        AvgLabel.Text = withMarket > 0 ? $"Marktwert · {withMarket}/{inv.Count} recherchiert" : "Marktwert (= Anschaffung)";
        AvgLabel.ToolTip = withMarket > 0
            ? $"Geschätzter Marktwert: für {withMarket} von {inv.Count} Geräten recherchiert, sonst Anschaffungspreis"
            : "Noch kein Marktwert recherchiert – es zählt der Anschaffungspreis";
        WishValue.Text = Fmt.Price(wish.Sum(d => d.Price ?? 0));

        // Wert nach Kategorie
        var byCat = inv.GroupBy(d => string.IsNullOrWhiteSpace(d.Category) ? "Ohne Kategorie" : d.Category)
            .Select(g => (Label: g.Key, Value: g.Sum(d => d.Price ?? 0), Count: g.Count()))
            .OrderByDescending(x => x.Value).ToList();
        double maxCat = byCat.Count > 0 ? Math.Max(1, byCat.Max(x => x.Value)) : 1;
        CategoryBars.ItemsSource = byCat.Select(x => new BarItem
        {
            Label = $"{Loc.T(x.Label)} ({x.Count})", ValueText = Fmt.Price(x.Value), Fraction = x.Value / maxCat
        }).ToList();

        // Geräte nach Hersteller
        var byMan = inv.GroupBy(d => string.IsNullOrWhiteSpace(d.Manufacturer) ? "Unbekannt" : d.Manufacturer)
            .Select(g => (Label: g.Key, Count: g.Count()))
            .OrderByDescending(x => x.Count).ThenBy(x => x.Label).Take(8).ToList();
        double maxMan = byMan.Count > 0 ? byMan.Max(x => x.Count) : 1;
        ManufacturerBars.ItemsSource = byMan.Select(x => new BarItem
        {
            Label = x.Label, ValueText = Loc.N(x.Count, "{0} Gerät", "{0} Geräte"), Fraction = x.Count / maxMan,
            Fill = (System.Windows.Media.Brush)FindResource("AccentSoftBrush")   // Skin-Farbe statt festem Blau (ab 1.37.0)
        }).ToList();

        // Status
        var byStatus = _all.GroupBy(d => d.Status).Select(g => (Label: g.Key, Count: g.Count()))
            .OrderByDescending(x => x.Count).ToList();
        double maxStatus = byStatus.Count > 0 ? byStatus.Max(x => x.Count) : 1;
        StatusBars.ItemsSource = byStatus.Select(x => new BarItem
        {
            Label = x.Label, ValueText = x.Count.ToString(), Fraction = x.Count / maxStatus, Fill = Catalog.StatusBrush(x.Label)
        }).ToList();

        DataPath.Text = "Datenordner: " + App.Db.DataDir;
    }

    /// <summary>Kennzahlen und Verteilungen als PDF.</summary>
    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        var kpis = new List<(string, string)>
        {
            (Loc.T("Gesamtwert Inventar"), TotalValue.Text),
            (Loc.T("Geräte im Inventar"), DeviceCount.Text),
            (AvgLabel.Text, AvgValue.Text),
            (Loc.T("Wishlist-Summe"), WishValue.Text),
        };
        IList<(string, string)> Rows(ItemsControl c) => (c.ItemsSource as IEnumerable<BarItem>)?.Select(b => (b.Label, b.ValueText)).ToList() ?? new List<(string, string)>();
        PdfExporter.ExportStatistics(kpis, new List<(string, IList<(string, string)>)>
        {
            ("Wert nach Kategorie", Rows(CategoryBars)),
            ("Geräte nach Hersteller", Rows(ManufacturerBars)),
            ("Status", Rows(StatusBars)),
        });
    }

    private void PdfInventory_Click(object sender, RoutedEventArgs e)
    {
        var list = Inventory.OrderBy(d => d.InventoryId, StringComparer.OrdinalIgnoreCase).ToList();
        PdfExporter.ExportInventory(list, "Inventarliste Studio");
    }

    private void PdfInsurance_Click(object sender, RoutedEventArgs e)
    {
        var w = new InsuranceExportWindow { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true && w.Result?.Count > 0)
            PdfExporter.ExportInsurance(w.Result, w.Options);
    }

    private void PdfWishlist_Click(object sender, RoutedEventArgs e)
    {
        var list = _all.Where(d => d.IsWishlist).OrderBy(d => d.Name).ToList();
        PdfExporter.ExportInventory(list, "Wishlist");
    }

    private void Csv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = Loc.T("Inventar als CSV exportieren"),
            FileName = $"Studio-Inventar_{DateTime.Now:yyyy-MM-dd}.csv",
            Filter = Loc.T("CSV (Semikolon, Excel)|*.csv")
        };
        if (dlg.ShowDialog() != true) return;

        static string Esc(string s)
        {
            s ??= "";
            return s.Contains(';') || s.Contains('"') || s.Contains('\n') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        var sb = new StringBuilder();
        sb.AppendLine("Inventar-ID;Name;Hersteller;Kategorie;Status;Modultyp;Preis;Marktwert;Seriennummer;Kaufdatum;Händler;Garantie bis;HP;Gehäuse;Beschreibung;Bilder;Zuletzt geändert");
        foreach (var d in _all.OrderBy(x => x.InventoryId, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine(string.Join(";", new[]
            {
                Esc(d.InventoryId), Esc(d.Name), Esc(d.Manufacturer), Esc(d.Category), Esc(d.Status), Esc(d.ModuleType),
                d.Price.HasValue ? d.Price.Value.ToString("0.00", Fmt.UI) : "",
                d.MarketValue.HasValue ? d.MarketValue.Value.ToString("0.00", Fmt.UI) : "",
                Esc(d.SerialNumber), Fmt.FlexDate(d.PurchaseDate), Esc(d.Dealer), Fmt.FlexDate(d.WarrantyUntil),
                d.Hp?.ToString() ?? "", Esc(d.CaseName), Esc(d.Description), d.ImageCount.ToString(),
                Fmt.DateAndTime(d.UpdatedAt)
            }));
        }
        File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
        if (Dlg.Show("CSV-Datei wurde gespeichert. Jetzt öffnen?", "Export", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            Shell.Open(dlg.FileName);
    }

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = Loc.T("Datenbank sichern"),
            FileName = $"inventar-backup_{DateTime.Now:yyyy-MM-dd_HHmm}.db",
            Filter = Loc.T("SQLite-Datenbank|*.db")
        };
        if (dlg.ShowDialog() != true) return;
        App.Db.BackupTo(dlg.FileName);
        Dlg.Show("Sicherung erstellt:\n" + dlg.FileName, "Datenbank sichern", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e) => Shell.Open(App.Db.DataDir);
}
