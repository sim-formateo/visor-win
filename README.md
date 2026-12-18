# Visor

Agente de escritorio para Windows: ve la pantalla, ejecuta acciones por nombre y se controla desde un panel web.

## Componentes

- `VisorAgente.cs`: el agente. Un solo ejecutable con ventana visible; captura, lee el arbol de accesibilidad, abre apps por nombre, escribe, pulsa y arrastra.
- `visor.iss`: instalador de Inno Setup.
- `worker2.js`, `api2.js`, `lib2.js`, `ui_login.js`, `ui_portal1.js`, `ui_portal2.js`, `ui_tema.js`: el panel y la API, en Cloudflare Workers con KV.
- `.github/workflows/build.yml`: compila, prueba e instala en un runner de Windows y publica el instalador en un release.

## Reglas del proyecto

- [Estetica de la interfaz](docs/estetica.md): vidrio tipo iOS y macOS, y las diez reglas que aplican a la barra flotante, la app y el panel.
