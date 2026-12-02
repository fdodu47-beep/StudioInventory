using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows.Media.Imaging;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>
/// WebView (ab 1.34.0): nur lesende Ansicht des Inventars fürs Handy.
/// Schreibt eine statische Webseite (index.html, data.js, Vorschaubilder, PWA-Dateien) in den Ordner
/// „WebView“ im Projektordner (neben „Data“). Die Einbindung in einen Webserver übernimmt der Benutzer.
/// Welche Bereiche und Angaben erscheinen, wird in den Einstellungen festgelegt; Lizenzschlüssel,
/// Konto-E-Mails, Zugangsdaten und Dateien werden nie exportiert.
/// </summary>
public static class WebViewExporter
{
    public const string FolderName = "WebView";

    /// <summary>Bereiche (Reiter) der Webseite. „Geräte“ ist immer dabei.</summary>
    public static readonly (string Key, string Label, bool Default)[] Sections =
    {
        ("wishlist", "Wishlist", true),
        ("sold", "Verkaufte Geräte", false),
        ("software", "Software", true),
        ("cables", "Kabel", true),
        ("racks", "Racks & Strom", true),
    };

    /// <summary>Angaben zu Geräten. Name, Hersteller, Kategorie und Status sind immer dabei.</summary>
    public static readonly (string Key, string Label, bool Default)[] Fields =
    {
        ("images", "Bilder", true),
        ("invid", "Inventarnummer", true),
        ("description", "Beschreibung", true),
        ("specs", "Technische Daten", true),
        ("place", "Standort (Rack, Höheneinheit, Case)", true),
        ("power", "Stromanschluss", true),
        ("connections", "Anschlüsse (Studio-Plan)", true),
        ("links", "Links (Hersteller, Handbuch online)", true),
        ("serial", "Seriennummer", false),
        ("purchase", "Kaufdatum und Händler", false),
        ("warranty", "Garantie bis", false),
        ("price", "Kaufpreis bzw. Wunschpreis", false),
        ("market", "Marktwert", false),
        ("asking", "Angebotspreis (Verkauf)", false),
        ("notes", "Notizen", false),
        ("loan", "Verleih (an wen, seit wann)", false),
    };

    // ------------------------------------------------------------ Einstellungen (in der Datenbank, für alle Rechner gleich)

    public static bool AutoExport
    {
        get => App.Db.GetMeta("webview_auto") != "0";
        set => App.Db.SetMeta("webview_auto", value ? "1" : "0");
    }

    public static string Title
    {
        get { var t = App.Db.GetMeta("webview_title"); return string.IsNullOrWhiteSpace(t) ? "FU Studio Inventar" : t; }
        set => App.Db.SetMeta("webview_title", (value ?? "").Trim());
    }

    public static string LastExport
    {
        get => App.Db.GetMeta("webview_last") ?? "";
        private set => App.Db.SetMeta("webview_last", value);
    }

    private static HashSet<string> Enabled()
    {
        var raw = App.Db.GetMeta("webview_items");
        if (raw == null)
            return Sections.Where(s => s.Default).Select(s => s.Key)
                .Concat(Fields.Where(f => f.Default).Select(f => f.Key)).ToHashSet();
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
    }

    public static bool IsOn(string key) => Enabled().Contains(key);

    public static void SetOn(string key, bool on)
    {
        var set = Enabled();
        if (on) set.Add(key); else set.Remove(key);
        App.Db.SetMeta("webview_items", string.Join(",", set.OrderBy(x => x)));
    }

    /// <summary>Projektordner (Ordner über dem Datenordner).</summary>
    private static string ProjectDir
    {
        get
        {
            var data = App.Db.DataDir.TrimEnd('\\', '/');
            return Directory.GetParent(data)?.FullName ?? data;
        }
    }

    /// <summary>Standard: Ordner „WebView“ im Projektordner.</summary>
    public static string DefaultFolder => Path.Combine(ProjectDir, FolderName);

    /// <summary>Gewählter Ausgabeordner (in der Datenbank; innerhalb des Projektordners relativ gespeichert,
    /// damit er auf allen Rechnern passt) oder der Standard.</summary>
    public static string Folder
    {
        get
        {
            var f = App.Db.GetMeta("webview_folder");
            if (string.IsNullOrWhiteSpace(f)) return DefaultFolder;
            return Path.IsPathRooted(f) ? f : Path.GetFullPath(Path.Combine(ProjectDir, f));
        }
    }

    public static bool IsCustomFolder => !string.IsNullOrWhiteSpace(App.Db.GetMeta("webview_folder"));

    /// <summary>Ausgabeordner setzen; null oder der Standardordner stellt den Standard wieder her.</summary>
    public static void SetFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || string.Equals(Path.GetFullPath(path).TrimEnd('\\'), DefaultFolder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            App.Db.SetMeta("webview_folder", "");
            return;
        }
        var full = Path.GetFullPath(path).TrimEnd('\\');
        var root = ProjectDir.TrimEnd('\\') + "\\";
        App.Db.SetMeta("webview_folder", full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full[root.Length..] : full);
    }

    public static string IndexFile => Path.Combine(Folder, "index.html");

    // ------------------------------------------------------------ Export

    /// <summary>Webseite schreiben. Gibt die Zahl der exportierten Geräte zurück.</summary>
    public static int Export()
    {
        var n = ExportTo(Folder);
        LastExport = Fmt.DateAndTime(DateTime.Now);
        return n;
    }

    /// <summary>Webseite in einen beliebigen Ordner schreiben (WebView-Ordner oder Zwischenordner der
    /// Handy-Kopie, ab 1.38.0). Gibt die Zahl der exportierten Geräte zurück.</summary>
    public static int ExportTo(string dir)
    {
        var on = Enabled();
        bool F(string k) => on.Contains(k);
        var imgDir = Path.Combine(dir, "img");
        Directory.CreateDirectory(imgDir);

        var all = App.Db.GetDevices();
        var graph = new StudioGraph(all, App.Db.GetPorts(), App.Db.GetCables());
        var racks = App.Db.GetRacks();
        var strips = App.Db.GetPowerStrips();
        var rackById = racks.ToDictionary(r => r.Id);
        var stripById = strips.ToDictionary(s => s.Id);

        var shown = all.Where(d =>
                d.Status == Catalog.StatusWishlist ? F("wishlist") :
                d.Status == Catalog.StatusSold ? F("sold") : true)
            .OrderBy(d => d.Manufacturer, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var keepImages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var devices = new List<Dictionary<string, object>>();
        foreach (var d in shown)
        {
            var o = new Dictionary<string, object>
            {
                ["id"] = d.Id,
                ["name"] = d.Name,
                ["maker"] = d.Manufacturer,
                ["cat"] = Loc.T(d.Category ?? ""),
                ["status"] = Loc.T(d.Status ?? ""),
                ["st"] = StatusClass(d.Status),
                ["fav"] = d.IsFavorite,
            };
            if (F("invid") && !string.IsNullOrWhiteSpace(d.InventoryId)) o["inv"] = d.InventoryId;
            if (F("description") && !string.IsNullOrWhiteSpace(d.Description)) o["desc"] = d.Description;
            if (F("notes") && !string.IsNullOrWhiteSpace(d.Notes)) o["notes"] = d.Notes;
            if (F("serial") && !string.IsNullOrWhiteSpace(d.SerialNumber)) o["serial"] = d.SerialNumber;
            if (F("purchase"))
            {
                if (!string.IsNullOrWhiteSpace(d.PurchaseDate)) o["bought"] = d.PurchaseDate;
                if (!string.IsNullOrWhiteSpace(d.Dealer)) o["dealer"] = d.Dealer;
            }
            if (F("warranty") && !string.IsNullOrWhiteSpace(d.WarrantyUntil)) o["warranty"] = d.WarrantyUntil;
            if (F("price") && d.Price.HasValue) o["price"] = Fmt.Price(d.Price);
            if (F("market") && d.MarketValue.HasValue) o["market"] = Fmt.Price(d.MarketValue);
            if (F("asking") && d.ForSale && d.AskingPrice.HasValue) o["asking"] = Fmt.Price(d.AskingPrice);
            if (d.Status == Catalog.StatusSold && !string.IsNullOrWhiteSpace(d.SoldDate)) o["sold"] = d.SoldDate;
            if (F("loan") && d.IsLent && !string.IsNullOrEmpty(d.LoanText)) o["loan"] = d.LoanText;

            if (F("place"))
            {
                var place = new List<string>();
                if (d.Rack19Id is long rid && rackById.TryGetValue(rid, out var rk))
                    place.Add(d.Rack19Unit is int u
                        ? (d.Rack19Height > 1 ? Loc.F("{0} · HE {1}–{2}", rk.Name, u, u + d.Rack19Height - 1) : Loc.F("{0} · HE {1}", rk.Name, u))
                        : rk.Name);
                if (d.Category == Catalog.EurorackCategory && !string.IsNullOrWhiteSpace(d.CaseName))
                    place.Add(d.Hp.HasValue ? Loc.F("{0} · {1} TE", d.CaseName, d.Hp) : d.CaseName);
                if (place.Count > 0) o["place"] = string.Join(", ", place);
            }
            if (F("power") && d.PowerStripId is long sid && stripById.TryGetValue(sid, out var strip))
                o["power"] = d.PowerSocket is int sock ? Loc.F("{0} · Dose {1}", strip.Name, sock) : strip.Name;

            if (F("connections"))
            {
                var conn = new List<string>();
                foreach (var p in graph.PortsOf(d.Id).OrderBy(p => p.Kind).ThenBy(p => p.Number))
                {
                    var peer = graph.Peer(p);
                    if (peer == null) continue;
                    conn.Add($"{graph.PortLabel(p)} {(PortKinds.IsOut(p.Kind) ? "→" : "←")} {graph.FullLabel(peer)}");
                }
                if (conn.Count > 0) o["conn"] = conn;
            }

            if (F("specs") || F("links"))
            {
                var det = App.Db.GetDetails(d.Id);
                if (F("specs"))
                {
                    var specs = det.Specs.Where(s => !string.IsNullOrWhiteSpace(s.Key) && !string.IsNullOrWhiteSpace(s.Value))
                        .Select(s => new[] { s.Key, s.Value }).ToList();
                    if (specs.Count > 0) o["specs"] = specs;
                }
                if (F("links"))
                {
                    var links = det.Links.Where(l => IsWebUrl(l.Url))
                        .Select(l => new[] { string.IsNullOrWhiteSpace(l.Title) ? HostOf(l.Url) : l.Title, l.Url }).ToList();
                    if (links.Count > 0) o["links"] = links;
                }
            }

            if (F("images") && !string.IsNullOrEmpty(d.PrimaryImage) && File.Exists(d.PrimaryImage))
            {
                var name = d.Id.ToString(CultureInfo.InvariantCulture) + ".jpg";
                if (Thumb(d.PrimaryImage, Path.Combine(imgDir, name), 640))
                {
                    o["img"] = "img/" + name;
                    keepImages.Add(name);
                }
            }
            devices.Add(o);
        }

        // Vorschaubilder entfernter Geräte löschen
        foreach (var f in Directory.GetFiles(imgDir))
            if (!keepImages.Contains(Path.GetFileName(f)))
                try { File.Delete(f); } catch { }

        var root = new Dictionary<string, object>
        {
            ["title"] = Title,
            ["generated"] = Fmt.DateAndTime(DateTime.Now),
            ["lang"] = Loc.Current,
            ["sections"] = Sections.Where(s => F(s.Key)).Select(s => s.Key).ToList(),
            ["ui"] = UiTexts(),
            ["devices"] = devices,
        };

        if (F("software"))
            root["software"] = App.Db.GetSoftware()
                .Where(s => F("sold") || s.Status != "Verkauft")
                .OrderBy(s => s.Manufacturer, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(s => new Dictionary<string, object>
                {
                    ["name"] = s.Name,
                    ["maker"] = s.Manufacturer,
                    ["type"] = Loc.T(s.Type ?? ""),
                    ["cat"] = s.Category,
                    ["format"] = s.Format,
                    ["version"] = s.Version,
                    ["status"] = Loc.T(s.Status ?? ""),
                    ["on"] = string.IsNullOrWhiteSpace(s.InstalledOn) ? "" : s.InstalledOn.Replace(",", ", "),
                }).ToList();

        if (F("cables"))
            root["cables"] = App.Db.GetCableTypes()
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(c => new Dictionary<string, object>
                {
                    ["name"] = c.Name,
                    ["plugs"] = string.IsNullOrWhiteSpace(c.PlugB) || c.PlugB == c.PlugA ? Loc.T(c.PlugA ?? "") : $"{Loc.T(c.PlugA ?? "")} – {Loc.T(c.PlugB)}",
                    ["len"] = c.Length.HasValue ? Fmt.Number(c.Length.Value, "0.##") + " m" : "",
                    ["qty"] = c.Quantity,
                    ["color"] = c.Color,
                    ["loc"] = c.Location,
                }).ToList();

        if (F("racks"))
        {
            var list = new List<Dictionary<string, object>>();
            foreach (var r in racks)
            {
                var items = all.Where(d => d.Rack19Id == r.Id && d.Rack19Unit.HasValue && d.Status != Catalog.StatusSold)
                    .Select(d => new Dictionary<string, object> { ["u"] = d.Rack19Unit, ["h"] = Math.Max(1, d.Rack19Height), ["name"] = d.Name, ["id"] = d.Id })
                    .Concat(strips.Where(s => s.RackId == r.Id && s.RackUnit.HasValue)
                        .Select(s => new Dictionary<string, object> { ["u"] = s.RackUnit, ["h"] = 1, ["name"] = s.Name, ["strip"] = true }))
                    .OrderBy(x => (int)x["u"]).ToList();
                list.Add(new Dictionary<string, object> { ["name"] = r.Name, ["units"] = r.Units, ["items"] = items });
            }
            root["racks"] = list;
            root["strips"] = strips.Select(s => new Dictionary<string, object>
            {
                ["name"] = s.Name,
                ["where"] = s.RackId is long rid && rackById.TryGetValue(rid, out var rk) ? (s.RackUnit is int u ? Loc.F("{0} · HE {1}", rk.Name, u) : rk.Name) : "",
                ["sockets"] = Enumerable.Range(1, Math.Max(1, s.Sockets)).Select(n =>
                    all.FirstOrDefault(d => d.PowerStripId == s.Id && d.PowerSocket == n && d.Status != Catalog.StatusSold)?.Name ?? "").ToList(),
            }).ToList();
        }

        var json = JsonSerializer.Serialize(root, new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });
        WriteAtomic(Path.Combine(dir, "data.js"), "window.FUSI = " + json + ";\n");

        foreach (var file in new[] { "index.html", "sw.js", "icon.png" })
            CopyResource("FUStudioInventar.WebView." + file, Path.Combine(dir, file));
        var manifest = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["name"] = Title,
            ["short_name"] = Title.Length > 14 ? Loc.T("Inventar") : Title,
            ["start_url"] = "./index.html",
            ["scope"] = "./",
            ["display"] = "standalone",
            ["background_color"] = "#f4f5f7",
            ["theme_color"] = "#1f2a37",
            ["icons"] = new[] { new Dictionary<string, string> { ["src"] = "icon.png", ["sizes"] = "256x256", ["type"] = "image/png" } },
        }, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true });
        WriteAtomic(Path.Combine(dir, "manifest.webmanifest"), manifest);
        return devices.Count;
    }

    /// <summary>Beim Beenden aktualisieren (Fehler werden ignoriert).</summary>
    public static void OnExit()
    {
        try { if (AutoExport) Export(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("WebView: " + ex.Message); }
    }

    private static string StatusClass(string status) => status switch
    {
        Catalog.StatusInventory => "inv",
        Catalog.StatusWishlist => "wish",
        Catalog.StatusSold => "sold",
        "Verliehen" => "lent",
        "In Reparatur" => "repair",
        _ => "other"
    };

    private static bool IsWebUrl(string u) =>
        !string.IsNullOrWhiteSpace(u) && (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

    private static string HostOf(string u)
    {
        try { return new Uri(u).Host.Replace("www.", ""); } catch { return u; }
    }

    /// <summary>Texte der Webseite in der Sprache der App.</summary>
    private static Dictionary<string, string> UiTexts() => new()
    {
        ["devices"] = Loc.T("Geräte"),
        ["wishlist"] = Loc.T("Wishlist"),
        ["software"] = Loc.T("Software"),
        ["cables"] = Loc.T("Kabel"),
        ["racks"] = Loc.T("Racks"),
        ["search"] = Loc.T("Hab ich das schon? Suchen …"),
        ["all"] = Loc.T("Alle"),
        ["back"] = Loc.T("Zurück"),
        ["have"] = Loc.T("Hast du schon"),
        ["wished"] = Loc.T("Steht auf der Wishlist"),
        ["notfound"] = Loc.T("Nicht im Inventar"),
        ["hits"] = Loc.T("Treffer"),
        ["empty"] = Loc.T("Keine Einträge"),
        ["stand"] = Loc.T("Stand vom"),
        ["inv"] = Loc.T("Inventarnummer"),
        ["serial"] = Loc.T("Seriennummer"),
        ["bought"] = Loc.T("Gekauft"),
        ["dealer"] = Loc.T("Händler"),
        ["warranty"] = Loc.T("Garantie bis"),
        ["price"] = Loc.T("Preis"),
        ["market"] = Loc.T("Marktwert"),
        ["asking"] = Loc.T("Angebotspreis"),
        ["soldon"] = Loc.T("Verkauft am"),
        ["loan"] = Loc.T("Verliehen"),
        ["place"] = Loc.T("Standort"),
        ["power"] = Loc.T("Strom"),
        ["conn"] = Loc.T("Anschlüsse"),
        ["specs"] = Loc.T("Technische Daten"),
        ["links"] = Loc.T("Links"),
        ["desc"] = Loc.T("Beschreibung"),
        ["notes"] = Loc.T("Notizen"),
        ["version"] = Loc.T("Version"),
        ["installed"] = Loc.T("Installiert auf"),
        ["qty"] = Loc.T("Anzahl"),
        ["color"] = Loc.T("Farbe"),
        ["location"] = Loc.T("Lagerort"),
        ["strips"] = Loc.T("Steckdosenleisten"),
        ["unit"] = Loc.T("HE"),
        ["socket"] = Loc.T("Dose"),
        ["free"] = Loc.T("frei"),
        ["offline"] = Loc.T("Offline – letzter gespeicherter Stand"),
    };

    // ------------------------------------------------------------ Dateien

    private static void WriteAtomic(string path, string text)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, text, new UTF8Encoding(false));
        File.Move(tmp, path, true);
    }

    private static void CopyResource(string name, string target)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (s == null) return;
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        var bytes = ms.ToArray();
        try
        {
            if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes)) return;
        }
        catch { }
        File.WriteAllBytes(target, bytes);
    }

    /// <summary>Vorschaubild als JPEG; wird nur neu erzeugt, wenn das Originalbild neuer ist.</summary>
    private static bool Thumb(string src, string dst, int width)
    {
        try
        {
            if (File.Exists(dst) && File.GetLastWriteTimeUtc(dst) >= File.GetLastWriteTimeUtc(src)) return true;
            BitmapSource bmp;
            using (var fs = File.OpenRead(src))
            {
                var probe = BitmapFrame.Create(fs, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                int w = probe.PixelWidth;
                fs.Position = 0;
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bi.StreamSource = fs;
                if (w > width) bi.DecodePixelWidth = width;
                bi.EndInit();
                bi.Freeze();
                bmp = bi;
            }
            var enc = new JpegBitmapEncoder { QualityLevel = 80 };
            enc.Frames.Add(BitmapFrame.Create(bmp));
            var tmp = dst + ".tmp";
            using (var o = File.Create(tmp)) enc.Save(o);
            File.Move(tmp, dst, true);
            return true;
        }
        catch { return false; }
    }
}
