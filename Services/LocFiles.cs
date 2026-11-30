using System.Text;

namespace FUStudioInventar.Services;

/// <summary>
/// Sprach- und Hilfedateien im Ordner Localization (ab 1.28.0): Die eingebauten Dateien (de/en/fr/nl.txt und
/// help-xx.md) liegen dort vollständig und dürfen bearbeitet werden. Bei jedem Start werden sie mit dem Stand des
/// Programms abgeglichen – <b>eigene Änderungen bleiben erhalten</b>, neue und geänderte Programmtexte kommen hinzu.
/// <para>Dafür liegt im Unterordner <c>_original</c> der zuletzt ausgelieferte Stand. Ein Eintrag gilt als selbst
/// geändert, wenn er sich von diesem Stand unterscheidet (oder es noch keinen Stand gibt, z. B. bei einer bisherigen
/// eigenen en.txt mit einzelnen Korrekturen).</para>
/// <para>Hilfedateien werden als Ganzes behandelt: Ist help-xx.md unverändert, wird sie erneuert; ist sie selbst
/// bearbeitet, bleibt sie, und der neue Programmstand liegt daneben als help-xx.neu.md.</para>
/// </summary>
public static class LocFiles
{
    public const string OriginalDir = "_original";
    private const string StandPrefix = "# Programmstand: ";

    private static Version AppVersion => typeof(LocFiles).Assembly.GetName().Version ?? new Version(0, 0);

    public static void Sync(string dir, IEnumerable<string> languages, Func<string, string> readTxt, Func<string, string> readHelp)
    {
        var orig = Path.Combine(dir, OriginalDir);
        Directory.CreateDirectory(orig);
        foreach (var lang in languages)
        {
            try { SyncTxt(dir, orig, lang, readTxt(lang)); } catch (Exception ex) { Loc.LogPublic($"Sprachdatei {lang}: {ex.Message}"); }
            try { SyncHelp(dir, orig, lang, readHelp(lang)); } catch (Exception ex) { Loc.LogPublic($"Hilfedatei {lang}: {ex.Message}"); }
        }
    }

    /// <summary>Ein älteres Programm (anderer Rechner) überschreibt keinen neueren Stand.</summary>
    private static bool NewerStandExists(string origFile)
    {
        try
        {
            if (!File.Exists(origFile)) return false;
            var first = File.ReadLines(origFile).FirstOrDefault() ?? "";
            if (!first.StartsWith(StandPrefix)) return false;
            return Version.TryParse(first[StandPrefix.Length..].Trim(), out var v) && v > AppVersion;
        }
        catch { return false; }
    }

    private static string Stamp(string content) => StandPrefix + AppVersion.ToString(3) + "\n" + content;
    private static string Unstamp(string content) =>
        content != null && content.StartsWith(StandPrefix) ? content[(content.IndexOf('\n') + 1)..] : content;

    // ------------------------------------------------------------ Sprachdateien (Eintrag für Eintrag)

    /// <summary>Einträge einer Sprachdatei (deutscher Text → Übersetzung; letzter gewinnt, wie beim Laden).</summary>
    internal static Dictionary<string, string> Entries(string content)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(content)) return d;
        foreach (var raw in content.Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.Length == 0 || raw.StartsWith('#')) continue;
            var tab = raw.IndexOf('\t');
            if (tab <= 0) continue;
            d[raw[..tab]] = raw[(tab + 1)..];
        }
        return d;
    }

    private static void SyncTxt(string dir, string orig, string lang, string builtIn)
    {
        if (builtIn == null) return;
        var file = Path.Combine(dir, lang + ".txt");
        var origFile = Path.Combine(orig, lang + ".txt");
        if (NewerStandExists(origFile)) return;

        var n = Entries(builtIn);
        string userText = File.Exists(file) ? File.ReadAllText(file) : null;
        string baseText = File.Exists(origFile) ? Unstamp(File.ReadAllText(origFile)) : null;
        var u = Entries(userText);
        var b = baseText == null ? null : Entries(baseText);

        // selbst geändert: anders als der zuletzt ausgelieferte Stand (ohne Stand: alles, was in der eigenen Datei steht)
        bool Changed(string k) => u.TryGetValue(k, out var uv) && (b == null || !b.TryGetValue(k, out var bv) || bv != uv);

        var sb = new StringBuilder();
        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in builtIn.Replace("\r\n", "\n").Split('\n'))
        {
            if (raw.Length == 0 || raw.StartsWith('#')) { sb.Append(raw).Append('\n'); continue; }
            var tab = raw.IndexOf('\t');
            if (tab <= 0) { sb.Append(raw).Append('\n'); continue; }
            var k = raw[..tab];
            if (!written.Add(k)) continue;                              // doppelte Einträge zusammenfassen
            sb.Append(k).Append('\t').Append(Changed(k) ? u[k] : n[k]).Append('\n');
        }
        var extra = u.Keys.Where(k => !n.ContainsKey(k) && Changed(k)).ToList();
        if (extra.Count > 0)
        {
            sb.Append("\n# --- eigene Einträge (nicht im Programm enthalten)\n");
            foreach (var k in extra) sb.Append(k).Append('\t').Append(u[k]).Append('\n');
        }
        var merged = sb.ToString().TrimEnd('\n') + "\n";
        if (userText == null || Norm(userText) != Norm(merged)) File.WriteAllText(file, merged, new UTF8Encoding(false));
        var stamped = Stamp(builtIn);
        if (!File.Exists(origFile) || File.ReadAllText(origFile) != stamped) File.WriteAllText(origFile, stamped, new UTF8Encoding(false));
    }

    // ------------------------------------------------------------ Hilfedateien (als Ganzes)

    private static void SyncHelp(string dir, string orig, string lang, string builtIn)
    {
        if (builtIn == null) return;
        var file = Path.Combine(dir, "help-" + lang + ".md");
        var newFile = Path.Combine(dir, "help-" + lang + ".neu.md");
        var origFile = Path.Combine(orig, "help-" + lang + ".md");
        if (NewerStandExists(origFile)) return;

        string userText = File.Exists(file) ? File.ReadAllText(file) : null;
        string baseText = File.Exists(origFile) ? Unstamp(File.ReadAllText(origFile)) : null;

        if (userText == null || (baseText != null && Norm(userText) == Norm(baseText)))
        {
            // nicht selbst bearbeitet → Programmstand übernehmen
            if (userText == null || Norm(userText) != Norm(builtIn)) File.WriteAllText(file, builtIn, new UTF8Encoding(false));
            if (File.Exists(newFile)) File.Delete(newFile);
        }
        else if (Norm(userText) != Norm(builtIn))
        {
            // selbst bearbeitet → behalten, neuen Programmstand daneben ablegen
            if (!File.Exists(newFile) || Norm(File.ReadAllText(newFile)) != Norm(builtIn)) File.WriteAllText(newFile, builtIn, new UTF8Encoding(false));
        }
        else if (File.Exists(newFile)) File.Delete(newFile);

        var stamped = Stamp(builtIn);
        if (!File.Exists(origFile) || File.ReadAllText(origFile) != stamped) File.WriteAllText(origFile, stamped, new UTF8Encoding(false));
    }

    private static string Norm(string s) => (s ?? "").Replace("\r\n", "\n").TrimEnd();
}
