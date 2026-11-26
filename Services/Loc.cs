using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;

namespace FUStudioInventar.Services;

/// <summary>
/// Zweisprachigkeit (Deutsch/Englisch). Die Oberfläche ist auf Deutsch geschrieben; ist Englisch gewählt,
/// übersetzt diese Klasse Texte zur Laufzeit anhand von Localization/en.txt (Deutsch → Englisch, mit Platzhaltern {0}).
/// Übersetzt werden Texte, Beschriftungen, Tooltips, Platzhalter und Fenstertitel automatisch beim Laden;
/// gespeicherte Daten (Kategorien, Status …) bleiben deutsch und werden nur übersetzt angezeigt.
/// </summary>
public static class Loc
{
    public const string German = "de";
    public const string English = "en";

    private static string SettingsFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FUStudioInventar", "language.txt");

    /// <summary>Gewählte Sprache dieses Rechners (wirkt nach Neustart).</summary>
    public static string Saved
    {
        get { try { return File.Exists(SettingsFile) && File.ReadAllText(SettingsFile).Trim() == English ? English : German; } catch { return German; } }
        set
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!); File.WriteAllText(SettingsFile, value == English ? English : German); }
            catch { }
        }
    }

    public static string Current { get; private set; } = German;
    public static bool IsEnglish => Current == English;

    private static readonly Dictionary<string, string> Exact = new(StringComparer.Ordinal);
    private static readonly List<(Regex Rx, string Literal, string Target)> Patterns = new();
    private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.Ordinal);

    /// <summary>Beim Start aufrufen: Sprache laden und bei Englisch die automatische Übersetzung aktivieren.</summary>
    public static void Init()
    {
        Current = Saved;
        if (!IsEnglish) return;
        try { Load(); } catch (Exception ex) { LastError = "Load: " + ex.Message; }
        Install();
        Log($"Init: Sprache={Current}, Ressource={(ResourceFound ? "ok" : "FEHLT")}, Einträge={Exact.Count}, Muster={Patterns.Count} {LastError}");
    }

    public static bool ResourceFound { get; private set; }
    public static int Entries => Exact.Count + Patterns.Count;
    public static int Translated { get; private set; }
    public static int Handled { get; private set; }
    public static string LastError { get; private set; } = "";

    private static void Log(string line)
    {
        try
        {
            var f = Path.Combine(Path.GetDirectoryName(SettingsFile)!, "language.log");
            File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}{Environment.NewLine}");
        }
        catch { }
    }

    /// <summary>Kurzer Zustand für die Einstellungen (Fehlersuche).</summary>
    public static string Status => $"{(IsEnglish ? "English" : "Deutsch")} · {Entries} · {Handled}/{Translated}" + (LastError.Length > 0 ? " · " + LastError : "");

    private static void Load()
    {
        var asm = typeof(Loc).Assembly;
        var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("en.txt", StringComparison.OrdinalIgnoreCase));
        using var s = name == null ? null : asm.GetManifestResourceStream(name);
        if (s == null) { LastError = "Ressource fehlt: " + string.Join(", ", asm.GetManifestResourceNames()); return; }
        ResourceFound = true;
        using var r = new StreamReader(s);
        string line;
        while ((line = r.ReadLine()) != null)
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            var de = line[..tab].Replace("\\n", "\n");
            var en = line[(tab + 1)..].Replace("\\n", "\n");
            if (de.Contains("{0}"))
            {
                // Platzhalter → Regex; das längste feste Stück dient als schneller Vorfilter
                var parts = Regex.Split(de, @"\{\d\}");
                var rx = "^" + string.Concat(Regex.Split(de, @"(\{\d\})").Select(p =>
                    Regex.IsMatch(p, @"^\{\d\}$") ? $"(?<p{p[1]}>.*?)" : Regex.Escape(p))) + "$";
                Patterns.Add((new Regex(rx, RegexOptions.Singleline | RegexOptions.Compiled), parts.OrderByDescending(p => p.Length).First(), en));
                // „Text: {0}“ bzw. „Text {0}“ → auch „Text:“/„Text“ allein (für zusammengesetzte Meldungen)
                foreach (var t in new[] { " {0}", "\n{0}", "\n\n{0}" })
                {
                    if (de.EndsWith(t) && en.EndsWith(t) && de.IndexOf('{') == de.Length - 3)
                        Exact.TryAdd(de[..^t.Length], en[..^t.Length]);
                }
            }
            else Exact[de] = en;
        }
    }

    /// <summary>Text übersetzen (bei Deutsch unverändert). Unbekannte Texte bleiben, wie sie sind.</summary>
    public static string T(string text)
    {
        if (!IsEnglish || string.IsNullOrEmpty(text)) return text;
        return Cache.GetOrAdd(text, Translate);
    }

    /// <summary>Formatierter Text: Vorlage übersetzen, dann einsetzen.</summary>
    public static string F(string template, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, T(template), args);

    private static string Translate(string text)
    {
        var r = TranslateCore(text);
        if (!ReferenceEquals(r, text) && r != text) Translated++;
        return r;
    }

    private static string TranslateCore(string text)
    {
        if (Exact.TryGetValue(text, out var en)) return en;

        // führende/folgende Leerzeichen und Satzzeichen beibehalten
        var trimmed = text.Trim();
        if (trimmed.Length == 0) return text;
        if (trimmed.Length != text.Length)
        {
            var t = Translate(trimmed);
            if (!ReferenceEquals(t, trimmed) && t != trimmed)
                return text[..text.IndexOf(trimmed, StringComparison.Ordinal)] + t + text[(text.IndexOf(trimmed, StringComparison.Ordinal) + trimmed.Length)..];
        }
        if (trimmed.EndsWith(':') && Exact.TryGetValue(trimmed[..^1], out var colon)) return colon + ":";

        foreach (var (rx, literal, target) in Patterns)
        {
            if (literal.Length > 0 && !text.Contains(literal, StringComparison.Ordinal)) continue;
            var m = rx.Match(text);
            if (!m.Success) continue;
            var result = target;
            for (int i = 0; i < 10; i++)
            {
                var g = m.Groups["p" + i];
                if (!g.Success) continue;
                result = result.Replace("{" + i + "}", T(g.Value));
            }
            return result;
        }

        // mehrteilige Texte: Zeilen, Sätze bzw. „ · “-Abschnitte einzeln übersetzen
        foreach (var sep in new[] { "\n", "  ·  ", " · ", " – " })
        {
            if (!text.Contains(sep, StringComparison.Ordinal)) continue;
            var parts = text.Split(sep);
            var tr = parts.Select(T).ToArray();
            if (!tr.SequenceEqual(parts)) return string.Join(sep, tr);
        }
        var sentences = Regex.Split(text, @"(?<=[.!?…])\s+");
        if (sentences.Length > 1)
        {
            var tr = sentences.Select(T).ToArray();
            if (!tr.SequenceEqual(sentences)) return string.Join(" ", tr);
        }
        return text;
    }

    // ================================================================== automatische Übersetzung der Oberfläche

    private static readonly DependencyProperty DoneProperty =
        DependencyProperty.RegisterAttached("LocDone", typeof(bool), typeof(Loc), new PropertyMetadata(false));

    private static void Install()
    {
        EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnLoaded), true);
        EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.UnloadedEvent, new RoutedEventHandler(OnUnloaded), true);
        EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.ToolTipOpeningEvent, new ToolTipEventHandler(OnToolTip), true);
    }

    private static void OnToolTip(object sender, ToolTipEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.ToolTip is string s)
        {
            var t = T(s);
            if (t != s) fe.ToolTip = t;
        }
    }

    private static readonly DependencyPropertyDescriptor TextDesc = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
    private static readonly DependencyPropertyDescriptor ContentDesc = DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty, typeof(ContentControl));
    private static readonly DependencyPropertyDescriptor HeaderDesc = DependencyPropertyDescriptor.FromProperty(HeaderedItemsControl.HeaderProperty, typeof(HeaderedItemsControl));
    private static readonly DependencyPropertyDescriptor TitleDesc = DependencyPropertyDescriptor.FromProperty(Window.TitleProperty, typeof(Window));

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe) return;
        Handled++;
        try
        {
            if (fe.ToolTip is string tip) fe.ToolTip = T(tip);

            switch (fe)
            {
                case TextBlock tb:
                    TranslateTextBlock(tb);
                    break;
                case TextBox box:
                    if (box.Tag is string tag) box.Tag = T(tag);       // Platzhalter
                    break;
                case PasswordBox pb:
                    if (pb.Tag is string ptag) pb.Tag = T(ptag);
                    break;
                case HeaderedItemsControl hic:
                    TranslateProp(hic, HeaderedItemsControl.HeaderProperty, HeaderDesc);
                    break;
                case HeaderedContentControl hcc:
                    if (hcc.Header is string h && !BindingOperations.IsDataBound(hcc, HeaderedContentControl.HeaderProperty)) hcc.Header = T(h);
                    break;
                case Window w:
                    TranslateProp(w, Window.TitleProperty, TitleDesc);
                    break;
                case ContentControl cc when cc is not Window:
                    TranslateProp(cc, ContentControl.ContentProperty, ContentDesc);
                    break;
            }
        }
        catch (Exception ex)
        {
            // Übersetzung darf nie die Oberfläche stören – nur protokollieren
            if (LastError.Length == 0) { LastError = ex.GetType().Name + ": " + ex.Message; Log("OnLoaded: " + ex); }
        }
    }

    private static void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is not DependencyObject d || !(bool)d.GetValue(DoneProperty)) return;
        d.SetValue(DoneProperty, false);
        switch (d)
        {
            case TextBlock tb: TextDesc.RemoveValueChanged(tb, OnTextChanged); break;
            case HeaderedItemsControl h: HeaderDesc.RemoveValueChanged(h, OnHeaderChanged); break;
            case Window w: TitleDesc.RemoveValueChanged(w, OnTitleChanged); break;
            case ContentControl c: ContentDesc.RemoveValueChanged(c, OnContentChanged); break;
        }
    }

    private static void TranslateTextBlock(TextBlock tb)
    {
        var b = BindingOperations.GetBinding(tb, TextBlock.TextProperty);
        if (b != null)
        {
            // gebundene Werte (z. B. Kategorie, Status, Dokumenttyp) über einen Konverter übersetzen
            if (b.Converter == null && b.StringFormat == null && !(bool)tb.GetValue(DoneProperty))
            {
                tb.SetValue(DoneProperty, true);
                var nb = new Binding
                {
                    Path = b.Path, Mode = BindingMode.OneWay, Converter = TranslateConverter.Instance,
                    FallbackValue = b.FallbackValue, TargetNullValue = b.TargetNullValue, IsAsync = b.IsAsync
                };
                if (b.ElementName != null) nb.ElementName = b.ElementName;
                else if (b.RelativeSource != null) nb.RelativeSource = b.RelativeSource;
                else if (b.Source != null) nb.Source = b.Source;
                tb.SetBinding(TextBlock.TextProperty, nb);
            }
            return;
        }
        if (BindingOperations.IsDataBound(tb, TextBlock.TextProperty)) return;

        if (tb.Inlines.Count > 0 && tb.Inlines.All(i => i is Run or LineBreak) && tb.Inlines.OfType<Run>().Count() > 1)
        {
            foreach (var run in tb.Inlines.OfType<Run>())
                if (!BindingOperations.IsDataBound(run, Run.TextProperty)) run.Text = T(run.Text);
            return;
        }

        var txt = tb.Text;
        var t = T(txt);
        if (t != txt) tb.Text = t;
        if (!(bool)tb.GetValue(DoneProperty))
        {
            tb.SetValue(DoneProperty, true);
            TextDesc.AddValueChanged(tb, OnTextChanged);
        }
    }

    private static void TranslateProp(DependencyObject d, DependencyProperty p, DependencyPropertyDescriptor desc)
    {
        if (BindingOperations.IsDataBound(d, p)) return;
        if (d.GetValue(p) is string s)
        {
            var t = T(s);
            if (t != s) d.SetValue(p, t);
        }
        if (!(bool)d.GetValue(DoneProperty))
        {
            d.SetValue(DoneProperty, true);
            if (p == ContentControl.ContentProperty) desc.AddValueChanged(d, OnContentChanged);
            else if (p == HeaderedItemsControl.HeaderProperty) desc.AddValueChanged(d, OnHeaderChanged);
            else if (p == Window.TitleProperty) desc.AddValueChanged(d, OnTitleChanged);
        }
    }

    [ThreadStatic] private static bool _busy;

    private static void Retranslate(DependencyObject d, DependencyProperty p)
    {
        if (_busy || BindingOperations.IsDataBound(d, p) || d.GetValue(p) is not string s) return;
        var t = T(s);
        if (t == s) return;
        _busy = true;
        try { d.SetValue(p, t); } finally { _busy = false; }
    }

    private static void OnTextChanged(object sender, EventArgs e) => Retranslate((DependencyObject)sender, TextBlock.TextProperty);
    private static void OnContentChanged(object sender, EventArgs e) => Retranslate((DependencyObject)sender, ContentControl.ContentProperty);
    private static void OnHeaderChanged(object sender, EventArgs e) => Retranslate((DependencyObject)sender, HeaderedItemsControl.HeaderProperty);
    private static void OnTitleChanged(object sender, EventArgs e) => Retranslate((DependencyObject)sender, Window.TitleProperty);

    /// <summary>Alle Läufe eines FlowDocuments übersetzen (PDF-Berichte).</summary>
    public static void TranslateDocument(FlowDocument doc)
    {
        if (!IsEnglish || doc == null) return;
        foreach (var run in Runs(doc.Blocks)) run.Text = T(run.Text);
    }

    private static IEnumerable<Run> Runs(IEnumerable<Block> blocks)
    {
        foreach (var b in blocks)
        {
            switch (b)
            {
                case Paragraph p:
                    foreach (var r in p.Inlines.OfType<Run>()) yield return r;
                    break;
                case Section s:
                    foreach (var r in Runs(s.Blocks)) yield return r;
                    break;
                case List l:
                    foreach (var li in l.ListItems) foreach (var r in Runs(li.Blocks)) yield return r;
                    break;
                case Table t:
                    foreach (var g in t.RowGroups) foreach (var row in g.Rows) foreach (var c in row.Cells) foreach (var r in Runs(c.Blocks)) yield return r;
                    break;
            }
        }
    }
}

/// <summary>Übersetzt gebundene Anzeigewerte (Kategorie, Status …).</summary>
public sealed class TranslateConverter : IValueConverter
{
    public static readonly TranslateConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string s ? Loc.T(s) : value?.ToString();
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>MessageBox mit übersetzten Texten.</summary>
public static class Dlg
{
    public static MessageBoxResult Show(string text) => MessageBox.Show(Loc.T(text));
    public static MessageBoxResult Show(string text, string caption) => MessageBox.Show(Loc.T(text), Loc.T(caption));
    public static MessageBoxResult Show(string text, string caption, MessageBoxButton b) => MessageBox.Show(Loc.T(text), Loc.T(caption), b);
    public static MessageBoxResult Show(string text, string caption, MessageBoxButton b, MessageBoxImage i) => MessageBox.Show(Loc.T(text), Loc.T(caption), b, i);
    public static MessageBoxResult Show(string text, string caption, MessageBoxButton b, MessageBoxImage i, MessageBoxResult d) => MessageBox.Show(Loc.T(text), Loc.T(caption), b, i, d);
    public static MessageBoxResult Show(Window owner, string text) => MessageBox.Show(owner, Loc.T(text));
    public static MessageBoxResult Show(Window owner, string text, string caption) => MessageBox.Show(owner, Loc.T(text), Loc.T(caption));
    public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton b) => MessageBox.Show(owner, Loc.T(text), Loc.T(caption), b);
    public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton b, MessageBoxImage i) => MessageBox.Show(owner, Loc.T(text), Loc.T(caption), b, i);
    public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton b, MessageBoxImage i, MessageBoxResult d) => MessageBox.Show(owner, Loc.T(text), Loc.T(caption), b, i, d);
}
