using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>
/// Dateiablage im Projektordner (neben dem Datenordner): Rechnungen, Manuals und Software liegen ausschließlich
/// in den gleichnamigen Ordnern (Unterordner erlaubt). Die Datenbank enthält nur Verweise darauf.
/// </summary>
public static class FileLibrary
{
    public const string KindInvoices = "Rechnungen";
    public const string KindManuals = "Manuals";
    public const string KindSoftware = "Software";
    public const string KindPresets = "Presets";
    public const string KindSamples = "Samples";
    public const string KindFirmware = "Firmware";
    public const string KindDrivers = "Treiber";

    /// <summary>Ordner, deren Dateien Geräten (bzw. Software) zugeordnet werden – alle außer Rechnungen und Software.
    /// Je nach Ordner landen sie unter Dokumente, Firmware, Software &amp; Treiber oder Sounds &amp; Presets (siehe <see cref="FileOrganizer"/>).</summary>
    public static readonly string[] DeviceKinds = { KindManuals, KindPresets, KindSamples, KindFirmware, KindDrivers };
    public static readonly string[] AllKinds = { KindInvoices, KindManuals, KindSoftware, KindPresets, KindSamples, KindFirmware, KindDrivers };

    public static string ProjectRoot => Directory.GetParent(App.Db.DataDir.TrimEnd('\\', '/'))?.FullName ?? App.Db.DataDir;
    public static string Invoices => InvoiceService.Folder is { Length: > 0 } f ? f : Path.Combine(ProjectRoot, KindInvoices);
    public static string Manuals => FolderFor(KindManuals);
    public static string Software => FolderFor(KindSoftware);

    /// <summary>Standardordner einer Art: gleichnamiger Ordner neben dem Datenordner.</summary>
    public static string DefaultFolder(string kind) => Path.Combine(ProjectRoot, kind);

    private static string MetaKey(string kind) => "folder_" + kind.ToLowerInvariant();

    /// <summary>Eingestellter Ordner (Einstellungen → Ablageordner) oder Standard. Rechnungen: Einstellung des Rechnungsimports.</summary>
    public static string ConfiguredFolder(string kind)
    {
        if (kind == KindInvoices) return Invoices;
        var stored = App.Db.GetMeta(MetaKey(kind));
        if (string.IsNullOrWhiteSpace(stored)) return DefaultFolder(kind);
        return Path.IsPathRooted(stored) ? stored : Path.GetFullPath(Path.Combine(App.Db.DataDir, stored));
    }

    public static bool IsDefault(string kind) => kind == KindInvoices
        ? string.IsNullOrWhiteSpace(App.Db.GetMeta("invoice_folder"))
        : string.IsNullOrWhiteSpace(App.Db.GetMeta(MetaKey(kind)));

    /// <summary>Ordner festlegen (null/leer = Standard). Gespeichert relativ zum Datenordner, damit es auf allen Rechnern passt.</summary>
    public static void SetFolder(string kind, string folder)
    {
        if (kind == KindInvoices) { InvoiceService.Folder = folder ?? ""; return; }
        if (string.IsNullOrWhiteSpace(folder)) { App.Db.SetMeta(MetaKey(kind), ""); return; }
        var rel = Path.GetRelativePath(App.Db.DataDir, folder);
        App.Db.SetMeta(MetaKey(kind), Path.IsPathRooted(rel) ? folder : rel);
    }

    public static string FolderFor(string kind) => kind switch
    {
        KindInvoices => Invoices,
        KindSoftware or KindPresets or KindSamples or KindFirmware or KindDrivers or KindManuals => ConfiguredFolder(kind),
        _ => ConfiguredFolder(KindManuals)
    };

    /// <summary>Ordner, in dem eine Datei liegt (null = außerhalb der Ablage).</summary>
    public static string KindOf(string path)
    {
        foreach (var k in AllKinds)
            if (IsUnder(path, FolderFor(k))) return k;
        return null;
    }

    /// <summary>Dokumenttyp, der zu einem Ablageordner gehört (null = aus dem Dateinamen ableiten).</summary>
    public static string DocTypeForKind(string kind) => kind switch
    {
        KindPresets => "Presets",
        KindSamples => "Samples",
        KindFirmware => "Firmware",
        KindDrivers => "Treiber",
        _ => null
    };

    /// <summary>Ablageordner für einen Dokumenttyp von Geräten.</summary>
    public static string KindForDocType(string docType) => docType switch
    {
        "Rechnung" or "Garantie" => KindInvoices,
        "Presets" => KindPresets,
        "Samples" => KindSamples,
        "Firmware" => KindFirmware,
        "Treiber" => KindDrivers,
        _ => KindManuals
    };

    /// <summary>Ablageordner für Dokumente einer Software (Rechnung → Rechnungen, Handbuch → Manuals, sonst Software).</summary>
    public static string KindForSoftwareDoc(string docType) => docType switch
    {
        "Rechnung" => KindInvoices,
        "Handbuch" => KindManuals,
        "Presets" => KindPresets,
        "Samples" => KindSamples,
        "Treiber" => KindDrivers,
        "Firmware" => KindFirmware,
        _ => KindSoftware
    };

    private static bool IsUnder(string path, string folder)
    {
        if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(folder)) return false;
        var prefix = Path.GetFullPath(folder).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsInLibrary(string path) => KindOf(path) != null;

    /// <summary>
    /// Datei in die Ablage übernehmen: liegt sie schon in Rechnungen/Manuals/Software, bleibt sie, wo sie ist.
    /// Sonst wird sie in den Ordner der Art kopiert – gibt es dort (auch in Unterordnern) schon dieselbe Datei,
    /// wird diese verwendet. Liefert den Pfad in der Ablage.
    /// </summary>
    public static string Place(string source, string kind, string fileName = null)
    {
        if (IsInLibrary(source)) return Path.GetFullPath(source);
        var folder = FolderFor(kind);
        Directory.CreateDirectory(folder);

        var dup = FindSame(folder, source);
        if (dup != null) return dup;

        var name = Clean(string.IsNullOrWhiteSpace(fileName) ? Path.GetFileName(source) : fileName);
        var dest = Unique(Path.Combine(folder, name));
        File.Copy(source, dest, false);
        return dest;
    }

    /// <summary>Wie <see cref="Place"/>, legt neue Dateien aber in einem Unterordner ab (z. B. Firmware\Waldorf Protein).</summary>
    public static string PlaceIn(string source, string kind, string subfolder)
    {
        if (IsInLibrary(source)) return Path.GetFullPath(source);
        var root = FolderFor(kind);
        Directory.CreateDirectory(root);
        var dup = FindSame(root, source);
        if (dup != null) return dup;
        var folder = string.IsNullOrWhiteSpace(subfolder) ? root : Path.Combine(root, Clean(subfolder));
        Directory.CreateDirectory(folder);
        var dest = Unique(Path.Combine(folder, Clean(Path.GetFileName(source))));
        File.Copy(source, dest, false);
        return dest;
    }

    /// <summary>Bytes (z. B. ein heruntergeladenes PDF) in die Ablage schreiben.</summary>
    public static async Task<string> PlaceBytesAsync(byte[] bytes, string kind, string fileName, CancellationToken ct)
    {
        var folder = FolderFor(kind);
        Directory.CreateDirectory(folder);
        var hash = Convert.ToHexString(MD5.HashData(bytes));
        foreach (var f in SafeFiles(folder).Where(f => new FileInfo(f).Length == bytes.Length))
            if (HashOf(f) == hash) return f;
        var dest = Unique(Path.Combine(folder, Clean(fileName)));
        await File.WriteAllBytesAsync(dest, bytes, ct);
        return dest;
    }

    public static string Clean(string name) => Regex.Replace(name ?? "Datei", @"[\\/:*?""<>|]+", "-").Trim();

    public static string Unique(string dest)
    {
        var dir = Path.GetDirectoryName(dest);
        var stem = Path.GetFileNameWithoutExtension(dest);
        var ext = Path.GetExtension(dest);
        int n = 2;
        while (File.Exists(dest)) dest = Path.Combine(dir, $"{stem} ({n++}){ext}");
        return dest;
    }

    private static string FindSame(string folder, string source)
    {
        long len;
        try { len = new FileInfo(source).Length; } catch { return null; }
        string hash = null;
        foreach (var f in SafeFiles(folder))
        {
            try
            {
                if (new FileInfo(f).Length != len) continue;
                hash ??= HashOf(source);
                if (HashOf(f) == hash) return f;
            }
            catch { /* Datei gesperrt */ }
        }
        return null;
    }

    private static string HashOf(string file)
    {
        using var s = File.OpenRead(file);
        return Convert.ToHexString(MD5.HashData(s));
    }

    public static IEnumerable<string> SafeFiles(string folder)
    {
        if (!Directory.Exists(folder)) return Array.Empty<string>();
        try
        {
            return Directory.EnumerateFiles(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
                .Where(f => !Path.GetFileName(f).StartsWith("~$") && !Path.GetFileName(f).StartsWith(".") &&
                            !f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) && !f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch { return Array.Empty<string>(); }
    }

    public static string Relative(string path)
    {
        try { return Path.GetRelativePath(ProjectRoot, path); } catch { return path; }
    }

    // ================================================================== Umzug aus dem Datenordner (einmalig)

    private const string MigratedMeta = "library_migrated";

    /// <summary>
    /// Belege und Handbücher, die bisher als Kopie in „FUStudioInventar-Daten\files“ lagen, auf die Originale in
    /// Rechnungen/Manuals umstellen (gleicher Inhalt) bzw. dorthin verschieben. Läuft einmal pro Datenbank.
    /// </summary>
    public static string MigrateFromDataFolder()
    {
        if (App.Db.GetMeta(MigratedMeta) == "1") return null;
        int linked = 0, moved = 0, missing = 0;

        // Index der Ablage nach Größe → Hash (nur bei Bedarf berechnet)
        var bySize = new Dictionary<long, List<string>>();
        foreach (var folder in AllKinds.Select(FolderFor).Distinct(StringComparer.OrdinalIgnoreCase))
            foreach (var f in SafeFiles(folder))
            {
                try
                {
                    var len = new FileInfo(f).Length;
                    if (!bySize.TryGetValue(len, out var l)) bySize[len] = l = new List<string>();
                    l.Add(f);
                }
                catch { }
            }
        var hashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string H(string f) { if (!hashes.TryGetValue(f, out var h)) hashes[f] = h = HashOf(f); return h; }

        string Target(string file, string kind)
        {
            var len = new FileInfo(file).Length;
            if (bySize.TryGetValue(len, out var cands))
            {
                var h = H(file);
                var same = cands.FirstOrDefault(c => H(c) == h);
                if (same != null) { linked++; return same; }
            }
            var folder = FolderFor(kind);
            Directory.CreateDirectory(folder);
            var dest = Unique(Path.Combine(folder, Clean(Path.GetFileName(file))));
            File.Copy(file, dest, false);
            if (!bySize.TryGetValue(len, out var list)) bySize[len] = list = new List<string>();
            list.Add(dest);
            moved++;
            return dest;
        }

        var dataFiles = App.Db.FilesDir;
        var done = new List<string>();
        foreach (var d in App.Db.GetAllDocuments())
        {
            if (!IsUnder(d.Path, dataFiles)) continue;
            if (!File.Exists(d.Path)) { missing++; continue; }
            try
            {
                var t = Target(d.Path, KindForDocType(d.DocType));
                App.Db.SetDocumentPath(d.Id, t);
                done.Add(d.Path);
            }
            catch { missing++; }
        }
        foreach (var d in App.Db.GetAllSoftwareDocuments())
        {
            if (!IsUnder(d.Path, dataFiles)) continue;
            if (!File.Exists(d.Path)) { missing++; continue; }
            try
            {
                var t = Target(d.Path, KindForSoftwareDoc(d.DocType));
                App.Db.SetSoftwareDocumentPath(d.Id, t);
                done.Add(d.Path);
            }
            catch { missing++; }
        }

        // Kopien im Datenordner entfernen (die Datenbank zeigt jetzt auf die Ablage)
        foreach (var f in done.Distinct(StringComparer.OrdinalIgnoreCase))
            try { File.Delete(f); } catch { }
        try
        {
            foreach (var dir in Directory.GetDirectories(dataFiles))
                if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
        catch { }

        if (missing == 0) App.Db.SetMeta(MigratedMeta, "1");
        if (linked + moved == 0) return null;
        return $"{linked + moved} Dokumente aus dem Datenordner übernommen ({linked} mit vorhandener Datei in Rechnungen/Manuals verknüpft, {moved} dorthin verschoben)."
               + (missing > 0 ? $" {missing} Dateien fehlten oder waren gesperrt." : "");
    }

    // ================================================================== Start-Scan

    public sealed class Unassigned
    {
        public string Path { get; init; } = "";
        public string Kind { get; init; } = "";
        public string RelativePath => Relative(Path);
        public string FileName => System.IO.Path.GetFileName(Path);
    }

    /// <summary>Ergebnis des letzten Scans (Dateien ohne Zuordnung, ohne Rechnungen – die laufen über den Rechnungsimport).</summary>
    public static List<Unassigned> Pending { get; private set; } = new();
    public static string LastScanMessage { get; private set; } = "";

    /// <summary>
    /// Ablageordner (außer Rechnungen) durchsuchen. Neue Dateien, die eindeutig zu einem Gerät bzw. einer Software
    /// passen, werden automatisch verknüpft; der Rest steht in <see cref="Pending"/> zur Zuordnung bereit.
    /// </summary>
    public static void Scan()
    {
        var referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var docs = App.Db.GetAllDocuments();
        foreach (var d in docs) if (!string.IsNullOrEmpty(d.Path)) referenced.Add(Path.GetFullPath(d.Path));
        foreach (var d in App.Db.GetAllSoftwareDocuments()) if (!string.IsNullOrEmpty(d.Path)) referenced.Add(Path.GetFullPath(d.Path));
        var software = App.Db.GetSoftware();
        foreach (var s in software)
            foreach (var i in s.Installers) if (!string.IsNullOrWhiteSpace(i.Path)) referenced.Add(Path.GetFullPath(i.Path));
        foreach (var p in App.Db.GetOrganizedPaths()) if (!string.IsNullOrEmpty(p)) referenced.Add(Path.GetFullPath(p));
        var ignored = App.Db.GetIgnoredFiles();

        var devices = App.Db.GetDevices().Where(d => !d.IsWishlist).ToList();
        var pending = new List<Unassigned>();
        var auto = new List<string>();

        foreach (var kind in DeviceKinds)
            foreach (var f in SafeFiles(FolderFor(kind)))
            {
                if (referenced.Contains(f) || ignored.Contains(f)) continue;
                // Bestandteile entpackter Update-Programme (DLLs usw.) nicht einzeln aufführen
                if (kind == KindFirmware && FileOrganizer.IsHelperFile(f)) { App.Db.IgnoreFile(f); continue; }
                var rel = Relative(f);
                var dev = MatchDevice(rel, devices);
                if (dev != null)
                {
                    FileOrganizer.AttachToDevice(dev.Id, f);
                    auto.Add($"{System.IO.Path.GetFileName(f)} → {dev.Name}");
                    software = App.Db.GetSoftware();
                    continue;
                }
                var sw = MatchSoftware(rel, software);
                if (sw != null)
                {
                    FileOrganizer.AttachToSoftware(sw.Id, f);
                    auto.Add($"{System.IO.Path.GetFileName(f)} → {sw.Name}");
                    continue;
                }
                pending.Add(new Unassigned { Path = f, Kind = kind });
            }

        foreach (var f in SafeFiles(Software))
        {
            if (referenced.Contains(f) || ignored.Contains(f)) continue;
            var sw = MatchSoftware(Relative(f), software);
            if (sw != null)
            {
                FileOrganizer.AttachToSoftware(sw.Id, f);
                auto.Add($"{System.IO.Path.GetFileName(f)} → {sw.Name}");
            }
            else pending.Add(new Unassigned { Path = f, Kind = KindSoftware });
        }

        Pending = pending;
        LastScanMessage = auto.Count == 0 ? "" : $"Automatisch zugeordnet: {string.Join(", ", auto)}";
    }

    public static void ClearMessage() => LastScanMessage = "";

    public static bool IsInstaller(string f) =>
        System.IO.Path.GetExtension(f).ToLowerInvariant() is ".exe" or ".msi" or ".pkg" or ".dmg" or ".zip" or ".iso";

    public static void Remove(Unassigned u) => Pending = Pending.Where(p => !string.Equals(p.Path, u.Path, StringComparison.OrdinalIgnoreCase)).ToList();

    public static DeviceDocument Doc(long deviceId, string file)
    {
        var d = Helpers.FileStore.Describe(file);
        d.DeviceId = deviceId;
        return d;
    }

    // ------------------------------------------------------------ Zuordnung über den Dateinamen

    private static readonly HashSet<string> Stop = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "und", "mk", "mkii", "mk2", "mki", "black", "edition", "white", "de", "en", "manual", "user", "guide",
        "handbuch", "anleitung", "pdf", "v1", "v2", "version", "quick", "start", "online", "bedienungsanleitung",
        // Namen der Ablageordner und Arten – stehen in jedem Pfad und dürfen nicht als Treffer zählen
        "treiber", "driver", "drivers", "firmware", "software", "presets", "samples", "manuals", "rechnungen", "setup", "installer"
    };

    private static List<string> Tokens(string text) =>
        Regex.Split((text ?? "").ToLowerInvariant(), @"[^a-z0-9äöüß]+").Where(t => t.Length > 0).ToList();

    private static string Compact(string text) => Regex.Replace((text ?? "").ToLowerInvariant(), @"[^a-z0-9]", "");

    /// <summary>Schlüssel eines Namens: ganzer Name und je zwei benachbarte Wörter, kompakt (z. B. „mf109s“, „circuittracks“).</summary>
    private static List<string> Keys(string name, string manufacturer)
    {
        var man = new HashSet<string>(Tokens(manufacturer));
        var t = Tokens(name).Where(x => !man.Contains(x) && !Stop.Contains(x)).ToList();
        var keys = new List<string>();
        if (t.Count > 0) keys.Add(string.Concat(t));
        for (int i = 0; i + 1 < t.Count; i++) keys.Add(t[i] + t[i + 1]);
        if (t.Count == 1) keys.Add(t[0]);
        // Hersteller + erstes Wort (z. B. „oxione“ für „OXI Instruments One MKII“)
        var mt = Tokens(manufacturer);
        if (t.Count > 0 && mt.Count > 0) { keys.Add(mt[0] + t[0]); keys.Add(mt[^1] + t[0]); }
        return keys.Where(k => k.Length >= 5 || (k.Length >= 3 && k.Any(char.IsDigit) && k.Any(char.IsLetter))).Distinct().ToList();
    }

    /// <summary>Gerät, dessen Name eindeutig im Dateinamen (inkl. Unterordner) vorkommt – sonst null.</summary>
    public static Device MatchDevice(string relPath, IEnumerable<Device> devices)
    {
        var file = Compact(relPath);
        var hits = devices
            .Select(d => (Dev: d, Score: Keys(d.Name, d.Manufacturer).Where(k => file.Contains(k)).Select(k => k.Length).DefaultIfEmpty(0).Max()))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score).ToList();
        if (hits.Count == 0) return null;
        if (hits.Count > 1 && hits[1].Score == hits[0].Score) return null; // mehrdeutig
        return hits[0].Dev;
    }

    public static Models.Software MatchSoftware(string relPath, IEnumerable<Models.Software> list)
    {
        var file = Compact(relPath);
        var hits = list
            .Select(s => (Sw: s, Score: Keys(s.Name, s.Manufacturer).Where(k => file.Contains(k)).Select(k => k.Length).DefaultIfEmpty(0).Max()))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score).ToList();
        if (hits.Count == 0) return null;
        if (hits.Count > 1 && hits[1].Score == hits[0].Score) return null;
        return hits[0].Sw;
    }

    /// <summary>Name und Version aus einem Installer-Dateinamen raten (z. B. „OXI_Desktop_v2.1.0_Installer.exe“).</summary>
    public static (string Name, string Version) GuessSoftware(string file)
    {
        var stem = System.IO.Path.GetFileNameWithoutExtension(file);
        var m = Regex.Match(stem, @"[-_ ]?v?(\d+(?:\.\d+){1,3})");
        var version = m.Success ? m.Groups[1].Value : "";
        var name = m.Success ? stem[..m.Index] : stem;
        name = Regex.Replace(name, @"(?i)[-_ ]*(installer|setup|windows|win64|win|x64|macos|mac)\b", " ");
        name = Regex.Replace(name.Replace('_', ' ').Replace('-', ' '), @"\s+", " ").Trim();
        return (name.Length == 0 ? stem : name, version);
    }
}
