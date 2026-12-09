@echo off
chcp 65001 >nul
rem DoeKlong-Zertifikat als vertrauenswuerdigen Herausgeber eintragen (einmal je Rechner, als Administrator).
net session >/dev/null 2>&1
if errorlevel 1 (
  echo Bitte mit Rechtsklick "Als Administrator ausfuehren" starten.
  pause
  exit /b 1
)
certutil -addstore -f Root "%~dp0DoeKlong-Codesigning.cer" || goto fehler
certutil -addstore -f TrustedPublisher "%~dp0DoeKlong-Codesigning.cer" || goto fehler
echo.
echo Fertig: Programme von DoeKlong werden auf diesem Rechner als bestaetigter Herausgeber angezeigt.
pause
exit /b 0
:fehler
echo Das Zertifikat konnte nicht eingetragen werden.
pause
exit /b 1
