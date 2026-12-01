using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Software-Übersicht: DAW, Plugins, Libraries, Editoren mit Lizenzen, Abos und Installationen.</summary>
public partial class SoftwareView : UserControl
{
    private const string AllTypes = "Alle Typen";
    private const string AllStatus = "Alle Status";
    private const string AllPcs = "Alle Rechner";

    private List<Software> _all = new();
    private List<Software> _shown = new();

    /// <summary>Die angezeigte Software-Liste (mit Filter) als PDF – ohne Lizenzschlüssel.</summary>
    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        if (_shown.Count == 0) { Toast.Show("Keine Software in der Liste."); return; }
        PdfExporter.ExportSoftwareList(_shown);
    }
    private bool _ready;

    public SoftwareView()
    {
        InitializeComponent();
        TypeFilter.ItemsSource = new[] { AllTypes }.Concat(SoftwareCatalog.Types).ToList();
        StatusFilter.ItemsSource = new[] { AllStatus }.Concat(SoftwareCatalog.Statuses).ToList();
        PcFilter.ItemsSource = new[] { AllPcs }.Concat(SoftwareCatalog.Computers).ToList();
        TypeFilter.SelectedIndex = StatusFilter.SelectedIndex = PcFilter.SelectedIndex = 0;
        _ready = true;
        Loaded += (_, _) => Load();
    }

    private void Load()
    {
        _all = App.Db.GetSoftware();
        var active = _all.Where(s => s.Status != "Verkauft").ToList();

        KpiCount.Text = active.Count.ToString(CultureInfo.InvariantCulture);
        int plugins = active.Count(s => s.Type.StartsWith("Plugin"));
        KpiCountLabel.Text = active.Count == 0 ? "Programme & Plugins" : $"Programme & Plugins ({plugins} Plugins)";
        KpiValue.Text = Fmt.Price(active.Sum(s => s.Price ?? 0));
        var abos = active.Where(s => s.IsSubscription && s.Status != "Abgelaufen").ToList();
        KpiAbo.Text = Fmt.Price(abos.Sum(s => s.SubscriptionCostYear ?? 0));
        KpiAboLabel.Text = abos.Count == 0 ? "Abo-Kosten pro Jahr" : $"Abo-Kosten pro Jahr ({abos.Count} Abos)";
        KpiUnreg.Text = active.Count(s => s.IsUnregistered).ToString(CultureInfo.InvariantCulture);

        BuildNotices(active);
        ApplyFilter();
    }

    // ------------------------------------------------------------ Hinweise

    /// <summary>Abos mit nahender Verlängerung / Kündigungsfrist (60 Tage) und unregistrierte Lizenzen.</summary>
    public static List<(Software Sw, string Text, Brush Brush)> Notices(IEnumerable<Software> list)
    {
        var res = new List<(Software, string, Brush)>();
        var today = DateTime.Today;
        foreach (var s in list.Where(s => s.Status != "Verkauft"))
        {
            if (s.IsSubscription && s.RenewalDate is DateTime r)
            {
                int days = (r.Date - today).Days;
                var cancel = s.CancelBy;
                if (days < 0)
                    res.Add((s, $"Abo abgelaufen am {Fmt.Date(r)} – verlängern oder Status anpassen", Brushes2.Danger));
                else if (days <= 60)
                {
                    var c = s.CancelNoticeDays is > 0 && cancel.HasValue
                        ? (cancel.Value.Date < today ? "  ·  Kündigungsfrist bereits verstrichen" : $"  ·  kündigen bis {Fmt.Date(cancel)}")
                        : "";
                    var cost = s.SubscriptionCostYear is > 0 ? $" ({Fmt.Price(s.SubscriptionCostYear)})" : "";
                    res.Add((s, $"Abo verlängert sich am {Fmt.Date(r)}{cost} – in {days} Tagen{c}", days <= 14 ? Brushes2.Danger : Brushes2.Warning));
                }
            }
            if (s.IsUnregistered)
                res.Add((s, "noch nicht registriert / freigeschaltet", Brushes2.Warning));
            if (Fmt.FlexDateEnd(s.FreeUpdatesUntil) is DateTime fu && fu >= today && (fu - today).Days <= 30)
                res.Add((s, $"kostenlose Updates nur noch bis {Fmt.Date(fu)}", Brushes2.Info));
        }
        return res;
    }

    private void BuildNotices(List<Software> active)
    {
        var notes = Notices(active);
        NoticeList.Children.Clear();
        NoticePanel.Visibility = notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var (sw, text, brush) in notes)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(29, 3, 0, 3) };
            row.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = brush, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
            var name = new Button { Style = Res<Style>("LinkButton"), Content = sw.Name, FontWeight = FontWeights.SemiBold, FontSize = 14, Foreground = Res<Brush>("TextBrush"), VerticalAlignment = VerticalAlignment.Center };
            name.Click += (_, _) => Edit(sw.Id);
            row.Children.Add(name);
            row.Children.Add(new TextBlock { Text = "  –  " + text, Style = Res<Style>("Muted"), FontSize = 14, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
            NoticeList.Children.Add(row);
        }
    }

    // ------------------------------------------------------------ Liste

    private void EmptyReset_Click(object sender, RoutedEventArgs e)
    {
        _ready = false;
        SearchBox.Text = "";
        TypeFilter.SelectedIndex = 0;
        StatusFilter.SelectedIndex = 0;
        PcFilter.SelectedIndex = 0;
        _ready = true;
        ApplyFilter();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        if (_ready && IsLoaded) ApplyFilter();
    }

    private void ApplyFilter()
    {
        var q = (SearchBox.Text ?? "").Trim();
        var type = TypeFilter.SelectedItem as string;
        var status = StatusFilter.SelectedItem as string;
        var pc = PcFilter.SelectedItem as string;

        IEnumerable<Software> list = _all;
        if (!string.IsNullOrEmpty(q))
            list = list.Where(s => Has(s.Name, q) || Has(s.Manufacturer, q) || Has(s.Category, q) || Has(s.LicenseManager, q) || Has(s.DeviceName, q) || Has(s.Type, q));
        if (type != null && type != AllTypes) list = list.Where(s => s.Type == type);
        if (status != null && status != AllStatus) list = list.Where(s => s.Status == status);
        else list = list.Where(s => s.Status != "Verkauft" || !string.IsNullOrEmpty(q));
        if (pc != null && pc != AllPcs) list = list.Where(s => InstalledList(s).Contains(pc, StringComparer.OrdinalIgnoreCase));

        var items = list.ToList();
        _shown = items;
        bool filtered = items.Count != _all.Count;
        ListTitle.Text = $"Software ({items.Count}{(filtered ? $" von {_all.Count}" : "")})";
        EmptyHint.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = _all.Count == 0
            ? "Noch keine Software erfasst. Mit „Neue Software“ legst du DAW, Plugins, Libraries oder Editoren an."
            : "Keine Software passt zu den Filtern.";
        EmptyReset.Visibility = _all.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        ListPanel.Children.Clear();
        // nach Typ gruppiert, in Katalog-Reihenfolge
        foreach (var grp in items.GroupBy(s => s.Type).OrderBy(g => Array.IndexOf(SoftwareCatalog.Types, g.Key) is var i && i < 0 ? 99 : i))
        {
            ListPanel.Children.Add(new TextBlock
            {
                Text = $"{grp.Key}  ({grp.Count()})",
                Style = Res<Style>("Muted"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(6, ListPanel.Children.Count == 0 ? 0 : 14, 0, 8)
            });
            var card = new Border { Style = Res<Style>("Card"), Padding = new Thickness(0, 4, 0, 4) };
            var sp = new StackPanel();
            card.Child = sp;
            bool first = true;
            foreach (var s in grp.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                if (!first) sp.Children.Add(new Border { Height = 1, Background = Res<Brush>("DividerBrush"), Margin = new Thickness(18, 0, 18, 0), Opacity = 0.6 });
                sp.Children.Add(BuildRow(s));
                first = false;
            }
            ListPanel.Children.Add(card);
        }
    }

    internal static IEnumerable<string> InstalledList(Software s) =>
        (s.InstalledOn ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool Has(string v, string q) => !string.IsNullOrEmpty(v) && v.Contains(q, StringComparison.CurrentCultureIgnoreCase);

    private T Res<T>(string key) where T : class => (T)FindResource(key);

    private UIElement BuildRow(Software s)
    {
        var row = new Border { Background = Brushes.Transparent, Padding = new Thickness(18, 12, 18, 12), Cursor = Cursors.Hand, ToolTip = "Bearbeiten" };
        row.MouseEnter += (_, _) => row.Background = Res<Brush>("ItemHoverBrush");
        row.MouseLeave += (_, _) => row.Background = Brushes.Transparent;
        row.MouseLeftButtonUp += (_, _) => Edit(s.Id);

        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Child = g;

        g.Children.Add(new TextBlock { Style = Res<Style>("Icon"), Text = s.TypeGlyph, FontSize = 22, Foreground = Res<Brush>("AccentSoftBrush"), VerticalAlignment = VerticalAlignment.Center });

        // Name + Untertitel
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        left.Children.Add(new TextBlock { Text = s.Name, FontSize = 16, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        var sub = s.Subtitle;
        if (!string.IsNullOrWhiteSpace(s.Category)) sub = string.IsNullOrEmpty(sub) ? s.Category : sub + "  ·  " + s.Category;
        left.Children.Add(new TextBlock { Text = sub, Style = Res<Style>("Muted"), FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
        if (!string.IsNullOrWhiteSpace(s.DeviceName))
        {
            var dev = new Button { Style = Res<Style>("LinkButton"), Content = "↳ " + s.DeviceName, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "Zugehöriges Gerät öffnen", Margin = new Thickness(0, 2, 0, 0) };
            long devId = s.DeviceId ?? 0;
            dev.Click += (_, e) => { e.Handled = true; MainWindow.Instance?.OpenDevice(devId); };
            dev.MouseLeftButtonUp += (_, e) => e.Handled = true;
            left.Children.Add(dev);
        }
        Grid.SetColumn(left, 1);
        g.Children.Add(left);

        // Lizenz + Installation
        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        mid.Children.Add(new TextBlock { Text = s.LicenseText, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis });
        var inst = s.IsSubscription && !string.IsNullOrEmpty(s.RenewalText) ? s.RenewalText : "Installiert: " + s.InstalledText;
        mid.Children.Add(new TextBlock { Text = inst, Style = Res<Style>("Muted"), FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
        Grid.SetColumn(mid, 2);
        g.Children.Add(mid);

        // Status + Preis
        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 12, 0) };
        var pill = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 2, 10, 3), HorizontalAlignment = HorizontalAlignment.Right, BorderBrush = s.StatusBrush, BorderThickness = new Thickness(1) };
        pill.Child = new TextBlock { Text = s.Status, FontSize = 12, Foreground = s.StatusBrush };
        right.Children.Add(pill);
        right.Children.Add(new TextBlock { Text = s.PriceText, Style = Res<Style>("Muted"), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 4, 0, 0) });
        Grid.SetColumn(right, 3);
        g.Children.Add(right);

        // Schnellaktionen
        var acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (s.Installers.Count > 0)
        {
            var installers = s.Installers.OrderBy(i => InstallerPlatforms.Order(i.Platform)).ToList();
            var tip = Loc.T("Installer im Explorer zeigen") + "\n" + string.Join("\n", installers.Select(i => Loc.T(i.Label) + ": " + i.FileName));
            var b = new Button { Style = Res<Style>("IconButton"), Content = "", ToolTip = tip };
            void Show(SoftwareInstaller i)
            {
                if (File.Exists(i.Path)) Shell.ShowInExplorer(i.Path);
                else Dlg.Show("Der Installer wurde nicht gefunden:\n" + i.Path, "Software", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            b.Click += (_, e) =>
            {
                e.Handled = true;
                if (installers.Count == 1) { Show(installers[0]); return; }
                var cm = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
                foreach (var i in installers)
                {
                    var mi = new MenuItem { Header = Loc.T(i.Label) + "  ·  " + i.FileName };
                    var inst = i;
                    mi.Click += (_, _) => Show(inst);
                    cm.Items.Add(mi);
                }
                cm.IsOpen = true;
            };
            b.MouseLeftButtonUp += (_, e) => e.Handled = true;
            acts.Children.Add(b);
        }
        if (!string.IsNullOrWhiteSpace(s.DownloadUrl))
        {
            var b = new Button { Style = Res<Style>("IconButton"), Content = "", ToolTip = "Download-Seite öffnen\n" + s.DownloadUrl, Margin = new Thickness(4, 0, 0, 0) };
            b.Click += (_, e) => { e.Handled = true; Shell.Open(s.DownloadUrl); };
            b.MouseLeftButtonUp += (_, e) => e.Handled = true;
            acts.Children.Add(b);
        }
        Grid.SetColumn(acts, 4);
        g.Children.Add(acts);
        return row;
    }

    // ------------------------------------------------------------ Aktionen

    private void Edit(long id)
    {
        var w = new SoftwareEditWindow(id) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Load();
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        var w = new SoftwareEditWindow(0) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Load();
    }

    private void Checklist_Click(object sender, RoutedEventArgs e)
    {
        // Rechner wählen: über das Kontextmenü des Buttons
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var pc in new[] { "" }.Concat(SoftwareCatalog.Computers))
        {
            var label = pc == "" ? "Alle Software" : "Nur " + pc;
            int n = pc == "" ? _all.Count(s => s.Status is not ("Verkauft" or "Abgelaufen"))
                             : _all.Count(s => s.Status is not ("Verkauft" or "Abgelaufen") && InstalledList(s).Contains(pc, StringComparer.OrdinalIgnoreCase));
            var mi = new MenuItem { Header = $"{label} ({n})", IsEnabled = n > 0 };
            var target = pc;
            mi.Click += (_, _) =>
            {
                try { PdfExporter.ExportSoftwareChecklist(_all, target); }
                catch (Exception ex) { Dlg.Show("Die Checkliste konnte nicht erstellt werden:\n" + ex.Message, "Software", MessageBoxButton.OK, MessageBoxImage.Warning); }
            };
            menu.Items.Add(mi);
        }
        menu.IsOpen = true;
    }
}
