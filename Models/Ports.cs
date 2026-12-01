namespace FUStudioInventar.Models;

// ------------------------------------------------------------ Anschlüsse und Verbindungen (ab 1.30.0)

/// <summary>Arten von Anschlüssen eines Geräts.</summary>
public static class PortKinds
{
    public const string AudioOut = "aout";
    public const string AudioIn = "ain";
    public const string MidiOut = "mout";   // MIDI Out und MIDI Thru
    public const string MidiIn = "min";
    public const string UsbHost = "uhost";  // USB-Port eines Hubs bzw. Rechners (Typ A)
    public const string UsbDevice = "udev"; // USB-Anschluss eines Geräts (Typ B/C, Upstream des Hubs)

    public static readonly string[] All = { AudioOut, AudioIn, MidiOut, MidiIn, UsbDevice, UsbHost };

    /// <summary>„Ausgang“ im Sinne der Kabelrichtung: Audio/MIDI-Out und USB-Ports von Hub/Rechner.</summary>
    public static bool IsOut(string k) => k is AudioOut or MidiOut or UsbHost;
    public static bool IsMidi(string k) => k is MidiIn or MidiOut;
    public static bool IsUsb(string k) => k is UsbHost or UsbDevice;

    /// <summary>Gegenstück für eine Verbindung: Ausgang ↔ Eingang derselben Signalart.</summary>
    public static string Counterpart(string k) => k switch
    {
        AudioOut => AudioIn,
        AudioIn => AudioOut,
        MidiOut => MidiIn,
        UsbHost => UsbDevice,
        UsbDevice => UsbHost,
        _ => MidiOut
    };

    public static string Title(string k) => k switch
    {
        AudioOut => "Audio-Ausgänge",
        AudioIn => "Audio-Eingänge",
        MidiOut => "MIDI-Ausgänge (Out / Thru)",
        UsbDevice => "USB-Anschluss des Geräts",
        UsbHost => "USB-Ports (Hub / Rechner)",
        _ => "MIDI-Eingänge"
    };

    /// <summary>Vorgabe-Bezeichnung, wenn kein Name angegeben ist.</summary>
    public static string DefaultName(string k, int n) => k switch
    {
        AudioOut => n > 0 ? $"Out {n}" : "Out",
        AudioIn => n > 0 ? $"In {n}" : "In",
        MidiOut => n > 1 ? $"MIDI Out {n}" : "MIDI Out",
        UsbDevice => n > 1 ? $"USB {n}" : "USB",
        UsbHost => $"USB {Math.Max(1, n)}",
        _ => n > 1 ? $"MIDI In {n}" : "MIDI In"
    };

    public static readonly string[] AudioOutSignals = { "Line mono", "Line stereo", "Main L/R", "Main L", "Main R", "Aux / Monitor", "Kopfhörer", "Digital", "CV / Gate" };
    public static readonly string[] AudioInSignals = { "Line mono", "Line stereo", "Mikrofon", "Instrument (Hi-Z)", "Digital", "CV / Gate" };
    public static readonly string[] MidiConnectors = { "DIN 5-polig", "TRS Typ A", "TRS Typ B", "USB-Host", "USB-Gerät", "Netzwerk" };
    public static readonly string[] UsbHostTypes = { "USB-A", "USB-C", "USB-A 3.x", "USB-C 3.x" };
    public static readonly string[] UsbDeviceTypes = { "USB-B", "USB-C", "Micro-USB", "Mini-USB", "USB-B 3.x" };

    /// <summary>Auswahl für „Art“ (Audio) bzw. „Buchse“ (MIDI).</summary>
    public static string[] Signals(string k) => k switch
    {
        AudioOut => AudioOutSignals,
        AudioIn => AudioInSignals,
        UsbHost => UsbHostTypes,
        UsbDevice => UsbDeviceTypes,
        _ => MidiConnectors
    };
}

/// <summary>Ein Anschluss eines Geräts (Buchse): Audio-Ein-/Ausgang oder MIDI-In/-Out.</summary>
public class DevicePort
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string Kind { get; set; } = PortKinds.AudioOut;
    /// <summary>Laufende Nummer je Art (Patchbay-Punkt, Mischpult-Kanal …).</summary>
    public int Number { get; set; }
    /// <summary>Bezeichnung, z. B. „Out L“, „Main L“ oder die Beschriftung eines Patchbay-Punkts.</summary>
    public string Name { get; set; } = "";
    /// <summary>Art des Signals (Line, Mikrofon …) bzw. MIDI-Buchse.</summary>
    public string Signal { get; set; } = "";
    /// <summary>Nur Patchbay (am Eingang „oben“): Normalisiert, Halb-normalisiert, Durchgeschleift, Getrennt.</summary>
    public string Mode { get; set; } = "";
    public string Notes { get; set; } = "";

    public DevicePort Clone() => (DevicePort)MemberwiseClone();
}

/// <summary>Eine Kabelverbindung: Ausgang → Eingang.</summary>
public class Cable
{
    public long Id { get; set; }
    public long OutPortId { get; set; }
    public long InPortId { get; set; }
    public string Notes { get; set; } = "";
}

/// <summary>Auswahl eines Anschlusses in Listen.</summary>
public sealed class PortChoice
{
    public long? Id { get; init; }
    public string Text { get; init; } = "";
    /// <summary>true: Eintrag „Neuen Anschluss anlegen …“.</summary>
    public bool CreatesNew { get; init; }
    public bool Free { get; init; } = true;
    public override string ToString() => Text;
}

/// <summary>Welche Anschlussarten eine Funktion im Studio-Plan nummeriert (Eingänge, Ausgänge). Bei der Patchbay
/// gehören Eingang „oben“ und Ausgang „unten“ mit derselben Nummer zum selben Punkt.</summary>
public static class HubPorts
{
    public static (string In, string Out) Kinds(string role) => role switch
    {
        RoutingRoles.MidiRouter => (PortKinds.MidiIn, PortKinds.MidiOut),
        RoutingRoles.UsbHub => (PortKinds.UsbDevice, PortKinds.UsbHost),
        _ => (PortKinds.AudioIn, PortKinds.AudioOut)
    };

    /// <summary>true, wenn der Anschluss eines Geräts mit dieser Funktion nummeriert verwaltet wird.</summary>
    public static bool IsNumbered(string role, string kind)
    {
        if (string.IsNullOrEmpty(role)) return false;
        var (a, b) = Kinds(role);
        return kind == a || kind == b;
    }
}

// ------------------------------------------------------------ 19"-Racks und Steckdosenleisten (ab 1.30.0)

/// <summary>Ein 19"-Rack mit einer Anzahl Höheneinheiten (HE), gezählt von oben.</summary>
public class Rack
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public int Units { get; set; } = 12;
    public string Notes { get; set; } = "";
    public override string ToString() => $"{Name} ({Units} HE)";
}

/// <summary>Eine Steckdosenleiste, optional in einem Rack (dann mit eigener Höheneinheit).</summary>
public class PowerStrip
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public int Sockets { get; set; } = 8;
    public long? RackId { get; set; }
    /// <summary>Höheneinheit im Rack (von oben, 1-basiert) oder null, z. B. hinten bzw. seitlich montiert.</summary>
    public int? RackUnit { get; set; }
    public string Notes { get; set; } = "";
    public override string ToString() => Name;
}
