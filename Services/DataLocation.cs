using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows.Threading;

namespace FUStudioInventar.Services;

/// <summary>
/// Ort des Datenordners. Die Einstellung liegt lokal auf jedem Rechner
/// (%LOCALAPPDATA%\FUStudioInventar\datenordner.txt), damit z. B. ein Synology-Drive-Ordner
/// auf jedem PC unter einem anderen Pfad liegen darf.
/// Ab 1.32.0 liegt der Standard-Datenordner im AppData-Ordner des Benutzers
/// (%APPDATA%\FUStudioInventar\Data); daneben die Ablageordner (Rechnungen, Manuals …), Localization und Skins.
/// So funktioniert das Programm auch, wenn es (per Installer) unter „Programme“ liegt.
/// </summary>
public static class DataLocation
{
    /// <summary>Lokale Einstellungen dieses Rechners (Datenordner-Verweis, Sprache, Skin …).</summary>
    public static string SettingsDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FUStudioInventar");

    /// <summary>Projektordner im AppData-Ordner des Benutzers (Roaming).</summary>
    public static string UserProjectDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FUStudioInventar");

    /// <summary>Standard-Datenordner: %APPDATA%\FUStudioInventar\Data.</summary>
    public static string DefaultDir => Path.Combine(UserProjectDir, DataFolderName);

    /// <summary>Standard-Datenordner bis 1.31: %LOCALAPPDATA%\FUStudioInventar.</summary>
    private static string OldDefaultDir => SettingsDir;

    private static string ConfigFile => Path.Combine(SettingsDir, "datenordner.txt");

    /// <summary>
    /// Einmalig: Daten aus dem alten Standardordner (%LOCALAPPDATA%\FUStudioInventar) in den neuen
    /// (%APPDATA%\FUStudioInventar\Data) verschieben – nur wenn kein eigener Datenordner gewählt ist.
    /// </summary>
    public static void MigrateOldDefault()
    {
        try
        {
            if (Configured != null) return;
            var oldDb = Path.Combine(OldDefaultDir, "inventar.db");
            if (!File.Exists(oldDb) || File.Exists(Path.Combine(DefaultDir, "inventar.db"))) return;
            Directory.CreateDirectory(DefaultDir);
            foreach (var f in Directory.GetFiles(OldDefaultDir, "inventar*"))
                File.Move(f, Path.Combine(DefaultDir, Path.GetFileName(f)));
            foreach (var d in new[] { "images", "files", "Backups" })
            {
                var src = Path.Combine(OldDefaultDir, d);
                var dst = Path.Combine(DefaultDir, d);
                if (Directory.Exists(src) && !Directory.Exists(dst)) Directory.Move(src, dst);
            }
        }
        catch (Exception ex) { Debug.WriteLine("Datenordner-Umzug: " + ex.Message); }
    }

    /// <summary>Vom Benutzer gewählter Ordner oder null (= Standardordner).</summary>
    public static string Configured
    {
        get
        {
            try
            {
                if (!File.Exists(ConfigFile)) return null;
                var v = File.ReadAllText(ConfigFile, Encoding.UTF8).Trim();
                return string.IsNullOrEmpty(v) ? null : v;
            }
            catch { return null; }
        }
    }

    public static string Current => Configured ?? DefaultDir;

    /// <summary>Neuer Name des Datenordners im Projektordner (bis 1.20: „FUStudioInventar-Daten“).</summary>
    public const string DataFolderName = "Data";
    private static readonly string[] OldDataFolderNames = { "FUStudioInventar-Daten" };

    /// <summary>
    /// Wurde der Datenordner umbenannt (z. B. „FUStudioInventar-Daten“ → „Data“, auch per Synchronisation von einem
    /// anderen Rechner), wird der neue Ordner gefunden und die lokale Einstellung angepasst.
    /// </summary>
    public static string FindRenamed(string dir)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dir) || Directory.Exists(dir)) return null;
            var parent = Path.GetDirectoryName(Path.GetFullPath(dir).TrimEnd('\\', '/'));
            if (parent == null || !Directory.Exists(parent)) return null;
            var name = Path.GetFileName(Path.GetFullPath(dir).TrimEnd('\\', '/'));
            foreach (var candidate in new[] { DataFolderName }.Concat(OldDataFolderNames))
            {
                if (string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase)) continue;
                var alt = Path.Combine(parent, candidate);
                if (File.Exists(Path.Combine(alt, "inventar.db"))) return alt;
            }
        }
        catch { }
        return null;
    }

    public static bool IsDefault(string dir) =>
        string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(DefaultDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    public static void Set(string dir)
    {
        Directory.CreateDirectory(SettingsDir);
        if (string.IsNullOrWhiteSpace(dir) || IsDefault(dir))
        {
            if (File.Exists(ConfigFile)) File.Delete(ConfigFile);
        }
        else File.WriteAllText(ConfigFile, Path.GetFullPath(dir), Encoding.UTF8);
    }

    /// <summary>Von Synology Drive (oder anderen Sync-Diensten) angelegte Konfliktkopien der Datenbank.</summary>
    public static List<string> FindConflictCopies(string dir)
    {
        var list = new List<string>();
        try
        {
            foreach (var f in Directory.GetFiles(dir, "inventar*"))
            {
                var name = Path.GetFileName(f);
                if (name.Equals("inventar.db", StringComparison.OrdinalIgnoreCase)) continue;
                var lower = name.ToLowerInvariant();
                if (lower.EndsWith(".lock") || lower.EndsWith(".tmp")) continue;
                if (lower.Contains("conflict") || lower.Contains("konflikt") || lower.Contains("_conflicted"))
                    list.Add(name);
            }
        }
        catch { }
        return list;
    }

    /// <summary>Neustart der App (nach dem Wechsel des Datenordners).</summary>
    public static void Restart()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe)) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
        }
        catch { }
        System.Windows.Application.Current.Shutdown();
    }
}

/// <summary>
/// Sperrdatei im Datenordner: zeigt anderen Rechnern, dass das Inventar gerade geöffnet ist.
/// Wird alle 3 Minuten aufgefrischt; älter als 12 Minuten gilt als verwaist.
/// </summary>
public static class InstanceLock
{
    public const string FileName = "inventar.lock";
    private static readonly TimeSpan Heartbeat = TimeSpan.FromMinutes(3);
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(12);

    private static string _path;
    private static DateTime _started;
    private static DispatcherTimer _timer;

    public sealed class Info
    {
        public string Machine { get; init; } = "";
        public string User { get; init; } = "";
        public int Pid { get; init; }
        public DateTime Started { get; init; }
        public DateTime LastSeen { get; init; }
        public bool IsThisMachine => string.Equals(Machine, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
        public bool IsStale => DateTime.Now - LastSeen > StaleAfter;
    }

    public static Info Read(string dataDir)
    {
        try
        {
            var p = Path.Combine(dataDir, FileName);
            if (!File.Exists(p)) return null;
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in File.ReadAllLines(p, Encoding.UTF8))
            {
                int i = line.IndexOf('=');
                if (i > 0) d[line[..i].Trim()] = line[(i + 1)..].Trim();
            }
            DateTime T(string k) => d.TryGetValue(k, out var v) && DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var t) ? t.ToLocalTime() : DateTime.MinValue;
            return new Info
            {
                Machine = d.GetValueOrDefault("machine", ""),
                User = d.GetValueOrDefault("user", ""),
                Pid = int.TryParse(d.GetValueOrDefault("pid", "0"), out var pid) ? pid : 0,
                Started = T("started"),
                LastSeen = T("lastseen"),
            };
        }
        catch { return null; }
    }

    /// <summary>Läuft der Prozess aus der Sperrdatei (auf diesem Rechner) noch?</summary>
    public static bool IsProcessAlive(Info info)
    {
        if (info == null || info.Pid <= 0 || info.Pid == Environment.ProcessId) return false;
        try
        {
            var p = Process.GetProcessById(info.Pid);
            return !p.HasExited && p.ProcessName.Contains("FUStudioInventar", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    public static void Acquire(string dataDir)
    {
        _path = Path.Combine(dataDir, FileName);
        _started = DateTime.Now;
        Write();
        _timer = new DispatcherTimer { Interval = Heartbeat };
        _timer.Tick += (_, _) => Write();
        _timer.Start();
    }

    private static void Write()
    {
        if (_path == null) return;
        try
        {
            File.WriteAllText(_path,
                "# FU Studio Inventar – zeigt an, dass das Inventar geöffnet ist. Kann gelöscht werden, wenn die App nirgends läuft.\r\n" +
                $"machine={Environment.MachineName}\r\nuser={Environment.UserName}\r\npid={Environment.ProcessId}\r\n" +
                $"started={_started.ToUniversalTime():o}\r\nlastseen={DateTime.UtcNow:o}\r\n", Encoding.UTF8);
        }
        catch { /* Ordner evtl. kurz nicht erreichbar */ }
    }

    public static void Release()
    {
        _timer?.Stop();
        if (_path == null) return;
        try
        {
            var info = Read(Path.GetDirectoryName(_path));
            if (info != null && info.IsThisMachine && info.Pid == Environment.ProcessId) File.Delete(_path);
        }
        catch { }
        _path = null;
    }
}
