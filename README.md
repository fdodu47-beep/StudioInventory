# FU Studio Inventar

Native Windows-Anwendung (WPF, .NET 8) zur Verwaltung deines Musik-Homestudios.
Alle Daten liegen lokal in einer SQLite-Datenbank. Ein Programm von **FUlabs** (Logo-Vorlagen als SVG in `Assets/Brand`).

## Starten / Bauen

1. **.NET 8 SDK** installieren (einmalig): https://dotnet.microsoft.com/download/dotnet/8.0
2. Ordner entpacken und **`build.bat`** doppelklicken.
3. Die fertige App liegt danach in `publish\v<Version>\FUStudioInventar.exe` – eine einzelne EXE,
   die ohne weitere Installation läuft (auch auf Rechnern ohne .NET).
   Das komplette Build-Protokoll steht in `build.log`, die Versionsnummer in `VERSION`,
   Änderungen in `CHANGELOG.md`.

Alternativ für Entwicklung: `dotnet run` im Projektordner oder die `.csproj` in Visual Studio 2022 öffnen.

> EXE und Setup werden beim Build mit dem eigenen Zertifikat „FUlabs“ signiert (Secrets `FULABS_SIGN_PFX` und
> `FULABS_SIGN_PASSWORD`). Einrichtung einmalig mit `installer/FUlabs-Signatur-einrichten.cmd` (erzeugt das Zertifikat
> auf dem eigenen Rechner und legt die Werte für die Secrets in die Zwischenablage). Auf weiteren Rechnern
> `FUlabs-Zertifikat-installieren.cmd` als Administrator ausführen. Auf fremden Rechnern kann SmartScreen
> beim ersten Start weiter warnen („Weitere Informationen“ → „Trotzdem ausführen“).

## Funktionen

| Bereich | Inhalt |
|---|---|
| **Übersicht** | Kennzahlen, zuletzt bearbeitete Geräte, Wishlist-Highlights, Eurorack-Überblick, Datenstatus |
| **Geräte** | Katalog mit Suche, Kategorie-/Statusfilter, Sortierung, Kachel- und Listenansicht, Favoriten, Detailpanel |
| **Gerätedetail** | Bildergalerie (Drag & Drop), formatierte Notizen (Auto-Speichern), technische Daten, Dokumente, Firmware-Stände, Links, PDF-Datenblatt; jede Karte per Stift direkt bearbeitbar |
| **Wishlist** | Wünsche mit Zielpreis, Shop-Link, Gesamtsumme, „Gekauft“ übernimmt ins Inventar (neue Inventar-ID) |
| **Verliehen an** | Wer hat was seit wann, Rückgabe bis, Rückgabe-Vermerk, Verlauf, Hinweis in der Übersicht |
| **Wünsche per Telegram** | Shop-Links und Gerätenamen vom Handy an den eigenen Bot, Eingang auf der Wishlist |
| **Preisalarm** | Shop-Preise und Kleinanzeigen je Wunsch, Alarm unter Zielpreis, bei Preissenkung und neuen Anzeigen |
| **Eurorack** | Module nach Gehäuse gruppiert, Rack-Ansicht nach HP-Breite, Summen |
| **Dokumente · Firmware** | Alle Handbücher/Belege und Firmware-Stände geräteübergreifend, durchsuchbar |
| **Online-Recherche** | Kostenlos: Reverb (Gebrauchtpreis-Median & Spanne, Neu-Angebote, Fotos), ModularGrid (Eurorack: Frontplatte, HP, Stromaufnahme), Produktfotos von Herstellerseiten; Wikipedia nur als Rückfall. Optional KI-Recherche per Claude-API mit Websuche (Herstellerseite, Synthmania, Sequencer.de, Händler): technische Daten, Neupreis, Links, Firmware-Stand – alles mit Vorschau und Auswahl |
| **Einstellungen** | Reverb-Token und Claude-API-Key (verschlüsselt), Modell, Websuche, Verbindungstests |
| **Statistik** | Gesamtwert, Verteilung nach Kategorie/Hersteller/Status (auch als PDF), CSV-Export (Excel), Datenbank-Sicherung |
| **Kabel** | Kabelbestand je Typ, Abgleich mit dem Studio-Plan, passende Kabeltypen je Verbindung, fehlende Kabel auf die Wishlist |
| **Android-App** | Optional: Handy-Kopie in Google Drive, Android-App zum Nachschauen und für neue Wünsche (Ordner `android`, APK im Release) |
| **WebView** | Nur lesende Handy-Ansicht im Ordner `WebView` (änderbar) für den eigenen Webserver, Angaben in den Einstellungen wählbar |
| **PDF / Drucken** | Auf jeder Übersichtsseite: Geräte (mit Versicherungsliste), Wishlist, Verkauf, Eurorack, Studio-Plan, Software, Dateien, Statistik |
| **Gestaltung** | Regeln für die Oberfläche in `DESIGN.md` (Hauptaktion, Stift/Papierkorb/⋯, Kontrast, Schriftstufen, Tastatur) |

Inventar-IDs werden automatisch nach Kategorie vorgeschlagen (`ST-` Synths/Drums, `EU-` Eurorack,
`AU-` Audio, `FX-` Effekte, `CT-` Controller, `WL-` Wishlist …) und sind frei änderbar.

## Online-Recherche & API-Key

Die kostenlose Suche nutzt Reverb (aktuelle Angebote – Angebotspreise, keine Verkaufspreise),
ModularGrid (Eurorack) und gespeicherte Herstellerseiten. Für Reverb einen kostenlosen
Personal Access Token anlegen: reverb.com → My Profile → API & Integrations (Scope „public“).
Für technische Daten und aktuelle Preise wird ein eigener Claude-API-Key benötigt
(Claude Console → API Keys). Abgerechnet wird pro Abfrage über diesen Key; Websuchen kosten
zusätzlich 0,01 US-$ je Suche. Die App zeigt nach jeder KI-Abfrage eine Kostenschätzung an.
Alle Ergebnisse sind Vorschläge – bitte vor dem Übernehmen prüfen.

## Daten

Standard: `%LOCALAPPDATA%\FUStudioInventar\` – änderbar unter Einstellungen → „Datenordner ändern …“.

- `inventar.db` – SQLite-Datenbank
- `images\<Geräte-ID>\` – importierte Bilder (Kopien)
- `Backups\` – automatische Sicherungen der Datenbank (beim Beenden, die letzten 10)

Dokumente liegen nicht im Datenordner, sondern in den Ablageordnern daneben (einstellbar unter
Einstellungen → Ablageordner):

```
FUStudioInventar\
  Data\         Datenordner (Datenbank, Bilder, Backups)
  Rechnungen\   Manuals\   Software\   Presets\   Samples\   Firmware\   Treiber\
  Programm\     FUStudioInventar.exe + build.log
  Source\       Quellcode (wird nach jedem Build aktualisiert)
```
- `inventar.lock` – zeigt an, auf welchem Rechner die App gerade geöffnet ist

## Synchronisation zwischen mehreren Rechnern (z. B. Synology Drive)

1. Auf dem Rechner mit den aktuellen Daten: Einstellungen → **Datenordner ändern …** → einen leeren Ordner in
   Synology Drive wählen (z. B. `SynologyDrive\Mucke\FUStudioInventar\Data`). Datenbank, Bilder und Dokumente
   werden dorthin kopiert, der alte Ordner bleibt als Sicherung erhalten.
2. Warten, bis Synology Drive fertig synchronisiert hat.
3. Auf dem zweiten Rechner: Einstellungen → **Datenordner ändern …** → denselben Ordner wählen →
   „Dieses Inventar verwenden“.

Regeln:
- Die App immer nur auf **einem** Rechner gleichzeitig geöffnet haben. Ist sie auf dem anderen Rechner noch offen,
  warnt die App beim Start.
- Nach dem Schließen auf dem einen Rechner kurz warten, bis die Synchronisation durch ist.
- Legt Synology trotzdem eine Konfliktkopie an (`inventar_…Conflict….db`), weist die App darauf hin.
- Claude-API-Key und Reverb-Token sind pro Rechner verschlüsselt und müssen auf jedem Rechner einmal
  eingetragen werden.
- Ist der Datenordner beim Start nicht erreichbar, fragt die App nach (erneut versuchen / lokal / beenden).

Beim ersten Start werden einige Beispielgeräte angelegt (wie in den Entwürfen). Du kannst sie
über „Bearbeiten → Gerät löschen“ entfernen.

## Git & automatischer Build

Siehe `GIT-ANLEITUNG.md`. Der Workflow `.github/workflows/build.yml` baut die EXE bei jedem Push auf GitHub
(Windows-Server, .NET 8) und legt für jede neue Nummer in `VERSION` automatisch Tag und Release mit EXE und `build.log` an.

## Projektstruktur

```
App.xaml / MainWindow.xaml   Start, Fensterrahmen, Navigation
Themes/Theme.xaml            Farben, Buttons, Eingabefelder, Scrollbars (Dark/Teal)
Models/                      Datenmodelle, Kategorien, Formatierung
Data/Database.cs             SQLite-Zugriff (Microsoft.Data.Sqlite)
Data/SeedData.cs             Beispieldaten
Services/PdfExporter.cs      PDF-Export über "Microsoft Print to PDF"
Views/                       Alle Seiten und der Bearbeiten-Dialog
```
