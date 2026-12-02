using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace FUStudioInventar.Services;

/// <summary>Abschnitt der Hilfe (## Überschrift {#id}).</summary>
public sealed class HelpSection
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public List<string> Lines { get; } = new();
    public string PlainText => Title + "\n" + string.Join("\n", Lines);
}

/// <summary>
/// Eingebaute Hilfe und PDF-Handbuch (ab 1.26.0). Inhalt je Sprache als einfaches Markdown:
/// <c>Help/&lt;code&gt;.md</c> eingebaut; eine Datei <c>Localization/help-&lt;code&gt;.md</c> im Projektordner ersetzt sie.
/// Unterstützt: # Titel, ## Abschnitt {#id}, ### Unterabschnitt, Absätze, „- “-Listen, **fett**.
/// </summary>
public static class HelpContent
{
    /// <summary>Markdown der aktuellen Sprache (eigene Datei → eingebaut → Englisch → Deutsch).</summary>
    public static string Markdown()
    {
        foreach (var lang in new[] { Loc.Current, Loc.English, Loc.German }.Distinct())
        {
            try
            {
                if (Loc.ExternalDir != null)
                {
                    var own = Path.Combine(Loc.ExternalDir, "help-" + lang + ".md");
                    if (File.Exists(own)) return File.ReadAllText(own);
                }
                var asm = typeof(HelpContent).Assembly;
                var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Help." + lang + ".md", StringComparison.OrdinalIgnoreCase));
                if (name == null) continue;
                using var s = asm.GetManifestResourceStream(name)!;
                using var r = new StreamReader(s);
                return r.ReadToEnd();
            }
            catch { }
        }
        return "# FU Studio Inventar\n";
    }

    /// <summary>Eingebaute Hilfe einer Sprache (oder null).</summary>
    public static string Embedded(string lang)
    {
        var asm = typeof(HelpContent).Assembly;
        var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Help." + lang + ".md", StringComparison.OrdinalIgnoreCase));
        if (name == null) return null;
        using var s = asm.GetManifestResourceStream(name)!;
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    /// <summary>Titel und Abschnitte.</summary>
    public static (string Title, string Intro, List<HelpSection> Sections) Parse(string md)
    {
        string title = "FU Studio Inventar";
        var intro = new List<string>();
        var sections = new List<HelpSection>();
        HelpSection cur = null;
        foreach (var raw in md.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.StartsWith("# ")) { title = line[2..].Trim(); continue; }
            if (line.StartsWith("## "))
            {
                var m = Regex.Match(line[3..], @"^(.*?)\s*\{#([\w-]+)\}\s*$");
                cur = new HelpSection { Title = m.Success ? m.Groups[1].Value.Trim() : line[3..].Trim(), Id = m.Success ? m.Groups[2].Value : "s" + sections.Count };
                sections.Add(cur);
                continue;
            }
            if (cur == null) intro.Add(line); else cur.Lines.Add(line);
        }
        return (title, string.Join("\n", intro).Trim(), sections);
    }

    /// <summary>Hilfe-Abschnitt passend zur Seite (für F1).</summary>
    public static string SectionFor(MainWindow.Page page) => page switch
    {
        MainWindow.Page.Devices => "devices",
        MainWindow.Page.Images => "images",
        MainWindow.Page.Wishlist => "wishlist",
        MainWindow.Page.Sale => "sale",
        MainWindow.Page.Eurorack => "eurorack",
        MainWindow.Page.Studio => "studio",
        MainWindow.Page.Cables => "cables",
        MainWindow.Page.Software => "software",
        MainWindow.Page.Documents => "files",
        MainWindow.Page.Statistics => "statistics",
        MainWindow.Page.Settings => "settings",
        _ => "overview"
    };

    // ------------------------------------------------------------ Darstellung als FlowDocument

    public sealed class Style
    {
        public Brush Text { get; init; } = Brushes.Black;
        public Brush Muted { get; init; } = Brushes.Gray;
        public Brush Accent { get; init; } = Brushes.Teal;
        public FontFamily Font { get; init; } = new("Segoe UI");
        public double Size { get; init; } = 14;
    }

    /// <summary>Abschnitte als FlowDocument (Hilfe-Seite bzw. PDF-Handbuch).</summary>
    public static void AddSections(FlowDocument doc, IEnumerable<HelpSection> sections, Style st, bool pageBreaks = false)
    {
        bool first = true;
        foreach (var s in sections)
        {
            var h = new Paragraph(new Run(s.Title))
            {
                FontSize = st.Size * 1.55, FontWeight = FontWeights.SemiBold, Foreground = st.Accent,
                Margin = new Thickness(0, first ? 0 : st.Size * 1.6, 0, st.Size * 0.4), KeepWithNext = true,
                BreakPageBefore = pageBreaks && !first, Tag = s.Id
            };
            doc.Blocks.Add(h);
            first = false;
            AddLines(doc, s.Lines, st);
        }
    }

    public static void AddLines(FlowDocument doc, IEnumerable<string> lines, Style st)
    {
        List list = null;
        var para = new List<string>();
        void FlushPara()
        {
            if (para.Count == 0) return;
            var p = new Paragraph { Margin = new Thickness(0, st.Size * 0.35, 0, st.Size * 0.35), LineHeight = st.Size * 1.45 };
            AddInlines(p.Inlines, string.Join(" ", para), st);
            doc.Blocks.Add(p);
            para.Clear();
        }
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.StartsWith("- "))
            {
                FlushPara();
                list ??= new List { MarkerStyle = TextMarkerStyle.Disc, Margin = new Thickness(0, st.Size * 0.2, 0, st.Size * 0.4), Padding = new Thickness(st.Size * 1.4, 0, 0, 0) };
                var p = new Paragraph { Margin = new Thickness(0, 0, 0, st.Size * 0.25), LineHeight = st.Size * 1.4 };
                AddInlines(p.Inlines, line[2..], st);
                list.ListItems.Add(new ListItem(p));
                continue;
            }
            if (list != null) { doc.Blocks.Add(list); list = null; }
            if (line.Length == 0) { FlushPara(); continue; }
            if (line.StartsWith("### "))
            {
                FlushPara();
                var t = Regex.Replace(line[4..], @"\s*\{#[\w-]+\}\s*$", "");
                doc.Blocks.Add(new Paragraph(new Run(t)) { FontSize = st.Size * 1.15, FontWeight = FontWeights.SemiBold, Foreground = st.Text, Margin = new Thickness(0, st.Size * 0.9, 0, st.Size * 0.2), KeepWithNext = true });
                continue;
            }
            para.Add(line);
        }
        FlushPara();
        if (list != null) doc.Blocks.Add(list);
    }

    private static void AddInlines(InlineCollection target, string text, Style st)
    {
        var parts = Regex.Split(text, @"(\*\*[^*]+\*\*)");
        foreach (var p in parts)
        {
            if (p.Length == 0) continue;
            if (p.StartsWith("**") && p.EndsWith("**") && p.Length > 4) target.Add(new Bold(new Run(p[2..^2])));
            else target.Add(new Run(p.Replace("`", "")));
        }
    }
}
