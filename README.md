<p align="center">
  <img src="img/popup_discharge.png" width="340" alt="BatteryWattTray details popup — GNOME/Adwaita dark theme">
</p>

<h1 align="center">BatteryWattTray</h1>

<p align="center"><b>Windows 11 system tray power monitor</b></p>

<p align="center">
  <a href="https://github.com/mcagriaksoy/BatteryWattTray">github.com/mcagriaksoy/BatteryWattTray</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?style=flat-square" alt="Platform: Windows 10 / 11">
  <img src="https://img.shields.io/badge/runtime-.NET%20Framework%204.x-512BD4?style=flat-square" alt="Runtime: .NET Framework 4.x">
  <img src="https://img.shields.io/badge/dependencies-none-34C759?style=flat-square" alt="Dependencies: none">
  <img src="https://img.shields.io/badge/license-GPL--3.0--or--later-2EA44F?style=flat-square" alt="License: GPL-3.0-or-later">
  <img src="https://img.shields.io/badge/UI-English%20%7C%20T%C3%BCrk%C3%A7e-FF9F0A?style=flat-square" alt="UI: English / Türkçe">
</p>

<p align="center">
  <a href="https://github.com/mcagriaksoy/BatteryWattTray/actions/workflows/ci.yml"><img src="https://github.com/mcagriaksoy/BatteryWattTray/actions/workflows/ci.yml/badge.svg?branch=main" alt="CI status"></a>
  <a href="https://github.com/mcagriaksoy/BatteryWattTray/actions/workflows/release.yml"><img src="https://github.com/mcagriaksoy/BatteryWattTray/actions/workflows/release.yml/badge.svg" alt="Release workflow"></a>
</p>

**BatteryWattTray** is a lightweight battery and power monitor for Windows 11. It draws the battery percentage **inside** an iPhone-style battery icon; hover over the icon and a GNOME/Adwaita dark popup opens with **live power (W)**, voltage, current, time remaining, energy left, battery health and a **15-minute power graph**.

The widget is a fully transparent desktop layer: only the battery itself is visible, and it can be dragged anywhere you like (even over the taskbar). Size, transparency, language and position are remembered; no installer, SDK or third-party dependency is required.

## Highlights

- **Percentage inside the battery icon** — iPhone-style rounded battery; the percentage sits inside the cell and, while charging, a lightning bolt appears inside on the right. Colors follow the charge level: green (>40%), yellow (21–40%), orange (11–20%), red (≤10%); green while charging.
- **Real-time power** — wattage refreshed roughly every 2 seconds, plus voltage, current and a status pill.
- **Rich details popup** — GNOME/Adwaita dark style: rounded panel, tinted tiles, pill-shaped status badge, ClearType text.
- **Battery health** — health percentage relative to design capacity and charge cycle count.
- **Last 15 minutes graph** — power history; automatically falls back to a battery percentage graph when the driver reports no power.
- **Personalization** — 4 widget sizes, 3 transparency modes, 2 UI languages; everything applies instantly and is remembered.
- **Stays in place** — a periodic z-order refresh keeps it above other windows; it automatically hides while Remote Desktop (`mstsc` / `msrdc`) is in the foreground.
- **No installation** — no SDK, runtime or dependencies; runs on the PowerShell and .NET Framework 4.x that ship with Windows. Includes a launcher that works even with Smart App Control enabled.
- **Free software** — licensed under the GNU General Public License v3.0 or later; no telemetry, no network access.

## Screenshots

| Live popup on the desktop | Right-click menu and Transparency submenu |
|:---:|:---:|
| <img src="img/v18_popup.png" width="300" alt="Live popup on the desktop above the widget sitting over the taskbar"> | <img src="img/settings.png" width="325" alt="Widget right-click menu with the Transparency submenu open"> |
| The popup opens just above the widget; the widget can sit over the taskbar. | Size, transparency, language and startup settings in one menu. |

## Running

After cloning, run **`run.ps1`** once: it compiles the library (`bin\BatteryWattTray.dll`) and creates the **`BatteryWattTray.lnk`** shortcut, which you can double-click from then on. To build the library and the standalone `BatteryWattTray.exe` together, use `build.ps1` (or `build.ps1 -Run` to build and start immediately). After cloning, `bin\` and the `.lnk` shortcut are generated locally and are not tracked by git.

On first launch the widget appears in the top-right corner. Drag it wherever you like; its position is saved in `%APPDATA%\BatteryWattTray\settings.ini`.

**Requirements:** Windows 10/11 (x64) · Windows PowerShell 5.1 · .NET Framework 4.x (ships with Windows). No SDK or compiler needed.

> **Why not an `.exe` by default?** With **Smart App Control** enabled, unsigned `.exe` files may be blocked
> ("An Application Control policy has blocked this file"). `run.ps1` therefore loads the compiled library
> (`bin\BatteryWattTray.dll`) into PowerShell from memory and runs it; PowerShell is a signed Windows component
> and is not blocked. When Smart App Control is off, `bin\BatteryWattTray.exe` runs directly as well. A signed
> `.exe` + installer release is planned once a code-signing certificate is available (the CI/CD pipeline is
> already prepared for signing; see [`docs/CI-CD.md`](docs/CI-CD.md)).

### Upgrading from BatteryTrack

The app was previously named `BatteryTrack`. On the first launch of BatteryWattTray:

- an existing `%APPDATA%\BatteryTrack\settings.ini` is copied to `%APPDATA%\BatteryWattTray\settings.ini` (position, size, transparency, language and cached battery data are preserved);
- a previous `BatteryTrack` entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` is replaced by a `BatteryWattTray` entry with the new command.

The old `%APPDATA%\BatteryTrack` folder and `BatteryTrack.lnk` are no longer used and can be deleted.

### Building

If the source code changes, `run.ps1` rebuilds automatically. To build manually:

```powershell
.\build.ps1            # bin\BatteryWattTray.dll + .exe + app.ico + shortcut
.\build.ps1 -Preview   # sample PNGs -> bin\preview
.\build.ps1 -Run       # build and launch immediately
```

The compiler is the .NET Framework 4 `csc.exe` that ships with Windows (C# 5 syntax).

### Installer and code signing (planned)

The release pipeline is ready for the signed `.exe` + installer distribution:

- `installer\BatteryWattTray.iss` — Inno Setup 6 script (per-user install, Start Menu/desktop shortcuts, optional *Start with Windows*, uninstaller). Build locally with `.\scripts\build-installer.ps1 -Version 1.2.3` after running `build.ps1`; requires [Inno Setup 6](https://jrsoftware.org/isdl.php).
- `scripts\sign.ps1` — Authenticode signing helper (SHA-256 + timestamp) used by the release workflow when signing secrets are configured.
- Signing is **optional and dormant** until the repository secrets `SIGNING_PFX_BASE64` and `SIGNING_PFX_PASSWORD` are added; without them, releases are produced unsigned.

See [`docs/CI-CD.md`](docs/CI-CD.md) for the full pipeline, signing setup and release steps.

## CI/CD

| Workflow | Trigger | What it does |
|---|---|---|
| [`ci.yml`](.github/workflows/ci.yml) | push to `main`, pull requests, manual | Builds with `build.ps1 -Preview`, runs a smoke test (`BatteryWattTray.exe --preview`), validates the Inno Setup installer build, uploads the DLL/EXE/icon/sample PNGs/installer as artifacts |
| [`release.yml`](.github/workflows/release.yml) | push of a `v*` tag (e.g. `v1.0.0`), manual | Builds, smoke-tests, optionally signs the EXE, installs Inno Setup 6 if missing, builds the installer, optionally signs the installer, creates a portable ZIP + `SHA256SUMS.txt` and publishes a GitHub Release |

To publish a release, bump the version, then push a tag:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

## Usage

| Action | Result |
|---|---|
| Hover over the widget | Details popup opens; closes when the cursor leaves the widget or the popup |
| Click the widget | Pins the popup; click again to close |
| Drag the widget | Moves it to a new position (including over the taskbar) |
| Right-click | Opens the settings menu |
| Double-click the popup | Toggles pinning (pin / unpin) |

### Right-click menu

| Item | Description |
|---|---|
| **Show details** (*Ayrıntıları göster*) | Opens the details popup, pinned |
| **Widget size** (*Widget boyutu*) | **Tiny** (48×20) · **Small** (52×24, default) · **Medium** (68×32) · **Large** (88×40). The widget's center stays fixed. |
| **Transparency** (*Saydamlık*) | Appearance of the battery interior: **Transparent** (default), **Translucent**, **Opaque**. Applied immediately. |
| **Language** (*Dil*) | **English** (default) or **Türkçe**. Menu and popup switch to the chosen language instantly. |
| **Start with Windows** (*Windows ile başlat*) | Launches automatically at sign-in (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) |
| **Exit** (*Çıkış*) | Quits the app |

### What's in the popup?

| Section | Content |
|---|---|
| Header | Battery device name (e.g. `AP18E7M`) and status pill: *On battery*, *Charging*, *Fully charged*, *Plugged in*, *Battery low*, *No battery* |
| Power | Large battery drawing + percentage, live power (W) and a "Live power · charging / discharging" caption |
| Tiles | **Time left** · **To full** · **Voltage** · **Current** · **Energy left** (remaining / total energy, Wh) · **Battery health** (health percentage relative to design capacity and cycle count) |
| Graph | **Last 15 min power (W)** — power curve for the last 15 minutes with average and peak values. Falls back to **Last 15 min battery (%)** when no power data is available. |
| Footer hint | *Double-click to pin* / *Pinned · double-click to close* |

## Where the data comes from

| Data | Source |
|---|---|
| Percentage, AC state, system time estimate | `GetSystemPowerStatus` |
| Voltage, live power (mW), remaining capacity (mWh), charge/discharge state | WMI `root\wmi` → `BatteryStatus`, `BatteryFullChargedCapacity` |
| Design capacity, cycle count, device name | `powercfg /batteryreport /xml` (read once at startup, cached in `settings.ini`) |

- Current = power / voltage.
- If the driver reports no power value, it is estimated while discharging from the rate of change of remaining capacity.
- Without a battery (e.g. a desktop), the widget shows a grey `–` and the popup says **No battery**.

## Stability

- **Always on top:** the widget's z-order is refreshed and its layered surface is repainted roughly every 0.6 seconds, so the widget never ends up behind other windows or disappears. The refresh is skipped while the right-click menu is open.
- **Remote Desktop guard:** while an `mstsc` / `msrdc` (Windows App) window is in the foreground, the widget and popup hide automatically; when you leave the remote desktop, the widget comes back where it was.
- **Single instance:** the app runs only once at a time.
- **Off-screen guard:** it never starts at an unreachable position, even with multiple monitors.

## Limitations

- Writing the percentage inside Windows' **own** tray battery icon is not possible (that icon is drawn by explorer.exe; there is no supported API). BatteryWattTray has no fixed tray icon of its own either; only the floating widget is shown, and Windows' own battery icon stays in the system.
- The UI is **English** by default; switch to Turkish via right-click → **Language → Türkçe**.
- The graph only shows data collected while the app is running (last 15 minutes).
- Sources are compatible with C# 5 / .NET Framework 4.x; no SDK is required.

## Project structure

```
BatteryWattTray.lnk   launcher shortcut (generated by build.ps1; not tracked)
run.ps1               loads the library from memory; rebuilds if sources changed
build.ps1             produces bin\BatteryWattTray.dll + .exe + app.ico + shortcut
app.manifest          DPI awareness, asInvoker, Common Controls
img\                  README images
LICENSE               GNU General Public License v3.0 text
PRIVACY.md            privacy policy (no data collection)
SECURITY.md           security policy and reporting
THIRD-PARTY-NOTICES.md  Microsoft components, trademarks and attribution notes
.gitignore            ignores generated bin\, dist\ and *.lnk
.github\workflows\
  ci.yml              build + smoke test + artifact upload
  release.yml         tag-driven release: sign (optional), installer, ZIP, checksums, GitHub Release
installer\
  BatteryWattTray.iss Inno Setup 6 installer script
scripts\
  build-installer.ps1 builds the installer with Inno Setup (ISCC)
  sign.ps1            Authenticode signing helper (PFX, SHA-256, timestamp)
docs\
  CI-CD.md            CI/CD, signing and release guide
src\
  Program.cs          entry point, single-instance mutex, --preview
  AppContext.cs       menu, timer, popup/widget coordination, RDP guard
  Loc.cs              bilingual text table (English / Türkçe)
  BatteryService.cs   data collection (WMI, GetSystemPowerStatus, powercfg) + 15 min history
  WidgetRenderer.cs   widget battery drawing (4 sizes)
  WidgetForm.cs       layered transparent widget window (drag, hover, click, z-order)
  PopupRenderer.cs    GNOME/Adwaita style popup drawing + power graph
  PopupForm.cs        popup window (non-activating, auto-closing, pinnable)
  Gfx.cs              battery, bolt, rounded rectangle and text helpers
  Theme.cs            color palette
  Menu.cs             dark menu + start with Windows (Run key)
  Native.cs           P/Invoke (UpdateLayeredWindow, SetWindowPos, ...)
  Settings.cs         settings.ini
  Preview.cs          sample PNG generation for --preview
  IconWriter.cs       app.ico generation
```

All source files carry an SPDX license identifier (`GPL-3.0-or-later`).

### `settings.ini`

Main keys stored in `%APPDATA%\BatteryWattTray\settings.ini`:

| Key | Meaning |
|---|---|
| `widget_size` | 0 Tiny · 1 Small · 2 Medium · 3 Large |
| `cell_back` | 0 Transparent · 1 Translucent · 2 Opaque |
| `lang` | `en` or `tr` |
| `widget_x`, `widget_y`, `has_pos` | Last widget position |
| `widget_visible` | Widget visibility |
| `device`, `design_mwh`, `full_mwh`, `cycles` | Values cached from the battery report |

## Privacy

BatteryWattTray does not collect or transmit any data. It reads local battery information from Windows, stores your preferences in `%APPDATA%\BatteryWattTray\settings.ini`, and optionally adds a per-user startup entry if you enable **Start with Windows**. See [`PRIVACY.md`](PRIVACY.md) for the full policy.

## License

BatteryWattTray — Copyright (C) 2026 Mehmet C. Aksoy.

This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with this program. If not, see <https://www.gnu.org/licenses/>.

- [`LICENSE`](LICENSE) — full text of the GNU General Public License v3.0.
- [`PRIVACY.md`](PRIVACY.md) — privacy policy: no data collection, everything stays on your PC.
- [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) — Microsoft components, trademarks and attribution notes.
- [`SECURITY.md`](SECURITY.md) — how to report a security issue.
- [`docs/CI-CD.md`](docs/CI-CD.md) — CI/CD, code signing and release guide.
