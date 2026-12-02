using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Gerätedetails (ab 1.36.1): Jede Karte wird über ihren Stift direkt an Ort und Stelle bearbeitet
/// (Übersicht, Technische Daten, Kauf &amp; Garantie, Firmware-Stand, Links). Gespeichert wird nur der Teil
/// der Karte – alles andere wird frisch aus der Datenbank übernommen. Dazu die Menüs der Kopfleiste.
/// </summary>
public partial class DeviceDetailView
{
    /// <summary>Offene Karten-Editoren: Schlüssel → Abbrechen.</summary>
    private readonly Dictionary<string, Action> _openEdits = new();

    private (FrameworkElement View, Panel Edit, Button Pen) Section(string key) => key switch
    {
        "overview" => (OverviewView, OverviewEdit, OverviewPen),
        "specs" => (SpecsView, SpecsEdit, SpecsPen),
        "purchase" => (PurchaseView, PurchaseEdit, PurchasePen),
        "firmware" => (FirmwareView, FirmwareEdit, FirmwarePen),
        _ => (LinksView, LinksEdit, LinksPen)
    };

    private void EditCard_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is string key) BeginEdit(key);
    }

    private void BeginEdit(string key)
    {
        if (_det == null || _openEdits.ContainsKey(key)) return;
        SaveNotesIfDirty();
        var fresh = App.Db.GetDetails(_id);
        if (fresh == null) return;
        var (view, edit, pen) = Section(key);
        edit.Children.Clear();

        // Jeder Editor liefert eine Funktion, die die Eingaben in einen frisch geladenen Stand schreibt
        // (Fehlermeldung oder null).
        Func<DeviceDetails, string> apply = key switch
        {
            "overview" => OverviewEditor(edit, fresh.Device),
            "specs" => PairRowsEditor(edit, fresh.Specs.Select(s => (s.Key, s.Value)), "Eigenschaft (z. B. Stimmen)", "Wert (z. B. 8, multitimbral)", "Zeile hinzufügen",
                (det, rows) => { det.Specs.Clear(); det.Specs.AddRange(rows.Select(r => new SpecEntry { Key = r.A, Value = r.B })); }),
            "purchase" => PurchaseEditor(edit, fresh.Device),
            "firmware" => FirmwareEditor(edit, fresh.Firmware),
            _ => PairRowsEditor(edit, fresh.Links.Select(l => (l.Title, l.Url)), "Titel (z. B. Firmware Downloads)", "https://…", "Link hinzufügen",
                (det, rows) => { det.Links.Clear(); det.Links.AddRange(rows.Select(r => new DeviceLink { Title = r.A, Url = r.B })); })
        };

        var error = new TextBlock { Foreground = Brushes2.Danger, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };
        edit.Children.Add(error);
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 2) };
        var cancel = new Button { Style = Res<Style>("SecondaryButton"), Content = Loc.T("Abbrechen") };
        var save = new Button { Style = Res<Style>("PrimaryButton"), Tag = "", Content = Loc.T("Speichern"), Margin = new Thickness(10, 0, 0, 0) };
        bar.Children.Add(cancel);
        bar.Children.Add(save);
        edit.Children.Add(bar);

        void Close()
        {
            _openEdits.Remove(key);
            edit.Children.Clear();
            edit.Visibility = Visibility.Collapsed;
            view.Visibility = Visibility.Visible;
            pen.Visibility = Visibility.Visible;
        }

        void Save()
        {
            var cur = App.Db.GetDetails(_id);
            if (cur == null) { Close(); return; }
            var msg = apply(cur);
            if (msg != null)
            {
                error.Text = Loc.T(msg);
                error.Visibility = Visibility.Visible;
                return;
            }
            App.Db.SaveDevice(cur.Device, cur.Specs, cur.Links, cur.Firmware);
            Close();
            Reload();
        }

        cancel.Click += (_, _) => Close();
        save.Click += (_, _) => Save();
        edit.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); }
            else if (e.Key == Key.Enter && (Keyboard.Modifiers == ModifierKeys.Control
                     || (Keyboard.FocusedElement is TextBox tb && !tb.AcceptsReturn && Keyboard.Modifiers == ModifierKeys.None)))
            { e.Handled = true; Save(); }
        };

        _openEdits[key] = Close;
        view.Visibility = Visibility.Collapsed;
        pen.Visibility = Visibility.Collapsed;
        edit.Visibility = Visibility.Visible;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            var first = FindFirst<TextBox>(edit);
            if (first != null) { first.Focus(); first.SelectAll(); }
        }), System.Windows.Threading.DispatcherPriority.Input);
    }

    private static T FindFirst<T>(DependencyObject root) where T : DependencyObject
    {
        int n = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var c = VisualTreeHelper.GetChild(root, i);
            if (c is T t) return t;
            var deeper = FindFirst<T>(c);
            if (deeper != null) return deeper;
        }
        return null;
    }

    /// <summary>Offene Karten-Editoren verwerfen (beim Verlassen der Seite nach Rückfrage).</summary>
    private bool ConfirmDiscardEdits()
    {
        if (_openEdits.Count == 0) return true;
        if (Dlg.Show("Es sind noch Karten im Bearbeiten-Modus. Ungespeicherte Änderungen verwerfen?", "Gerätedetails",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return false;
        foreach (var close in _openEdits.Values.ToList()) close();
        return true;
    }

    // ------------------------------------------------------------ Bausteine

    private static TextBlock FieldLabel(string text) => new()
    {
        Text = text, Style = (Style)Application.Current.FindResource("FieldLabel")
    };

    private static StackPanel Field(string label, UIElement input)
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        p.Children.Add(FieldLabel(label));
        p.Children.Add(input);
        return p;
    }

    /// <summary>Raster mit zwei Spalten für Eingabefelder.</summary>
    private static Grid TwoCols(params UIElement[] items)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < items.Length; i++)
        {
            if (i % 2 == 0) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(items[i], i / 2);
            Grid.SetColumn(items[i], i % 2 == 0 ? 0 : 2);
            g.Children.Add(items[i]);
        }
        return g;
    }

    private static TextBox Box(string text, string placeholder = null) => new() { Text = text ?? "", Tag = placeholder };

    // ------------------------------------------------------------ Übersicht

    private Func<DeviceDetails, string> OverviewEditor(Panel host, Device d)
    {
        var name = Box(d.Name, "z. B. Waldorf Protein");
        var man = Box(d.Manufacturer, "z. B. Waldorf");
        var inv = Box(d.InventoryId);
        var price = Box(d.Price.HasValue ? d.Price.Value.ToString("N2", Fmt.UI) : "", "z. B. 1.299,00");

        var cats = Catalog.Categories.ToList();
        foreach (var c in App.Db.GetDevices().Select(x => x.Category).Distinct())
            if (!string.IsNullOrWhiteSpace(c) && !cats.Contains(c)) cats.Add(c);
        if (!string.IsNullOrWhiteSpace(d.Category) && !cats.Contains(d.Category)) cats.Add(d.Category);
        var cat = new ComboBox { ItemsSource = cats, SelectedItem = d.Category };
        var statuses = Catalog.Statuses.ToList();
        if (!string.IsNullOrWhiteSpace(d.Status) && !statuses.Contains(d.Status)) statuses.Add(d.Status);
        var status = new ComboBox { ItemsSource = statuses, SelectedItem = d.Status };
        var types = Catalog.ModuleTypes.ToList();
        if (!string.IsNullOrWhiteSpace(d.ModuleType) && !types.Contains(d.ModuleType)) types.Add(d.ModuleType);
        var mt = new ComboBox { ItemsSource = types, SelectedItem = d.ModuleType };

        var hp = Box(d.Hp?.ToString(CultureInfo.InvariantCulture) ?? "", "z. B. 12");
        var cas = Box(d.CaseName, "z. B. Rack A");
        var hpField = Field("Breite (HP, Eurorack)", hp);
        var caseField = Field("Gehäuse (Eurorack)", cas);
        void UpdateEuro()
        {
            bool euro = (cat.SelectedItem as string) == Catalog.EurorackCategory || (mt.SelectedItem as string) == "Eurorack";
            hpField.Visibility = caseField.Visibility = euro ? Visibility.Visible : Visibility.Collapsed;
        }
        cat.SelectionChanged += (_, _) => UpdateEuro();
        mt.SelectionChanged += (_, _) => UpdateEuro();
        UpdateEuro();

        var desc = new TextBox { Text = d.Description ?? "", Style = Res<Style>("MultiLineTextBox"), MinHeight = 84, Tag = "Kurzbeschreibung des Geräts …" };

        host.Children.Add(TwoCols(
            Field("Gerätename *", name), Field("Hersteller", man),
            Field("Kategorie", cat), Field("Status", status),
            Field("Inventar-ID", inv), Field("Anschaffungspreis / Zielpreis (€)", price),
            Field("Modultyp", mt), new Border(),
            hpField, caseField));
        host.Children.Add(Field("Beschreibung", desc));

        return det =>
        {
            var n = name.Text.Trim();
            if (n.Length == 0) { name.Focus(); return "Bitte einen Gerätenamen eingeben."; }
            if (!Fmt.TryParsePrice(price.Text, out var p)) { price.Focus(); return "Preis ist ungültig."; }
            int? hpVal = null;
            if (hpField.Visibility == Visibility.Visible && !string.IsNullOrWhiteSpace(hp.Text))
            {
                var t = hp.Text.Replace("HP", "", StringComparison.OrdinalIgnoreCase).Trim();
                if (!int.TryParse(t, out var v) || v <= 0 || v > 200) { hp.Focus(); return "HP muss eine ganze Zahl sein."; }
                hpVal = v;
            }
            var x = det.Device;
            x.Name = n;
            x.Manufacturer = man.Text.Trim();
            x.InventoryId = inv.Text.Trim();
            x.Category = cat.SelectedItem as string ?? x.Category;
            x.Status = status.SelectedItem as string ?? x.Status;
            x.ModuleType = mt.SelectedItem as string ?? x.ModuleType;
            x.Price = p;
            if (hpField.Visibility == Visibility.Visible)
            {
                x.Hp = hpVal;
                x.CaseName = cas.Text.Trim();
            }
            x.Description = desc.Text.Trim();
            return null;
        };
    }

    // ------------------------------------------------------------ Kauf & Garantie

    private Func<DeviceDetails, string> PurchaseEditor(Panel host, Device d)
    {
        var serial = Box(d.SerialNumber, "vom Typenschild");
        var dealer = Box(d.Dealer, "z. B. Thomann, Reverb, privat");
        var bought = new DateField { Text = Fmt.FlexDate(d.PurchaseDate), Tag = "z. B. 15.04.2025 oder 04.2025" };
        var warranty = new DateField { Text = Fmt.FlexDate(d.WarrantyUntil), Tag = "z. B. 15.04.2028" };
        var hint = new TextBlock { Foreground = Brushes2.Warning, FontSize = 12.5, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };

        var years = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var y in new[] { 2, 3, 5 })
        {
            var b = new Button { Style = Res<Style>("SecondaryButton"), Content = Loc.T($"{y} Jahre"), Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0) };
            var add = y;
            b.Click += (_, _) =>
            {
                if (!Fmt.TryParseFlexDate(bought.Text, out var stored) || stored.Length == 0)
                {
                    hint.Text = Loc.T("Bitte zuerst das Kaufdatum eintragen.");
                    hint.Visibility = Visibility.Visible;
                    bought.Focus();
                    return;
                }
                hint.Visibility = Visibility.Collapsed;
                var p = stored.Split('-');
                int yy = int.Parse(p[0], CultureInfo.InvariantCulture) + add;
                warranty.Text = p.Length switch
                {
                    3 => Fmt.FlexDate($"{yy:0000}-{p[1]}-{p[2]}".Replace($"{yy:0000}-02-29", $"{yy:0000}-02-28")),
                    2 => Fmt.FlexDate($"{yy:0000}-{p[1]}"),
                    _ => yy.ToString(CultureInfo.InvariantCulture)
                };
            };
            years.Children.Add(b);
        }
        var yearsField = Field("Garantie berechnen ab Kaufdatum", years);
        yearsField.Children.Add(hint);

        host.Children.Add(TwoCols(
            Field("Seriennummer", serial), Field("Händler / Verkäufer", dealer),
            Field("Kaufdatum", bought), Field("Garantie bis", warranty)));
        host.Children.Add(yearsField);

        return det =>
        {
            if (!Fmt.TryParseFlexDate(bought.Text, out var pd)) { bought.Focus(); return "Kaufdatum ungültig (z. B. 15.04.2025, 04.2025 oder 2025)."; }
            if (!Fmt.TryParseFlexDate(warranty.Text, out var wu)) { warranty.Focus(); return "Garantiedatum ungültig (z. B. 15.04.2028)."; }
            var x = det.Device;
            x.SerialNumber = serial.Text.Trim();
            x.Dealer = dealer.Text.Trim();
            x.PurchaseDate = pd;
            x.WarrantyUntil = wu;
            return null;
        };
    }

    // ------------------------------------------------------------ Zeilen (Technische Daten, Links)

    private Func<DeviceDetails, string> PairRowsEditor(Panel host, IEnumerable<(string A, string B)> rows, string phA, string phB, string addLabel,
        Action<DeviceDetails, List<(string A, string B)>> write)
    {
        var list = new StackPanel();
        var boxes = new List<(Grid Row, TextBox A, TextBox B)>();
        void AddRow(string a, string b, bool focus)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.42, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var ta = Box(a, phA);
            var tb = Box(b, phB);
            Grid.SetColumn(tb, 2);
            var rm = new Button { Style = Res<Style>("IconButton"), Content = "", FontSize = 12, ToolTip = Loc.T("Zeile entfernen"), Margin = new Thickness(6, 0, 0, 0) };
            Grid.SetColumn(rm, 3);
            g.Children.Add(ta); g.Children.Add(tb); g.Children.Add(rm);
            var entry = (g, ta, tb);
            rm.Click += (_, _) => { list.Children.Remove(g); boxes.Remove(entry); };
            boxes.Add(entry);
            list.Children.Add(g);
            if (focus) Dispatcher.BeginInvoke(new Action(() => ta.Focus()), System.Windows.Threading.DispatcherPriority.Input);
        }
        foreach (var (a, b) in rows) AddRow(a, b, false);
        if (boxes.Count == 0) AddRow("", "", false);
        host.Children.Add(list);
        var add = new Button { Style = Res<Style>("LinkButton"), Tag = "", Content = Loc.T(addLabel), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 0) };
        add.Click += (_, _) => AddRow("", "", true);
        host.Children.Add(add);

        return det =>
        {
            write(det, boxes.Select(x => (x.A.Text.Trim(), x.B.Text.Trim())).Where(x => x.Item1.Length > 0 || x.Item2.Length > 0).ToList());
            return null;
        };
    }

    // ------------------------------------------------------------ Firmware-Stand

    private Func<DeviceDetails, string> FirmwareEditor(Panel host, List<FirmwareEntry> entries)
    {
        var list = new StackPanel();
        var boxes = new List<(Grid Row, TextBox C, TextBox V, ComboBox S)>();
        void AddRow(string comp, string ver, string state, bool focus)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var c = Box(comp, "Komponente (Firmware, Editor …)");
            var v = Box(ver, "Version (z. B. v2.1.3)");
            Grid.SetColumn(v, 2);
            var states = Catalog.FirmwareStates.ToList();
            if (!string.IsNullOrWhiteSpace(state) && !states.Contains(state)) states.Add(state);
            var s = new ComboBox { ItemsSource = states, SelectedItem = string.IsNullOrWhiteSpace(state) ? "Aktuell" : state };
            Grid.SetColumn(s, 4);
            var rm = new Button { Style = Res<Style>("IconButton"), Content = "", FontSize = 12, ToolTip = Loc.T("Zeile entfernen"), Margin = new Thickness(6, 0, 0, 0) };
            Grid.SetColumn(rm, 5);
            g.Children.Add(c); g.Children.Add(v); g.Children.Add(s); g.Children.Add(rm);
            var entry = (g, c, v, s);
            rm.Click += (_, _) => { list.Children.Remove(g); boxes.Remove(entry); };
            boxes.Add(entry);
            list.Children.Add(g);
            if (focus) Dispatcher.BeginInvoke(new Action(() => c.Focus()), System.Windows.Threading.DispatcherPriority.Input);
        }
        foreach (var f in entries) AddRow(f.Component, f.Version, f.State, false);
        if (boxes.Count == 0) AddRow("Firmware", "", "Aktuell", false);
        host.Children.Add(list);
        var add = new Button { Style = Res<Style>("LinkButton"), Tag = "", Content = Loc.T("Eintrag hinzufügen"), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 0) };
        add.Click += (_, _) => AddRow("", "", "Aktuell", true);
        host.Children.Add(add);
        host.Children.Add(new TextBlock
        {
            Text = Loc.T("Update-Dateien und Changelogs bleiben an der Komponente mit gleichem Namen."),
            Style = Res<Style>("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0)
        });

        return det =>
        {
            det.Firmware.Clear();
            det.Firmware.AddRange(boxes.Where(x => x.C.Text.Trim().Length > 0)
                .Select(x => new FirmwareEntry { Component = x.C.Text.Trim(), Version = x.V.Text.Trim(), State = x.S.SelectedItem as string ?? "Unbekannt" }));
            return null;
        };
    }

    // ------------------------------------------------------------ Kopfleiste: Menüs

    private void ShowMenu(FrameworkElement target, IEnumerable<object> items)
    {
        var cm = new ContextMenu();
        foreach (var it in items) cm.Items.Add(it);
        cm.PlacementTarget = target;
        cm.Placement = PlacementMode.Bottom;
        cm.IsOpen = true;
    }

    private static MenuItem Item(string header, string glyph, Action act, string tip = null)
    {
        var mi = new MenuItem { Header = Loc.T(header) };
        if (glyph != null) mi.Icon = new TextBlock { Text = glyph, FontFamily = (FontFamily)Application.Current.FindResource("IconFont"), FontSize = 14 };
        if (tip != null) mi.ToolTip = Loc.T(tip);
        mi.Click += (_, _) => act();
        return mi;
    }

    private void ResearchMenu_Click(object sender, RoutedEventArgs e)
    {
        ShowMenu(ResearchButton, new object[]
        {
            Item("Online-Recherche …", "", () => Lookup_Click(this, new RoutedEventArgs()),
                "Bilder, Beschreibung, technische Daten und Preise online suchen"),
            Item("Hersteller-Recherche …", "", () => ManufacturerResearch_Click(this, new RoutedEventArgs()),
                "Herstellerseite, Handbücher (PDF), Software-/Firmware-Downloads und YouTube-Videos finden"),
            new Separator(),
            Item("Bei Kleinanzeigen suchen", "", () => Kleinanzeigen_Click(this, new RoutedEventArgs()),
                "Angebote bei kleinanzeigen.de suchen (deutschlandweit) – z. B. für Gebrauchtpreise"),
        });
    }

    private void MoreMenu_Click(object sender, RoutedEventArgs e)
    {
        ShowMenu(MoreButton, new object[]
        {
            Item("Als PDF exportieren", "", () => Pdf_Click(this, new RoutedEventArgs())),
            Item("Alles bearbeiten … (F2)", "", () => Edit_Click(this, new RoutedEventArgs()),
                "Alle Angaben in einem Fenster – auch Anschlüsse, Studio-Plan, Rack & Strom"),
            new Separator(),
            Item("Gerät löschen …", "", DeleteDevice),
        });
    }

    private void AddImageMenu_Click(object sender, RoutedEventArgs e)
    {
        ShowMenu((FrameworkElement)sender, new object[]
        {
            Item("Bilder importieren …", "", () => ImportImage_Click(this, new RoutedEventArgs())),
            Item("Bild aus Zwischenablage einfügen (Strg+V)", "", () => PasteImage_Click(this, new RoutedEventArgs())),
            Item("Bilder online suchen …", "", () => Lookup_Click(this, new RoutedEventArgs())),
        });
    }

    private void DeleteDevice()
    {
        if (_det == null) return;
        var r = Dlg.Show(Loc.F("„{0}“ wirklich löschen?\n\nBilder, Dokumente, Firmware-Einträge und Links dieses Geräts werden ebenfalls entfernt.", _det.Device.Name),
            "Gerät löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (r != MessageBoxResult.Yes) return;
        _openEdits.Clear();
        _notesDirty = false;
        App.Db.DeleteDevice(_id);
        _det = null;
        MainWindow.Instance.OpenCatalog();
    }
}
