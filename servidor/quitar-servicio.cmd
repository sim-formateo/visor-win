@echo off
sc stop "Visor servidor"
sc delete "Visor servidor"
schtasks /Delete /F /TN "Visor agente"
exit /b 0
