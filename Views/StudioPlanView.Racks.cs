using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Studio-Plan, Reiter „Racks &amp; Strom“ (ab 1.30.0): 19"-Racks mit Höheneinheiten, Steckdosenleisten und
/// welche Geräte wo sitzen bzw. an welcher Steckdose hängen.</summary>
public partial class StudioPlanView
{
    private const string TabRacks = "#racks";
    private const double UnitHeight = 30;

    private List<Rack> _rackList = new();
    private List<PowerStrip> _stripList = new();
    private List<Device> _deviceList = new();

    private void ShowRacks()
    {
        _rackList = App.Db.GetRacks();
        _stripList = App.Db.GetPowerStrips();
        _deviceList = App.Db.GetDevices().Where(d => d.Status != Catalog.StatusSold).ToList();

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var addRack = new Button { Style = (Style)FindResource("SecondaryButton"), Tag = "", Content = "Rack anlegen", Margin = new Thickness(0, 0, 12, 0) };
        addRack.Click += (_, _) => EditRack(null);
        var addStrip = new Button { Style = (Style)FindResource("SecondaryButton"), Tag = "", Content = "Steckdosenleiste anlegen" };
        addStrip.Click += (_, _) => EditStrip(null, null);
        bar.Children.Add(addRack);
        bar.Children.Add(addStrip);
        Body.Children.Add(bar);

        if (_rackList.Count == 0 && _stripList.Count == 0)
        {
            Body.Children.Add(Card(new TextBlock
            {
                Text = "Lege deine 19\"-Racks (mit Anzahl der Höheneinheiten) und Steckdosenleisten an. Danach ordnest du Geräte per Klick auf eine freie HE bzw. Steckdose zu – oder im Geräte-Editor unter „Rack & Strom“.",
                Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap
            }));
            return;
        }

        foreach (var rack in _rackList)
        {
            var panel = new StackPanel();
            var head = new Grid();
            var title = SectionHeader($"{rack.Name}  ·  {rack.Units} HE", "\uE8F1");
            Loc.SetSkip(title, true);
            head.Children.Add(title);
            var links = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            links.Children.Add(Link("", "Leiste hinzufügen", (_, _) => EditStrip(null, rack.Id)));
            links.Children.Add(IconAction("\uE70F", "Rack bearbeiten", (_, _) => EditRack(rack)));
            links.Children.Add(IconAction("\uE74D", "Rack löschen", (_, _) => DeleteRack(rack)));
            head.Children.Add(links);
            panel.Children.Add(head);
            if (!string.IsNullOrWhiteSpace(rack.Notes)) panel.Children.Add(Muted(rack.Notes));

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(520) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(RackDrawing(rack));
            var right = new StackPanel();
            Grid.SetColumn(right, 2);
            var strips = _stripList.Where(s => s.RackId == rack.Id).ToList();
            if (strips.Count == 0) right.Children.Add(Muted("Noch keine Steckdosenleiste in diesem Rack."));
            foreach (var s in strips) right.Children.Add(StripView(s));
            g.Children.Add(right);
            panel.Children.Add(g);
            Body.Children.Add(Card(panel));
        }

        var loose = _stripList.Where(s => s.RackId == null || _rackList.All(r => r.Id != s.RackId)).ToList();
        if (loose.Count > 0)
        {
            var panel = new StackPanel();
            panel.Children.Add(SectionHeader("Steckdosenleisten ohne Rack", ""));
            var wrap = new WrapPanel();
            foreach (var s in loose) wrap.Children.Add(new Border { Width = 460, Margin = new Thickness(0, 0, 24, 0), Child = StripView(s) });
            panel.Children.Add(wrap);
            Body.Children.Add(Card(panel));
        }

        var unplaced = _deviceList.Where(d => !d.IsWishlist && (d.ModuleType ?? "").Contains("19") && (d.Rack19Id == null || _rackList.All(r => r.Id != d.Rack19Id))).ToList();
        var noPower = _deviceList.Where(d => !d.IsWishlist && d.Rack19Id != null && d.PowerStripId == null).ToList();
        if (unplaced.Count > 0 || noPower.Count > 0)
        {
            var panel = new StackPanel();
            panel.Children.Add(SectionHeader("Noch offen", ""));
            if (unplaced.Count > 0)
            {
                panel.Children.Add(new TextBlock { Text = "19\"-Rackgeräte ohne Platz im Rack", Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 0, 0, 4) });
                panel.Children.Add(Names(unplaced));
            }
            if (noPower.Count > 0)
            {
                panel.Children.Add(new TextBlock { Text = "Geräte im Rack ohne eingetragene Steckdose", Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 12, 0, 4) });
                panel.Children.Add(Names(noPower));
            }
            Body.Children.Add(Card(panel));
        }
    }

    private TextBlock Names(List<Device> list)
    {
        var t = new TextBlock { Text = string.Join("  ·  ", list.Select(d => d.Name)), Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, LineHeight = 22 };
        Loc.SetSkip(t, true);
        return t;
    }

    // ---- Rack-Zeichnung

    private Border RackDrawing(Rack rack)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
        for (int u = 0; u < rack.Units; u++) grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(UnitHeight) });

        var taken = new bool[rack.Units + 2];
        var items = new List<(int U, int H, Border El)>();
        foreach (var d in _deviceList.Where(d => d.Rack19Id == rack.Id && d.Rack19Unit is int))
        {
            int u = Math.Clamp(d.Rack19Unit.Value, 1, rack.Units);
            int h = Math.Clamp(d.Rack19Height, 1, rack.Units - u + 1);
            bool overlap = Enumerable.Range(u, h).Any(x => taken[x]);
            foreach (var x in Enumerable.Range(u, h)) taken[x] = true;
            items.Add((u, h, DeviceBlock(d, h, overlap)));
        }
        foreach (var s in _stripList.Where(s => s.RackId == rack.Id && s.RackUnit is int))
        {
            int u = Math.Clamp(s.RackUnit.Value, 1, rack.Units);
            bool overlap = taken[u];
            taken[u] = true;
            items.Add((u, 1, StripBlock(s, overlap)));
        }

        for (int u = 1; u <= rack.Units; u++)
        {
            foreach (var col in new[] { 0, 2 })
            {
                var n = new TextBlock { Text = u.ToString(), FontSize = 10.5, Foreground = (Brush)FindResource("TextMutedBrush"),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetRow(n, u - 1);
                Grid.SetColumn(n, col);
                grid.Children.Add(n);
            }
            if (taken[u]) continue;
            int unit = u;
            var free = new Border
            {
                Margin = new Thickness(0, 1, 0, 1), CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1),
                BorderBrush = (Brush)FindResource("DividerBrush"), Background = Brushes.Transparent, Cursor = Cursors.Hand,
                ToolTip = Loc.F("HE {0} frei – klicken, um ein Gerät oder eine Steckdosenleiste einzusetzen", unit),
                Child = new TextBlock { Text = "+", FontSize = 12, Foreground = (Brush)FindResource("TextMutedBrush"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            free.MouseLeftButtonUp += (_, _) => FreeUnitMenu(free, rack, unit);
            Grid.SetRow(free, u - 1);
            Grid.SetColumn(free, 1);
            grid.Children.Add(free);
        }
        foreach (var (u, h, el) in items)
        {
            Grid.SetRow(el, u - 1);
            Grid.SetRowSpan(el, h);
            Grid.SetColumn(el, 1);
            grid.Children.Add(el);
        }

        return new Border
        {
            Background = (Brush)FindResource("ImageBgBrush"), BorderBrush = (Brush)FindResource("CardBorderBrush"),
            BorderThickness = new Thickness(6, 2, 6, 2), CornerRadius = new CornerRadius(4), Padding = new Thickness(0, 4, 0, 4), Child = grid
        };
    }

    private string PowerText(Device d)
    {
        if (d.PowerStripId is not long sid || _stripList.FirstOrDefault(s => s.Id == sid) is not { } s) return "";
        return $"⚡ {s.Name} · {d.PowerSocket}";
    }

    private Border DeviceBlock(Device d, int h, bool overlap)
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        Loc.SetSkip(sp, true);
        var line = new DockPanel();
        var power = new TextBlock { Text = PowerText(d), FontSize = 11, Foreground = (Brush)FindResource("TextMutedBrush"), Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(power, Dock.Right);
        line.Children.Add(power);
        line.Children.Add(new TextBlock { Text = d.Name, FontSize = 13, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        sp.Children.Add(line);
        if (h > 1)
            sp.Children.Add(new TextBlock { Text = $"{d.Category}  ·  {h} HE", FontSize = 11, Foreground = (Brush)FindResource("TextMutedBrush"), Margin = new Thickness(0, 2, 0, 0) });
        var b = new Border
        {
            Margin = new Thickness(0, 1, 0, 1), Padding = new Thickness(10, 2, 10, 2), CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1),
            BorderBrush = overlap ? Brushes2.Warning : Brushes2.Accent, Background = (Brush)FindResource("InputBrush"), Cursor = Cursors.Hand,
            ToolTip = $"{d.Name}\n{Loc.F("HE {0}", d.Rack19Unit)}{(h > 1 ? "–" + (d.Rack19Unit + h - 1) : "")}  ·  {h} HE"
                      + (PowerText(d) is { Length: > 0 } p ? "\n" + p : "") + (overlap ? "\n" + Loc.T("Überschneidet sich mit einem anderen Eintrag") : "")
                      + "\n" + Loc.T("Klicken: Gerät öffnen  ·  Rechtsklick: aus dem Rack nehmen"),
            Child = sp
        };
        b.MouseLeftButtonUp += (_, _) => { SaveIfDirty(); MainWindow.Instance.OpenDevice(d.Id); };
        b.MouseRightButtonUp += (_, _) =>
        {
            if (Dlg.Show(Loc.F("„{0}“ aus dem Rack nehmen?", d.Name), "Rack & Strom", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            App.Db.SetRackPlace(d.Id, null, null, d.Rack19Height);
            Rerender();
        };
        return b;
    }

    private Border StripBlock(PowerStrip s, bool overlap)
    {
        int used = _deviceList.Count(d => d.PowerStripId == s.Id && d.PowerSocket != null);
        var t = new TextBlock { Text = $"⚡ {s.Name}  ·  {used}/{s.Sockets}", FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
        Loc.SetSkip(t, true);
        var b = new Border
        {
            Margin = new Thickness(0, 1, 0, 1), Padding = new Thickness(10, 2, 10, 2), CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1),
            BorderBrush = overlap ? Brushes2.Danger : Brushes2.Warning, Background = (Brush)FindResource("InputBrush"), Cursor = Cursors.Hand,
            ToolTip = Loc.T("Steckdosenleiste – klicken: bearbeiten  ·  Rechtsklick: aus der HE nehmen"), Child = t
        };
        b.MouseLeftButtonUp += (_, _) => EditStrip(s, s.RackId);
        b.MouseRightButtonUp += (_, _) =>
        {
            if (Dlg.Show(Loc.F("„{0}“ aus der HE nehmen? Die Leiste bleibt im Rack (hinten bzw. seitlich montiert).", s.Name), "Rack & Strom",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            s.RackUnit = null;
            App.Db.SavePowerStrip(s);
            Rerender();
        };
        return b;
    }

    // ---- Steckdosenleiste

    private StackPanel StripView(PowerStrip s)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
        var head = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        int used = _deviceList.Count(d => d.PowerStripId == s.Id && d.PowerSocket != null);
        var title = new TextBlock
        {
            Text = $"⚡ {s.Name}  ·  " + Loc.F("{0} von {1} belegt", used, s.Sockets) + (s.RackUnit is int u ? "  ·  " + Loc.F("HE {0}", u) : ""),
            FontSize = 14.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center
        };
        Loc.SetSkip(title, true);
        head.Children.Add(title);
        var links = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        links.Children.Add(IconAction("\uE70F", "Steckdosenleiste bearbeiten", (_, _) => EditStrip(s, s.RackId)));
        links.Children.Add(IconAction("\uE74D", "Steckdosenleiste löschen", (_, _) => DeleteStrip(s)));
        head.Children.Add(links);
        panel.Children.Add(head);
        if (!string.IsNullOrWhiteSpace(s.Notes)) panel.Children.Add(Muted(s.Notes));

        var grid = new UniformGrid { Columns = 2 };
        for (int i = 1; i <= s.Sockets; i++)
        {
            int socket = i;
            var d = _deviceList.FirstOrDefault(x => x.PowerStripId == s.Id && x.PowerSocket == socket);
            var row = new DockPanel();
            row.Children.Add(new TextBlock { Text = socket.ToString(), Width = 26, FontWeight = FontWeights.SemiBold, Foreground = d != null ? Brushes2.Warning : Brushes2.Grey, VerticalAlignment = VerticalAlignment.Center });
            var name = new TextBlock { Text = d?.Name ?? Loc.T("frei"), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
                Foreground = d != null ? (Brush)FindResource("TextBrush") : (Brush)FindResource("TextMutedBrush") };
            Loc.SetSkip(name, true);
            row.Children.Add(name);
            var cell = new Border
            {
                Margin = new Thickness(0, 0, 8, 6), Padding = new Thickness(8, 5, 8, 5), CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1),
                BorderBrush = d != null ? Brushes2.Warning : (Brush)FindResource("CardBorderBrush"), Background = (Brush)FindResource("InputBrush"), Cursor = Cursors.Hand,
                ToolTip = d == null ? Loc.T("Klicken: Gerät einstecken") : Loc.T("Klicken: anderes Gerät einstecken  ·  Rechtsklick: Stecker ziehen"),
                Child = row
            };
            cell.MouseLeftButtonUp += (_, _) => PlugPower(s, socket);
            if (d != null)
                cell.MouseRightButtonUp += (_, _) =>
                {
                    if (Dlg.Show(Loc.F("Stecker von „{0}“ ziehen?", d.Name), "Rack & Strom", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    App.Db.SetPower(d.Id, null, null);
                    Rerender();
                };
            grid.Children.Add(cell);
        }
        panel.Children.Add(grid);
        return panel;
    }

    // ---- Aktionen

    private List<Device> Candidates(Func<Device, int> order) =>
        _deviceList.Where(d => !d.IsWishlist && d.Category != Catalog.EurorackCategory && d.Category != "Software")
                   .OrderBy(order).ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    private void PlaceDevice(Rack rack, int unit)
    {
        var list = Candidates(d => d.Rack19Id == null && (d.ModuleType ?? "").Contains("19") ? 0 : d.Rack19Id == null ? 1 : 2);
        var w = new PickDeviceWindow(list, Loc.F("Gerät in {0}, HE {1} einsetzen", rack.Name, unit)) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true || w.Selected is not { } d) return;
        var hText = TextPrompt.Ask(Window.GetWindow(this), "Höhe im Rack", Loc.F("Wie viele Höheneinheiten belegt „{0}“?", d.Name), Math.Max(1, d.Rack19Height).ToString());
        if (hText == null) return;
        if (!int.TryParse(hText.Trim(), out var h) || h < 1) h = 1;
        if (unit + h - 1 > rack.Units)
        {
            Dlg.Show(Loc.F("Ab HE {0} ist nicht genug Platz für {1} HE.", unit, h), "Rack & Strom", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var blocked = Enumerable.Range(unit, h).Select(u => (u, Occ: UnitOccupantExcept(rack.Id, u, d.Id))).FirstOrDefault(x => x.Occ != null);
        if (blocked.Occ != null)
        {
            Dlg.Show(Loc.F("HE {0} ist schon belegt: {1}", blocked.u, blocked.Occ), "Rack & Strom", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        App.Db.SetRackPlace(d.Id, rack.Id, unit, h);
        Rerender();
    }

    private string UnitOccupantExcept(long rackId, int u, long deviceId)
    {
        var d = _deviceList.FirstOrDefault(x => x.Id != deviceId && x.Rack19Id == rackId && x.Rack19Unit is int a && u >= a && u <= a + Math.Max(1, x.Rack19Height) - 1);
        if (d != null) return d.Name;
        return _stripList.FirstOrDefault(s => s.RackId == rackId && s.RackUnit == u)?.Name;
    }

    private void PlugPower(PowerStrip s, int socket)
    {
        var list = Candidates(d => d.PowerStripId == null ? (d.Rack19Id == s.RackId && s.RackId != null ? 0 : 1) : 2);
        var w = new PickDeviceWindow(list, Loc.F("Gerät an {0}, Steckdose {1}", s.Name, socket)) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true || w.Selected is not { } d) return;
        App.Db.SetPower(d.Id, s.Id, socket);
        Rerender();
    }

    private void EditRack(Rack rack)
    {
        var r = TextPrompt.AskMany(Window.GetWindow(this), rack == null ? "Rack anlegen" : "Rack bearbeiten", new[]
        {
            (Loc.T("Name"), rack?.Name ?? Loc.F("Rack {0}", _rackList.Count + 1)),
            (Loc.T("Höheneinheiten (HE)"), (rack?.Units ?? 12).ToString()),
            (Loc.T("Notiz"), rack?.Notes ?? "")
        });
        if (r == null || r[0].Trim().Length == 0) return;
        if (!int.TryParse(r[1].Trim(), out var units) || units < 1 || units > 60)
        {
            Dlg.Show("Bitte eine Anzahl Höheneinheiten von 1 bis 60 angeben.", "Rack & Strom", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var k = rack ?? new Rack();
        k.Name = r[0].Trim();
        k.Units = units;
        k.Notes = r[2].Trim();
        App.Db.SaveRack(k);
        Rerender();
    }

    private void DeleteRack(Rack rack)
    {
        if (Dlg.Show(Loc.F("Rack „{0}“ löschen? Die Geräte und Steckdosenleisten bleiben erhalten, nur ohne Rack.", rack.Name), "Rack & Strom",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        App.Db.DeleteRack(rack.Id);
        Rerender();
    }

    private sealed record Pick(long? Id, string Text, bool Free = true)
    {
        public override string ToString() => Text;
    }

    /// <summary>Was HE <paramref name="u"/> im Rack belegt (außer der Leiste <paramref name="exceptStrip"/>), sonst null.</summary>
    private string UnitOccupant(long rackId, int u, long exceptStrip = 0)
    {
        var d = _deviceList.FirstOrDefault(x => x.Rack19Id == rackId && x.Rack19Unit is int a && u >= a && u <= a + Math.Max(1, x.Rack19Height) - 1);
        if (d != null) return d.Name;
        return _stripList.FirstOrDefault(s => s.Id != exceptStrip && s.RackId == rackId && s.RackUnit == u)?.Name;
    }

    /// <summary>Steckdosenleiste anlegen oder bearbeiten: Name, Anzahl Steckdosen, Rack und Position (frei wählbar).</summary>
    private void EditStrip(PowerStrip strip, long? rackId, int? presetUnit = null)
    {
        var body = new StackPanel();
        TextBlock Label(string text, bool first = false) => new() { Text = Loc.T(text), FontSize = 14, Margin = new Thickness(0, first ? 0 : 14, 0, 8) };
        var nameBox = new TextBox { Text = strip?.Name ?? Loc.F("Leiste {0}", _stripList.Count + 1), Height = 42, FontSize = 15 };
        var socketBox = new TextBox { Text = (strip?.Sockets ?? 8).ToString(), Height = 42, FontSize = 15, Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        var racks = new List<Pick> { new(null, Loc.T("– ohne Rack –")) };
        racks.AddRange(_rackList.Select(r => new Pick(r.Id, $"{r.Name}  ·  {r.Units} HE")));
        var rackBox = new ComboBox { Height = 40, ItemsSource = racks };
        var posBox = new ComboBox { Height = 40 };
        Loc.SetSkip(rackBox, true);
        Loc.SetSkip(posBox, true);
        var notesBox = new TextBox { Text = strip?.Notes ?? "", Height = 42, FontSize = 15 };
        var error = new TextBlock { Foreground = Brushes2.Warning, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };

        void FillPositions(int? want)
        {
            var list = new List<Pick> { new(null, Loc.T("keine HE – hinten oder seitlich montiert")) };
            if ((rackBox.SelectedItem as Pick)?.Id is long rid && _rackList.FirstOrDefault(r => r.Id == rid) is { } rack)
                for (int u = 1; u <= rack.Units; u++)
                {
                    var occ = UnitOccupant(rid, u, strip?.Id ?? 0);
                    list.Add(new Pick(u, occ == null ? Loc.F("HE {0}  ·  frei", u) : Loc.F("HE {0}  ·  belegt: {1}", u, occ), occ == null));
                }
            posBox.ItemsSource = list;
            posBox.SelectedItem = list.FirstOrDefault(p => p.Id == want) ?? list[0];
        }
        rackBox.SelectedItem = racks.FirstOrDefault(r => r.Id == (strip?.RackId ?? rackId)) ?? racks[0];
        FillPositions(presetUnit ?? strip?.RackUnit);
        rackBox.SelectionChanged += (_, _) => FillPositions(null);

        body.Children.Add(Label("Name", true));
        body.Children.Add(nameBox);
        body.Children.Add(Label("Anzahl Steckdosen"));
        body.Children.Add(socketBox);
        body.Children.Add(Label("Rack"));
        body.Children.Add(rackBox);
        body.Children.Add(Label("Position im Rack"));
        body.Children.Add(posBox);
        body.Children.Add(Label("Notiz"));
        body.Children.Add(notesBox);
        body.Children.Add(error);

        int sockets = 0;
        bool Validate()
        {
            error.Text = "";
            if (nameBox.Text.Trim().Length == 0) { error.Text = Loc.T("Bitte einen Namen angeben."); return false; }
            if (!int.TryParse(socketBox.Text.Trim(), out sockets) || sockets < 1 || sockets > 48)
            { error.Text = Loc.T("Bitte eine Anzahl Steckdosen von 1 bis 48 angeben."); return false; }
            if (posBox.SelectedItem is Pick { Id: not null, Free: false } p)
            { error.Text = Loc.F("{0} ist schon belegt – bitte eine freie HE wählen.", p.Text.Split("  ·  ")[0]); return false; }
            return true;
        }
        if (!TextPrompt.ShowForm(Window.GetWindow(this), strip == null ? "Steckdosenleiste anlegen" : "Steckdosenleiste bearbeiten", body, Validate, nameBox)) return;

        var s = strip ?? new PowerStrip();
        s.Name = nameBox.Text.Trim();
        s.Sockets = sockets;
        s.RackId = (rackBox.SelectedItem as Pick)?.Id;
        s.RackUnit = s.RackId == null ? null : (int?)(posBox.SelectedItem as Pick)?.Id;
        s.Notes = notesBox.Text.Trim();
        App.Db.SavePowerStrip(s);
        Rerender();
    }

    /// <summary>Klick auf eine freie HE: Gerät einsetzen, neue Leiste anlegen oder eine vorhandene Leiste hierher setzen.</summary>
    private void FreeUnitMenu(FrameworkElement anchor, Rack rack, int unit)
    {
        var menu = new ContextMenu { PlacementTarget = anchor };
        MenuItem Item(string text, Action a)
        {
            var mi = new MenuItem { Header = text };
            mi.Click += (_, _) => a();
            return mi;
        }
        menu.Items.Add(Item(Loc.T("Gerät einsetzen …"), () => PlaceDevice(rack, unit)));
        menu.Items.Add(Item(Loc.T("Neue Steckdosenleiste hier …"), () => EditStrip(null, rack.Id, unit)));
        var others = _stripList.Where(s => !(s.RackId == rack.Id && s.RackUnit == unit)).ToList();
        if (others.Count > 0)
        {
            var move = new MenuItem { Header = Loc.T("Steckdosenleiste hierher setzen") };
            foreach (var s in others)
            {
                var where = s.RackId is long rid && _rackList.FirstOrDefault(r => r.Id == rid) is { } r
                    ? $"{r.Name}{(s.RackUnit is int u ? ", " + Loc.F("HE {0}", u) : "")}" : Loc.T("ohne Rack");
                var mi = new MenuItem { Header = $"{s.Name}  ({where})" };
                Loc.SetSkip(mi, true);
                mi.Click += (_, _) => { s.RackId = rack.Id; s.RackUnit = unit; App.Db.SavePowerStrip(s); Rerender(); };
                move.Items.Add(mi);
            }
            menu.Items.Add(move);
        }
        menu.IsOpen = true;
    }

    private void DeleteStrip(PowerStrip s)
    {
        if (Dlg.Show(Loc.F("Steckdosenleiste „{0}“ löschen? Die Zuordnung der Geräte zu ihren Steckdosen entfällt.", s.Name), "Rack & Strom",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        App.Db.DeletePowerStrip(s.Id);
        Rerender();
    }
}
