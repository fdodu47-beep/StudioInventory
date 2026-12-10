# Funktionen – StudioInventory

Stand: 09.12.2026 · Version 1.40.2 · English version: `FEATURES.en.md`

Native Windows-App (WPF, .NET 8) zur Verwaltung des Homestudios: Geräte, Software, Dateien, Verkabelung und Werte.
Was sich wann geändert hat, steht im `CHANGELOG.md`; was noch geplant ist, in der `ROADMAP.md`.

## Inventar

| Funktion | Kurzbeschreibung |
|---|---|
| **Übersicht** | Startseite mit zuletzt bearbeiteten Geräten, Wishlist-Highlights, Eurorack-Überblick und Datenstatus. Schmale Hinweisleisten für neue Rechnungen, neue Dateien, fällige Wartung, Abo-Verlängerungen, verliehene Geräte und Preisalarm. |
| **Gerätekatalog** | Alle Geräte mit Suche, Filter (Kategorie, Status), Sortierung (auch per Spaltenkopf), Favoriten; Listenansicht (Standard) oder Kacheln; Mehrfachauswahl mit Sammelaktionen (Status, Kategorie, Favorit, PDF, Löschen); Enter/F2/Entf. |
| **Gerätedetails** | Bilder (Import, Ziehen aus dem Browser, Strg+V), Notizen mit Formatierung, technische Daten, Kauf & Garantie, Dokumente, Firmware mit Dateien, Software & Treiber, Sounds & Presets, Links, Wartung. Jede Karte wird über ihren Stift direkt an Ort und Stelle bearbeitet; oben nur „Recherche ▾“, Verleihen, Verkaufen und „Mehr“ (PDF, Alles bearbeiten, Löschen). Zurück-Link führt zur Herkunftsseite. |
| **Neues Gerät aus einem Shop** | Name, Hersteller, Kategorie, Preis, Beschreibung, technische Daten und Produktfoto aus der Produktseite eines eingetragenen Shops (Thomann, Music Store, eigene) übernehmen; ein kopierter Link wird automatisch erkannt, Favoriten-Shops bieten „Bei … suchen“. |
| **Shops** | Shop-Liste in den Einstellungen (vorbelegt u. a. Thomann, Music Store, Just Music, Kirstein, Session, Musik Produktiv, Schneidersladen, Bax-Shop, Gear4music) mit Favoriten und Abruf-Test; Shops mit Bot-Schutz werden über die Edge-Engine (WebView2) gelesen; Preisvergleich in den Favoriten-Shops aus der Wishlist. |
| **Bildergalerie** | Alle Gerätebilder als Kacheln mit Suche und Filtern; Klick öffnet das Gerät. |
| **Seriennummer, Kauf & Garantie** | Seriennummer, Kaufdatum, Händler, Preis, Garantie (aus Kaufdatum berechenbar) und Kaufbelege je Gerät. |
| **Wishlist** | Wunschgeräte mit Zielpreis und Händler-Link; mit einem Klick als gekauft ins Inventar übernehmen oder direkt löschen. |
| **Wünsche per Telegram** | Unterwegs Shop-Link oder Gerätenamen (mit Zielpreis) an den eigenen Telegram-Bot schicken; Abholen beim Start und alle 15 Minuten, Eingang „Wünsche vom Handy“ zum Übernehmen oder Verwerfen; nur der verbundene Chat, Schlüssel verschlüsselt pro Rechner. |
| **Preisalarm** | Prüft je Wunsch die Shop-Links, sucht in den Favoriten-Shops und liest kleinanzeigen.de (deutschlandweit); Alarm bei Preis unter Zielpreis, Preissenkung und neuen Anzeigen; günstigster Preis an jedem Wunsch, Fenster „Angebote“ mit Ausblenden, eigenem Suchbegriff und Preisverlauf; Hinweis in der Übersicht; Prüfung beim Start (1× täglich) oder per Knopf. |
| **Eurorack** | Gehäuse in echter Breite (z. B. 2 × 140 HP), Module per Drag & Drop verschieben – auch zwischen Gehäusen und in das virtuelle Rack „Nicht eingebaut“. |
| **Studio-Plan** | Verkabelung von Anschluss zu Anschluss: jedes Gerät hat eigene Audio-Ein-/Ausgänge, MIDI Out/Thru/In und USB, im Geräte-Editor angelegt und verbunden; pro Gerät ein-/ausblendbar (Eurorack-Module standardmäßig aus). Patchbay (Punkte mit oben Eingang, unten Ausgang, Frontansicht in zwei Reihen), Mischpult, Audio-Interface, MIDI-Router und USB-Hub mit nummerierten Anschlüssen; durchgehender Signalweg (z. B. Out 1 → PX3000 Punkt 1 → RX1202FX K1), „Wo hängt …?“, MIDI-Kanäle; alles als PDF. |
| **Racks & Strom** | 19"-Racks mit Höheneinheiten und Steckdosenleisten (Position frei wählbar, belegte HE gesperrt); Geräte und Leisten per Klick in HE einsetzen und an Steckdosen hängen oder im Geräte-Editor zuordnen; Rack-Übersicht, offene Punkte und PDF. |
| **Kabel** | Kabelbestand als Mengen je Typ (Stecker, Länge, Anzahl, Farbe, Lagerort); Abgleich mit dem Studio-Plan über die Buchsen der Anschlüsse: verwendet, frei, fehlt; fehlende Kabel per Klick auf die Wishlist; Kabeltyp je Verbindung fest zuweisbar (nur passende Typen zur Auswahl); Netzkabel je Gerät; PDF. |
| **Verliehen an** | Verleihen mit Person, Kontakt, Datum, Rückgabe bis und Notiz; Zurücknehmen mit Rückgabe-Vermerk und Wiederherstellung des Status; Verlauf je Gerät; „Verliehen an …“ im Katalog (überfällig in Rot), Hinweis in der Übersicht. |
| **Wartung & Pflege** | Einträge wie Saitenwechsel, Setup oder Reinigung mit Kosten; Erinnerungen in Monaten pro Gerät, allgemeine Saitenwechsel-Erinnerung; Übersicht „Fällige Wartung“. |
| **Verkaufsliste** | Geräte zum Verkauf mit Preisvorschlag (Reverb-Median), Anzeigentext für Kleinanzeigen, Verkauf mit Erlös und Datum, Historie. |

## Software

| Funktion | Kurzbeschreibung |
|---|---|
| **Software-Verwaltung** | DAW, Plugins, Sample-Libraries, Editoren, Treiber und Utilities mit Version, Format und Kategorie, mit beliebig vielen Geräten verknüpfbar (z. B. ein Treiber für mehrere Geräte). |
| **Lizenzen & Abos** | Lizenzverwaltung (iLok, Native Access …), Konto, verdeckter Lizenzschlüssel (Anzeigen/Kopieren), Aktivierungen, Übertragbarkeit; Abos mit Verlängerung, Kosten/Jahr und Kündigungsfrist. Hinweise 60 Tage vorher. |
| **Installation** | Installiert auf welchem Rechner (der aktuelle Rechner ist markiert), Pfad, Größe, Download-Seite, Systemanforderungen. |
| **Installer je Plattform** | Beliebig viele Installer je Software (z. B. Windows und macOS); Plattform an der Endung erkannt (.exe/.msi, .dmg/.pkg, .deb/.AppImage) und änderbar; Anzeige als „Installer (macOS)“; der Start-Scan hängt weitere Installer an dieselbe Software. |
| **Checkliste Neuinstallation** | PDF je Rechner oder für alle: erst Lizenz-Manager und Konten, dann jede Software zum Abhaken, mit dem zum Rechner passenden Installer (Schlüssel nur maskiert). |

## Dateien & Dokumente

| Funktion | Kurzbeschreibung |
|---|---|
| **Dateiablage** | Rechnungen, Manuals, Software, Presets, Samples, Firmware und Treiber liegen in gleichnamigen Ordnern neben dem Datenordner (Unterordner erlaubt); die Datenbank speichert nur Verweise. Alle sieben Ordner sind in den Einstellungen unter „Ablageordner“ änderbar; Verweise auf alte oder nicht mehr vorhandene Orte setzt die App beim Start auf den Standard zurück. |
| **Start-Scan** | Neue Dateien in den Ablageordnern werden beim Start erkannt und automatisch dem passenden Gerät bzw. der Software zugeordnet; unklare Fälle im Dialog „Neue Dateien zuordnen“. |
| **Rechnungen zuordnen** | Neue PDF-Rechnungen (Thomann, Amazon, Gear4music u. a.) werden gelesen, Positionen Geräten zugeordnet; Beleg, Kaufdatum, Händler, Preis und Garantie werden übernommen. |
| **Seite „Dateien“** | Vier Reiter, durchsuchbar: Dokumente (Handbücher, Kurzanleitungen, Belege) · Firmware · Software & Treiber · Sounds & Presets; Menü mit Öffnen, Im Explorer anzeigen, Entfernen; „Ordner öffnen“. |
| **Firmware mit Dateien** | Update-Dateien, Changelogs, Anleitungen und Update-Programme am Firmware-Eintrag; Version aus dem Dateinamen erkannt, „Update verfügbar“, wenn die Datei neuer ist als der eingetragene Stand; Hilfsdateien entpackter Update-Programme werden ausgeblendet. |
| **Treiber** | Dateien im Ordner Treiber werden automatisch als Software vom Typ „Treiber“ mit Version und Installer angelegt und mit den passenden Geräten verknüpft. |
| **Sounds & Presets** | SysEx-Dateien, Presets und Sample-Packs je Gerät oder Software, mit Notiz (z. B. „Bass für Song X“); Ablage in Presets bzw. Samples. |

## Recherche & Werte

| Funktion | Kurzbeschreibung |
|---|---|
| **Online-Recherche** | Bilder, Beschreibung, Gebrauchtpreise (Reverb), Eurorack-Daten (ModularGrid) kostenlos. |
| **Hersteller-Recherche** | Fertige Browser-Suchen für Produktseite, Handbuch-PDFs, Software-/Firmware-Downloads und YouTube-Videos; YouTube-Suche als Link speicherbar. |
| **Kleinanzeigen-Suche** | Deutschlandweite Suche auf kleinanzeigen.de für Wishlist, Gerätedetails und Verkauf. |
| **Statistik** | Gesamtwert, geschätzter Marktwert, Wert nach Kategorie, Geräte nach Hersteller. |
| **PDF / Drucken** | Auf jeder Übersichtsseite oben: Geräte (angezeigte Liste) und Versicherungsliste (mit Fotos, Zeitwerten, Zwischensummen), Wishlist, Verkaufsliste (zum Verkauf und verkauft mit Erlös), Eurorack (je Gehäuse mit Reihen, HP-Position und Belegung), Studio-Plan, Racks & Strom, MIDI-Kanäle, Software-Liste (ohne Lizenzschlüssel) und Checkliste Neuinstallation, Dateien (aktueller Reiter), Statistik; dazu Gerätedatenblatt – mit Vorschau, direkt als PDF speichern oder drucken. |
| **CSV-Export** | Inventar als CSV für Excel. |

## Daten, Sicherheit & Oberfläche

| Funktion | Kurzbeschreibung |
|---|---|
| **Installation** | Windows-Installer für alle Benutzer oder nur den angemeldeten Benutzer (mit Startmenü, Desktop-Verknüpfung, Update und Deinstallation) oder einzelne EXE ohne Installation; Daten je Benutzer in `%APPDATA%\StudioInventory`. Das Setup legt die Demo-Daten an, sofern im Anwendungsordner noch keine Daten liegen. Die Deinstallation fragt, ob die Anwendungsdaten in AppData mit gelöscht werden (Standard: nein, bei vorhandenem Inventar zweite Rückfrage); ein gewählter Datenordner außerhalb, z. B. in Synology Drive, bleibt immer erhalten. |
| **Updates** | Prüfung beim Start gegen die GitHub-Releases, Hinweis mit Änderungen und „Jetzt installieren“ (Setup still bzw. EXE-Austausch, Neustart, vorher SHA-256-Prüfung, bei signiertem Programm auch Prüfung des Zertifikats); digitale Signatur mit eigenem Zertifikat „DoeKlong“; überspringen, pro Rechner abschaltbar; öffentliches Repository, kein Token nötig. |
| **Android-App & Handy-Kopie** | Optional pro Rechner: Kopie (ohne Lizenzschlüssel, Zugangsdaten und Dateien) als `StudioInventory-Handy.zip` in Google Drive; Android-App zeigt sie offline an und schickt neue Wünsche über den Ordner `vom-handy` zurück, die in „Wünsche vom Handy“ erscheinen; die Hauptdaten bleiben lokal. |
| **WebView (Handy-Ansicht)** | Nur lesende Webseite des Inventars fürs Handy im Ordner `WebView` im Projektordner (Ausgabeordner änderbar) (für den eigenen Webserver, z. B. Synology Web Station): Suche „Hab ich das schon?“, Gerätedetails, Wishlist, Software, Kabel, Racks; Bereiche und Angaben in den Einstellungen wählbar; Aktualisierung beim Beenden; als App auf dem Startbildschirm, über https offline nutzbar; Lizenzschlüssel und Zugangsdaten werden nie exportiert. |
| **Synchronisation** | Datenordner frei wählbar (Standard: `%APPDATA%\StudioInventory\Data`, z. B. auch in Synology Drive); ein umbenannter Datenordner wird automatisch gefunden; „Datenordner verschieben“ zieht Datenordner und Ablageordner samt Inhalt an einen beliebigen Ort um; fehlt die Datenbank, fragt die App nach, statt ein leeres Inventar anzulegen; liegen im gewählten Ordner schon Daten, fragt die App „nutzen oder überschreiben“ (vorher Sicherung in Backups); Sperrhinweis, wenn das Inventar auf einem anderen Rechner offen ist; Warnung bei Konfliktkopien. |
| **Zweites Sicherungsziel** | Zusätzliche Kopie pro Rechner, z. B. auf einer externen Platte: Datenbank beim Beenden (30 Stände), Bilder und Ablageordner im Hintergrund; im Ziel wird nie gelöscht, geänderte Dateien wandern nach `_Ersetzt`; Hinweis nach 14 Tagen ohne Sicherung. |
| **Datenqualität prüfen** | Bericht: Geräte ohne Seriennummer, Kaufbeleg, Kaufdaten oder Bild, fehlende Dateien, mögliche Doppelte; Filter, „Öffnen“, dauerhaft ausblenden, als PDF. |
| **Automatische Sicherung** | Sicherung beim Beenden in `Data\Backups` (nur bei Änderungen), Anzahl einstellbar, Wiederherstellung über die Einstellungen. |
| **Skins** | Studio Teal, Hell, Vintage Amp, Synthwave, Aluminium, Hoher Kontrast – live umschaltbar, pro Rechner; eigene Skins als Datei (Ordner Skins) mit Skin-Editor und Live-Vorschau; Akzentfarbe (Skin, Windows, eigene); automatisch hell/dunkel wie Windows oder nach Uhrzeit; Dekor (Regler, Röhren, Raster, Fader, aus) und Schrift wählbar. |
| **Name und Marke** | Das Programm heißt StudioInventory, Herausgeber ist DoeKlong. App-Symbol (Seitenleiste, Fenster, Taskleiste, Installer, WebView, Android-App) und Schriftzug „DoeKlong“ unter Einstellungen → Über; Vorlagen als SVG in `Assets/Brand`. |
| **Studio & Logo** | Studioname, Untertitel, Kürzel und eigenes Logo in Seitenleiste, Handbuch-Deckblatt und PDF-Berichten; PDF-Farben Standard oder Skin-Akzent. |
| **Bedienung** | Gruppierte, einklappbare Seitenleiste; globale Suche (Strg+K) über Geräte, Software, Dateien, Notizen und Befehle; Kurzmeldungen; Darstellungsgröße Kompakt bis Sehr groß; Strg+N legt auf jeder Seite Neues an; Sprungleisten in Gerätedetails und Einstellungen; Esc/Strg+W schließt Dialoge, sichtbarer Tastaturfokus; Stift, Papierkorb und ⋯ überall gleich (Regeln in `DESIGN.md`). |
| **Hilfe & Handbuch** | Menüpunkt „Hilfe“ mit Inhaltsverzeichnis und Suche, F1 öffnet die Hilfe in einem eigenen Fenster beim Abschnitt zur aktuellen Seite; „Handbuch als PDF“ erzeugt das komplette Handbuch mit Deckblatt und Inhaltsverzeichnis in der gewählten Sprache. Eigene Hilfe: `Localization/help-xx.md`. |
| **Sprache & Region** | Deutsch, Englisch, Französisch oder Niederländisch und Format für Datum, Zahlen und Preise (Deutschland, UK, USA, Frankreich, Niederlande), pro Rechner, umschaltbar ohne Neustart. Übersetzt werden Oberfläche, Meldungen, PDF-Berichte und Anzeigentexte, mit Einzahl/Mehrzahl; gespeicherte Werte sind sprachneutral. Sprachdateien: `Localization/<Sprache>.txt` (`de.txt` = Vorlage). |
| **Eigene Übersetzungen** | Mit dem Setup installiert liegt `Localization` im Programmordner; Dateien im Ordner `Localization` des Projektordners haben Vorrang. Ohne Installation enthält der Ordner `Localization` im Projektordner alle Sprachdateien (de/en/fr/nl.txt) und die Hilfe (help-xx.md) zum Bearbeiten; eigene Änderungen bleiben bei neuen Versionen erhalten, neue Texte kommen automatisch hinzu; neue Dateien (z. B. `it.txt`) sind neue Sprachen; fehlende Übersetzungen in `fehlend-xx.txt`; „Übersetzungen neu laden“ ohne Neustart. |
| **Fenster** | Dialoge passen sich automatisch an die Bildschirmhöhe an; Kontextmenüs verwenden immer die normale Schrift; Datumsfelder mit Kalender in den Farben des Skins. |
