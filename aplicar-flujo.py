#!/usr/bin/env python3
# Mete la voz y las tareas al flujo de compilacion: referencias, archivos y las dos
# pruebas nuevas. Se corre una sola vez, despues de aplicar el parche de la vista en
# vivo, para que el build publique con todo dentro.
import io, sys

p = '.github/workflows/build.yml'
s = io.open(p, encoding='utf-8').read()
hechos = []

def cambio(nombre, viejo, nuevo):
    global s
    if viejo not in s:
        print("FALLO: no encontre '%s'" % nombre)
        sys.exit(1)
    s = s.replace(viejo, nuevo, 1)
    hechos.append(nombre)

cambio("rutas que disparan el flujo",
       '    paths:\n      - "VisorAgente.cs"\n      - "visor.iss"',
       '    paths:\n      - "VisorAgente.cs"\n      - "VisorVoz.cs"\n      - "VisorTareas.cs"\n      - "visor.iss"')

cambio("referencia a System.Speech",
       '          $wb = Buscar-Dll "WindowsBase"',
       '          $sp = Buscar-Dll "System.Speech"\n          $wb = Buscar-Dll "WindowsBase"')

cambio("comprobacion de System.Speech",
       '          foreach ($r in @($wb, $uia, $uiat)) { if (!$r -or !(Test-Path $r)) { throw "falta la referencia: \'$r\'" } }',
       '          foreach ($r in @($sp, $wb, $uia, $uiat)) { if (!$r -or !(Test-Path $r)) { throw "falta la referencia: \'$r\'" } }')

cambio("compilacion con voz y tareas",
       '            /r:"$wb" /r:"$uia" /r:"$uiat" /win32manifest:app.manifest VisorAgente.cs 2>&1 | Out-String',
       '            /r:"$sp" /r:"$wb" /r:"$uia" /r:"$uiat" /win32manifest:app.manifest VisorAgente.cs VisorVoz.cs VisorTareas.cs 2>&1 | Out-String')

cambio("pruebas nuevas",
       '      - name: Probar el recetario (carga y receta sin aplicacion instalada)',
       '''      - name: Probar la voz (la decision, sin microfono)
        # En el runner no hay microfono ni motor de voz: lo que se prueba es la tabla
        # de decision (cuando obedece y cuando no) y la escala del nivel. La parte de
        # hardware se informa y no bloquea.
        timeout-minutes: 3
        shell: pwsh
        run: |
          $f = Join-Path $env:LOCALAPPDATA 'Visor\\prueba-voz.txt'
          $p = Start-Process -FilePath .\\VisorAgente.exe -ArgumentList '--prueba-voz' -PassThru -Wait
          if (Test-Path $f) { Get-Content $f } else { throw "no se escribio prueba-voz.txt" }
          "### Voz" | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8
          if (Test-Path $f) { Get-Content $f | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8 }
          if ($p.ExitCode -ne 0) { throw "la prueba de voz fallo: la decision no es la que debe" }

      - name: Probar las tareas programadas
        timeout-minutes: 3
        shell: pwsh
        run: |
          $f = Join-Path $env:LOCALAPPDATA 'Visor\\prueba-tareas.txt'
          $p = Start-Process -FilePath .\\VisorAgente.exe -ArgumentList '--prueba-tareas' -PassThru -Wait
          if (Test-Path $f) { Get-Content $f } else { throw "no se escribio prueba-tareas.txt" }
          "### Tareas" | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8
          if (Test-Path $f) { Get-Content $f | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8 }
          if ($p.ExitCode -ne 0) { throw "la prueba de tareas fallo" }

      - name: Probar el recetario (carga y receta sin aplicacion instalada)''')

io.open(p, 'w', encoding='utf-8').write(s)
print("flujo actualizado: " + ", ".join(hechos))
