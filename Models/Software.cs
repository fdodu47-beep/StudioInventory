using System.Globalization;
using System.Windows.Media;

namespace FUStudioInventar.Models;

/// <summary>Auswahllisten für Software.</summary>
public static class SoftwareCatalog
{
    public static readonly string[] Types =
        { "DAW", "Plugin-Instrument", "Plugin-Effekt", "Sample-Library", "Editor / Librarian", "Treiber", "Utility", "Sonstiges" };
    public static readonly string[] Formats = { "", "VST3", "VST3 / AU", "VST3 / AU / AAX", "CLAP / VST3", "AAX", "Standalone", "Standalone + Plugin", "Kontakt-Library" };
    public static readonly string[] LicenseTypes = { "Kauf", "Abo", "Kostenlos", "Bundle-Beigabe", "Crossgrade / Upgrade" };
    public static readonly string[] Managers =
    {
        "", "iLok", "Native Access", "Steinberg Download Assistant", "Arturia Software Center", "Plugin Alliance Installation Manager",
        "Waves Central", "Spitfire Audio App", "Splice", "Ableton-Konto", "Novation Components", "Herstellerkonto", "Seriennummer / Keyfile"
    };
    public static readonly string[] Statuses = { "Aktiv", "Nicht installiert", "Nicht registriert", "Abgelaufen", "Verkauft" };
    public static readonly string[] Computers = { "pc-mucke", "pc-athome", "Laptop" };
}

public class Software
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Type { get; set; } = "Plugin-Instrument";
    public string Format { get; set; } = "";
    /// <summary>Freie Kategorie, z. B. Synth, Reverb, Kompressor, Amp-Sim.</summary>
    public string Category { get; set; } = "";
    public string Version { get; set; } = "";
    public string Status { get; set; } = "Aktiv";

    public string LicenseType { get; set; } = "Kauf";
    public string LicenseKey { get; set; } = "";
    public string LicenseManager { get; set; } = "";
    public string AccountEmail { get; set; } = "";
    public int? ActivationsTotal { get; set; }
    public int? ActivationsUsed { get; set; }
    public bool Transferable { get; set; }
    public string SubscriptionRenewal { get; set; } = "";
    public double? SubscriptionCostYear { get; set; }
    public int? CancelNoticeDays { get; set; }

    public string PurchaseDate { get; set; } = "";
    public string Dealer { get; set; } = "";
    public double? Price { get; set; }
    public string FreeUpdatesUntil { get; set; } = "";

    /// <summary>Kommagetrennte Rechnernamen.</summary>
    public string InstalledOn { get; set; } = "";
    public string InstallPath { get; set; } = "";
    public double? SizeGb { get; set; }
    public string DownloadUrl { get; set; } = "";
    public string InstallerPath { get; set; } = "";
    public string Requirements { get; set; } = "";

    /// <summary>Erstes verknüpftes Gerät (Kompatibilität); alle Geräte in <see cref="DeviceIds"/>.</summary>
    public long? DeviceId { get; set; }
    /// <summary>Namen aller verknüpften Geräte, kommagetrennt.</summary>
    public string DeviceName { get; set; } = "";
    /// <summary>Alle verknüpften Geräte (ab 1.23.0 mehrere möglich, z. B. ein Treiber für zwei Geräte).</summary>
    public List<long> DeviceIds { get; set; } = new();
    public List<string> DeviceNames { get; set; } = new();
    public bool IsDriver => Type == "Treiber";
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // ---- abgeleitet
    public bool IsSubscription => LicenseType == "Abo";
    public bool IsUnregistered => Status == "Nicht registriert";

    public DateTime? RenewalDate => Fmt.FlexDateStart(SubscriptionRenewal);
    /// <summary>Spätester Kündigungstermin (Verlängerung minus Kündigungsfrist).</summary>
    public DateTime? CancelBy => RenewalDate?.AddDays(-(CancelNoticeDays ?? 0));

    public string Subtitle => string.Join("  ·  ", new[] { Manufacturer, Type, Format, string.IsNullOrWhiteSpace(Version) ? "" : "v" + Version.TrimStart('v', 'V') }
        .Where(x => !string.IsNullOrWhiteSpace(x)));

    public string LicenseText
    {
        get
        {
            var parts = new List<string> { LicenseType };
            if (!string.IsNullOrWhiteSpace(LicenseManager)) parts.Add(LicenseManager);
            if (ActivationsTotal is > 0) parts.Add($"{ActivationsUsed ?? 0}/{ActivationsTotal} Aktivierungen");
            return string.Join("  ·  ", parts);
        }
    }

    public string RenewalText
    {
        get
        {
            if (!IsSubscription || RenewalDate is not DateTime r) return "";
            int days = (r.Date - DateTime.Today).Days;
            var cost = SubscriptionCostYear is > 0 ? $"  ·  {Fmt.Price(SubscriptionCostYear)}/Jahr" : "";
            return days < 0 ? $"Abo abgelaufen am {r:dd.MM.yyyy}" : $"verlängert sich am {r:dd.MM.yyyy} (in {days} Tagen){cost}";
        }
    }

    public string InstalledText => string.IsNullOrWhiteSpace(InstalledOn) ? "nicht installiert" : InstalledOn.Replace(",", ", ");

    public Brush StatusBrush => Status switch
    {
        "Aktiv" => Brushes2.Success,
        "Nicht registriert" => Brushes2.Warning,
        "Abgelaufen" => Brushes2.Danger,
        _ => Brushes2.Grey
    };

    public string TypeGlyph => Type switch
    {
        "DAW" => "",
        "Plugin-Instrument" => "",
        "Plugin-Effekt" => "",
        "Sample-Library" => "",
        "Editor / Librarian" => "",
        "Treiber" => "",
        "Utility" => "",
        _ => ""
    };

    public string PriceText => Price.HasValue ? Fmt.Price(Price) : (LicenseType == "Kostenlos" ? "kostenlos" : "–");
}

public class SoftwareDocument
{
    public long Id { get; set; }
    public long SoftwareId { get; set; }
    public string Title { get; set; } = "";
    public string Path { get; set; } = "";
    public string DocType { get; set; } = "Rechnung";
    public DateTime AddedAt { get; set; } = DateTime.Now;
}

public class SoftwareLink
{
    public long Id { get; set; }
    public long SoftwareId { get; set; }
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
}
