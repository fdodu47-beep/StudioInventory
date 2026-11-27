using System.Globalization;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace FUStudioInventar.Services;

public class ReverbListing
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public double Price { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Condition { get; set; } = "";
    public bool IsNew { get; set; }
    public string ImageUrl { get; set; }
    public string PriceText => Currency == "EUR" ? Models.Fmt.Money(Price, "N0") : Price.ToString("N0", Models.Fmt.UI) + " " + Currency;
}

public class ReverbResult
{
    public List<ReverbListing> Listings { get; } = new();
    public string Currency { get; set; } = "EUR";
    public int UsedCount { get; set; }
    public int NewCount { get; set; }
    public double? UsedMedian { get; set; }
    public double? UsedLow { get; set; }   // 25 %-Quantil
    public double? UsedHigh { get; set; }  // 75 %-Quantil
    public double? NewLowest { get; set; }
    public string SearchUrl { get; set; } = "";
}

public class ReverbException : Exception
{
    public ReverbException(string message) : base(message) { }
}

/// <summary>
/// Reverb-API (api.reverb.com) – aktuelle Angebote inkl. Fotos und Preisstatistik.
/// Header laut Reverb-Doku: Accept-Version 3.0, Authorization: Bearer &lt;Personal Access Token&gt;.
/// </summary>
public static class ReverbClient
{
    private const string Base = "https://api.reverb.com/api";

    private static readonly string[] AccessoryWords =
    {
        "case", "bag", "cover", "decksaver", "dust", "netzteil", "power supply", "adapter", "stand", "manual only",
        "panel only", "faceplate", "knob", "knobs", "overlay", "skin", "tasche", "koffer", "hülle", "parts", "for parts"
    };

    private static HttpRequestMessage Request(string url, string token)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("Accept", "application/hal+json");
        req.Headers.Add("Accept-Version", "3.0");
        req.Headers.Add("X-Display-Currency", "EUR");
        if (!string.IsNullOrWhiteSpace(token)) req.Headers.Add("Authorization", "Bearer " + token.Trim());
        return req;
    }

    /// <summary>Prüft den Token mit einer kleinen Suchanfrage (benötigt nur den Scope „public“).</summary>
    public static async Task TestTokenAsync(string token, CancellationToken ct)
    {
        var url = Base + "/listings?query=synthesizer&per_page=1";
        using var req = Request(url, token);
        using var resp = await Http.Client.SendAsync(req, ct);
        if (resp.IsSuccessStatusCode) return;
        throw new ReverbException(await Describe(resp, url, token: true));
    }

    /// <summary>Sendet eine GET-Anfrage; bei 401/403 mit Token wird einmal ohne Token wiederholt (öffentliche Suche).</summary>
    private static async Task<HttpResponseMessage> GetWithFallbackAsync(string url, CancellationToken ct)
    {
        var token = AppSettings.ReverbToken;
        var resp = await Http.Client.SendAsync(Request(url, token), ct);
        if (resp.IsSuccessStatusCode || string.IsNullOrWhiteSpace(token)) return resp;

        int code = (int)resp.StatusCode;
        if (code is 401 or 403)
        {
            OnlineLog.Write($"Reverb {code} mit Token für {url} – wiederhole ohne Token. {await BodySnippet(resp)}");
            resp.Dispose();
            return await Http.Client.SendAsync(Request(url, null), ct);
        }
        return resp;
    }

    private static async Task<string> BodySnippet(HttpResponseMessage resp)
    {
        try
        {
            var body = await resp.Content.ReadAsStringAsync();
            body = body.Replace("\r", " ").Replace("\n", " ");
            return body.Length > 400 ? body.Substring(0, 400) + " …" : body;
        }
        catch { return ""; }
    }

    /// <summary>Verständliche Fehlermeldung + Eintrag im Protokoll (online.log).</summary>
    private static async Task<string> Describe(HttpResponseMessage resp, string url, bool token)
    {
        int code = (int)resp.StatusCode;
        var body = await BodySnippet(resp);
        OnlineLog.Write($"Reverb HTTP {code} für {url}: {body}");

        string detail = "";
        if (body.TrimStart().StartsWith("{"))
        {
            try
            {
                var j = JsonNode.Parse(body.TrimEnd('…', ' '));
                detail = S(j?["message"]) is { Length: > 0 } m ? m : S(j?["error"]);
            }
            catch { }
        }
        bool htmlBlock = body.TrimStart().StartsWith("<");

        return code switch
        {
            401 => "Token ungültig oder abgelaufen – bitte neu erstellen und speichern.",
            403 when htmlBlock => "Reverb hat die Anfrage blockiert (HTTP 403, Zugriffsschutz). Bitte später erneut versuchen; Details in online.log.",
            403 when token => "Reverb verweigert den Zugriff (HTTP 403)" + (detail.Length > 0 ? ": " + detail : "") +
                              ". Prüfe beim Token die Berechtigung „public“ bzw. „read_listings“. Details in online.log.",
            403 => "Reverb verweigert den Zugriff (HTTP 403)" + (detail.Length > 0 ? ": " + detail : "") + ". Details in online.log.",
            429 => "Zu viele Anfragen an Reverb – bitte kurz warten.",
            _ => $"Reverb antwortet mit Fehler {code}" + (detail.Length > 0 ? ": " + detail : "") + ". Details in online.log."
        };
    }

    public static async Task<ReverbResult> SearchAsync(string manufacturer, string name, CancellationToken ct)
    {
        var query = BuildQuery(manufacturer, name);
        var result = new ReverbResult { SearchUrl = "https://reverb.com/marketplace?query=" + Uri.EscapeDataString(query) };
        var url = $"{Base}/listings?query={Uri.EscapeDataString(query)}&per_page=50";

        using var resp = await GetWithFallbackAsync(url, ct);
        if (!resp.IsSuccessStatusCode) throw new ReverbException(await Describe(resp, url, token: AppSettings.HasReverbToken));

        var json = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
        if (json?["listings"] is not JsonArray arr) return result;

        var mustWords = RelevantWords(manufacturer, name);
        foreach (var l in arr)
        {
            if (l == null) continue;
            var title = S(l["title"]);
            if (title.Length == 0) title = (S(l["make"]) + " " + S(l["model"])).Trim();
            var lower = title.ToLowerInvariant();
            if (mustWords.Any(w => !lower.Contains(w))) continue;
            if (AccessoryWords.Any(a => Regex.IsMatch(lower, $@"\b{Regex.Escape(a)}\b"))) continue;

            var price = l["buyer_price"] ?? l["price"];
            var amount = Amount(price);
            if (amount <= 0) continue;
            var condition = S(l["condition"]?["display_name"]);
            var currency = S(price?["currency"]);
            if (currency.Length == 0) currency = "EUR";

            result.Listings.Add(new ReverbListing
            {
                Title = title,
                Url = S(l["_links"]?["web"]?["href"]),
                Price = amount,
                Currency = currency,
                Condition = condition,
                IsNew = condition.Contains("new", StringComparison.OrdinalIgnoreCase) || condition.Contains("b-stock", StringComparison.OrdinalIgnoreCase),
                ImageUrl = PhotoUrl(l)
            });
        }

        // Statistik in der häufigsten Währung (normalerweise EUR dank X-Display-Currency)
        var main = result.Listings.GroupBy(x => x.Currency).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? "EUR";
        result.Currency = main;
        var used = result.Listings.Where(x => !x.IsNew && x.Currency == main).Select(x => x.Price).OrderBy(x => x).ToList();
        var news = result.Listings.Where(x => x.IsNew && x.Currency == main).Select(x => x.Price).OrderBy(x => x).ToList();
        result.UsedCount = used.Count;
        result.NewCount = news.Count;
        if (used.Count > 0)
        {
            result.UsedMedian = Math.Round(Quantile(used, 0.5));
            result.UsedLow = Math.Round(Quantile(used, 0.25));
            result.UsedHigh = Math.Round(Quantile(used, 0.75));
        }
        if (news.Count > 0) result.NewLowest = news[0];

        result.Listings.Sort((a, b) => a.Price.CompareTo(b.Price));
        return result;
    }

    private static string BuildQuery(string manufacturer, string name)
    {
        name = (name ?? "").Trim();
        manufacturer = (manufacturer ?? "").Trim();
        if (manufacturer.Length > 0 && name.StartsWith(manufacturer, StringComparison.OrdinalIgnoreCase)) return name;
        return $"{manufacturer} {name}".Trim();
    }

    /// <summary>Modellwörter (ohne Hersteller), die im Angebotstitel vorkommen müssen.</summary>
    private static List<string> RelevantWords(string manufacturer, string name)
    {
        var man = (manufacturer ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        return (name ?? "").ToLowerInvariant()
            .Split(new[] { ' ', '-', '/' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 2 && !man.Contains(w))
            .Distinct().ToList();
    }

    private static double Quantile(List<double> sorted, double q)
    {
        if (sorted.Count == 1) return sorted[0];
        double pos = (sorted.Count - 1) * q;
        int lo = (int)Math.Floor(pos), hi = (int)Math.Ceiling(pos);
        return sorted[lo] + (sorted[hi] - sorted[lo]) * (pos - lo);
    }

    private static string PhotoUrl(JsonNode listing)
    {
        if (listing["photos"] is JsonArray photos && photos.Count > 0)
        {
            var links = photos[0]?["_links"];
            foreach (var k in new[] { "large_crop", "full", "small_crop", "thumbnail" })
            {
                var href = S(links?[k]?["href"]);
                if (href.Length > 0) return href;
            }
        }
        var p = S(listing["_links"]?["photo"]?["href"]);
        return p.Length > 0 ? p : null;
    }

    private static double Amount(JsonNode price)
    {
        if (price == null) return 0;
        var a = price["amount"];
        if (a is JsonValue v)
        {
            if (v.TryGetValue<double>(out var d)) return d;
            if (v.TryGetValue<string>(out var s) && double.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out d)) return d;
        }
        if (price["amount_cents"] is JsonValue c && c.TryGetValue<double>(out var cents)) return cents / 100.0;
        return 0;
    }

    private static string S(JsonNode n)
    {
        if (n is not JsonValue v) return "";
        return v.TryGetValue<string>(out var s) ? (s ?? "").Trim() : v.ToJsonString().Trim('"');
    }
}
