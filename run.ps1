# BatteryWattTray - Windows 11 system tray power monitor
# Copyright (C) 2026 Mehmet C. Aksoy
# SPDX-License-Identifier: GPL-3.0-or-later

# BatteryWattTray launcher.
# Loads the compiled library in-memory instead of starting an .exe, so it also runs on PCs where
# Smart App Control blocks unsigned executables. Rebuilds automatically when src\*.cs is newer.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dll = Join-Path $root "bin\BatteryWattTray.dll"
$srcDir = Join-Path $root "src"

$needBuild = -not (Test-Path $dll)
if (-not $needBuild) {
    $dllTime = (Get-Item $dll).LastWriteTimeUtc
    $newer = Get-ChildItem $srcDir -Filter *.cs | Where-Object { $_.LastWriteTimeUtc -gt $dllTime } | Select-Object -First 1
    if ($newer) { $needBuild = $true }
}
if ($needBuild) { & (Join-Path $root "build.ps1") -Quiet -NoExe | Out-Null }

$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
$program = $asm.GetType("BatteryWattTray.Program")
$flags = [System.Reflection.BindingFlags]"Static,Public"
$program.GetField("LauncherScript").SetValue($null, (Join-Path $root "run.ps1"))
$program.GetMethod("Main", $flags).Invoke($null, [object[]]@(,[string[]]@())) | Out-Null
