<#
  widget.ps1 - widget de escritorio de Visor.

  Ventana compacta, sin bordes, siempre encima. Muestra si el agente esta corriendo,
  si la tarea de inicio existe y cual fue el resultado de la ultima consulta al portal.
  Trae un boton para arrancar el agente a mano.

  Uso:  powershell -ExecutionPolicy Bypass -File widget.ps1
#>
param([string]$Estado = "Visor")

$ErrorActionPreference = "Continue"
Add-Type -AssemblyName PresentationFramework

[xml]$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Visor" WindowStyle="None" AllowsTransparency="True" Background="Transparent"
        Topmost="True" ShowInTaskbar="False" Width="380" Height="270"
        WindowStartupLocation="Manual" Left="70" Top="70" ResizeMode="NoResize">
  <Border CornerRadius="18" Margin="14">
    <Border.Background>
      <LinearGradientBrush StartPoint="0,0" EndPoint="1,1">
        <GradientStop Color="#0F1724" Offset="0"/>
        <GradientStop Color="#1B2942" Offset="1"/>
      </LinearGradientBrush>
    </Border.Background>
    <Border.Effect>
      <DropShadowEffect BlurRadius="26" ShadowDepth="7" Opacity="0.45" Color="#000000"/>
    </Border.Effect>
    <Grid Margin="20,16,20,16">
      <Grid.RowDefinitions>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="*"/>
      </Grid.RowDefinitions>
      <DockPanel Grid.Row="0" LastChildFill="False">
        <Ellipse x:Name="punto" DockPanel.Dock="Left" Width="10" Height="10" Fill="#C98A00" VerticalAlignment="Center" Margin="0,0,10,0"/>
        <TextBlock DockPanel.Dock="Left" Text="VISOR" Foreground="#EAF0FA" FontFamily="Segoe UI Semibold" FontSize="17" VerticalAlignment="Center"/>
        <TextBlock DockPanel.Dock="Left" Text="agente de vision y accion" Foreground="#7E90AC" FontFamily="Segoe UI" FontSize="11" VerticalAlignment="Bottom" Margin="10,0,0,3"/>
        <TextBlock x:Name="cerrar" DockPanel.Dock="Right" Text="&#x2715;" Foreground="#7E90AC" FontFamily="Segoe UI" FontSize="13" Cursor="Hand" VerticalAlignment="Center"/>
      </DockPanel>
      <Border Grid.Row="1" CornerRadius="10" Background="#111C2C" Margin="0,14,0,0" Padding="12,10,12,10">
        <StackPanel>
          <TextBlock Text="AGENTE" Foreground="#5E7A9C" FontFamily="Segoe UI" FontSize="9"/>
          <TextBlock x:Name="estado" Text="revisando" Foreground="#DCE6F5" FontFamily="Segoe UI" FontSize="13" TextWrapping="Wrap" Margin="0,4,0,0"/>
          <TextBlock x:Name="diag" Text="" Foreground="#8FA6C4" FontFamily="Segoe UI" FontSize="10" TextWrapping="Wrap" Margin="0,4,0,0"/>
        </StackPanel>
      </Border>
      <Border Grid.Row="2" CornerRadius="10" Background="#111C2C" Margin="0,10,0,0" Padding="12,8,12,8">
        <StackPanel>
          <TextBlock Text="PORTAL" Foreground="#5E7A9C" FontFamily="Segoe UI" FontSize="9"/>
          <TextBlock x:Name="poll" Text="sin datos todavia" Foreground="#DCE6F5" FontFamily="Segoe UI" FontSize="12" TextWrapping="Wrap" Margin="0,4,0,0"/>
        </StackPanel>
      </Border>
      <Border Grid.Row="3" CornerRadius="9" Background="#1D4ED8" Margin="0,10,0,0" Padding="0,7,0,7" Cursor="Hand">
        <TextBlock x:Name="arrancar" Text="Arrancar agente" Foreground="#FFFFFF" FontFamily="Segoe UI Semibold" FontSize="12" HorizontalAlignment="Center"/>
      </Border>
      <TextBlock x:Name="hora" Grid.Row="4" Text="" Foreground="#5B6C86" FontFamily="Segoe UI" FontSize="10" VerticalAlignment="Bottom" Margin="0,8,0,0"/>
    </Grid>
  </Border>
</Window>
"@

$lector = New-Object System.Xml.XmlNodeReader $xaml
$win = [Windows.Markup.XamlReader]::Load($lector)

$txtEstado = $win.FindName("estado")
$txtDiag = $win.FindName("diag")
$txtPoll = $win.FindName("poll")
$txtHora = $win.FindName("hora")
$btnCerrar = $win.FindName("cerrar")
$btnArrancar = $win.FindName("arrancar")
$punto = $win.FindName("punto")
$conv = New-Object Windows.Media.BrushConverter

$Carpeta = Join-Path $env:LOCALAPPDATA "Visor"
$EstFile = Join-Path $Carpeta "estado.txt"
$ResFile = Join-Path $Carpeta "resultado.txt"
$Agente = Join-Path $Carpeta "agente.ps1"
$Tarea = "Visor agente"

function AgenteCorriendo {
  try {
    $p = Get-CimInstance Win32_Process -Filter "Name='powershell.exe' OR Name='pwsh.exe'" -ErrorAction Stop |
         Where-Object { $_.CommandLine -like "*agente.ps1*" }
    return [bool]$p
  } catch { return $false }
}
function TareaExiste {
  try {
    $null = schtasks /Query /TN "$Tarea" 2>&1
    return ($LASTEXITCODE -eq 0)
  } catch { return $false }
}
function Arrancar {
  $ps = Join-Path $env:SystemRoot "System32\WindowsPowerShell\v1.0\powershell.exe"
  if (TareaExiste) { try { schtasks /Run /TN "$Tarea" | Out-Null } catch { } }
  Start-Sleep -Milliseconds 700
  if (-not (AgenteCorriendo)) {
    $args2 = '-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "' + $Agente + '"'
    try { Start-Process -FilePath $ps -ArgumentList $args2 -WindowStyle Hidden } catch { }
  }
  Start-Sleep -Milliseconds 500
  Pintar
}
function Pintar {
  $corre = AgenteCorriendo
  $hayTarea = TareaExiste
  if ($corre) {
    $txtEstado.Text = "corriendo"
    $txtEstado.Foreground = $conv.ConvertFromString("#5FE3A1")
    $punto.Fill = $conv.ConvertFromString("#37D67A")
  } else {
    $txtEstado.Text = "detenido"
    $txtEstado.Foreground = $conv.ConvertFromString("#FFB4B4")
    $punto.Fill = $conv.ConvertFromString("#C98A00")
  }
  $t = "tarea de inicio: no existe"
  if ($hayTarea) { $t = "tarea de inicio: registrada" }
  if (-not (Test-Path $Agente)) { $t = "no encuentro agente.ps1 en " + $Carpeta }
  $r = ""
  try { if (Test-Path $ResFile) { $r = " - " + (Get-Content $ResFile -Raw).Trim() } } catch { }
  $txtDiag.Text = ($t + $r)
  $e = "sin datos todavia"
  try { if (Test-Path $EstFile) { $e = (Get-Content $EstFile -Raw).Trim() } } catch { }
  $txtPoll.Text = $e
  $txtHora.Text = ("equipo {0} - {1}" -f $env:COMPUTERNAME, (Get-Date).ToString("HH:mm:ss"))
}

$win.Add_MouseLeftButtonDown({ $win.DragMove() })
$btnCerrar.Add_MouseLeftButtonDown({ $win.Close() })
$btnArrancar.Add_MouseLeftButtonDown({ Arrancar })

Pintar
$reloj = New-Object System.Windows.Threading.DispatcherTimer
$reloj.Interval = [TimeSpan]::FromSeconds(3)
$reloj.Add_Tick({ Pintar })
$reloj.Start()

$win.ShowDialog() | Out-Null
