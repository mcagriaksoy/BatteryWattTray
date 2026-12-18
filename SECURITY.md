# Security Policy

**BatteryWattTray — Windows 11 system tray power monitor**

## Supported versions

Security fixes are provided for the latest released version and the current `main` branch.

| Version | Supported |
|---|---|
| Latest release | Yes |
| `main` branch | Yes |
| Older releases | No |

## Reporting a vulnerability

Please **do not** open a public issue for a security problem.

Use GitHub's private vulnerability reporting for this repository:

<https://github.com/mcagriaksoy/BatteryWattTray/security/advisories/new>

(or open the repository's **Security** tab and choose **Report a vulnerability**).

Please include:

- the affected version, commit or tag;
- your Windows version and architecture;
- step-by-step reproduction and the observed impact;
- any proof-of-concept or logs (without real secrets or personal data).

You can expect an initial acknowledgement within a few days. Please allow reasonable time for a fix and a coordinated release before public disclosure.

## Scope

BatteryWattTray is a local desktop utility that:

- runs with the current user's privileges (`asInvoker`, no elevation, no service, no driver);
- makes **no network connections** and collects no telemetry;
- reads only local battery/power information from Windows and writes only its own `settings.ini`, its temporary `powercfg` report file and — if enabled by the user — the per-user `Run` entry.

In scope: the application source in `src/`, the PowerShell launchers and build scripts (`run.ps1`, `build.ps1`, `scripts/`), the installer script (`installer/`), CI workflows and the contents of release archives.

Out of scope: vulnerabilities in Windows, .NET Framework, Windows PowerShell or Inno Setup itself — please report those to their vendors. Also out of scope: issues that require an attacker to already have the ability to modify files or execute code with the user's privileges.

## Release integrity

Each release publishes `SHA256SUMS.txt` alongside the downloaded artifacts. Once code signing is enabled, every executable and installer in a release is signed with Authenticode (SHA-256) and timestamped; you can verify a download with:

```powershell
Get-AuthenticodeSignature .\BatteryWattTray.exe | Format-List Status, StatusMessage, SignerCertificate
```

See [`docs/CI-CD.md`](docs/CI-CD.md) for details about the release and signing pipeline.
