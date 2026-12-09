using System.Diagnostics;
using System.Text;

namespace StudioInventory.Services;

/// <summary>
/// Übernahme aus der Zeit vor dem Namen StudioInventory (bis 1.39.x). Die alten Namen stehen nur hier,
/// damit vorhandene Daten, Einstellungen und Sicherungen beim ersten Start von 1.40.0 automatisch übernommen werden.
/// </summary>
public static class LegacyNames
{
    /// <summary>Alter Ordnername in AppData, im Projektordner und in Pfaden.</summary>
    public const string OldFolder = "FUStudioInventar";
    /// <summary>Alter Name des Datenordners im Projektordner (bis 1.20).</summary>
    public const string OldDataFolder = "FUStudioInventar-Daten";
    /// <summary>Alter Name der Handy-Kopie in Google Drive.</summary>
    public const string OldPhoneZip = "FUStudioInventar-Handy.zip";
    /// <summary>Alter Name des Ordners im zweiten Sicherungsziel.</summary>
    public const string OldBackupRoot = "FUStudioInventar-Sicherung";
    /// <summary>Bisheriger Schlüsselzusatz für verschlüsselte Zugangsdaten (DPAPI).</summary>
    public static readonly byte[] OldEntropy = Encoding.UTF8.GetBytes("FUStudioInventar.ApiKey.v1");

    /// <summary>Altes Standard-Kürzel der Seitenleiste – gilt jetzt als „kein Kürzel“ (DoeKlong-Symbol).</summary>
    public static bool IsOldDefaultShort(string v) => string.Equals(v?.Trim(), "FU", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Einmalig beim Start (vor allem anderen): %LOCALAPPDATA%\…\ und %APPDATA%\…\ unter dem neuen Namen
    /// weiterführen und einen Datenordner-Verweis anpassen, dessen Projektordner umbenannt wurde.
    /// </summary>
    public static void Migrate()
    {
        foreach (var sf in new[] { Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData })
        {
            try
            {
                var root = Environment.GetFolderPath(sf);
                var oldDir = Path.Combine(root, OldFolder);
                var newDir = Path.Combine(root, "StudioInventory");
                if (!Directory.Exists(oldDir) || Directory.Exists(newDir)) continue;
                try { Directory.Move(oldDir, newDir); }
                catch { CopyDir(oldDir, newDir); }   // z. B. wenn eine Datei gerade benutzt wird – Original bleibt liegen
            }
            catch (Exception ex) { Debug.WriteLine("Umzug AppData: " + ex.Message); }
        }
        FixConfiguredPath();
    }

    /// <summary>
    /// Zeigt der gewählte Datenordner (z. B. Synology Drive) noch auf …\FUStudioInventar\…, der Ordner wurde aber
    /// in StudioInventory umbenannt (auch per Synchronisation von einem anderen Rechner), wird der Verweis angepasst.
    /// </summary>
    public static void FixConfiguredPath()
    {
        try
        {
            var dir = DataLocation.Configured;
            if (dir == null || Directory.Exists(dir)) return;
            var renamed = ReplaceSegment(dir);
            if (renamed != null && Directory.Exists(renamed)) { DataLocation.Set(renamed); return; }
            // Projektordner wurde nicht nur umbenannt, sondern auch verschoben (z. B. von …\SynologyDrive\Mucke\FUStudioInventar
            // nach …\SynologyDrive\Claude\StudioInventory): in der Nähe des alten Pfads nach dem Datenordner suchen.
            if (FindMoved(dir) is string moved) DataLocation.Set(moved);
        }
        catch (Exception ex) { Debug.WriteLine("Datenordner-Verweis: " + ex.Message); }
    }

    /// <summary>
    /// Sucht ab dem nächsten noch vorhandenen übergeordneten Ordner des alten Pfads (bis zu 4 Ebenen tief) nach
    /// einem Projektordner „StudioInventory“ oder „FUStudioInventar“ mit dem Datenordner und inventar.db.
    /// Liefert nur dann einen Treffer, wenn er eindeutig ist (bevorzugt StudioInventory).
    /// </summary>
    public static string FindMoved(string dir)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dir)) return null;
            var full = Path.GetFullPath(dir).TrimEnd('\\', '/');
            var dataName = Path.GetFileName(full);
            var start = Path.GetDirectoryName(full);
            while (start != null && !Directory.Exists(start)) start = Path.GetDirectoryName(start);
            if (start == null) return null;
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\');
            // nicht von der Laufwerkswurzel oder dem ganzen Benutzerordner aus suchen
            if (Path.GetPathRoot(start)?.TrimEnd('\\') == start.TrimEnd('\\')) return null;
            var searchProfile = string.Equals(start.TrimEnd('\\'), profile, StringComparison.OrdinalIgnoreCase);
            if (profile.StartsWith(start.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return null;

            var dataNames = new[] { dataName, DataLocation.DataFolderName, OldDataFolder }
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var hits = new List<string>();
            var queue = new Queue<(string Path, int Depth)>();
            queue.Enqueue((start, 0));
            while (queue.Count > 0 && hits.Count < 5)
            {
                var (cur, depth) = queue.Dequeue();
                string[] subs;
                try { subs = Directory.GetDirectories(cur); } catch { continue; }
                foreach (var sub in subs)
                {
                    var n = Path.GetFileName(sub);
                    if (n.StartsWith(".") || n.StartsWith("$")) continue;
                    if (searchProfile && depth == 0 && (n.Equals("AppData", StringComparison.OrdinalIgnoreCase))) continue;
                    try { if ((new DirectoryInfo(sub).Attributes & (FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue; } catch { continue; }
                    if (n.Equals("StudioInventory", StringComparison.OrdinalIgnoreCase) || n.Equals(OldFolder, StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var dn in dataNames)
                        {
                            var cand = Path.Combine(sub, dn);
                            if (File.Exists(Path.Combine(cand, "inventar.db"))) { hits.Add(cand); break; }
                        }
                        continue;
                    }
                    if (depth < 3) queue.Enqueue((sub, depth + 1));
                }
            }
            var preferred = hits.Where(h => h.Split('\\').Any(p => p.Equals("StudioInventory", StringComparison.OrdinalIgnoreCase))).ToList();
            if (preferred.Count == 1) return preferred[0];
            if (preferred.Count == 0 && hits.Count == 1) return hits[0];
        }
        catch (Exception ex) { Debug.WriteLine("Datenordner suchen: " + ex.Message); }
        return null;
    }

    /// <summary>Pfad mit dem neuen statt dem alten Ordnernamen (oder null, wenn er nicht vorkommt).</summary>
    public static string ReplaceSegment(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        var parts = path.Split('\\', '/');
        var hit = false;
        for (var i = 0; i < parts.Length; i++)
            if (string.Equals(parts[i], OldFolder, StringComparison.OrdinalIgnoreCase)) { parts[i] = "StudioInventory"; hit = true; }
        return hit ? string.Join("\\", parts) : null;
    }

    private static void CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (var f in Directory.GetFiles(src))
            try { File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), false); } catch { }
        foreach (var d in Directory.GetDirectories(src))
            CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
    }
}
