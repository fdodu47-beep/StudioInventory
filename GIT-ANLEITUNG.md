# Git & GitHub für StudioInventory

Das Repository ist **öffentlich**: https://github.com/fdodu47-beep/StudioInventory – Code, Releases (Setup, EXE,
Android-APK) und Änderungen kann jeder ansehen und herunterladen, ändern kannst nur du (und Claude mit deiner Freigabe).

Der Ordner „Source“ im Projektordner ist die Arbeitskopie des Projekts. Er enthält **nur Programmcode** –
die Inventardaten (Datenbank, Bilder, Backups) liegen getrennt in `Data`
und werden durch `.gitignore` zusätzlich ausgeschlossen.

## Einmalig einrichten (mit GitHub Desktop)

1. Kostenloses Konto auf https://github.com anlegen (falls noch nicht vorhanden).
2. **GitHub Desktop** installieren: https://desktop.github.com – beim ersten Start mit dem GitHub-Konto anmelden.
3. In GitHub Desktop: **File → Clone repository … → URL** → `fdodu47-beep/StudioInventory` eintragen,
   als **Local path** den Ordner `Source` im Projektordner wählen (z. B. `SynologyDrive\Claude\StudioInventory\Source`;
   der Ordner muss dafür leer sein – eine vorhandene reine Kopie vorher umbenennen) → **Clone**.
4. In claude.ai unter **Einstellungen → Konnektoren** GitHub verbinden und der Claude-GitHub-App Zugriff
   auf das Repository `StudioInventory` geben. Danach kann Claude Änderungen direkt ins Repository schreiben.

## Automatischer Build & Releases (GitHub Actions)

Der Workflow `.github/workflows/build.yml` baut die EXE bei jedem Push auf `main`
(Download unter **Actions → Lauf → Artifacts**).

Steht in der Datei `VERSION` eine Nummer, für die es noch kein Release gibt, legt der Build automatisch den
Tag (z. B. `v1.6.0`) und das **Release** an – mit `StudioInventory_v1.6.0.exe`, `build.log` und den Änderungen
aus `CHANGELOG.md`. Bleibt die Nummer gleich (z. B. reine Doku-Änderung), entsteht kein neues Release.

## So läuft eine neue Version

1. Claude lädt die Änderungen ins Repository hoch (mit neuer Nummer in `VERSION` und Eintrag in `CHANGELOG.md`).
2. Nach wenigen Minuten liegt unter **Releases** die fertige EXE – ohne .NET SDK auf deinem PC.
3. Code lokal aktualisieren (optional): in GitHub Desktop **Fetch origin → Pull origin**.

Schlägt ein Build fehl, ist der Lauf unter **Actions** rot markiert; das Protokoll kann Claude dort selbst lesen.

## Lokal bauen geht weiterhin

`build.bat` funktioniert unverändert (dafür wird das .NET 8 SDK benötigt).

## Hinweise

- Nicht auf zwei Rechnern gleichzeitig im Source-Ordner arbeiten (Synology synchronisiert auch den
  versteckten `.git`-Ordner).
- Ältere Versionen findest du in GitHub Desktop unter **History**; jede Version ist mit einem Tag
  (`v1.5.0`, `v1.6.0`, …) markiert.
