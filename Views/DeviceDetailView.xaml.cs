using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public class ThumbItem
{
    public DeviceImage Image { get; set; }
    public string Path => Image?.Path;
    public int Index { get; set; }
    public bool IsCurrent { get; set; }
}

public partial class DeviceDetailView : UserControl
{
    private readonly long _id;
    private DeviceDetails _det;
    private int _imageIndex;
    private bool _loadingNotes;
    private bool _notesDirty;

    private readonly MainWindow.Page _origin;

    public DeviceDetailView(long id, bool startLookup = false, MainWindow.Page origin = MainWindow.Page.Devices)
    {
        InitializeComponent();
        _id = id;
        _origin = origin;
        BackButton.Content = MainWindow.BackLabel(origin);
        ResearchButton.Content = Loc.T("Recherche") + "  ▾";
        Loc.SetSkip(ResearchButton, true);
        Unloaded += (_, _) => SaveNotesIfDirty();
        Load();
        if (startLookup)
            Loaded += OpenLookupOnce;
    }

    private void OpenLookupOnce(object sender, RoutedEventArgs e)
    {
        Loaded -= OpenLookupOnce;
        Dispatcher.BeginInvoke(new Action(() => Lookup_Click(this, new RoutedEventArgs())), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    // ------------------------------------------------------------ Online-Recherche

    private void Sell_Click(object sender, RoutedEventArgs e)
    {
        if (_det == null) return;
        var d = _det.Device;
        if (d.IsWishlist || d.Status == Catalog.StatusSold) return;
        SaveNotesIfDirty();
        if (!d.ForSale) App.Db.SetForSale(_id, true);
        MainWindow.Instance?.Navigate(MainWindow.Page.Sale);
    }

    private void ManufacturerResearch_Click(object sender, RoutedEventArgs e)
    {
        if (_det == null) return;
        SaveNotesIfDirty();
        var w = new ManufacturerResearchWindow(_id) { Owner = Window.GetWindow(this) };
        w.ShowDialog();
        if (w.Changed) Reload();
    }

    private void Lookup_Click(object sender, RoutedEventArgs e)
    {
        if (_det == null) return;
        SaveNotesIfDirty();
        var det = App.Db.GetDetails(_id);
        if (det == null) return;
        var w = new OnlineLookupWindow(det) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true && w.Applied)
        {
            bool hadImages = _det.Images.Count > 0;
            Reload();
            if (!hadImages) { _imageIndex = 0; ShowImage(); }
        }
    }

    private void Load()
    {
        _det = App.Db.GetDetails(_id);
        if (_det == null)
        {
            Dispatcher.BeginInvoke(new Action(() => MainWindow.Instance.OpenCatalog()));
            return;
        }
        DataContext = _det;
        var dev = _det.Device;
        SellButton.Visibility = dev.IsWishlist || dev.Status == Catalog.StatusSold ? Visibility.Collapsed : Visibility.Visible;
        SellButton.Content = dev.ForSale ? "In der Verkaufsliste" : "Verkaufen";
        RenderLoans();

        SpecsEmpty.Visibility = _det.Specs.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        DocsEmpty.Visibility = _det.Documents.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateMaintenance();
        bool hasPurchase = _det.Device.HasPurchaseInfo;
        PurchaseEmpty.Visibility = hasPurchase ? Visibility.Collapsed : Visibility.Visible;
        PurchaseGrid.Visibility = hasPurchase ? Visibility.Visible : Visibility.Collapsed;
        var receipts = _det.Documents.Where(d => d.DocType is "Rechnung" or "Garantie").ToList();
        ReceiptInfo.Text = receipts.Count == 0
            ? "Kein Beleg hinterlegt."
            : "Beleg: " + string.Join(", ", receipts.Select(d => d.Title)) + "  (unter Dokumente)";
        RenderFirmware();
        RenderSoftware(App.Db.GetSoftwareForDevice(_det.Device.Id));
        RenderSounds();
        LinksEmpty.Visibility = _det.Links.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        _imageIndex = Math.Min(_imageIndex, Math.Max(0, _det.Images.Count - 1));
        ShowImage();
        LoadNotes();
    }

    // ------------------------------------------------------------ Bilder

    private void ShowImage()
    {
        var imgs = _det.Images;
        if (imgs.Count == 0)
        {
            MainImage.Source = null;
            ImagePlaceholder.Visibility = Visibility.Visible;
            Thumbs.ItemsSource = null;
            return;
        }
        if (_imageIndex < 0) _imageIndex = imgs.Count - 1;
        if (_imageIndex >= imgs.Count) _imageIndex = 0;

        MainImage.Source = ImageLoader.Load(imgs[_imageIndex].Path, 1400);
        ImagePlaceholder.Visibility = MainImage.Source == null ? Visibility.Visible : Visibility.Collapsed;
        Thumbs.ItemsSource = imgs.Select((im, i) => new ThumbItem { Image = im, Index = i, IsCurrent = i == _imageIndex }).ToList();
    }

    private void PrevImage_Click(object sender, RoutedEventArgs e) { _imageIndex--; ShowImage(); }
    private void NextImage_Click(object sender, RoutedEventArgs e) { _imageIndex++; ShowImage(); }

    private void Thumb_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ThumbItem t) { _imageIndex = t.Index; ShowImage(); }
    }

    private void SetPrimary_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ThumbItem t) return;
        App.Db.SetPrimaryImage(t.Image);
        _imageIndex = 0;
        Reload();
    }

    private void RemoveImage_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ThumbItem t) return;
        if (Dlg.Show("Dieses Bild entfernen?", "Bild entfernen", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        MainImage.Source = null;
        App.Db.RemoveImage(t.Image);
        Reload();
    }

    private void ImportImage_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Gerätebilder importieren"),
            Filter = Loc.T("Bilder|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.webp|Alle Dateien|*.*"),
            Multiselect = true
        };
        if (dlg.ShowDialog() == true) ImportImages(dlg.FileNames);
    }

    private void ImportImages(IEnumerable<string> files)
    {
        int added = 0;
        foreach (var f in files.Where(FileStore.IsImage))
        {
            App.Db.AddImage(_id, FileStore.CopyImage(_id, f));
            added++;
        }
        if (added == 0) return;
        Reload();
        _imageIndex = _det.Images.Count - 1;
        ShowImage();
    }

    private void Image_DragOver(object sender, DragEventArgs e)
    {
        bool ok = e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Bitmap)
                  || e.Data.GetDataPresent("UniformResourceLocatorW") || e.Data.GetDataPresent(DataFormats.UnicodeText);
        e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void Image_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files) { ImportImages(files); return; }
        if (e.Data.GetData(DataFormats.Bitmap) is BitmapSource bmp) { AddImageBytes(FileStore.EncodePng(bmp), ".png"); return; }
        var url = ReadUrl(e.Data);
        if (url != null) await ImportFromUrlAsync(url);
    }

    private static string ReadUrl(IDataObject data)
    {
        try
        {
            string text = null;
            if (data.GetDataPresent("UniformResourceLocatorW") && data.GetData("UniformResourceLocatorW") is MemoryStream ms)
                text = System.Text.Encoding.Unicode.GetString(ms.ToArray()).TrimEnd('\0');
            if (string.IsNullOrWhiteSpace(text) && data.GetDataPresent(DataFormats.UnicodeText))
                text = data.GetData(DataFormats.UnicodeText) as string;
            text = text?.Trim().Split('\n')[0].Trim();
            return text != null && text.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? text : null;
        }
        catch { return null; }
    }

    private async Task ImportFromUrlAsync(string url)
    {
        ImagePlaceholder.Visibility = Visibility.Collapsed;
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            var img = await OnlineLookup.DownloadImageAsync(url, cts.Token);
            if (img == null)
            {
                var pageImg = await OnlineLookup.PageImageAsync(url, cts.Token);
                if (pageImg != null) img = await OnlineLookup.DownloadImageAsync(pageImg, cts.Token);
            }
            if (img == null)
            {
                Dlg.Show("Unter dieser Adresse wurde kein Bild gefunden:\n" + url, "Bild laden", MessageBoxButton.OK, MessageBoxImage.Information);
                ShowImage();
                return;
            }
            AddImageBytes(img.Bytes, img.Extension);
        }
        catch (Exception ex)
        {
            Dlg.Show("Bild konnte nicht geladen werden:\n" + ex.Message, "Bild laden", MessageBoxButton.OK, MessageBoxImage.Warning);
            ShowImage();
        }
    }

    private void AddImageBytes(byte[] bytes, string ext)
    {
        App.Db.AddImage(_id, FileStore.SaveImageBytes(_id, bytes, ext));
        Reload();
        _imageIndex = _det.Images.Count - 1;
        ShowImage();
    }

    private async void PasteImage_Click(object sender, RoutedEventArgs e) => await PasteImageAsync();

    private async Task PasteImageAsync()
    {
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList().Cast<string>().ToList();
                if (files.Any(FileStore.IsImage)) { ImportImages(files); return; }
            }
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is BitmapSource bmp)
            {
                AddImageBytes(FileStore.EncodePng(bmp), ".png");
                return;
            }
            if (Clipboard.ContainsText())
            {
                var t = Clipboard.GetText().Trim();
                if (t.StartsWith("http", StringComparison.OrdinalIgnoreCase)) { await ImportFromUrlAsync(t); return; }
            }
            Dlg.Show("Die Zwischenablage enthält kein Bild und keine Bild-Adresse.", "Einfügen", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Dlg.Show("Einfügen fehlgeschlagen:\n" + ex.Message, "Einfügen", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void View_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        // F2 → alles bearbeiten (wie im Katalog)
        if (e.Key == Key.F2 && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            Edit_Click(this, new RoutedEventArgs());
            return;
        }
        // Strg+V außerhalb der Notizen → Bild einfügen
        if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && !NotesBox.IsKeyboardFocusWithin
            && Keyboard.FocusedElement is not TextBox)
        {
            e.Handled = true;
            await PasteImageAsync();
        }
    }

    // ------------------------------------------------------------ Notizen

    private void LoadNotes()
    {
        _loadingNotes = true;
        RichNotes.LoadInto(NotesBox.Document, _det.Device.Notes);
        _loadingNotes = false;
        _notesDirty = false;
        UpdateNotesStamp();
    }

    private void UpdateNotesStamp()
    {
        var t = _det.Device.NotesUpdatedAt;
        NotesStamp.Text = t.HasValue ? "Zuletzt bearbeitet: " + Fmt.Stamp(t.Value) : "";
    }

    private void Notes_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_loadingNotes) _notesDirty = true;
    }

    private void Notes_LostFocus(object sender, RoutedEventArgs e) => SaveNotesIfDirty();

    public void SaveNotesIfDirty()
    {
        if (!_notesDirty || _det == null) return;
        _notesDirty = false;
        var xaml = RichNotes.Save(NotesBox.Document);
        App.Db.UpdateNotes(_id, xaml);
        _det.Device.Notes = xaml;
        _det.Device.NotesUpdatedAt = DateTime.Now;
        UpdateNotesStamp();
    }

    // ------------------------------------------------------------ Dokumente

    private void AddDocument_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Dokumente hinzufügen"),
            Filter = Loc.T("Dokumente, Presets, Firmware, Treiber|*.pdf;*.txt;*.doc;*.docx;*.rtf;*.md;*.xls;*.xlsx;*.csv;*.zip;*.syx;*.mid;*.uf2;*.bin;*.hex;*.exe;*.msi;*.wav;*.aif|PDF|*.pdf|Alle Dateien|*.*"),
            Multiselect = true
        };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames)
        {
            // je nach Art in Manuals, Firmware, Treiber, Presets oder Samples ablegen und im passenden Bereich eintragen
            var doc = FileStore.CopyDocument(_id, f);
            FileOrganizer.AttachToDevice(_id, doc.Path);
        }
        Reload();
    }

    // ------------------------------------------------------------ Wartung & Pflege

    private void UpdateMaintenance()
    {
        MaintenanceList.ItemsSource = _det.Maintenance;
        MaintenanceEmpty.Visibility = _det.Maintenance.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        DueList.ItemsSource = _det.Device.IsWishlist ? null : MaintenanceService.ForDevice(_det);
        var cost = _det.Maintenance.Sum(m => m.Cost ?? 0);
        MaintenanceSum.Text = _det.Maintenance.Count == 0 ? ""
            : $"{_det.Maintenance.Count} Einträge" + (cost > 0 ? $"  ·  Kosten gesamt {Fmt.Price(cost)}" : "");
    }

    private void AddMaintenance_Click(object sender, RoutedEventArgs e) => OpenMaintenance(null, null);

    private void Maintenance_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is MaintenanceEntry m) OpenMaintenance(m, null);
    }

    private void DueDone_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is MaintenanceDue due) OpenMaintenance(null, due.Kind);
    }

    private void OpenMaintenance(MaintenanceEntry entry, string kind)
    {
        var w = new MaintenanceEntryWindow(_det.Device, entry, kind) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Reload();
    }

    private void Reminders_Click(object sender, RoutedEventArgs e)
    {
        var w = new MaintenanceRemindersWindow(_det.Device, _det.Reminders) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Reload();
    }

    private void AddReceipt_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Rechnung / Beleg hinzufügen"),
            Filter = Loc.T("Belege (PDF, Bilder)|*.pdf;*.jpg;*.jpeg;*.png;*.heic;*.tif;*.tiff|Alle Dateien|*.*"),
            Multiselect = true
        };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames)
        {
            var guess = FileStore.Describe(f).DocType;
            var doc = FileStore.CopyDocument(_id, f, guess == "Garantie" ? "Garantie" : "Rechnung");
            App.Db.AddDocument(doc);
        }
        Reload();
    }

    private static DeviceDocument DocOf(object sender) => (sender as FrameworkElement)?.DataContext as DeviceDocument;

    private void OpenDocument_Click(object sender, RoutedEventArgs e)
    {
        var d = DocOf(sender);
        if (d == null) return;
        if (!d.Exists) { Dlg.Show("Die Datei wurde nicht gefunden:\n" + d.Path, "Dokument", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        Shell.Open(d.Path);
    }

    private void ShowDocument_Click(object sender, RoutedEventArgs e)
    {
        var d = DocOf(sender);
        if (d != null) Shell.ShowInExplorer(d.Path);
    }

    private void RemoveDocument_Click(object sender, RoutedEventArgs e)
    {
        var d = DocOf(sender);
        if (d == null) return;
        if (Dlg.Show($"„{d.Title}“ entfernen?", "Dokument entfernen", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        App.Db.RemoveDocument(d);
        Reload();
    }

    private void DocMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.ContextMenu != null)
        {
            b.ContextMenu.PlacementTarget = b;
            b.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            b.ContextMenu.IsOpen = true;
        }
    }

    // ------------------------------------------------------------ Firmware & Links

    private void CheckUpdates_Click(object sender, RoutedEventArgs e)
    {
        var link = _det.Links.FirstOrDefault(l => l.Glyph == "") ?? _det.Links.FirstOrDefault();
        if (link != null) { Shell.Open(link.Url); return; }
        var query = Uri.EscapeDataString($"{_det.Device.Manufacturer} {_det.Device.Name} firmware update");
        Shell.Open("https://www.google.com/search?q=" + query);
    }

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is DeviceLink l) Shell.Open(l.Url);
    }

    // ------------------------------------------------------------ Kopfaktionen

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscardEdits()) return;
        SaveNotesIfDirty();
        if (_origin == MainWindow.Page.Devices) MainWindow.Instance.OpenCatalog(_id);
        else MainWindow.Instance.Navigate(_origin);
    }

    private void Kleinanzeigen_Click(object sender, RoutedEventArgs e)
    {
        if (_det?.Device is { } d) Shell.OpenKleinanzeigen(d.Manufacturer, d.Name);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscardEdits()) return;
        SaveNotesIfDirty();
        var det = App.Db.GetDetails(_id);
        if (det == null) return;
        var w = new EditDeviceWindow(det) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        if (w.Deleted) { _det = null; MainWindow.Instance.OpenCatalog(); return; }
        Reload();
    }

    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        SaveNotesIfDirty();
        var det = App.Db.GetDetails(_id);
        if (det != null) PdfExporter.ExportDevice(det);
    }

    private void Reload()
    {
        SaveNotesIfDirty();
        Load();
    }

    // ------------------------------------------------------------ Firmware (Einträge mit Dateien)

    private T Res<T>(string key) => (T)FindResource(key);

    private void RenderFirmware()
    {
        FwList.Children.Clear();
        FirmwareEmpty.Visibility = _det.Firmware.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var f in _det.Firmware)
        {
            FwList.Children.Add(new Border { Height = 1, Background = Res<Brush>("DividerBrush") });
            var g = new Grid { Height = 48 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new TextBlock { Style = Res<Style>("Icon"), Text = f.Glyph, FontSize = 18, Foreground = Res<Brush>("TextMutedBrush"), Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            var n = new TextBlock { Text = f.Component, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            Grid.SetColumn(n, 1); g.Children.Add(n);
            var v = new TextBlock { Text = f.VersionText, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 14, 0) };
            Grid.SetColumn(v, 2); g.Children.Add(v);
            var pill = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3, 10, 3), BorderThickness = new Thickness(1), BorderBrush = f.StateBrush, Background = Res<Brush>("OkPillBgBrush"), VerticalAlignment = VerticalAlignment.Center };
            var ps = new StackPanel { Orientation = Orientation.Horizontal };
            ps.Children.Add(new TextBlock { Text = f.DisplayState, FontSize = 12.5, Foreground = f.StateBrush });
            ps.Children.Add(new TextBlock { Text = f.StateGlyph, FontFamily = (FontFamily)FindResource("IconFont"), FontSize = 11, Foreground = f.StateBrush, Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            pill.Child = ps;
            Grid.SetColumn(pill, 3); g.Children.Add(pill);
            FwList.Children.Add(g);

            foreach (var file in f.Files)
            {
                var row = new Grid { Height = 34, Margin = new Thickness(38, 0, 0, 0) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                var open = new Button { Style = Res<Style>("RowButton"), Padding = new Thickness(2, 0, 2, 0), ToolTip = file.Path };
                var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                sp.Children.Add(new TextBlock { Text = file.Title, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 230, VerticalAlignment = VerticalAlignment.Center });
                sp.Children.Add(new TextBlock { Text = file.Meta, Style = Res<Style>("Muted"), FontSize = 12, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
                open.Content = sp;
                var path = file.Path;
                open.Click += (_, _) => OpenFile(path);
                row.Children.Add(open);
                var fileId = file.Id;
                var menu = MenuButton(new (string, Action)[]
                {
                    ("Öffnen", () => OpenFile(path)),
                    ("Im Explorer anzeigen", () => Shell.ShowInExplorer(path)),
                    ("Als Update-Datei markieren", () => { App.Db.SetFirmwareFileRole(fileId, FirmwareFile.RoleUpdate); Reload(); }),
                    ("Als Changelog markieren", () => { App.Db.SetFirmwareFileRole(fileId, FirmwareFile.RoleChangelog); Reload(); }),
                    ("Als Anleitung markieren", () => { App.Db.SetFirmwareFileRole(fileId, FirmwareFile.RoleGuide); Reload(); }),
                    ("Als Update-Tool markieren", () => { App.Db.SetFirmwareFileRole(fileId, FirmwareFile.RoleTool); Reload(); }),
                    ("Entfernen", () => { if (ConfirmRemove(file.Title)) { App.Db.RemoveFirmwareFile(fileId); Reload(); } })
                });
                Grid.SetColumn(menu, 1);
                row.Children.Add(menu);
                FwList.Children.Add(row);
            }
        }
    }

    private void AddFirmwareFile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = Loc.T("Firmware-Dateien hinzufügen"), Filter = Loc.T("Alle Dateien|*.*"), Multiselect = true };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames)
        {
            var placed = FileLibrary.PlaceIn(f, FileLibrary.KindFirmware, _det.Device.Name);
            FileOrganizer.AddFirmwareFile(_id, placed);
        }
        Reload();
    }

    // ------------------------------------------------------------ Sounds & Presets

    private void RenderSounds()
    {
        SoundsList.Children.Clear();
        var list = App.Db.GetSounds(_id);
        SoundsEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var s in list)
        {
            SoundsList.Children.Add(new Border { Height = 1, Background = Res<Brush>("DividerBrush") });
            var g = new Grid { Height = 50 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            var open = new Button { Style = Res<Style>("RowButton"), Padding = new Thickness(2, 0, 2, 0), ToolTip = Loc.T("Öffnen") };
            var mg = new Grid();
            mg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            mg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var badge = new Border { Width = 28, Height = 34, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Background = Res<Brush>("FileBadgeBgBrush"), BorderBrush = Res<Brush>("FileBadgeBorderBrush"), HorizontalAlignment = HorizontalAlignment.Left };
            badge.Child = new TextBlock { Text = s.Extension.Length > 4 ? s.Extension[..4] : s.Extension, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Res<Brush>("FileBadgeTextBrush"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4) };
            mg.Children.Add(badge);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = s.Title, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis });
            texts.Children.Add(new TextBlock { Text = s.Meta, Style = Res<Style>("Muted"), FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetColumn(texts, 1); mg.Children.Add(texts);
            open.Content = mg;
            var path = s.Path;
            open.Click += (_, _) => OpenFile(path);
            g.Children.Add(open);
            var item = s;
            var menu = MenuButton(new (string, Action)[]
            {
                ("Öffnen", () => OpenFile(path)),
                ("Im Explorer anzeigen", () => Shell.ShowInExplorer(path)),
                ("Notiz bearbeiten …", () =>
                {
                    var note = TextPrompt.Ask(Window.GetWindow(this), "Notiz", Loc.F("Notiz zu „{0}“ (z. B. „Bass für Song X“):", item.Title), item.Notes);
                    if (note != null) { App.Db.UpdateSoundNotes(item.Id, note.Trim()); RenderSounds(); }
                }),
                ("Entfernen", () => { if (ConfirmRemove(item.Title)) { App.Db.RemoveSound(item.Id); RenderSounds(); } })
            });
            Grid.SetColumn(menu, 1); g.Children.Add(menu);
            SoundsList.Children.Add(g);
        }
    }

    private void AddSound_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Sounds & Presets hinzufügen"),
            Filter = Loc.T("Sounds, Presets, Samples|*.syx;*.mid;*.midi;*.zip;*.wav;*.aif;*.aiff;*.flac;*.fxp;*.fxb;*.vstpreset;*.prg;*.pdf;*.txt|Alle Dateien|*.*"),
            Multiselect = true
        };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames)
        {
            var kind = SoundItem.KindOf(f) == "Sample" ? FileLibrary.KindSamples : FileLibrary.KindPresets;
            var placed = FileLibrary.PlaceIn(f, kind, _det.Device.Name);
            App.Db.AddSound(new SoundItem { DeviceId = _id, Title = System.IO.Path.GetFileName(placed), Path = placed, Kind = SoundItem.KindOf(placed), AddedAt = DateTime.Now });
        }
        RenderSounds();
    }

    // ------------------------------------------------------------ Hilfen

    private Button MenuButton((string Label, Action Act)[] actions)
    {
        var b = new Button { Style = Res<Style>("IconButton"), Content = "\uE712", ToolTip = Loc.T("Weitere Aktionen"), VerticalAlignment = VerticalAlignment.Center };
        var cm = new ContextMenu();
        foreach (var (label, act) in actions)
        {
            var mi = new MenuItem { Header = Loc.T(label) };
            mi.Click += (_, _) => act();
            cm.Items.Add(mi);
        }
        b.ContextMenu = cm;
        b.Click += (_, _) => { cm.PlacementTarget = b; cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; cm.IsOpen = true; };
        return b;
    }

    private static void OpenFile(string path)
    {
        if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
        {
            Dlg.Show("Die Datei wurde nicht gefunden:\n" + path, "Datei", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Shell.Open(path);
    }

    private static bool ConfirmRemove(string title) =>
        Dlg.Show(Loc.F("„{0}“ aus der Liste entfernen? Die Datei selbst bleibt im Ordner.", title), "Entfernen",
            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    // ------------------------------------------------------------ verknüpfte Software & Treiber

    private void RenderSoftware(List<Software> sws)
    {
        SwList.Children.Clear();
        SwEmpty.Visibility = sws.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var sw in sws)
        {
            SwList.Children.Add(new Border { Height = 1, Background = Res<Brush>("DividerBrush") });
            var g = new Grid { Height = 50 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            var main = new Button { Style = Res<Style>("RowButton"), Padding = new Thickness(2, 0, 2, 0), ToolTip = Loc.T("Software bearbeiten") };
            var mg = new Grid();
            mg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            mg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mg.Children.Add(new TextBlock { Style = Res<Style>("Icon"), Text = sw.TypeGlyph, FontSize = 18, Foreground = Res<Brush>("TextMutedBrush"), Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = sw.Name, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis });
            var others = sw.DeviceNames.Where(n => n != _det.Device.Name).ToList();
            var sub = string.Join("  ·  ", new[] { sw.Type, string.IsNullOrWhiteSpace(sw.Version) ? "" : "v" + sw.Version.TrimStart('v', 'V'),
                others.Count > 0 ? Loc.F("auch für {0}", string.Join(", ", others)) : "" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            texts.Children.Add(new TextBlock { Text = sub, Style = Res<Style>("Muted"), FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetColumn(texts, 1); mg.Children.Add(texts);
            main.Content = mg;
            var id = sw.Id;
            main.Click += (_, _) => EditSoftware(id);
            g.Children.Add(main);
            var pill = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3, 10, 3), BorderThickness = new Thickness(1), BorderBrush = sw.StatusBrush, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) };
            pill.Child = new TextBlock { Text = sw.Status, FontSize = 12.5, Foreground = sw.StatusBrush };
            Grid.SetColumn(pill, 1); g.Children.Add(pill);
            var acts = new List<(string, Action)> { ("Bearbeiten", () => EditSoftware(id)) };
            var installers = sw.Installers.OrderBy(i => InstallerPlatforms.Order(i.Platform)).ToList();
            foreach (var i in installers)
            {
                var path = i.Path;
                var multi = installers.Count > 1 && i.Platform.Length > 0;
                acts.Add((multi ? $"Installer ({i.Platform}) starten / öffnen" : "Installer starten / öffnen", () => OpenFile(path)));
                acts.Add((multi ? $"Installer ({i.Platform}) im Explorer anzeigen" : "Im Explorer anzeigen", () => Shell.ShowInExplorer(path)));
            }
            acts.Add(("Verknüpfung mit diesem Gerät lösen", () => { App.Db.UnlinkSoftwareDevice(id, _id); RenderSoftware(App.Db.GetSoftwareForDevice(_id)); }));
            var menu = MenuButton(acts.ToArray());
            Grid.SetColumn(menu, 2); g.Children.Add(menu);
            SwList.Children.Add(g);
        }
    }

    private void EditSoftware(long id)
    {
        var w = new SoftwareEditWindow(id) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) RenderSoftware(App.Db.GetSoftwareForDevice(_det.Device.Id));
    }

    private void AddSoftware_Click(object sender, RoutedEventArgs e)
    {
        var linked = App.Db.GetSoftwareForDevice(_id).Select(s => s.Id).ToHashSet();
        var cm = new ContextMenu();
        var create = new MenuItem { Header = Loc.T("Neue Software oder neuen Treiber anlegen …") };
        create.Click += (_, _) =>
        {
            var w = new SoftwareEditWindow(0, _det.Device.Id) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) RenderSoftware(App.Db.GetSoftwareForDevice(_id));
        };
        cm.Items.Add(create);
        var free = App.Db.GetSoftware().Where(s => !linked.Contains(s.Id)).OrderBy(s => s.IsDriver ? 0 : 1).ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (free.Count > 0)
        {
            cm.Items.Add(new Separator());
            var existing = new MenuItem { Header = Loc.T("Vorhandene verknüpfen") };
            foreach (var s in free)
            {
                var mi = new MenuItem { Header = s.IsDriver ? s.Name + "  (" + Loc.T("Treiber") + ")" : s.Name };
                var sid = s.Id;
                mi.Click += (_, _) => { App.Db.LinkSoftwareDevice(sid, _id); RenderSoftware(App.Db.GetSoftwareForDevice(_id)); };
                existing.Items.Add(mi);
            }
            cm.Items.Add(existing);
        }
        cm.PlacementTarget = sender as UIElement;
        cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        cm.IsOpen = true;
    }

    // ------------------------------------------------------------ Sprungleiste (ab 1.28.0)

    private bool _jumpBuilt;

    private void BuildJumpBar()
    {
        _jumpBuilt = true;
        Loc.SetSkip(JumpTitle, true);
        JumpLinksPanel.Children.Clear();
        var targets = new (string Label, FrameworkElement El)[]
        {
            ("Bilder", JumpImages), ("Notizen", JumpNotes), ("Übersicht", JumpOverview), ("Technische Daten", JumpSpecs),
            ("Kauf & Garantie", JumpPurchase), ("Verleih", JumpLoan), ("Dokumente", JumpDocs), ("Firmware", JumpFirmware), ("Links", JumpLinks),
            ("Software & Treiber", JumpSoftware), ("Sounds & Presets", JumpSounds), ("Wartung", JumpMaint),
        };
        foreach (var (label, el) in targets)
        {
            if (el == null || el.Visibility != Visibility.Visible) continue;
            var target = el;
            var b = new Button { Style = (Style)FindResource("LinkButton"), Content = Loc.T(label), Margin = new Thickness(0, 4, 16, 4), FontSize = 13 };
            b.Click += (_, _) => ScrollTo(target);
            JumpLinksPanel.Children.Add(b);
        }
    }

    private void ScrollTo(FrameworkElement el)
    {
        try
        {
            var y = el.TransformToAncestor(ScrollContent).Transform(new Point(0, 0)).Y;
            MainScroll.ScrollToVerticalOffset(Math.Max(0, y + ScrollContent.Margin.Top - 96));
        }
        catch { el.BringIntoView(); }
    }

    private void MainScroll_ScrollChanged(object sender, System.Windows.Controls.ScrollChangedEventArgs e)
    {
        bool show = MainScroll.VerticalOffset > 160;
        if (show && !_jumpBuilt) BuildJumpBar();
        if (show) JumpTitle.Text = _det?.Device?.Name ?? "";
        JumpBar.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
    }

    private void JumpTop_Click(object sender, RoutedEventArgs e) => MainScroll.ScrollToTop();
}
