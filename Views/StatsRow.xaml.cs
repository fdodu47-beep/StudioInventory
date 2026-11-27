using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;

namespace FUStudioInventar.Views;

public partial class StatsRow : UserControl
{
    public StatsRow()
    {
        InitializeComponent();
    }

    /// <summary>0 = Geräte, 1 = Bilder, 2 = Wishlist, 3 = Eurorack, -1 = keine Hervorhebung</summary>
    public void Update(InventoryStats s, int active)
    {
        DevicesNumber.Text = s.Devices.ToString();
        ImagesNumber.Text = s.Images.ToString();
        WishlistNumber.Text = s.Wishlist.ToString();
        EurorackNumber.Text = s.EurorackModules.ToString();

        var normal = (Style)FindResource("CardButton");
        var hi = (Style)FindResource("ActiveCardButton");
        var cards = new[] { CardDevices, CardImages, CardWishlist, CardEurorack };
        for (int i = 0; i < cards.Length; i++) cards[i].Style = i == active ? hi : normal;
    }

    private void Devices_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Devices);
    private void Images_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Images);
    private void Wishlist_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Wishlist);
    private void Eurorack_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Eurorack);
}
