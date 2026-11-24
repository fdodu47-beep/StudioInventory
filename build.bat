@echo off
setlocal
cd /d "%~dp0"
set /p VER=<VERSION
set LOG=%~dp0build.log
title FU Studio Inventar %VER% - Build

echo ==================================================== > "%LOG%"
echo  FU Studio Inventar - Build-Protokoll >> "%LOG%"
echo  Version : %VER% >> "%LOG%"
echo  Datum   : %DATE% %TIME% >> "%LOG%"
echo  Ordner  : %~dp0 >> "%LOG%"
echo ==================================================== >> "%LOG%"

set SDKOK=0
where dotnet >nul 2>nul
if %ERRORLEVEL% equ 0 (
  for /f "tokens=1 delims=." %%v in ('dotnet --list-sdks 2^>nul') do (
    if %%v geq 8 set SDKOK=1
  )
)
if "%SDKOK%"=="0" (
  echo. >> "%LOG%"
  dotnet --info >> "%LOG%" 2>&1
  echo. >> "%LOG%"
  echo ERGEBNIS: Build fehlgeschlagen - kein .NET SDK ^(8 oder neuer^) installiert >> "%LOG%"
  echo.
  echo  Es ist kein .NET SDK 8 ^(oder neuer^) installiert - nur Laufzeitumgebungen.
  echo  Bitte das .NET 8 SDK installieren:
  echo  https://dotnet.microsoft.com/download/dotnet/8.0
  echo  ^(Abschnitt "SDK", Windows x64 Installer^)
  echo  Protokoll: %LOG%
  echo.
  pause
  exit /b 1
)

echo. >> "%LOG%"
echo --- dotnet --info --- >> "%LOG%"
dotnet --info >> "%LOG%" 2>&1
echo. >> "%LOG%"
echo --- dotnet publish --- >> "%LOG%"

echo.
echo  Baue FU Studio Inventar %VER% (Release, eigenstaendige EXE) ...
echo  Protokoll: %LOG%
echo.
if exist "publish\v%VER%\FUStudioInventar.exe" del /q "publish\v%VER%\FUStudioInventar.exe"
dotnet publish FUStudioInventar.csproj --configfile nuget.config -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -o "publish\v%VER%" ^
  "-flp:logfile=%LOG%;verbosity=normal;append;encoding=utf-8"
set RC=%ERRORLEVEL%
if not "%RC%"=="0" goto :failed
if not exist "publish\v%VER%\FUStudioInventar.exe" goto :failed
goto :ok

:failed
(
  echo. >> "%LOG%"
  echo ERGEBNIS: Build fehlgeschlagen ^(Exitcode %RC%^) >> "%LOG%"
  echo.
  echo  Build fehlgeschlagen. Bitte die Datei build.log schicken:
  echo  %LOG%
  echo  ^(Fehler NU1101/NU1301 = keine Verbindung zu nuget.org: Internet/Proxy/Firewall pruefen^)
  pause
  exit /b 1
)

:ok
echo. >> "%LOG%"
echo ERGEBNIS: Build erfolgreich - publish\v%VER%\FUStudioInventar.exe >> "%LOG%"
echo.
echo  Fertig: %~dp0publish\v%VER%\FUStudioInventar.exe
echo  Protokoll: %LOG%
echo.
start "" "%~dp0publish\v%VER%"
pause
