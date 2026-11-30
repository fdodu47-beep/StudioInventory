using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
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
        if (v != null) VersionText.Text = $"NATIVE {v.Major}.{v.Minor}.{v.Build}  ·  SQLITE";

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
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.K && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0)
            {
                e.Handled = true;
                SearchPalette.Open(this);
                return;
            }
            if (e.Key != System.Windows.Input.Key.F1) return;
            e.Handled = true;
            // F1: Hilfe im eigenen Fenster, beim Abschnitt zur aktuellen Seite
            HelpWindow.ShowSection(ContentHost.Content is DeviceDetailView ? "details" : HelpContent.SectionFor(_page));
        };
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

    public enum Page { Overview, Devices, Wishlist, Sale, Eurorack, Studio, Software, Documents, Images, Statistics, Settings, Help }

    private RadioButton NavFor(Page page) => page switch
        {
            Page.Devices or Page.Images => NavDevices,
            Page.Wishlist => NavWishlist,
            Page.Sale => NavSale,
            Page.Eurorack => NavEurorack,
            Page.Studio => NavStudio,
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
    public void OpenCatalog(long selectId = 0)
    {
        _page = Page.Devices;
        SaveCurrent();
        _suppressNav = true;
        NavDevices.IsChecked = true;
        _suppressNav = false;
        ContentHost.Content = new CatalogView(selectId);
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppressNav || ContentHost == null) return;
        if (sender == NavDevices) ShowPage(Page.Devices);
        else if (sender == NavWishlist) ShowPage(Page.Wishlist);
        else if (sender == NavSale) ShowPage(Page.Sale);
        else if (sender == NavEurorack) ShowPage(Page.Eurorack);
        else if (sender == NavStudio) ShowPage(Page.Studio);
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
