<#
  i.ps1 - arranque de Visor en una Windows, en un solo paso.

  No instala nada en el sistema: baja dos archivos a %TEMP%\visor, abre el widget
  de escritorio y corre la prueba de vision y accion. Todo queda en esa carpeta.
#>
$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$base = "https://raw.githubusercontent.com/sim-formateo/visor-win/main"
$dir = Join-Path $env:TEMP "visor"
New-Item -ItemType Directory -Force -Path $dir | Out-Null

Write-Host ""
Write-Host "Visor - descargando" -ForegroundColor Cyan
Invoke-WebRequest "$base/widget.ps1" -OutFile (Join-Path $dir "widget.ps1") -UseBasicParsing
Invoke-WebRequest "$base/probar_windows.ps1" -OutFile (Join-Path $dir "probar_windows.ps1") -UseBasicParsing
Write-Host "  dos archivos en $dir"

Write-Host "Visor - abriendo el widget de escritorio" -ForegroundColor Cyan
Start-Process -FilePath "powershell" -ArgumentList @("-NoProfile","-ExecutionPolicy","Bypass","-WindowStyle","Hidden","-File",(Join-Path $dir "widget.ps1")) 
Start-Sleep -Seconds 2

Write-Host "Visor - probando vision y accion" -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $dir "probar_windows.ps1")

Write-Host ""
Write-Host ("Capturas y resultado.json en {0}\visor-prueba" -f $env:USERPROFILE) -ForegroundColor Cyan
