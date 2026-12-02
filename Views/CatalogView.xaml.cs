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
        { "Zuletzt bearbeitet", "Name (A–Z)", "Hersteller", "Inventar-ID", "Preis (absteigend)", "Preis (aufsteigend)", "Favoriten zuerst",
          "Kategorie", "Status", "Name (Z–A)" };

    private List<Device> _all = new();
    private bool _ready;
    private long _selectId;

    // Ansicht merkt sich Filter über Seitenwechsel hinweg
    private static string _lastSearch = "";
    private static int _lastSort;
    private static bool _lastListMode = true;   // Standard: Listenansicht

    public CatalogView(long selectId = 0, string status = null)
    {
        InitializeComponent();
        _selectId = selectId;

        SortBox.ItemsSource = SortOptions;
        SortBox.SelectedIndex = _lastSort;
        StatusBox.ItemsSource = new[] { AllStatus }.Concat(Catalog.Statuses).ToList();
        StatusBox.SelectedIndex = 0;
        if (status != null && Catalog.Statuses.Contains(status)) { StatusBox.SelectedItem = status; _lastSearch = ""; }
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
                var hay = $"{d.Name} {d.Manufacturer} {d.Category} {d.InventoryId} {d.ModuleType} {d.CaseName} {d.SerialNumber} {d.Dealer} {(d.IsLent ? d.LoanTo : "")}";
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
            7 => items.OrderBy(d => Loc.T(d.Category), StringComparer.CurrentCultureIgnoreCase).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase),
            8 => items.OrderBy(d => Loc.T(d.DisplayStatus), StringComparer.CurrentCultureIgnoreCase).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase),
            9 => items.OrderByDescending(d => d.Name, StringComparer.CurrentCultureIgnoreCase),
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
        UpdateHeader();
        UpdateBulk();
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
        UpdateHeader();
    }

    // ------------------------------------------------------------ Spaltenköpfe, Mehrfachauswahl, Tastatur (ab 1.28.0)

    private void UpdateHeader()
    {
        if (ListHeader == null) return;
        ListHeader.Visibility = ListMode.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        var heads = new (Button B, int[] Sorts, string Label)[]
        {
            (HeadName, new[] { 1, 9 }, "Name"), (HeadCategory, new[] { 7 }, "Kategorie"), (HeadId, new[] { 3 }, "Inventar-ID"),
            (HeadStatus, new[] { 8 }, "Status"), (HeadPrice, new[] { 4, 5 }, "Preis")
        };
        foreach (var (b, sorts, label) in heads)
        {
            int i = Array.IndexOf(sorts, _lastSort);
            bool active = i >= 0;
            var arrow = !active ? "" : (_lastSort is 9 or 4) ? "  ▼" : "  ▲";
            b.Content = Loc.T(label) + arrow;
            b.Foreground = (System.Windows.Media.Brush)FindResource(active ? "AccentSoftBrush" : "TextMutedBrush");
            b.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }

    private void Header_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button b) return;
        int sort = b == HeadName ? 1 : b == HeadCategory ? 7 : b == HeadId ? 3 : b == HeadStatus ? 8 : 4;
        // erneuter Klick kehrt die Richtung um (Name A–Z/Z–A, Preis ab-/aufsteigend)
        if (sort == 1 && _lastSort == 1) sort = 9;
        else if (sort == 4 && _lastSort == 4) sort = 5;
        SortBox.SelectedIndex = sort;
    }

    private List<Device> Selected => DeviceList.SelectedItems.OfType<Device>().ToList();

    private void UpdateBulk()
    {
        var n = DeviceList.SelectedItems.Count;
        BulkBar.Visibility = n > 1 ? Visibility.Visible : Visibility.Collapsed;
        BulkText.Text = Loc.N(n, "{0} Gerät ausgewählt", "{0} Geräte ausgewählt");
    }

    private void BulkClear_Click(object sender, RoutedEventArgs e)
    {
        var keep = DeviceList.SelectedItem;
        DeviceList.SelectedItems.Clear();
        if (keep != null) DeviceList.SelectedItem = keep;
    }

    private void ReloadKeepingSelection(IEnumerable<long> ids)
    {
        var set = ids.ToHashSet();
        Reload();
        ApplyFilter();
        foreach (var d in DeviceList.Items.OfType<Device>().Where(d => set.Contains(d.Id))) DeviceList.SelectedItems.Add(d);
    }

    private void PickFromMenu(FrameworkElement anchor, IEnumerable<string> values, Action<string> pick, string otherPrompt = null)
    {
        var cm = new ContextMenu { PlacementTarget = anchor, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var v in values)
        {
            var mi = new MenuItem { Header = Loc.T(v) };
            var val = v;
            mi.Click += (_, _) => pick(val);
            cm.Items.Add(mi);
        }
        if (otherPrompt != null)
        {
            cm.Items.Add(new Separator());
            var other = new MenuItem { Header = Loc.T("Andere …") };
            other.Click += (_, _) =>
            {
                var t = TextPrompt.Ask(Window.GetWindow(this), otherPrompt, otherPrompt, "");
                if (!string.IsNullOrWhiteSpace(t)) pick(t.Trim());
            };
            cm.Items.Add(other);
        }
        cm.IsOpen = true;
    }

    private void BulkStatus_Click(object sender, RoutedEventArgs e)
    {
        var sel = Selected;
        PickFromMenu((FrameworkElement)sender, Catalog.Statuses, st =>
        {
            App.Db.SetDevicesStatus(sel.Select(d => d.Id), st);
            ReloadKeepingSelection(sel.Select(d => d.Id));
            Toast.Show(Loc.N(sel.Count, "Status von {0} Gerät geändert", "Status von {0} Geräten geändert"), null, Toast.Kind.Success, translate: false);
        });
    }

    private void BulkCategory_Click(object sender, RoutedEventArgs e)
    {
        var sel = Selected;
        var cats = _all.Select(d => d.Category).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().OrderBy(c => Loc.T(c)).ToList();
        PickFromMenu((FrameworkElement)sender, cats, cat =>
        {
            App.Db.SetDevicesCategory(sel.Select(d => d.Id), cat);
            ReloadKeepingSelection(sel.Select(d => d.Id));
            Toast.Show(Loc.N(sel.Count, "Kategorie von {0} Gerät geändert", "Kategorie von {0} Geräten geändert"), null, Toast.Kind.Success, translate: false);
        }, "Neue Kategorie");
    }

    private void BulkFavorite_Click(object sender, RoutedEventArgs e)
    {
        var sel = Selected;
        bool fav = !sel.All(d => d.IsFavorite);
        App.Db.SetFavorites(sel.Select(d => d.Id), fav);
        foreach (var d in sel) d.IsFavorite = fav;
    }

    private void BulkPdf_Click(object sender, RoutedEventArgs e)
    {
        var sel = Selected.OrderBy(d => d.InventoryId, StringComparer.OrdinalIgnoreCase).ToList();
        PdfExporter.ExportInventory(sel, "Inventarliste");
    }

    private void BulkDelete_Click(object sender, RoutedEventArgs e) => DeleteSelected();

    private void DeleteSelected()
    {
        var sel = Selected;
        if (sel.Count == 0) return;
        var text = sel.Count == 1
            ? Loc.F("„{0}“ wirklich löschen? Bilder, Dokumente und Einträge des Geräts werden entfernt.", sel[0].Name)
            : Loc.F("{0} Geräte wirklich löschen? Bilder, Dokumente und Einträge dieser Geräte werden entfernt.", sel.Count)
              + "\n\n" + string.Join("\n", sel.Take(12).Select(d => "• " + d.Name)) + (sel.Count > 12 ? "\n…" : "");
        if (Dlg.Show(Window.GetWindow(this), text, "Löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { BackupService.Create("vor-loeschen"); } catch { }
        foreach (var d in sel) App.Db.DeleteDevice(d.Id);
        Reload();
        ApplyFilter();
        Toast.Show(Loc.N(sel.Count, "{0} Gerät gelöscht", "{0} Geräte gelöscht") + "  ·  " + Loc.T("Sicherung „vor-loeschen“ angelegt"), null, Toast.Kind.Success, translate: false);
    }

    private void DeviceList_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DeviceList.SelectedItem is Device d)
        {
            e.Handled = true;
            MainWindow.Instance.OpenDevice(d.Id);
        }
        else if (e.Key == Key.Delete)
        {
            e.Handled = true;
            DeleteSelected();
        }
        else if (e.Key == Key.F2 && DeviceList.SelectedItem is Device)
        {
            e.Handled = true;
            Edit_Click(sender, e);
        }
    }

    private void ResetFilter_Click(object sender, RoutedEventArgs e)
    {
        _ready = false;
        SearchBox.Text = "";
        CategoryBox.SelectedItem = AllCategories;
        StatusBox.SelectedIndex = 0;
        _ready = true;
        ApplyFilter();
        SearchBox.Focus();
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
    {
        ShowPanel(DeviceList.SelectedItem as Device);
        UpdateBulk();
    }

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


    private void NewDevice_Click(object sender, RoutedEventArgs e) => NewDevice(null);

    /// <summary>Die angezeigten Geräte (Filter und Sortierung wie in der Liste) als PDF.</summary>
    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        var list = (DeviceList.ItemsSource as IEnumerable<Device>)?.ToList() ?? new List<Device>();
        if (list.Count == 0) { Toast.Show("Keine Geräte in der Liste."); return; }
        PdfExporter.ExportInventory(list, list.Count == _all.Count ? "Inventarliste" : "Gerätekatalog (Auswahl)");
    }

    private void Insurance_Click(object sender, RoutedEventArgs e)
    {
        var w = new InsuranceExportWindow { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true && w.Result?.Count > 0)
            PdfExporter.ExportInsurance(w.Result, w.Options);
    }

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
