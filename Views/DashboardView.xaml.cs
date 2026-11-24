using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public class StatusItem
{
    public string Glyph { get; set; }
    public string Label { get; set; }
    public string Value { get; set; }
    public bool Ok { get; set; } = true;
    public Brush Brush => Ok ? Brushes2.Success : Brushes2.Warning;
    public string StateGlyph => Ok ? "" : "";
}

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Load();
    }

    private void Load()
    {
        var all = App.Db.GetDevices();
        var stats = App.Db.GetStats();
        Stats.Update(stats, 0);

        var recent = all.Where(d => !d.IsWishlist).OrderByDescending(d => d.UpdatedAt).Take(4).ToList();
        RecentList.ItemsSource = recent;
        EmptyHint.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RecentList.Visibility = recent.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        var wishes = all.Where(d => d.IsWishlist).OrderByDescending(d => d.IsFavorite).ThenByDescending(d => d.UpdatedAt).Take(3).ToList();
        WishList.ItemsSource = wishes;
        WishlistEmpty.Visibility = wishes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var modules = all.Where(d => d.Category == Catalog.EurorackCategory && !d.IsWishlist && d.Status != Catalog.StatusSold)
                         .OrderBy(d => d.CaseName).ThenBy(d => d.CreatedAt).Take(8).ToList();
        RackList.ItemsSource = modules;
        RackEmpty.Visibility = modules.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ModulesNumber.Text = stats.EurorackModules.ToString();
        CasesNumber.Text = stats.Cases.ToString();
        HpNumber.Text = stats.TotalHp + " HP";

        ShowNewInvoices();

        var due = MaintenanceService.AllDue(30);
        DuePanel.Visibility = due.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DueList.ItemsSource = due.Take(6).ToList();
        int overdue = due.Count(x => x.Overdue);
        DueCount.Text = overdue > 0 ? $"{overdue} überfällig, {due.Count - overdue} in den nächsten 30 Tagen" : $"{due.Count} in den nächsten 30 Tagen";
        DueMore.Visibility = due.Count > 6 ? Visibility.Visible : Visibility.Collapsed;
        DueMore.Text = $"… und {due.Count - 6} weitere";

        StatusList.ItemsSource = new List<StatusItem>
        {
            new() { Glyph = "", Label = "Bilder vorhanden", Value = stats.Images.ToString(), Ok = stats.DevicesWithoutImage == 0 },
            new() { Glyph = "", Label = "Fehlende Links", Value = stats.DevicesWithoutLinks.ToString(), Ok = stats.DevicesWithoutLinks == 0 },
            new() { Glyph = "", Label = "Dokumente", Value = stats.Documents.ToString(), Ok = true },
            new() { Glyph = "", Label = "Firmware-Einträge", Value = stats.Firmware.ToString(), Ok = stats.FirmwareUpdates == 0 },
        };
    }

    private List<string> _newInvoices = new();

    private void ShowNewInvoices()
    {
        try { _newInvoices = InvoiceService.FindNew(); }
        catch { _newInvoices = new List<string>(); }
        InvoicePanel.Visibility = _newInvoices.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        InvoiceTitle.Text = _newInvoices.Count == 1 ? "1 neue Rechnung" : $"{_newInvoices.Count} neue Rechnungen";
        InvoiceFiles.Text = string.Join("  ·  ", _newInvoices.Select(Path.GetFileName));
    }

    private void Invoices_Click(object sender, RoutedEventArgs e)
    {
        var w = new InvoiceImportWindow(_newInvoices) { Owner = Window.GetWindow(this) };
        w.ShowDialog();
        Load();
    }

    private void Device_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is Device d) MainWindow.Instance.OpenDevice(d.Id);
    }

    private void Due_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is MaintenanceDue d) MainWindow.Instance.OpenDevice(d.Device.Id);
    }

    private void NewDevice_Click(object sender, RoutedEventArgs e)
    {
        var w = new EditDeviceWindow(null) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true && w.SavedId > 0) MainWindow.Instance.OpenDevice(w.SavedId, w.StartLookup);
    }

    private void AllDevices_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Devices);
    private void Wishlist_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Wishlist);
    private void Eurorack_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Eurorack);
}
