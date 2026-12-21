# Apunta el Visor al portal publicado y lo reinicia.
#
# Uso normal (doble clic en apuntar-portal.bat):
#   apuntar-portal.ps1
#
# Opciones:
#   -Servidor <url>   Cambia la direccion (por defecto https://lp.seas.com.mx/visor)
#   -Carpeta <ruta>   Usa esta carpeta como instalacion en vez de buscarla
#   -NoReiniciar      Escribe la configuracion y no reinicia el Visor (para pruebas)
#   -ProbarRegistro <archivo> -Desde "<fecha>"   Prueba la lectura del registro sin tocar
#                     nada (lo usa la prueba automatica).
#
# Lo que hace, en orden:
#   1. Encuentra la instalacion (la carpeta del ejecutable y %LOCALAPPDATA%\Visor).
#      Si no la encuentra, lo dice y no inventa nada.
#   2. Escribe o actualiza visor.config.json con {"servidor": "<url>"}, conservando los
#      demas campos que ya tenga.
#   3. Reinicia el Visor por la tarea "Visor agente" si existe; si no, cierra y relanza.
#      Despues comprueba que la instancia viva sea NUEVA: si la de antes no se cerro, la
#      cierra y la vuelve a abrir (el agente tiene candado de instancia unica, asi que una
#      segunda instancia se cierra sola y la vieja seguiria con la configuracion vieja).
#   4. Lee el registro y busca un ARRANQUE con hora posterior al reinicio; el "servidor:"
#      que vale es el que va justo encima de ese arranque. Si no hay arranque nuevo, dice
#      "no pude confirmar" en vez de acusar a Cloudflare.
#
# Codigos de salida:
#   0 LISTO (quedo en el portal)        4 OJO: un arranque NUEVO sigue en Cloudflare
#   1 no encontre el Visor              5 dice otra direccion / sin linea legible
#   2 la carpeta indicada no existe     6 no pude confirmar (no hubo arranque nuevo)
#   3 no pude escribir la configuracion

param(
  [string]$Servidor = "https://lp.seas.com.mx/visor",
  [string]$Carpeta = "",
  [switch]$NoReiniciar,
  [string]$ProbarRegistro = "",
  [string]$Desde = "",
  [int]$Espera = 25
)

$ErrorActionPreference = "Stop"
$Portal = $Servidor.TrimEnd('/')
$Cloudflare = "https://portal.14saa1.workers.dev"

function Di($t) { Write-Host $t }

# ---------- lectura del registro ----------

function RegistroDe($instalacion) {
  # El agente escribe consola.log en %LOCALAPPDATA%\Visor. Si la instalacion es otra
  # carpeta, se mira el de junto al ejecutable solo si existe; si no, el de %LOCALAPPDATA%.
  $juntoAlExe = Join-Path $instalacion "consola.log"
  $enLocal = Join-Path (Join-Path $env:LOCALAPPDATA "Visor") "consola.log"
  if ((Split-Path -Parent $enLocal) -ne $instalacion) {
    if (Test-Path $enLocal) { return $enLocal }
    return $juntoAlExe
  }
  return $juntoAlExe
}

function ArranquesDespues {
  # Devuelve los arranques con hora posterior a $Desde, del mas viejo al mas nuevo, cada
  # uno con la linea "servidor:" que va justo encima (el agente escribe una y luego la otra).
  param([string]$Ruta, [datetime]$Desde)
  $res = New-Object System.Collections.ArrayList
  if (-not (Test-Path $Ruta)) { return $res }
  $lineas = @(Get-Content -Path $Ruta -Tail 400 -Encoding UTF8 -ErrorAction SilentlyContinue)
  for ($i = 0; $i -lt $lineas.Count; $i++) {
    if ($lineas[$i] -match 'arranque .*?(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})') {
      $hora = [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd HH:mm:ss', [System.Globalization.CultureInfo]::InvariantCulture)
      if ($hora -ge $Desde) {
        $srv = ""
        $tope = [Math]::Max(0, $i - 8)
        for ($j = $i - 1; $j -ge $tope; $j--) {
          if ($lineas[$j] -match 'servidor:\s*(\S+)') { $srv = $Matches[1]; break }
        }
        [void]$res.Add((New-Object psobject -Property @{ hora = $hora; servidor = $srv }))
      }
    }
  }
  return $res
}

function EsperarArranqueNuevo {
  param([string]$Ruta, [datetime]$Desde, [int]$Segundos)
  $hasta = (Get-Date).AddSeconds($Segundos)
  while ($true) {
    $lista = @(ArranquesDespues -Ruta $Ruta -Desde $Desde)
    if ($lista.Count -gt 0) { return $lista[$lista.Count - 1] }
    if ((Get-Date) -ge $hasta) { return $null }
    Start-Sleep -Seconds 2
  }
}

function DecirVeredicto {
  param($Arranque, [string]$Ruta)
  if ($Arranque -eq $null) {
    Di "NO PUDE CONFIRMAR que el Visor haya arrancado de nuevo: en '$Ruta' no hay ninguna linea 'arranque' con hora posterior al reinicio."
    Di "La configuracion quedo escrita, pero no puedo asegurar que el Visor la haya tomado."
    Di "Mira el proceso y el registro:"
    Di "  Get-Process VisorAgente | Select-Object Id,StartTime"
    Di "  Get-Content ""$Ruta"" -Tail 8"
    return 6
  }
  Di ("El Visor arranco de nuevo a las " + $Arranque.hora.ToString("yyyy-MM-dd HH:mm:ss") + " y dice que usa: " + $Arranque.servidor)
  if ($Arranque.servidor -eq $Portal) {
    Di "LISTO: quedo apuntando al portal $Portal"
    return 0
  }
  if ($Arranque.servidor -eq "") {
    Di "El arranque nuevo no dejo una linea 'servidor:' legible."
    return 5
  }
  if ($Arranque.servidor -eq $Cloudflare) {
    Di "OJO: ese arranque es nuevo y sigue usando Cloudflare ($Cloudflare)."
    Di "El archivo esta escrito y el Visor arranco despues, asi que esta leyendo otro archivo de configuracion:"
    Di "mira la linea 'arranque ... exe=' para ver de que carpeta es el ejecutable que corre."
    return 4
  }
  Di "OJO: el Visor dice otra direccion: $($Arranque.servidor)"
  return 5
}

# ---------- prueba de la lectura del registro (la usa la prueba automatica) ----------

if ($ProbarRegistro -ne "") {
  if ($Desde -eq "") { Di "ERROR: falta -Desde para probar el registro."; exit 2 }
  $d = [datetime]::ParseExact($Desde, 'yyyy-MM-dd HH:mm:ss', [System.Globalization.CultureInfo]::InvariantCulture)
  $a = EsperarArranqueNuevo -Ruta $ProbarRegistro -Desde $d -Segundos 3
  exit (DecirVeredicto -Arranque $a -Ruta $ProbarRegistro)
}

# ---------- 1. encontrar la instalacion ----------

function BuscarInstalacion {
  $candidatos = New-Object System.Collections.ArrayList
  # a) El proceso corriendo: su carpeta es la instalacion de verdad.
  try {
    $p = Get-Process -Name VisorAgente -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($p -and $p.Path) { [void]$candidatos.Add((Split-Path -Parent $p.Path)) }
  } catch { }
  # b) Las carpetas donde el instalador lo deja.
  $local = Join-Path $env:LOCALAPPDATA "Visor"
  [void]$candidatos.Add($local)
  foreach ($base in @($env:ProgramFiles, ${env:ProgramFiles(x86)}, (Join-Path $env:LOCALAPPDATA "Programs"))) {
    if ($base) { [void]$candidatos.Add((Join-Path $base "Visor")) }
  }
  foreach ($c in $candidatos) {
    if (-not $c) { continue }
    if (Test-Path (Join-Path $c "VisorAgente.exe")) { return $c }
  }
  return ""
}

if ($Carpeta -ne "") {
  if (-not (Test-Path $Carpeta)) {
    Di "ERROR: la carpeta '$Carpeta' no existe. No toco nada."
    exit 2
  }
  $instalacion = $Carpeta
  Di "Carpeta indicada: $instalacion"
} else {
  $instalacion = BuscarInstalacion
  if ($instalacion -eq "") {
    Di "ERROR: no encontre el Visor en este equipo."
    Di "Busque en la carpeta del proceso VisorAgente, en %LOCALAPPDATA%\Visor y en Program Files."
    Di "Si esta en otro lado, corre:  apuntar-portal.bat -Carpeta ""C:\ruta\donde\esta\VisorAgente.exe"""
    Di "No escribi nada."
    exit 1
  }
  Di "Instalacion encontrada: $instalacion"
}

if (-not (Test-Path (Join-Path $instalacion "VisorAgente.exe"))) {
  Di "ERROR: en '$instalacion' no esta VisorAgente.exe: ahi no hay Visor instalado."
  Di "No escribi nada."
  exit 1
}

# ---------- 2. escribir la configuracion ----------

$config = Join-Path $instalacion "visor.config.json"
$datos = $null
if (Test-Path $config) {
  try {
    $texto = Get-Content -Path $config -Raw -Encoding UTF8
    if ($texto -and $texto.Trim().Length -gt 0) { $datos = $texto | ConvertFrom-Json }
    Di "Ya habia configuracion; se conservan sus otros campos."
  } catch {
    Di "La configuracion que habia no se pudo leer ($($_.Exception.Message)); se reemplaza solo el campo servidor."
    $datos = $null
  }
}
if ($datos -eq $null) { $datos = New-Object psobject }
# El campo servidor se pone (o se agrega) sin tocar los demas.
$datos | Add-Member -NotePropertyName "servidor" -NotePropertyValue $Portal -Force
$json = $datos | ConvertTo-Json -Depth 8
try {
  Set-Content -Path $config -Value $json -Encoding UTF8
} catch {
  Di "ERROR: no pude escribir $config ($($_.Exception.Message))."
  Di "Si el Visor esta en Program Files, abre este script como administrador."
  exit 3
}
Di "Escrito: $config"
Di "  servidor = $Portal"

# Si ademas hay una configuracion en %LOCALAPPDATA%\Visor y es otra carpeta, se avisa:
# el Visor lee primero la de junto al ejecutable, asi que esa manda.
$otra = Join-Path (Join-Path $env:LOCALAPPDATA "Visor") "visor.config.json"
if ((Test-Path $otra) -and ((Split-Path -Parent $otra) -ne $instalacion)) {
  Di "Aviso: tambien existe $otra. La que manda es la de junto al ejecutable, que es la que acabo de escribir."
}

if ($NoReiniciar) {
  Di "No reinicio el Visor (lo pediste con -NoReiniciar)."
  exit 0
}

# ---------- 3. reiniciar ----------

$marca = (Get-Date).AddSeconds(-1)
$tarea = "Visor agente"
$hayTarea = $false
try {
  schtasks /Query /TN "$tarea" > $null 2>&1
  if ($LASTEXITCODE -eq 0) { $hayTarea = $true }
} catch { }

if ($hayTarea) {
  Di "Reiniciando por la tarea '$tarea' (es la que arranca con permisos altos)."
  schtasks /End /TN "$tarea" > $null 2>&1
  Start-Sleep -Seconds 2
  schtasks /Run /TN "$tarea" > $null 2>&1
  if ($LASTEXITCODE -ne 0) {
    Di "La tarea no acepto el arranque (codigo $LASTEXITCODE); se cierra y se relanza a mano."
    $hayTarea = $false
  }
}
if (-not $hayTarea) {
  Di "No hay tarea '$tarea' (o no arranco): cierro el Visor y lo relanzo."
  Get-Process -Name VisorAgente -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Seconds 2
  Start-Process -FilePath (Join-Path $instalacion "VisorAgente.exe") -WorkingDirectory $instalacion
}

# Que la instancia viva sea de este arranque: si la de antes no se cerro, seguiria con la
# configuracion vieja (el agente tiene candado: una segunda instancia se cierra sola).
Start-Sleep -Seconds 3
$vivas = @(Get-Process -Name VisorAgente -ErrorAction SilentlyContinue)
$vieja = $false
foreach ($p in $vivas) {
  try { if ($p.StartTime -lt $marca) { $vieja = $true } } catch { }
}
if ($vieja -or $vivas.Count -eq 0) {
  if ($vieja) {
    Di "La instancia que estaba abierta no se cerro (arranco antes del reinicio): la cierro y la vuelvo a abrir."
  } else {
    Di "El Visor no quedo abierto: lo vuelvo a abrir."
  }
  $vivas | Stop-Process -Force -ErrorAction SilentlyContinue
  Start-Sleep -Seconds 2
  if ($hayTarea) {
    schtasks /Run /TN "$tarea" > $null 2>&1
    Start-Sleep -Seconds 3
  }
  if (@(Get-Process -Name VisorAgente -ErrorAction SilentlyContinue).Count -eq 0) {
    Start-Process -FilePath (Join-Path $instalacion "VisorAgente.exe") -WorkingDirectory $instalacion
  }
}

# ---------- 4. verificar en el registro ----------

$registro = RegistroDe $instalacion
$arranque = EsperarArranqueNuevo -Ruta $registro -Desde $marca -Segundos $Espera
exit (DecirVeredicto -Arranque $arranque -Ruta $registro)
