; Installer für StudioInventory (Inno Setup 6)
; Wird von GitHub Actions gebaut:  ISCC.exe /DMyAppVersion=1.2.3 installer\StudioInventory.iss
; - Beim Start fragt das Setup: für alle Benutzer (Programme, Administratorrechte) oder nur für mich
;   (%LOCALAPPDATA%\Programs, ohne Administratorrechte).
; - Die Daten legt das Programm je Benutzer im AppData-Ordner ab: %APPDATA%\StudioInventory
;   (Data, Ablageordner, Localization, Skins). Ein in den Einstellungen gewählter Datenordner
;   (z. B. Synology Drive) bleibt davon unberührt.
; - Deinstallation entfernt nur das Programm, nie die Daten.

#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif
#define MyAppName "StudioInventory"
#define MyAppExe "StudioInventory.exe"

[Setup]
AppId={{6B1F3C2A-4E7D-4B9A-9C2E-3A8D5F0E7C42}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=DoeKlong
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
; ab 1.40.0 neuer Programmname: immer in den Ordner mit dem neuen Namen installieren
UsePreviousAppDir=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\publish
OutputBaseFilename=StudioInventory_Setup_v{#MyAppVersion}
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExe}
UninstallDisplayName={#MyAppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
ShowLanguageDialog=auto
UsePreviousLanguage=no

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"

[CustomMessages]
de.DataInfo=Die Daten (Datenbank, Bilder, Ablageordner) legt StudioInventory für jeden Benutzer in dessen AppData-Ordner ab:%n%%APPDATA%%\StudioInventory%n%nEin anderer Datenordner, z. B. in Synology Drive, lässt sich in den Einstellungen wählen. Beim Deinstallieren bleiben die Daten erhalten.
en.DataInfo=StudioInventory stores its data (database, images, storage folders) for each user in that user's AppData folder:%n%%APPDATA%%\StudioInventory%n%nA different data folder, e.g. in Synology Drive, can be chosen in the settings. Uninstalling keeps the data.
fr.DataInfo=StudioInventory enregistre ses données (base de données, images, dossiers de stockage) pour chaque utilisateur dans son dossier AppData :%n%%APPDATA%%\StudioInventory%n%nUn autre dossier de données, p. ex. dans Synology Drive, peut être choisi dans les paramètres. La désinstallation conserve les données.
nl.DataInfo=StudioInventory slaat de gegevens (database, afbeeldingen, opslagmappen) per gebruiker op in diens AppData-map:%n%%APPDATA%%\StudioInventory%n%nEen andere gegevensmap, bijv. in Synology Drive, kies je in de instellingen. Bij het verwijderen blijven de gegevens behouden.

[InstallDelete]
; Programmordner und Verknüpfungen unter dem alten Namen (bis 1.39) entfernen – die Daten liegen woanders und bleiben
Type: filesandordirs; Name: "{autopf}\FU Studio Inventar"
Type: files; Name: "{autoprograms}\FU Studio Inventar.lnk"
Type: files; Name: "{autodesktop}\FU Studio Inventar.lnk"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\StudioInventory.exe"; DestDir: "{app}"; Flags: ignoreversion
#if FileExists(AddBackslash(SourcePath) + "DoeKlong-Codesigning.cer")
; Zertifikat und Skript, um DoeKlong einmal je Rechner als bestätigten Herausgeber einzutragen
Source: "DoeKlong-Codesigning.cer"; DestDir: "{app}"; Flags: ignoreversion
Source: "DoeKlong-Zertifikat-installieren.cmd"; DestDir: "{app}"; Flags: ignoreversion
#endif

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent runasoriginaluser
; nach einem stillen Update aus dem Programm heraus: wieder starten
Filename: "{app}\{#MyAppExe}"; Flags: nowait runasoriginaluser; Check: WizardSilent

[Code]
procedure CurPageChanged(CurPageID: Integer);
begin
  { Hinweis zum Datenordner auf der letzten Seite }
  if CurPageID = wpFinished then
  begin
    WizardForm.FinishedLabel.Caption := WizardForm.FinishedLabel.Caption + #13#10#13#10 + ExpandConstant('{cm:DataInfo}');
    WizardForm.FinishedLabel.AdjustHeight;
  end;
end;
