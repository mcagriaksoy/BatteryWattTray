# BatteryWattTray - Windows 11 system tray power monitor
# Copyright (C) 2026 Mehmet C. Aksoy
# SPDX-License-Identifier: GPL-3.0-or-later

param([switch]$Run, [switch]$Preview, [switch]$Quiet, [switch]$NoExe, [string]$Version = "0.1.0")
# Builds BatteryWattTray with the C# compiler that ships with .NET Framework 4.x (no SDK needed).
#   bin\BatteryWattTray.dll -> loaded by run.ps1 (works even when Smart App Control blocks unsigned .exe)
#   bin\BatteryWattTray.exe -> classic executable for machines without Smart App Control
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
function Say([string]$msg) { if (-not $Quiet) { Write-Host $msg } }

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "csc.exe bulunamadi (Windows .NET Framework 4 gerekli)." }

$outDir = Join-Path $root "bin"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$dll = Join-Path $outDir "BatteryWattTray.dll"
$exe = Join-Path $outDir "BatteryWattTray.exe"
$ico = Join-Path $outDir "app.ico"
$manifest = Join-Path $root "app.manifest"
$sources = @(Get-ChildItem (Join-Path $root "src") -Filter "*.cs" | ForEach-Object { $_.FullName })
$verParts = ($Version -replace '[^0-9.]', '').Split('.') | Where-Object { $_ -ne '' }
$v4 = "{0}.{1}.{2}.0" -f ($verParts + @('0','0','0'))[0..2]
$verFile = Join-Path $outDir "VersionInfo.cs"
@"
using System.Reflection;
[assembly: AssemblyVersion("$v4")]
[assembly: AssemblyFileVersion("$v4")]
"@ | Set-Content -Path $verFile -Encoding UTF8
$sources += $verFile
$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Drawing.dll",
    "System.Windows.Forms.dll",
    "System.Management.dll",
    "System.Xml.dll"
) | ForEach-Object { "/r:" + $_ }

# 1) library build
& $csc /nologo /target:library /platform:anycpu /optimize+ /utf8output "/out:$dll" @refs @sources
if ($LASTEXITCODE -ne 0) { throw "Derleme basarisiz (csc exit $LASTEXITCODE)" }

# 2) icon (generated from the same battery renderer)
try {
    $asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
    $iw = $asm.GetType("BatteryWattTray.IconWriter")
    $iw.GetMethod("WriteIco").Invoke($null, [object[]]@([string]$ico)) | Out-Null
} catch { Say "Uyari: ikon olusturulamadi: $($_.Exception.Message)" }

# 3) classic exe
if (-not $NoExe) {
    $iconArg = @()
    if (Test-Path $ico) { $iconArg = @("/win32icon:$ico") }
    & $csc /nologo /target:winexe /platform:anycpu /optimize+ /utf8output "/out:$exe" "/win32manifest:$manifest" @iconArg @refs @sources
    if ($LASTEXITCODE -ne 0) { Say "Uyari: exe derlenemedi" }
}

# 4) shortcut -> powershell.exe -File run.ps1
try {
    $lnk = Join-Path $root "BatteryWattTray.lnk"
    $ws = New-Object -ComObject WScript.Shell
    $sc = $ws.CreateShortcut($lnk)
    $sc.TargetPath = Join-Path $env:SystemRoot "System32\WindowsPowerShell\v1.0\powershell.exe"
    $sc.Arguments = "-NoProfile -STA -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$(Join-Path $root 'run.ps1')`""
    $sc.WorkingDirectory = $root
    $sc.WindowStyle = 7
    $sc.Description = "BatteryWattTray - Windows 11 system tray power monitor"
    if (Test-Path $ico) { $sc.IconLocation = $ico }
    $sc.Save()
} catch { Say "Uyari: kisayol olusturulamadi: $($_.Exception.Message)" }

Say "OK -> $dll"

if ($Preview) {
    $dir = Join-Path $outDir "preview"
    $asm.GetType("BatteryWattTray.Preview").GetMethod("Run").Invoke($null, [object[]]@([string]$dir)) | Out-Null
    Say "Preview -> $dir"
}
if ($Run) {
    Start-Process (Join-Path $env:SystemRoot "System32\WindowsPowerShell\v1.0\powershell.exe") -WindowStyle Hidden `
        -ArgumentList @("-NoProfile", "-STA", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-File", (Join-Path $root "run.ps1"))
}
