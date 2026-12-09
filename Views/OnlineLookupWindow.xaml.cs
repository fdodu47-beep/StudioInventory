using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using StudioInventory.Helpers;
using StudioInventory.Models;
using StudioInventory.Services;

namespace StudioInventory.Views;

public class ImageCandidate : Observable
{
    public string Url { get; set; }
    public DownloadedImage Image { get; set; }
    public ImageSource Preview => Image?.Preview;
    public string Label { get; set; } = "";
    public string SizeText => Image != null && Image.PixelWidth > 0 ? $"{Image.PixelWidth} × {Image.PixelHeight} px" : "";

    private bool _sel;
    public bool IsSelected { get => _sel; set { _sel = value; OnChanged(); } }
}

public class PickItem : Observable
{
    public string Title { get; set; } = "";
    public string Detail { get; set; } = "";
    public string Url { get; set; } = "";

    private bool _sel = true;
    public bool IsSelected { get => _sel; set { _sel = value; OnChanged(); } }
}

public partial class OnlineLookupWindow : Window
{
    private readonly long _id;
    private readonly DeviceDetails _det;
    private readonly bool _autoStart;
    private readonly ObservableCollection<ImageCandidate> _images = new();
    private readonly ObservableCollection<PickItem> _specs = new();
    private readonly ObservableCollection<PickItem> _links = new();
    private readonly ObservableCollection<PickItem> _priceSources = new();
    private readonly ObservableCollection<PickItem> _sources = new();
    private readonly ObservableCollection<PickItem> _reverbItems = new();
    private ReverbResult _reverb;
    private ModularGridResult _mg;
    private double? _newPrice;
    private bool _marketShown, _newPriceShown;
    private readonly HashSet<string> _imageUrls = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _defaultQuery;

    private CancellationTokenSource _cts;
    private double? _marketValue;
    private bool _settingDescription;
    private bool _descriptionEdited;

    public bool Applied { get; private set; }

    public OnlineLookupWindow(DeviceDetails det, bool autoStart = true)
    {
        InitializeComponent();
        _det = det;
        _id = det.Device.Id;
        _autoStart = autoStart;

        var wa = SystemParameters.WorkArea;
        Height = Math.Min(Height, wa.Height - 24);
        Width = Math.Min(Width, wa.Width - 24);
        MinHeight = Math.Min(MinHeight, Height);
        MinWidth = Math.Min(MinWidth, Width);

        DeviceText.Text = det.Device.Name;
        _defaultQuery = $"{det.Device.Manufacturer} {det.Device.Name}".Trim();
        if (!string.IsNullOrWhiteSpace(det.Device.Manufacturer)
            && det.Device.Name.StartsWith(det.Device.Manufacturer, StringComparison.OrdinalIgnoreCase))
            _defaultQuery = det.Device.Name.Trim();
        QueryBox.Text = _defaultQuery;

        ImagesList.ItemsSource = _images;
        SpecsList.ItemsSource = _specs;
        LinksList.ItemsSource = _links;
        PriceSourcesList.ItemsSource = _priceSources;
        SourcesList.ItemsSource = _sources;
        ReverbList.ItemsSource = _reverbItems;

        CostText.Text = "";

        UpdateEmptyStates();
        Loaded += async (_, _) => { if (_autoStart) await RunFreeSearchAsync(); };
        Closed += (_, _) => _cts?.Cancel();
    }

    // ------------------------------------------------------------ Suche: kostenlos

    private async void FreeSearch_Click(object sender, RoutedEventArgs e) => await RunFreeSearchAsync();

    private bool IsEurorack => _det.Device.Category == Catalog.EurorackCategory || _det.Device.ModuleType == "Eurorack";

    private (string Manufacturer, string Name) SearchTerms()
    {
        var q = QueryBox.Text.Trim();
        bool custom = !string.Equals(q, _defaultQuery, StringComparison.OrdinalIgnoreCase);
        return custom ? ("", q) : (_det.Device.Manufacturer, _det.Device.Name);
    }

    private async Task RunFreeSearchAsync()
    {
        var q = QueryBox.Text.Trim();
        if (q.Length == 0) return;
        var (man, name) = SearchTerms();
        var notes = new List<string>();
        var ct = StartBusy("Suche bei Reverb" + (IsEurorack ? ", ModularGrid" : "") + " und auf gespeicherten Herstellerseiten …");
        try
        {
            var tasks = new List<Task> { RunReverbAsync(man, name, notes, ct) };
            if (IsEurorack) tasks.Add(RunModularGridAsync(man, name, notes, ct));
            tasks.AddRange(_det.Links.Take(4).Select(l => AddImageFromPageAsync(l.Url, ct)));
            await Task.WhenAll(tasks);

            // Wikipedia nur noch als Rückfall für die Beschreibung
            if (string.IsNullOrWhiteSpace(DescriptionBox.Text) && string.IsNullOrWhiteSpace(_det.Device.Description))
            {
                var wiki = await OnlineLookup.WikipediaAsync(q, ct);
                if (wiki != null)
                {
                    SetDescription(wiki.Extract, $"Quelle: Wikipedia – {wiki.Title} (Rückfall, bitte prüfen)", onlyIfEmpty: true);
                    AddLink("Wikipedia: " + wiki.Title, wiki.PageUrl, selected: false);
                    notes.Add("Beschreibung aus Wikipedia");
                }
            }
            // Wikimedia Commons nur, wenn sonst kaum Bilder gefunden wurden
            if (_images.Count < 2)
            {
                var commons = await OnlineLookup.CommonsImagesAsync(q, 6, ct);
                await Task.WhenAll(commons.Select(u => AddImageAsync(u, "Wikimedia Commons", ct)));
            }

            notes.Insert(0, Loc.N(_images.Count, "{0} Bild", "{0} Bilder"));
            SetStatus(string.Join(" · ", notes));
        }
        catch (OperationCanceledException) { SetStatus("Suche abgebrochen."); }
        catch (Exception ex) { SetStatus("Fehler bei der Suche: " + ex.Message, true); }
        finally { StopBusy(); }
    }

    private async Task RunReverbAsync(string man, string name, List<string> notes, CancellationToken ct)
    {
        try
        {
            _reverb = await ReverbClient.SearchAsync(man, name, ct);
            ShowReverb();
            notes.Add(_reverb.Listings.Count > 0 ? $"Reverb: {_reverb.Listings.Count} passende Angebote" : "Reverb: keine passenden Angebote");

            // Fotos: zuerst Neuware (meist Produktfotos), dann gebrauchte Angebote
            var photos = _reverb.Listings.OrderBy(l => l.IsNew ? 0 : 1).Where(l => l.ImageUrl != null)
                                .Select(l => l.ImageUrl).Distinct().Take(5).ToList();
            await Task.WhenAll(photos.Select(u => AddImageAsync(u, "Reverb", ct)));
        }
        catch (OperationCanceledException) { throw; }
        catch (ReverbException ex) { notes.Add("Reverb: " + ex.Message); }
        catch (HttpRequestException) { notes.Add("Reverb nicht erreichbar"); }
        catch (Exception ex) { notes.Add("Reverb: " + ex.Message); }
    }

    private void ShowReverb()
    {
        var r = _reverb;
        ReverbPanel.Visibility = Visibility.Visible;
        _reverbItems.Clear();
        var cur = r.Currency == "EUR" ? " €" : " " + r.Currency;
        string F(double? v) => v.HasValue ? v.Value.ToString("N0", Fmt.UI) + cur : "–";

        ReverbMedianText.Text = r.UsedCount > 0 ? $"Gebraucht (Median): {F(r.UsedMedian)} · {r.UsedCount} Angebote" : "Keine gebrauchten Angebote";
        ReverbRangeText.Text = r.UsedCount > 1 ? $"Übliche Spanne: {F(r.UsedLow)} – {F(r.UsedHigh)}" : "Spanne: –";
        ReverbNewPill.Visibility = r.NewLowest.HasValue ? Visibility.Visible : Visibility.Collapsed;
        ReverbNewText.Text = $"Neu ab {F(r.NewLowest)}";

        foreach (var l in r.Listings.Take(8))
            _reverbItems.Add(new PickItem { Title = $"{l.PriceText}  ·  {l.Condition}  ·  {l.Title}", Url = l.Url });
        UpdatePriceChoices();
    }

    private async Task RunModularGridAsync(string man, string name, List<string> notes, CancellationToken ct)
    {
        try
        {
            _mg = await OnlineLookup.ModularGridAsync(man, name, ct);
            if (_mg == null) { notes.Add("ModularGrid: Modul nicht gefunden (Button „ModularGrid“ sucht im Browser)"); return; }
            notes.Add("ModularGrid: gefunden");
            AddLink("ModularGrid", _mg.PageUrl, selected: true);

            void Spec(string k, string v) { if (!_specs.Any(s => s.Title == k)) _specs.Add(new PickItem { Title = k, Detail = v, IsSelected = true }); }
            if (_mg.Hp.HasValue) Spec("Breite", $"{_mg.Hp} HP");
            if (_mg.DepthMm != null) Spec("Tiefe", $"{_mg.DepthMm} mm");
            if (_mg.PlusMa.HasValue) Spec("Stromaufnahme +12 V", $"{_mg.PlusMa} mA");
            if (_mg.MinusMa.HasValue) Spec("Stromaufnahme −12 V", $"{_mg.MinusMa} mA");
            if (_mg.FiveMa.HasValue && _mg.FiveMa > 0) Spec("Stromaufnahme +5 V", $"{_mg.FiveMa} mA");

            if (_mg.Hp.HasValue && _det.Device.Hp != _mg.Hp)
            {
                UseHp.Visibility = Visibility.Visible;
                UseHp.Content = _det.Device.Hp.HasValue
                    ? $"Breite laut ModularGrid: {_mg.Hp} HP (bisher {_det.Device.Hp} HP) – übernehmen"
                    : $"Breite {_mg.Hp} HP ins Feld „Breite (HP)“ übernehmen";
                UseHp.IsChecked = !_det.Device.Hp.HasValue;
            }
            UpdateEmptyStates();

            if (!string.IsNullOrEmpty(_mg.ImageUrl))
                await AddImageAsync(_mg.ImageUrl, "ModularGrid", ct, select: _det.Images.Count == 0);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { notes.Add("ModularGrid: " + ex.Message); }
    }

    /// <summary>Marktwert / Neupreis aus den verfügbaren Quellen ableiten.</summary>
    private void UpdatePriceChoices()
    {
        var dev = _det.Device;
        double? value = null; string source = null;
        bool reverbEur = _reverb?.UsedMedian != null && _reverb.Currency == "EUR";

        if (reverbEur && _reverb.UsedCount >= 3) { value = _reverb.UsedMedian; source = $"Median von {_reverb.UsedCount} Reverb-Gebrauchtangeboten"; }
        else if (reverbEur) { value = _reverb.UsedMedian; source = Loc.N(_reverb.UsedCount, "Reverb, nur {0} Angebot", "Reverb, nur {0} Angebote"); }

        _marketValue = value;
        if (value.HasValue && !dev.IsWishlist)
        {
            UseMarket.Visibility = Visibility.Visible;
            UseMarket.Content = $"Marktwert ≈ {Fmt.Price(value)} speichern ({source})";
            if (!_marketShown) { UseMarket.IsChecked = true; _marketShown = true; }
        }
        else UseMarket.Visibility = Visibility.Collapsed;

        string newSource = null;
        _newPrice = null;
        if (_reverb?.NewLowest != null && _reverb.Currency == "EUR") { _newPrice = _reverb.NewLowest; newSource = "günstigstes Neu-Angebot auf Reverb"; }

        if (_newPrice.HasValue && (dev.IsWishlist || !dev.Price.HasValue))
        {
            UseNewPrice.Visibility = Visibility.Visible;
            UseNewPrice.Content = dev.IsWishlist
                ? $"Neupreis {Fmt.Price(_newPrice)} als Zielpreis übernehmen ({newSource})"
                : $"Neupreis {Fmt.Price(_newPrice)} als Anschaffungspreis übernehmen – bisher leer ({newSource})";
            if (!_newPriceShown) { UseNewPrice.IsChecked = true; _newPriceShown = true; }
        }
        else UseNewPrice.Visibility = Visibility.Collapsed;

        UpdateEmptyStates();
    }

    private void ReverbAll_Click(object sender, RoutedEventArgs e)
    {
        if (_reverb != null) Shell.Open(_reverb.SearchUrl);
    }

    // ------------------------------------------------------------ Bilder

    private async Task AddImageFromPageAsync(string pageUrl, CancellationToken ct)
    {
        var img = await OnlineLookup.PageImageAsync(pageUrl, ct);
        if (img != null) await AddImageAsync(img, HostOf(pageUrl), ct);
    }

    private async Task<ImageCandidate> AddImageAsync(string url, string label, CancellationToken ct, bool select = false)
    {
        if (string.IsNullOrWhiteSpace(url) || !_imageUrls.Add(url)) return null;
        var img = await OnlineLookup.DownloadImageAsync(url, ct);
        if (img == null) return null;
        // gleiche Bilder (identische Größe in Bytes) nicht doppelt zeigen
        if (_images.Any(i => i.Image.Bytes.Length == img.Bytes.Length)) return null;

        var cand = new ImageCandidate
        {
            Url = url, Image = img, Label = label,
            IsSelected = select || (_det.Images.Count == 0 && !_images.Any(i => i.IsSelected))
        };
        _images.Add(cand);
        UpdateEmptyStates();
        return cand;
    }

    private void ToggleImage_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ImageCandidate c) c.IsSelected = !c.IsSelected;
    }

    private async void AddUrl_Click(object sender, RoutedEventArgs e)
    {
        var url = UrlBox.Text.Trim();
        if (url.Length == 0) return;
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = "https://" + url;
        var ct = StartBusy("Lade Bild …");
        try
        {
            var cand = await AddImageAsync(url, HostOf(url), ct, select: true);
            if (cand == null)
            {
                _imageUrls.Remove(url);
                var pageImg = await OnlineLookup.PageImageAsync(url, ct);
                if (pageImg != null) cand = await AddImageAsync(pageImg, HostOf(url), ct, select: true);
            }
            if (cand != null) { UrlBox.Text = ""; SetStatus("Bild hinzugefügt."); }
            else SetStatus("Unter dieser Adresse wurde kein Bild gefunden.", true);
        }
        catch (OperationCanceledException) { SetStatus("Abgebrochen."); }
        finally { StopBusy(); }
    }

    private async void Paste_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is BitmapSource src)
            {
                var bytes = FileStore.EncodePng(src);
                var img = OnlineLookup.FromBytes(bytes, "image/png", "zwischenablage.png");
                if (img != null)
                {
                    _images.Add(new ImageCandidate { Url = "clipboard:" + Guid.NewGuid(), Image = img, Label = "Zwischenablage", IsSelected = true });
                    UpdateEmptyStates();
                    SetStatus("Bild aus der Zwischenablage hinzugefügt.");
                    return;
                }
            }
            if (Clipboard.ContainsText())
            {
                var t = Clipboard.GetText().Trim();
                if (t.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    UrlBox.Text = t;
                    AddUrl_Click(sender, e);
                    return;
                }
            }
            SetStatus("Die Zwischenablage enthält kein Bild und keine Adresse.", true);
        }
        catch (Exception ex) { SetStatus("Zwischenablage konnte nicht gelesen werden: " + ex.Message, true); }
        await Task.CompletedTask;
    }

    // ------------------------------------------------------------ Beschreibung, Links

    private void SetDescription(string text, string source, bool onlyIfEmpty)
    {
        if (string.IsNullOrWhiteSpace(text) || _descriptionEdited) return;
        if (onlyIfEmpty && !string.IsNullOrWhiteSpace(DescriptionBox.Text)) return;
        _settingDescription = true;
        DescriptionBox.Text = text.Trim();
        _settingDescription = false;
        DescriptionSource.Text = source;
        UseDescription.IsChecked = string.IsNullOrWhiteSpace(_det.Device.Description);
    }

    private void Description_Changed(object sender, TextChangedEventArgs e)
    {
        if (_settingDescription || !IsLoaded) return;
        _descriptionEdited = true;
        UseDescription.IsChecked = !string.IsNullOrWhiteSpace(DescriptionBox.Text);
    }

    private void AddLink(string title, string url, bool selected)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        if (_links.Any(l => SameUrl(l.Url, url)) || _det.Links.Any(l => SameUrl(l.Url, url))) return;
        _links.Add(new PickItem { Title = string.IsNullOrWhiteSpace(title) ? HostOf(url) : title, Url = url, IsSelected = selected });
        UpdateEmptyStates();
    }

    private static bool SameUrl(string a, string b)
        => string.Equals((a ?? "").TrimEnd('/'), (b ?? "").TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    private static string HostOf(string url)
        => Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Host.Replace("www.", "") : "Web";

    private void OpenUrl_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is PickItem p && !string.IsNullOrWhiteSpace(p.Url)) Shell.Open(p.Url);
    }

    private void Browser_Click(object sender, RoutedEventArgs e)
    {
        var q = QueryBox.Text.Trim();
        if (q.Length == 0) return;
        var esc = Uri.EscapeDataString(q);
        string Site(string domain) => $"https://www.google.com/search?q={Uri.EscapeDataString("site:" + domain + " " + q)}";

        string url;
        if (sender == BtnMaker)
            url = _det.Links.FirstOrDefault()?.Url ?? $"https://www.google.com/search?q={esc}+official+product+page";
        else if (sender == BtnThomann) url = $"https://www.thomann.de/de/search_dir.html?sw={esc}";
        else if (sender == BtnReverb) url = _reverb?.SearchUrl ?? $"https://reverb.com/marketplace?query={esc}";
        else if (sender == BtnKleinanzeigen) url = $"https://www.kleinanzeigen.de/s-{Uri.EscapeDataString(q.Replace(' ', '-'))}/k0";
        else if (sender == BtnSynthmania) url = Site("synthmania.com");
        else if (sender == BtnSequencer) url = Site("sequencer.de");
        else if (sender == BtnModularGrid) url = _mg?.PageUrl ?? Site("modulargrid.net");
        else if (sender == BtnMidiGuide) url = Site("midi.guide");
        else url = $"https://www.google.com/search?tbm=isch&q={esc}";
        Shell.Open(url);
    }

    // ------------------------------------------------------------ Übernehmen

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var det = App.Db.GetDetails(_id);
            if (det == null) { DialogResult = false; return; }
            var d = det.Device;
            int changes = 0;

            if (UseDescription.IsChecked == true && !string.IsNullOrWhiteSpace(DescriptionBox.Text))
            {
                d.Description = DescriptionBox.Text.Trim();
                changes++;
            }

            var specs = det.Specs.ToList();
            var chosenSpecs = _specs.Where(s => s.IsSelected && !string.IsNullOrWhiteSpace(s.Title)).ToList();
            if (chosenSpecs.Count > 0)
            {
                if (ReplaceSpecs.IsChecked == true)
                    specs = chosenSpecs.Select(c => new SpecEntry { Key = c.Title.Trim(), Value = (c.Detail ?? "").Trim() }).ToList();
                else
                    foreach (var c in chosenSpecs)
                    {
                        var existing = specs.FirstOrDefault(s => string.Equals(s.Key.Trim(), c.Title.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (existing != null) existing.Value = (c.Detail ?? "").Trim();
                        else specs.Add(new SpecEntry { Key = c.Title.Trim(), Value = (c.Detail ?? "").Trim() });
                    }
                changes++;
            }

            var links = det.Links.ToList();
            foreach (var l in _links.Where(l => l.IsSelected))
                if (!links.Any(x => SameUrl(x.Url, l.Url)))
                {
                    links.Add(new DeviceLink { Title = l.Title.Trim(), Url = l.Url });
                    changes++;
                }

            var firmware = det.Firmware.ToList();
            if (UseHp.Visibility == Visibility.Visible && UseHp.IsChecked == true && _mg?.Hp != null)
            {
                d.Hp = _mg.Hp;
                changes++;
            }

            App.Db.SaveDevice(d, specs, links, firmware);

            if (UseMarket.Visibility == Visibility.Visible && UseMarket.IsChecked == true && _marketValue.HasValue)
            {
                App.Db.UpdateMarketValue(_id, _marketValue);
                changes++;
            }
            if (UseNewPrice.Visibility == Visibility.Visible && UseNewPrice.IsChecked == true && _newPrice.HasValue)
            {
                App.Db.UpdatePrice(_id, _newPrice);
                changes++;
            }

            foreach (var img in _images.Where(i => i.IsSelected))
            {
                var path = FileStore.SaveImageBytes(_id, img.Image.Bytes, img.Image.Extension);
                App.Db.AddImage(_id, path);
                changes++;
            }

            Applied = changes > 0;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            Dlg.Show("Übernehmen fehlgeschlagen:\n" + ex.Message, "Online-Recherche", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ------------------------------------------------------------ UI-Helfer

    private CancellationToken StartBusy(string status)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        Busy.Visibility = Visibility.Visible;
        CancelSearchButton.Visibility = Visibility.Visible;
        FreeButton.IsEnabled = ApplyButton.IsEnabled = false;
        SetStatus(status);
        return _cts.Token;
    }

    private void StopBusy()
    {
        Busy.Visibility = Visibility.Hidden;
        CancelSearchButton.Visibility = Visibility.Collapsed;
        FreeButton.IsEnabled = ApplyButton.IsEnabled = true;
    }

    private void StopSearch_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

    private void SetStatus(string text, bool error = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = error ? Brushes2.Danger : (Brush)FindResource("TextMutedBrush");
    }

    private void UpdateEmptyStates()
    {
        ImagesEmpty.Visibility = _images.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SpecsEmpty.Visibility = _specs.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        LinksEmpty.Visibility = _links.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        PriceEmpty.Visibility = PricePanel.Visibility == Visibility.Visible || ReverbPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        DialogResult = false;
    }
}
