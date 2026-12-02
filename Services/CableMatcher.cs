using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>
/// Abgleich Kabelbestand ↔ Studio-Plan (ab 1.33.0). Jede Verbindung im Studio-Plan braucht ein Kabel: fest zugewiesen
/// oder automatisch ein passender Typ aus dem Bestand (nach den Buchsen beider Seiten). Netzkabel zählen über die
/// Zuordnung am Gerät. Ergebnis: belegte Menge je Typ, Status je Verbindung, fehlende Kabel je Steckerpaar und
/// Verbindungen ohne Buchsenangabe.
/// </summary>
public sealed class CableMatcher
{
    public enum State { Assigned, Auto, Missing, Unknown }

    public sealed class Link
    {
        public Cable Cable { get; init; }
        public DevicePort Out { get; init; }
        public DevicePort In { get; init; }
        public string Text { get; init; } = "";
        public string[] FitsOut { get; init; } = Array.Empty<string>();
        public string[] FitsIn { get; init; } = Array.Empty<string>();
        /// <summary>Bevorzugtes Steckerpaar, z. B. „Klinke 6,3 mono ↔ XLR“; leer bei unbekannter Buchse.</summary>
        public string Pair { get; init; } = "";
        public string PlugOut { get; init; } = "";
        public string PlugIn { get; init; } = "";
        public CableType Type { get; set; }
        public State State { get; set; }
        public bool IsPower { get; init; }
        public Device PowerDevice { get; init; }
    }

    public sealed class Shortfall
    {
        public string Pair { get; init; } = "";
        public string PlugA { get; init; } = "";
        public string PlugB { get; init; } = "";
        public double? Length { get; init; }
        public int Count { get; set; }
        public List<string> Where { get; } = new();
    }

    public List<CableType> Types { get; }
    public List<Link> Links { get; } = new();
    public Dictionary<long, int> Used { get; } = new();
    public List<Shortfall> Missing { get; } = new();
    public List<Link> Unknown => Links.Where(l => l.State == State.Unknown).ToList();

    public int UsedOf(CableType t) => Used.GetValueOrDefault(t.Id);
    public int FreeOf(CableType t) => Math.Max(0, t.Quantity - UsedOf(t));

    public CableMatcher(StudioGraph g, List<CableType> types)
    {
        Types = types;
        var byId = types.ToDictionary(t => t.Id);

        // Verbindungen aus dem Studio-Plan
        foreach (var p in g.Ports.Where(p => PortKinds.IsOut(p.Kind)))
        {
            var cable = g.CableAt(p);
            if (cable == null || !g.PortById.TryGetValue(cable.InPortId, out var inPort)) continue;
            var fo = Plugs.Fits(p.Socket);
            var fi = Plugs.Fits(inPort.Socket);
            var (po, pi) = Prefer(fo, fi);
            Links.Add(new Link
            {
                Cable = cable, Out = p, In = inPort,
                Text = $"{g.FullLabel(p)} → {g.FullLabel(inPort)}",
                FitsOut = fo, FitsIn = fi, PlugOut = po, PlugIn = pi,
                Pair = po.Length > 0 && pi.Length > 0 ? Plugs.PairKey(po, pi) : "",
                Type = cable.CableTypeId is long id && byId.TryGetValue(id, out var t) ? t : null
            });
        }
        // Netzkabel je Gerät
        foreach (var d in g.Devices.Values.Where(d => d.PowerCableTypeId != null && d.Status != Catalog.StatusSold && !d.IsWishlist))
        {
            var t = byId.GetValueOrDefault(d.PowerCableTypeId.Value);
            if (t == null) continue;
            Links.Add(new Link
            {
                IsPower = true, PowerDevice = d, Type = t, Text = Loc.F("Netzkabel: {0}", d.Name),
                FitsOut = new[] { t.PlugA }, FitsIn = new[] { t.PlugB }, PlugOut = t.PlugA, PlugIn = t.PlugB, Pair = Plugs.PairKey(t.PlugA, t.PlugB)
            });
        }

        // 1. feste Zuordnungen
        foreach (var l in Links.Where(l => l.Type != null))
        {
            Used[l.Type.Id] = UsedOf(l.Type) + 1;
            l.State = UsedOf(l.Type) <= l.Type.Quantity ? State.Assigned : State.Missing;
            if (l.State == State.Missing) AddMissing(l.Pair, l.Type.PlugA, l.Type.PlugB, l.Type.Length, l.Text);
        }
        // 2. automatisch aus dem Bestand
        foreach (var l in Links.Where(l => l.Type == null))
        {
            if (l.FitsOut.Length == 0 || l.FitsIn.Length == 0) { l.State = State.Unknown; continue; }
            var pick = types.Where(t => t.Matches(l.FitsOut, l.FitsIn) && FreeOf(t) > 0)
                            .OrderBy(t => (t.PlugA == l.PlugOut && t.PlugB == l.PlugIn) || (t.PlugA == l.PlugIn && t.PlugB == l.PlugOut) ? 0 : 1)
                            .ThenBy(t => t.Length ?? double.MaxValue).FirstOrDefault();
            if (pick != null)
            {
                l.Type = pick;
                l.State = State.Auto;
                Used[pick.Id] = UsedOf(pick) + 1;
            }
            else
            {
                l.State = State.Missing;
                AddMissing(l.Pair, l.PlugOut, l.PlugIn, null, l.Text);
            }
        }
        Missing.Sort((a, b) => b.Count != a.Count ? b.Count.CompareTo(a.Count) : string.CompareOrdinal(a.Pair, b.Pair));
    }

    private void AddMissing(string pair, string a, string b, double? length, string where)
    {
        var key = pair + (length is double l ? $"|{l}" : "");
        var m = Missing.FirstOrDefault(x => x.Pair + (x.Length is double xl ? $"|{xl}" : "") == key);
        if (m == null)
        {
            m = new Shortfall { Pair = pair, PlugA = a, PlugB = b, Length = length };
            Missing.Add(m);
        }
        m.Count++;
        m.Where.Add(where);
    }

    /// <summary>Bevorzugte Stecker beider Seiten: bei Kombi-Buchsen derselbe Stecker wie auf der anderen Seite.</summary>
    private static (string, string) Prefer(string[] a, string[] b)
    {
        if (a.Length == 0 || b.Length == 0) return (a.FirstOrDefault() ?? "", b.FirstOrDefault() ?? "");
        var common = a.Intersect(b).FirstOrDefault();
        if (a.Length > 1 && b.Length == 1) return (a.Contains(b[0]) ? b[0] : a[0], b[0]);
        if (b.Length > 1 && a.Length == 1) return (a[0], b.Contains(a[0]) ? a[0] : b[0]);
        if (common != null) return (common, common);
        return (a[0], b[0]);
    }

    public int TotalStock => Types.Sum(t => t.Quantity);
    public int TotalUsed => Types.Sum(t => Math.Min(t.Quantity, UsedOf(t)));
    public int TotalMissing => Missing.Sum(m => m.Count);
}
