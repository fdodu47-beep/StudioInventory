using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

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

    /// <summary>Recherche per Claude mit Websuche; alle URLs werden anschließend geprüft.</summary>
    public static async Task<ManufacturerResult> ResearchAsync(DeviceDetails det, IProgress<string> progress, CancellationToken ct)
    {
        var d = det.Device;
        var res = new ManufacturerResult { UsedAi = true };
        progress?.Report("Claude sucht Herstellerseite, Handbücher, Downloads und Videos …");
        var ans = await ClaudeResearch.AskAsync(BuildPrompt(d), true, Math.Max(AppSettings.MaxSearches, 6), ct);
        res.InputTokens = ans.InputTokens; res.OutputTokens = ans.OutputTokens; res.SearchCount = ans.SearchCount;
        Parse(ans.Text, res);

        progress?.Report($"Prüfe {res.Finds.Count} gefundene Links …");
        using var gate = new SemaphoreSlim(6);
        var checks = res.Finds.Select(async f =>
        {
            await gate.WaitAsync(ct);
            try { return (f, ok: await VerifyAsync(f, ct)); }
            finally { gate.Release(); }
        }).ToList();
        var results = await Task.WhenAll(checks);
        foreach (var (f, ok) in results)
            if (!ok) { res.Finds.Remove(f); res.Removed++; }

        // doppelte URLs entfernen, vorhandene Links markieren
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        res.Finds.RemoveAll(f => !seen.Add(Norm(f.Url)));
        foreach (var f in res.Finds)
            f.AlreadyLinked = det.Links.Any(l => Norm(l.Url) == Norm(f.Url));
        return res;
    }

    public static string Norm(string url) => (url ?? "").Trim().TrimEnd('/').Replace("http://", "https://").Replace("://www.", "://").ToLowerInvariant();

    private static string BuildPrompt(Device d)
    {
        var q = Query(d);
        var domain = Domain(d.Manufacturer);
        return $@"Du recherchierst für die private Inventarliste eines Musik-Homestudios Links zu genau diesem Gerät:
Gerät: {q}
Kategorie: {d.Category}{(domain.Length > 0 ? $"\nVermutete Hersteller-Domain: {domain}" : "")}

Suche mit der Websuche:
1. Die offizielle Produktseite beim Hersteller (bei Eigenmarken eines Händlers, z. B. Harley Benton/Millenium bei Thomann, die Produktseite des Händlers) und ggf. die Support-/Download-Seite.
2. Handbücher/Bedienungsanleitungen, bevorzugt als direkte PDF-Links vom Hersteller; deutsche und englische Fassung, falls vorhanden.
3. Software- und Firmware-Downloads (Firmware, Editor/Librarian, Treiber, Soundsets) mit der aktuellen Versionsnummer.
4. Bis zu 5 gute YouTube-Videos zum Produkt (Test, Demo, Tutorial) – nur youtube.com/watch- oder youtu.be-Links.

Erfinde keine URLs. Gib nur URLs an, die du in den Suchergebnissen tatsächlich gesehen hast. Achte auf das exakte Modell (z. B. nicht X-Touch One statt X-Touch, nicht DT 770 PRO statt DT 770 PRO X).

Antworte AUSSCHLIESSLICH mit einem JSON-Objekt (kein Markdown) mit genau diesen Feldern:
{{
  ""product_page"": {{""title"": ""..."", ""url"": ""...""}} oder null,
  ""support_page"": {{""title"": ""..."", ""url"": ""...""}} oder null,
  ""manuals"": [{{""title"": ""z. B. Bedienungsanleitung"", ""url"": ""..."", ""language"": ""Deutsch|Englisch|Mehrsprachig"", ""is_pdf"": true}}],
  ""downloads"": [{{""title"": ""..."", ""url"": ""..."", ""type"": ""Firmware|Software|Editor|Treiber|Soundset"", ""version"": ""z. B. 2.1.3 oder leer""}}],
  ""videos"": [{{""title"": ""..."", ""url"": ""..."", ""channel"": ""...""}}],
  ""notes"": ""kurze Hinweise auf Deutsch, z. B. wenn es keine offizielle Seite mehr gibt""
}}";
    }

    private static void Parse(string text, ManufacturerResult r)
    {
        int s = text.IndexOf('{'), e = text.LastIndexOf('}');
        if (s < 0 || e <= s) throw new ClaudeException("Die Antwort enthielt keine auswertbaren Daten. Bitte erneut versuchen.");
        JsonNode root;
        try { root = JsonNode.Parse(text.Substring(s, e - s + 1)); }
        catch (JsonException) { throw new ClaudeException("Die Antwort war kein gültiges JSON. Bitte erneut versuchen."); }
        if (root == null) return;
        string S(JsonNode n) => ClaudeResearch.Str(n);
        bool IsHttp(string u) => u.StartsWith("http", StringComparison.OrdinalIgnoreCase);

        void One(JsonNode n, ResearchFind.Kinds kind)
        {
            var u = S(n?["url"]);
            if (IsHttp(u)) r.Finds.Add(new ResearchFind { Kind = kind, Title = S(n?["title"]), Url = u });
        }
        One(root["product_page"], ResearchFind.Kinds.ProductPage);
        One(root["support_page"], ResearchFind.Kinds.Support);
        if (root["manuals"] is JsonArray ms)
            foreach (var m in ms)
            {
                var u = S(m?["url"]);
                if (!IsHttp(u)) continue;
                r.Finds.Add(new ResearchFind
                {
                    Kind = ResearchFind.Kinds.Manual, Title = S(m?["title"]), Url = u, Detail = S(m?["language"]),
                    IsPdf = u.Contains(".pdf", StringComparison.OrdinalIgnoreCase) || S(m?["is_pdf"]) == "true"
                });
            }
        if (root["downloads"] is JsonArray ds)
            foreach (var x in ds)
            {
                var u = S(x?["url"]);
                if (IsHttp(u)) r.Finds.Add(new ResearchFind { Kind = ResearchFind.Kinds.Download, Title = S(x?["title"]), Url = u, Detail = S(x?["type"]), Version = S(x?["version"]) });
            }
        if (root["videos"] is JsonArray vs)
            foreach (var v in vs)
            {
                var u = S(v?["url"]);
                if (IsHttp(u) && (u.Contains("youtube.com/watch") || u.Contains("youtu.be/")))
                    r.Finds.Add(new ResearchFind { Kind = ResearchFind.Kinds.Video, Title = S(v?["title"]), Url = u, Channel = S(v?["channel"]) });
            }
        r.Notes = S(root["notes"]);
    }

    /// <summary>Prüft, ob es die Seite gibt. YouTube: echter Titel und Kanal über oEmbed. Nicht vorhandene Seiten (404/410,
    /// unbekannter Host) fallen raus; Seiten, die automatische Abrufe blockieren, bleiben mit Hinweis erhalten.</summary>
    private static async Task<bool> VerifyAsync(ResearchFind f, CancellationToken ct)
    {
        try
        {
            if (f.Kind == ResearchFind.Kinds.Video)
            {
                var o = "https://www.youtube.com/oembed?format=json&url=" + Uri.EscapeDataString(f.Url);
                using var r = await Services.Http.Client.GetAsync(o, ct);
                if (r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest) return false;
                if (!r.IsSuccessStatusCode) { f.Note = "nicht prüfbar"; return true; }
                var j = JsonNode.Parse(await r.Content.ReadAsStringAsync(ct));
                var t = ClaudeResearch.Str(j?["title"]);
                var a = ClaudeResearch.Str(j?["author_name"]);
                if (t.Length > 0) f.Title = t;
                if (a.Length > 0) f.Channel = a;
                return true;
            }

            using var req = new HttpRequestMessage(HttpMethod.Get, f.Url);
            req.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, 2047);
            req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
            using var resp = await Services.Http.Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (resp.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone) return false;
            if (!resp.IsSuccessStatusCode) { f.Note = "nicht prüfbar (Seite blockiert automatische Abrufe)"; return true; }
            var type = resp.Content.Headers.ContentType?.MediaType ?? "";
            if (type.Contains("pdf", StringComparison.OrdinalIgnoreCase)) f.IsPdf = true;
            else if (f.Kind == ResearchFind.Kinds.Manual && type.Contains("html", StringComparison.OrdinalIgnoreCase)) f.IsPdf = false;
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (HttpRequestException ex) when (ex.InnerException is System.Net.Sockets.SocketException) { return false; }
        catch { f.Note = "nicht prüfbar"; return true; }
    }

    /// <summary>Handbuch-PDF herunterladen und als Dokument am Gerät speichern.</summary>
    public static async Task<bool> DownloadManualAsync(long deviceId, ResearchFind f, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, f.Url);
        req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
        using var resp = await Services.Http.Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!resp.IsSuccessStatusCode) return false;
        var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
        if (bytes.Length < 5 || bytes[0] != '%' || bytes[1] != 'P' || bytes[2] != 'D' || bytes[3] != 'F') return false;

        var dir = Path.Combine(App.Db.FilesDir, deviceId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);
        var name = Path.GetFileName(new Uri(f.Url).LocalPath);
        if (string.IsNullOrWhiteSpace(name) || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name = "Handbuch.pdf";
        name = Regex.Replace(Uri.UnescapeDataString(name), @"[\\/:*?""<>|]+", "-");
        var dest = Path.Combine(dir, name);
        int n = 2;
        while (File.Exists(dest)) dest = Path.Combine(dir, $"{Path.GetFileNameWithoutExtension(name)} ({n++}).pdf");
        await File.WriteAllBytesAsync(dest, bytes, ct);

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
