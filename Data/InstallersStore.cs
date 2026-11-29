using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>
/// Mehrere Installer je Software (ab 1.27.0), z. B. Windows und macOS. Die Spalte software.installer_path enthält
/// weiterhin den Haupt-Installer (Windows bzw. ersten Eintrag), damit ältere Versionen auf anderen Rechnern ihn sehen.
/// </summary>
public partial class Database
{
    private static void EnsureInstallersSchema(SqliteConnection c)
    {
        using var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS software_installers(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    software_id INTEGER NOT NULL REFERENCES software(id) ON DELETE CASCADE,
    path TEXT NOT NULL,
    platform TEXT NOT NULL DEFAULT '',
    version TEXT NOT NULL DEFAULT '',
    added_at TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_swinst_software ON software_installers(software_id);
");
        cmd.ExecuteNonQuery();
    }

    private static Dictionary<long, List<SoftwareInstaller>> ReadInstallers(SqliteConnection c, long? softwareId = null)
    {
        var map = new Dictionary<long, List<SoftwareInstaller>>();
        using var cmd = softwareId is long id
            ? Cmd(c, null, "SELECT * FROM software_installers WHERE software_id=$id ORDER BY id", ("$id", id))
            : Cmd(c, null, "SELECT * FROM software_installers ORDER BY id");
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var i = new SoftwareInstaller
            {
                Id = L(r, "id"), SoftwareId = L(r, "software_id"), Path = ResolveLoose(S(r, "path")),
                PlatformOverride = S(r, "platform"), Version = S(r, "version"), AddedAt = ParseDate(S(r, "added_at"))
            };
            if (!map.TryGetValue(i.SoftwareId, out var l)) map[i.SoftwareId] = l = new List<SoftwareInstaller>();
            l.Add(i);
        }
        return map;
    }

    private static bool SamePath(string a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
        try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }
        catch { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    }

    /// <summary>Installer-Liste setzen; ein nur in installer_path stehender Installer (z. B. von einer älteren Version
    /// auf einem anderen Rechner eingetragen) wird mit aufgenommen.</summary>
    private static void ApplyInstallers(Software s, Dictionary<long, List<SoftwareInstaller>> map)
    {
        s.Installers = map.TryGetValue(s.Id, out var l) ? l.ToList() : new List<SoftwareInstaller>();
        if (!string.IsNullOrWhiteSpace(s.InstallerPath) && !s.Installers.Any(i => SamePath(i.Path, s.InstallerPath)))
            s.Installers.Insert(0, new SoftwareInstaller { SoftwareId = s.Id, Path = s.InstallerPath });
        s.InstallerPath = PrimaryInstaller(s.Installers)?.Path ?? "";
    }

    /// <summary>Haupt-Installer: Windows vor plattformunabhängig vor den übrigen.</summary>
    public static SoftwareInstaller PrimaryInstaller(IEnumerable<SoftwareInstaller> list) =>
        list?.OrderBy(i => i.Platform == InstallerPlatforms.Windows ? 0 : i.Platform == InstallerPlatforms.Any ? 1 : 2).FirstOrDefault();

    /// <summary>Vor dem Speichern: InstallerPath in die Liste übernehmen und den Haupt-Installer bestimmen.</summary>
    private static void SyncInstallers(Software s)
    {
        s.Installers ??= new List<SoftwareInstaller>();
        if (!string.IsNullOrWhiteSpace(s.InstallerPath) && !s.Installers.Any(i => SamePath(i.Path, s.InstallerPath)))
            s.Installers.Add(new SoftwareInstaller { Path = s.InstallerPath, AddedAt = DateTime.Now });
        // doppelte Pfade entfernen
        s.Installers = s.Installers.Where(i => !string.IsNullOrWhiteSpace(i.Path))
            .GroupBy(i => i.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
        s.InstallerPath = PrimaryInstaller(s.Installers)?.Path ?? "";
    }

    private static void WriteInstallers(SqliteConnection c, SqliteTransaction tx, long softwareId, IEnumerable<SoftwareInstaller> list)
    {
        using (var del = Cmd(c, tx, "DELETE FROM software_installers WHERE software_id=$id", ("$id", softwareId))) del.ExecuteNonQuery();
        foreach (var i in list)
        {
            using var ins = Cmd(c, tx, "INSERT INTO software_installers(software_id,path,platform,version,added_at) VALUES($s,$p,$pl,$v,$a)",
                ("$s", softwareId), ("$p", StoreLoose(i.Path)), ("$pl", i.PlatformOverride ?? ""), ("$v", i.Version ?? ""), ("$a", D(i.AddedAt)));
            ins.ExecuteNonQuery();
            i.SoftwareId = softwareId;
        }
    }

    private static void WritePrimaryColumn(SqliteConnection c, SqliteTransaction tx, long softwareId)
    {
        var list = ReadInstallersTx(c, tx, softwareId);
        using var cmd = Cmd(c, tx, "UPDATE software SET installer_path=$p WHERE id=$id",
            ("$p", StoreLoose(PrimaryInstaller(list)?.Path ?? "")), ("$id", softwareId));
        cmd.ExecuteNonQuery();
    }

    private static List<SoftwareInstaller> ReadInstallersTx(SqliteConnection c, SqliteTransaction tx, long softwareId)
    {
        var list = new List<SoftwareInstaller>();
        using var cmd = Cmd(c, tx, "SELECT path, platform FROM software_installers WHERE software_id=$id ORDER BY id", ("$id", softwareId));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new SoftwareInstaller { SoftwareId = softwareId, Path = ResolveLoose(r.GetString(0)), PlatformOverride = r.GetString(1) });
        return list;
    }

    /// <summary>Installer hinzufügen (vorhandener Pfad wird nicht doppelt eingetragen); liefert false, wenn schon vorhanden.</summary>
    public bool AddInstaller(long softwareId, string path, string platform = "")
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var sw = GetSoftware(softwareId);
        if (sw == null) return false;
        if (sw.Installers.Any(i => SamePath(i.Path, path))) return false;
        sw.Installers.Add(new SoftwareInstaller { SoftwareId = softwareId, Path = path, PlatformOverride = platform ?? "", AddedAt = DateTime.Now });
        using var c = Open();
        using var tx = c.BeginTransaction();
        WriteInstallers(c, tx, softwareId, sw.Installers);
        WritePrimaryColumn(c, tx, softwareId);
        tx.Commit();
        return true;
    }

    public void RemoveInstaller(long softwareId, string path)
    {
        var sw = GetSoftware(softwareId);
        if (sw == null) return;
        using var c = Open();
        using var tx = c.BeginTransaction();
        WriteInstallers(c, tx, softwareId, sw.Installers.Where(i => !SamePath(i.Path, path)));
        WritePrimaryColumn(c, tx, softwareId);
        tx.Commit();
    }

    /// <summary>Einmalig: bisherige Software-Dokumente vom Typ „Installer“ in die Installer-Liste übernehmen.
    /// Liefert die Anzahl übernommener Dateien.</summary>
    public int MigrateInstallerDocuments()
    {
        const string key = "installers_127";
        if (GetMeta(key) == "1") return 0;
        int n = 0;
        foreach (var d in GetAllSoftwareDocuments().Where(d => d.DocType == "Installer" && !string.IsNullOrWhiteSpace(d.Path)).ToList())
        {
            AddInstaller(d.SoftwareId, d.Path);
            RemoveSoftwareDocument(d.Id);
            n++;
        }
        // Haupt-Installer jeder Software in die Tabelle schreiben (bisher nur Spalte installer_path)
        foreach (var s in GetSoftware().Where(s => s.Installers.Any(i => i.Id == 0)))
        {
            using var c = Open();
            using var tx = c.BeginTransaction();
            WriteInstallers(c, tx, s.Id, s.Installers);
            WritePrimaryColumn(c, tx, s.Id);
            tx.Commit();
        }
        SetMeta(key, "1");
        return n;
    }
}
