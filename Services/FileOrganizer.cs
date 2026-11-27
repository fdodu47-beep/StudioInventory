using System.Text.RegularExpressions;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>
/// Ordnet Dateien nach Art zu (ab 1.23.0):
/// Dokumente (Handbücher, Belege) · Firmware (Dateien am Firmware-Eintrag) · Software &amp; Treiber · Sounds &amp; Presets.
/// </summary>
public static class FileOrganizer
{
    public const string AreaDocuments = "Dokumente";
    public const string AreaFirmware = "Firmware";
    public const string AreaSoftware = "Software & Treiber";
    public const string AreaSounds = "Sounds & Presets";

    /// <summary>Bereich, in den eine Datei gehört (nach Ablageordner, sonst nach Dateityp).</summary>
    public static string AreaOf(string path)
    {
        var kind = FileLibrary.KindOf(path);
        switch (kind)
        {
            case FileLibrary.KindFirmware: return AreaFirmware;
            case FileLibrary.KindDrivers: return AreaSoftware;
            case FileLibrary.KindSoftware: return AreaSoftware;
            case FileLibrary.KindPresets:
            case FileLibrary.KindSamples: return AreaSounds;
            case FileLibrary.KindManuals:
            case FileLibrary.KindInvoices: return AreaDocuments;
        }
        var type = Helpers.FileStore.Describe(path).DocType;
        return type switch
        {
            "Firmware" => AreaFirmware,
            "Treiber" => AreaSoftware,
            "Presets" or "Samples" => AreaSounds,
            _ => AreaDocuments
        };
    }

    // ------------------------------------------------------------ Zuordnen

    /// <summary>Datei (bereits in der Ablage) einem Gerät zuordnen – landet je nach Art im passenden Bereich.</summary>
    public static string AttachToDevice(long deviceId, string path)
    {
        switch (AreaOf(path))
        {
            case AreaFirmware:
                if (IsHelperFile(path)) { App.Db.IgnoreFile(path); return "ignoriert"; }
                AddFirmwareFile(deviceId, path);
                return AreaFirmware;
            case AreaSoftware:
                AttachDriverOrInstaller(new[] { deviceId }, path);
                return AreaSoftware;
            case AreaSounds:
                App.Db.AddSound(new SoundItem { DeviceId = deviceId, Title = Path.GetFileName(path), Path = path, Kind = SoundItem.KindOf(path), AddedAt = DateTime.Now });
                return AreaSounds;
            default:
                App.Db.AddDocument(FileLibrary.Doc(deviceId, path));
                return AreaDocuments;
        }
    }

    /// <summary>Datei einer Software zuordnen (Sounds/Samples → Sounds &amp; Presets, sonst Installer bzw. Dokument).</summary>
    public static void AttachToSoftware(long softwareId, string path)
    {
        if (AreaOf(path) == AreaSounds)
        {
            App.Db.AddSound(new SoundItem { SoftwareId = softwareId, Title = Path.GetFileName(path), Path = path, Kind = SoundItem.KindOf(path), AddedAt = DateTime.Now });
            return;
        }
        var sw = App.Db.GetSoftware(softwareId);
        if (sw != null && string.IsNullOrWhiteSpace(sw.InstallerPath) && FileLibrary.IsInstaller(path))
            App.Db.SetInstallerPath(softwareId, path);
        else
        {
            var described = Helpers.FileStore.Describe(path).DocType;
            var type = FileLibrary.IsInstaller(path) ? "Installer" : described is "Handbuch" or "Rechnung" ? described : "Dokument";
            App.Db.AddSoftwareDocument(new SoftwareDocument { SoftwareId = softwareId, Title = Path.GetFileName(path), Path = path, DocType = type, AddedAt = DateTime.Now });
        }
    }

    public static void AddFirmwareFile(long deviceId, string path, string component = null)
    {
        if (component == null)
        {
            var fw = App.Db.GetDetails(deviceId)?.Firmware ?? new List<FirmwareEntry>();
            component = (fw.FirstOrDefault(f => f.IsFirmware) ?? fw.FirstOrDefault())?.Component ?? "Firmware";
        }
        App.Db.AddFirmwareFile(new FirmwareFile
        {
            DeviceId = deviceId, Component = component, Path = path,
            Role = GuessRole(path), Version = FwVersion.FromFileName(path) ?? "", AddedAt = DateTime.Now
        });
    }

    /// <summary>Treiber (Ablageordner Treiber) → Software vom Typ „Treiber“; Software-Installer → passende Software.</summary>
    public static Models.Software AttachDriverOrInstaller(IEnumerable<long> deviceIds, string path)
    {
        var ids = deviceIds.ToList();
        var all = App.Db.GetSoftware();
        // nur dieselbe Datei oder derselbe Treiber in anderer Version (gleicher Name ohne Versionsnummer) gilt als vorhanden –
        // keine unscharfe Namenssuche, sonst passt z. B. „… Treiber“ auf jede Datei im Ordner Treiber
        var stem = FileLibrary.GuessSoftware(path).Name;
        var existing = all.FirstOrDefault(s => string.Equals(s.InstallerPath, path, StringComparison.OrdinalIgnoreCase))
                       ?? all.FirstOrDefault(s => s.IsDriver && !string.IsNullOrWhiteSpace(s.InstallerPath)
                                                  && string.Equals(FileLibrary.GuessSoftware(s.InstallerPath).Name, stem, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            foreach (var d in ids) App.Db.LinkSoftwareDevice(existing.Id, d);
            if (!string.Equals(existing.InstallerPath, path, StringComparison.OrdinalIgnoreCase)) AttachToSoftware(existing.Id, path);
            return existing;
        }
        bool driver = FileLibrary.KindOf(path) == FileLibrary.KindDrivers || Helpers.FileStore.Describe(path).DocType == "Treiber";
        var (name, version) = FileLibrary.GuessSoftware(path);
        var dev = ids.Count > 0 ? App.Db.GetDevice(ids[0]) : null;
        var sw = new Models.Software
        {
            Name = driver ? DriverName(name, dev) : name,
            Manufacturer = dev?.Manufacturer ?? "",
            Type = driver ? "Treiber" : "Utility",
            Version = version,
            Status = "Aktiv",
            LicenseType = "Kostenlos",
            InstallerPath = FileLibrary.IsInstaller(path) ? path : "",
            DeviceIds = ids,
            Notes = "Automatisch angelegt aus " + FileLibrary.Relative(path)
        };
        sw.Id = App.Db.SaveSoftware(sw, null);
        if (sw.InstallerPath.Length == 0) AttachToSoftware(sw.Id, path);
        return sw;
    }

    private static string DriverName(string guessed, Device dev)
    {
        var n = Regex.Replace(guessed ?? "", @"(?i)(usb)?(driver|treiber)|\b(setup|audio)\b", " ").Trim();
        n = Regex.Replace(n, @"\s+", " ");
        if (n.Length == 0) n = dev?.Name ?? "Gerät";
        // „BEHRINGER UMC“ → „Behringer UMC“
        n = string.Join(" ", n.Split(' ').Select(w =>
            w.Length > 3 && w.All(char.IsUpper) ? char.ToUpper(w[0]) + w[1..].ToLowerInvariant()
            : w.Length > 0 && w.All(ch => !char.IsUpper(ch)) ? char.ToUpper(w[0]) + w[1..] : w));
        return n + " Treiber";
    }

    public static string GuessRole(string path)
    {
        var name = Path.GetFileName(path).ToLowerInvariant();
        var ext = Path.GetExtension(name);
        if (name.Contains("changelog") || name.Contains("release_note") || name.Contains("release-note") || name.Contains("releasenote")
            || name.Contains("notes")) return FirmwareFile.RoleChangelog;
        if (ext is ".pdf" or ".txt" or ".rtf" or ".md" or ".htm" or ".html") return FirmwareFile.RoleGuide;
        if (ext is ".exe" or ".msi" or ".dmg" or ".pkg" or ".app") return FirmwareFile.RoleTool;
        return FirmwareFile.RoleUpdate;
    }

    private static readonly HashSet<string> HelperExt = new(StringComparer.OrdinalIgnoreCase)
        { ".dll", ".so", ".dat", ".frag", ".otf", ".ttf", ".json", ".jsonl", ".z", ".pak", ".manifest", ".log" };

    /// <summary>
    /// Bestandteil eines entpackten Update-Programms (DLLs, Laufzeitdateien, Logs …): gehört nicht einzeln in die Liste.
    /// Unterordner eines Ordners mit einem Programm (.exe) zählen komplett dazu.
    /// </summary>
    public static bool IsHelperFile(string path)
    {
        if (HelperExt.Contains(Path.GetExtension(path))) return true;
        if (Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase)) return false;
        var root = FileLibrary.FolderFor(FileLibrary.KindFirmware).TrimEnd('\\', '/');
        var dir = Path.GetDirectoryName(Path.GetDirectoryName(path) ?? "");
        while (!string.IsNullOrEmpty(dir) && dir.Length > root.Length)
        {
            try { if (Directory.EnumerateFiles(dir, "*.exe").Any()) return true; } catch { }
            dir = Path.GetDirectoryName(dir);
        }
        return false;
    }

    // ------------------------------------------------------------ Umstellung bestehender Daten (einmalig)

    private const string MigratedMeta = "files_organized_123";

    /// <summary>
    /// Bisherige Geräte-Dokumente der Arten Firmware, Treiber, Presets und Samples in die neuen Bereiche verschieben,
    /// Editor-/Soundset-Einträge aus der Firmware-Liste entfernen (sie stehen in der Software-Verwaltung).
    /// Vorher wird eine Sicherung angelegt. Liefert eine Meldung oder null.
    /// </summary>
    public static string MigrateOnce()
    {
        if (App.Db.GetMeta(MigratedMeta) == "1") return null;
        var docs = App.Db.GetAllDocuments();
        var move = docs.Where(d => d.DocType is "Firmware" or "Treiber" or "Presets" or "Samples").ToList();
        var swDocs = App.Db.GetAllSoftwareDocuments().Where(d => d.DocType is "Samples" or "Presets").ToList();
        var fwAll = App.Db.GetAllFirmware();
        var software = App.Db.GetSoftware();
        var dupFw = fwAll.Where(f => !f.IsFirmware && f.Id > 0 && software.Any(s => s.DeviceIds.Contains(f.DeviceId) && SameThing(f.Component, s))).ToList();

        if (move.Count == 0 && swDocs.Count == 0 && dupFw.Count == 0) { App.Db.SetMeta(MigratedMeta, "1"); return null; }
        try { BackupService.Create("vor-dateien-neu"); } catch { }

        int fw = 0, drv = 0, snd = 0, ign = 0;
        // Treiber: gleiche Datei für mehrere Geräte → eine Software mit mehreren Geräten
        foreach (var grp in move.Where(d => d.DocType == "Treiber").GroupBy(d => d.Path, StringComparer.OrdinalIgnoreCase))
        {
            var ids = grp.Select(d => d.DeviceId).Distinct().ToList();
            ids.AddRange(ExtraDriverDevices(grp.Key, ids));
            var sw = AttachDriverOrInstaller(ids.Distinct(), grp.Key);
            if (Path.GetFileName(grp.Key).StartsWith("novationusbmidi", StringComparison.OrdinalIgnoreCase))
            {
                sw = App.Db.GetSoftware(sw.Id);
                if (sw != null && sw.Notes.StartsWith("Automatisch")) { sw.Name = "Novation USB MIDI Driver"; sw.Manufacturer = "Novation"; App.Db.SaveSoftware(sw, null); }
            }
            foreach (var d in grp) App.Db.RemoveDocument(d);
            drv++;
        }
        foreach (var d in move.Where(d => d.DocType == "Firmware"))
        {
            if (IsHelperFile(d.Path)) { App.Db.IgnoreFile(d.Path); ign++; }
            else { AddFirmwareFile(d.DeviceId, d.Path); fw++; }
            App.Db.RemoveDocument(d);
        }
        foreach (var d in move.Where(d => d.DocType is "Presets" or "Samples"))
        {
            App.Db.AddSound(new SoundItem { DeviceId = d.DeviceId, Title = d.Title, Path = d.Path, Kind = SoundItem.KindOf(d.Path), AddedAt = d.AddedAt });
            App.Db.RemoveDocument(d);
            snd++;
        }
        foreach (var d in swDocs)
        {
            App.Db.AddSound(new SoundItem { SoftwareId = d.SoftwareId, Title = d.Title, Path = d.Path, Kind = SoundItem.KindOf(d.Path), AddedAt = d.AddedAt });
            App.Db.RemoveSoftwareDocument(d.Id);
            snd++;
        }
        foreach (var grp in dupFw.GroupBy(f => f.DeviceId))
        {
            var det = App.Db.GetDetails(grp.Key);
            if (det == null) continue;
            var keep = det.Firmware.Where(f => !grp.Any(g => g.Id == f.Id)).ToList();
            App.Db.SaveDevice(det.Device, det.Specs, det.Links, keep);
        }

        App.Db.SetMeta(MigratedMeta, "1");
        var parts = new List<string>();
        if (fw > 0) parts.Add($"{fw} Firmware-Dateien");
        if (drv > 0) parts.Add($"{drv} Treiber");
        if (snd > 0) parts.Add($"{snd} Sounds/Presets");
        if (dupFw.Count > 0) parts.Add($"{dupFw.Count} doppelte Firmware-Einträge (stehen unter Software)");
        return parts.Count == 0 ? null : "Dateien neu geordnet: " + string.Join(", ", parts) + (ign > 0 ? $"; {ign} Hilfsdateien von Update-Programmen ausgeblendet." : ".");
    }

    /// <summary>Firmware-Eintrag „Editor / Librarian“, „Soundsets“, „OXI-Desktop“ entspricht einer Software desselben Geräts?</summary>
    private static bool SameThing(string component, Models.Software s)
    {
        var c = Regex.Replace((component ?? "").ToLowerInvariant(), "[^a-z0-9]", "");
        var n = Regex.Replace((s.Name ?? "").ToLowerInvariant(), "[^a-z0-9]", "");
        if (c.Length < 4) return false;
        if (n.Contains(c)) return true;
        if (c.Contains("editor") && (s.Type == "Editor / Librarian" || n.Contains("editor"))) return true;
        if (c.Contains("sound") && n.Contains("sound")) return true;
        return false;
    }

    /// <summary>Novation-USB-MIDI-Treiber gilt für alle Circuit-Geräte.</summary>
    private static IEnumerable<long> ExtraDriverDevices(string path, List<long> ids)
    {
        if (!Path.GetFileName(path).StartsWith("novationusbmidi", StringComparison.OrdinalIgnoreCase)) return Enumerable.Empty<long>();
        return App.Db.GetDevices().Where(d => !d.IsWishlist && d.Manufacturer.Contains("Novation", StringComparison.OrdinalIgnoreCase)
                                              && d.Name.Contains("Circuit", StringComparison.OrdinalIgnoreCase)).Select(d => d.Id);
    }
}
