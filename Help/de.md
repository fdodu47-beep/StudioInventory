# StudioInventory – Handbuch

StudioInventory verwaltet dein Homestudio: Geräte, Software, Dateien, Verkabelung und Werte. Dieses Handbuch erklärt alle Bereiche des Programms. Im Programm öffnet **F1** die Hilfe in einem eigenen Fenster beim Abschnitt zur Seite, auf der du gerade bist.

## Erste Schritte {#start}

Es gibt zwei Wege:

- **Installer** (StudioInventory_Setup_vX.exe): Das Setup fragt, ob für **alle Benutzer** (unter „Programme“, mit Administratorrechten) oder **nur für dich** (ohne Administratorrechte) installiert wird, und legt einen Eintrag im Startmenü sowie auf Wunsch eine Desktop-Verknüpfung an. Ein neues Setup aktualisiert die vorhandene Installation; „Apps & Features“ deinstalliert sie. Dabei fragt die Deinstallation, ob auch die Anwendungsdaten in AppData (`%LOCALAPPDATA%\StudioInventory` mit Einstellungen und Zwischenspeicher, `%APPDATA%\StudioInventory` mit dem Standard-Datenordner) gelöscht werden sollen – standardmäßig bleiben sie erhalten. Liegt dort ein Inventar, fragt sie ein zweites Mal ausdrücklich nach. Ein in den Einstellungen gewählter Datenordner außerhalb von AppData, z. B. der Projektordner in Synology Drive, wird nie gelöscht. Das Setup installiert außerdem den Ordner **Localization** (Sprach- und Hilfedateien) in den Programmordner und legt die Demo-Daten im Anwendungsordner an – nur wenn dort noch keine Daten liegen und kein eigener Datenordner gewählt ist; ein Update ändert vorhandene Daten nie.
- **Einzelne Datei** (StudioInventory.exe): ohne Installation, z. B. direkt aus einem Synology-Drive-Ordner starten.

**Updates:** Beim Start fragt das Programm im Hintergrund bei GitHub nach einer neuen Version. Gibt es eine, zeigt es die Änderungen an; **Jetzt installieren** lädt bei einer Installation das neue Setup und aktualisiert still (im selben Modus, alle Benutzer bzw. nur du), bei der einzelnen Programmdatei wird die EXE nach dem Beenden ausgetauscht – danach startet das Programm neu. Vorher wird die geladene Datei mit der SHA-256-Prüfsumme aus dem Release (SHA256SUMS.txt) verglichen; stimmt sie nicht, wird nichts installiert. Ist das Programm digital signiert (Herausgeber „DoeKlong“), muss auch das Update mit demselben Zertifikat signiert sein. Damit Windows DoeKlong als bestätigten Herausgeber anzeigt, einmal je Rechner `DoeKlong-Zertifikat-installieren.cmd` aus dem Programmordner mit Rechtsklick „Als Administrator ausführen“ starten. „Später“ fragt beim nächsten Start wieder, „Diese Version überspringen“ erst bei der übernächsten Version. Unter Einstellungen → **Updates** schaltest du die Prüfung pro Rechner ab und suchst sofort nach Updates. Das Repository ist öffentlich, ein Zugriffstoken ist nicht nötig.

Die Daten legt das Programm für jeden Benutzer in dessen AppData-Ordner ab: **%APPDATA%\StudioInventory** mit dem Ordner **Data** (Datenbank, Bilder, Sicherungen) und daneben den Ablageordnern (Manuals, Rechnungen, Software, Firmware, Treiber, Presets, Samples, Localization, Skins). In den Einstellungen kannst du stattdessen einen anderen Datenordner wählen – liegt er in einem synchronisierten Ordner wie Synology Drive, arbeitest du auf mehreren Rechnern mit denselben Daten.

- Links findest du die Navigation, rechts den Inhalt der gewählten Seite.
- Fast alle Listen lassen sich durchsuchen und filtern; ein Klick auf einen Eintrag öffnet die Details.
- Änderungen werden sofort gespeichert. Beim Beenden legt das Programm automatisch eine Sicherung an.
- Ist das Inventar auf einem anderen Rechner geöffnet, erscheint beim Start ein Hinweis – so werden keine Änderungen überschrieben.

## Übersicht {#overview}

Die Startseite zeigt dein Studio auf einen Blick:

- **Kennzahlen:** Geräte, Gerätebilder, Wishlist und Eurorack-Module. Ein Klick auf „Gerätebilder“ öffnet die Bildergalerie.
- **Zuletzt bearbeitet:** die zuletzt geänderten Geräte.
- **Wishlist-Highlights, Eurorack-Überblick und Datenstatus** (z. B. fehlende Bilder oder Links). Ein Klick auf den Datenstatus öffnet „Datenqualität prüfen“.
- **Hinweisleisten** erscheinen bei neuen Rechnungen, neuen Dateien in den Ablageordnern, fälliger Wartung, Abo-Verlängerungen und verfügbaren Firmware-Updates – und wenn das zweite Sicherungsziel seit 14 Tagen nicht gesichert wurde.

## Geräte {#devices}

Der Gerätekatalog enthält alle Geräte deines Inventars.

- **Suche** nach Hersteller, Modell, Kategorie oder Inventar-Nr.; **Filter** nach Kategorie und Status; **Sortierung** z. B. nach „Zuletzt bearbeitet“.
- Umschalten zwischen **Listen- und Kachelansicht**. Rechts zeigt eine Vorschau das gewählte Gerät mit „Details öffnen“ und „Alles bearbeiten … (F2)“.
- **Neues Gerät:** Name, Hersteller, Kategorie, Status, Preis, Kaufdatum, Garantie, Seriennummer und mehr eintragen.
- **Aus einem Shop übernehmen:** Füge im Dialog „Neues Gerät“ den Link einer Produktseite (z. B. Thomann, Music Store) ein und klicke „Daten abrufen“ – Name, Hersteller, Kategorie, Preis, Beschreibung, technische Daten und Produktfoto werden übernommen. Ein kopierter Link wird automatisch erkannt. „Bei … suchen“ öffnet die Suche deiner Favoriten-Shops.
- **Status:** Im Inventar, Verliehen, In Reparatur, Zu verkaufen, Verkauft oder Wishlist.
- Das **Herz-Symbol** markiert Favoriten.

### Bildergalerie {#images}

Alle Gerätebilder als Kacheln mit Suche und Filtern. Ein Klick auf eine Kachel öffnet das Gerät.

## Gerätedetails {#details}

Die Detailseite fasst alles zu einem Gerät zusammen:

- **Bilder:** importieren, aus dem Browser hineinziehen oder mit Strg+V einfügen; das erste Bild ist das Titelbild.
- **Übersicht und technische Daten**, **Notizen** mit Formatierung (fett, kursiv, Listen; werden automatisch gespeichert).
- **Kauf & Garantie:** Seriennummer, Kaufdatum, Händler, Preis, Garantie bis, Kaufbelege.
- **Dokumente:** Handbücher, Kurzanleitungen, Rechnungen.
- **Firmware:** eingetragener Firmware-Stand mit Update-Dateien, Changelogs und Update-Programmen. Liegt eine neuere Update-Datei vor als der eingetragene Stand, erscheint „Update verfügbar“.
- **Software & Treiber:** verknüpfte Editoren, Treiber oder Soundsets. „Verknüpfen“ wählt vorhandene Software aus oder legt neue an; eine Software kann zu mehreren Geräten gehören.
- **Sounds & Presets:** SysEx-Dateien, Presets und Sample-Packs mit Notiz (z. B. „Bass für Song X“).
- **Links, Wartung & Pflege.**

**Bearbeiten direkt in der Karte:** Übersicht, Technische Daten, Kauf & Garantie, Firmware-Stand und Links haben oben rechts einen **Stift**. Ein Klick macht aus der Karte ein Formular; „Speichern“ (oder Enter) übernimmt, „Abbrechen“ (oder Esc) verwirft. Dokumente, Firmware-Dateien, Software, Sounds, Wartung und Notizen bearbeitest du wie bisher direkt in ihrer Karte. **Bilder** fügst du in der Bildkarte hinzu: „+“ neben den Vorschaubildern, Strg+V oder Ziehen auf das Bild.

Oben stehen nur noch drei Aktionen: **Recherche ▾** (Online-Recherche, Hersteller-Recherche, Kleinanzeigen), **Verleihen** bzw. **Zurücknehmen** und **Verkaufen** sowie **Mehr** mit „Als PDF exportieren“, „Alles bearbeiten … (F2)“ – alle Angaben in einem Fenster, auch Anschlüsse, Studio-Plan, Rack & Strom – und „Gerät löschen …“. Der Zurück-Link führt zur Seite, von der du gekommen bist.

### Online-Recherche {#research}

Sucht Bilder, Beschreibung und Gebrauchtpreise (Reverb) sowie Eurorack-Daten (ModularGrid) – kostenlos. Alle Vorschläge prüfst du vor der Übernahme.

### Hersteller-Recherche

Fertige Suchen im Browser für Produktseite, Handbuch-PDFs, Software- und Firmware-Downloads sowie YouTube-Videos; die YouTube-Suche lässt sich als Link am Gerät speichern.

### Wartung & Pflege

Einträge wie Saitenwechsel, Setup oder Reinigung mit Datum und Kosten. Mit einer Erinnerung (in Monaten) erscheint das Gerät rechtzeitig unter „Fällige Wartung“ in der Übersicht.

### Verleih {#loans}

Wer hat welches Gerät seit wann?

- **Verleihen** (Knopf in den Gerätedetails): an wen (bekannte Namen stehen zur Auswahl), optional Kontakt, Datum, **Rückgabe bis** und eine Notiz (z. B. Zubehör). Das Gerät bekommt den Status „Verliehen“.
- **Kennzeichnung:** Im Gerätekatalog steht „Verliehen an …“, überfällige Rückgaben sind rot. Die Suche im Katalog findet auch den Namen. In der Übersicht zeigt ein Hinweis alle verliehenen Geräte (überfällige zuerst); „Verliehene Geräte“ öffnet den Katalog mit diesem Filter, ebenso der Befehl in der Suche (Strg+K).
- **Zurücknehmen:** Datum und **Rückgabe-Vermerk** (z. B. „alles in Ordnung“ oder „Kratzer am Gehäuse“); der Status von vor dem Verleih wird wiederhergestellt.
- **Verlauf:** Die Karte „Verleih“ in den Gerätedetails zeigt den aktuellen Verleih und alle früheren mit Vermerk; jeder Eintrag lässt sich bearbeiten.
- Wird der Status im Geräte-Editor oder per Mehrfachauswahl von „Verliehen“ weggeändert, gilt der Verleih als zurückgegeben.
- In der WebView kann „Verleih (an wen, seit wann)“ eingeschaltet werden (anfangs aus).

## Wishlist {#wishlist}

Geräte, die du im Blick hast – mit Zielpreis und Händler-Link.

- **Neuer Wunsch** funktioniert wie „Neues Gerät“, auch mit Übernahme aus einem Shop-Link.
- **Shop, Kleinanzeigen, Preisvergleich:** öffnet die Produktseite, die Suche auf kleinanzeigen.de bzw. die Suche in deinen Favoriten-Shops.
- **Gekauft** übernimmt den Wunsch mit einem Klick ins Inventar.
- **Löschen** (Papierkorb am Wunsch) entfernt einen Wunsch nach Rückfrage samt Bildern, Notizen und gefundenen Angeboten; vorher wird die Sicherung „vor-loeschen“ angelegt.

### Preisalarm {#pricealert}

Die App beobachtet die Preise deiner Wünsche und meldet sich, wenn sich etwas tut.

- **Quellen:** die Shop-Links am Wunsch (z. B. Thomann), die Suche in deinen **Favoriten-Shops mit Such-Adresse** (Einstellungen → Shops; die App nimmt den passenden Artikel aus der Trefferliste und merkt ihn sich) und **kleinanzeigen.de** (deutschlandweit, nur Angebote).
- **Alarm** gibt es, wenn ein Angebot **bei oder unter dem Zielpreis** liegt (der Preis am Wunsch), wenn ein Shop-Preis oder eine Anzeige **günstiger geworden** ist und bei jeder **neuen Kleinanzeige** seit der letzten Prüfung. Bei der allerersten Prüfung eines Wunsches zählen nur Angebote unter dem Zielpreis.
- **Wann:** beim Start automatisch im Hintergrund, höchstens einmal täglich, und jederzeit mit **Preise prüfen** auf der Wishlist.
- **Anzeige:** Auf der Wishlist steht unter jedem Wunsch der günstigste Shop-Preis und die Zahl der Kleinanzeigen mit dem günstigsten Preis, dazu ein Hinweis bei neuen Alarmen; oben erscheint „x neue Angebote“. In der Übersicht steht ein Hinweis „Preisalarm“.
- **Angebote** (Knopf am Wunsch) zeigt alle gefundenen Angebote mit Preis, vorherigem Preis, Ort, Datum und „Versand möglich“; „Öffnen“ zeigt das Angebot im Browser, „Ausblenden“ blendet eine unpassende Anzeige dauerhaft aus. Dort stellst du auch einen **eigenen Suchbegriff** und **Ausschlusswörter** ein, schaltest den Preisalarm für den Wunsch ab und siehst den **Preisverlauf** der Shops. Beim Schließen gelten die Alarme als gesehen.
- **Aussortiert** werden Gesuche, defekte Geräte und Bastlerware (nach Wörtern im Titel) sowie Zubehör und Lockangebote über die Preisgrenze: Anzeigen unter 30 % des Zielpreises (einstellbar). Ein „Hydrasynth mit Decksaver“ bleibt also drin.
- **Einstellungen → Preisalarm:** automatische Prüfung, Kleinanzeigen und Shop-Suche ein/aus, Grenze für Zubehör, „Preise jetzt prüfen“ und das Protokoll der Abrufe (online.log).

### Wünsche vom Handy (Telegram) {#telegram}

Unterwegs etwas entdeckt? Schick es deinem eigenen Telegram-Bot – die App holt es ab.

- **Einrichten (einmalig):** In Telegram @BotFather öffnen, /newbot schicken, einen Namen vergeben und den Zugangsschlüssel (Token) kopieren. Unter Einstellungen → Wünsche per Telegram einfügen und „Speichern und prüfen“; dann „Verbinden“ und deinem Bot /start schicken. Der Schlüssel wird verschlüsselt nur auf diesem Rechner gespeichert – auf dem zweiten Rechner noch einmal eintragen.
- **Schicken:** einen Shop-Link (z. B. über „Teilen“ in der Thomann-App) oder einen Gerätenamen, gern mit Zielpreis: „Moog Labyrinth bis 650 €“. Als Preis zählt eine Zahl mit € bzw. EUR oder nach „bis“, „max.“, „Ziel“ – Modellnummern wie „Behringer 2600“ bleiben Teil des Namens. /hilfe zeigt eine Kurzanleitung.
- **Abholen:** beim Start und danach alle 15 Minuten, solange die App läuft (abschaltbar), oder mit „Jetzt abholen“. Der Bot antwortet mit „📥 Im Eingang der Wishlist: …“.
- **Übernehmen:** Auf der Wishlist erscheint „x Wünsche vom Handy“, in der Übersicht ein Hinweis. „Übernehmen“ öffnet „Neuer Wunsch“ mit Name, Zielpreis und – bei einem Shop-Link – den Daten von der Produktseite; „Verwerfen“ löscht den Eintrag. Danach gilt für den Wunsch automatisch der Preisalarm.
- Angenommen werden nur Nachrichten aus dem verbundenen Chat. Telegram hält ungelesene Nachrichten etwa 24 Stunden bereit – war die App länger aus, gehen ältere Nachrichten verloren.

### Android-App (Handy-Kopie) {#android}

Deine Daten bleiben lokal in der Windows-App. Auf Wunsch legt sie eine **Kopie für die Android-App** in Google Drive ab.

- **Einrichten (Windows):** „Google Drive für Windows“ installieren und anmelden. Unter **Einstellungen → Android-App (Handy-Kopie)** „Handy-Kopie auf diesem Rechner erstellen“ einschalten und einen Ordner in Google Drive wählen, z. B. „StudioInventory-Handy“ in „Meine Ablage“. Die Kopie wird beim Beenden geschrieben oder mit „Jetzt aktualisieren“.
- **Inhalt:** dieselben Bereiche und Angaben wie bei der WebView (Einstellungen → WebView). Lizenzschlüssel, Zugangsdaten, Rechnungen und Handbücher kommen nie in die Kopie.
- **Android-App installieren:** die Datei `StudioInventory_Android_v….apk` auf das Handy laden und öffnen; Android fragt einmalig, ob Apps aus dieser Quelle installiert werden dürfen.
- **Erster Start:** „Handy-Kopie in Google Drive wählen“ und die Datei `StudioInventory-Handy.zip` antippen. Die App merkt sich die Datei, holt beim Start den neuesten Stand und zeigt ihn auch offline. „Aktualisieren“ oben lädt den Stand neu.
- **Neuer Wunsch am Handy:** „Neuer Wunsch …“ – Name, Zielpreis, Link, Notiz – „Weiter“ und als Speicherort den Ordner **vom-handy** neben der Handy-Kopie wählen. Die Windows-App holt den Wunsch beim Start und alle 5 Minuten in **Wünsche vom Handy** auf der Wishlist; dort übernimmst oder verwirfst du ihn.

## Verkauf {#sale}

Geräte mit dem Status „Zu verkaufen“.

- **Preisvorschlag** aus dem Median der Reverb-Gebrauchtpreise.
- **Anzeigentext** für Kleinanzeigen: Zustand, Lieferumfang, Versand und Preis wählen – der Text entsteht automatisch. Er erscheint in der gewählten Sprache.
- **Verkauft:** Erlös und Datum eintragen; das Gerät wandert in die Verkaufs-Historie.

## Eurorack {#eurorack}

Deine Gehäuse in echter Breite (z. B. 2 × 140 HP) mit allen eingebauten Modulen.

- Module per **Drag & Drop** verschieben – innerhalb eines Gehäuses, zwischen Gehäusen und in das virtuelle Rack „Nicht eingebaut“.
- Ein Klick auf ein Modul öffnet die Details.

## Studio-Plan {#studio}

Die Verkabelung deines Studios – Audio, MIDI, USB und Strom:

- **Anschlüsse je Gerät:** Im Geräte-Editor unter **Anschlüsse & Studio-Plan** legst du die Buchsen eines Geräts an – Audio-Ausgänge und -Eingänge (mit Art, z. B. Line mono), MIDI Out/Thru und In, USB (Geräte-Anschluss bzw. Ports eines Hubs). Schnell geht das mit „Stereo-Paar L/R“ oder „mehrere …“ (fortlaufend nummeriert). Zu jeder Buchse wählst du **Gerät und Anschluss** am anderen Ende; fehlt dort ein passender Anschluss, wird er angelegt. Ein Kabel wird nur einmal gespeichert und erscheint bei beiden Geräten.
- **Im Studio-Plan anzeigen:** pro Gerät ein- oder ausschaltbar. Eurorack-Module, Software und Zubehör sind standardmäßig ausgeblendet; wer einem Modul Anschlüsse geben will, schaltet es ein.
- **Funktion:** normales Gerät, **Patchbay, Mischpult, Audio-Interface, MIDI-Router oder USB-Hub**. Diese Geräte bekommen nummerierte Anschlüsse (Anzahl im Editor oder über „Anzahl ändern“) und einen eigenen Reiter im Studio-Plan. Eine **Patchbay** hat Punkte mit je **oben einem Eingang** (Quelle) und **unten einem Ausgang** (Ziel) – 48 Buchsen je Seite sind 24 Punkte.
- **Reiter je Gerät:** Übersicht als Frontansicht – bei der Patchbay zwei Reihen „Oben · Eingänge“ und „Unten · Ausgänge“ mit Gerät und Anschluss, beim Mischpult die Kanäle mit Quelle und Ursprung (z. B. „← PX3000 · Punkt 1 ← Protein · Out 1“). Darunter die Belegung zum Bearbeiten; Änderungen werden sofort gespeichert.
- **Durchgehender Signalweg:** Über Patchbays hinweg zeigen Editor, Studio-Plan und „Wo hängt …?“ den ganzen Weg, z. B. „Out 1 → PX3000 · Punkt 1 → RX1202FX · K1“. Punkte im Modus „Getrennt“ unterbrechen ihn.
- **Racks & Strom:** 19"-Racks mit Anzahl der Höheneinheiten (HE) und Steckdosenleisten anlegen (optional mit eigener HE im Rack). Die Position einer Leiste wählst du beim Anlegen oder Bearbeiten frei aus der Liste der HE (freie und belegte sind gekennzeichnet, belegte lassen sich nicht wählen) oder „keine HE“ für hinten bzw. seitlich montiert. Ein Klick auf eine freie HE setzt ein Gerät ein, legt dort eine neue Leiste an oder setzt eine vorhandene Leiste hierher; ein Klick auf eine Steckdose steckt ein Gerät ein; Rechtsklick nimmt es heraus bzw. zieht den Stecker. Im Geräte-Editor unter **Rack & Strom** lassen sich Rack, oberste HE, Höhe sowie Leiste und Steckdose direkt wählen. „Noch offen“ zeigt Rackgeräte ohne Platz und Geräte ohne Steckdose.
- **MIDI-Kanäle:** welches Gerät auf welchem Kanal empfängt – Doppelbelegungen werden markiert.
- **Wo hängt …?** listet alle Anschlüsse eines Geräts mit Gegenstelle und Weg; darunter die noch nicht verkabelten Geräte.
- Jeder Reiter lässt sich **als PDF** exportieren (Patchbay mit Frontansicht, Racks & Strom mit HE- und Steckdosenbelegung).
- Beim ersten Start von 1.30.0 wird die bisherige Belegung übernommen; fehlende Anschlussnummern werden aus Punkt bzw. Kanal abgeleitet.

## Kabel {#cables}

Der Kabelbestand als **Mengen je Kabeltyp** und der Abgleich mit dem Studio-Plan:

- **Bestand:** Mit „Kabeltyp hinzufügen“ legst du z. B. „Klinke 6,3 mono – Klinke 6,3 mono, 1 m, 12 Stück“ an – mit Stecker A und B, Länge, Anzahl, Farbe, Lagerort und Notiz. Die Anzahl änderst du direkt mit − und +. „im Studio-Plan“ zeigt, wie viele davon verwendet werden, „frei“ den Rest.
- **Buchsen:** Damit das Programm weiß, welches Kabel eine Verbindung braucht, trägst du im Geräte-Editor unter „Anschlüsse & Studio-Plan“ zu jedem Audio-Anschluss die **Buchse** ein (Klinke 6,3 mono/TRS, XLR, XLR/Klinke-Kombi, Miniklinke, Cinch …). Bei Patchbay, Mischpult, Interface, MIDI-Router und USB-Hub gilt die Auswahl „Buchsen“ für alle nummerierten Anschlüsse auf einmal. Bei MIDI und USB ist die Buchse schon die Auswahl „Buchse“.
- **Was brauche ich?** Für jede Verbindung im Studio-Plan sucht das Programm einen passenden, freien Kabeltyp aus dem Bestand (eine Kombi-Buchse passt zu XLR und Klinke). Was fehlt, steht nach Steckerpaar zusammengefasst da – per Klick einzeln oder alle **auf die Wishlist**. Verbindungen ohne Buchsenangabe werden mit den betroffenen Geräten aufgeführt.
- **Kabel im Studio-Plan:** Jede Verbindung mit Steckern, Kabel und Status (vorhanden, zugewiesen, fehlt, Buchse fehlt). Statt „automatisch“ kannst du einen Kabeltyp fest zuweisen, z. B. das 5-m-Kabel für den weiten Weg. Zur Auswahl stehen nur Kabeltypen, deren Stecker zu den Buchsen passen; fehlt die Buchse, ist die Auswahl gesperrt. „nur offene“ zeigt nur, was noch fehlt.
- **Netzkabel:** Im Geräte-Editor unter „Rack & Strom“ wählst du das Netzkabel eines Geräts aus dem Bestand (Steckernetzteile: „kein Netzkabel“); es zählt dann ebenfalls mit.
- **PDF / Drucken:** Bestand, Fehlliste und Kabel im Studio-Plan.

## Software {#software}

Alles, was auf deinen Rechnern läuft: DAW, Plugins, Sample-Libraries, Editoren, Treiber und Utilities.

- **Lizenz:** Art, Lizenz-Manager (iLok, Native Access …), Konto (E-Mail), Lizenzschlüssel (verdeckt; Anzeigen/Kopieren), Aktivierungen, Übertragbarkeit. Passwörter werden bewusst nicht gespeichert.
- **Abos:** Verlängerung, Kosten pro Jahr und Kündigungsfrist – Hinweise 60 Tage vorher.
- **Installation:** auf welchem Rechner (der aktuelle ist markiert), Pfad, Größe, Download-Seite, Systemanforderungen.
- **Installer:** beliebig viele Installer-Dateien je Software, z. B. für Windows und macOS. Die Plattform wird an der Endung erkannt (.exe/.msi → Windows, .dmg/.pkg → macOS, .deb/.AppImage → Linux; bei .zip am Dateinamen) und lässt sich in der Liste ändern. Die Checkliste Neuinstallation zeigt je Rechner den passenden Installer.
- **Geräte:** eine Software kann zu mehreren Geräten gehören (z. B. ein Treiber für zwei Geräte).
- **Checkliste Neuinstallation:** PDF je Rechner – erst Lizenz-Manager und Konten, dann jede Software zum Abhaken.

## Dateien {#files}

Die Seite „Dateien“ zeigt alle Dateien deines Studios in vier Reitern:

- **Dokumente:** Handbücher, Kurzanleitungen, Rechnungen und Belege.
- **Firmware:** Firmware-Einträge aller Geräte mit ihren Dateien; Rolle einer Datei (Update, Changelog, Anleitung, Update-Tool) per Menü änderbar.
- **Software & Treiber:** alle Software mit ihren Installern (je Plattform) und Geräten.
- **Sounds & Presets:** SysEx-Dateien, Presets und Sample-Packs mit Notiz.

Jede Zeile hat ein Menü (⋯) mit Öffnen, Im Explorer anzeigen und Entfernen; „Ordner öffnen“ springt in den passenden Ablageordner.

### Ablageordner und Start-Scan

Dateien liegen in Ordnern neben dem Datenordner: **Rechnungen, Manuals, Software, Firmware, Treiber, Presets, Samples** (Unterordner erlaubt); die Datenbank speichert nur Verweise. Beim Start erkennt das Programm neue Dateien und ordnet sie automatisch dem passenden Gerät bzw. der Software zu – je nach Ordner als Dokument, Firmware-Datei, Treiber oder Sound. Unklare Fälle erscheinen im Dialog „Neue Dateien zuordnen“. Neue PDF-Rechnungen (Thomann, Amazon, Gear4music u. a.) werden gelesen; Kaufdatum, Händler, Preis und Garantie werden übernommen.

## Statistik {#statistics}

- **Statistik:** Gesamtwert, geschätzter Marktwert, Wert nach Kategorie, Geräte nach Hersteller und Status – mit **PDF / Drucken** als Bericht.
- **PDF / Drucken auf jeder Übersichtsseite:** Geräte (die angezeigte Liste mit Filter und Sortierung; dazu die **Versicherungsliste** mit Fotos, Seriennummern, Zeitwerten und Zwischensummen), Wishlist, Verkauf (zum Verkauf und verkauft mit Erlös), Eurorack (je Gehäuse Reihen, HP-Position und Belegung), Studio-Plan, Software (angezeigte Liste nach Typ, ohne Lizenzschlüssel), Dateien (Liste des aktuellen Reiters) und Statistik. Jeder Bericht öffnet eine Vorschau mit „Als PDF speichern“ und „Drucken“.
- **CSV-Export** des Inventars für Excel, Datenbank sichern und Datenordner öffnen unter „Export & Sicherung“.

## Einstellungen {#settings}

Oben stehen Links zu allen Abschnitten; beim Scrollen bleibt eine Leiste mit denselben Links und „Nach oben“ sichtbar.

- **Erscheinungsbild:** Skin wählen (Studio Teal, Hell, Vintage Amp, Synthwave, Aluminium) – gilt für diesen Rechner.
- **Sprache und „Datum & Zahlen“:** wirken sofort, ohne Neustart (siehe „Sprache & Übersetzungen“).
- **Ablageordner:** Speicherorte der sieben Ordner ändern.
- **Shops:** eigene Shops mit Such-Adresse eintragen, Favoriten wählen und den Datenabruf testen.
- **Daten & Sicherung:** Datenordner wählen (liegen im neuen Ordner schon Daten, fragt das Programm, ob es sie **nutzen** oder mit dem aktuellen Inventar **überschreiben** soll – vor dem Überschreiben wird die vorhandene Datenbank im Unterordner Backups des Zielordners gesichert), **Datenordner verschieben** (Datenordner und Ablageordner samt Inhalt an einen beliebigen Ort umziehen; der Umzug läuft beim Neustart, vorhandene Dateien am Ziel werden nie überschrieben), Sicherungen anzeigen und wiederherstellen, Anzahl der Sicherungen festlegen, „Datenqualität prüfen …“.
- **Ablageordner:** Zeigt ein Ablageordner noch auf einen alten oder nicht mehr vorhandenen Ort (z. B. nach dem Verschieben des Projektordners), stellt das Programm ihn beim Start auf den Standard zurück; bewusst gewählte, vorhandene Ordner bleiben.
- **Zweites Sicherungsziel:** zusätzliche Kopie auf einer externen Platte (siehe „Daten, Synchronisation & Sicherung“).
- **Preisalarm:** automatische Prüfung, Quellen und Zubehör-Grenze (siehe „Preisalarm“ unter Wishlist).
- **Wünsche per Telegram:** eigenen Bot verbinden (siehe „Wünsche vom Handy“ unter Wishlist).
- **WebView (Handy-Ansicht):** Webseite des Inventars fürs Handy erstellen und festlegen, was sie zeigt (siehe „WebView“).
- **Über:** Versionsnummer und Herkunft der Online-Daten; StudioInventory ist ein Programm von **DoeKlong** (Logo oben in der Karte).

## WebView (Handy-Ansicht) {#webview}

Die WebView ist eine **nur lesende Webseite** deines Inventars fürs Handy – z. B. im Laden: „Hab ich das schon?“.

- **Ablage:** Die App schreibt die Seite in den Ausgabeordner – Standard ist der Ordner **WebView** im Projektordner (neben **Data**), unter Einstellungen → WebView mit „Ordner ändern …“ frei wählbar: `index.html`, `data.js` mit den Daten, Vorschaubilder im Ordner `img` und die Dateien für die Installation als App (`manifest.webmanifest`, `sw.js`, `icon.png`). Den Ordner bindest du selbst in deinen Webserver ein, z. B. in die Web Station der Synology.
- **Aktualisieren:** automatisch beim Beenden der App (abschaltbar) oder unter Einstellungen → WebView mit „Jetzt aktualisieren“; auch über die Suche (Strg+K) „WebView aktualisieren“. „Im Browser öffnen“ zeigt die Seite direkt vom PC.
- **Was angezeigt wird, legst du in den Einstellungen fest:**
  - **Bereiche:** Wishlist, verkaufte Geräte, Software, Kabel, Racks & Strom. „Geräte“ ist immer dabei.
  - **Angaben zu den Geräten:** Bilder, Inventarnummer, Beschreibung, technische Daten, Standort, Stromanschluss, Anschlüsse aus dem Studio-Plan, Links, Seriennummer, Kaufdatum und Händler, Garantie, Kaufpreis bzw. Wunschpreis, Marktwert, Angebotspreis und Notizen. Name, Hersteller, Kategorie und Status sind immer dabei.
  - **Titel der Seite**, z. B. der Name deines Studios.
- **Nie exportiert** werden Lizenzschlüssel, Konto-E-Mails, Zugangsdaten und Dateien (Rechnungen, Handbücher). Preise und Seriennummern sind anfangs aus – schalte sie nur ein, wenn die Seite nicht frei aus dem Internet erreichbar ist (z. B. nur im Heimnetz, per VPN oder mit Passwortschutz des Webservers).
- **Auf dem Handy:** Suchfeld oben („Hab ich das schon?“) mit Hinweis, ob das Gerät schon im Inventar oder auf der Wishlist ist; Filter nach Kategorie; Tippen öffnet die Detailseite. Unten die Reiter Geräte, Wishlist, Software, Kabel und Racks. Die Seite folgt dem Hell-/Dunkelmodus des Handys und erscheint in der Sprache der App.
- **Als App auf dem Startbildschirm:** Über „Zum Startbildschirm hinzufügen“ im Browser. Wird die Seite über https bereitgestellt, merkt sie sich den letzten Stand und funktioniert auch ohne Verbindung.

## Daten, Synchronisation & Sicherung {#data}

- Die Datenbank liegt in **Data\inventar.db**. Mit Synology Drive o. Ä. arbeitest du auf mehreren Rechnern mit denselben Daten – aber immer nur auf einem Rechner gleichzeitig.
- Beim Beenden entsteht eine **Sicherung** in Data\Backups (nur nach Änderungen). Über die Einstellungen stellst du eine Sicherung wieder her.
- Vor größeren Umstellungen legt das Programm zusätzlich eine eigene Sicherung an.
- Erkennt das Programm Konfliktkopien der Synchronisation, warnt es beim Start.
- **Projektordner verschieben:** Den ganzen Projektordner (mit Data, Rechnungen, Manuals …) kannst du jederzeit verschieben oder umbenennen – alle Verweise sind relativ gespeichert. Beim nächsten Start sucht das Programm ihn in der Nähe des alten Orts; findet es ihn nicht, wählst du ihn mit „Ordner auswählen …“ neu aus.

### Zweites Sicherungsziel

- Unter Einstellungen → **Zweites Sicherungsziel** wählst du einen Ordner außerhalb des Projektordners, z. B. auf einer externen Platte. Das Ziel gilt nur für diesen Rechner.
- Die Datenbank wird beim Beenden dorthin gesichert (aktueller Stand und 30 datierte Stände). Bilder und Ablageordner werden etwa eine Minute nach dem Start im Hintergrund abgeglichen; „Jetzt sichern“ startet den Abgleich sofort.
- Im Ziel wird **nie etwas gelöscht**. Verschwindet im Projektordner eine Datei – z. B. durch einen Synchronisationsfehler –, bleibt die Kopie erhalten. Eine geänderte Datei ersetzt die alte erst, nachdem diese nach **_Ersetzt\Datum** verschoben wurde.
- Der Ordner **StudioInventory-Sicherung** hat denselben Aufbau wie der Projektordner und lässt sich im Notfall direkt als Datenordner öffnen (Einstellungen → Datenordner ändern → Ordner Data darin).
- Ist das Laufwerk nicht angeschlossen, wird die Sicherung übersprungen; nach 14 Tagen ohne Sicherung erscheint ein Hinweis in der Übersicht.

### Datenqualität prüfen

- Erreichbar über die Übersicht (Datenstatus) und die Einstellungen. Der Bericht zeigt: Geräte ohne Seriennummer, ohne Kaufbeleg, ohne Kaufpreis oder Kaufdatum, ohne Bild, Verweise auf fehlende Dateien und mögliche doppelte Einträge (gleiche Seriennummer oder gleicher Hersteller und Name).
- Die Knöpfe oben filtern nach Prüfung. **Öffnen** zeigt das Gerät im Hauptfenster; das Fenster bleibt offen und aktualisiert sich, wenn du zurückkehrst.
- **Ausblenden** blendet einen Hinweis dauerhaft aus – z. B. für Kabel ohne Seriennummer oder mehrere gleiche Eurorack-Module. „Ausgeblendete Hinweise zeigen“ holt sie zurück.
- **Als PDF** erstellt den Bericht der offenen Hinweise.

## Sprache & Übersetzungen {#language}

- **Sprache:** Deutsch, Englisch, Französisch oder Niederländisch – Umschaltung in den Einstellungen, sofort wirksam.
- **Datum & Zahlen:** Format für Datum, Zahlen und Preise (z. B. Deutschland 15.04.2025 · 1.299,00 €) oder automatisch passend zur Sprache.
- Gespeicherte Werte wie Kategorien und Status sind sprachneutral und werden in der gewählten Sprache angezeigt.
- **Eigene Übersetzungen:** Mit dem Setup installiert liegen die Sprach- und Hilfedateien im Ordner **Localization** im Programmordner; Dateien im Ordner Localization des Projektordners (Nutzerverzeichnis) haben Vorrang – dort reichen die eigenen Änderungen. Ohne Installation (einzelne EXE) gilt nur der Projektordner. Im Ordner **Localization** (Projektordner) liegen alle Sprachdateien (**de.txt, en.txt, fr.txt, nl.txt**) und die Hilfe (**help-xx.md**) vollständig – du kannst sie direkt bearbeiten. Eine Zeile pro Text: deutscher Text, Tabulator, Übersetzung. Eine neue Datei (z. B. **it.txt**) ist eine neue Sprache. Texte ohne Übersetzung notiert das Programm in **fehlend-xx.txt**. „Übersetzungen neu laden“ in den Einstellungen übernimmt Änderungen ohne Neustart.
- **Deine Änderungen bleiben erhalten:** Bei jedem Start gleicht das Programm die Dateien mit seinem Stand ab (Unterordner **_original**). Selbst geänderte Einträge bleiben, neue Programmtexte kommen hinzu, eigene zusätzliche Einträge stehen am Ende. Eine selbst bearbeitete Hilfedatei bleibt ebenfalls; der neue Programmstand liegt dann daneben als **help-xx.neu.md**. Zurück zum Programmstand: Zeile bzw. Datei löschen. Details stehen in LIESMICH.txt im selben Ordner.

## Oberfläche & Skins {#appearance}

- **Seitenleiste:** gegliedert in Inventar, Studio, Software & Dateien und System. Der Pfeil oben klappt sie auf Symbole ein (gilt für diesen Rechner).
- **Suchen (Strg+K):** das Suchfeld oben in der Titelleiste findet Geräte, Software, Dateien (Handbücher, Firmware, Sounds, Installer), Notizen und Befehle wie „Neues Gerät“ oder „Jetzt sichern“. Pfeiltasten wählen, Enter öffnet, Umschalt+Enter zeigt eine Datei im Explorer.
- **Gerätekatalog:** In der Listenansicht sortieren die Spaltenköpfe (erneuter Klick kehrt die Richtung um). Mit Strg- bzw. Umschalt-Klick oder Strg+A wählst du mehrere Geräte und änderst Status oder Kategorie, setzt Favoriten, erstellst ein PDF oder löschst sie (vorher wird gesichert). Tastatur: Enter öffnet, F2 bearbeitet, Entf löscht.
- **Gerätedetails:** Beim Scrollen erscheint oben eine Sprungleiste zu Bildern, Notizen, Daten, Dokumenten, Firmware, Software, Sounds und Wartung.
- **Übersicht:** Alle Hinweise (Rechnungen, neue Dateien, Wartung, Abos, Sicherung) stehen in einer Karte, die sich einklappen lässt.
- **Kurzmeldungen** unten rechts bestätigen Aktionen wie „Sicherung erstellt“ und verschwinden von selbst; ein Klick schließt sie.
- **Darstellungsgröße:** Kompakt, Normal, Groß oder Sehr groß (Einstellungen → Erscheinungsbild, pro Rechner).
- **Dialoge** schließen mit Esc oder Strg+W; mit Tab sichtbar markierte Knöpfe lassen sich per Tastatur bedienen.

### Skins

- **Skins:** Studio Teal, Hell, Vintage Amp, Synthwave, Aluminium und **Hoher Kontrast** (Schwarz, Weiß, Gelb) – Klick wählt, die Oberfläche färbt sich sofort um.
- **Akzentfarbe:** wie der Skin, die Windows-Akzentfarbe oder eine eigene Farbe – daraus werden Knöpfe, Auswahl, Logo und Hervorhebungen abgeleitet.
- **Automatisch wechseln:** wie Windows (hell/dunkel) oder nach Uhrzeit; dazu je einen hellen und einen dunklen Skin wählen.
- **Dekor:** das Motiv oben rechts – passend zum Skin (Regler, Röhren, Raster mit Sonne, Fader) oder ausgeschaltet. **Schrift:** Standard oder eine andere Schriftart.
- **Eigene Skins:** „Eigenen Skin erstellen …“ öffnet den Skin-Editor mit Live-Vorschau; Rechtsklick auf einen Skin nimmt ihn als Vorlage. Eigene Skins liegen als Textdatei im Ordner **Skins** im Projektordner (gilt auf allen Rechnern, Anleitung in LIESMICH.txt) und lassen sich auch dort bearbeiten.
- **Studio & Logo:** Studioname, Untertitel, Kürzel und ein eigenes Logo für Seitenleiste, Handbuch-Deckblatt und PDF-Berichte. Ohne eigenes Logo und ohne Kürzel zeigt die Seitenleiste das DoeKlong-Symbol; ein anderes Kürzel erscheint als Schrift. **PDF-Farben:** Standard (Teal) oder die Akzentfarbe des Skins.

## Tipps & Tastenkürzel {#tips}

- **F1:** Hilfe zur aktuellen Seite in einem eigenen Fenster (bleibt neben dem Programm offen; Esc schließt es).
- **Strg+K:** globale Suche nach Geräten, Software, Dateien, Notizen und Befehlen.
- **Strg+N:** Neues auf der aktuellen Seite anlegen – Neues Gerät, Neuer Wunsch, Neue Software, Neues Modul, Gerät hinzufügen …
- **F2:** Gerät bearbeiten (im Katalog und in den Gerätedetails); **Entf** löscht im Katalog die Auswahl.
- **Symbole:** Der Stift bearbeitet, der Papierkorb löscht, ⋯ öffnet weitere Aktionen – überall gleich.
- **Strg+V** in den Gerätedetails: Bild aus der Zwischenablage einfügen.
- **Bilder aus dem Browser** direkt auf die Bildfläche eines Geräts ziehen.
- Datumsfelder akzeptieren auch Kurzformen wie „04.2025“ oder „2025“; das Kalendersymbol öffnet die Datumsauswahl.
- Preise kannst du mit Komma oder Punkt eingeben.
