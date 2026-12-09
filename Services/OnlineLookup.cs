using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace StudioInventory.Services;

// ============================================================ Ergebnis-Typen

public class WikiResult
{
    public string Title { get; set; } = "";
    public string Extract { get; set; } = "";
    public string PageUrl { get; set; } = "";
    public string ImageUrl { get; set; }
    public string Language { get; set; } = "de";
}

public class ModularGridResult
{
    public string PageUrl { get; set; } = "";
    public string ImageUrl { get; set; }
    public int? Hp { get; set; }
    public int? PlusMa { get; set; }
    public int? MinusMa { get; set; }
    public int? FiveMa { get; set; }
    public string DepthMm { get; set; }
}

public class ResearchResult
{
    public string Description { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Category { get; set; } = "";
    public List<(string Key, string Value)> Specs { get; } = new();
    public double? NewPriceEur { get; set; }
    public double? UsedPriceMin { get; set; }
    public double? UsedPriceMax { get; set; }
    public List<(string Title, string Url, double? Price)> PriceSources { get; } = new();
    public List<(string Title, string Url)> Links { get; } = new();
    public List<string> ImagePageUrls { get; } = new();
    public List<string> ImageUrls { get; } = new();
    public string FirmwareLatest { get; set; }
    public string Notes { get; set; } = "";
    public List<(string Title, string Url)> Sources { get; } = new();
    public int SearchCount { get; set; }
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
}

/// <summary>Bild-Kandidat inkl. heruntergeladener Bytes.</summary>
public class DownloadedImage
{
    public byte[] Bytes { get; set; }
    public string Extension { get; set; } = ".jpg";
    public BitmapImage Preview { get; set; }
    public int PixelWidth { get; set; }
    public int PixelHeight { get; set; }
}

// ============================================================ HTTP-Grundlagen

public static class Http
{
    public static readonly HttpClient Client = Create();

    private static HttpClient Create()
    {
        var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All, AllowAutoRedirect = true };
        var c = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
        var v = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0";
        c.DefaultRequestHeaders.UserAgent.ParseAdd($"StudioInventory/{v} (private Windows desktop app)");
        return c;
    }
}

// ============================================================ Kostenlose Quellen

public static class OnlineLookup
{
    /// <summary>Wikipedia-Zusammenfassung (deutsch, sonst englisch).</summary>
    public static async Task<WikiResult> WikipediaAsync(string query, CancellationToken ct)
    {
        foreach (var lang in new[] { "de", "en" })
        {
            try
            {
                var searchUrl = $"https://{lang}.wikipedia.org/w/rest.php/v1/search/page?q={Uri.EscapeDataString(query)}&limit=3";
                var search = JsonNode.Parse(await Http.Client.GetStringAsync(searchUrl, ct));
                var pages = search?["pages"] as JsonArray;
                if (pages == null || pages.Count == 0) continue;

                foreach (var p in pages)
                {
                    var key = p?["key"]?.GetValue<string>();
                    if (string.IsNullOrEmpty(key)) continue;
                    var sumUrl = $"https://{lang}.wikipedia.org/api/rest_v1/page/summary/{Uri.EscapeDataString(key)}";
                    var sum = JsonNode.Parse(await Http.Client.GetStringAsync(sumUrl, ct));
                    if (sum == null) continue;
                    if (sum["type"]?.GetValue<string>() == "disambiguation") continue;

                    var title = sum["title"]?.GetValue<string>() ?? key;
                    if (!LooksRelevant(query, title + " " + (sum["extract"]?.GetValue<string>() ?? ""))) continue;

                    return new WikiResult
                    {
                        Title = title,
                        Extract = sum["extract"]?.GetValue<string>() ?? "",
                        PageUrl = sum["content_urls"]?["desktop"]?["page"]?.GetValue<string>() ?? $"https://{lang}.wikipedia.org/wiki/{key}",
                        ImageUrl = sum["originalimage"]?["source"]?.GetValue<string>() ?? sum["thumbnail"]?["source"]?.GetValue<string>(),
                        Language = lang
                    };
                }
            }
            catch (OperationCanceledException) { throw; }
            catch { /* nächste Sprache probieren */ }
        }
        return null;
    }

    /// <summary>Wikipedia-Treffer nur übernehmen, wenn wesentliche Suchbegriffe vorkommen (z. B. Modellname).</summary>
    private static bool LooksRelevant(string query, string text)
    {
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3).ToList();
        if (words.Count == 0) return true;
        int hits = words.Count(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));
        return hits >= Math.Max(1, words.Count - 1);
    }

    /// <summary>Bilder von Wikimedia Commons (frei lizenziert).</summary>
    public static async Task<List<string>> CommonsImagesAsync(string query, int limit, CancellationToken ct)
    {
        var list = new List<string>();
        try
        {
            var url = "https://commons.wikimedia.org/w/api.php?action=query&format=json&generator=search&gsrnamespace=6" +
                      $"&gsrlimit={limit}&gsrsearch={Uri.EscapeDataString(query)}&prop=imageinfo&iiprop=url|mime&iiurlwidth=1000";
            var json = JsonNode.Parse(await Http.Client.GetStringAsync(url, ct));
            if (json?["query"]?["pages"] is JsonObject pages)
            {
                foreach (var kv in pages.OrderBy(kv => kv.Value?["index"]?.GetValue<int>() ?? 99))
                {
                    var info = (kv.Value?["imageinfo"] as JsonArray)?.FirstOrDefault();
                    var mime = info?["mime"]?.GetValue<string>() ?? "";
                    if (!mime.StartsWith("image/") || mime.Contains("svg")) continue;
                    var u = info?["thumburl"]?.GetValue<string>() ?? info?["url"]?.GetValue<string>();
                    if (!string.IsNullOrEmpty(u)) list.Add(u);
                }
            }
        }
        catch (OperationCanceledException) { throw; }
        catch { }
        return list;
    }

    /// <summary>Lädt den Anfang einer HTML-Seite (max. 600 KB). Liefert null bei Fehlern oder Nicht-HTML.</summary>
    public static async Task<(string Html, string FinalUrl, bool IsImage)> GetHtmlAsync(string pageUrl, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, pageUrl);
            req.Headers.Accept.ParseAdd("text/html");
            req.Headers.AcceptLanguage.ParseAdd("de-DE,de;q=0.9,en;q=0.8");
            using var resp = await Http.Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode) return (null, pageUrl, false);
            var final = resp.RequestMessage?.RequestUri?.ToString() ?? pageUrl;
            var type = resp.Content.Headers.ContentType?.MediaType ?? "";
            if (type.StartsWith("image/")) return (null, final, true);
            if (!type.Contains("html")) return (null, final, false);

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            var buffer = new byte[600_000];
            int total = 0, read;
            while (total < buffer.Length && (read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), ct)) > 0) total += read;
            return (Encoding.UTF8.GetString(buffer, 0, total), final, false);
        }
        catch (OperationCanceledException) { throw; }
        catch { return (null, pageUrl, false); }
    }

    /// <summary>og:image / twitter:image aus HTML lesen.</summary>
    public static string ExtractMetaImage(string html, string baseUrl)
    {
        if (string.IsNullOrEmpty(html)) return null;
        foreach (var prop in new[] { "og:image:secure_url", "og:image", "twitter:image" })
        {
            var m = Regex.Match(html, $"<meta[^>]+(?:property|name)=[\"']{Regex.Escape(prop)}[\"'][^>]*content=[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
            if (!m.Success)
                m = Regex.Match(html, $"<meta[^>]+content=[\"']([^\"']+)[\"'][^>]*(?:property|name)=[\"']{Regex.Escape(prop)}[\"']", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                var src = WebUtility.HtmlDecode(m.Groups[1].Value.Trim());
                if (Uri.TryCreate(new Uri(baseUrl), src, out var abs)) return abs.ToString();
            }
        }
        return null;
    }

    /// <summary>Liest das Vorschaubild (og:image / twitter:image) einer Produktseite.</summary>
    public static async Task<string> PageImageAsync(string pageUrl, CancellationToken ct)
    {
        var (html, final, isImage) = await GetHtmlAsync(pageUrl, ct);
        if (isImage) return final;
        return ExtractMetaImage(html, final);
    }

    // ------------------------------------------------------------ ModularGrid (Eurorack)

    public static string Slug(string s)
    {
        s = (s ?? "").ToLowerInvariant()
            .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss").Replace("&", "and").Replace("+", "plus");
        var sb = new StringBuilder();
        foreach (var ch in s)
            sb.Append(char.IsLetterOrDigit(ch) ? ch : '-');
        return Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
    }

    /// <summary>Sucht die ModularGrid-Seite eines Moduls (über die übliche Adresse hersteller-modul).</summary>
    public static async Task<ModularGridResult> ModularGridAsync(string manufacturer, string name, CancellationToken ct)
    {
        name = (name ?? "").Trim();
        manufacturer = (manufacturer ?? "").Trim();
        var model = manufacturer.Length > 0 && name.StartsWith(manufacturer, StringComparison.OrdinalIgnoreCase)
            ? name.Substring(manufacturer.Length).Trim() : name;

        var candidates = new List<string>();
        if (manufacturer.Length > 0) candidates.Add($"https://modulargrid.net/e/{Slug(manufacturer)}-{Slug(model)}");
        candidates.Add($"https://modulargrid.net/e/{Slug(name)}");
        // „Mutable Instruments“ → auch nur das erste Wort probieren (z. B. „make-noise“ bleibt, „doepfer“ …)
        var firstWord = manufacturer.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (firstWord != null && firstWord.Length > 0 && !manufacturer.Equals(firstWord, StringComparison.OrdinalIgnoreCase))
            candidates.Add($"https://modulargrid.net/e/{Slug(firstWord)}-{Slug(model)}");

        foreach (var url in candidates.Distinct())
        {
            var (html, final, _) = await GetHtmlAsync(url, ct);
            if (string.IsNullOrEmpty(html) || !html.Contains("HP", StringComparison.Ordinal)) continue;

            var text = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " "));
            text = Regex.Replace(text, @"\s+", " ");
            var res = new ModularGridResult { PageUrl = final, ImageUrl = ExtractMetaImage(html, final) };

            var hp = Regex.Match(text, @"\b(\d{1,3})\s*HP\b");
            if (hp.Success && int.TryParse(hp.Groups[1].Value, out var hpVal) && hpVal is > 0 and <= 120) res.Hp = hpVal;
            res.PlusMa = MatchMa(text, @"\+\s*12\s*V");
            res.MinusMa = MatchMa(text, @"[-−–]\s*12\s*V");
            res.FiveMa = MatchMa(text, @"\+?\s*5\s*V");
            var depth = Regex.Match(text, @"(\d{1,3})\s*mm\s*deep", RegexOptions.IgnoreCase);
            if (depth.Success) res.DepthMm = depth.Groups[1].Value;
            return res;
        }
        return null;
    }

    private static int? MatchMa(string text, string railPattern)
    {
        var m = Regex.Match(text, railPattern + @"[^0-9]{0,12}(\d{1,4})\s*mA", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var v) ? v : null;
    }

    /// <summary>Lädt ein Bild herunter und prüft, ob es sich dekodieren lässt.</summary>
    public static async Task<DownloadedImage> DownloadImageAsync(string url, CancellationToken ct)
    {
        try
        {
            using var resp = await Http.Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode) return null;
            var len = resp.Content.Headers.ContentLength;
            if (len.HasValue && len.Value > 20_000_000) return null;
            var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
            if (bytes.Length < 2000 || bytes.Length > 20_000_000) return null;
            return FromBytes(bytes, resp.Content.Headers.ContentType?.MediaType, url);
        }
        catch (OperationCanceledException) { throw; }
        catch { return null; }
    }

    public static DownloadedImage FromBytes(byte[] bytes, string mediaType, string nameHint)
    {
        try
        {
            var bi = new BitmapImage();
            using (var ms = new MemoryStream(bytes))
            {
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bi.DecodePixelWidth = 320;
                bi.StreamSource = ms;
                bi.EndInit();
            }
            bi.Freeze();

            // Originalgröße ermitteln
            int w = 0, h = 0;
            try
            {
                using var ms2 = new MemoryStream(bytes);
                var frame = BitmapFrame.Create(ms2, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                w = frame.PixelWidth; h = frame.PixelHeight;
            }
            catch { }
            if (w > 0 && (w < 150 || h < 100)) return null; // Icons/Logos aussortieren

            string ext = (mediaType ?? "").ToLowerInvariant() switch
            {
                "image/png" => ".png",
                "image/gif" => ".gif",
                "image/webp" => ".webp",
                "image/bmp" => ".bmp",
                "image/tiff" => ".tif",
                _ => ".jpg"
            };
            if (string.IsNullOrEmpty(mediaType) && nameHint != null)
            {
                var e = Path.GetExtension(new Uri(nameHint, UriKind.RelativeOrAbsolute).IsAbsoluteUri ? new Uri(nameHint).AbsolutePath : nameHint).ToLowerInvariant();
                if (e is ".png" or ".gif" or ".webp" or ".bmp" or ".jpeg" or ".jpg") ext = e == ".jpeg" ? ".jpg" : e;
            }
            return new DownloadedImage { Bytes = bytes, Extension = ext, Preview = bi, PixelWidth = w, PixelHeight = h };
        }
        catch { return null; }
    }
}
