; Flyout installer (Inno Setup 6). Run build-installer.bat
#define AppName "Flyout"
#define AppVersion "1.0.0"

[Setup]
AppId={{6F1C7B2A-3D4E-4B8A-9C51-7E2D0A9F4B13}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\{#AppName}
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=dist
OutputBaseFilename=Flyout-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
AppMutex=FlyoutApp.SingleInstance
UninstallDisplayIcon={app}\Flyout.exe

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startup"; Description: "{cm:AutoStartProgram,{#AppName}}"

[Files]
Source: "dist\app\*"; DestDir: "{app}"; Excludes: "*.pdb,crash.log"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\Flyout.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\Flyout.exe"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\Flyout.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\crash.log"
