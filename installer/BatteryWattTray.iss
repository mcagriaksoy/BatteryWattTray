; BatteryWattTray - Inno Setup 6 installer script
; Copyright (C) 2026 Mehmet C. Aksoy
; SPDX-License-Identifier: GPL-3.0-or-later
;
; Build from the repository root after .\build.ps1 has produced bin\BatteryWattTray.exe:
;   .\scripts\build-installer.ps1 -Version 1.2.3
; or directly:
;   ISCC.exe /DAppVersion=1.2.3 installer\BatteryWattTray.iss
; Output: dist\BatteryWattTray-Setup-1.2.3.exe

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

#define AppName "BatteryWattTray"
#define AppPublisher "Mehmet C. Aksoy"
#define AppURL "https://github.com/mcagriaksoy/BatteryWattTray"
#define AppExeName "BatteryWattTray.exe"

[Setup]
AppId={{B6C1F0A2-7D34-4E58-9A11-5C2B8F0D7E63}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}/issues
AppUpdatesURL={#AppURL}/releases
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription={#AppName} Setup
VersionInfoProductName={#AppName}
VersionInfoProductVersion={#AppVersion}.0
VersionInfoCopyright=Copyright (C) 2026 Mehmet C. Aksoy
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=BatteryWattTray-Setup-{#AppVersion}
SetupIconFile=..\bin\app.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
CloseApplications=yes
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "autostart"; Description: "Start BatteryWattTray with Windows"; GroupDescription: "Startup:"; Flags: unchecked

[Files]
Source: "..\bin\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\PRIVACY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Comment: "Windows 11 system tray power monitor"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Comment: "Windows 11 system tray power monitor"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "BatteryWattTray"; ValueData: """{app}\{#AppExeName}"""; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
