using System.Text.RegularExpressions;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>Ein Hinweis der Datenqualitäts-Prüfung.</summary>
public sealed class QualityIssue
{
    public string Check { get; init; } = "";
    /// <summary>Eindeutiger Schlüssel zum Ausblenden (Prüfung + Gerät/Software/Datei).</summary>
    public string Key { get; init; } = "";
    public long DeviceId { get; init; }
    public long SoftwareId { get; init; }
    public string Title { get; init; } = "";
    public string Detail { get; init; } = "";
    /// <summary>Bei fehlenden Dateien: der gespeicherte Pfad.</summary>
    public string Path { get; init; } = "";
    public bool Ignored { get; set; }
}

/// <summary>
/// Datenqualität prüfen (ab 1.28.0): Geräte ohne Seriennummer, Beleg, Bild oder Kaufdaten, Verweise auf fehlende Dateien
/// und mögliche doppelte Einträge. Einzelne Hinweise lassen sich ausblenden (z. B. Kabel ohne Seriennummer).
/// </summary>
public static class DataQuality
{
    public const string NoSerial = "Ohne Seriennummer";
    public const string NoReceipt = "Ohne Kaufbeleg";
    public const string NoImage = "Ohne Bild";
    public const string NoPurchase = "Ohne Kaufpreis oder Kaufdatum";
    public const string MissingFile = "Fehlende Dateien";
    public const string Duplicate = "Mögliche doppelte Einträge";

    public static readonly string[] Checks = { MissingFile, Duplicate, NoSerial, NoReceipt, NoPurchase, NoImage };

    public static string Describe(string check) => check switch
    {
        NoSerial => "Geräte im Inventar ohne Seriennummer – wichtig für Versicherung und Diebstahl.",
        NoReceipt => "Geräte im Inventar ohne Rechnung als Dokument.",
        NoImage => "Geräte im Inventar oder auf der Wishlist ohne Bild.",
        NoPurchase => "Geräte im Inventar ohne Kaufpreis oder ohne Kaufdatum.",
        MissingFile => "Verweise auf Dateien, die es nicht mehr gibt (Bilder, Dokumente, Firmware, Sounds, Installer).",
        Duplicate => "Gleiche Seriennummer oder gleicher Hersteller und Name – bei mehreren gleichen Modulen ausblenden.",
        _ => ""
    };

    public static string Glyph(string check) => check switch
    {
        NoSerial => "",
        NoReceipt => "",
        NoImage => "",
        NoPurchase => "",
        MissingFile => "",
        Duplicate => "",
        _ => ""
    };

    private const string IgnoreKey = "dq_ignored";

    public static HashSet<string> IgnoredKeys()
    {
        var raw = App.Db.GetMeta(IgnoreKey) ?? "";
        return new HashSet<string>(raw.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.Ordinal);
    }

    public static void SetIgnored(string key, bool ignored)
    {
        var set = IgnoredKeys();
        if (ignored) set.Add(key); else set.Remove(key);
        App.Db.SetMeta(IgnoreKey, string.Join("\n", set.OrderBy(k => k, StringComparer.Ordinal)));
    }

    private static bool Missing(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return false;
        try { return !File.Exists(path); } catch { return false; }
    }

    private static string Norm(string s) => Regex.Replace((s ?? "").ToLowerInvariant(), @"[^a-z0-9äöüß]+", "");

    /// <summary>Alle Hinweise (ausgeblendete mit Ignored = true).</summary>
    public static List<QualityIssue> Run()
    {
        var list = new List<QualityIssue>();
        var devices = App.Db.GetDevices();
        var byId = devices.ToDictionary(d => d.Id);
        string DevName(long id) => byId.TryGetValue(id, out var d) ? d.Name : "#" + id;
        string DevLine(Device d) => string.Join("  ·  ", new[] { d.Manufacturer, Loc.T(d.Category), d.InventoryId }.Where(x => !string.IsNullOrWhiteSpace(x)));

        var docs = App.Db.GetAllDocuments();
        var receiptIds = docs.Where(x => x.DocType is "Rechnung").Select(x => x.DeviceId).ToHashSet();
        var owned = devices.Where(d => d.Status == Catalog.StatusInventory).ToList();

        foreach (var d in owned)
        {
            if (string.IsNullOrWhiteSpace(d.SerialNumber))
                list.Add(new QualityIssue { Check = NoSerial, Key = $"{NoSerial}|d{d.Id}", DeviceId = d.Id, Title = d.Name, Detail = DevLine(d) });
            if (!receiptIds.Contains(d.Id))
                list.Add(new QualityIssue { Check = NoReceipt, Key = $"{NoReceipt}|d{d.Id}", DeviceId = d.Id, Title = d.Name,
                    Detail = string.Join("  ·  ", new[] { DevLine(d), string.IsNullOrWhiteSpace(d.Dealer) ? "" : d.Dealer }.Where(x => x.Length > 0)) });
            if (d.Price is null || string.IsNullOrWhiteSpace(d.PurchaseDate))
            {
                var what = d.Price is null && string.IsNullOrWhiteSpace(d.PurchaseDate) ? "Kaufpreis und Kaufdatum fehlen"
                         : d.Price is null ? "Kaufpreis fehlt" : "Kaufdatum fehlt";
                list.Add(new QualityIssue { Check = NoPurchase, Key = $"{NoPurchase}|d{d.Id}", DeviceId = d.Id, Title = d.Name, Detail = Loc.T(what) });
            }
        }
        foreach (var d in devices.Where(d => d.Status != Catalog.StatusSold && d.ImageCount == 0))
            list.Add(new QualityIssue { Check = NoImage, Key = $"{NoImage}|d{d.Id}", DeviceId = d.Id, Title = d.Name,
                Detail = d.IsWishlist ? Loc.T("Wishlist") : DevLine(d) });

        // Fehlende Dateien
        foreach (var img in App.Db.GetAllImages().Where(i => Missing(i.Path)))
            list.Add(new QualityIssue { Check = MissingFile, Key = $"{MissingFile}|{img.Path}", DeviceId = img.DeviceId,
                Title = System.IO.Path.GetFileName(img.Path), Detail = Loc.F("Bild von {0}", DevName(img.DeviceId)), Path = img.Path });
        foreach (var doc in docs.Where(x => Missing(x.Path)))
            list.Add(new QualityIssue { Check = MissingFile, Key = $"{MissingFile}|{doc.Path}", DeviceId = doc.DeviceId,
                Title = System.IO.Path.GetFileName(doc.Path), Detail = Loc.F("Dokument von {0}", DevName(doc.DeviceId)), Path = doc.Path });
        foreach (var f in App.Db.GetFirmwareFiles().Where(x => Missing(x.Path)))
            list.Add(new QualityIssue { Check = MissingFile, Key = $"{MissingFile}|{f.Path}", DeviceId = f.DeviceId,
                Title = System.IO.Path.GetFileName(f.Path), Detail = Loc.F("Firmware-Datei von {0}", DevName(f.DeviceId)), Path = f.Path });
        var software = App.Db.GetSoftware();
        var swById = software.ToDictionary(s => s.Id);
        string SwName(long id) => swById.TryGetValue(id, out var s) ? s.Name : "#" + id;
        foreach (var s in App.Db.GetSounds().Where(x => Missing(x.Path)))
            list.Add(new QualityIssue { Check = MissingFile, Key = $"{MissingFile}|{s.Path}", DeviceId = s.DeviceId ?? 0, SoftwareId = s.SoftwareId ?? 0,
                Title = System.IO.Path.GetFileName(s.Path),
                Detail = Loc.F("Sound/Preset von {0}", s.DeviceId is long did && did > 0 ? DevName(did) : SwName(s.SoftwareId ?? 0)), Path = s.Path });
        foreach (var sw in software)
            foreach (var i in sw.Installers.Where(x => Missing(x.Path)))
                list.Add(new QualityIssue { Check = MissingFile, Key = $"{MissingFile}|{i.Path}", SoftwareId = sw.Id,
                    Title = i.FileName, Detail = Loc.F("Installer von {0}", sw.Name), Path = i.Path });
        foreach (var doc in App.Db.GetAllSoftwareDocuments().Where(x => Missing(x.Path)))
            list.Add(new QualityIssue { Check = MissingFile, Key = $"{MissingFile}|{doc.Path}", SoftwareId = doc.SoftwareId,
                Title = System.IO.Path.GetFileName(doc.Path), Detail = Loc.F("Dokument von {0}", SwName(doc.SoftwareId)), Path = doc.Path });

        // Mögliche doppelte Einträge (verkaufte zählen nicht)
        var active = devices.Where(d => d.Status != Catalog.StatusSold).ToList();
        var seen = new HashSet<long>();
        foreach (var g in active.Where(d => !string.IsNullOrWhiteSpace(d.SerialNumber))
                                .GroupBy(d => Norm(d.SerialNumber)).Where(g => g.Key.Length > 0 && g.Count() > 1))
        {
            var ids = g.Select(d => d.Id).OrderBy(x => x).ToList();
            ids.ForEach(x => seen.Add(x));
            list.Add(new QualityIssue { Check = Duplicate, Key = $"{Duplicate}|s{string.Join(",", ids)}", DeviceId = ids[0],
                Title = string.Join("  /  ", g.Select(d => d.Name).Distinct()),
                Detail = Loc.F("gleiche Seriennummer {0}", g.First().SerialNumber) + "  ·  " + Loc.N(ids.Count, "{0} Gerät", "{0} Geräte") });
        }
        foreach (var g in active.GroupBy(d => Norm(d.Manufacturer) + "|" + Norm(d.Name)).Where(g => g.Count() > 1))
        {
            var ids = g.Select(d => d.Id).OrderBy(x => x).ToList();
            if (ids.All(seen.Contains)) continue;
            var states = string.Join(", ", g.Select(d => Loc.T(d.IsWishlist ? "Wishlist" : d.Status)).Distinct());
            list.Add(new QualityIssue { Check = Duplicate, Key = $"{Duplicate}|n{string.Join(",", ids)}", DeviceId = ids[0],
                Title = g.First().Name,
                Detail = string.Join("  ·  ", new[] { g.First().Manufacturer, Loc.N(ids.Count, "{0} Gerät", "{0} Geräte"), states }.Where(x => !string.IsNullOrWhiteSpace(x))) });
        }

        var ignored = IgnoredKeys();
        foreach (var i in list) i.Ignored = ignored.Contains(i.Key);
        return list.OrderBy(i => Array.IndexOf(Checks, i.Check)).ThenBy(i => i.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Anzahl offener (nicht ausgeblendeter) Hinweise; bei einem Fehler 0.</summary>
    public static int OpenCount()
    {
        try { return Run().Count(i => !i.Ignored); } catch { return 0; }
    }
}
