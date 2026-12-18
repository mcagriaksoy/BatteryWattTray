#requires -Version 5.1
<#
.SYNOPSIS
Builds the BatteryWattTray Inno Setup installer (dist\BatteryWattTray-Setup-<Version>.exe).

.DESCRIPTION
Requires bin\BatteryWattTray.exe (run .\build.ps1 first) and Inno Setup 6 (ISCC.exe).
ISCC is located via -Iscc, PATH, or the default Inno Setup 6 install folders.

.PARAMETER Version
Release version, for example 1.2.3 (a leading "v" and any -prerelease suffix are stripped).

.PARAMETER Iscc
Optional explicit path to ISCC.exe.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [string]$Iscc = ""
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$numeric = ($Version -replace '^v', '') -replace '-.*$', ''
if ($numeric -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version '$Version' is not valid; expected MAJOR.MINOR.PATCH (for example 1.2.3 or v1.2.3-beta.1)."
}

$exe = Join-Path $root "bin\BatteryWattTray.exe"
if (-not (Test-Path -LiteralPath $exe)) {
    throw "bin\BatteryWattTray.exe not found. Run .\build.ps1 first."
}

if (-not $Iscc) {
    $cmd = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
    if ($cmd) { $Iscc = $cmd.Source }
}
if (-not $Iscc) {
    $pf86 = [Environment]::GetFolderPath("ProgramFilesX86")
    $pf = [Environment]::GetFolderPath("ProgramFiles")
    $lad = [Environment]::GetFolderPath("LocalApplicationData")
    $candidates = @(
        (Join-Path $pf86 "Inno Setup 6\ISCC.exe"),
        (Join-Path $pf "Inno Setup 6\ISCC.exe"),
        (Join-Path $lad "Programs\Inno Setup 6\ISCC.exe")
    )
    foreach ($c in $candidates) {
        if ($c -and (Test-Path -LiteralPath $c)) { $Iscc = $c; break }
    }
}
if (-not $Iscc -or -not (Test-Path -LiteralPath $Iscc)) {
    throw "Inno Setup 6 (ISCC.exe) not found. Install it from https://jrsoftware.org/isdl.php or pass -Iscc <path>."
}

$iss = Join-Path $root "installer\BatteryWattTray.iss"
& $Iscc "/DAppVersion=$numeric" $iss
if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE" }

$out = Join-Path $root "dist\BatteryWattTray-Setup-$numeric.exe"
if (-not (Test-Path -LiteralPath $out)) { throw "Expected installer was not created: $out" }
Write-Host "Installer -> $out"
