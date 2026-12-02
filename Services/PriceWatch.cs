using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using FUStudioInventar.Models;
using FUStudioInventar.Views;

namespace FUStudioInventar.Services;

/// <summary>
/// Preisalarm für die Wishlist (ab 1.35.0).
/// Prüft je Wunsch die Shop-Links am Wunsch, sucht in den Favoriten-Shops (mit Such-Adresse) nach dem besten Treffer und
/// liest die Angebote bei kleinanzeigen.de (deutschlandweit, nur Angebote). Alarm bei Preis bei/unter dem Zielpreis,
/// gesunkenem Preis und neuen Kleinanzeigen. Automatisch beim Start höchstens einmal täglich, sonst per „Preise prüfen“.
/// </summary>
public static class PriceWatch
{
    // ------------------------------------------------------------ Einstellungen (Datenbank)

    public static bool AutoCheck
    {
        get => App.Db.GetMeta("pw_auto") != "0";
        set => App.Db.SetMeta("pw_auto", value ? "1" : "0");
    }

    public static bool UseKleinanzeigen
    {
        get => App.Db.GetMeta("pw_ka") != "0";
        set => App.Db.SetMeta("pw_ka", value ? "1" : "0");
    }

    public static bool SearchShops
    {
        get => App.Db.GetMeta("pw_shops") != "0";
        set => App.Db.SetMeta("pw_shops", value ? "1" : "0");
    }

    /// <summary>Angebote unter diesem Anteil des Zielpreises gelten als Zubehör o. Ä. und werden ignoriert (Prozent).</summary>
    public static int MinPercent
    {
        get => int.TryParse(App.Db.GetMeta("pw_min"), out var v) ? Math.Clamp(v, 0, 90) : 30;
        set => App.Db.SetMeta("pw_min", Math.Clamp(value, 0, 90).ToString(CultureInfo.InvariantCulture));
    }

    public static string LastRun => App.Db.GetMeta("pw_last_run") ?? "";

    /// <summary>Wörter im Titel, die eine Kleinanzeige ausschließen (Gesuche, defekte Geräte). Zubehör wird über die
    /// Preisgrenze erkannt – „mit Decksaver“ oder „inkl. Netzteil“ gehört oft zum Gerät.</summary>
    public static readonly string[] DefaultExclude =
    {
        "suche", "gesucht", "ersatzteil", "defekt", "bastler"
    };

    public static bool Running { get; private set; }

    /// <summary>Wird nach jeder Prüfung ausgelöst (für Wishlist und Übersicht).</summary>
    public static event Action Changed;

    /// <summary>Wishlist und Übersicht aktualisieren (z. B. nachdem Alarme gesehen wurden).</summary>
    public static void NotifyChanged() => Changed?.Invoke();

    // ------------------------------------------------------------ Abruf

    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All, AllowAutoRedirect = true, UseCookies = true, CookieContainer = new CookieContainer()
        };
        var c = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(25) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
        c.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml;q=0.9,*/*;q=0.8");
        c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("de-DE,de;q=0.9,en;q=0.7");
        return c;
    }

    private static async Task<(string Html, int Status)> GetAsync(string url, CancellationToken ct, bool browserFallback)
    {
        string html = null;
        int status = 0;
        try
        {
            using var resp = await Client.GetAsync(url, ct);
            status = (int)resp.StatusCode;
            if (resp.IsSuccessStatusCode) html = Encoding.UTF8.GetString(await resp.Content.ReadAsByteArrayAsync(ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch { }
        if (browserFallback && (html == null || status == 403) && status != 404 && BrowserFetch.Available && !ct.IsCancellationRequested)
        {
            var b = await BrowserFetch.GetHtmlAsync(url, ct);
            if (!string.IsNullOrEmpty(b)) { html = b; status = 200; }
        }
        return (html, status);
    }

    // ------------------------------------------------------------ Prüfen

    public class Result
    {
        public int Wishes { get; set; }
        public int Offers { get; set; }
        public int NewAlarms { get; set; }
        public List<string> Problems { get; } = new();
    }

    /// <summary>Beim Start: höchstens einmal täglich im Hintergrund prüfen und neue Alarme melden.</summary>
    public static async void CheckOnStartup()
    {
        try
        {
            if (!AutoCheck) return;
            var today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (App.Db.GetMeta("pw_last_day") == today) return;
            if (!App.Db.GetDevices().Any(d => d.IsWishlist)) return;
            await Task.Delay(TimeSpan.FromSeconds(25));
            var r = await CheckAllAsync(null, CancellationToken.None);
            if (r.NewAlarms > 0)
                Toast.Show(Loc.N(r.NewAlarms, "{0} neues Angebot auf der Wishlist – siehe Wishlist bzw. Übersicht.",
                    "{0} neue Angebote auf der Wishlist – siehe Wishlist bzw. Übersicht."), Loc.T("Preisalarm"), Toast.Kind.Info, translate: false);
        }
        catch { /* Preisalarm ist optional */ }
    }

    /// <summary>Alle Wünsche prüfen.</summary>
    public static async Task<Result> CheckAllAsync(IProgress<string> progress, CancellationToken ct)
    {
        var wishes = App.Db.GetDevices().Where(d => d.IsWishlist).ToList();
        return await RunAsync(wishes, progress, ct);
    }

    /// <summary>Einen Wunsch prüfen.</summary>
    public static Task<Result> CheckOneAsync(Device d, IProgress<string> progress, CancellationToken ct) =>
        RunAsync(new List<Device> { d }, progress, ct);

    private static async Task<Result> RunAsync(List<Device> wishes, IProgress<string> progress, CancellationToken ct)
    {
        var result = new Result();
        if (Running) { result.Problems.Add(Loc.T("Die Preise werden gerade schon geprüft.")); return result; }
        Running = true;
        try
        {
            int before = AlarmCount();
            var shops = SearchShops ? Shops.Favorites.Where(s => !string.IsNullOrWhiteSpace(s.SearchUrl) && s.SearchUrl.Contains("{q}")).ToList() : new List<Shop>();
            bool ka = UseKleinanzeigen;
            foreach (var d in wishes)
            {
                ct.ThrowIfCancellationRequested();
                var settings = App.Db.GetPriceWatch(d.Id);
                if (!settings.Enabled) continue;
                progress?.Report(d.Name);
                result.Wishes++;
                result.Offers += await Task.Run(() => CheckDeviceAsync(d, settings, shops, ka, result, ct), ct);
            }
            App.Db.SetMeta("pw_last_day", DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            App.Db.SetMeta("pw_last_run", Fmt.DateAndTime(DateTime.Now));
            result.NewAlarms = Math.Max(0, AlarmCount() - before);
        }
        finally
        {
            Running = false;
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => Changed?.Invoke()));
        }
        return result;
    }

    private static async Task<int> CheckDeviceAsync(Device d, PriceWatchSettings settings, List<Shop> shops, bool useKa, Result result, CancellationToken ct)
    {
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var day = now[..10];
        var query = QueryFor(d, settings);
        var tokens = Tokens(string.IsNullOrWhiteSpace(settings.Query) ? NameWithoutMaker(d) : settings.Query);
        if (tokens.Count == 0) tokens = Tokens(query);
        var target = d.Price is > 0 ? d.Price : null;
        bool firstCheck = string.IsNullOrEmpty(settings.LastCheck);
        var existing = App.Db.GetOffers(d.Id, includeInactive: true);
        int found = 0;

        // ---- Shops: Links am Wunsch, dann Suche in den Favoriten-Shops
        var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var det = App.Db.GetDetails(d.Id);
        var urls = (det?.Links ?? new List<DeviceLink>()).Select(l => l.Url).Where(u => Shops.ForUrl(u) != null).ToList();
        foreach (var url in urls)
        {
            var shop = Shops.ForUrl(url);
            if (shop == null || done.Contains(shop.Name)) continue;
            var p = await ShopImport.FetchAsync(url, ct);
            if (p.Price is > 0)
            {
                SaveShopOffer(d, shop.Name, p.Url, p.Name, p.Price.Value, target, existing, now, day);
                found++;
                done.Add(shop.Name);
            }
            else if (!string.IsNullOrEmpty(p.Problem)) { result.Problems.Add($"{d.Name} · {shop.Name}: {p.Problem}"); Keep(existing, shop.Name, now); done.Add(shop.Name); }
            await Task.Delay(800, ct);
        }
        foreach (var shop in shops)
        {
            if (done.Contains(shop.Name)) continue;
            try
            {
                // zuerst der bei der letzten Prüfung gefundene Artikel
                var known = existing.FirstOrDefault(o => o.Source == PriceOffer.SourceShop && o.Shop == shop.Name && o.Active);
                ShopProduct p = null;
                if (known != null)
                {
                    p = await ShopImport.FetchAsync(known.Url, ct);
                    if (!(p.Price is > 0) || !Matches(p.Name, tokens)) p = null;
                }
                if (p == null)
                {
                    var searchUrl = Shops.SearchLink(shop, query);
                    var (html, _) = await GetAsync(searchUrl, ct, browserFallback: true);
                    var link = html == null ? null : FindProductLink(html, searchUrl, shop, tokens);
                    OnlineLog.Write($"Preisalarm {shop.Name}: {searchUrl} → {(html == null ? "nicht erreichbar" : link ?? "kein passender Artikel")}");
                    if (link != null)
                    {
                        await Task.Delay(600, ct);
                        p = await ShopImport.FetchAsync(link, ct);
                        if (!(p.Price is > 0) || !Matches(p.Name, tokens)) p = null;
                    }
                }
                if (p != null)
                {
                    SaveShopOffer(d, shop.Name, p.Url, p.Name, p.Price.Value, target, existing, now, day);
                    found++;
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { result.Problems.Add($"{d.Name} · {shop.Name}: {ex.Message}"); Keep(existing, shop.Name, now); }
            await Task.Delay(800, ct);
        }
        App.Db.DeactivateOffers(d.Id, PriceOffer.SourceShop, now);

        // ---- Kleinanzeigen
        if (useKa)
        {
            var (ads, ok) = await KleinanzeigenAsync(query, ct);
            if (ok)
            {
                var exclude = DefaultExclude.Concat((settings.Exclude ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Select(x => x.ToLowerInvariant()).Where(x => x.Length > 0).ToList();
                var hits = ads.Where(a => a.Price is > 0 && Matches(a.Title, tokens)
                                          && !exclude.Any(x => (" " + a.Title.ToLowerInvariant() + " ").Contains(x))).ToList();
                // Zubehör und Lockpreise aussortieren: unter x % des Zielpreises bzw. des mittleren Preises
                var reference = target ?? Median(hits.Select(a => a.Price.Value).ToList());
                if (reference is > 0 && MinPercent > 0)
                    hits = hits.Where(a => a.Price.Value >= reference.Value * MinPercent / 100.0).ToList();
                foreach (var a in hits)
                {
                    a.DeviceId = d.Id;
                    var old = existing.FirstOrDefault(o => o.Url == a.Url);
                    string alarm = "";
                    if (old == null || !old.Active) alarm = firstCheck ? "" : PriceOffer.AlarmNew;
                    if (old != null && old.Price is > 0 && a.Price < old.Price - 0.009) alarm = PriceOffer.AlarmDrop;
                    if (target.HasValue && a.Price <= target && (old == null || !old.Active || !(old.Price <= target))) alarm = PriceOffer.AlarmTarget;
                    a.Alarm = alarm;
                    App.Db.UpsertOffer(a, now);
                    found++;
                }
                App.Db.DeactivateOffers(d.Id, PriceOffer.SourceKleinanzeigen, now);
            }
            else
            {
                result.Problems.Add($"{d.Name} · Kleinanzeigen: " + Loc.T("Seite nicht erreichbar."));
                foreach (var o in existing.Where(o => o.IsKleinanzeigen && o.Active)) { o.Alarm = ""; App.Db.UpsertOffer(o, now); }
                App.Db.DeactivateOffers(d.Id, PriceOffer.SourceKleinanzeigen, now);
            }
            await Task.Delay(1500, ct);
        }

        settings.LastCheck = now;
        App.Db.SavePriceWatch(settings);
        return found;
    }

    /// <summary>Angebote eines Shops, der diesmal nicht erreichbar war, aktiv lassen.</summary>
    private static void Keep(List<PriceOffer> existing, string shop, string now)
    {
        foreach (var o in existing.Where(o => o.Source == PriceOffer.SourceShop && o.Shop == shop && o.Active))
        {
            o.Alarm = "";
            App.Db.UpsertOffer(o, now);
        }
    }

    private static void SaveShopOffer(Device d, string shop, string url, string title, double price, double? target,
        List<PriceOffer> existing, string now, string day)
    {
        var old = existing.FirstOrDefault(o => o.Url == url) ?? existing.FirstOrDefault(o => o.Source == PriceOffer.SourceShop && o.Shop == shop && o.Active);
        string alarm = "";
        if (old != null && old.Price is > 0 && price < old.Price - 0.009) alarm = PriceOffer.AlarmDrop;
        if (target.HasValue && price <= target && (old == null || !(old.Price <= target) || !old.Active)) alarm = PriceOffer.AlarmTarget;
        App.Db.UpsertOffer(new PriceOffer
        {
            DeviceId = d.Id, Source = PriceOffer.SourceShop, Shop = shop, Url = url, Title = title, Price = price,
            PriceText = Fmt.Price(price), Alarm = alarm
        }, now);
        App.Db.AddPriceHistory(d.Id, day, shop, price);
    }

    // ------------------------------------------------------------ Kleinanzeigen

    /// <summary>Suchseite „nur Angebote“ (deutschlandweit) abrufen und auswerten.</summary>
    private static async Task<(List<PriceOffer> Ads, bool Ok)> KleinanzeigenAsync(string query, CancellationToken ct)
    {
        var slug = Slug(query);
        var urls = new[]
        {
            $"https://www.kleinanzeigen.de/s-anzeige:angebote/{slug}/k0",
            $"https://www.kleinanzeigen.de/s-{slug}/k0"
        };
        foreach (var url in urls)
        {
            var (html, status) = await GetAsync(url, ct, browserFallback: true);
            if (html == null || status == 404) continue;
            var ads = ParseKleinanzeigen(html);
            OnlineLog.Write($"Preisalarm Kleinanzeigen: {url} → HTTP {status}, {ads.Count} Anzeigen");
            if (ads.Count > 0 || html.Contains("data-adid", StringComparison.OrdinalIgnoreCase) || html.Contains("srchrslt", StringComparison.OrdinalIgnoreCase)
                || html.Contains("aditem", StringComparison.OrdinalIgnoreCase))
                return (ads, true);
        }
        return (new List<PriceOffer>(), false);
    }

    public static string KleinanzeigenUrl(string query) => $"https://www.kleinanzeigen.de/s-anzeige:angebote/{Slug(query)}/k0";

    private static string Slug(string q)
    {
        var s = Regex.Replace((q ?? "").ToLowerInvariant().Trim(), @"[^\p{L}\p{Nd}]+", "-").Trim('-');
        return Uri.EscapeDataString(s);
    }

    /// <summary>
    /// Anzeigen aus der Ergebnisliste. Versteht den neuen Seitenaufbau (article mit data-adid, Titel in h3,
    /// Ort und Datum als span, Preis als eigener Absatz, alter Preis durchgestrichen) und den früheren (article.aditem).
    /// </summary>
    public static List<PriceOffer> ParseKleinanzeigen(string html)
    {
        var list = new List<PriceOffer>();
        var seen = new HashSet<string>();
        foreach (Match m in Regex.Matches(html, @"<article\b[^>]*(?:data-adid=|class=""[^""]*\baditem\b)[^>]*>.*?</article>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var block = Regex.Replace(m.Value, @"<(svg|script|style)\b.*?</\1>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            var href = Group(block, @"data-href=""([^""]+)""") ?? Group(block, @"href=""(/s-anzeige/[^""]+)""");
            if (string.IsNullOrEmpty(href) || !seen.Add(href)) continue;
            var titleMatch = Regex.Match(block, @"<h[23][^>]*>(.*?)</h[23]>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            var title = titleMatch.Success ? Text(titleMatch.Groups[1].Value) : Text(Group(block, @"<a[^>]*class=""[^""]*ellipsis[^""]*""[^>]*>(.*?)</a>"));
            if (string.IsNullOrWhiteSpace(title)) continue;

            // Ort und Datum: alter Aufbau mit eigenen Klassen, neuer Aufbau als die ersten beiden span vor dem Titel
            var location = Text(Group(block, @"aditem-main--top--left[^""]*""[^>]*>(.*?)</div>"));
            var posted = Text(Group(block, @"aditem-main--top--right[^""]*""[^>]*>(.*?)</div>"));
            if (string.IsNullOrEmpty(location) && titleMatch.Success)
            {
                var spans = Regex.Matches(block[..titleMatch.Index], @"<span[^>]*>(.*?)</span>", RegexOptions.Singleline | RegexOptions.IgnoreCase)
                    .Select(x => Text(x.Groups[1].Value)).Where(x => x.Length > 0).ToList();
                if (spans.Count > 0) location = spans[0];
                if (spans.Count > 1) posted = spans[1];
            }

            // Preis: Absätze, die nur aus einem Preis bestehen; durchgestrichen bzw. der zweite = vorheriger Preis
            string priceText = "", oldText = "";
            var rest = titleMatch.Success ? block[(titleMatch.Index + titleMatch.Length)..] : block;
            foreach (Match pm in Regex.Matches(rest, @"<p\b([^>]*)>(.*?)</p>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
            {
                var t = Text(pm.Groups[2].Value);
                if (!IsPriceText(t)) continue;
                bool old = Regex.IsMatch(pm.Groups[1].Value, "line-through|old-price", RegexOptions.IgnoreCase);
                if (!old && priceText.Length == 0) priceText = t;
                else if (oldText.Length == 0) oldText = t;
            }
            list.Add(new PriceOffer
            {
                Source = PriceOffer.SourceKleinanzeigen,
                Shop = "Kleinanzeigen",
                Url = href.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? href : "https://www.kleinanzeigen.de" + href,
                Title = title,
                PriceText = priceText,
                Price = ParseEuro(priceText),
                PrevPrice = ParseEuro(oldText),
                Location = location,
                Posted = posted,
                Shipping = block.Contains("Versand möglich", StringComparison.OrdinalIgnoreCase),
            });
        }
        return list;
    }

    /// <summary>„480 €“, „1.600 € VB“, „VB“, „Zu verschenken“.</summary>
    private static bool IsPriceText(string t) =>
        Regex.IsMatch(t ?? "", @"^\s*((\d{1,3}(\.\d{3})+|\d+)(,\d{1,2})?\s*€(\s*VB)?|VB|Zu verschenken)\s*$", RegexOptions.IgnoreCase);

    // ------------------------------------------------------------ Shop-Suche

    /// <summary>Besten Produktlink auf der Suchergebnisseite eines Shops: gleicher Shop, alle Suchwörter in Linktext bzw. Adresse.</summary>
    public static string FindProductLink(string html, string searchUrl, Shop shop, List<string> tokens)
    {
        if (tokens.Count == 0) return null;
        var baseUri = new Uri(searchUrl);
        var domains = shop.Domains.Select(Shops.BareDomain).ToList();
        string best = null;
        int bestLen = int.MaxValue;
        foreach (Match a in Regex.Matches(html, @"<a\b[^>]*href=[""']([^""'#]+)[""'][^>]*>(.*?)</a>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            if (!Uri.TryCreate(baseUri, WebUtility.HtmlDecode(a.Groups[1].Value), out var u)) continue;
            if (u.Scheme != "https" && u.Scheme != "http") continue;
            var host = Shops.BareDomain(u.Host);
            if (!domains.Any(dm => host.Equals(dm, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + dm, StringComparison.OrdinalIgnoreCase))) continue;
            var path = u.AbsolutePath;
            if (path.Length < 3 || Regex.IsMatch(u.PathAndQuery, @"search|suche|such|filter|kategorie|category|[?&](sw|q|query|keyword|ssearch)=", RegexOptions.IgnoreCase)) continue;
            var hay = Compact(Text(a.Groups[2].Value) + " " + Regex.Replace(Uri.UnescapeDataString(path), @"[-_/.]", " "));
            if (!tokens.All(t => hay.Contains(t))) continue;
            var clean = u.GetLeftPart(UriPartial.Path);
            if (clean.Length < bestLen) { best = clean; bestLen = clean.Length; }
        }
        return best;
    }

    // ------------------------------------------------------------ Hilfen

    public static string QueryFor(Device d, PriceWatchSettings s)
    {
        if (!string.IsNullOrWhiteSpace(s?.Query)) return s.Query.Trim();
        var name = d.Name ?? "";
        return string.IsNullOrWhiteSpace(d.Manufacturer) || name.StartsWith(d.Manufacturer, StringComparison.OrdinalIgnoreCase)
            ? name : d.Manufacturer + " " + name;
    }

    private static string NameWithoutMaker(Device d)
    {
        var name = (d.Name ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(d.Manufacturer) && name.StartsWith(d.Manufacturer, StringComparison.OrdinalIgnoreCase))
            name = name[d.Manufacturer.Length..].Trim();
        return name.Length == 0 ? d.Name ?? "" : name;
    }

    /// <summary>Suchwörter in kompakter Schreibweise (klein, ohne Umlaute und Satzzeichen).</summary>
    public static List<string> Tokens(string text) =>
        Regex.Split(text ?? "", @"[^\p{L}\p{Nd}]+").Select(Compact).Where(t => t.Length >= 2 || t.Any(char.IsDigit)).Distinct().ToList();

    public static bool Matches(string title, List<string> tokens)
    {
        if (tokens.Count == 0 || string.IsNullOrWhiteSpace(title)) return false;
        var hay = Compact(title);
        return tokens.All(t => hay.Contains(t));
    }

    public static string Compact(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in (s ?? "").ToLowerInvariant())
        {
            switch (ch)
            {
                case 'ä': sb.Append("ae"); break;
                case 'ö': sb.Append("oe"); break;
                case 'ü': sb.Append("ue"); break;
                case 'ß': sb.Append("ss"); break;
                default: if (char.IsLetterOrDigit(ch)) sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }

    /// <summary>„1.600 € VB“ → 1600; „VB“ oder „Zu verschenken“ → null.</summary>
    public static double? ParseEuro(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var m = Regex.Match(text, @"(\d{1,3}(?:\.\d{3})+|\d+)(?:,(\d{1,2}))?\s*€");
        if (!m.Success) return null;
        var v = double.Parse(m.Groups[1].Value.Replace(".", ""), CultureInfo.InvariantCulture);
        if (m.Groups[2].Success) v += double.Parse("0." + m.Groups[2].Value, CultureInfo.InvariantCulture);
        return v;
    }

    private static double? Median(List<double> v)
    {
        if (v.Count == 0) return null;
        v.Sort();
        return v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2;
    }

    private static string Group(string s, string pattern)
    {
        var m = Regex.Match(s, pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : null;
    }

    private static string Text(string html) =>
        html == null ? "" : Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")), @"\s+", " ").Trim();

    // ------------------------------------------------------------ Auswertung

    /// <summary>Offene Alarme auf Wünschen (ohne ausgeblendete Angebote).</summary>
    public static int AlarmCount()
    {
        var wishes = App.Db.GetDevices().Where(d => d.IsWishlist).Select(d => d.Id).ToHashSet();
        return App.Db.GetOffers().Count(o => o.HasAlarm && wishes.Contains(o.DeviceId));
    }

    public class Summary
    {
        public PriceOffer BestShop { get; set; }
        public PriceOffer BestKa { get; set; }
        public int KaCount { get; set; }
        public int Alarms { get; set; }
        public string TopAlarm { get; set; } = "";
    }

    /// <summary>Kurzfassung je Wunsch für die Wishlist.</summary>
    public static Dictionary<long, Summary> Summaries()
    {
        var dict = new Dictionary<long, Summary>();
        foreach (var g in App.Db.GetOffers().Where(o => !o.Hidden).GroupBy(o => o.DeviceId))
        {
            var shops = g.Where(o => !o.IsKleinanzeigen && o.Price.HasValue).OrderBy(o => o.Price).ToList();
            var kas = g.Where(o => o.IsKleinanzeigen && o.Price.HasValue).OrderBy(o => o.Price).ToList();
            var alarms = g.Where(o => o.HasAlarm).ToList();
            dict[g.Key] = new Summary
            {
                BestShop = shops.FirstOrDefault(), BestKa = kas.FirstOrDefault(), KaCount = kas.Count, Alarms = alarms.Count,
                TopAlarm = alarms.OrderByDescending(o => PriceOffer.AlarmRank(o.Alarm)).Select(o => o.Alarm).FirstOrDefault() ?? ""
            };
        }
        return dict;
    }

    public static string AlarmLabel(string a) => a switch
    {
        PriceOffer.AlarmTarget => Loc.T("Unter Zielpreis"),
        PriceOffer.AlarmDrop => Loc.T("Preis gesunken"),
        PriceOffer.AlarmNew => Loc.T("Neu"),
        _ => ""
    };
}
