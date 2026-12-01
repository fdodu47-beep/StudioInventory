using System.Text.RegularExpressions;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>
/// Durchgehender Signalweg über Patchbays (ab 1.29.1): Von einem Patchbay-Punkt aus wird verfolgt, wohin das Signal
/// weiterläuft (unten → Ziel bzw. ein Mischpult-Kanal/Interface-Eingang mit der Patchbay als Quelle) bzw. woher es kommt.
/// Beispiel: „Out L → Patchbay · Punkt 5 → Mischpult · K5“.
/// </summary>
public static class SignalPath
{
    private const int MaxDepth = 4;

    /// <summary>Nummer aus einer Anschluss-Bezeichnung wie „Punkt 5“, „5“ oder „Ch 05“ (sonst null).</summary>
    public static int? PortNumber(string port)
    {
        var m = Regex.Match(port ?? "", @"\d+");
        return m.Success && int.TryParse(m.Value, out var n) ? n : null;
    }

    private static bool Separated(RoutingSlot s) => s.SlotType == SlotTypes.Patch && s.Mode == "Getrennt";

    /// <summary>Text für einen Anschluss eines Studio-Plan-Geräts, z. B. „Patchbay · Punkt 5“ oder „Mischpult · K5“.</summary>
    public static string Place(RoutingSlot s, Func<long, string> name)
    {
        var host = name(s.DeviceId);
        var t = s.SlotType == SlotTypes.Patch ? Loc.F("Punkt {0}", s.Number) : s.NumberText;
        var lbl = string.IsNullOrWhiteSpace(s.Label) ? "" : $" „{s.Label}“";
        return $"{host} · {t}{lbl}";
    }

    /// <summary>Wohin ein Signal weiterläuft, das in Anschluss <paramref name="s"/> hineingeht (Liste von Stationen).</summary>
    public static List<string> Downstream(RoutingSlot s, IReadOnlyList<RoutingSlot> all, Func<long, string> name, int depth = 0)
    {
        var result = new List<string>();
        if (depth >= MaxDepth || s.SlotType != SlotTypes.Patch || Separated(s)) return result;
        if (s.TargetDeviceId is long t)
        {
            result.Add(name(t) + (string.IsNullOrWhiteSpace(s.TargetPort) ? "" : " · " + s.TargetPort));
            return result;
        }
        // ein anderes Studio-Plan-Gerät hat diese Patchbay (Punkt n) als Quelle eingetragen
        var next = all.FirstOrDefault(x => x.SourceDeviceId == s.DeviceId && x.DeviceId != s.DeviceId && PortNumber(x.SourcePort) == s.Number);
        if (next != null)
        {
            result.Add(Place(next, name));
            result.AddRange(Downstream(next, all, name, depth + 1));
        }
        return result;
    }

    /// <summary>Woher ein Signal kommt, das aus Anschluss <paramref name="s"/> herausgeht (Stationen, nächste zuerst).</summary>
    public static List<string> Upstream(RoutingSlot s, IReadOnlyList<RoutingSlot> all, Func<long, string> name, int depth = 0)
    {
        var result = new List<string>();
        if (depth >= MaxDepth || s.SlotType != SlotTypes.Patch || Separated(s)) return result;
        if (s.SourceDeviceId is long src)
        {
            result.Add(name(src) + (string.IsNullOrWhiteSpace(s.SourcePort) ? "" : " · " + s.SourcePort));
            return result;
        }
        var prev = all.FirstOrDefault(x => x.TargetDeviceId == s.DeviceId && x.DeviceId != s.DeviceId && PortNumber(x.TargetPort) == s.Number);
        if (prev != null)
        {
            result.Add(Place(prev, name));
            result.AddRange(Upstream(prev, all, name, depth + 1));
        }
        return result;
    }

    /// <summary>„→ A → B“ bzw. „← A ← B“ oder leer.</summary>
    public static string Arrow(List<string> stations, bool forward) =>
        stations.Count == 0 ? "" : (forward ? "→ " : "← ") + string.Join(forward ? " → " : " ← ", stations);
}
