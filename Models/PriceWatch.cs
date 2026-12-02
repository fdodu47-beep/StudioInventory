namespace FUStudioInventar.Models;

/// <summary>Gefundenes Angebot zu einem Wunsch (Shop oder Kleinanzeigen).</summary>
public class PriceOffer
{
    public const string SourceShop = "shop";
    public const string SourceKleinanzeigen = "ka";

    /// <summary>Alarm: Preis bei/unter dem Zielpreis.</summary>
    public const string AlarmTarget = "ziel";
    /// <summary>Alarm: Preis gesunken.</summary>
    public const string AlarmDrop = "gesunken";
    /// <summary>Alarm: neue Kleinanzeige.</summary>
    public const string AlarmNew = "neu";

    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string Source { get; set; } = SourceShop;
    public string Shop { get; set; } = "";
    public string Url { get; set; } = "";
    public string Title { get; set; } = "";
    public double? Price { get; set; }
    public string PriceText { get; set; } = "";
    public double? PrevPrice { get; set; }
    public string Location { get; set; } = "";
    public bool Shipping { get; set; }
    public string Posted { get; set; } = "";
    public string FirstSeen { get; set; } = "";
    public string LastSeen { get; set; } = "";
    public bool Active { get; set; } = true;
    public bool Hidden { get; set; }
    public string Alarm { get; set; } = "";

    public bool IsKleinanzeigen => Source == SourceKleinanzeigen;
    public bool HasAlarm => !string.IsNullOrEmpty(Alarm) && !Hidden && Active;

    public static int AlarmRank(string a) => a switch { AlarmTarget => 3, AlarmDrop => 2, AlarmNew => 1, _ => 0 };
}

/// <summary>Einstellungen des Preisalarms je Wunsch.</summary>
public class PriceWatchSettings
{
    public long DeviceId { get; set; }
    public bool Enabled { get; set; } = true;
    /// <summary>Eigener Suchbegriff (leer = Hersteller + Name).</summary>
    public string Query { get; set; } = "";
    /// <summary>Zusätzliche Ausschlusswörter, durch Komma getrennt.</summary>
    public string Exclude { get; set; } = "";
    public string LastCheck { get; set; } = "";
}
