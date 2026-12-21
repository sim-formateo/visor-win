# Excel: como se hace cada cosa

Esto es el catalogo que el planificador tiene que usar en vez de improvisar. Cada
cosa dice el paso exacto y como se comprueba que quedo hecha. Si el planificador no
sabe que paso usar, la respuesta es esta tabla, no una idea.

Los pasos van en la orden como `{"tipo": "office_escribir", "app": "excel", ...}`.
Los campos que importan:

| campo   | que es                                                        |
|---------|---------------------------------------------------------------|
| `app`   | `excel`, `word` o `powerpoint`                                |
| `texto` | lo que se escribe. Si empieza con `=` es FORMULA              |
| `celda` | la celda exacta, como `B15` o `A1:C3`                          |
| `modo`  | `nuevo` (documento nuevo si el abierto ya trae texto) o `agregar` |

## Escribir texto en una celda

Orden: "escribe Luis en la celda B15"

```
{"tipo": "office_escribir", "app": "excel", "texto": "Luis", "celda": "B15"}
```

- Se escribe en B15, no en la primera fila libre. Sin `celda` el agente usa la
  primera fila vacia de la columna A, que es lo que hacia antes y por eso caia donde
  queria.
- Comprobacion: el agente lee de vuelta la celda y el paso dice la celda y el texto.
  Si la celda no existe o no se puede abrir, el paso falla con el motivo.

## Escribir una formula

Orden: "haz la suma 1+1 con formula" / "pon en B15 la formula =SUMA(A1:A10)"

```
{"tipo": "office_escribir", "app": "excel", "texto": "=1+1", "celda": "B15"}
{"tipo": "office_escribir", "app": "excel", "texto": "=SUMA(A1:A10)", "celda": "B15"}
```

- La regla es una sola: **si el texto empieza con `=`, es formula**. Se pone en
  `.Formula`, no como texto. Asi `=1+1` deja 2 en la celda, y no el texto "1+1".
- Comprobacion: el agente lee `.Formula` de la celda y exige que empiece con `=`.
  Si quedo texto, el paso falla: "pedi la formula ... y la celda quedo con ...".
  El paso, cuando sale bien, dice la celda, la formula y lo que muestra.

## Sumar sin formula

Orden: "suma 1+1". Es una cuenta, no una formula: el planificador debe calcular el
resultado (2) y escribir `2`, o pedir la formula si el usuario dijo "con formula".
Escribir "1" y "1" en dos celdas no es sumar.

## Leer lo que hay en una celda o un rango

```
{"tipo": "office_leer", "app": "excel", "celda": "B15"}
```

- Devuelve el texto que muestra la celda. Para una formula, el valor calculado.

## Cuando el libro ya esta abierto

- El agente usa el libro que ya esta abierto y el documento activo: no abre otro.
- Si la orden es "abre Excel y escribe ...", el paso de abrir reutiliza la ventana si
  ya hay una. Abrir un segundo Excel fue un defecto: se escribia en el de atras.

## Cuando la orden no dice la celda

- Si el usuario no dice celda, se usa la primera fila vacia de la columna A y el paso
  lo dice. Si la orden dice "en la celda X" o "en X15", ese valor va en `celda` tal
  cual, sin inventar hojas: si la celda no existe en la hoja activa, el paso falla y
  lo dice, en vez de escribir en otra parte.

## Lo que el agente NO hace solo

- No borra hojas, no cambia formulas existentes y no toca libros que no abrio el, si
  la orden no lo dice. Eso se pregunta.
