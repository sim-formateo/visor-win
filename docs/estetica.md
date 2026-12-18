# Estética de la interfaz

Aplica a todo lo que se construya: la app, el portal y la barra flotante.

## El estándar
Vidrio tipo iOS y macOS. Material translúcido con desenfoque real de lo que hay detrás, no un gris con transparencia.

## Reglas
1. Vidrio real. En Windows, SetWindowCompositionAttribute con acento acrílico, o DwmEnableBlurBehindWindow como respaldo. En web, backdrop-filter con desenfoque y saturación. Nunca un fondo semitransparente plano.
2. Profundidad. Esquinas bien redondeadas, borde superior de un píxel claro, sombra suave y amplia, nunca dura.
3. Tipografía. Una sola familia, pesos claros, jerarquía real de tamaños. Nada al mismo tamaño.
4. Botones. Cuatro estados: normal, hover, pressed y deshabilitado. Reacción en menos de 150 ms, hundido leve al presionar. Nunca un cambio de color seco.
5. Animaciones. Entre 120 y 250 ms, con curva de salida suave. Explican qué pasó; no adornan.
6. Estados del sistema. Reposo, escuchando, pensando, ejecutando y error, siempre visibles, cada uno con su color y su transición.
7. Movimiento vivo. Lo que está activo respira o late despacio. Lo inerte no se mueve.
8. Contraste. El texto sobre vidrio se lee siempre. Si el fondo es claro, el vidrio se oscurece lo suficiente.
9. Nada genérico. Si parece plantilla o panel de administración viejo, está mal.
10. Una sola familia visual. Barra flotante, app y portal comparten material, radios, tipografía y animaciones.

## Cómo se revisa
Con foto a tamaño real, en su resolución, con contenido detrás. Una tira recortada no sirve para juzgar material ni legibilidad.
