using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Kabel-Inventar (ab 1.33.0): Bestand als Mengen je Kabeltyp, Abgleich mit dem Studio-Plan („Was brauche ich?“),
/// fehlende Kabel auf die Wishlist und die Zuordnung eines Kabeltyps zu jeder Verbindung.
/// </summary>
public sealed class CablesView : UserControl
{
    private readonly ScrollViewer _scroller;
    private readonly StackPanel _body;
    private CableMatcher _m;
    private StudioGraph _g;
    private string _search = "";
    private string _plugFilter = "";
    private bool _onlyOpen;

    public CablesView()
    {
        _body = new StackPanel { Margin = new Thickness(40, 58, 40, 36) };
        _scroller = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Content = _body };
        Content = _scroller;
        Loaded += (_, _) => { if (_m == null) Render(); };
    }

    private T Res<T>(string key) where T : class => (T)FindResource(key);

    private void Render()
    {
        var off = _scroller.VerticalOffset;
        _g = StudioGraph.Load();
        _m = new CableMatcher(_g, App.Db.GetCableTypes());
        _body.Children.Clear();
        _body.Children.Add(Header());
        _body.Children.Add(Kpis());
        _body.Children.Add(StockCard());
        _body.Children.Add(NeedCard());
        _body.Children.Add(LinksCard());
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => _scroller.ScrollToVerticalOffset(off)));
    }

    // ------------------------------------------------------------ Kopf & Kennzahlen

    private Grid Header()
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 30) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(new Border { Width = 4, CornerRadius = new CornerRadius(2), Background = Res<Brush>("AccentBarBrush"), Margin = new Thickness(0, 6, 26, 6) });
        var t = new StackPanel();
        t.Children.Add(new TextBlock { Style = Res<Style>("H1"), Text = "Kabel" });
        t.Children.Add(new TextBlock { Style = Res<Style>("Subtitle"), TextWrapping = TextWrapping.Wrap, Text = "Kabelbestand und Abgleich mit dem Studio-Plan – was steckt, was ist frei, was fehlt." });
        Grid.SetColumn(t, 1);
        g.Children.Add(t);
        var b = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
        var pdf = new Button { Style = Res<Style>("SecondaryButton"), Tag = "", Content = "PDF / Drucken", Margin = new Thickness(0, 0, 12, 0), ToolTip = "Kabelbestand, Fehlliste und Kabel im Studio-Plan als PDF speichern oder drucken" };
        pdf.Click += (_, _) => PdfExporter.ExportCables(_m);
        var add = new Button { Style = Res<Style>("PrimaryButton"), Tag = "", Content = "Kabeltyp hinzufügen" };
        add.Click += (_, _) => Edit(null);
        b.Children.Add(pdf);
        b.Children.Add(add);
        Grid.SetColumn(b, 2);
        g.Children.Add(b);
        return g;
    }

    private UniformGrid Kpis()
    {
        var u = new UniformGrid { Rows = 1, Columns = 4, Margin = new Thickness(0, 0, 0, 8) };
        void Kpi(string value, string label, Brush brush, int i)
        {
            var sp = new StackPanel();
            var v = new TextBlock { Text = value, FontSize = 30, FontWeight = FontWeights.SemiBold };
            if (brush != null) v.Foreground = brush;
            Loc.SetSkip(v, true);
            sp.Children.Add(v);
            sp.Children.Add(new TextBlock { Text = label, Style = Res<Style>("Muted"), FontSize = 14 });
            u.Children.Add(new Border { Style = Res<Style>("Card"), Padding = new Thickness(24, 18, 24, 18), Margin = new Thickness(i == 0 ? 0 : 11, 0, i == 3 ? 0 : 11, 0), Child = sp });
        }
        Kpi(_m.TotalStock.ToString(), "Kabel im Bestand", null, 0);
        Kpi(_m.TotalUsed.ToString(), "im Studio-Plan verwendet", null, 1);
        Kpi(Math.Max(0, _m.TotalStock - _m.TotalUsed).ToString(), "frei", Brushes2.Accent, 2);
        Kpi(_m.TotalMissing.ToString(), "fehlen", _m.TotalMissing > 0 ? Brushes2.Warning : null, 3);
        return u;
    }

    private Border Card(UIElement content, double top = 18) =>
        new() { Style = Res<Style>("Card"), Padding = new Thickness(24, 18, 24, 20), Margin = new Thickness(0, top, 0, 0), Child = content };

    private StackPanel CardHead(string glyph, string title, UIElement right = null)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(new TextBlock { Style = Res<Style>("Icon"), Text = glyph, FontSize = 20, Foreground = Res<Brush>("AccentSoftBrush"), Margin = new Thickness(0, 0, 14, 0) });
        sp.Children.Add(new TextBlock { Style = Res<Style>("H2"), Text = title });
        g.Children.Add(sp);
        if (right != null) g.Children.Add(right);
        var outer = new StackPanel();
        outer.Children.Add(g);
        return outer;
    }

    private static Grid Cols(params double[] w)
    {
        var g = new Grid();
        foreach (var x in w) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x > 10 ? new GridLength(x) : x <= 0 ? GridLength.Auto : new GridLength(x, GridUnitType.Star) });
        return g;
    }

    private TextBlock Cell(Grid g, int col, string text, bool muted = false, bool skip = true, double size = 14)
    {
        var t = new TextBlock { Text = text ?? "", FontSize = size, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 12, 0) };
        if (muted) t.Foreground = Res<Brush>("TextMutedBrush");
        if (skip) Loc.SetSkip(t, true);
        Grid.SetColumn(t, col);
        g.Children.Add(t);
        return t;
    }

    private Border Divider() => new() { Height = 1, Background = Res<Brush>("DividerBrush") };

    // ------------------------------------------------------------ Bestand

    private Border StockCard()
    {
        var filters = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var search = new TextBox { Width = 260, Height = 36, Text = _search, Tag = Loc.T("Suchen …") };
        var plugs = new List<string> { Loc.T("Alle Stecker") };
        plugs.AddRange(_m.Types.SelectMany(t => new[] { t.PlugA, t.PlugB }).Where(p => p.Length > 0).Distinct().OrderBy(p => p));
        var plugBox = new ComboBox { Width = 220, Height = 36, Margin = new Thickness(12, 0, 0, 0), ItemsSource = plugs, SelectedItem = _plugFilter.Length > 0 && plugs.Contains(_plugFilter) ? _plugFilter : plugs[0] };
        Loc.SetSkip(plugBox, true);
        filters.Children.Add(search);
        filters.Children.Add(plugBox);
        var panel = CardHead("", "Bestand", filters);
        var list = new StackPanel();
        panel.Children.Add(list);

        void Fill()
        {
            list.Children.Clear();
            var head = Cols(3.0, 0.8, 1.4, 1.2, 0.9, 0.7, 0);
            head.Margin = new Thickness(0, 0, 0, 6);
            string[] h = { "Kabel", "Länge", "Vorhanden", "im Studio-Plan", "frei", "", "" };
            for (int i = 0; i < 5; i++) { var c = Cell(head, i, Loc.T(h[i]), true, true, 12.5); c.Style = Res<Style>("FieldLabel"); }
            list.Children.Add(head);
            var items = _m.Types.Where(t =>
                    (_search.Length == 0 || $"{t.Title} {t.PlugA} {t.PlugB} {t.Color} {t.Location} {t.Notes}".Contains(_search, StringComparison.CurrentCultureIgnoreCase))
                    && (_plugFilter.Length == 0 || t.PlugA == _plugFilter || t.PlugB == _plugFilter))
                .ToList();
            if (_m.Types.Count == 0)
            {
                list.Children.Add(new TextBlock { Text = Loc.T("Noch keine Kabel erfasst. Mit „Kabeltyp hinzufügen“ legst du z. B. „Klinke 6,3 mono, 1 m, 12 Stück“ an."), Style = Res<Style>("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
                return;
            }
            foreach (var t in items)
            {
                list.Children.Add(Divider());
                var row = Cols(3.0, 0.8, 1.4, 1.2, 0.9, 0.7, 0);
                row.Margin = new Thickness(0, 8, 0, 8);
                var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                Loc.SetSkip(name, true);
                name.Children.Add(new TextBlock { Text = t.Title, FontSize = 14.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                var meta = string.Join("  ·  ", new[] { string.IsNullOrWhiteSpace(t.Name) ? "" : $"{t.PlugA} – {t.PlugB}", t.Color, t.Location, t.Notes }.Where(x => !string.IsNullOrWhiteSpace(x)));
                if (meta.Length > 0) name.Children.Add(new TextBlock { Text = meta, FontSize = 12.5, Foreground = Res<Brush>("TextMutedBrush"), TextTrimming = TextTrimming.CharacterEllipsis });
                row.Children.Add(name);
                Cell(row, 1, t.LengthText, true);

                var qty = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var minus = new Button { Style = Res<Style>("LinkButton"), Content = "−", FontSize = 16, Padding = new Thickness(6, 0, 6, 0), ToolTip = Loc.T("Eins weniger") };
                var n = new TextBlock { Text = t.Quantity.ToString(), FontSize = 15, FontWeight = FontWeights.SemiBold, MinWidth = 30, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                var plus = new Button { Style = Res<Style>("LinkButton"), Content = "+", FontSize = 16, Padding = new Thickness(6, 0, 6, 0), ToolTip = Loc.T("Eins mehr") };
                minus.Click += (_, _) => { App.Db.SetCableQuantity(t.Id, t.Quantity - 1); Render(); };
                plus.Click += (_, _) => { App.Db.SetCableQuantity(t.Id, t.Quantity + 1); Render(); };
                qty.Children.Add(minus); qty.Children.Add(n); qty.Children.Add(plus);
                Grid.SetColumn(qty, 2);
                row.Children.Add(qty);

                int used = _m.UsedOf(t);
                var u = Cell(row, 3, used.ToString());
                if (used > t.Quantity) { u.Foreground = Brushes2.Warning; u.Text = Loc.F("{0} (zu wenig)", used); u.ToolTip = Loc.T("Mehr Verbindungen fest zugewiesen als vorhanden"); }
                var f = Cell(row, 4, _m.FreeOf(t).ToString());
                if (_m.FreeOf(t) > 0) f.Foreground = Brushes2.Accent;

                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var edit = new Button { Style = Res<Style>("IconButton"), Content = "\uE70F", ToolTip = Loc.T("Kabeltyp bearbeiten") };
                edit.Click += (_, _) => Edit(t);
                var del = new Button { Style = Res<Style>("IconButton"), Content = "\uE74D", ToolTip = Loc.T("Kabeltyp löschen"), Margin = new Thickness(4, 0, 0, 0) };
                del.Click += (_, _) =>
                {
                    if (Dlg.Show(Loc.F("Kabeltyp „{0}“ löschen? Zuordnungen im Studio-Plan fallen auf „automatisch“ zurück.", t.Title), "Kabel",
                            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                    App.Db.DeleteCableType(t.Id);
                    Render();
                };
                actions.Children.Add(edit);
                actions.Children.Add(del);
                Grid.SetColumn(actions, 6);
                row.Children.Add(actions);
                list.Children.Add(row);
            }
            if (items.Count == 0) list.Children.Add(new TextBlock { Text = Loc.T("Keine Kabel für diesen Filter."), Style = Res<Style>("Muted"), Margin = new Thickness(0, 8, 0, 0) });
        }
        search.TextChanged += (_, _) => { _search = search.Text.Trim(); Fill(); };
        plugBox.SelectionChanged += (_, _) => { _plugFilter = plugBox.SelectedIndex <= 0 ? "" : plugBox.SelectedItem as string ?? ""; Fill(); };
        Fill();
        return Card(panel, 10);
    }

    // ------------------------------------------------------------ Was brauche ich?

    private Border NeedCard()
    {
        Button allBtn = null;
        if (_m.Missing.Count > 0)
        {
            allBtn = new Button { Style = Res<Style>("SecondaryButton"), Tag = "", Content = Loc.T("Alle fehlenden auf die Wishlist"), HorizontalAlignment = HorizontalAlignment.Right };
            allBtn.Click += (_, _) => ToWishlist(_m.Missing);
        }
        var panel = CardHead("", "Was brauche ich?", allBtn);
        if (_m.Links.Count == 0)
        {
            panel.Children.Add(new TextBlock { Text = Loc.T("Im Studio-Plan sind noch keine Verbindungen eingetragen."), Style = Res<Style>("Muted") });
            return Card(panel);
        }
        if (_m.Missing.Count == 0)
            panel.Children.Add(new TextBlock { Text = Loc.T("Für alle Verbindungen mit bekannter Buchse ist ein passendes Kabel vorhanden."), Foreground = Brushes2.Accent, FontSize = 14, Margin = new Thickness(0, 0, 0, 8) });
        foreach (var s in _m.Missing)
        {
            panel.Children.Add(Divider());
            var row = Cols(3.2, 0.9, 0);
            row.Margin = new Thickness(0, 8, 0, 8);
            var title = Cell(row, 0, s.Pair + (s.Length is double l ? $", {new CableType { Length = l }.LengthText}" : ""));
            title.FontWeight = FontWeights.SemiBold;
            title.ToolTip = string.Join("\n", s.Where.Take(20)) + (s.Where.Count > 20 ? "\n…" : "");
            var c = Cell(row, 1, Loc.F("fehlt {0}", s.Count));
            c.Foreground = Brushes2.Warning;
            var w = new Button { Style = Res<Style>("LinkButton"), Tag = "", Content = Loc.T("Auf die Wishlist") };
            w.Click += (_, _) => ToWishlist(new[] { s });
            Grid.SetColumn(w, 2);
            row.Children.Add(w);
            panel.Children.Add(row);
        }
        var unknown = _m.Unknown;
        if (unknown.Count > 0)
        {
            panel.Children.Add(new TextBlock
            {
                Text = Loc.F("{0} Verbindungen ohne Buchsenangabe – dafür kann kein Kabel ermittelt werden. Die Buchse trägst du im Geräte-Editor unter „Anschlüsse & Studio-Plan“ ein (bei Patchbay, Mischpult usw. für alle Anschlüsse auf einmal).", unknown.Count),
                Style = Res<Style>("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 6)
            });
            var devs = unknown.SelectMany(l => new[] { l.Out, l.In }).Where(p => p != null && p.Socket.Length == 0).Select(p => p.DeviceId).Distinct()
                .Select(id => _g.Devices.GetValueOrDefault(id)).Where(d => d != null).OrderBy(d => d.Name).ToList();
            var wrap = new WrapPanel();
            foreach (var d in devs)
            {
                var b = new Button { Style = Res<Style>("LinkButton"), Tag = "", Content = d.Name, Margin = new Thickness(0, 0, 18, 4), ToolTip = Loc.T("Gerät öffnen") };
                Loc.SetSkip(b, true);
                b.Click += (_, _) => MainWindow.Instance.OpenDevice(d.Id);
                wrap.Children.Add(b);
            }
            panel.Children.Add(wrap);
        }
        return Card(panel);
    }

    private void ToWishlist(IEnumerable<CableMatcher.Shortfall> list)
    {
        int n = 0;
        foreach (var s in list)
        {
            var len = s.Length is double l ? ", " + new CableType { Length = l }.LengthText : "";
            var d = new Device
            {
                Name = $"Kabel {s.PlugA} – {s.PlugB}{len}" + (s.Count > 1 ? $" ({s.Count}×)" : ""),
                Category = "Kabel & Zubehör",
                Status = Catalog.StatusWishlist,
                Description = Loc.F("Für den Studio-Plan benötigt: {0} Stück.", s.Count) + "\n" + string.Join("\n", s.Where.Take(30)),
            };
            d.InventoryId = App.Db.NextInventoryId(Catalog.PrefixFor(d.Category, Catalog.StatusWishlist));
            App.Db.SaveDevice(d, Array.Empty<SpecEntry>(), Array.Empty<DeviceLink>(), Array.Empty<FirmwareEntry>());
            n++;
        }
        Toast.Show(Loc.N(n, "{0} Eintrag auf die Wishlist gesetzt.", "{0} Einträge auf die Wishlist gesetzt."), null, Toast.Kind.Success, translate: false);
    }

    // ------------------------------------------------------------ Kabel im Studio-Plan

    private Border LinksCard()
    {
        var only = new CheckBox { Content = Loc.T("nur offene"), IsChecked = _onlyOpen, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        only.Click += (_, _) => { _onlyOpen = only.IsChecked == true; Render(); };
        var panel = CardHead("", "Kabel im Studio-Plan", only);
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("Ohne Auswahl nimmt das Programm automatisch einen passenden, freien Kabeltyp. Eine feste Auswahl gilt immer – auch wenn der Typ gerade knapp ist."),
            Style = Res<Style>("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var head = Cols(3.4, 1.6, 2.0, 1.0);
        head.Margin = new Thickness(0, 0, 0, 6);
        string[] h = { "Verbindung", "Stecker", "Kabel", "Status" };
        for (int i = 0; i < h.Length; i++) { var c = Cell(head, i, Loc.T(h[i]), true, true, 12.5); c.Style = Res<Style>("FieldLabel"); }
        panel.Children.Add(head);

        var links = _m.Links.Where(l => !_onlyOpen || l.State is CableMatcher.State.Missing or CableMatcher.State.Unknown)
            .OrderBy(l => l.IsPower ? 1 : 0).ThenBy(l => l.Text, StringComparer.CurrentCultureIgnoreCase).ToList();
        foreach (var l in links)
        {
            panel.Children.Add(Divider());
            var row = Cols(3.4, 1.6, 2.0, 1.0);
            row.Margin = new Thickness(0, 6, 0, 6);
            var t = Cell(row, 0, l.Text);
            t.ToolTip = l.Text;
            Cell(row, 1, l.Pair.Length > 0 ? l.Pair : Loc.T("Buchse fehlt"), true, true, 13);

            var choices = new List<(long? Id, string Text)>();
            if (!l.IsPower) choices.Add((null, l.State == CableMatcher.State.Auto ? Loc.F("automatisch: {0}", l.Type.Title) : Loc.T("automatisch")));
            else choices.Add((null, Loc.T("kein Netzkabel")));
            long? current = l.IsPower ? l.PowerDevice.PowerCableTypeId : l.Cable.CableTypeId;
            // Nur passende Kabeltypen anbieten; eine bereits gespeicherte, unpassende Zuweisung bleibt
            // sichtbar (markiert), damit man sie ändern kann.
            foreach (var ct in _m.Types.OrderBy(ct => ct.Title, StringComparer.CurrentCultureIgnoreCase))
            {
                bool fits = l.IsPower || ct.Matches(l.FitsOut, l.FitsIn);
                if (fits) choices.Add((ct.Id, ct.Title));
                else if (ct.Id == current) choices.Add((ct.Id, ct.Title + "  ·  " + Loc.T("passt nicht")));
            }
            var box = new ComboBox { Height = 34, Margin = new Thickness(0, 0, 12, 0), ItemsSource = choices.Select(c => c.Text).ToList() };
            Loc.SetSkip(box, true);
            if (choices.Count == 1 && !l.IsPower)
            {
                box.IsEnabled = false;
                box.ToolTip = l.Pair.Length > 0
                    ? Loc.T("Im Bestand gibt es keinen Kabeltyp mit diesen Steckern.")
                    : Loc.T("Erst die Buchsen der Anschlüsse im Geräte-Editor eintragen.");
                ToolTipService.SetShowOnDisabled(box, true);
            }
            box.SelectedIndex = Math.Max(0, choices.FindIndex(c => c.Id == current));
            box.SelectionChanged += (_, _) =>
            {
                var id = box.SelectedIndex >= 0 ? choices[box.SelectedIndex].Id : null;
                if (l.IsPower) App.Db.SetPowerCable(l.PowerDevice.Id, id);
                else App.Db.SetCableTypeOfCable(l.Cable.Id, id);
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Render));
            };
            Grid.SetColumn(box, 2);
            row.Children.Add(box);

            var (txt, brush) = l.State switch
            {
                CableMatcher.State.Assigned => (Loc.T("zugewiesen"), Brushes2.Accent),
                CableMatcher.State.Auto => (Loc.T("vorhanden"), Brushes2.Accent),
                CableMatcher.State.Missing => (Loc.T("fehlt"), Brushes2.Warning),
                _ => (Loc.T("Buchse fehlt"), Brushes2.Grey)
            };
            var s = Cell(row, 3, txt);
            s.Foreground = brush;
            panel.Children.Add(row);
        }
        if (links.Count == 0)
            panel.Children.Add(new TextBlock { Text = Loc.T(_onlyOpen ? "Keine offenen Verbindungen." : "Im Studio-Plan sind noch keine Verbindungen eingetragen."), Style = Res<Style>("Muted"), Margin = new Thickness(0, 8, 0, 0) });
        panel.Children.Add(new TextBlock
        {
            Text = Loc.T("Netzkabel: Im Geräte-Editor unter „Rack & Strom“ wählst du das Netzkabel eines Geräts aus dem Bestand (bei Steckernetzteilen „kein Netzkabel“)."),
            Style = Res<Style>("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0)
        });
        return Card(panel);
    }

    // ------------------------------------------------------------ Bearbeiten

    private void Edit(CableType t)
    {
        var body = new StackPanel();
        TextBlock Label(string text, bool first = false) => new() { Text = Loc.T(text), FontSize = 14, Margin = new Thickness(0, first ? 0 : 12, 0, 6) };
        ComboBox Plug(string value) => new() { IsEditable = true, Height = 40, ItemsSource = Plugs.All, Text = value ?? "" };
        var a = Plug(t?.PlugA ?? Plugs.Jack);
        var b = Plug(t?.PlugB ?? Plugs.Jack);
        var len = new TextBox { Height = 40, Text = t?.Length?.ToString("0.##", CultureInfo.CurrentCulture) ?? "" };
        var qty = new TextBox { Height = 40, Text = (t?.Quantity ?? 1).ToString() };
        var color = new TextBox { Height = 40, Text = t?.Color ?? "" };
        var loc = new TextBox { Height = 40, Text = t?.Location ?? "" };
        var name = new TextBox { Height = 40, Text = t?.Name ?? "", Tag = Loc.T("leer = aus Steckern und Länge") };
        var notes = new TextBox { Height = 40, Text = t?.Notes ?? "" };
        var err = new TextBlock { Foreground = Brushes2.Warning, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };

        var plugs = new Grid();
        plugs.ColumnDefinitions.Add(new ColumnDefinition());
        plugs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        plugs.ColumnDefinitions.Add(new ColumnDefinition());
        var pa = new StackPanel(); pa.Children.Add(Label("Stecker A", true)); pa.Children.Add(a);
        var pb = new StackPanel(); pb.Children.Add(Label("Stecker B", true)); pb.Children.Add(b);
        Grid.SetColumn(pb, 2);
        plugs.Children.Add(pa); plugs.Children.Add(pb);
        body.Children.Add(plugs);
        var nums = new Grid();
        nums.ColumnDefinitions.Add(new ColumnDefinition());
        nums.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        nums.ColumnDefinitions.Add(new ColumnDefinition());
        var pl = new StackPanel(); pl.Children.Add(Label("Länge in m (z. B. 0,5 oder 3)")); pl.Children.Add(len);
        var pq = new StackPanel(); pq.Children.Add(Label("Anzahl vorhanden")); pq.Children.Add(qty);
        Grid.SetColumn(pq, 2);
        nums.Children.Add(pl); nums.Children.Add(pq);
        body.Children.Add(nums);
        body.Children.Add(Label("Farbe")); body.Children.Add(color);
        body.Children.Add(Label("Lagerort / Fach")); body.Children.Add(loc);
        body.Children.Add(Label("Name (optional)")); body.Children.Add(name);
        body.Children.Add(Label("Notiz")); body.Children.Add(notes);
        body.Children.Add(err);

        double? length = null;
        int quantity = 0;
        bool Validate()
        {
            err.Text = "";
            if (a.Text.Trim().Length == 0 || b.Text.Trim().Length == 0) { err.Text = Loc.T("Bitte beide Stecker angeben."); return false; }
            length = null;
            var lt = len.Text.Trim().Replace("m", "").Trim();
            if (lt.Length > 0)
            {
                if (!double.TryParse(lt.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var lv) || lv <= 0 || lv > 200)
                { err.Text = Loc.T("Länge bitte in Metern angeben, z. B. 0,5 oder 3."); return false; }
                length = lv;
            }
            if (!int.TryParse(qty.Text.Trim(), out quantity) || quantity < 0 || quantity > 9999) { err.Text = Loc.T("Anzahl bitte als Zahl angeben."); return false; }
            return true;
        }
        if (!TextPrompt.ShowForm(Window.GetWindow(this), t == null ? "Kabeltyp hinzufügen" : "Kabeltyp bearbeiten", body, Validate, a)) return;
        var ct = t ?? new CableType();
        ct.PlugA = a.Text.Trim();
        ct.PlugB = b.Text.Trim();
        ct.Length = length;
        ct.Quantity = quantity;
        ct.Color = color.Text.Trim();
        ct.Location = loc.Text.Trim();
        ct.Name = name.Text.Trim();
        ct.Notes = notes.Text.Trim();
        App.Db.SaveCableType(ct);
        Render();
    }
}
