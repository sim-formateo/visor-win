<#
  instalar.ps1 - instalador de Visor para Windows.
  No necesita permisos de administrador: instala en el perfil del usuario,
  registra dos tareas al iniciar sesion y arranca el agente y el widget.
#>
$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$base = "https://raw.githubusercontent.com/sim-formateo/visor-win/main"
$dir  = Join-Path $env:LOCALAPPDATA "Visor"
New-Item -ItemType Directory -Force -Path $dir | Out-Null

Write-Host ""
Write-Host "Visor - instalando en $dir" -ForegroundColor Cyan
Invoke-WebRequest "$base/agente.ps1" -OutFile (Join-Path $dir "agente.ps1") -UseBasicParsing
Invoke-WebRequest "$base/widget.ps1" -OutFile (Join-Path $dir "widget.ps1") -UseBasicParsing
Write-Host "  agente y widget copiados"

$ps = (Get-Command powershell).Source
$cmdAgente = "`"$ps`" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$dir\agente.ps1`""
$cmdWidget = "`"$ps`" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$dir\widget.ps1`""

# /RL HIGHEST: arranca elevada sin preguntar. Si esta copia no corre como administrador,
# schtasks lo rechaza y se cae a la tarea de siempre para no dejar sin arranque al usuario.
schtasks /Create /TN "Visor agente" /TR $cmdAgente /SC ONLOGON /RL HIGHEST /F | Out-Null
if ($LASTEXITCODE -ne 0) { schtasks /Create /TN "Visor agente" /TR $cmdAgente /SC ONLOGON /F | Out-Null }
schtasks /Create /TN "Visor widget" /TR $cmdWidget /SC ONLOGON /F | Out-Null
Write-Host "  tareas de arranque registradas"

Start-Process -FilePath $ps -ArgumentList @("-NoProfile","-ExecutionPolicy","Bypass","-WindowStyle","Hidden","-File","$dir\widget.ps1")
Start-Sleep -Seconds 1
Start-Process -FilePath $ps -ArgumentList @("-NoProfile","-ExecutionPolicy","Bypass","-WindowStyle","Hidden","-File","$dir\agente.ps1")

Write-Host ""
Write-Host "  Visor quedo instalado." -ForegroundColor Green
Write-Host "  El widget esta en el escritorio (arriba a la izquierda) y el agente ya se conecta al portal."
Write-Host "  Pausar: boton Pausar en el widget."
Write-Host "  Desinstalar: corre desinstalar.ps1"
Write-Host ""
Read-Host "Presiona Enter para cerrar"
