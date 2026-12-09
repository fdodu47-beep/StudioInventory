# Roadmap – StudioInventory

Stand: 09.12.2026 · aktuelle Version: 1.40.2 · English version: `ROADMAP.en.md`

Geplante Funktionen, gruppiert nach Nutzen. Die Reihenfolge innerhalb der Prioritäten ist ein Vorschlag.
Erledigte Punkte werden abgehakt und mit der Version vermerkt, in der sie umgesetzt wurden.

## Priorität 1 – als Nächstes

- [ ] **Handy-Kopie über Google Drive und Android-App (Konzept: `SYNC.md`)**
  Die Daten bleiben lokal; optional schreibt die Windows-App eine Kopie (ohne Lizenzschlüssel und Zugangsdaten) in
  Google Drive. Die Android-App liest diese Kopie; ihre Änderungen kommen als eigene Dateien zurück und erscheinen in
  der Windows-App im Eingang „Wünsche vom Handy“. Erledigt (1.38.0): Handy-Kopie, Eingang und erste Android-App
  (Ansicht offline, neue Wünsche). Als Nächstes: Zugriff auf Google Drive direkt aus der App (ohne Dateiauswahl,
  eigenes Google-Cloud-Projekt nötig), Verleih, Notizen und Fotos mit der Kamera, App-Texte in allen Sprachen.

Oberfläche nach den Gestaltungsregeln in `DESIGN.md` angleichen (Prüfung vom 02.12.2026):

- [ ] **Paket B – Wishlist und Übersicht:** je Wunsch nur „Gekauft“ als Hauptknopf, Shop/Kleinanzeigen/Angebote/
  Preisvergleich unter „Recherche ▾“, Stift statt „Bearbeiten“; Hinweisknöpfe oben und in der Übersicht nicht mehr als
  Hauptknöpfe.
- [ ] **Paket C – Einstellungen neu ordnen:** Gruppen (Aussehen, Online-Dienste, Daten & Sicherung, Dateien);
  die Sprungleiste gibt es seit 1.38.1.
- [ ] **Paket D – Rückgängig statt Rückfrage:** umkehrbare Aktionen (Bild/Dokument entfernen, Stecker ziehen, aus dem
  Rack nehmen, Shop entfernen …) sofort ausführen, Kurzmeldung mit „Rückgängig“.
- [ ] **Paket E – Schriftstufen:** feste Stufen 12/13/14/16/20/28, nichts Lesbares unter 12 (v. a. Studio-Plan und Racks).

## Priorität 2 – Alltag & Setup

- [ ] **Firmware-Updates online prüfen**
  Neueste Firmware-Version beim Hersteller abfragen und mit dem Stand bzw. der Update-Datei im Ordner Firmware vergleichen.
- [ ] **Firmware-Stand direkt vom Gerät lesen**
  Angeschlossene USB-MIDI-Geräte per Standard-Anfrage (SysEx „Identity Request“) nach ihrer Firmware-Version fragen und
  den Stand automatisch eintragen; zusammen mit den Update-Dateien zeigt das, wo ein Update ansteht.
- [ ] **Termine in den Kalender**
  Abo-Verlängerungen mit Kündigungsfrist, Garantie-Enden und fällige Wartung als Kalenderdatei (.ics) exportieren.

## Priorität 3 – Überblick & Markt

- [ ] **Wertentwicklung**
  Kaufpreis vs. Marktwert über die Zeit (Verlauf der Reverb-Abfragen speichern), Diagramm in der Statistik.
- [ ] **Andere Plattformen: macOS, Linux, Android, iOS und Webanwendung**
  Das Inventar auch auf dem Mac, unter Linux, auf Handy/Tablet und im Browser nutzen. Dafür muss die Oberfläche
  (heute WPF, nur Windows) auf eine plattformübergreifende Technik umgestellt werden (z. B. .NET MAUI/Avalonia oder
  eine Web-Oberfläche); die Daten (SQLite-Datenbank und Ablageordner) und die Sprachdateien aus der
  Internationalisierung bleiben gleich.
- [ ] **Schadenfall-Paket**
  Ein Klick erzeugt eine ZIP-Datei mit Fotos, Seriennummern, Belegen und Zeitwerten aller oder ausgewählter Geräte für
  die Versicherung.
- [ ] **Songs & Projekte**
  Zu einem Song festhalten, welche Geräte, Presets, Patchbay-Setups und MIDI-Kanäle verwendet wurden.

## Priorität 4 – später

- [ ] **Eurorack-Planer** _(niedrige Priorität)_
  Pro Case: belegte/freie HP und Stromverbrauch (+12 V / −12 V / +5 V) gegen die Netzteil-Kapazität.
  Prüfung „passt das noch rein?“ für Module aus der Wunschliste.
- [ ] **Excel-/CSV-Import und -Export**
  Listen (z. B. Gitarren-Tabelle) selbst einlesen; Spaltenzuordnung im Dialog; Export des gesamten Inventars.
- [ ] **Text-PDF-Export** _(niedrige Priorität)_
  Berichte als echtes Text-PDF statt Seitenbildern: Text markier- und durchsuchbar, kleinere Dateien.
- [ ] **Änderungsverlauf je Gerät**
  Wann sich Preis, Status oder Firmware-Stand geändert haben und auf welchem Rechner (pc-mucke/pc-athome).

## Weitere Ideen

- [ ] **Software: Installierte Plugins einlesen:** VST3-/CLAP-Ordner bzw. Lizenz-Manager auf pc-mucke/pc-athome scannen und fehlende Einträge vorschlagen.
- [ ] **Software: Wert in der Statistik:** Lizenzwert und Abo-Kosten in der Statistik und im Versicherungsbericht ausweisen.

- [ ] **Garantie-Ablauf-Hinweis:** Übersicht zeigt Geräte, deren Garantie in den nächsten 2–3 Monaten endet.
- [ ] **Volltextsuche in Handbüchern:** z. B. „Clock Divider“ oder „SysEx Dump“ über alle Manuals suchen.
- [ ] **Netzteile:** welches Netzteil gehört zu welchem Gerät (Volt, Ampere, Polarität). (Steckdosenplan: erledigt in 1.30.0)
- [ ] **Setups speichern:** Patchbay-/Routing-Zustände unter Namen sichern und wieder abrufen.
- [ ] **QR-Etiketten:** Aufkleber pro Gerät drucken; Scan öffnet das Datenblatt.

## Erledigt

- [x] Setup installiert Localization in den Programmordner (Nutzerverzeichnis hat Vorrang) und legt Demo-Daten an, sofern noch keine Daten vorhanden sind (1.40.2)
- [x] Einstellungen ohne Verweise auf alte/bisherige Ordner (Ablageordner, WebView, PDF-Export); beim Wechsel des Datenordners „vorhandene Daten nutzen oder überschreiben“ (1.40.2)
- [x] Deinstallation fragt, ob die Anwendungsdaten in AppData gelöscht werden sollen (Standard: nein, bei Inventar zweite Rückfrage; Datenordner außerhalb, z. B. Synology Drive, bleibt immer erhalten) (1.40.2)
- [x] Neuer Name StudioInventory und neue Marke DoeKlong mit Logo; Übernahme von Einstellungen, Datenordner-Verweis, Zugangsdaten und Sicherungen; neues Signatur-Zertifikat, Android-App mit neuer Kennung (1.40.0)
- [x] Programm-Logo: App-Symbol überall (auch Installer und Android-App), Schriftzug unter „Über“ (1.39.0), Symbol in der Seitenleiste und digitale Signatur mit eigenem Zertifikat (1.39.1); Sprunglinks in den Einstellungen (1.38.1)
- [x] Handy-Kopie in Google Drive (optional, pro Rechner), Wünsche aus der Android-App im Eingang, erste Android-App mit Offline-Ansicht und neuen Wünschen (1.38.0)
- [x] Gestaltungsregeln `DESIGN.md`; Paket A: Stift und Papierkorb überall, Kontrast ≥ 4,5 : 1 in allen Skins, einheitliche Begriffe, Strg+N, Tooltips für ⋯, Titelleiste „Version …“ (1.37.0); Gerätedetails mit Stift je Karte, Knopfleiste „Recherche ▾ · Verleihen · Verkaufen · Mehr“, nur passende Kabeltypen zur Auswahl (1.36.1)
- [x] Verliehen an: Verleihen und Zurücknehmen mit Datum, Rückgabe bis und Rückgabe-Vermerk, Verlauf je Gerät, Kennzeichnung in Katalog und Übersicht; Wünsche per Telegram vom Handy; Wünsche direkt löschen (1.36.0)
- [x] Wishlist mit Preisalarm: Shop-Links, Suche in den Favoriten-Shops und Kleinanzeigen; Alarm unter Zielpreis, bei Preissenkung und neuen Anzeigen; Fenster „Angebote“, Preisverlauf; WebView-Ausgabeordner änderbar (1.35.0)
- [x] WebView: nur lesende Handy-Ansicht als statische Webseite im Ordner „WebView“, Bereiche und Angaben in den Einstellungen wählbar, Aktualisierung beim Beenden, offline-fähig (1.34.0)
- [x] Kabel-Inventar: Bestand als Mengen je Typ, Buchse je Anschluss, Abgleich mit dem Studio-Plan („Was brauche ich?“), fehlende Kabel auf die Wishlist, Netzkabel je Gerät (1.33.0)
- [x] Windows-Installer (alle Benutzer oder nur der angemeldete Benutzer) mit Startmenü, Desktop-Verknüpfung, Update und Deinstallation; Daten je Benutzer im AppData-Ordner; Update-Prüfung beim Start mit direkter Installation (1.32.0)
- [x] PDF / Drucken auf allen Übersichtsseiten: neu Eurorack, Software-Liste, Verkaufsliste, Dateien und Statistik; Menüpunkt „Statistik“ (1.31.0)
- [x] Anschlüsse je Gerät (Audio, MIDI, USB) mit Verbindungen von Anschluss zu Anschluss, „Im Studio-Plan anzeigen“, Funktion USB-Hub, neue Patchbay-Darstellung (oben Eingänge, unten Ausgänge) mit Anschlussnummern in Ansicht und PDF; Racks & Strom: 19"-Racks, Steckdosenleisten, Rack-Übersicht (1.30.0); Leisten frei platzierbar (1.30.1)
- [x] Durchgehender Signalweg über die Patchbay im Geräte-Editor und bei „Wo hängt …?“ (1.29.1)
- [x] Anschlüsse im Geräte-Editor: Audio-Ein-/Ausgänge, MIDI-In/-Out und MIDI-Kanal mit den Geräten des Studio-Plans verbinden (1.29.0)
- [x] Oberfläche überarbeitet: gruppierte, einklappbare Seitenleiste, globale Suche (Strg+K), Katalog mit Spaltensortierung und Mehrfachauswahl, Sprungleiste, gebündelte Hinweise, Kurzmeldungen, Darstellungsgröße; Skins: eigene Skins mit Editor, Akzentfarbe, automatisch hell/dunkel, Dekor, Schrift, Hoher Kontrast, Studioname/Logo, PDF-Farben; Sprach- und Hilfedateien im Ordner Localization mit Erhalt eigener Änderungen (1.28.0)
- [x] Datenqualität prüfen (Bericht mit Ausblenden und PDF), zweites Sicherungsziel z. B. auf externer Platte, Hilfe per F1 im eigenen Fenster, Deckblatt für das PDF-Handbuch (1.28.0)
- [x] Mehrere Installer je Software mit Plattform-Erkennung (Windows, macOS, Linux), passende Installer in der Checkliste Neuinstallation (1.27.0)
- [x] Eingebaute Hilfe (F1) und PDF-Handbuch; Sprachen Französisch und Niederländisch (1.26.0)
- [x] Eigene Übersetzungen und neue Sprachen über den Ordner Localization, Liste fehlender Übersetzungen, „Übersetzungen neu laden“ (1.25.0)
- [x] Internationalisierung (i18n/l10n) nach dem gettext-Verfahren: Sprachdateien je Sprache (de.txt = Vorlage), Datum/Zahlen/Preise nach Region (DE, UK, US), Einzahl/Mehrzahl, Sprach- und Regionswechsel ohne Neustart, PDFs und Anzeigentexte in der gewählten Sprache (1.24.0)
- [x] Dateien neu geordnet: Seite „Dateien“ mit Dokumente, Firmware (mit Update-Dateien und Versionserkennung), Software & Treiber (mehrere Geräte je Software), Sounds & Presets mit Notizen; automatische Umstellung (1.23.0)
- [x] Shop-Abruf über die Edge-Engine bei Bot-Schutz (Music Store), weitere Shops vorgeschlagen (1.22.2)
- [x] Bildergalerie, Shops mit Favoriten und Abruf-Test, Datumsauswahl per Kalender (1.22.0)
- [x] Ordnerstruktur vereinheitlicht: Data (mit Backups), Source (Quellcode, nach jedem Build aktualisiert) (1.21.0)
- [x] Oberfläche zweisprachig (Deutsch/Englisch, Umschaltung in den Einstellungen) und einstellbare Ablageordner (1.20.0)
- [x] Weitere Ablageordner Presets, Samples, Firmware und Treiber mit Start-Scan und Zuordnung (1.19.0)
- [x] Dateiablage: Rechnungen, Manuals und Software nur noch in den gleichnamigen Ordnern im Projektordner (DB mit Verweisen), Start-Scan mit automatischer Zuordnung (1.18.0)
- [x] Software-Verwaltung: DAW, Plugins, Libraries, Editoren mit Lizenz, Abo-Hinweisen, Installation, Belegen und PDF-Checkliste Neuinstallation (1.17.0)
- [x] Eurorack: Rack in festen Reihen, Module per Drag & Drop verschieben, virtuelles Rack „Nicht eingebaut“ (1.15.0/1.16.0)
- [x] Skins: Studio Teal, Hell, Vintage Amp, Synthwave, Aluminium – live umschaltbar (1.14.0)
- [x] Verkaufsliste: Status „Zu verkaufen“, Preisvorschlag aus Reverb, Anzeigentext, Erlös und Verkaufs-Historie (1.13.0)
- [x] Hersteller-Recherche: Produktseite, Handbuch-PDFs, Software-/Firmware-Downloads, YouTube-Videos (1.12.0; ab 1.40.1 als Browser-Suchen)
- [x] Kleinanzeigen-Suche (deutschlandweit) für Wishlist und Gerätedetails (1.11.0)
- [x] Rechnungen automatisch zuordnen: Thomann, Amazon, Gear4music; Geräte-Vorschläge, Beleg, Kaufdatum, Garantie (1.10.0)
- [x] PDF-Export direkt mit Vorschau statt über den Microsoft-PDF-Drucker (1.9.0)
- [x] Online-Recherche über Reverb, ModularGrid und Herstellerseiten (1.2.0; KI-Recherche per Claude API in 1.40.1 entfernt)
- [x] Neue Geräte und Wünsche über den Thomann-Link anlegen (1.8.0)
- [x] Studio-Plan: Patchbay, Mischpult, Audio-Interface, MIDI-Router, MIDI-Kanäle, Verbindungssuche (1.7.0)
- [x] Wartung & Pflege mit Erinnerungen und Übersicht „Fällige Wartung“ (1.6.0)
- [x] Versicherungsliste als PDF mit Fotos, Seriennummern, Zeitwerten und Zwischensummen (1.5.0)
- [x] Automatische Sicherung beim Beenden, Wiederherstellung über die Einstellungen (1.5.0)
- [x] Seriennummer, Kaufdatum, Händler, Garantie und Kaufbelege; „Gekauft: …“ aus Notizen übernommen (1.4.0)
- [x] Synchronisation zwischen mehreren Rechnern über einen wählbaren Datenordner, z. B. Synology Drive (1.3.0)
