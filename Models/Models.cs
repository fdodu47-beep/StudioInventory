using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;

namespace FUStudioInventar.Models;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnChanged([CallerMemberName] string name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>
/// Formatierung nach Sprache/Region (ab 1.24.0): Datum, Zahlen und Preise richten sich nach <see cref="UI"/>
/// (Einstellungen → Sprache &amp; Region). Gespeichert wird weiterhin sprachneutral (Datum „yyyy-MM-dd“, Zahlen als REAL).
/// </summary>
public static class Fmt
{
    /// <summary>Verfügbare Regionen für Datum/Zahlen.</summary>
    public static readonly (string Code, string Name)[] Regions =
    {
        ("de-DE", "Deutschland (15.04.2025 · 1.299,00 €)"),
        ("en-GB", "United Kingdom (15/04/2025 · €1,299.00)"),
        ("en-US", "United States (04/15/2025 · €1,299.00)"),
        ("fr-FR", "France (15/04/2025 · 1 299,00 €)"),
        ("nl-NL", "Nederland (15-04-2025 · € 1.299,00)")
    };

    private static CultureInfo _ui = MakeCulture("de-DE");

    /// <summary>Kultur der Oberfläche (Datum, Zahlen).</summary>
    public static CultureInfo UI => _ui;

    /// <summary>Kürzel der Region, z. B. „de-DE“.</summary>
    public static string Region => _ui.Name;

    /// <summary>Monat vor Tag (USA: 04/15/2025)?</summary>
    public static bool MonthFirst => _ui.Name == "en-US";

    /// <summary>Deutsches Zahlenformat (Komma als Dezimaltrenner)?</summary>
    public static bool GermanNumbers => _ui.TwoLetterISOLanguageName == "de";

    public static void SetRegion(string code) => _ui = MakeCulture(Regions.Any(r => r.Code == code) ? code : "de-DE");

    private static CultureInfo MakeCulture(string code)
    {
        var c = (CultureInfo)CultureInfo.GetCultureInfo(code).Clone();
        c.NumberFormat.CurrencySymbol = "€";
        c.DateTimeFormat.ShortDatePattern = DatePattern(code);
        return c;
    }

    private static string DatePattern(string code) => code switch
    {
        "en-US" => "MM/dd/yyyy",
        "en-GB" or "fr-FR" => "dd/MM/yyyy",
        "nl-NL" => "dd-MM-yyyy",
        _ => "dd.MM.yyyy"
    };

    /// <summary>Trennzeichen im Datum der Region („.“, „/“ oder „-“).</summary>
    public static string DateSep => Region switch { "de-DE" => ".", "nl-NL" => "-", _ => "/" };

    /// <summary>Datumsformat der Region, z. B. „dd.MM.yyyy“.</summary>
    public static string DateFormat => DatePattern(Region);
    /// <summary>Monat + Jahr, z. B. „04.2025“ bzw. „04/2025“.</summary>
    public static string MonthFormat => "MM" + DateSep + "yyyy";

    public static string Date(DateTime t) => t.ToString(DateFormat, CultureInfo.InvariantCulture);
    public static string Date(DateTime? t) => t.HasValue ? Date(t.Value) : "";
    public static string DateAndTime(DateTime t) => t.ToString(DateFormat + " HH:mm", CultureInfo.InvariantCulture);
    public static string Month(DateTime t) => t.ToString(MonthFormat, CultureInfo.InvariantCulture);

    /// <summary>Betrag ohne Währung im Zahlenformat der Region („1.299,00“ bzw. „1,299.00“).</summary>
    public static string Number(double v, string format = "N2") => v.ToString(format, UI);

    public static string Price(double? p) => p.HasValue ? Money(p.Value, "N2") : "–";

    /// <summary>Betrag mit €: deutsch „1.299,00 €“, englisch „€1,299.00“.</summary>
    public static string Money(double v, string format = "N2") =>
        v.ToString(format == "N0" ? "C0" : "C2", UI);   // Stellung des €-Zeichens nach Region (1.299,00 € · €1,299.00 · € 1.299,00)

    public static string Relative(DateTime t)
    {
        var diff = DateTime.Now - t;
        if (diff.TotalMinutes < 1) return Services.Loc.T("gerade eben");
        if (diff.TotalMinutes < 60) return Services.Loc.F("vor {0} Min.", (int)diff.TotalMinutes);
        if (t.Date == DateTime.Today) return Services.Loc.F("vor {0} Std.", (int)diff.TotalHours);
        if (t.Date == DateTime.Today.AddDays(-1)) return Services.Loc.T("gestern");
        int days = (DateTime.Today - t.Date).Days;
        if (days < 30) return Services.Loc.F("vor {0} Tagen", days);
        return Date(t);
    }

    public static string Stamp(DateTime t)
    {
        if (t.Date == DateTime.Today) return Services.Loc.T("Heute") + ", " + t.ToString("HH:mm", UI);
        if (t.Date == DateTime.Today.AddDays(-1)) return Services.Loc.T("Gestern") + ", " + t.ToString("HH:mm", UI);
        return Date(t) + ", " + t.ToString("HH:mm", UI);
    }

    public static string Size(long bytes)
    {
        if (bytes >= 1024 * 1024) return (bytes / 1048576.0).ToString("0.0", UI) + " MB";
        if (bytes >= 1024) return (bytes / 1024.0).ToString("0", UI) + " KB";
        return bytes + " B";
    }

    /// <summary>
    /// Flexibles Datum für Kauf/Garantie. Eingabe: „15.04.2025“, „15.4.25“, „04.2025“, „4/2025“, „2025“, „2025-04-15“.
    /// Gespeichert wird „yyyy-MM-dd“, „yyyy-MM“ oder „yyyy“ (je nach Genauigkeit).
    /// </summary>
    public static bool TryParseFlexDate(string text, out string stored)
    {
        stored = "";
        var t = (text ?? "").Trim();
        if (t.Length == 0) return true;
        t = t.Replace(" ", "");
        // Niederlande: 15-04-2025 bzw. 04-2025 (ISO 2025-04-15 bleibt unberührt)
        if (Regex.IsMatch(t, @"^\d{1,2}-\d{1,2}(-\d{2,4})?$|^\d{1,2}-\d{4}$")) t = t.Replace('-', '.');
        // USA: 04/15/2025 → Monat zuerst
        if (MonthFirst && Regex.IsMatch(t, @"^\d{1,2}/\d{1,2}/(\d{2}|\d{4})$"))
        {
            var q = t.Split('/');
            t = $"{q[1]}.{q[0]}.{q[2]}";
        }
        t = t.Replace('/', '.');
        int Year(string y) { int v = int.Parse(y, CultureInfo.InvariantCulture); return v < 100 ? 2000 + v : v; }
        Match m;
        if ((m = Regex.Match(t, @"^(\d{4})-(\d{1,2})(?:-(\d{1,2}))?$")).Success)
            return Build(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0, out stored);
        if ((m = Regex.Match(t, @"^(\d{1,2})\.(\d{1,2})\.(\d{2}|\d{4})$")).Success)
            return Build(Year(m.Groups[3].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value), out stored);
        if ((m = Regex.Match(t, @"^(\d{1,2})\.(\d{4})$")).Success)
            return Build(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value), 0, out stored);
        if ((m = Regex.Match(t, @"^(\d{4})$")).Success)
            return Build(int.Parse(m.Groups[1].Value), 0, 0, out stored);
        return false;
    }

    private static bool Build(int y, int mo, int d, out string stored)
    {
        stored = "";
        if (y < 1950 || y > 2100) return false;
        if (mo == 0) { stored = y.ToString("0000", CultureInfo.InvariantCulture); return true; }
        if (mo < 1 || mo > 12) return false;
        if (d == 0) { stored = $"{y:0000}-{mo:00}"; return true; }
        if (d < 1 || d > DateTime.DaysInMonth(y, mo)) return false;
        stored = $"{y:0000}-{mo:00}-{d:00}";
        return true;
    }

    /// <summary>Gespeichertes flexibles Datum zur Anzeige („15.04.2025“, „04.2025“, „2025“).</summary>
    public static string FlexDate(string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return "";
        var p = stored.Split('-');
        var sep = DateSep;
        return p.Length switch
        {
            3 => MonthFirst ? $"{p[1]}/{p[2]}/{p[0]}" : $"{p[2]}{sep}{p[1]}{sep}{p[0]}",
            2 => $"{p[1]}{sep}{p[0]}",
            _ => stored
        };
    }

    /// <summary>Erster Tag des angegebenen Zeitraums.</summary>
    public static DateTime? FlexDateStart(string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return null;
        var p = stored.Split('-');
        try
        {
            int y = int.Parse(p[0], CultureInfo.InvariantCulture);
            int m = p.Length > 1 ? int.Parse(p[1], CultureInfo.InvariantCulture) : 1;
            int d = p.Length > 2 ? int.Parse(p[2], CultureInfo.InvariantCulture) : 1;
            return new DateTime(y, m, d);
        }
        catch { return null; }
    }

    /// <summary>Letzter Tag des angegebenen Zeitraums (für Garantie-Vergleiche).</summary>
    public static DateTime? FlexDateEnd(string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return null;
        var p = stored.Split('-');
        try
        {
            int y = int.Parse(p[0], CultureInfo.InvariantCulture);
            if (p.Length == 1) return new DateTime(y, 12, 31);
            int m = int.Parse(p[1], CultureInfo.InvariantCulture);
            if (p.Length == 2) return new DateTime(y, m, DateTime.DaysInMonth(y, m));
            return new DateTime(y, m, int.Parse(p[2], CultureInfo.InvariantCulture));
        }
        catch { return null; }
    }

    public static bool TryParsePrice(string text, out double? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        var t = text.Replace("€", "").Replace("EUR", "").Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", "").Trim();
        // Dezimaltrenner unabhängig von der Region erkennen: das letzte Komma bzw. der letzte Punkt mit
        // 1–2 folgenden Ziffern ist der Dezimaltrenner, alle anderen Trenner sind Tausenderpunkte
        int last = t.LastIndexOfAny(new[] { ',', '.' });
        string norm;
        if (last >= 0 && t.Length - last - 1 is 1 or 2)
            norm = t[..last].Replace(".", "").Replace(",", "") + "." + t[(last + 1)..];
        else
            norm = t.Replace(".", "").Replace(",", "");
        if (double.TryParse(norm, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)) { value = v; return true; }
        return false;
    }
}

/// <summary>Stammdaten (Kategorien, Status ...).</summary>
public static class Catalog
{
    public const string StatusInventory = "Im Inventar";
    public const string StatusWishlist = "Wishlist";
    public const string StatusSold = "Verkauft";
    public const string StatusLent = "Verliehen";
    public const string EurorackCategory = "Eurorack-Modul";

    public static readonly string[] Statuses =
        { "Im Inventar", "Verliehen", "In Reparatur", "Verkauft", "Wishlist" };

    public static readonly string[] Categories =
    {
        "Synthesizer", "Drum-Synthesizer", "Drum-Computer", "Groovebox", "Sampler", "Keyboard",
        "Eurorack-Modul", "Eurorack-Gehäuse", "Effektgerät", "Audio-Interface", "Mixer",
        "Controller", "Monitoring", "Mikrofon", "Kopfhörer", "Software", "Kabel & Zubehör", "Sonstiges"
    };

    public static readonly string[] ModuleTypes =
        { "Tischgerät", "19\"-Rackgerät", "Keyboard", "Gitarre", "Eurorack", "Pedal", "Software", "Zubehör" };

    public static readonly string[] FirmwareStates = { "Aktuell", "Update verfügbar", "Unbekannt" };

    public static string PrefixFor(string category, string status)
    {
        if (status == StatusWishlist) return "WL";
        return category switch
        {
            "Synthesizer" or "Drum-Synthesizer" or "Drum-Computer" or "Groovebox" or "Sampler" or "Keyboard" => "ST",
            "Eurorack-Modul" or "Eurorack-Gehäuse" => "EU",
            "Audio-Interface" or "Mixer" or "Monitoring" or "Mikrofon" or "Kopfhörer" => "AU",
            "Effektgerät" => "FX",
            "Controller" => "CT",
            "Software" => "SW",
            _ => "SO"
        };
    }

    public static string GlyphFor(string category) => category switch
    {
        "Eurorack-Modul" or "Eurorack-Gehäuse" => "",
        "Audio-Interface" or "Mixer" => "",
        "Mikrofon" => "",
        "Kopfhörer" or "Monitoring" => "",
        "Software" => "",
        "Controller" or "Keyboard" => "",
        _ => ""
    };

    public static Brush StatusBrush(string status) => status switch
    {
        "Im Inventar" => Brushes2.Success,
        "Verliehen" => Brushes2.Info,
        "In Reparatur" => Brushes2.Warning,
        "Wishlist" => Brushes2.Accent,
        _ => Brushes2.Grey
    };
}

public static class Brushes2
{
    // Farben kommen aus dem aktiven Skin (Themes/Colors.*.xaml); Werte in Klammern nur als Rückfall.
    public static Brush Success => Res("SuccessBrush", "#2ECC71");
    public static Brush Warning => Res("WarningBrush", "#F5A623");
    public static readonly Brush Info = Make("#5AA9F0");
    public static Brush Accent => Res("AccentBrush", "#34D3BA");
    public static Brush Grey => Res("TextMutedBrush", "#7C8F95");
    public static Brush Danger => Res("DangerBrush", "#E5534B");

    private static Brush Res(string key, string fallback) =>
        System.Windows.Application.Current?.TryFindResource(key) as Brush ?? Make(fallback);

    public static Brush Make(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}

public class Device : Observable
{
    public long Id { get; set; }
    public string InventoryId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Category { get; set; } = "Synthesizer";
    public string Status { get; set; } = Catalog.StatusInventory;
    public string ModuleType { get; set; } = "Tischgerät";
    public double? Price { get; set; }
    public string Description { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime? NotesUpdatedAt { get; set; }
    public int? Hp { get; set; }
    public string CaseName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    public double? MarketValue { get; set; }
    public DateTime? MarketCheckedAt { get; set; }

    // Kauf & Garantie (ab 1.4.0); Datumsangaben als „yyyy-MM-dd“, „yyyy-MM“ oder „yyyy“
    public string SerialNumber { get; set; } = "";
    public string PurchaseDate { get; set; } = "";
    public string Dealer { get; set; } = "";
    public string WarrantyUntil { get; set; } = "";

    // Studio-Plan (ab 1.7.0)
    /// <summary>„Patchbay“, „Mischpult“, „Audio-Interface“ oder leer.</summary>
    public string RoutingRole { get; set; } = "";
    /// <summary>Patchbay: Punkte pro Reihe (0 = automatisch).</summary>
    public int RoutingColumns { get; set; }
    /// <summary>MIDI-Empfangskanal/-kanäle, z. B. „1“, „10“, „1-4“, „1, 3“.</summary>
    public string MidiChannel { get; set; } = "";
    /// <summary>Im Studio-Plan anzeigen (ab 1.30.0): -1 = automatisch (Eurorack-Module, Software und Zubehör nein), 0 = nein, 1 = ja.</summary>
    public int PlanSetting { get; set; } = -1;
    public bool PlanVisible => PlanSetting switch { 0 => false, 1 => true, _ => PlanDefault(Category) } || !string.IsNullOrEmpty(RoutingRole);
    // 19"-Rack und Strom (ab 1.30.0)
    public long? Rack19Id { get; set; }
    /// <summary>Oberste belegte Höheneinheit (von oben, 1-basiert).</summary>
    public int? Rack19Unit { get; set; }
    public int Rack19Height { get; set; } = 1;
    public long? PowerStripId { get; set; }
    public int? PowerSocket { get; set; }
    /// <summary>Netzkabel aus dem Kabelbestand (ab 1.33.0), null = keins (z. B. Steckernetzteil).</summary>
    public long? PowerCableTypeId { get; set; }

    public static bool PlanDefault(string category) =>
        category != Catalog.EurorackCategory && category != "Software" && !(category ?? "").Contains("Zubehör", StringComparison.OrdinalIgnoreCase);

    // Platz im Eurorack-Gehäuse (ab 1.16.0): Reihe (0-basiert) und Position in der Reihe; null = automatisch
    public int? RackRow { get; set; }
    public int? RackPos { get; set; }

    // Verkauf (ab 1.13.0)
    public bool ForSale { get; set; }
    public double? AskingPrice { get; set; }
    /// <summary>Neuwertig, Sehr gut, Gut, Gebrauchsspuren, Defekt / Bastlerware.</summary>
    public string SaleCondition { get; set; } = "";
    /// <summary>Lieferumfang/Zubehör für die Anzeige.</summary>
    public string SaleExtras { get; set; } = "";
    public string SaleShipping { get; set; } = "";
    public bool SaleNegotiable { get; set; } = true;
    public string SaleText { get; set; } = "";
    public string SaleListedAt { get; set; } = "";
    public double? SoldPrice { get; set; }
    public string SoldDate { get; set; } = "";

    public string DisplayStatus => ForSale && Status == Catalog.StatusInventory ? "Zu verkaufen"
        : IsLent && !string.IsNullOrEmpty(LoanTo) ? Services.Loc.F("Verliehen an {0}", LoanTo) : Status;
    public Brush DisplayStatusBrush => ForSale && Status == Catalog.StatusInventory ? Brushes2.Warning
        : LoanOverdue ? Brushes2.Danger : StatusBrush;

    // Verleih (ab 1.36.0): offener Verleih aus der Tabelle loans
    public string LoanTo { get; set; } = "";
    public string LoanSince { get; set; } = "";
    public string LoanDue { get; set; } = "";
    public bool IsLent => Status == Catalog.StatusLent;
    public bool LoanOverdue => IsLent && Fmt.FlexDateStart(LoanDue) is DateTime d && d.Date < DateTime.Today;
    /// <summary>„an Max seit 12.11.2026 · zurück bis 01.12.2026“</summary>
    public string LoanText
    {
        get
        {
            if (!IsLent) return "";
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(LoanTo)) parts.Add(Services.Loc.F("an {0}", LoanTo));
            if (!string.IsNullOrEmpty(LoanSince)) parts.Add(Services.Loc.F("seit {0}", Fmt.FlexDate(LoanSince)));
            var s = string.Join(" ", parts);
            if (!string.IsNullOrEmpty(LoanDue))
                s += (s.Length > 0 ? " · " : "") + Services.Loc.F(LoanOverdue ? "Rückgabe überfällig ({0})" : "zurück bis {0}", Fmt.FlexDate(LoanDue));
            return s;
        }
    }

    // aus Abfragen ergänzt
    public string PrimaryImage { get; set; }
    public int ImageCount { get; set; }
    public int LinkCount { get; set; }
    public string FirstUrl { get; set; }

    // Preisalarm – nur Anzeige in der Wishlist (ab 1.35.0)
    public string WatchText { get; set; } = "";
    public string AlarmText { get; set; } = "";
    public bool HasWatchText => !string.IsNullOrEmpty(WatchText) || !string.IsNullOrEmpty(AlarmText);
    public bool HasAlarm => !string.IsNullOrEmpty(AlarmText);

    private bool _fav;
    public bool IsFavorite
    {
        get => _fav;
        set { _fav = value; OnChanged(); OnChanged(nameof(FavoriteGlyph)); }
    }

    public string FavoriteGlyph => IsFavorite ? "" : "";
    public string PriceText => Fmt.Price(Price);
    public string UpdatedText => Fmt.Relative(UpdatedAt);
    public bool IsWishlist => Status == Catalog.StatusWishlist;
    public string PlaceholderGlyph => Catalog.GlyphFor(Category);
    public Brush StatusBrush => Catalog.StatusBrush(Status);
    public string HpText => Hp.HasValue ? Hp + " HP" : "–";
    public string Subtitle => string.IsNullOrEmpty(InventoryId) ? Category : $"{Category}  ·  {InventoryId}";
    public string HeaderLine => string.Join("  ·  ", new[] { Manufacturer, Category, InventoryId }.Where(s => !string.IsNullOrWhiteSpace(s)));
    public string DisplayDescription => string.IsNullOrWhiteSpace(Description) ? "Noch keine Beschreibung hinterlegt." : Description;
    public double TileWidth => Math.Max(46, (Hp ?? 8) * 9.0);
    /// <summary>Breite im Rack: maßstäblich 9 px je HP (ohne HP-Angabe 8 HP).</summary>
    public double RackWidth => (Hp is > 0 ? Hp.Value : 8) * 9.0;
    public bool HasUrl => !string.IsNullOrWhiteSpace(FirstUrl);
    public string SerialText => string.IsNullOrWhiteSpace(SerialNumber) ? "–" : SerialNumber;
    public string PurchaseDateText => string.IsNullOrWhiteSpace(PurchaseDate) ? "–" : Fmt.FlexDate(PurchaseDate);
    public string DealerText => string.IsNullOrWhiteSpace(Dealer) ? "–" : Dealer;
    public string WarrantyText => string.IsNullOrWhiteSpace(WarrantyUntil) ? "–" : "bis " + Fmt.FlexDate(WarrantyUntil);
    public bool HasPurchaseInfo => !string.IsNullOrWhiteSpace(SerialNumber) || !string.IsNullOrWhiteSpace(PurchaseDate)
                                   || !string.IsNullOrWhiteSpace(Dealer) || !string.IsNullOrWhiteSpace(WarrantyUntil);

    /// <summary>Restlaufzeit der Garantie, z. B. „noch 14 Monate“ / „abgelaufen“.</summary>
    public string WarrantyState
    {
        get
        {
            var end = Fmt.FlexDateEnd(WarrantyUntil);
            if (!end.HasValue) return "";
            if (end.Value.Date < DateTime.Today) return "abgelaufen";
            int months = (end.Value.Year - DateTime.Today.Year) * 12 + end.Value.Month - DateTime.Today.Month;
            if (months <= 0) return "läuft diesen Monat ab";
            return months == 1 ? "noch 1 Monat" : $"noch {months} Monate";
        }
    }

    public Brush WarrantyBrush
    {
        get
        {
            var end = Fmt.FlexDateEnd(WarrantyUntil);
            if (!end.HasValue) return Brushes.Transparent;
            if (end.Value.Date < DateTime.Today) return Brushes2.Grey;
            if (end.Value.Date < DateTime.Today.AddMonths(3)) return Brushes2.Warning;
            return Brushes2.Success;
        }
    }

    public string MarketText => MarketValue.HasValue
        ? "Marktwert ≈ " + Fmt.Price(MarketValue) + (MarketCheckedAt.HasValue ? $" ({Fmt.Date(MarketCheckedAt.Value)})" : "")
        : "";
}

public class SpecEntry
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}

public class DeviceImage
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string Path { get; set; } = "";
    public int SortOrder { get; set; }
}

/// <summary>Bild mit Gerätedaten für die Bildergalerie.</summary>
public class GalleryImage
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string Path { get; set; } = "";
    public int SortOrder { get; set; }
    public string DeviceName { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Category { get; set; } = "";
    public string Status { get; set; } = "";
    public string InventoryId { get; set; } = "";
}

public class DeviceDocument
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string DeviceName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Path { get; set; } = "";
    public string DocType { get; set; } = "Dokument";
    public string Language { get; set; } = "";
    public long SizeBytes { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.Now;

    public string Meta => string.IsNullOrWhiteSpace(Language) ? DocType : $"{DocType}  ·  {Language}";
    public string SizeText => Fmt.Size(SizeBytes);
    public string DateText => Fmt.Date(AddedAt);
    public string Extension => (System.IO.Path.GetExtension(Path) ?? "").TrimStart('.').ToUpperInvariant() is { Length: > 0 } e ? e : "DOC";
    public bool Exists => File.Exists(Path);
}

public class FirmwareEntry
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string DeviceName { get; set; } = "";
    public string Component { get; set; } = "Firmware";
    public string Version { get; set; } = "";
    public string State { get; set; } = "Aktuell";

    public string Glyph
    {
        get
        {
            var c = (Component ?? "").ToLowerInvariant();
            if (c.Contains("editor") || c.Contains("librarian") || c.Contains("software") || c.Contains("app")) return "";
            if (c.Contains("sound") || c.Contains("preset") || c.Contains("sample")) return "";
            return "";
        }
    }

    /// <summary>Dateien zu diesem Eintrag (Update-Datei, Changelog, Anleitung, Update-Tool).</summary>
    public List<FirmwareFile> Files { get; } = new();

    public bool IsFirmware => (Component ?? "").Contains("firmware", StringComparison.OrdinalIgnoreCase);

    /// <summary>Höchste Version unter den Update-Dateien (aus den Dateinamen erkannt).</summary>
    public string AvailableVersion => Files.Where(f => f.Role == FirmwareFile.RoleUpdate && f.Version.Length > 0)
        .Select(f => f.Version).OrderByDescending(v => v, FwVersion.VersionComparer).FirstOrDefault() ?? "";

    /// <summary>Liegt eine neuere Update-Datei vor als die installierte Version?</summary>
    public bool HasUpdateFile => AvailableVersion.Length > 0 && !string.IsNullOrWhiteSpace(Version) && FwVersion.Compare(AvailableVersion, Version) > 0;

    /// <summary>Angezeigter Stand: „Update verfügbar“, wenn eine neuere Update-Datei vorliegt.</summary>
    public string DisplayState => HasUpdateFile ? "Update verfügbar" : State;

    public string VersionText => HasUpdateFile ? $"{Version} → {AvailableVersion}"
        : string.IsNullOrWhiteSpace(Version) && AvailableVersion.Length > 0 ? "Datei " + AvailableVersion : Version;

    public string FilesText => Files.Count == 0 ? "" : Services.Loc.N(Files.Count, "{0} Datei", "{0} Dateien");

    public Brush StateBrush => DisplayState switch
    {
        "Aktuell" => Brushes2.Success,
        "Update verfügbar" => Brushes2.Warning,
        _ => Brushes2.Grey
    };

    public string StateGlyph => DisplayState switch
    {
        "Aktuell" => "",
        "Update verfügbar" => "",
        _ => ""
    };
}

/// <summary>Datei zu einem Firmware-Eintrag (ab 1.23.0).</summary>
public class FirmwareFile
{
    public const string RoleUpdate = "Update";
    public const string RoleChangelog = "Changelog";
    public const string RoleGuide = "Anleitung";
    public const string RoleTool = "Update-Tool";
    public static readonly string[] Roles = { RoleUpdate, RoleChangelog, RoleGuide, RoleTool };

    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string Component { get; set; } = "Firmware";
    public string Path { get; set; } = "";
    public string Role { get; set; } = RoleUpdate;
    public string Version { get; set; } = "";
    public DateTime AddedAt { get; set; } = DateTime.Now;

    public string Title => System.IO.Path.GetFileName(Path);
    public string Meta => string.IsNullOrWhiteSpace(Version) ? Role : $"{Role}  ·  {Version}";
    public string Extension => (System.IO.Path.GetExtension(Path) ?? "").TrimStart('.').ToUpperInvariant() is { Length: > 0 } e ? e : "FW";
    public bool Exists => File.Exists(Path);
}

/// <summary>Sound, Preset, SysEx-Datei oder Sample-Pack – zu einem Gerät oder einer Software (ab 1.23.0).</summary>
public class SoundItem
{
    public long Id { get; set; }
    public long? DeviceId { get; set; }
    public long? SoftwareId { get; set; }
    public string DeviceName { get; set; } = "";
    public string SoftwareName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Path { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime AddedAt { get; set; } = DateTime.Now;

    public string OwnerName => DeviceName.Length > 0 ? DeviceName : SoftwareName;
    public string Meta => string.IsNullOrWhiteSpace(Notes) ? Kind : $"{Kind}  ·  {Notes}";
    public string SizeText { get { try { return Fmt.Size(new FileInfo(Path).Length); } catch { return ""; } } }
    public string DateText => Fmt.Date(AddedAt);
    public string Extension => (System.IO.Path.GetExtension(Path) ?? "").TrimStart('.').ToUpperInvariant() is { Length: > 0 } e ? e : "DAT";
    public bool Exists => File.Exists(Path);

    /// <summary>Art aus der Dateiendung.</summary>
    public static string KindOf(string path) => (System.IO.Path.GetExtension(path) ?? "").ToLowerInvariant() switch
    {
        ".syx" => "SysEx",
        ".mid" or ".midi" => "MIDI",
        ".wav" or ".aif" or ".aiff" or ".flac" or ".mp3" => "Sample",
        ".zip" or ".rar" or ".7z" => "Paket",
        ".alp" => "Live Pack",
        ".pdf" or ".txt" or ".rtf" => "Anleitung",
        ".fxp" or ".fxb" or ".vstpreset" or ".nmsv" or ".h2p" or ".prg" => "Preset",
        _ => "Datei"
    };
}

/// <summary>Versionsnummern vergleichen („1.03b3“, „v2.1.3“, „0104“).</summary>
public static class FwVersion
{
    private static (List<int> Nums, string Tail) Parse(string v)
    {
        var m = Regex.Match((v ?? "").Trim().TrimStart('v', 'V'), @"^(\d+(?:\.\d+)*)(.*)$");
        if (!m.Success) return (new List<int>(), v ?? "");
        return (m.Groups[1].Value.Split('.').Select(x => int.TryParse(x, out var n) ? n : 0).ToList(), m.Groups[2].Value);
    }

    public static int Compare(string a, string b)
    {
        var (na, ra) = Parse(a);
        var (nb, rb) = Parse(b);
        if (na.Count == 0 || nb.Count == 0) return na.Count.CompareTo(nb.Count);
        for (int i = 0; i < Math.Max(na.Count, nb.Count); i++)
        {
            int x = i < na.Count ? na[i] : 0, y = i < nb.Count ? nb[i] : 0;
            if (x != y) return x.CompareTo(y);
        }
        // „1.03“ (final) ist neuer als „1.03b3“ (Beta)
        if (ra.Length == 0 && rb.Length > 0) return 1;
        if (rb.Length == 0 && ra.Length > 0) return -1;
        return string.Compare(ra, rb, StringComparison.OrdinalIgnoreCase);
    }

    public static readonly IComparer<string> VersionComparer = Comparer<string>.Create(Compare);

    /// <summary>Version aus einem Dateinamen bzw. Pfad erkennen (null = keine).</summary>
    public static string FromFileName(string path)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(path) ?? "";
        // Korg volca: „volcabeats_sys_0104“ → 1.04
        var k = Regex.Match(name, @"(?i)_sys_0?(\d)(\d\d)$");
        if (k.Success) return $"{int.Parse(k.Groups[1].Value)}.{k.Groups[2].Value}";
        foreach (var part in new[] { name, System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path) ?? "") })
        {
            var m = Regex.Match(part, @"(?i)(?:^|[^a-z0-9])v?(\d{1,3}(?:\.\d{1,3}){1,3}(?:[a-z]+\d*)?)(?![\d.])");
            if (m.Success) return m.Groups[1].Value;
        }
        return null;
    }
}

public class DeviceLink
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";

    public string Glyph
    {
        get
        {
            var t = ((Title ?? "") + " " + (Url ?? "")).ToLowerInvariant();
            if (t.Contains("firmware") || t.Contains("download") || t.Contains("software")) return "";
            if (t.Contains("handbuch") || t.Contains("doku") || t.Contains("manual")) return "";
            if (t.Contains("thomann") || t.Contains("shop") || t.Contains("kaufen") || t.Contains("amazon") || t.Contains("ebay")) return "";
            if (t.Contains("youtube") || t.Contains("video")) return "";
            return "";
        }
    }
}

public class DeviceDetails
{
    public Device Device { get; set; }
    public List<DeviceImage> Images { get; set; } = new();
    public List<SpecEntry> Specs { get; set; } = new();
    public List<DeviceDocument> Documents { get; set; } = new();
    public List<FirmwareEntry> Firmware { get; set; } = new();
    public List<DeviceLink> Links { get; set; } = new();
    public List<MaintenanceEntry> Maintenance { get; set; } = new();
    public List<MaintenanceReminder> Reminders { get; set; } = new();
}

// ------------------------------------------------------------ Wartung & Pflege (ab 1.6.0)

public static class MaintenanceKinds
{
    public const string Strings = "Saitenwechsel";

    public static readonly string[] All =
    {
        Strings, "Setup", "Halseinstellung", "Bundpflege", "Reinigung & Pflege",
        "Elektronik / Potis reinigen", "Batteriewechsel", "Kalibrierung", "Reparatur", "Sonstiges"
    };

    /// <summary>Arten, für die eine Erinnerung angeboten wird.</summary>
    public static readonly string[] Remindable =
        { Strings, "Setup", "Halseinstellung", "Reinigung & Pflege", "Batteriewechsel", "Kalibrierung" };

    public static string Glyph(string kind) => kind switch
    {
        Strings => "\uE8D6",
        "Setup" or "Halseinstellung" => "\uE90F",
        "Reinigung & Pflege" or "Bundpflege" => "\uE7E6",
        "Elektronik / Potis reinigen" => "\uE945",
        "Batteriewechsel" => "\uE83F",
        "Kalibrierung" => "\uE9D9",
        "Reparatur" => "\uE90F",
        _ => "\uE70F"
    };

    /// <summary>Saiteninstrument (für die allgemeine Saitenwechsel-Erinnerung)?</summary>
    public static bool IsStringInstrument(Device d)
    {
        if (d.ModuleType == "Gitarre") return true;
        var c = (d.Category ?? "").ToLowerInvariant();
        return c.Contains("gitarre") || c.Contains("guitar") || c.Contains("bass") || c.Contains("ukulele")
               || c.Contains("banjo") || c.Contains("mandolin");
    }
}

public class MaintenanceEntry
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string DeviceName { get; set; } = "";
    /// <summary>„yyyy-MM-dd“ (oder ungenauer, siehe Fmt.TryParseFlexDate)</summary>
    public string Date { get; set; } = "";
    public string Kind { get; set; } = MaintenanceKinds.Strings;
    public string Details { get; set; } = "";
    public double? Cost { get; set; }

    public string DateText => Fmt.FlexDate(Date);
    public string CostText => Cost.HasValue ? Fmt.Price(Cost) : "";
    public string Glyph => MaintenanceKinds.Glyph(Kind);
    public bool HasDetails => !string.IsNullOrWhiteSpace(Details);
    public DateTime? DateValue => Fmt.FlexDateStart(Date);
}

public class MaintenanceReminder
{
    public long DeviceId { get; set; }
    public string Kind { get; set; } = "";
    /// <summary>Intervall in Monaten; 0 = für dieses Gerät ausdrücklich keine Erinnerung.</summary>
    public int IntervalMonths { get; set; }
}

public class MaintenanceDue
{
    public Device Device { get; set; }
    public string Kind { get; set; } = "";
    public int IntervalMonths { get; set; }
    public DateTime? LastDone { get; set; }
    public DateTime DueDate { get; set; }
    public bool IsGeneral { get; set; }

    public bool Overdue => DueDate.Date < DateTime.Today;
    public bool DueSoon => !Overdue && DueDate.Date <= DateTime.Today.AddDays(30);
    public string Glyph => MaintenanceKinds.Glyph(Kind);
    public Brush Brush => Overdue ? Brushes2.Warning : DueSoon ? Brushes2.Info : Brushes2.Success;

    public string StateText
    {
        get
        {
            if (Overdue)
            {
                int months = (DateTime.Today.Year - DueDate.Year) * 12 + DateTime.Today.Month - DueDate.Month;
                return months >= 1 ? $"seit {months} Monat{(months == 1 ? "" : "en")} fällig" : "fällig";
            }
            if (DueSoon) return "fällig am " + Fmt.Date(DueDate);
            return "nächstes Mal " + Fmt.Month(DueDate);
        }
    }

    public string LastText => LastDone.HasValue ? "zuletzt " + Fmt.Date(LastDone.Value) : "noch kein Eintrag";
    public string Title => $"{Kind} · alle {IntervalMonths} Monate";
}

public class InventoryStats
{
    public int Devices { get; set; }
    public int Images { get; set; }
    public int Wishlist { get; set; }
    public int EurorackModules { get; set; }
    public int Cases { get; set; }
    public int TotalHp { get; set; }
    public int DevicesWithoutLinks { get; set; }
    public int DevicesWithoutImage { get; set; }
    public int Documents { get; set; }
    public int Firmware { get; set; }
    public int FirmwareUpdates { get; set; }
}

/// <summary>Bearbeitbare Zeile im Dialog (Specs, Links, Firmware).</summary>
public class EditRow
{
    public string A { get; set; } = "";
    public string B { get; set; } = "";
    public string C { get; set; } = "Aktuell";
}

/// <summary>Balken für die Statistik.</summary>
public class BarItem
{
    public string Label { get; set; } = "";
    public string ValueText { get; set; } = "";
    public double Fraction { get; set; }
    public Brush Fill { get; set; } = Brushes2.Accent;
    public GridLength FillWidth => new(Math.Max(0.001, Fraction), GridUnitType.Star);
    public GridLength RestWidth => new(Math.Max(0.001, 1 - Fraction), GridUnitType.Star);
}

// ------------------------------------------------------------ Studio-Plan / Verkabelung (ab 1.7.0)

public static class RoutingRoles
{
    public const string Patchbay = "Patchbay";
    public const string Mixer = "Mischpult";
    public const string Interface = "Audio-Interface";
    public const string MidiRouter = "MIDI-Router";
    public const string UsbHub = "USB-Hub";
    public static readonly string[] All = { Patchbay, Mixer, Interface, MidiRouter, UsbHub };

    public static string Glyph(string role) => role switch
    {
        Patchbay => "\uE8B9",
        Mixer => "\uE9E9",
        Interface => "\uE7F6",
        MidiRouter => "\uE8AB",
        UsbHub => "\uE88E",
        _ => "\uE8F1"
    };

    public static readonly string[] PatchModes = { "Normalisiert", "Halb-normalisiert", "Durchgeschleift (Thru)", "Getrennt" };
    public static readonly string[] InputSignals = { "Line mono", "Line stereo", "Mikrofon", "Instrument (Hi-Z)", "Digital" };
    public static readonly string[] MidiConnectors = { "DIN 5-polig", "TRS Typ A", "TRS Typ B", "USB-Host", "USB-Gerät", "Netzwerk" };
    public static readonly string[] OutputSignals = { "Main L/R", "Main L", "Main R", "Aux / Monitor", "Kopfhörer", "Line", "Digital" };
}

public static class SlotTypes
{
    public const string Patch = "patch";      // Patchbay-Punkt: oben (Quelle) → unten (Ziel)
    public const string Channel = "channel";  // Mischpultkanal: Eingangsquelle
    public const string Input = "input";      // Interface-Eingang: Quelle
    public const string Output = "output";    // Ausgang (Mischpult/Interface): Ziel
    public const string MidiIn = "midi_in";   // MIDI-Router-Eingang: Quelle
    public const string MidiOut = "midi_out"; // MIDI-Router-Ausgang: Ziel (Route/Kanäle in den Notizen)

    public static bool IsMidi(string t) => t is MidiIn or MidiOut;
    public static bool IsOut(string t) => t is Output or MidiOut;
}

/// <summary>Auswahl eines Geräts in Listen (Anzeige über ToString – passt zur eigenen ComboBox-Vorlage).</summary>
public sealed class DeviceChoice
{
    public long? Id { get; init; }
    public string Name { get; init; } = "";
    public override string ToString() => Name;
}

public class RoutingSlot
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string SlotType { get; set; } = SlotTypes.Patch;
    public int Number { get; set; }
    public string Label { get; set; } = "";
    public long? SourceDeviceId { get; set; }
    public string SourcePort { get; set; } = "";
    public long? TargetDeviceId { get; set; }
    public string TargetPort { get; set; } = "";
    public string Mode { get; set; } = "";
    public string Notes { get; set; } = "";

    // ---- Hilfen für die Oberfläche
    public List<DeviceChoice> Choices { get; set; }
    public string[] ModeOptions => SlotType switch
    {
        SlotTypes.Patch => RoutingRoles.PatchModes,
        SlotTypes.Output => RoutingRoles.OutputSignals,
        SlotTypes.MidiIn or SlotTypes.MidiOut => RoutingRoles.MidiConnectors,
        _ => RoutingRoles.InputSignals
    };
    public bool ShowSource => !SlotTypes.IsOut(SlotType);
    public bool ShowTarget => SlotType == SlotTypes.Patch || SlotTypes.IsOut(SlotType);
    public string NumberText => SlotType switch
    {
        SlotTypes.Patch => Number.ToString(),
        SlotTypes.Channel => "K" + Number,
        SlotTypes.Input => "E" + Number,
        SlotTypes.MidiIn => "In " + Number,
        SlotTypes.MidiOut => "Out " + Number,
        _ => "A" + Number
    };
    public string NotesHint => SlotType switch
    {
        SlotTypes.MidiOut => "Route / Kanäle / Filter, z. B. In 1 → Kanal 1–4",
        SlotTypes.MidiIn => "z. B. sendet auf Kanal 1, Clock",
        SlotTypes.Patch => "Notiz",
        _ => "Notiz"
    };
    public bool IsEmpty => string.IsNullOrWhiteSpace(Label) && SourceDeviceId == null && TargetDeviceId == null
                           && string.IsNullOrWhiteSpace(SourcePort) && string.IsNullOrWhiteSpace(TargetPort) && string.IsNullOrWhiteSpace(Notes);

    public RoutingSlot Clone() => (RoutingSlot)MemberwiseClone();
}

/// <summary>Eine Verbindung aus Sicht eines bestimmten Geräts (für die Suche „Wo hängt …?“).</summary>
public class ConnectionInfo
{
    public string Direction { get; set; } = "";
    public string OwnPort { get; set; } = "";
    public string Where { get; set; } = "";
    public string Detail { get; set; } = "";
}
