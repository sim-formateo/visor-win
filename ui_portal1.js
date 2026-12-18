export const P1 = `<!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Visor</title><meta name="theme-color" content="#0b1220"><meta name="apple-mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-status-bar-style" content="black-translucent"><meta name="apple-mobile-web-app-title" content="Visor"><link rel="manifest" href="/manifest.webmanifest"><link rel="icon" href="/favicon.ico"><link rel="apple-touch-icon" href="/icon-180.png"><script>(function(){var t=localStorage.getItem('visor-tema')||(window.matchMedia('(prefers-color-scheme: light)').matches?'claro':'obscuro');document.documentElement.setAttribute('data-tema',t);var st=window.navigator.standalone===true||window.matchMedia('(display-mode: standalone)').matches;if(!st){document.documentElement.style.setProperty('--extra','24px')}})();</script>
<style>:root{--bg:#0b1220;--card:#131d2e;--card2:#0d1626;--borde:#1f2c42;--txt:#e8eef8;--txt2:#8ba0bd;--pri:#2f6df6;--ok:#37d67a;--warn:#c98a00;--extra:0px}
html[data-tema="claro"]{--bg:#f4f7fb;--card:#ffffff;--card2:#eef2f8;--borde:#dbe3ee;--txt:#101828;--txt2:#5b6b82;--pri:#1f5fe0;--ok:#12855a;--warn:#a86900}html[data-tema="claro"] .barra{background:rgba(255,255,255,.5);border-color:rgba(16,24,40,.1);box-shadow:0 12px 30px rgba(16,24,40,.16),inset 0 1px 0 rgba(255,255,255,.75)}
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
html,body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif}
body{padding:calc(env(safe-area-inset-top) + 10px) 14px calc(env(safe-area-inset-bottom) + var(--extra) + 108px);max-width:560px;margin:0 auto}
header{display:flex;align-items:center;justify-content:space-between;gap:10px;margin:0 0 14px}
.marca{display:flex;align-items:center;gap:9px;min-width:0}
.punto{width:9px;height:9px;border-radius:50%;background:var(--ok);flex:0 0 auto}
h1{font-size:17px;margin:0;letter-spacing:.3px;white-space:nowrap}
.estado{font-size:11px;color:var(--txt2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.card{background:var(--card);border:1px solid var(--borde);border-radius:16px;padding:14px;margin-bottom:12px}
label{display:block;font-size:10px;letter-spacing:.7px;color:var(--txt2);text-transform:uppercase;margin-bottom:7px}
textarea,select{width:100%;background:var(--card2);border:1px solid var(--borde);border-radius:12px;color:var(--txt);padding:13px;font-size:15px;font-family:inherit}
textarea{min-height:96px;resize:vertical;line-height:1.35}
select{appearance:none;font-size:14px;padding-right:34px}
.maq{display:flex;align-items:center;justify-content:space-between;gap:10px;padding:10px 0;border-bottom:1px solid var(--borde)}
.maq:last-child{border-bottom:0}
.pill{font-size:10px;padding:3px 8px;border-radius:99px;background:var(--card2);color:var(--txt2);white-space:nowrap}
.pill.on{background:rgba(55,214,122,.16);color:var(--ok)}
.pill.pausa{background:rgba(201,138,0,.18);color:var(--warn)}
.barra{position:fixed;left:10px;right:10px;bottom:calc(env(safe-area-inset-bottom) + var(--extra) + 8px);display:flex;gap:6px;padding:7px;border-radius:26px;background:rgba(16,26,42,.42);backdrop-filter:blur(30px) saturate(190%);-webkit-backdrop-filter:blur(30px) saturate(190%);border:1px solid rgba(255,255,255,.16);box-shadow:0 12px 36px rgba(0,0,0,.4),inset 0 1px 0 rgba(255,255,255,.14);z-index:20;max-width:536px;margin:0 auto}
.acc{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:3px;background:transparent;border:0;color:var(--txt2);font-size:10px;font-weight:600;padding:8px 4px;border-radius:20px;font-family:inherit}
.acc svg{width:22px;height:22px;stroke:currentColor;fill:none;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round}
.acc.act{background:linear-gradient(180deg,rgba(59,120,255,.96),rgba(31,95,224,.96));color:#fff;box-shadow:inset 0 1px 0 rgba(255,255,255,.28),0 6px 16px rgba(31,95,224,.38)}
.acc:disabled{opacity:.4}
.pill.aviso{background:rgba(201,138,0,.18);color:var(--warn)}
.acc.rec{background:#c0392b;color:#fff}
button.tema{background:var(--card2);color:var(--txt);border-radius:10px;padding:8px 11px;font-size:14px;flex:0 0 auto;border:0}
.step{display:flex;gap:9px;padding:9px 0;border-bottom:1px solid var(--borde);font-size:13px}
.step:last-child{border-bottom:0}
.n{width:20px;height:20px;border-radius:6px;background:var(--card2);color:var(--txt2);font-size:10px;display:flex;align-items:center;justify-content:center;flex:0 0 auto}
img.cap{width:100%;border-radius:11px;margin-top:8px;border:1px solid var(--borde);display:block}
.ord{border:1px solid var(--borde);border-radius:13px;padding:11px;margin-bottom:10px;background:var(--card2)}
.ord h3{margin:0 0 3px;font-size:13px;display:flex;justify-content:space-between;gap:8px;align-items:center}
.small{font-size:11px;color:var(--txt2)}
</style></head><body>` + `<header><div class="marca"><span class="punto" id="punto"></span><h1>Visor</h1></div><div style="display:flex;align-items:center;gap:8px"><span class="estado" id="estado">sin máquinas</span><button class="tema" id="btnTema" aria-label="Cambiar tema">☾</button></div></header>
<div class="card"><label>Petición</label><textarea id="prompt" placeholder="Escribe o dicta lo que quieres que haga la máquina"></textarea><div style="margin-top:10px"><select id="agent" aria-label="Máquina"></select></div></div>
<div class="card"><label>Máquinas</label><div id="agents"><div class="small">Buscando…</div></div></div>
<div class="card"><label>Ejecuciones</label><div id="orders"><div class="small">Sin ejecuciones todavía.</div></div></div>
<div class="barra"><button class="acc" id="mic" aria-label="Dictar"><svg viewBox="0 0 24 24"><rect x="9" y="2.6" width="6" height="11.4" rx="3"/><path d="M5.2 11.4a6.8 6.8 0 0 0 13.6 0"/><path d="M12 18.2V21"/><path d="M8.6 21h6.8"/></svg><span>Dictar</span></button><button class="acc" id="cap" aria-label="Capturar"><svg viewBox="0 0 24 24"><path d="M3.6 8.4h3.2l1.7-2.1h6.9l1.7 2.1h3.3v10.4H3.6z"/><circle cx="12" cy="13.4" r="3.3"/></svg><span>Capturar</span></button><button class="acc act" id="run" aria-label="Ejecutar"><svg viewBox="0 0 24 24"><path d="M8 5.2l11.2 6.8L8 18.8z"/></svg><span>Ejecutar</span></button></div>
`;
