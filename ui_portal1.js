import { TEMA, CSS } from "./ui_tema.js";
export const P1 = `<!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Visor</title><meta name="theme-color" content="#0b1220"><meta name="apple-mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-status-bar-style" content="black-translucent"><meta name="apple-mobile-web-app-title" content="Visor"><link rel="manifest" href="/manifest.webmanifest"><link rel="icon" href="/favicon.ico"><link rel="apple-touch-icon" href="/icon-180.png">` + TEMA + CSS + `</head><body>
<header><div class="marca"><span class="punto" id="punto"></span><h1>Visor</h1></div><div style="display:flex;align-items:center;gap:8px"><span class="estado" id="estado">sin máquinas</span><button class="tema" id="btnTema" aria-label="Cambiar tema">☾</button></div></header>
<div class="card"><label>Petición</label><textarea id="prompt" placeholder="Escribe o dicta lo que quieres que haga la máquina"></textarea><div class="fila"><select id="agent" aria-label="Máquina"></select></div></div>
<div class="card"><label>Máquinas</label><div id="agents"><div class="small">Buscando…</div></div></div>
<div class="card"><label>Ejecuciones</label><div id="orders"><div class="small">Sin ejecuciones todavía.</div></div></div>
<div class="barra"><button class="mic" id="mic" aria-label="Dictar">🎙</button><button class="sec" id="cap" style="flex:0 0 auto;padding:15px 14px">Capturar</button><button class="env" id="run">Ejecutar</button></div>
;
