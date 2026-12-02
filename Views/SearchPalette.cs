using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Globale Suche (Strg+K, ab 1.28.0): ein Suchfeld für Geräte, Software, Dateien, Notizen und Befehle.
/// Pfeiltasten wählen, Enter öffnet, Umschalt+Enter zeigt eine Datei im Explorer, Esc schließt.
/// </summary>
public class SearchPalette : Window
{
    private sealed class Hit
    {
        public string Kind = "";
        public string Glyph = "";
        public string Title = "";
        public string Sub = "";
        public string Path;
        public int Score;
        public Action Run;
    }

    private static SearchPalette _open;

    private readonly TextBox _box;
    private readonly ListBox _list;
    private readonly TextBlock _hint;
    private List<Hit> _all;

    public static void Open(Window owner)
    {
        if (_open != null) { _open.Activate(); return; }
        _open = new SearchPalette { Owner = owner };
        _open.Show();
    }

    private Brush R(string key) => (Brush)Application.Current.FindResource(key);

    private SearchPalette()
    {
        var app = Application.Current;
        Title = Loc.T("Suchen");
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Width = 760;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Background = R("PopupBrush");
        Foreground = R("TextBrush");
        FontFamily = (FontFamily)app.FindResource("UiFont");
        UseLayoutRounding = true;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false });

        var root = new StackPanel();
        var top = new Grid { Margin = new Thickness(18, 14, 18, 10) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.Children.Add(new TextBlock { Text = "", FontFamily = (FontFamily)app.FindResource("IconFont"), FontSize = 18, Foreground = R("AccentSoftBrush"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) });
        _box = new TextBox { FontSize = 18, Height = 44, Tag = Loc.T("Geräte, Software, Dateien, Notizen oder Befehle suchen …") };
        Grid.SetColumn(_box, 1);
        top.Children.Add(_box);
        root.Children.Add(top);

        _list = new ListBox
        {
            MaxHeight = 460, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Margin = new Thickness(8, 0, 8, 4),
            HorizontalContentAlignment = HorizontalAlignment.Stretch, Focusable = false
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        // Zeilen in den Farben des Skins (sonst Windows-Standard: dunkle Schrift, graue Auswahl)
        _list.ItemContainerStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ListBoxItem'>
  <Setter Property='Foreground' Value='{DynamicResource TextBrush}' />
  <Setter Property='FocusVisualStyle' Value='{x:Null}' />
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ListBoxItem'>
        <Border x:Name='Bd' Background='Transparent' CornerRadius='8' BorderThickness='1' BorderBrush='Transparent'>
          <ContentPresenter />
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='Bd' Property='Background' Value='{DynamicResource ItemHoverBrush}' />
          </Trigger>
          <Trigger Property='IsSelected' Value='True'>
            <Setter TargetName='Bd' Property='Background' Value='{DynamicResource SelectedCardBrush}' />
            <Setter TargetName='Bd' Property='BorderBrush' Value='{DynamicResource AccentBorderBrush}' />
          </Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>");
        Loc.SetSkip(_list, true);
        _list.MouseUp += (_, e) => { if (e.ChangedButton == MouseButton.Left) Execute(false); };
        root.Children.Add(_list);

        _hint = new TextBlock
        {
            Text = Loc.T("↑ ↓ auswählen  ·  Enter öffnen  ·  Umschalt+Enter im Explorer zeigen  ·  Esc schließen"),
            FontSize = 12, Foreground = R("TextMutedBrush"), Margin = new Thickness(20, 6, 20, 12)
        };
        root.Children.Add(_hint);

        Content = new Border { BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1), Child = root };

        _box.TextChanged += (_, _) => Render();
        PreviewKeyDown += OnKey;
        Deactivated += (_, _) => { if (IsVisible) Close(); };
        Closed += (_, _) => _open = null;
        Loaded += (_, _) =>
        {
            if (Owner != null)
            {
                Left = Owner.Left + Math.Max(0, (Owner.ActualWidth - ActualWidth) / 2);
                Top = Owner.Top + (Owner.WindowState == WindowState.Maximized ? 90 : 80);
                if (Owner.WindowState == WindowState.Maximized)
                {
                    var wa = SystemParameters.WorkArea;
                    Left = wa.Left + (wa.Width - ActualWidth) / 2;
                    Top = wa.Top + 90;
                }
            }
            _box.Focus();
        };
        _all = Build();
        Render();
    }

    // ------------------------------------------------------------ Einträge

    private List<Hit> Build()
    {
        var hits = new List<Hit>();
        var main = MainWindow.Instance;

        // Befehle und Seiten
        void Cmd(string title, string glyph, Action run, string sub = null) =>
            hits.Add(new Hit { Kind = "Befehl", Glyph = glyph, Title = Loc.T(title), Sub = sub == null ? Loc.T("Befehl") : Loc.T(sub), Run = run });
        Cmd("Übersicht", "", () => main.Navigate(MainWindow.Page.Overview), "Seite");
        Cmd("Geräte", "", () => main.Navigate(MainWindow.Page.Devices), "Seite");
        Cmd("Wishlist", "", () => main.Navigate(MainWindow.Page.Wishlist), "Seite");
        Cmd("Verkauf", "", () => main.Navigate(MainWindow.Page.Sale), "Seite");
        Cmd("Eurorack", "", () => main.Navigate(MainWindow.Page.Eurorack), "Seite");
        Cmd("Studio-Plan", "", () => main.Navigate(MainWindow.Page.Studio), "Seite");
        Cmd("Kabel", "", () => main.Navigate(MainWindow.Page.Cables), "Seite");
        Cmd("Software", "", () => main.Navigate(MainWindow.Page.Software), "Seite");
        Cmd("Dateien", "", () => main.Navigate(MainWindow.Page.Documents), "Seite");
        Cmd("Gerätebilder", "", () => main.Navigate(MainWindow.Page.Images), "Seite");
        Cmd("Statistik", "", () => main.Navigate(MainWindow.Page.Statistics), "Seite");
        Cmd("Einstellungen", "", () => main.Navigate(MainWindow.Page.Settings), "Seite");
        Cmd("Hilfe", "", () => HelpWindow.ShowSection(null));
        Cmd("Neues Gerät …", "", () =>
        {
            var w = new EditDeviceWindow(null) { Owner = main };
            if (w.ShowDialog() == true && w.SavedId > 0) main.OpenDevice(w.SavedId, w.StartLookup);
        });
        Cmd("Datenqualität prüfen …", "", DataQualityWindow.Open);
        Cmd("Handbuch als PDF", "", PdfExporter.ExportManual);
        Cmd("Verliehene Geräte", "", () => main.OpenCatalog(0, Catalog.StatusLent));
        Cmd("WebView aktualisieren", "", () =>
        {
            try { var n = WebViewExporter.Export(); Toast.Show(Loc.N(n, "WebView aktualisiert ({0} Eintrag).", "WebView aktualisiert ({0} Einträge)."), "WebView", Toast.Kind.Success, translate: false); }
            catch (Exception ex) { Dlg.Show(main, "Die WebView konnte nicht geschrieben werden:" + "\n\n" + ex.Message, "WebView", MessageBoxButton.OK, MessageBoxImage.Error); }
        });
        Cmd("Jetzt sichern", "", () =>
        {
            try { BackupService.Create("manuell"); Toast.Show("Sicherung erstellt", "Sicherung"); }
            catch (Exception ex) { Dlg.Show(main, "Die Sicherung ist fehlgeschlagen:\n\n" + ex.Message, "Sicherung", MessageBoxButton.OK, MessageBoxImage.Error); }
        });

        try
        {
            foreach (var d in App.Db.GetDevices())
            {
                var id = d.Id;
                var sub = string.Join("  ·  ", new[] { d.Manufacturer, Loc.T(d.Category), Loc.T(d.DisplayStatus), d.SerialNumber, d.InventoryId }.Where(x => !string.IsNullOrWhiteSpace(x)));
                hits.Add(new Hit { Kind = "Gerät", Glyph = Catalog.GlyphFor(d.Category), Title = d.Name, Sub = sub, Run = () => main.OpenDevice(id) });
                if (!string.IsNullOrWhiteSpace(d.Notes))
                    hits.Add(new Hit { Kind = "Notiz", Glyph = "", Title = d.Name, Sub = Plain(d.Notes), Run = () => main.OpenDevice(id) });
            }
            foreach (var s in App.Db.GetSoftware())
            {
                var id = s.Id;
                var sub = string.Join("  ·  ", new[] { s.Manufacturer, Loc.T(s.Type), s.Version, string.Join(", ", s.DeviceNames ?? new List<string>()) }.Where(x => !string.IsNullOrWhiteSpace(x)));
                hits.Add(new Hit { Kind = "Software", Glyph = "", Title = s.Name, Sub = sub, Run = () => OpenSoftware(id) });
                foreach (var i in s.Installers)
                    hits.Add(new Hit { Kind = "Datei", Glyph = "", Title = i.FileName, Sub = s.Name + "  ·  " + Loc.T(i.Label), Path = i.Path, Run = () => OpenFile(i.Path) });
            }
            foreach (var doc in App.Db.GetAllDocuments())
                hits.Add(new Hit { Kind = "Datei", Glyph = "", Title = System.IO.Path.GetFileName(doc.Path), Sub = doc.DeviceName + "  ·  " + Loc.T(doc.DocType), Path = doc.Path, Run = () => OpenFile(doc.Path) });
            foreach (var f in App.Db.GetFirmwareFiles())
                hits.Add(new Hit { Kind = "Datei", Glyph = "", Title = System.IO.Path.GetFileName(f.Path), Sub = Loc.T("Firmware") + "  ·  " + f.Component, Path = f.Path, Run = () => OpenFile(f.Path) });
            foreach (var s in App.Db.GetSounds())
                hits.Add(new Hit { Kind = "Datei", Glyph = "", Title = string.IsNullOrWhiteSpace(s.Title) ? System.IO.Path.GetFileName(s.Path) : s.Title, Sub = s.OwnerName + "  ·  " + s.Meta, Path = s.Path, Run = () => OpenFile(s.Path) });
        }
        catch { /* Suche bleibt bei Befehlen */ }
        return hits;
    }

    private static string Plain(string notes)
    {
        var t = Regex.Replace(notes ?? "", @"<[^>]+>|[*_#>`]", " ");
        return Regex.Replace(t, @"\s+", " ").Trim();
    }

    private static void OpenFile(string path)
    {
        if (System.IO.File.Exists(path)) Shell.Open(path);
        else Toast.Show("Datei nicht gefunden: " + System.IO.Path.GetFileName(path), "Suchen", Toast.Kind.Warning);
    }

    private static void OpenSoftware(long id)
    {
        var main = MainWindow.Instance;
        var w = new SoftwareEditWindow(id) { Owner = main };
        if (w.ShowDialog() == true) main.ReloadPage();
    }

    // ------------------------------------------------------------ Suche

    private static int ScoreOf(string hay, string q)
    {
        if (string.IsNullOrEmpty(hay)) return 0;
        var i = hay.IndexOf(q, StringComparison.CurrentCultureIgnoreCase);
        if (i < 0) return 0;
        if (i == 0) return 100;
        var prev = hay[i - 1];
        return char.IsLetterOrDigit(prev) ? 40 : 70;   // Wortanfang zählt mehr
    }

    private void Render()
    {
        var q = (_box.Text ?? "").Trim();
        List<Hit> show;
        if (q.Length == 0)
            show = _all.Where(h => h.Kind == "Befehl").ToList();
        else
        {
            var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            show = new List<Hit>();
            foreach (var h in _all)
            {
                int total = 0;
                bool all = true;
                foreach (var w in words)
                {
                    // Notizen nur über den Notiztext, nicht über den Gerätenamen (der kommt schon als Gerät)
                    var t = h.Kind == "Notiz" ? 0 : ScoreOf(h.Title, w);
                    var s = ScoreOf(h.Sub, w) / 3;
                    var best = Math.Max(t, s);
                    if (best == 0) { all = false; break; }
                    total += best;
                }
                if (!all) continue;
                h.Score = total + (h.Kind switch { "Befehl" => 8, "Gerät" => 6, "Software" => 4, "Datei" => 2, _ => 0 });
                show.Add(h);
            }
            show = show.OrderByDescending(h => h.Score).ThenBy(h => h.Title, StringComparer.CurrentCultureIgnoreCase).Take(60).ToList();
        }

        _list.Items.Clear();
        foreach (var h in show) _list.Items.Add(Row(h, q));
        if (show.Count == 0)
            _list.Items.Add(new ListBoxItem { Content = new TextBlock { Text = Loc.T("Nichts gefunden."), Foreground = R("TextMutedBrush"), Margin = new Thickness(12, 10, 12, 10) }, IsEnabled = false });
        else _list.SelectedIndex = 0;
    }

    private ListBoxItem Row(Hit h, string q)
    {
        var g = new Grid { Margin = new Thickness(6, 6, 6, 6) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(new TextBlock { Text = h.Glyph, FontFamily = (FontFamily)Application.Current.FindResource("IconFont"), FontSize = 16, Foreground = R("AccentSoftBrush"), VerticalAlignment = VerticalAlignment.Center });
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = h.Title, FontSize = 14.5, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = R("TextBrush") });
        var sub = h.Sub ?? "";
        if (h.Kind == "Notiz" && q.Length > 0)
        {
            // Ausschnitt um den Treffer
            var i = sub.IndexOf(q.Split(' ')[0], StringComparison.CurrentCultureIgnoreCase);
            if (i > 40) sub = "… " + sub[(i - 30)..];
        }
        if (sub.Length > 0) sp.Children.Add(new TextBlock { Text = sub, FontSize = 12.5, Foreground = R("TextMutedBrush"), TextTrimming = TextTrimming.CharacterEllipsis });
        Grid.SetColumn(sp, 1);
        g.Children.Add(sp);
        var kind = new Border
        {
            BorderBrush = R("PillBorderBrush"), Background = R("PillBgBrush"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
            Padding = new Thickness(8, 1, 8, 2), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0),
            Child = new TextBlock { Text = Loc.T(h.Kind), FontSize = 11.5, Foreground = R("PillTextBrush") }
        };
        Grid.SetColumn(kind, 2);
        g.Children.Add(kind);
        return new ListBoxItem { Content = g, Tag = h, Padding = new Thickness(0) };
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: Close(); e.Handled = true; break;
            case Key.Down: Move(1); e.Handled = true; break;
            case Key.Up: Move(-1); e.Handled = true; break;
            case Key.PageDown: Move(8); e.Handled = true; break;
            case Key.PageUp: Move(-8); e.Handled = true; break;
            case Key.Enter: Execute((Keyboard.Modifiers & ModifierKeys.Shift) != 0); e.Handled = true; break;
        }
    }

    private void Move(int d)
    {
        if (_list.Items.Count == 0) return;
        _list.SelectedIndex = Math.Clamp(_list.SelectedIndex + d, 0, _list.Items.Count - 1);
        _list.ScrollIntoView(_list.SelectedItem);
    }

    private void Execute(bool explorer)
    {
        if ((_list.SelectedItem as ListBoxItem)?.Tag is not Hit h) return;
        Close();
        try
        {
            if (explorer && !string.IsNullOrEmpty(h.Path) && System.IO.File.Exists(h.Path)) Shell.ShowInExplorer(h.Path);
            else h.Run?.Invoke();
        }
        catch (Exception ex) { Dlg.Show(MainWindow.Instance, ex.Message, "Suchen", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
