#define MyAppName "Visor"
#define MyAppVersion "2.9.17"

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
; El manual de ejemplo viaja con el instalador: es el que usa el boton "Probar" de la
; pantalla de conocimiento, para que se vea la cita sin preparar nada.
Source: "docs\recetas-excel.md"; DestDir: "{app}\docs"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Visor"; Filename: "{app}\VisorAgente.exe"
Name: "{userstartup}\Visor"; Filename: "{app}\VisorAgente.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\VisorAgente.exe"; Parameters: "--limpiar"; Flags: runhidden waituntilterminated
; runascurrentuser: con "postinstall" a secas, Inno lo arranca como el usuario original, o
; sea SIN permisos altos, y el mouse se queda muerto hasta que el usuario corre el instalador
; otra vez. Con runascurrentuser arranca con las credenciales del instalador (elevadas).
; Sin skipifsilent: en una instalacion silenciosa (la de la actualizacion automatica) el
; instalador tambien tiene que arrancar el Visor. Con skipifsilent nadie lo arrancaba y la
; version nueva se quedaba instalada sin correr hasta el proximo inicio de sesion.
Filename: "{app}\VisorAgente.exe"; Flags: nowait postinstall runascurrentuser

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

// El informe tambien va a un archivo: Log() solo escribe si el instalador se lanzo con /LOG,
// y entonces lo que diga de la tarea (nivel, codigos) no lo veria nadie. El agente lo lee al
// arrancar, lo manda al portal y lo borra.
procedure GuardarInforme();
begin
  try
    SaveStringToFile(ExpandConstant('{app}\instalacion.txt'), Informe, False);
  except
  end;
end;

function Si(b: Boolean): String;
begin
  if b then Result := 'si' else Result := 'no';
end;

// El usuario que tiene la sesion abierta. La tarea del agente tiene que ser suya y solo
// interactiva: si corre sin sesion iniciada, SendInput escribe en una sesion donde nadie
// ve la pantalla y el clic se pierde sin decir nada. La captura si funciona, porque solo lee.
function UsuarioDeLaSesion(): String;
var
  u, d: String;
begin
  u := GetUserNameString();
  d := GetEnv('USERDOMAIN');
  if d = '' then d := GetComputerNameString();
  Result := d + '\' + u;
end;

function Lanzar(Exe, Args: String; var Codigo: Integer): Boolean;
begin
  Result := Exec(Exe, Args, '', SW_HIDE, ewWaitUntilTerminated, Codigo);
end;

procedure RegistrarTareas();
var
  Sch, Exe, Args, Mensaje, Ps, Usuario, Xml, Texto: String;
  C1, C2, C3: Integer;
  Lanzo, OkAgente, OkConsola, OkConsola2, Interactiva: Boolean;
begin
  Informe := 'VISOR ' + GetDateTimeString('yyyy-mm-dd hh:nn:ss', '-', ':') + #13#10;
  Sch := ExpandConstant('{sys}\schtasks.exe');
  Exe := ExpandConstant('{app}\VisorAgente.exe');
  OkAgente := False;
  OkConsola := False;
  OkConsola2 := False;

  Lanzo := Lanzar(Sch, '/Delete /TN "Visor agente" /F', C1);
  Anotar('borrar tarea agente: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C1));

  // /RU con el usuario de la sesion y /IT: la tarea corre SOLO cuando ese usuario tiene
  // sesion iniciada, y en su sesion. Antes se creaba sin /RU ni /IT y quedaba a merced de
  // lo que schtasks pone por defecto.
  Usuario := UsuarioDeLaSesion();
  // /RL HIGHEST: la tarea queda con privilegios altos y arranca elevada sin preguntar.
  // No se pone requireAdministrator en el manifiesto porque eso pediria UAC en cada arranque.
  Args := '/Create /TN "Visor agente" /TR "\"' + Exe + '\"" /SC ONLOGON /RU "' + Usuario + '" /IT /RL HIGHEST /F';
  Lanzo := Lanzar(Sch, Args, C2);
  Anotar('crear tarea agente para ' + Usuario + ', solo interactiva: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C2));

  if Lanzo then
  begin
    Lanzo := Lanzar(Sch, '/Query /TN "Visor agente"', C3);
    OkAgente := Lanzo and (C3 = 0);
    Anotar('consultar tarea agente: lanzado=' + Si(Lanzo) + ' codigo=' + IntToStr(C3));
  end
  else
    Anotar('no se pudo lanzar schtasks.exe para la tarea del agente');

  // Como quedo de verdad, leido de su XML. El nombre InteractiveToken no depende del
  // idioma de Windows; "Modo de inicio de sesion" si. PowerShell deja un archivo marcador
  // solo cuando la tarea es interactiva: asi el instalador no tiene que leer texto.
  Interactiva := False;
  Xml := ExpandConstant('{app}\tarea-interactiva.txt');
  DeleteFile(Xml);
  Ps := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
  Lanzar(Ps, '-NoProfile -ExecutionPolicy Bypass -Command "$x = schtasks /Query /TN ''Visor agente'' /XML; if ($x -match ''InteractiveToken'') { New-Item -Path ''' + Xml + ''' -ItemType File -Force | Out-Null }"', C3);
  Interactiva := FileExists(Xml);
  Anotar('la tarea del agente corre solo con el usuario en su sesion: ' + Si(Interactiva));
  // Como quedo el nivel: se lee del XML, que no depende del idioma.
  Xml := ExpandConstant('{app}\tarea-alta.txt');
  DeleteFile(Xml);
  Lanzar(Ps, '-NoProfile -ExecutionPolicy Bypass -Command "$x = schtasks /Query /TN ''Visor agente'' /XML; if ($x -match ''HighestAvailable'') { New-Item -Path ''' + Xml + ''' -ItemType File -Force | Out-Null }"', C3);
  Anotar('la tarea del agente quedo con privilegios altos (RL HIGHEST): ' + Si(FileExists(Xml)));
  if not Interactiva then
    Anotar('OJO: la tarea del agente no quedo interactiva; el raton y el teclado se irian a otra sesion');
  OkAgente := OkAgente and Interactiva;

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
      Mensaje := Mensaje + '- La tarea de inicio automatico NO quedo registrada como interactiva (solo con tu sesion iniciada). El agente arrancara por el acceso de inicio, que si quedo creado.' + #13#10;
    if not OkConsola then
      Mensaje := Mensaje + '- La tarea de consola por evento NO quedo registrada. Con Escritorio Remoto la captura puede fallar hasta que reconectes.' + #13#10;
    if not OkConsola2 then
      Mensaje := Mensaje + '- La tarea de consola cada 2 minutos NO quedo registrada. Sin ella no hay respaldo si el evento no llega.' + #13#10;
    Mensaje := Mensaje + #13#10 + 'Detalle completo en:' + #13#10 + ExpandConstant('{app}\resultado.txt');
    MsgBox(Mensaje, mbError, MB_OK);
  end;
  GuardarInforme();
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    RegistrarTareas();
end;
