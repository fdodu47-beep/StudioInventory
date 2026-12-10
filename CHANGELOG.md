# Änderungsprotokoll – StudioInventory

Die aktuelle Versionsnummer steht in der Datei `VERSION` (wird in EXE, Titelleiste und Build-Ordner übernommen).

## 1.40.3 – 10.12.2026
- **Keine leere Demo-Datenbank mehr nach einem Umzug:** Fehlte im Datenordner die `inventar.db`, legte die App bisher
  stillschweigend ein neues Inventar mit den Demo-Daten an – z. B. wenn sie gestartet wurde, bevor die Datenbank beim
  Umzug angekommen war. Jetzt gilt: Ist statt des Datenordners der Projektordner eingetragen, nimmt die App dessen
  Ordner `Data`. Deuten Sicherungen, Bilder oder Ablageordner (Rechnungen, Manuals …) auf vorhandene Daten hin, fragt
  sie nach: **Ja** = Ordner mit der Datenbank auswählen, **Nein** = neues, leeres Inventar (ohne Demo-Daten),
  **Abbrechen** = beenden, um den Umzug abzuschließen. Demo-Daten entstehen nur noch im Standardordner, wenn dort gar
  keine Daten liegen – das gilt auch für das Setup.
- **Datenordner verschieben:** Neuer Knopf in den Einstellungen unter „Daten“. Er verschiebt den Datenordner samt Inhalt
  (Datenbank, Bilder, Dokumente, Backups) und die Ordner daneben (Rechnungen, Manuals, Software, Presets, Samples,
  Firmware, Treiber, Localization, Skins) in einen frei wählbaren Ordner. Vorher entsteht eine Sicherung; der Umzug
  läuft beim Neustart, bevor das Inventar geöffnet wird. Die Datenbank wird zuerst kopiert und geprüft, erst dann wird
  der alte Ort geräumt. Dateien, die am Ziel schon liegen, werden nie überschrieben.
- **Datenordner ändern:** Liegen im gewählten Ordner nur die Demo-Daten, sagt die App das ausdrücklich und schlägt
  „überschreiben“ vor.

## 1.40.2 – 09.12.2026
- **Deinstallation fragt nach den Anwendungsdaten:** Nach dem Entfernen des Programms fragt die Deinstallation, ob auch
  die Anwendungsdaten dieses Benutzers in AppData gelöscht werden sollen (`%LOCALAPPDATA%\StudioInventory` mit
  Einstellungen, Sprache, Skins und WebView-Zwischenspeicher sowie `%APPDATA%\StudioInventory` mit dem
  Standard-Datenordner; auch Reste unter dem alten Namen). Standard ist „Nein“ – dann bleibt alles erhalten.
- Liegt in diesen Ordnern ein Inventar (`inventar.db`), folgt eine zweite, deutliche Rückfrage, bevor etwas gelöscht wird.
- Ein in den Einstellungen gewählter Datenordner außerhalb von AppData, z. B. der Projektordner in Synology Drive mit
  Data, Backups, Rechnungen und Manuals, wird nie gelöscht; die Frage nennt ihn ausdrücklich.
- Eine stille Deinstallation (z. B. per Skript) löscht keine Daten.
- **Localization im Programmordner:** Das Setup installiert die Sprach- und Hilfedateien (de/en/fr/nl.txt,
  help-xx.md) in `Localization` neben der EXE; die Deinstallation entfernt den Ordner mit dem Programm. Dateien im
  Ordner `Localization` des Projektordners (Nutzerverzeichnis) haben Vorrang – dort genügen eigene Änderungen, vollständige
  Kopien legt die App dort nicht mehr neu an. Ohne Installation (einzelne EXE) gilt wie bisher nur der Projektordner.
- **Demo-Daten beim Installieren:** Das Setup legt die Demo-Daten im Anwendungsordner (`%APPDATA%\StudioInventory\Data`)
  an – nur wenn dort noch keine Daten liegen und kein eigener Datenordner gewählt ist. Ein Update ändert vorhandene
  Daten nie.
- **Einstellungen ohne alte Ordner:** Zeigen Ablageordner (Rechnungen, Manuals, Software, Presets, Samples, Firmware,
  Treiber), der WebView-Ausgabeordner oder der zuletzt genutzte PDF-Ordner noch auf einen alten Ort – unter dem alten
  Namen `FUStudioInventar`, einen nicht mehr vorhandenen Ordner oder ausdrücklich auf den Standardordner –, stellt die
  App sie beim Start auf den Standard zurück. Bewusst gewählte, vorhandene Ordner bleiben; ein gerade nicht verbundenes
  Netzlaufwerk ebenfalls.
- **Datenordner ändern – vorhandene Daten nutzen oder überschreiben:** Liegt im gewählten Ordner schon ein Inventar,
  fragt die App: **Ja** nutzt die vorhandenen Daten, **Nein** überschreibt sie mit dem aktuellen Inventar (nach einer
  zweiten Rückfrage; die vorhandene Datenbank wird vorher als `Backups\inventar_vor-ueberschreiben_….db` im
  Zielordner gesichert), **Abbrechen** ändert nichts. Ist das Inventar dort auf einem anderen Rechner geöffnet, wird
  nicht überschrieben.

## 1.40.1 – 09.12.2026
- **Projektordner frei verschiebbar:** Zeigt der gespeicherte Datenordner noch auf den alten Ort (z. B.
  `…\SynologyDrive\Mucke\FUStudioInventar\Data`) und liegt der Projektordner jetzt woanders (z. B.
  `…\SynologyDrive\Claude\StudioInventory`), sucht die App beim Start in der Nähe des alten Pfads danach und stellt den
  Verweis automatisch um. Findet sie ihn nicht, bietet die Meldung „Ordner auswählen …“ an (Projekt- oder Datenordner).
  Die bisherige Wahl „nur für diese Sitzung den lokalen Standardordner verwenden“ entfällt – sie zeigte nur die
  Beispieldaten.
- **Programm-Symbol mit transparentem Hintergrund:** Desktop, Taskleiste und Startmenü zeigen nur noch die Balken
  (grau und orange) ohne Feld, damit passt das Symbol zu hellen und dunklen Hintergründen.
- **Kostenpflichtige KI-Recherche entfernt:** Online-Recherche, Hersteller-Recherche und Anzeigentext kommen ohne
  Claude-API aus; die Einstellung „KI-Recherche (Claude API)“ mit API-Key, Modell und Websuche ist entfallen.
  Die Hersteller-Recherche bietet fertige Browser-Suchen (Produktseite, Handbuch-PDF, Firmware, YouTube).
- **Kein GitHub-Token mehr:** Das Repository ist öffentlich, die Update-Prüfung braucht keinen Zugriffstoken; das
  Eingabefeld unter Einstellungen → Updates ist entfallen.

## 1.40.0 – 09.12.2026
- **Neuer Name StudioInventory, neue Marke DoeKlong:** Programm, EXE, Setup, Titelleiste, Handbuch, WebView und
  Android-App heißen jetzt StudioInventory; Herausgeber ist DoeKlong, mit neuem Logo (App-Symbol, Seitenleiste,
  Einstellungen → Über, Installer, WebView, Android-App). Vorlagen in `Assets/Brand`.
- **Alles wird automatisch übernommen:** Einstellungen in AppData, der gewählte Datenordner (auch wenn der
  Projektordner in Synology Drive in `StudioInventory` umbenannt wird), verschlüsselte Zugangsdaten (API-Key, Tokens),
  das zweite Sicherungsziel und die Handy-Kopie (`StudioInventory-Handy.zip`, die alte Datei wird entfernt).
- **Seitenleiste:** ohne eigenes Logo und ohne Kürzel steht dort das DoeKlong-Symbol; ein Kürzel ist jetzt optional.
- **Installer:** installiert in den Programmordner „StudioInventory“ und entfernt den bisherigen Programmordner samt
  Verknüpfungen (die Daten bleiben unberührt). Zertifikat und `DoeKlong-Zertifikat-installieren.cmd` werden mit
  installiert, sobald das Zertifikat im Repository liegt.
- **Signatur:** neues Zertifikat „DoeKlong“ – einmalig mit `installer/DoeKlong-Zertifikat-erstellen.ps1` erzeugen,
  Secrets `DOEKLONG_SIGN_PFX` und `DOEKLONG_SIGN_PASSWORD` anlegen.
- **Updates:** die Prüfung findet die Releases im Repository `StudioInventory` und, solange es noch nicht umbenannt
  ist, unter dem bisherigen Namen. Wegen des neuen Zertifikats diese Version einmal von Hand installieren.
- **Android-App:** neue Kennung `de.doeklong.studioinventory` – die bisherige App einmal deinstallieren.

## 1.39.1 – 06.12.2026
- **DoeKlong-Symbol in der Seitenleiste:** Ohne eigenes Logo und ohne Kürzel steht oben links jetzt das
  DoeKlong-Symbol statt der Buchstaben. Ein eigenes Logo oder ein anderes Kürzel (Einstellungen → Studio & Logo) hat
  weiterhin Vorrang.
- **Digitale Signatur (Herausgeber „DoeKlong“):** Der Build kann EXE und Setup mit einem eigenen Zertifikat signieren
  (mit Zeitstempel). `DoeKlong-Zertifikat-installieren.cmd` trägt das Zertifikat einmal je Rechner als vertrauenswürdig
  ein. Ist das Programm signiert, installiert das Update nur noch Dateien mit demselben Zertifikat.

## 1.39.0 – 06.12.2026
- **Neues Programm-Logo DoeKlong:** neues App-Symbol in Fenster, Taskleiste, Startmenü, Installer, WebView-App und
  Android-App (als Vektorgrafik nachgebaut, gestochen scharf von 16 bis 512 Pixel). Unter **Einstellungen → Über**
  steht der Schriftzug „DoeKlong“; der Installer nennt DoeKlong als Herausgeber.
- Das Studio-Logo in der Seitenleiste (Kürzel oder eigenes Bild) bleibt unverändert.
- Vorlagen in `Assets/Brand` (Symbol als SVG, dunkel und hell, sowie der Schriftzug).

## 1.38.1 – 03.12.2026
- **Einstellungen:** Links zu allen Abschnitten oben auf der Seite; beim Scrollen bleibt eine Leiste mit denselben
  Links und „Nach oben“ sichtbar (wie in den Gerätedetails). Neue Abschnitte erscheinen dort automatisch.

## 1.38.0 – 03.12.2026
- **Handy-Kopie für die Android-App (optional):** Die Daten bleiben lokal. Unter **Einstellungen → Android-App
  (Handy-Kopie)** schreibt die App beim Beenden oder mit „Jetzt aktualisieren“ die Datei `StudioInventory-Handy.zip` in
  einen Ordner von „Google Drive für Windows“ – mit denselben Bereichen und Angaben wie die WebView, ohne
  Lizenzschlüssel, Zugangsdaten und Dateien. Ein- und Ausschalten sowie der Ordner gelten pro Rechner.
- **Wünsche aus der Android-App:** Dateien im Unterordner `vom-handy` werden beim Start und alle 5 Minuten in
  **Wünsche vom Handy** übernommen (wie Telegram-Wünsche, mit Hinweis „Android-App“); „Jetzt abholen“ prüft beide Wege.
- **Neu: Android-App (erste Version, Deutsch):** zeigt die Handy-Kopie offline an (Suche „Hab ich das schon?“,
  Geräte, Wishlist, Software, Kabel, Racks – wie die WebView), holt beim Start den neuesten Stand und legt neue Wünsche
  als Datei im Ordner `vom-handy` ab. Installation über die APK-Datei aus dem Release (ohne Play Store).
- Konzept und nächste Schritte in `SYNC.md`.

## 1.37.0 – 02.12.2026
- **Oberfläche nach den neuen Gestaltungsregeln (`DESIGN.md`), Paket A:**
  - **Bearbeiten überall gleich:** Kabeltypen, Verleih, Racks und Steckdosenleisten haben Stift und Papierkorb statt der
    Text-Links „Bearbeiten“/„Löschen“. Die Vorschau im Katalog zeigt „Details öffnen“ und „Alles bearbeiten … (F2)“.
  - **Besser lesbar:** Platzhaltertexte und blasse Hinweise erreichen in allen Skins mindestens 4,5 : 1 Kontrast; im
    Skin Aluminium und Hell ist die Akzentfarbe als Text etwas dunkler. „frei x HP“ im Eurorack ist heller, die Balken
    „Geräte nach Hersteller“ in der Statistik nutzen die Skin-Farbe.
  - **Einheitliche Begriffe:** „Als PDF exportieren“ für die Auswahl im Katalog, „PDF / Drucken“ in „Datenqualität
    prüfen“, „Gerät hinzufügen …“ im Studio-Plan; Hinweise zum Firmware-Stand verweisen auf den Stift statt auf
    „Bearbeiten“.
  - **Tastatur:** **Strg+N** legt auf jeder Seite Neues an (Neues Gerät, Neuer Wunsch, Neue Software, Neues Modul …);
    die ⋯-Knöpfe haben den Tooltip „Weitere Aktionen“.
  - **Titelleiste:** „Version 1.37.0“ statt „NATIVE … · SQLITE“.

## 1.36.1 – 02.12.2026
- **Gerätedetails aufgeräumt:**
  - **Stift je Karte:** Übersicht, Technische Daten, Kauf & Garantie, Firmware-Stand und Links werden direkt in der Karte
    bearbeitet – Speichern/Enter übernimmt, Abbrechen/Esc verwirft. Gespeichert wird nur die jeweilige Karte.
  - **Knopfleiste oben:** nur noch „Recherche ▾“ (Online-Recherche, Hersteller-Recherche, Kleinanzeigen), „Verleihen“
    bzw. „Zurücknehmen“, „Verkaufen“ und „Mehr“ (Als PDF exportieren, Alles bearbeiten … (F2), Gerät löschen …).
  - **Bilder** nur noch in der Bildkarte: „+“ neben den Vorschaubildern (Datei, Zwischenablage, online suchen), Strg+V
    oder Ziehen auf das Bild.
  - Das große Bearbeiten-Fenster gibt es weiter unter „Mehr → Alles bearbeiten“ (F2), z. B. für Anschlüsse und Rack.
- **Kabel im Studio-Plan:** Die Kabelauswahl je Verbindung zeigt nur noch Kabeltypen, deren Stecker zu den Buchsen
  passen. Eine bereits gespeicherte, unpassende Zuweisung bleibt markiert sichtbar, damit sie sich ändern lässt. Fehlt die
  Buchse oder gibt es keinen passenden Typ, ist die Auswahl gesperrt; ein Hinweis nennt den Grund.

## 1.36.0 – 02.12.2026
- **Verliehen an:**
  - **Verleihen** in den Gerätedetails: an wen (bekannte Namen zur Auswahl), Kontakt, Datum, Rückgabe bis und Notiz;
    das Gerät bekommt den Status „Verliehen“.
  - **Zurücknehmen** mit Datum und Rückgabe-Vermerk (z. B. „Kratzer am Gehäuse“); der Status von vorher wird
    wiederhergestellt.
  - **Karte „Verleih“** in den Gerätedetails mit aktuellem Verleih und Verlauf, alle Einträge bearbeitbar.
  - **Katalog:** Status „Verliehen an …“, überfällige Rückgabe in Rot; die Suche findet auch den Namen.
  - **Übersicht:** Hinweis mit allen verliehenen Geräten (überfällige zuerst) und Sprung zum gefilterten Katalog;
    Befehl „Verliehene Geräte“ in der Suche (Strg+K).
  - Wird der Status von Hand von „Verliehen“ weggeändert, gilt der Verleih als zurückgegeben.
  - **WebView:** neue Angabe „Verleih (an wen, seit wann)“, anfangs aus.
- **Wünsche per Telegram:** Unterwegs einen Shop-Link oder Gerätenamen (gern mit Zielpreis, z. B. „Moog Labyrinth bis
  650 €“) an den eigenen Telegram-Bot schicken. Die App holt die Nachrichten beim Start und alle 15 Minuten ab (ohne
  eigenen Server), der Bot bestätigt den Eingang. Auf der Wishlist erscheint „x Wünsche vom Handy“ (auch als Hinweis in der
  Übersicht); „Übernehmen“ öffnet „Neuer Wunsch“ mit Name, Zielpreis und den Daten der Produktseite, „Verwerfen“ löscht.
  Einrichtung unter Einstellungen → Wünsche per Telegram; der Zugangsschlüssel des Bots wird verschlüsselt pro Rechner
  gespeichert, angenommen werden nur Nachrichten aus dem verbundenen Chat.
- **Wishlist:** Wünsche lassen sich direkt löschen (Papierkorb am Wunsch, mit Rückfrage und Sicherung „vor-loeschen“);
  gefundene Angebote und Preisverlauf werden mit entfernt.
- **Wishlist-Darstellung:** Die Knöpfe stehen jetzt in einer eigenen Zeile unter Name und Preis; lange Bezeichnungen,
  Kategorie und Hersteller werden nicht mehr abgeschnitten, der Name bricht bei Bedarf um.
- **Behoben:** Auswahlfelder, in die man auch selbst tippen kann (z. B. Stecker A/B unter „Kabeltyp hinzufügen“),
  zeigten die gewählte Stecker-Art nicht an und übernahmen sie nicht. Sie haben jetzt ein Eingabefeld: Auswahl aus der Liste
  oder eigener Text.
- **Neuer Modultyp „Gitarre“** im Geräte-Editor; Gitarren bekommen automatisch die allgemeine
  Saitenwechsel-Erinnerung.

## 1.35.1 – 02.12.2026
- **Preisalarm – Kleinanzeigen:** Die Ergebnisseite von kleinanzeigen.de hat einen neuen Aufbau; die Anzeigen wurden
  deshalb nicht erkannt („0 Anzeigen“ im Protokoll). Gelesen werden jetzt der neue und der bisherige Aufbau: Titel,
  Preis mit VB, durchgestrichener alter Preis, Ort, Datum und „Versand möglich“.
- Zubehörwörter wie „Decksaver“, „Tasche“ oder „Netzteil“ schließen eine Anzeige nicht mehr aus – „Hydrasynth mit
  Decksaver“ ist das Gerät selbst. Zubehör wird über die Preisgrenze (unter 30 % des Zielpreises) aussortiert; fest
  ausgeschlossen bleiben Gesuche, defekte Geräte und Bastlerware.

## 1.35.0 – 02.12.2026
- **Preisalarm für die Wishlist:**
  - **Quellen:** Shop-Links am Wunsch, automatische Suche in den Favoriten-Shops mit Such-Adresse (bester passender
    Artikel, wird gemerkt und bei jeder Prüfung neu gelesen) und **kleinanzeigen.de** (deutschlandweit, nur Angebote; Titel,
    Preis mit VB, alter Preis, Ort, Datum, „Versand möglich“).
  - **Alarm** bei einem Preis bei oder unter dem Zielpreis, bei gesunkenem Shop- oder Anzeigenpreis und bei jeder neuen
    Kleinanzeige seit der letzten Prüfung; Preisverlauf der Shops je Tag.
  - **Prüfung** beim Start im Hintergrund (höchstens einmal täglich, abschaltbar) und mit „Preise prüfen“ auf der Wishlist.
  - **Wishlist:** je Wunsch günstigster Shop-Preis, Zahl der Kleinanzeigen mit günstigstem Preis und Alarm-Hinweis;
    Knopf „x neue Angebote“; neues Fenster **Angebote** je Wunsch mit allen Angeboten, Öffnen, Ausblenden, eigenem
    Suchbegriff, Ausschlusswörtern, Preisalarm ein/aus und Preisverlauf.
  - **Übersicht:** Hinweis „Preisalarm: x neue Angebote“.
  - Aussortiert werden Gesuche, Tausch, Zubehör, defekte Geräte und Anzeigen unter 30 % des Zielpreises (einstellbar).
  - **Einstellungen → Preisalarm:** automatische Prüfung, Kleinanzeigen und Shop-Suche ein/aus, Zubehör-Grenze,
    „Preise jetzt prüfen“, Protokoll der Abrufe.
- **WebView:** Der Ausgabeordner ist unter Einstellungen → WebView änderbar („Ordner ändern …“, „Standard
  wiederherstellen“); liegt er im Projektordner, wird er relativ gespeichert und passt so auf allen Rechnern.

## 1.34.0 – 02.12.2026
- **WebView – nur lesende Handy-Ansicht des Inventars („Hab ich das schon?“):**
  - Die App schreibt eine statische Webseite in den Ordner **WebView** im Projektordner (neben „Data“): `index.html`,
    `data.js` mit den Daten, Vorschaubilder (`img`) sowie Manifest, Service Worker und Symbol für die Installation als App.
    Die Einbindung in den Webserver (z. B. Web Station der Synology) erfolgt durch dich.
  - **Auf dem Handy:** Suche mit Hinweis „Hast du schon“ / „Steht auf der Wishlist“ / „Nicht im Inventar“ (auch über die
    Software), Filter nach Kategorie, Detailseite je Gerät, Reiter Geräte, Wishlist, Software, Kabel und Racks (Belegung
    nach Höheneinheit, Steckdosenleisten mit Dosen). Hell-/Dunkelmodus wie das Handy, Sprache wie die App; über https
    auch offline mit dem zuletzt geladenen Stand.
  - **Einstellungen → WebView:** Bereiche (Wishlist, verkaufte Geräte, Software, Kabel, Racks & Strom) und Angaben zu den
    Geräten (Bilder, Inventarnummer, Beschreibung, technische Daten, Standort, Strom, Anschlüsse, Links, Seriennummer,
    Kaufdaten, Garantie, Preise, Marktwert, Angebotspreis, Notizen) einzeln wählbar; Titel der Seite; „Jetzt aktualisieren“,
    „Im Browser öffnen“, „Ordner öffnen“. Preise, Seriennummern und Notizen sind anfangs aus.
  - Aktualisierung automatisch beim Beenden (abschaltbar) und über die Suche (Strg+K) „WebView aktualisieren“; Vorschaubilder
    werden nur bei geänderten Bildern neu erzeugt.
  - Lizenzschlüssel, Konto-E-Mails, Zugangsdaten und Dateien werden nie exportiert.

## 1.33.0 – 02.12.2026
- **Kabel-Inventar (neue Seite „Kabel“ unter Studio):**
  - **Bestand** als Mengen je Kabeltyp mit Stecker A/B, Länge, Anzahl (− / + direkt in der Liste), Farbe, Lagerort und
    Notiz; Suche und Filter nach Stecker; „im Studio-Plan“ und „frei“ werden berechnet.
  - **Was brauche ich?** Jede Verbindung im Studio-Plan bekommt automatisch einen passenden, freien Kabeltyp (Kombi-Buchse
    passt zu XLR und Klinke); was fehlt, steht nach Steckerpaar zusammengefasst da und kommt per Klick einzeln oder komplett
    **auf die Wishlist**. Verbindungen ohne Buchsenangabe werden mit den betroffenen Geräten aufgeführt.
  - **Kabel im Studio-Plan:** jede Verbindung mit Steckern, Kabel und Status; Kabeltyp fest zuweisbar, Filter „nur offene“.
  - **PDF / Drucken:** Bestand, Fehlliste und Kabel im Studio-Plan.
- **Buchse je Anschluss:** Im Geräte-Editor haben Audio-Anschlüsse neben der Art des Signals jetzt eine Buchse (Klinke 6,3
  mono/TRS, XLR, XLR/Klinke-Kombi, Miniklinke, Cinch, Speakon, Toslink, S/PDIF); bei Patchbay, Mischpult, Interface,
  MIDI-Router und USB-Hub für alle nummerierten Anschlüsse auf einmal („Buchsen“).
- **Netzkabel je Gerät** unter „Rack & Strom“ aus dem Kabelbestand (oder „kein Netzkabel“ bei Steckernetzteilen).

## 1.32.0 – 02.12.2026
- **Windows-Installer** (StudioInventory_Setup_vX.exe, wird bei jedem Release mitgebaut): fragt beim Start, ob für
  **alle Benutzer** (Programme, Administratorrechte) oder **nur für den angemeldeten Benutzer** (ohne Administratorrechte)
  installiert wird; Eintrag im Startmenü, Desktop-Verknüpfung auf Wunsch, Programmstart am Ende; ein neueres Setup
  aktualisiert die Installation, die Deinstallation lässt die Daten unangetastet. Sprachen: Deutsch, Englisch, Französisch,
  Niederländisch.
- **Daten im AppData-Ordner des Benutzers:** Der Standard-Datenordner ist jetzt `%APPDATA%\StudioInventory\Data`, die
  Ablageordner, Localization und Skins liegen daneben in `%APPDATA%\StudioInventory` – so funktioniert das Programm auch
  unter „Programme“. Bisherige Daten im alten Standardordner (`%LOCALAPPDATA%\StudioInventory`) werden beim ersten Start
  verschoben. Ein in den Einstellungen gewählter Datenordner (z. B. Synology Drive) bleibt unverändert.
- Die einzelne EXE ohne Installation gibt es weiterhin.
- **Update-Prüfung beim Start** gegen die Releases im GitHub-Repository: Hinweis mit den Änderungen der neuen Version und
  **Jetzt installieren** – bei einer Installation wird das neue Setup geladen und still ausgeführt (gleicher Modus), bei der
  einzelnen EXE wird die Programmdatei nach dem Beenden ausgetauscht; danach startet das Programm neu. „Später“ oder
  „Diese Version überspringen“. Neuer Bereich Einstellungen → **Updates**: Prüfung pro Rechner abschaltbar, „Jetzt nach
  Updates suchen“, GitHub-Zugriffstoken (verschlüsselt; nötig, solange das Repository privat ist).
- **SHA-256-Prüfsummen:** Jedes Release enthält `SHA256SUMS.txt` für EXE und Setup. Das Update prüft die geladene Datei
  vor dem Installieren dagegen; stimmt sie nicht, wird sie gelöscht und nichts installiert.

## 1.31.1 – 02.12.2026
- **Gerätekatalog (Listenansicht):** Die Spalten stehen jetzt in allen Zeilen bündig. Bisher richtete sich die Breite der
  Preisspalte nach dem Preis der jeweiligen Zeile; bei Geräten ohne Preis („–“, z. B. Eurorack-Module) war sie schmaler und
  Kategorie, Inventar-ID und Status rutschten nach rechts. Die Preisspalte hat jetzt eine feste Breite.

## 1.31.0 – 01.12.2026
- **PDF / Drucken auf jeder Übersichtsseite** (oben rechts, mit Vorschau, „Als PDF speichern“ und „Drucken“):
  - **Geräte:** die angezeigte Liste mit Filter und Sortierung; die **Versicherungsliste** ist jetzt hier.
  - **Wishlist.**
  - **Verkauf (neu):** Geräte zum Verkauf (Zustand, Kaufpreis, Marktwert, dein Preis, seit) und verkaufte Geräte mit Erlös
    und Differenz zum Kaufpreis.
  - **Eurorack (neu):** je Gehäuse Reihen, HP-Position, Modul, Hersteller, HP und Belegung; „Nicht eingebaut“ extra.
  - **Software (neu):** die angezeigte Liste nach Typ mit Version, Lizenz, Installation und Status – ohne Lizenzschlüssel;
    Abo-Kosten pro Jahr als Summe. Die Checkliste Neuinstallation bleibt daneben.
  - **Dateien (neu):** Liste des aktuellen Reiters (Dokumente, Firmware, Software & Treiber, Sounds & Presets) mit Suche.
  - **Studio-Plan** wie bisher, **Statistik (neu)** mit Kennzahlen und Verteilungen.
- Der Menüpunkt heißt jetzt **Statistik** (statt „Statistik · PDF“); dort bleiben CSV-Export, Datenbank sichern und
  Datenordner öffnen.

## 1.30.1 – 01.12.2026
- **Steckdosenleisten frei platzieren:** Beim Anlegen und Bearbeiten wählst du Rack und Position aus Listen; jede HE zeigt,
  ob sie frei oder womit sie belegt ist, belegte HE lassen sich nicht wählen („keine HE“ = hinten oder seitlich montiert).
  Neue Leisten im Rack werden auf die erste freie HE vorgeschlagen statt auf HE 1.
- Klick auf eine freie HE im Rack: Gerät einsetzen, neue Leiste anlegen oder eine vorhandene Leiste hierher setzen;
  Rechtsklick auf eine Leiste nimmt sie aus der HE. Beim Einsetzen eines Geräts werden belegte HE abgelehnt.

## 1.30.0 – 01.12.2026
- **Anschlüsse je Gerät:** Jedes Gerät bekommt eigene Buchsen – Audio-Ausgänge und -Eingänge (mit Art), MIDI Out/Thru und In,
  USB. Angelegt werden sie im Geräte-Editor im neuen Abschnitt **Anschlüsse & Studio-Plan** (auch als Stereo-Paar oder
  mehrere auf einmal). Verbindungen führen immer von Anschluss zu Anschluss (Gerät · Buchse) statt Freitext; ein Kabel wird
  einmal gespeichert und erscheint bei beiden Geräten, im Studio-Plan, bei „Wo hängt …?“ und im PDF.
- **Im Studio-Plan anzeigen** pro Gerät; Eurorack-Module, Software und Zubehör sind standardmäßig ausgeblendet, Modulen lassen
  sich bei Bedarf Anschlüsse geben.
- **Funktion** pro Gerät: normales Gerät, Patchbay, Mischpult, Audio-Interface, MIDI-Router oder neu **USB-Hub** – mit
  nummerierten Anschlüssen, deren Anzahl im Editor oder im Studio-Plan festgelegt wird.
- **Patchbay neu dargestellt:** Punkte mit oben Eingang und unten Ausgang, Frontansicht in zwei Reihen „Oben · Eingänge“ und
  „Unten · Ausgänge“ mit Gerät und Anschluss; im PDF Tabelle mit Anschlussnummern und Frontansicht. Mischpult-, Interface-
  und Router-Anschlüsse zeigen Quelle bzw. Ziel mit Anschluss und den Ursprung über die Patchbay.
- **Racks & Strom (neuer Reiter im Studio-Plan):** 19"-Racks mit Höheneinheiten und Steckdosenleisten anlegen; Geräte per Klick
  in eine HE einsetzen und an eine Steckdose hängen (oder im Geräte-Editor unter **Rack & Strom**); Rack-Übersicht mit
  Belegung, offene Punkte (Rackgeräte ohne Platz, Geräte ohne Steckdose) und PDF.
- Die bisherige Belegung wird beim ersten Start übernommen; die Patchbay mit 48 Punkten wird zu 24 Punkten, fehlende
  Anschlussnummern werden aus Punkt bzw. Kanal abgeleitet. Die alte Tabelle bleibt unverändert in der Datenbank.

## 1.29.1 – 01.12.2026
- **Durchgehender Signalweg über die Patchbay:** Geräte-Editor (unter jeder Verbindung) und „Wo hängt …?“ zeigen den ganzen
  Weg, z. B. „Out L → Patchbay · Punkt 5 → Mischpult · K5“ bzw. bei Eingängen, woher das Signal kommt. Erkannt wird das
  Ziel unten am Patchbay-Punkt oder ein Mischpult-/Interface-Anschluss mit der Patchbay als Quelle und der Punktnummer
  als Anschluss; Punkte im Modus „Getrennt“ unterbrechen den Weg.

## 1.29.0 – 01.12.2026
- **Anschlüsse im Geräte-Editor:** Neuer Abschnitt „Anschlüsse im Studio-Plan“ beim Bearbeiten eines Geräts.
  - **Audio-Ausgänge** des Geräts mit Patchbay-Punkt (oben), Mischpult-Kanal oder Interface-Eingang verbinden,
    **Audio-Eingänge** mit Patchbay-Punkt (unten) oder einem Mischpult-/Interface-Ausgang – je mit eigener Anschluss-Bezeichnung
    (z. B. „Out L/R“).
  - **MIDI-In/-Out** mit den Ein- und Ausgängen des MIDI-Routers verbinden und den **MIDI-Kanal** setzen.
  - Auswählbar sind die im Studio-Plan angelegten Geräte und ihre Anschlüsse mit Bezeichnung und Belegung; freie Anschlüsse
    werden vorgeschlagen, belegte nur nach Rückfrage umgesteckt.
  - Gespeichert wird in der Belegung des Studio-Plans – Studio-Plan, „Wo hängt …?“ und PDF zeigen dieselben Verbindungen.

## 1.28.1 – 30.11.2026
- Globale Suche: Treffer in den Farben des Skins (Titel waren in dunklen Skins kaum lesbar).

## 1.28.0 – 30.11.2026
- **Oberfläche überarbeitet:**
  - **Seitenleiste** in Gruppen (Inventar, Studio, Software & Dateien, System) und **einklappbar** auf Symbole (pro Rechner).
  - **Globale Suche (Strg+K)** über der Seite: Geräte, Software, Dateien (Handbücher, Firmware, Sounds, Installer), Notizen und
    Befehle (Seiten, Neues Gerät, Datenqualität, Handbuch, Jetzt sichern); Pfeiltasten, Enter, Umschalt+Enter = Explorer.
  - **Gerätekatalog:** sortierbare Spaltenköpfe in der Listenansicht, **Mehrfachauswahl** (Strg/Umschalt+Klick, Strg+A) mit
    Sammelaktionen Status, Kategorie, Favorit, PDF und Löschen (mit Sicherung vorher); Tastatur: Enter öffnet, F2 bearbeitet, Entf löscht.
  - **Gerätedetails:** Sprungleiste zu den Abschnitten, sobald gescrollt wird.
  - **Übersicht:** alle Hinweise in einer einklappbaren Karte „x Hinweise“.
  - **Kurzmeldungen** unten rechts statt Info-Fenstern mit „OK“.
  - **Darstellungsgröße** Kompakt/Normal/Groß/Sehr groß (pro Rechner).
  - Dialoge schließen einheitlich mit Esc bzw. Strg+W; sichtbarer Tastaturfokus; leere Listen mit passenden Knöpfen
    (z. B. „Filter zurücksetzen“, „Bild auswählen“); Kontrast der hellen Skins verbessert.
- **Skins:**
  - Neuer Skin **Hoher Kontrast** (Schwarz, Weiß, Gelb).
  - **Eigene Skins** als Textdatei im Ordner `Skins` (Projektordner, gilt auf allen Rechnern) und **Skin-Editor** mit Live-Vorschau
    („Eigenen Skin erstellen …“, Rechtsklick auf einen Skin = als Vorlage).
  - **Akzentfarbe:** wie Skin, Windows-Akzentfarbe oder eigene Farbe – Knöpfe, Auswahl, Logo usw. werden daraus abgeleitet.
  - **Automatisch wechseln** hell/dunkel wie Windows oder nach Uhrzeit.
  - **Dekor** je Skin (Regler, Röhren, Raster mit Sonne, Fader oder aus) und wählbare **Schrift**.
  - **Studio & Logo:** Studioname, Untertitel, Kürzel und eigenes Logo für Seitenleiste, Handbuch-Deckblatt und PDF-Berichte;
    **PDF-Farben** Standard oder Akzentfarbe des Skins.
- **Sprach- und Hilfedateien im Ordner Localization:** de/en/fr/nl.txt und help-xx.md liegen vollständig im Ordner und dürfen
  bearbeitet werden. Bei jedem Start werden sie mit dem Programmstand abgeglichen (Unterordner `_original`): **eigene Änderungen
  bleiben erhalten**, neue Texte kommen hinzu; eine selbst bearbeitete Hilfe bleibt, der neue Stand liegt daneben als help-xx.neu.md.
- **Hilfe im eigenen Fenster:** **F1** öffnet die Hilfe jetzt in einem eigenen, frei verschieb- und vergrößerbaren
  Fenster beim Abschnitt zur aktuellen Seite. Es bleibt neben dem Programm offen; ein weiteres F1 springt im selben Fenster
  zum passenden Abschnitt, **Esc** schließt es. Der Menüpunkt „Hilfe“ zeigt die Hilfe weiterhin im Hauptfenster.
- **Deckblatt für das PDF-Handbuch:** Programmsymbol, Name, „Handbuch“ mit Untertitel, Version, Datum und Sprache;
  danach folgen Inhaltsverzeichnis und Kapitel. Die Vorschau öffnet sich über dem Hilfe-Fenster, wenn das Handbuch von
  dort erstellt wird.
- **Datenqualität prüfen:** Bericht über Geräte ohne Seriennummer, ohne Kaufbeleg, ohne Kaufpreis oder Kaufdatum und ohne
  Bild, über Verweise auf fehlende Dateien (Bilder, Dokumente, Firmware, Sounds, Installer) und mögliche doppelte Einträge
  (gleiche Seriennummer oder gleicher Hersteller und Name).
  - Eigenes Fenster mit Filter je Prüfung; „Öffnen“ zeigt das Gerät im Hauptfenster, die Liste aktualisiert sich beim
    Zurückkehren. „Ausblenden“ blendet einzelne Hinweise dauerhaft aus (z. B. Kabel ohne Seriennummer, mehrere gleiche
    Module); Bericht als PDF.
  - Aufruf über den Datenstatus in der Übersicht (neue Zeile „Datenqualität“) und Einstellungen → Daten.
- **Zweites Sicherungsziel** (Einstellungen, pro Rechner), z. B. eine externe Platte:
  - Datenbank beim Beenden (aktueller Stand und 30 datierte Stände), Bilder und Ablageordner etwa eine Minute nach dem
    Start im Hintergrund; „Jetzt sichern“ startet sofort.
  - Im Ziel wird nie etwas gelöscht; geänderte Dateien wandern vorher nach `_Ersetzt\Datum`. Der Ordner
    `StudioInventory-Sicherung` hat den Aufbau des Projektordners und lässt sich im Notfall direkt als Datenordner öffnen.
  - Ist das Laufwerk nicht angeschlossen, wird übersprungen; nach 14 Tagen ohne Sicherung erscheint ein Hinweis in der Übersicht.

## 1.27.0 – 29.11.2026
- **Installer je Plattform:** Eine Software kann jetzt beliebig viele Installer haben, z. B. Windows und macOS.
  - Im Bearbeiten-Fenster ersetzt eine **Installer-Liste** das bisherige Einzelfeld („Installer hinzufügen …“, mehrere
    Dateien auf einmal). Die Plattform wird an der Endung erkannt (.exe/.msi → Windows, .dmg/.pkg → macOS,
    .deb/.AppImage → Linux; bei .zip/.iso an Hinweisen wie „mac“ oder „win“ im Dateinamen) und ist je Eintrag änderbar.
  - Anzeige als „Installer (Windows)“ / „Installer (macOS)“ in den Menüs der Seiten Software, Dateien und Gerätedetails;
    der Explorer-Knopf in der Software-Liste bietet bei mehreren Installern eine Auswahl.
  - **Checkliste Neuinstallation:** je Rechner nur der passende Installer (Rechnername mit „mac“ → macOS, sonst Windows),
    für alle Rechner alle Installer mit Plattform.
  - Der Start-Scan hängt weitere Installer (z. B. das .pkg neben dem .exe) an dieselbe Software statt an die Dokumente.
  - Einmalige Umstellung: bisherige Software-Dokumente vom Typ „Installer“ wandern in die Installer-Liste (vorher Sicherung
    „vor-installer-liste“). Der Haupt-Installer (Windows) steht weiterhin auch im alten Feld, damit ältere Versionen auf
    einem anderen Rechner ihn sehen.
- Statistik: Kategorienamen und „x Geräte“ werden jetzt übersetzt (mit Einzahl/Mehrzahl).

## 1.26.0 – 29.11.2026
- **Hilfe & Handbuch:** neuer Menüpunkt **Hilfe** mit Inhaltsverzeichnis und Suche; **F1** öffnet auf jeder Seite den
  passenden Abschnitt (in den Gerätedetails „Gerätedetails“). **„Handbuch als PDF“** erzeugt aus demselben Text das
  komplette Handbuch mit Inhaltsverzeichnis – zum Speichern oder Drucken. Hilfe und Handbuch gibt es auf Deutsch,
  Englisch, Französisch und Niederländisch; eine Datei `Localization/help-xx.md` ersetzt die eingebaute Hilfe.
- **Französisch und Niederländisch:** neue Sprachen der Oberfläche mit eigenen Formaten für Datum, Zahlen und Preise
  (France 15/04/2025 · 1 299,00 €, Nederland 15-04-2025 · € 1.299,00); im Französischen gilt 0 als Einzahl.
  Die KI-Formulierung von Anzeigentexten folgt ebenfalls der gewählten Sprache.
- Preise werden je Region mit dem €-Zeichen an der üblichen Stelle angezeigt.

## 1.25.0 – 29.11.2026
- **Eigene Übersetzungen ohne neue Version:** Im Projektordner gibt es den Ordner `Localization` (gilt auf allen Rechnern).
  - `en.txt` dort ergänzt bzw. korrigiert die eingebauten englischen Texte – nur die Zeilen, die du ändern willst.
  - Eine neue Datei wie `fr.txt` ist eine neue Sprache und erscheint automatisch in den Einstellungen
    (Name aus der Kopfzeile „# Sprache: Français“); `_vorlage-alle-texte.txt` enthält alle Texte als Vorlage.
  - **Fehlende Übersetzungen:** Texte, die das Programm nicht übersetzen konnte, notiert es in `fehlend-en.txt`
    (bereits im richtigen Format; Gerätenamen, Beschreibungen und andere eigene Daten sind ausgefiltert).
  - Einstellungen: **„Übersetzungen neu laden“** (ohne Neustart) und „Ordner Localization öffnen“; Anleitung in
    `LIESMICH.txt`.

## 1.24.0 – 29.11.2026
- **Internationalisierung (i18n/l10n):**
  - Sprachdateien je Sprache (`Localization/de.txt` als Vorlage aller Texte, `en.txt` Englisch), Verfahren wie gettext:
    der deutsche Text ist der Schlüssel; eine weitere Sprache braucht nur eine neue Datei.
  - **Sprache und Region ohne Neustart umschalten** (Einstellungen → Erscheinungsbild): das Hauptfenster baut sich sofort
    in der neuen Sprache auf.
  - **Datum, Zahlen und Preise nach Region:** Deutschland (15.04.2025 · 1.299,00 €), United Kingdom (15/04/2025 ·
    €1,299.00), United States (04/15/2025 · €1,299.00) oder automatisch passend zur Sprache. Eingaben werden im Format
    der Region gelesen; Preise mit Komma oder Punkt als Dezimaltrenner werden immer richtig erkannt.
  - **Einzahl/Mehrzahl** statt „Update(s)“, „Bild(er)“, „Sicherung(en)“ usw.
  - Gespeicherte Werte (Kategorien, Status, Typen) bleiben sprachneutrale Schlüssel und werden überall in der gewählten
    Sprache angezeigt; PDF-Berichte und der Anzeigentext für Kleinanzeigen (auch die KI-Formulierung) erscheinen in der
    gewählten Sprache.

## 1.23.2 – 29.11.2026
- Fehler behoben: In der englischen Oberfläche brach jeder PDF-Export und jeder Druck mit „Die Sammlung wurde geändert“
  ab. Beim Übersetzen des Berichts wurden Texte geändert, während sie noch aufgezählt wurden. Übersetzt werden jetzt
  auch fett oder farbig hervorgehobene Textteile.

## 1.23.1 – 27.11.2026
- Fehler behoben: Beim Anlegen von Treibern aus dem Ordner Treiber wurden verschiedene Treiber zu einem Eintrag
  zusammengefasst (der Ordnername „Treiber“ zählte als Namenstreffer). Ein Treiber gilt jetzt nur bei gleicher Datei oder
  gleichem Namen ohne Versionsnummer als vorhanden; Ordnernamen zählen bei der Zuordnung nicht mehr.

## 1.23.0 – 27.11.2026
- **Dateien neu geordnet:** Statt „Dokumente & Firmware“ gibt es die Seite **Dateien** mit vier Reitern: Dokumente
  (Handbücher, Kurzanleitungen, Belege), Firmware, Software & Treiber und Sounds & Presets. Jeder Reiter zeigt Gerät,
  Größe/Datum und ein Menü (Öffnen, Im Explorer anzeigen, Entfernen); „Ordner öffnen“ springt in den passenden Ablageordner.
- **Firmware mit Dateien:** Update-Dateien, Changelogs, Anleitungen und Update-Programme hängen direkt am Firmware-Eintrag
  des Geräts (Rolle per Menü änderbar). Die Version wird aus dem Dateinamen erkannt (z. B. „…_1.4.0“, „V3.0.5“, Korg
  „…_sys_0104“ = 1.04); liegt eine neuere Update-Datei vor als der eingetragene Stand, erscheint „Update verfügbar“.
  Bestandteile entpackter Update-Programme (DLLs, Laufzeitdateien, Logs) werden nicht einzeln aufgeführt.
- **Treiber sind Software:** Dateien im Ordner Treiber werden als Software vom Typ „Treiber“ angelegt (Name, Version,
  Installer). Software lässt sich jetzt **mit mehreren Geräten** verknüpfen (z. B. Novation USB MIDI Driver für Circuit
  Tracks und Circuit Rhythm); im Software-Dialog als Liste mit „+ weiteres Gerät hinzufügen“.
- **Sounds & Presets:** SysEx-Dateien, Presets, Sample-Packs (auch Ableton-Packs) gehören zu einem Gerät oder einer
  Software und können eine Notiz bekommen (z. B. „Bass für Song X“). Neue Dateien in Presets/Samples werden beim Start
  zugeordnet.
- **Gerätedetails:** eigene Kacheln für Dokumente, Firmware (mit Dateien und „Firmware-Datei hinzufügen“),
  Software & Treiber („Verknüpfen“ mit vorhandener oder neuer Software, Verknüpfung lösen) und Sounds & Presets.
  Das Gerätedatenblatt (PDF) enthält die neuen Abschnitte.
- **Automatische Umstellung beim ersten Start** (vorher Sicherung „vor-dateien-neu“): Firmware-, Treiber-, Preset- und
  Sample-Dokumente wandern in die neuen Bereiche; doppelte Firmware-Einträge wie „Editor / Librarian“, „Soundsets“ und
  „OXI-Desktop“ entfallen, weil sie unter Software stehen.

## 1.22.2 – 27.11.2026
- **Music Store & andere Shops mit Bot-Schutz:** Lehnt ein Shop den Abruf ab (z. B. „403 Forbidden“), lädt das Programm
  die Produktseite unsichtbar mit der Edge-Engine (WebView2, in Windows 11 enthalten) und liest die Daten von dort.
- **Weitere Shops vorgeschlagen:** Just Music, Musikhaus Kirstein, Session, Musik Produktiv, Schneidersladen, Bax-Shop und
  Gear4music stehen nach dem Update in Einstellungen → Shops (nicht als Favorit, Suche über Google auf der Shop-Seite).

## 1.22.1 – 27.11.2026
- Fehler behoben: „Bearbeiten“, „Neues Gerät“ und „Neuer Wunsch“ meldeten „Fehler beim Erstellen von
  LostKeyboardFocus …“ (neues Datumsfeld mit Kalender).

## 1.22.0 – 27.11.2026
- **Bildergalerie:** Klick auf „Gerätebilder“ zeigt eine Kachelansicht aller Bilder (Suche, Kategorie, „Nur Hauptbilder“,
  „Nur Inventar“, „Nur Wishlist“); Klick auf eine Kachel öffnet das Gerät, zurück geht es in die Galerie.
- **Shops statt nur Thomann:** Neuer Abschnitt Einstellungen → Shops (vorbelegt: Thomann, Music Store) mit Favoriten
  und Abruf-Test beim Hinzufügen („Testen & speichern“ zeigt, was erkannt wird). Der Dialog „Neues Gerät“ übernimmt
  einen kopierten Produktlink eines eingetragenen Shops automatisch (auch nach dem Zurückwechseln aus dem Browser) und
  bietet „Bei … suchen“ für die Favoriten. Händler, Link-Titel und Artikelnummer heißen nach dem Shop.
  Der Button „Von Thomann-Link“ in Katalog und Wishlist entfällt; die Wishlist hat stattdessen „Preisvergleich“.
- **Datumsauswahl:** Alle Datumsfelder haben einen Kalender in den Farben des Skins (mit „Heute“/„Leeren“); freie
  Eingabe wie „04.2025“ bleibt möglich.

## 1.21.2 – 26.11.2026
- Englisch: Beim Wechsel der Bereiche blitzten kurz die deutschen Texte auf. Die Übersetzung läuft jetzt direkt im
  Layout-Durchgang, bevor das Bild gezeichnet wird; bereits geprüfte Elemente werden übersprungen.

## 1.21.1 – 26.11.2026
- Kontextmenüs (z. B. „…“ bei Dokumenten und Bildern) zeigten nur Kästchen: Sie erbten die Symbolschrift ihres
  Buttons. Menüs verwenden jetzt immer die normale Schrift.
- Gerätedetails: „Auf Updates prüfen“ überlappt die Überschrift „Firmware & Software“ nicht mehr (lange englische Texte).
- Englisch: gespeicherte Link-Titel wie „Herstellerseite (Novation)“, „Handbuch (Deutsch)“ werden übersetzt angezeigt.

## 1.21.0 – 26.11.2026
- Ordnernamen vereinheitlicht: Der Datenordner heißt jetzt **Data** (bisher „StudioInventory-Daten“), die
  Datenbank-Sicherungen liegen in **Data\Backups** (bisher „Sicherungen“), der Quellcode im Ordner **Source**.
  Die App findet einen umbenannten Datenordner selbst und passt die Einstellung des Rechners an (wichtig für den
  zweiten Rechner nach der Synchronisation); „Sicherungen“ wird beim Start nach „Backups“ übernommen.
- Englisch: fehlende Texte im Abschnitt „Data“ der Einstellungen ergänzt.

## 1.20.3 – 26.11.2026
- Englisch: relative Zeitangaben („vor 1 Std.“ → „1 h ago“ usw.) werden übersetzt.

## 1.20.2 – 26.11.2026
- Englische Oberfläche greift jetzt: Die Übersetzung lief bisher nur für das Hauptfenster (WPF meldet „Loaded“
  nicht an alle Elemente). Jetzt werden nach jeder Layout-Änderung alle Fenster, Popups und Menüs durchlaufen.

## 1.20.1 – 26.11.2026
- Einstellungen: **Rechnungen** ist jetzt ein normaler Ablageordner in der Liste „Ablageordner“ (ändern, öffnen,
  Standard). Der Abschnitt „Rechnungsimport“ enthält nur noch „Rechnungen jetzt zuordnen …“.
- Sprache: Diagnose für die englische Oberfläche (Zustand unter der Sprachauswahl, Protokoll `language.log` im
  lokalen App-Ordner).

## 1.20.0 – 26.11.2026
**Englische Oberfläche & einstellbare Ablageordner**
- Neue Einstellung **Sprache / Language** (Einstellungen → Erscheinungsbild): Deutsch oder Englisch, gilt pro
  Rechner, die App startet dafür neu. Übersetzt werden Menüs, Seiten, Dialoge, Meldungen, Tooltips, Platzhalter
  und PDF-Berichte. Gespeicherte Daten (Kategorien, Status, Dokumenttypen …) bleiben deutsch in der Datenbank und
  werden nur übersetzt angezeigt – beide Sprachen arbeiten mit derselben Datenbank. Der Anzeigentext für
  Kleinanzeigen bleibt deutsch. Die Übersetzungen stehen in `Localization/en.txt`.
- Neuer Abschnitt **Ablageordner** in den Einstellungen: Manuals, Software, Presets, Samples, Firmware und Treiber
  lassen sich auf beliebige Ordner legen (gespeichert relativ zum Datenordner, damit es auf allen Rechnern passt);
  „Standard“ setzt zurück. Der Rechnungsordner bleibt im Abschnitt „Rechnungen“ einstellbar.

## 1.19.0 – 26.11.2026
- Dateiablage um die Ordner **Presets**, **Samples**, **Firmware** und **Treiber** erweitert (neben dem Datenordner,
  Unterordner erlaubt). Neue Dateien darin werden beim Start wie bei Manuals erkannt: Passt der Datei- oder
  Ordnername eindeutig zu einem Gerät (z. B. „Presets\Waldorf Protein\…“) oder einer Software, wird verknüpft –
  sonst steht die Datei unter „Neue Dateien“ zur Zuordnung (Gerät oder Software wählbar).
- Neue Dokumenttypen Presets, Samples, Firmware und Treiber (aus dem Ordner bzw. der Dateiendung: .syx/.mid →
  Presets, .uf2/.bin/.hex → Firmware, .wav/.aif → Samples). Über das Programm hinzugefügte Dateien dieser Typen
  landen im passenden Ordner.

## 1.18.0 – 26.11.2026
**Dateiablage im Projektordner**
- Rechnungen, Handbücher und Software liegen nur noch in den Ordnern **Rechnungen**, **Manuals** und **Software**
  neben dem Datenordner (Unterordner erlaubt). Die Datenbank speichert nur den Verweis (relativ, z. B.
  „..\Manuals\Protein_Manual.pdf“) – keine Kopien mehr in „StudioInventory-Daten\files“.
- Einmalige Umstellung beim ersten Start: Die bisherigen Kopien im Datenordner werden mit den inhaltsgleichen
  Originalen in Rechnungen/Manuals verknüpft bzw. dorthin verschoben; danach werden die Kopien gelöscht.
  Vorher wird eine Sicherung der Datenbank angelegt („…_vor-dateiablage“).
- Über das Programm hinzugefügte Dateien landen direkt in der Ablage: Belege/Garantie → Rechnungen,
  Handbücher und andere Dokumente → Manuals, Software-Belege → Rechnungen, Keyfiles/Lizenzen/Installer → Software.
  Liegt dieselbe Datei dort schon, wird sie verwendet statt doppelt abgelegt. Zugeordnete Rechnungen aus dem
  Rechnungsimport werden direkt verknüpft; Handbuch-Downloads der Hersteller-Recherche landen in Manuals.
- Beim Programmstart werden neue Dateien in Manuals und Software erkannt: Passt der Dateiname (inkl. Unterordner)
  eindeutig zu einem Gerät bzw. einer Software, wird die Datei automatisch verknüpft. Alles andere zeigt die
  Übersicht als „Neue Dateien“ – im Dialog einem Gerät/einer Software zuordnen, als neue Software anlegen
  (Name und Version aus dem Dateinamen) oder ignorieren. Neue Rechnungen laufen wie bisher über den Rechnungsimport.
- Entfernen eines Dokuments löscht nur den Verweis, nie die Datei in der Ablage.

## 1.17.2 – 26.11.2026
- Software: Rechner heißen jetzt „pc-mucke“, „pc-athome“ und „Laptop“ (bisherige Einträge „Studio-PC“ werden
  automatisch zu „pc-mucke“). Der Rechner, an dem du gerade arbeitest, ist als „(dieser Rechner)“ markiert und
  bei neuer Software vorausgewählt.

## 1.17.1 – 26.11.2026
- Software bearbeiten: Das Fenster war höher als der Bildschirm, die Fußleiste mit „Speichern“ lag hinter der
  Taskleiste. Alle Dialoge passen sich jetzt an den freien Bildschirm an (Höhe, Breite, Position).
- Software bearbeiten: „Format“ und „Lizenzverwaltung“ zeigen den gespeicherten Wert wieder an (Auswahlliste mit
  „–“ für leer).

## 1.17.0 – 26.11.2026
**Software-Verwaltung**
- Neuer Bereich **Software** in der Navigation: DAW, Plugin-Instrumente und -Effekte, Sample-Libraries,
  Editoren/Librarians, Treiber und Utilities – nach Typ gruppiert, mit Suche und Filtern (Typ, Status, Rechner).
- Kennzahlen: Anzahl, Kaufwert der Lizenzen, Abo-Kosten pro Jahr, noch nicht registrierte Lizenzen.
- Je Software: Hersteller, Version, Format (VST3/AU/AAX/CLAP …), Kategorie, Status, zugehöriges Gerät;
  Lizenz mit Lizenzverwaltung (iLok, Native Access …), Konto-E-Mail, Schlüssel (verdeckt, Anzeigen/Kopieren),
  Aktivierungen genutzt/max., übertragbar; bei Abos Verlängerung, Kosten/Jahr und Kündigungsfrist;
  Kauf (Datum, Händler, Preis, kostenlose Updates bis); Installation (Rechner, Pfad, Größe, Installer-Datei,
  Download-Seite, Systemanforderungen); Links, Belege/Dokumente und Notizen. Passwörter werden bewusst nicht gespeichert.
- Hinweise „Zu beachten“: Abos, die sich in den nächsten 60 Tagen verlängern (mit spätestem Kündigungstermin),
  abgelaufene Abos, unregistrierte Lizenzen, auslaufende kostenlose Updates. Abo-Hinweise auch als schmale
  Leiste auf der Übersicht.
- **Checkliste Neuinstallation** als PDF (alle Software oder je Rechner): erst die Lizenz-Manager und Konten,
  dann je Typ Software, Version, Lizenz (Schlüssel nur maskiert), Aktivierungen, Installer/Download zum Abhaken.
- Gerätedetails: Unter „Firmware & Software“ erscheint die verknüpfte Software; „Software verknüpfen“ legt
  direkt einen Eintrag für das Gerät an.

## 1.16.1 – 26.11.2026
- Geräte: Die Listenansicht ist jetzt Standard (Kachelansicht weiter umschaltbar; die Wahl gilt bis zum Beenden).

## 1.16.0 – 26.11.2026
**Eurorack: Module verschieben & virtuelles Rack**
- Module lassen sich mit der Maus verschieben: an eine andere Stelle, in eine andere Reihe oder in ein anderes
  Gehäuse. Die Position wird gespeichert (pro Modul Gehäuse, Reihe und Platz). Passt ein Modul nicht mehr in die
  Reihe, kommt ein Hinweis mit den freien HP.
- Neues **virtuelles Rack „Nicht eingebaut“** für Module, die gerade nicht im Gehäuse stecken – Module einfach
  hinein- oder wieder herausziehen. Erfasste Gehäuse werden auch angezeigt, wenn sie leer sind.
- Leere Reihen eines Gehäuses sind als Ablagefläche sichtbar.
- Ändert man im Bearbeiten-Dialog das Gehäuse, wird das Modul dort automatisch einsortiert.
- Daten: OXI Instruments Pipe MKII als Eurorack-Modul (6 HP) eingeordnet – liegt im virtuellen Rack.

## 1.15.0 – 26.11.2026
**Eurorack-Rackansicht & Navigation**
- Die Module stehen jetzt in festen Reihen in der echten Gehäusebreite (Eurorack Go: 2 Reihen à 140 HP,
  Eurorack Rack: 84 HP) statt je nach Fensterbreite umzubrechen. Bei schmalem Fenster wird das ganze Rack
  maßstäblich verkleinert; freie HP am Reihenende werden angezeigt. Kopfzeile: „278 von 280 HP“.
  Andere Gehäuse: Breite aus den technischen Daten des Gehäuses (z. B. „Breite: 2x 140 HP“).
- Die Modul-Liste unter dem Rack entfällt – ein Klick auf das Modul öffnet die Details.
- Gerätedetails: Der Zurück-Link führt dorthin, wo das Gerät geöffnet wurde („Zurück zur Rackansicht“,
  „… zur Wishlist“, „… zur Verkaufsliste“, „… zur Übersicht“ usw.); in der Navigation bleibt diese Seite markiert
  und lässt sich auch direkt wieder anklicken.

## 1.14.1 – 25.11.2026
- Korrektur: Beim Start von 1.14.0 kam „Die Angabe eines Werts für System.Windows.StaticResourceExtension führte zu
  einer Ausnahme“ – die Schriftdefinitionen waren beim Auslagern der Farben mit verschoben worden. Sie stehen wieder
  in der Theme-Datei; alle Ressourcen-Verweise wurden automatisch gegengeprüft.

## 1.14.0 – 25.11.2026
**Skins**
- Fünf Farbschemata, umschaltbar unter **Einstellungen → Erscheinungsbild** (wirkt sofort, ohne Neustart):
  **Studio Teal** (bisheriges Design), **Hell (Tageslicht)**, **Vintage Amp**, **Synthwave** und **Aluminium**.
- Die Wahl gilt pro Rechner. PDF-Berichte bleiben unabhängig vom Skin hell und druckfreundlich.
- Technisch: alle Farben liegen in `Themes/Colors.<Skin>.xaml`; feste Farben in Ansichten und Code wurden durch
  Skin-Farben ersetzt. Texte erreichen in allen Skins ein Kontrastverhältnis von mindestens 4,5 : 1.

## 1.13.0 – 25.11.2026
**Verkaufsliste**
- Neuer Bereich **„Verkauf“** in der Navigation: Geräte zum Verkauf mit Bild, Kaufpreis/-datum, Marktwert,
  Restgarantie und deinem Preis (direkt editierbar). Kennzahlen: Anzahl, Summe deiner Preise, Erlös.
- **Preisvorschlag**: aktuelle Gebrauchtpreise bei Reverb (Median, übliche Spanne, Neupreis); der Median wird als
  Marktwert gespeichert und – falls noch kein Preis eingetragen ist – als Preis übernommen (auf 5 € gerundet).
- **Anzeigentext …**: Titel (max. 65 Zeichen) und Beschreibung aus den Gerätedaten – Zustand, Lieferumfang,
  Eckdaten, Kaufdatum/Händler, Rechnung, Restgarantie, Preis (VB/Festpreis), Übergabe und Ausschluss der
  Sachmängelhaftung. Kopieren per Klick, Kleinanzeigen öffnen; mit API-Key optional „Mit KI formulieren“.
- **Verkauft …**: Erlös und Datum erfassen; das Gerät erhält den Status „Verkauft“ und erscheint unter „Verkauft“
  mit Gewinn/Verlust gegenüber dem Kaufpreis („Rückgängig“ möglich).
- Gerätedetails: Button **„Verkaufen“**; im Katalog und in den Details erscheint der Status „Zu verkaufen“.

## 1.12.0 – 25.11.2026
**Hersteller-Recherche**
- Neuer Button **„Hersteller-Recherche“** in den Gerätedetails. Mit Claude-API-Key (Websuche) findet die App:
  offizielle Produktseite und Support-Seite, Handbücher (DE/EN, bevorzugt als PDF), Software-/Firmware-Downloads
  mit Versionsnummer und bis zu 5 YouTube-Videos (Test, Demo, Tutorial).
- Alle gefundenen Links werden geprüft: nicht vorhandene Seiten werden aussortiert, YouTube-Videos über oEmbed
  mit echtem Titel und Kanal angezeigt. Bereits gespeicherte Links sind markiert.
- Auswahl per Häkchen: als Link am Gerät speichern; Handbuch-PDFs auf Wunsch herunterladen und unter Dokumente
  ablegen; ist eine installierte Firmware-Version eingetragen, wird der Status (aktuell / Update verfügbar) gesetzt.
- Ohne API-Key: fertige Suchen für den Browser (YouTube, ManualsLib, Handbuch-PDF, Herstellerseite, Firmware);
  die YouTube-Suche lässt sich als Link am Gerät speichern.

## 1.11.1 – 25.11.2026
**Gerätedetails: Kopf neu angeordnet**
- Der Gerätename steht jetzt in voller Breite (lange Namen brechen um statt abgeschnitten zu werden);
  die Aktionen (Bearbeiten, Online-Recherche, Kleinanzeigen, Bild importieren, PDF) stehen darunter und
  rutschen bei schmalem Fenster in eine zweite Zeile.
- Übersicht-Kachel: Hersteller, Kategorie, Inventar-Nr. und Preis/Marktwert brechen bei Platzmangel um,
  statt abgeschnitten zu werden.

## 1.11.0 – 25.11.2026
**Kleinanzeigen-Suche**
- Wishlist: neuer Button **„Kleinanzeigen“** je Wunsch – öffnet die deutschlandweite Suche auf kleinanzeigen.de
  (Hersteller + Modell, z. B. „behringer-x-air-xr18“) im Browser.
- Gerätedetails: derselbe Button, z. B. um Gebrauchtpreise eigener Geräte zu vergleichen.

## 1.10.2 – 24.11.2026
**Kleinere Korrekturen**
- Kennzahl-Kacheln (Übersicht, Geräte, Wishlist, Eurorack): Text wird bei wenig Platz verkleinert statt abgeschnitten.
- Studio-Plan (Anzeige und PDF): Hersteller nicht mehr doppelt („Behringer Behringer RX1202FX V2“).
- Statistik: Marktwert-Kachel kürzer („Marktwert · 16/78 recherchiert“), Details als Tooltip.

## 1.10.1 – 24.11.2026
**Übersicht: „Fällige Wartung“ kompakter**
- Statt einer großen Liste nur noch eine schmale Leiste mit Zusammenfassung (z. B. „19 überfällig · Saitenwechsel (19)“).
- „Anzeigen“ klappt die Liste auf (kompakte Zeilen, scrollbar); der Zustand wird gemerkt.
- Neu: „Alle als heute erledigt eintragen …“ – z. B. wenn die Saiten tatsächlich schon gewechselt wurden.

## 1.10.0 – 24.11.2026
**Rechnungen automatisch zuordnen**
- Neue PDF-Rechnungen im Ordner **„Rechnungen“** (neben dem Datenordner, in den Einstellungen änderbar) werden
  erkannt. Die Übersicht zeigt dann „Neue Rechnungen – Jetzt zuordnen“; alternativ Einstellungen → Rechnungen.
- Gelesen werden Händler, Rechnungsnummer, Datum und alle Positionen mit Einzelpreis – Thomann (inkl. Bundles und
  B-Stock), Amazon (auch mehrere Rechnungen/Marketplace-Händler in einer PDF) und Gear4music. Bei anderen Händlern
  werden Datum und Rechnungsnummer erkannt und die Rechnung als Ganzes zugeordnet.
- Für jede Position wird das passende Gerät vorgeschlagen (★); günstiges Zubehör ist auf „nicht übernehmen“
  voreingestellt, unbekannte Geräte ab 40 € auf „Neues Gerät anlegen …“ (Dialog ist mit Name, Hersteller,
  Kategorie, Preis, Beschreibung, Kaufdatum, Händler und Garantie vorbelegt).
- Beim Übernehmen: PDF als Beleg an das Gerät, Kaufdatum, Händler und Preis übernehmen, Garantie ab Kaufdatum
  (Thomann 3 Jahre, sonst 2 Jahre). Ein Wunsch aus der Wishlist wird dabei zum Gerät im Inventar.
- Bereits zugeordnete Rechnungen (Rechnungsnummer hängt schon als Beleg an einem Gerät) werden nicht erneut angeboten;
  „Ganze Rechnung ignorieren“ blendet eine Rechnung dauerhaft aus.

## 1.9.0 – 24.11.2026
**PDF-Export direkt mit Vorschau** – ohne Umweg über den Microsoft-PDF-Drucker
- Alle Berichte (Gerätedatenblatt, Inventarliste, Wishlist, Versicherungsliste, Studio-Plan, MIDI-Kanäle) öffnen
  jetzt eine **Vorschau** mit allen Seiten (A4) und Zoom-Regler.
- **„Als PDF speichern …“** schreibt die PDF-Datei direkt – Dateiname ist vorbelegt (Berichtsname + Datum), der
  zuletzt benutzte Ordner wird gemerkt. Danach „PDF öffnen“ bzw. „Ordner öffnen“.
- **„Drucken …“** steht in der Vorschau weiterhin für den Papierdruck zur Verfügung.
- Hinweis: Die Seiten werden als hochauflösende Bilder (200 dpi) eingebettet – der Text ist daher im PDF nicht
  markier- oder durchsuchbar.

## 1.8.0 – 24.11.2026
**Neue Geräte über den Thomann-Link anlegen**
- Geräte → **„Von Thomann-Link“** und Wishlist → **„Von Thomann-Link“**: Ein Thomann-Link in der Zwischenablage wird
  automatisch übernommen und abgerufen. Im Dialog „Neues Gerät“ gibt es außerdem das Feld „Von Thomann übernehmen“.
- Gelesen werden aus der Produktseite: Name, Hersteller, Preis, Kategorie (aus der Thomann-Rubrik), Beschreibung,
  technische Daten (z. B. „Korpus: Pappel“), Thomann-Artikelnummer und das Produktfoto. Der Link wird als
  „Bei Thomann ansehen“ gespeichert, bei gekauften Geräten ist „Thomann“ als Händler vorbelegt.
- Alles lässt sich vor dem Speichern prüfen und ändern. Ist die Seite nicht lesbar, werden Name und Hersteller aus dem
  Link abgeleitet und die Online-Recherche nach dem Speichern vorgeschlagen.

## 1.7.0 – 24.11.2026
**Studio-Plan / Verkabelung** (Roadmap Priorität 2) – neuer Menüpunkt „Studio-Plan“
- Geräte als **Patchbay**, **Mischpult**, **Audio-Interface** oder **MIDI-Router** aufnehmen („Gerät hinzufügen“) –
  vorhandenes Gerät (auch aus der Wishlist, z. B. zur Planung) oder direkt neu anlegen; Anzahl der Punkte/Kanäle/
  Ein- und Ausgänge frei wählbar und später änderbar.
- **Patchbay:** Übersicht als Frontansicht (Reihen à z. B. 24 Punkte, farbig nach Modus: normalisiert,
  halb-normalisiert, durchgeschleift, getrennt), pro Punkt Bezeichnung, oben Quelle (Gerät · Ausgang), unten Ziel
  (Gerät · Eingang), Modus und Notiz.
- **Mischpult:** Kanalübersicht mit Quelle und Signalart je Kanal sowie Ausgänge (Main, Aux …) mit Ziel.
- **Audio-Interface:** Ein- und Ausgänge mit Quelle bzw. Ziel.
- **MIDI-Router:** MIDI-Ein- und -Ausgänge mit sendendem bzw. empfangendem Gerät, Anschlussart (DIN, TRS A/B, USB)
  und Route/Kanäle als Notiz.
- **MIDI-Kanäle:** Empfangskanal je Gerät („1“, „1-4“, „alle“ …) und Übersicht der Kanäle 1–16 mit Hinweis auf
  Mehrfachbelegung.
- **„Wo hängt …?“:** zeigt für ein Gerät alle eingetragenen Verbindungen und listet noch nicht verkabelte Geräte.
- **PDF:** Belegung je Gerät (Patchbay zusätzlich mit Beschriftungsstreifen je Reihe) und Liste der MIDI-Kanäle.

## 1.6.1 – 24.11.2026
- Einstellungen → Wartung & Pflege: Auswahl „Saitenwechsel erinnern alle“ zeigte „[6, 6 Monate]“ statt „6 Monate“.

## 1.6.0 – 24.11.2026
**Wartung & Pflege** (Roadmap Priorität 2)
- Neue Kachel **„Wartung & Pflege“** in der Geräteansicht: Einträge mit Datum, Art (Saitenwechsel, Setup,
  Halseinstellung, Bundpflege, Reinigung, Elektronik, Batteriewechsel, Kalibrierung, Reparatur, Sonstiges),
  Details (z. B. Saitenmarke/-stärke, Halskrümmung, Saitenlage) und Kosten. Klick auf einen Eintrag bearbeitet ihn.
- Beim neuen Eintrag werden die Details vom letzten Mal derselben Art vorgeschlagen (z. B. die Saiten).
- **Erinnerungen** pro Gerät („Erinnerungen …“): Intervall in Monaten je Wartungsart. Fälligkeit ab dem letzten
  Eintrag, sonst ab dem Kaufdatum. „Erledigt …“ trägt die Wartung direkt mit heutigem Datum ein.
- Allgemeine **Saitenwechsel-Erinnerung** für alle Gitarren, Bässe und Ukulelen (Einstellungen, Standard 6 Monate,
  pro Instrument änderbar oder abschaltbar).
- **Übersicht:** neue Kachel „Fällige Wartung“ mit allen überfälligen und in den nächsten 30 Tagen fälligen Arbeiten.
- Gerätedatenblatt (PDF) enthält die letzten 15 Wartungseinträge.

## 1.5.1 – 24.11.2026
- Vorbereitung für Git/GitHub (keine Änderungen an der App): `.gitignore` (schließt Inventardaten und Sicherungen
  aus), `.gitattributes`, GitHub-Actions-Workflow `.github/workflows/build.yml` (automatischer Build auf Windows,
  Release mit EXE und build.log) und `GIT-ANLEITUNG.md`.
- Releases entstehen automatisch: Gibt es für die Nummer in `VERSION` noch kein Release, legt der Build Tag und
  Release mit EXE, build.log und den Änderungen aus diesem Protokoll an.

## 1.5.0 – 24.11.2026
**Versicherungsliste** (Roadmap Priorität 1)
- Statistik → **„Versicherungsliste (PDF)“**: Auswahl nach Status und Kategorie, optional Versicherungsnehmer und
  Policen-Nr. (werden gemerkt).
- PDF mit Foto, Gerät/Hersteller/Inventar-Nr., Seriennummer, Kaufdatum, Händler, Beleg ja/nein, Kaufpreis und
  Zeitwert (Reverb-Marktwert mit Datum, sonst Kaufpreis mit *). Gruppierung nach Kategorie mit Zwischensummen,
  Gesamtsumme, Übersicht fehlender Angaben (Seriennummer, Kaufdatum, Beleg) und Unterschriftszeile.

**Automatische Sicherung** (Roadmap Priorität 1)
- Beim Beenden wird die Datenbank nach `<Datenordner>\Sicherungen\inventar_JJJJ-MM-TT_HHMMSS.db` gesichert –
  nur wenn sich seit der letzten Sicherung etwas geändert hat. Es werden die letzten 10 behalten (einstellbar).
- Einstellungen → „Automatische Sicherung“: ein/aus, Anzahl, **„Jetzt sichern“**, **„Aus Sicherung
  wiederherstellen …“** (der aktuelle Stand wird vorher als „vor Wiederherstellung“ gesichert, danach Neustart)
  und „Sicherungsordner öffnen“.

**Sonstiges**
- CSV-Export enthält jetzt Seriennummer, Kaufdatum, Händler und Garantie.

## 1.4.1 – 24.11.2026
- PDF-Export Gerätedatenblatt: neuer Abschnitt **„Kauf & Garantie“** (Seriennummer, Kaufdatum, Händler, Garantie mit
  Restlaufzeit, angehängte Belege).
- PDF-Export Inventarliste: zusätzliche Spalten **Seriennummer** und **Kaufdatum**.

## 1.4.0 – 24.11.2026
**Seriennummer & Kaufbelege** (Roadmap Priorität 1)
- Neue Felder pro Gerät: **Seriennummer, Kaufdatum, Händler/Verkäufer, Garantie bis** (Bearbeiten → „Kauf & Garantie“).
  Datumsangaben flexibel: „15.04.2025“, „04.2025“ oder „2025“. Schaltflächen „2 / 3 / 5 Jahre“ berechnen das
  Garantie-Ende aus dem Kaufdatum.
- Neue Kachel **„Kauf & Garantie“** in der Geräteansicht mit Restlaufzeit der Garantie (grün / orange in den
  letzten 3 Monaten / abgelaufen) und **„Beleg anhängen …“** für Rechnungen und Garantiebelege (PDF oder Foto);
  Belege erscheinen zusätzlich unter Dokumente mit Typ „Rechnung“.
- Suche im Katalog findet jetzt auch Seriennummer und Händler.
- Einmalige Übernahme: Einträge „Gekauft: …“ aus Notizen bzw. technischen Daten werden ins Feld Kaufdatum
  verschoben.

## 1.3.0 – 24.11.2026
**Synchronisation zwischen mehreren Rechnern (z. B. per Synology Drive)**
- Neu: Einstellungen → **„Datenordner ändern …“**. Kopiert Datenbank, Bilder und Dokumente in einen frei wählbaren
  Ordner (z. B. in Synology Drive) oder übernimmt ein dort bereits vorhandenes Inventar. Der bisherige Ordner bleibt
  als Sicherung erhalten. „Zurück zum lokalen Standardordner“ ist ebenfalls möglich.
- Die Wahl des Datenordners wird pro Rechner gespeichert (`%LOCALAPPDATA%\StudioInventory\datenordner.txt`).
- Neu: **Sperrdatei** `inventar.lock` – beim Start Warnung, wenn das Inventar gerade auf einem anderen Rechner
  (oder doppelt auf diesem) geöffnet ist.
- Neu: **Konflikterkennung** – Hinweis beim Start und in den Einstellungen, wenn Synology Konfliktkopien der
  Datenbank angelegt hat.
- Bild- und Dokumentpfade werden jetzt **relativ** zum Datenordner gespeichert (bestehende Einträge werden beim
  Start automatisch umgestellt), damit sie auf jedem Rechner funktionieren.
- Datenbankverbindungen ohne Connection-Pool: die Datei wird nach jedem Zugriff freigegeben.
- Ist der gewählte Datenordner nicht erreichbar, fragt die App beim Start nach.
- Claude-API-Key und Reverb-Token werden pro Rechner gespeichert (DPAPI ist an Benutzer und Rechner gebunden);
  vorhandene Einträge werden übernommen.

## 1.2.2 – 24.11.2026
- build.bat: prüft jetzt, ob ein **.NET SDK 8 oder neuer** installiert ist (nicht nur die Laufzeitumgebung)
  und bricht sonst mit klarer Meldung und Download-Link ab.
- build.bat: Fehler-Exitcodes von `dotnet` werden korrekt erkannt (vorher meldete das Skript bei fehlendem SDK
  fälschlich „Build erfolgreich“). Eine alte EXE im Ausgabeordner wird vor dem Build entfernt und das Ergebnis
  anschließend geprüft.
- Keine Änderungen an der App selbst.

## 1.2.1 – 23.11.2026
- Reverb „Verbindung testen“: prüft den Token jetzt mit einer Suchanfrage (Berechtigung „public“ genügt) statt über das Konto (/my/account), das zusätzliche Berechtigungen braucht und HTTP 403 lieferte.
- Reverb-Suche: bei 401/403 mit Token automatischer zweiter Versuch ohne Token.
- Verständliche Fehlermeldungen mit Reverb-Begründung; Details werden in `online.log` im Datenordner protokolliert
  (Einstellungen → „Online-Protokoll öffnen“).

## 1.2.0 – 23.11.2026
**Bessere Quellen für die Online-Recherche**
- Neu: **Reverb** – wertet aktuelle Angebote aus: Median und übliche Spanne (25–75 %) der Gebrauchtpreise,
  günstigstes Neu-Angebot, Links zu den Angeboten und Produktfotos. Token (kostenlos) in den Einstellungen.
- Neu: **ModularGrid** für Eurorack-Module – Frontplattenbild, Breite (HP), Stromaufnahme (+12 V / −12 V / +5 V), Tiefe;
  HP kann direkt ins Gerätefeld übernommen werden.
- Marktwert-Vorschlag kombiniert die Quellen: Reverb-Median (ab 3 Angeboten) → KI-Gebrauchtpreis → Neupreis.
- KI-Recherche sucht gezielt: Herstellerseite → Synthmania / Sequencer.de / ModularGrid → Thomann & Co. → Reverb / eBay / Kleinanzeigen.
- Wikipedia und Wikimedia Commons nur noch als Rückfall (wenn sonst keine Beschreibung bzw. kaum Bilder gefunden werden).
- Browser-Schnellsuche erweitert: Herstellerseite, Synthmania, Sequencer.de, ModularGrid, MIDI Guide.
- Einstellungen: Reverb-Token speichern (verschlüsselt) und testen.

## 1.1.0 – 23.11.2026
**Neu: Online-Recherche** (Gerätedetail → „Online-Recherche“, oder direkt nach dem Anlegen eines Geräts)
- Kostenlos: Wikipedia-Beschreibung, Bilder von Wikimedia Commons, Produktfotos von gespeicherten Hersteller-/Shop-Seiten.
- Optional mit eigenem Claude-API-Key: KI-Recherche mit Websuche – technische Daten, aktueller Neupreis,
  Gebrauchtpreis-Spanne (mit Quellen), Hersteller-/Download-Links, aktueller Firmware-Stand.
- Vorschau mit Auswahl: Bilder, Beschreibung, Daten, Links und Preise werden nur nach Bestätigung übernommen.
- Schnellsuche im Browser: Google Bilder, Thomann, Reverb, Kleinanzeigen.
- Bilder per Adresse, aus der Zwischenablage (Strg+V) oder per Drag & Drop direkt aus dem Browser.
- Neues Feld „Marktwert (geschätzt)“ inkl. Datum – in Detailansicht, Statistik, CSV und PDF.
- Neue Seite „Einstellungen“: API-Key (verschlüsselt per Windows-DPAPI), Modellwahl, Websuche, Verbindungstest.
- Datenbank wird beim ersten Start automatisch um die neuen Felder erweitert.

## 1.0.3 – 23.11.2026
- Fenster passt sich an Bildschirmgröße und Windows-Skalierung an (z. B. 1920×1080 bei 125 %) und wird mittig im Arbeitsbereich geöffnet.
- Fenstergröße und -position werden beim Schließen gespeichert und beim nächsten Start wiederhergestellt.
- Bearbeiten-Dialog wird bei kleiner Bildschirmhöhe ebenfalls verkleinert.

## 1.0.2 – 23.11.2026
- Build-Fehler behoben (CS0103 „File/Path/Directory nicht vorhanden“): `System.IO` wird jetzt projektweit eingebunden.

## 1.0.1 – 23.11.2026
- `nuget.config` hinzugefügt: Pakete werden von nuget.org geladen (behebt Fehler NU1101).
- `build.bat` schreibt ein vollständiges Protokoll nach `build.log` (Version, Datum, `dotnet --info`, Build-Ausgabe).
- Versionierung: zentrale Datei `VERSION`; Build landet in `publish\v<Version>\`.

## 1.0.0 – 23.11.2026
- Erste Version: Übersicht, Gerätekatalog, Gerätedetail, Bearbeiten-Dialog, Wishlist, Eurorack,
  Dokumente/Firmware, Statistik mit PDF-/CSV-Export und Datenbank-Sicherung.
