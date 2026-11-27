using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;

namespace FUStudioInventar.Views;

/// <summary>Bildergalerie: Kacheln mit allen Gerätebildern, Klick öffnet das Gerät.</summary>
public partial class ImagesView : UserControl
{
    private const string AllCategories = "Alle Kategorien";
    private const string ModeAll = "Alle Bilder";
    private const string ModeMain = "Nur Hauptbilder";
    private const string ModeInventory = "Nur Inventar";
    private const string ModeWishlist = "Nur Wishlist";

    private const double TileWidth = 236;
    private const double ImageHeight = 170;

    private List<GalleryImage> _all = new();
    private bool _ready;
    private int _generation;

    public ImagesView()
    {
        InitializeComponent();
        _all = App.Db.GetAllImages();
        CategoryFilter.ItemsSource = new[] { AllCategories }.Concat(_all.Select(i => i.Category).Where(c => c.Length > 0).Distinct().OrderBy(c => c)).ToList();
        ModeFilter.ItemsSource = new[] { ModeAll, ModeMain, ModeInventory, ModeWishlist };
        CategoryFilter.SelectedIndex = 0;
        ModeFilter.SelectedIndex = 0;
        _ready = true;
        Loaded += (_, _) => { Stats.Update(App.Db.GetStats(), 1); Render(); };
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (_ready && IsLoaded) Render();
    }

    private IEnumerable<GalleryImage> Filtered()
    {
        IEnumerable<GalleryImage> list = _all;
        var q = (SearchBox.Text ?? "").Trim();
        if (q.Length > 0)
            list = list.Where(i => Has(i.DeviceName, q) || Has(i.Manufacturer, q) || Has(i.Category, q) || Has(i.InventoryId, q));
        if (CategoryFilter.SelectedItem is string c && c != AllCategories) list = list.Where(i => i.Category == c);
        switch (ModeFilter.SelectedItem as string)
        {
            case ModeMain:
                list = list.GroupBy(i => i.DeviceId).Select(g => g.First());   // erstes Bild je Gerät = Hauptbild
                break;
            case ModeInventory:
                list = list.Where(i => i.Status != Catalog.StatusWishlist && i.Status != Catalog.StatusSold);
                break;
            case ModeWishlist:
                list = list.Where(i => i.Status == Catalog.StatusWishlist);
                break;
        }
        return list;
    }

    private static bool Has(string v, string q) => !string.IsNullOrEmpty(v) && v.Contains(q, StringComparison.CurrentCultureIgnoreCase);

    private void Render()
    {
        var items = Filtered().ToList();
        int gen = ++_generation;
        Tiles.Children.Clear();
        EmptyHint.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        int devices = items.Select(i => i.DeviceId).Distinct().Count();
        CountText.Text = items.Count == 1 ? "1 Bild" : $"{items.Count} Bilder von {devices} Geräten";

        var pending = new List<(Image Img, string Path)>();
        foreach (var it in items)
        {
            var (tile, img) = Tile(it);
            Tiles.Children.Add(tile);
            pending.Add((img, it.Path));
        }

        // Bilder im Hintergrund laden (verkleinert), damit die Seite sofort erscheint
        Task.Run(() =>
        {
            foreach (var (img, path) in pending)
            {
                if (gen != _generation) return;
                var bmp = ImageLoader.Load(path, 360);
                Dispatcher.BeginInvoke(() => { if (gen == _generation) img.Source = bmp; });
            }
        });
    }

    private (UIElement Tile, Image Img) Tile(GalleryImage it)
    {
        var card = new Border
        {
            Style = (Style)FindResource("Card"),
            Width = TileWidth,
            Margin = new Thickness(0, 0, 18, 18),
            Padding = new Thickness(0),
            Cursor = Cursors.Hand,
            ToolTip = $"{it.DeviceName}\n{System.IO.Path.GetFileName(it.Path)}"
        };
        var sp = new StackPanel();
        var frame = new Border
        {
            Height = ImageHeight,
            CornerRadius = new CornerRadius(12, 12, 0, 0),
            Background = (Brush)FindResource("ItemHoverBrush"),
            ClipToBounds = true
        };
        var img = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(10) };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        frame.Child = img;
        sp.Children.Add(frame);

        var text = new StackPanel { Margin = new Thickness(14, 10, 14, 12) };
        text.Children.Add(new TextBlock { Text = it.DeviceName, FontSize = 14.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        var sub = string.Join("  ·  ", new[] { it.Category, it.InventoryId }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (it.Status == Catalog.StatusWishlist) sub = "Wishlist" + (sub.Length > 0 ? "  ·  " + sub : "");
        else if (it.Status == Catalog.StatusSold) sub = "Verkauft" + (sub.Length > 0 ? "  ·  " + sub : "");
        text.Children.Add(new TextBlock { Text = sub, Style = (Style)FindResource("Muted"), FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
        sp.Children.Add(text);
        card.Child = sp;

        card.MouseEnter += (_, _) => card.BorderBrush = (Brush)FindResource("AccentBrush");
        card.MouseLeave += (_, _) => card.ClearValue(Border.BorderBrushProperty);
        var id = it.DeviceId;
        card.MouseLeftButtonUp += (_, _) => MainWindow.Instance.OpenDevice(id);
        return (card, img);
    }
}
