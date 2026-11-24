using System.Globalization;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>Berechnet fällige Wartungen aus Einträgen und Erinnerungen.</summary>
public static class MaintenanceService
{
    /// <summary>Allgemeine Saitenwechsel-Erinnerung für Saiteninstrumente in Monaten (0 = aus). Standard: 6.</summary>
    public static int StringsDefaultMonths
    {
        get => int.TryParse(App.Db.GetMeta("maint_strings_months"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n >= 0 ? n : 6;
        set => App.Db.SetMeta("maint_strings_months", Math.Max(0, value).ToString(CultureInfo.InvariantCulture));
    }

    private static bool IsOwned(Device d) => !d.IsWishlist && d.Status != Catalog.StatusSold;

    /// <summary>Alle aktiven Erinnerungen (geräteeigene + allgemeine Saitenwechsel-Erinnerung) mit Fälligkeit.</summary>
    public static List<MaintenanceDue> Compute(IEnumerable<Device> devices, List<MaintenanceEntry> entries,
                                               List<MaintenanceReminder> reminders, int? stringsDefault = null)
    {
        int general = stringsDefault ?? StringsDefaultMonths;
        var byDevice = reminders.GroupBy(r => r.DeviceId).ToDictionary(g => g.Key, g => g.ToList());
        var lastDone = entries
            .GroupBy(e => (e.DeviceId, e.Kind))
            .ToDictionary(g => g.Key, g => g.Select(e => e.DateValue).Where(d => d.HasValue).Max());

        var result = new List<MaintenanceDue>();
        foreach (var d in devices.Where(IsOwned))
        {
            var own = byDevice.TryGetValue(d.Id, out var l) ? l : new List<MaintenanceReminder>();
            var active = own.Where(r => r.IntervalMonths > 0).Select(r => (r.Kind, r.IntervalMonths, General: false)).ToList();
            if (general > 0 && MaintenanceKinds.IsStringInstrument(d) && !own.Any(r => r.Kind == MaintenanceKinds.Strings))
                active.Add((MaintenanceKinds.Strings, general, true));

            foreach (var (kind, months, isGeneral) in active)
            {
                lastDone.TryGetValue((d.Id, kind), out var last);
                // Ohne Eintrag: ab Kaufdatum, sonst ab Erfassung des Geräts
                var start = last ?? Fmt.FlexDateStart(d.PurchaseDate) ?? d.CreatedAt;
                result.Add(new MaintenanceDue
                {
                    Device = d,
                    Kind = kind,
                    IntervalMonths = months,
                    LastDone = last,
                    DueDate = start.Date.AddMonths(months),
                    IsGeneral = isGeneral,
                });
            }
        }
        return result.OrderBy(r => r.DueDate).ToList();
    }

    public static List<MaintenanceDue> ForDevice(DeviceDetails det) =>
        Compute(new[] { det.Device }, det.Maintenance, det.Reminders);

    public static List<MaintenanceDue> AllDue(int horizonDays = 30)
    {
        var all = Compute(App.Db.GetDevices(), App.Db.GetMaintenance(), App.Db.GetReminders());
        return all.Where(x => x.DueDate.Date <= DateTime.Today.AddDays(horizonDays)).ToList();
    }
}
