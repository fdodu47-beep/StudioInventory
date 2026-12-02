using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Helpers;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Datenqualität prüfen (ab 1.28.0): Bericht mit Geräten ohne Seriennummer, Beleg, Bild oder Kaufdaten, fehlenden
/// Dateien und möglichen doppelten Einträgen. Das Fenster bleibt offen, während im Hauptfenster korrigiert wird;
/// „Neu prüfen“ aktualisiert die Liste.
/// </summary>
public class DataQualityWindow : Window
{
    private static DataQualityWindow _instance;

    private readonly WrapPanel _chips = new() { Margin = new Thickness(0, 0, 0, 10) };
    private readonly StackPanel _list = new();
    private readonly CheckBox _showIgnored;
    private readonly TextBlock _summary;
    private List<QualityIssue> _issues = new();
    private string _filter; // null = alle Prüfungen

    public static void Open()
    {
        if (_instance != null)
        {
            if (_instance.WindowState == WindowState.Minimized) _instance.WindowState = WindowState.Normal;
            _instance.Refresh();
            _instance.Activate();
            return;
        }
        _instance = new DataQualityWindow();
        _instance.Show();
    }

    public static void CloseIfOpen() { try { _instance?.Close(); } catch { } }

    private Brush R(string key) => (Brush)Application.Current.FindResource(key);
    private Style St(string key) => (Style)Application.Current.FindResource(key);

    private DataQualityWindow()
    {
        var app = Application.Current;
        Title = Loc.T("Datenqualität prüfen");
        Background = R("BgBrush");
        Foreground = R("TextBrush");
        FontFamily = (FontFamily)app.FindResource("UiFont");
        UseLayoutRounding = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        MinWidth = 720; MinHeight = 480;
        var wa = SystemParameters.WorkArea;
        Width = Math.Min(1040, wa.Width * 0.75);
        Height = Math.Min(860, wa.Height * 0.88);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        try { Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/app.ico")); } catch { }
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 56, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false
        });

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Kopf
        var head = new Grid { Height = 56, Background = R("SidebarBrush") };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ht = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        ht.Children.Add(new Border { Width = 4, Height = 24, CornerRadius = new CornerRadius(2), Background = R("AccentBarBrush"), Margin = new Thickness(0, 0, 16, 0) });
        ht.Children.Add(new TextBlock { Text = Loc.T("Datenqualität prüfen"), FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(ht);
        var caps = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        var min = new Button { Style = St("CaptionButton"), Content = "", ToolTip = Loc.T("Minimieren") };
        min.Click += (_, _) => WindowState = WindowState.Minimized;
        var close = new Button { Style = St("CloseCaptionButton"), Content = "", ToolTip = Loc.T("Schließen") };
        close.Click += (_, _) => Close();
        caps.Children.Add(min); caps.Children.Add(close);
        Grid.SetColumn(caps, 1);
        head.Children.Add(caps);
        grid.Children.Add(head);

        // Inhalt
        var body = new Grid { Margin = new Thickness(30, 18, 30, 12) };
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _summary = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 0, 0, 12), Foreground = R("TextMutedBrush") };
        body.Children.Add(_summary);
        Grid.SetRow(_chips, 1);
        body.Children.Add(_chips);
        var card = new Border { Style = St("Card"), Padding = new Thickness(18, 8, 18, 8) };
        card.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _list };
        Grid.SetRow(card, 2);
        body.Children.Add(card);
        Grid.SetRow(body, 1);
        grid.Children.Add(body);

        // Fuß
        var foot = new Border { Background = R("SidebarBrush"), BorderBrush = R("DividerBrush"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(30, 12, 30, 12) };
        var fg = new Grid();
        fg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _showIgnored = new CheckBox { Content = Loc.T("Ausgeblendete Hinweise zeigen"), VerticalAlignment = VerticalAlignment.Center };
        _showIgnored.Checked += (_, _) => Render();
        _showIgnored.Unchecked += (_, _) => Render();
        fg.Children.Add(_showIgnored);
        var btns = new StackPanel { Orientation = Orientation.Horizontal };
        var pdf = new Button { Style = St("SecondaryButton"), Tag = "", Content = Loc.T("PDF / Drucken") };
        pdf.Click += (_, _) => PdfExporter.ExportDataQuality(_issues.Where(i => !i.Ignored).ToList());
        var again = new Button { Style = St("SecondaryButton"), Tag = "", Content = Loc.T("Neu prüfen"), Margin = new Thickness(12, 0, 0, 0) };
        again.Click += (_, _) => Refresh();
        var ok = new Button { Style = St("PrimaryButton"), Content = Loc.T("Schließen"), Margin = new Thickness(12, 0, 0, 0), IsCancel = true };
        ok.Click += (_, _) => Close();
        btns.Children.Add(pdf); btns.Children.Add(again); btns.Children.Add(ok);
        Grid.SetColumn(btns, 1);
        fg.Children.Add(btns);
        foot.Child = fg;
        Grid.SetRow(foot, 2);
        grid.Children.Add(foot);

        Content = new Border { BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1), Child = grid };
        StateChanged += (_, _) => ((Border)Content).Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Activated += (_, _) => { if (_dirty) { _dirty = false; Refresh(); } };
        Deactivated += (_, _) => _dirty = true;
        Closed += (_, _) => { if (_instance == this) _instance = null; };
        Refresh();
    }

    private bool _dirty;

    private void Refresh()
    {
        try { _issues = DataQuality.Run(); }
        catch (Exception ex) { _issues = new List<QualityIssue>(); _summary.Text = Loc.F("Fehler: {0}", ex.Message); }
        Render();
    }

    private void Render()
    {
        bool showIgnored = _showIgnored.IsChecked == true;
        var open = _issues.Where(i => !i.Ignored).ToList();
        int ignored = _issues.Count - open.Count;
        _summary.Text = open.Count == 0
            ? Loc.T("Keine offenen Hinweise – die Daten sind vollständig.")
            : Loc.N(open.Count, "{0} offener Hinweis", "{0} offene Hinweise")
              + (ignored > 0 ? "  ·  " + Loc.N(ignored, "{0} ausgeblendet", "{0} ausgeblendet") : "")
              + "  ·  " + Loc.T("„Öffnen“ zeigt das Gerät im Hauptfenster; nach dem Korrigieren aktualisiert sich die Liste.");

        // Filter-Chips
        _chips.Children.Clear();
        void Chip(string check, string label, int count)
        {
            bool active = _filter == check;
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            if (check != null)
                sp.Children.Add(new TextBlock { Style = St("Icon"), Text = DataQuality.Glyph(check), FontSize = 13, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var cb = count == 0 ? R("SuccessBrush") : R("WarningBrush");
            sp.Children.Add(new Border
            {
                BorderBrush = cb, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(9), Padding = new Thickness(7, 0, 7, 1),
                Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = count.ToString(), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = cb }
            });
            var b = new Button { Style = St("SecondaryButton"), Content = sp, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 6, 12, 6) };
            if (active) { b.BorderBrush = R("AccentSoftBrush"); b.BorderThickness = new Thickness(2); }
            b.Click += (_, _) => { _filter = active ? null : check; Render(); };
            _chips.Children.Add(b);
        }
        Chip(null, Loc.T("Alle"), open.Count);
        foreach (var c in DataQuality.Checks) Chip(c, Loc.T(c), open.Count(i => i.Check == c));

        // Liste
        _list.Children.Clear();
        var show = _issues.Where(i => (showIgnored || !i.Ignored) && (_filter == null || i.Check == _filter)).ToList();
        if (show.Count == 0)
        {
            _list.Children.Add(new TextBlock { Text = Loc.T("Nichts gefunden."), Foreground = R("TextMutedBrush"), Margin = new Thickness(4, 14, 4, 14), FontSize = 14 });
            return;
        }
        foreach (var g in show.GroupBy(i => i.Check))
        {
            var hp = new StackPanel { Margin = new Thickness(0, _list.Children.Count == 0 ? 8 : 22, 0, 6) };
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            line.Children.Add(new TextBlock { Style = St("Icon"), Text = DataQuality.Glyph(g.Key), FontSize = 18, Foreground = R("AccentSoftBrush"), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(new TextBlock { Text = Loc.T(g.Key), FontSize = 17, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(new TextBlock { Text = "   " + g.Count(), FontSize = 15, Foreground = R("TextMutedBrush"), VerticalAlignment = VerticalAlignment.Center });
            hp.Children.Add(line);
            hp.Children.Add(new TextBlock { Text = Loc.T(DataQuality.Describe(g.Key)), Foreground = R("TextMutedBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(30, 2, 0, 0), FontSize = 13 });
            _list.Children.Add(hp);
            foreach (var i in g) _list.Children.Add(Row(i));
        }
    }

    private UIElement Row(QualityIssue i)
    {
        var outer = new StackPanel();
        outer.Children.Add(new Border { Height = 1, Background = R("DividerBrush") });
        var g = new Grid { MinHeight = 48, Opacity = i.Ignored ? 0.55 : 1, Margin = new Thickness(30, 0, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var txt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 12, 6) };
        txt.Children.Add(new TextBlock { Text = i.Title, FontSize = 14.5, TextTrimming = TextTrimming.CharacterEllipsis });
        var detail = i.Detail;
        if (!string.IsNullOrEmpty(i.Path)) detail = string.Join("  ·  ", new[] { detail, FileLibrary.Relative(i.Path) }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (!string.IsNullOrWhiteSpace(detail))
            txt.Children.Add(new TextBlock { Text = detail, FontSize = 12.5, Foreground = R("TextMutedBrush"), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
        Loc.SetSkip(txt, true);   // Gerätenamen und Pfade nicht übersetzen
        g.Children.Add(txt);

        var acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (i.DeviceId > 0 || i.SoftwareId > 0)
        {
            var open = new Button { Style = St("LinkButton"), Content = Loc.T("Öffnen"), Margin = new Thickness(0, 0, 18, 0) };
            open.Click += (_, _) => OpenTarget(i);
            acts.Children.Add(open);
        }
        if (!string.IsNullOrEmpty(i.Path))
        {
            var dir = System.IO.Path.GetDirectoryName(i.Path);
            var folder = new Button { Style = St("LinkButton"), Content = Loc.T("Ordner öffnen"), Margin = new Thickness(0, 0, 18, 0) };
            folder.Click += (_, _) =>
            {
                if (!string.IsNullOrEmpty(dir) && System.IO.Directory.Exists(dir)) Shell.Open(dir);
                else Dlg.Show(this, "Der Ordner existiert nicht mehr.", "Datenqualität prüfen", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            acts.Children.Add(folder);
        }
        var hide = new Button { Style = St("LinkButton"), Content = Loc.T(i.Ignored ? "Wieder einblenden" : "Ausblenden"),
            ToolTip = Loc.T(i.Ignored ? "Hinweis wieder anzeigen" : "Diesen Hinweis nicht mehr anzeigen (z. B. ein Kabel ohne Seriennummer)") };
        hide.Click += (_, _) =>
        {
            DataQuality.SetIgnored(i.Key, !i.Ignored);
            i.Ignored = !i.Ignored;
            Render();
        };
        acts.Children.Add(hide);
        Grid.SetColumn(acts, 1);
        g.Children.Add(acts);
        outer.Children.Add(g);
        return outer;
    }

    private void OpenTarget(QualityIssue i)
    {
        var main = MainWindow.Instance;
        if (i.DeviceId > 0 && main != null)
        {
            main.OpenDevice(i.DeviceId);
            if (main.WindowState == WindowState.Minimized) main.WindowState = WindowState.Normal;
            main.Activate();
        }
        else if (i.SoftwareId > 0)
        {
            var w = new SoftwareEditWindow(i.SoftwareId) { Owner = this };
            w.ShowDialog();
            Refresh();
        }
    }
}
