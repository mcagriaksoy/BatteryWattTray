<p align="center">
  <img src="img/popup_discharge.png" width="340" alt="BatteryWattTray details popup">
</p>

<h1 align="center">BatteryWattTray</h1>

<p align="center">Lightweight Windows 10/11 floating battery widget &amp; live power monitor.</p>

<p align="center">
  <a href="https://github.com/mcagriaksoy/BatteryWattTray/actions/workflows/ci.yml"><img src="https://github.com/mcagriaksoy/BatteryWattTray/actions/workflows/ci.yml/badge.svg?branch=main" alt="CI"></a>
  <img src="https://img.shields.io/badge/license-GPL--3.0--or--later-2EA44F?style=flat-square" alt="License: GPL-3.0-or-later">
  <a href="https://www.buymeacoffee.com/mcagriaksoy"><img src="https://img.shields.io/badge/-buy_me_a%C2%A0coffee-gray?logo=buy-me-a-coffee" alt="Donate"></a>
</p>

BatteryWattTray draws the battery percentage **inside** a transparent, draggable battery icon (which can sit right over the taskbar). Hovering opens a dark details popup showing live wattage (W), voltage, current, remaining energy, battery health, cycle count, and a 15-minute power graph.

## Screenshots

| Live popup on desktop | Right-click menu |
|:---:|:---:|
| <img src="img/v18_popup.png" width="300" alt="Live popup above widget"> | <img src="img/settings.png" width="325" alt="Right-click context menu"> |

## Features

- **Battery percentage inside the icon** — Color-coded by charge level (green, yellow, orange, red) with a charging bolt indicator.
- **Live power metrics** — Wattage (updated ~every 2s), voltage, current, time remaining/to full, energy left (Wh), health percentage, and cycle count.
- **15-minute graph** — Plots recent power draw in Watts (falls back to `%` if the driver does not report power).
- **Customizable** — 4 widget sizes (`Tiny`, `Small`, `Medium`, `Large`), 3 interior transparency modes, English / Türkçe UI, and optional *Start with Windows*.
- **Zero dependencies** — Uses built-in Windows `.NET Framework 4.x` and PowerShell; no external runtime or SDK required.
- **Local only** — No network requests or telemetry. Preferences are saved in `%APPDATA%\BatteryWattTray\settings.ini`.

## Running

**Requirements:** Windows 10/11 (x64), PowerShell 5.1, .NET Framework 4.x (preinstalled on Windows).

1. Download a release from [Releases](https://github.com/mcagriaksoy/BatteryWattTray/releases), **or** clone the repo and run:
   ```powershell
   .\run.ps1
   ```
   `run.ps1` compiles `bin\BatteryWattTray.dll`, creates a `BatteryWattTray.lnk` shortcut, and loads the DLL in-memory via PowerShell (which avoids Smart App Control blocks on unsigned `.exe` files).
2. Drag the widget anywhere on screen (including over the taskbar).

> **Note:** Upgrading from the older `BatteryTrack` name automatically migrates `%APPDATA%\BatteryTrack\settings.ini` and the startup registry entry on first launch.

## Controls

| Action | Behavior |
|---|---|
| **Hover** | Opens the details popup; closes when the cursor leaves |
| **Click** / **Double-click popup** | Pins or unpins the popup |
| **Drag** | Moves the widget (position is saved automatically) |
| **Right-click** | Opens settings (Size, Transparency, Language, Start with Windows, Exit) |

## Building from source

Uses the built-in .NET Framework 4 `csc.exe` compiler (C# 5):

```powershell
.\build.ps1            # builds bin\BatteryWattTray.dll, .exe, app.ico, and shortcut
.\build.ps1 -Run       # builds and launches immediately
.\build.ps1 -Preview   # generates sample PNGs in bin\preview\
```

## Limitations

- Windows does not allow third-party apps to draw inside `explorer.exe`'s built-in tray battery icon, so BatteryWattTray uses a floating topmost widget instead.
- The widget automatically hides while a fullscreen app or Remote Desktop (`mstsc` / `msrdc`) is in the foreground.
- The 15-minute graph only records data while the app is running.

## Verification & Trust

- **Unsigned binaries:** Prebuilt `.exe` files are currently unsigned, so Windows SmartScreen may show a warning on first run.
- **Verifiable builds:** Every GitHub Release includes `SHA256SUMS.txt` and [GitHub Build Provenance attestations](https://github.com/mcagriaksoy/BatteryWattTray/attestations) proving the binaries were built directly from this repository.
- **Zero telemetry:** The app makes no network connections and runs entirely locally. If you prefer not to run prebuilt binaries, use `.\run.ps1` to compile directly from source on your own PC.

## License

Licensed under the [GNU General Public License v3.0 or later](LICENSE).
