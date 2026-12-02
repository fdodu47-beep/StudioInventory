# Abgleich über Google Drive – Konzept

Stand: 02.12.2026 · Entwurf für die Versionen ab 1.38.0

## Ziel

Mehrere Geräte – Windows-Rechner (pc-mucke, pc-athome), ein Android-Handy, später ggf. Mac/Linux – arbeiten
gleichzeitig mit demselben Inventar. Gemeinsamer Speicher ist **nur ein Cloud-Ordner in Google Drive**; es gibt
keinen eigenen Server und keinen Datenbankdienst.

## Grundprinzip

- Jedes Gerät hat eine **eigene lokale Datenbank** (SQLite, wie heute) als Arbeitskopie.
- Im Cloud-Ordner liegen **keine Datenbank**, sondern nur **Änderungsprotokolle**: jedes Gerät schreibt
  ausschließlich in seinen eigenen Unterordner. Zwei Geräte schreiben nie in dieselbe Datei → keine Konfliktkopien.
- Jedes Gerät liest die Protokolle der anderen und übernimmt deren Änderungen.

```
Google Drive/FUStudioInventar/
  Sync/
    geraete.json                 Liste der Geräte (Name, Kennung, ID-Bereich)
    pc-mucke/000001.jsonl …      Änderungen dieses Geräts, fortlaufend
    pc-athome/…
    handy/…
    snapshot/2026-12-02.db       gelegentlicher Gesamtstand (schneller Einstieg für neue Geräte)
  Data/images/…                  Gerätebilder (wie heute)
  Rechnungen/ Manuals/ Firmware/ Treiber/ Presets/
```

## Regeln

| Thema | Regel |
|---|---|
| Erfassen | SQLite-Trigger schreiben jede Änderung (anlegen, ändern, löschen) einer Tabelle mit Zeitstempel und Geräte-Kennung in eine lokale Tabelle `changes`; der Programmcode der App bleibt dafür fast unverändert. |
| Hochladen | Beim Speichern (verzögert) und beim Beenden werden neue Änderungen als Zeilen an die eigene Protokolldatei angehängt. |
| Übernehmen | Beim Start, alle paar Minuten und auf Knopfdruck werden neue Zeilen der anderen Geräte eingespielt. |
| Gleiches Feld an zwei Geräten geändert | Die jüngere Änderung gilt (je Feld, nicht je Datensatz); die ältere bleibt im Protokoll nachvollziehbar. |
| Löschen | Als Löschvermerk übertragen, damit ein Gerät mit altem Stand den Eintrag nicht wieder anlegt. |
| Neue Einträge | Jedes Gerät vergibt Nummern aus einem eigenen Bereich (z. B. Gerät 2 ab 2 000 000 000), damit sich Nummern nie überschneiden. Vorhandene Daten behalten ihre Nummern. |
| Zeit | Zeitstempel mit Gerätezähler (hybride Uhr), damit falsch gehende Uhren keine Rolle spielen. |
| Aufräumen | Gelegentlich ein Gesamtstand (`snapshot`), ältere Protokollzeilen können danach entfallen. |
| Geheimes | Lizenzschlüssel, Zugangsdaten und Schlüssel werden **nie** übertragen; sie bleiben pro Windows-Rechner verschlüsselt. |
| Dateien | Bilder und Belege liegen wie heute als Dateien im Cloud-Ordner; die Datenbank verweist darauf. |

## Ablage

- Gesamtgröße heute rund 9,3 GB, davon Software (Installer) 7,9 GB und Samples 1,1 GB.
- Google Drive kostenlos: 15 GB (geteilt mit Gmail und Fotos). Vorschlag: **Software und Samples bleiben in
  Synology Drive** (Ablageordner sind einzeln einstellbar), alles andere (rund 400 MB) kommt nach Google Drive.
- Google Drive für Windows im Modus **„Dateien spiegeln“**, nicht „Streamen“.

## Android

- Die Handy-App meldet sich einmalig bei Google an (nur Zugriff auf den eigenen App-Ordner bzw. den Inventar-Ordner)
  und liest/schreibt dieselben Protokolldateien über die Google-Drive-Schnittstelle.
- Dafür ist ein eigenes Google-Cloud-Projekt mit OAuth-Zugang nötig (kostenlos, für den Eigengebrauch ohne
  Google-Prüfung). Das legt Frank selbst an; die Anleitung kommt mit Schritt 2.
- Inhalt der ersten Handy-Version: Suche „Hab ich das schon?“, Gerätedetails mit Bildern, Wishlist (anlegen,
  ändern), Verleih, Notizen, Foto mit der Kamera aufnehmen.

## Schritte

1. **1.38.0 – Abgleich für Windows:** Trigger und `changes`, Protokolle im Ordner `Sync`, Geräte-Kennung und
   ID-Bereiche, Übernahme beim Start/zyklisch, Umstieg der vorhandenen Datenbank (einmalig, mit Sicherung).
   Danach dürfen beide Rechner gleichzeitig offen sein; Sperrhinweis und Konfliktkopien entfallen.
   Umzug nach Google Drive über „Datenordner ändern …“.
2. **Android-App** (lesen und die wichtigsten Bearbeitungen), Anmeldung bei Google Drive.
3. Später: weitere Bearbeitungen am Handy; ggf. Mac/Linux.
