# CI/CD, Code Signing and Release Guide

**BatteryWattTray — Windows 11 system tray power monitor**

This document describes the automation in `.github/workflows/`, the optional code-signing
setup, the Inno Setup installer and the release procedure.

## 1. Workflows at a glance

| Workflow | File | Triggers | Output |
|---|---|---|---|
| **CI** | `.github/workflows/ci.yml` | push to `main`, pull requests, manual | build check + smoke test + build artifacts |
| **Release** | `.github/workflows/release.yml` | push of a `v*` tag, manual dispatch with a tag | signed (optional) `BatteryWattTray.exe`, installer, portable ZIP, `SHA256SUMS.txt`, GitHub Release |

Both workflows run on `windows-latest` with **Windows PowerShell 5.1** and the built-in
.NET Framework 4 `csc.exe` — no .NET SDK is installed or needed.

## 2. CI workflow (`ci.yml`)

1. Checks out the repository.
2. Runs `build.ps1 -Preview`, which produces:
   - `bin\BatteryWattTray.dll` (library loaded by `run.ps1`)
   - `bin\BatteryWattTray.exe` (classic Win32 executable, manifest embedded)
   - `bin\app.ico`
   - `BatteryWattTray.lnk`
   - sample PNGs in `bin\preview\` (`popup_discharge.png`, `popup_charge.png`, widget previews, …)
3. Runs a smoke test: starts `bin\BatteryWattTray.exe --preview <temp dir>` and checks that
   PNGs are generated and the process exits with code 0. This verifies the compiled
   executable and its manifest on a clean machine.
4. Installs Inno Setup 6 when missing (`choco install innosetup`) and builds the installer
   with `scripts\build-installer.ps1 -Version 0.0.0`, validating `installer\BatteryWattTray.iss`
   on every run.
5. Uploads the DLL, EXE, icon, preview PNGs and the CI installer (`BatteryWattTray-Setup-0.0.0.exe`)
   as the `batterywatttray-build` artifact (14 days retention).

The CI job never signs or publishes anything.

## 3. Release workflow (`release.yml`)

### Triggering a release

Tag a commit on `main` with a semantic version and push the tag:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

Pre-release versions are supported: `v1.2.0-beta.1` marks the GitHub Release as a
pre-release. The tag must match `vMAJOR.MINOR.PATCH` or `vMAJOR.MINOR.PATCH-prerelease`.
The workflow can also be started manually (**Actions → Release → Run workflow**) with an
existing tag name.

### Pipeline steps

1. **Checkout** the tag with full history (`fetch-depth: 0`) so release notes can be
   generated from commits and previous tags.
2. **Resolve version** from the tag (for example `v1.2.3-rc.1` → version `1.2.3`,
   prerelease `true`).
3. **Build** with `build.ps1`.
4. **Smoke test** `bin\BatteryWattTray.exe --preview`.
5. **Sign `BatteryWattTray.exe`** — only if the signing secrets are configured (section 4).
   Signing happens **before** the installer is built so the installer packages the signed EXE.
6. **Install Inno Setup 6** when `ISCC.exe` is not already present (`choco install innosetup`),
   then **build the installer** with `scripts\build-installer.ps1` (section 5).
7. **Sign the installer** — only if signing secrets exist (the EXE was already signed in step 5,
   so the installer packages the signed EXE).
8. **Package**:
   - `BatteryWattTray-<version>-portable.zip` — `BatteryWattTray.exe`, `README.md`,
     `LICENSE`, `PRIVACY.md`, `THIRD-PARTY-NOTICES.md`;
   - `BatteryWattTray-Setup-<version>.exe` — the Inno Setup installer;
   - `SHA256SUMS.txt` — SHA-256 of the ZIP and the installer.
9. **Create GitHub Release** using the preinstalled `gh` CLI with the job's
   `GITHUB_TOKEN` (`permissions: contents: write`). Release notes are generated
   automatically from commits; the downloadable files are attached.

All release files are produced locally on the runner and uploaded directly to GitHub.

## 4. Code signing

The workflow contains a **dormant** Authenticode signing step. It activates only when both
repository secrets below exist (**Settings → Secrets and variables → Actions → New repository secret**):

| Secret | Required | Description |
|---|---|---|
| `SIGNING_PFX_BASE64` | yes (to enable signing) | Base64 encoding of a `.pfx`/`.p12` certificate that includes the private key and the Code Signing EKU |
| `SIGNING_PFX_PASSWORD` | yes (to enable signing) | Password of the PFX file |
| `SIGNING_TIMESTAMP_URL` | no | RFC 3161 timestamp server; defaults to `http://timestamp.digicert.com` |

Encode a PFX file for the secret (do **not** commit the PFX or paste the output anywhere public):

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes('C:\secure\batterywatttray-codesign.pfx')) |
    Set-Content -Path .\pfx.base64 -Encoding ascii
```

What the pipeline does when the secrets are present:

1. Writes the decoded PFX to a temporary file under `RUNNER_TEMP` (never printed).
2. Calls `scripts\sign.ps1`, which imports the certificate into `Cert:\CurrentUser\My`,
   signs with **SHA-256** and a timestamp server (`Set-AuthenticodeSignature`), verifies that
   `Get-AuthenticodeSignature` reports `Valid`, and removes the certificate from the store.
3. Deletes the temporary PFX file in a `finally` block.

### Certificate options

- **OV / EV code-signing certificate (PFX exportable)** — works with the built-in pipeline.
  EV certificates stored on a hardware token (USB) cannot be exported as PFX; do not try to
  extract keys from a token.
- **Cloud signing (recommended for EV and for CI)** — Azure Trusted Signing, DigiCert
  KeyLocker, SSL.com eSigner and similar services sign through an API without exporting a
  private key. To use one, replace the body of `scripts\sign.ps1` (or the two signing
  steps) with the provider's signing command; keep the signing order: **EXE first, then
  installer**. Add the provider's credentials as repository secrets.
- **Test certificates** — for local pipeline tests create a self-signed code-signing
  certificate (`New-SelfSignedCertificate -Type CodeSigningCert ...`); such signatures are
  `Valid` only on machines that trust the test certificate and are not suitable for release.

### Notes on Smart App Control and SmartScreen

- **Smart App Control** can block unsigned executables. A signed `.exe` and installer are
  required for distribution to Smart App Control machines; the PowerShell launcher
  (`run.ps1`) remains available as a fallback.
- **SmartScreen** reputation is built over time per certificate and per file hash; a new
  certificate may still show a warning until it gains reputation. Always timestamp
  signatures so they remain valid after the certificate expires.
- Never commit certificates, PFX files, passwords or tokens. Store them only as GitHub
  Actions secrets or in a hardware/cloud signing service.

## 5. Installer (Inno Setup 6)

`installer\BatteryWattTray.iss` builds a per-user installer (`PrivilegesRequired=lowest`,
installs to `%LOCALAPPDATA%\Programs\BatteryWattTray` by default when not elevated):

- installs `BatteryWattTray.exe` plus `README.md`, `LICENSE`, `PRIVACY.md`,
  `THIRD-PARTY-NOTICES.md`;
- Start Menu shortcut; optional desktop shortcut task (unchecked by default);
- optional **Start with Windows** task (unchecked by default; writes `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\BatteryWattTray`);
- shows the GPL-3.0 license page during setup;
- closes a running `BatteryWattTray.exe` before upgrading/uninstalling;
- registers an uninstaller; user settings in `%APPDATA%\BatteryWattTray` are kept on uninstall.

Build locally (after `.\build.ps1` has produced `bin\BatteryWattTray.exe`):

```powershell
.\scripts\build-installer.ps1 -Version 1.2.3
# -> dist\BatteryWattTray-Setup-1.2.3.exe
```

`build-installer.ps1` looks for `ISCC.exe` in `PATH` and the default Inno Setup 6
install locations, or accepts `-Iscc <path>`. Install Inno Setup 6 from
<https://jrsoftware.org/isdl.php>. In GitHub Actions the release workflow installs it
automatically with Chocolatey (`choco install innosetup -y`) when missing. The script is not
needed at runtime; end users only receive the compiled setup executable.

## 6. Local dry run

```powershell
.\build.ps1 -Preview                 # build DLL, EXE, icon, shortcut, previews
.\bin\BatteryWattTray.exe --preview .\smoke   # smoke test the EXE
.\scripts\build-installer.ps1 -Version 0.0.0-test   # needs Inno Setup 6 locally
.\scripts\sign.ps1 -Path .\bin\BatteryWattTray.exe -PfxPath C:\secure\test.pfx -PfxPassword '***'
```

Signing with a real certificate changes the EXE hash, so doing it locally before a release
is optional — the release workflow signs the freshly built artifacts itself.

## 7. GPL-3.0 compliance

BatteryWattTray is distributed under GPL-3.0-or-later. Every GitHub Release is tied to its
source tag, so the Corresponding Source is available from the repository at that tag; the
portable ZIP and the installer also include `LICENSE`, `PRIVACY.md` and
`THIRD-PARTY-NOTICES.md`. If you mirror release binaries elsewhere, keep the source tag and
license notices available alongside them.

## 8. Future improvements

- Publish a `winget` manifest pointing to the signed installer once releases are stable.
- Add a `build-installer.ps1` signing check to fail releases if signing is required but
  secrets are missing (currently signing is optional by design).
- Optional: SBOM / provenance attestation (`actions/attest-build-provenance`) for the
  release archives.
