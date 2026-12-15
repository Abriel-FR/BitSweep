; HubWarden installer (Inno Setup 6). Built by CI:
;   ISCC.exe /DAppVersion=0.1.0 /DArch=x64 installer\hubwarden.iss
#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif
#ifndef Arch
  #define Arch "x64"
#endif
#define SourceDir "..\artifacts\publish\" + Arch

[Setup]
; Never change AppId: Windows uses it to find and upgrade the installed copy.
AppId={{6F1D2B7A-3C4E-4B8F-9A1D-B17C5E0A9F42}
AppName=HubWarden
AppVersion={#AppVersion}
AppPublisher=HubWarden contributors
AppPublisherURL=https://github.com/Abriel-FR/HubWarden
AppSupportURL=https://github.com/Abriel-FR/HubWarden/issues
DefaultDirName={autopf}\HubWarden
DisableProgramGroupPage=yes
; Installed per machine in Program Files so that only administrators can modify
; the files, in particular HubWarden.Elevated.exe.
PrivilegesRequired=admin
MinVersion=10.0.22000
ArchitecturesAllowed={#Arch}compatible
ArchitecturesInstallIn64BitMode={#Arch}compatible
LicenseFile=..\LICENSE
SetupIconFile=..\src\HubWarden.App\Assets\HubWarden.ico
UninstallDisplayIcon={app}\HubWarden.exe
UninstallDisplayName=HubWarden
OutputDir=Output
OutputBaseFilename=HubWarden-Setup-{#AppVersion}-{#Arch}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\HubWarden"; Filename: "{app}\HubWarden.exe"
Name: "{autodesktop}\HubWarden"; Filename: "{app}\HubWarden.exe"; Tasks: desktopicon

[Run]
; runasoriginaluser: the app must start without admin rights after setup.
Filename: "{app}\HubWarden.exe"; Description: "{cm:LaunchProgram,HubWarden}"; Flags: nowait postinstall skipifsilent runasoriginaluser
