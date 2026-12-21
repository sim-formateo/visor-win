# Instala TightVNC como SERVICIO en este equipo, con la contrasena que ya tiene guardada
# el Visor, sin abrir ninguna regla de firewall y escuchando solo en 127.0.0.1.
#
# Uso normal: doble clic en instalar-vnc.bat (Windows pide administrador UNA vez).
#
# Opciones:
#   -Instalador <ruta.msi>   usa este MSI en vez de bajarlo
#   -PasswordFile <ruta>     de donde sale la contrasena (por defecto
#                            %LOCALAPPDATA%\Visor\vnc-password.txt, la que escribe el Visor)
#   -Url <url> -Bytes <n>    de donde se baja el MSI y cuanto tiene que pesar exactamente
#   -SoloPlan                no instala nada: ensena las decisiones y la linea de msiexec
#                            (con la contrasena tapada). Lo usa la prueba automatica.
#
# Lo que hace, en orden:
#   1. Comprueba que corre como administrador. Si no, lo dice y no toca nada.
#   2. Lee la contrasena del Visor. Si no esta o no sirve, lo dice y no toca nada.
#   3. Consigue el MSI: el que le pases, el que este junto al .bat, o lo baja y comprueba
#      que pese exactamente lo que tiene que pesar. Si no coincide, lo borra y se para.
#   4. Instala en silencio con ADDLOCAL=Server, como servicio, SIN excepcion de firewall,
#      con autenticacion VNC y la contrasena del Visor, y permitiendo solo loopback.
#   5. Comprueba lo que de verdad quedo: servicio corriendo, puerto 5900 escuchando en
#      127.0.0.1, y que NO se creo ninguna regla de firewall de TightVNC.
#   6. Escribe la linea de resultado al final.
#
# Codigos de salida:
#   0  LISTO
#   10 no soy administrador
#   11 no encontre la contrasena del Visor (o no sirve)
#   12 no pude tener el instalador (o no pesa lo que tiene que pesar)
#   13 msiexec fallo
#   14 el servicio no arranco o el puerto no escucha

param(
  [string]$Instalador = "",
  [string]$PasswordFile = "",
  [string]$Url = "https://www.tightvnc.com/download/2.8.91/tightvnc-2.8.91-gpl-setup-64bit.msi",
  [long]$Bytes = 2465792,
  [string]$Log = "",
  [switch]$SoloPlan
)

$ErrorActionPreference = "Stop"
$Puerto = 5900
$Servicio = "tvnserver"
$NombreMsi = "tightvnc-2.8.91-gpl-setup-64bit.msi"

function Di($t) { Write-Host $t }
function Fin($codigo, $texto) {
  Di ""
  if ($codigo -eq 0) { Di "LISTO: $texto" } else { Di "NO PUDE: $texto" }
  exit $codigo
}

function SoyAdmin {
  try {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
  } catch { return $false }
}

function RutaPasswordPorDefecto {
  if ($env:LOCALAPPDATA) { return (Join-Path (Join-Path $env:LOCALAPPDATA "Visor") "vnc-password.txt") }
  return ""
}

# La contrasena del VNC son 8 caracteres como mucho. La del Visor son 8 letras y numeros.
function LeerPassword($ruta) {
  if (-not (Test-Path $ruta)) { return "" }
  $t = (Get-Content $ruta -Raw -ErrorAction SilentlyContinue)
  if ($null -eq $t) { return "" }
  return $t.Trim()
}

function Escucha($puerto) {
  $t = New-Object Net.Sockets.TcpClient
  try {
    $r = $t.BeginConnect("127.0.0.1", $puerto, $null, $null)
    if ($r.AsyncWaitHandle.WaitOne(1200)) { $t.EndConnect($r); return $true }
  } catch { } finally { try { $t.Close() } catch { } }
  return $false
}

function DireccionesQueEscuchan($puerto) {
  $salida = @()
  try {
    $c = Get-NetTCPConnection -LocalPort $puerto -State Listen -ErrorAction SilentlyContinue
    if ($c) { foreach ($x in $c) { $salida += [string]$x.LocalAddress } }
  } catch { }
  if ($salida.Count -eq 0) {
    try {
      $ns = & netstat.exe -ano 2>$null | Select-String ":$puerto\s" | Select-String "LISTEN"
      foreach ($l in $ns) {
        $campos = ($l.Line -split '\s+') | Where-Object { $_ -ne '' }
        if ($campos.Count -ge 2) {
          $dir = $campos[1]
          $i = $dir.LastIndexOf(':')
          if ($i -gt 0) { $salida += $dir.Substring(0, $i) }
        }
      }
    } catch { }
  }
  return ($salida | Sort-Object -Unique)
}

function ReglasDeFirewallDeTightVnc {
  try {
    $r = Get-NetFirewallRule -ErrorAction SilentlyContinue | Where-Object {
      $_.DisplayName -like "*TightVNC*" -or $_.DisplayName -like "*tvnserver*" -or $_.DisplayName -like "*tvn*"
    }
    return @($r)
  } catch { return @() }
}

# ---------- 1. administrador ----------

if (-not $SoloPlan) {
  if (-not (SoyAdmin)) {
    Fin 10 "hace falta administrador. Cierra esta ventana, boton derecho en instalar-vnc.bat y 'Ejecutar como administrador'."
  }
} else {
  Di "plan: (no hace falta administrador para el plan)"
}

# ---------- 2. contrasena ----------

$rutaPass = $PasswordFile
if (-not $rutaPass) { $rutaPass = RutaPasswordPorDefecto }
if (-not $rutaPass) { Fin 11 "no se donde esta la contrasena del Visor en este equipo" }

$pass = LeerPassword $rutaPass
if (-not $pass) {
  Fin 11 ("no encontre la contrasena del Visor en " + $rutaPass + ". Abre el Visor una vez (el solo la genera y la guarda) y vuelve a correr esto.")
}
if ($pass -notmatch '^[A-Za-z0-9]{6,8}$') {
  Fin 11 ("la contrasena de " + $rutaPass + " no sirve para VNC (tiene que ser de 6 a 8 letras o numeros). No la toco ni la enseno.")
}
Di ("contrasena: la del Visor, " + $pass.Length + " caracteres, leida de " + $rutaPass + " (no se escribe aqui)")

# ---------- 3. el instalador ----------

$msi = $Instalador
if (-not $msi) {
  $junto = Join-Path $PSScriptRoot $NombreMsi
  if (Test-Path $junto) { $msi = $junto }
}
$bajado = $false
if (-not $msi) {
  $msi = Join-Path $env:TEMP $NombreMsi
  $bajado = $true
  if ($SoloPlan) {
    Di ("plan: bajaria " + $Url + " (" + $Bytes + " bytes) a " + $msi)
  } else {
    Di ("bajando el instalador de TightVNC: " + $Url)
    try {
      try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch { }
      if (Test-Path $msi) { Remove-Item $msi -Force }
      Invoke-WebRequest -Uri $Url -OutFile $msi -UseBasicParsing -TimeoutSec 180
    } catch {
      Fin 12 ("no pude bajar el instalador de " + $Url + ": " + $_.Exception.Message)
    }
  }
}

if (-not $SoloPlan) {
  if (-not (Test-Path $msi)) { Fin 12 ("no existe el instalador: " + $msi) }
  $peso = (Get-Item $msi).Length
  if ($peso -ne $Bytes) {
    if ($bajado) { try { Remove-Item $msi -Force } catch { } }
    Fin 12 ("el instalador no pesa lo que tiene que pesar: " + $peso + " bytes, esperaba " + $Bytes + ". No lo uso.")
  }
  Di ("instalador: " + $msi + " (" + $peso + " bytes, el bueno)")
} else {
  Di ("instalador: " + $msi + " (en el plan no compruebo que exista)")
}

# ---------- 4. la instalacion ----------

$argumentos = @(
  "/i", ('"' + $msi + '"'),
  "/qn", "/norestart",
  "ADDLOCAL=Server",
  "SERVER_REGISTER_AS_SERVICE=1",
  "SERVER_ADD_FIREWALL_EXCEPTION=0",
  "VIEWER_ADD_FIREWALL_EXCEPTION=0",
  "SET_USEVNCAUTHENTICATION=1",
  "VALUE_OF_USEVNCAUTHENTICATION=1",
  "SET_PASSWORD=1",
  ("VALUE_OF_PASSWORD=" + $pass),
  "SET_ALLOWLOOPBACK=1",
  "VALUE_OF_ALLOWLOOPBACK=1",
  "SET_RUNCONTROLINTERFACE=0"
)

$mostrar = @()
foreach ($a in $argumentos) {
  if ($a -like "VALUE_OF_PASSWORD=*") { $mostrar += ("VALUE_OF_PASSWORD=" + ("*" * $pass.Length)) } else { $mostrar += $a }
}

if (-not $Log) { $Log = Join-Path $env:TEMP "instalar-vnc-msiexec.log" }

if ($SoloPlan) {
  Di ("plan: msiexec " + ($mostrar -join " "))
  Di ("plan: registro de msiexec en " + $Log)
  Di "plan: despues miro el servicio, el puerto 5900 y que no haya regla de firewall de TightVNC"
  Fin 0 "plan revisado, no toque nada"
}

$fullLog = @($argumentos + @("/l*v", ('"' + $Log + '"')))
Di "instalando en silencio (esto tarda un poco)..."
$p = Start-Process -FilePath "msiexec.exe" -ArgumentList $fullLog -Wait -PassThru
$cod = $p.ExitCode
Di ("msiexec termino con codigo " + $cod + " (registro: " + $Log + ")")
if ($cod -ne 0 -and $cod -ne 3010) {
  Fin 13 ("msiexec fallo con codigo " + $cod + ". El registro esta en " + $Log)
}

# ---------- 5. lo que de verdad quedo ----------

$vivo = $false
for ($i = 0; $i -lt 20; $i++) {
  if (Escucha $Puerto) { $vivo = $true; break }
  Start-Sleep -Seconds 1
}

$svc = $null
try { $svc = Get-Service -Name $Servicio -ErrorAction SilentlyContinue } catch { }
$estadoSvc = "no existe"
if ($svc) { $estadoSvc = [string]$svc.Status }

$dirs = DireccionesQueEscuchan $Puerto
$dirsTexto = "ninguna"
if ($dirs.Count -gt 0) { $dirsTexto = ($dirs -join ", ") }

$reglas = ReglasDeFirewallDeTightVnc
Di ("servicio " + $Servicio + ": " + $estadoSvc)
Di ("puerto " + $Puerto + ": escucha=" + $vivo + " en " + $dirsTexto)
if ($reglas.Count -eq 0) {
  Di "firewall: no hay ninguna regla de TightVNC (bien, desde la red no entra)"
} else {
  Di ("OJO: hay " + $reglas.Count + " regla(s) de firewall de TightVNC: " + (($reglas | ForEach-Object { $_.DisplayName }) -join ", "))
}

if (-not $vivo) {
  Fin 14 ("instale pero el puerto " + $Puerto + " no escucha en 127.0.0.1 (servicio " + $Servicio + ": " + $estadoSvc + "). Mira el registro " + $Log)
}
if ($estadoSvc -ne "Running") {
  Fin 14 ("el puerto escucha pero el servicio " + $Servicio + " esta en estado " + $estadoSvc)
}

$aviso = ""
if ($reglas.Count -gt 0) { $aviso = " OJO: quedo una regla de firewall de TightVNC." }
Fin 0 ("TightVNC como servicio, escuchando en " + $dirsTexto + ":" + $Puerto + ", sin abrir reglas de firewall." + $aviso)
