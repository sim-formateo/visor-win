<#
  widget.ps1 - widget de escritorio de Visor.

  Ventana compacta, sin bordes, siempre encima, con esquinas redondeadas y sombra.
  No instala nada ni toca el sistema: solo dibuja y muestra el estado del agente.

  Uso:  powershell -ExecutionPolicy Bypass -File widget.ps1 [-Estado "texto"]
#>
param([string]$Estado = "Agente listo")

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName PresentationFramework

[xml]$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Visor" WindowStyle="None" AllowsTransparency="True" Background="Transparent"
        Topmost="True" ShowInTaskbar="False" Width="380" Height="210"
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
        <RowDefinition Height="*"/>
      </Grid.RowDefinitions>
      <DockPanel Grid.Row="0" LastChildFill="False">
        <Ellipse DockPanel.Dock="Left" Width="10" Height="10" Fill="#37D67A" VerticalAlignment="Center" Margin="0,0,10,0"/>
        <TextBlock DockPanel.Dock="Left" Text="VISOR" Foreground="#EAF0FA" FontFamily="Segoe UI Semibold" FontSize="17" VerticalAlignment="Center"/>
        <TextBlock DockPanel.Dock="Left" Text="agente de vision y accion" Foreground="#7E90AC" FontFamily="Segoe UI" FontSize="11" VerticalAlignment="Bottom" Margin="10,0,0,3"/>
        <TextBlock x:Name="cerrar" DockPanel.Dock="Right" Text="&#x2715;" Foreground="#7E90AC" FontFamily="Segoe UI" FontSize="13" Cursor="Hand" VerticalAlignment="Center"/>
      </DockPanel>
      <Border Grid.Row="1" CornerRadius="10" Background="#111C2C" Margin="0,14,0,0" Padding="12,10,12,10">
        <StackPanel>
          <TextBlock Text="OBJETIVO" Foreground="#5E7A9C" FontFamily="Segoe UI" FontSize="9"/>
          <TextBlock x:Name="estado" Text="Agente listo" Foreground="#DCE6F5" FontFamily="Segoe UI" FontSize="13" TextWrapping="Wrap" Margin="0,4,0,0"/>
        </StackPanel>
      </Border>
      <StackPanel Grid.Row="2" Orientation="Horizontal" Margin="0,12,0,0">
        <Border CornerRadius="8" Background="#16324A" Padding="9,4,9,4" Margin="0,0,7,0">
          <TextBlock Text="ver" Foreground="#6FC3FF" FontFamily="Segoe UI" FontSize="11"/>
        </Border>
        <Border CornerRadius="8" Background="#173A2C" Padding="9,4,9,4" Margin="0,0,7,0">
          <TextBlock Text="actuar" Foreground="#5FE3A1" FontFamily="Segoe UI" FontSize="11"/>
        </Border>
        <Border CornerRadius="8" Background="#33294A" Padding="9,4,9,4" Margin="0,0,7,0">
          <TextBlock Text="verificar" Foreground="#B79BFF" FontFamily="Segoe UI" FontSize="11"/>
        </Border>
      </StackPanel>
      <TextBlock x:Name="hora" Grid.Row="3" Text="" Foreground="#5B6C86" FontFamily="Segoe UI" FontSize="10" VerticalAlignment="Bottom"/>
    </Grid>
  </Border>
</Window>
"@

$lector = New-Object System.Xml.XmlNodeReader $xaml
$win = [Windows.Markup.XamlReader]::Load($lector)

$txtEstado = $win.FindName("estado")
$txtHora = $win.FindName("hora")
$btnCerrar = $win.FindName("cerrar")

$txtEstado.Text = $Estado
$txtHora.Text = ("sesion iniciada {0}" -f (Get-Date).ToString("HH:mm"))

$win.Add_MouseLeftButtonDown({ $win.DragMove() })
$btnCerrar.Add_MouseLeftButtonDown({ $win.Close() })

$EstFile = Join-Path "$env:LOCALAPPDATA\Visor" "estado.txt"
$reloj = New-Object System.Windows.Threading.DispatcherTimer
$reloj.Interval = [TimeSpan]::FromSeconds(1)
$reloj.Add_Tick({
    $est = "sin datos del agente"
    try { if (Test-Path $EstFile) { $est = (Get-Content $EstFile -Raw).Trim() } } catch { }
    $txtHora.Text = ("agente {0} - equipo {1}" -f $est, $env:COMPUTERNAME)
})
$reloj.Start()

$win.ShowDialog() | Out-Null
