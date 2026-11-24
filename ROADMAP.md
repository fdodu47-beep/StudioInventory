# Roadmap – FU Studio Inventar

Stand: 24.11.2026 · aktuelle Version: 1.9.0

Geplante Funktionen, gruppiert nach Nutzen. Die Reihenfolge innerhalb der Prioritäten ist ein Vorschlag.
Erledigte Punkte werden abgehakt und mit der Version vermerkt, in der sie umgesetzt wurden.

## Priorität 1 – als Nächstes

- [ ] **Rechnungen automatisch zuordnen** _(1.10.0)_
  Neue PDFs im Ordner „Rechnungen“ erkennen (Thomann, Amazon, Gear4music); Datum, Händler, Positionen und Preise
  auslesen, passende Geräte vorschlagen, Beleg anhängen, Kaufdatum/Garantie setzen, neue Geräte anlegen.

## Priorität 2 – Alltag & Setup

- [ ] **Verliehen an**
  Wer hat was seit wann; Kennzeichnung in Übersicht und Katalog, Rückgabe-Vermerk.
- [ ] **Patches & Presets**
  Pro Synthesizer gespeicherte Sounds/SysEx-Dateien mit Notiz (z. B. „Bass für Song X“).

## Priorität 3 – Überblick & Markt

- [ ] **Wertentwicklung**
  Kaufpreis vs. Marktwert über die Zeit (Verlauf der Reverb-Abfragen speichern), Diagramm in der Statistik.
- [ ] **Wunschliste mit Preisalarm**
  Thomann-/Reverb-Preise der Wunschliste regelmäßig prüfen, Hinweis bei Preissenkung.
- [ ] **Verkaufsliste**
  Status „zu verkaufen“, Preisvorschlag aus Reverb, generierter Anzeigentext.

## Priorität 4 – später

- [ ] **Eurorack-Planer** _(niedrige Priorität)_
  Pro Case: belegte/freie HP und Stromverbrauch (+12 V / −12 V / +5 V) gegen die Netzteil-Kapazität.
  Prüfung „passt das noch rein?“ für Module aus der Wunschliste.
- [ ] **Excel-/CSV-Import und -Export**
  Listen (z. B. Gitarren-Tabelle) selbst einlesen; Spaltenzuordnung im Dialog; Export des gesamten Inventars.
- [ ] **Text-PDF-Export** _(niedrige Priorität)_
  Berichte als echtes Text-PDF statt Seitenbildern: Text markier- und durchsuchbar, kleinere Dateien.

## Weitere Ideen

- [ ] **Hersteller-Recherche automatisch:** konkrete Produktseite beim Hersteller, Handbücher und
  Software-/Firmware-Downloads sowie YouTube-Videos zum Produkt je Gerät finden und als Links bzw. Dokumente übernehmen.
- [ ] **Garantie-Ablauf-Hinweis:** Übersicht zeigt Geräte, deren Garantie in den nächsten 2–3 Monaten endet.
- [ ] **Volltextsuche in Handbüchern:** z. B. „Clock Divider“ oder „SysEx Dump“ über alle Manuals suchen.
- [ ] **Netzteile & Strom:** welches Netzteil gehört zu welchem Gerät (Volt, Ampere, Polarität); Steckdosenplan.
- [ ] **Kabel-Inventar:** Anzahl, Typ und Länge; Abgleich mit dem Studio-Plan („Was brauche ich für dieses Setup?“).
- [ ] **Setups speichern:** Patchbay-/Routing-Zustände unter Namen sichern und wieder abrufen.
- [ ] **Firmware-Stand pro Gerät:** installierte Version mit Link zur Update-Seite des Herstellers.
- [ ] **QR-Etiketten:** Aufkleber pro Gerät drucken; Scan öffnet das Datenblatt.
- [ ] **Nur-Lese-Ansicht fürs Handy:** Inventar als Webseite auf der Synology („Hab ich das schon?“).

## Erledigt

- [x] Online-Recherche über Reverb, ModularGrid, Herstellerseiten und Claude API mit Websuche (1.2.0)
- [x] Neue Geräte und Wünsche über den Thomann-Link anlegen (1.8.0)
- [x] Studio-Plan: Patchbay, Mischpult, Audio-Interface, MIDI-Router, MIDI-Kanäle, Verbindungssuche (1.7.0)
- [x] Wartung & Pflege mit Erinnerungen und Übersicht „Fällige Wartung“ (1.6.0)
- [x] Versicherungsliste als PDF mit Fotos, Seriennummern, Zeitwerten und Zwischensummen (1.5.0)
- [x] PDF-Export direkt mit Vorschau statt über den Microsoft-PDF-Drucker (1.9.0)
- [x] Automatische Sicherung beim Beenden, Wiederherstellung über die Einstellungen (1.5.0)
- [x] Seriennummer, Kaufdatum, Händler, Garantie und Kaufbelege; „Gekauft: …“ aus Notizen übernommen (1.4.0)
- [x] Synchronisation zwischen mehreren Rechnern über einen wählbaren Datenordner, z. B. Synology Drive (1.3.0)
