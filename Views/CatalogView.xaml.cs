using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class CatalogView : UserControl
{
    public static readonly DependencyProperty CardWidthProperty =
        DependencyProperty.Register(nameof(CardWidth), typeof(double), typeof(CatalogView), new PropertyMetadata(300.0));

    public double CardWidth
    {
        get => (double)GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    private const string AllCategories = "Alle Kategorien";
    private const string AllStatus = "Alle Status";
    private static readonly string[] SortOptions =
        { "Zuletzt bearbeitet", "Name (A–Z)", "Hersteller", "Inventar-ID", "Preis (absteigend)", "Preis (aufsteigend)", "Favoriten zuerst" };

    private List<Device> _all = new();
    private bool _ready;
    private long _selectId;

    // Ansicht merkt sich Filter über Seitenwechsel hinweg
    private static string _lastSearch = "";
    private static int _lastSort;
    private static bool _lastListMode = true;   // Standard: Listenansicht

    public CatalogView(long selectId = 0)
    {
        InitializeComponent();
        _selectId = selectId;

        SortBox.ItemsSource = SortOptions;
        SortBox.SelectedIndex = _lastSort;
        StatusBox.ItemsSource = new[] { AllStatus }.Concat(Catalog.Statuses).ToList();
        StatusBox.SelectedIndex = 0;
        SearchBox.Text = _lastSearch;
        if (_lastListMode) ListMode.IsChecked = true;

        Reload();
        _ready = true;
        ApplyFilter();
    }

    private void Reload()
    {
        _all = App.Db.GetDevices();
        Stats.Update(App.Db.GetStats(), 0);

        var current = CategoryBox.SelectedItem as string;
        var cats = _all.Select(d => d.Category).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c => c).ToList();
        cats.Insert(0, AllCategories);
        CategoryBox.ItemsSource = cats;
        CategoryBox.SelectedItem = current != null && cats.Contains(current) ? current : AllCategories;
    }

    private void ApplyFilter()
    {
        if (!_ready) return;

        var q = (SearchBox.Text ?? "").Trim();
        var cat = CategoryBox.SelectedItem as string ?? AllCategories;
        var status = StatusBox.SelectedItem as string ?? AllStatus;
        _lastSearch = q;
        _lastSort = Math.Max(0, SortBox.SelectedIndex);

        IEnumerable<Device> items = _all;
        items = status == AllStatus ? items.Where(d => !d.IsWishlist) : items.Where(d => d.Status == status);
        if (cat != AllCategories) items = items.Where(d => d.Category == cat);
        if (q.Length > 0)
        {
            var terms = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            items = items.Where(d =>
            {
                var hay = $"{d.Name} {d.Manufacturer} {d.Category} {d.InventoryId} {d.ModuleType} {d.CaseName} {d.SerialNumber} {d.Dealer}";
                return terms.All(t => hay.Contains(t, StringComparison.OrdinalIgnoreCase));
            });
        }

        items = _lastSort switch
        {
            1 => items.OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase),
            2 => items.OrderBy(d => d.Manufacturer, StringComparer.CurrentCultureIgnoreCase).ThenBy(d => d.Name),
            3 => items.OrderBy(d => d.InventoryId, StringComparer.OrdinalIgnoreCase),
            4 => items.OrderByDescending(d => d.Price ?? 0),
            5 => items.OrderBy(d => d.Price ?? double.MaxValue),
            6 => items.OrderByDescending(d => d.IsFavorite).ThenByDescending(d => d.UpdatedAt),
            _ => items.OrderByDescending(d => d.UpdatedAt)
        };

        var list = items.ToList();
        var prevId = _selectId != 0 ? _selectId : (DeviceList.SelectedItem as Device)?.Id ?? 0;
        DeviceList.ItemsSource = list;
        CountText.Text = $"Geräte ({list.Count})";
        NoResults.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var sel = list.FirstOrDefault(d => d.Id == prevId) ?? list.FirstOrDefault();
        DeviceList.SelectedItem = sel;
        if (sel != null && _selectId != 0) DeviceList.ScrollIntoView(sel);
        _selectId = 0;
        ShowPanel(sel);
    }

    private void ShowPanel(Device d)
    {
        DetailPanel.DataContext = d;
        DetailPanel.Visibility = d == null ? Visibility.Collapsed : Visibility.Visible;
        PanelEmpty.Visibility = d == null ? Visibility.Visible : Visibility.Collapsed;
    }

    // ------------------------------------------------------------ Events

    private void Filter_Changed(object sender, RoutedEventArgs e) => ApplyFilter();

    private void ViewMode_Checked(object sender, RoutedEventArgs e)
    {
        if (DeviceList == null) return;
        bool list = ListMode.IsChecked == true;
        _lastListMode = list;
        DeviceList.ItemContainerStyle = (Style)FindResource(list ? "RowItem" : "CardItem");
        DeviceList.ItemTemplate = (DataTemplate)FindResource(list ? "RowTemplate" : "CardTemplate");
        DeviceList.ItemsPanel = (ItemsPanelTemplate)FindResource(list ? "StackPanelTemplate" : "WrapPanelTemplate");
    }

    private void DeviceList_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Kachelbreite so berechnen, dass die Reihe sauber ausgefüllt wird
        double available = e.NewSize.Width - 14; // Scrollbar
        const double gap = 16, min = 270;
        int cols = Math.Max(1, (int)((available + gap) / (min + gap)));
        CardWidth = Math.Floor((available + gap) / cols - gap) - 2;
    }

    private void DeviceList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => ShowPanel(DeviceList.SelectedItem as Device);

    private void DeviceList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject src && ItemsControl.ContainerFromElement(DeviceList, src) is ListBoxItem item
            && item.DataContext is Device d)
            MainWindow.Instance.OpenDevice(d.Id);
    }

    private void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is Device d)
        {
            d.IsFavorite = !d.IsFavorite;
            App.Db.SetFavorite(d.Id, d.IsFavorite);
        }
    }

    private void OpenDetails_Click(object sender, RoutedEventArgs e)
    {
        if (DetailPanel.DataContext is Device d) MainWindow.Instance.OpenDevice(d.Id);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (DetailPanel.DataContext is not Device d) return;
        var det = App.Db.GetDetails(d.Id);
        if (det == null) return;
        var w = new EditDeviceWindow(det) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true)
        {
            _selectId = w.Deleted ? 0 : d.Id;
            Reload();
            ApplyFilter();
        }
    }

    private void ImportImage_Click(object sender, RoutedEventArgs e)
    {
        if (DetailPanel.DataContext is not Device d) return;
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Gerätebilder importieren"),
            Filter = Loc.T("Bilder|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.webp|Alle Dateien|*.*"),
            Multiselect = true
        };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames)
            App.Db.AddImage(d.Id, FileStore.CopyImage(d.Id, f));
        _selectId = d.Id;
        Reload();
        ApplyFilter();
    }

    private void NewFromThomann_Click(object sender, RoutedEventArgs e) => NewDevice(Services.ThomannClipboard.Url());

    private void NewDevice_Click(object sender, RoutedEventArgs e) => NewDevice(null);

    private void NewDevice(string thomannUrl)
    {
        var w = new EditDeviceWindow(null, thomannUrl: thomannUrl) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true && w.SavedId > 0)
        {
            if (w.StartLookup) { MainWindow.Instance.OpenDevice(w.SavedId, true); return; }
            _selectId = w.SavedId;
            Reload();
            ApplyFilter();
        }
    }
}
