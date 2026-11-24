using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FUStudioInventar.Models;
using UglyToad.PdfPig;

namespace FUStudioInventar.Services;

/// <summary>Eine Position einer Rechnung.</summary>
public class InvoiceItem
{
    public string Position { get; set; } = "";
    public string ArticleNumber { get; set; } = "";
    public int Quantity { get; set; } = 1;
    /// <summary>Einzelpreis brutto (EUR); 0 bei Bundle-Bestandteilen.</summary>
    public double UnitPrice { get; set; }
    /// <summary>Kurzname, z. B. „Behringer FX 2000“.</summary>
    public string Name { get; set; } = "";
    /// <summary>Vollständiger Positionstext.</summary>
    public string Text { get; set; } = "";
    public bool IsBundle { get; set; }
    public InvoiceItem Bundle { get; set; }
    public bool IsBStock { get; set; }
}

/// <summary>Eine erkannte Rechnung (eine PDF-Datei kann bei Amazon mehrere enthalten).</summary>
public class ParsedInvoice
{
    public string FilePath { get; set; } = "";
    /// <summary>Thomann, Amazon, Gear4music oder leer (unbekannt).</summary>
    public string Vendor { get; set; } = "";
    /// <summary>Händler für das Gerät, z. B. „Amazon (Marketplace: …)“.</summary>
    public string Dealer { get; set; } = "";
    public string Number { get; set; } = "";
    /// <summary>Rechnungsdatum yyyy-MM-dd oder leer.</summary>
    public string Date { get; set; } = "";
    public List<InvoiceItem> Items { get; } = new();

    /// <summary>Thomann gewährt 3 Jahre Garantie, sonst gilt die gesetzliche Gewährleistung (2 Jahre).</summary>
    public int WarrantyMonths => Vendor == "Thomann" ? 36 : 24;

    public string DisplayDate => DateTime.TryParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
        ? d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : "";

    public string Title => $"Rechnung {(Vendor.Length > 0 ? Vendor + " " : "")}{Number}{(DisplayDate.Length > 0 ? " vom " + DisplayDate : "")}".Trim();
}

/// <summary>Liest Rechnungs-PDFs (Textebene) und zerlegt sie in Kopf und Positionen.</summary>
public static class InvoiceParser
{
    // ------------------------------------------------------------ PDF-Text

    /// <summary>Text als Zeilen – Wörter gleicher Grundlinie werden zusammengefasst, größere Lücken als „   “.</summary>
    public static List<string> ExtractLines(string path)
    {
        var result = new List<string>();
        using var doc = PdfDocument.Open(path);
        foreach (var page in doc.GetPages())
        {
            var words = page.GetWords().Where(w => !string.IsNullOrWhiteSpace(w.Text))
                .OrderByDescending(w => w.BoundingBox.Bottom).ToList();
            var rows = new List<(double Y, List<UglyToad.PdfPig.Content.Word> Words)>();
            foreach (var w in words)
            {
                if (rows.Count > 0 && Math.Abs(rows[^1].Y - w.BoundingBox.Bottom) <= 2.5) rows[^1].Words.Add(w);
                else rows.Add((w.BoundingBox.Bottom, new List<UglyToad.PdfPig.Content.Word> { w }));
            }
            foreach (var row in rows)
            {
                var sb = new StringBuilder();
                double? right = null;
                foreach (var w in row.Words.OrderBy(x => x.BoundingBox.Left))
                {
                    if (right.HasValue) sb.Append(w.BoundingBox.Left - right.Value > 6 ? "   " : " ");
                    sb.Append(w.Text);
                    right = w.BoundingBox.Right;
                }
                result.Add(sb.ToString());
            }
            result.Add("\f");
        }
        return result;
    }

    public static List<ParsedInvoice> Parse(string path)
    {
        var lines = ExtractLines(path);
        var all = string.Join("\n", lines);
        List<ParsedInvoice> list;
        if (all.Contains("Thomann GmbH")) list = ParseThomann(lines);
        else if (all.Contains("amazon", StringComparison.OrdinalIgnoreCase) && all.Contains("Rechnungsnummer")) list = ParseAmazon(lines);
        else if (all.Contains("Gear4music", StringComparison.OrdinalIgnoreCase)) list = ParseGear4music(lines);
        else list = ParseGeneric(all);
        foreach (var inv in list) inv.FilePath = path;
        if (list.Count == 0) list.Add(new ParsedInvoice { FilePath = path });
        return list;
    }

    // ------------------------------------------------------------ Hilfen

    private static readonly Dictionary<string, int> Months = new(StringComparer.OrdinalIgnoreCase)
    {
        ["januar"] = 1, ["februar"] = 2, ["märz"] = 3, ["maerz"] = 3, ["april"] = 4, ["mai"] = 5, ["juni"] = 6, ["juli"] = 7,
        ["august"] = 8, ["september"] = 9, ["oktober"] = 10, ["november"] = 11, ["dezember"] = 12,
        ["january"] = 1, ["february"] = 2, ["march"] = 3, ["may"] = 5, ["june"] = 6, ["july"] = 7, ["october"] = 10, ["december"] = 12
    };

    private static string Iso(int y, int m, int d)
    {
        try { return new DateTime(y, m, d).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        catch { return ""; }
    }

    /// <summary>Erstes Datum im Text: 23.06.2026, 15/10/2026 oder „24 Juni 2026“.</summary>
    public static string FindDate(string s)
    {
        var m = Regex.Match(s, @"(\d{1,2})\.(\d{1,2})\.(\d{4})");
        if (m.Success) return Iso(int.Parse(m.Groups[3].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value));
        m = Regex.Match(s, @"(\d{1,2})/(\d{1,2})/(\d{4})");
        if (m.Success) return Iso(int.Parse(m.Groups[3].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value));
        m = Regex.Match(s, @"(\d{1,2})\.?\s+([A-Za-zÄäÖöÜü]+)\s+(\d{4})");
        if (m.Success && Months.TryGetValue(m.Groups[2].Value, out var mon))
            return Iso(int.Parse(m.Groups[3].Value), mon, int.Parse(m.Groups[1].Value));
        return "";
    }

    /// <summary>„1.234,56“ / „49,00 €“ / „77.00“ → double.</summary>
    private static double Num(string s)
    {
        s = s.Replace("€", "").Replace("EUR", "").Trim();
        if (s.Contains(',')) s = s.Replace(".", "").Replace(",", ".");
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }

    private static string Squash(string s) => Regex.Replace(s.Trim(), @"\s{2,}", " ");

    // ------------------------------------------------------------ Thomann

    private static readonly Regex ThomannPos = new(@"^(\d{3})\.(\d{2})\s+(\S+)\s+(\d+)\s+\S+\s+(-?[\d\.]+,\d{2})\s*EUR\s+(-?[\d\.]+,\d{2})\s*EUR");
    private static readonly Regex ThomannStop = new(@"^(Summe|Gesamt|Netto|MwSt|Versand|Zwischensumme|Rechnungsbetrag|Endbetrag|Übertrag|Thomann GmbH|PosNr)");

    private static List<ParsedInvoice> ParseThomann(List<string> lines)
    {
        var inv = new ParsedInvoice { Vendor = "Thomann", Dealer = "Thomann" };
        InvoiceItem cur = null, parent = null;
        foreach (var raw in lines)
        {
            var s = raw.Trim();
            if (inv.Number.Length == 0)
            {
                var mn = Regex.Match(s, @"Rechnungs-Nr\.:\s*(\d+)");
                if (mn.Success) inv.Number = mn.Groups[1].Value;
            }
            if (inv.Date.Length == 0)
            {
                var md = Regex.Match(s, @"^Datum:\s*(\d{2}\.\d{2}\.\d{4})");
                if (md.Success) inv.Date = FindDate(md.Groups[1].Value);
            }
            var m = ThomannPos.Match(s);
            if (m.Success)
            {
                cur = new InvoiceItem
                {
                    Position = m.Groups[1].Value + "." + m.Groups[2].Value,
                    ArticleNumber = m.Groups[3].Value,
                    Quantity = int.Parse(m.Groups[4].Value),
                    UnitPrice = Num(m.Groups[5].Value)
                };
                if (m.Groups[2].Value == "00") parent = cur;
                else if (parent != null) { cur.Bundle = parent; parent.IsBundle = true; }
                inv.Items.Add(cur);
                continue;
            }
            if (cur == null) continue;
            if (s.Length == 0 || s == "\f" || ThomannStop.IsMatch(s)) { cur = null; continue; }
            cur.Text += (cur.Text.Length > 0 ? " " : "") + Squash(s);
        }
        foreach (var it in inv.Items)
        {
            var t = it.Text;
            if (t.StartsWith("B-Stock", StringComparison.OrdinalIgnoreCase))
            {
                it.IsBStock = true;
                t = Regex.Replace(t, @"^B-Stock[,;:]?\s*", "", RegexOptions.IgnoreCase);
            }
            it.Name = ShortName(t);
        }
        return inv.Number.Length > 0 || inv.Items.Count > 0 ? new List<ParsedInvoice> { inv } : new List<ParsedInvoice>();
    }

    /// <summary>Thomann-Texte: „Name; Merkmal; …“ oder „Name, Merkmal, …“ – der erste Teil ist der Produktname.</summary>
    private static string ShortName(string t)
    {
        var head = t.Split(';')[0];
        var i = Regex.Match(head, @",\s").Index;
        if (i > 0) head = head[..i];
        head = head.Trim().TrimEnd(':').Trim();
        return head.Length > 90 ? head[..90].Trim() + " …" : head;
    }

    // ------------------------------------------------------------ Amazon

    private static readonly Regex AmazonPos = new(@"^(.+?)\s+(\d+)\s+(-?[\d\.]*\d,\d{2})\s*€\s+\d+\s*%\s+(-?[\d\.]*\d,\d{2})\s*€\s+(-?[\d\.]*\d,\d{2})\s*€$");
    private static readonly Regex AmazonStop = new(@"^(Versandkosten|Aktionsrabatt|Gesamtpreis|Zwischensumme|Geschenk|Finanziert|Zahlbetrag|Rabatt)");

    private static List<ParsedInvoice> ParseAmazon(List<string> lines)
    {
        var res = new List<ParsedInvoice>();
        ParsedInvoice inv = null;
        InvoiceItem cur = null;
        foreach (var raw in lines)
        {
            var s = raw.Trim();
            var ms = Regex.Match(s, @"^Verkauft von\s+(.+)$");
            if (ms.Success && (inv == null || inv.Number.Length > 0))
            {
                var seller = ms.Groups[1].Value.Trim();
                inv = new ParsedInvoice
                {
                    Vendor = "Amazon",
                    Dealer = seller.StartsWith("Amazon", StringComparison.OrdinalIgnoreCase) ? "Amazon" : $"Amazon (Marketplace: {seller})"
                };
                res.Add(inv);
                cur = null;
                continue;
            }
            if (inv == null) continue;
            var mn = Regex.Match(s, @"Rechnungsnummer\s+([A-Z0-9]{8,})");
            if (mn.Success && inv.Number.Length == 0) inv.Number = mn.Groups[1].Value;
            var md = Regex.Match(s, @"Lieferdatum\s+(.+)$");
            if (md.Success && inv.Date.Length == 0) inv.Date = FindDate(md.Groups[1].Value);

            var m = AmazonPos.Match(s);
            if (m.Success && !AmazonStop.IsMatch(m.Groups[1].Value))
            {
                cur = new InvoiceItem { Quantity = int.Parse(m.Groups[2].Value), UnitPrice = Num(m.Groups[4].Value), Text = m.Groups[1].Value.Trim() };
                inv.Items.Add(cur);
                continue;
            }
            if (cur == null) continue;
            if (s.Length == 0 || s == "\f" || s.StartsWith("ASIN", StringComparison.Ordinal) || AmazonStop.IsMatch(s))
            {
                var ma = Regex.Match(s, @"^ASIN:\s*(\S+)");
                if (ma.Success) cur.ArticleNumber = ma.Groups[1].Value;
                cur = null;
                continue;
            }
            if (s.Contains('|'))
            {
                cur.Text += " " + s.Split('|')[0].Trim();
                cur.ArticleNumber = s.Split('|')[^1].Trim();
                cur = null;
                continue;
            }
            cur.Text += " " + Squash(s);
        }
        foreach (var it in res.SelectMany(i => i.Items))
        {
            var head = Regex.Split(it.Text, @"\s[-–|]\s|,")[0].Trim();
            it.Name = head.Length > 80 ? head[..80].Trim() + " …" : head;
        }
        return res.Where(i => i.Number.Length > 0).ToList();
    }

    // ------------------------------------------------------------ Gear4music

    private static List<ParsedInvoice> ParseGear4music(List<string> lines)
    {
        var inv = new ParsedInvoice { Vendor = "Gear4music", Dealer = "Gear4music" };
        foreach (var raw in lines)
        {
            var s = raw.Trim();
            var mh = Regex.Match(s, @"^\S+\s+(\d{2}/\d{2}/\d{4})\s+([A-Z]?\d{6,})$");
            if (mh.Success) { inv.Date = FindDate(mh.Groups[1].Value); inv.Number = mh.Groups[2].Value; }
            var m = Regex.Match(s, @"^(\d+)\s+(.+?)\s+(\d+\.\d{2})\s+(\d+\.\d{2})\s+(\d+\.\d{2})$");
            if (m.Success)
            {
                int q = int.Parse(m.Groups[1].Value);
                var text = m.Groups[2].Value.Trim();
                inv.Items.Add(new InvoiceItem
                {
                    Quantity = q, UnitPrice = Math.Round(Num(m.Groups[5].Value) / Math.Max(1, q), 2), Text = text, Name = text
                });
            }
        }
        return new List<ParsedInvoice> { inv };
    }

    // ------------------------------------------------------------ Unbekannter Händler

    private static List<ParsedInvoice> ParseGeneric(string all)
    {
        var inv = new ParsedInvoice();
        var m = Regex.Match(all, @"Rechnungs[- ]?(?:nr|nummer)\.?:?\s*([A-Z0-9][A-Z0-9\-/]{3,})", RegexOptions.IgnoreCase);
        if (m.Success) inv.Number = m.Groups[1].Value;
        inv.Date = FindDate(all);
        return new List<ParsedInvoice> { inv };
    }
}

/// <summary>Findet zu einer Rechnungsposition das passende Gerät im Inventar bzw. in der Wishlist.</summary>
public static class DeviceMatcher
{
    public const double Threshold = 0.75;

    private static readonly HashSet<string> Stop = new(
        "the und and mit with für fuer for inkl incl inklusive stück stueck set von of in im an auf e gitarre guitar bundle serie series".Split(' '));

    private static string Norm(string s)
    {
        s = (s ?? "").ToLowerInvariant().Replace("ß", "ss").Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue");
        return Regex.Replace(s, "[^a-z0-9]+", " ").Trim();
    }

    private static List<string> Tokens(string s) => Norm(s).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => !Stop.Contains(t)).ToList();
    private static string Compact(string s) => Norm(s).Replace(" ", "");

    private static double Score1(Device d, string hay)
    {
        var dt = Tokens(d.Name);
        var mt = Tokens(d.Manufacturer);
        var core = dt.Where(t => !mt.Contains(t)).ToList();
        if (core.Count == 0) core = dt;
        if (core.Count == 0) return 0;
        var hayT = new HashSet<string>(Tokens(hay));
        var hayC = Compact(hay);
        double s;
        var cn = string.Concat(core);
        if (cn.Length >= 4 && hayC.Contains(cn)) s = 1.0;
        else
        {
            static double W(string t) => t.Any(char.IsDigit) ? 2.0 : 1.0;
            double tot = core.Sum(W);
            double hit = core.Where(t => hayT.Contains(t) || (t.Length >= 5 && hayC.Contains(t))).Sum(W);
            s = hit / tot;
        }
        if (mt.Count > 0 && !mt.Any(hayT.Contains) && !hayC.Contains(Compact(d.Manufacturer))) s *= 0.6;
        return s;
    }

    /// <summary>Bewertung 0…1: Produktname zählt voll, der ausführliche Text mit Abschlag.</summary>
    public static double Score(Device d, InvoiceItem it)
    {
        var text = it.Text.Length > 160 ? it.Text[..160] : it.Text;
        return Math.Max(Score1(d, it.Name), 0.85 * Score1(d, it.Name + " " + text));
    }

    /// <summary>Beste Kandidaten (absteigend), bei Gleichstand der spezifischere (längere) Name zuerst.</summary>
    public static List<(Device Device, double Score)> Rank(IEnumerable<Device> devices, InvoiceItem it) =>
        devices.Select(d => (Device: d, Score: Math.Round(Score(d, it), 3)))
            .OrderByDescending(x => x.Score).ThenByDescending(x => Compact(x.Device.Name).Length).ToList();
}

/// <summary>Ordner „Rechnungen“, Erkennung neuer Dateien und Übernahme in die Datenbank.</summary>
public static class InvoiceService
{
    private const string FolderMeta = "invoice_folder";

    /// <summary>Rechnungsordner: Einstellung, sonst „Rechnungen“ neben dem Datenordner.</summary>
    public static string Folder
    {
        get
        {
            var stored = App.Db.GetMeta(FolderMeta);
            if (!string.IsNullOrWhiteSpace(stored))
                return Path.IsPathRooted(stored) ? stored : Path.GetFullPath(Path.Combine(App.Db.DataDir, stored));
            var parent = Directory.GetParent(App.Db.DataDir.TrimEnd('\\', '/'))?.FullName;
            return parent == null ? "" : Path.Combine(parent, "Rechnungen");
        }
        set
        {
            if (string.IsNullOrWhiteSpace(value)) { App.Db.SetMeta(FolderMeta, ""); return; }
            // relativ zum Datenordner speichern, wenn möglich (andere Laufwerksbuchstaben auf anderen Rechnern)
            var rel = Path.GetRelativePath(App.Db.DataDir, value);
            App.Db.SetMeta(FolderMeta, Path.IsPathRooted(rel) || rel.Count(c => c == '.') > 6 ? value : rel);
        }
    }

    public static bool FolderExists => Folder.Length > 0 && Directory.Exists(Folder);

    /// <summary>PDFs im Rechnungsordner, die noch nicht verarbeitet sind. Rechnungen, deren Nummer schon als Beleg
    /// an einem Gerät hängt (z. B. aus dem früheren Import), werden still als erledigt vermerkt.</summary>
    public static List<string> FindNew()
    {
        if (!FolderExists) return new List<string>();
        var done = App.Db.GetInvoiceFiles();
        var known = App.Db.GetReceiptText();
        var result = new List<string>();
        foreach (var f in Directory.EnumerateFiles(Folder, "*.pdf", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var key = Key(f);
            if (done.Contains(key)) continue;
            var nr = Path.GetFileNameWithoutExtension(f).Split('_', ' ', '-').LastOrDefault() ?? "";
            if (nr.Length >= 6 && known.Contains(nr, StringComparison.OrdinalIgnoreCase))
            {
                App.Db.MarkInvoiceFile(key, nr, "zugeordnet");
                continue;
            }
            result.Add(f);
        }
        return result;
    }

    public static string Key(string file) => Path.GetRelativePath(Folder, file).Replace('/', '\\').ToLowerInvariant();

    public static void MarkDone(string file, string numbers, string status) => App.Db.MarkInvoiceFile(Key(file), numbers, status);

    /// <summary>Rechnung an ein Gerät hängen und Kaufdaten übernehmen.</summary>
    public static void AssignToDevice(ParsedInvoice inv, InvoiceItem item, Device device, double? price, bool takePurchaseData, bool takeWarranty)
    {
        if (takePurchaseData || takeWarranty)
        {
            string warranty = null;
            if (takeWarranty && DateTime.TryParseExact(inv.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                warranty = d.AddMonths(inv.WarrantyMonths).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string newInventoryId = null;
            if (device.IsWishlist)
                newInventoryId = App.Db.NextInventoryId(Catalog.PrefixFor(device.Category, Catalog.StatusInventory), device.Id);
            App.Db.ApplyPurchase(device.Id,
                takePurchaseData ? inv.Date : null,
                takePurchaseData ? inv.Dealer : null,
                takePurchaseData ? price : null,
                warranty, newInventoryId);
        }
        AttachReceipt(inv, device.Id);
    }

    /// <summary>PDF als Beleg in den Datenordner kopieren (einmal pro Gerät und Rechnung).</summary>
    public static void AttachReceipt(ParsedInvoice inv, long deviceId)
    {
        var existing = App.Db.GetDetails(deviceId)?.Documents ?? new List<DeviceDocument>();
        if (inv.Number.Length > 0 && existing.Any(x => x.Title.Contains(inv.Number, StringComparison.OrdinalIgnoreCase))) return;
        var dir = Path.Combine(App.Db.FilesDir, deviceId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);
        var baseName = "Rechnung_" + (inv.Vendor.Length > 0 && inv.Vendor != "Thomann" ? inv.Vendor + "_" : "")
                       + (inv.Number.Length > 0 ? inv.Number : Path.GetFileNameWithoutExtension(inv.FilePath));
        baseName = Regex.Replace(baseName, @"[\\/:*?""<>|]+", "-");
        var dest = Path.Combine(dir, baseName + ".pdf");
        int n = 2;
        while (File.Exists(dest)) dest = Path.Combine(dir, $"{baseName} ({n++}).pdf");
        File.Copy(inv.FilePath, dest);
        App.Db.AddDocument(new DeviceDocument
        {
            DeviceId = deviceId, Title = inv.Title, Path = dest, DocType = "Rechnung", Language = "Deutsch",
            SizeBytes = new FileInfo(dest).Length, AddedAt = DateTime.Now
        });
    }
}
