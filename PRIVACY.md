# Privacy Policy

**BatteryWattTray — Windows 11 system tray power monitor**
Effective date: 18 December 2026
Copyright (C) 2026 Mehmet C. Aksoy

BatteryWattTray is a local desktop utility. It is designed to work entirely on your own PC and **does not collect, transmit, sell or share any personal data**.

## 1. What BatteryWattTray accesses

| Data | Why | Where it stays |
|---|---|---|
| Battery and power readings reported by Windows: percentage, AC state, voltage, power rate, remaining capacity, charge/discharge state, time estimates, design capacity, cycle count and the battery device name | To show the widget, popup and 15-minute graph | Memory only; battery metadata is also cached in `settings.ini` |
| Your preferences: widget position and size, transparency mode, language, cached battery metadata | To remember your settings between runs | `%APPDATA%\BatteryWattTray\settings.ini` |
| A one-time battery report generated with `powercfg /batteryreport /xml` | To read design capacity, full-charge capacity and cycle count | Written to the current user's temporary folder and deleted immediately after parsing |

Readings come from `GetSystemPowerStatus`, WMI (`root\wmi`), and `powercfg /batteryreport`. They are read locally; nothing is sent anywhere.

## 2. Optional startup entry

If you turn on **Start with Windows**, BatteryWattTray writes a per-user entry named `BatteryWattTray` under:

```
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

The value contains only the command line used to start the app at sign-in. Turning the menu item off deletes the value. No other registry locations are modified.

## 3. What BatteryWattTray never does

- No network connections, telemetry, analytics, crash reporting or update checks.
- No user accounts, advertising, tracking or profiling.
- No third-party SDKs or bundled libraries.
- No access to documents, browsing data, location, contacts or any file other than its own `settings.ini` and the temporary battery report described above.
- No collection of data from other applications. The foreground-window check used for the Remote Desktop guard only compares the active window's class name and process name (`mstsc` / `msrdc`) locally; it is not logged or stored.

## 4. Data removal and uninstall

No installation is performed. To remove everything:

1. Exit the app from its right-click menu (**Exit** / *Çıkış*).
2. If **Start with Windows** is enabled, turn it off before exiting (or delete `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\BatteryWattTray`).
3. Delete the folder `%APPDATA%\BatteryWattTray` (settings).
4. Delete the project folder and any shortcut you created for it.

If you upgraded from the earlier working name `BatteryTrack`, the first launch copies `%APPDATA%\BatteryTrack\settings.ini` to the new folder and migrates the startup entry; you can safely delete the old `%APPDATA%\BatteryTrack` folder afterwards.

## 5. Third-party services and websites

The application itself does not contact any third-party service. The README in the source repository displays badge images hosted by [shields.io](https://shields.io); those images load only in your browser when you view the README, never inside BatteryWattTray. The project is hosted on GitHub when published; GitHub's own privacy policy applies to your use of the repository pages.

## 6. Changes to this policy

Changes are recorded in this file in the source repository. The effective date at the top is updated whenever the policy changes. Because BatteryWattTray does not collect personal data, future versions are not expected to introduce data collection; any change to that would be described here and in the release notes.

## 7. Contact

Questions about privacy can be raised through the project's issue tracker at <https://github.com/mcagriaksoy/BatteryWattTray/issues>.

## 8. License

BatteryWattTray is free software licensed under the GNU General Public License v3.0 or later (GPL-3.0-or-later); see [`LICENSE`](LICENSE). This privacy policy describes the behavior of the software and is not a substitute for the license or for legal advice.
