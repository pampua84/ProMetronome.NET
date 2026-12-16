; Built by installer\build.ps1, which publishes the app to artifacts\publish first.

#define AppName "Pro Metronome"
#define AppExe "MetronomeApp.exe"
#define PublishDir "..\artifacts\publish"
#define Major
#define Minor
#define Patch
#define Build
#expr GetVersionComponents(PublishDir + "\" + AppExe, Major, Minor, Patch, Build)
#define AppVersion Str(Major) + "." + Str(Minor) + "." + Str(Patch)

[Setup]
; Never change AppId: Windows uses it to recognise an update of an installed copy.
AppId={{B5D0B6A3-6C0E-4F57-9E0B-2F4C9A7D3E18}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} Setup
; Installs for the current user only, so no administrator rights are needed.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; The oldest Windows that .NET 11 runs on.
MinVersion=10.0.14393
SetupIconFile=..\src\MetronomeApp\Assets\metronome.ico
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern dynamic
Compression=lzma2/max
SolidCompression=yes
OutputDir=..\artifacts\installer
OutputBaseFilename=ProMetronomeSetup-{#AppVersion}

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[InstallDelete]
; An update may drop files that the previous version installed.
Type: files; Name: "{app}\*.dll"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

; Presets and settings in %LocalAppData%\MetronomeApp are left alone by the uninstaller.

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
