# Git & GitHub für FU Studio Inventar

Dieser Ordner („Quellcode“) ist die Arbeitskopie des Projekts. Er enthält **nur Programmcode** –
die Inventardaten (Datenbank, Bilder, Belege, Sicherungen) liegen getrennt in `FUStudioInventar-Daten`
und werden durch `.gitignore` zusätzlich ausgeschlossen.

## Einmalig einrichten (mit GitHub Desktop)

1. Kostenloses Konto auf https://github.com anlegen (falls noch nicht vorhanden).
2. **GitHub Desktop** installieren: https://desktop.github.com – beim ersten Start mit dem GitHub-Konto anmelden.
3. In GitHub Desktop: **File → Add local repository …** → diesen Ordner wählen
   (`SynologyDrive\Mucke\FUStudioInventar\Quellcode`).
   Es erscheint „This directory does not appear to be a Git repository“ → **create a repository** anklicken →
   Name `FUStudioInventar`, sonst alles lassen → **Create repository**.
4. Oben **Publish repository** → Häkchen bei **Keep this code private** lassen → **Publish repository**.
5. In claude.ai unter **Einstellungen → Konnektoren** GitHub verbinden und dem Claude-GitHub-App Zugriff
   auf das Repository `FUStudioInventar` geben. Danach kann Claude Änderungen direkt ins Repository schreiben.

## Automatischer Build & Releases (GitHub Actions)

Der Workflow `.github/workflows/build.yml` baut die EXE bei jedem Push auf `main`
(Download unter **Actions → Lauf → Artifacts**).

Steht in der Datei `VERSION` eine Nummer, für die es noch kein Release gibt, legt der Build automatisch den
Tag (z. B. `v1.6.0`) und das **Release** an – mit `FUStudioInventar_v1.6.0.exe`, `build.log` und den Änderungen
aus `CHANGELOG.md`. Bleibt die Nummer gleich (z. B. reine Doku-Änderung), entsteht kein neues Release.

## So läuft eine neue Version

1. Claude lädt die Änderungen ins Repository hoch (mit neuer Nummer in `VERSION` und Eintrag in `CHANGELOG.md`).
2. Nach wenigen Minuten liegt unter **Releases** die fertige EXE – ohne .NET SDK auf deinem PC.
3. Code lokal aktualisieren (optional): in GitHub Desktop **Fetch origin → Pull origin**.

Schlägt ein Build fehl, ist der Lauf unter **Actions** rot markiert; das Protokoll kann Claude dort selbst lesen.

## Lokal bauen geht weiterhin

`build.bat` funktioniert unverändert (dafür wird das .NET 8 SDK benötigt).

## Hinweise

- Nicht auf zwei Rechnern gleichzeitig im Quellcode-Ordner arbeiten (Synology synchronisiert auch den
  versteckten `.git`-Ordner).
- Ältere Versionen findest du in GitHub Desktop unter **History**; jede Version ist mit einem Tag
  (`v1.5.0`, `v1.6.0`, …) markiert.
