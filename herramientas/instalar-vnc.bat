@echo off
rem Instala TightVNC como servicio en este equipo, con la contrasena que ya tiene el Visor.
rem Doble clic aqui. Windows va a pedir permisos de administrador UNA vez: dale que si.
setlocal
set PS=powershell.exe
if exist "%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" set PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe

rem Si no venimos ya con permisos altos, nos volvemos a abrir pidiendolos y esta ventana se cierra.
net session >nul 2>&1
if errorlevel 1 (
  echo Pidiendo permisos de administrador (una vez)...
  "%PS%" -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
  exit /b 0
)

"%PS%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0instalar-vnc.ps1" %*
echo.
pause
endlocal
