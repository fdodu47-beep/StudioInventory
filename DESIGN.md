# Gestaltungsregeln – FU Studio Inventar

Stand: 02.12.2026 · gilt ab Version 1.36.1

Hausregeln für die Oberfläche. Grundlage sind die Windows-Designrichtlinien (Fluent Design), die
10 Bedienregeln nach Jakob Nielsen und die Barrierefreiheit nach WCAG 2.2. Neue Funktionen
richten sich danach; bestehende Seiten werden schrittweise angeglichen.

## 1. Eine Hauptaktion

Pro Seite, Karte und Dialog ist höchstens **ein** Knopf im Stil `PrimaryButton` sichtbar – das, was man
hier am häufigsten tut (z. B. „Neues Gerät“, „Speichern“, „Gekauft“). Alles andere ist `SecondaryButton`,
`LinkButton` oder steht in einem Menü.

## 2. Aktionen dort, wo die Daten sind

- Die Kopfleiste einer Seite enthält nur Aktionen für die ganze Seite – höchstens 3–4 sichtbare Knöpfe.
  Seltenes kommt in ein Menü: „Recherche ▾“, „Mehr“ (⋯).
- Was nur einen Bereich betrifft, steht in dessen Karte (oben rechts), was nur eine Zeile betrifft, im
  ⋯-Menü der Zeile.
- Dieselbe Aktion gibt es nicht an zwei Stellen derselben Seite.

## 3. Bearbeiten überall gleich

| Was | Wie |
|---|---|
| Karte bearbeiten | Stift (`IconButton`, Symbol E70F, Tooltip „… bearbeiten“) oben rechts; die Karte wird zum Formular mit „Abbrechen“ / „Speichern“, Esc / Enter |
| Etwas hinzufügen | `LinkButton` mit „+“ oben rechts in der Karte: „Dokument hinzufügen“ |
| Zeile bearbeiten oder löschen | Stift und Papierkorb (`IconButton` E70F / E74D, mit Tooltip) rechts in der Zeile; bei mehr als zwei Aktionen ⋯ („Weitere Aktionen“) |
| Alles auf einmal | großes Bearbeiten-Fenster nur für neue Einträge und „Mehr → Alles bearbeiten“ (F2) |

## 4. Dialoge

- Fuß rechts: **Abbrechen** (`SecondaryButton`, Esc) links, **Hauptaktion** (`PrimaryButton`, Enter) rechts.
- Endgültiges Löschen (`DangerButton`) steht links außen, getrennt von den anderen Knöpfen.
- Die Hauptaktion sagt, was passiert: „Speichern“, „Als verkauft markieren“, „PDF erstellen“ – nie „OK“.
- Fehler erscheinen im Dialog beim betroffenen Feld (rot, mit Fokus auf dem Feld), nicht als eigenes Meldungsfenster.

## 5. Beschriftungen und Begriffe

- Knöpfe beginnen mit einem Verb oder sind ein klares Ziel („Neues Gerät“, „Ordner öffnen“).
- „…“ nur, wenn danach noch eine Eingabe oder Auswahl kommt, bevor etwas passiert.
- Feste Begriffe:

| Begriff | Bedeutung |
|---|---|
| Löschen | endgültig weg (mit Rückfrage) |
| Entfernen | aus der Liste nehmen, die Datei bleibt im Ordner |
| PDF / Drucken | Bericht einer ganzen Seite |
| Als PDF exportieren | ein einzelnes Gerät bzw. eine Auswahl |
| Übernehmen | Vorschläge (Recherche, Rechnung, Telegram) ins Inventar holen |
| Bearbeiten | ändern, was schon da ist |

## 6. Fehler vermeiden statt melden

- Nur anbieten, was passt (z. B. nur Kabeltypen mit passenden Steckern).
- Eingaben verständnisvoll lesen und danach einheitlich anzeigen (Datum, Preis).
- Pflichtfelder mit „*“ kennzeichnen; ungültige Aktionen ausgrauen und per Tooltip erklären, warum.

## 7. Rückgängig statt Rückfrage

- Umkehrbares (aus Liste entfernen, Stecker ziehen, aus dem Rack nehmen, Status ändern) passiert sofort;
  eine Kurzmeldung bietet „Rückgängig“.
- Eine Rückfrage gibt es nur bei endgültigem Löschen oder Datenverlust; die vorgewählte Antwort ist dann „Nein“.

## 8. Zustand sichtbar

- Laufende Abfragen zeigen Fortschritt und lassen sich abbrechen.
- Gespeichertes wird bestätigt (Kurzmeldung oder Zeitstempel wie „Zuletzt bearbeitet“).
- Leere Bereiche erklären in einem Satz, wie man sie füllt – mit dem Namen eines Knopfs, den es wirklich gibt.

## 9. Farben und Kontrast

- Nur Skin-Farben (`DynamicResource …Brush`), keine festen Farbwerte. Ausnahme: bewusste Hardware-Optik
  (Eurorack-Rack) – auch dort gilt der Kontrast.
- Text mindestens 4,5 : 1 zum Hintergrund, große Schrift (ab 18 pt) und Symbole mindestens 3 : 1 –
  in jedem Skin, auch für Platzhaltertexte.
- Ein Zustand wird nie nur über Farbe gezeigt, immer auch mit Text oder Symbol.

## 10. Schrift und Abstände

| Stufe | Größe | Verwendung |
|---|---|---|
| Hinweis | 12 | Fußnoten, Zeitstempel, Tabellenköpfe |
| Klein | 13 | Nebenangaben, Links in Karten |
| Text | 14 | Standard |
| Betont | 16 | Werte, Hervorhebungen |
| Kartentitel | 20 | H2 |
| Seitentitel | 28 und größer | H1 |

Lesbarer Text ist nie kleiner als 12. Abstände folgen dem 4er-Raster: 4, 8, 12, 16, 24.

## 11. Tastatur

- Alles ist per Tastatur erreichbar, der Fokus ist sichtbar.
- Reine Symbolknöpfe haben einen Tooltip (auch ⋯: „Weitere Aktionen“).
- Feste Kürzel: Strg+K Suche · Strg+N Neu (der „+“-Hauptknopf der Seite) · F1 Hilfe · F2 Bearbeiten · Entf Löschen · Enter / Esc in Dialogen und Formularen.

## 12. Sprache

Du-Form, kurze Sätze, Wörter aus dem Studio-Alltag statt Technik (kein „SQLite“, „Token-Scope“ o. ä. in der
normalen Oberfläche; Fachbegriffe nur in den Einstellungen, dort mit Erklärung).
