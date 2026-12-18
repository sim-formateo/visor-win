$dir = Join-Path $env:LOCALAPPDATA "Visor"
schtasks /Delete /TN "Visor agente" /F 2>$null | Out-Null
schtasks /Delete /TN "Visor widget" /F 2>$null | Out-Null
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" | Where-Object { $_.CommandLine -like "*Visor*" } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Visor desinstalado." -ForegroundColor Green
Read-Host "Presiona Enter para cerrar"
