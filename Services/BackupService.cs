using System.Globalization;

namespace FUStudioInventar.Services;

/// <summary>
/// Automatische Sicherung der Datenbank: beim Beenden wird eine datierte Kopie in
/// &lt;Datenordner&gt;\Backups abgelegt (nur wenn sich seit der letzten Sicherung etwas geändert hat).
/// Es werden die letzten N Sicherungen behalten.
/// </summary>
public static class BackupService
{
    public const string FolderName = "Backups";
    private const string OldFolderName = "Sicherungen";

    /// <summary>Bis 1.20: Unterordner „Sicherungen“ – einmalig in „Backups“ umbenennen bzw. zusammenführen.</summary>
    public static void MigrateFolder()
    {
        try
        {
            var old = Path.Combine(App.Db.DataDir, OldFolderName);
            if (!Directory.Exists(old)) return;
            var target = Folder;
            if (!Directory.Exists(target)) { Directory.Move(old, target); return; }
            foreach (var f in Directory.GetFiles(old))
            {
                var dest = Path.Combine(target, Path.GetFileName(f));
                if (!File.Exists(dest)) File.Move(f, dest);
            }
            if (!Directory.EnumerateFileSystemEntries(old).Any()) Directory.Delete(old);
        }
        catch { /* z. B. Datei gerade gesperrt – beim nächsten Start erneut */ }
    }
    private const string Prefix = "inventar_";

    public static string Folder => Path.Combine(App.Db.DataDir, FolderName);

    public static bool Enabled
    {
        get => App.Db.GetMeta("autobackup") != "0";
        set => App.Db.SetMeta("autobackup", value ? "1" : "0");
    }

    public static int Keep
    {
        get => int.TryParse(App.Db.GetMeta("autobackup_keep"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n is >= 1 and <= 100 ? n : 10;
        set => App.Db.SetMeta("autobackup_keep", Math.Clamp(value, 1, 100).ToString(CultureInfo.InvariantCulture));
    }

    public sealed class BackupFile
    {
        public string Path { get; init; } = "";
        public DateTime Created { get; init; }
        public long Size { get; init; }
        public string Label => Created.ToString("dd.MM.yyyy  HH:mm", CultureInfo.GetCultureInfo("de-DE"))
                               + "   ·   " + Models.Fmt.Size(Size)
                               + (System.IO.Path.GetFileName(Path).Contains("vor-wiederherstellung") ? "   ·   vor Wiederherstellung" : "")
                               + (System.IO.Path.GetFileName(Path).Contains("manuell") ? "   ·   manuell" : "");
    }

    public static List<BackupFile> List()
    {
        try
        {
            if (!Directory.Exists(Folder)) return new List<BackupFile>();
            return Directory.GetFiles(Folder, Prefix + "*.db")
                .Select(f => new FileInfo(f))
                .Select(fi => new BackupFile { Path = fi.FullName, Created = fi.LastWriteTime, Size = fi.Length })
                .OrderByDescending(b => b.Created)
                .ToList();
        }
        catch { return new List<BackupFile>(); }
    }

    public static DateTime? LastBackup => List().FirstOrDefault()?.Created;

    /// <summary>Sicherung erstellen. suffix: z. B. "manuell" oder "vor-wiederherstellung".</summary>
    public static string Create(string suffix = null)
    {
        Directory.CreateDirectory(Folder);
        var name = Prefix + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)
                   + (string.IsNullOrEmpty(suffix) ? "" : "_" + suffix) + ".db";
        var target = Path.Combine(Folder, name);
        App.Db.BackupTo(target);
        Prune();
        return target;
    }

    /// <summary>Beim Beenden: nur sichern, wenn die Datenbank seit der letzten Sicherung geändert wurde.</summary>
    public static void AutoBackupOnExit()
    {
        try
        {
            if (App.Db == null || !Enabled) return;
            var dbTime = File.GetLastWriteTime(App.Db.DbPath);
            var last = LastBackup;
            if (last.HasValue && dbTime <= last.Value) return;
            Create();
        }
        catch { /* Sicherung darf das Beenden nicht verhindern */ }
    }

    /// <summary>Älteste automatische Sicherungen löschen (manuelle und „vor Wiederherstellung“ zählen mit).</summary>
    public static void Prune()
    {
        var keep = Keep;
        foreach (var b in List().Skip(keep))
        {
            try { File.Delete(b.Path); } catch { }
        }
    }

    /// <summary>
    /// Stellt eine Sicherung wieder her: vorher wird der aktuelle Stand als „vor-wiederherstellung“ gesichert.
    /// Danach muss die App neu starten.
    /// </summary>
    public static void Restore(string backupFile)
    {
        if (Data.Database.CountDevicesIn(backupFile) < 0)
            throw new InvalidDataException("Die Datei ist keine gültige Inventar-Datenbank.");
        var tmp = App.Db.DbPath + ".restore";
        File.Copy(backupFile, tmp, true);          // zuerst kopieren – das Aufräumen könnte die Datei sonst entfernen
        Create("vor-wiederherstellung");
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Copy(tmp, App.Db.DbPath, true);
        File.Delete(tmp);
    }
}
