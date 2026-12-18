#requires -Version 5.1
<#
.SYNOPSIS
Signs one or more BatteryWattTray binaries with an Authenticode certificate (SHA-256 + timestamp).

.DESCRIPTION
Used by .github/workflows/release.yml when the optional signing secrets are configured,
and usable locally with a PFX code-signing certificate.

The certificate is imported into Cert:\CurrentUser\My, used with Set-AuthenticodeSignature
(SHA-256 + RFC 3161 timestamp server), then removed from the store. Every signature is
verified with Get-AuthenticodeSignature (Status must be Valid).

.PARAMETER Path
One or more files to sign (for example bin\BatteryWattTray.exe and the installer).

.PARAMETER PfxPath
Path to a .pfx / .p12 file containing the code-signing certificate and private key.

.PARAMETER PfxPassword
Password of the PFX file.

.PARAMETER TimestampUrl
RFC 3161 timestamp server. Default: http://timestamp.digicert.com

.EXAMPLE
.\scripts\sign.ps1 -Path .\bin\BatteryWattTray.exe -PfxPath C:\secure\codesign.pfx -PfxPassword (Read-Host -AsSecureString | ConvertFrom-SecureString -AsPlainText)
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]]$Path,

    [Parameter(Mandatory = $true)]
    [string]$PfxPath,

    [Parameter(Mandatory = $true)]
    [string]$PfxPassword,

    [string]$TimestampUrl = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $PfxPath)) { throw "PFX file not found: $PfxPath" }
$files = @()
foreach ($p in $Path) {
    if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { throw "File to sign not found: $p" }
    $files += (Resolve-Path -LiteralPath $p).Path
}

$secure = ConvertTo-SecureString -String $PfxPassword -AsPlainText -Force
$cert = Import-PfxCertificate -FilePath (Resolve-Path -LiteralPath $PfxPath).Path -CertStoreLocation "Cert:\CurrentUser\My" -Password $secure
if (-not $cert) { throw "Could not import certificate from $PfxPath" }

try {
    foreach ($file in $files) {
        Write-Host "Signing: $file"
        $result = Set-AuthenticodeSignature -FilePath $file -Certificate $cert -HashAlgorithm SHA256 -TimestampServer $TimestampUrl
        if ($result.Status -ne "Valid") {
            throw "Signing failed for $file : $($result.Status) - $($result.StatusMessage)"
        }
        $check = Get-AuthenticodeSignature -FilePath $file
        if ($check.Status -ne "Valid") {
            throw "Signature verification failed for $file : $($check.Status) - $($check.StatusMessage)"
        }
        Write-Host "  OK - signer: $($check.SignerCertificate.Subject)"
        Write-Host "       thumbprint: $($check.SignerCertificate.Thumbprint)"
    }
}
finally {
    # Always remove the imported private key from the certificate store.
    try { Remove-Item -LiteralPath "Cert:\CurrentUser\My\$($cert.Thumbprint)" -Force -ErrorAction SilentlyContinue } catch { }
}
