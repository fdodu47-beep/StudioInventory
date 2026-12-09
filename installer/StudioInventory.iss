; Installer für StudioInventory (Inno Setup 6)
; Wird von GitHub Actions gebaut:  ISCC.exe /DMyAppVersion=1.2.3 installer\StudioInventory.iss
; - Beim Start fragt das Setup: für alle Benutzer (Programme, Administratorrechte) oder nur für mich
;   (%LOCALAPPDATA%\Programs, ohne Administratorrechte).
; - Die Daten legt das Programm je Benutzer im AppData-Ordner ab: %APPDATA%\StudioInventory
;   (Data, Ablageordner, Localization, Skins). Ein in den Einstellungen gewählter Datenordner
;   (z. B. Synology Drive) bleibt davon unberührt.
; - Setup (ab 1.40.2): installiert Localization (Sprach- und Hilfedateien) in den Programmordner und legt die
;   Demo-Daten im Anwendungsordner an, sofern dort noch keine Daten liegen.
; - Deinstallation (ab 1.40.2): entfernt das Programm und fragt, ob auch die Anwendungsdaten in AppData
;   (%LOCALAPPDATA%\StudioInventory und %APPDATA%\StudioInventory) gelöscht werden sollen – Standard ist „Nein“.
;   Liegt dort eine Inventar-Datenbank, folgt eine zweite, deutliche Rückfrage. Ein in den Einstellungen
;   gewählter Datenordner außerhalb von AppData (z. B. der Projektordner in Synology Drive) wird nie gelöscht.
;   Bei einer stillen Deinstallation bleibt alles erhalten.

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
de.DataInfo=Die Daten (Datenbank, Bilder, Ablageordner) legt StudioInventory für jeden Benutzer in dessen AppData-Ordner ab:%n%%APPDATA%%\StudioInventory%n%nEin anderer Datenordner, z. B. in Synology Drive, lässt sich in den Einstellungen wählen. Beim Deinstallieren fragt StudioInventory, ob diese Daten gelöscht werden sollen; ein anderer Datenordner bleibt immer erhalten.
en.DataInfo=StudioInventory stores its data (database, images, storage folders) for each user in that user's AppData folder:%n%%APPDATA%%\StudioInventory%n%nA different data folder, e.g. in Synology Drive, can be chosen in the settings. When uninstalling, StudioInventory asks whether this data should be deleted; a different data folder is always kept.
fr.DataInfo=StudioInventory enregistre ses données (base de données, images, dossiers de stockage) pour chaque utilisateur dans son dossier AppData :%n%%APPDATA%%\StudioInventory%n%nUn autre dossier de données, p. ex. dans Synology Drive, peut être choisi dans les paramètres. Lors de la désinstallation, StudioInventory demande s'il faut supprimer ces données ; un autre dossier de données est toujours conservé.
nl.DataInfo=StudioInventory slaat de gegevens (database, afbeeldingen, opslagmappen) per gebruiker op in diens AppData-map:%n%%APPDATA%%\StudioInventory%n%nEen andere gegevensmap, bijv. in Synology Drive, kies je in de instellingen. Bij het verwijderen vraagt StudioInventory of deze gegevens moeten worden verwijderd; een andere gegevensmap blijft altijd bewaard.
de.UninstDeleteData=Sollen auch die Anwendungsdaten von StudioInventory für diesen Benutzer gelöscht werden?%n%nDabei würden diese Ordner gelöscht:%n%1%n%nSie enthalten Einstellungen, Sprache, Skins, Zwischenspeicher und gegebenenfalls Daten. Mit „Nein“ bleiben sie erhalten, z. B. für eine spätere Neuinstallation.
en.UninstDeleteData=Should StudioInventory's application data for this user be deleted as well?%n%nThese folders would be deleted:%n%1%n%nThey contain settings, language, skins, cache and possibly data. Choose "No" to keep them, e.g. for a later reinstall.
fr.UninstDeleteData=Faut-il aussi supprimer les données d'application de StudioInventory pour cet utilisateur ?%n%nLes dossiers suivants seraient supprimés :%n%1%n%nIls contiennent les paramètres, la langue, les skins, le cache et éventuellement des données. Choisis « Non » pour les conserver, p. ex. pour une réinstallation ultérieure.
nl.UninstDeleteData=Moeten ook de toepassingsgegevens van StudioInventory voor deze gebruiker worden verwijderd?%n%nDeze mappen zouden worden verwijderd:%n%1%n%nZe bevatten instellingen, taal, skins, cache en eventueel gegevens. Kies ‘Nee’ om ze te bewaren, bijv. voor een latere herinstallatie.
de.UninstKeepExternal=Der in den Einstellungen gewählte Datenordner bleibt in jedem Fall erhalten:%n%1
en.UninstKeepExternal=The data folder chosen in the settings is always kept:%n%1
fr.UninstKeepExternal=Le dossier de données choisi dans les paramètres est toujours conservé :%n%1
nl.UninstKeepExternal=De in de instellingen gekozen gegevensmap blijft in elk geval bewaard:%n%1
de.UninstConfirmDb=Achtung: In diesen Ordnern liegt ein Inventar (Datenbank mit Geräten und Software, Bilder, Belege, abgelegte Dateien, Sicherungen).%n%n%1%n%nWirklich alles unwiderruflich löschen? Mit „Nein“ bleiben alle Daten erhalten.
en.UninstConfirmDb=Warning: these folders contain an inventory (database with devices and software, images, receipts, stored files, backups).%n%n%1%n%nReally delete everything permanently? Choose "No" to keep all data.
fr.UninstConfirmDb=Attention : ces dossiers contiennent un inventaire (base de données des appareils et logiciels, images, justificatifs, fichiers stockés, sauvegardes).%n%n%1%n%nVraiment tout supprimer définitivement ? Choisis « Non » pour conserver toutes les données.
nl.UninstConfirmDb=Let op: in deze mappen staat een inventaris (database met apparaten en software, afbeeldingen, bewijsstukken, opgeslagen bestanden, back-ups).%n%n%1%n%nEcht alles definitief verwijderen? Kies ‘Nee’ om alle gegevens te bewaren.
de.UninstNotAllDeleted=Einige Dateien ließen sich nicht löschen (vielleicht noch geöffnet). Bitte diese Ordner von Hand entfernen:%n%1
en.UninstNotAllDeleted=Some files could not be deleted (they may still be open). Please remove these folders manually:%n%1
fr.UninstNotAllDeleted=Certains fichiers n'ont pas pu être supprimés (peut-être encore ouverts). Supprime ces dossiers manuellement :%n%1
nl.UninstNotAllDeleted=Sommige bestanden konden niet worden verwijderd (misschien nog geopend). Verwijder deze mappen handmatig:%n%1

[InstallDelete]
; Programmordner und Verknüpfungen unter dem alten Namen (bis 1.39) entfernen – die Daten liegen woanders und bleiben
Type: filesandordirs; Name: "{autopf}\FU Studio Inventar"
Type: files; Name: "{autoprograms}\FU Studio Inventar.lnk"
Type: files; Name: "{autodesktop}\FU Studio Inventar.lnk"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\StudioInventory.exe"; DestDir: "{app}"; Flags: ignoreversion
; ab 1.40.2: Sprach- und Hilfedateien im Programmordner (eigene Dateien im Nutzerverzeichnis haben Vorrang)
Source: "..\Localization\*.txt"; DestDir: "{app}\Localization"; Flags: ignoreversion
Source: "..\Help\de.md"; DestDir: "{app}\Localization"; DestName: "help-de.md"; Flags: ignoreversion
Source: "..\Help\en.md"; DestDir: "{app}\Localization"; DestName: "help-en.md"; Flags: ignoreversion
Source: "..\Help\fr.md"; DestDir: "{app}\Localization"; DestName: "help-fr.md"; Flags: ignoreversion
Source: "..\Help\nl.md"; DestDir: "{app}\Localization"; DestName: "help-nl.md"; Flags: ignoreversion
#if FileExists(AddBackslash(SourcePath) + "DoeKlong-Codesigning.cer")
; Zertifikat und Skript, um DoeKlong einmal je Rechner als bestätigten Herausgeber einzutragen
Source: "DoeKlong-Codesigning.cer"; DestDir: "{app}"; Flags: ignoreversion
Source: "DoeKlong-Zertifikat-installieren.cmd"; DestDir: "{app}"; Flags: ignoreversion
#endif

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[UninstallDelete]
; Localization gehört zum Programm und wird mit ihm entfernt (auch vom Programm dort angelegte Dateien)
Type: filesandordirs; Name: "{app}\Localization"

[Run]
; ab 1.40.2: Demo-Daten im Anwendungsordner (%APPDATA%\StudioInventory\Data) anlegen – nur wenn dort noch keine
; Daten liegen und kein eigener Datenordner gewählt ist; bei einem Update bleibt alles unverändert
Filename: "{app}\{#MyAppExe}"; Parameters: "--demo-daten"; Flags: runhidden waituntilterminated runasoriginaluser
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

{ ---------- Deinstallation: Anwendungsdaten auf Wunsch löschen (ab 1.40.2) ---------- }

{ Liegt Child im Ordner Parent (oder ist es derselbe Ordner)? }
function IsInside(Child, Parent: String): Boolean;
begin
  Result := (Parent <> '') and (Child <> '') and
    (Pos(Lowercase(AddBackslash(Parent)), Lowercase(AddBackslash(Child))) = 1);
end;

{ Datenordner, der in den Einstellungen gewählt wurde (datenordner.txt), oder '' }
function ConfiguredDataDir(SettingsDir: String): String;
var
  Lines: TArrayOfString;
  V: String;
begin
  Result := '';
  if not LoadStringsFromFile(AddBackslash(SettingsDir) + 'datenordner.txt', Lines) then exit;
  if GetArrayLength(Lines) = 0 then exit;
  V := Trim(Lines[0]);
  { Byte-Order-Mark entfernen (UTF-8 mit BOM) }
  if (Length(V) > 0) and (Ord(V[1]) = $FEFF) then V := Trim(Copy(V, 2, Length(V)));
  if Copy(V, 1, 3) = #$EF#$BB#$BF then V := Trim(Copy(V, 4, Length(V)));
  Result := RemoveBackslashUnlessRoot(V);
end;

{ Enthält der Ordner (auch in Unterordnern) eine Inventar-Datenbank? }
function ContainsInventory(Dir: String; Depth: Integer): Boolean;
var
  F: TFindRec;
  More: Boolean;
begin
  Result := FileExists(AddBackslash(Dir) + 'inventar.db');
  if Result or (Depth <= 0) then exit;
  if FindFirst(AddBackslash(Dir) + '*', F) then
  begin
    More := True;
    while More and not Result do
    begin
      if ((F.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0) and (F.Name <> '.') and (F.Name <> '..') then
        Result := ContainsInventory(AddBackslash(Dir) + F.Name, Depth - 1);
      More := FindNext(F);
    end;
    FindClose(F);
  end;
end;

procedure AddIfExists(var Dirs: TArrayOfString; Dir: String);
var
  N: Integer;
begin
  if not DirExists(Dir) then exit;
  N := GetArrayLength(Dirs);
  SetArrayLength(Dirs, N + 1);
  Dirs[N] := Dir;
end;

procedure AskDeleteAppData;
var
  Dirs: TArrayOfString;
  I: Integer;
  List, Configured, Msg, Left: String;
  IsExternal, HasDb: Boolean;
begin
  { Einstellungen/Zwischenspeicher (Local) und Projektordner (Roaming), auch unter dem alten Namen bis 1.39 }
  AddIfExists(Dirs, ExpandConstant('{localappdata}\StudioInventory'));
  AddIfExists(Dirs, ExpandConstant('{localappdata}\FUStudioInventar'));
  AddIfExists(Dirs, ExpandConstant('{userappdata}\StudioInventory'));
  AddIfExists(Dirs, ExpandConstant('{userappdata}\FUStudioInventar'));
  if GetArrayLength(Dirs) = 0 then exit;

  Configured := ConfiguredDataDir(ExpandConstant('{localappdata}\StudioInventory'));
  if Configured = '' then
    Configured := ConfiguredDataDir(ExpandConstant('{localappdata}\FUStudioInventar'));

  { Liegt der gewählte Datenordner außerhalb von AppData (z. B. Synology Drive), bleibt er unberührt.
    Liegt er innerhalb, wird er mit gelöscht – dann greift die zweite Rückfrage. }
  IsExternal := Configured <> '';
  List := '';
  HasDb := False;
  for I := 0 to GetArrayLength(Dirs) - 1 do
  begin
    List := List + #13#10 + Dirs[I];
    if IsExternal and IsInside(Configured, Dirs[I]) then IsExternal := False;
    if not HasDb then HasDb := ContainsInventory(Dirs[I], 3);
  end;
  List := Trim(List);

  Msg := FmtMessage(CustomMessage('UninstDeleteData'), [List]);
  if IsExternal then
    Msg := Msg + #13#10#13#10 + FmtMessage(CustomMessage('UninstKeepExternal'), [Configured]);
  if MsgBox(Msg, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES then exit;

  { Liegt ein Inventar darin: zweite, deutliche Rückfrage (Standard „Nein“) }
  if HasDb then
    if MsgBox(FmtMessage(CustomMessage('UninstConfirmDb'), [List]), mbError, MB_YESNO or MB_DEFBUTTON2) <> IDYES then exit;

  Left := '';
  for I := 0 to GetArrayLength(Dirs) - 1 do
  begin
    { Sicherheitsnetz: nie einen Ordner außerhalb von AppData löschen }
    if IsInside(Dirs[I], ExpandConstant('{localappdata}')) or IsInside(Dirs[I], ExpandConstant('{userappdata}')) then
    begin
      DelTree(Dirs[I], True, True, True);
      if DirExists(Dirs[I]) then Left := Left + #13#10 + Dirs[I];
    end;
  end;
  if Left <> '' then
    MsgBox(FmtMessage(CustomMessage('UninstNotAllDeleted'), [Trim(Left)]), mbInformation, MB_OK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  { erst nach dem Entfernen des Programms fragen; stille Deinstallation lässt die Daten immer stehen }
  if (CurUninstallStep = usPostUninstall) and not UninstallSilent then
    AskDeleteAppData;
end;
