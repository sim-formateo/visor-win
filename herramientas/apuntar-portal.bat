@echo off
rem Apunta el Visor al portal publicado y lo reinicia.
rem Doble clic aqui. Si Windows pregunta por permisos, acepta: el Visor corre con
rem permisos altos y necesita escribirse en su carpeta.
setlocal
set PS=powershell.exe
if exist "%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" set PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe
"%PS%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0apuntar-portal.ps1" %*
echo.
pause
endlocal
