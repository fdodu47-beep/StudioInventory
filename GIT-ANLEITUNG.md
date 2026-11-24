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

## Automatischer Build (GitHub Actions)

Die Workflow-Datei liegt vorerst als `github-workflow-build.yml` im Hauptordner (Ordner, die mit einem Punkt
beginnen, konnten nicht direkt angelegt werden). Sobald das Repository mit Claude verbunden ist, verschiebt Claude
sie nach `.github/workflows/build.yml` – damit ist der automatische Build aktiv. Alternativ selbst: auf GitHub im
Repository **Actions → set up a workflow yourself**, Inhalt der Datei einfügen, als `build.yml` speichern.

## Danach: so läuft eine neue Version

1. Claude legt die Änderungen im Repository ab (Commit + Tag, z. B. `v1.6.0`).
2. GitHub baut automatisch (Reiter **Actions**). Nach ein paar Minuten liegt unter **Releases** die fertige
   `FUStudioInventar_v1.6.0.exe` samt `build.log` zum Download – ohne .NET SDK auf deinem PC.
3. Wer den Code lokal haben möchte: in GitHub Desktop **Fetch origin → Pull origin**.

Schlägt ein Build fehl, ist der Lauf unter **Actions** rot markiert; das Protokoll kann Claude dort selbst lesen.

## Lokal bauen geht weiterhin

`build.bat` funktioniert unverändert (dafür wird das .NET 8 SDK benötigt).

## Hinweise

- Nicht auf zwei Rechnern gleichzeitig im Quellcode-Ordner arbeiten (Synology synchronisiert auch den
  versteckten `.git`-Ordner).
- Ältere Versionen findest du in GitHub Desktop unter **History**; jede Version ist mit einem Tag
  (`v1.5.0`, `v1.6.0`, …) markiert.
