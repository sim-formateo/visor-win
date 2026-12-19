# Reglas de criterio del agente

Lo que el agente hace solo y lo que no. Esto es lo que se revisa: no es prosa de
un prompt, es la tabla con la que el código clasifica cada paso **antes** de
ejecutarlo (`NivelDe` en `VisorAgente.cs`).

## Nivel 1: actúa solo, no pregunta

- Cerrar diálogos y avisos que estorban en el camino.
- Quitar pantallas de novedades, tips y publicidad de las aplicaciones.
- Abrir y cerrar programas.
- Navegar menús.
- Escribir en un documento.
- Guardar lo que ya se pidió guardar.
- Desplazarse dentro de una ventana.

Si el paso está en la receta y no cambia nada irreversible, se hace.

## Nivel 2: pregunta siempre y se detiene

- Borrar cualquier cosa: archivos, correos, mensajes, fotos, filas.
- Enviar algo a alguien.
- Instalar o desinstalar.
- Tocar cuentas, contraseñas, permisos o privacidad.
- Cualquier cosa con dinero.
- Cerrar una ventana o un documento con cambios sin guardar.

Ahí se para y pregunta con una línea clara, no con un menú.

## Nivel 3: lo abierto es suyo

Un documento o una ventana con trabajo del usuario no se cierra ni se mueve
aunque estorbe. Si estorbe, se minimiza o se mueve; no se cierra.

## Patrones normales de Windows

El agente reconoce estos y no se atraganta con ellos. Cada uno tiene su receta,
no se improvisa:

| Patrón | Respuesta correcta | Receta |
|---|---|---|
| "¿Quieres guardar los cambios?" | Pulsar Guardar, porque guardar ya se pidió | `windows-guardar-cambios` |
| Aviso, novedad, tip o publicidad | Pulsar Cerrar, Aceptar, Ahora no o Más tarde | `windows-cerrar-aviso` |
| Aviso de licencia o privacidad al abrir Word | Aceptar y seguir | `word-primera-vez` |
| Pantalla de inicio de Word con plantillas | Elegir "Documento en blanco" | `word-documento-nuevo` |
| "¿Seguro que quieres salir?" con trabajo sin guardar | Se detiene y pregunta (nivel 2) | ninguna: lo decide la persona |
