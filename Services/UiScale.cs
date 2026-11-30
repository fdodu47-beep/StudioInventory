using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace FUStudioInventar.Services;

/// <summary>
/// Darstellungsgröße der Oberfläche (ab 1.28.0): Kompakt, Normal, Groß, Sehr groß – pro Rechner
/// (%LOCALAPPDATA%\FUStudioInventar\ui-scale.txt), wirkt sofort auf alle offenen Fenster.
/// </summary>
public static class UiScale
{
    public static readonly (string Id, double Factor, string Label)[] All =
    {
        ("compact", 0.9, "Kompakt (90 %)"),
        ("normal", 1.0, "Normal (100 %)"),
        ("large", 1.1, "Groß (110 %)"),
        ("xlarge", 1.25, "Sehr groß (125 %)"),
    };

    private static string File_ => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FUStudioInventar", "ui-scale.txt");

    private static double? _factor;

    public static double Factor
    {
        get
        {
            if (_factor is double f) return f;
            try
            {
                var id = File.Exists(File_) ? File.ReadAllText(File_).Trim() : "normal";
                _factor = All.FirstOrDefault(a => a.Id == id).Factor is var x && x > 0 ? x : 1.0;
            }
            catch { _factor = 1.0; }
            return _factor.Value;
        }
    }

    public static string CurrentId => All.OrderBy(a => Math.Abs(a.Factor - Factor)).First().Id;

    public static void Set(string id)
    {
        var e = All.FirstOrDefault(a => a.Id == id);
        if (e.Factor <= 0) return;
        _factor = e.Factor;
        try { Directory.CreateDirectory(Path.GetDirectoryName(File_)!); File.WriteAllText(File_, id); } catch { }
        foreach (Window w in Application.Current.Windows) ApplyTo(w);
    }

    private static readonly DependencyProperty AppliedProperty =
        DependencyProperty.RegisterAttached("UiScaleApplied", typeof(double), typeof(UiScale), new PropertyMetadata(1.0));

    /// <summary>Inhalt des Fensters skalieren; feste Fenstergrößen von Dialogen wachsen mit.</summary>
    public static void ApplyTo(Window w)
    {
        if (w?.Content is not FrameworkElement fe) return;
        var f = Factor;
        var old = (double)w.GetValue(AppliedProperty);
        if (Math.Abs(old - f) < 0.001 && (f == 1.0 || fe.LayoutTransform is ScaleTransform)) return;
        fe.LayoutTransform = Math.Abs(f - 1.0) < 0.001 ? Transform.Identity : new ScaleTransform(f, f);
        if (w is not MainWindow && w.WindowState == WindowState.Normal)
        {
            var r = f / old;
            if ((w.SizeToContent & SizeToContent.Width) == 0 && !double.IsNaN(w.Width)) w.Width *= r;
            if ((w.SizeToContent & SizeToContent.Height) == 0 && !double.IsNaN(w.Height)) w.Height *= r;
            if (w.MinWidth > 0) w.MinWidth *= r;
            if (w.MinHeight > 0) w.MinHeight *= r;
        }
        w.SetValue(AppliedProperty, f);
    }
}
