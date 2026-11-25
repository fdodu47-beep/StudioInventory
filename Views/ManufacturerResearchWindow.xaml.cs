using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Hersteller-Recherche: Produktseite, Handbücher, Downloads und YouTube-Videos finden und übernehmen.</summary>
public partial class ManufacturerResearchWindow : Window
{
    private class Row
    {
        public ResearchFind Find;
        public CheckBox Take;
        public CheckBox SavePdf;
    }

    private readonly long _id;
    private DeviceDetails _det;
    private readonly List<Row> _rows = new();
    private ManufacturerResult _result;
    private CancellationTokenSource _cts;

    /// <summary>True, wenn am Gerät etwas geändert wurde.</summary>
    public bool Changed { get; private set; }

    public ManufacturerResearchWindow(long deviceId)
    {
        InitializeComponent();
        _id = deviceId;
        _det = App.Db.GetDetails(deviceId);
        var wa = SystemParameters.WorkArea;
        Height = Math.Min(Height, wa.Height - 24);
        Width = Math.Min(Width, wa.Width - 24);
        TitleText.Text = "Hersteller-Recherche – " + _det.Device.Name;
        Loaded += async (_, _) => await RunAsync();
        Closed += (_, _) => _cts?.Cancel();
    }

    private async Task RunAsync()
    {
        _rows.Clear();
        ResultsPanel.Children.Clear();
        ApplyButton.IsEnabled = false;
        SearchButton.IsEnabled = false;
        _result = null;

        if (!AppSettings.HasApiKey)
        {
            StatusText.Text = "Für die automatische Recherche (Herstellerseite, Handbuch-PDFs, Downloads mit Version, YouTube-Videos) wird ein " +
                              "Claude-API-Key benötigt (Einstellungen → KI-Recherche; kostet je Gerät nur wenige Cent). " +
                              "Bis dahin findest du hier fertige Suchen für den Browser – und kannst die YouTube-Suche als Link am Gerät speichern.";
            BuildSearchSection();
            ApplyButton.IsEnabled = true;
            return;
        }

        _cts = new CancellationTokenSource();
        var progress = new Progress<string>(t => StatusText.Text = t);
        Mouse.OverrideCursor = Cursors.AppStarting;
        try
        {
            _result = await ManufacturerResearch.ResearchAsync(_det, progress, _cts.Token);
            int n = _result.Finds.Count;
            StatusText.Text = n == 0
                ? "Keine passenden Links gefunden." + (_result.Notes.Length > 0 ? " " + _result.Notes : "")
                : $"{n} Funde – bitte prüfen und auswählen, was übernommen werden soll. Alle Links wurden auf Erreichbarkeit geprüft" +
                  (_result.Removed > 0 ? $" ({_result.Removed} nicht vorhandene aussortiert)." : ".") +
                  (_result.Notes.Length > 0 ? "\nHinweis: " + _result.Notes : "");
            CostText.Text = $"{_result.SearchCount} Websuchen · ca. {_result.ApproxCostUsd.ToString("0.00", CultureInfo.InvariantCulture)} US-$";
            BuildSection("Herstellerseite & Support", "", _result.Finds.Where(f => f.Kind is ResearchFind.Kinds.ProductPage or ResearchFind.Kinds.Support));
            BuildSection("Handbücher", "", _result.Finds.Where(f => f.Kind == ResearchFind.Kinds.Manual));
            BuildSection("Software & Firmware", "", _result.Finds.Where(f => f.Kind == ResearchFind.Kinds.Download));
            BuildSection("YouTube-Videos", "", _result.Finds.Where(f => f.Kind == ResearchFind.Kinds.Video));
            BuildSearchSection();
            ApplyButton.IsEnabled = true;
        }
        catch (OperationCanceledException) { StatusText.Text = "Abgebrochen."; }
        catch (Exception ex)
        {
            StatusText.Text = "Die Recherche ist fehlgeschlagen: " + ex.Message;
            BuildSearchSection();
            ApplyButton.IsEnabled = true;
        }
        finally
        {
            Mouse.OverrideCursor = null;
            SearchButton.IsEnabled = true;
        }
    }

    private async void Search_Click(object sender, RoutedEventArgs e) => await RunAsync();

    // ------------------------------------------------------------ Aufbau

    private StackPanel Card(string title, string glyph, out StackPanel body)
    {
        var card = new Border { Style = (Style)FindResource("Card"), Padding = new Thickness(22, 14, 22, 12), Margin = new Thickness(0, 0, 0, 14) };
        var stack = new StackPanel();
        card.Child = stack;
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        head.Children.Add(new TextBlock { Style = (Style)FindResource("Icon"), Text = glyph, FontSize = 18, Foreground = (System.Windows.Media.Brush)FindResource("AccentSoftBrush"), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(new TextBlock { Style = (Style)FindResource("H3"), Text = title, VerticalAlignment = VerticalAlignment.Center });
        stack.Children.Add(head);
        body = new StackPanel();
        stack.Children.Add(body);
        ResultsPanel.Children.Add(card);
        return stack;
    }

    private void BuildSection(string title, string glyph, IEnumerable<ResearchFind> finds)
    {
        var list = finds.ToList();
        Card(title, glyph, out var body);
        if (list.Count == 0)
        {
            body.Children.Add(new TextBlock { Style = (Style)FindResource("Muted"), FontSize = 13, Text = "Nichts gefunden." });
            return;
        }
        foreach (var f in list) body.Children.Add(BuildRow(f));
    }

    private void BuildSearchSection()
    {
        Card("Selbst suchen (Browser, kostenlos)", "", out var body);
        foreach (var f in ManufacturerResearch.SearchLinks(_det.Device))
        {
            f.AlreadyLinked = _det.Links.Any(l => ManufacturerResearch.Norm(l.Url) == ManufacturerResearch.Norm(f.Url));
            // nur die YouTube-Suche lohnt sich als dauerhafter Link am Gerät
            body.Children.Add(BuildRow(f, canTake: f.Kind == ResearchFind.Kinds.Video, preselect: false));
        }
    }

    private UIElement BuildRow(ResearchFind f, bool canTake = true, bool preselect = true)
    {
        var outer = new StackPanel();
        outer.Children.Add(new Border { Height = 1, Background = (System.Windows.Media.Brush)FindResource("DividerBrush") });
        var g = new Grid { Margin = new Thickness(0, 7, 0, 7) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var take = new CheckBox { VerticalAlignment = VerticalAlignment.Center, IsChecked = canTake && preselect && !f.AlreadyLinked, IsEnabled = canTake && !f.AlreadyLinked,
                                  ToolTip = f.AlreadyLinked ? "Bereits als Link am Gerät" : "Als Link am Gerät speichern" };
        if (canTake) g.Children.Add(take);

        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        var title = f.Kind == ResearchFind.Kinds.Search ? f.Title : f.LinkTitle;
        info.Children.Add(new TextBlock { Text = title, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = title });
        var meta = new List<string> { ShortUrl(f.Url) };
        if (f.IsPdf) meta.Add("PDF");
        if (f.AlreadyLinked) meta.Add("bereits am Gerät");
        if (f.Note.Length > 0) meta.Add(f.Note);
        info.Children.Add(new TextBlock { Text = string.Join("  ·  ", meta), Style = (Style)FindResource("Muted"), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
        Grid.SetColumn(info, 1);
        g.Children.Add(info);

        var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        CheckBox savePdf = null;
        if (f.Kind == ResearchFind.Kinds.Manual && f.IsPdf)
        {
            bool have = _det.Documents.Any(d => d.DocType == "Handbuch" && (string.IsNullOrEmpty(f.Detail) || d.Language == f.Detail));
            savePdf = new CheckBox { Content = "PDF speichern", IsChecked = !have, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center,
                                     ToolTip = have ? "Es gibt schon ein Handbuch in dieser Sprache am Gerät" : "Handbuch herunterladen und unter Dokumente ablegen" };
            tools.Children.Add(savePdf);
        }
        var open = new Button { Style = (Style)FindResource("LinkButton"), Tag = "", Content = "Öffnen" };
        open.Click += (_, _) => Shell.Open(f.Url);
        tools.Children.Add(open);
        Grid.SetColumn(tools, 2);
        g.Children.Add(tools);

        outer.Children.Add(g);
        if (canTake) _rows.Add(new Row { Find = f, Take = take, SavePdf = savePdf });
        return outer;
    }

    private static string ShortUrl(string url)
    {
        try { var u = new Uri(url); var p = u.AbsolutePath.Length > 48 ? u.AbsolutePath[..45] + "…" : u.AbsolutePath; return u.Host.Replace("www.", "") + p; }
        catch { return url; }
    }

    // ------------------------------------------------------------ Übernehmen

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        ApplyButton.IsEnabled = false;
        Mouse.OverrideCursor = Cursors.Wait;
        int links = 0, pdfs = 0, fw = 0;
        var failed = new List<string>();
        try
        {
            _det = App.Db.GetDetails(_id);
            var linkList = _det.Links.ToList();
            foreach (var r in _rows.Where(r => r.Take.IsChecked == true))
                if (!linkList.Any(l => ManufacturerResearch.Norm(l.Url) == ManufacturerResearch.Norm(r.Find.Url)))
                {
                    linkList.Add(new DeviceLink { Title = r.Find.Kind == ResearchFind.Kinds.Video && r.Find.Detail == "Suche" ? "YouTube: Videos zum Produkt" : r.Find.LinkTitle, Url = r.Find.Url });
                    links++;
                }

            // Firmware-Stand abgleichen, wenn eine installierte Version eingetragen ist
            var firmware = _det.Firmware.ToList();
            var latestFw = _rows.Select(r => r.Find).FirstOrDefault(f => f.Kind == ResearchFind.Kinds.Download
                                && f.Detail.Equals("Firmware", StringComparison.OrdinalIgnoreCase) && f.Version.Length > 0);
            var entry = firmware.FirstOrDefault(x => x.Component.Contains("firmware", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(x.Version));
            if (latestFw != null && entry != null)
            {
                var state = Ver(entry.Version) == Ver(latestFw.Version) ? "Aktuell" : "Update verfügbar";
                if (entry.State != state) { entry.State = state; fw++; }
            }

            if (links > 0 || fw > 0) App.Db.SaveDevice(_det.Device, _det.Specs, linkList, firmware);

            foreach (var r in _rows.Where(r => r.SavePdf?.IsChecked == true))
            {
                StatusText.Text = "Lade " + r.Find.LinkTitle + " …";
                try
                {
                    if (await ManufacturerResearch.DownloadManualAsync(_id, r.Find, CancellationToken.None)) pdfs++;
                    else failed.Add(r.Find.LinkTitle);
                }
                catch { failed.Add(r.Find.LinkTitle); }
            }
        }
        finally { Mouse.OverrideCursor = null; }

        Changed = links + pdfs + fw > 0;
        var msg = $"{links} {(links == 1 ? "Link" : "Links")} gespeichert, {pdfs} {(pdfs == 1 ? "Handbuch" : "Handbücher")} als PDF abgelegt" +
                  (fw > 0 ? ", Firmware-Status aktualisiert" : "") + ".";
        if (failed.Count > 0)
            msg += "\n\nNicht als PDF ladbar (bleibt als Link verfügbar, falls ausgewählt):\n" + string.Join("\n", failed);
        MessageBox.Show(this, msg, "Hersteller-Recherche", MessageBoxButton.OK, failed.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        DialogResult = true;
    }

    private static string Ver(string v) => (v ?? "").Trim().TrimStart('v', 'V').Trim();

    private void Later_Click(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        DialogResult = Changed;
    }
}
