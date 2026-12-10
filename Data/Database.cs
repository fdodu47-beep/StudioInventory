using System.Globalization;
using System.Text.RegularExpressions;
using StudioInventory.Models;
using Microsoft.Data.Sqlite;

namespace StudioInventory.Data;

/// <summary>SQLite-Datenzugriff. Datei: &lt;Datenordner&gt;\inventar.db (Standard: %LOCALAPPDATA%\StudioInventory).
/// Pfade zu Bildern und Dokumenten im Datenordner werden relativ gespeichert, damit der Ordner
/// (z. B. per Synology Drive) zwischen mehreren Rechnern synchronisiert werden kann.</summary>
public partial class Database
{
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss";
    private readonly string _cs;

    public string DataDir { get; }
    public string DbPath { get; }
    public string ImagesDir { get; }
    public string FilesDir { get; }

    public const string DbFileName = "inventar.db";
    private static string _root = "";

    /// <param name="seedDemo">false: neue Datenbank ohne Demo-Daten anlegen (ab 1.40.3).</param>
    public Database(string dataDir, bool seedDemo = true)
    {
        DataDir = Path.GetFullPath(dataDir);
        _root = DataDir;
        ImagesDir = Path.Combine(DataDir, "images");
        FilesDir = Path.Combine(DataDir, "files");
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(ImagesDir);
        Directory.CreateDirectory(FilesDir);
        DbPath = Path.Combine(DataDir, DbFileName);
        // Ohne Connection-Pool: die Datei wird nach jeder Abfrage freigegeben (wichtig für die Synchronisation).
        _cs = new SqliteConnectionStringBuilder { DataSource = DbPath, Pooling = false }.ToString();
        EnsureSchema();
        if (!seedDemo && GetMeta("seeded") != "1") SetMeta("seeded", "1");
        SeedData.SeedIfEmpty(this);
    }

    // ------------------------------------------------------------ Grundlagen

    private SqliteConnection Open()
    {
        var c = new SqliteConnection(_cs);
        c.Open();
        using var p = c.CreateCommand();
        p.CommandText = "PRAGMA foreign_keys = ON;";
        p.ExecuteNonQuery();
        return c;
    }

    private static SqliteCommand Cmd(SqliteConnection c, SqliteTransaction tx, string sql, params (string Name, object Value)[] ps)
    {
        var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        if (tx != null) cmd.Transaction = tx;
        foreach (var (name, value) in ps)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    // ------------------------------------------------------------ Pfade (relativ zum Datenordner)

    private static readonly Regex DataSubPath = new(@"[\\/](images|files)[\\/]\d+[\\/][^\\/]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Pfad für die Datenbank: innerhalb des Datenordners relativ; im Projektordner (Rechnungen, Manuals,
    /// Software …) relativ mit „..\“; sonst unverändert.</summary>
    internal static string Store(string path)
    {
        if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path) || string.IsNullOrEmpty(_root)) return path;
        var full = Path.GetFullPath(path);
        var prefix = _root.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        if (full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return full.Substring(prefix.Length);
        var parent = Directory.GetParent(_root.TrimEnd('\\', '/'))?.FullName;
        if (parent != null)
        {
            var pprefix = parent.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            if (full.StartsWith(pprefix, StringComparison.OrdinalIgnoreCase)) return Path.GetRelativePath(_root, full);
        }
        return path;
    }

    /// <summary>Gespeicherten Pfad in einen vollständigen Pfad auf diesem Rechner umwandeln.</summary>
    internal static string Resolve(string stored)
    {
        if (string.IsNullOrEmpty(stored)) return stored;
        if (!Path.IsPathRooted(stored)) return Path.GetFullPath(Path.Combine(_root, stored));
        if (File.Exists(stored)) return stored;
        // Absoluter Pfad von einem anderen Rechner/Ordner: im eigenen Datenordner suchen
        var m = DataSubPath.Match(stored);
        if (m.Success)
        {
            var local = Path.Combine(_root, m.Value.TrimStart('\\', '/'));
            if (File.Exists(local)) return local;
        }
        return stored;
    }

    /// <summary>Absolute Pfade, die in den Datenordner zeigen, in relative umwandeln (Migration ab 1.3.0).</summary>
    private static void NormalizePaths(SqliteConnection c, string oldRoot = null)
    {
        foreach (var table in new[] { "device_images", "device_documents" })
        {
            var updates = new List<(long Id, string Path)>();
            using (var q = Cmd(c, null, $"SELECT id, path FROM {table}"))
            using (var r = q.ExecuteReader())
                while (r.Read())
                {
                    var p = r.IsDBNull(1) ? "" : r.GetString(1);
                    if (string.IsNullOrEmpty(p) || !Path.IsPathRooted(p)) continue;
                    string rel = null;
                    foreach (var root in new[] { _root, oldRoot })
                    {
                        if (string.IsNullOrEmpty(root)) continue;
                        var prefix = root.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                        if (p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { rel = p.Substring(prefix.Length); break; }
                    }
                    if (rel == null)
                    {
                        var m = DataSubPath.Match(p);
                        if (m.Success && !File.Exists(p) && File.Exists(Path.Combine(_root, m.Value.TrimStart('\\', '/'))))
                            rel = m.Value.TrimStart('\\', '/');
                    }
                    if (rel != null) updates.Add((r.GetInt64(0), rel));
                }
            foreach (var (id, rel) in updates)
            {
                using var u = Cmd(c, null, $"UPDATE {table} SET path=$p WHERE id=$id", ("$p", rel), ("$id", id));
                u.ExecuteNonQuery();
            }
        }
    }

    private static string Now() => DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture);
    private static string D(DateTime t) => t.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static DateTime ParseDate(string s)
        => DateTime.TryParseExact(s, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : DateTime.Now;

    private static string S(SqliteDataReader r, string col)
    {
        int i = r.GetOrdinal(col);
        return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture);
    }

    private static long L(SqliteDataReader r, string col)
    {
        int i = r.GetOrdinal(col);
        return r.IsDBNull(i) ? 0 : Convert.ToInt64(r.GetValue(i), CultureInfo.InvariantCulture);
    }

    private static int? NInt(SqliteDataReader r, string col)
    {
        int o;
        try { o = r.GetOrdinal(col); } catch { return null; }
        return r.IsDBNull(o) ? null : (int)r.GetInt64(o);
    }

    private static double? Dbl(SqliteDataReader r, string col)
    {
        int i = r.GetOrdinal(col);
        return r.IsDBNull(i) ? null : Convert.ToDouble(r.GetValue(i), CultureInfo.InvariantCulture);
    }

    private int Scalar(string sql)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, sql);
        var o = cmd.ExecuteScalar();
        return o is null || o is DBNull ? 0 : Convert.ToInt32(o, CultureInfo.InvariantCulture);
    }

    private void EnsureSchema()
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS devices(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    inventory_id TEXT NOT NULL DEFAULT '',
    name TEXT NOT NULL,
    manufacturer TEXT NOT NULL DEFAULT '',
    category TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'Im Inventar',
    module_type TEXT NOT NULL DEFAULT '',
    price REAL NULL,
    description TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT '',
    notes_updated_at TEXT NULL,
    hp INTEGER NULL,
    case_name TEXT NOT NULL DEFAULT '',
    is_favorite INTEGER NOT NULL DEFAULT 0,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS device_images(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    path TEXT NOT NULL,
    sort_order INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS device_specs(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    spec_key TEXT NOT NULL,
    spec_value TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS device_documents(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    path TEXT NOT NULL,
    doc_type TEXT NOT NULL DEFAULT '',
    language TEXT NOT NULL DEFAULT '',
    size_bytes INTEGER NOT NULL DEFAULT 0,
    added_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS device_firmware(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    component TEXT NOT NULL,
    version TEXT NOT NULL DEFAULT '',
    state TEXT NOT NULL DEFAULT '',
    sort_order INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS device_links(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    title TEXT NOT NULL,
    url TEXT NOT NULL,
    sort_order INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS maintenance(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    date TEXT NOT NULL,
    kind TEXT NOT NULL,
    details TEXT NOT NULL DEFAULT '',
    cost REAL NULL,
    created_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS maintenance_reminders(
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    kind TEXT NOT NULL,
    interval_months INTEGER NOT NULL,
    PRIMARY KEY(device_id, kind)
);
CREATE INDEX IF NOT EXISTS ix_maint_device ON maintenance(device_id);
CREATE TABLE IF NOT EXISTS routing_slots(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id INTEGER NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    slot_type TEXT NOT NULL,
    number INTEGER NOT NULL,
    label TEXT NOT NULL DEFAULT '',
    source_device_id INTEGER NULL REFERENCES devices(id) ON DELETE SET NULL,
    source_port TEXT NOT NULL DEFAULT '',
    target_device_id INTEGER NULL REFERENCES devices(id) ON DELETE SET NULL,
    target_port TEXT NOT NULL DEFAULT '',
    mode TEXT NOT NULL DEFAULT '',
    notes TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS ix_routing_device ON routing_slots(device_id);
CREATE TABLE IF NOT EXISTS meta(key TEXT PRIMARY KEY, value TEXT);
CREATE TABLE IF NOT EXISTS software(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL,
    manufacturer TEXT NOT NULL DEFAULT '',
    type TEXT NOT NULL DEFAULT '',
    format TEXT NOT NULL DEFAULT '',
    category TEXT NOT NULL DEFAULT '',
    version TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT 'Aktiv',
    license_type TEXT NOT NULL DEFAULT '',
    license_key TEXT NOT NULL DEFAULT '',
    license_manager TEXT NOT NULL DEFAULT '',
    account_email TEXT NOT NULL DEFAULT '',
    activations_total INTEGER NULL,
    activations_used INTEGER NULL,
    transferable INTEGER NOT NULL DEFAULT 0,
    subscription_renewal TEXT NOT NULL DEFAULT '',
    subscription_cost_year REAL NULL,
    cancel_notice_days INTEGER NULL,
    purchase_date TEXT NOT NULL DEFAULT '',
    dealer TEXT NOT NULL DEFAULT '',
    price REAL NULL,
    free_updates_until TEXT NOT NULL DEFAULT '',
    installed_on TEXT NOT NULL DEFAULT '',
    install_path TEXT NOT NULL DEFAULT '',
    size_gb REAL NULL,
    download_url TEXT NOT NULL DEFAULT '',
    installer_path TEXT NOT NULL DEFAULT '',
    requirements TEXT NOT NULL DEFAULT '',
    device_id INTEGER NULL,
    notes TEXT NOT NULL DEFAULT '',
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS software_documents(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    software_id INTEGER NOT NULL REFERENCES software(id) ON DELETE CASCADE,
    title TEXT NOT NULL DEFAULT '',
    path TEXT NOT NULL,
    doc_type TEXT NOT NULL DEFAULT '',
    added_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS software_links(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    software_id INTEGER NOT NULL REFERENCES software(id) ON DELETE CASCADE,
    title TEXT NOT NULL DEFAULT '',
    url TEXT NOT NULL,
    sort_order INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE IF NOT EXISTS library_ignored(
    path TEXT PRIMARY KEY,
    ignored_at TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS invoice_files(
    file_key TEXT PRIMARY KEY,
    numbers TEXT NOT NULL DEFAULT '',
    status TEXT NOT NULL DEFAULT '',
    processed_at TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_images_device ON device_images(device_id);
CREATE INDEX IF NOT EXISTS ix_docs_device ON device_documents(device_id);
");
        cmd.ExecuteNonQuery();

        // 1.17.2: Rechner „Studio-PC“ heißt „pc-mucke“
        using (var ren = Cmd(c, null, "UPDATE software SET installed_on=REPLACE(installed_on,'Studio-PC','pc-mucke') WHERE installed_on LIKE '%Studio-PC%'"))
            ren.ExecuteNonQuery();

        // Migrationen (neue Spalten in bestehenden Datenbanken ergänzen)
        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var info = Cmd(c, null, "PRAGMA table_info(devices)"))
        using (var r = info.ExecuteReader())
            while (r.Read()) cols.Add(r.GetString(1));
        if (!cols.Contains("market_value"))
        {
            using var alter = Cmd(c, null, "ALTER TABLE devices ADD COLUMN market_value REAL NULL; ALTER TABLE devices ADD COLUMN market_checked_at TEXT NULL;");
            alter.ExecuteNonQuery();
        }
        if (!cols.Contains("routing_role"))
        {
            using var alter = Cmd(c, null, @"ALTER TABLE devices ADD COLUMN routing_role TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN routing_cols INTEGER NOT NULL DEFAULT 0;
ALTER TABLE devices ADD COLUMN midi_channel TEXT NOT NULL DEFAULT '';");
            alter.ExecuteNonQuery();
        }
        if (!cols.Contains("serial_number"))
        {
            using var alter = Cmd(c, null, @"ALTER TABLE devices ADD COLUMN serial_number TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN purchase_date TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN dealer TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN warranty_until TEXT NOT NULL DEFAULT '';");
            alter.ExecuteNonQuery();
            MigratePurchaseNotes(c);
        }

        if (!cols.Contains("rack_row"))
        {
            using var alter = Cmd(c, null, "ALTER TABLE devices ADD COLUMN rack_row INTEGER NULL; ALTER TABLE devices ADD COLUMN rack_pos INTEGER NULL;");
            alter.ExecuteNonQuery();
        }

        if (!cols.Contains("for_sale"))
        {
            using var alter = Cmd(c, null, @"ALTER TABLE devices ADD COLUMN for_sale INTEGER NOT NULL DEFAULT 0;
ALTER TABLE devices ADD COLUMN asking_price REAL NULL;
ALTER TABLE devices ADD COLUMN sale_condition TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN sale_extras TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN sale_shipping TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN sale_negotiable INTEGER NOT NULL DEFAULT 1;
ALTER TABLE devices ADD COLUMN sale_text TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN sale_listed_at TEXT NOT NULL DEFAULT '';
ALTER TABLE devices ADD COLUMN sold_price REAL NULL;
ALTER TABLE devices ADD COLUMN sold_date TEXT NOT NULL DEFAULT '';");
            alter.ExecuteNonQuery();
        }

        NormalizePaths(c);
        EnsureFilesSchema(c);
        EnsurePortsSchema(c);
        EnsureRackSchema(c);
        EnsureCableSchema(c);
        EnsurePriceWatchSchema(c);
        EnsureLoanSchema(c);
        EnsureWishInboxSchema(c);
    }

    private static readonly Regex BoughtLine = new(@"^\s*Gekauft:\s*(\S+)\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline);

    /// <summary>Einmalig (1.4.0): „Gekauft: 04.2025“ aus Notizen bzw. technischen Daten ins Feld Kaufdatum übernehmen.</summary>
    private static void MigratePurchaseNotes(SqliteConnection c)
    {
        var found = new List<(long Id, string Date, string Notes)>();
        using (var q = Cmd(c, null, @"SELECT d.id, d.notes, (SELECT spec_value FROM device_specs s WHERE s.device_id=d.id AND s.spec_key='Gekauft' LIMIT 1) AS spec
FROM devices d"))
        using (var r = q.ExecuteReader())
            while (r.Read())
            {
                var notes = r.IsDBNull(1) ? "" : r.GetString(1);
                var spec = r.IsDBNull(2) ? "" : r.GetString(2);
                string raw = spec;
                string newNotes = notes;
                if (!notes.TrimStart().StartsWith("<", StringComparison.Ordinal))
                {
                    var m = BoughtLine.Match(notes);
                    if (m.Success)
                    {
                        if (raw.Length == 0) raw = m.Groups[1].Value;
                        newNotes = BoughtLine.Replace(notes, "").Replace("\r\n\r\n", "\r\n").Trim('\r', '\n', ' ');
                    }
                }
                if (raw.Length > 0 && Fmt.TryParseFlexDate(raw, out var stored) && stored.Length > 0)
                    found.Add((r.GetInt64(0), stored, newNotes));
            }
        foreach (var (id, date, notes) in found)
        {
            using var u = Cmd(c, null, @"UPDATE devices SET purchase_date=$d, notes=$n WHERE id=$id;
DELETE FROM device_specs WHERE device_id=$id AND spec_key='Gekauft';", ("$d", date), ("$n", notes), ("$id", id));
            u.ExecuteNonQuery();
        }
    }

    public string GetMeta(string key)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT value FROM meta WHERE key=$k", ("$k", key));
        return cmd.ExecuteScalar() as string;
    }

    public void SetMeta(string key, string value)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "INSERT INTO meta(key,value) VALUES($k,$v) ON CONFLICT(key) DO UPDATE SET value=excluded.value",
            ("$k", key), ("$v", value));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Geräte

    private const string DeviceSelect = @"
SELECT d.*,
  (SELECT path FROM device_images i WHERE i.device_id=d.id ORDER BY sort_order, id LIMIT 1) AS primary_image,
  (SELECT COUNT(*) FROM device_images i WHERE i.device_id=d.id) AS image_count,
  (SELECT COUNT(*) FROM device_links l WHERE l.device_id=d.id) AS link_count,
  (SELECT url FROM device_links l WHERE l.device_id=d.id ORDER BY sort_order, id LIMIT 1) AS first_url,
  (SELECT person FROM loans o WHERE o.device_id=d.id AND o.returned='' ORDER BY o.id DESC LIMIT 1) AS loan_to,
  (SELECT since FROM loans o WHERE o.device_id=d.id AND o.returned='' ORDER BY o.id DESC LIMIT 1) AS loan_since,
  (SELECT due FROM loans o WHERE o.device_id=d.id AND o.returned='' ORDER BY o.id DESC LIMIT 1) AS loan_due
FROM devices d";

    private static Device ReadDevice(SqliteDataReader r)
    {
        var nu = S(r, "notes_updated_at");
        var hp = L(r, "hp");
        int hpOrd = r.GetOrdinal("hp");
        var primary = S(r, "primary_image");
        var marketAt = S(r, "market_checked_at");
        var firstUrl = S(r, "first_url");
        return new Device
        {
            Id = L(r, "id"),
            InventoryId = S(r, "inventory_id"),
            Name = S(r, "name"),
            Manufacturer = S(r, "manufacturer"),
            Category = S(r, "category"),
            Status = S(r, "status"),
            ModuleType = S(r, "module_type"),
            Price = Dbl(r, "price"),
            Description = S(r, "description"),
            Notes = S(r, "notes"),
            NotesUpdatedAt = string.IsNullOrEmpty(nu) ? null : ParseDate(nu),
            Hp = r.IsDBNull(hpOrd) ? null : (int)hp,
            CaseName = S(r, "case_name"),
            IsFavorite = L(r, "is_favorite") != 0,
            CreatedAt = ParseDate(S(r, "created_at")),
            UpdatedAt = ParseDate(S(r, "updated_at")),
            MarketValue = Dbl(r, "market_value"),
            SerialNumber = S(r, "serial_number"),
            PurchaseDate = S(r, "purchase_date"),
            Dealer = S(r, "dealer"),
            WarrantyUntil = S(r, "warranty_until"),
            RoutingRole = S(r, "routing_role"),
            RoutingColumns = (int)L(r, "routing_cols"),
            MidiChannel = S(r, "midi_channel"),
            PlanSetting = PlanCol(r),
            Rack19Id = NInt(r, "rack19_id"),
            Rack19Unit = NInt(r, "rack19_u"),
            Rack19Height = NInt(r, "rack19_h") ?? 1,
            PowerStripId = NInt(r, "power_strip_id"),
            PowerSocket = NInt(r, "power_socket"),
            PowerCableTypeId = NInt(r, "power_cable_type_id"),
            RackRow = NInt(r, "rack_row"),
            RackPos = NInt(r, "rack_pos"),
            ForSale = L(r, "for_sale") != 0,
            AskingPrice = Dbl(r, "asking_price"),
            SaleCondition = S(r, "sale_condition"),
            SaleExtras = S(r, "sale_extras"),
            SaleShipping = S(r, "sale_shipping"),
            SaleNegotiable = L(r, "sale_negotiable") != 0,
            SaleText = S(r, "sale_text"),
            SaleListedAt = S(r, "sale_listed_at"),
            SoldPrice = Dbl(r, "sold_price"),
            SoldDate = S(r, "sold_date"),
            MarketCheckedAt = string.IsNullOrEmpty(marketAt) ? null : ParseDate(marketAt),
            PrimaryImage = string.IsNullOrEmpty(primary) ? null : Resolve(primary),
            ImageCount = (int)L(r, "image_count"),
            LinkCount = (int)L(r, "link_count"),
            FirstUrl = string.IsNullOrEmpty(firstUrl) ? null : firstUrl,
            LoanTo = S(r, "loan_to"),
            LoanSince = S(r, "loan_since"),
            LoanDue = S(r, "loan_due")
        };
    }

    public List<Device> GetDevices()
    {
        var list = new List<Device>();
        using var c = Open();
        using var cmd = Cmd(c, null, DeviceSelect + " ORDER BY d.updated_at DESC");
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadDevice(r));
        return list;
    }

    public Device GetDevice(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, DeviceSelect + " WHERE d.id=$id", ("$id", id));
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadDevice(r) : null;
    }

    public DeviceDetails GetDetails(long id)
    {
        var dev = GetDevice(id);
        if (dev == null) return null;
        var det = new DeviceDetails { Device = dev };
        det.Maintenance = GetMaintenance(id);
        det.Reminders = GetReminders(id);
        using var c = Open();

        using (var cmd = Cmd(c, null, "SELECT * FROM device_images WHERE device_id=$id ORDER BY sort_order, id", ("$id", id)))
        using (var r = cmd.ExecuteReader())
            while (r.Read())
                det.Images.Add(new DeviceImage { Id = L(r, "id"), DeviceId = id, Path = Resolve(S(r, "path")), SortOrder = (int)L(r, "sort_order") });

        using (var cmd = Cmd(c, null, "SELECT * FROM device_specs WHERE device_id=$id ORDER BY sort_order, id", ("$id", id)))
        using (var r = cmd.ExecuteReader())
            while (r.Read())
                det.Specs.Add(new SpecEntry { Key = S(r, "spec_key"), Value = S(r, "spec_value") });

        det.Documents = ReadDocuments(c, "WHERE x.device_id=$id", id);
        det.Firmware = ReadFirmware(c, "WHERE x.device_id=$id", id);
        AttachFirmwareFiles(det.Firmware, ReadFirmwareFilesFor(c, id));

        using (var cmd = Cmd(c, null, "SELECT * FROM device_links WHERE device_id=$id ORDER BY sort_order, id", ("$id", id)))
        using (var r = cmd.ExecuteReader())
            while (r.Read())
                det.Links.Add(new DeviceLink { Id = L(r, "id"), DeviceId = id, Title = S(r, "title"), Url = S(r, "url") });

        return det;
    }

    /// <summary>Legt ein Gerät an oder aktualisiert es (inkl. Specs, Links, Firmware). Gibt die ID zurück.</summary>
    public long SaveDevice(Device d, IEnumerable<SpecEntry> specs, IEnumerable<DeviceLink> links, IEnumerable<FirmwareEntry> firmware)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        var now = Now();
        (string, object)[] fields =
        {
            ("$inv", d.InventoryId ?? ""), ("$name", d.Name ?? ""), ("$man", d.Manufacturer ?? ""),
            ("$cat", d.Category ?? ""), ("$status", d.Status ?? Catalog.StatusInventory), ("$mt", d.ModuleType ?? ""),
            ("$price", d.Price), ("$desc", d.Description ?? ""), ("$hp", d.Hp), ("$case", d.CaseName ?? ""),
            ("$fav", d.IsFavorite ? 1 : 0), ("$now", now), ("$id", d.Id),
            ("$sn", d.SerialNumber ?? ""), ("$pd", d.PurchaseDate ?? ""), ("$dealer", d.Dealer ?? ""), ("$wu", d.WarrantyUntil ?? "")
        };

        if (d.Id == 0)
        {
            using var ins = Cmd(c, tx, @"INSERT INTO devices(inventory_id,name,manufacturer,category,status,module_type,price,description,hp,case_name,is_favorite,created_at,updated_at,serial_number,purchase_date,dealer,warranty_until)
VALUES($inv,$name,$man,$cat,$status,$mt,$price,$desc,$hp,$case,$fav,$now,$now,$sn,$pd,$dealer,$wu); SELECT last_insert_rowid();", fields);
            d.Id = Convert.ToInt64(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        else
        {
            using var upd = Cmd(c, tx, @"UPDATE devices SET inventory_id=$inv,name=$name,manufacturer=$man,category=$cat,status=$status,
module_type=$mt,price=$price,description=$desc,hp=$hp,
rack_row=CASE WHEN case_name=$case THEN rack_row ELSE NULL END,rack_pos=CASE WHEN case_name=$case THEN rack_pos ELSE NULL END,
case_name=$case,is_favorite=$fav,updated_at=$now,
serial_number=$sn,purchase_date=$pd,dealer=$dealer,warranty_until=$wu WHERE id=$id", fields);
            upd.ExecuteNonQuery();
            // Status im Editor von „Verliehen“ weggeändert: offenen Verleih als zurückgegeben vermerken (ab 1.36.0)
            if (d.Status != Catalog.StatusLent)
            {
                using var ret = Cmd(c, tx, "UPDATE loans SET returned=$t WHERE device_id=$id AND returned=''",
                    ("$t", DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)), ("$id", d.Id));
                ret.ExecuteNonQuery();
            }
        }

        foreach (var t in new[] { "device_specs", "device_links", "device_firmware" })
        {
            using var del = Cmd(c, tx, $"DELETE FROM {t} WHERE device_id=$id", ("$id", d.Id));
            del.ExecuteNonQuery();
        }

        int i = 0;
        foreach (var s in specs ?? Enumerable.Empty<SpecEntry>())
        {
            if (string.IsNullOrWhiteSpace(s.Key)) continue;
            using var cmd = Cmd(c, tx, "INSERT INTO device_specs(device_id,spec_key,spec_value,sort_order) VALUES($id,$k,$v,$o)",
                ("$id", d.Id), ("$k", s.Key.Trim()), ("$v", (s.Value ?? "").Trim()), ("$o", i++));
            cmd.ExecuteNonQuery();
        }
        i = 0;
        foreach (var l in links ?? Enumerable.Empty<DeviceLink>())
        {
            if (string.IsNullOrWhiteSpace(l.Url)) continue;
            var url = l.Url.Trim();
            if (!url.Contains("://")) url = "https://" + url;
            using var cmd = Cmd(c, tx, "INSERT INTO device_links(device_id,title,url,sort_order) VALUES($id,$t,$u,$o)",
                ("$id", d.Id), ("$t", string.IsNullOrWhiteSpace(l.Title) ? url : l.Title.Trim()), ("$u", url), ("$o", i++));
            cmd.ExecuteNonQuery();
        }
        i = 0;
        foreach (var f in firmware ?? Enumerable.Empty<FirmwareEntry>())
        {
            if (string.IsNullOrWhiteSpace(f.Component)) continue;
            using var cmd = Cmd(c, tx, "INSERT INTO device_firmware(device_id,component,version,state,sort_order) VALUES($id,$c,$v,$s,$o)",
                ("$id", d.Id), ("$c", f.Component.Trim()), ("$v", (f.Version ?? "").Trim()), ("$s", f.State ?? "Unbekannt"), ("$o", i++));
            cmd.ExecuteNonQuery();
        }

        tx.Commit();
        return d.Id;
    }

    /// <summary>Nur für Beispieldaten: Zeitstempel setzen.</summary>
    public void SetTimestamps(long id, DateTime updated)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET updated_at=$u, created_at=$u WHERE id=$id", ("$u", D(updated)), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void DeleteDevice(long id)
    {
        using (var c = Open())
        using (var cmd = Cmd(c, null, "DELETE FROM devices WHERE id=$id; DELETE FROM price_offers WHERE device_id=$id; " +
                                      "DELETE FROM price_history WHERE device_id=$id; DELETE FROM price_watch WHERE device_id=$id; " +
                                      "DELETE FROM loans WHERE device_id=$id;", ("$id", id)))
            cmd.ExecuteNonQuery();

        foreach (var dir in new[] { Path.Combine(ImagesDir, id.ToString(CultureInfo.InvariantCulture)), Path.Combine(FilesDir, id.ToString(CultureInfo.InvariantCulture)) })
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { /* Datei evtl. geöffnet */ }
        }
    }

    public void Touch(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET updated_at=$now WHERE id=$id", ("$now", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void SetFavorite(long id, bool fav)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET is_favorite=$f WHERE id=$id", ("$f", fav ? 1 : 0), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void UpdateNotes(long id, string notes)
    {
        using var c = Open();
        var now = Now();
        using var cmd = Cmd(c, null, "UPDATE devices SET notes=$n, notes_updated_at=$now, updated_at=$now WHERE id=$id",
            ("$n", notes ?? ""), ("$now", now), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void MarkPurchased(long id, string newInventoryId, double? price)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET status=$s, inventory_id=$inv, price=$p, updated_at=$now WHERE id=$id",
            ("$s", Catalog.StatusInventory), ("$inv", newInventoryId), ("$p", price), ("$now", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void UpdateMarketValue(long id, double? value)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET market_value=$v, market_checked_at=$t, updated_at=$t WHERE id=$id",
            ("$v", value), ("$t", value.HasValue ? Now() : null), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Eurorack-Plätze (1.16.0)

    /// <summary>Gehäuse, Reihe und Position mehrerer Module in einem Rutsch speichern (leeres Gehäuse = nicht eingebaut).</summary>
    public void SaveRackLayout(IEnumerable<(long Id, string CaseName, int Row, int Pos)> items)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        foreach (var it in items)
        {
            using var cmd = Cmd(c, tx, "UPDATE devices SET case_name=$c, rack_row=$r, rack_pos=$p, updated_at=$t WHERE id=$id",
                ("$c", it.CaseName ?? ""), ("$r", it.Row), ("$p", it.Pos), ("$t", Now()), ("$id", it.Id));
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    // ------------------------------------------------------------ Verkauf (1.13.0)

    /// <summary>Gerät auf die Verkaufsliste setzen bzw. davon entfernen.</summary>
    public void SetForSale(long id, bool forSale)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"UPDATE devices SET for_sale=$f,
  sale_listed_at=CASE WHEN $f=1 AND sale_listed_at='' THEN $d ELSE sale_listed_at END, updated_at=$t WHERE id=$id",
            ("$f", forSale ? 1 : 0), ("$d", DateTime.Today.ToString("yyyy-MM-dd")), ("$t", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void SaveSaleInfo(long id, double? askingPrice, string condition, string extras, string shipping, bool negotiable, string text)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"UPDATE devices SET asking_price=$p, sale_condition=$c, sale_extras=$e, sale_shipping=$s,
  sale_negotiable=$n, sale_text=$x, updated_at=$t WHERE id=$id",
            ("$p", askingPrice), ("$c", condition ?? ""), ("$e", extras ?? ""), ("$s", shipping ?? ""), ("$n", negotiable ? 1 : 0),
            ("$x", text ?? ""), ("$t", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public void SetAskingPrice(long id, double? price)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET asking_price=$p, updated_at=$t WHERE id=$id", ("$p", price), ("$t", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Als verkauft markieren (Status „Verkauft“, Erlös und Datum).</summary>
    public void MarkSold(long id, double? price, string date)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET status=$st, for_sale=0, sold_price=$p, sold_date=$d, updated_at=$t WHERE id=$id",
            ("$st", Catalog.StatusSold), ("$p", price), ("$d", date ?? ""), ("$t", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Verkauf rückgängig: wieder im Inventar und auf der Verkaufsliste.</summary>
    public void UndoSold(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET status=$st, for_sale=1, sold_price=NULL, sold_date='', updated_at=$t WHERE id=$id",
            ("$st", Catalog.StatusInventory), ("$t", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Rechnungen (1.10.0)

    /// <summary>Bereits verarbeitete Rechnungsdateien (Schlüssel = Pfad relativ zum Rechnungsordner, klein).</summary>
    public HashSet<string> GetInvoiceFiles()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT file_key FROM invoice_files");
        using var r = cmd.ExecuteReader();
        while (r.Read()) set.Add(r.GetString(0));
        return set;
    }

    public void MarkInvoiceFile(string key, string numbers, string status)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"INSERT INTO invoice_files(file_key,numbers,status,processed_at) VALUES($k,$n,$s,$t)
ON CONFLICT(file_key) DO UPDATE SET numbers=excluded.numbers, status=excluded.status, processed_at=excluded.processed_at",
            ("$k", key), ("$n", numbers ?? ""), ("$s", status ?? ""), ("$t", Now()));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Titel und Dateinamen aller Belege (zum Erkennen bereits zugeordneter Rechnungsnummern).</summary>
    public string GetReceiptText()
    {
        var sb = new System.Text.StringBuilder();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT title, path FROM device_documents WHERE doc_type='Rechnung'");
        using var r = cmd.ExecuteReader();
        while (r.Read()) sb.Append(r.GetString(0)).Append(' ').Append(r.GetString(1)).Append('\n');
        return sb.ToString();
    }

    /// <summary>Kaufdaten aus einer Rechnung übernehmen (null = Feld unverändert). Mit neuer Inventar-ID wird ein
    /// Wunsch zum Gerät im Inventar.</summary>
    public void ApplyPurchase(long id, string purchaseDate, string dealer, double? price, string warrantyUntil, string newInventoryId)
    {
        var sets = new List<string> { "updated_at=$t" };
        var ps = new List<(string, object)> { ("$t", Now()), ("$id", id) };
        if (!string.IsNullOrEmpty(purchaseDate)) { sets.Add("purchase_date=$pd"); ps.Add(("$pd", purchaseDate)); }
        if (!string.IsNullOrEmpty(dealer)) { sets.Add("dealer=$dl"); ps.Add(("$dl", dealer)); }
        if (price.HasValue && price.Value > 0) { sets.Add("price=$p"); ps.Add(("$p", price.Value)); }
        if (!string.IsNullOrEmpty(warrantyUntil)) { sets.Add("warranty_until=$w"); ps.Add(("$w", warrantyUntil)); }
        if (!string.IsNullOrEmpty(newInventoryId))
        {
            sets.Add("inventory_id=$inv"); sets.Add("status=$st");
            ps.Add(("$inv", newInventoryId)); ps.Add(("$st", Catalog.StatusInventory));
        }
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET " + string.Join(", ", sets) + " WHERE id=$id", ps.ToArray());
        cmd.ExecuteNonQuery();
    }

    public void UpdatePrice(long id, double? price)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET price=$p, updated_at=$t WHERE id=$id", ("$p", price), ("$t", Now()), ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public string NextInventoryId(string prefix, long excludeId = 0)
    {
        int max = 0;
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT inventory_id FROM devices WHERE inventory_id LIKE $p AND id<>$x",
            ("$p", prefix + "-%"), ("$x", excludeId));
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var s = r.IsDBNull(0) ? "" : r.GetString(0);
            if (s.Length > prefix.Length + 1 && int.TryParse(s.Substring(prefix.Length + 1), out var n) && n > max) max = n;
        }
        return $"{prefix}-{max + 1:000}";
    }

    public List<string> GetCaseNames()
    {
        var list = new List<string>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT DISTINCT case_name FROM devices WHERE case_name<>'' ORDER BY case_name");
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    // ------------------------------------------------------------ Bilder

    /// <summary>Alle Bilder aller Geräte (für die Bildergalerie), mit Gerätename, Kategorie und Status.</summary>
    public List<GalleryImage> GetAllImages()
    {
        var list = new List<GalleryImage>();
        using var c = Open();
        using var cmd = Cmd(c, null, @"SELECT i.id, i.device_id, i.path, i.sort_order, d.name, d.manufacturer, d.category, d.status, d.inventory_id
FROM device_images i JOIN devices d ON d.id = i.device_id
ORDER BY d.name COLLATE NOCASE, i.sort_order, i.id");
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new GalleryImage
            {
                Id = L(r, "id"), DeviceId = L(r, "device_id"), Path = Resolve(S(r, "path")), SortOrder = (int)L(r, "sort_order"),
                DeviceName = S(r, "name"), Manufacturer = S(r, "manufacturer"), Category = S(r, "category"), Status = S(r, "status"),
                InventoryId = S(r, "inventory_id")
            });
        return list;
    }

    public void AddImage(long deviceId, string path)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"INSERT INTO device_images(device_id,path,sort_order)
VALUES($id,$p,(SELECT IFNULL(MAX(sort_order),0)+1 FROM device_images WHERE device_id=$id));
UPDATE devices SET updated_at=$now WHERE id=$id;", ("$id", deviceId), ("$p", Store(path)), ("$now", Now()));
        cmd.ExecuteNonQuery();
    }

    public void RemoveImage(DeviceImage img)
    {
        using (var c = Open())
        using (var cmd = Cmd(c, null, "DELETE FROM device_images WHERE id=$id", ("$id", img.Id)))
            cmd.ExecuteNonQuery();
        try { if (img.Path.StartsWith(ImagesDir, StringComparison.OrdinalIgnoreCase) && File.Exists(img.Path)) File.Delete(img.Path); } catch { }
    }

    public void SetPrimaryImage(DeviceImage img)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"UPDATE device_images SET sort_order=(SELECT IFNULL(MIN(sort_order),0)-1 FROM device_images WHERE device_id=$d) WHERE id=$id;
UPDATE devices SET updated_at=$now WHERE id=$d;", ("$d", img.DeviceId), ("$id", img.Id), ("$now", Now()));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Dokumente & Firmware

    private static List<DeviceDocument> ReadDocuments(SqliteConnection c, string where, long id)
    {
        var list = new List<DeviceDocument>();
        using var cmd = Cmd(c, null, $"SELECT x.*, d.name AS device_name FROM device_documents x JOIN devices d ON d.id=x.device_id {where} ORDER BY x.added_at DESC, x.id DESC", ("$id", id));
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new DeviceDocument
            {
                Id = L(r, "id"), DeviceId = L(r, "device_id"), DeviceName = S(r, "device_name"), Title = S(r, "title"), Path = Resolve(S(r, "path")),
                DocType = S(r, "doc_type"), Language = S(r, "language"), SizeBytes = L(r, "size_bytes"), AddedAt = ParseDate(S(r, "added_at"))
            });
        return list;
    }

    private static List<FirmwareEntry> ReadFirmware(SqliteConnection c, string where, long id)
    {
        var list = new List<FirmwareEntry>();
        using var cmd = Cmd(c, null, $"SELECT x.*, d.name AS device_name FROM device_firmware x JOIN devices d ON d.id=x.device_id {where} ORDER BY d.name, x.sort_order, x.id", ("$id", id));
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new FirmwareEntry
            {
                Id = L(r, "id"), DeviceId = L(r, "device_id"), DeviceName = S(r, "device_name"),
                Component = S(r, "component"), Version = S(r, "version"), State = S(r, "state")
            });
        return list;
    }

    public List<DeviceDocument> GetAllDocuments()
    {
        using var c = Open();
        return ReadDocuments(c, "", 0);
    }

    public List<FirmwareEntry> GetAllFirmware()
    {
        using var c = Open();
        var list = ReadFirmware(c, "", 0);
        var files = ReadFirmwareFilesFor(c, null);
        foreach (var grp in files.GroupBy(f => f.DeviceId))
        {
            var own = list.Where(f => f.DeviceId == grp.Key).ToList();
            if (own.Count == 0)
            {
                using var n = Cmd(c, null, "SELECT name FROM devices WHERE id=$id", ("$id", grp.Key));
                own.Add(new FirmwareEntry { DeviceId = grp.Key, DeviceName = n.ExecuteScalar() as string ?? "", Component = "Firmware", State = "Unbekannt" });
                AttachFirmwareFiles(own, grp.ToList());
                list.AddRange(own);
            }
            else AttachFirmwareFiles(own, grp.ToList());
        }
        return list;
    }

    private static List<FirmwareFile> ReadFirmwareFilesFor(SqliteConnection c, long? deviceId)
    {
        var list = new List<FirmwareFile>();
        using var cmd = Cmd(c, null, "SELECT * FROM firmware_files" + (deviceId.HasValue ? " WHERE device_id=$d" : "") + " ORDER BY added_at, id", ("$d", deviceId ?? 0));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadFirmwareFile(r));
        return list;
    }

    public void AddDocument(DeviceDocument doc)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"INSERT INTO device_documents(device_id,title,path,doc_type,language,size_bytes,added_at)
VALUES($d,$t,$p,$ty,$l,$s,$a); UPDATE devices SET updated_at=$a WHERE id=$d;",
            ("$d", doc.DeviceId), ("$t", doc.Title), ("$p", Store(doc.Path)), ("$ty", doc.DocType ?? ""), ("$l", doc.Language ?? ""),
            ("$s", doc.SizeBytes), ("$a", D(doc.AddedAt)));
        cmd.ExecuteNonQuery();
    }

    public void RemoveDocument(DeviceDocument doc)
    {
        using (var c = Open())
        using (var cmd = Cmd(c, null, "DELETE FROM device_documents WHERE id=$id", ("$id", doc.Id)))
            cmd.ExecuteNonQuery();
        try { if (doc.Path.StartsWith(FilesDir, StringComparison.OrdinalIgnoreCase) && File.Exists(doc.Path)) File.Delete(doc.Path); } catch { }
    }

    // ------------------------------------------------------------ Statistik

    public InventoryStats GetStats()
    {
        const string inv = "status<>'Wishlist' AND status<>'Verkauft'";
        const string euro = "category='Eurorack-Modul' AND status<>'Wishlist' AND status<>'Verkauft'";
        return new InventoryStats
        {
            Devices = Scalar($"SELECT COUNT(*) FROM devices WHERE {inv}"),
            Images = Scalar("SELECT COUNT(*) FROM device_images"),
            Wishlist = Scalar("SELECT COUNT(*) FROM devices WHERE status='Wishlist'"),
            EurorackModules = Scalar($"SELECT COUNT(*) FROM devices WHERE {euro}"),
            Cases = Scalar($"SELECT COUNT(DISTINCT case_name) FROM devices WHERE {euro} AND case_name<>''"),
            TotalHp = Scalar($"SELECT IFNULL(SUM(hp),0) FROM devices WHERE {euro}"),
            DevicesWithoutLinks = Scalar($"SELECT COUNT(*) FROM devices d WHERE {inv} AND NOT EXISTS(SELECT 1 FROM device_links l WHERE l.device_id=d.id)"),
            DevicesWithoutImage = Scalar($"SELECT COUNT(*) FROM devices d WHERE {inv} AND NOT EXISTS(SELECT 1 FROM device_images i WHERE i.device_id=d.id)"),
            Documents = Scalar("SELECT COUNT(*) FROM device_documents"),
            Firmware = Scalar("SELECT COUNT(*) FROM device_firmware"),
            FirmwareUpdates = GetAllFirmware().Count(f => f.DisplayState == "Update verfügbar")
        };
    }

    // ------------------------------------------------------------ Sicherung

    public void BackupTo(string destination)
    {
        if (File.Exists(destination)) File.Delete(destination);
        using (var src = Open())
        using (var dst = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = destination, Pooling = false }.ToString()))
        {
            dst.Open();
            src.BackupDatabase(dst);
        }
    }

    // ------------------------------------------------------------ Wartung & Pflege

    private static MaintenanceEntry ReadMaintenance(SqliteDataReader r) => new()
    {
        Id = L(r, "id"),
        DeviceId = L(r, "device_id"),
        DeviceName = S(r, "device_name"),
        Date = S(r, "date"),
        Kind = S(r, "kind"),
        Details = S(r, "details"),
        Cost = Dbl(r, "cost"),
    };

    /// <summary>Wartungseinträge eines Geräts (deviceId) oder aller Geräte (null), neueste zuerst.</summary>
    public List<MaintenanceEntry> GetMaintenance(long? deviceId = null)
    {
        var list = new List<MaintenanceEntry>();
        using var c = Open();
        var sql = @"SELECT m.*, d.name AS device_name FROM maintenance m JOIN devices d ON d.id = m.device_id"
                  + (deviceId.HasValue ? " WHERE m.device_id=$id" : "")
                  + " ORDER BY m.date DESC, m.id DESC";
        using var cmd = deviceId.HasValue ? Cmd(c, null, sql, ("$id", deviceId.Value)) : Cmd(c, null, sql);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(ReadMaintenance(r));
        return list;
    }

    public long SaveMaintenance(MaintenanceEntry m)
    {
        using var c = Open();
        if (m.Id == 0)
        {
            using var ins = Cmd(c, null, @"INSERT INTO maintenance(device_id,date,kind,details,cost,created_at)
VALUES($dev,$date,$kind,$det,$cost,$now); SELECT last_insert_rowid();",
                ("$dev", m.DeviceId), ("$date", m.Date ?? ""), ("$kind", m.Kind ?? ""), ("$det", m.Details ?? ""),
                ("$cost", (object)m.Cost ?? DBNull.Value), ("$now", Now()));
            m.Id = Convert.ToInt64(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        else
        {
            using var up = Cmd(c, null, "UPDATE maintenance SET date=$date, kind=$kind, details=$det, cost=$cost WHERE id=$id",
                ("$date", m.Date ?? ""), ("$kind", m.Kind ?? ""), ("$det", m.Details ?? ""),
                ("$cost", (object)m.Cost ?? DBNull.Value), ("$id", m.Id));
            up.ExecuteNonQuery();
        }
        Touch(c, m.DeviceId);
        return m.Id;
    }

    public void DeleteMaintenance(MaintenanceEntry m)
    {
        using var c = Open();
        using var del = Cmd(c, null, "DELETE FROM maintenance WHERE id=$id", ("$id", m.Id));
        del.ExecuteNonQuery();
        Touch(c, m.DeviceId);
    }

    private static void Touch(SqliteConnection c, long deviceId)
    {
        using var t = Cmd(c, null, "UPDATE devices SET updated_at=$now WHERE id=$id", ("$now", Now()), ("$id", deviceId));
        t.ExecuteNonQuery();
    }

    /// <summary>Erinnerungen eines Geräts (deviceId) oder aller Geräte (null).</summary>
    public List<MaintenanceReminder> GetReminders(long? deviceId = null)
    {
        var list = new List<MaintenanceReminder>();
        using var c = Open();
        var sql = "SELECT * FROM maintenance_reminders" + (deviceId.HasValue ? " WHERE device_id=$id" : "");
        using var cmd = deviceId.HasValue ? Cmd(c, null, sql, ("$id", deviceId.Value)) : Cmd(c, null, sql);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new MaintenanceReminder { DeviceId = L(r, "device_id"), Kind = S(r, "kind"), IntervalMonths = (int)L(r, "interval_months") });
        return list;
    }

    /// <summary>Erinnerung setzen. months = null: Eintrag entfernen (Standard gilt);
    /// 0: ausdrücklich keine Erinnerung.</summary>
    public void SetReminder(long deviceId, string kind, int? months)
    {
        using var c = Open();
        using var cmd = months.HasValue
            ? Cmd(c, null, @"INSERT INTO maintenance_reminders(device_id,kind,interval_months) VALUES($id,$k,$m)
ON CONFLICT(device_id,kind) DO UPDATE SET interval_months=excluded.interval_months", ("$id", deviceId), ("$k", kind), ("$m", months.Value))
            : Cmd(c, null, "DELETE FROM maintenance_reminders WHERE device_id=$id AND kind=$k", ("$id", deviceId), ("$k", kind));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Studio-Plan

    public void SetRoutingRole(long deviceId, string role, int columns)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET routing_role=$r, routing_cols=$c WHERE id=$id",
            ("$r", role ?? ""), ("$c", columns), ("$id", deviceId));
        cmd.ExecuteNonQuery();
        if (string.IsNullOrEmpty(role))
        {
            using var del = Cmd(c, null, "DELETE FROM routing_slots WHERE device_id=$id", ("$id", deviceId));
            del.ExecuteNonQuery();
        }
    }

    public void SetMidiChannel(long deviceId, string channel)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE devices SET midi_channel=$m WHERE id=$id", ("$m", channel ?? ""), ("$id", deviceId));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Belegung eines Geräts (deviceId) oder aller Geräte (null).</summary>
    public List<RoutingSlot> GetSlots(long? deviceId = null)
    {
        var list = new List<RoutingSlot>();
        using var c = Open();
        var sql = "SELECT * FROM routing_slots" + (deviceId.HasValue ? " WHERE device_id=$id" : "")
                  + " ORDER BY device_id, CASE slot_type WHEN 'patch' THEN 0 WHEN 'channel' THEN 1 WHEN 'input' THEN 2 WHEN 'output' THEN 3 WHEN 'midi_in' THEN 4 ELSE 5 END, number";
        using var cmd = deviceId.HasValue ? Cmd(c, null, sql, ("$id", deviceId.Value)) : Cmd(c, null, sql);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new RoutingSlot
            {
                Id = L(r, "id"),
                DeviceId = L(r, "device_id"),
                SlotType = S(r, "slot_type"),
                Number = (int)L(r, "number"),
                Label = S(r, "label"),
                SourceDeviceId = r.IsDBNull(r.GetOrdinal("source_device_id")) ? null : L(r, "source_device_id"),
                SourcePort = S(r, "source_port"),
                TargetDeviceId = r.IsDBNull(r.GetOrdinal("target_device_id")) ? null : L(r, "target_device_id"),
                TargetPort = S(r, "target_port"),
                Mode = S(r, "mode"),
                Notes = S(r, "notes"),
            });
        }
        return list;
    }

    /// <summary>Ersetzt die komplette Belegung eines Geräts.</summary>
    public void SaveSlots(long deviceId, IEnumerable<RoutingSlot> slots)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        using (var del = Cmd(c, tx, "DELETE FROM routing_slots WHERE device_id=$id", ("$id", deviceId)))
            del.ExecuteNonQuery();
        foreach (var sl in slots)
        {
            using var ins = Cmd(c, tx, @"INSERT INTO routing_slots(device_id,slot_type,number,label,source_device_id,source_port,target_device_id,target_port,mode,notes)
VALUES($dev,$t,$n,$l,$sd,$sp,$td,$tp,$m,$no)",
                ("$dev", deviceId), ("$t", sl.SlotType), ("$n", sl.Number), ("$l", sl.Label ?? ""),
                ("$sd", (object)sl.SourceDeviceId), ("$sp", sl.SourcePort ?? ""),
                ("$td", (object)sl.TargetDeviceId), ("$tp", sl.TargetPort ?? ""),
                ("$m", sl.Mode ?? ""), ("$no", sl.Notes ?? ""));
            ins.ExecuteNonQuery();
        }
        using (var t = Cmd(c, tx, "UPDATE devices SET updated_at=$now WHERE id=$id", ("$now", Now()), ("$id", deviceId)))
            t.ExecuteNonQuery();
        tx.Commit();
    }

    // ------------------------------------------------------------ Datenordner wechseln

    /// <summary>Anzahl der Geräte in einer anderen Inventar-Datei (nur lesend), oder -1 bei Fehler.</summary>
    public static int CountDevicesIn(string dbFile)
    {
        try
        {
            using var c = new SqliteConnection(new SqliteConnectionStringBuilder
                { DataSource = dbFile, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM devices";
            return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        catch { return -1; }
    }

    /// <summary>Enthält die Inventar-Datei nur die Demo-Geräte (oder gar keine)? Bei Lesefehler false.</summary>
    public static bool IsDemoOnly(string dbFile)
    {
        try
        {
            using var c = new SqliteConnection(new SqliteConnectionStringBuilder
                { DataSource = dbFile, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
            c.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT name FROM devices";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                if (!SeedData.DemoNames.Contains(r.IsDBNull(0) ? "" : r.GetString(0), StringComparer.OrdinalIgnoreCase)) return false;
            return true;
        }
        catch { return false; }
    }

    /// <summary>Kopiert Datenbank, Bilder und Dokumente in einen neuen Datenordner.
    /// Pfade in der Kopie werden relativ gespeichert. Der bisherige Ordner bleibt unverändert.</summary>
    public void CopyDataTo(string targetDir, IProgress<string> progress = null)
    {
        targetDir = Path.GetFullPath(targetDir);
        Directory.CreateDirectory(targetDir);
        var targetDb = Path.Combine(targetDir, DbFileName);
        if (File.Exists(targetDb)) throw new IOException("Im Zielordner liegt bereits eine inventar.db.");

        foreach (var sub in new[] { "images", "files" })
        {
            var src = Path.Combine(DataDir, sub);
            if (!Directory.Exists(src)) continue;
            foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(DataDir, file);
                var dest = Path.Combine(targetDir, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                progress?.Report(rel);
                File.Copy(file, dest, true);
            }
        }
        var log = Path.Combine(DataDir, "online.log");
        if (File.Exists(log)) File.Copy(log, Path.Combine(targetDir, "online.log"), true);

        // Datenbank zuletzt kopieren (konsistent über die SQLite-Backup-Funktion), dann Pfade umstellen
        var tmp = targetDb + ".tmp";
        if (File.Exists(tmp)) File.Delete(tmp);
        BackupTo(tmp);
        var oldRootSaved = _root;
        try
        {
            _root = targetDir;
            using var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = tmp, Pooling = false }.ToString());
            c.Open();
            NormalizePaths(c, DataDir);
        }
        finally { _root = oldRootSaved; }
        File.Move(tmp, targetDb);
    }
}
