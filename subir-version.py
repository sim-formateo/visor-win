#!/usr/bin/env python3
# Pone la version en los tres sitios donde tiene que decir lo mismo:
#   - atributos del ensamblado (lo que ve el portal como "ver")
#   - visor.iss (lo que usa el instalador y el nombre del archivo)
# Uso: python3 subir-version.py 2.2.0
import re, sys, io

v = sys.argv[1]
assert re.match(r'^\d+\.\d+\.\d+$', v), "la version tiene que ser x.y.z"

p = 'VisorAgente.cs'
s = io.open(p, encoding='utf-8').read()
s2 = re.sub(r'AssemblyVersion\("\d+\.\d+\.\d+"\)', 'AssemblyVersion("%s")' % v, s)
s2 = re.sub(r'AssemblyFileVersion\("\d+\.\d+\.\d+"\)', 'AssemblyFileVersion("%s")' % v, s2)
assert s2 != s or ('AssemblyVersion("%s")' % v) in s, "no encontre los atributos de version"
io.open(p, 'w', encoding='utf-8').write(s2)

p = 'visor.iss'
s = io.open(p, encoding='utf-8').read()
s2 = re.sub(r'#define MyAppVersion "[0-9.]+"', '#define MyAppVersion "%s"' % v, s)
assert s2 != s, "no encontre MyAppVersion en visor.iss"
io.open(p, 'w', encoding='utf-8').write(s2)

print("version puesta en %s" % v)
