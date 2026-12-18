#define MyAppName "Visor"
#define MyAppVersion "2.1.0"

[Setup]
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Visor
DefaultDirName={localappdata}\Visor
DisableDirPage=yes
DisableProgramGroupPage=yes
OutputDir=dist
OutputBaseFilename=VisorSetup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=admin
UsedUserAreasWarning=no
WizardStyle=modern
UninstallDisplayName={#MyAppName}
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[InstallDelete]
Type: files; Name: "{app}\agente.ps1"
Type: files; Name: "{app}\widget.ps1"
Type: files; Name: "{app}\tarea.ps1"
Type: files; Name: "{app}\instalar.ps1"
Type: files; Name: "{userstartup}\Visor agente.lnk"
Type: files; Name: "{userstartup}\Visor widget.lnk"

[Files]
Source: "VisorAgente.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Visor"; Filename: "{app}\VisorAgente.exe"

[Run]
Filename: "{app}\VisorAgente.exe"; Parameters: "--limpiar"; Flags: runhidden waituntilterminated
Filename: "{app}\VisorAgente.exe"; Parameters: "--instalar"; Flags: runhidden waituntilterminated
Filename: "{app}\VisorAgente.exe"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "taskkill.exe"; Parameters: "/IM VisorAgente.exe /F"; Flags: runhidden; RunOnceId: "proceso"
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""Visor agente"" /F"; Flags: runhidden; RunOnceId: "tarea"
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""Visor consola"" /F"; Flags: runhidden; RunOnceId: "tareaconsola"
Filename: "cmd.exe"; Parameters: "/c del ""{userstartup}\Visor.lnk"""; Flags: runhidden; RunOnceId: "acceso"

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
