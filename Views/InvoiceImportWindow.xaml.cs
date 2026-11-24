using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Ziel einer Rechnungsposition in der Auswahlliste.</summary>
public class InvoiceTarget
{
    public enum Kinds { Ignore, New, Device }
    public Kinds Kind { get; init; }
    public Device Device { get; init; }
    public string Label { get; init; } = "";
    public override string ToString() => Label;

    public static readonly InvoiceTarget Ignore = new() { Kind = Kinds.Ignore, Label = "— nicht übernehmen (Zubehör, Kabel …)" };
    public static readonly InvoiceTarget New = new() { Kind = Kinds.New, Label = "＋ Neues Gerät anlegen …" };

    public static InvoiceTarget For(Device d, bool suggested) => new()
    {
        Kind = Kinds.Device, Device = d,
        Label = (suggested ? "★ " : "") + (string.IsNullOrWhiteSpace(d.InventoryId) ? "" : d.InventoryId + "  ") + d.Name
                + (d.IsWishlist ? "  (Wishlist → gekauft)" : "")
    };
}

public partial class InvoiceImportWindow : Window
{
    private class Row
    {
        public ParsedInvoice Invoice;
        public InvoiceItem Item;
        public ComboBox Target;
        public TextBox Price;
    }

    private class FileEntry
    {
        public string File;
        public List<ParsedInvoice> Invoices = new();
        public string Error;
        public CheckBox IgnoreBox;
        public List<Row> Rows = new();
    }

    private readonly List<string> _files;
    private readonly List<FileEntry> _entries = new();
    private List<Device> _devices = new();

    public InvoiceImportWindow(List<string> files)
    {
        InitializeComponent();
        _files = files ?? new List<string>();
        var wa = SystemParameters.WorkArea;
        Height = Math.Min(Height, wa.Height - 24);
        Width = Math.Min(Width, wa.Width - 24);
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (_files.Count == 0)
        {
            StatusText.Text = $"Keine neuen Rechnungen im Ordner {InvoiceService.Folder}.\nAlle PDF-Dateien dort sind bereits zugeordnet oder ignoriert.";
            return;
        }
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            var parsed = await Task.Run(() => _files.Select(f =>
            {
                var e = new FileEntry { File = f };
                try { e.Invoices = InvoiceParser.Parse(f); }
                catch (Exception ex) { e.Error = ex.Message; }
                return e;
            }).ToList());
            _entries.AddRange(parsed);
            _devices = App.Db.GetDevices().Where(d => d.Status != Catalog.StatusSold).ToList();
            foreach (var e in _entries) InvoicesPanel.Children.Add(BuildCard(e));

            int items = _entries.Sum(x => x.Rows.Count);
            int matched = _entries.Sum(x => x.Rows.Count(r => (r.Target.SelectedItem as InvoiceTarget)?.Kind == InvoiceTarget.Kinds.Device));
            StatusText.Text = $"{_entries.Count} {(_entries.Count == 1 ? "Datei" : "Dateien")} mit {items} Positionen – {matched} davon einem vorhandenen Gerät zugeordnet (★ = Vorschlag). " +
                              "Bitte prüfen und bei Bedarf ändern. Beim Übernehmen wird die Rechnung als Beleg an das Gerät gehängt.";
            ApplyButton.IsEnabled = true;
        }
        finally { Mouse.OverrideCursor = null; }
    }

    // ------------------------------------------------------------ Aufbau

    private UIElement BuildCard(FileEntry e)
    {
        var card = new Border { Style = (Style)FindResource("Card"), Padding = new Thickness(22, 16, 22, 14), Margin = new Thickness(0, 0, 0, 16) };
        var stack = new StackPanel();
        card.Child = stack;

        var head = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = new StackPanel();
        var first = e.Invoices.FirstOrDefault();
        title.Children.Add(new TextBlock
        {
            Style = (Style)FindResource("H3"),
            Text = e.Error != null ? Path.GetFileName(e.File)
                 : string.Join("  +  ", e.Invoices.Select(i => i.Title)) + (first?.Dealer.Length > 0 ? "  ·  " + first.Dealer : "")
        });
        title.Children.Add(new TextBlock { Style = (Style)FindResource("Muted"), FontSize = 12.5, Text = Path.GetFileName(e.File), Margin = new Thickness(0, 2, 0, 0) });
        head.Children.Add(title);

        var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        var open = new Button { Style = (Style)FindResource("LinkButton"), Tag = "", Content = "PDF ansehen", Margin = new Thickness(0, 0, 18, 0) };
        open.Click += (_, _) => Shell.Open(e.File);
        tools.Children.Add(open);
        e.IgnoreBox = new CheckBox { Content = "Ganze Rechnung ignorieren", VerticalAlignment = VerticalAlignment.Center };
        tools.Children.Add(e.IgnoreBox);
        Grid.SetColumn(tools, 1);
        head.Children.Add(tools);
        stack.Children.Add(head);

        if (e.Error != null)
        {
            stack.Children.Add(new TextBlock { Foreground = Brushes2.Warning, TextWrapping = TextWrapping.Wrap, Text = "Die PDF-Datei konnte nicht gelesen werden: " + e.Error });
            e.IgnoreBox.IsChecked = true;
            return card;
        }

        var rowsPanel = new StackPanel();
        stack.Children.Add(rowsPanel);
        foreach (var inv in e.Invoices)
        {
            var items = inv.Items.ToList();
            if (items.Count == 0)
            {
                // Unbekanntes Layout: Rechnung als Ganzes einem Gerät zuordnen
                items.Add(new InvoiceItem { Name = "Gesamte Rechnung (Positionen nicht erkannt)", Text = "" });
                if (inv.Date.Length == 0)
                    stack.Children.Add(new TextBlock { Style = (Style)FindResource("Muted"), FontSize = 12.5, Text = "Kein Rechnungsdatum erkannt – Kaufdatum und Garantie bitte später am Gerät eintragen." });
            }
            foreach (var it in items) rowsPanel.Children.Add(BuildRow(e, inv, it));
        }
        e.IgnoreBox.Checked += (_, _) => rowsPanel.IsEnabled = false;
        e.IgnoreBox.Unchecked += (_, _) => rowsPanel.IsEnabled = true;
        return card;
    }

    private UIElement BuildRow(FileEntry e, ParsedInvoice inv, InvoiceItem it)
    {
        var outer = new StackPanel();
        outer.Children.Add(new Border { Height = 1, Background = (System.Windows.Media.Brush)FindResource("DividerBrush") });
        var g = new Grid { Margin = new Thickness(0, 8, 0, 8) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(104) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) });

        g.Children.Add(new TextBlock { Text = it.Quantity + "×", VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes2.Grey });

        var ranked = DeviceMatcher.Rank(_devices, it);
        var best = ranked.FirstOrDefault();

        var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        info.Children.Add(new TextBlock
        {
            Text = it.Name, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = it.Text.Length > 0 ? new TextBlock { Text = it.Text, TextWrapping = TextWrapping.Wrap, MaxWidth = 520 } : null
        });
        var notes = new List<string>();
        if (it.IsBundle) notes.Add("Bundle – Bestandteile folgen einzeln");
        if (it.Bundle != null) notes.Add("Bestandteil von „" + it.Bundle.Name + "“" + (it.Bundle.UnitPrice > 0 ? $" ({it.Bundle.UnitPrice.ToString("N2", Fmt.De)} €)" : ""));
        if (it.IsBStock) notes.Add("B-Stock");
        if (it.ArticleNumber.Length > 0) notes.Add((inv.Vendor == "Amazon" ? "ASIN " : "Art.-Nr. ") + it.ArticleNumber);
        if (notes.Count > 0)
            info.Children.Add(new TextBlock { Text = string.Join("  ·  ", notes), Style = (Style)FindResource("Muted"), FontSize = 12, Margin = new Thickness(0, 2, 0, 0) });
        Grid.SetColumn(info, 1);
        g.Children.Add(info);

        var price = new TextBox
        {
            Height = 36, HorizontalContentAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 12, 0),
            Text = it.UnitPrice > 0 ? it.UnitPrice.ToString("N2", Fmt.De) : "", Tag = "Preis €",
            ToolTip = "Einzelpreis in € (wird als Kaufpreis übernommen)"
        };
        Grid.SetColumn(price, 2);
        g.Children.Add(price);

        var options = new List<InvoiceTarget> { InvoiceTarget.Ignore, InvoiceTarget.New };
        var suggested = ranked.Where(x => x.Score >= 0.45).Take(5).ToList();
        options.AddRange(suggested.Select(x => InvoiceTarget.For(x.Device, true)));
        options.AddRange(_devices.Where(d => suggested.All(s => s.Device.Id != d.Id))
            .OrderBy(d => d.IsWishlist).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => InvoiceTarget.For(d, false)));
        var combo = new ComboBox { Height = 38, ItemsSource = options, MaxDropDownHeight = 420 };
        if (best.Device != null && best.Score >= DeviceMatcher.Threshold && !it.IsBundle) combo.SelectedIndex = 2;
        else if (!it.IsBundle && (it.UnitPrice >= 40 || (it.Bundle != null && it.Bundle.UnitPrice >= 40 && it.UnitPrice == 0 && LooksLikeDevice(it))))
            combo.SelectedItem = InvoiceTarget.New;
        else combo.SelectedItem = InvoiceTarget.Ignore;
        Grid.SetColumn(combo, 3);
        g.Children.Add(combo);

        outer.Children.Add(g);
        e.Rows.Add(new Row { Invoice = inv, Item = it, Target = combo, Price = price });
        return outer;
    }

    /// <summary>Bundle-Bestandteile wie Stative, Kabel oder Halter nicht als Gerät vorschlagen.</summary>
    private static bool LooksLikeDevice(InvoiceItem it)
    {
        var t = it.Name.ToLowerInvariant();
        string[] acc = { "kabel", "cable", "stativ", "stand", "halter", "holder", "tasche", "bag", "adapter", "steckdosenleiste", "power 8", "gurt", "saiten", "pick" };
        return !acc.Any(t.Contains);
    }

    // ------------------------------------------------------------ Übernehmen

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        // Preise prüfen
        foreach (var r in _entries.Where(x => x.IgnoreBox.IsChecked != true).SelectMany(x => x.Rows))
        {
            var t = r.Price.Text.Trim().Replace("€", "").Trim();
            if (t.Length > 0 && !double.TryParse(t, NumberStyles.Number, Fmt.De, out _))
            {
                MessageBox.Show(this, $"„{r.Item.Name}“: Der Preis „{r.Price.Text}“ ist keine gültige Zahl.", "Rechnungen", MessageBoxButton.OK, MessageBoxImage.Warning);
                r.Price.Focus();
                return;
            }
        }

        bool takePurchase = TakePurchaseBox.IsChecked == true, takeWarranty = TakeWarrantyBox.IsChecked == true;
        int updated = 0, created = 0, done = 0, ignored = 0, open = 0;
        var errors = new List<string>();

        foreach (var entry in _entries)
        {
            var numbers = string.Join(",", entry.Invoices.Select(i => i.Number).Where(n => n.Length > 0));
            if (entry.IgnoreBox.IsChecked == true)
            {
                InvoiceService.MarkDone(entry.File, numbers, "ignoriert");
                ignored++;
                continue;
            }
            bool complete = true;
            foreach (var r in entry.Rows)
            {
                if (r.Target.SelectedItem is not InvoiceTarget target || target.Kind == InvoiceTarget.Kinds.Ignore) continue;
                var pt = r.Price.Text.Trim().Replace("€", "").Trim();
                double? price = pt.Length > 0 && double.TryParse(pt, NumberStyles.Number, Fmt.De, out var pv) && pv > 0 ? pv : null;
                try
                {
                    if (target.Kind == InvoiceTarget.Kinds.Device)
                    {
                        InvoiceService.AssignToDevice(r.Invoice, r.Item, target.Device, price, takePurchase, takeWarranty);
                        updated++;
                    }
                    else
                    {
                        var w = new EditDeviceWindow(null) { Owner = this };
                        w.PrefillFromInvoice(r.Invoice, r.Item, price, takeWarranty);
                        if (w.ShowDialog() == true && w.SavedId > 0)
                        {
                            InvoiceService.AttachReceipt(r.Invoice, w.SavedId);
                            created++;
                        }
                        else complete = false;   // abgebrochen: Rechnung bleibt in der Liste „neu“
                    }
                }
                catch (Exception ex)
                {
                    complete = false;
                    errors.Add($"{r.Item.Name}: {ex.Message}");
                }
            }
            if (complete) { InvoiceService.MarkDone(entry.File, numbers, "zugeordnet"); done++; }
            else open++;
        }

        var msg = $"{updated} {(updated == 1 ? "Gerät" : "Geräte")} aktualisiert, {created} neu angelegt.\n" +
                  $"{done} {(done == 1 ? "Rechnung" : "Rechnungen")} erledigt" + (ignored > 0 ? $", {ignored} ignoriert" : "") + ".";
        if (open > 0) msg += $"\n\n{open} {(open == 1 ? "Rechnung bleibt" : "Rechnungen bleiben")} offen (Anlegen abgebrochen oder Fehler) und {(open == 1 ? "erscheint" : "erscheinen")} beim nächsten Mal wieder.";
        if (errors.Count > 0) msg += "\n\nFehler:\n" + string.Join("\n", errors.Take(8));
        MessageBox.Show(this, msg, "Rechnungen zugeordnet", MessageBoxButton.OK, errors.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        DialogResult = true;
    }

    private void Later_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
