<#
  tarea.ps1 - registra el agente de Visor como tarea programada al iniciar sesion
  y lo arranca ahora mismo. Deja constancia del resultado en resultado.txt.
#>
$ErrorActionPreference = "Continue"
$app = Split-Path -Parent $MyInvocation.MyCommand.Path
$res = Join-Path $app "resultado.txt"
function Anotar($t) { try { $t | Out-File $res -Encoding ascii } catch { } }

$ps = Join-Path $env:SystemRoot "System32\WindowsPowerShell\v1.0\powershell.exe"
if (!(Test-Path $ps)) { $ps = "powershell.exe" }
$agente = Join-Path $app "agente.ps1"
$arg = '-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "' + $agente + '"'

try {
  $accion = New-ScheduledTaskAction -Execute $ps -Argument $arg
  $disparo = New-ScheduledTaskTrigger -AtLogOn
  $ajustes = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -ExecutionTimeLimit ([TimeSpan]::Zero)
  Register-ScheduledTask -TaskName "Visor agente" -Action $accion -Trigger $disparo -Settings $ajustes -Description "Agente de Visor: consulta el portal y ejecuta acciones" -Force | Out-Null
  Anotar ("tarea registrada " + (Get-Date -Format s))
} catch {
  Anotar ("no se pudo registrar la tarea: " + $_.Exception.Message)
}

try {
  Start-ScheduledTask -TaskName "Visor agente" -ErrorAction Stop
  Anotar ("tarea registrada y arrancada " + (Get-Date -Format s))
} catch {
  try {
    Start-Process -FilePath $ps -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-WindowStyle','Hidden','-File',$agente -WindowStyle Hidden
    Anotar ("tarea no arrancada; agente lanzado directamente " + (Get-Date -Format s))
  } catch {
    Anotar ("no se pudo arrancar el agente: " + $_.Exception.Message)
  }
}
