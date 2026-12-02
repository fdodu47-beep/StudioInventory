using System.Globalization;
using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>
/// Preisalarm für die Wishlist (ab 1.35.0): gefundene Angebote (Shops und Kleinanzeigen) je Wunsch,
/// Preisverlauf der Shops und Einstellungen je Wunsch (eigener Suchbegriff, ausgeschlossen).
/// </summary>
public partial class Database
{
    private static void EnsurePriceWatchSchema(SqliteConnection c)
    {
        using var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS price_offers(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL,
    source TEXT NOT NULL DEFAULT 'shop',
    shop TEXT NOT NULL DEFAULT '',
    url TEXT NOT NULL DEFAULT '',
    title TEXT NOT NULL DEFAULT '',
    price REAL NULL,
    price_text TEXT NOT NULL DEFAULT '',
    prev_price REAL NULL,
    location TEXT NOT NULL DEFAULT '',
    shipping INTEGER NOT NULL DEFAULT 0,
    posted TEXT NOT NULL DEFAULT '',
    first_seen TEXT NOT NULL DEFAULT '',
    last_seen TEXT NOT NULL DEFAULT '',
    active INTEGER NOT NULL DEFAULT 1,
    hidden INTEGER NOT NULL DEFAULT 0,
    alarm TEXT NOT NULL DEFAULT '',
    UNIQUE(device_id, url)
);
CREATE TABLE IF NOT EXISTS price_history(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL,
    day TEXT NOT NULL,
    shop TEXT NOT NULL DEFAULT '',
    price REAL NOT NULL,
    UNIQUE(device_id, day, shop)
);
CREATE TABLE IF NOT EXISTS price_watch(
    device_id INTEGER PRIMARY KEY,
    enabled INTEGER NOT NULL DEFAULT 1,
    query TEXT NOT NULL DEFAULT '',
    exclude TEXT NOT NULL DEFAULT '',
    last_check TEXT NOT NULL DEFAULT ''
);");
        cmd.ExecuteNonQuery();
    }

    private static PriceOffer ReadOffer(SqliteDataReader r) => new()
    {
        Id = L(r, "id"), DeviceId = L(r, "device_id"), Source = S(r, "source"), Shop = S(r, "shop"), Url = S(r, "url"),
        Title = S(r, "title"), Price = Dbl(r, "price"), PriceText = S(r, "price_text"), PrevPrice = Dbl(r, "prev_price"),
        Location = S(r, "location"), Shipping = L(r, "shipping") != 0, Posted = S(r, "posted"),
        FirstSeen = S(r, "first_seen"), LastSeen = S(r, "last_seen"), Active = L(r, "active") != 0,
        Hidden = L(r, "hidden") != 0, Alarm = S(r, "alarm")
    };

    /// <summary>Angebote eines Wunsches (deviceId) oder aller Wünsche (null).</summary>
    public List<PriceOffer> GetOffers(long? deviceId = null, bool includeInactive = false)
    {
        var list = new List<PriceOffer>();
        using var c = Open();
        var where = new List<string>();
        if (deviceId.HasValue) where.Add("device_id=$d");
        if (!includeInactive) where.Add("active=1");
        var sql = "SELECT * FROM price_offers" + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "") +
                  " ORDER BY price IS NULL, price, id";
        using var cmd = Cmd(c, null, sql, ("$d", (object)deviceId));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadOffer(r));
        return list;
    }

    /// <summary>Angebot speichern oder aktualisieren (Schlüssel: Wunsch + Link). Gibt das alte Angebot zurück (oder null).</summary>
    public PriceOffer UpsertOffer(PriceOffer o, string now)
    {
        using var c = Open();
        PriceOffer old = null;
        using (var q = Cmd(c, null, "SELECT * FROM price_offers WHERE device_id=$d AND url=$u", ("$d", o.DeviceId), ("$u", o.Url)))
        using (var r = q.ExecuteReader())
            if (r.Read()) old = ReadOffer(r);
        if (old == null)
        {
            using var ins = Cmd(c, null, @"INSERT INTO price_offers(device_id,source,shop,url,title,price,price_text,location,shipping,posted,first_seen,last_seen,active,alarm)
VALUES($d,$s,$sh,$u,$t,$p,$pt,$l,$sp,$po,$now,$now,1,$a)",
                ("$d", o.DeviceId), ("$s", o.Source), ("$sh", o.Shop ?? ""), ("$u", o.Url), ("$t", o.Title ?? ""), ("$p", (object)o.Price),
                ("$pt", o.PriceText ?? ""), ("$l", o.Location ?? ""), ("$sp", o.Shipping ? 1 : 0), ("$po", o.Posted ?? ""), ("$now", now), ("$a", o.Alarm ?? ""));
            ins.ExecuteNonQuery();
        }
        else
        {
            var prev = old.Price.HasValue && o.Price.HasValue && Math.Abs(old.Price.Value - o.Price.Value) > 0.009 ? old.Price : old.PrevPrice;
            var alarm = string.IsNullOrEmpty(o.Alarm) ? old.Alarm : o.Alarm;
            using var upd = Cmd(c, null, @"UPDATE price_offers SET shop=$sh,title=$t,price=$p,price_text=$pt,prev_price=$pp,location=$l,shipping=$sp,
posted=CASE WHEN $po='' THEN posted ELSE $po END,last_seen=$now,active=1,alarm=$a WHERE id=$id",
                ("$sh", o.Shop ?? ""), ("$t", o.Title ?? ""), ("$p", (object)o.Price), ("$pt", o.PriceText ?? ""), ("$pp", (object)prev),
                ("$l", o.Location ?? ""), ("$sp", o.Shipping ? 1 : 0), ("$po", o.Posted ?? ""), ("$now", now), ("$a", alarm ?? ""), ("$id", old.Id));
            upd.ExecuteNonQuery();
        }
        return old;
    }

    /// <summary>Angebote einer Quelle, die bei dieser Prüfung nicht mehr gefunden wurden, als beendet markieren.</summary>
    public void DeactivateOffers(long deviceId, string source, string now)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE price_offers SET active=0, alarm='' WHERE device_id=$d AND source=$s AND last_seen<>$now",
            ("$d", deviceId), ("$s", source), ("$now", now));
        cmd.ExecuteNonQuery();
    }

    public void SetOfferHidden(long id, bool hidden)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE price_offers SET hidden=$h, alarm=CASE WHEN $h=1 THEN '' ELSE alarm END WHERE id=$id", ("$h", hidden ? 1 : 0), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Alarme als gesehen markieren (eines Wunsches oder aller).</summary>
    public void ClearAlarms(long? deviceId = null)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE price_offers SET alarm='' WHERE alarm<>''" + (deviceId.HasValue ? " AND device_id=$d" : ""), ("$d", (object)deviceId));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Alles zu einem Wunsch löschen (z. B. nach dem Kauf).</summary>
    public void DeletePriceWatch(long deviceId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "DELETE FROM price_offers WHERE device_id=$d; DELETE FROM price_history WHERE device_id=$d; DELETE FROM price_watch WHERE device_id=$d;", ("$d", deviceId));
        cmd.ExecuteNonQuery();
    }

    public void AddPriceHistory(long deviceId, string day, string shop, double price)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "INSERT OR REPLACE INTO price_history(device_id,day,shop,price) VALUES($d,$day,$s,$p)",
            ("$d", deviceId), ("$day", day), ("$s", shop ?? ""), ("$p", price));
        cmd.ExecuteNonQuery();
    }

    public List<(string Day, string Shop, double Price)> GetPriceHistory(long deviceId)
    {
        var list = new List<(string, string, double)>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT day, shop, price FROM price_history WHERE device_id=$d ORDER BY day, shop", ("$d", deviceId));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add((r.GetString(0), r.GetString(1), r.GetDouble(2)));
        return list;
    }

    public PriceWatchSettings GetPriceWatch(long deviceId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM price_watch WHERE device_id=$d", ("$d", deviceId));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return new PriceWatchSettings { DeviceId = deviceId };
        return new PriceWatchSettings
        {
            DeviceId = deviceId, Enabled = L(r, "enabled") != 0, Query = S(r, "query"), Exclude = S(r, "exclude"), LastCheck = S(r, "last_check")
        };
    }

    public void SavePriceWatch(PriceWatchSettings s)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"INSERT INTO price_watch(device_id,enabled,query,exclude,last_check) VALUES($d,$e,$q,$x,$l)
ON CONFLICT(device_id) DO UPDATE SET enabled=$e, query=$q, exclude=$x, last_check=$l",
            ("$d", s.DeviceId), ("$e", s.Enabled ? 1 : 0), ("$q", s.Query ?? ""), ("$x", s.Exclude ?? ""), ("$l", s.LastCheck ?? ""));
        cmd.ExecuteNonQuery();
    }
}
