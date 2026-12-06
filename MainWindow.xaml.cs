using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FUStudioInventar.Services;
using FUStudioInventar.Views;

namespace FUStudioInventar;

public partial class MainWindow : Window
{
    public static MainWindow Instance { get; private set; }

    private bool _suppressNav;

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;

        var v = Assembly.GetExecutingAssembly().GetName().Version;
        if (v != null) VersionText.Text = $"Version {v.Major}.{v.Minor}.{v.Build}";

        FitToScreen();
        StateChanged += (_, _) => UpdateMaxState();
        Closing += (_, _) =>
        {
            (ContentHost.Content as DeviceDetailView)?.SaveNotesIfDirty();
            SaveBounds();
            HelpWindow.CloseIfOpen();
            DataQualityWindow.CloseIfOpen();
        };
        NavOverview.IsChecked = true;
        Loaded += (_, _) => { try { if (App.Db?.GetMeta(SidebarKey) == "1") SetSidebar(true); } catch { } };
        // Dekor und Studio-Branding je Skin (ab 1.28.0)
        _knobs = DecorCanvas.Children.Cast<UIElement>().ToList();
        SkinManager.Changed += OnSkinChanged;
        Closed += (_, _) => SkinManager.Changed -= OnSkinChanged;
        Loaded += (_, _) => OnSkinChanged();
        // Update-Prüfung gegen die GitHub-Releases (ab 1.32.0)
        Loaded += (_, _) => UpdateWindow.CheckOnStartup(this);
        Loaded += (_, _) => PriceWatch.CheckOnStartup();
        Loaded += (_, _) => TelegramInbox.StartPolling();
        Loaded += (_, _) => PhoneCopy.StartPolling();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.K && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0)
            {
                e.Handled = true;
                SearchPalette.Open(this);
                return;
            }
            // Strg+N (ab 1.37.0): der „+“-Hauptknopf der aktuellen Seite – Neues Gerät, Neuer Wunsch, Neue Software …
            if (e.Key == System.Windows.Input.Key.N && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
            {
                if (FindNewButton(ContentHost) is { } nb)
                {
                    e.Handled = true;
                    nb.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                }
                return;
            }
            if (e.Key != System.Windows.Input.Key.F1) return;
            e.Handled = true;
            // F1: Hilfe im eigenen Fenster, beim Abschnitt zur aktuellen Seite
            HelpWindow.ShowSection(ContentHost.Content is DeviceDetailView ? "details" : HelpContent.SectionFor(_page));
        };
    }

    /// <summary>Erster sichtbarer, aktiver Hauptknopf mit „+“-Symbol auf der aktuellen Seite.</summary>
    private System.Windows.Controls.Button FindNewButton(DependencyObject root)
    {
        var primary = TryFindResource("PrimaryButton");
        int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var c = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (c is UIElement u && !u.IsVisible) continue;
            if (c is System.Windows.Controls.Button b && b.IsEnabled && b.Style == primary && b.Tag as string == "\uE710") return b;
            if (FindNewButton(c) is { } found) return found;
        }
        return null;
    }

    private string _helpSection;

    private void Search_Click(object sender, RoutedEventArgs e) => SearchPalette.Open(this);

    /// <summary>Ablage für Kurzmeldungen (<see cref="Toast"/>).</summary>
    public System.Windows.Controls.Panel ToastHostPanel => ToastHost;

    /// <summary>Hilfe öffnen, optional bei einem bestimmten Abschnitt (F1: Abschnitt zur aktuellen Seite).</summary>
    public void OpenHelp(string section = null)
    {
        _helpSection = section;
        if (NavHelp.IsChecked == true) ShowPage(Page.Help); else NavHelp.IsChecked = true;
        _helpSection = null;
    }

    // ------------------------------------------------------------ Dekor und Branding (ab 1.28.0)

    private List<UIElement> _knobs;
    private string _decorShown;

    private void OnSkinChanged()
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(OnSkinChanged)); return; }
        ApplyBranding();
        var d = SkinManager.Decor;
        if (d == _decorShown) return;
        _decorShown = d;
        BuildDecor(d);
    }

    private void ApplyBranding()
    {
        Loc.SetSkip(LogoText, true);
        Loc.SetSkip(LogoShort, true);
        BrandNameText.Text = SkinManager.Spaced(SkinManager.BrandName);
        BrandSubText.Text = SkinManager.Spaced(SkinManager.BrandSub);
        LogoShort.Text = SkinManager.BrandShort.Length > 3 ? SkinManager.BrandShort[..3] : SkinManager.BrandShort;
        var logo = SkinManager.BrandLogo;
        if (logo != null)
        {
            try
            {
                var bmp = new System.Windows.Media.Imaging.BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(logo);
                bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 128;
                bmp.EndInit();
                LogoImage.Source = bmp;
                LogoBox.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "LogoBrush");
                LogoImage.Visibility = Visibility.Visible;
                LogoShort.Visibility = Visibility.Collapsed;
                return;
            }
            catch { }
        }
        // Ohne eigenes Logo und mit dem Standard-Kürzel „FU“ zeigt die Seitenleiste das FUlabs-Symbol.
        if (string.Equals(SkinManager.BrandShort.Trim(), "FU", StringComparison.OrdinalIgnoreCase))
        {
            LogoImage.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/app.png"));
            LogoImage.Visibility = Visibility.Visible;
            LogoShort.Visibility = Visibility.Collapsed;
            LogoBox.Background = System.Windows.Media.Brushes.Transparent;
            return;
        }
        LogoBox.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "LogoBrush");
        LogoImage.Source = null;
        LogoImage.Visibility = Visibility.Collapsed;
        LogoShort.Visibility = Visibility.Visible;
    }

    private static T Res<T>(T el, DependencyProperty dp, string key) where T : FrameworkElement { el.SetResourceReference(dp, key); return el; }

    private void Place(UIElement el, double left, double top)
    {
        System.Windows.Controls.Canvas.SetLeft(el, left);
        System.Windows.Controls.Canvas.SetTop(el, top);
        DecorCanvas.Children.Add(el);
    }

    /// <summary>Hintergrund-Motiv oben rechts: Regler, Röhren, Raster mit Sonne, Fader oder nichts.</summary>
    private void BuildDecor(string kind)
    {
        DecorCanvas.Children.Clear();
        DecorCanvas.Visibility = kind == "off" ? Visibility.Collapsed : Visibility.Visible;
        switch (kind)
        {
            case "off": return;
            case "tubes":
                double[] xs = { 300, 390, 480, 570, 660 };
                for (int i = 0; i < xs.Length; i++)
                {
                    double h = 120 - (i % 2) * 18;
                    var glass = Res(new System.Windows.Shapes.Rectangle { Width = 54, Height = h, RadiusX = 27, RadiusY = 27, StrokeThickness = 1.5, Opacity = 0.9 },
                        System.Windows.Shapes.Shape.StrokeProperty, "KnobStrokeBrush");
                    glass.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "KnobBrush");
                    Place(glass, xs[i], 40 + (i % 2) * 18);
                    var glow = Res(new System.Windows.Shapes.Ellipse { Width = 30, Height = 40, StrokeThickness = 0, Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 12 } },
                        System.Windows.Shapes.Shape.FillProperty, "LedBrush");
                    Place(glow, xs[i] + 12, 40 + (i % 2) * 18 + h - 62);
                    var filament = new System.Windows.Shapes.Rectangle { Width = 3, Height = 26, RadiusX = 1.5, RadiusY = 1.5, Fill = new SolidColorBrush(Color.FromRgb(0xF0, 0x7A, 0x3A)), Opacity = 0.85 };
                    Place(filament, xs[i] + 25.5, 40 + (i % 2) * 18 + h - 56);
                    var socket = Res(new System.Windows.Shapes.Rectangle { Width = 66, Height = 16, RadiusX = 3, RadiusY = 3 }, System.Windows.Shapes.Shape.FillProperty, "KnobStrokeBrush");
                    Place(socket, xs[i] - 6, 40 + (i % 2) * 18 + h - 4);
                }
                return;
            case "grid":
                var sun = new System.Windows.Shapes.Ellipse { Width = 170, Height = 170, Opacity = 0.8, StrokeThickness = 0 };
                var sunFill = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                sunFill.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xD1, 0x66), 0));
                sunFill.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0x4F, 0xB3), 1));
                sun.Fill = sunFill;
                Place(sun, 470, 10);
                for (int i = 0; i < 5; i++)
                {
                    var stripe = Res(new System.Windows.Shapes.Rectangle { Width = 180, Height = 4 + i * 1.6 }, System.Windows.Shapes.Shape.FillProperty, "BgBrush");
                    Place(stripe, 465, 110 + i * 14);
                }
                for (int i = 0; i <= 16; i++)
                {
                    var line = Res(new System.Windows.Shapes.Line { X1 = 555, Y1 = 150, X2 = 555 + (i - 8) * 70, Y2 = 240, StrokeThickness = 1, Opacity = 0.45 },
                        System.Windows.Shapes.Shape.StrokeProperty, "WaveBrush");
                    DecorCanvas.Children.Add(line);
                }
                for (int i = 0; i < 6; i++)
                {
                    double y = 150 + Math.Pow(i / 5.0, 1.8) * 90;
                    var line = Res(new System.Windows.Shapes.Line { X1 = 120, Y1 = y, X2 = 760, Y2 = y, StrokeThickness = 1, Opacity = 0.4 },
                        System.Windows.Shapes.Shape.StrokeProperty, "WaveBrush");
                    DecorCanvas.Children.Add(line);
                }
                return;
            case "faders":
                double[] pos = { 0.3, 0.55, 0.2, 0.7, 0.45, 0.6, 0.35, 0.5 };
                for (int i = 0; i < pos.Length; i++)
                {
                    double x = 280 + i * 58;
                    var track = Res(new System.Windows.Shapes.Rectangle { Width = 6, Height = 180, RadiusX = 3, RadiusY = 3 }, System.Windows.Shapes.Shape.FillProperty, "KnobStrokeBrush");
                    Place(track, x, 30);
                    var cap = Res(new System.Windows.Shapes.Rectangle { Width = 34, Height = 20, RadiusX = 3, RadiusY = 3, StrokeThickness = 1 }, System.Windows.Shapes.Shape.FillProperty, "KnobBrush");
                    cap.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "KnobStrokeBrush");
                    Place(cap, x - 14, 30 + pos[i] * 160);
                    var mark = Res(new System.Windows.Shapes.Rectangle { Width = 26, Height = 2 }, System.Windows.Shapes.Shape.FillProperty, "KnobMarkBrush");
                    Place(mark, x - 10, 30 + pos[i] * 160 + 9);
                    if (i % 3 == 1)
                    {
                        var led = Res(new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, StrokeThickness = 0, Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 3 } },
                            System.Windows.Shapes.Shape.FillProperty, "AccentBrush");
                        Place(led, x - 1, 14);
                    }
                }
                return;
            default:
                foreach (var el in _knobs) DecorCanvas.Children.Add(el);
                return;
        }
    }

    // ------------------------------------------------------------ Seitenleiste einklappen (ab 1.28.0)

    private static string SidebarKey => "sidebar_collapsed@" + Environment.MachineName.ToUpperInvariant();
    private readonly Dictionary<RadioButton, object> _navText = new();

    private void Collapse_Click(object sender, RoutedEventArgs e)
    {
        bool collapse = SidebarColumn.Width.Value > 120;
        SetSidebar(collapse);
        try { App.Db.SetMeta(SidebarKey, collapse ? "1" : "0"); } catch { }
    }

    private void SetSidebar(bool collapsed)
    {
        SidebarColumn.Width = new GridLength(collapsed ? 92 : 272);
        NavPanel.Margin = collapsed ? new Thickness(12, 22, 12, 12) : new Thickness(18, 22, 18, 12);
        LogoText.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        CollapseButton.Content = collapsed ? "\uE76C" : "\uE76B";
        CollapseButton.ToolTip = Loc.T(collapsed ? "Seitenleiste ausklappen" : "Seitenleiste einklappen");
        CollapseButton.HorizontalAlignment = collapsed ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        CollapseButton.Margin = collapsed ? new Thickness(0, -8, 0, 4) : new Thickness(0, -14, 4, 4);
        foreach (var child in NavPanel.Children)
        {
            if (child is TextBlock group && group.Style == FindResource("NavGroup"))
            {
                group.Visibility = collapsed ? Visibility.Hidden : Visibility.Visible;
                group.Height = collapsed ? 10 : double.NaN;
            }
            else if (child is RadioButton rb)
            {
                if (!_navText.ContainsKey(rb)) _navText[rb] = rb.Content;
                rb.Content = collapsed ? null : (_navText[rb] is string t ? Loc.T(t) : _navText[rb]);
                rb.ToolTip = collapsed ? Loc.T(_navText[rb] as string ?? "") : (rb == NavHelp ? Loc.T("Hilfe und Handbuch (F1)") : null);
            }
        }
    }

    // ------------------------------------------------------------ Navigation

    public enum Page { Overview, Devices, Wishlist, Sale, Eurorack, Studio, Cables, Software, Documents, Images, Statistics, Settings, Help }

    private RadioButton NavFor(Page page) => page switch
        {
            Page.Devices or Page.Images => NavDevices,
            Page.Wishlist => NavWishlist,
            Page.Sale => NavSale,
            Page.Eurorack => NavEurorack,
            Page.Studio => NavStudio,
            Page.Cables => NavCables,
            Page.Software => NavSoftware,
            Page.Documents => NavDocuments,
            Page.Statistics => NavStats,
            Page.Settings => NavSettings,
            Page.Help => NavHelp,
            _ => NavOverview
        };

    /// <summary>Text des Zurück-Links in den Gerätedetails, je nach Herkunftsseite.</summary>
    public static string BackLabel(Page page) => page switch
    {
        Page.Overview => "Zurück zur Übersicht",
        Page.Wishlist => "Zurück zur Wishlist",
        Page.Sale => "Zurück zur Verkaufsliste",
        Page.Eurorack => "Zurück zur Rackansicht",
        Page.Studio => "Zurück zum Studio-Plan",
        Page.Cables => "Zurück zu den Kabeln",
        Page.Software => "Zurück zur Software",
        Page.Images => "Zurück zu den Gerätebildern",
        Page.Documents => "Zurück zu Dateien",
        Page.Statistics => "Zurück zur Statistik",
        Page.Settings => "Zurück zu den Einstellungen",
        Page.Help => "Zurück zur Hilfe",
        _ => "Zurück zum Gerätekatalog"
    };

    public void Navigate(Page page)
    {
        if (page == Page.Images)
        {
            // Bildergalerie hat keinen eigenen Navigationspunkt – „Geräte“ bleibt markiert
            _suppressNav = true;
            NavDevices.IsChecked = true;
            _suppressNav = false;
            ShowPage(Page.Images);
            return;
        }
        var target = NavFor(page);
        if (target.IsChecked == true) ShowPage(page);
        else target.IsChecked = true;
    }

    private Page _page = Page.Overview;

    /// <summary>Aktuelle Seite neu aufbauen (z. B. nach Skin-Wechsel, damit im Code erzeugte Elemente neue Farben bekommen).</summary>
    public void ReloadPage() => ShowPage(_page);

    /// <summary>Gerätedetails öffnen; die aktuelle Seite bleibt in der Navigation markiert und ist Ziel des Zurück-Links.</summary>
    public void OpenDevice(long id, bool startLookup = false)
    {
        var origin = _page;
        SaveCurrent();
        _suppressNav = true;
        NavFor(origin).IsChecked = true;
        _suppressNav = false;
        ContentHost.Content = new DeviceDetailView(id, startLookup, origin);
    }

    /// <summary>Klick auf den bereits markierten Navigationspunkt (z. B. aus den Gerätedetails heraus) lädt die Seite neu.</summary>
    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (ContentHost?.Content is DeviceDetailView && sender is RadioButton { IsChecked: true }) Nav_Checked(sender, e);
    }

    /// <summary>Öffnet den Katalog und markiert das angegebene Gerät.</summary>
    public void OpenCatalog(long selectId = 0, string status = null)
    {
        _page = Page.Devices;
        SaveCurrent();
        _suppressNav = true;
        NavDevices.IsChecked = true;
        _suppressNav = false;
        ContentHost.Content = new CatalogView(selectId, status);
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppressNav || ContentHost == null) return;
        if (sender == NavDevices) ShowPage(Page.Devices);
        else if (sender == NavWishlist) ShowPage(Page.Wishlist);
        else if (sender == NavSale) ShowPage(Page.Sale);
        else if (sender == NavEurorack) ShowPage(Page.Eurorack);
        else if (sender == NavStudio) ShowPage(Page.Studio);
        else if (sender == NavCables) ShowPage(Page.Cables);
        else if (sender == NavSoftware) ShowPage(Page.Software);
        else if (sender == NavDocuments) ShowPage(Page.Documents);
        else if (sender == NavStats) ShowPage(Page.Statistics);
        else if (sender == NavSettings) ShowPage(Page.Settings);
        else if (sender == NavHelp) ShowPage(Page.Help);
        else ShowPage(Page.Overview);
    }

    private void ShowPage(Page page)
    {
        _page = page;
        SaveCurrent();
        ContentHost.Content = page switch
        {
            Page.Devices => new CatalogView(),
            Page.Wishlist => new WishlistView(),
            Page.Sale => new SaleView(),
            Page.Eurorack => new EurorackView(),
            Page.Studio => new StudioPlanView(),
            Page.Cables => new CablesView(),
            Page.Software => new SoftwareView(),
            Page.Images => new ImagesView(),
            Page.Documents => new DocumentsView(),
            Page.Statistics => new StatisticsView(),
            Page.Settings => new SettingsView(),
            Page.Help => new HelpView(_helpSection),
            _ => (object)new DashboardView()
        };
    }

    private void SaveCurrent()
    {
        (ContentHost?.Content as DeviceDetailView)?.SaveNotesIfDirty();
        (ContentHost?.Content as StudioPlanView)?.SaveIfDirty();
    }

    // ------------------------------------------------------------ Fenstergröße

    /// <summary>
    /// Passt das Fenster an den verfügbaren Arbeitsbereich an (Auflösung, Windows-Skalierung, Taskleiste)
    /// und stellt die zuletzt verwendete Größe/Position wieder her.
    /// </summary>
    private void FitToScreen()
    {
        var wa = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, wa.Width);
        MinHeight = Math.Min(MinHeight, wa.Height);

        if (TryRestoreBounds(wa)) return;

        Width = Math.Min(Width, wa.Width);
        Height = Math.Min(Height, wa.Height);
        Left = wa.Left + (wa.Width - Width) / 2;
        Top = wa.Top + (wa.Height - Height) / 2;
    }

    private bool TryRestoreBounds(Rect wa)
    {
        try
        {
            var raw = App.Db.GetMeta("window_bounds");
            if (string.IsNullOrEmpty(raw)) return false;
            var p = raw.Split(';').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            if (p.Length < 4) return false;
            double l = p[0], t = p[1], w = p[2], h = p[3];

            // Bildschirm kann sich geändert haben → nur übernehmen, wenn es noch passt
            var vs = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                              SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
            if (w < MinWidth || h < MinHeight || w > vs.Width || h > vs.Height) return false;
            if (l < vs.Left - 8 || t < vs.Top - 8 || l + w > vs.Right + 8 || t + h > vs.Bottom + 8) return false;

            Left = l; Top = t; Width = w; Height = h;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void SaveBounds()
    {
        try
        {
            var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
            if (r.IsEmpty || double.IsInfinity(r.Width)) return;
            App.Db.SetMeta("window_bounds", string.Join(";",
                new[] { r.Left, r.Top, r.Width, r.Height }.Select(v => Math.Round(v).ToString(CultureInfo.InvariantCulture))));
        }
        catch { /* nicht kritisch */ }
    }

    // ------------------------------------------------------------ Sprache ohne Neustart

    /// <summary>
    /// Hauptfenster nach einem Sprach-/Regionswechsel neu aufbauen: Alle Texte erscheinen dann in der neuen Sprache,
    /// ohne das Programm neu zu starten. Danach wird <paramref name="page"/> angezeigt.
    /// </summary>
    public static void Rebuild(Page page)
    {
        var old = Instance;
        if (old == null) return;
        old.SaveCurrent();
        old.SaveBounds();
        bool max = old.WindowState == WindowState.Maximized;
        var w = new MainWindow();
        if (max) w.WindowState = WindowState.Maximized;
        Application.Current.MainWindow = w;
        w.Show();
        w.Navigate(page);
        old.Close();
    }

    // ------------------------------------------------------------ Fensterknöpfe

    private void UpdateMaxState()
    {
        bool max = WindowState == WindowState.Maximized;
        RootBorder.Margin = max ? new Thickness(7) : new Thickness(0);
        RootBorder.BorderThickness = max ? new Thickness(0) : new Thickness(1);
        MaxButton.Content = max ? "" : "";
        MaxButton.ToolTip = max ? "Verkleinern" : "Maximieren";
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
