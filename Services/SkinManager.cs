using System.Windows;

namespace FUStudioInventar.Services;

/// <summary>Ein Farbschema der Oberfläche (Themes/Colors.&lt;Id&gt;.xaml).</summary>
public record Skin(string Id, string Name, string Description, string Bg, string Card, string Accent, string Text);

/// <summary>Skins auswählen und live austauschen. Die Wahl gilt pro Rechner (%LOCALAPPDATA%\FUStudioInventar\skin.txt).</summary>
public static class SkinManager
{
    public static readonly IReadOnlyList<Skin> All = new[]
    {
        new Skin("StudioTeal", "Studio Teal", "Dunkel mit Türkis – das Original", "#0A1418", "#10212A", "#34D3BA", "#E6EFF1"),
        new Skin("Hell", "Hell (Tageslicht)", "Helle Flächen, dunkle Schrift", "#F2F5F6", "#FFFFFF", "#0B7F70", "#14262C"),
        new Skin("VintageAmp", "Vintage Amp", "Tolex-Braun, Creme und warmes Orange", "#17120F", "#211A15", "#E8913A", "#F2E6D3"),
        new Skin("Synthwave", "Synthwave", "Nachtviolett mit Neon-Pink und Cyan", "#120C24", "#1B1333", "#FF4FB3", "#F1EAFF"),
        new Skin("Aluminium", "Aluminium", "Gebürstetes Grau mit kühlem Blau", "#D2D6D9", "#E6E9EB", "#2A65A6", "#1B2227"),
    };

    public static string Current { get; private set; } = "StudioTeal";

    private static string SettingsFile =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FUStudioInventar", "skin.txt");

    /// <summary>Beim Start: gespeicherten Skin anwenden.</summary>
    public static void ApplySaved()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var id = File.ReadAllText(SettingsFile).Trim();
                if (All.Any(s => s.Id == id) && id != Current) Apply(id, save: false);
            }
        }
        catch { /* Standard-Skin behalten */ }
    }

    /// <summary>Farb-Wörterbuch austauschen; alle DynamicResource-Bezüge färben sich sofort um.</summary>
    public static void Apply(string id, bool save = true)
    {
        if (All.All(s => s.Id != id)) return;
        var dicts = Application.Current.Resources.MergedDictionaries;
        var fresh = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/Colors.{id}.xaml", UriKind.Absolute) };
        int idx = -1;
        for (int i = 0; i < dicts.Count; i++)
            if (dicts[i].Source != null && dicts[i].Source.OriginalString.Contains("Colors.", StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
        if (idx >= 0) dicts[idx] = fresh;
        else dicts.Insert(0, fresh);
        Current = id;
        if (!save) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
            File.WriteAllText(SettingsFile, id);
        }
        catch { /* Auswahl gilt dann nur bis zum Beenden */ }
    }
}
