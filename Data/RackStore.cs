using System.Globalization;
using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>
/// 19"-Racks und Steckdosenleisten (ab 1.30.0). Geräte werden einem Rack mit oberster Höheneinheit und Höhe zugeordnet,
/// ihr Netzstecker einer Steckdose einer Leiste.
/// </summary>
public partial class Database
{
    private static void EnsureRackSchema(SqliteConnection c)
    {
        using (var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS racks(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    units INTEGER NOT NULL DEFAULT 12,
    notes TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS power_strips(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    sockets INTEGER NOT NULL DEFAULT 8,
    rack_id INTEGER NULL REFERENCES racks(id) ON DELETE SET NULL,
    rack_u INTEGER NULL,
    notes TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0
);
"))
            cmd.ExecuteNonQuery();

        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var info = Cmd(c, null, "PRAGMA table_info(devices)"))
        using (var r = info.ExecuteReader())
            while (r.Read()) cols.Add(r.GetString(1));
        if (!cols.Contains("rack19_id"))
        {
            using var alter = Cmd(c, null, @"ALTER TABLE devices ADD COLUMN rack19_id INTEGER NULL;
ALTER TABLE devices ADD COLUMN rack19_u INTEGER NULL;
ALTER TABLE devices ADD COLUMN rack19_h INTEGER NULL;
ALTER TABLE devices ADD COLUMN power_strip_id INTEGER NULL;
ALTER TABLE devices ADD COLUMN power_socket INTEGER NULL;");
            alter.ExecuteNonQuery();
        }
    }

    // ------------------------------------------------------------ Racks

    public List<Rack> GetRacks()
    {
        var list = new List<Rack>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM racks ORDER BY sort_order, id");
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Rack { Id = L(r, "id"), Name = S(r, "name"), Units = (int)L(r, "units"), Notes = S(r, "notes") });
        return list;
    }

    public long SaveRack(Rack k)
    {
        using var c = Open();
        if (k.Id == 0)
        {
            using var ins = Cmd(c, null, "INSERT INTO racks(name,units,notes,sort_order) VALUES($n,$u,$no,(SELECT IFNULL(MAX(sort_order),0)+1 FROM racks)); SELECT last_insert_rowid();",
                ("$n", k.Name ?? ""), ("$u", k.Units), ("$no", k.Notes ?? ""));
            k.Id = Convert.ToInt64(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        else
        {
            using var upd = Cmd(c, null, "UPDATE racks SET name=$n, units=$u, notes=$no WHERE id=$id", ("$n", k.Name ?? ""), ("$u", k.Units), ("$no", k.Notes ?? ""), ("$id", k.Id));
            upd.ExecuteNonQuery();
        }
        return k.Id;
    }

    /// <summary>Rack löschen: Geräte und Leisten bleiben erhalten, nur ohne Rack.</summary>
    public void DeleteRack(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"UPDATE devices SET rack19_id=NULL, rack19_u=NULL WHERE rack19_id=$id;
UPDATE power_strips SET rack_id=NULL, rack_u=NULL WHERE rack_id=$id;
DELETE FROM racks WHERE id=$id;", ("$id", id));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Steckdosenleisten

    public List<PowerStrip> GetPowerStrips()
    {
        var list = new List<PowerStrip>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM power_strips ORDER BY sort_order, id");
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new PowerStrip
            {
                Id = L(r, "id"), Name = S(r, "name"), Sockets = (int)L(r, "sockets"),
                RackId = r.IsDBNull(r.GetOrdinal("rack_id")) ? null : L(r, "rack_id"),
                RackUnit = NInt(r, "rack_u"), Notes = S(r, "notes")
            });
        return list;
    }

    public long SavePowerStrip(PowerStrip s)
    {
        using var c = Open();
        if (s.Id == 0)
        {
            using var ins = Cmd(c, null, "INSERT INTO power_strips(name,sockets,rack_id,rack_u,notes,sort_order) VALUES($n,$s,$r,$u,$no,(SELECT IFNULL(MAX(sort_order),0)+1 FROM power_strips)); SELECT last_insert_rowid();",
                ("$n", s.Name ?? ""), ("$s", s.Sockets), ("$r", (object)s.RackId), ("$u", (object)s.RackUnit), ("$no", s.Notes ?? ""));
            s.Id = Convert.ToInt64(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        else
        {
            using var upd = Cmd(c, null, "UPDATE power_strips SET name=$n, sockets=$s, rack_id=$r, rack_u=$u, notes=$no WHERE id=$id",
                ("$n", s.Name ?? ""), ("$s", s.Sockets), ("$r", (object)s.RackId), ("$u", (object)s.RackUnit), ("$no", s.Notes ?? ""), ("$id", s.Id));
            upd.ExecuteNonQuery();
            using var cut = Cmd(c, null, "UPDATE devices SET power_strip_id=NULL, power_socket=NULL WHERE power_strip_id=$id AND power_socket>$s", ("$id", s.Id), ("$s", s.Sockets));
            cut.ExecuteNonQuery();
        }
        return s.Id;
    }

    public void DeletePowerStrip(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET power_strip_id=NULL, power_socket=NULL WHERE power_strip_id=$id; DELETE FROM power_strips WHERE id=$id;", ("$id", id));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Zuordnung der Geräte

    public void SetRackPlace(long deviceId, long? rackId, int? unit, int height)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET rack19_id=$r, rack19_u=$u, rack19_h=$h WHERE id=$id",
            ("$r", (object)rackId), ("$u", (object)(rackId == null ? null : unit)), ("$h", Math.Max(1, height)), ("$id", deviceId));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Netzstecker eines Geräts in eine Steckdose stecken (null = keine). Was dort steckte, wird abgezogen.</summary>
    public void SetPower(long deviceId, long? stripId, int? socket)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        if (stripId != null && socket != null)
        {
            using var free = Cmd(c, tx, "UPDATE devices SET power_strip_id=NULL, power_socket=NULL WHERE power_strip_id=$s AND power_socket=$n AND id<>$id",
                ("$s", stripId), ("$n", socket), ("$id", deviceId));
            free.ExecuteNonQuery();
        }
        using (var cmd = Cmd(c, tx, "UPDATE devices SET power_strip_id=$s, power_socket=$n WHERE id=$id",
                   ("$s", (object)(socket == null ? null : stripId)), ("$n", (object)(stripId == null ? null : socket)), ("$id", deviceId)))
            cmd.ExecuteNonQuery();
        tx.Commit();
    }
}
