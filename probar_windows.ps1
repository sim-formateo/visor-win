<#
  probar_windows.ps1 — prueba en 30 segundos que el backend de Visor funciona en ESTA Windows.

  No instala nada y no toca nada del sistema. Hace esto:
    1. Crea una ventana propia con un campo de texto.
    2. Captura la pantalla antes (GDI, igual que el agente).
    3. Hace clic dentro del campo con el ratón (SetCursorPos + mouse_event).
    4. Escribe con Unicode (keybd_event con KEYEVENTF_UNICODE), sin depender del teclado.
    5. Captura después y verifica por dos vías: el texto del control y los píxeles.

  Deja las capturas y un resultado.json en la carpeta de salida, para mandarlos de vuelta.

  Uso:  powershell -ExecutionPolicy Bypass -File probar_windows.ps1
#>
param([string]$Salida = "$env:USERPROFILE\visor-prueba")

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public class VisorInp {
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, ushort scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
}
"@

New-Item -ItemType Directory -Force -Path $Salida | Out-Null
$res = [ordered]@{
    fecha   = (Get-Date).ToString("s")
    equipo  = $env:COMPUTERNAME
    usuario = $env:USERNAME
    windows = (Get-CimInstance Win32_OperatingSystem).Caption
}

function Captura([string]$ruta) {
    $b = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($b.Left, $b.Top, 0, 0, $bmp.Size)
    $bmp.Save($ruta, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    return @{ w = $b.Width; h = $b.Height; x = $b.Left; y = $b.Top }
}

Write-Host "1/6 Creando la ventana de prueba"
$form = New-Object System.Windows.Forms.Form
$form.Text = "Visor - prueba de vision y accion"
$form.Width = 660
$form.Height = 340
$form.StartPosition = "Manual"
$form.Left = 140
$form.Top = 140
$form.TopMost = $true
$lbl = New-Object System.Windows.Forms.Label
$lbl.Left = 40; $lbl.Top = 30; $lbl.Width = 560; $lbl.Height = 30
$lbl.Text = "Visor: si este campo se llena solo, la vision y la accion funcionan."
$txt = New-Object System.Windows.Forms.TextBox
$txt.Left = 40; $txt.Top = 80; $txt.Width = 560; $txt.Height = 44
$txt.Font = New-Object System.Drawing.Font("Segoe UI", 16)
$form.Controls.Add($lbl)
$form.Controls.Add($txt)
$form.Show()
[System.Windows.Forms.Application]::DoEvents()
Start-Sleep -Milliseconds 900

Write-Host "2/6 Capturando la pantalla"
$geo = Captura (Join-Path $Salida "1-antes.png")
$res.pantalla = "$($geo.w)x$($geo.h)"
$rect = $form.Bounds
$res.ventana = "$($rect.Width)x$($rect.Height) en $($rect.X),$($rect.Y)"

Write-Host "3/6 Haciendo clic dentro del campo"
$pt = $form.PointToScreen((New-Object System.Drawing.Point(220, 100)))
[VisorInp]::SetForegroundWindow($form.Handle) | Out-Null
Start-Sleep -Milliseconds 350
[VisorInp]::SetCursorPos($pt.X, $pt.Y) | Out-Null
Start-Sleep -Milliseconds 200
[VisorInp]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
[VisorInp]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 350

Write-Host "4/6 Escribiendo con Unicode"
$esperado = "Visor ninyo: aeiou 123"
foreach ($ch in $esperado.ToCharArray()) {
    [VisorInp]::keybd_event(0, [uint16][int]$ch, 0x0004, [UIntPtr]::Zero)
    [VisorInp]::keybd_event(0, [uint16][int]$ch, 0x0006, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 30
}
[System.Windows.Forms.Application]::DoEvents()
Start-Sleep -Milliseconds 700

Write-Host "5/6 Verificando"
$res.esperado = $esperado
$res.obtenido = $txt.Text
$res.texto_ok = ($txt.Text -eq $esperado)
Captura (Join-Path $Salida "2-despues.png") | Out-Null
$form.Close()

$b1 = New-Object System.Drawing.Bitmap (Join-Path $Salida "1-antes.png")
$b2 = New-Object System.Drawing.Bitmap (Join-Path $Salida "2-despues.png")
$cambio = 0
$total = 0
$x0 = [math]::Max(0, $rect.X); $y0 = [math]::Max(0, $rect.Y)
$x1 = [math]::Min($b1.Width - 1, $rect.X + $rect.Width)
$y1 = [math]::Min($b1.Height - 1, $rect.Y + $rect.Height)
for ($y = $y0; $y -le $y1; $y += 6) {
    for ($x = $x0; $x -le $x1; $x += 6) {
        $total = $total + 1
        if ($b1.GetPixel($x, $y).ToArgb() -ne $b2.GetPixel($x, $y).ToArgb()) { $cambio = $cambio + 1 }
    }
}
$b1.Dispose(); $b2.Dispose()
$res.pixeles_distintos_pct = [math]::Round(100.0 * $cambio / [math]::Max($total, 1), 2)
$res.captura_ok = ($res.pixeles_distintos_pct -gt 0.05)

Write-Host "6/6 Resultado"
if ($res.texto_ok -and $res.captura_ok) { $res.resultado = "PASA" } else { $res.resultado = "FALLA" }
$res | ConvertTo-Json -Depth 4 | Out-File -FilePath (Join-Path $Salida "resultado.json") -Encoding utf8

Write-Host ""
Write-Host ("  captura:        {0}  ({1})" -f $res.pantalla, $(if ($res.captura_ok) { "ok, la pantalla cambio" } else { "sin cambios" }))
Write-Host ("  clic y teclado: {0}  (esperado: {1})" -f $(if ($res.texto_ok) { "ok" } else { "distinto" }), $esperado)
Write-Host ("  leido:          {0}" -f $res.obtenido)
Write-Host ("  pixeles:        {0}% distintos dentro de la ventana" -f $res.pixeles_distintos_pct)
Write-Host ""
Write-Host ("  RESULTADO: {0}" -f $res.resultado) -ForegroundColor $(if ($res.resultado -eq "PASA") { "Green" } else { "Red" })
Write-Host ("  Evidencia en: {0}" -f $Salida)
