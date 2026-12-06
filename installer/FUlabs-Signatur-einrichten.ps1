# FUlabs-Signatur einrichten (einmalig, auf EINEM Rechner, als Administrator)
#
# Erzeugt das Code-Signatur-Zertifikat „FUlabs“ direkt auf diesem Rechner, trägt es hier als vertrauenswürdig ein
# und legt den privaten Schlüssel nacheinander in die Zwischenablage, damit du ihn als GitHub-Secret einfügen kannst.
# Der Schlüssel wird danach von diesem Rechner entfernt – er liegt dann nur noch verschlüsselt bei GitHub.
# Auf weiteren Rechnern genügt FUlabs-Zertifikat-installieren.cmd (nutzt die hier erzeugte FUlabs-Codesigning.cer).

$ErrorActionPreference = 'Stop'
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host 'Bitte PowerShell als Administrator starten und das Skript erneut ausführen.' -ForegroundColor Yellow
    Read-Host 'Enter zum Beenden'
    exit 1
}

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$cerPath = Join-Path $here 'FUlabs-Codesigning.cer'
$pfxPath = Join-Path $env:TEMP ('fulabs-' + [guid]::NewGuid().ToString('N') + '.pfx')

Write-Host 'Zertifikat „FUlabs“ wird erzeugt …'
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=FUlabs, O=FUlabs, C=DE' `
    -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -KeyExportPolicy Exportable `
    -NotAfter (Get-Date).AddYears(10) -CertStoreLocation 'Cert:\CurrentUser\My'

$bytes = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$plain = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', 'A').Replace('/', 'B')
$secure = ConvertTo-SecureString $plain -AsPlainText -Force

Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $secure | Out-Null
Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null
Import-Certificate -FilePath $cerPath -CertStoreLocation 'Cert:\LocalMachine\Root' | Out-Null
Import-Certificate -FilePath $cerPath -CertStoreLocation 'Cert:\LocalMachine\TrustedPublisher' | Out-Null
Write-Host "Zertifikat auf diesem Rechner als vertrauenswürdig eingetragen (Fingerabdruck $($cert.Thumbprint))."

Start-Process 'https://github.com/fdodu47-beep/FUStudioInventar/settings/secrets/actions/new'
try {
    Set-Clipboard -Value ([Convert]::ToBase64String([IO.File]::ReadAllBytes($pfxPath)))
    Write-Host ''
    Write-Host '1) In GitHub: Name  FULABS_SIGN_PFX  – Wert mit Strg+V einfügen – „Add secret“.' -ForegroundColor Cyan
    Read-Host 'Danach Enter drücken'
    Set-Clipboard -Value $plain
    Write-Host '2) „New repository secret“: Name  FULABS_SIGN_PASSWORD  – Wert mit Strg+V einfügen – „Add secret“.' -ForegroundColor Cyan
    Read-Host 'Danach Enter drücken'
}
finally {
    Set-Clipboard -Value ' '
    Remove-Item $pfxPath -Force -ErrorAction SilentlyContinue
    Remove-Item ('Cert:\CurrentUser\My\' + $cert.Thumbprint) -DeleteKey -ErrorAction SilentlyContinue
    $plain = $null
}

Write-Host ''
Write-Host 'Fertig. Ab dem nächsten Build sind EXE und Setup mit „FUlabs“ signiert.' -ForegroundColor Green
Write-Host 'Auf weiteren Rechnern einmal FUlabs-Zertifikat-installieren.cmd als Administrator ausführen.'
Read-Host 'Enter zum Beenden'
