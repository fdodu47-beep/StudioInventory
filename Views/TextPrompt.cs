using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Kleiner Eingabedialog für eine Textzeile (z. B. Notiz zu einem Preset).</summary>
public static class TextPrompt
{
    /// <returns>Eingegebener Text oder null bei Abbruch.</returns>
    public static string Ask(Window owner, string title, string label, string value) =>
        AskMany(owner, title, new[] { (label, value) })?[0];

    /// <summary>Mehrere Eingabezeilen untereinander (Bezeichnung, Vorgabewert).</summary>
    /// <returns>Eingegebene Texte in derselben Reihenfolge oder null bei Abbruch.</returns>
    public static string[] AskMany(Window owner, string title, (string Label, string Value)[] fields)
    {
        var app = Application.Current;
        Brush R(string key) => (Brush)app.FindResource(key);
        Style St(string key) => (Style)app.FindResource(key);

        var w = new Window
        {
            Title = Loc.T(title), Width = 560, SizeToContent = SizeToContent.Height, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen, Owner = owner,
            ShowInTaskbar = false, Background = R("BgBrush"), Foreground = R("TextBrush"), FontFamily = (FontFamily)app.FindResource("UiFont"),
            UseLayoutRounding = true
        };
        WindowChrome.SetWindowChrome(w, new WindowChrome { CaptionHeight = 56, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false });

        var root = new StackPanel();
        var head = new Grid { Height = 56, Background = R("SidebarBrush") };
        var ht = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        ht.Children.Add(new Border { Width = 4, Height = 24, CornerRadius = new CornerRadius(2), Background = R("AccentBarBrush"), Margin = new Thickness(0, 0, 16, 0) });
        ht.Children.Add(new TextBlock { Text = Loc.T(title), FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(ht);
        root.Children.Add(head);

        var body = new StackPanel { Margin = new Thickness(30, 20, 30, 16) };
        var boxes = new List<TextBox>();
        foreach (var (label, value) in fields)
        {
            body.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, boxes.Count == 0 ? 0 : 14, 0, 10), FontSize = 14 });
            var b = new TextBox { Text = value ?? "", Height = 42, FontSize = 15 };
            body.Children.Add(b);
            boxes.Add(b);
        }
        var box = boxes[0];
        root.Children.Add(body);

        var foot = new Border { Background = R("SidebarBrush"), BorderBrush = R("DividerBrush"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(30, 14, 30, 14) };
        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Style = St("SecondaryButton"), Content = Loc.T("Abbrechen"), IsCancel = true };
        var ok = new Button { Style = St("PrimaryButton"), Content = Loc.T("Übernehmen"), IsDefault = true, Margin = new Thickness(12, 0, 0, 0) };
        ok.Click += (_, _) => w.DialogResult = true;
        btns.Children.Add(cancel);
        btns.Children.Add(ok);
        foot.Child = btns;
        root.Children.Add(foot);

        w.Content = new Border { BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1), Child = root };
        w.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return w.ShowDialog() == true ? boxes.Select(b => b.Text).ToArray() : null;
    }
}
