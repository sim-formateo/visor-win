; Instalador del servidor de vision para infraestructura propia.
; Un solo exe: servicio de Windows + portal local + agente. Sin Cloudflare y sin KV.
#define MiVersion "1.0.0"

[Setup]
AppName=Visor servidor
AppVersion={#MiVersion}
AppPublisher=Visor
DefaultDirName={autopf}\Visor Servidor
DefaultGroupName=Visor servidor
OutputDir=dist
OutputBaseFilename=VisorServidor-{#MiVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
DisableProgramGroupPage=yes
UninstallDisplayName=Visor servidor
ArchitecturesInstallIn64BitMode=x64

[Files]
Source: "VisorServidor.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "VisorAgente.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "LEEME-PRIMERO.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "instalar-servicio.cmd"; DestDir: "{app}"; Flags: ignoreversion
Source: "quitar-servicio.cmd"; DestDir: "{app}"; Flags: ignoreversion

[Run]
; El servicio: arranca solo con el sistema y se reinicia si se cae.
Filename: "{app}\instalar-servicio.cmd"; Flags: runhidden waituntilterminated
; El agente, apuntando al servidor local y arrancando con la sesion del usuario.
Filename: "{sys}\schtasks.exe"; Parameters: "/Create /F /SC ONLOGON /TN ""Visor agente"" /TR """"{app}\VisorAgente.exe"" http://localhost:8787"""; Flags: runhidden waituntilterminated
Filename: "{app}\LEEME-PRIMERO.txt"; Flags: shellexec postinstall nowait skipifsilent

[UninstallRun]
Filename: "{app}\quitar-servicio.cmd"; Flags: runhidden waituntilterminated

[UninstallDelete]
Type: filesandordirs; Name: "{commonappdata}\VisorServidor"

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    // Nada mas: el servicio ya quedo creado y arrancado arriba.
  end;
end;
