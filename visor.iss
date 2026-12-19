#define MyAppName "Visor"
#define MyAppVersion "2.1.17"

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
Source: "recetas.json"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Visor"; Filename: "{app}\VisorAgente.exe"
Name: "{userstartup}\Visor"; Filename: "{app}\VisorAgente.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\VisorAgente.exe"; Parameters: "--limpiar"; Flags: runhidden waituntilterminated
Filename: "{app}\VisorAgente.exe"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "taskkill.exe"; Parameters: "/IM VisorAgente.exe /F"; Flags: runhidden; RunOnceId: "proceso"
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""Visor agente"" /F"; Flags: runhidden; RunOnceId: "tarea"
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""Visor consola"" /F"; Flags: runhidden; RunOnceId: "tareaconsola"
Filename: "schtasks.exe"; Parameters: "/Delete /TN ""Visor consola 2min"" /F"; Flags: runhidden; RunOnceId: "tareaconsola2"

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
var
  Informe: String;

procedure Anotar(Linea: String);
begin
  Informe := Informe + Linea + #13#10;
  Log(Linea);
end;

function Si(b: Boolean): String;
begin
  if b then Result := 'si' else Result := 'no';
end;

function Lanzar(Exe, Args: String; var Codigo: Integer): Boolean;
begin
  Result := Exec(Exe, Args, '', SW_HIDE, ewWaitUntilTerminated, Codigo);
end;

procedure RegistrarTareas();
var
  Sch, Exe, Args, Mensaje, Ps: String;
  C1, C2, C3: Integer;
  Lanzo, OkAgente, OkConsola, OkConsola2: Boolean;
begin
  Informe := 'VISOR ' + GetDateTimeString('yyyy-mm-dd hh:nn:ss', '-', ':') + #13#10;
  Sch := ExpandConstant('{sys}\schtasks.exe');
  Exe := ExpandConstant('{app}\VisorAgente.exe');
  OkAgente := False;
  OkConsola := False;
  OkConsola2 := False;

  Lanzo := Lanzar(Sch, '/Delete /TN "Visor agente" /F', C1);
  Anotar('borrar tarea agente: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C1));

  Args := '/Create /TN "Visor agente" /TR "\"' + Exe + '\"" /SC ONLOGON /RL LIMITED /F';
  Lanzo := Lanzar(Sch, Args, C2);
  Anotar('crear tarea agente: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C2));

  if Lanzo then
  begin
    Lanzo := Lanzar(Sch, '/Query /TN "Visor agente"', C3);
    OkAgente := Lanzo and (C3 = 0);
    Anotar('consultar tarea agente: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C3));
  end
  else
    Anotar('no se pudo lanzar schtasks.exe para la tarea del agente');

  Lanzo := Lanzar(Sch, '/Delete /TN "Visor consola" /F', C1);
  Anotar('borrar tarea consola: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C1));

  Args := '/Create /TN "Visor consola" /TR "\"' + Exe + '\" --consola" /SC ONEVENT /EC Microsoft-Windows-TerminalServices-LocalSessionManager/Operational /MO *[System[(EventID=24)]] /RU SYSTEM /RL HIGHEST /F';
  Lanzo := Lanzar(Sch, Args, C2);
  Anotar('crear tarea consola: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C2));

  if Lanzo then
  begin
    Lanzo := Lanzar(Sch, '/Query /TN "Visor consola"', C3);
    OkConsola := Lanzo and (C3 = 0);
    Anotar('consultar tarea consola: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C3));
  end
  else
    Anotar('no se pudo lanzar schtasks.exe para la tarea de consola');

  Lanzo := Lanzar(Sch, '/Delete /TN "Visor consola 2min" /F', C1);
  Anotar('borrar tarea consola 2min: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C1));

  Args := '/Create /TN "Visor consola 2min" /TR "\"' + Exe + '\" --consola" /SC MINUTE /MO 10 /RU SYSTEM /RL HIGHEST /F';
  Lanzo := Lanzar(Sch, Args, C2);
  Anotar('crear tarea consola 2min: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C2));

  if Lanzo then
  begin
    Lanzo := Lanzar(Sch, '/Query /TN "Visor consola 2min"', C3);
    OkConsola2 := Lanzo and (C3 = 0);
    Anotar('consultar tarea consola 2min: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C3));
  end
  else
    Anotar('no se pudo lanzar schtasks.exe para la tarea de consola 2min');

  // quitar la condicion de bateria que schtasks pone por defecto
  Ps := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
  Lanzo := Lanzar(Ps, '-NoProfile -ExecutionPolicy Bypass -Command "Set-ScheduledTask -TaskName ''Visor consola'' -Settings (New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries)"', C1);
  Anotar('condiciones consola (bateria): lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C1));
  Lanzo := Lanzar(Ps, '-NoProfile -ExecutionPolicy Bypass -Command "Set-ScheduledTask -TaskName ''Visor consola 2min'' -Settings (New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries)"', C1);
  Anotar('condiciones consola 2min (bateria): lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C1));

  if OkAgente and OkConsola and OkConsola2 then
    Anotar('RESULTADO: las tres tareas quedaron registradas')
  else
    Anotar('RESULTADO: fallo el registro de tareas');

  SaveStringToFile(ExpandConstant('{app}\resultado.txt'), Informe, False);

  if (not OkAgente) or (not OkConsola) or (not OkConsola2) then
  begin
    Mensaje := 'El instalador no pudo dejar todo listo:' + #13#10 + #13#10;
    if not OkAgente then
      Mensaje := Mensaje + '- La tarea de inicio automatico NO quedo registrada. El agente arrancara por el acceso de inicio, que si quedo creado.' + #13#10;
    if not OkConsola then
      Mensaje := Mensaje + '- La tarea de consola por evento NO quedo registrada. Con Escritorio Remoto la captura puede fallar hasta que reconectes.' + #13#10;
    if not OkConsola2 then
      Mensaje := Mensaje + '- La tarea de consola cada 2 minutos NO quedo registrada. Sin ella no hay respaldo si el evento no llega.' + #13#10;
    Mensaje := Mensaje + #13#10 + 'Detalle completo en:' + #13#10 + ExpandConstant('{app}\resultado.txt');
    MsgBox(Mensaje, mbError, MB_OK);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    RegistrarTareas();
end;
; 2.1.17: el actualizador busca el release del visor aunque haya otros productos publicados
