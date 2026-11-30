using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Skin-Editor (ab 1.28.0): einen Skin als Vorlage nehmen, Farben ändern (mit Live-Vorschau) und als eigenen Skin
/// im Ordner Skins speichern.
/// </summary>
public class SkinEditorWindow : Window
{
    private readonly string _previous;
    private readonly TextBox _name, _desc;
    private readonly ComboBox _base, _decor, _font;
    private readonly Dictionary<string, TextBox> _boxes = new();
    private readonly Dictionary<string, Border> _swatches = new();
    private readonly string _editFile;
    private bool _saved, _loading;

    private Brush R(string key) => (Brush)Application.Current.FindResource(key);
    private Style St(string key) => (Style)Application.Current.FindResource(key);

    public SkinEditorWindow(Skin from)
    {
        _previous = SkinManager.Current;
        from ??= SkinManager.BuiltIn[0];
        _editFile = from.IsFile ? from.File : null;
        var app = Application.Current;
        Title = Loc.T("Skin-Editor");
        Width = 760; SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = R("BgBrush"); Foreground = R("TextBrush"); FontFamily = (FontFamily)app.FindResource("UiFont"); UseLayoutRounding = true;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 56, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false });
        // Farben im Fenster folgen der Vorschau
        SetResourceReference(BackgroundProperty, "BgBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");

        var root = new StackPanel();
        var head = new Grid { Height = 56 };
        head.SetResourceReference(Panel.BackgroundProperty, "SidebarBrush");
        var ht = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var bar = new Border { Width = 4, Height = 24, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 16, 0) };
        bar.SetResourceReference(Border.BackgroundProperty, "AccentBarBrush");
        ht.Children.Add(bar);
        ht.Children.Add(new TextBlock { Text = Loc.T("Skin-Editor"), FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(ht);
        root.Children.Add(head);

        var body = new StackPanel { Margin = new Thickness(30, 18, 30, 12) };
        body.Children.Add(new TextBlock { Text = Loc.T("Änderungen sind sofort im ganzen Programm zu sehen. „Speichern“ legt den Skin im Ordner Skins ab (gilt auf allen Rechnern), „Abbrechen“ stellt den vorherigen Skin wieder her."),
            TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 0, 0, 14), Opacity = 0.8 });

        Grid Row(string label, UIElement el)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(new TextBlock { Text = Loc.T(label), VerticalAlignment = VerticalAlignment.Center, FontSize = 14 });
            Grid.SetColumn((FrameworkElement)el, 1);
            g.Children.Add(el);
            return g;
        }

        _name = new TextBox { Height = 36, Text = from.IsFile ? from.Name : Loc.F("{0} (eigener)", Loc.T(from.Name)) };
        _desc = new TextBox { Height = 36, Text = from.IsFile ? from.Description : Loc.T("Eigener Skin") };
        body.Children.Add(Row("Name", _name));
        body.Children.Add(Row("Beschreibung", _desc));
        _base = new ComboBox { Height = 36, DisplayMemberPath = "Name", ItemsSource = SkinManager.BuiltIn.ToList() };
        _base.SelectedItem = SkinManager.BuiltIn.FirstOrDefault(b => b.Id == (from.IsFile ? from.Base : from.Id)) ?? SkinManager.BuiltIn[0];
        body.Children.Add(Row("Basis-Skin", _base));
        _decor = new ComboBox { Height = 36, ItemsSource = SkinManager.Decors.Select(d => Loc.T(d.Label)).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(SkinManager.Decors, d => d.Id == from.Decor)) };
        body.Children.Add(Row("Dekor", _decor));
        _font = new ComboBox { Height = 36, ItemsSource = SkinManager.Fonts.Select(f => f.Length == 0 ? Loc.T("Standard (Segoe UI Variable)") : f).ToList(), SelectedIndex = Math.Max(0, Array.IndexOf(SkinManager.Fonts, from.Font ?? "")) };
        body.Children.Add(Row("Schrift", _font));

        body.Children.Add(new Border { Height = 1, Margin = new Thickness(0, 8, 0, 12) }.With(b => b.SetResourceReference(Border.BackgroundProperty, "DividerBrush")));
        var grid = new UniformGrid { Columns = 2 };
        foreach (var (friendly, brush) in SkinManager.FriendlyKeys)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 18, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(new TextBlock { Text = Loc.T(friendly), VerticalAlignment = VerticalAlignment.Center, FontSize = 13.5 });
            var sw = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1), BorderBrush = Brushes.Gray, Cursor = System.Windows.Input.Cursors.Hand };
            Grid.SetColumn(sw, 1);
            g.Children.Add(sw);
            var tb = new TextBox { Height = 32, FontFamily = new FontFamily("Consolas") };
            Grid.SetColumn(tb, 2);
            g.Children.Add(tb);
            var key = friendly;
            tb.TextChanged += (_, _) => { UpdateSwatch(key); if (!_loading) PreviewNow(); };
            sw.MouseLeftButtonUp += (_, _) => PickColor(key, sw);
            _boxes[friendly] = tb;
            _swatches[friendly] = sw;
            grid.Children.Add(g);
        }
        body.Children.Add(grid);
        root.Children.Add(body);

        var foot = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(30, 14, 30, 14) };
        foot.SetResourceReference(Border.BackgroundProperty, "SidebarBrush");
        foot.SetResourceReference(Border.BorderBrushProperty, "DividerBrush");
        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Style = St("SecondaryButton"), Content = Loc.T("Abbrechen"), IsCancel = true };
        var save = new Button { Style = St("PrimaryButton"), Content = Loc.T("Speichern"), IsDefault = true, Margin = new Thickness(12, 0, 0, 0) };
        save.Click += (_, _) => Save();
        btns.Children.Add(cancel);
        btns.Children.Add(save);
        foot.Child = btns;
        root.Children.Add(foot);
        Content = new Border { BorderThickness = new Thickness(1), Child = root }.With(b => b.SetResourceReference(Border.BorderBrushProperty, "CardBorderHoverBrush"));

        _base.SelectionChanged += (_, _) => { if (!_loading) { LoadColors(null); PreviewNow(); } };
        _decor.SelectionChanged += (_, _) => { if (!_loading) PreviewNow(); };
        LoadColors(from);
        Closed += (_, _) => { if (!_saved) SkinManager.Apply(_previous, save: false); };
    }

    /// <summary>Farben einlesen: aus der Datei bzw. dem aktuell angewendeten Skin (Basis-Skin bei Wechsel).</summary>
    private void LoadColors(Skin from)
    {
        _loading = true;
        if (from == null && _base.SelectedItem is Skin b) SkinManager.Preview(b);
        foreach (var (friendly, brush) in SkinManager.FriendlyKeys)
        {
            string v = null;
            if (from?.IsFile == true) from.Colors.TryGetValue(friendly, out v);
            if (v == null && Application.Current.TryFindResource(brush) is SolidColorBrush sb) v = SkinManager.Hex(sb.Color);
            _boxes[friendly].Text = v ?? "";
        }
        _loading = false;
    }

    private void UpdateSwatch(string key)
    {
        if (SkinManager.TryColor(_boxes[key].Text, out var c)) _swatches[key].Background = new SolidColorBrush(c);
    }

    private Dictionary<string, string> CurrentColors() =>
        _boxes.Where(kv => SkinManager.TryColor(kv.Value.Text, out _)).ToDictionary(kv => kv.Key, kv => kv.Value.Text.Trim().ToUpperInvariant());

    private Skin Draft()
    {
        var b = _base.SelectedItem as Skin ?? SkinManager.BuiltIn[0];
        var colors = CurrentColors();
        return new Skin("preview", _name.Text, _desc.Text, colors.GetValueOrDefault("Hintergrund", b.Bg), colors.GetValueOrDefault("Karten", b.Card),
            colors.GetValueOrDefault("Akzent", b.Accent), colors.GetValueOrDefault("Text", b.Text))
        { File = "", Base = b.Id, Colors = colors, Decor = SkinManager.Decors[Math.Max(0, _decor.SelectedIndex)].Id };
    }

    private void PreviewNow()
    {
        try { SkinManager.Preview(Draft()); } catch { }
    }

    /// <summary>Kleine Farbpalette unter dem Farbfeld.</summary>
    private void PickColor(string key, FrameworkElement anchor)
    {
        var pop = new Popup { PlacementTarget = anchor, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true };
        var wrap = new WrapPanel { Width = 9 * 28 };
        var baseColors = new[] { "#000000", "#0A1418", "#10212A", "#17120F", "#120C24", "#1B2227", "#3A3F44", "#8A9399", "#FFFFFF",
            "#F2F5F6", "#E6E9EB", "#D2D6D9", "#F2E6D3", "#E6EFF1", "#34D3BA", "#2A9DF4", "#2A65A6", "#7C5CFF",
            "#FF4FB3", "#E5534B", "#E8913A", "#F5A623", "#FFD400", "#2ECC71", "#16733E", "#9A5C00", "#5D747B" };
        foreach (var hex in baseColors)
        {
            var b = new Border { Width = 24, Height = 24, Margin = new Thickness(2), CornerRadius = new CornerRadius(4), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)), Cursor = System.Windows.Input.Cursors.Hand, ToolTip = hex };
            var h = hex;
            b.MouseLeftButtonUp += (_, _) => { _boxes[key].Text = h; pop.IsOpen = false; };
            wrap.Children.Add(b);
        }
        var border = new Border { Padding = new Thickness(6), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Child = wrap };
        border.SetResourceReference(Border.BackgroundProperty, "PopupBrush");
        border.SetResourceReference(Border.BorderBrushProperty, "CardBorderHoverBrush");
        pop.Child = border;
        pop.IsOpen = true;
    }

    private void Save()
    {
        var name = (_name.Text ?? "").Trim();
        if (name.Length == 0) { Dlg.Show(this, "Bitte einen Namen eingeben.", "Skin-Editor", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        try
        {
            var b = _base.SelectedItem as Skin ?? SkinManager.BuiltIn[0];
            // nur Farben speichern, die vom Basis-Skin abweichen (übersichtliche Datei)
            var baseDict = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/Colors.{b.Id}.xaml", UriKind.Absolute) };
            var colors = new Dictionary<string, string>();
            foreach (var kv in CurrentColors())
            {
                var brush = SkinManager.FriendlyKeys.First(f => f.Key == kv.Key).Brush;
                var orig = baseDict[brush] is SolidColorBrush sb ? SkinManager.Hex(sb.Color) : "";
                if (!string.Equals(orig, kv.Value, StringComparison.OrdinalIgnoreCase)) colors[kv.Key] = kv.Value;
            }
            if (_editFile != null && !string.Equals(System.IO.Path.GetFileNameWithoutExtension(_editFile), name, StringComparison.OrdinalIgnoreCase)
                && System.IO.File.Exists(_editFile))
            {
                // umbenannt: alte Datei ersetzen
                try { System.IO.File.Delete(_editFile); } catch { }
            }
            var decor = SkinManager.Decors[Math.Max(0, _decor.SelectedIndex)].Id;
            var font = SkinManager.Fonts[Math.Max(0, _font.SelectedIndex)];
            var decorName = decor switch { "knobs" => "Regler", "tubes" => "Röhren", "grid" => "Raster", "faders" => "Fader", "off" => "Aus", _ => "" };
            var id = SkinManager.SaveFile(name, _desc.Text?.Trim() ?? "", b.Id, colors, decorName, font);
            _saved = true;
            SkinManager.Apply(id);
            Toast.Show(Loc.F("Skin „{0}“ gespeichert", name), null, Toast.Kind.Success, translate: false);
            Close();
        }
        catch (Exception ex)
        {
            Dlg.Show(this, "Der Skin konnte nicht gespeichert werden:\n" + ex.Message, "Skin-Editor", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

internal static class UiExt
{
    public static T With<T>(this T el, Action<T> a) { a(el); return el; }
}
