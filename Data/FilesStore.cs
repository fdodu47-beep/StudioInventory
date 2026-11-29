using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>
/// Dateien nach Art (ab 1.23.0): Firmware-Dateien je Firmware-Eintrag, Sounds &amp; Presets,
/// Software mit mehreren Geräten.
/// </summary>
public partial class Database
{
    private static void EnsureFilesSchema(SqliteConnection c)
    {
        using var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS software_devices(
    software_id INTEGER NOT NULL REFERENCES software(id) ON DELETE CASCADE,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    PRIMARY KEY(software_id, device_id)
);
CREATE TABLE IF NOT EXISTS firmware_files(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    component TEXT NOT NULL DEFAULT 'Firmware',
    path TEXT NOT NULL,
    role TEXT NOT NULL DEFAULT 'Update',
    version TEXT NOT NULL DEFAULT '',
    added_at TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_fwfiles_device ON firmware_files(device_id);
CREATE TABLE IF NOT EXISTS sounds(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NULL REFERENCES devices(id) ON DELETE CASCADE,
    software_id INTEGER NULL REFERENCES software(id) ON DELETE CASCADE,
    title TEXT NOT NULL DEFAULT '',
    path TEXT NOT NULL,
    kind TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT '',
    added_at TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_sounds_device ON sounds(device_id);
-- bisherige Einzel-Verknüpfung übernehmen
INSERT OR IGNORE INTO software_devices(software_id, device_id)
    SELECT s.id, s.device_id FROM software s JOIN devices d ON d.id=s.device_id WHERE s.device_id IS NOT NULL;
");
        cmd.ExecuteNonQuery();
        EnsureInstallersSchema(c);
    }

    // ------------------------------------------------------------ Software ↔ Geräte

    private static Dictionary<long, List<(long Id, string Name)>> ReadSoftwareDevices(SqliteConnection c)
    {
        var map = new Dictionary<long, List<(long, string)>>();
        using var cmd = Cmd(c, null, "SELECT sd.software_id, d.id, d.name FROM software_devices sd JOIN devices d ON d.id=sd.device_id ORDER BY d.name COLLATE NOCASE");
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var sid = r.GetInt64(0);
            if (!map.TryGetValue(sid, out var l)) map[sid] = l = new List<(long, string)>();
            l.Add((r.GetInt64(1), r.GetString(2)));
        }
        return map;
    }

    private static void ApplyDevices(Software s, Dictionary<long, List<(long Id, string Name)>> map)
    {
        s.DeviceIds = map.TryGetValue(s.Id, out var l) ? l.Select(x => x.Id).ToList() : new List<long>();
        s.DeviceNames = map.TryGetValue(s.Id, out l) ? l.Select(x => x.Name).ToList() : new List<string>();
        s.DeviceId = s.DeviceIds.Count > 0 ? s.DeviceIds[0] : null;
        s.DeviceName = string.Join(", ", s.DeviceNames);
    }

    private static void WriteSoftwareDevices(SqliteConnection c, SqliteTransaction tx, long softwareId, IEnumerable<long> deviceIds)
    {
        using (var del = Cmd(c, tx, "DELETE FROM software_devices WHERE software_id=$s", ("$s", softwareId))) del.ExecuteNonQuery();
        foreach (var d in deviceIds.Distinct())
        {
            using var ins = Cmd(c, tx, "INSERT OR IGNORE INTO software_devices(software_id,device_id) VALUES($s,$d)", ("$s", softwareId), ("$d", d));
            ins.ExecuteNonQuery();
        }
        var first = deviceIds.Distinct().Cast<long?>().FirstOrDefault();
        using var upd = Cmd(c, tx, "UPDATE software SET device_id=$d WHERE id=$s", ("$d", first), ("$s", softwareId));
        upd.ExecuteNonQuery();
    }

    public void LinkSoftwareDevice(long softwareId, long deviceId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"INSERT OR IGNORE INTO software_devices(software_id,device_id) VALUES($s,$d);
UPDATE software SET device_id=IFNULL(device_id,$d) WHERE id=$s;", ("$s", softwareId), ("$d", deviceId));
        cmd.ExecuteNonQuery();
    }

    public void UnlinkSoftwareDevice(long softwareId, long deviceId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"DELETE FROM software_devices WHERE software_id=$s AND device_id=$d;
UPDATE software SET device_id=(SELECT device_id FROM software_devices WHERE software_id=$s LIMIT 1) WHERE id=$s;", ("$s", softwareId), ("$d", deviceId));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Firmware-Dateien

    private static FirmwareFile ReadFirmwareFile(SqliteDataReader r) => new()
    {
        Id = L(r, "id"),
        DeviceId = L(r, "device_id"),
        Component = S(r, "component"),
        Path = Resolve(S(r, "path")),
        Role = S(r, "role"),
        Version = S(r, "version"),
        AddedAt = ParseDate(S(r, "added_at"))
    };

    public List<FirmwareFile> GetFirmwareFiles(long? deviceId = null)
    {
        var list = new List<FirmwareFile>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM firmware_files" + (deviceId.HasValue ? " WHERE device_id=$d" : "") + " ORDER BY added_at, id", ("$d", deviceId ?? 0));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadFirmwareFile(r));
        return list;
    }

    public void AddFirmwareFile(FirmwareFile f)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"INSERT INTO firmware_files(device_id,component,path,role,version,added_at) VALUES($d,$c,$p,$r,$v,$a);
UPDATE devices SET updated_at=$a WHERE id=$d;",
            ("$d", f.DeviceId), ("$c", string.IsNullOrWhiteSpace(f.Component) ? "Firmware" : f.Component), ("$p", Store(f.Path)),
            ("$r", f.Role ?? "Update"), ("$v", f.Version ?? ""), ("$a", D(f.AddedAt)));
        cmd.ExecuteNonQuery();
    }

    public void RemoveFirmwareFile(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "DELETE FROM firmware_files WHERE id=$id", ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void SetFirmwareFileRole(long id, string role)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE firmware_files SET role=$r WHERE id=$id", ("$r", role), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Firmware-Einträge mit ihren Dateien; Dateien ohne passenden Eintrag erzeugen einen Eintrag „Firmware“.</summary>
    private static void AttachFirmwareFiles(List<FirmwareEntry> entries, List<FirmwareFile> files)
    {
        foreach (var grp in files.GroupBy(f => f.DeviceId))
        {
            foreach (var f in grp)
            {
                var e = entries.FirstOrDefault(x => x.DeviceId == f.DeviceId && string.Equals(x.Component, f.Component, StringComparison.OrdinalIgnoreCase))
                        ?? entries.FirstOrDefault(x => x.DeviceId == f.DeviceId && x.IsFirmware)
                        ?? entries.FirstOrDefault(x => x.DeviceId == f.DeviceId);
                if (e == null)
                {
                    var name = entries.FirstOrDefault()?.DeviceName ?? "";
                    e = new FirmwareEntry { DeviceId = f.DeviceId, DeviceName = name, Component = "Firmware", Version = "", State = "Unbekannt" };
                    entries.Add(e);
                }
                e.Files.Add(f);
            }
        }
    }

    // ------------------------------------------------------------ Sounds & Presets

    public List<SoundItem> GetSounds(long? deviceId = null, long? softwareId = null)
    {
        var list = new List<SoundItem>();
        using var c = Open();
        var where = deviceId.HasValue ? " WHERE x.device_id=$d" : softwareId.HasValue ? " WHERE x.software_id=$s" : "";
        using var cmd = Cmd(c, null, @"SELECT x.*, IFNULL(d.name,'') AS device_name, IFNULL(s.name,'') AS software_name FROM sounds x
LEFT JOIN devices d ON d.id=x.device_id LEFT JOIN software s ON s.id=x.software_id" + where + " ORDER BY x.added_at DESC, x.id DESC",
            ("$d", deviceId ?? 0), ("$s", softwareId ?? 0));
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new SoundItem
            {
                Id = L(r, "id"),
                DeviceId = NLong(r, "device_id"),
                SoftwareId = NLong(r, "software_id"),
                DeviceName = S(r, "device_name"),
                SoftwareName = S(r, "software_name"),
                Title = S(r, "title"),
                Path = Resolve(S(r, "path")),
                Kind = S(r, "kind"),
                Notes = S(r, "notes"),
                AddedAt = ParseDate(S(r, "added_at"))
            });
        return list;
    }

    public void AddSound(SoundItem s)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"INSERT INTO sounds(device_id,software_id,title,path,kind,notes,added_at) VALUES($d,$s,$t,$p,$k,$n,$a);
UPDATE devices SET updated_at=$a WHERE id=$d;",
            ("$d", s.DeviceId), ("$s", s.SoftwareId), ("$t", s.Title ?? ""), ("$p", Store(s.Path)), ("$k", s.Kind ?? ""), ("$n", s.Notes ?? ""), ("$a", D(s.AddedAt)));
        cmd.ExecuteNonQuery();
    }

    public void UpdateSoundNotes(long id, string notes)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE sounds SET notes=$n WHERE id=$id", ("$n", notes ?? ""), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void RemoveSound(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "DELETE FROM sounds WHERE id=$id", ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Alle Pfade, die in Firmware-Dateien und Sounds verwendet werden (für den Start-Scan).</summary>
    public IEnumerable<string> GetOrganizedPaths()
    {
        var list = new List<string>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT path FROM firmware_files UNION ALL SELECT path FROM sounds");
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Resolve(r.GetString(0)));
        return list;
    }

    /// <summary>Eigene Texte aus der Datenbank (Namen, Beschreibungen, Notizen …) – gelten nicht als fehlende Übersetzungen.</summary>
    public IEnumerable<string> GetDataTexts()
    {
        var list = new List<string>();
        using var c = Open();
        foreach (var sql in new[]
        {
            "SELECT name FROM devices", "SELECT manufacturer FROM devices", "SELECT inventory_id FROM devices",
            "SELECT description FROM devices", "SELECT notes FROM devices", "SELECT spec_value FROM device_specs",
            "SELECT title FROM device_documents", "SELECT name FROM software", "SELECT manufacturer FROM software",
            "SELECT notes FROM software", "SELECT version FROM software", "SELECT title FROM software_documents",
            "SELECT title FROM sounds", "SELECT notes FROM sounds", "SELECT component FROM device_firmware",
            "SELECT version FROM device_firmware", "SELECT title FROM device_links"
        })
        {
            try
            {
                using var cmd = Cmd(c, null, sql);
                using var r = cmd.ExecuteReader();
                while (r.Read()) if (!r.IsDBNull(0)) list.Add(r.GetValue(0)?.ToString() ?? "");
            }
            catch { /* Tabelle/Spalte fehlt – egal */ }
        }
        return list;
    }

    private static long? NLong(SqliteDataReader r, string col)
    {
        int o = r.GetOrdinal(col);
        return r.IsDBNull(o) ? null : r.GetInt64(o);
    }
}
