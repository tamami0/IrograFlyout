; Flyout installer (Inno Setup 6). Run build-installer.bat
#define AppName "IrograFlyout"
#define ExeName "IrograFlyout.exe"
#define AppVersion "1.0.1"

[Setup]
AppId={{6F1C7B2A-3D4E-4B8A-9C51-7E2D0A9F4B13}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\{#AppName}
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=dist
OutputBaseFilename=IrograFlyout-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
AppMutex=FlyoutApp.SingleInstance
UninstallDisplayIcon={app}\{#ExeName}

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startup"; Description: "{cm:AutoStartProgram,{#AppName}}"

[InstallDelete]
; 名前を変える前の古いファイルを消す
Type: files; Name: "{app}\Flyout.exe"
Type: files; Name: "{app}\Flyout.dll"
Type: files; Name: "{app}\Flyout.pri"
Type: files; Name: "{app}\Flyout.deps.json"
Type: files; Name: "{app}\Flyout.runtimeconfig.json"
Type: files; Name: "{autoprograms}\Flyout.lnk"

[Files]
Source: "dist\app\*"; DestDir: "{app}"; Excludes: "*.pdb,crash.log"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#ExeName}"

[Registry]
; 旧名の自動起動を消す
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "Flyout"; ValueType: none; Flags: deletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#ExeName}"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\{#ExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\crash.log"
