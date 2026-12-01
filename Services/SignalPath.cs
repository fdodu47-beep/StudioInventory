using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>
/// Momentaufnahme der Verkabelung (ab 1.30.0): Geräte, ihre Anschlüsse und die Kabel dazwischen. Liefert die Texte
/// für Anschlüsse („Punkt 5 oben“, „K3“, „Out L“) und verfolgt den Signalweg über Patchbays, z. B.
/// „Out 1 → PX3000 · Punkt 1 → RX1202FX · K1“.
/// </summary>
public sealed class StudioGraph
{
    private const int MaxDepth = 6;

    public Dictionary<long, Device> Devices { get; }
    public List<DevicePort> Ports { get; }
    public Dictionary<long, DevicePort> PortById { get; }
    private readonly Dictionary<long, Cable> _byOut = new();
    private readonly Dictionary<long, Cable> _byIn = new();

    public StudioGraph(IEnumerable<Device> devices, List<DevicePort> ports, IEnumerable<Cable> cables)
    {
        Devices = devices.ToDictionary(d => d.Id);
        Ports = ports;
        PortById = ports.ToDictionary(p => p.Id);
        foreach (var c in cables)
        {
            _byOut[c.OutPortId] = c;
            _byIn[c.InPortId] = c;
        }
    }

    public static StudioGraph Load() => new(App.Db.GetDevices(), App.Db.GetPorts(), App.Db.GetCables());

    public string Role(long deviceId) => Devices.TryGetValue(deviceId, out var d) ? d.RoutingRole ?? "" : "";

    public IEnumerable<DevicePort> PortsOf(long deviceId, string kind = null) =>
        Ports.Where(p => p.DeviceId == deviceId && (kind == null || p.Kind == kind)).OrderBy(p => p.Number).ThenBy(p => p.Id);

    public Cable CableAt(DevicePort p) =>
        p == null ? null : PortKinds.IsOut(p.Kind) ? _byOut.GetValueOrDefault(p.Id) : _byIn.GetValueOrDefault(p.Id);

    /// <summary>Der Anschluss am anderen Ende des Kabels (oder null).</summary>
    public DevicePort Peer(DevicePort p)
    {
        var c = CableAt(p);
        if (c == null) return null;
        return PortById.GetValueOrDefault(PortKinds.IsOut(p.Kind) ? c.InPortId : c.OutPortId);
    }

    /// <summary>Kurzer Gerätename (ohne vorangestellten Hersteller), z. B. „Protein“.</summary>
    public string DeviceName(long id, bool shortName = false)
    {
        if (!Devices.TryGetValue(id, out var d)) return "?";
        if (!shortName) return d.Name;
        var n = d.Name ?? "";
        if (!string.IsNullOrWhiteSpace(d.Manufacturer) && n.StartsWith(d.Manufacturer + " ", StringComparison.OrdinalIgnoreCase))
            n = n[(d.Manufacturer.Length + 1)..];
        return n;
    }

    /// <summary>Bezeichnung eines Anschlusses ohne Gerät, z. B. „Punkt 5 oben“, „K3“, „A1 (Main L)“ oder „Out L“.</summary>
    public string PortLabel(DevicePort p, bool withName = true)
    {
        var role = Role(p.DeviceId);
        var name = (p.Name ?? "").Trim();
        string num = (role, p.Kind) switch
        {
            (RoutingRoles.Patchbay, PortKinds.AudioIn) => Loc.F("Punkt {0} oben", p.Number),
            (RoutingRoles.Patchbay, PortKinds.AudioOut) => Loc.F("Punkt {0} unten", p.Number),
            (RoutingRoles.Mixer, PortKinds.AudioIn) => "K" + p.Number,
            (RoutingRoles.Mixer or RoutingRoles.Interface, PortKinds.AudioOut) => "A" + p.Number,
            (RoutingRoles.Interface, PortKinds.AudioIn) => "E" + p.Number,
            (RoutingRoles.MidiRouter, PortKinds.MidiIn) => "In " + p.Number,
            (RoutingRoles.MidiRouter, PortKinds.MidiOut) => "Out " + p.Number,
            (RoutingRoles.UsbHub, PortKinds.UsbHost) => "Port " + p.Number,
            (RoutingRoles.UsbHub, PortKinds.UsbDevice) => p.Number > 1 ? "Upstream " + p.Number : "Upstream",
            _ => null
        };
        if (num == null) return name.Length > 0 ? name : PortKinds.DefaultName(p.Kind, p.Number);
        return withName && name.Length > 0 ? $"{num} ({name})" : num;
    }

    /// <summary>„Gerät · Anschluss“.</summary>
    public string FullLabel(DevicePort p, bool shortName = false) => $"{DeviceName(p.DeviceId, shortName)} · {PortLabel(p)}";

    /// <summary>Station im Signalweg: Patchbay-Punkte ohne „oben/unten“, sonst wie FullLabel.</summary>
    public string Station(DevicePort p, bool shortName = false) =>
        Role(p.DeviceId) == RoutingRoles.Patchbay ? $"{DeviceName(p.DeviceId, shortName)} · {Loc.F("Punkt {0}", p.Number)}" : FullLabel(p, shortName);

    private DevicePort PatchTwin(DevicePort p)
    {
        if (Role(p.DeviceId) != RoutingRoles.Patchbay || PortKinds.IsMidi(p.Kind)) return null;
        var top = p.Kind == PortKinds.AudioIn ? p : Ports.FirstOrDefault(x => x.DeviceId == p.DeviceId && x.Kind == PortKinds.AudioIn && x.Number == p.Number);
        if (top != null && top.Mode == "Getrennt") return null;
        var kind = p.Kind == PortKinds.AudioIn ? PortKinds.AudioOut : PortKinds.AudioIn;
        return Ports.FirstOrDefault(x => x.DeviceId == p.DeviceId && x.Kind == kind && x.Number == p.Number);
    }

    public bool IsSeparated(DevicePort p)
    {
        if (Role(p.DeviceId) != RoutingRoles.Patchbay) return false;
        var top = p.Kind == PortKinds.AudioIn ? p : Ports.FirstOrDefault(x => x.DeviceId == p.DeviceId && x.Kind == PortKinds.AudioIn && x.Number == p.Number);
        return top?.Mode == "Getrennt";
    }

    /// <summary>Stationen ab einem Ausgang: wohin das Signal läuft (über Patchbays hinweg).</summary>
    public List<string> Downstream(DevicePort outPort, bool shortNames = false)
    {
        var list = new List<string>();
        var p = outPort;
        for (int i = 0; i < MaxDepth && p != null; i++)
        {
            var next = Peer(p);
            if (next == null) break;
            list.Add(Station(next, shortNames));
            p = PatchTwin(next);
        }
        return list;
    }

    /// <summary>Stationen ab einem Eingang: woher das Signal kommt (nächste zuerst).</summary>
    public List<string> Upstream(DevicePort inPort, bool shortNames = false)
    {
        var list = new List<string>();
        var p = inPort;
        for (int i = 0; i < MaxDepth && p != null; i++)
        {
            var prev = Peer(p);
            if (prev == null) break;
            list.Add(Station(prev, shortNames));
            p = PatchTwin(prev);
        }
        return list;
    }

    /// <summary>„→ A → B“ bzw. „← A ← B“ oder leer.</summary>
    public static string Arrow(List<string> stations, bool forward) =>
        stations.Count == 0 ? "" : (forward ? "→ " : "← ") + string.Join(forward ? " → " : " ← ", stations);

    /// <summary>Geräte, die im Studio-Plan zur Auswahl stehen.</summary>
    public IEnumerable<Device> PlanDevices() => Devices.Values
        .Where(d => d.PlanVisible && (d.Status != Catalog.StatusSold) && (!d.IsWishlist || !string.IsNullOrEmpty(d.RoutingRole) || Ports.Any(p => p.DeviceId == d.Id)))
        .OrderBy(d => string.IsNullOrEmpty(d.RoutingRole) ? 1 : 0)
        .ThenBy(d => d.Category == Catalog.EurorackCategory)
        .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase);

    /// <summary>Auswahl für ein Kabel an Anschluss <paramref name="own"/>: Anschlüsse der passenden Gegenseite eines Geräts,
    /// belegte mit Hinweis, dazu „Neuen Anschluss anlegen …“ (nicht bei Studio-Plan-Geräten mit festen Nummern).</summary>
    public List<PortChoice> ChoicesFor(long deviceId, string wantedKind, long? ownPortId)
    {
        var list = new List<PortChoice>();
        foreach (var p in PortsOf(deviceId, wantedKind))
        {
            var peer = Peer(p);
            bool free = peer == null || peer.Id == ownPortId;
            var text = PortLabel(p);
            if (!free) text += "  ·  " + Loc.F("belegt: {0}", FullLabel(peer, true));
            list.Add(new PortChoice { Id = p.Id, Text = text, Free = free });
        }
        if (!HubPorts.IsNumbered(Role(deviceId), wantedKind)) list.Add(new PortChoice { Id = null, Text = Loc.T("➕  Neuen Anschluss anlegen …"), CreatesNew = true });
        return list;
    }
}
