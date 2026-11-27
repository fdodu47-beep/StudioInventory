using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>Daten eines Artikels, gelesen aus der Produktseite eines Shops.</summary>
public class ShopProduct
{
    public string Url { get; set; } = "";
    public string Name { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public double? Price { get; set; }
    public string Description { get; set; } = "";
    public string ArticleNumber { get; set; } = "";
    public string Category { get; set; } = "";
    public List<string> Breadcrumbs { get; } = new();
    public List<(string Key, string Value)> Specs { get; } = new();
    public List<string> Features { get; } = new();
    public List<string> ImageUrls { get; } = new();
    /// <summary>true: Seite gelesen; false: nur aus dem Link abgeleitet (Seite nicht erreichbar).</summary>
    public bool FromPage { get; set; }
    /// <summary>Name des Shops (eingetragen oder aus der Domain abgeleitet).</summary>
    public string ShopName { get; set; } = "";
    public string Problem { get; set; } = "";
}

/// <summary>Liest Produktseiten von Shops (JSON-LD/schema.org, Meta-Tags, Merkmalliste) für „Neues Gerät“.</summary>
public static class ShopImport
{
    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            AllowAutoRedirect = true,
            UseCookies = true,
            CookieContainer = new CookieContainer()
        };
        var c = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(25) };
        // Shops liefern Produktseiten nur an gängige Browser zuverlässig aus
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
        c.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml;q=0.9,*/*;q=0.8");
        c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("de-DE,de;q=0.9,en;q=0.7");
        c.DefaultRequestHeaders.TryAddWithoutValidation("Upgrade-Insecure-Requests", "1");
        c.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-Dest", "document");
        c.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-Mode", "navigate");
        c.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-Site", "none");
        c.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-User", "?1");
        return c;
    }

    /// <summary>Link zu einem eingetragenen Shop (Einstellungen → Shops)?</summary>
    public static bool IsShopUrl(string text) => Shops.IsShopUrl(text);

    public static async Task<ShopProduct> FetchAsync(string url, CancellationToken ct)
    {
        url = url.Trim();
        var p = new ShopProduct { Url = CleanUrl(url) };
        var shop = Shops.ForUrl(url);
        p.ShopName = shop?.Name ?? Shops.GuessName(Shops.Host(url));
        string html = null;
        try
        {
            using var resp = await Client.GetAsync(p.Url, ct);
            if (resp.IsSuccessStatusCode)
            {
                var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
                html = Encoding.UTF8.GetString(bytes);
                p.Url = resp.RequestMessage?.RequestUri?.ToString() ?? p.Url;
            }
            else p.Problem = $"{p.ShopName} hat mit {(int)resp.StatusCode} {resp.ReasonPhrase} geantwortet.";
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { p.Problem = "Zeitüberschreitung beim Laden der Seite."; }
        catch (HttpRequestException ex) { p.Problem = "Seite nicht erreichbar: " + ex.Message; }

        if (!string.IsNullOrEmpty(html)) ParseHtml(html, p);

        // Bot-Schutz (z. B. 403 bei Music Store): Seite mit der Edge-Engine laden
        if (string.IsNullOrWhiteSpace(p.Name) && !ct.IsCancellationRequested && BrowserFetch.Available)
        {
            var viaBrowser = await BrowserFetch.GetHtmlAsync(p.Url, ct);
            if (!string.IsNullOrEmpty(viaBrowser))
            {
                ParseHtml(viaBrowser, p);
                if (!string.IsNullOrWhiteSpace(p.Name)) p.Problem = "";
            }
        }

        if (string.IsNullOrWhiteSpace(p.Name))
        {
            FromSlug(p);
            if (string.IsNullOrEmpty(p.Problem)) p.Problem = "Die Seite enthielt keine lesbaren Produktdaten.";
        }
        else p.FromPage = true;

        if (string.IsNullOrWhiteSpace(p.Category)) p.Category = GuessCategory(p);
        SplitDescription(p);
        return p;
    }

    /// <summary>Tracking-Parameter entfernen.</summary>
    private static string CleanUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return url;
        return u.GetLeftPart(UriPartial.Path);
    }

    // ------------------------------------------------------------ HTML auswerten

    private static void ParseHtml(string html, ShopProduct p)
    {
        // 1) JSON-LD (schema.org Product, BreadcrumbList)
        foreach (Match m in Regex.Matches(html, @"<script[^>]+type=[""']application/ld\+json[""'][^>]*>(.*?)</script>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            try
            {
                using var doc = JsonDocument.Parse(WebUtility.HtmlDecode(m.Groups[1].Value.Trim()));
                foreach (var el in Flatten(doc.RootElement)) ReadLd(el, p);
            }
            catch { /* ungültiges JSON überspringen */ }
        }

        // 2) Meta-Tags als Rückfall
        if (string.IsNullOrWhiteSpace(p.Name)) p.Name = Clean(Meta(html, "og:title") ?? Title(html));
        if (string.IsNullOrWhiteSpace(p.Description)) p.Description = Clean(Meta(html, "og:description") ?? Meta(html, "description") ?? "");
        var og = OnlineLookup.ExtractMetaImage(html, p.Url);
        if (!string.IsNullOrEmpty(og) && !p.ImageUrls.Contains(og)) p.ImageUrls.Add(og);
        if (!p.Price.HasValue)
        {
            var pm = Regex.Match(html, @"itemprop=[""']price[""'][^>]*content=[""']([\d.,]+)[""']", RegexOptions.IgnoreCase);
            if (!pm.Success) pm = Regex.Match(html, @"""price""\s*:\s*""?([\d]+(?:[.,]\d{1,2})?)", RegexOptions.IgnoreCase);
            if (pm.Success) p.Price = ParseNumber(pm.Groups[1].Value);
        }
        if (string.IsNullOrWhiteSpace(p.Manufacturer))
        {
            var bm = Regex.Match(html, @"""brand""\s*:\s*\{[^}]*""name""\s*:\s*""([^""]+)""", RegexOptions.IgnoreCase);
            if (bm.Success) p.Manufacturer = Clean(bm.Groups[1].Value);
        }

        // 3) Merkmalliste der Produktseite (Aufzählung unter „Produktbeschreibung“/„Highlights“)
        foreach (Match ul in Regex.Matches(html, @"<ul[^>]*class=[""'][^""']*(?:product-text|fx-list|keyfeatures|key-features|product-features|text-original)[^""']*[""'][^>]*>(.*?)</ul>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
            foreach (Match li in Regex.Matches(ul.Groups[1].Value, @"<li[^>]*>(.*?)</li>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
            {
                var t = Clean(StripTags(li.Groups[1].Value));
                if (t.Length > 1 && t.Length < 300 && !p.Features.Contains(t)) p.Features.Add(t);
            }

        // Name ohne Shop-Zusatz („… – Musikhaus Thomann“, „… | Music Store professional“)
        var shopWords = new[] { p.ShopName, p.ShopName.Replace(" ", ""), Shops.GuessName(Shops.Host(p.Url)), "Musikhaus" }
            .Where(w => !string.IsNullOrWhiteSpace(w)).Select(Regex.Escape).Distinct();
        p.Name = Regex.Replace(p.Name ?? "", @"\s*[–\-|:]\s*[^–\-|:]*(" + string.Join("|", shopWords) + @")[^–\-|:]*$", "", RegexOptions.IgnoreCase).Trim();
    }

    private static IEnumerable<JsonElement> Flatten(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Array)
        {
            foreach (var x in e.EnumerateArray())
                foreach (var y in Flatten(x)) yield return y;
        }
        else if (e.ValueKind == JsonValueKind.Object)
        {
            yield return e;
            if (e.TryGetProperty("@graph", out var g))
                foreach (var y in Flatten(g)) yield return y;
        }
    }

    private static string Str(JsonElement e, string prop)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(prop, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number => v.GetRawText(),
            JsonValueKind.Object => Str(v, "name"),
            _ => null
        };
    }

    private static void ReadLd(JsonElement el, ShopProduct p)
    {
        var type = el.TryGetProperty("@type", out var t) ? (t.ValueKind == JsonValueKind.Array ? string.Join(",", t.EnumerateArray().Select(x => x.ToString())) : t.ToString()) : "";
        if (type.Contains("Product", StringComparison.OrdinalIgnoreCase))
        {
            p.Name = Clean(Str(el, "name") ?? p.Name);
            p.Manufacturer = Clean(Str(el, "brand") ?? Str(el, "manufacturer") ?? p.Manufacturer);
            var desc = Str(el, "description");
            if (!string.IsNullOrWhiteSpace(desc)) p.Description = Clean(StripTags(desc));
            p.ArticleNumber = Str(el, "sku") ?? Str(el, "productID") ?? Str(el, "mpn") ?? p.ArticleNumber;
            if (el.TryGetProperty("image", out var img))
            {
                IEnumerable<JsonElement> imgs = img.ValueKind == JsonValueKind.Array ? img.EnumerateArray() : new[] { img };
                foreach (var i in imgs)
                {
                    var u = i.ValueKind == JsonValueKind.String ? i.GetString() : Str(i, "url") ?? Str(i, "contentUrl");
                    if (!string.IsNullOrWhiteSpace(u) && !p.ImageUrls.Contains(u)) p.ImageUrls.Add(u);
                }
            }
            if (el.TryGetProperty("offers", out var offers))
            {
                IEnumerable<JsonElement> list = offers.ValueKind == JsonValueKind.Array ? offers.EnumerateArray() : new[] { offers };
                foreach (var o in list)
                {
                    var price = Str(o, "price") ?? Str(o, "lowPrice");
                    var n = ParseNumber(price);
                    if (n.HasValue) { p.Price = n; break; }
                }
            }
            if (el.TryGetProperty("additionalProperty", out var props) && props.ValueKind == JsonValueKind.Array)
                foreach (var pr in props.EnumerateArray())
                {
                    var k = Clean(Str(pr, "name")); var v = Clean(Str(pr, "value"));
                    if (k.Length > 0 && v.Length > 0) p.Specs.Add((k, v));
                }
            var cat = Str(el, "category");
            if (!string.IsNullOrWhiteSpace(cat)) p.Breadcrumbs.AddRange(cat.Split('>', '/').Select(Clean).Where(x => x.Length > 0));
        }
        else if (type.Contains("BreadcrumbList", StringComparison.OrdinalIgnoreCase) && el.TryGetProperty("itemListElement", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (var it in items.EnumerateArray())
            {
                var n = Clean(Str(it, "name") ?? (it.TryGetProperty("item", out var item) ? Str(item, "name") : null) ?? "");
                if (n.Length > 0 && !p.Breadcrumbs.Contains(n)) p.Breadcrumbs.Add(n);
            }
        }
    }

    // ------------------------------------------------------------ Rückfall: aus dem Link ableiten

    /// <summary>Name aus dem Link ableiten, wenn die Seite nicht lesbar ist: „harley_benton_te_52_na.htm“ → „Harley Benton Te 52 Na“.</summary>
    private static void FromSlug(ShopProduct p)
    {
        if (!Uri.TryCreate(p.Url, UriKind.Absolute, out var u)) return;
        // sprechenden Pfadteil suchen: Thomann „…/harley_benton_te_52_na.htm“, Music Store „…/Fame-URM-500-Modeling/art-GIT0064132-000“
        var segments = u.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Path.GetFileNameWithoutExtension).Reverse();
        var slug = segments.FirstOrDefault(x => !string.IsNullOrEmpty(x)
                                               && !Regex.IsMatch(x, @"^(art|p|prod|product|produkt|item|dp)[-_]?[\w]*\d{3,}", RegexOptions.IgnoreCase)
                                               && !Regex.IsMatch(x, @"^[a-z]{2}(_[A-Z]{2})?$|^[A-Z]{3}$|^\d+$")
                                               && Regex.Matches(x, @"[A-Za-zÄÖÜäöü]{2,}").Count >= 2);
        if (string.IsNullOrWhiteSpace(slug)) return;
        var words = slug.Split('_', '-').Where(w => w.Length > 0).ToList();
        string Cap(string w) => w.Any(char.IsDigit) || w.Length <= 3 ? w.ToUpperInvariant() : char.ToUpperInvariant(w[0]) + w[1..];
        var known = App.Db.GetDevices().Select(d => d.Manufacturer).Where(m => !string.IsNullOrWhiteSpace(m))
            .Concat(new[] { "Harley Benton", "the t.mix", "the t.bone", "the sssnake", "Native Instruments", "Erica Synths", "Expert Sleepers", "Make Noise", "Mutable Instruments" })
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(m => m.Length).ToList();
        var joined = string.Join(" ", words);
        var brand = known.FirstOrDefault(m => joined.StartsWith(m.Replace(".", "").Replace("-", " "), StringComparison.OrdinalIgnoreCase)
                                             || joined.StartsWith(m, StringComparison.OrdinalIgnoreCase));
        if (brand != null)
        {
            p.Manufacturer = brand;
            var rest = joined.Substring(Math.Min(joined.Length, brand.Replace(".", "").Length)).Trim();
            p.Name = brand + " " + string.Join(" ", rest.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Cap));
        }
        else
        {
            p.Manufacturer = Cap(words[0]);
            p.Name = string.Join(" ", words.Select(Cap));
        }
        p.Name = p.Name.Trim();
    }

    // ------------------------------------------------------------ Kategorie, Beschreibung

    public static string GuessCategory(ShopProduct p)
    {
        var hay = (string.Join(" ", p.Breadcrumbs) + " " + p.Name + " " + p.Description).ToLowerInvariant();
        bool Has(params string[] w) => w.Any(x => hay.Contains(x));
        if (Has("eurorack")) return (hay.Contains("gehäuse") || hay.Contains("case") || hay.Contains("rack")) && !hay.Contains("modul") ? "Eurorack-Gehäuse" : Catalog.EurorackCategory;
        if (Has("westerngitarre", "akustikgitarre", "konzertgitarre", "klassik-gitarre", "akustische gitarre")) return "Akustikgitarre";
        if (Has("ukulele")) return "Ukulele";
        if (Has("e-bass", "e-bässe", "bassgitarre")) return "E-Bass";
        if (Has("e-gitarre", "e-gitarren", "electric guitar")) return "E-Gitarre";
        if (Has("gitarrenverstärker", "gitarrencombo", "combo verstärker", "röhrencombo", "amp head")) return "Gitarrenverstärker";
        if (Has("drum machine", "drumcomputer", "drum computer")) return "Drum-Computer";
        if (Has("groovebox")) return "Groovebox";
        if (Has("sampler")) return "Sampler";
        if (Has("synthesizer", "synth")) return "Synthesizer";
        if (Has("masterkeyboard", "controller-keyboard", "midi-keyboard", "midi keyboard")) return "Keyboard";
        if (Has("controller", "sequencer")) return "Controller";
        if (Has("audio interface", "audiointerface", "audio-interface")) return "Audio-Interface";
        if (Has("mischpult", "mixer")) return "Mixer";
        if (Has("mikrofon", "microphone")) return "Mikrofon";
        if (Has("kopfhörer", "headphone")) return "Kopfhörer";
        if (Has("studiomonitor", "aktivmonitor", "monitorbox", "studio monitor")) return "Monitoring";
        if (Has("effektgerät", "effektpedal", "bodeneffekt", "multieffekt", "effektprozessor", "looper", "reverb", "delay")) return "Effektgerät";
        if (Has("patchbay")) return "Patchbay";
        if (Has("midi-interface", "midi interface", "midi-router", "midi thru")) return "MIDI-Interface";
        if (Has("kabel", "adapter", "ständer", "stativ", "tasche", "case", "gurt", "saiten")) return "Kabel & Zubehör";
        return "";
    }

    /// <summary>Thomann-Beschreibungen sind oft „Merkmal; Schlüssel: Wert; …“ – in Merkmale/Daten zerlegen.</summary>
    private static void SplitDescription(ShopProduct p)
    {
        var d = p.Description ?? "";
        if (p.Specs.Count > 0 || !d.Contains(';')) return;
        var parts = d.Split(';').Select(Clean).Where(x => x.Length > 0).ToList();
        if (parts.Count < 3) return;
        var free = new List<string>();
        foreach (var part in parts)
        {
            var i = part.IndexOf(':');
            if (i > 1 && i < 40 && part.Length - i > 1)
                p.Specs.Add((part[..i].Trim(), part[(i + 1)..].Trim()));
            else free.Add(part);
        }
        // Erster Teil ist meist die Produktbezeichnung („Harley Benton TE-52 NA Vintage Series E-Gitarre“)
        p.Features.InsertRange(0, free.Skip(free.Count > 0 && p.Name.Length > 0 && free[0].StartsWith(p.Name.Split(' ')[0], StringComparison.OrdinalIgnoreCase) ? 1 : 0));
    }

    // ------------------------------------------------------------ Hilfen

    private static string Meta(string html, string prop)
    {
        var m = Regex.Match(html, $"<meta[^>]+(?:property|name)=[\"']{Regex.Escape(prop)}[\"'][^>]*content=[\"']([^\"']*)[\"']", RegexOptions.IgnoreCase);
        if (!m.Success) m = Regex.Match(html, $"<meta[^>]+content=[\"']([^\"']*)[\"'][^>]*(?:property|name)=[\"']{Regex.Escape(prop)}[\"']", RegexOptions.IgnoreCase);
        return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value) : null;
    }

    private static string Title(string html)
    {
        var m = Regex.Match(html, @"<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value) : "";
    }

    private static string StripTags(string s) => Regex.Replace(s ?? "", @"<[^>]+>", " ");

    private static string Clean(string s) => Regex.Replace(WebUtility.HtmlDecode(s ?? ""), @"\s+", " ").Trim();

    private static double? ParseNumber(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        // „1.299,00“ oder „1299.00“
        if (s.Contains(',') && s.Contains('.')) s = s.IndexOf(',') > s.IndexOf('.') ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        else if (s.Contains(',')) s = s.Replace(',', '.');
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : null;
    }
}

/// <summary>Shop-Link aus der Zwischenablage (sonst leer, damit das Eingabefeld den Fokus bekommt).</summary>
public static class ShopClipboard
{
    public static string Url() => Shops.ClipboardUrl();
}
