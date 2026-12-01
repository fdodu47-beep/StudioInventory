using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Verkaufsliste: Geräte zum Verkauf mit Preisvorschlag (Reverb), Anzeigentext und Verkaufs-Historie.</summary>
public partial class SaleView : UserControl
{
    public SaleView()
    {
        InitializeComponent();
        Loaded += (_, _) => Load();
    }

    /// <summary>Verkaufsliste (zum Verkauf und verkauft) als PDF.</summary>
    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        var all = App.Db.GetDevices();
        var forSale = all.Where(d => d.ForSale && d.Status != Catalog.StatusSold && !d.IsWishlist)
                         .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        var sold = all.Where(d => d.Status == Catalog.StatusSold).OrderByDescending(d => d.SoldDate).ThenBy(d => d.Name).ToList();
        if (forSale.Count == 0 && sold.Count == 0) { Toast.Show("Die Verkaufsliste ist leer."); return; }
        PdfExporter.ExportSales(forSale, sold);
    }

    private void Load()
    {
        var all = App.Db.GetDevices();
        var forSale = all.Where(d => d.ForSale && d.Status != Catalog.StatusSold && !d.IsWishlist)
                         .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        var sold = all.Where(d => d.Status == Catalog.StatusSold)
                      .OrderByDescending(d => d.SoldDate).ThenBy(d => d.Name).ToList();

        KpiCount.Text = forSale.Count.ToString(CultureInfo.InvariantCulture);
        var askSum = forSale.Sum(d => d.AskingPrice ?? 0);
        int missing = forSale.Count(d => !d.AskingPrice.HasValue);
        KpiAsking.Text = Fmt.Price(askSum);
        KpiAskingLabel.Text = missing > 0 ? $"Summe deiner Preise ({missing} ohne Preis)" : "Summe deiner Preise";
        KpiSold.Text = Fmt.Price(sold.Sum(d => d.SoldPrice ?? 0));
        var buy = sold.Where(d => d.SoldPrice.HasValue && d.Price.HasValue).ToList();
        var diff = buy.Sum(d => d.SoldPrice.Value - d.Price.Value);
        KpiSoldLabel.Text = sold.Count == 0 ? "Erlös verkaufter Geräte"
            : $"Erlös ({sold.Count} verkauft{(buy.Count > 0 ? $", {(diff >= 0 ? "+" : "−")}{Fmt.Price(Math.Abs(diff))} ggü. Kaufpreis" : "")})";

        ForSaleTitle.Text = $"Zum Verkauf ({forSale.Count})";
        EmptyHint.Visibility = forSale.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ForSalePanel.Children.Clear();
        foreach (var d in forSale) ForSalePanel.Children.Add(BuildRow(d));

        SoldTitle.Text = $"Verkauft ({sold.Count})";
        SoldHeader.Visibility = SoldCard.Visibility = sold.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        SoldPanel.Children.Clear();
        foreach (var d in sold) SoldPanel.Children.Add(BuildSoldRow(d));
    }

    // ------------------------------------------------------------ Zeilen

    private T Res<T>(string key) where T : class => (T)FindResource(key);

    private UIElement BuildRow(Device d)
    {
        var card = new Border { Style = Res<Style>("Card"), Padding = new Thickness(18), Margin = new Thickness(0, 0, 0, 14) };
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        card.Child = g;

        // Bild
        var imgBox = new Border { Width = 134, Height = 108, CornerRadius = new CornerRadius(10), Background = Res<Brush>("SidebarBrush"), VerticalAlignment = VerticalAlignment.Top };
        var bmp = string.IsNullOrEmpty(d.PrimaryImage) ? null : ImageLoader.Load(d.PrimaryImage, 300);
        imgBox.Child = bmp != null
            ? new Image { Source = bmp, Stretch = Stretch.Uniform, Margin = new Thickness(6) }
            : new TextBlock { Style = Res<Style>("Icon"), Text = d.PlaceholderGlyph, FontSize = 34, Foreground = Res<Brush>("TextMutedBrush"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        g.Children.Add(imgBox);

        // Infos
        var info = new StackPanel { Margin = new Thickness(4, 0, 16, 0) };
        var title = new Button { Style = Res<Style>("LinkButton"), Content = d.Name, FontSize = 19, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Left, Foreground = Res<Brush>("TextBrush"), ToolTip = "Gerätedetails öffnen" };
        title.Click += (_, _) => MainWindow.Instance?.OpenDevice(d.Id);
        info.Children.Add(title);
        var sub = new List<string> { d.Category };
        if (!string.IsNullOrWhiteSpace(d.InventoryId)) sub.Add(d.InventoryId);
        if (!string.IsNullOrWhiteSpace(d.SaleCondition)) sub.Add("Zustand: " + d.SaleCondition);
        if (!string.IsNullOrWhiteSpace(d.SaleListedAt)) sub.Add("auf der Liste seit " + Fmt.FlexDate(d.SaleListedAt));
        info.Children.Add(new TextBlock { Text = string.Join("  ·  ", sub), Style = Res<Style>("Muted"), FontSize = 13, Margin = new Thickness(0, 2, 0, 8) });

        var facts = new List<string>();
        if (d.Price.HasValue)
            facts.Add("Kauf " + Fmt.Price(d.Price) + (string.IsNullOrWhiteSpace(d.PurchaseDate) && string.IsNullOrWhiteSpace(d.Dealer) ? ""
                : " (" + string.Join(", ", new[] { string.IsNullOrWhiteSpace(d.PurchaseDate) ? "" : Fmt.FlexDate(d.PurchaseDate), d.Dealer }.Where(x => x.Length > 0)) + ")"));
        if (d.MarketValue.HasValue) facts.Add("Marktwert ≈ " + Fmt.Price(d.MarketValue));
        var ws = d.WarrantyState;
        if (ws.Length > 0 && ws != "abgelaufen") facts.Add("Garantie " + ws);
        info.Children.Add(new TextBlock { Text = facts.Count > 0 ? string.Join("  ·  ", facts) : "Noch keine Kauf- oder Marktwertdaten.", FontSize = 13.5, TextWrapping = TextWrapping.Wrap });
        var suggestion = new TextBlock { FontSize = 13, Foreground = Res<Brush>("AccentSoftBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
        info.Children.Add(suggestion);

        var price = new TextBox { Height = 40, FontSize = 16, HorizontalContentAlignment = HorizontalAlignment.Right, Tag = "Preis in €",
                                  Text = d.AskingPrice.HasValue ? d.AskingPrice.Value.ToString("N2", Fmt.UI) : "" };

        var buttons = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        Button Btn(string glyph, string text, string tip, bool primary = false)
        {
            var b = new Button { Style = Res<Style>(primary ? "PrimaryButton" : "SecondaryButton"), Tag = glyph, Content = text, Margin = new Thickness(0, 0, 10, 8), ToolTip = tip };
            buttons.Children.Add(b);
            return b;
        }
        var bText = Btn("", "Anzeigentext …", "Anzeigentext für Kleinanzeigen & Co. erzeugen und kopieren", primary: true);
        bText.Click += (_, _) =>
        {
            var w = new SaleTextWindow(d.Id) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) Load();
        };
        var bSuggest = Btn("", "Preisvorschlag", "Aktuelle Gebrauchtpreise bei Reverb abfragen (Median und übliche Spanne)");
        bSuggest.Click += async (_, _) => await SuggestAsync(d, price, suggestion, bSuggest);
        var bKa = Btn("", "Kleinanzeigen", "Vergleichsangebote bei kleinanzeigen.de ansehen");
        bKa.Click += (_, _) => Shell.OpenKleinanzeigen(d.Manufacturer, d.Name);
        var bSold = Btn("", "Verkauft …", "Als verkauft markieren (Erlös und Datum)");
        bSold.Click += (_, _) =>
        {
            var w = new SoldWindow(d) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true) Load();
        };
        var bRemove = new Button { Style = Res<Style>("LinkButton"), Tag = "", Content = "Nicht mehr verkaufen", Margin = new Thickness(6, 0, 0, 8), VerticalAlignment = VerticalAlignment.Center };
        bRemove.Click += (_, _) => { App.Db.SetForSale(d.Id, false); Load(); };
        buttons.Children.Add(bRemove);
        info.Children.Add(buttons);
        Grid.SetColumn(info, 1);
        g.Children.Add(info);

        // Preis
        var priceBox = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        priceBox.Children.Add(new TextBlock { Text = "Dein Preis" + (d.SaleNegotiable ? " (VB)" : ""), Style = Res<Style>("Muted"), FontSize = 12.5, Margin = new Thickness(0, 0, 0, 6) });
        priceBox.Children.Add(price);
        var saved = new TextBlock { Style = Res<Style>("Muted"), FontSize = 12, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap };
        priceBox.Children.Add(saved);
        price.LostKeyboardFocus += (_, _) => SavePrice(d, price, saved);
        price.KeyDown += (_, e) => { if (e.Key == Key.Enter) SavePrice(d, price, saved); };
        Grid.SetColumn(priceBox, 2);
        g.Children.Add(priceBox);
        return card;
    }

    private void SavePrice(Device d, TextBox box, TextBlock status)
    {
        var t = box.Text.Replace("€", "").Trim();
        double? v = null;
        if (t.Length > 0)
        {
            if (!double.TryParse(t, NumberStyles.Number, Fmt.UI, out var p) || p < 0) { status.Text = "Bitte eine Zahl eingeben."; return; }
            v = p;
        }
        if (v == d.AskingPrice) return;
        App.Db.SetAskingPrice(d.Id, v);
        d.AskingPrice = v;
        box.Text = v.HasValue ? v.Value.ToString("N2", Fmt.UI) : "";
        status.Text = "gespeichert";
        UpdateKpis();
    }

    private void UpdateKpis()
    {
        var forSale = App.Db.GetDevices().Where(x => x.ForSale && x.Status != Catalog.StatusSold && !x.IsWishlist).ToList();
        KpiAsking.Text = Fmt.Price(forSale.Sum(x => x.AskingPrice ?? 0));
        int missing = forSale.Count(x => !x.AskingPrice.HasValue);
        KpiAskingLabel.Text = missing > 0 ? $"Summe deiner Preise ({missing} ohne Preis)" : "Summe deiner Preise";
    }

    /// <summary>Gebrauchtpreise bei Reverb; Vorschlag = Median, auf 5 € gerundet. Der Median wird als Marktwert gespeichert.</summary>
    private async Task SuggestAsync(Device d, TextBox price, TextBlock text, Button button)
    {
        button.IsEnabled = false;
        text.Visibility = Visibility.Visible;
        text.Text = "Frage Reverb ab …";
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            var r = await ReverbClient.SearchAsync(d.Manufacturer, d.Name, cts.Token);
            if (r.UsedMedian is not double median || r.UsedCount == 0)
            {
                text.Text = "Reverb hat gerade keine Gebrauchtangebote für dieses Modell. Tipp: „Kleinanzeigen“ zum Vergleichen."
                            + (r.NewLowest.HasValue ? $" Neu ab {Fmt.Price(r.NewLowest)}." : "");
                return;
            }
            var suggestion = Math.Max(5, Math.Round(median / 5) * 5);
            var range = r.UsedLow.HasValue && r.UsedHigh.HasValue ? $", übliche Spanne {Fmt.Price(r.UsedLow)} – {Fmt.Price(r.UsedHigh)}" : "";
            text.Text = $"Vorschlag: {Fmt.Price(suggestion)} – Reverb-Median aus {r.UsedCount} Gebrauchtangeboten{range}" +
                        (r.NewLowest.HasValue ? $"; neu ab {Fmt.Price(r.NewLowest)}" : "") +
                        ". Auf Kleinanzeigen liegen Preise oft etwas darunter.";
            App.Db.UpdateMarketValue(d.Id, median);
            d.MarketValue = median;
            if (!d.AskingPrice.HasValue)
            {
                price.Text = suggestion.ToString("N2", Fmt.UI);
                App.Db.SetAskingPrice(d.Id, suggestion);
                d.AskingPrice = suggestion;
                UpdateKpis();
            }
        }
        catch (Exception ex)
        {
            text.Text = "Reverb-Abfrage nicht möglich: " + ex.Message;
        }
        finally { button.IsEnabled = true; }
    }

    private UIElement BuildSoldRow(Device d)
    {
        var outer = new StackPanel();
        if (SoldPanel.Children.Count > 0) outer.Children.Add(new Border { Height = 1, Background = Res<Brush>("DividerBrush") });
        var g = new Grid { Margin = new Thickness(0, 10, 0, 10) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var name = new StackPanel();
        name.Children.Add(new TextBlock { Text = d.Name, FontSize = 15, TextTrimming = TextTrimming.CharacterEllipsis });
        name.Children.Add(new TextBlock { Text = d.Category + (string.IsNullOrWhiteSpace(d.InventoryId) ? "" : "  ·  " + d.InventoryId), Style = Res<Style>("Muted"), FontSize = 12.5 });
        g.Children.Add(name);

        void Cell(int col, string text, Brush brush = null, string tip = null)
        {
            var t = new TextBlock { Text = text, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 18, 0), ToolTip = tip };
            if (brush != null) t.Foreground = brush;
            Grid.SetColumn(t, col);
            g.Children.Add(t);
        }
        Cell(1, string.IsNullOrWhiteSpace(d.SoldDate) ? "–" : Fmt.FlexDate(d.SoldDate), Res<Brush>("TextMutedBrush"), "Verkaufsdatum");
        Cell(2, Fmt.Price(d.SoldPrice), null, "Erlös");
        if (d.SoldPrice.HasValue && d.Price.HasValue)
        {
            var diff = d.SoldPrice.Value - d.Price.Value;
            Cell(3, (diff >= 0 ? "+" : "−") + Fmt.Price(Math.Abs(diff)), diff >= 0 ? Brushes2.Success : Brushes2.Warning, $"gegenüber Kaufpreis {Fmt.Price(d.Price)}");
        }
        var undo = new Button { Style = Res<Style>("LinkButton"), Tag = "", Content = "Rückgängig", VerticalAlignment = VerticalAlignment.Center, ToolTip = "Wieder ins Inventar und auf die Verkaufsliste" };
        undo.Click += (_, _) =>
        {
            if (Dlg.Show(Window.GetWindow(this), $"„{d.Name}“ wieder ins Inventar und auf die Verkaufsliste setzen?", "Verkauf rückgängig",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            App.Db.UndoSold(d.Id);
            Load();
        };
        Grid.SetColumn(undo, 4);
        g.Children.Add(undo);
        outer.Children.Add(g);
        return outer;
    }

    // ------------------------------------------------------------ Hinzufügen

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var candidates = App.Db.GetDevices().Where(d => !d.IsWishlist && d.Status != Catalog.StatusSold && !d.ForSale).ToList();
        var w = new PickDeviceWindow(candidates, "Gerät zum Verkauf hinzufügen") { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true || w.Selected == null) return;
        App.Db.SetForSale(w.Selected.Id, true);
        Load();
    }
}
