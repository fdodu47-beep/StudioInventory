using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Hilfe in einem eigenen Fenster (F1, ab 1.28.0): bleibt neben dem Programm offen; ein weiteres F1 springt
/// im selben Fenster zum Abschnitt der aktuellen Seite.</summary>
public class HelpWindow : Window
{
    private static HelpWindow _instance;
    private readonly HelpView _view;
    private readonly Border _root;
    private readonly Button _max;

    public static void ShowSection(string section)
    {
        if (_instance == null)
        {
            _instance = new HelpWindow(section);
            _instance.Show();
            return;
        }
        _instance._view.ShowSection(section);
        if (_instance.WindowState == WindowState.Minimized) _instance.WindowState = WindowState.Normal;
        _instance.Activate();
    }

    public static void CloseIfOpen() { try { _instance?.Close(); } catch { } }

    private HelpWindow(string section)
    {
        var app = Application.Current;
        Brush R(string key) => (Brush)app.FindResource(key);
        Style St(string key) => (Style)app.FindResource(key);

        Title = Loc.T("Hilfe – FU Studio Inventar");
        Background = R("BgBrush");
        Foreground = R("TextBrush");
        FontFamily = (FontFamily)app.FindResource("UiFont");
        UseLayoutRounding = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        MinWidth = 760; MinHeight = 520;
        var main = app.MainWindow;
        var wa = SystemParameters.WorkArea;
        Width = Math.Min(1180, wa.Width * 0.8);
        Height = Math.Min(900, wa.Height * 0.9);
        if (main != null && main.IsVisible && main.WindowState == WindowState.Normal)
        {
            // leicht versetzt zum Hauptfenster, aber im sichtbaren Bereich
            Left = Math.Max(wa.Left, Math.Min(main.Left + 60, wa.Right - Width));
            Top = Math.Max(wa.Top, Math.Min(main.Top + 40, wa.Bottom - Height));
            WindowStartupLocation = WindowStartupLocation.Manual;
        }
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;
        try { Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/app.ico")); } catch { }
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 44, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false
        });

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var head = new Grid { Height = 44, Background = R("SidebarBrush") };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ht = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        ht.Children.Add(new Border { Width = 4, Height = 20, CornerRadius = new CornerRadius(2), Background = R("AccentBarBrush"), Margin = new Thickness(0, 0, 12, 0) });
        ht.Children.Add(new TextBlock { Text = "FU Studio Inventar  ·  " + Loc.T("Hilfe"), FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(ht);
        var caps = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
        var min = new Button { Style = St("CaptionButton"), Content = "", ToolTip = Loc.T("Minimieren"), Height = 44 };
        min.Click += (_, _) => WindowState = WindowState.Minimized;
        _max = new Button { Style = St("CaptionButton"), Content = "", ToolTip = Loc.T("Maximieren"), Height = 44 };
        _max.Click += (_, _) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        var close = new Button { Style = St("CloseCaptionButton"), Content = "", ToolTip = Loc.T("Schließen"), Height = 44 };
        close.Click += (_, _) => Close();
        caps.Children.Add(min); caps.Children.Add(_max); caps.Children.Add(close);
        Grid.SetColumn(caps, 1);
        head.Children.Add(caps);
        grid.Children.Add(head);

        _view = new HelpView(section);
        _view.UseWindowLayout();
        Grid.SetRow(_view, 1);
        grid.Children.Add(_view);

        _root = new Border { BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1), Child = grid };
        Content = _root;

        StateChanged += (_, _) =>
        {
            bool m = WindowState == WindowState.Maximized;
            _root.Margin = m ? new Thickness(7) : new Thickness(0);
            _root.BorderThickness = m ? new Thickness(0) : new Thickness(1);
            _max.Content = m ? "" : "";
            _max.ToolTip = Loc.T(m ? "Verkleinern" : "Maximieren");
        };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Closed += (_, _) => { if (_instance == this) _instance = null; };
    }
}
