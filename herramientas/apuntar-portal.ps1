# Apunta el Visor al portal publicado y lo reinicia.
#
# Uso normal (doble clic en apuntar-portal.bat):
#   apuntar-portal.ps1
#
# Opciones:
#   -Servidor <url>   Cambia la direccion (por defecto https://lp.seas.com.mx/visor)
#   -Carpeta <ruta>   Usa esta carpeta como instalacion en vez de buscarla
#   -NoReiniciar      Escribe la configuracion y no reinicia el Visor (para pruebas)
#
# Lo que hace, en orden:
#   1. Encuentra la instalacion (la carpeta del ejecutable y %LOCALAPPDATA%\Visor).
#      Si no la encuentra, lo dice y no inventa nada.
#   2. Escribe o actualiza visor.config.json con {"servidor": "<url>"}, conservando los
#      demas campos que ya tenga.
#   3. Reinicia el Visor por la tarea "Visor agente" si existe; si no, cierra y relanza.
#   4. Lee el registro y dice si quedo la URL del portal o la de Cloudflare.

param(
  [string]$Servidor = "https://lp.seas.com.mx/visor",
  [string]$Carpeta = "",
  [switch]$NoReiniciar
)

$ErrorActionPreference = "Stop"
$Portal = $Servidor.TrimEnd('/')
$Cloudflare = "https://portal.14saa1.workers.dev"

function Di($t) { Write-Host $t }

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

# ---------- 4. verificar en el registro ----------

$registro = Join-Path $instalacion "consola.log"
$encontrado = ""
$hasta = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $hasta) {
  Start-Sleep -Seconds 2
  if (Test-Path $registro) {
    try {
      $lineas = Get-Content -Path $registro -Tail 200 -Encoding UTF8
      for ($i = $lineas.Count - 1; $i -ge 0; $i--) {
        if ($lineas[$i] -match "servidor:\s*(\S+)") { $encontrado = $Matches[1]; break }
      }
    } catch { }
    if ($encontrado -ne "") { break }
  }
}
if ($encontrado -eq "") {
  Di "No pude leer la linea 'servidor:' del registro todavia ($registro)."
  Di "El Visor puede tardar unos segundos en arrancar: vuelve a mirar el registro en un minuto."
  exit 0
}
Di "El Visor dice que usa: $encontrado"
if ($encontrado -eq $Portal) {
  Di "LISTO: quedo apuntando al portal $Portal"
  exit 0
}
if ($encontrado -eq $Cloudflare) {
  Di "OJO: sigue usando Cloudflare ($Cloudflare). El archivo quedo escrito pero el Visor que corrio no lo tomo."
  Di "Cierra el Visor del todo (bandeja, salir) y vuelve a correr este script."
  exit 4
}
Di "OJO: el Visor dice otra direccion: $encontrado"
exit 5
