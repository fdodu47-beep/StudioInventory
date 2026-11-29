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
    /// <summary>Haupt-Installer (Windows bzw. erster Eintrag); alle Installer in <see cref="Installers"/>.</summary>
    public string InstallerPath { get; set; } = "";
    /// <summary>Alle Installer (ab 1.27.0), z. B. Windows und macOS.</summary>
    public List<SoftwareInstaller> Installers { get; set; } = new();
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
            return days < 0 ? $"Abo abgelaufen am {Fmt.Date(r)}" : $"verlängert sich am {Fmt.Date(r)} (in {days} Tagen){cost}";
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

/// <summary>Installer-Datei einer Software für eine Plattform (ab 1.27.0).</summary>
public class SoftwareInstaller
{
    public long Id { get; set; }
    public long SoftwareId { get; set; }
    public string Path { get; set; } = "";
    /// <summary>Von Hand gewählte Plattform; leer = an Endung bzw. Dateiname erkannt, „-“ = alle Plattformen.</summary>
    public string PlatformOverride { get; set; } = "";
    public string Version { get; set; } = "";
    public DateTime AddedAt { get; set; } = DateTime.Now;

    public string Platform => string.IsNullOrWhiteSpace(PlatformOverride) ? InstallerPlatforms.Detect(Path)
                            : PlatformOverride == "-" ? InstallerPlatforms.Any : PlatformOverride;
    public string FileName => System.IO.Path.GetFileName(Path ?? "");
    public string VersionText => !string.IsNullOrWhiteSpace(Version) ? Version : FwVersion.FromFileName(Path ?? "") ?? "";
    /// <summary>„Installer (macOS)“ bzw. „Installer“, wenn die Plattform offen ist (deutscher Text, Übersetzung über Loc).</summary>
    public string Label => InstallerPlatforms.Label(Platform);
}

/// <summary>Plattformen für Installer und ihre Erkennung.</summary>
public static class InstallerPlatforms
{
    public const string Windows = "Windows", MacOS = "macOS", Linux = "Linux", Any = "";
    public static readonly string[] All = { Windows, MacOS, Linux, Any };

    /// <summary>Plattform aus Endung bzw. Dateiname: .exe/.msi → Windows, .dmg/.pkg → macOS, .deb/.rpm/.AppImage → Linux;
    /// bei .zip/.iso usw. entscheiden Hinweise im Namen (mac, osx, win, linux); sonst leer (alle bzw. unbekannt).</summary>
    public static string Detect(string path)
    {
        var name = System.IO.Path.GetFileName(path ?? "").ToLowerInvariant();
        var ext = System.IO.Path.GetExtension(name);
        switch (ext)
        {
            case ".exe": case ".msi": case ".msix": case ".appx": return Windows;
            case ".dmg": case ".pkg": case ".mpkg": return MacOS;
            case ".deb": case ".rpm": case ".appimage": case ".snap": case ".flatpak": return Linux;
        }
        var stem = System.Text.RegularExpressions.Regex.Replace(System.IO.Path.GetFileNameWithoutExtension(name), @"[^a-z0-9]+", " ");
        bool Has(string rx) => System.Text.RegularExpressions.Regex.IsMatch(" " + stem + " ", rx);
        if (Has(@"\s(mac|macos|osx|darwin|apple|universal\s?mac)\s") || stem.Contains("macos") || stem.Contains("osx")) return MacOS;
        if (Has(@"\s(win|win32|win64|windows|x64\s?win)\s") || stem.Contains("windows")) return Windows;
        if (Has(@"\s(linux|ubuntu|debian)\s")) return Linux;
        return Any;
    }

    /// <summary>Plattform eines Rechners nach seinem Namen (enthält „mac“ → macOS, „linux“ → Linux, sonst Windows).</summary>
    public static string OfComputer(string computer)
    {
        var c = (computer ?? "").ToLowerInvariant();
        if (c.Contains("mac")) return MacOS;
        if (c.Contains("linux") || c.Contains("ubuntu")) return Linux;
        return Windows;
    }

    public static string Label(string platform) => string.IsNullOrEmpty(platform) ? "Installer" : $"Installer ({platform})";
    public static string Name(string platform) => string.IsNullOrEmpty(platform) ? "Alle Plattformen" : platform;
    public static int Order(string platform) => platform switch { Windows => 0, MacOS => 1, Linux => 2, _ => 3 };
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
