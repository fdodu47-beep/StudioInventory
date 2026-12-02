using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FUStudioInventar.Views;

/// <summary>
/// Einstellungen (ab 1.38.1): Links zu allen Abschnitten oben auf der Seite und als schwebende Leiste beim Scrollen.
/// Die Abschnitte werden aus den Karten der Seite gelesen (Überschrift H2) – neue Karten erscheinen automatisch.
/// </summary>
public partial class SettingsView
{
    private readonly List<(string Title, FrameworkElement Card)> _sections = new();

    private void BuildSectionLinks()
    {
        _sections.Clear();
        var h2 = (Style)FindResource("H2");
        var card = (Style)FindResource("Card");
        foreach (var child in SettingsContent.Children.OfType<Border>().Where(b => b.Style == card))
        {
            var title = FindTitle(child, h2);
            if (!string.IsNullOrWhiteSpace(title)) _sections.Add((title, child));
        }
        Fill(SectionLinks, 13.5, new Thickness(0, 4, 18, 4));
        Fill(SettingsJumpLinks, 13, new Thickness(0, 4, 16, 4));
    }

    private void Fill(Panel panel, double size, Thickness margin)
    {
        panel.Children.Clear();
        foreach (var (title, card) in _sections)
        {
            var target = card;
            var b = new Button { Style = (Style)FindResource("LinkButton"), Content = title, Margin = margin, FontSize = size };
            b.Click += (_, _) => ScrollToSection(target);
            panel.Children.Add(b);
        }
    }

    private static string FindTitle(DependencyObject root, Style h2)
    {
        if (root is TextBlock tb && tb.Style == h2) return tb.Text;
        int n = root is Visual ? VisualTreeHelper.GetChildrenCount(root) : 0;
        // vor dem ersten Layout gibt es noch keinen visuellen Baum – dann über den logischen Baum suchen
        if (n == 0)
        {
            foreach (var c in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
                if (FindTitle(c, h2) is { } t) return t;
            return null;
        }
        for (int i = 0; i < n; i++)
            if (FindTitle(VisualTreeHelper.GetChild(root, i), h2) is { } t) return t;
        return null;
    }

    private void ScrollToSection(FrameworkElement el)
    {
        try
        {
            var y = el.TransformToAncestor(SettingsContent).Transform(new Point(0, 0)).Y;
            SettingsScroll.ScrollToVerticalOffset(Math.Max(0, y + SettingsContent.Margin.Top - 96));
        }
        catch { el.BringIntoView(); }
    }

    private void SettingsScroll_ScrollChanged(object sender, ScrollChangedEventArgs e) =>
        SettingsJumpBar.Visibility = SettingsScroll.VerticalOffset > 220 ? Visibility.Visible : Visibility.Collapsed;

    private void SettingsTop_Click(object sender, RoutedEventArgs e) => SettingsScroll.ScrollToTop();
}
