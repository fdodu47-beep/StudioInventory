using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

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
    private ResearchResult _ai;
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

        AiButton.ToolTip = AppSettings.HasApiKey
            ? $"Technische Daten, Preise und Links per Claude ({AppSettings.Model}){(AppSettings.WebSearch ? " mit Websuche" : "")} – kostenpflichtig über deinen API-Key"
            : "Benötigt einen Claude-API-Key (Einstellungen)";
        CostText.Text = AppSettings.HasApiKey
            ? "KI-Recherche: Kosten laufen über deinen Claude-API-Key (typisch wenige Cent pro Abfrage)."
            : "Tipp: Mit einem Claude-API-Key (Einstellungen) liefert die KI-Recherche auch technische Daten und aktuelle Preise.";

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
            if (AppSettings.HasApiKey) notes.Add("Technische Daten & Neupreise: „KI-Recherche“");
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
        else if (_ai?.UsedPriceMin != null) { value = Math.Round(((_ai.UsedPriceMin ?? 0) + (_ai.UsedPriceMax ?? _ai.UsedPriceMin ?? 0)) / 2); source = "Mittel der Gebrauchtpreise laut KI-Recherche"; }
        else if (reverbEur) { value = _reverb.UsedMedian; source = Loc.N(_reverb.UsedCount, "Reverb, nur {0} Angebot", "Reverb, nur {0} Angebote"); }
        else if (_ai?.NewPriceEur != null) { value = _ai.NewPriceEur; source = "Neupreis laut KI-Recherche"; }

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
        if (_ai?.NewPriceEur != null) { _newPrice = _ai.NewPriceEur; newSource = "laut KI-Recherche"; }
        else if (_reverb?.NewLowest != null && _reverb.Currency == "EUR") { _newPrice = _reverb.NewLowest; newSource = "günstigstes Neu-Angebot auf Reverb"; }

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

    // ------------------------------------------------------------ Suche: KI

    private async void AiSearch_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSettings.HasApiKey)
        {
            var r = Dlg.Show(
                "Für die KI-Recherche (technische Daten, aktuelle Preise, Links) wird ein eigener Claude-API-Key benötigt.\n\n" +
                "Einen Key erhältst du in der Claude Console (console.anthropic.com). Die Kosten werden pro Abfrage über deinen Key abgerechnet.\n\n" +
                "Jetzt die Einstellungen öffnen?", "KI-Recherche", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (r == MessageBoxResult.Yes)
            {
                DialogResult = false;
                MainWindow.Instance.Navigate(MainWindow.Page.Settings);
            }
            return;
        }

        var (manufacturer, name) = SearchTerms();

        var ct = StartBusy("KI-Recherche läuft" + (AppSettings.WebSearch ? " (mit Websuche)" : "") + " – das dauert meist 20–90 Sekunden …");
        try
        {
            var res = await ClaudeResearch.ResearchAsync(manufacturer, name, _det.Device.Category, ct);
            _ai = res;
            ShowAiResult(res);
            CostText.Text = CostEstimate(res);
            SetStatus("KI-Recherche abgeschlossen – bitte Angaben prüfen, bevor du sie übernimmst. Lade Produktfotos …");

            var pages = res.ImagePageUrls.Concat(res.Links.Select(l => l.Url)).Concat(res.PriceSources.Select(p => p.Url))
                           .Where(u => u.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                           .Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToList();
            var tasks = pages.Select(p => AddImageFromPageAsync(p, ct)).ToList();
            tasks.AddRange(res.ImageUrls.Take(6).Select(u => AddImageAsync(u, HostOf(u), ct)));
            await Task.WhenAll(tasks);

            SetStatus(Loc.T("KI-Recherche abgeschlossen") + " · " + Loc.N(_images.Count, "{0} Bild", "{0} Bilder") + " · " + Loc.T("bitte Angaben prüfen, bevor du sie übernimmst."));
        }
        catch (OperationCanceledException) { SetStatus("KI-Recherche abgebrochen."); }
        catch (ClaudeException ex) { SetStatus(ex.Message, true); }
        catch (HttpRequestException ex) { SetStatus("Keine Verbindung zur Claude-API: " + ex.Message, true); }
        catch (Exception ex) { SetStatus("Fehler: " + ex.Message, true); }
        finally { StopBusy(); }
    }

    private void ShowAiResult(ResearchResult r)
    {
        SetDescription(r.Description, "Quelle: KI-Recherche", onlyIfEmpty: false);

        foreach (var (k, v) in r.Specs)
            if (!_specs.Any(x => string.Equals(x.Title, k, StringComparison.OrdinalIgnoreCase)))
                _specs.Add(new PickItem { Title = k, Detail = v, IsSelected = true });

        foreach (var (t, u) in r.Links) AddLink(t, u, selected: true);

        // Preise
        _priceSources.Clear();
        foreach (var (t, u, p) in r.PriceSources)
            _priceSources.Add(new PickItem { Title = p.HasValue ? $"{t}: {Fmt.Price(p)}" : t, Url = u });

        bool anyPrice = r.NewPriceEur.HasValue || r.UsedPriceMin.HasValue;
        PricePanel.Visibility = anyPrice || _priceSources.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        NewPriceText.Text = "Neupreis: " + (r.NewPriceEur.HasValue ? Fmt.Price(r.NewPriceEur) : "nicht gefunden");
        UsedPriceText.Text = "Gebraucht: " + (r.UsedPriceMin.HasValue
            ? (r.UsedPriceMax.HasValue && r.UsedPriceMax != r.UsedPriceMin ? $"{Fmt.Price(r.UsedPriceMin)} – {Fmt.Price(r.UsedPriceMax)}" : Fmt.Price(r.UsedPriceMin))
            : "nicht gefunden");

        UpdatePriceChoices();

        // Firmware
        var installed = _det.Firmware.FirstOrDefault(f => f.Component.Contains("firmware", StringComparison.OrdinalIgnoreCase)
                                                         && !string.IsNullOrWhiteSpace(f.Version));
        if (!string.IsNullOrWhiteSpace(r.FirmwareLatest))
        {
            if (installed != null)
            {
                bool same = SameVersion(installed.Version, r.FirmwareLatest);
                UseFirmware.Visibility = Visibility.Visible;
                UseFirmware.Content = same
                    ? $"Firmware {installed.Version} ist aktuell (laut Recherche {r.FirmwareLatest}) – Status auf „Aktuell“ setzen"
                    : $"Installiert {installed.Version}, verfügbar {r.FirmwareLatest} – Status auf „Update verfügbar“ setzen";
                UseFirmware.IsChecked = true;
                FirmwareInfo.Visibility = Visibility.Collapsed;
            }
            else
            {
                UseFirmware.Visibility = Visibility.Collapsed;
                FirmwareInfo.Visibility = Visibility.Visible;
                FirmwareInfo.Text = $"Aktuelle Firmware laut Recherche: {r.FirmwareLatest}. Trage deine installierte Version in den Gerätedetails unter „Firmware“ mit dem Stift ein, dann wird sie künftig abgeglichen.";
            }
        }

        _sources.Clear();
        foreach (var (t, u) in r.Sources.Take(20)) _sources.Add(new PickItem { Title = t, Url = u });
        NotesText.Text = string.IsNullOrWhiteSpace(r.Notes) ? "" : "Hinweis: " + r.Notes;
        SourcesCard.Visibility = _sources.Count > 0 || NotesText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        UpdateEmptyStates();
    }

    private static bool SameVersion(string a, string b)
    {
        static string N(string s) => new string((s ?? "").ToLowerInvariant().Where(ch => char.IsDigit(ch) || ch == '.').ToArray()).Trim('.');
        return N(a).Length > 0 && N(a) == N(b);
    }

    private static string CostEstimate(ResearchResult r)
    {
        var m = AppSettings.Model;
        (double inP, double outP) = m.Contains("haiku") ? (0.10, 0.50) : m.Contains("opus") ? (4.0, 20.0) : (2.0, 10.0);
        double usd = r.InputTokens / 1e6 * inP + r.OutputTokens / 1e6 * outP + r.SearchCount * 0.01;
        return Loc.N(r.SearchCount, "Letzte KI-Abfrage: {0} Websuche, {1} Tokens ≈ {2} US-$ (Schätzung)", "Letzte KI-Abfrage: {0} Websuchen, {1} Tokens ≈ {2} US-$ (Schätzung)",
            (r.InputTokens + r.OutputTokens).ToString("N0", Fmt.UI), usd.ToString("0.00", Fmt.UI));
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
            if (string.IsNullOrWhiteSpace(d.Manufacturer) && !string.IsNullOrWhiteSpace(_ai?.Manufacturer))
                d.Manufacturer = _ai.Manufacturer;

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
            if (UseFirmware.Visibility == Visibility.Visible && UseFirmware.IsChecked == true && _ai?.FirmwareLatest != null)
            {
                var entry = firmware.FirstOrDefault(f => f.Component.Contains("firmware", StringComparison.OrdinalIgnoreCase)
                                                        && !string.IsNullOrWhiteSpace(f.Version));
                if (entry != null)
                {
                    entry.State = SameVersion(entry.Version, _ai.FirmwareLatest) ? "Aktuell" : "Update verfügbar";
                    changes++;
                }
            }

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
        FreeButton.IsEnabled = AiButton.IsEnabled = ApplyButton.IsEnabled = false;
        SetStatus(status);
        return _cts.Token;
    }

    private void StopBusy()
    {
        Busy.Visibility = Visibility.Hidden;
        CancelSearchButton.Visibility = Visibility.Collapsed;
        FreeButton.IsEnabled = AiButton.IsEnabled = ApplyButton.IsEnabled = true;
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
