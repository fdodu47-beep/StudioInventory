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
using System.Windows.Media;

namespace StudioInventory.Services;

/// <summary>
/// Mehrsprachigkeit (i18n/l10n, ab 1.24.0). Verfahren wie gettext: Der deutsche Text ist der Schlüssel (msgid),
/// je Sprache gibt es eine Sprachdatei <c>Localization/&lt;code&gt;.txt</c> mit „deutscher Text → Übersetzung“
/// (Platzhalter {0}, {1} …). <c>de.txt</c> ist die Vorlage aller Schlüssel; eine neue Sprache = neue Datei + Eintrag in
/// <see cref="Languages"/>. Gespeicherte Werte (Kategorien, Status, Typen …) sind diese neutralen Schlüssel und werden nur
/// beim Anzeigen übersetzt. Texte in der Oberfläche übersetzt die Klasse automatisch beim Anzeigen; im Code mit
/// <see cref="T"/>, <see cref="F"/> und <see cref="N"/> (Einzahl/Mehrzahl). Datum/Zahlen: <see cref="Models.Fmt"/>.
/// Sprache und Region lassen sich ohne Neustart umschalten (<see cref="Switch"/>).
/// </summary>
public static class Loc
{
    public const string German = "de";
    public const string English = "en";

    /// <summary>Eingebaute Sprachen.</summary>
    private static readonly (string Code, string Name)[] BuiltIn = { (German, "Deutsch"), (English, "English"), ("fr", "Français"), ("nl", "Nederlands") };

    /// <summary>
    /// Eigener Sprachordner (Projektordner\Localization, ab 1.25.0): Dateien „&lt;code&gt;.txt“ dort ergänzen bzw. überschreiben
    /// die eingebauten Übersetzungen; eine neue Datei (z. B. fr.txt) ist eine neue Sprache. Wird nach dem Öffnen der
    /// Datenbank gesetzt (<see cref="UseFolder"/>).
    /// </summary>
    public static string ExternalDir { get; private set; }

    /// <summary>
    /// Ab 1.40.2: Sprach- und Hilfedateien, die das Setup im Programmordner ablegt (Localization neben der EXE), oder null.
    /// Reihenfolge: eingebaut → Programmordner → Nutzerverzeichnis (<see cref="ExternalDir"/>) – das Nutzerverzeichnis hat Vorrang.
    /// </summary>
    public static string ProgramDir { get; private set; }

    /// <summary>Sprachordner zum Öffnen/Bearbeiten: das Nutzerverzeichnis, wenn es existiert, sonst der Programmordner.</summary>
    public static string EditDir =>
        ExternalDir != null && Directory.Exists(ExternalDir) ? ExternalDir : ProgramDir ?? ExternalDir;

    /// <summary>Datei einer Sprache bzw. Hilfe: zuerst im Nutzerverzeichnis, dann im Programmordner (oder null).</summary>
    public static string FindFile(string name)
    {
        foreach (var d in new[] { ExternalDir, ProgramDir })
        {
            if (d == null) continue;
            var f = Path.Combine(d, name);
            if (File.Exists(f)) return f;
        }
        return null;
    }

    private static readonly Regex LangFile = new(@"^[a-z]{2}(-[A-Z]{2})?$");

    /// <summary>Verfügbare Sprachen (Code, Anzeigename in der eigenen Sprache): eingebaute plus eigene Sprachdateien.</summary>
    public static IReadOnlyList<(string Code, string Name)> Languages
    {
        get
        {
            var list = BuiltIn.ToList();
            try
            {
                foreach (var dir in new[] { ExternalDir, ProgramDir })
                    if (dir != null && Directory.Exists(dir))
                    foreach (var f in Directory.GetFiles(dir, "*.txt"))
                    {
                        var code = Path.GetFileNameWithoutExtension(f);
                        if (!LangFile.IsMatch(code) || list.Any(l => l.Code == code)) continue;
                        list.Add((code, LanguageName(code, f)));
                    }
            }
            catch { }
            return list;
        }
    }

    /// <summary>Name einer eigenen Sprache: Kopfzeile „# Sprache: …“ bzw. „# Language: …“, sonst Name aus Windows.</summary>
    private static string LanguageName(string code, string file)
    {
        try
        {
            foreach (var line in File.ReadLines(file).Take(10))
            {
                var m = Regex.Match(line, @"^#\s*(Sprache|Language)\s*:\s*(.+)$", RegexOptions.IgnoreCase);
                if (m.Success) return m.Groups[2].Value.Trim();
            }
            var n = CultureInfo.GetCultureInfo(code).NativeName;
            return n.Length > 0 ? char.ToUpper(n[0]) + n[1..] : code;
        }
        catch { return code; }
    }

    /// <summary>Sprachordner festlegen, Vorlage/Anleitung dort ablegen und Sprache neu laden (nach dem Öffnen der Datenbank).</summary>
    public static void UseFolder(string dir, string programDir = null)
    {
        ExternalDir = dir;
        ProgramDir = programDir != null && Directory.Exists(programDir) ? programDir : null;
        // Installiert: die Dateien liegen im Programmordner; das Nutzerverzeichnis enthält nur eigene Änderungen
        // und wird nicht mehr mit vollständigen Kopien befüllt.
        // Ältere Versionen haben dort vollständige Kopien (mit _original) angelegt: diese weiter abgleichen, damit
        // nur echte eigene Änderungen Vorrang vor dem Programmstand haben.
        if (ProgramDir != null && !Directory.Exists(Path.Combine(dir, LocFiles.OriginalDir))) { Reload(); return; }
        try
        {
            Directory.CreateDirectory(dir);
            var template = ReadEmbedded(German);
            var tf = Path.Combine(dir, "_vorlage-alle-texte.txt");
            if (template != null && (!File.Exists(tf) || File.ReadAllText(tf) != template)) File.WriteAllText(tf, template);
            var readme = Path.Combine(dir, "LIESMICH.txt");
            // Anleitung ab 1.28.0 erneuern (vollständige Sprachdateien im Ordner)
            if (!File.Exists(readme) || !File.ReadAllText(readme).Contains(LocFiles.OriginalDir)) File.WriteAllText(readme, Readme);
            // eingebaute Sprach- und Hilfedateien ablegen bzw. abgleichen – eigene Änderungen bleiben erhalten
            LocFiles.Sync(dir, BuiltIn.Select(b => b.Code), ReadEmbedded, HelpContent.Embedded);
        }
        catch (Exception ex) { Log("Sprachordner: " + ex.Message); }
        Reload();
    }

    /// <summary>Sprachdateien neu einlesen (z. B. nach dem Bearbeiten von Localization\en.txt).</summary>
    public static void Reload() => Apply(Saved, SavedRegion);

    private const string Readme =
@"StudioInventory – Sprachen und Hilfe
=======================================

Dieser Ordner liegt im Projektordner und gilt damit auf allen Rechnern. Hier liegen alle Sprach- und Hilfedateien
des Programms – du kannst sie direkt bearbeiten.

  de.txt, en.txt, fr.txt, nl.txt   alle Texte der Oberfläche je Sprache (de.txt = deutsche Texte, auch änderbar)
  help-de.md, help-en.md …          Hilfe und PDF-Handbuch je Sprache
  xx.txt (neu)                      eine neue Sprache – erscheint automatisch in Einstellungen → Sprache
  fehlend-xx.txt                    vom Programm notierte Texte ohne Übersetzung (rechte Spalte ergänzen, Zeilen in xx.txt übernehmen)
  _vorlage-alle-texte.txt           alle Texte (Vorlage für eine neue Sprache)
  _original\                        der zuletzt ausgelieferte Stand – bitte nicht bearbeiten

Eigene Änderungen bleiben erhalten:
  Bei jedem Programmstart werden die Dateien mit dem Programmstand abgeglichen. Einträge, die du geändert hast, bleiben;
  neue oder vom Programm geänderte Texte kommen hinzu. Eigene zusätzliche Einträge stehen am Ende unter
  „eigene Einträge“. Hast du eine Hilfedatei bearbeitet, bleibt sie – der neue Programmstand liegt dann daneben als
  help-xx.neu.md, damit du Neuerungen übernehmen kannst.
  Zurück zum Programmstand: Zeile (bzw. Datei) löschen – sie wird beim nächsten Start neu angelegt.

Format der Sprachdateien: eine Zeile pro Text – deutscher Text, ein Tabulator, Übersetzung:

  Verkauf	Sales
  vor {0} Tagen	{0} days ago

{0}, {1} … sind Platzhalter (Zahlen, Namen), \n ist ein Zeilenumbruch, Zeilen mit # sind Kommentare.
Name einer neuen Sprache in der ersten Zeile, z. B.:  # Sprache: Español
Speichern als UTF-8. Danach in den Einstellungen „Übersetzungen neu laden“ – ein Neustart ist nicht nötig.
";

    private static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StudioInventory");
    private static string SettingsFile => Path.Combine(Dir, "language.txt");
    private static string RegionFile => Path.Combine(Dir, "region.txt");

    /// <summary>Gewählte Sprache dieses Rechners.</summary>
    public static string Saved
    {
        get
        {
            try
            {
                var v = File.Exists(SettingsFile) ? File.ReadAllText(SettingsFile).Trim() : German;
                return LangFile.IsMatch(v) ? v : German;
            }
            catch { return German; }
        }
        set
        {
            try { Directory.CreateDirectory(Dir); File.WriteAllText(SettingsFile, LangFile.IsMatch(value ?? "") ? value : German); }
            catch { }
        }
    }

    /// <summary>Gewählte Region für Datum/Zahlen („“ = passend zur Sprache).</summary>
    public static string SavedRegion
    {
        get { try { return File.Exists(RegionFile) ? File.ReadAllText(RegionFile).Trim() : ""; } catch { return ""; } }
        set { try { Directory.CreateDirectory(Dir); File.WriteAllText(RegionFile, value ?? ""); } catch { } }
    }

    /// <summary>Region, die zur Sprache passt, wenn keine eigene gewählt ist.</summary>
    public static string DefaultRegion(string lang) => lang switch { German => "de-DE", "fr" => "fr-FR", "nl" => "nl-NL", _ => "en-GB" };

    public static string Current { get; private set; } = German;
    public static bool IsEnglish => Current == English;
    /// <summary>Übersetzung aktiv (andere Sprache als Deutsch)?</summary>
    public static bool IsTranslating => Current != German;

    private static readonly Dictionary<string, string> Exact = new(StringComparer.Ordinal);
    private static readonly List<(Regex Rx, string Literal, string Target)> Patterns = new();
    private static ConcurrentDictionary<string, string> Cache = new(StringComparer.Ordinal);
    private static bool _installed;

    /// <summary>Beim Start aufrufen: Sprache und Region laden, Übersetzung aktivieren.</summary>
    public static void Init() => Apply(Saved, SavedRegion);

    /// <summary>
    /// Sprache/Region umschalten (ohne Neustart): Wörterbuch und Formate neu laden; das Hauptfenster baut sich danach neu auf
    /// (<see cref="MainWindow.Rebuild"/>), damit alle Texte aus den Quellen neu erscheinen.
    /// </summary>
    public static void Switch(string lang, string region)
    {
        Saved = lang;
        SavedRegion = region ?? "";
        Apply(lang, region);
    }

    private static void Apply(string lang, string region)
    {
        Current = Languages.Any(l => l.Code == lang) ? lang : German;
        MissingSet.Clear();
        Models.Fmt.SetRegion(string.IsNullOrWhiteSpace(region) ? DefaultRegion(Current) : region);
        var culture = Models.Fmt.UI;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        Exact.Clear();
        Patterns.Clear();
        Cache = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        LastError = "";
        if (IsTranslating)
        {
            try { Load(Current); } catch (Exception ex) { LastError = "Load: " + ex.Message; }
            if (!_installed) { Install(); _installed = true; }
        }
        Log($"Sprache={Current}, Region={Models.Fmt.Region}, Ressource={(ResourceFound ? "ok" : "–")}, Einträge={Exact.Count}, Muster={Patterns.Count} {LastError}");
    }

    /// <summary>
    /// Einzahl/Mehrzahl: „{0} Datei“ / „{0} Dateien“ je nach Anzahl wählen und übersetzen.
    /// (Für Deutsch und Englisch gilt dieselbe Regel: 1 = Einzahl, sonst Mehrzahl.)
    /// </summary>
    public static string N(int count, string singular, string plural, params object[] more)
    {
        var args = new object[] { count }.Concat(more ?? Array.Empty<object>()).ToArray();
        bool one = count == 1 || (Current == "fr" && count == 0);   // Französisch: 0 und 1 = Einzahl
        return F(one ? singular : plural, args);
    }

    public static bool ResourceFound { get; private set; }
    public static int Entries => Exact.Count + Patterns.Count;
    public static int Translated { get; private set; }
    public static int Handled { get; private set; }
    public static string LastError { get; private set; } = "";

    public static void LogPublic(string line) => Log(line);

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
    public static string Status => $"{Languages.FirstOrDefault(l => l.Code == Current).Name ?? Current} · {Models.Fmt.Region} · {Entries} · {Handled}/{Translated}"
        + (OwnEntries > 0 ? " · " + F("{0} eigene", OwnEntries) : "") + (LastError.Length > 0 ? " · " + LastError : "");

    /// <summary>Anzahl Einträge aus der eigenen Sprachdatei.</summary>
    public static int OwnEntries { get; private set; }

    private static string ReadEmbedded(string lang)
    {
        var asm = typeof(Loc).Assembly;
        var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Localization." + lang + ".txt", StringComparison.OrdinalIgnoreCase));
        using var s = name == null ? null : asm.GetManifestResourceStream(name);
        if (s == null) return null;
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    /// <summary>Eingebaute Sprachdatei, danach die eigene aus dem Sprachordner (überschreibt einzelne Einträge).</summary>
    private static void Load(string lang)
    {
        OwnEntries = 0;
        var builtIn = ReadEmbedded(lang);
        if (builtIn != null) { ResourceFound = true; Parse(builtIn, false); }
        bool any = builtIn != null;
        // erst der Programmordner, dann das Nutzerverzeichnis – später eingelesene Einträge haben Vorrang
        foreach (var dir in new[] { ProgramDir, ExternalDir })
        {
            var own = dir == null ? null : Path.Combine(dir, lang + ".txt");
            if (own == null || !File.Exists(own)) continue;
            any = true;
            // Die Datei im Ordner enthält ab 1.28.0 alle Texte – nur Abweichungen vom Programmstand zählen als eigene Einträge
            try { OwnEntries += Parse(File.ReadAllText(own), true, builtIn == null ? null : LocFiles.Entries(builtIn)); }
            catch (Exception ex) { LastError = "Eigene Sprachdatei: " + ex.Message; }
        }
        if (!any) LastError = "Keine Sprachdatei für „" + lang + "“";
    }

    private static int Parse(string content, bool own, Dictionary<string, string> same = null)
    {
        int n = 0;
        using var r = new StringReader(content);
        string line;
        while ((line = r.ReadLine()) != null)
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            if (same != null && same.TryGetValue(line[..tab], out var sv) && sv == line[(tab + 1)..]) continue;   // wie eingebaut
            var de = line[..tab].Replace("\\n", "\n");
            var en = line[(tab + 1)..].Replace("\\n", "\n");
            if (en.Trim().Length == 0) continue;   // noch nicht übersetzt (z. B. aus fehlend-en.txt kopiert)
            n++;
            if (de.Contains("{0}"))
            {
                // Platzhalter → Regex; das längste feste Stück dient als schneller Vorfilter (eigene Einträge zuerst)
                var parts = Regex.Split(de, @"\{\d\}");
                var rx = "^" + string.Concat(Regex.Split(de, @"(\{\d\})").Select(p =>
                    Regex.IsMatch(p, @"^\{\d\}$") ? $"(?<p{p[1]}>.*?)" : Regex.Escape(p))) + "$";
                var entry = (new Regex(rx, RegexOptions.Singleline | RegexOptions.Compiled), parts.OrderByDescending(p => p.Length).First(), en);
                if (own) { Patterns.RemoveAll(x => x.Rx.ToString() == rx); Patterns.Insert(0, entry); }
                else Patterns.Add(entry);
                // „Text: {0}“ bzw. „Text {0}“ → auch „Text:“/„Text“ allein (für zusammengesetzte Meldungen)
                foreach (var t in new[] { " {0}", "\n{0}", "\n\n{0}" })
                {
                    if (de.EndsWith(t) && en.EndsWith(t) && de.IndexOf('{') == de.Length - 3)
                        Exact.TryAdd(de[..^t.Length], en[..^t.Length]);
                }
            }
            else Exact[de] = en;
        }
        return n;
    }

    // ------------------------------------------------------------ fehlende Übersetzungen notieren

    private static readonly ConcurrentDictionary<string, byte> MissingSet = new(StringComparer.Ordinal);

    /// <summary>Liefert Texte aus den gespeicherten Daten (Gerätenamen, Beschreibungen …), die nicht als „fehlend“ gelten.</summary>
    public static Func<IEnumerable<string>> DataTexts { get; set; }

    /// <summary>Anzahl der in dieser Sitzung notierten Texte ohne Übersetzung.</summary>
    public static int MissingCount => MissingSet.Count;

    private static void NoteMissing(string text)
    {
        if (!IsTranslating || text.Length < 2 || text.Length > 200 || MissingSet.Count > 5000) return;
        if (!text.Any(char.IsLower) || text.Contains("://") || text.Contains('\\') || text.Contains('@')) return;
        if (Regex.IsMatch(text, @"\.[A-Za-z0-9]{2,4}$") && !text.Contains(' ')) return;      // Dateiname
        MissingSet.TryAdd(text, 0);
    }

    private static string MissingFile => ExternalDir == null ? null : Path.Combine(ExternalDir, "fehlend-" + Current + ".txt");

    /// <summary>
    /// Notierte Texte ohne Übersetzung in „Localization\fehlend-&lt;code&gt;.txt“ schreiben: bereits vorhandene Zeilen bleiben,
    /// inzwischen übersetzte fallen weg, Daten (Gerätenamen, Beschreibungen …) werden ausgefiltert.
    /// </summary>
    public static void FlushMissing()
    {
        var file = MissingFile;
        if (file == null || !IsTranslating) return;
        try
        {
            var data = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                foreach (var d in DataTexts?.Invoke() ?? Enumerable.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(d)) continue;
                    data.Add(d.Trim());
                    foreach (var part in Regex.Split(d, @"\r?\n|  ·  | · | – |, |(?<=[.!?…])\s+")) if (part.Trim().Length > 0) data.Add(part.Trim());
                }
            }
            catch { }
            // bereits übersetzte Texte (z. B. erneut an Loc.T gegeben) sind keine fehlenden Übersetzungen
            foreach (var v in Exact.Values) if (!string.IsNullOrWhiteSpace(v)) data.Add(v.Trim());
            var existing = new List<string>();
            if (File.Exists(file))
                foreach (var line in File.ReadAllLines(file))
                {
                    if (line.StartsWith('#') || line.Length == 0) continue;
                    var key = line.Split('\t')[0].Replace("\\n", "\n");
                    if (TranslateCoreNoNote(key) == key && !data.Contains(key)) existing.Add(key);
                }
            var all = existing.Concat(MissingSet.Keys.Where(k => !data.Contains(k.Trim()) && TranslateCoreNoNote(k) == k))
                .Select(k => k.Trim()).Where(k => k.Length > 1).Distinct(StringComparer.Ordinal)
                .OrderBy(k => k, StringComparer.CurrentCultureIgnoreCase).ToList();
            var header = $"# Texte ohne Übersetzung ({Current}) – rechte Spalte nach dem Tabulator ergänzen und die Zeilen in {Current}.txt kopieren.\n" +
                         "# Gerätenamen, Beschreibungen und andere eigene Daten sind ausgefiltert; was trotzdem keine Übersetzung braucht, einfach löschen.\n";
            var content = header + string.Concat(all.Select(k => k.Replace("\n", "\\n") + "\t\n"));
            if (!File.Exists(file) || File.ReadAllText(file) != content)
            {
                Directory.CreateDirectory(ExternalDir);
                File.WriteAllText(file, content);
            }
        }
        catch (Exception ex) { Log("fehlend: " + ex.Message); }
    }

    private static bool _noNote;
    private static string TranslateCoreNoNote(string text)
    {
        _noNote = true;
        try { return TranslateCore(text); } finally { _noNote = false; }
    }

    /// <summary>Text übersetzen (bei Deutsch unverändert). Unbekannte Texte bleiben, wie sie sind.</summary>
    public static string T(string text)
    {
        if (!IsTranslating || string.IsNullOrEmpty(text)) return text;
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
        foreach (var sep in new[] { "\n", "  ·  ", " · ", " – ", ", " })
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
        // nur unteilbare Texte notieren (Teile mehrteiliger Texte werden einzeln notiert)
        if (!_noNote && sentences.Length <= 1 && !new[] { "\n", " · ", " – " }.Any(x => text.Contains(x, StringComparison.Ordinal)))
            NoteMissing(text.Trim());
        return text;
    }

    // ================================================================== automatische Übersetzung der Oberfläche

    private static readonly DependencyProperty DoneProperty =
        DependencyProperty.RegisterAttached("LocDone", typeof(bool), typeof(Loc), new PropertyMetadata(false));

    private static readonly FrameworkElement LayoutProbe = new();
    private static System.Windows.Threading.DispatcherTimer _timer;
    private static bool _dirty = true;

    /// <summary>
    /// Übersetzung der Oberfläche: Nach jedem Layout-Durchgang (neue Seite, neue Zeilen, geänderte Texte, Popups)
    /// werden alle sichtbaren Fenster und Popups durchlaufen und noch deutsche Texte ersetzt. „Loaded“-Ereignisse
    /// reichen dafür nicht – WPF sendet sie nur an Elemente mit eigenem Handler.
    /// </summary>
    private static void Install()
    {
        // Synchron nach jedem Layout-Durchgang – noch bevor WPF das Bild zeichnet. So erscheinen neue Seiten,
        // Dialoge und Zeilen gleich auf Englisch, ohne kurz die deutschen Texte zu zeigen.
        LayoutProbe.LayoutUpdated += (_, _) => WalkAll();
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) => WalkAll()), true);
        EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.ToolTipOpeningEvent, new ToolTipEventHandler(OnToolTip), true);
        _timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background)
        { Interval = TimeSpan.FromMilliseconds(400) };   // Sicherheitsnetz (z. B. Popups ohne eigenen Layout-Durchgang)
        _timer.Tick += (_, _) => { if (_dirty) WalkAll(); };
        _timer.Start();
    }

    private static bool _walking;

    private static void WalkAll()
    {
        if (_walking || !IsTranslating) return;
        _walking = true;
        _dirty = false;
        try
        {
            foreach (PresentationSource src in PresentationSource.CurrentSources)
                if (src.RootVisual is DependencyObject root) Walk(root);
        }
        catch (Exception ex) { if (LastError.Length == 0) { LastError = ex.GetType().Name + ": " + ex.Message; Log("Walk: " + ex); } }
        finally { _walking = false; }
    }

    /// <summary>Bereich nicht übersetzen (z. B. Hilfetexte, die schon in der gewählten Sprache vorliegen).</summary>
    public static readonly DependencyProperty SkipProperty =
        DependencyProperty.RegisterAttached("Skip", typeof(bool), typeof(Loc), new PropertyMetadata(false));
    public static void SetSkip(DependencyObject d, bool v) => d.SetValue(SkipProperty, v);
    public static bool GetSkip(DependencyObject d) => (bool)d.GetValue(SkipProperty);

    private static void Walk(DependencyObject d)
    {
        if (d is FrameworkElement fe)
        {
            if ((bool)fe.GetValue(SkipProperty)) return;
            Apply(fe);
        }
        int n;
        try { n = VisualTreeHelper.GetChildrenCount(d); } catch { return; }
        for (int i = 0; i < n; i++) Walk(VisualTreeHelper.GetChild(d, i));
    }

    private static void OnToolTip(object sender, ToolTipEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.ToolTip is string s)
        {
            var t = T(s);
            if (t != s) fe.ToolTip = t;
        }
    }


    private static readonly DependencyProperty SeenProperty =
        DependencyProperty.RegisterAttached("LocSeen", typeof(object), typeof(Loc), new PropertyMetadata(null));

    /// <summary>Wert, der zuletzt geprüft wurde – unverändert = nichts zu tun (schneller Durchlauf).</summary>
    private static object Key(FrameworkElement fe) => fe switch
    {
        TextBlock tb => tb.Text,
        TextBox box => box.Tag,
        PasswordBox pb => pb.Tag,
        HeaderedItemsControl h => h.Header,
        HeaderedContentControl hc => hc.Header,
        Window w => w.Title,
        ContentControl c => c.Content,
        _ => null
    };

    private static void Apply(FrameworkElement fe)
    {
        var key = Key(fe);
        if (key != null && ReferenceEquals(fe.GetValue(SeenProperty), key)) return;   // Tooltips: siehe OnToolTip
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
                    TranslateProp(hic, HeaderedItemsControl.HeaderProperty);
                    break;
                case HeaderedContentControl hcc:
                    if (hcc.Header is string h && !BindingOperations.IsDataBound(hcc, HeaderedContentControl.HeaderProperty)) hcc.Header = T(h);
                    break;
                case Window w:
                    TranslateProp(w, Window.TitleProperty);
                    break;
                case ContentControl cc when cc is not Window:
                    TranslateProp(cc, ContentControl.ContentProperty);
                    break;
            }
            var after = Key(fe);
            if (after != null) fe.SetValue(SeenProperty, after);
        }
        catch (Exception ex)
        {
            // Übersetzung darf nie die Oberfläche stören – nur protokollieren
            if (LastError.Length == 0) { LastError = ex.GetType().Name + ": " + ex.Message; Log("OnLoaded: " + ex); }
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
    }

    private static void TranslateProp(DependencyObject d, DependencyProperty p, object unused = null)
    {
        if (BindingOperations.IsDataBound(d, p)) return;
        if (d.GetValue(p) is string s)
        {
            var t = T(s);
            if (t != s) d.SetValue(p, t);
        }
    }

    /// <summary>Alle Läufe eines FlowDocuments übersetzen (PDF-Berichte).</summary>
    public static void TranslateDocument(FlowDocument doc)
    {
        if (!IsTranslating || doc == null || (bool)doc.GetValue(SkipProperty)) return;
        // erst alle Textstücke einsammeln, dann ändern – Änderungen während der Aufzählung sind nicht erlaubt
        foreach (var run in Runs(doc.Blocks).ToList()) run.Text = T(run.Text);
    }

    private static IEnumerable<Run> InlineRuns(IEnumerable<Inline> inlines)
    {
        foreach (var i in inlines.ToList())
        {
            if (i is Run r) yield return r;
            else if (i is Span sp) foreach (var x in InlineRuns(sp.Inlines)) yield return x;
        }
    }

    private static IEnumerable<Run> Runs(IEnumerable<Block> blocks)
    {
        foreach (var b in blocks.ToList())
        {
            switch (b)
            {
                case Paragraph p:
                    foreach (var r in InlineRuns(p.Inlines)) yield return r;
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
    public static MessageBoxResult Show(string text, string caption, MessageBoxButton b, MessageBoxImage i) =>
        Views.Toast.TryInstead(null, text, caption, b, i) ? MessageBoxResult.OK : MessageBox.Show(Loc.T(text), Loc.T(caption), b, i);
    public static MessageBoxResult Show(string text, string caption, MessageBoxButton b, MessageBoxImage i, MessageBoxResult d) => MessageBox.Show(Loc.T(text), Loc.T(caption), b, i, d);
    public static MessageBoxResult Show(Window owner, string text) => MessageBox.Show(owner, Loc.T(text));
    public static MessageBoxResult Show(Window owner, string text, string caption) => MessageBox.Show(owner, Loc.T(text), Loc.T(caption));
    public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton b) => MessageBox.Show(owner, Loc.T(text), Loc.T(caption), b);
    public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton b, MessageBoxImage i) =>
        Views.Toast.TryInstead(owner, text, caption, b, i) ? MessageBoxResult.OK : MessageBox.Show(owner, Loc.T(text), Loc.T(caption), b, i);
    public static MessageBoxResult Show(Window owner, string text, string caption, MessageBoxButton b, MessageBoxImage i, MessageBoxResult d) => MessageBox.Show(owner, Loc.T(text), Loc.T(caption), b, i, d);
}
