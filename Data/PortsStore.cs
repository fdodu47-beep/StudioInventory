using System.Globalization;
using System.Text.RegularExpressions;
using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>
/// Anschlüsse je Gerät und Kabelverbindungen (ab 1.30.0). Jedes Gerät hat eigene Audio-Ein-/Ausgänge und MIDI-In/-Out;
/// Patchbay, Mischpult, Audio-Interface und MIDI-Router sind Geräte mit nummerierten Anschlüssen. Eine Verbindung
/// führt immer von einem Ausgang zu einem Eingang, jede Buchse trägt höchstens ein Kabel.
/// Die alte Belegung (routing_slots) bleibt unverändert erhalten und wird einmalig übernommen.
/// </summary>
public partial class Database
{
    private const string PortsMigratedKey = "ports_130";

    private static void EnsurePortsSchema(SqliteConnection c)
    {
        using (var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS device_ports(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    kind TEXT NOT NULL,
    number INTEGER NOT NULL DEFAULT 0,
    name TEXT NOT NULL DEFAULT '',
    signal TEXT NOT NULL DEFAULT '',
    mode TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS ix_ports_device ON device_ports(device_id);
CREATE TABLE IF NOT EXISTS cables(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    out_port_id INTEGER NOT NULL REFERENCES device_ports(id) ON DELETE CASCADE,
    in_port_id INTEGER NOT NULL REFERENCES device_ports(id) ON DELETE CASCADE,
    notes TEXT NOT NULL DEFAULT ''
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_cables_out ON cables(out_port_id);
CREATE UNIQUE INDEX IF NOT EXISTS ux_cables_in ON cables(in_port_id);
"))
            cmd.ExecuteNonQuery();

        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var info = Cmd(c, null, "PRAGMA table_info(devices)"))
        using (var r = info.ExecuteReader())
            while (r.Read()) cols.Add(r.GetString(1));
        if (!cols.Contains("plan_visible"))
        {
            using var alter = Cmd(c, null, "ALTER TABLE devices ADD COLUMN plan_visible INTEGER NOT NULL DEFAULT -1;");
            alter.ExecuteNonQuery();
        }

        // Spalten aus 1.33.0 vor der Übernahme anlegen (InsertPort schreibt die Buchse mit)
        AddColumnIfMissing(c, "device_ports", "connector", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(c, "cables", "cable_type_id", "INTEGER NULL");

        bool migrated;
        using (var q = Cmd(c, null, "SELECT value FROM meta WHERE key=$k", ("$k", PortsMigratedKey)))
            migrated = q.ExecuteScalar() as string == "1";
        if (!migrated)
        {
            try { MigrateRoutingToPorts(c); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Ports-Migration: " + ex); }
            using var m = Cmd(c, null, "INSERT INTO meta(key,value) VALUES($k,'1') ON CONFLICT(key) DO UPDATE SET value='1'", ("$k", PortsMigratedKey));
            m.ExecuteNonQuery();
        }
    }

    private static int PlanCol(SqliteDataReader r)
    {
        try
        {
            int i = r.GetOrdinal("plan_visible");
            return r.IsDBNull(i) ? -1 : Convert.ToInt32(r.GetValue(i), CultureInfo.InvariantCulture);
        }
        catch { return -1; }
    }

    // ------------------------------------------------------------ Lesen

    private static DevicePort ReadPort(SqliteDataReader r) => new()
    {
        Id = L(r, "id"),
        DeviceId = L(r, "device_id"),
        Kind = S(r, "kind"),
        Number = (int)L(r, "number"),
        Name = S(r, "name"),
        Signal = S(r, "signal"),
        Mode = S(r, "mode"),
        Notes = S(r, "notes"),
        Connector = SafeS(r, "connector"),
    };

    private static string SafeS(SqliteDataReader r, string col)
    {
        try { return S(r, col); } catch { return ""; }
    }

    /// <summary>Anschlüsse eines Geräts oder aller Geräte (null).</summary>
    public List<DevicePort> GetPorts(long? deviceId = null)
    {
        var list = new List<DevicePort>();
        using var c = Open();
        var sql = "SELECT * FROM device_ports" + (deviceId.HasValue ? " WHERE device_id=$id" : "")
                  + " ORDER BY device_id, CASE kind WHEN 'aout' THEN 0 WHEN 'ain' THEN 1 WHEN 'mout' THEN 2 ELSE 3 END, number, id";
        using var cmd = deviceId.HasValue ? Cmd(c, null, sql, ("$id", deviceId.Value)) : Cmd(c, null, sql);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadPort(r));
        return list;
    }

    public List<Cable> GetCables()
    {
        var list = new List<Cable>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM cables ORDER BY id");
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Cable { Id = L(r, "id"), OutPortId = L(r, "out_port_id"), InPortId = L(r, "in_port_id"), Notes = S(r, "notes"), CableTypeId = NInt(r, "cable_type_id") });
        return list;
    }

    // ------------------------------------------------------------ Schreiben

    public long AddPort(DevicePort p)
    {
        using var c = Open();
        return InsertPort(c, null, p);
    }

    private static long InsertPort(SqliteConnection c, SqliteTransaction tx, DevicePort p)
    {
        using var ins = Cmd(c, tx, @"INSERT INTO device_ports(device_id,kind,number,name,signal,mode,notes,connector) VALUES($d,$k,$n,$na,$s,$m,$no,$co); SELECT last_insert_rowid();",
            ("$d", p.DeviceId), ("$k", p.Kind), ("$n", p.Number), ("$na", p.Name ?? ""), ("$s", p.Signal ?? ""), ("$m", p.Mode ?? ""), ("$no", p.Notes ?? ""), ("$co", p.Connector ?? ""));
        p.Id = Convert.ToInt64(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
        return p.Id;
    }

    public void UpdatePort(DevicePort p)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE device_ports SET number=$n,name=$na,signal=$s,mode=$m,notes=$no,connector=$co WHERE id=$id",
            ("$n", p.Number), ("$na", p.Name ?? ""), ("$s", p.Signal ?? ""), ("$m", p.Mode ?? ""), ("$no", p.Notes ?? ""), ("$co", p.Connector ?? ""), ("$id", p.Id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Anschlüsse eines Geräts abgleichen: vorhandene (Id &gt; 0) aktualisieren, neue anlegen, fehlende löschen
    /// (deren Kabel entfallen). Gibt die Zuordnung alte Platzhalter-Id (≤ 0) → neue Id zurück.</summary>
    public Dictionary<long, long> SavePorts(long deviceId, IList<DevicePort> ports)
    {
        var map = new Dictionary<long, long>();
        using var c = Open();
        using var tx = c.BeginTransaction();
        var keep = ports.Where(p => p.Id > 0).Select(p => p.Id).ToHashSet();
        var existing = new List<long>();
        using (var q = Cmd(c, tx, "SELECT id FROM device_ports WHERE device_id=$d", ("$d", deviceId)))
        using (var r = q.ExecuteReader())
            while (r.Read()) existing.Add(r.GetInt64(0));
        foreach (var id in existing.Where(id => !keep.Contains(id)))
        {
            using var del = Cmd(c, tx, "DELETE FROM device_ports WHERE id=$id", ("$id", id));
            del.ExecuteNonQuery();
        }
        foreach (var p in ports)
        {
            p.DeviceId = deviceId;
            if (p.Id > 0 && existing.Contains(p.Id))
            {
                using var u = Cmd(c, tx, "UPDATE device_ports SET kind=$k,number=$n,name=$na,signal=$s,mode=$m,notes=$no,connector=$co WHERE id=$id",
                    ("$k", p.Kind), ("$n", p.Number), ("$na", p.Name ?? ""), ("$s", p.Signal ?? ""), ("$m", p.Mode ?? ""), ("$no", p.Notes ?? ""), ("$co", p.Connector ?? ""), ("$id", p.Id));
                u.ExecuteNonQuery();
            }
            else
            {
                var old = p.Id;
                InsertPort(c, tx, p);
                map[old] = p.Id;
            }
        }
        tx.Commit();
        return map;
    }

    /// <summary>Kabel stecken: Ausgang → Eingang. Was vorher an einer der beiden Buchsen steckte, wird abgezogen.</summary>
    public void Connect(long outPortId, long inPortId, string notes = "")
    {
        using var c = Open();
        using (var same = Cmd(c, null, "SELECT COUNT(*) FROM cables WHERE out_port_id=$o AND in_port_id=$i", ("$o", outPortId), ("$i", inPortId)))
            if (Convert.ToInt64(same.ExecuteScalar(), CultureInfo.InvariantCulture) > 0) return;   // steckt schon so (Kabeltyp bleibt)
        using var tx = c.BeginTransaction();
        using (var del = Cmd(c, tx, "DELETE FROM cables WHERE out_port_id=$o OR in_port_id=$i", ("$o", outPortId), ("$i", inPortId)))
            del.ExecuteNonQuery();
        using (var ins = Cmd(c, tx, "INSERT INTO cables(out_port_id,in_port_id,notes) VALUES($o,$i,$n)", ("$o", outPortId), ("$i", inPortId), ("$n", notes ?? "")))
            ins.ExecuteNonQuery();
        tx.Commit();
    }

    /// <summary>Kabel an einer Buchse abziehen.</summary>
    public void Disconnect(long portId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "DELETE FROM cables WHERE out_port_id=$p OR in_port_id=$p", ("$p", portId));
        cmd.ExecuteNonQuery();
    }

    public void SetPlanVisible(long deviceId, int setting)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET plan_visible=$v WHERE id=$id", ("$v", setting), ("$id", deviceId));
        cmd.ExecuteNonQuery();
    }

    public static (string First, string Second) HubKinds(string role) => HubPorts.Kinds(role);

    /// <summary>Wie viele Anschlüsse oberhalb der neuen Anzahl verbunden oder beschriftet sind.</summary>
    public int CountUsedAbove(long deviceId, string kind, int count)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"SELECT COUNT(*) FROM device_ports p WHERE p.device_id=$d AND p.kind=$k AND p.number>$n
AND (p.name<>'' OR p.notes<>'' OR EXISTS(SELECT 1 FROM cables x WHERE x.out_port_id=p.id OR x.in_port_id=p.id))",
            ("$d", deviceId), ("$k", kind), ("$n", count));
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Gerät als Patchbay/Mischpult/Interface/MIDI-Router einrichten bzw. die Anzahl der nummerierten
    /// Anschlüsse ändern. n1 = Punkte/Eingänge, n2 = Ausgänge (bei der Patchbay ignoriert: je Punkt oben und unten).</summary>
    public void SetupHub(long deviceId, string role, int n1, int n2)
    {
        using (var c = Open())
        using (var cmd = Cmd(c, null, "UPDATE devices SET routing_role=$r, plan_visible=1 WHERE id=$id", ("$r", role ?? ""), ("$id", deviceId)))
            cmd.ExecuteNonQuery();
        var (k1, k2) = HubKinds(role);
        if (role == RoutingRoles.Patchbay) n2 = n1;
        var ports = GetPorts(deviceId);
        var result = ports.Where(p => p.Kind != k1 && p.Kind != k2).ToList();
        foreach (var (kind, count) in new[] { (k1, n1), (k2, n2) })
        {
            var list = ports.Where(p => p.Kind == kind).ToList();
            for (int i = 1; i <= count; i++)
            {
                var p = list.FirstOrDefault(x => x.Number == i);
                if (p == null)
                {
                    p = new DevicePort { DeviceId = deviceId, Kind = kind, Number = i, Name = HubDefaultName(role, kind, i), Signal = HubDefaultSignal(role, kind, i) };
                    if (role == RoutingRoles.Patchbay && kind == PortKinds.AudioIn) p.Mode = RoutingRoles.PatchModes[1];
                }
                result.Add(p);
            }
        }
        SavePorts(deviceId, result);
    }

    private static string HubDefaultName(string role, string kind, int i) => role switch
    {
        RoutingRoles.Mixer when kind == PortKinds.AudioOut => i switch { 1 => "Main L", 2 => "Main R", _ => "Aux " + (i - 2) },
        _ => ""
    };

    private static string HubDefaultSignal(string role, string kind, int i) => role switch
    {
        RoutingRoles.MidiRouter => PortKinds.MidiConnectors[0],
        RoutingRoles.UsbHub => kind == PortKinds.UsbHost ? PortKinds.UsbHostTypes[0] : PortKinds.UsbDeviceTypes[0],
        RoutingRoles.Mixer when kind == PortKinds.AudioOut => i switch { 1 => "Main L", 2 => "Main R", _ => "Aux / Monitor" },
        _ => ""
    };

    /// <summary>Gerät aus dem Studio-Plan nehmen: Funktion entfernen und die nummerierten Anschlüsse löschen.</summary>
    public void RemoveHub(long deviceId)
    {
        var dev = GetDevice(deviceId);
        var (k1, k2) = HubKinds(dev?.RoutingRole);
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET routing_role='' WHERE id=$id; DELETE FROM device_ports WHERE device_id=$id AND kind IN ($a,$b);",
            ("$id", deviceId), ("$a", k1), ("$b", k2));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Einmalige Übernahme der alten Belegung (1.30.0)

    private sealed record OldSlot(long Device, string Type, int Number, string Label, long? Src, string SrcPort, long? Tgt, string TgtPort, string Mode, string Notes)
    {
        public bool Empty => Label.Length == 0 && Src == null && Tgt == null && SrcPort.Length == 0 && TgtPort.Length == 0 && Notes.Length == 0;
    }

    private static void MigrateRoutingToPorts(SqliteConnection c)
    {
        using (var any = Cmd(c, null, "SELECT COUNT(*) FROM device_ports"))
            if (Convert.ToInt64(any.ExecuteScalar(), CultureInfo.InvariantCulture) > 0) return;

        var roles = new Dictionary<long, (string Role, int Cols)>();
        using (var q = Cmd(c, null, "SELECT id, routing_role, routing_cols FROM devices WHERE routing_role<>''"))
        using (var r = q.ExecuteReader())
            while (r.Read()) roles[r.GetInt64(0)] = (r.GetString(1), r.IsDBNull(2) ? 0 : (int)r.GetInt64(2));
        if (roles.Count == 0) return;

        var slots = new List<OldSlot>();
        using (var q = Cmd(c, null, "SELECT * FROM routing_slots ORDER BY device_id, number"))
        using (var r = q.ExecuteReader())
            while (r.Read())
                slots.Add(new OldSlot(L(r, "device_id"), S(r, "slot_type"), (int)L(r, "number"), S(r, "label").Trim(),
                    r.IsDBNull(r.GetOrdinal("source_device_id")) ? null : L(r, "source_device_id"), S(r, "source_port").Trim(),
                    r.IsDBNull(r.GetOrdinal("target_device_id")) ? null : L(r, "target_device_id"), S(r, "target_port").Trim(),
                    S(r, "mode"), S(r, "notes").Trim()));

        using var tx = c.BeginTransaction();
        var ports = new List<DevicePort>();
        DevicePort Add(DevicePort p) { InsertPort(c, tx, p); ports.Add(p); return p; }
        DevicePort Hub(long dev, string kind, int n) => ports.FirstOrDefault(p => p.DeviceId == dev && p.Kind == kind && p.Number == n);

        // 1. Anschlüsse der Studio-Plan-Geräte
        foreach (var (dev, (role, cols)) in roles)
        {
            var own = slots.Where(s => s.Device == dev).ToList();
            if (role == RoutingRoles.Patchbay)
            {
                var points = own.Where(s => s.Type == SlotTypes.Patch).ToList();
                int n = points.Count == 0 ? 24 : points.Max(s => s.Number);
                int used = points.Where(s => !s.Empty).Select(s => s.Number).DefaultIfEmpty(0).Max();
                // früher: „48 Punkte in 2 Reihen à 24“ – gemeint waren 24 Punkte mit je oben und unten
                int half = n / 2;
                if (n % 2 == 0 && n > 24 && used <= half && (cols == half || cols == 0)) n = half;
                for (int i = 1; i <= n; i++)
                {
                    var s = points.FirstOrDefault(x => x.Number == i);
                    Add(new DevicePort { DeviceId = dev, Kind = PortKinds.AudioIn, Number = i, Name = s?.Label ?? "", Mode = s?.Mode is { Length: > 0 } m ? m : RoutingRoles.PatchModes[1], Notes = s?.Notes ?? "" });
                    Add(new DevicePort { DeviceId = dev, Kind = PortKinds.AudioOut, Number = i, Name = s?.Label ?? "" });
                }
                continue;
            }
            foreach (var s in own)
            {
                var kind = s.Type switch
                {
                    SlotTypes.Channel or SlotTypes.Input => PortKinds.AudioIn,
                    SlotTypes.Output => PortKinds.AudioOut,
                    SlotTypes.MidiIn => PortKinds.MidiIn,
                    SlotTypes.MidiOut => PortKinds.MidiOut,
                    _ => null
                };
                if (kind == null || Hub(dev, kind, s.Number) != null) continue;
                Add(new DevicePort { DeviceId = dev, Kind = kind, Number = s.Number, Name = s.Label, Signal = s.Mode, Notes = s.Notes });
            }
        }

        // 2. Kabel
        var cables = new List<(long Out, long In)>();
        void Cable(DevicePort o, DevicePort i)
        {
            if (o == null || i == null) return;
            if (cables.Any(x => x.Out == o.Id && x.In == i.Id)) return;
            if (cables.Any(x => x.Out == o.Id || x.In == i.Id)) return;   // Buchse schon belegt: erste Angabe gilt
            using var ins = Cmd(c, tx, "INSERT INTO cables(out_port_id,in_port_id) VALUES($o,$i)", ("$o", o.Id), ("$i", i.Id));
            ins.ExecuteNonQuery();
            cables.Add((o.Id, i.Id));
        }
        bool Taken(DevicePort p) => cables.Any(x => x.Out == p.Id || x.In == p.Id);

        // Anschluss am anderen Gerät finden oder anlegen
        DevicePort Resolve(long dev, string text, string kind, int fallback)
        {
            if (roles.TryGetValue(dev, out var hr))
            {
                var (k1, k2) = HubKinds(hr.Role);
                if (kind == k1 || kind == k2)
                {
                    int n = Number(text) ?? fallback;
                    return Hub(dev, kind, n) ?? Add(new DevicePort { DeviceId = dev, Kind = kind, Number = n });
                }
            }
            var name = text;
            if (Regex.IsMatch(name, @"^\d+$")) name = (kind == PortKinds.AudioOut ? "Out " : kind == PortKinds.AudioIn ? "In " : PortKinds.IsOut(kind) ? "MIDI Out " : "MIDI In ") + name;
            if (name.Length == 0 && PortKinds.IsMidi(kind)) name = PortKinds.DefaultName(kind, 1);
            var mine = ports.Where(p => p.DeviceId == dev && p.Kind == kind).ToList();
            if (name.Length > 0)
            {
                var hit = mine.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) && !Taken(p));
                if (hit != null) return hit;
                if (mine.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))) name += $" ({mine.Count + 1})";
            }
            int next = mine.Select(p => p.Number).DefaultIfEmpty(0).Max() + 1;
            return Add(new DevicePort { DeviceId = dev, Kind = kind, Number = next, Name = name.Length > 0 ? name : PortKinds.DefaultName(kind, next) });
        }

        foreach (var s in slots.Where(s => roles.ContainsKey(s.Device)).OrderBy(s => s.Type == SlotTypes.Patch ? 0 : 1).ThenBy(s => s.Device).ThenBy(s => s.Number))
        {
            bool midi = SlotTypes.IsMidi(s.Type);
            string inKind = midi ? PortKinds.MidiIn : PortKinds.AudioIn;
            string outKind = midi ? PortKinds.MidiOut : PortKinds.AudioOut;
            // Quelle → Eingang des Studio-Plan-Geräts
            if (s.Src is long src && s.Type is SlotTypes.Patch or SlotTypes.Channel or SlotTypes.Input or SlotTypes.MidiIn)
            {
                var hubIn = Hub(s.Device, inKind, s.Number);
                if (hubIn != null && !Taken(hubIn)) Cable(Resolve(src, s.SrcPort, outKind, s.Number), hubIn);
            }
            // Ausgang des Studio-Plan-Geräts → Ziel
            if (s.Tgt is long tgt && s.Type is SlotTypes.Patch or SlotTypes.Output or SlotTypes.MidiOut)
            {
                var hubOut = Hub(s.Device, outKind, s.Number);
                if (hubOut != null && !Taken(hubOut)) Cable(hubOut, Resolve(tgt, s.TgtPort, inKind, s.Number));
            }
        }
        tx.Commit();
    }

    private static int? Number(string text)
    {
        var m = Regex.Match(text ?? "", @"\d+");
        return m.Success && int.TryParse(m.Value, out var n) ? n : null;
    }
}
