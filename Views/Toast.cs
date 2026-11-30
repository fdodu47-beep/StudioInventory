using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Kurzmeldungen unten rechts im Hauptfenster (ab 1.28.0), z. B. „Sicherung erstellt“ – verschwinden von selbst,
/// ein Klick schließt sie sofort. Ersetzt reine Info-Meldungen mit „OK“.
/// </summary>
public static class Toast
{
    public enum Kind { Info, Success, Warning }

    private static Panel Host => MainWindow.Instance?.ToastHostPanel;

    /// <summary>Kurzmeldung zeigen. Text und Titel werden übersetzt. Liefert false, wenn das Hauptfenster nicht bereit ist.</summary>
    public static bool Show(string text, string title = null, Kind kind = Kind.Success, bool translate = true)
    {
        try
        {
            var app = Application.Current;
            if (app == null) return false;
            if (!app.Dispatcher.CheckAccess())
            {
                app.Dispatcher.BeginInvoke(new Action(() => Show(text, title, kind, translate)));
                return true;
            }
            var host = Host;
            var main = MainWindow.Instance;
            if (host == null || main == null || !main.IsVisible || main.WindowState == WindowState.Minimized) return false;

            Brush R(string k) => (Brush)app.FindResource(k);
            var accent = kind switch { Kind.Warning => R("WarningBrush"), Kind.Info => R("AccentSoftBrush"), _ => R("SuccessBrush") };
            var glyph = kind switch { Kind.Warning => "", Kind.Info => "", _ => "" };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.Children.Add(new TextBlock
            {
                Text = glyph, FontFamily = (FontFamily)app.FindResource("IconFont"), FontSize = 16, Foreground = accent,
                Margin = new Thickness(0, 2, 14, 0), VerticalAlignment = VerticalAlignment.Top
            });
            var sp = new StackPanel();
            if (!string.IsNullOrWhiteSpace(title))
                sp.Children.Add(new TextBlock { Text = translate ? Loc.T(title) : title, FontWeight = FontWeights.SemiBold, FontSize = 14, Foreground = R("TextBrush"), Margin = new Thickness(0, 0, 0, 2) });
            sp.Children.Add(new TextBlock { Text = translate ? Loc.T(text) : text, TextWrapping = TextWrapping.Wrap, FontSize = 13, Foreground = R("TextMutedBrush"), MaxHeight = 120, TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetColumn(sp, 1);
            grid.Children.Add(sp);

            var card = new Border
            {
                Background = R("PopupBrush"), BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(16, 12, 18, 13), Margin = new Thickness(0, 10, 0, 0),
                Width = 380, Child = new Border { BorderBrush = accent, BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(12, 0, 0, 0), Child = grid },
                Opacity = 0, Cursor = System.Windows.Input.Cursors.Hand,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Opacity = 0.35, Color = Colors.Black },
                RenderTransform = new TranslateTransform(0, 14)
            };
            Loc.SetSkip(card, true);   // bereits übersetzt
            while (host.Children.Count >= 3) host.Children.RemoveAt(0);
            host.Children.Add(card);

            var dur = TimeSpan.FromMilliseconds(180);
            card.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, dur));
            ((TranslateTransform)card.RenderTransform).BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, dur) { EasingFunction = new QuadraticEase() });

            void Close()
            {
                var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220));
                fade.Completed += (_, _) => host.Children.Remove(card);
                card.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            var stay = TimeSpan.FromSeconds(Math.Clamp(3 + (text?.Length ?? 0) / 40.0, 3.5, 9));
            var timer = new DispatcherTimer { Interval = stay };
            timer.Tick += (_, _) => { timer.Stop(); if (!card.IsMouseOver) Close(); else timer.Start(); };
            timer.Start();
            card.MouseLeftButtonUp += (_, _) => { timer.Stop(); Close(); };
            return true;
        }
        catch { return false; }
    }

    /// <summary>Für Dlg: reine Info-Meldungen mit „OK“ als Kurzmeldung, wenn das Hauptfenster vorne ist.</summary>
    internal static bool TryInstead(Window owner, string text, string caption, MessageBoxButton b, MessageBoxImage i)
    {
        if (b != MessageBoxButton.OK || i != MessageBoxImage.Information) return false;
        if ((text?.Length ?? 0) > 400) return false;
        var main = MainWindow.Instance;
        if (main == null || (owner != null && owner != main) || !main.IsActive) return false;
        return Show(text, caption, Kind.Success);
    }
}
