using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;

namespace FUStudioInventar.Services;

/// <summary>
/// Berichte als PDF: Vorschau mit direktem PDF-Export (siehe PdfWriter) oder Drucken.
/// </summary>
public static class PdfExporter
{
    private static readonly Brush Ink = Brushes2.Make("#1B2A30");
    private static readonly Brush Muted = Brushes2.Make("#6A7C82");
    private static Brush Accent => SkinManager.PdfAccent;
    private static readonly Brush Line = Brushes2.Make("#D6E0E2");
    private static Brush HeadBg => SkinManager.PdfHeadBg;

    public static void ExportDevice(DeviceDetails det)
    {
        var d = det.Device;
        var doc = NewDocument();

        doc.Blocks.Add(Header(d.Name, d.HeaderLine));

        var img = det.Images.FirstOrDefault();
        var bmp = img != null ? ImageLoader.Load(img.Path, 1200) : null;
        if (bmp != null)
        {
            doc.Blocks.Add(new BlockUIContainer(new Image { Source = bmp, MaxHeight = 280, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, 0, 12) }));
        }

        var facts = new List<(string, string)>
        {
            ("Hersteller", d.Manufacturer), ("Kategorie", d.Category), ("Inventar-Nr.", d.InventoryId),
            ("Status", d.Status), ("Modultyp", d.ModuleType), ("Anschaffungspreis", d.PriceText)
        };
        if (d.MarketValue.HasValue) facts.Add(("Marktwert (geschätzt)", d.MarketText.Replace("Marktwert ≈ ", "≈ ")));
        if (d.Hp.HasValue) facts.Add(("Breite", d.HpText));
        if (!string.IsNullOrWhiteSpace(d.CaseName)) facts.Add(("Gehäuse", d.CaseName));
        doc.Blocks.Add(SectionTitle("Übersicht"));
        doc.Blocks.Add(KeyValueTable(facts));
        if (!string.IsNullOrWhiteSpace(d.Description)) doc.Blocks.Add(Text(d.Description));

        if (d.HasPurchaseInfo)
        {
            var warranty = d.WarrantyText;
            if (!string.IsNullOrEmpty(d.WarrantyState)) warranty += "  (" + d.WarrantyState + ")";
            var purchase = new List<(string, string)>
            {
                ("Seriennummer", d.SerialText), ("Kaufdatum", d.PurchaseDateText),
                ("Händler / Verkäufer", d.DealerText), ("Garantie", warranty)
            };
            var receipts = det.Documents.Where(x => x.DocType is "Rechnung" or "Garantie").Select(x => x.Title).ToList();
            if (receipts.Count > 0) purchase.Add(("Belege", string.Join(", ", receipts)));
            doc.Blocks.Add(SectionTitle("Kauf & Garantie"));
            doc.Blocks.Add(KeyValueTable(purchase));
        }

        if (det.Maintenance.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Wartung & Pflege"));
            var rows = det.Maintenance.Take(15).Select(m => new[] { m.DateText, m.Kind, m.Details, m.CostText });
            doc.Blocks.Add(GridTable(new[] { "Datum", "Art", "Details", "Kosten" }, new double[] { 1.1, 1.6, 4.0, 0.9 }, rows));
            if (det.Maintenance.Count > 15)
                doc.Blocks.Add(new Paragraph(new Run($"… und {det.Maintenance.Count - 15} ältere Einträge")) { FontSize = 9, Foreground = Muted });
        }

        if (det.Specs.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Technische Daten"));
            doc.Blocks.Add(KeyValueTable(det.Specs.Select(s => (s.Key, s.Value)).ToList()));
        }

        var notes = RichNotes.ToPlainText(d.Notes);
        if (!string.IsNullOrWhiteSpace(notes))
        {
            doc.Blocks.Add(SectionTitle("Notizen"));
            doc.Blocks.Add(Text(notes));
        }

        if (det.Documents.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Dokumente"));
            doc.Blocks.Add(GridTable(new[] { "Datei", "Typ", "Größe", "Datum" }, new double[] { 3, 2, 1, 1.2 },
                det.Documents.Select(x => new[] { x.Title, x.Meta, x.SizeText, x.DateText })));
        }

        if (det.Firmware.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Firmware"));
            doc.Blocks.Add(GridTable(new[] { "Komponente", "Version", "Status", "Dateien" }, new double[] { 2.4, 1.6, 1.5, 1 },
                det.Firmware.Select(x => new[] { x.Component, x.VersionText, x.DisplayState, x.FilesText })));
        }

        var sws = App.Db.GetSoftwareForDevice(d.Id);
        if (sws.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Software & Treiber"));
            doc.Blocks.Add(GridTable(new[] { "Name", "Typ", "Version", "Status" }, new double[] { 3, 1.8, 1.2, 1.4 },
                sws.Select(x => new[] { x.Name, x.Type, x.Version, x.Status })));
        }

        var sounds = App.Db.GetSounds(d.Id);
        if (sounds.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Sounds & Presets"));
            doc.Blocks.Add(GridTable(new[] { "Datei", "Art", "Notiz" }, new double[] { 3, 1.2, 2.5 },
                sounds.Select(x => new[] { x.Title, x.Kind, x.Notes })));
        }

        if (det.Links.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Hersteller & Ressourcen"));
            doc.Blocks.Add(GridTable(new[] { "Titel", "Adresse" }, new double[] { 2, 3 },
                det.Links.Select(x => new[] { x.Title, x.Url })));
        }

        doc.Blocks.Add(Footer());
        Print(doc, "Gerätedatenblatt – " + d.Name);
    }

    public static void ExportInventory(IList<Device> devices, string title)
    {
        var doc = NewDocument();
        doc.Blocks.Add(Header(title, $"{devices.Count} Positionen  ·  Stand {Fmt.Date(DateTime.Now)}"));

        doc.Blocks.Add(GridTable(new[] { "Inventar-ID", "Gerät", "Hersteller", "Kategorie", "Seriennr.", "Kauf", "Status", "Preis" },
            new double[] { 1.0, 2.3, 1.4, 1.4, 1.4, 0.9, 1.1, 1.1 },
            devices.Select(d => new[]
            {
                d.InventoryId, d.Name, d.Manufacturer, d.Category,
                string.IsNullOrWhiteSpace(d.SerialNumber) ? "" : d.SerialNumber,
                Fmt.FlexDate(d.PurchaseDate), d.Status, d.PriceText
            })));

        var sum = devices.Where(d => d.Price.HasValue).Sum(d => d.Price.Value);
        var p = new Paragraph(new Run("Gesamtwert: " + Fmt.Price(sum))) { FontWeight = FontWeights.SemiBold, FontSize = 13, Margin = new Thickness(0, 12, 0, 0), TextAlignment = TextAlignment.Right };
        doc.Blocks.Add(p);
        doc.Blocks.Add(Footer());
        Print(doc, title);
    }

    // ------------------------------------------------------------------ Übersichtsseiten (ab 1.31.0)

    /// <summary>Allgemeine Liste: Titel, Unterzeile und eine oder mehrere Tabellen (Abschnittstitel leer = ohne Überschrift).</summary>
    public static void ExportTables(string title, string subtitle, IEnumerable<(string Section, string[] Headers, double[] Widths, IEnumerable<string[]> Rows)> tables, string summary = null)
    {
        var doc = NewDocument();
        doc.Blocks.Add(Header(title, $"{subtitle}{(string.IsNullOrEmpty(subtitle) ? "" : "  ·  ")}Stand {Fmt.Date(DateTime.Now)}"));
        foreach (var (section, headers, widths, rows) in tables)
        {
            if (!string.IsNullOrWhiteSpace(section)) doc.Blocks.Add(SectionTitle(section));
            doc.Blocks.Add(GridTable(headers, widths, rows));
        }
        if (!string.IsNullOrWhiteSpace(summary))
            doc.Blocks.Add(new Paragraph(new Run(summary)) { FontWeight = FontWeights.SemiBold, FontSize = 13, Margin = new Thickness(0, 12, 0, 0), TextAlignment = TextAlignment.Right });
        doc.Blocks.Add(Footer());
        Print(doc, title);
    }

    /// <summary>Kabel: Bestand, fehlende Kabel und Kabel im Studio-Plan (ab 1.33.0).</summary>
    public static void ExportCables(CableMatcher m)
    {
        var tables = new List<(string, string[], double[], IEnumerable<string[]>)>
        {
            ($"Bestand ({m.TotalStock})", new[] { "Kabel", "Stecker", "Länge", "Vorhanden", "verwendet", "frei", "Lagerort" },
                new[] { 2.2, 2.2, 0.7, 0.8, 0.8, 0.6, 1.2 },
                m.Types.Select(t => new[] { t.Title, $"{t.PlugA} – {t.PlugB}", t.LengthText, t.Quantity.ToString(), m.UsedOf(t).ToString(), m.FreeOf(t).ToString(), t.Location }))
        };
        if (m.Missing.Count > 0)
            tables.Add(($"Es fehlen ({m.TotalMissing})", new[] { "Steckerpaar", "Anzahl", "für" }, new[] { 2.0, 0.6, 4.4 },
                m.Missing.Select(s => new[] { s.Pair + (s.Length is double l ? ", " + new CableType { Length = l }.LengthText : ""), s.Count.ToString(), string.Join("\n", s.Where) })));
        if (m.Links.Count > 0)
            tables.Add(("Kabel im Studio-Plan", new[] { "Verbindung", "Stecker", "Kabel", "Status" }, new[] { 3.4, 1.8, 1.8, 0.9 },
                m.Links.OrderBy(l => l.IsPower ? 1 : 0).ThenBy(l => l.Text).Select(l => new[]
                {
                    l.Text, l.Pair.Length > 0 ? l.Pair : "Buchse fehlt", l.Type?.Title ?? "",
                    l.State switch { CableMatcher.State.Assigned => "zugewiesen", CableMatcher.State.Auto => "vorhanden", CableMatcher.State.Missing => "fehlt", _ => "Buchse fehlt" }
                })));
        ExportTables("Kabel", $"{m.Types.Count} Kabeltypen  ·  {m.TotalStock} Kabel  ·  {m.TotalMissing} fehlen", tables);
    }

    /// <summary>Eurorack: je Gehäuse die Reihen mit Modulen, HP und Belegung.</summary>
    public static void ExportEurorack(IList<(string Name, bool Virtual, int HpPerRow, List<List<Device>> Rows)> cases)
    {
        static int Hp(Device m) => m.Hp is > 0 ? m.Hp.Value : 8;
        var tables = new List<(string, string[], double[], IEnumerable<string[]>)>();
        int modules = 0;
        foreach (var c in cases)
        {
            var all = c.Rows.SelectMany(r => r).ToList();
            if (c.Virtual && all.Count == 0) continue;
            modules += all.Count;
            var rows = new List<string[]>();
            for (int i = 0; i < c.Rows.Count; i++)
            {
                int pos = 1;
                foreach (var m in c.Rows[i])
                {
                    int hp = Hp(m);
                    rows.Add(new[] { c.Virtual ? "" : (i + 1).ToString(), c.Virtual ? "" : $"{pos}–{pos + hp - 1}", m.Name, m.Manufacturer, hp.ToString(), m.Status });
                    pos += hp;
                }
            }
            string head;
            if (c.Virtual) head = $"{c.Name}  ·  {all.Count} Module";
            else
            {
                int used = all.Sum(Hp), cap = Math.Max(1, c.Rows.Count) * c.HpPerRow;
                head = $"{c.Name}  ·  {c.Rows.Count} × {c.HpPerRow} HP  ·  belegt {used} von {cap} HP  ·  {all.Count} Module";
            }
            tables.Add((head, new[] { "Reihe", "HP-Position", "Modul", "Hersteller", "HP", "Status" }, new double[] { 0.6, 1.0, 2.6, 1.6, 0.5, 1.1 }, rows));
        }
        ExportTables("Eurorack", $"{cases.Count(c => !c.Virtual)} Gehäuse  ·  {modules} Module", tables);
    }

    /// <summary>Software-Liste nach Typ (ohne Lizenzschlüssel).</summary>
    public static void ExportSoftwareList(IList<Software> list)
    {
        var tables = list.GroupBy(s => s.Type)
            .OrderBy(g => Array.IndexOf(SoftwareCatalog.Types, g.Key) is var i && i < 0 ? 99 : i)
            .Select(g => ($"{g.Key}  ({g.Count()})",
                new[] { "Software", "Hersteller", "Version", "Lizenz", "Installiert auf", "Status" },
                new[] { 2.4, 1.5, 0.8, 1.6, 1.4, 0.9 },
                (IEnumerable<string[]>)g.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).Select(s => new[]
                {
                    s.Name, s.Manufacturer, s.Version,
                    string.Join(" · ", new[] { s.LicenseType, s.LicenseManager }.Where(x => !string.IsNullOrWhiteSpace(x))),
                    s.InstalledOn, s.Status
                })));
        var cost = list.Where(s => s.SubscriptionCostYear.HasValue).Sum(s => s.SubscriptionCostYear.Value);
        ExportTables("Software", $"{list.Count} Einträge", tables, cost > 0 ? "Abo-Kosten pro Jahr: " + Fmt.Price(cost) : null);
    }

    /// <summary>Verkaufsliste: Geräte zum Verkauf und verkaufte Geräte mit Erlös.</summary>
    public static void ExportSales(IList<Device> forSale, IList<Device> sold)
    {
        var tables = new List<(string, string[], double[], IEnumerable<string[]>)>
        {
            ($"Zum Verkauf ({forSale.Count})", new[] { "Gerät", "Kategorie", "Zustand", "Kaufpreis", "Marktwert", "Dein Preis", "Seit" },
                new[] { 2.4, 1.3, 1.1, 0.9, 0.9, 0.9, 0.9 },
                forSale.Select(d => new[] { d.Name, d.Category, d.SaleCondition, d.PriceText, d.MarketValue.HasValue ? Fmt.Price(d.MarketValue) : "",
                    d.AskingPrice.HasValue ? Fmt.Price(d.AskingPrice) : "", Fmt.FlexDate(d.SaleListedAt) }))
        };
        if (sold.Count > 0)
            tables.Add(($"Verkauft ({sold.Count})", new[] { "Gerät", "Kategorie", "Verkauft am", "Kaufpreis", "Erlös", "Differenz" },
                new[] { 2.6, 1.4, 1.0, 1.0, 1.0, 1.0 },
                sold.Select(d => new[] { d.Name, d.Category, Fmt.FlexDate(d.SoldDate), d.PriceText, d.SoldPrice.HasValue ? Fmt.Price(d.SoldPrice) : "",
                    d.SoldPrice.HasValue && d.Price.HasValue ? (d.SoldPrice >= d.Price ? "+" : "−") + Fmt.Price(Math.Abs(d.SoldPrice.Value - d.Price.Value)) : "" })));
        var ask = forSale.Sum(d => d.AskingPrice ?? 0);
        var got = sold.Sum(d => d.SoldPrice ?? 0);
        ExportTables("Verkaufsliste", $"{forSale.Count} zum Verkauf  ·  {sold.Count} verkauft", tables,
            $"Summe deiner Preise: {Fmt.Price(ask)}    ·    Erlös: {Fmt.Price(got)}");
    }

    /// <summary>Statistik: Kennzahlen und Verteilungen.</summary>
    public static void ExportStatistics(IList<(string Label, string Value)> kpis, IList<(string Title, IList<(string Label, string Value)> Rows)> sections)
    {
        var tables = new List<(string, string[], double[], IEnumerable<string[]>)>
        {
            ("Kennzahlen", new[] { "Kennzahl", "Wert" }, new[] { 3.0, 1.4 }, kpis.Select(k => new[] { k.Label, k.Value }))
        };
        foreach (var (title, rows) in sections)
            tables.Add((title, new[] { title.Contains("Hersteller") ? "Hersteller" : title.Contains("Status") ? "Status" : "Kategorie", "Wert" },
                new[] { 3.0, 1.4 }, rows.Select(r => new[] { r.Label, r.Value })));
        ExportTables("Statistik", "", tables);
    }

    // ------------------------------------------------------------------ Studio-Plan

    public static void ExportRouting(Device dev, StudioGraph g)
    {
        string Peer(DevicePort p) => g.Peer(p) is { } x ? g.FullLabel(x) : "";
        string Chain(DevicePort p)
        {
            bool isOut = PortKinds.IsOut(p.Kind);
            var chain = isOut ? g.Downstream(p) : g.Upstream(p);
            if (chain.Count == 0) return "";
            var first = Peer(p);
            return chain.Count == 1 ? first : first + "\n" + StudioGraph.Arrow(chain.Skip(1).ToList(), isOut);
        }

        var doc = NewDocument();
        doc.Blocks.Add(Header($"{dev.RoutingRole}: {(string.IsNullOrWhiteSpace(dev.Manufacturer) || dev.Name.StartsWith(dev.Manufacturer, StringComparison.OrdinalIgnoreCase) ? dev.Name : dev.Manufacturer + " " + dev.Name)}",
            $"Belegung  ·  Stand {Fmt.Date(DateTime.Now)}"));

        if (dev.RoutingRole == RoutingRoles.Patchbay)
        {
            var tops = g.PortsOf(dev.Id, PortKinds.AudioIn).ToList();
            var bottoms = g.PortsOf(dev.Id, PortKinds.AudioOut).ToDictionary(p => p.Number, p => p);
            var rows = tops.Select(t => new[]
            {
                t.Number.ToString(), t.Name, Peer(t), bottoms.TryGetValue(t.Number, out var b) ? Peer(b) : "", t.Mode, t.Notes
            });
            doc.Blocks.Add(GridTable(new[] { "Punkt", "Bezeichnung", "Oben: Quelle (Gerät · Ausgang)", "Unten: Ziel (Gerät · Eingang)", "Modus", "Notiz" },
                new double[] { 0.55, 1.2, 2.2, 2.2, 1.3, 1.3 }, rows));

            // Frontansicht: je Reihe oben die Quelle, unten das Ziel (Kurznamen)
            doc.Blocks.Add(SectionTitle("Frontansicht (oben Quelle · unten Ziel)"));
            int per = Math.Min(24, Math.Max(1, tops.Count));
            for (int start = 0; start < tops.Count; start += per)
            {
                var chunk = tops.Skip(start).Take(per).ToList();
                var t = new Table { CellSpacing = 0, FontSize = 6.5, Margin = new Thickness(0, 0, 0, 8) };
                foreach (var _ in chunk) t.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
                var grp = new TableRowGroup();
                var r1 = new TableRow();
                var r2 = new TableRow();
                var r3 = new TableRow();
                string Short(DevicePort p) => p != null && g.Peer(p) is { } x ? g.DeviceName(x.DeviceId, true) + "\n" + g.PortLabel(x, false) : "";
                foreach (var p in chunk)
                {
                    bottoms.TryGetValue(p.Number, out var b);
                    r1.Cells.Add(new TableCell(new Paragraph(new Run(p.Number.ToString())) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0) })
                        { BorderBrush = Line, BorderThickness = new Thickness(0.5), Padding = new Thickness(1), Background = HeadBg, FontWeight = FontWeights.SemiBold });
                    r2.Cells.Add(new TableCell(new Paragraph(new Run(Short(p))) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0) })
                        { BorderBrush = Line, BorderThickness = new Thickness(0.5), Padding = new Thickness(1, 3, 1, 3) });
                    r3.Cells.Add(new TableCell(new Paragraph(new Run(Short(b))) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0) })
                        { BorderBrush = Line, BorderThickness = new Thickness(0.5), Padding = new Thickness(1, 3, 1, 3) });
                }
                grp.Rows.Add(r1);
                grp.Rows.Add(r2);
                grp.Rows.Add(r3);
                t.RowGroups.Add(grp);
                doc.Blocks.Add(t);
            }
        }
        else
        {
            var sections = (dev.RoutingRole switch
            {
                RoutingRoles.Mixer => new[] { (PortKinds.AudioIn, "Eingangskanäle", "Quelle (Gerät · Anschluss)"), (PortKinds.AudioOut, "Ausgänge", "Ziel (Gerät · Anschluss)") },
                RoutingRoles.MidiRouter => new[] { (PortKinds.MidiIn, "MIDI-Eingänge", "Quelle (Gerät · Anschluss)"), (PortKinds.MidiOut, "MIDI-Ausgänge", "Ziel (Gerät · Anschluss)") },
                RoutingRoles.UsbHub => new[] { (PortKinds.UsbHost, "USB-Ports", "Angeschlossenes Gerät (USB)"), (PortKinds.UsbDevice, "Upstream (zum Rechner)", "Verbunden mit") },
                _ => new[] { (PortKinds.AudioIn, "Eingänge", "Quelle (Gerät · Anschluss)"), (PortKinds.AudioOut, "Ausgänge", "Ziel (Gerät · Anschluss)") }
            }).ToList();
            foreach (var k in PortKinds.All.Where(k => sections.All(s => s.Item1 != k)))
                sections.Add((k, PortKinds.Title(k), PortKinds.IsOut(k) ? "Ziel (Gerät · Anschluss)" : "Quelle (Gerät · Anschluss)"));
            foreach (var (kind, title, what) in sections)
            {
                var list = g.PortsOf(dev.Id, kind).ToList();
                if (list.Count == 0) continue;
                doc.Blocks.Add(SectionTitle(title));
                var rows = list.Select(p => new[] { g.PortLabel(p, false), p.Name, Chain(p), p.Signal, p.Notes });
                doc.Blocks.Add(GridTable(new[] { "Nr.", "Bezeichnung", what, PortKinds.IsMidi(kind) || PortKinds.IsUsb(kind) ? "Buchse" : "Signal", "Notiz" },
                    new double[] { 0.6, 1.3, 3.2, 1.2, 1.7 }, rows));
            }
        }

        doc.Blocks.Add(Footer());
        Print(doc, $"Studio-Plan {dev.Name}");
    }

    /// <summary>Racks &amp; Strom: Belegung der Höheneinheiten je Rack und der Steckdosen je Leiste.</summary>
    public static void ExportRacks(List<Rack> racks, List<PowerStrip> strips, List<Device> devices)
    {
        string Power(Device d) => d.PowerStripId is long sid && strips.FirstOrDefault(s => s.Id == sid) is { } s ? $"{s.Name} · {d.PowerSocket}" : "";
        var doc = NewDocument();
        doc.Blocks.Add(Header("Racks & Strom", $"Belegung  ·  Stand {Fmt.Date(DateTime.Now)}"));
        foreach (var rack in racks)
        {
            doc.Blocks.Add(SectionTitle($"{rack.Name}  ·  {rack.Units} HE"));
            var rows = new List<string[]>();
            for (int u = 1; u <= rack.Units; u++)
            {
                var d = devices.FirstOrDefault(x => x.Rack19Id == rack.Id && x.Rack19Unit is int a && u >= a && u <= a + Math.Max(1, x.Rack19Height) - 1);
                var s = strips.FirstOrDefault(x => x.RackId == rack.Id && x.RackUnit == u);
                if (d != null && d.Rack19Unit != u) continue;   // mehrere HE: nur in der obersten Zeile
                rows.Add(d != null
                    ? new[] { d.Rack19Height > 1 ? $"{u}–{u + d.Rack19Height - 1}" : u.ToString(), d.Name, d.Category, Power(d) }
                    : s != null ? new[] { u.ToString(), "⚡ " + s.Name, "Steckdosenleiste", "" }
                    : new[] { u.ToString(), "", "", "" });
            }
            doc.Blocks.Add(GridTable(new[] { "HE", "Gerät", "Kategorie", "Strom (Leiste · Dose)" }, new double[] { 0.6, 3.0, 1.6, 1.8 }, rows));
            if (!string.IsNullOrWhiteSpace(rack.Notes)) doc.Blocks.Add(new Paragraph(new Run(rack.Notes)) { FontSize = 9, Margin = new Thickness(0, 4, 0, 0) });
        }
        foreach (var s in strips)
        {
            var rack = racks.FirstOrDefault(r => r.Id == s.RackId);
            doc.Blocks.Add(SectionTitle("⚡ " + s.Name + (rack != null ? $"  ·  {rack.Name}" + (s.RackUnit is int u ? $", HE {u}" : "") : "")));
            var rows = Enumerable.Range(1, s.Sockets).Select(i =>
            {
                var d = devices.FirstOrDefault(x => x.PowerStripId == s.Id && x.PowerSocket == i);
                return new[] { i.ToString(), d?.Name ?? "frei", d == null ? "" : racks.FirstOrDefault(r => r.Id == d.Rack19Id)?.Name ?? "" };
            });
            doc.Blocks.Add(GridTable(new[] { "Dose", "Gerät", "Rack" }, new double[] { 0.6, 3.6, 1.8 }, rows));
        }
        doc.Blocks.Add(Footer());
        Print(doc, "Racks & Strom");
    }

    public static void ExportMidiChannels(List<Device> devices, Func<string, HashSet<int>> parse)
    {
        var doc = NewDocument();
        doc.Blocks.Add(Header("MIDI-Kanäle", $"Empfangskanäle der Geräte  ·  Stand {Fmt.Date(DateTime.Now)}"));
        var rows = Enumerable.Range(1, 16).Select(ch =>
        {
            var on = devices.Where(d => parse(d.MidiChannel).Contains(ch)).Select(d => d.Name).ToList();
            return new[] { ch.ToString(), on.Count == 0 ? "frei" : string.Join(", ", on), on.Count > 1 ? "mehrfach" : "" };
        });
        doc.Blocks.Add(GridTable(new[] { "Kanal", "Geräte", "Hinweis" }, new double[] { 0.6, 5.0, 1.0 }, rows));
        doc.Blocks.Add(Footer());
        Print(doc, "MIDI-Kanäle");
    }

    // ------------------------------------------------------------------ Software-Checkliste

    /// <summary>Checkliste für die Neuinstallation eines Rechners: je Software Installer, Lizenzverwaltung, Konto und Aktivierungen.
    /// Lizenzschlüssel werden bewusst nur maskiert gedruckt.</summary>
    public static void ExportSoftwareChecklist(IList<Software> list, string computer)
    {
        var items = list.Where(s => s.Status is not ("Verkauft" or "Abgelaufen"))
            .Where(s => string.IsNullOrEmpty(computer) || (s.InstalledOn ?? "").Split(',').Select(x => x.Trim()).Contains(computer, StringComparer.OrdinalIgnoreCase))
            .ToList();
        var doc = NewDocument();
        doc.Blocks.Add(Header("Checkliste Neuinstallation" + (string.IsNullOrEmpty(computer) ? "" : " – " + computer),
            $"{items.Count} Programme  ·  Stand {Fmt.Date(DateTime.Now)}"));

        var managers = items.Select(s => s.LicenseManager).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().OrderBy(m => m).ToList();
        if (managers.Count > 0)
        {
            doc.Blocks.Add(SectionTitle("Zuerst installieren: Lizenz-Manager & Konten"));
            doc.Blocks.Add(GridTable(new[] { "☐", "Verwaltung", "Konto", "Programme" }, new double[] { 0.3, 2.2, 2.2, 1.0 },
                managers.Select(m => new[]
                {
                    "☐", m,
                    string.Join(", ", items.Where(s => s.LicenseManager == m && !string.IsNullOrWhiteSpace(s.AccountEmail)).Select(s => s.AccountEmail).Distinct()),
                    items.Count(s => s.LicenseManager == m).ToString()
                })));
        }

        foreach (var grp in items.GroupBy(s => s.Type).OrderBy(g => Array.IndexOf(SoftwareCatalog.Types, g.Key)))
        {
            doc.Blocks.Add(SectionTitle(grp.Key));
            doc.Blocks.Add(GridTable(new[] { "☐", "Software", "Version", "Lizenz / Verwaltung", "Aktiv.", "Installer / Download" },
                new double[] { 0.3, 2.0, 0.8, 2.0, 0.6, 2.6 },
                grp.OrderBy(s => s.Name).Select(s => new[]
                {
                    "☐",
                    s.Name + (string.IsNullOrWhiteSpace(s.Manufacturer) ? "" : "\n" + s.Manufacturer),
                    s.Version,
                    s.LicenseType + (string.IsNullOrWhiteSpace(s.LicenseManager) ? "" : "\n" + s.LicenseManager)
                        + (string.IsNullOrWhiteSpace(s.LicenseKey) ? "" : "\nKey: " + MaskKey(s.LicenseKey)),
                    s.ActivationsTotal is > 0 ? $"{s.ActivationsUsed ?? 0}/{s.ActivationsTotal}" : "",
                    string.Join("\n", ChecklistInstallers(s, computer).Append(s.DownloadUrl)
                        .Where(x => !string.IsNullOrWhiteSpace(x)))
                })));
        }

        doc.Blocks.Add(Text("Tipp: Vor dem Plattmachen des alten Rechners Aktivierungen freigeben (iLok, Native Access, Herstellerkonten), damit sie auf dem neuen Rechner wieder zur Verfügung stehen. Lizenzschlüssel stehen vollständig in der App."));
        doc.Blocks.Add(Footer());
        Print(doc, "Checkliste Neuinstallation");
    }

    /// <summary>Installer für die Checkliste: für einen Rechner nur die passende Plattform (plus plattformunabhängige),
    /// für alle Rechner alle Installer mit Plattform.</summary>
    private static IEnumerable<string> ChecklistInstallers(Software s, string computer)
    {
        var list = s.Installers.OrderBy(i => InstallerPlatforms.Order(i.Platform)).ToList();
        if (!string.IsNullOrEmpty(computer))
        {
            var pl = InstallerPlatforms.OfComputer(computer);
            var fit = list.Where(i => i.Platform == pl || i.Platform == InstallerPlatforms.Any).ToList();
            if (fit.Count > 0) list = fit;
        }
        bool label = list.Select(i => i.Platform).Distinct().Count() > 1 || list.Any(i => i.Platform != InstallerPlatforms.Windows);
        return list.Select(i => label && i.Platform.Length > 0 ? i.Platform + ": " + i.FileName : i.FileName);
    }

    public static string MaskKey(string key)
    {
        key = (key ?? "").Trim();
        if (key.Length <= 6) return new string('•', key.Length);
        return key[..4] + new string('•', Math.Min(12, key.Length - 8)) + key[^4..];
    }

    // ------------------------------------------------------------------ Versicherungsliste

    public sealed class InsuranceOptions
    {
        public string Owner { get; init; } = "";
        public string Policy { get; init; } = "";
        public bool Photos { get; init; } = true;
        public bool GroupByCategory { get; init; } = true;
        public bool MarkMissing { get; init; } = true;
    }

    private static readonly Brush Warn = Brushes2.Make("#B5651D");
    private static readonly Brush SubBg = Brushes2.Make("#F4F8F8");

    public static void ExportInsurance(IList<Device> devices, InsuranceOptions o)
    {
        var receipts = App.Db.GetAllDocuments()
            .Where(x => x.DocType is "Rechnung" or "Garantie")
            .GroupBy(x => x.DeviceId)
            .ToDictionary(g => g.Key, g => g.Count());

        double purchaseSum = devices.Sum(d => d.Price ?? 0);
        double marketSum = devices.Sum(d => d.MarketValue ?? d.Price ?? 0);
        int noSerial = devices.Count(d => string.IsNullOrWhiteSpace(d.SerialNumber));
        int noDate = devices.Count(d => string.IsNullOrWhiteSpace(d.PurchaseDate));
        int noReceipt = devices.Count(d => !receipts.ContainsKey(d.Id));

        var doc = NewDocument();
        doc.Blocks.Add(Header("Versicherungsliste Studio-Equipment",
            $"{devices.Count} Positionen  ·  Stand {Fmt.Date(DateTime.Now)}"));

        var head = new List<(string, string)>();
        if (!string.IsNullOrWhiteSpace(o.Owner)) head.Add(("Versicherungsnehmer", o.Owner));
        if (!string.IsNullOrWhiteSpace(o.Policy)) head.Add(("Versicherung / Police", o.Policy));
        head.Add(("Anzahl Positionen", devices.Count.ToString()));
        head.Add(("Summe Kaufpreise", Fmt.Price(purchaseSum)));
        head.Add(("Summe Zeitwert (geschätzt)", Fmt.Price(marketSum)));
        if (o.MarkMissing)
            head.Add(("Fehlende Angaben", $"{noSerial} ohne Seriennummer  ·  {noDate} ohne Kaufdatum  ·  {noReceipt} ohne Beleg"));
        doc.Blocks.Add(KeyValueTable(head));

        var groups = o.GroupByCategory
            ? devices.GroupBy(d => string.IsNullOrWhiteSpace(d.Category) ? "Ohne Kategorie" : d.Category)
                     .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
                     .Select(g => (Title: g.Key, Items: g.OrderBy(d => d.InventoryId, StringComparer.OrdinalIgnoreCase).ToList()))
                     .ToList()
            : new List<(string Title, List<Device> Items)> { ("Alle Geräte", devices.OrderBy(d => d.InventoryId, StringComparer.OrdinalIgnoreCase).ToList()) };

        foreach (var (title, items) in groups)
        {
            doc.Blocks.Add(SectionTitle(o.GroupByCategory ? $"{title}  ({items.Count})" : title));
            doc.Blocks.Add(InsuranceTable(items, receipts, o));
        }

        var total = new Table { CellSpacing = 0, Margin = new Thickness(0, 14, 0, 0) };
        total.Columns.Add(new TableColumn { Width = new GridLength(3, GridUnitType.Star) });
        total.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        total.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        var tg = new TableRowGroup();
        var tr = new TableRow { Background = HeadBg };
        tr.Cells.Add(Cell("Gesamt", Ink, true));
        tr.Cells.Add(RightCell("Kaufpreis " + Fmt.Price(purchaseSum), Ink, true));
        tr.Cells.Add(RightCell("Zeitwert " + Fmt.Price(marketSum), Ink, true));
        tg.Rows.Add(tr);
        total.RowGroups.Add(tg);
        doc.Blocks.Add(total);

        doc.Blocks.Add(new Paragraph(new Run(
            "Zeitwert: geschätzter Marktwert aus Online-Angeboten (Reverb u. a.) zum angegebenen Datum; " +
            "wo keine Schätzung vorliegt, ist der Kaufpreis eingesetzt (*). Kaufbelege liegen digital vor, wo „Beleg: ja“ vermerkt ist."))
        { FontSize = 9, Foreground = Muted, Margin = new Thickness(0, 14, 0, 0) });

        if (!string.IsNullOrWhiteSpace(o.Owner))
        {
            doc.Blocks.Add(new Paragraph(new Run($"Ort, Datum: ______________________        Unterschrift: ______________________"))
            { FontSize = 10.5, Margin = new Thickness(0, 34, 0, 0) });
        }

        doc.Blocks.Add(Footer());
        Print(doc, "Versicherungsliste Studio-Equipment");
    }

    private static Table InsuranceTable(List<Device> items, Dictionary<long, int> receipts, InsuranceOptions o)
    {
        var t = new Table { CellSpacing = 0, Margin = new Thickness(0), FontSize = 10.5 };
        var widths = new List<double>();
        if (o.Photos) widths.Add(1.1);
        widths.AddRange(new[] { 3.0, 1.7, 1.6, 1.15, 1.15 });
        foreach (var w in widths) t.Columns.Add(new TableColumn { Width = new GridLength(w, GridUnitType.Star) });

        var head = new TableRowGroup();
        var hr = new TableRow { Background = HeadBg };
        if (o.Photos) hr.Cells.Add(Cell("Foto", Ink, true));
        hr.Cells.Add(Cell("Gerät", Ink, true));
        hr.Cells.Add(Cell("Seriennummer", Ink, true));
        hr.Cells.Add(Cell("Kauf", Ink, true));
        hr.Cells.Add(RightCell("Kaufpreis", Ink, true));
        hr.Cells.Add(RightCell("Zeitwert", Ink, true));
        head.Rows.Add(hr);
        t.RowGroups.Add(head);

        var body = new TableRowGroup();
        foreach (var d in items)
        {
            var r = new TableRow();
            if (o.Photos)
            {
                var bmp = ImageLoader.Load(d.PrimaryImage, 240);
                var c = new TableCell { Padding = new Thickness(4), BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };
                if (bmp != null)
                    c.Blocks.Add(new BlockUIContainer(new Image { Source = bmp, MaxHeight = 62, MaxWidth = 84, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left }));
                else
                    c.Blocks.Add(new Paragraph(new Run("–")) { Foreground = Muted, Margin = new Thickness(0) });
                r.Cells.Add(c);
            }

            // Gerät: Name, Hersteller · Inventar-Nr., Status
            var dev = new Paragraph { Margin = new Thickness(0) };
            dev.Inlines.Add(new Run(d.Name) { FontWeight = FontWeights.SemiBold });
            var sub = string.Join("  ·  ", new[] { d.Manufacturer, d.InventoryId }.Where(x => !string.IsNullOrWhiteSpace(x)));
            if (sub.Length > 0) { dev.Inlines.Add(new LineBreak()); dev.Inlines.Add(new Run(sub) { Foreground = Muted, FontSize = 9.5 }); }
            if (d.Status != Catalog.StatusInventory) { dev.Inlines.Add(new LineBreak()); dev.Inlines.Add(new Run("Status: " + d.Status) { Foreground = Warn, FontSize = 9.5 }); }
            r.Cells.Add(Wrap(dev));

            r.Cells.Add(string.IsNullOrWhiteSpace(d.SerialNumber)
                ? Cell(o.MarkMissing ? "fehlt" : "–", o.MarkMissing ? Warn : Muted, false)
                : Cell(d.SerialNumber, Ink, false));

            var buy = new Paragraph { Margin = new Thickness(0) };
            if (string.IsNullOrWhiteSpace(d.PurchaseDate))
                buy.Inlines.Add(new Run(o.MarkMissing ? "Datum fehlt" : "–") { Foreground = o.MarkMissing ? Warn : Muted });
            else buy.Inlines.Add(new Run(Fmt.FlexDate(d.PurchaseDate)));
            if (!string.IsNullOrWhiteSpace(d.Dealer)) { buy.Inlines.Add(new LineBreak()); buy.Inlines.Add(new Run(d.Dealer) { Foreground = Muted, FontSize = 9.5 }); }
            bool hasReceipt = receipts.ContainsKey(d.Id);
            buy.Inlines.Add(new LineBreak());
            buy.Inlines.Add(new Run(hasReceipt ? "Beleg: ja" : "Beleg: nein")
                { FontSize = 9.5, Foreground = hasReceipt ? Accent : (o.MarkMissing ? Warn : Muted) });
            r.Cells.Add(Wrap(buy));

            r.Cells.Add(RightCell(d.PriceText, Ink, false));
            var market = d.MarketValue.HasValue ? Fmt.Price(d.MarketValue) : (d.Price.HasValue ? Fmt.Price(d.Price) + " *" : "–");
            var mPara = new Paragraph { Margin = new Thickness(0), TextAlignment = TextAlignment.Right };
            mPara.Inlines.Add(new Run(market));
            if (d.MarketCheckedAt.HasValue)
            {
                mPara.Inlines.Add(new LineBreak());
                mPara.Inlines.Add(new Run(Fmt.Date(d.MarketCheckedAt.Value)) { Foreground = Muted, FontSize = 9 });
            }
            r.Cells.Add(Wrap(mPara));
            body.Rows.Add(r);
        }

        // Zwischensumme
        if (o.GroupByCategory)
        {
            var sr = new TableRow { Background = SubBg };
            int span = o.Photos ? 4 : 3;
            var label = Cell("Zwischensumme", Ink, true);
            label.ColumnSpan = span;
            sr.Cells.Add(label);
            sr.Cells.Add(RightCell(Fmt.Price(items.Sum(d => d.Price ?? 0)), Ink, true));
            sr.Cells.Add(RightCell(Fmt.Price(items.Sum(d => d.MarketValue ?? d.Price ?? 0)), Ink, true));
            body.Rows.Add(sr);
        }
        t.RowGroups.Add(body);
        return t;
    }

    private static TableCell Wrap(Paragraph p)
        => new(p) { Padding = new Thickness(6, 5, 6, 5), BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1) };

    private static TableCell RightCell(string text, Brush fg, bool bold)
    {
        var c = Cell(text, fg, bold);
        foreach (var b in c.Blocks.OfType<Paragraph>()) b.TextAlignment = TextAlignment.Right;
        return c;
    }

    // ------------------------------------------------------------------ Handbuch

    /// <summary>Handbuch (Hilfe) in der gewählten Sprache als PDF – Inhalt wie in der eingebauten Hilfe.</summary>
    public static void ExportManual()
    {
        var (title, intro, sections) = HelpContent.Parse(HelpContent.Markdown());
        var doc = NewDocument();
        Loc.SetSkip(doc, true);   // Text liegt bereits in der gewählten Sprache vor
        var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "";
        AddManualCover(doc, title, v);
        doc.Blocks.Add(new Paragraph(new Run(Loc.T("Inhalt"))) { BreakPageBefore = true, FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) });
        var st = new HelpContent.Style { Text = Ink, Muted = Muted, Accent = Accent, Font = new FontFamily("Segoe UI"), Size = 11.5 };
        if (intro.Length > 0) HelpContent.AddLines(doc, intro.Split('\n'), st);
        // Inhaltsverzeichnis
        var toc = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = new Thickness(0, 8, 0, 4), Padding = new Thickness(22, 0, 0, 0) };
        foreach (var sec in sections) toc.ListItems.Add(new ListItem(new Paragraph(new Run(sec.Title)) { Margin = new Thickness(0, 0, 0, 2) }));
        doc.Blocks.Add(toc);
        doc.Blocks.Add(new Paragraph { BreakPageBefore = true, Margin = new Thickness(0) });
        HelpContent.AddSections(doc, sections, st);
        doc.Blocks.Add(new Paragraph(new Run($"FU Studio Inventar {v}")) { FontSize = 9, Foreground = Muted, Margin = new Thickness(0, 24, 0, 0) });
        Print(doc, title);
    }

    /// <summary>Bericht „Datenqualität“ (ab 1.28.0): offene Hinweise nach Prüfung gruppiert.</summary>
    public static void ExportDataQuality(List<QualityIssue> issues)
    {
        var doc = NewDocument();
        doc.Blocks.Add(Header("Datenqualität", Loc.N(issues.Count, "{0} offener Hinweis", "{0} offene Hinweise") + "  ·  " + Fmt.Date(DateTime.Now)));
        if (issues.Count == 0)
            doc.Blocks.Add(Text("Keine offenen Hinweise – die Daten sind vollständig."));
        foreach (var g in issues.GroupBy(i => i.Check).OrderBy(g => Array.IndexOf(DataQuality.Checks, g.Key)))
        {
            doc.Blocks.Add(SectionTitle($"{g.Key} ({g.Count()})"));
            doc.Blocks.Add(new Paragraph(new Run(DataQuality.Describe(g.Key))) { Foreground = Muted, FontSize = 10, Margin = new Thickness(0, 0, 0, 6) });
            var t = new Table { CellSpacing = 0, Margin = new Thickness(0) };
            t.Columns.Add(new TableColumn { Width = new GridLength(2, GridUnitType.Star) });
            t.Columns.Add(new TableColumn { Width = new GridLength(3, GridUnitType.Star) });
            var rg = new TableRowGroup();
            foreach (var i in g)
            {
                var r = new TableRow();
                var c1 = Cell(i.Title, Ink, false);
                Loc.SetSkip(c1, true);
                r.Cells.Add(c1);
                var detail = string.Join("  ·  ", new[] { i.Detail, string.IsNullOrEmpty(i.Path) ? "" : FileLibrary.Relative(i.Path) }.Where(x => !string.IsNullOrWhiteSpace(x)));
                var c2 = Cell(string.IsNullOrWhiteSpace(detail) ? "–" : detail, Muted, false);
                Loc.SetSkip(c2, true);
                r.Cells.Add(c2);
                rg.Rows.Add(r);
            }
            t.RowGroups.Add(rg);
            doc.Blocks.Add(t);
        }
        doc.Blocks.Add(Footer());
        Print(doc, "Datenqualität");
    }

    /// <summary>Deckblatt des Handbuchs: Programmsymbol, Name, „Handbuch“, Untertitel, Version und Datum.</summary>
    private static void AddManualCover(FlowDocument doc, string title, string version)
    {
        // „FU Studio Inventar – Handbuch“ → Name und Untertitel
        var parts = title.Split(new[] { " – ", " - " }, 2, StringSplitOptions.None);
        var name = parts[0].Trim();
        var sub = parts.Length > 1 ? parts[1].Trim() : Loc.T("Handbuch");

        doc.Blocks.Add(new Paragraph { Margin = new Thickness(0, 110, 0, 0), FontSize = 1 });
        try
        {
            var bmp = new System.Windows.Media.Imaging.BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = SkinManager.BrandLogo is string logo ? new Uri(logo) : new Uri("pack://application:,,,/Assets/app.png");
            bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            doc.Blocks.Add(new BlockUIContainer(new Image { Source = bmp, Width = 128, Height = 128, Stretch = Stretch.Uniform })
                { Margin = new Thickness(0, 0, 0, 26) });
        }
        catch { /* ohne Symbol */ }

        doc.Blocks.Add(new Paragraph(new Run(name))
        {
            TextAlignment = TextAlignment.Center, FontSize = 40, FontWeight = FontWeights.SemiBold, Foreground = Ink, Margin = new Thickness(0)
        });
        doc.Blocks.Add(new BlockUIContainer(new Border { Width = 96, Height = 5, CornerRadius = new CornerRadius(2.5), Background = Accent })
            { Margin = new Thickness(0, 18, 0, 18) });
        doc.Blocks.Add(new Paragraph(new Run(sub))
        {
            TextAlignment = TextAlignment.Center, FontSize = 24, Foreground = Accent, Margin = new Thickness(0)
        });
        doc.Blocks.Add(new Paragraph(new Run(Loc.T("Inventarverwaltung für das Homestudio")))
        {
            TextAlignment = TextAlignment.Center, FontSize = 13.5, Foreground = Muted, Margin = new Thickness(0, 10, 0, 0)
        });
        if (SkinManager.HasOwnBrand)
            doc.Blocks.Add(new Paragraph(new Run(SkinManager.BrandName + (string.IsNullOrWhiteSpace(App.Db.GetMeta("brand_sub")) ? "" : "  ·  " + SkinManager.BrandSub)))
            {
                TextAlignment = TextAlignment.Center, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Ink, Margin = new Thickness(0, 18, 0, 0)
            });
        doc.Blocks.Add(new Paragraph(new Run(Loc.T("Geräte · Software · Dateien · Studio-Plan · Werte")))
        {
            TextAlignment = TextAlignment.Center, FontSize = 11.5, Foreground = Muted, Margin = new Thickness(0, 4, 0, 0)
        });

        var foot = new Section { Margin = new Thickness(60, 330, 60, 0), BorderBrush = Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 12, 0, 0) };
        foot.Blocks.Add(new Paragraph(new Run($"Version {version}  ·  {Fmt.Date(DateTime.Now)}  ·  {Loc.Languages.FirstOrDefault(l => l.Code == Loc.Current).Name ?? Loc.Current}"))
        {
            TextAlignment = TextAlignment.Center, FontSize = 11, Foreground = Muted, Margin = new Thickness(0)
        });
        doc.Blocks.Add(foot);
    }

    // ------------------------------------------------------------------

    private static FlowDocument NewDocument() => new()
    {
        FontFamily = new FontFamily("Segoe UI"),
        FontSize = 11.5,
        Foreground = Ink,
        Background = Brushes.White,
        PagePadding = new Thickness(56),
        ColumnGap = 0
    };

    private static Block Header(string title, string subtitle)
    {
        var s = new Section { Margin = new Thickness(0, 0, 0, 14), BorderBrush = Accent, BorderThickness = new Thickness(4, 0, 0, 0), Padding = new Thickness(12, 0, 0, 0) };
        s.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 24, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0) });
        s.Blocks.Add(new Paragraph(new Run(subtitle)) { FontSize = 12, Foreground = Muted, Margin = new Thickness(0, 2, 0, 0) });
        return s;
    }

    private static Block SectionTitle(string title)
        => new Paragraph(new Run(title)) { FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Accent, Margin = new Thickness(0, 16, 0, 6) };

    private static Block Text(string text) => new Paragraph(new Run(text)) { Margin = new Thickness(0, 6, 0, 0), LineHeight = 17 };

    private static Block Footer()
        => new Paragraph(new Run((SkinManager.HasOwnBrand ? SkinManager.BrandName + "  ·  " : "") + $"FU Studio Inventar  ·  erstellt am {Fmt.DateAndTime(DateTime.Now)}"))
        { FontSize = 9, Foreground = Muted, Margin = new Thickness(0, 24, 0, 0) };

    private static Table KeyValueTable(List<(string Key, string Value)> rows)
    {
        var t = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        t.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        t.Columns.Add(new TableColumn { Width = new GridLength(2, GridUnitType.Star) });
        var g = new TableRowGroup();
        foreach (var (k, v) in rows)
        {
            var r = new TableRow();
            r.Cells.Add(Cell(k, Muted, false));
            r.Cells.Add(Cell(string.IsNullOrWhiteSpace(v) ? "–" : v, Ink, false));
            g.Rows.Add(r);
        }
        t.RowGroups.Add(g);
        return t;
    }

    private static Table GridTable(string[] headers, double[] widths, IEnumerable<string[]> rows)
    {
        var t = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        foreach (var w in widths) t.Columns.Add(new TableColumn { Width = new GridLength(w, GridUnitType.Star) });
        var head = new TableRowGroup();
        var hr = new TableRow { Background = HeadBg };
        foreach (var h in headers) hr.Cells.Add(Cell(h, Ink, true));
        head.Rows.Add(hr);
        t.RowGroups.Add(head);
        var body = new TableRowGroup();
        foreach (var row in rows)
        {
            var r = new TableRow();
            foreach (var c in row) r.Cells.Add(Cell(c ?? "", Ink, false));
            body.Rows.Add(r);
        }
        t.RowGroups.Add(body);
        return t;
    }

    private static Paragraph Lines(string text)
    {
        var p = new Paragraph();
        var parts = (text ?? "").Split('\n');
        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0) p.Inlines.Add(new LineBreak());
            p.Inlines.Add(new Run(parts[i]));
        }
        return p;
    }

    private static TableCell Cell(string text, Brush fg, bool bold)
        => new(Lines(text).With(p => { p.Margin = new Thickness(0); p.Foreground = fg; p.FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal; }))
        {
            Padding = new Thickness(6, 5, 6, 5),
            BorderBrush = Line,
            BorderThickness = new Thickness(0, 0, 0, 1)
        };

    /// <summary>Zeigt die Vorschau mit „Als PDF speichern“ (direkt, ohne Druckertreiber) und „Drucken …“.</summary>
    private static void Print(FlowDocument doc, string jobName)
    {
        bool skip = Loc.GetSkip(doc);
        Loc.TranslateDocument(doc);
        if (!skip) jobName = Loc.T(jobName);
        // Hauptfenster: Dialoge, die den Export auslösen, dürfen sich danach schließen; aus dem Hilfe-Fenster: über diesem
        var owner = (Window)Application.Current?.Windows.OfType<Views.HelpWindow>().FirstOrDefault(h => h.IsActive)
                    ?? Application.Current?.MainWindow;
        var w = new Views.PdfPreviewWindow(doc, jobName);
        if (owner != null && owner.IsVisible) w.Owner = owner;
        w.Show();
    }
}

internal static class ParagraphExt
{
    public static Paragraph With(this Paragraph p, Action<Paragraph> a) { a(p); return p; }
}
