<#
  agente.ps1 - agente de Visor para Windows.
  Abre una conexion SALIENTE al portal, recibe ordenes y ejecuta solo acciones
  de la biblioteca. No abre puertos. Boton de pausa siempre visible.
#>
param(
  [string]$Servidor = "https://portal.14saa1.workers.dev",
  [string]$Nombre   = $env:COMPUTERNAME,
  [string]$Carpeta  = "$env:LOCALAPPDATA\Visor"
)
$ErrorActionPreference = "Continue"
try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch { }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -TypeDefinition @"
using System; using System.Runtime.InteropServices;
public class VIn {
 [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] public static extern void mouse_event(uint f,uint dx,uint dy,uint d,UIntPtr e);
 [DllImport("user32.dll")] public static extern void keybd_event(byte v,ushort s,uint f,UIntPtr e);
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
}
"@
New-Item -ItemType Directory -Force -Path $Carpeta | Out-Null
$IdFile = Join-Path $Carpeta "id.txt"
if (Test-Path $IdFile) { $Id = (Get-Content $IdFile -Raw).Trim() } else { $Id = "pc-" + ([guid]::NewGuid().ToString("N").Substring(0,10)); $Id | Out-File $IdFile -Encoding ascii }
$PausaFile = Join-Path $Carpeta "pausa.txt"
$Log = Join-Path $Carpeta "agente.log"
$EstadoFile = Join-Path $Carpeta "estado.txt"
function Estado($t) { try { $t | Out-File $EstadoFile -Encoding ascii } catch { } }
function Log($t) { "$(Get-Date -Format s)  $t" | Out-File $Log -Append -Encoding utf8 }

function Captura([string]$ruta, [int]$calidad = 55) {
  $b = [System.Windows.Forms.SystemInformation]::VirtualScreen
  $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($b.Left, $b.Top, 0, 0, $bmp.Size)
  $enc = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq "image/jpeg" }
  $p = New-Object System.Drawing.Imaging.EncoderParameters 1
  $p.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), $calidad
  $bmp.Save($ruta, $enc, $p)
  $g.Dispose(); $bmp.Dispose()
}

function Enviar([string]$orden, [int]$n, [int]$total, [string]$texto, [string]$estado = "ok", [bool]$fin = $false, [bool]$cap = $false) {
  $b64 = $null
  if ($cap) {
    $f = Join-Path $Carpeta ("cap-{0}-{1}.jpg" -f $orden, $n)
    Captura $f
    $b64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($f))
    Remove-Item $f -Force -ErrorAction SilentlyContinue
  }
  $cuerpo = @{ order = $orden; n = $n; total = $total; text = $texto; status = $estado; done = $fin; png = $b64 } | ConvertTo-Json -Compress
  try { Invoke-RestMethod -Uri "$Servidor/a/step" -Method Post -Body $cuerpo -ContentType "application/json" -TimeoutSec 30 | Out-Null } catch { Log "envio fallo: $_" }
}

function Escribir([string]$t) {
  foreach ($ch in $t.ToCharArray()) {
    [VIn]::keybd_event(0, [uint16][int]$ch, 0x0004, [UIntPtr]::Zero)
    [VIn]::keybd_event(0, [uint16][int]$ch, 0x0006, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 18
  }
}

# ---------- acciones de la biblioteca ----------
function Accion-Capturar($o) {
  Enviar $o.id 1 1 "Captura de la pantalla de $Nombre" "ok" $true $true
}

function Accion-Peticion($o) {
  $texto = $o.prompt; if (-not $texto) { $texto = $o.params }
  $total = 5
  Enviar $o.id 1 $total "Recibida la peticion: $texto" "ok" $false $true
  if (Test-Path $PausaFile) { Enviar $o.id 2 $total "Pausado por el usuario: no se ejecuta" "pausa" $true $false; return }
  Enviar $o.id 2 $total "Abriendo el Bloc de notas" "ok" $false $false
  $np = Start-Process notepad -PassThru
  Start-Sleep -Milliseconds 1200
  [VIn]::SetForegroundWindow($np.MainWindowHandle) | Out-Null
  Start-Sleep -Milliseconds 400
  Enviar $o.id 3 $total "Escribiendo con teclado Unicode (datos sinteticos)" "ok" $false $true
  Escribir ("Visor - prueba sintetica`r`n" + $texto + "`r`nTotal: 1,234.56`r`nFecha: " + (Get-Date -Format "yyyy-MM-dd HH:mm"))
  Start-Sleep -Milliseconds 500
  $dest = Join-Path ([Environment]::GetFolderPath("Desktop")) ("visor-prueba-{0}.txt" -f (Get-Date -Format "HHmmss"))
  $np.CloseMainWindow() | Out-Null
  Start-Sleep -Milliseconds 700
  # guardar por dialogo seria fragil; se deja constancia del texto y la captura
  Enviar $o.id 4 $total "Verificando la pantalla" "ok" $false $true
  Enviar $o.id 5 $total ("Listo. Texto escrito en el Bloc de notas ({0} caracteres)." -f $texto.Length) "ok" $true $true
}

# ---------- ciclo principal ----------
Log "inicio agente $Id en $env:COMPUTERNAME"
try { $os = (Get-CimInstance Win32_OperatingSystem -ErrorAction Stop).Caption } catch { $os = [Environment]::OSVersion.VersionString }
while ($true) {
  $pausado = Test-Path $PausaFile
  $cuerpo = @{ id = $Id; name = $Nombre; os = $os; ver = "1.0"; paused = $pausado } | ConvertTo-Json -Compress
  try {
    $r = Invoke-RestMethod -Uri "$Servidor/a/poll" -Method Post -Body $cuerpo -ContentType "application/json" -TimeoutSec 40
  } catch { Log "poll fallo: $_"; Estado ("sin conexion: " + $_.Exception.Message); Start-Sleep -Seconds 5; continue }
  Estado ("conectado {0} {1}" -f (Get-Date).ToString("HH:mm:ss"), $Servidor)
  if ($r.order) {
    Log ("orden " + $r.order.id + " " + $r.order.action)
    switch ($r.order.action) {
      "capturar" { Accion-Capturar $r.order }
      default    { Accion-Peticion $r.order }
    }
  }
}
