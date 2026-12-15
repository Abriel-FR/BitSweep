; Bitsweep installer (Inno Setup 6). Built by CI:
;   ISCC.exe /DAppVersion=0.1.0 /DArch=x64 installer\bitsweep.iss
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
AppName=Bitsweep
AppVersion={#AppVersion}
AppPublisher=Bitsweep contributors
AppPublisherURL=https://github.com/Abriel-FR/BitSweep
AppSupportURL=https://github.com/Abriel-FR/BitSweep/issues
DefaultDirName={autopf}\Bitsweep
DisableProgramGroupPage=yes
; Installed per machine in Program Files so that only administrators can modify
; the files, in particular Bitsweep.Elevated.exe.
PrivilegesRequired=admin
MinVersion=10.0.22000
ArchitecturesAllowed={#Arch}compatible
ArchitecturesInstallIn64BitMode={#Arch}compatible
LicenseFile=..\LICENSE
SetupIconFile=..\src\Bitsweep.App\Assets\Bitsweep.ico
UninstallDisplayIcon={app}\Bitsweep.exe
UninstallDisplayName=Bitsweep
OutputDir=Output
OutputBaseFilename=Bitsweep-Setup-{#AppVersion}-{#Arch}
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
Name: "{autoprograms}\Bitsweep"; Filename: "{app}\Bitsweep.exe"
Name: "{autodesktop}\Bitsweep"; Filename: "{app}\Bitsweep.exe"; Tasks: desktopicon

[Run]
; runasoriginaluser: the app must start without admin rights after setup.
Filename: "{app}\Bitsweep.exe"; Description: "{cm:LaunchProgram,Bitsweep}"; Flags: nowait postinstall skipifsilent runasoriginaluser
