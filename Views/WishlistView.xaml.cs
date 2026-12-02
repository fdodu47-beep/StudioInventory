using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class WishlistView : UserControl
{
    public WishlistView()
    {
        InitializeComponent();
        Load();
        PriceWatch.Changed += OnPriceWatchChanged;
        TelegramInbox.Changed += OnPriceWatchChanged;
        Unloaded += (_, _) => { PriceWatch.Changed -= OnPriceWatchChanged; TelegramInbox.Changed -= OnPriceWatchChanged; };
    }

    private void OnPriceWatchChanged() { if (IsLoaded) Load(); }

    private void Load()
    {
        var items = App.Db.GetDevices().Where(d => d.IsWishlist)
            .OrderByDescending(d => d.IsFavorite).ThenByDescending(d => d.UpdatedAt).ToList();
        Stats.Update(App.Db.GetStats(), 2);
        ApplyPriceWatch(items);
        WishItems.ItemsSource = items;
        CountText.Text = $"Wünsche ({items.Count})";
        TotalText.Text = Fmt.Price(items.Sum(d => d.Price ?? 0));
        EmptyHint.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Preisalarm: beste Angebote und Alarme je Wunsch, Knopf mit der Zahl neuer Angebote.</summary>
    private void ApplyPriceWatch(List<Device> items)
    {
        var sums = PriceWatch.Summaries();
        int alarms = 0;
        foreach (var d in items)
        {
            d.WatchText = d.AlarmText = "";
            if (!sums.TryGetValue(d.Id, out var s)) continue;
            var parts = new List<string>();
            if (s.BestShop != null) parts.Add(Loc.F("{0}: {1}", s.BestShop.Shop, Fmt.Price(s.BestShop.Price)));
            if (s.BestKa != null) parts.Add(Loc.N(s.KaCount, "Kleinanzeigen: {0} Anzeige", "Kleinanzeigen: {0} Anzeigen") + " " + Loc.F("ab {0}", Fmt.Price(s.BestKa.Price)));
            d.WatchText = string.Join("  ·  ", parts);
            if (s.Alarms > 0)
            {
                d.AlarmText = s.Alarms == 1 ? PriceWatch.AlarmLabel(s.TopAlarm) : PriceWatch.AlarmLabel(s.TopAlarm) + " +" + (s.Alarms - 1);
                alarms += s.Alarms;
            }
        }
        AlarmButton.Content = Loc.N(alarms, "{0} neues Angebot", "{0} neue Angebote");
        AlarmButton.Visibility = alarms > 0 ? Visibility.Visible : Visibility.Collapsed;
        var inbox = App.Db.WishInboxCount();
        InboxButton.Content = Loc.N(inbox, "{0} Wunsch vom Handy", "{0} Wünsche vom Handy");
        InboxButton.Visibility = inbox > 0 ? Visibility.Visible : Visibility.Collapsed;
        CheckButton.IsEnabled = !PriceWatch.Running;
        CheckButton.Content = Loc.T(PriceWatch.Running ? "Preise werden geprüft …" : "Preise prüfen");
    }

    private void Offers_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is { } d) PriceOffersWindow.ShowFor(Window.GetWindow(this), d);
    }

    private void Inbox_Click(object sender, RoutedEventArgs e) { WishInboxWindow.Open(Window.GetWindow(this)); Load(); }

    private void Alarms_Click(object sender, RoutedEventArgs e) => PriceOffersWindow.ShowFor(Window.GetWindow(this), null);

    private async void CheckPrices_Click(object sender, RoutedEventArgs e)
    {
        if (PriceWatch.Running) return;
        CheckButton.IsEnabled = false;
        var progress = new Progress<string>(name => CheckButton.Content = Loc.F("Prüfe „{0}“ …", name));
        try
        {
            var r = await PriceWatch.CheckAllAsync(progress, CancellationToken.None);
            var msg = Loc.N(r.Wishes, "{0} Wunsch geprüft", "{0} Wünsche geprüft") + ", " +
                      Loc.N(r.NewAlarms, "{0} neues Angebot", "{0} neue Angebote") + ".";
            Toast.Show(msg + (r.Problems.Count > 0 ? "\n" + string.Join("\n", r.Problems.Take(3)) : ""), Loc.T("Preisalarm"),
                r.Problems.Count > 0 ? Toast.Kind.Warning : Toast.Kind.Success, translate: false);
        }
        catch (Exception ex) { Dlg.Show(Window.GetWindow(this), "Die Preise konnten nicht geprüft werden:" + "\n\n" + ex.Message, "Preisalarm", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { Load(); }
    }

    private static Device Of(object sender) => (sender as FrameworkElement)?.DataContext as Device;

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is { } d) MainWindow.Instance.OpenDevice(d.Id);
    }

    private void Shop_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is { } d) Shell.Open(d.FirstUrl);
    }

    private void Kleinanzeigen_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is { } d) Shell.OpenKleinanzeigen(d.Manufacturer, d.Name);
    }

    private void Compare_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is not { } d || sender is not Button b) return;
        var q = d.Name.StartsWith(d.Manufacturer ?? "", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(d.Manufacturer)
            ? d.Name : d.Manufacturer + " " + d.Name;
        var favs = Services.Shops.Favorites.ToList();
        if (favs.Count == 0)
        {
            Services.Dlg.Show(Window.GetWindow(this), "Noch keine Favoriten-Shops. Unter Einstellungen → Shops einen Shop als Favorit markieren.", "Preisvergleich");
            return;
        }
        var menu = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var shop in favs)
        {
            var mi = new MenuItem { Header = Services.Loc.F("Bei {0} suchen", shop.Name) };
            var s = shop;
            mi.Click += (_, _) => Shell.Open(Services.Shops.SearchLink(s, q));
            menu.Items.Add(mi);
        }
        if (favs.Count > 1)
        {
            menu.Items.Add(new Separator());
            var all = new MenuItem { Header = Services.Loc.T("In allen Favoriten suchen") };
            all.Click += (_, _) => { foreach (var s in favs) Shell.Open(Services.Shops.SearchLink(s, q)); };
            menu.Items.Add(all);
        }
        menu.IsOpen = true;
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is not { } d) return;
        var det = App.Db.GetDetails(d.Id);
        if (det == null) return;
        var w = new EditDeviceWindow(det) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Load();
    }

    private void Bought_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is not { } d) return;
        var r = Dlg.Show($"„{d.Name}“ als gekauft markieren und ins Inventar übernehmen?", "Gekauft",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (r != MessageBoxResult.Yes) return;
        var newId = App.Db.NextInventoryId(Catalog.PrefixFor(d.Category, Catalog.StatusInventory), d.Id);
        App.Db.MarkPurchased(d.Id, newId, d.Price);
        MainWindow.Instance.OpenDevice(d.Id);
    }


    /// <summary>Wunsch direkt löschen (ab 1.36.0) – mit Rückfrage und Sicherung „vor-loeschen“.</summary>
    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Of(sender) is not { } d) return;
        if (Dlg.Show(Window.GetWindow(this), Loc.F("Wunsch „{0}“ wirklich löschen? Bilder, Notizen und gefundene Angebote werden entfernt.", d.Name),
                "Löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { BackupService.Create("vor-loeschen"); } catch { }
        App.Db.DeleteDevice(d.Id);
        Load();
        Toast.Show(Loc.F("„{0}“ gelöscht", d.Name) + "  ·  " + Loc.T("Sicherung „vor-loeschen“ angelegt"), null, Toast.Kind.Success, translate: false);
    }

    private void New_Click(object sender, RoutedEventArgs e) => New(null);

    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        var list = (WishItems.ItemsSource as IEnumerable<Device>)?.ToList() ?? new List<Device>();
        if (list.Count == 0) { Toast.Show("Die Wishlist ist leer."); return; }
        PdfExporter.ExportInventory(list, "Wishlist");
    }

    private void New(string thomannUrl)
    {
        var w = new EditDeviceWindow(null, Catalog.StatusWishlist, thomannUrl: thomannUrl) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        if (w.StartLookup && w.SavedId > 0) MainWindow.Instance.OpenDevice(w.SavedId, true);
        else Load();
    }
}
