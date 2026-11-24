# Roadmap – FU Studio Inventar

Stand: 24.11.2026 · aktuelle Version: 1.5.1

Geplante Funktionen, gruppiert nach Nutzen. Die Reihenfolge innerhalb der Prioritäten ist ein Vorschlag.
Erledigte Punkte werden abgehakt und mit der Version vermerkt, in der sie umgesetzt wurden.

## Priorität 1 – als Nächstes

_Derzeit keine offenen Punkte – nächste Kandidaten aus Priorität 2._

## Priorität 2 – Alltag & Setup

- [ ] **Wartung & Pflege**
  Wartungseinträge pro Gerät (Saitenwechsel, Setup, Halskrümmung, Saitenstärke, Firmware-Update) mit Datum.
  Optionale Erinnerungen, z. B. „Saiten seit 6 Monaten nicht gewechselt“.
- [ ] **Verliehen an**
  Wer hat was seit wann; Kennzeichnung in Übersicht und Katalog, Rückgabe-Vermerk.
- [ ] **Patches & Presets**
  Pro Synthesizer gespeicherte Sounds/SysEx-Dateien mit Notiz (z. B. „Bass für Song X“).
- [ ] **Verkabelung / Studio-Plan**
  Welches Gerät hängt an welchem Eingang von Audio-Interface/Mixer, welche MIDI-Kanäle sind belegt.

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

## Erledigt

- [x] Online-Recherche über Reverb, ModularGrid, Herstellerseiten und Claude API mit Websuche (1.2.0)
- [x] Versicherungsliste als PDF mit Fotos, Seriennummern, Zeitwerten und Zwischensummen (1.5.0)
- [x] Automatische Sicherung beim Beenden, Wiederherstellung über die Einstellungen (1.5.0)
- [x] Seriennummer, Kaufdatum, Händler, Garantie und Kaufbelege; „Gekauft: …“ aus Notizen übernommen (1.4.0)
- [x] Synchronisation zwischen mehreren Rechnern über einen wählbaren Datenordner, z. B. Synology Drive (1.3.0)
