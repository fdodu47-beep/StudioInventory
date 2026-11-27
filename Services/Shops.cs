using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FUStudioInventar.Services;

/// <summary>Ein Online-Shop, aus dessen Produktseiten neue Geräte übernommen werden können.</summary>
public class Shop
{
    public string Name { get; set; } = "";
    /// <summary>Domain(s), kommagetrennt, z. B. „thomann.de, thomann.at, thomannmusic.com“.</summary>
    public string Domain { get; set; } = "";
    /// <summary>Optionale Suchadresse mit {q} für den Suchbegriff; leer = Google-Suche auf der Domain.</summary>
    public string SearchUrl { get; set; } = "";
    public bool Favorite { get; set; }
    /// <summary>Produktlink, mit dem der Abruf zuletzt getestet wurde.</summary>
    public string TestUrl { get; set; } = "";
    public bool? TestOk { get; set; }
    public string TestedAt { get; set; } = "";
    public string TestSummary { get; set; } = "";

    public IEnumerable<string> Domains =>
        Domain.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(d => d.Trim().ToLowerInvariant().TrimStart('.'));

    public string FirstDomain => Domains.FirstOrDefault() ?? "";
    public override string ToString() => Name;
}

/// <summary>Shop-Liste (in der Datenbank, damit sie auf allen Rechnern gleich ist).</summary>
public static class Shops
{
    private const string MetaKey = "shops";
    private static List<Shop> _cache;

    public static List<Shop> Defaults() => new()
    {
        new Shop { Name = "Thomann", Domain = "thomann.de, thomann.at, thomann.ch, thomannmusic.com, thomann.co.uk", SearchUrl = "https://www.thomann.de/de/search_dir.html?sw={q}", Favorite = true },
        new Shop { Name = "Music Store", Domain = "musicstore.de, musicstore.com", Favorite = true },
    };

    public static List<Shop> All()
    {
        if (_cache != null) return _cache;
        try
        {
            var json = App.Db.GetMeta(MetaKey);
            if (!string.IsNullOrWhiteSpace(json))
                _cache = JsonSerializer.Deserialize<List<Shop>>(json) ?? Defaults();
        }
        catch { }
        return _cache ??= Defaults();
    }

    public static void Save(List<Shop> list)
    {
        _cache = list;
        App.Db.SetMeta(MetaKey, JsonSerializer.Serialize(list));
    }

    public static IEnumerable<Shop> Favorites => All().Where(s => s.Favorite);

    public static string Host(string url) =>
        Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http")
            ? u.Host.ToLowerInvariant() : null;

    /// <summary>Eingetragener Shop zu einem Link (null = kein bekannter Shop).</summary>
    public static Shop ForUrl(string url)
    {
        var host = Host(url);
        if (host == null) return null;
        return All().FirstOrDefault(s => s.Domains.Any(d => host == d || host.EndsWith("." + d)));
    }

    public static bool IsShopUrl(string url) => ForUrl(url) != null;

    public static bool IsWebUrl(string url) => Host(url) != null;

    /// <summary>Suchlink für einen Begriff (eigene Suchadresse oder Google-Suche auf der Domain).</summary>
    public static string SearchLink(Shop s, string query)
    {
        var q = Uri.EscapeDataString((query ?? "").Trim());
        if (!string.IsNullOrWhiteSpace(s.SearchUrl) && s.SearchUrl.Contains("{q}")) return s.SearchUrl.Replace("{q}", q);
        return $"https://www.google.com/search?q=site%3A{Uri.EscapeDataString(s.FirstDomain)}+{q}";
    }

    /// <summary>„www.musicstore.de“ → „Musicstore“.</summary>
    public static string GuessName(string host)
    {
        if (string.IsNullOrEmpty(host)) return "";
        var parts = host.Split('.').Where(p => p != "www" && p != "shop").ToList();
        var core = parts.Count >= 2 ? parts[^2] : parts.FirstOrDefault() ?? host;
        return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(core.Replace('-', ' '));
    }

    /// <summary>Domain ohne „www.“ – z. B. für ein neues Shop-Feld.</summary>
    public static string BareDomain(string host) => Regex.Replace(host ?? "", @"^www\d?\.", "");

    /// <summary>Shop-Link aus der Zwischenablage (nur eingetragene Shops, sonst leer).</summary>
    public static string ClipboardUrl()
    {
        try
        {
            if (System.Windows.Clipboard.ContainsText())
            {
                var t = System.Windows.Clipboard.GetText().Trim();
                if (IsShopUrl(t)) return t;
            }
        }
        catch { /* Zwischenablage belegt */ }
        return "";
    }
}
