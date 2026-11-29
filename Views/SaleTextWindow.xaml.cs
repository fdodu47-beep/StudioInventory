using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Anzeigentext für Kleinanzeigen &amp; Co. aus den Gerätedaten erzeugen, anpassen, kopieren und speichern.</summary>
public partial class SaleTextWindow : Window
{
    public static readonly string[] Conditions = { "Neuwertig", "Sehr gut", "Gut", "Gebrauchsspuren", "Defekt / Bastlerware" };
    public static readonly string[] Shippings = { "Abholung oder Versand", "Nur Abholung", "Nur Versand" };

    private readonly DeviceDetails _det;
    private bool _ready;

    public SaleTextWindow(long deviceId)
    {
        InitializeComponent();
        _det = App.Db.GetDetails(deviceId);
        var d = _det.Device;
        var wa = SystemParameters.WorkArea;
        Height = Math.Min(Height, wa.Height - 24);
        Width = Math.Min(Width, wa.Width - 24);
        TitleText.Text = "Anzeigentext – " + d.Name;

        ConditionBox.ItemsSource = Conditions;
        ShippingBox.ItemsSource = Shippings;
        ConditionBox.SelectedItem = Conditions.Contains(d.SaleCondition) ? d.SaleCondition : "Sehr gut";
        ShippingBox.SelectedItem = Shippings.Contains(d.SaleShipping) ? d.SaleShipping : Shippings[0];
        ExtrasBox.Text = d.SaleExtras;
        PriceBox.Text = d.AskingPrice.HasValue ? d.AskingPrice.Value.ToString("N2", Fmt.UI) : "";
        VbBox.IsChecked = d.SaleNegotiable;

        bool hasReceipt = _det.Documents.Any(x => x.DocType == "Rechnung");
        ReceiptBox.IsEnabled = hasReceipt;
        ReceiptBox.IsChecked = hasReceipt;
        ReceiptBox.ToolTip = hasReceipt ? null : "Keine Rechnung als Beleg am Gerät";
        var ws = d.WarrantyState;
        bool warranty = ws.Length > 0 && ws != "abgelaufen";
        WarrantyBox.IsEnabled = warranty;
        WarrantyBox.IsChecked = warranty;
        WarrantyBox.Content = warranty ? $"Restgarantie erwähnen ({ws})" : "Restgarantie erwähnen (keine)";

        AiButton.Visibility = AppSettings.HasApiKey ? Visibility.Visible : Visibility.Collapsed;

        if (!string.IsNullOrWhiteSpace(d.SaleText))
        {
            var parts = d.SaleText.Replace("\r\n", "\n").Split('\n', 2);
            AdTitleBox.Text = parts[0].Trim();
            BodyBox.Text = parts.Length > 1 ? parts[1].TrimStart('\n') : "";
            StatusText.Text = "Gespeicherter Text geladen.";
        }
        else Generate();
        _ready = true;
    }

    // ------------------------------------------------------------ Text erzeugen

    private double? Price()
    {
        var t = PriceBox.Text.Replace("€", "").Trim();
        return double.TryParse(t, NumberStyles.Number, Fmt.UI, out var p) && p > 0 ? p : null;
    }

    private void Input_Changed(object sender, RoutedEventArgs e)
    {
        if (_ready) Generate();
    }

    private void Regenerate_Click(object sender, RoutedEventArgs e) => Generate();

    private void Generate()
    {
        var d = _det.Device;
        var condition = ConditionBox.SelectedItem as string ?? "Sehr gut";
        var name = string.IsNullOrWhiteSpace(d.Manufacturer) || d.Name.StartsWith(d.Manufacturer, StringComparison.OrdinalIgnoreCase)
            ? d.Name : d.Manufacturer + " " + d.Name;

        var title = name + (condition == "Defekt / Bastlerware" ? " – " + Loc.T("defekt / Bastler") : condition is "Neuwertig" or "Sehr gut" ? " – " + Loc.T(condition).ToLowerInvariant() : "");
        if (title.Length > 65) title = name.Length > 65 ? name[..65].Trim() : name;
        AdTitleBox.Text = title;

        var sb = new StringBuilder();
        sb.AppendLine(Loc.F("Ich verkaufe hier {0} ({1}).", name, Loc.T(d.Category)));
        var desc = ShortDescription(d.Description);
        if (desc.Length > 0) sb.AppendLine().AppendLine(desc);

        sb.AppendLine().AppendLine(Loc.T("Zustand:") + " " + Loc.T(condition switch
        {
            "Neuwertig" => "neuwertig – kaum benutzt, keine Gebrauchsspuren.",
            "Sehr gut" => "sehr gut – voll funktionsfähig, nur minimale Gebrauchsspuren.",
            "Gut" => "gut – voll funktionsfähig, leichte Gebrauchsspuren.",
            "Gebrauchsspuren" => "voll funktionsfähig, mit sichtbaren Gebrauchsspuren (siehe Fotos).",
            _ => "defekt bzw. als Bastlerware – bitte die Beschreibung und Fotos beachten."
        }));

        if (SpecsBox.IsChecked == true)
        {
            var skip = new[] { "gekauft", "zustand", "asin", "art.-nr", "artikelnummer", "preis" };
            var specs = _det.Specs.Where(s => !string.IsNullOrWhiteSpace(s.Key) && !string.IsNullOrWhiteSpace(s.Value)
                                              && !skip.Any(k => s.Key.Contains(k, StringComparison.OrdinalIgnoreCase))).Take(8).ToList();
            if (specs.Count > 0)
            {
                sb.AppendLine().AppendLine(Loc.T("Eckdaten:"));
                foreach (var s in specs) sb.AppendLine($"• {s.Key}: {s.Value}");
            }
        }

        var extras = ExtrasBox.Text.Trim();
        sb.AppendLine().AppendLine(Loc.T("Lieferumfang:") + " " + (extras.Length > 0 ? extras.Replace("\r\n", ", ").Replace("\n", ", ") : name + " " + Loc.T("(siehe Fotos)")) + ".");

        var bought = new List<string>();
        var start = Fmt.FlexDateStart(d.PurchaseDate);
        if (start.HasValue) bought.Add(d.PurchaseDate.Length >= 7 ? Loc.F("im {0}", start.Value.ToString("MM/yyyy", CultureInfo.InvariantCulture)) : start.Value.Year.ToString(CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(d.Dealer)) bought.Add(Loc.F("bei {0}", d.Dealer));
        var buyLine = bought.Count > 0 ? Loc.T("Gekauft") + " " + string.Join(" ", bought) : "";
        if (ReceiptBox.IsChecked == true) buyLine += (buyLine.Length > 0 ? ", " : "") + Loc.T(buyLine.Length > 0 ? "die Originalrechnung liegt bei" : "Die Originalrechnung liegt bei");
        if (WarrantyBox.IsChecked == true && !string.IsNullOrWhiteSpace(d.WarrantyUntil))
            buyLine += (buyLine.Length > 0 ? "; " : "") + Loc.F("Garantie laut Rechnung bis {0}", Fmt.FlexDate(d.WarrantyUntil));
        if (buyLine.Length > 0) sb.AppendLine().AppendLine(buyLine.TrimEnd('.') + ".");

        var price = Price();
        sb.AppendLine();
        if (price.HasValue) sb.AppendLine(Loc.T("Preis:") + " " + Fmt.Money(price.Value, price.Value % 1 == 0 ? "N0" : "N2") + Loc.T(VbBox.IsChecked == true ? " VB" : " (Festpreis)"));
        sb.AppendLine(Loc.T((ShippingBox.SelectedItem as string) switch
        {
            "Nur Abholung" => "Nur Abholung.",
            "Nur Versand" => "Versand möglich, die Versandkosten trägt der Käufer.",
            _ => "Abholung oder Versand (Versandkosten trägt der Käufer)."
        }));
        sb.AppendLine().Append(Loc.T("Privatverkauf unter Ausschluss jeglicher Sachmängelhaftung, keine Rücknahme."));
        BodyBox.Text = sb.ToString();
        StatusText.Text = "";
    }

    /// <summary>Die ersten ein, zwei Sätze der Beschreibung.</summary>
    private static string ShortDescription(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var t = text.Replace("\r", " ").Replace("\n", " ").Trim();
        var sentences = System.Text.RegularExpressions.Regex.Split(t, @"(?<=[.!?])\s+");
        var res = string.Join(" ", sentences.Take(2)).Trim();
        return res.Length > 400 ? res[..400].Trim() + " …" : res;
    }

    // ------------------------------------------------------------ KI

    private async void Ai_Click(object sender, RoutedEventArgs e)
    {
        AiButton.IsEnabled = false;
        Mouse.OverrideCursor = Cursors.AppStarting;
        StatusText.Text = "Claude formuliert den Text …";
        try
        {
            var prompt = $"Formuliere diese Verkaufsanzeige für kleinanzeigen.de freundlich, sachlich und gut lesbar auf {Loc.Current switch { "en" => "Englisch", "fr" => "Französisch", "nl" => "Niederländisch", _ => "Deutsch" }} um. " +
                         "Verwende ausschließlich die Angaben aus dem Text – erfinde keine Eigenschaften, Mängel oder Zubehörteile dazu. " +
                         "Behalte Preis, VB/Festpreis, Übergabe, Rechnungs-/Garantiehinweis und den letzten Satz zur Sachmängelhaftung inhaltlich bei. " +
                         "Aufzählungen dürfen mit • bleiben. Antworte nur mit dem Anzeigentext, ohne Titel und ohne Einleitung.\n\n" + BodyBox.Text;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            var ans = await ClaudeResearch.AskAsync(prompt, false, 0, cts.Token, 1500);
            if (!string.IsNullOrWhiteSpace(ans.Text))
            {
                BodyBox.Text = ans.Text.Trim();
                StatusText.Text = "Von Claude formuliert – bitte kurz gegenlesen.";
            }
        }
        catch (Exception ex) { StatusText.Text = "KI-Formulierung nicht möglich: " + ex.Message; }
        finally
        {
            Mouse.OverrideCursor = null;
            AiButton.IsEnabled = true;
        }
    }

    // ------------------------------------------------------------ Aktionen

    private void AdTitle_Changed(object sender, TextChangedEventArgs e)
    {
        int n = AdTitleBox.Text.Length;
        TitleCount.Text = $"{n}/65 Zeichen";
        TitleCount.Foreground = n > 65 ? Brushes2.Warning : (System.Windows.Media.Brush)FindResource("TextMutedBrush");
    }

    private void Copy(string text, string what)
    {
        try { Clipboard.SetText(text ?? ""); StatusText.Text = what + " in die Zwischenablage kopiert."; }
        catch { StatusText.Text = "Zwischenablage gerade nicht verfügbar – bitte erneut versuchen."; }
    }

    private void CopyTitle_Click(object sender, RoutedEventArgs e) => Copy(AdTitleBox.Text, "Titel");
    private void CopyBody_Click(object sender, RoutedEventArgs e) => Copy(BodyBox.Text, "Text");

    private void OpenKa_Click(object sender, RoutedEventArgs e) => Shell.Open("https://www.kleinanzeigen.de/p-anzeige-aufgeben.html");

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var t = PriceBox.Text.Replace("€", "").Trim();
        if (t.Length > 0 && Price() == null)
        {
            Dlg.Show(this, "Bitte einen gültigen Preis eingeben.", "Anzeigentext", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        App.Db.SaveSaleInfo(_det.Device.Id, Price(), ConditionBox.SelectedItem as string ?? "", ExtrasBox.Text.Trim(),
            ShippingBox.SelectedItem as string ?? "", VbBox.IsChecked == true, AdTitleBox.Text.Trim() + "\n\n" + BodyBox.Text.Trim());
        DialogResult = true;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
