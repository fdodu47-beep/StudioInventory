# Handy-Kopie über Google Drive – Konzept

Stand: 03.12.2026 · umgesetzt ab 1.38.0

## Ziel

- Die Daten bleiben **primär lokal** – wie heute im Datenordner (z. B. Synology Drive) mit der Windows-App.
- **Optional** legt die Windows-App eine **Kopie in Google Drive** an. Diese Kopie nutzt die zu entwickelnde
  **Android-App**.
- Kein eigener Server, kein Datenbankdienst.

## Grundprinzip: Windows ist die Hauptquelle

```
Windows-App (lokal, Hauptdaten)
   │  schreibt beim Beenden / auf Knopfdruck
   ▼
Google Drive/FUStudioInventar-Handy/
   FUStudioInventar-Handy.zip   Kopie für das Handy (Ansicht wie WebView, Daten ohne Geheimes,
                                verkleinerte Bilder, stand.json mit Zeitpunkt, Version, Rechner)
   vom-handy/…                  Änderungen vom Handy, je Änderung eine kleine Datei
   ▲
   │  liest die Kopie, schreibt nur nach „vom-handy“
Android-App
```

- Die Windows-App **überschreibt** die Kopie jedes Mal vollständig. Die Kopie ist nie Hauptquelle.
- Die Android-App **ändert die Kopie nicht**. Änderungen am Handy (z. B. neuer Wunsch, Notiz, Verleih, Foto)
  landen als eigene kleine Dateien im Ordner `vom-handy`. Am Handy erscheinen sie sofort, bis sie übernommen sind.
- Die Windows-App liest `vom-handy` beim Start und alle paar Minuten, zeigt die Änderungen im **Eingang „Vom
  Handy“** (wie heute die Wünsche per Telegram) und übernimmt sie nach Bestätigung bzw. automatisch, je nach
  Einstellung. Danach werden die Dateien gelöscht und die Kopie neu geschrieben.
- Weil nur Windows die Hauptdaten ändert, gibt es keine Konflikte zwischen Geräten.

## Einstellungen (Windows)

| Einstellung | Bedeutung |
|---|---|
| Handy-Kopie an/aus | Standard: aus. Ohne Kopie ändert sich nichts gegenüber heute. |
| Ordner | Ordner von „Google Drive für Windows“, z. B. `G:\Meine Ablage\FUStudioInventar-Handy` (Modus „Dateien spiegeln“ oder „Streamen“ – die Kopie ist klein) |
| Inhalt | Bereiche wählbar wie bei der WebView: Geräte, Wishlist, Software (ohne Schlüssel), Kabel, Racks, Verleih, Notizen |
| Bilder | 1.38.0: Hauptbild, verkleinert auf 640 px (wie WebView); geplant: alle Bilder |
| Änderungen vom Handy | 1.38.0: neue Wünsche landen in „Wünsche vom Handy“ zum Übernehmen/Verwerfen; geplant: weitere Arten, wahlweise automatisch |
| Jetzt aktualisieren | Kopie sofort schreiben |

## Nie in der Kopie

Lizenzschlüssel, Konten, Passwörter, API-Schlüssel und Tokens, Telegram-Schlüssel. Rechnungen und Handbücher werden
nicht kopiert (nur Titel); auf Wunsch später einzeln.

## Android-App (Schritt 2)

- Einmalige Anmeldung bei Google; Zugriff nur auf den Ordner `FUStudioInventar-Handy`.
- Dafür legt Frank ein kostenloses Google-Cloud-Projekt mit OAuth-Zugang an (Eigengebrauch, ohne Google-Prüfung);
  die Anleitung kommt mit Schritt 2.
- Funktionen der ersten Version: Suche „Hab ich das schon?“, Gerätedetails mit Bildern, Wishlist (anlegen, ändern),
  Verleih, Notizen, Foto mit der Kamera zu einem Gerät, offline lesbar (letzter Stand).
- Die Android-App wird wie die Windows-App über GitHub gebaut und als APK-Datei ausgeliefert (kein Play Store nötig).

## Erste Android-Version (1.38.0)

- Ohne eigenes Google-Cloud-Projekt: Die App wählt `FUStudioInventar-Handy.zip` über die Android-Dateiauswahl
  (Google Drive erscheint dort als Speicherort) und merkt sich die Datei; beim Start wird der neueste Stand geholt.
- Neue Wünsche: „Neuer Wunsch …“ speichert `wunsch-JJJJMMTT-HHMMSS.json` über den Android-Speichern-Dialog; als Ort
  den Ordner `vom-handy` wählen (Android merkt sich meist den letzten Ordner).
- Anzeige: dieselbe Webseite wie die WebView, offline aus dem App-Speicher; Links öffnen im Browser.
- Gebaut über GitHub Actions (Job „android“ in `build.yml`), Projekt im Ordner `android`, fester Testschlüssel
  (`android/debug.keystore`), damit Updates über die alte Version installiert werden können.

## Schritte

1. **1.38.0 – Handy-Kopie (Windows):** Einstellungen, Schreiben der Kopie (Datenbank ohne Geheimes, Bilder),
   Eingang „Vom Handy“ mit Übernehmen/Verwerfen. Testbar auch ohne Handy-App (Beispieldateien).
2. **Android-App** mit den Funktionen oben.
3. Später: weitere Bearbeitungen am Handy.

Die Synchronisation zwischen pc-mucke und pc-athome bleibt wie heute (gemeinsamer Datenordner, nur ein Rechner
gleichzeitig).
