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
        PriceWatch.Changed += OnPriceWatchChanged;
        TelegramInbox.Changed += OnPriceWatchChanged;
        Unloaded += (_, _) => { PriceWatch.Changed -= OnPriceWatchChanged; TelegramInbox.Changed -= OnPriceWatchChanged; };
    }

    private void OnPriceWatchChanged()
    {
        if (!IsLoaded) return;
        ShowInbox();
        ShowPriceAlarms();
        UpdateNotices();
    }

    /// <summary>Preisalarm: Zahl neuer Angebote und betroffene Wünsche.</summary>
    private void ShowPriceAlarms()
    {
        var wishes = App.Db.GetDevices().Where(d => d.IsWishlist).ToDictionary(d => d.Id);
        var alarms = App.Db.GetOffers().Where(o => o.HasAlarm && wishes.ContainsKey(o.DeviceId)).ToList();
        PricePanel.Visibility = alarms.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (alarms.Count == 0) return;
        PriceTitle.Text = Loc.N(alarms.Count, "Preisalarm: {0} neues Angebot", "Preisalarm: {0} neue Angebote");
        PriceSummary.Text = string.Join("  ·  ", alarms.GroupBy(o => o.DeviceId).Select(g =>
        {
            var best = g.Where(o => o.Price.HasValue).OrderBy(o => o.Price).FirstOrDefault();
            return wishes[g.Key].Name + (best != null ? " " + Loc.F("ab {0}", Fmt.Price(best.Price)) : "");
        }));
    }

    /// <summary>Verliehene Geräte: an wen, überfällige zuerst.</summary>
    private void ShowLoans(List<Device> all)
    {
        var lent = all.Where(d => d.IsLent).OrderByDescending(d => d.LoanOverdue).ThenBy(d => d.LoanSince).ToList();
        LoanPanel.Visibility = lent.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (lent.Count == 0) return;
        int overdue = lent.Count(d => d.LoanOverdue);
        LoanTitle.Text = overdue > 0
            ? Loc.N(lent.Count, "{0} Gerät verliehen", "{0} Geräte verliehen") + " · " + Loc.N(overdue, "{0} überfällig", "{0} überfällig")
            : Loc.N(lent.Count, "{0} Gerät verliehen", "{0} Geräte verliehen");
        LoanIcon.Foreground = overdue > 0 ? Brushes2.Danger : (Brush)FindResource("AccentSoftBrush");
        LoanSummary.Text = string.Join("  ·  ", lent.Select(d => d.Name + (string.IsNullOrEmpty(d.LoanTo) ? "" : " → " + d.LoanTo)
            + (d.LoanOverdue ? " (" + Loc.T("überfällig") + ")" : "")));
    }

    /// <summary>Wünsche vom Handy (Telegram).</summary>
    private void ShowInbox()
    {
        var items = App.Db.GetWishInbox();
        InboxPanel.Visibility = items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (items.Count == 0) return;
        InboxTitle.Text = Loc.N(items.Count, "{0} Wunsch vom Handy", "{0} Wünsche vom Handy");
        InboxSummary.Text = string.Join("  ·  ", items.Select(i => i.Name.Length > 0 ? i.Name : Shops.Host(i.Url) ?? i.Url));
    }

    private void InboxOpen_Click(object sender, RoutedEventArgs e) => WishInboxWindow.Open(Window.GetWindow(this));

    private void LoanOpen_Click(object sender, RoutedEventArgs e) => MainWindow.Instance?.OpenCatalog(0, Catalog.StatusLent);

    private void PriceOpen_Click(object sender, RoutedEventArgs e) => PriceOffersWindow.ShowFor(Window.GetWindow(this), null);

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
        ShowNewFiles();

        // Software: nur Abos (Verlängerung/Kündigung) – Registrierungen etc. stehen auf der Software-Seite
        var swNotes = SoftwareView.Notices(App.Db.GetSoftware()).Where(n => n.Sw.IsSubscription && n.Text.StartsWith("Abo")).ToList();
        SwPanel.Visibility = swNotes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        SwSummary.Text = string.Join("  ·  ", swNotes.Select(n => n.Sw.Name + ": " + n.Text));

        var due = MaintenanceService.AllDue(30);
        _due = due;
        DuePanel.Visibility = due.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DueList.ItemsSource = due;
        int overdue = due.Count(x => x.Overdue);
        var parts = new List<string>();
        if (overdue > 0) parts.Add($"{overdue} überfällig");
        if (due.Count - overdue > 0) parts.Add($"{due.Count - overdue} in den nächsten 30 Tagen");
        var kinds = due.GroupBy(x => x.Kind).OrderByDescending(g => g.Count())
                       .Select(g => g.Count() == 1 ? $"{g.Key}: {g.First().Device.Name}" : $"{g.Key} ({g.Count()})");
        DueSummary.Text = string.Join(", ", parts) + "  ·  " + string.Join(", ", kinds);
        SetDueOpen(App.Db.GetMeta("dash_due_open") == "1");

        StatusList.ItemsSource = new List<StatusItem>
        {
            new() { Glyph = "", Label = "Bilder vorhanden", Value = stats.Images.ToString(), Ok = stats.DevicesWithoutImage == 0 },
            new() { Glyph = "", Label = "Fehlende Links", Value = stats.DevicesWithoutLinks.ToString(), Ok = stats.DevicesWithoutLinks == 0 },
            new() { Glyph = "", Label = "Dokumente", Value = stats.Documents.ToString(), Ok = true },
            new() { Glyph = "", Label = "Firmware-Einträge", Value = stats.Firmware.ToString(), Ok = stats.FirmwareUpdates == 0 },
            QualityItem(),
        };
        ShowBackup2();
        ShowLoans(all);
        ShowInbox();
        ShowPriceAlarms();
        UpdateNotices();
    }

    /// <summary>Hinweis-Karte: Anzahl, Kurzfassung im eingeklappten Zustand.</summary>
    private void UpdateNotices()
    {
        var panels = new (FrameworkElement Panel, string Name)[]
        {
            (InvoicePanel, "Rechnungen"), (Backup2Panel, "Zweite Sicherung"), (FilesPanel, "Neue Dateien"),
            (SwPanel, "Software"), (LoanPanel, "Verliehen"), (InboxPanel, "Wünsche vom Handy"), (PricePanel, "Preisalarm"), (DuePanel, "Fällige Wartung")
        };
        var visible = panels.Where(p => p.Panel.Visibility == Visibility.Visible).ToList();
        NoticesCard.Visibility = visible.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (visible.Count == 0) return;
        // erste sichtbare Zeile ohne Trennlinie
        foreach (var p in panels) ((Border)p.Panel).BorderThickness = new Thickness(0, p.Panel == visible[0].Panel ? 0 : 1, 0, 0);
        NoticesTitle.Text = Loc.N(visible.Count, "{0} Hinweis", "{0} Hinweise");
        NoticesSummary.Text = string.Join("  ·  ", visible.Select(p => Loc.T(p.Name)));
        SetNoticesOpen(App.Db.GetMeta("dash_notices_open") != "0");
    }

    private void SetNoticesOpen(bool open)
    {
        NoticesBody.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        NoticesSummary.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        NoticesToggle.Content = Loc.T(open ? "Ausblenden" : "Anzeigen");
        NoticesToggle.Tag = open ? "\uE70E" : "\uE70D";
    }

    private void NoticesToggle_Click(object sender, RoutedEventArgs e)
    {
        bool open = NoticesBody.Visibility != Visibility.Visible;
        SetNoticesOpen(open);
        App.Db.SetMeta("dash_notices_open", open ? "1" : "0");
    }

    private static StatusItem QualityItem()
    {
        var n = DataQuality.OpenCount();
        return new StatusItem { Glyph = "\uE9D9", Label = "Datenqualität", Value = n == 0 ? "OK" : n.ToString(), Ok = n == 0 };
    }

    private void ShowBackup2()
    {
        bool show = SecondBackup.Overdue || (SecondBackup.Configured && SecondBackup.LastFailed);
        Backup2Panel.Visibility = show && !SecondBackup.Running ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        Backup2Title.Text = SecondBackup.LastSuccess is DateTime d
            ? Loc.N((int)(DateTime.Now - d).TotalDays, "Zweite Sicherung seit {0} Tag nicht gelaufen", "Zweite Sicherung seit {0} Tagen nicht gelaufen")
            : Loc.T("Zweite Sicherung noch nicht gelaufen");
        Backup2Text.Text = string.Join("  ·  ", new[] { SecondBackup.RootFolder }
            .Concat((SecondBackup.LastResult ?? "").Split("  ·  ", StringSplitOptions.RemoveEmptyEntries).Select(Loc.T)));
    }

    private void Backup2_Click(object sender, RoutedEventArgs e)
    {
        Backup2Panel.Visibility = Visibility.Collapsed;
        var t = SecondBackup.RunInBackground(notify: true);
        UpdateNotices();
        t.ContinueWith(_ => Dispatcher.BeginInvoke(new Action(() => { ShowBackup2(); UpdateNotices(); })));
    }

    private void DataQuality_Click(object sender, RoutedEventArgs e) => DataQualityWindow.Open();
    private void StatusList_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => DataQualityWindow.Open();

    private List<string> _newInvoices = new();
    private List<MaintenanceDue> _due = new();

    private void SetDueOpen(bool open)
    {
        DueDetails.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        DueToggle.Content = open ? "Ausblenden" : "Anzeigen";
        DueToggle.Tag = open ? "\uE70E" : "\uE70D";
    }

    private void DueToggle_Click(object sender, RoutedEventArgs e)
    {
        bool open = DueDetails.Visibility != Visibility.Visible;
        SetDueOpen(open);
        App.Db.SetMeta("dash_due_open", open ? "1" : "0");
    }

    private void DueAllDone_Click(object sender, RoutedEventArgs e)
    {
        if (_due.Count == 0) return;
        var r = Dlg.Show(Window.GetWindow(this),
            $"Für alle {_due.Count} fälligen Wartungen einen Eintrag mit dem heutigen Datum anlegen?\n\n" +
            "Sinnvoll, wenn z. B. die Saiten tatsächlich schon gewechselt wurden. Die Einträge lassen sich am Gerät unter „Wartung & Pflege“ wieder löschen.",
            "Wartung erledigt", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (r != MessageBoxResult.Yes) return;
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        foreach (var d in _due)
            App.Db.SaveMaintenance(new MaintenanceEntry { DeviceId = d.Device.Id, Date = today, Kind = d.Kind, Details = "Als erledigt eingetragen (Übersicht)" });
        Load();
    }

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

    private void SwOpen_Click(object sender, RoutedEventArgs e) => MainWindow.Instance?.Navigate(MainWindow.Page.Software);

    private void ShowNewFiles()
    {
        var pending = FileLibrary.Pending;
        var info = string.Join("  ·  ", new[] { App.LibraryMessage, FileLibrary.LastScanMessage }.Where(x => !string.IsNullOrWhiteSpace(x)));
        FilesPanel.Visibility = pending.Count > 0 || info.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        FilesTitle.Text = pending.Count == 0 ? "Dateiablage" : pending.Count == 1 ? "1 neue Datei" : $"{pending.Count} neue Dateien";
        FilesSummary.Text = pending.Count > 0
            ? string.Join("  ·  ", pending.Select(p => p.FileName)) + (info.Length > 0 ? "  ·  " + info : "")
            : info;
        FilesSummary.ToolTip = FilesSummary.Text;
        FilesButton.Content = pending.Count > 0 ? "Zuordnen" : "OK";
    }

    private void Files_Click(object sender, RoutedEventArgs e)
    {
        if (FileLibrary.Pending.Count == 0)
        {
            App.LibraryMessage = "";
            FileLibrary.ClearMessage();
            ShowNewFiles();
            return;
        }
        new LibraryAssignWindow { Owner = Window.GetWindow(this) }.ShowDialog();
        ShowNewFiles();
    }
}
