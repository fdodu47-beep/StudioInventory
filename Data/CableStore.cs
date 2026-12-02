using System.Globalization;
using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>
/// Kabel-Inventar (ab 1.33.0): Kabeltypen mit Mengen, Buchse je Anschluss, Kabeltyp je Verbindung im Studio-Plan und
/// Netzkabel je Gerät.
/// </summary>
public partial class Database
{
    private static void EnsureCableSchema(SqliteConnection c)
    {
        using (var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS cable_types(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL DEFAULT '',
    plug_a TEXT NOT NULL DEFAULT '',
    plug_b TEXT NOT NULL DEFAULT '',
    length_m REAL NULL,
    quantity INTEGER NOT NULL DEFAULT 0,
    color TEXT NOT NULL DEFAULT '',
    location TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0
);"))
            cmd.ExecuteNonQuery();

        AddColumnIfMissing(c, "device_ports", "connector", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(c, "cables", "cable_type_id", "INTEGER NULL");
        AddColumnIfMissing(c, "devices", "power_cable_type_id", "INTEGER NULL");
    }

    private static void AddColumnIfMissing(SqliteConnection c, string table, string column, string def)
    {
        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var info = Cmd(c, null, $"PRAGMA table_info({table})"))
        using (var r = info.ExecuteReader())
            while (r.Read()) cols.Add(r.GetString(1));
        if (cols.Contains(column)) return;
        using var alter = Cmd(c, null, $"ALTER TABLE {table} ADD COLUMN {column} {def};");
        alter.ExecuteNonQuery();
    }

    public List<CableType> GetCableTypes()
    {
        var list = new List<CableType>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM cable_types ORDER BY plug_a, plug_b, length_m, id");
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            int lo = r.GetOrdinal("length_m");
            list.Add(new CableType
            {
                Id = L(r, "id"), Name = S(r, "name"), PlugA = S(r, "plug_a"), PlugB = S(r, "plug_b"),
                Length = r.IsDBNull(lo) ? null : r.GetDouble(lo), Quantity = (int)L(r, "quantity"),
                Color = S(r, "color"), Location = S(r, "location"), Notes = S(r, "notes")
            });
        }
        return list;
    }

    public long SaveCableType(CableType t)
    {
        using var c = Open();
        (string, object)[] p =
        {
            ("$n", t.Name ?? ""), ("$a", t.PlugA ?? ""), ("$b", t.PlugB ?? ""), ("$l", (object)t.Length), ("$q", Math.Max(0, t.Quantity)),
            ("$c", t.Color ?? ""), ("$lo", t.Location ?? ""), ("$no", t.Notes ?? ""), ("$id", t.Id)
        };
        if (t.Id == 0)
        {
            using var ins = Cmd(c, null, "INSERT INTO cable_types(name,plug_a,plug_b,length_m,quantity,color,location,notes) VALUES($n,$a,$b,$l,$q,$c,$lo,$no); SELECT last_insert_rowid();", p);
            t.Id = Convert.ToInt64(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        else
        {
            using var upd = Cmd(c, null, "UPDATE cable_types SET name=$n,plug_a=$a,plug_b=$b,length_m=$l,quantity=$q,color=$c,location=$lo,notes=$no WHERE id=$id", p);
            upd.ExecuteNonQuery();
        }
        return t.Id;
    }

    public void SetCableQuantity(long id, int quantity)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE cable_types SET quantity=$q WHERE id=$id", ("$q", Math.Max(0, quantity)), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Kabeltyp löschen; Zuordnungen im Studio-Plan und an Geräten fallen auf „automatisch“ bzw. „keins“ zurück.</summary>
    public void DeleteCableType(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"UPDATE cables SET cable_type_id=NULL WHERE cable_type_id=$id;
UPDATE devices SET power_cable_type_id=NULL WHERE power_cable_type_id=$id;
DELETE FROM cable_types WHERE id=$id;", ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Kabeltyp für eine Verbindung im Studio-Plan festlegen (null = automatisch).</summary>
    public void SetCableTypeOfCable(long cableId, long? typeId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE cables SET cable_type_id=$t WHERE id=$id", ("$t", (object)typeId), ("$id", cableId));
        cmd.ExecuteNonQuery();
    }

    public void SetPowerCable(long deviceId, long? typeId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET power_cable_type_id=$t WHERE id=$id", ("$t", (object)typeId), ("$id", deviceId));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Buchse für alle Anschlüsse einer Art an einem Gerät setzen (z. B. alle Patchbay-Punkte „Klinke 6,3 TRS“).</summary>
    public void SetConnectorForKinds(long deviceId, IEnumerable<string> kinds, string connector)
    {
        using var c = Open();
        foreach (var k in kinds)
        {
            using var cmd = Cmd(c, null, "UPDATE device_ports SET connector=$co WHERE device_id=$d AND kind=$k", ("$co", connector ?? ""), ("$d", deviceId), ("$k", k));
            cmd.ExecuteNonQuery();
        }
    }
}
