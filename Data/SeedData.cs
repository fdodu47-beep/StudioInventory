using StudioInventory.Models;

namespace StudioInventory.Data;

/// <summary>Beispieldaten beim allerersten Start (können einfach gelöscht werden).</summary>
public static class SeedData
{
    /// <summary>Namen der Demo-Geräte – daran wird ein Inventar erkannt, das nur aus den Demo-Daten besteht.</summary>
    public static readonly string[] DemoNames = { "Waldorf Protein", "Behringer CRAVE", "Behringer EDGE", "Novation Circuit Tracks", "Korg Volca Bass", "Behringer UMC204HD", "Make Noise Maths", "Mutable Instruments Rings", "Mutable Instruments Veils", "Doepfer A-110-1 VCO", "Korg Opsix SE", "Elektron Syntakt", "Mutable Instruments Plaits" };

    public static void SeedIfEmpty(Database db)
    {
        if (db.GetMeta("seeded") == "1") return;
        if (db.GetDevices().Count > 0) { db.SetMeta("seeded", "1"); return; }

        var now = DateTime.Now;

        Add(db, now.AddHours(-2), new Device
        {
            InventoryId = "ST-003", Name = "Waldorf Protein", Manufacturer = "Waldorf", Category = "Synthesizer",
            ModuleType = "Tischgerät", Price = 1299,
            Description = "Virtuell-analoger Synthesizer von Waldorf mit flexibler Klangerzeugung, umfangreicher Modulation und dem charakteristischen Waldorf-Sound."
        },
        Specs(("Synthese", "Virtuell-analog (VA)"), ("Stimmen", "8 (multitimbral)"), ("Oszillatoren", "3 pro Stimme"),
              ("Filter", "Multimode (LP/BP/HP, 12/24 dB)"), ("Modulation", "Umfangreiche Mod-Matrix (16 Slots)"),
              ("Anschlüsse", "MIDI In/Out/Thru, USB, 4× Audio Out (L/R)"), ("Abmessungen", "482 × 177 × 60 mm (19\", 2 HE)"),
              ("Gewicht", "ca. 2,8 kg")),
        Links(("Herstellerseite (Waldorf)", "https://waldorfmusic.com"),
              ("Dokumentation & Handbücher", "https://waldorfmusic.com"),
              ("Firmware & Software Downloads", "https://waldorfmusic.com"),
              ("Waldorf Protein bei Thomann", "https://www.thomann.de/de/search_dir.html?sw=Waldorf%20Protein")),
        Firmware(("Firmware", "v2.1.3", "Aktuell"), ("Editor / Librarian", "v1.4.0", "Aktuell"), ("Soundsets", "v1.2.0", "Aktuell")),
        notes: "Sehr vielseitiger VA-Synth mit druckvollem, eigenständigem Klangcharakter. Im Studio hauptsächlich für Pads, Leads und metamorphierende Texturen im Einsatz. Läuft stabil, keine Auffälligkeiten. Soundsets (User-Bank A–D) sind gesichert.");

        Add(db, now.AddHours(-4), new Device
        {
            InventoryId = "ST-014", Name = "Behringer CRAVE", Manufacturer = "Behringer", Category = "Synthesizer",
            ModuleType = "Tischgerät", Price = 259,
            Description = "Semi-modularer analoger Synthesizer mit Sequencer und Patchbay."
        },
        Specs(("Synthese", "Analog, semi-modular"), ("Stimmen", "1 (monophon)"), ("Sequencer", "32 Steps")),
        Links(("Herstellerseite (Behringer)", "https://www.behringer.com")), null);

        Add(db, now.AddDays(-1), new Device
        {
            InventoryId = "ST-058", Name = "Behringer EDGE", Manufacturer = "Behringer", Category = "Drum-Synthesizer",
            ModuleType = "Tischgerät", Price = 239, Status = "Verliehen",
            Description = "Semi-modularer analoger Percussion-Synthesizer."
        }, null, null, null);

        Add(db, now.AddDays(-2), new Device
        {
            InventoryId = "ST-041", Name = "Novation Circuit Tracks", Manufacturer = "Novation", Category = "Groovebox",
            ModuleType = "Tischgerät", Price = 399,
            Description = "Groovebox mit zwei Synth-Spuren, Drum-Spuren und MIDI-Spuren."
        }, null, Links(("Herstellerseite (Novation)", "https://novationmusic.com")),
        Firmware(("Firmware", "", "Unbekannt")));

        Add(db, now.AddDays(-6), new Device
        {
            InventoryId = "ST-027", Name = "Korg Volca Bass", Manufacturer = "Korg", Category = "Synthesizer",
            ModuleType = "Tischgerät", Price = 179, Description = "Analoger Bass-Synthesizer mit Sequencer."
        }, null, null, null);

        Add(db, now.AddDays(-9), new Device
        {
            InventoryId = "AU-007", Name = "Behringer UMC204HD", Manufacturer = "Behringer", Category = "Audio-Interface",
            ModuleType = "Tischgerät", Price = 129, Description = "USB-Audio-Interface, 2 In / 4 Out."
        }, null, null, null);

        // Eurorack
        Add(db, now.AddDays(-12), new Device { InventoryId = "EU-001", Name = "Make Noise Maths", Manufacturer = "Make Noise", Category = Catalog.EurorackCategory, ModuleType = "Eurorack", Hp = 20, CaseName = "Rack A", Price = 279 }, null, null, null);
        Add(db, now.AddDays(-13), new Device { InventoryId = "EU-002", Name = "Mutable Instruments Rings", Manufacturer = "Mutable Instruments", Category = Catalog.EurorackCategory, ModuleType = "Eurorack", Hp = 14, CaseName = "Rack A", Price = 299 }, null, null, null);
        Add(db, now.AddDays(-14), new Device { InventoryId = "EU-003", Name = "Mutable Instruments Veils", Manufacturer = "Mutable Instruments", Category = Catalog.EurorackCategory, ModuleType = "Eurorack", Hp = 12, CaseName = "Rack A", Price = 149 }, null, null, null);
        Add(db, now.AddDays(-15), new Device { InventoryId = "EU-004", Name = "Doepfer A-110-1 VCO", Manufacturer = "Doepfer", Category = Catalog.EurorackCategory, ModuleType = "Eurorack", Hp = 8, CaseName = "Rack B", Price = 99 }, null, null, null);

        // Wishlist
        Add(db, now.AddDays(-3), new Device { InventoryId = "WL-001", Name = "Korg Opsix SE", Manufacturer = "Korg", Category = "Synthesizer", ModuleType = "Keyboard", Price = 1299, Status = Catalog.StatusWishlist },
            null, Links(("Bei Thomann ansehen", "https://www.thomann.de/de/search_dir.html?sw=Korg%20Opsix%20SE")), null);
        Add(db, now.AddDays(-4), new Device { InventoryId = "WL-002", Name = "Elektron Syntakt", Manufacturer = "Elektron", Category = "Drum-Computer", ModuleType = "Tischgerät", Price = 999, Status = Catalog.StatusWishlist },
            null, Links(("Bei Thomann ansehen", "https://www.thomann.de/de/search_dir.html?sw=Elektron%20Syntakt")), null);
        Add(db, now.AddDays(-5), new Device { InventoryId = "WL-003", Name = "Mutable Instruments Plaits", Manufacturer = "Mutable Instruments", Category = Catalog.EurorackCategory, ModuleType = "Eurorack", Hp = 12, Price = 259, Status = Catalog.StatusWishlist },
            null, null, null);

        db.SetMeta("seeded", "1");
    }

    private static void Add(Database db, DateTime when, Device d, List<SpecEntry> specs, List<DeviceLink> links, List<FirmwareEntry> fw, string notes = null)
    {
        var id = db.SaveDevice(d, specs, links, fw);
        if (!string.IsNullOrEmpty(notes)) db.UpdateNotes(id, notes);
        db.SetTimestamps(id, when);
    }

    private static List<SpecEntry> Specs(params (string k, string v)[] items)
        => items.Select(i => new SpecEntry { Key = i.k, Value = i.v }).ToList();

    private static List<DeviceLink> Links(params (string t, string u)[] items)
        => items.Select(i => new DeviceLink { Title = i.t, Url = i.u }).ToList();

    private static List<FirmwareEntry> Firmware(params (string c, string v, string s)[] items)
        => items.Select(i => new FirmwareEntry { Component = i.c, Version = i.v, State = i.s }).ToList();
}
