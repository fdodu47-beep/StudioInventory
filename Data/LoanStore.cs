using System.Globalization;
using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>
/// Verleih (ab 1.36.0): wer hat welches Gerät seit wann, Rückgabe bis, Rückgabe-Vermerk und Verlauf je Gerät.
/// Beim Verleihen wird der Status „Verliehen“ gesetzt, bei der Rückgabe der vorherige Status wiederhergestellt.
/// </summary>
public partial class Database
{
    private static void EnsureLoanSchema(SqliteConnection c)
    {
        using var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS loans(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL,
    person TEXT NOT NULL DEFAULT '',
    contact TEXT NOT NULL DEFAULT '',
    since TEXT NOT NULL DEFAULT '',
    due TEXT NOT NULL DEFAULT '',
    returned TEXT NOT NULL DEFAULT '',
    return_note TEXT NOT NULL DEFAULT '',
    prev_status TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS ix_loans_device ON loans(device_id);");
        cmd.ExecuteNonQuery();
    }

    private static Loan ReadLoan(SqliteDataReader r) => new()
    {
        Id = L(r, "id"), DeviceId = L(r, "device_id"), Person = S(r, "person"), Contact = S(r, "contact"), Since = S(r, "since"),
        Due = S(r, "due"), Returned = S(r, "returned"), ReturnNote = S(r, "return_note"), PrevStatus = S(r, "prev_status"), Notes = S(r, "notes")
    };

    /// <summary>Verleih-Verlauf eines Geräts (neueste zuerst) oder aller Geräte.</summary>
    public List<Loan> GetLoans(long? deviceId = null, bool openOnly = false)
    {
        var list = new List<Loan>();
        using var c = Open();
        var where = new List<string>();
        if (deviceId.HasValue) where.Add("device_id=$d");
        if (openOnly) where.Add("returned=''");
        using var cmd = Cmd(c, null, "SELECT * FROM loans" + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") +
                                     " ORDER BY returned<>'' , since DESC, id DESC", ("$d", (object)deviceId));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadLoan(r));
        return list;
    }

    /// <summary>Namen, an die schon einmal verliehen wurde (für die Auswahl).</summary>
    public List<string> GetBorrowers()
    {
        var list = new List<string>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT person FROM loans WHERE person<>'' GROUP BY person ORDER BY MAX(id) DESC");
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    /// <summary>Gerät verleihen: offene Einträge schließen, neuen anlegen, Status „Verliehen“ setzen.</summary>
    public long StartLoan(Loan loan)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        string prev = "";
        using (var q = Cmd(c, tx, "SELECT status FROM devices WHERE id=$d", ("$d", loan.DeviceId)))
            prev = Convert.ToString(q.ExecuteScalar(), CultureInfo.InvariantCulture) ?? "";
        if (prev == Catalog.StatusLent)
        {
            // es gab schon einen offenen Verleih – dessen vorherigen Status übernehmen
            using var p = Cmd(c, tx, "SELECT prev_status FROM loans WHERE device_id=$d AND returned='' ORDER BY id DESC LIMIT 1", ("$d", loan.DeviceId));
            prev = Convert.ToString(p.ExecuteScalar(), CultureInfo.InvariantCulture) ?? Catalog.StatusInventory;
        }
        if (string.IsNullOrEmpty(prev) || prev == Catalog.StatusLent) prev = Catalog.StatusInventory;
        var today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        using (var close = Cmd(c, tx, "UPDATE loans SET returned=$t WHERE device_id=$d AND returned=''", ("$t", today), ("$d", loan.DeviceId)))
            close.ExecuteNonQuery();
        long id;
        using (var ins = Cmd(c, tx, @"INSERT INTO loans(device_id,person,contact,since,due,prev_status,notes) VALUES($d,$p,$c,$s,$u,$ps,$n); SELECT last_insert_rowid();",
                   ("$d", loan.DeviceId), ("$p", loan.Person ?? ""), ("$c", loan.Contact ?? ""), ("$s", loan.Since ?? ""), ("$u", loan.Due ?? ""),
                   ("$ps", prev), ("$n", loan.Notes ?? "")))
            id = Convert.ToInt64(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
        using (var upd = Cmd(c, tx, "UPDATE devices SET status=$s, updated_at=$now WHERE id=$d",
                   ("$s", Catalog.StatusLent), ("$now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)), ("$d", loan.DeviceId)))
            upd.ExecuteNonQuery();
        tx.Commit();
        return id;
    }

    /// <summary>Angaben eines Verleihs ändern (ohne Status).</summary>
    public void UpdateLoan(Loan loan)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE loans SET person=$p, contact=$c, since=$s, due=$u, returned=$r, return_note=$rn, notes=$n WHERE id=$id",
            ("$p", loan.Person ?? ""), ("$c", loan.Contact ?? ""), ("$s", loan.Since ?? ""), ("$u", loan.Due ?? ""), ("$r", loan.Returned ?? ""),
            ("$rn", loan.ReturnNote ?? ""), ("$n", loan.Notes ?? ""), ("$id", loan.Id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Rückgabe vermerken und den Status von vor dem Verleih wiederherstellen.</summary>
    public void ReturnLoan(long loanId, string returned, string note)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        long dev = 0; string prev = Catalog.StatusInventory;
        using (var q = Cmd(c, tx, "SELECT device_id, prev_status FROM loans WHERE id=$id", ("$id", loanId)))
        using (var r = q.ExecuteReader())
            if (r.Read()) { dev = r.GetInt64(0); prev = r.IsDBNull(1) || r.GetString(1).Length == 0 ? Catalog.StatusInventory : r.GetString(1); }
        if (dev == 0) return;
        using (var u = Cmd(c, tx, "UPDATE loans SET returned=$r, return_note=$n WHERE id=$id", ("$r", returned), ("$n", note ?? ""), ("$id", loanId)))
            u.ExecuteNonQuery();
        using (var s = Cmd(c, tx, "UPDATE devices SET status=$s, updated_at=$now WHERE id=$d AND status=$lent",
                   ("$s", prev), ("$now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)), ("$d", dev), ("$lent", Catalog.StatusLent)))
            s.ExecuteNonQuery();
        tx.Commit();
    }

    public void DeleteLoan(long loanId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "DELETE FROM loans WHERE id=$id", ("$id", loanId));
        cmd.ExecuteNonQuery();
    }
}
