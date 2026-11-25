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

namespace FUStudioInventar.Services;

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
        c.DefaultRequestHeaders.UserAgent.ParseAdd($"FUStudioInventar/{v} (private Windows desktop app)");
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

// ============================================================ Claude-API (KI-Recherche)

public class ClaudeException : Exception
{
    public ClaudeException(string message) : base(message) { }
}

public static class ClaudeResearch
{
    private const string Endpoint = "https://api.anthropic.com/v1/messages";
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(4) };

    public static async Task<bool> TestKeyAsync(string apiKey, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/v1/models?limit=1");
        req.Headers.Add("x-api-key", apiKey.Trim());
        req.Headers.Add("anthropic-version", "2023-06-01");
        using var resp = await Client.SendAsync(req, ct);
        if (resp.IsSuccessStatusCode) return true;
        throw new ClaudeException(await ErrorText(resp));
    }

    public static async Task<ResearchResult> ResearchAsync(string manufacturer, string name, string category, CancellationToken ct)
    {
        var prompt = BuildPrompt(manufacturer, name, category, AppSettings.WebSearch);
        var ans = await AskAsync(prompt, AppSettings.WebSearch, AppSettings.MaxSearches, ct);
        var result = new ResearchResult { InputTokens = ans.InputTokens, OutputTokens = ans.OutputTokens, SearchCount = ans.SearchCount };
        result.Sources.AddRange(ans.Sources);
        ParseJson(ans.Text, result);
        return result;
    }

    /// <summary>Antwort einer Claude-Anfrage (Text, gefundene Quellen, Verbrauch).</summary>
    public class Answer
    {
        public string Text { get; set; } = "";
        public List<(string Title, string Url)> Sources { get; } = new();
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int SearchCount { get; set; }
    }

    /// <summary>Eine Anfrage an Claude, optional mit Websuche (inkl. Fortsetzung bei „pause_turn“).</summary>
    public static async Task<Answer> AskAsync(string prompt, bool webSearch, int maxSearches, CancellationToken ct, int maxTokens = 4096)
    {
        var apiKey = AppSettings.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey)) throw new ClaudeException("Kein API-Key hinterlegt (Einstellungen).");

        var messages = new JsonArray { new JsonObject { ["role"] = "user", ["content"] = prompt } };
        var result = new Answer();
        var text = new StringBuilder();
        var sourceUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int round = 0; round < 5; round++)
        {
            var body = new JsonObject
            {
                ["model"] = AppSettings.Model,
                ["max_tokens"] = maxTokens,
                ["messages"] = JsonNode.Parse(messages.ToJsonString())
            };
            if (webSearch)
            {
                body["tools"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "web_search_20250305",
                        ["name"] = "web_search",
                        ["max_uses"] = maxSearches,
                        ["user_location"] = new JsonObject
                        {
                            ["type"] = "approximate", ["country"] = "DE", ["timezone"] = "Europe/Berlin"
                        }
                    }
                };
            }

            using var req = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
            };
            req.Headers.Add("x-api-key", apiKey);
            req.Headers.Add("anthropic-version", "2023-06-01");

            using var resp = await Client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode) throw new ClaudeException(await ErrorText(resp));

            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
            result.InputTokens += json?["usage"]?["input_tokens"]?.GetValue<int>() ?? 0;
            result.OutputTokens += json?["usage"]?["output_tokens"]?.GetValue<int>() ?? 0;
            result.SearchCount += json?["usage"]?["server_tool_use"]?["web_search_requests"]?.GetValue<int>() ?? 0;

            var content = json?["content"] as JsonArray ?? new JsonArray();
            foreach (var block in content)
            {
                var type = block?["type"]?.GetValue<string>();
                if (type == "text")
                {
                    text.Append(block["text"]?.GetValue<string>());
                    if (block["citations"] is JsonArray cits)
                        foreach (var cit in cits)
                            AddSource(result.Sources, sourceUrls, cit?["title"]?.GetValue<string>(), cit?["url"]?.GetValue<string>());
                }
                else if (type == "web_search_tool_result" && block["content"] is JsonArray hits)
                {
                    foreach (var hit in hits)
                        AddSource(result.Sources, sourceUrls, hit?["title"]?.GetValue<string>(), hit?["url"]?.GetValue<string>());
                }
            }

            if (json?["stop_reason"]?.GetValue<string>() == "pause_turn")
            {
                messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = JsonNode.Parse(content.ToJsonString()) });
                continue;
            }
            break;
        }
        result.Text = text.ToString();
        return result;
    }

    private static void AddSource(List<(string Title, string Url)> list, HashSet<string> seen, string title, string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !seen.Add(url)) return;
        list.Add((string.IsNullOrWhiteSpace(title) ? url : title, url));
    }

    private static string BuildPrompt(string manufacturer, string name, string category, bool web)
    {
        var device = $"{manufacturer} {name}".Trim();
        var categories = string.Join(", ", FUStudioInventar.Models.Catalog.Categories);
        var sourceHint = web
            ? "Nutze die Websuche gezielt in dieser Reihenfolge:\n" +
              "1. Offizielle Herstellerseite (technische Daten, Handbuch, Downloads, aktuelle Firmware).\n" +
              "2. Fach-Datenbanken: synthmania.com, sequencer.de; bei Eurorack-Modulen modulargrid.net (HP, Stromaufnahme).\n" +
              "3. Neupreis bei deutschen Händlern: thomann.de, musicstore.de, justmusic.de.\n" +
              "4. Gebrauchtpreise: reverb.com, ebay.de, kleinanzeigen.de.\n" +
              "Wikipedia nur verwenden, wenn die anderen Quellen nichts liefern."
            : "Antworte aus deinem Wissen.";
        return $@"Du recherchierst Daten für die private Inventarliste eines Musik-Homestudios.
Gerät: {device}
Kategorie laut Inventar: {category}

{sourceHint}
Erfinde nichts. Unbekannte Werte sind null bzw. leere Listen. Preise in Euro, Stand heute.

Antworte AUSSCHLIESSLICH mit einem einzigen JSON-Objekt (kein Markdown, kein Text davor oder danach) mit genau diesen Feldern:
{{
  ""description"": ""2–3 Sätze auf Deutsch: was das Gerät ist und wofür es bekannt ist"",
  ""manufacturer"": ""Herstellername"",
  ""category"": ""eine von: {categories}"",
  ""specs"": [{{""key"": ""z. B. Synthese, Stimmen, Oszillatoren, Filter, Effekte, Sequencer, Anschlüsse, Stromversorgung, Abmessungen, Gewicht, Breite (HP), Erscheinungsjahr"", ""value"": ""...""}}],
  ""new_price_eur"": Zahl oder null (aktueller Neupreis bei deutschen Händlern; null wenn nicht mehr neu erhältlich),
  ""used_price_eur"": {{""min"": Zahl, ""max"": Zahl}} oder null (typische Gebrauchtpreise),
  ""price_sources"": [{{""title"": ""Händler/Plattform"", ""url"": ""..."", ""price_eur"": Zahl oder null}}],
  ""links"": [{{""title"": ""z. B. Herstellerseite, Handbuch & Downloads, Firmware"", ""url"": ""...""}}],
  ""image_page_urls"": [""URLs von Produktseiten (Hersteller/Händler), die ein Produktfoto zeigen""],
  ""image_urls"": [""direkte Bild-URLs (.jpg/.png), nur wenn sicher bekannt""],
  ""firmware_latest"": ""aktuelle Firmware-Version oder null"",
  ""notes"": ""kurze Hinweise auf Unsicherheiten, auf Deutsch""
}}
Höchstens 14 Einträge in specs. Nur URLs, die du tatsächlich gefunden hast.";
    }

    private static void ParseJson(string text, ResearchResult r)
    {
        int start = text.IndexOf('{');
        int end = text.LastIndexOf('}');
        if (start < 0 || end <= start) throw new ClaudeException("Die Antwort enthielt keine auswertbaren Daten. Bitte erneut versuchen.");

        JsonNode root;
        try { root = JsonNode.Parse(text.Substring(start, end - start + 1)); }
        catch (JsonException) { throw new ClaudeException("Die Antwort war kein gültiges JSON. Bitte erneut versuchen."); }
        if (root == null) return;

        r.Description = Str(root["description"]);
        r.Manufacturer = Str(root["manufacturer"]);
        r.Category = Str(root["category"]);
        r.Notes = Str(root["notes"]);
        r.FirmwareLatest = Str(root["firmware_latest"]) is { Length: > 0 } fw ? fw : null;
        r.NewPriceEur = Num(root["new_price_eur"]);
        r.UsedPriceMin = Num(root["used_price_eur"]?["min"]);
        r.UsedPriceMax = Num(root["used_price_eur"]?["max"]);

        if (root["specs"] is JsonArray specs)
            foreach (var s in specs)
            {
                var k = Str(s?["key"]); var v = Str(s?["value"]);
                if (k.Length > 0 && v.Length > 0) r.Specs.Add((k, v));
            }
        if (root["price_sources"] is JsonArray ps)
            foreach (var p in ps)
            {
                var u = Str(p?["url"]);
                if (u.Length > 0) r.PriceSources.Add((Str(p?["title"]) is { Length: > 0 } t ? t : u, u, Num(p?["price_eur"])));
            }
        if (root["links"] is JsonArray links)
            foreach (var l in links)
            {
                var u = Str(l?["url"]);
                if (u.StartsWith("http", StringComparison.OrdinalIgnoreCase)) r.Links.Add((Str(l?["title"]) is { Length: > 0 } t ? t : u, u));
            }
        if (root["image_page_urls"] is JsonArray ip)
            foreach (var u in ip) { var s = Str(u); if (s.StartsWith("http", StringComparison.OrdinalIgnoreCase)) r.ImagePageUrls.Add(s); }
        if (root["image_urls"] is JsonArray iu)
            foreach (var u in iu) { var s = Str(u); if (s.StartsWith("http", StringComparison.OrdinalIgnoreCase)) r.ImageUrls.Add(s); }
    }

    internal static string Str(JsonNode n)
    {
        if (n is not JsonValue v) return "";
        return v.TryGetValue<string>(out var s) ? (s ?? "").Trim() : v.ToJsonString().Trim('"');
    }

    private static double? Num(JsonNode n)
    {
        if (n is not JsonValue v) return null;
        if (v.TryGetValue<double>(out var d)) return d > 0 ? d : null;
        if (v.TryGetValue<string>(out var s) && s != null)
        {
            s = s.Replace("€", "").Replace("EUR", "").Trim();
            if (double.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var x) && x > 0) return x;
            if (double.TryParse(s, NumberStyles.Number, new CultureInfo("de-DE"), out x) && x > 0) return x;
        }
        return null;
    }

    internal static async Task<string> ErrorText(HttpResponseMessage resp)
    {
        string msg = "";
        try
        {
            var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync());
            msg = json?["error"]?["message"]?.GetValue<string>() ?? "";
        }
        catch { }
        return (int)resp.StatusCode switch
        {
            401 => "API-Key ungültig oder abgelaufen.",
            403 => "Zugriff verweigert: " + msg,
            429 => "Zu viele Anfragen bzw. Limit erreicht – bitte kurz warten. " + msg,
            529 => "Die Claude-API ist gerade überlastet – bitte später erneut versuchen.",
            _ => $"Fehler {(int)resp.StatusCode}: {msg}"
        };
    }
}
