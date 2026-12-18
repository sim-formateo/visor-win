#define MyAppName "Visor"
#define MyAppVersion "1.0.1"

[Setup]
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Visor
DefaultDirName={localappdata}\Visor
DisableProgramGroupPage=yes
OutputDir=dist
OutputBaseFilename=VisorSetup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
WizardStyle=modern
UninstallDisplayName={#MyAppName}
CloseApplications=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "agente.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "widget.ps1"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userstartup}\Visor agente"; Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File ""{app}\agente.ps1"""
Name: "{userstartup}\Visor widget"; Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File ""{app}\widget.ps1"""
Name: "{userprograms}\Visor"; Filename: "{app}\widget.ps1"

[Run]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File ""{app}\widget.ps1"""; Flags: nowait postinstall skipifsilent
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File ""{app}\agente.ps1"""; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
; build 2: agente con TLS 1.2 y estado del poll
