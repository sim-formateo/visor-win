@echo off
rem Instala TightVNC como SERVICIO en este equipo, con la contrasena que ya tiene el Visor,
rem sin abrir ninguna regla de firewall y escuchando solo en 127.0.0.1.
rem
rem Este archivo se basta solo: no necesita ningun otro archivo al lado.
rem Siempre deja el resultado escrito, aunque la ventana se cierre o se cancele el UAC:
rem   - vnc-resultado.txt junto a este archivo
rem   - vnc-resultado.txt en el Escritorio
rem
rem Uso: doble clic. Para ver lo que haria sin instalar nada: instalar-vnc.bat --plan
rem
rem Codigos de salida: 0 LISTO / 10 sin administrador / 11 sin contrasena /
rem 12 no pude tener el instalador / 13 msiexec fallo / 14 el servicio no arranco
setlocal EnableExtensions EnableDelayedExpansion
set "AQUI=%~dp0"
set "PLAN=no"
if /i "%~1"=="--plan" set "PLAN=si"
set "RES1=%AQUI%vnc-resultado.txt"
set "RES2=%USERPROFILE%\Desktop\vnc-resultado.txt"
set "MSI=%TEMP%\tightvnc-2.8.91-gpl-setup-64bit.msi"
set "PESO=2465792"
set "URL=https://www.tightvnc.com/download/2.8.91/tightvnc-2.8.91-gpl-setup-64bit.msi"
set "LOG=%TEMP%\instalar-vnc-msiexec.log"
set "PASSFILE=%LOCALAPPDATA%\Visor\vnc-password.txt"

call :anota "=== instalar-vnc: empezando %DATE% %TIME% ==="

rem ---------- 1. permisos ----------
rem Quien soy: fltmc solo contesta a un administrador. "net session" no vale porque el
rem servicio Server puede estar apagado y entonces falla tambien para el administrador.
set "SOYADMIN=no"
fltmc >nul 2>&1
if not errorlevel 1 set "SOYADMIN=si"
if /i "%SOYADMIN%"=="no" (
  net session >nul 2>&1
  if not errorlevel 1 set "SOYADMIN=si"
)
if /i "%SOYADMIN%"=="no" (
  if /i "%PLAN%"=="si" goto :conpermisos
  echo Pidiendo permisos de administrador (una vez)...
  call :anota "sin permisos: pidiendo administrador (UAC)"
  powershell -NoProfile -ExecutionPolicy Bypass -Command "try { Start-Process -FilePath '%~f0' -Verb RunAs -ErrorAction Stop; 'ok' } catch { Set-Content -LiteralPath '%RES2%' -Value ('NO PUDE: no se dieron permisos de administrador (' + $_.Exception.Message + ')') -Encoding UTF8; Set-Content -LiteralPath '%RES1%' -Value ('NO PUDE: no se dieron permisos de administrador') -Encoding UTF8; exit 1 }"
  if errorlevel 1 (
    echo NO PUDE: no se dieron permisos de administrador.
    echo Queda escrito en: %RES2%
    echo.
    call :pausa
    exit /b 10
  )
  echo.
  echo Se abrio otra ventana CON permisos de administrador: trabaja en ESA y mira su ultima linea.
  echo Esta ventana ya se puede cerrar.
  echo.
  call :pausa
  exit /b 0
)
:conpermisos
call :anota "permisos: administrador"

rem ---------- 2. la contrasena del Visor ----------
if not exist "%PASSFILE%" (
  call :anota "NO PUDE: no encontre la contrasena del Visor en %PASSFILE%"
  echo NO PUDE: no encontre la contrasena del Visor.
  echo Abre el Visor una vez, el solo la genera y la guarda, y vuelve a correr esto.
  echo.
  call :pausa
  exit /b 11
)
set "PASS="
set /p PASS=<"%PASSFILE%"
if not defined PASS (
  call :anota "NO PUDE: la contrasena del Visor esta vacia"
  echo NO PUDE: la contrasena del Visor esta vacia.
  call :pausa
  exit /b 11
)
call :anota "contrasena: leida de %PASSFILE% (no se escribe aqui)"

rem ---------- el plan: ensena lo que haria y se va, sin bajar ni instalar nada ----------
if /i "%PLAN%"=="si" (
  echo PLAN: usaria el instalador de TightVNC 2.8.91 en %MSI% ^(lo bajaria de %URL% si no esta^)
  echo PLAN: start /wait msiexec.exe /i "%MSI%" /qn /norestart ADDLOCAL=Server SERVER_REGISTER_AS_SERVICE=1 SERVER_ADD_FIREWALL_EXCEPTION=0 VIEWER_ADD_FIREWALL_EXCEPTION=0 SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=******** SET_ALLOWLOOPBACK=1 VALUE_OF_ALLOWLOOPBACK=1 SET_RUNCONTROLINTERFACE=0 /l*v "%LOG%"
  call :anota "LISTO: plan revisado, no baje ni instale nada"
  echo.
  call :pausa
  exit /b 0
)

rem ---------- 3. el instalador ----------
if not exist "%MSI%" (
  call :anota "bajando el instalador: %URL%"
  echo Bajando el instalador de TightVNC...
  powershell -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol='Tls12'; try { Invoke-WebRequest -Uri '%URL%' -OutFile '%MSI%' -UseBasicParsing -TimeoutSec 180; 'ok' } catch { exit 1 }"
  if errorlevel 1 (
    call :anota "NO PUDE: no pude bajar el instalador (%URL%)"
    echo NO PUDE: no pude bajar el instalador. Si este equipo no sale a internet, baja
    echo tightvnc-2.8.91-gpl-setup-64bit.msi de https://www.tightvnc.com/download.php
    echo y dejalo en la carpeta TEMP de este equipo.
    echo.
    call :pausa
    exit /b 12
  )
)
for %%A in ("%MSI%") do set "PESOREAL=%%~zA"
if not "%PESOREAL%"=="%PESO%" (
  call :anota "NO PUDE: el instalador pesa %PESOREAL% bytes y tiene que pesar %PESO%"
  echo NO PUDE: el instalador no pesa lo que tiene que pesar ^(%PESOREAL% bytes, esperaba %PESO%^).
  echo No lo uso. Borralo y vuelve a correr esto.
  echo.
  call :pausa
  exit /b 12
)
call :anota "instalador: %MSI% (%PESOREAL% bytes)"

rem ---------- 4. instalar ----------
set "ARGS=/i "%MSI%" /qn /norestart ADDLOCAL=Server SERVER_REGISTER_AS_SERVICE=1 SERVER_ADD_FIREWALL_EXCEPTION=0 VIEWER_ADD_FIREWALL_EXCEPTION=0 SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=%PASS% SET_ALLOWLOOPBACK=1 VALUE_OF_ALLOWLOOPBACK=1 SET_RUNCONTROLINTERFACE=0 /l*v "%LOG%""
call :anota "instalando en silencio (esto tarda un poco)..."
start /wait "" msiexec.exe !ARGS!
set "COD=%ERRORLEVEL%"
call :anota "msiexec termino con codigo %COD% (registro: %LOG%)"
if not "%COD%"=="0" if not "%COD%"=="3010" (
  call :anota "NO PUDE: msiexec fallo con codigo %COD% (registro %LOG%)"
  echo NO PUDE: msiexec fallo con codigo %COD%. El registro esta en %LOG%
  echo.
  call :pausa
  exit /b 13
)

rem ---------- 5. lo que de verdad quedo ----------
set "ESPERA=0"
:esperar
set "ESCUCHA=no"
netstat -ano | findstr /r /c:"TCP.*:5900 .*LISTENING" >nul 2>&1
if not errorlevel 1 set "ESCUCHA=si"
if /i "!ESCUCHA!"=="si" goto :listo
set /a ESPERA+=1
if !ESPERA! GEQ 20 goto :listo
ping -n 2 127.0.0.1 >nul 2>&1
goto :esperar
:listo
set "SERVICIO=no existe"
for /f "tokens=4" %%S in ('sc query tvnserver ^| findstr /i "STATE"') do set "SERVICIO=%%S"
set "REGLAS=no hay"
netsh advfirewall firewall show rule name=all | findstr /i "tightvnc tvnserver" >nul 2>&1
if not errorlevel 1 set "REGLAS=OJO, hay reglas de firewall de TightVNC"
call :anota "servicio tvnserver: %SERVICIO% ; puerto 5900 escucha=%ESCUCHA% ; firewall: %REGLAS%"

if /i not "%ESCUCHA%"=="si" (
  call :anota "NO PUDE: instale pero el puerto 5900 no escucha (servicio %SERVICIO%). Mira %LOG%"
  echo NO PUDE: se instalo pero el puerto 5900 no escucha ^(servicio: %SERVICIO%^).
  echo El registro esta en: %LOG%
  echo.
  call :pausa
  exit /b 14
)
call :anota "LISTO: TightVNC como servicio, escuchando en 5900, sin abrir reglas de firewall (%REGLAS%)"
echo.
echo LISTO: TightVNC quedo como servicio y el puerto 5900 escucha.
echo El Visor lo vera solo en menos de dos minutos, sin reiniciar nada.
echo.
call :pausa
exit /b 0

rem ---------- la pausa, que se puede quitar para la prueba automatica ----------
:pausa
if not defined VISOR_SIN_PAUSA pause
exit /b 0

rem ---------- apuntar el resultado en los dos sitios ----------
:anota
echo %~1
>>"%RES1%" echo %DATE% %TIME% %~1
>>"%RES2%" echo %DATE% %TIME% %~1
exit /b 0
