using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using StudioInventory.Models;

namespace StudioInventory.Services;

/// <summary>Ein Fund der Hersteller-Recherche.</summary>
public class ResearchFind
{
    public enum Kinds { ProductPage, Support, Manual, Download, Video, Search }
    public Kinds Kind { get; set; }
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    /// <summary>Handbuch: Deutsch/Englisch/…; Download: Firmware/Software/Editor/Treiber/Soundset.</summary>
    public string Detail { get; set; } = "";
    public string Version { get; set; } = "";
    public string Channel { get; set; } = "";
    public bool IsPdf { get; set; }
    /// <summary>Hinweis aus der Prüfung („nicht prüfbar“ …).</summary>
    public string Note { get; set; } = "";
    public bool AlreadyLinked { get; set; }

    /// <summary>Titel, unter dem der Link am Gerät gespeichert wird.</summary>
    public string LinkTitle => Kind switch
    {
        Kinds.ProductPage => "Herstellerseite",
        Kinds.Support => "Support & Downloads (Hersteller)",
        Kinds.Manual => "Handbuch" + (Detail.Length > 0 ? $" ({Detail})" : "") + (Title.Length > 0 && !Title.StartsWith("Handbuch", StringComparison.OrdinalIgnoreCase) ? ": " + Title : ""),
        Kinds.Download => (Detail.Length > 0 ? Detail : "Download") + (Version.Length > 0 ? " " + Version : "") + (Title.Length > 0 ? " – " + Title : ""),
        Kinds.Video => "Video: " + Title + (Channel.Length > 0 ? $" ({Channel})" : ""),
        _ => Title
    };
}

public class ManufacturerResult
{
    public List<ResearchFind> Finds { get; } = new();
    public string Notes { get; set; } = "";
    public bool UsedAi { get; set; }
    public int Removed { get; set; }
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int SearchCount { get; set; }

    /// <summary>Grobe Kosten in US-$ (Sonnet-Preise, Websuche 0,01 $ je Suche).</summary>
    public double ApproxCostUsd => InputTokens / 1_000_000.0 * 3 + OutputTokens / 1_000_000.0 * 15 + SearchCount * 0.01;
}

/// <summary>Findet Produktseite, Handbücher, Software-/Firmware-Downloads und YouTube-Videos zu einem Gerät.</summary>
public static class ManufacturerResearch
{
    /// <summary>Bekannte Hersteller-Domains (für die Suche im Browser ohne API-Key).</summary>
    private static readonly Dictionary<string, string> Domains = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Behringer"] = "behringer.com", ["Korg"] = "korg.com", ["Arturia"] = "arturia.com", ["Novation"] = "novationmusic.com",
        ["Waldorf"] = "waldorfmusic.com", ["NUX"] = "nuxaudio.com", ["Roland"] = "roland.com", ["Boss"] = "boss.info",
        ["Yamaha"] = "yamaha.com", ["Moog"] = "moogmusic.com", ["Elektron"] = "elektron.se", ["Teenage Engineering"] = "teenage.engineering",
        ["Akai"] = "akaipro.com", ["Focusrite"] = "focusrite.com", ["Native Instruments"] = "native-instruments.com",
        ["OXI Instruments"] = "oxiinstruments.com", ["Millenium"] = "thomann.de", ["Harley Benton"] = "thomann.de",
        ["Jackson"] = "jacksonguitars.com", ["Squier"] = "fender.com", ["Fender"] = "fender.com", ["Ibanez"] = "ibanez.com",
        ["beyerdynamic"] = "beyer-dynamic.com", ["Adam Hall"] = "adamhall.com", ["Make Noise"] = "makenoisemusic.com",
        ["Mutable Instruments"] = "mutable-instruments.net", ["Doepfer"] = "doepfer.de", ["Intellijel"] = "intellijel.com",
        ["Polyend"] = "polyend.com", ["Sonicware"] = "sonicware.jp", ["Line 6"] = "line6.com", ["Zoom"] = "zoomcorp.com",
        ["Tascam"] = "tascam.com", ["Mackie"] = "mackie.com", ["Presonus"] = "presonus.com", ["IK Multimedia"] = "ikmultimedia.com",
        ["Universal Audio"] = "uaudio.com", ["Steinberg"] = "steinberg.net", ["Shure"] = "shure.com", ["Rode"] = "rode.com",
        ["Sennheiser"] = "sennheiser.com", ["Marshall"] = "marshall.com", ["Vox"] = "voxamps.com", ["Blackstar"] = "blackstaramps.com",
        ["Positive Grid"] = "positivegrid.com", ["Hotone"] = "hotoneaudio.com", ["Mooer"] = "mooeraudio.com"
    };

    public static string Domain(string manufacturer) =>
        manufacturer != null && Domains.TryGetValue(manufacturer.Trim(), out var d) ? d : "";

    private static string Query(Device d)
    {
        var name = (d.Name ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(d.Manufacturer) && !name.StartsWith(d.Manufacturer.Trim(), StringComparison.OrdinalIgnoreCase))
            name = d.Manufacturer.Trim() + " " + name;
        return name;
    }

    /// <summary>Such-Links für den Browser (immer verfügbar, kostenlos).</summary>
    public static List<ResearchFind> SearchLinks(Device d)
    {
        var q = Query(d);
        var e = Uri.EscapeDataString(q);
        var domain = Domain(d.Manufacturer);
        var list = new List<ResearchFind>
        {
            new() { Kind = ResearchFind.Kinds.Video, Title = "YouTube-Suche: " + q, Url = "https://www.youtube.com/results?search_query=" + e, Detail = "Suche" },
            new() { Kind = ResearchFind.Kinds.Search, Title = "Handbücher bei ManualsLib", Url = "https://www.manualslib.com/brand/?q=" + e },
            new() { Kind = ResearchFind.Kinds.Search, Title = "Handbuch (PDF) suchen", Url = "https://www.google.com/search?q=" + Uri.EscapeDataString(q + " manual filetype:pdf") },
            new() { Kind = ResearchFind.Kinds.Search, Title = domain.Length > 0 ? $"Produktseite auf {domain} suchen" : "Herstellerseite suchen",
                    Url = "https://www.google.com/search?q=" + Uri.EscapeDataString(domain.Length > 0 ? $"site:{domain} {d.Name}" : q + " official product page") },
            new() { Kind = ResearchFind.Kinds.Search, Title = "Firmware & Software suchen", Url = "https://www.google.com/search?q=" + Uri.EscapeDataString(q + " firmware software download") }
        };
        return list;
    }

    public static string Norm(string url) => (url ?? "").Trim().TrimEnd('/').Replace("http://", "https://").Replace("://www.", "://").ToLowerInvariant();


    /// <summary>Handbuch-PDF herunterladen und als Dokument am Gerät speichern.</summary>
    public static async Task<bool> DownloadManualAsync(long deviceId, ResearchFind f, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, f.Url);
        req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
        using var resp = await Services.Http.Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!resp.IsSuccessStatusCode) return false;
        var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
        if (bytes.Length < 5 || bytes[0] != '%' || bytes[1] != 'P' || bytes[2] != 'D' || bytes[3] != 'F') return false;

        var name = Path.GetFileName(new Uri(f.Url).LocalPath);
        if (string.IsNullOrWhiteSpace(name) || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name = "Handbuch.pdf";
        name = Uri.UnescapeDataString(name);
        var dev = App.Db.GetDetails(deviceId)?.Device;
        // generische Namen um den Gerätenamen ergänzen, damit die Datei im Ordner Manuals auffindbar bleibt
        if (dev != null && FileLibrary.MatchDevice(name, new[] { dev }) == null)
            name = $"{dev.Name} - {name}";
        var dest = await FileLibrary.PlaceBytesAsync(bytes, FileLibrary.KindManuals, name, ct);

        var title = f.Title.Length > 0 ? f.Title : "Handbuch";
        App.Db.AddDocument(new DeviceDocument
        {
            DeviceId = deviceId, Title = title, Path = dest, DocType = "Handbuch",
            Language = f.Detail is "Deutsch" or "Englisch" or "Mehrsprachig" ? f.Detail : "",
            SizeBytes = bytes.Length, AddedAt = DateTime.Now
        });
        return true;
    }
}
