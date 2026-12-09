# Erzeugt einmalig das Code-Signatur-Zertifikat „DoeKlong“ (selbst ausgestellt, 10 Jahre gültig).
# Aufruf in PowerShell aus diesem Ordner:  powershell -ExecutionPolicy Bypass -File .\DoeKlong-Zertifikat-erstellen.ps1
#
# Ergebnis in diesem Ordner:
#   DoeKlong-Codesigning.cer        öffentlicher Teil – kommt ins Repository (wird mit dem Setup ausgeliefert)
#   DoeKlong-Codesigning.pfx        privater Schlüssel – NICHT ins Repository, sicher aufbewahren
#   DoeKlong-Codesigning.pfx.txt    der PFX als Base64 für das GitHub-Secret – danach löschen
#
# Danach im GitHub-Repository unter Settings → Secrets and variables → Actions anlegen:
#   DOEKLONG_SIGN_PFX       = Inhalt von DoeKlong-Codesigning.pfx.txt
#   DOEKLONG_SIGN_PASSWORD  = das hier vergebene Passwort
# Die alten Secrets für das bisherige Zertifikat können gelöscht werden.

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot

$pw = Read-Host -AsSecureString 'Passwort für den privaten Schlüssel (PFX)'
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=DoeKlong' -FriendlyName 'DoeKlong Code Signing' `
    -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -KeyExportPolicy Exportable `
    -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddYears(10)

$pfx = Join-Path $here 'DoeKlong-Codesigning.pfx'
$cer = Join-Path $here 'DoeKlong-Codesigning.cer'
Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $pw | Out-Null
Export-Certificate -Cert $cert -FilePath $cer | Out-Null
[IO.File]::WriteAllText("$pfx.txt", [Convert]::ToBase64String([IO.File]::ReadAllBytes($pfx)))

# Schlüssel nur in der PFX-Datei behalten
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"

Write-Host ''
Write-Host "Fertig. Fingerabdruck: $($cert.Thumbprint)"
Write-Host "1. DoeKlong-Codesigning.cer mit GitHub Desktop committen (liegt in installer\)."
Write-Host "2. Secrets DOEKLONG_SIGN_PFX (Inhalt von DoeKlong-Codesigning.pfx.txt) und DOEKLONG_SIGN_PASSWORD anlegen."
Write-Host "3. DoeKlong-Codesigning.pfx.txt löschen, DoeKlong-Codesigning.pfx sicher aufbewahren."
