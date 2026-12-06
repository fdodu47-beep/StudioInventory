@echo off
rem Startet FUlabs-Signatur-einrichten.ps1 als Administrator (einmalig, auf einem Rechner).
powershell -NoProfile -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0FUlabs-Signatur-einrichten.ps1\"'"
