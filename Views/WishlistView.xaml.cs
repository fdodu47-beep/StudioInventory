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
    }

    private void Load()
    {
        var items = App.Db.GetDevices().Where(d => d.IsWishlist)
            .OrderByDescending(d => d.IsFavorite).ThenByDescending(d => d.UpdatedAt).ToList();
        Stats.Update(App.Db.GetStats(), 2);
        WishItems.ItemsSource = items;
        CountText.Text = $"Wünsche ({items.Count})";
        TotalText.Text = Fmt.Price(items.Sum(d => d.Price ?? 0));
        EmptyHint.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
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
