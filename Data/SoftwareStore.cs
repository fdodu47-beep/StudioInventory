using FUStudioInventar.Models;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>Software-Verwaltung (ab 1.17.0).</summary>
public partial class Database
{
    /// <summary>Pfade außerhalb des Datenordners, aber auf demselben Laufwerk (z. B. ..\Software\…), relativ speichern.</summary>
    private static string StoreLoose(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || string.IsNullOrEmpty(_root)) return path ?? "";
        var rel = Path.GetRelativePath(_root, path);
        return Path.IsPathRooted(rel) ? path : rel;
    }

    private static string ResolveLoose(string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return "";
        return Path.IsPathRooted(stored) ? stored : Path.GetFullPath(Path.Combine(_root, stored));
    }

    private static Software ReadSoftware(SqliteDataReader r) => new()
    {
        Id = L(r, "id"),
        Name = S(r, "name"),
        Manufacturer = S(r, "manufacturer"),
        Type = S(r, "type"),
        Format = S(r, "format"),
        Category = S(r, "category"),
        Version = S(r, "version"),
        Status = S(r, "status"),
        LicenseType = S(r, "license_type"),
        LicenseKey = S(r, "license_key"),
        LicenseManager = S(r, "license_manager"),
        AccountEmail = S(r, "account_email"),
        ActivationsTotal = NInt(r, "activations_total"),
        ActivationsUsed = NInt(r, "activations_used"),
        Transferable = L(r, "transferable") != 0,
        SubscriptionRenewal = S(r, "subscription_renewal"),
        SubscriptionCostYear = Dbl(r, "subscription_cost_year"),
        CancelNoticeDays = NInt(r, "cancel_notice_days"),
        PurchaseDate = S(r, "purchase_date"),
        Dealer = S(r, "dealer"),
        Price = Dbl(r, "price"),
        FreeUpdatesUntil = S(r, "free_updates_until"),
        InstalledOn = S(r, "installed_on"),
        InstallPath = S(r, "install_path"),
        SizeGb = Dbl(r, "size_gb"),
        DownloadUrl = S(r, "download_url"),
        InstallerPath = ResolveLoose(S(r, "installer_path")),
        Requirements = S(r, "requirements"),
        DeviceId = NInt(r, "device_id"),
        DeviceName = S(r, "device_name"),
        Notes = S(r, "notes"),
        CreatedAt = ParseDate(S(r, "created_at")),
        UpdatedAt = ParseDate(S(r, "updated_at"))
    };

    private const string SoftwareSelect = "SELECT s.*, IFNULL(d.name,'') AS device_name FROM software s LEFT JOIN devices d ON d.id=s.device_id";

    public List<Software> GetSoftware()
    {
        var list = new List<Software>();
        using var c = Open();
        using (var cmd = Cmd(c, null, SoftwareSelect + " ORDER BY s.name COLLATE NOCASE"))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) list.Add(ReadSoftware(r));
        var map = ReadSoftwareDevices(c);
        var inst = ReadInstallers(c);
        foreach (var s in list) { ApplyDevices(s, map); ApplyInstallers(s, inst); }
        return list;
    }

    public Software GetSoftware(long id)
    {
        using var c = Open();
        Software sw;
        using (var cmd = Cmd(c, null, SoftwareSelect + " WHERE s.id=$id", ("$id", id)))
        using (var r = cmd.ExecuteReader())
            sw = r.Read() ? ReadSoftware(r) : null;
        if (sw != null) { ApplyDevices(sw, ReadSoftwareDevices(c)); ApplyInstallers(sw, ReadInstallers(c, id)); }
        return sw;
    }

    public List<Software> GetSoftwareForDevice(long deviceId) => GetSoftware().Where(s => s.DeviceIds.Contains(deviceId)).ToList();

    /// <summary>Neu anlegen (Id = 0) oder aktualisieren; liefert die Id.</summary>
    public long SaveSoftware(Software s, IEnumerable<SoftwareLink> links)
    {
        var now = Now();
        SyncInstallers(s);
        var p = new (string, object)[]
        {
            ("$name", s.Name.Trim()), ("$man", s.Manufacturer ?? ""), ("$type", s.Type ?? ""), ("$format", s.Format ?? ""), ("$cat", s.Category ?? ""),
            ("$ver", s.Version ?? ""), ("$status", s.Status ?? ""), ("$lt", s.LicenseType ?? ""), ("$key", s.LicenseKey ?? ""), ("$lm", s.LicenseManager ?? ""),
            ("$mail", s.AccountEmail ?? ""), ("$at", s.ActivationsTotal), ("$au", s.ActivationsUsed), ("$tr", s.Transferable ? 1 : 0),
            ("$ren", s.SubscriptionRenewal ?? ""), ("$cost", s.SubscriptionCostYear), ("$notice", s.CancelNoticeDays), ("$pd", s.PurchaseDate ?? ""),
            ("$dealer", s.Dealer ?? ""), ("$price", s.Price), ("$fu", s.FreeUpdatesUntil ?? ""), ("$inst", s.InstalledOn ?? ""), ("$ipath", s.InstallPath ?? ""),
            ("$size", s.SizeGb), ("$dl", s.DownloadUrl ?? ""), ("$installer", StoreLoose(s.InstallerPath)), ("$req", s.Requirements ?? ""),
            ("$dev", s.DeviceId), ("$notes", s.Notes ?? ""), ("$now", now), ("$id", s.Id)
        };
        using var c = Open();
        using var tx = c.BeginTransaction();
        long id = s.Id;
        if (id == 0)
        {
            using var ins = Cmd(c, tx, @"INSERT INTO software(name,manufacturer,type,format,category,version,status,license_type,license_key,license_manager,
account_email,activations_total,activations_used,transferable,subscription_renewal,subscription_cost_year,cancel_notice_days,purchase_date,dealer,price,
free_updates_until,installed_on,install_path,size_gb,download_url,installer_path,requirements,device_id,notes,created_at,updated_at)
VALUES($name,$man,$type,$format,$cat,$ver,$status,$lt,$key,$lm,$mail,$at,$au,$tr,$ren,$cost,$notice,$pd,$dealer,$price,$fu,$inst,$ipath,$size,$dl,
$installer,$req,$dev,$notes,$now,$now); SELECT last_insert_rowid();", p);
            id = (long)ins.ExecuteScalar();
        }
        else
        {
            using var upd = Cmd(c, tx, @"UPDATE software SET name=$name,manufacturer=$man,type=$type,format=$format,category=$cat,version=$ver,status=$status,
license_type=$lt,license_key=$key,license_manager=$lm,account_email=$mail,activations_total=$at,activations_used=$au,transferable=$tr,
subscription_renewal=$ren,subscription_cost_year=$cost,cancel_notice_days=$notice,purchase_date=$pd,dealer=$dealer,price=$price,
free_updates_until=$fu,installed_on=$inst,install_path=$ipath,size_gb=$size,download_url=$dl,installer_path=$installer,requirements=$req,
device_id=$dev,notes=$notes,updated_at=$now WHERE id=$id", p);
            upd.ExecuteNonQuery();
        }
        var devIds = s.DeviceIds?.Count > 0 ? s.DeviceIds : (s.DeviceId is long one ? new List<long> { one } : new List<long>());
        WriteSoftwareDevices(c, tx, id, devIds);
        WriteInstallers(c, tx, id, s.Installers);
        if (links != null)
        {
            using (var del = Cmd(c, tx, "DELETE FROM software_links WHERE software_id=$id", ("$id", id))) del.ExecuteNonQuery();
            int i = 0;
            foreach (var l in links.Where(l => !string.IsNullOrWhiteSpace(l.Url)))
            {
                using var ins = Cmd(c, tx, "INSERT INTO software_links(software_id,title,url,sort_order) VALUES($id,$t,$u,$o)",
                    ("$id", id), ("$t", string.IsNullOrWhiteSpace(l.Title) ? l.Url : l.Title), ("$u", l.Url.Trim()), ("$o", i++));
                ins.ExecuteNonQuery();
            }
        }
        tx.Commit();
        return id;
    }

    public void DeleteSoftware(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "DELETE FROM software_links WHERE software_id=$id; DELETE FROM software_documents WHERE software_id=$id; DELETE FROM software WHERE id=$id;", ("$id", id));
        cmd.ExecuteNonQuery();
    }

    public List<SoftwareLink> GetSoftwareLinks(long id)
    {
        var list = new List<SoftwareLink>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT id,software_id,title,url FROM software_links WHERE software_id=$id ORDER BY sort_order", ("$id", id));
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(new SoftwareLink { Id = L(r, "id"), SoftwareId = id, Title = S(r, "title"), Url = S(r, "url") });
        return list;
    }

    public List<SoftwareDocument> GetSoftwareDocuments(long id)
    {
        var list = new List<SoftwareDocument>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM software_documents WHERE software_id=$id ORDER BY added_at", ("$id", id));
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new SoftwareDocument { Id = L(r, "id"), SoftwareId = id, Title = S(r, "title"), Path = Resolve(S(r, "path")), DocType = S(r, "doc_type"), AddedAt = ParseDate(S(r, "added_at")) });
        return list;
    }

    public void AddSoftwareDocument(SoftwareDocument d)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "INSERT INTO software_documents(software_id,title,path,doc_type,added_at) VALUES($s,$t,$p,$d,$a)",
            ("$s", d.SoftwareId), ("$t", d.Title ?? ""), ("$p", Store(d.Path)), ("$d", d.DocType ?? ""), ("$a", D(d.AddedAt)));
        cmd.ExecuteNonQuery();
    }

    public void RemoveSoftwareDocument(long docId)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "DELETE FROM software_documents WHERE id=$id", ("$id", docId));
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ Dateiablage (Rechnungen / Manuals / Software)

    public List<SoftwareDocument> GetAllSoftwareDocuments()
    {
        var list = new List<SoftwareDocument>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM software_documents");
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new SoftwareDocument { Id = L(r, "id"), SoftwareId = L(r, "software_id"), Title = S(r, "title"), Path = Resolve(S(r, "path")), DocType = S(r, "doc_type"), AddedAt = ParseDate(S(r, "added_at")) });
        return list;
    }

    public void SetDocumentPath(long docId, string path)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE device_documents SET path=$p WHERE id=$id", ("$p", Store(path)), ("$id", docId));
        cmd.ExecuteNonQuery();
    }

    public void SetSoftwareDocumentPath(long docId, string path)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE software_documents SET path=$p WHERE id=$id", ("$p", Store(path)), ("$id", docId));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Installer hinzufügen (ab 1.27.0 Teil der Installer-Liste).</summary>
    public void SetInstallerPath(long softwareId, string path) => AddInstaller(softwareId, path);

    /// <summary>Vom Nutzer als „nicht zuordnen“ markierte Dateien (Pfad relativ zum Datenordner).</summary>
    public HashSet<string> GetIgnoredFiles()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT path FROM library_ignored");
        using var r = cmd.ExecuteReader();
        while (r.Read()) set.Add(Resolve(r.GetString(0)));
        return set;
    }

    public void IgnoreFile(string path)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "INSERT OR REPLACE INTO library_ignored(path,ignored_at) VALUES($p,$a)", ("$p", Store(path)), ("$a", Now()));
        cmd.ExecuteNonQuery();
    }
}
