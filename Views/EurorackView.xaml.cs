using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Ein Gehäuse (oder das virtuelle Rack „Nicht eingebaut“) mit seinen Reihen.</summary>
public class RackCase
{
    public string Name { get; set; } = "";
    /// <summary>Wert für devices.case_name („“ = nicht eingebaut).</summary>
    public string CaseKey { get; set; } = "";
    public bool IsVirtual { get; set; }
    public int HpPerRow { get; set; }
    public int RowCount { get; set; }
    public List<List<Device>> Rows { get; } = new();
    public IEnumerable<Device> Modules => Rows.SelectMany(r => r);
    public int Capacity => HpPerRow > 0 ? HpPerRow : EurorackLayout.DefaultHp;
}

/// <summary>Gehäusegrößen und automatische Verteilung der Module auf Reihen.</summary>
public static class EurorackLayout
{
    public const double PxPerHp = 9.0;
    public const int DefaultHp = 84;
    public const string VirtualName = "Nicht eingebaut";

    public static int Hp(Device m) => m.Hp is > 0 ? m.Hp.Value : 8;

    /// <summary>Reihen und HP je Reihe: aus den technischen Daten des Gehäuses („2x 140 HP“, „84 HP“), sonst bekannte Modelle.</summary>
    public static (int Rows, int HpPerRow) CaseSize(string caseName, List<Device> all)
    {
        if (string.IsNullOrWhiteSpace(caseName)) return (0, 0);
        var caseDev = all.FirstOrDefault(d => string.Equals(d.Name, caseName, StringComparison.OrdinalIgnoreCase)
                                              && !d.Category.Equals(Catalog.EurorackCategory, StringComparison.OrdinalIgnoreCase));
        if (caseDev != null)
        {
            var specs = App.Db.GetDetails(caseDev.Id)?.Specs ?? new List<SpecEntry>();
            foreach (var sp in specs)
            {
                var m = Regex.Match(sp.Key + " " + sp.Value, @"(\d+)\s*[x×]\s*(\d+)\s*(HP|TE)", RegexOptions.IgnoreCase);
                if (m.Success) return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
            }
            foreach (var sp in specs)
            {
                var m = Regex.Match(sp.Key + " " + sp.Value, @"(\d{2,3})\s*(HP|TE)\b", RegexOptions.IgnoreCase);
                if (m.Success) return (1, int.Parse(m.Groups[1].Value));
            }
        }
        var n = caseName.ToLowerInvariant();
        if (n.Contains("eurorack go")) return (2, 140);   // Behringer Eurorack Go: 2 Reihen à 140 HP
        if (n.Contains("eurorack rack")) return (1, 84);  // Behringer Eurorack Rack: 19", 84 HP
        return (0, 0);
    }

    /// <summary>Gespeicherte Plätze übernehmen; Module ohne Platz werden der Reihe nach angehängt.</summary>
    public static void Arrange(RackCase rc, List<Device> modules)
    {
        foreach (var m in modules.Where(m => m.RackRow.HasValue).OrderBy(m => m.RackRow).ThenBy(m => m.RackPos ?? 0).ThenBy(m => m.CreatedAt))
        {
            while (rc.Rows.Count <= m.RackRow.Value) rc.Rows.Add(new List<Device>());
            rc.Rows[m.RackRow.Value].Add(m);
        }
        rc.Rows.RemoveAll(r => r.Count == 0);
        foreach (var m in modules.Where(m => !m.RackRow.HasValue).OrderBy(m => m.CreatedAt))
        {
            var last = rc.Rows.LastOrDefault();
            if (last == null || last.Sum(Hp) + Hp(m) > rc.Capacity) { last = new List<Device>(); rc.Rows.Add(last); }
            last.Add(m);
        }
        // leere Reihen des Gehäuses anzeigen, damit man dorthin ziehen kann; das virtuelle Rack bekommt immer eine freie Reihe
        int want = rc.IsVirtual ? rc.Rows.Count + 1 : Math.Max(rc.RowCount, 1);
        while (rc.Rows.Count < want) rc.Rows.Add(new List<Device>());
    }
}

public partial class EurorackView : UserControl
{
    private List<RackCase> _cases = new();
    private Point _dragStart;
    private Device _dragDevice;
    private const string DragFormat = "FUStudioInventar.EurorackModule";

    public EurorackView()
    {
        InitializeComponent();
        Load();
    }

    private T Res<T>(string key) where T : class => (T)FindResource(key);

    // ------------------------------------------------------------ Laden & Aufbau

    private void Load()
    {
        Stats.Update(App.Db.GetStats(), 3);
        var all = App.Db.GetDevices();
        var modules = all.Where(d => d.Category == Catalog.EurorackCategory && !d.IsWishlist && d.Status != Catalog.StatusSold).ToList();

        // Gehäuse: alle, in denen Module stecken, plus erfasste Gehäuse (auch leer)
        var caseNames = modules.Select(m => m.CaseName ?? "").Where(n => n.Length > 0)
            .Concat(all.Where(d => d.Category.StartsWith("Eurorack-Geh", StringComparison.OrdinalIgnoreCase) && !d.IsWishlist && d.Status != Catalog.StatusSold)
                       .Select(d => d.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();

        _cases = new List<RackCase>();
        foreach (var name in caseNames)
        {
            var (rows, hp) = EurorackLayout.CaseSize(name, all);
            var rc = new RackCase { Name = name, CaseKey = name, HpPerRow = hp, RowCount = rows };
            EurorackLayout.Arrange(rc, modules.Where(m => string.Equals(m.CaseName, name, StringComparison.OrdinalIgnoreCase)).ToList());
            _cases.Add(rc);
        }
        var virt = new RackCase { Name = EurorackLayout.VirtualName, CaseKey = "", IsVirtual = true, HpPerRow = EurorackLayout.DefaultHp };
        EurorackLayout.Arrange(virt, modules.Where(m => string.IsNullOrWhiteSpace(m.CaseName)).ToList());
        _cases.Add(virt);

        Groups.Children.Clear();
        foreach (var rc in _cases) Groups.Children.Add(BuildCase(rc));
        EmptyHint.Visibility = modules.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private UIElement BuildCase(RackCase rc)
    {
        var card = new Border { Style = Res<Style>("Card"), Margin = new Thickness(0, 16, 0, 0), Padding = new Thickness(20, 16, 20, 18) };
        var stack = new StackPanel();
        card.Child = stack;

        var head = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        var title = new StackPanel { Orientation = Orientation.Horizontal };
        title.Children.Add(new TextBlock { Style = Res<Style>("Icon"), Text = rc.IsVirtual ? "" : "", FontSize = 22, Margin = new Thickness(0, 0, 14, 0) });
        ((TextBlock)title.Children[0]).SetResourceReference(TextBlock.ForegroundProperty, "AccentSoftBrush");
        title.Children.Add(new TextBlock { Style = Res<Style>("H2"), Text = rc.Name });
        if (rc.IsVirtual)
            title.Children.Add(new TextBlock { Style = Res<Style>("Muted"), FontSize = 13.5, Text = "  ·  virtuelles Rack für Module, die gerade nicht im Gehäuse stecken", VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(title);
        int used = rc.Modules.Sum(EurorackLayout.Hp);
        double value = rc.Modules.Sum(m => m.Price ?? 0);
        int count = rc.Modules.Count();
        var cap = !rc.IsVirtual && rc.HpPerRow > 0 && rc.RowCount > 0 ? $"{used} von {rc.HpPerRow * rc.RowCount} HP" : $"{used} HP";
        head.Children.Add(new TextBlock
        {
            Text = $"{count} {(count == 1 ? "Modul" : "Module")}  ·  {cap}  ·  {Fmt.Price(value)}", Style = Res<Style>("Muted"), FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center
        });
        stack.Children.Add(head);

        var rows = new StackPanel { Width = Math.Max(rc.Capacity, rc.Rows.Max(r => r.Sum(EurorackLayout.Hp))) * EurorackLayout.PxPerHp };
        for (int i = 0; i < rc.Rows.Count; i++) rows.Children.Add(BuildRow(rc, i));
        var rack = new Border
        {
            CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(10, 8, 10, 2), Child = rows,
            Background = new SolidColorBrush(rc.IsVirtual ? Color.FromRgb(0x10, 0x16, 0x19) : Color.FromRgb(0x07, 0x0D, 0x10)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x1A, 0x2A, 0x30))
        };
        if (rc.IsVirtual) rack.BorderThickness = new Thickness(1.5);
        stack.Children.Add(new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, Child = rack });

        string hint = "";
        if (!rc.IsVirtual && rc.HpPerRow > 0 && rc.RowCount > 0 && rc.Rows.Count > rc.RowCount)
            hint = $"Mehr Reihen als das Gehäuse hat ({rc.RowCount}) – bitte Module umsortieren oder nach „Nicht eingebaut“ ziehen.";
        else if (!rc.IsVirtual && rc.HpPerRow == 0)
            hint = "Gehäusebreite unbekannt – angezeigt in Reihen à 84 HP. Tipp: beim Gehäuse unter Technische Daten z. B. „Breite: 2x 140 HP“ eintragen.";
        if (hint.Length > 0)
            stack.Children.Add(new TextBlock { Text = hint, Style = Res<Style>("Muted"), FontSize = 12.5, Margin = new Thickness(2, 10, 0, 0), TextWrapping = TextWrapping.Wrap });
        return card;
    }

    private UIElement BuildRow(RackCase rc, int index)
    {
        var mods = rc.Rows[index];
        var line = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent };
        foreach (var m in mods) line.Children.Add(BuildTile(m));
        int free = rc.Capacity - mods.Sum(EurorackLayout.Hp);
        if (free > 0)
        {
            var filler = new Border
            {
                Width = free * EurorackLayout.PxPerHp, Height = 190, VerticalAlignment = VerticalAlignment.Top, CornerRadius = new CornerRadius(3),
                BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromRgb(0x1A, 0x2A, 0x30)),
                Child = new TextBlock
                {
                    Text = free >= 4 ? $"frei\n{free} HP" : "", Foreground = new SolidColorBrush(Color.FromRgb(0x8E, 0xA4, 0xAB)), FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center
                }
            };
            line.Children.Add(filler);
        }
        var frame = new Border
        {
            Child = line, Margin = new Thickness(0, 0, 0, 6), Padding = new Thickness(0, 0, 0, 22), AllowDrop = true, CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1), BorderBrush = Brushes.Transparent, Background = Brushes.Transparent, Tag = (rc, index)
        };
        frame.DragOver += Row_DragOver;
        frame.DragLeave += (s, _) => ((Border)s).BorderBrush = Brushes.Transparent;
        frame.Drop += Row_Drop;
        return frame;
    }

    private UIElement BuildTile(Device m)
    {
        var face = new Border
        {
            CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(Color.FromRgb(0xC9, 0xCE, 0xD0)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x8E, 0x98, 0x9C)), BorderThickness = new Thickness(1), Height = 190, ClipToBounds = true
        };
        var g = new Grid();
        var img = string.IsNullOrEmpty(m.PrimaryImage) ? null : ImageLoader.Load(m.PrimaryImage, 300);
        if (img != null) g.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill });
        else g.Children.Add(new TextBlock
        {
            Text = m.Name, Foreground = new SolidColorBrush(Color.FromRgb(0x2A, 0x32, 0x36)), FontSize = 10.5, FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(3, 8, 3, 8), VerticalAlignment = VerticalAlignment.Top
        });
        face.Child = g;
        var content = new StackPanel { Margin = new Thickness(1, 0, 1, 0) };
        content.Children.Add(face);
        content.Children.Add(new TextBlock
        {
            Text = m.HpText, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x8E, 0x98, 0x9C)),
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 5, 0, 0)
        });
        var b = new Button { Style = Res<Style>("RowButton"), Width = EurorackLayout.Hp(m) * EurorackLayout.PxPerHp, Padding = new Thickness(0), Content = content, Tag = m, ToolTip = m.Name, VerticalAlignment = VerticalAlignment.Top };
        b.Click += (_, _) => MainWindow.Instance.OpenDevice(m.Id);
        b.PreviewMouseLeftButtonDown += (s, e) => { _dragStart = e.GetPosition(this); _dragDevice = m; };
        b.PreviewMouseMove += Tile_MouseMove;
        return b;
    }

    // ------------------------------------------------------------ Ziehen & Ablegen

    private void Tile_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragDevice == null || sender is not Button b || b.Tag != _dragDevice) return;
        var p = e.GetPosition(this);
        if (Math.Abs(p.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(p.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        var dev = _dragDevice;
        _dragDevice = null;
        b.Opacity = 0.45;
        try { DragDrop.DoDragDrop(b, new DataObject(DragFormat, dev), DragDropEffects.Move); }
        finally { b.Opacity = 1; }
        e.Handled = true;
    }

    private void Row_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DragFormat) ? DragDropEffects.Move : DragDropEffects.None;
        if (sender is Border frame && e.Effects == DragDropEffects.Move) frame.BorderBrush = Res<Brush>("AccentBrush");
        e.Handled = true;
    }

    private void Row_Drop(object sender, DragEventArgs e)
    {
        if (sender is not Border frame) return;
        frame.BorderBrush = Brushes.Transparent;
        if (e.Data.GetData(DragFormat) is not Device dev || frame.Tag is not ValueTuple<RackCase, int> target) return;
        var (rc, rowIndex) = target;
        var line = (StackPanel)frame.Child;

        // Einfügeposition: vor dem ersten Modul, dessen Mitte rechts vom Mauszeiger liegt
        double x = e.GetPosition(line).X, acc = 0;
        int insert = 0;
        foreach (var m in rc.Rows[rowIndex])
        {
            double w = EurorackLayout.Hp(m) * EurorackLayout.PxPerHp;
            if (acc + w / 2 > x) break;
            acc += w;
            insert++;
        }

        // Quelle finden
        var source = _cases.First(c => c.Modules.Any(m => m.Id == dev.Id));
        int srcRow = source.Rows.FindIndex(r => r.Any(m => m.Id == dev.Id));
        int srcPos = source.Rows[srcRow].FindIndex(m => m.Id == dev.Id);
        var moving = source.Rows[srcRow][srcPos];
        if (source == rc && srcRow == rowIndex && (insert == srcPos || insert == srcPos + 1)) return;   // keine Änderung

        // Platz prüfen (nicht beim virtuellen Rack)
        if (!rc.IsVirtual && !(source == rc && srcRow == rowIndex))
        {
            int free = rc.Capacity - rc.Rows[rowIndex].Sum(EurorackLayout.Hp);
            if (EurorackLayout.Hp(moving) > free)
            {
                Dlg.Show(Window.GetWindow(this),
                    $"„{moving.Name}“ braucht {EurorackLayout.Hp(moving)} HP – in dieser Reihe sind nur noch {Math.Max(0, free)} HP frei.\n\n" +
                    "Tipp: Platz schaffen, indem du ein anderes Modul nach „Nicht eingebaut“ oder in eine andere Reihe ziehst.",
                    "Passt nicht", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
        }

        source.Rows[srcRow].RemoveAt(srcPos);
        if (source == rc && srcRow == rowIndex && srcPos < insert) insert--;
        rc.Rows[rowIndex].Insert(Math.Min(insert, rc.Rows[rowIndex].Count), moving);

        // Plätze der betroffenen Gehäuse speichern (leere Reihen werden dabei übersprungen)
        var items = new List<(long, string, int, int)>();
        foreach (var c in new[] { source, rc }.Distinct())
        {
            int r = 0;
            foreach (var row in c.Rows)
            {
                if (row.Count == 0 && c.IsVirtual) continue;
                for (int p = 0; p < row.Count; p++) items.Add((row[p].Id, c.CaseKey, r, p));
                r++;
            }
        }
        App.Db.SaveRackLayout(items);
        Load();
    }

    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        if (_cases.All(c => !c.Modules.Any())) { Toast.Show("Noch keine Eurorack-Module erfasst."); return; }
        PdfExporter.ExportEurorack(_cases.Select(c => (c.Name, c.IsVirtual, c.Capacity, c.Rows)).ToList());
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        var w = new EditDeviceWindow(null, Catalog.StatusInventory, Catalog.EurorackCategory) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        if (w.StartLookup && w.SavedId > 0) MainWindow.Instance.OpenDevice(w.SavedId, true);
        else Load();
    }
}
