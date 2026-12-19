# Voz, micrófono y tareas programadas

Lo que pidió el usuario, en sus palabras: dictar la orden y que la máquina la
ejecute sin escribir; que solo atienda cuando se le habla a él y no la plática de
alrededor; micrófono con barras de nivel mientras habla, con push-to-talk que corta
al soltar; y que lo que se repite quede guardado y se dispare solo o con un toque.

Costo: cero. Usa el motor de reconocimiento que ya trae Windows (`System.Speech`) y
el micrófono del equipo. No se manda audio a ningún servicio y no hay cuota.

## Cómo se usa

| Quiero | Cómo |
|---|---|
| Dar una orden hablando | Mantener **Ctrl+Alt+V**, hablar, soltar. Al soltar se ejecuta. |
| Lo mismo desde la ventana | Botón **Micrófono**: se mantiene apretado mientras se habla. |
| Que escuche sin apretar | Doble toque corto de Ctrl+Alt+V, o el botón **Escuchar**, o el menú de la bandeja. |
| Que deje de escuchar | Doble toque otra vez, o el mismo botón. |
| Saber que oyó | El aviso flotante dice "te escucho" mientras está apretado y "te oí" al ejecutar. El detalle queda en `%LOCALAPPDATA%\Visor\voz.txt`. |

## Solo atiende cuando se le habla

Hay dos caminos, y en los dos la decisión está escrita antes de ejecutar:

1. **Push-to-talk.** Si él está apretando el botón, es para el agente: se ejecuta lo
   dictado, con o sin palabra de activación.
2. **Escucha permanente.** Solo se ejecuta lo que empieza con la palabra de
   activación: "Visor ...", "Oye Visor ...", "Hey Visor ...". Todo lo demás se
   registra como "no me hablaron" y **no se toca nada**.

Además hay un umbral de confianza (0.45): si el motor no está seguro de lo que oyó,
no ejecuta y lo anota. La tabla completa de decisión se prueba en el flujo de
compilación con `--prueba-voz`, sin necesidad de micrófono.

## El motor de voz

Se usa el reconocedor instalado en Windows, primero uno en español. Si no hay ninguno
en español, el agente **no inventa**: deja la voz apagada, lo dice en `voz.txt` con el
motivo, y sigue funcionando todo lo demás. Para instalarlo, gratis, desde Windows:
**Configuración → Hora e idioma → Idioma y región → Agregar idioma → Español (México)**,
y en **Voz** agregar el paquete de voz de ese idioma.

`VisorAgente.exe --prueba-voz` imprime qué reconocedores hay en el equipo y la tabla
de decisión.

## Tareas programadas o repetitivas

Se crean hablando (o escribiendo la misma frase en el portal), con la palabra
"programa":

- `programa cada 30 minutos abre word`
- `programa a las 8:30 abre word`
- `programa de lunes a viernes a las 9:00 abre word`
- `programa los lunes a las 18:15 abre excel`

Y se administran igual:

- `lista las tareas` — qué hay programado
- `corre la tarea abre word` — la dispara en ese momento
- `borra la tarea abre word` — la quita

Se guardan en `%LOCALAPPDATA%\Visor\tareas.json`, así que sobreviven a reinicios del
programa y de la máquina. Un hilo propio revisa cada 15 segundos:

- una tarea **diaria** corre una sola vez al día, en su minuto;
- una de **cada N minutos** respeta el tiempo desde su última corrida;
- si el agente está en pausa u ocupado, esa vuelta se salta y se anota, no se encima.

Desde el menú de la bandeja, **Tareas programadas** lista las guardadas y cada una se
puede correr con un toque. Todo lo que corre queda en `%LOCALAPPDATA%\Visor\tareas.log`
con la hora y el resultado.

`VisorAgente.exe --prueba-tareas` prueba el reconocimiento de las frases, el guardado y
la vuelta a leer, la regla de una vez al día, la de cada N minutos y la de los días de
la semana.

## Dónde está en el código

- `VisorVoz.cs`: motor de voz, nivel real del micrófono, push-to-talk, la decisión de
  atender o no, y su prueba.
- `VisorTareas.cs`: el almacén de tareas, el reloj que las dispara, las frases para
  crearlas y su prueba.
- `VisorAgente.cs`: solo los enganches (arranque, barras del aviso, botones y menú).
