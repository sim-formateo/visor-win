@echo off
rem Crea y arranca el servicio del visor. Usa la carpeta donde vive este archivo.
sc create "Visor servidor" binPath= "\"%~dp0VisorServidor.exe\" --servicio" start= auto DisplayName= "Visor servidor"
sc description "Visor servidor" "Portal de vision local: API y pagina en el puerto 8787"
sc failure "Visor servidor" reset= 86400 actions= restart/5000/restart/10000/restart/30000
sc start "Visor servidor"
exit /b 0
