; Installer für FU Studio Inventar (Inno Setup 6)
; Wird von GitHub Actions gebaut:  ISCC.exe /DMyAppVersion=1.2.3 installer\FUStudioInventar.iss
; - Beim Start fragt das Setup: für alle Benutzer (Programme, Administratorrechte) oder nur für mich
;   (%LOCALAPPDATA%\Programs, ohne Administratorrechte).
; - Die Daten legt das Programm je Benutzer im AppData-Ordner ab: %APPDATA%\FUStudioInventar
;   (Data, Ablageordner, Localization, Skins). Ein in den Einstellungen gewählter Datenordner
;   (z. B. Synology Drive) bleibt davon unberührt.
; - Deinstallation entfernt nur das Programm, nie die Daten.

#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif
#define MyAppName "FU Studio Inventar"
#define MyAppExe "FUStudioInventar.exe"

[Setup]
AppId={{6B1F3C2A-4E7D-4B9A-9C2E-3A8D5F0E7C42}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=FU Studio Inventar
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\publish
OutputBaseFilename=FUStudioInventar_Setup_v{#MyAppVersion}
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
de.DataInfo=Die Daten (Datenbank, Bilder, Ablageordner) legt FU Studio Inventar für jeden Benutzer in dessen AppData-Ordner ab:%n%%APPDATA%%\FUStudioInventar%n%nEin anderer Datenordner, z. B. in Synology Drive, lässt sich in den Einstellungen wählen. Beim Deinstallieren bleiben die Daten erhalten.
en.DataInfo=FU Studio Inventar stores its data (database, images, storage folders) for each user in that user's AppData folder:%n%%APPDATA%%\FUStudioInventar%n%nA different data folder, e.g. in Synology Drive, can be chosen in the settings. Uninstalling keeps the data.
fr.DataInfo=FU Studio Inventar enregistre ses données (base de données, images, dossiers de stockage) pour chaque utilisateur dans son dossier AppData :%n%%APPDATA%%\FUStudioInventar%n%nUn autre dossier de données, p. ex. dans Synology Drive, peut être choisi dans les paramètres. La désinstallation conserve les données.
nl.DataInfo=FU Studio Inventar slaat de gegevens (database, afbeeldingen, opslagmappen) per gebruiker op in diens AppData-map:%n%%APPDATA%%\FUStudioInventar%n%nEen andere gegevensmap, bijv. in Synology Drive, kies je in de instellingen. Bij het verwijderen blijven de gegevens behouden.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\FUStudioInventar.exe"; DestDir: "{app}"; Flags: ignoreversion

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
