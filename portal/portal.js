import { manejarAprender } from "./aprender.js";

var __defProp = Object.defineProperty;
var __name = (target, value) => __defProp(target, "name", { value, configurable: true });

// portal.js
var TEMA = `<script>(function(){var t=(localStorage.getItem('visor-tema2')||'claro');document.documentElement.setAttribute('data-tema',t);})();<\/script>`;
var CSS = `<style>
:root{--bg:#0b1220;--card:#131d2e;--card2:#0d1626;--borde:#1f2c42;--txt:#e8eef8;--txt2:#8ba0bd;--pri:#2f6df6;--ok:#37d67a;--warn:#c98a00}
html[data-tema="claro"]{--bg:#f4f7fb;--card:#ffffff;--card2:#eef2f8;--borde:#dbe3ee;--txt:#101828;--txt2:#5b6b82;--pri:#1f5fe0;--ok:#12855a;--warn:#a86900}
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
html,body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif}
body{padding:calc(env(safe-area-inset-top) + 10px) 14px calc(env(safe-area-inset-bottom) + 92px);max-width:560px;margin:0 auto}
header{display:flex;align-items:center;justify-content:space-between;gap:10px;margin:0 0 14px}
.marca{display:flex;align-items:center;gap:9px;min-width:0}
.punto{width:9px;height:9px;border-radius:50%;background:var(--ok);flex:0 0 auto}
h1{font-size:17px;margin:0;letter-spacing:.3px;white-space:nowrap}
.estado{font-size:11px;color:var(--txt2);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.card{background:var(--card);border:1px solid var(--borde);border-radius:16px;padding:14px;margin-bottom:12px}
label{display:block;font-size:10px;letter-spacing:.7px;color:var(--txt2);text-transform:uppercase;margin-bottom:7px}
textarea,select{width:100%;background:var(--card2);border:1px solid var(--borde);border-radius:12px;color:var(--txt);padding:13px;font-size:15px;font-family:inherit}
textarea{min-height:96px;resize:vertical;line-height:1.35}
select{appearance:none;font-size:14px;padding-right:34px;background-image:linear-gradient(45deg,transparent 50%,var(--txt2) 50%),linear-gradient(135deg,var(--txt2) 50%,transparent 50%);background-position:calc(100% - 18px) 55%,calc(100% - 13px) 55%;background-size:5px 5px,5px 5px;background-repeat:no-repeat}
.fila{display:flex;gap:8px;align-items:center;margin-top:10px}
.maq{display:flex;align-items:center;justify-content:space-between;gap:10px;padding:10px 0;border-bottom:1px solid var(--borde)}
.maq:last-child{border-bottom:0}
.pill{font-size:10px;padding:3px 8px;border-radius:99px;background:var(--card2);color:var(--txt2);white-space:nowrap}
.pill.on{background:rgba(55,214,122,.16);color:var(--ok)}
.pill.pausa{background:rgba(201,138,0,.18);color:var(--warn)}
.barra{position:fixed;left:0;right:0;bottom:0;padding:10px 14px calc(env(safe-area-inset-bottom) + 10px);background:color-mix(in srgb,var(--bg) 88%,transparent);backdrop-filter:blur(12px);border-top:1px solid var(--borde);display:flex;gap:10px;z-index:9}
.barra .env{flex:1}
button{border:0;border-radius:14px;font-size:15px;font-weight:600;color:#fff;background:var(--pri);padding:15px;font-family:inherit}
button.sec{background:var(--card2);color:var(--txt)}
button.mic{flex:0 0 58px;height:54px;font-size:21px;background:var(--card2);color:var(--txt);display:flex;align-items:center;justify-content:center}
button.mic.rec{background:#c0392b;color:#fff}
button.tema{background:var(--card2);color:var(--txt);border-radius:10px;padding:8px 11px;font-size:14px;font-weight:500;flex:0 0 auto}
.step{display:flex;gap:9px;padding:9px 0;border-bottom:1px solid var(--borde);font-size:13px}
.step:last-child{border-bottom:0}
.n{width:20px;height:20px;border-radius:6px;background:var(--card2);color:var(--txt2);font-size:10px;display:flex;align-items:center;justify-content:center;flex:0 0 auto}
img.cap{width:100%;border-radius:11px;margin-top:8px;border:1px solid var(--borde);display:block}
.ord{border:1px solid var(--borde);border-radius:13px;padding:11px;margin-bottom:10px;background:var(--card2)}
.ord h3{margin:0 0 3px;font-size:13px;display:flex;justify-content:space-between;gap:8px;align-items:center}
.small{font-size:11px;color:var(--txt2)}
.oculto{display:none}
</style>`;
var LOGIN = `<!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Visor</title><meta name="theme-color" content="#0b1220"><meta name="apple-mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-status-bar-style" content="black-translucent"><meta name="apple-mobile-web-app-title" content="Visor"><link rel="manifest" href="/manifest.webmanifest"><link rel="icon" href="/favicon.ico"><link rel="apple-touch-icon" href="/icon-180.png">` + TEMA + CSS + `</head><body style="padding-bottom:24px"><div style="min-height:70vh;display:flex;flex-direction:column;justify-content:center"><div class="card" style="padding:24px"><img src="/icon-180.png" width="56" height="56" alt="" style="border-radius:15px;display:block;margin-bottom:14px"><h1 style="font-size:20px;margin:0 0 4px">Visor</h1><p class="small" style="margin:0 0 18px">Acceso al panel de agentes</p><label>Clave de acceso</label><input id="pw" type="password" autocomplete="current-password" style="width:100%;background:var(--card2);border:1px solid var(--borde);border-radius:12px;color:var(--txt);padding:14px;font-size:16px"><button id="go" style="width:100%;margin-top:12px">Entrar</button><div class="small" id="err" style="color:#e05252;height:16px;margin-top:10px"></div></div></div><script>async function e(){var p=document.getElementById('pw').value;var r=await fetch('/api/login',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({pw:p})});if(r.ok){location.href='/'}else{document.getElementById('err').textContent='Clave incorrecta'}}document.getElementById('go').onclick=e;document.getElementById('pw').addEventListener('keydown',function(ev){if(ev.key==='Enter')e()});<\/script></body></html>`;
var P1 = `<!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Visor</title><meta name="theme-color" content="#070c15"><meta name="apple-mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-status-bar-style" content="black-translucent"><meta name="apple-mobile-web-app-title" content="Visor"><link rel="manifest" href="/manifest.webmanifest"><link rel="icon" href="/favicon.ico"><link rel="apple-touch-icon" href="/icon-180.png"><script>(function(){var t=(localStorage.getItem('visor-tema2')||'claro');document.documentElement.setAttribute('data-tema',t);var st=window.navigator.standalone===true||window.matchMedia('(display-mode: standalone)').matches;if(!st){document.documentElement.style.setProperty('--extra','24px')}})();<\/script><style>
:root{--bg:#070c15;--bg2:#0b1320;--card:rgba(20,30,46,.72);--card2:rgba(12,20,32,.6);--borde:rgba(255,255,255,.10);--borde2:rgba(255,255,255,.06);--txt:#eaf1fb;--txt2:#93a7c4;--txt3:#63788f;--pri:#3b78ff;--pri2:#1f5fe0;--ok:#3ddc84;--warn:#ffb454;--err:#ff6b6b;--extra:0px;--r:22px}
html[data-tema="claro"]{--bg:#eef2f8;--bg2:#e7edf6;--card:rgba(255,255,255,.82);--card2:rgba(255,255,255,.6);--borde:rgba(16,24,40,.10);--borde2:rgba(16,24,40,.06);--txt:#0d1726;--txt2:#5a6b82;--txt3:#8294ab;--pri:#1f5fe0;--pri2:#1849b8;--ok:#0f9d58;--warn:#b26a00;--err:#c0392b}
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
html,body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif}
body{display:flex;flex-direction:column;height:100vh;height:100dvh;overflow:hidden;background:
 radial-gradient(1100px 520px at 78% -12%,rgba(59,120,255,.20),transparent 62%),
 radial-gradient(800px 460px at -12% 108%,rgba(61,220,132,.10),transparent 60%),
 var(--bg)}
html[data-tema="claro"] body{background:
 radial-gradient(1100px 520px at 78% -12%,rgba(59,120,255,.16),transparent 62%),
 radial-gradient(800px 460px at -12% 108%,rgba(15,157,88,.08),transparent 60%),var(--bg)}
.hoja{max-width:560px;margin:0 auto;flex:1 1 auto;min-height:0;overflow-y:auto;-webkit-overflow-scrolling:touch;padding:calc(env(safe-area-inset-top) + 12px) 14px 20px}
header{display:flex;align-items:center;justify-content:flex-start;gap:10px;margin:0 0 16px}
header>a.tema:first-of-type{margin-left:auto}
.marca{display:flex;align-items:center;gap:10px}
.logo{width:30px;height:30px;border-radius:9px;background:linear-gradient(160deg,#4d86ff,#1f5fe0);box-shadow:inset 0 1px 0 rgba(255,255,255,.35),0 6px 16px rgba(31,95,224,.35);display:flex;align-items:center;justify-content:center}
.logo svg{width:16px;height:16px;stroke:#fff;fill:none;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}
h1{font-size:16px;margin:0;letter-spacing:.2px}
.sub{font-size:11px;color:var(--txt2);margin-top:1px}
.tema{background:var(--card);border:1px solid var(--borde);color:var(--txt);width:38px;height:38px;min-width:38px;flex:0 0 auto;border-radius:12px;font-size:15px;backdrop-filter:blur(20px);-webkit-backdrop-filter:blur(20px)}
#btnTema{margin-left:6px}
@media (max-width:430px){header{gap:6px}.tema{width:32px;height:32px;min-width:32px;border-radius:10px;font-size:14px}#btnTema{margin-left:0}.logo{width:28px;height:28px;border-radius:9px}.marca{gap:8px}h1{font-size:15px}}
.tarjeta{background:var(--card);border:1px solid var(--borde);border-radius:var(--r);padding:16px;margin-bottom:12px;backdrop-filter:blur(24px) saturate(160%);-webkit-backdrop-filter:blur(24px) saturate(160%);box-shadow:0 10px 30px rgba(0,0,0,.22),inset 0 1px 0 rgba(255,255,255,.06)}
html[data-tema="claro"] .tarjeta{box-shadow:0 10px 26px rgba(16,24,40,.10),inset 0 1px 0 rgba(255,255,255,.7)}
.fila{display:flex;align-items:center;gap:10px}
.punto{width:9px;height:9px;border-radius:50%;flex:0 0 auto;box-shadow:0 0 0 4px rgba(61,220,132,.14)}
.nombre{font-size:15px;font-weight:600;letter-spacing:.1px}
.ver{font-size:11px;color:var(--txt2);background:var(--card2);border:1px solid var(--borde2);padding:3px 8px;border-radius:8px;white-space:nowrap}
.detalle{font-size:12px;color:var(--txt2);margin-top:6px;line-height:1.45}
.chips{display:flex;flex-wrap:wrap;gap:6px;margin-top:12px}
.chip{font-size:11px;padding:6px 11px;border-radius:11px;background:var(--card2);border:1px solid var(--borde2);color:var(--txt2);font-family:inherit}
.chip.on{color:var(--ok);border-color:rgba(61,220,132,.3);background:rgba(61,220,132,.10)}
.chip.aviso{color:var(--warn);border-color:rgba(255,180,84,.3);background:rgba(255,180,84,.10)}
.chip.accion{color:var(--txt)}
label.et{display:block;font-size:11px;letter-spacing:.6px;color:var(--txt3);text-transform:uppercase;margin:0 0 10px}
textarea{width:100%;min-height:104px;resize:none;background:var(--card2);border:1px solid var(--borde2);border-radius:16px;color:var(--txt);padding:14px;font-size:15px;font-family:inherit;line-height:1.4}
textarea::placeholder{color:var(--txt3)}
.pie{display:flex;align-items:center;justify-content:space-between;gap:8px;margin-top:12px;flex-wrap:wrap}
#agent,#modoVista,#modoFondo{flex:1 1 45%;max-width:none;min-width:0;padding-top:14px;padding-bottom:14px}
select{appearance:none;background:var(--card2);border:1px solid var(--borde2);border-radius:11px;color:var(--txt);font-size:12px;padding:8px 30px 8px 11px;font-family:inherit;max-width:62%;
 background-image:linear-gradient(45deg,transparent 50%,var(--txt2) 50%),linear-gradient(135deg,var(--txt2) 50%,transparent 50%);
 background-position:calc(100% - 16px) 51%,calc(100% - 11px) 51%;background-size:5px 5px,5px 5px;background-repeat:no-repeat}
.pista{font-size:11px;color:var(--txt3)}
.sec{display:flex;align-items:baseline;justify-content:space-between;margin:18px 4px 10px}
.sec h2{font-size:12px;letter-spacing:.7px;text-transform:uppercase;color:var(--txt3);margin:0;font-weight:600}
.tl{list-style:none;margin:0;padding:0}
.run{position:relative;padding:0 0 14px 20px}
.run:before{content:'';position:absolute;left:4px;top:6px;bottom:-2px;width:2px;background:var(--borde2)}
.run:last-child:before{display:none}
.run:after{content:'';position:absolute;left:0;top:5px;width:10px;height:10px;border-radius:50%;background:var(--pri);box-shadow:0 0 0 4px rgba(59,120,255,.16)}
.run.hecho:after{background:var(--ok);box-shadow:0 0 0 4px rgba(61,220,132,.14)}
.run.fallo:after{background:var(--err);box-shadow:0 0 0 4px rgba(255,107,107,.14)}
.run-cab{display:flex;align-items:center;gap:8px;justify-content:space-between}
.run-cab b{font-size:13px;font-weight:600}
.pill{font-size:10px;padding:3px 8px;border-radius:8px;background:var(--card2);color:var(--txt2);border:1px solid var(--borde2);white-space:nowrap}
.pill.ok{color:var(--ok);border-color:rgba(61,220,132,.3)}
.pill.andando{color:var(--pri);border-color:rgba(59,120,255,.35)}
.run-txt{font-size:12px;color:var(--txt2);margin-top:4px;line-height:1.45}
.pasos{margin:8px 0 0;padding:0;list-style:none}
.pasos li{font-size:12px;color:var(--txt2);padding:3px 0;display:flex;gap:8px}
.pasos .n{color:var(--txt3);min-width:12px}
.pasos .ms{margin-left:auto;color:var(--txt3);font-size:11px;font-variant-numeric:tabular-nums;white-space:nowrap}
.run-neu{font-size:11px;color:var(--txt2);margin-top:4px;padding:5px 8px;border-radius:8px;background:var(--card2);border:1px solid var(--borde2)}
.run-neu b{color:var(--txt)}
.acc.grabando{background:linear-gradient(180deg,#ff5b5b,#d62d2d);color:#fff;box-shadow:inset 0 1px 0 rgba(255,255,255,.3),0 8px 20px rgba(214,45,45,.45)}
.acc.escucha{background:linear-gradient(180deg,#ffb454,#d98a1a);color:#241500}
.vacio{font-size:13px;color:var(--txt2);line-height:1.5;padding:4px 2px 8px}
.run-hora{font-size:11px;color:#8294ab;white-space:nowrap;font-weight:500}
button,a.tema{transition:transform .07s ease,filter .07s ease}
.pulsado{transform:scale(.955)!important;filter:brightness(1.14)!important}
@media (prefers-reduced-motion:reduce){.pulsado{transform:none!important;filter:brightness(1.2)!important}}
html[data-tema="obscuro"] .run-hora{color:#93a7c4}
.sinportal{margin:0 0 12px;padding:11px 13px;border-radius:14px;background:rgba(255,180,84,.16);border:1px solid rgba(255,180,84,.45);color:#7a4b00;font-size:12.5px;line-height:1.5}
html[data-tema="obscuro"] .sinportal{background:rgba(255,180,84,.12);color:#ffd79a}
.verportal{position:fixed;right:max(14px,calc(50% - 254px));bottom:calc(env(safe-area-inset-bottom) + 88px);font-size:10px;letter-spacing:.4px;color:var(--txt3);opacity:.55;pointer-events:none;z-index:8;font-variant-numeric:tabular-nums}
.barra{position:static;flex:0 0 auto;display:flex;gap:6px;padding:7px;border-radius:26px;width:calc(100% - 24px);margin:0 auto calc(env(safe-area-inset-bottom) + 10px);background:rgba(18,27,44,.55);backdrop-filter:blur(30px) saturate(190%);-webkit-backdrop-filter:blur(30px) saturate(190%);border:1px solid rgba(255,255,255,.14);box-shadow:0 16px 40px rgba(0,0,0,.42),inset 0 1px 0 rgba(255,255,255,.14);z-index:20;max-width:536px;-webkit-user-select:none;user-select:none;-webkit-touch-callout:none;-webkit-user-drag:none;touch-action:none}
html[data-tema="claro"] .barra{background:rgba(255,255,255,.62);border-color:rgba(16,24,40,.10);box-shadow:0 16px 34px rgba(16,24,40,.16),inset 0 1px 0 rgba(255,255,255,.8)}
.acc{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:3px;background:transparent;border:0;color:var(--txt2);font-size:10px;font-weight:600;padding:9px 4px;border-radius:20px;font-family:inherit;-webkit-user-select:none;user-select:none;-webkit-touch-callout:none;-webkit-user-drag:none;touch-action:none}
.acc *,.acc svg,.acc span{-webkit-user-select:none;user-select:none;-webkit-touch-callout:none;pointer-events:none}
.acc.grabando,.acc.escucha{touch-action:none;-webkit-user-select:none;user-select:none}
.acc svg{width:22px;height:22px;stroke:currentColor;fill:none;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round}
.acc.act{flex:1.5;background:linear-gradient(180deg,#4d86ff,#1f5fe0);color:#fff;box-shadow:inset 0 1px 0 rgba(255,255,255,.3),0 8px 20px rgba(31,95,224,.42)}
@media(min-width:900px){
 .hoja{max-width:1060px;display:grid;grid-template-columns:380px 1fr;grid-template-areas:"cab cab" "maq comp" "ejec comp";gap:18px 22px;align-items:start;padding-top:26px}
 header{grid-area:cab;margin-bottom:0}
 #maquina{grid-area:maq}
 #comp{grid-area:comp;position:sticky;top:22px}
 #ejec{grid-area:ejec}
 textarea{min-height:190px}
 .barra{width:520px;margin:0 auto calc(env(safe-area-inset-bottom) + 10px)}
}
</style></head><body>
<div class="hoja">
  <header>
    <div class="marca">
      <div class="logo"><svg viewBox="0 0 24 24"><path d="M2.5 12s3.6-6 9.5-6 9.5 6 9.5 6-3.6 6-9.5 6-9.5-6-9.5-6z"/><circle cx="12" cy="12" r="2.6"/></svg></div>
      <div><h1>Visor</h1><div class="sub" id="estado">sin m\xE1quinas</div></div>
    </div>
    <a class="tema" href="/historial" aria-label="Registro de ejecuciones" style="text-decoration:none;display:flex;align-items:center;justify-content:center"><svg viewBox="0 0 24 24" style="width:17px;height:17px;stroke:currentColor;fill:none;stroke-width:1.7;stroke-linecap:round;stroke-linejoin:round"><circle cx="12" cy="12" r="8.5"/><path d="M12 7.5V12l3 2"/></svg></a><a class="tema" href="/modelo" aria-label="Modelos y comparar" style="text-decoration:none;display:flex;align-items:center;justify-content:center"><svg viewBox="0 0 24 24" style="width:17px;height:17px;stroke:currentColor;fill:none;stroke-width:1.7;stroke-linecap:round;stroke-linejoin:round"><path d="M12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M18.4 5.6l-2.1 2.1M7.7 16.3l-2.1 2.1"/><circle cx="12" cy="12" r="3.4"/></svg></a><a class="tema" href="/agenda" aria-label="Tareas programadas" style="text-decoration:none;display:flex;align-items:center;justify-content:center"><svg viewBox="0 0 24 24" style="width:17px;height:17px;stroke:currentColor;fill:none;stroke-width:1.7;stroke-linecap:round"><rect x="3.5" y="5" width="17" height="15" rx="3"/><path d="M8 3v4M16 3v4M3.5 10h17"/></svg></a><a class="tema" href="/manuales" aria-label="Manuales" style="text-decoration:none;display:flex;align-items:center;justify-content:center"><svg viewBox="0 0 24 24" style="width:17px;height:17px;stroke:currentColor;fill:none;stroke-width:1.7"><path d="M5 4.5h9.5A2.5 2.5 0 0 1 17 7v13H7.5A2.5 2.5 0 0 1 5 17.5z"/><path d="M9 8.5h5M9 12h5"/></svg></a><a class="tema" href="/neurona" aria-label="Neurona de visi\xF3n" style="text-decoration:none;display:flex;align-items:center;justify-content:center"><svg viewBox="0 0 24 24" style="width:17px;height:17px;stroke:currentColor;fill:none;stroke-width:1.7"><circle cx="12" cy="12" r="2.2"/><circle cx="5" cy="6.5" r="1.6"/><circle cx="19" cy="6.5" r="1.6"/><circle cx="5" cy="17.5" r="1.6"/><circle cx="19" cy="17.5" r="1.6"/><path d="M10.4 10.6 6.2 7.7M13.6 10.6l4.2-2.9M10.4 13.4l-4.2 2.9M13.6 13.4l4.2 2.9"/></svg></a><button class="tema" id="btnCam" aria-label="C\xE1mara"><svg viewBox="0 0 24 24" style="width:17px;height:17px;stroke:currentColor;fill:none;stroke-width:1.7;stroke-linecap:round;stroke-linejoin:round"><path d="M3.6 8.4h3.2l1.7-2.1h6.9l1.7 2.1h3.3v10.4H3.6z"/><circle cx="12" cy="13.4" r="3.1"/></svg></button><button class="tema" id="btnTema" aria-label="Cambiar tema">\u263E</button>
  </header>

  <div class="sinportal" id="sinPortal" style="display:none">El portal no responde. Si es la cuota diaria del servicio, se restablece a las 18:00 de M\xE9xico y no hay nada roto en su m\xE1quina: el Visor sigue trabajando en su equipo, y lo que se mande cuando vuelva s\xED llega.</div>
  <section class="tarjeta" id="maquina"></section>

  <section class="tarjeta" id="comp">
    <label class="et" for="prompt">Petici\xF3n</label>
    <textarea id="prompt" placeholder="Escribe o dicta lo que quieres que haga la m\xE1quina"></textarea>
    <div class="pie">
      <select id="agent" aria-label="M\xE1quina"></select>
      <select id="modoVista" aria-label="Antes de ejecutar">
        <option value="delicadas">Previsualizar: solo lo delicado</option>
        <option value="siempre">Previsualizar: siempre</option>
        <option value="nunca">Previsualizar: nunca</option>
      </select>
      <select id="modoFondo" aria-label="Ventanas">
        <option value="no">Ventanas: tr\xE1elas al frente</option>
        <option value="si">Ventanas: no me las muevas</option>
      </select>
      <span class="pista">\u23CE enviar \xB7 \u2318K dictar</span>
    </div>
  </section>

  <section id="ejec">
    <div class="sec"><h2>Ejecuciones</h2><span class="pista" id="cuenta"></span></div>
    <div id="vivoIn"></div>
    <ol class="tl" id="orders"></ol>
  </section>
</div>

<div class="verportal" id="verPortal">__VER__</div>
<div class="barra">
  <button class="acc" id="mic" aria-label="Dictar"><svg viewBox="0 0 24 24"><rect x="9" y="2.6" width="6" height="11.4" rx="3"/><path d="M5.2 11.4a6.8 6.8 0 0 0 13.6 0"/><path d="M12 18.2V21"/><path d="M8.6 21h6.8"/></svg><span>Dictar</span></button>
  <button class="acc" id="cap" aria-label="Capturar"><svg viewBox="0 0 24 24"><path d="M3.6 8.4h3.2l1.7-2.1h6.9l1.7 2.1h3.3v10.4H3.6z"/><circle cx="12" cy="13.4" r="3.3"/></svg><span>Capturar</span></button>
  <button class="acc act" id="run" aria-label="Ejecutar"><svg viewBox="0 0 24 24"><path d="M8 5.2l11.2 6.8L8 18.8z"/></svg><span>Ejecutar</span></button>
</div>
`;
var P2 = `<script>
var STATE={agents:[],orders:[]};
var VISTA_VISTO={};
function $(i){return document.getElementById(i)}
function esc(t){return String(t==null?'':t).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')}
function hora(t){var d=new Date(Number(t)||0);var h=d.getHours(),m=d.getMinutes();return (h<10?'0':'')+h+':'+(m<10?'0':'')+m}
// El sello de cada ejecucion, siempre en la hora de el y no en la del equipo. Si no es de hoy,
// lleva tambien el dia, para que una lista de dos dias no se confunda.
function sello(t){
  var n=Number(t)||0; if(!n)return '';
  var d=new Date(n);
  var dia=function(x){try{return x.toLocaleDateString('en-CA',{timeZone:'America/Mexico_City'})}catch(e){return ''}};
  var hh='';
  try{hh=d.toLocaleTimeString('es-MX',{timeZone:'America/Mexico_City',hour:'2-digit',minute:'2-digit',hour12:false})}catch(e){hh=hora(n)}
  if(dia(d)!==dia(new Date())){
    try{hh=d.toLocaleDateString('es-MX',{timeZone:'America/Mexico_City',day:'2-digit',month:'short'})+' '+hh}catch(e){}
  }
  return hh;
}
function pintarTema(){var b=$('btnTema');if(!b)return;var t=document.documentElement.getAttribute('data-tema')||'claro';b.textContent=(t==='obscuro')?'\\u2600':'\\u263E';b.setAttribute('aria-label',(t==='obscuro')?'Pasar a tema claro':'Pasar a tema oscuro')}
function conectarTema(){var b=$('btnTema');b.onclick=function(){var t=(document.documentElement.getAttribute('data-tema')==='obscuro')?'claro':'obscuro';document.documentElement.setAttribute('data-tema',t);try{localStorage.setItem('visor-tema2',t)}catch(e){}pintarTema()};pintarTema()}
function agrupar(ls){var por={};for(var i=0;i<ls.length;i++){var a=ls[i];var k=String(a.name||a.id).toLowerCase();var p=por[k];if(!p||(a.last||0)>(p.last||0)){por[k]=a}}var out=[];for(var k2 in por){out.push(por[k2])}out.sort(function(x,y){return (y.last||0)-(x.last||0)});return out}
function esCI(a){return String(a.name||'').toLowerCase().indexOf('runner')>=0}
function render(){
  var todas=agrupar(STATE.agents||[]).filter(function(a){return !esCI(a)});
  var ords=STATE.orders||[];
  var on=todas.filter(function(a){return a.online}).length;
  var sel=$('agent'),cur=sel.value;
  $('estado').textContent=on?(on+' en l\xEDnea'):(todas.length?('sin se\xF1al desde '+hora(todas[0].last)):'sin m\xE1quinas');
  if(todas.length){sel.innerHTML=todas.map(function(a){return '<option value="'+esc(a.id)+'">'+esc(a.name)+(a.online?'':' \xB7 sin se\xF1al')+'</option>'}).join('')}
  else{sel.innerHTML='<option value="">sin m\xE1quinas</option>'}
  if(cur){sel.value=cur}
  var a=todas[0];
  if(a){
    var estado=a.paused?'en pausa':(a.online?'en l\xEDnea':('sin se\xF1al desde '+hora(a.last)));
    var clase=a.paused?'aviso':(a.online?'on':'aviso');
    var pantalla=a.pantalla==='no'?'<span class="chip aviso">sin pantalla</span>':(a.sesion==='bloqueada'?'<span class="chip aviso">sesi\xF3n bloqueada</span>':'<span class="chip">sesi\xF3n abierta</span>');
    $('maquina').innerHTML=
      '<div class="fila"><span class="punto" style="background:'+(a.online?'var(--ok)':'var(--warn)')+';box-shadow:0 0 0 4px '+(a.online?'rgba(61,220,132,.14)':'rgba(255,180,84,.14)')+'"></span>'+
      '<div style="flex:1;min-width:0"><div class="nombre">'+esc(a.name)+'</div><div class="detalle">'+esc(a.os||'')+'</div></div>'+
      (a.ver?'<span class="ver">v'+esc(a.ver)+'</span>':'')+'</div>'+
      '<div class="chips"><span class="chip '+clase+'">'+estado+'</span>'+pantalla+
      '<button class="chip accion" data-pausar="'+(a.paused?0:1)+'">'+(a.paused?'Reanudar':'Pausar')+'</button>'+
      (function(){var cur=(STATE.orders||[]).some(function(o){return (o.action==='actualizar')&&(o.status==='queued'||o.status==='running')});return '<button class="chip accion" data-actualizar="1"'+(cur?' disabled':'')+'>'+(cur?'Actualizando\u2026':'Actualizar')+'</button>'})()+'<button class="chip accion" data-vivo="1">Ver pantalla</button>'+'<button class="chip accion" data-tokenmaq="1">Token</button></div>';
    var b=$('maquina').querySelector('[data-pausar]'); if(b)b.onclick=function(){pausar(a.id,this.getAttribute('data-pausar')==='1')};
    var c=$('maquina').querySelector('[data-actualizar]'); if(c)c.onclick=function(){actualizar(a.id)};
    var vv2=$('maquina').querySelector('[data-vivo]'); if(vv2)vv2.onclick=function(){vivoAbrir(a.id)};
    var tk2=$('maquina').querySelector('[data-tokenmaq]'); if(tk2)tk2.onclick=function(){var q=this;if(q.disabled)return;q.disabled=true;q.textContent='Pidiendo\u2026';setTimeout(function(){q.disabled=false;q.textContent='Token'},6000);tokenMaquina(a.id)};
  }else{
    $('maquina').innerHTML='<div class="fila"><span class="punto" style="background:var(--warn);box-shadow:0 0 0 4px rgba(255,180,84,.14)"></span>'+
      '<div><div class="nombre">Ninguna m\xE1quina reportando</div><div class="detalle">Enciende el visor en la PC. Si ya est\xE1 encendido, el portal no est\xE1 recibiendo su latido.</div></div></div>';
  }
  var sinPantalla=!!(a&&a.pantalla==='no');
  var bloqueada=sinPantalla||!!(a&&a.sesion==='bloqueada')||!a||!a.online;
  $('cap').disabled=bloqueada;$('run').disabled=bloqueada;
  $('cuenta').textContent=ords.length?(ords.length+' en el d\xEDa'):'';
  if(ords.length){
    $('orders').innerHTML=ords.map(function(o){
      var fin=(o.status==='done'||o.status==='ok');var mal=(o.status==='error'||o.status==='vencida'||o.status==='sinconexion'||o.status==='interrumpida');
      var cls=mal?'fallo':(fin?'hecho':'');
      var et={'queued':'enviada a la m\xE1quina','sinrespuesta':'no ha contestado','espera':'esperando tu confirmaci\xF3n','vista':'por confirmar','running':'recibida, trabajando','cambiar':'la cambiaste','done':'listo','ok':'listo','error':'fall\xF3','vencida':'no ha contestado','sinconexion':'la m\xE1quina est\xE1 sin conexi\xF3n','interrumpida':'se interrumpi\xF3','cancelada':'cancelada'}[o.status]||esc(o.status);
      var pc=fin?'ok':(mal?'':'andando');
      var base=Number(o.created||0),prev=base;
      var pasos=(o.steps||[]).map(function(s){
        var at=Number(s.at||0)||base;
        var dt=at-prev;if(dt<0)dt=0;prev=at;
        var t=(dt>=1000)?((dt/1000).toFixed(1)+' s'):(dt+' ms');
        var quien=(s.modelo?'<span style="display:block;color:#93a7c4;font-size:10.5px">'+esc(s.modelo)+(s.ms?(' \xB7 '+Number(s.ms)+' ms'):'')+((s.entrada||s.salida)?(' \xB7 '+Number(s.entrada||0)+' / '+Number(s.salida||0)+' tokens'):'')+'</span>':'');
        var acc=(s.accion?'<span style="display:block;color:#cfe0ff;font-size:10.5px">acci\xF3n: '+esc(s.accion)+'</span>':'');
        var mot=(s.motivo?'<span style="display:block;color:#93a7c4;font-size:10.5px;font-style:italic">'+esc(s.motivo)+'</span>':'');
        var mini=(s.cap?'<img loading="lazy" src="'+(window.__PREFIJO||"")+'/cap/'+String(s.cap).replace(/[^A-Za-z0-9:_-]/g,'')+'" alt="captura del paso" style="display:block;margin-top:6px;width:120px;height:auto;border-radius:8px;border:1px solid rgba(255,255,255,.12)">':'');
        return '<li><span class="n">'+esc(s.n)+'</span><span style="flex:1">'+esc(s.text)+(s.fondo?' <span style="color:#a9ecc6;font-size:10px">fondo</span>':'')+quien+acc+mot+mini+'</span><span class="ms">+'+t+'</span></li>';
      }).join('');
      var neu=o.neurona||{};
      var neuMs=(Number(neu.ms||0)>0)?(' \xB7 decidi\xF3 en '+Number(neu.ms)+' ms'):'';
      var vivo=!fin&&!mal;
      var trans=base?((Date.now()-base)/1000):0;
      var tomada=Number(o.tomada||0);
      var marca=tomada?(sello(tomada)):(sello(base)?(sello(base)+' \xB7 env\xEDo'):'');
      var titulo=tomada?'hora en que su m\xE1quina tom\xF3 la orden':(base?'hora en que se mand\xF3 desde el portal; la m\xE1quina no report\xF3 la suya':'');
      return '<li class="run '+cls+'"><div class="run-cab"><span style="display:flex;align-items:baseline;gap:8px;min-width:0"><b>'+esc(o.action==='plan'?'Petici\xF3n':o.action)+'</b>'+(marca?'<span class="run-hora" title="'+esc(titulo)+'">'+esc(marca)+'</span>':'')+'</span><span class="pill '+pc+'">'+et+(vivo?' \xB7 '+trans.toFixed(1)+' s':'')+'</span></div>'+
        (o.prompt?'<div class="run-txt">'+esc(o.prompt)+'</div>':'')+
        ((neu.app||neu.receta)?'<div class="run-neu">neurona: <b>'+esc(neu.app||'')+'</b>'+(neu.receta?' \xB7 receta '+esc(neu.receta):'')+(neu.nivel?' \xB7 nivel '+esc(neu.nivel):'')+neuMs+'</div>':'')+
        ((o.status==='running'||o.status==='queued')?'<div class="acciones" style="display:flex;gap:8px;margin-top:9px"><button data-cambiar="'+esc(o.id)+'" style="flex:1;background:rgba(59,120,255,.16);border:1px solid rgba(120,170,255,.4);color:#cfe0ff;border-radius:12px;padding:13px 10px;font-size:13.5px;font-family:inherit">Cambiar la orden</button></div>':'')+
        ((o.status==='sinrespuesta'||o.status==='vencida'||o.status==='sinconexion')?'<div class="acciones" style="display:flex;gap:8px;margin-top:9px"><button data-reenviar="'+esc(o.id)+'" style="flex:1;background:rgba(255,180,84,.16);border:1px solid rgba(255,180,84,.45);color:#7a4b00;border-radius:12px;padding:13px 10px;font-size:13.5px;font-family:inherit">Volver a mandar</button></div>':'')+
        ((o.status==='done'||o.status==='ok')?'<div class="acciones" style="display:flex;gap:8px;margin-top:9px"><button data-receta="'+esc(o.id)+'" style="flex:1;background:rgba(61,220,132,.12);border:1px solid rgba(61,220,132,.32);color:#a9ecc6;border-radius:12px;padding:13px 10px;font-size:13.5px;font-family:inherit">Guardar como receta</button></div>':'')+
        (o.status==='vista'?'<div class="acciones" style="display:flex;gap:8px;margin-top:9px"><button data-vervista="'+esc(o.id)+'" style="flex:1;background:rgba(59,120,255,.22);border:1px solid rgba(120,170,255,.45);color:#eaf1fb;border-radius:12px;padding:13px 10px;font-size:13.5px;font-family:inherit">Ver y decidir</button><button data-cancelar="'+esc(o.id)+'" style="flex:1;background:rgba(255,107,107,.12);border:1px solid rgba(255,107,107,.35);color:#ffb3b3;border-radius:12px;padding:13px 10px;font-size:13.5px;font-family:inherit">Cancelar</button></div>':'')+
        (pasos?'<ul class="pasos">'+pasos+'</ul>':'')+'</li>';
    }).join('');
  }else{
    $('orders').innerHTML='<li class="vacio">Sin ejecuciones todav\xEDa. Lo que mandes aparece aqu\xED con sus pasos y sus capturas.</li>';
  }
  var pend=null,q;
  for(q=0;q<ords.length;q++){if(ords[q].status==='vista'){pend=ords[q];break}}
  if(pend){if(!VISTA_VISTO[pend.id]){mostrarVista(pend.id,pend.resumen||pend.prompt||'')}}
  else{var mv=document.getElementById('mVista');if(mv&&mv.style.display==='block')cerrarVista()}
  var vv=$('orders').querySelectorAll('[data-vervista]');
  for(q=0;q<vv.length;q++)vv[q].onclick=function(){
    var id=this.getAttribute('data-vervista'),o=null,i2;
    for(i2=0;i2<ords.length;i2++){if(ords[i2].id===id)o=ords[i2]}
    VISTA_VISTO[id]=0;
    mostrarVista(id,(o&&(o.resumen||o.prompt))||'');
  };
  var cb=$('orders').querySelectorAll('[data-cambiar]');
  for(q=0;q<cb.length;q++)cb[q].onclick=function(){
    var id=this.getAttribute('data-cambiar');
    var nuevo=window.prompt('Que haga en vez de eso. Lo que ya hizo se queda; sigo con lo nuevo.');
    if(!nuevo||nuevo.trim().length<3)return;
    fetch('/api/orden/cambiar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id,prompt:nuevo.trim()})}).then(function(r){return r.json()}).then(function(d){
      if(d&&d.ok){
        if(d.vista)alert('Va, pero esa orden necesita tu visto bueno: te la pregunto aparte.');
        else alert('Cambiada. La máquina la recoge en cuanto termine el paso que tiene entre manos.');
        load();
      }else{alert((d&&d.error)||'no se pudo cambiar')}
    }).catch(function(){alert('sin conexi\u00F3n con el portal')});
  };
  var rv=$('orders').querySelectorAll('[data-reenviar]');
  for(q=0;q<rv.length;q++)rv[q].onclick=function(){
    var id=this.getAttribute('data-reenviar'),btn=this;
    var o=null,i3;
    for(i3=0;i3<ords.length;i3++){if(ords[i3].id===id)o=ords[i3]}
    if(!o||btn.disabled)return;
    btn.disabled=true;btn.textContent='Mandando\u2026';
    fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:o.agent||o.maquina,action:o.action,prompt:o.prompt||''})}).then(function(r){return r.json()}).then(function(d){
      if(d&&d.error){btn.disabled=false;btn.textContent='Volver a mandar';alert(d.error);return}
      load();
    }).catch(function(){btn.disabled=false;btn.textContent='Volver a mandar'});
  };
  var rr=$('orders').querySelectorAll('[data-receta]');
  for(q=0;q<rr.length;q++)rr[q].onclick=function(){
    var id=this.getAttribute('data-receta'),o=null,i3;
    for(i3=0;i3<ords.length;i3++){if(ords[i3].id===id)o=ords[i3]}
    if(!o)return;
    var nom=window.prompt('Ponle nombre a esta receta. Despues, si escribes ese nombre, la repito tal cual.',(o.prompt||'').slice(0,40));
    if(!nom)return;
    fetch('/api/receta',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({nombre:nom,prompt:o.prompt,maquina:o.agent})}).then(function(r){return r.json()}).then(function(d){
      if(d&&d.ok){alert('Guardada: si escribes \u00AB'+d.nombre+'\u00BB la repito igual.')}else{alert((d&&d.error)||'no se pudo guardar')}
    }).catch(function(){alert('sin conexi\u00F3n con el portal')});
  };
  var cc=$('orders').querySelectorAll('[data-cancelar]');
  for(q=0;q<cc.length;q++)cc[q].onclick=function(){
    var id=this.getAttribute('data-cancelar');
    VISTA_VISTO[id]=1;cerrarVista();
    fetch('/api/orden/no',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id})}).catch(function(){});
    load();
  };
}
async function load(){
  try{
    var r=await fetch('/api/state',{cache:'no-store'});
    if(r.status===401){location.href='/';return}
    if(!r.ok)throw new Error('estado '+r.status);
    STATE=await r.json();render();sinPortal(false);
  }catch(e){
    $('estado').textContent='sin conexi\xF3n con el portal';
    // Si la consulta no pasa, se dice en la pantalla que es el portal y no su m\xE1quina.
    // Cuando se agota la cuota diaria del servicio, lo que no se alcanz\xF3 a servir deja de
    // contestar hasta las 18:00 de M\xE9xico; el Visor en su equipo sigue trabajando.
    sinPortal(true);
  }
}
function sinPortal(mostrar){
  var b=document.getElementById('sinPortal');
  if(!b)return;
  b.style.display=mostrar?'block':'none';
}
function tokenMaquina(id,forzar){
  fetch('/api/maquina/token',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:id,forzar:!!forzar})}).then(function(r){return r.json()}).then(function(d){
    if(!d.ok&&d.error!=='ya_tiene_token'){alert(d.error||'no se pudo');return}
    var ya=!d.ok;
    var v=document.createElement('div');
    v.style.cssText='position:fixed;inset:0;background:rgba(4,8,14,.72);z-index:60;display:flex;align-items:center;justify-content:center;padding:18px';
    var c=document.createElement('div');
    c.style.cssText='background:#0b1320;border:1px solid rgba(255,255,255,.14);border-radius:18px;padding:18px;max-width:520px;width:100%;color:#eaf1fb';
    var cab='<div style="font-size:15px;font-weight:600;margin-bottom:6px">Token de esta m\u00e1quina</div>';
    if(ya){
      c.innerHTML=cab+
        '<div style="font-size:13px;color:#93a7c4;line-height:1.55;margin-bottom:4px">Esta m\u00e1quina ya tiene su token. Por seguridad no se puede volver a mostrar.</div>'+
        '<div style="font-size:12px;color:#ffd79a;line-height:1.5;margin:10px 0 0">Si lo perdiste, genera uno nuevo: el anterior deja de servir y tendr\u00e1s que pegarlo otra vez en el Visor.</div>'+
        '<button id="tkNuevo" style="width:100%;margin-top:12px;background:rgba(255,180,84,.14);border:1px solid rgba(255,180,84,.4);color:#ffd79a;border-radius:12px;padding:13px;font-size:14px;font-family:inherit">Generar uno nuevo</button>'+
        '<button id="tkCerrar" style="width:100%;margin-top:8px;background:#121a29;color:#eaf1fb;border:1px solid rgba(255,255,255,.12);border-radius:12px;padding:13px;font-size:14px;font-family:inherit">Cerrar</button>';
    }else{
      c.innerHTML=cab+
        '<div style="font-size:12px;color:#93a7c4;line-height:1.5;margin-bottom:10px">P\u00e9galo una vez en el Visor, en el campo del token. Solo se muestra ahora: despu\u00e9s queda guardada su huella.</div>'+
        '<textarea readonly style="width:100%;height:74px;background:#121a29;color:#eaf1fb;border:1px solid rgba(255,255,255,.12);border-radius:12px;padding:10px;font-size:12.5px;font-family:monospace">'+d.token+'</textarea>'+
        '<button id="tkCopiar" style="width:100%;margin-top:10px;background:#1f5fe0;color:#fff;border:0;border-radius:12px;padding:13px;font-size:14px;font-family:inherit">Copiar</button>'+
        '<button id="tkCerrar" style="width:100%;margin-top:8px;background:#121a29;color:#eaf1fb;border:1px solid rgba(255,255,255,.12);border-radius:12px;padding:13px;font-size:14px;font-family:inherit">Cerrar</button>';
    }
    v.appendChild(c);document.body.appendChild(v);
    var cp=c.querySelector('#tkCopiar');
    if(cp)cp.onclick=function(){var ta=c.querySelector('textarea');ta.select();try{document.execCommand('copy')}catch(e){};if(navigator.clipboard)navigator.clipboard.writeText(d.token).catch(function(){});this.textContent='Copiado'};
    var nu=c.querySelector('#tkNuevo');
    if(nu)nu.onclick=function(){v.remove();tokenMaquina(id,true)};
    c.querySelector('#tkCerrar').onclick=function(){v.remove()};
  }).catch(function(){alert('sin conexi\u00f3n con el portal')});
}
async function pausar(id,v){try{await fetch('/api/pause',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:id,paused:v})})}catch(e){}load()}
async function actualizar(id){try{await fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:id,action:'actualizar',prompt:'buscar actualizaci\xF3n desde el portal'})})}catch(e){}load()}
function puedePintarPlan(a){
  var m=(STATE.agents||[]).filter(function(x){return x.id===a})[0];
  var v=String(m&&m.ver||'0').split('.').map(function(n){return Number(n)||0});
  return (v[0]>2)||(v[0]===2&&v[1]>=3);
}
async function lanzar(accion){
  var a=$('agent').value;if(!a)return;
  // Que el boton diga que ya se mando: si la pantalla no cambia, parece que el toque no entro.
  var rb=$('run');
  if(rb&&!rb.disabled){rb.disabled=true;rb.textContent='Mandando\u2026';setTimeout(function(){rb.disabled=false;rb.textContent='Ejecutar'},4000)}
  var sala=null;
  if(accion==='peticion'||accion==='plan'){
    var solo=puedePintarPlan(a);
    try{await vivoAbrir(a,solo);sala=VIVO.sala}catch(e){}
  }
  try{
    var r=await fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:a,action:accion,prompt:$('prompt').value,sala:sala})});
    var d=await r.json();
    if(d&&d.vista)mostrarVista((d.order&&d.order.id)||d.id,d.resumen||'');
  }catch(e){}
  load();
}
function montarVista(){
  if(document.getElementById('mVista'))return;
  var v=document.createElement('div');v.id='veloVista';
  v.style.cssText='position:fixed;inset:0;background:rgba(4,8,14,.6);backdrop-filter:blur(6px);-webkit-backdrop-filter:blur(6px);z-index:60;display:none';
  document.body.appendChild(v);
  var m=document.createElement('div');m.id='mVista';
  m.style.cssText='position:fixed;left:12px;right:12px;bottom:16px;max-width:520px;margin:0 auto;background:#0b1320;border:1px solid rgba(255,255,255,.14);border-radius:22px;padding:16px 16px 14px;z-index:61;display:none;box-shadow:0 -18px 50px rgba(0,0,0,.55);font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif;color:#eaf1fb';
  m.innerHTML='<div style="font-size:11px;letter-spacing:.7px;text-transform:uppercase;color:#63788f;margin-bottom:8px">Antes de ejecutar</div><p id="vistaTxt" style="margin:0 0 14px;font-size:15px;line-height:1.45"></p><button id="vistaVa" style="width:100%;border:0;border-radius:15px;font-size:15px;font-weight:600;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);padding:14px;font-family:inherit;margin-bottom:8px">Va</button><button id="vistaNo" style="width:100%;border:1px solid rgba(255,255,255,.14);border-radius:15px;font-size:15px;font-weight:600;color:#eaf1fb;background:rgba(12,20,32,.6);padding:14px;font-family:inherit">Cancelar</button>';
  document.body.appendChild(m);
  document.getElementById('vistaVa').onclick=function(){
    var id=window.__vistaId;cerrarVista();
    if(!id)return;
    fetch('/api/orden/va',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id})}).catch(function(){});
    load();
  };
  document.getElementById('vistaNo').onclick=function(){
    var id=window.__vistaId;cerrarVista();
    if(!id)return;
    fetch('/api/orden/no',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id})}).catch(function(){});
    load();
  };
}
function mostrarVista(id,resumen){
  montarVista();
  VISTA_VISTO[id]=1;
  window.__vistaId=id;
  document.getElementById('vistaTxt').textContent=resumen||'Voy a hacer lo que pediste.';
  document.getElementById('mVista').style.display='block';
  document.getElementById('veloVista').style.display='block';
}
function cerrarVista(){
  var m=document.getElementById('mVista'),v=document.getElementById('veloVista');
  if(m)m.style.display='none';
  if(v)v.style.display='none';
}
function cargarModo(){
  var a=$('agent').value,sel=$('modoVista'),fo=$('modoFondo');
  if(!a||!sel)return;
  fetch('/api/ajuste?maquina='+encodeURIComponent(a),{cache:'no-store'}).then(function(r){return r.json()}).then(function(d){
    if(d&&d.vista)sel.value=d.vista;
    if(d&&d.fondo&&fo)fo.value=d.fondo;
  }).catch(function(){});
}
setTimeout(function(){
  var sel=$('modoVista');
  if(!sel)return;
  sel.onchange=function(){
    var a=$('agent').value;if(!a)return;
    fetch('/api/ajuste',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:a,vista:sel.value})}).catch(function(){});
  };
  var fo=$('modoFondo');
  if(fo)fo.onchange=function(){
    var a=$('agent').value;if(!a)return;
    fetch('/api/ajuste',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:a,fondo:fo.value})}).catch(function(){});
  };
  cargarModo();
},1200);
var __carga0=load;
load=function(){return __carga0().then(programarCarga,programarCarga)};
function programarCarga(){
  if(window.__cargaT)clearTimeout(window.__cargaT);
  var act=(STATE.orders||[]).some(function(o){return o.status==='queued'||o.status==='running'||o.status==='espera'});
  // Con la vista en vivo abierta no se refresca el estado: esa consulta tarda segundos y
  // deja la pantalla a tirones (el que miraba veia 4.9 fps cuando el canal da 10).
  // Cada refresco lee filas de D1 y la cuota diaria es de 5 millones: con 1.2 s se comia
  // sola casi toda. Con 4 s la pantalla sigue viva y se lee tres veces menos.
  var ms=act?4000:30000;
  try{if(typeof VIVO!=='undefined'&&VIVO.sala)ms=20000}catch(e){}
  window.__cargaT=setTimeout(function(){load()},ms);
}
programarCarga();
$('run').onclick=function(){lanzar('peticion')};
(function(){
  var pr=$('prompt');if(!pr)return;
  pr.addEventListener('keydown',function(e){
    if(e.key==='Enter'&&!e.shiftKey&&!e.ctrlKey&&!e.altKey){
      e.preventDefault();
      if(!String(pr.value||'').trim()){vozAviso('escribe o dicta la orden primero');return}
      lanzar('peticion');
    }
  });
})();
$('cap').onclick=function(){capturarPantalla()};
async function capturarPantalla(){
  var a=$('agent')?$('agent').value:'';
  if(!a){vozAviso('elige primero una m\xE1quina');return}
  function foto(){
    var img=document.getElementById('vvImg');
    if(!img||!img.naturalWidth)return null;
    try{
      var c=document.createElement('canvas');
      c.width=img.naturalWidth;c.height=img.naturalHeight;
      c.getContext('2d').drawImage(img,0,0);
      return c.toDataURL('image/jpeg',0.9);
    }catch(e){return null}
  }
  var data=foto();
  if(!data){
    $('estado').textContent='abriendo la vista para capturar\u2026';
    try{await vivoAbrir(a)}catch(e){}
    var i;
    for(i=0;i<30;i++){
      await new Promise(function(q){setTimeout(q,400)});
      data=foto();
      if(data)break;
    }
    $('estado').textContent='';
  }
  if(!data){vozAviso('no lleg\xF3 la captura');return}
    capOfrecer(data);
  document.getElementById('capCerrar').onclick=camCerrar;
}
function capBlob(data){
  try{
    var p=String(data).split(','), m=p[0].match(/:(.*?);/), b=atob(p[1]), n=b.length, u=new Uint8Array(n), i;
    for(i=0;i<n;i++)u[i]=b.charCodeAt(i);
    return new Blob([u],{type:(m&&m[1])||'image/jpeg'});
  }catch(e){return null}
}
function capNombre(){
  var d=new Date(), p=function(x){return (x<10?'0':'')+x};
  return 'visor-'+d.getFullYear()+'-'+p(d.getMonth()+1)+'-'+p(d.getDate())+'_'+p(d.getHours())+p(d.getMinutes())+p(d.getSeconds())+'.jpg';
}
// La captura se queda en el telefono o en la computadora, sin abrir otra pestana:
// en el celular se ofrece compartir (que es donde esta "Guardar imagen" en iPhone) y
// descargar; en la computadora, descargar.
function capOfrecer(data){
  var blob=capBlob(data), nombre=capNombre(), archivo=null, puedeCompartir=false;
  try{ if(blob) archivo=new File([blob],nombre,{type:'image/jpeg'}); }catch(e){ archivo=null; }
  var esTelefono=false;
  try{ esTelefono=window.matchMedia('(pointer:coarse)').matches || /iPhone|iPad|iPod|Android/i.test(navigator.userAgent); }catch(e){ esTelefono=/iPhone|iPad|iPod|Android/i.test(navigator.userAgent||''); }
  try{ puedeCompartir=!!(esTelefono && archivo && navigator.canShare && navigator.canShare({files:[archivo]})); }catch(e){ puedeCompartir=false; }
  var botones='';
  if(puedeCompartir) botones+=camBoton('Compartir o guardar en fotos','capCompartir',true);
  botones+=camBoton('Descargar','capBajar',!puedeCompartir);
  botones+=camBoton('Cerrar','capCerrar',false);
  camPintar(camTitulo('Captura de la m\xE1quina')+'<img src="'+data+'" alt="captura" style="display:block;width:100%;height:auto;max-height:62vh;object-fit:contain;background:#05080d;border-radius:14px;border:1px solid rgba(255,255,255,.12)">'+botones);
  var bc=document.getElementById('capCerrar'); if(bc) bc.onclick=camCerrar;
  var bj=document.getElementById('capBajar');
  if(bj) bj.onclick=function(){
    try{
      var a=document.createElement('a');
      a.href=data; a.download=nombre; a.rel='noopener';
      document.body.appendChild(a); a.click();
      setTimeout(function(){try{document.body.removeChild(a)}catch(x){}},400);
      vozAviso('captura descargada: '+nombre);
    }catch(e){ vozAviso('no se pudo descargar la captura') }
  };
  var bs=document.getElementById('capCompartir');
  if(bs) bs.onclick=async function(){
    try{
      await navigator.share({files:[archivo], title:'Captura del Visor', text:'Captura de la m\xE1quina'});
      camCerrar();
    }catch(e){
      if(e && e.name==='AbortError') return;
      vozAviso('no se pudo compartir; usa Descargar');
    }
  };
}
function vozAviso(t){
  var e=$('estado');if(e)e.textContent=t;
  setTimeout(function(){try{load()}catch(x){}},2200);
}
(function(){
  var mic=$('mic');if(!mic)return;
  var barra=mic.parentNode;
  function enBarra(t){return !!(t&&barra&&(t===barra||barra.contains(t)))}
  document.addEventListener('selectstart',function(e){if(enBarra(e.target))e.preventDefault()},{passive:false});
  document.addEventListener('contextmenu',function(e){if(enBarra(e.target))e.preventDefault()},{passive:false});
  document.addEventListener('dragstart',function(e){if(enBarra(e.target))e.preventDefault()},{passive:false});
  mic.addEventListener('touchstart',function(e){if(e.cancelable)e.preventDefault()},{passive:false});
  mic.addEventListener('touchend',function(e){if(e.cancelable)e.preventDefault()},{passive:false});
  // Dictado por audio: el telefono graba, el portal lo guarda y SU maquina lo
  // transcribe con su whisper. Antes se usaba el reconocimiento del navegador, pero en
  // iPhone eso vuelve a pedir permiso en cada carga; el permiso de getUserMedia, en
  // cambio, queda concedido en la app instalada.
  var GRAB={activo:false,ctx:null,fuente:null,nodo:null,flujo:null,trozos:[],ptr:null,tasa:16000};
  function soltar(){
    mic.classList.remove('grabando');mic.classList.remove('escucha');
    if(GRAB.ptr!==null){try{mic.releasePointerCapture(GRAB.ptr)}catch(x){} GRAB.ptr=null}
  }
  async function micListo(){
    try{ if(localStorage.getItem('mic-ok')==='1') return true }catch(x){}
    try{
      if(navigator.permissions){
        var st=await navigator.permissions.query({name:'microphone'});
        if(st && st.state==='granted'){ try{localStorage.setItem('mic-ok','1')}catch(x){} return true }
      }
    }catch(x){}
    try{
      var fl=await navigator.mediaDevices.getUserMedia({audio:true});
      fl.getTracks().forEach(function(t){try{t.stop()}catch(x){}});
      try{localStorage.setItem('mic-ok','1')}catch(x){}
      return true;
    }catch(x){ return false }
  }
  // WAV de 16 kHz mono, que es lo que whisper espera. Si el navegador no da esa
  // frecuencia, se remuestrea a mano aqui para no depender de ffmpeg en su maquina.
  function wavDe(trozos, tasa){
    var i, j, total=0;
    for(i=0;i<trozos.length;i++) total+=trozos[i].length;
    if(!total) return null;
    var datos=new Float32Array(total), o=0;
    for(i=0;i<trozos.length;i++){ datos.set(trozos[i], o); o+=trozos[i].length; }
    if(Math.round(tasa)!==16000 && tasa>0){
      var nuevo=Math.max(1,Math.round(datos.length*16000/tasa)), r=new Float32Array(nuevo);
      for(i=0;i<nuevo;i++){
        var p=i*tasa/16000, a=Math.floor(p), f=p-a;
        r[i]=(datos[a]||0)*(1-f)+(datos[a+1]||0)*f;
      }
      datos=r; tasa=16000;
    }
    var buf=new ArrayBuffer(44+datos.length*2), v=new DataView(buf), k=0;
    function txt(s){for(var z=0;z<s.length;z++)v.setUint8(k++,s.charCodeAt(z))}
    txt('RIFF');v.setUint32(k,36+datos.length*2,true);k+=4;txt('WAVE');txt('fmt ');
    v.setUint32(k,16,true);k+=4;v.setUint16(k,1,true);k+=2;v.setUint16(k,1,true);k+=2;
    v.setUint32(k,16000,true);k+=4;v.setUint32(k,32000,true);k+=4;
    v.setUint16(k,2,true);k+=2;v.setUint16(k,16,true);k+=2;
    txt('data');v.setUint32(k,datos.length*2,true);k+=4;
    for(i=0;i<datos.length;i++){ var s=Math.max(-1,Math.min(1,datos[i])); v.setInt16(k, s<0?s*0x8000:s*0x7FFF, true); k+=2; }
    return new Blob([buf],{type:'audio/wav'});
  }
  async function mandarAudio(){
    var sel=document.getElementById('agent');
    var a=sel?sel.value:'';
    var blob=wavDe(GRAB.trozos, GRAB.tasa||16000);
    GRAB.trozos=[];
    if(!a){vozAviso('elige la máquina primero');return}
    if(!blob || blob.size<2000){vozAviso('no te escuché, intenta otra vez');return}
    mic.classList.add('escucha');
    try{ $('estado').textContent='mandando el audio…' }catch(x){}
    try{
      var r=await fetch('/api/voz?agent='+encodeURIComponent(a),{method:'POST',headers:{'content-type':'audio/wav'},body:blob});
      var d=await r.json().catch(function(){return null});
      if(!d || !d.ok){ vozAviso('no pude mandar el audio'); mic.classList.remove('escucha'); return }
      var t0=Date.now(), texto='', errTxt='';
      while(Date.now()-t0<20000){
        await new Promise(function(z){setTimeout(z,700)});
        try{
          var q=await fetch('/api/voz/texto?id='+encodeURIComponent(d.id),{cache:'no-store'});
          var qd=await q.json();
          if(qd && qd.listo){
            if(qd.error){ texto=''; errTxt=String(qd.error); break }
            texto=String(qd.texto||'').trim(); break
          }
        }catch(x){}
      }
      mic.classList.remove('escucha');
      if(errTxt){ vozAviso(errTxt); return }
      if(!texto){ vozAviso('no llegó el texto de la máquina'); return }
      $('prompt').value=texto;
      vozAviso('te escuché: '+texto.slice(0,40));
      lanzar('peticion');
    }catch(e){ mic.classList.remove('escucha'); vozAviso('sin conexión con el portal') }
  }
  function pararGrabacion(){
    if(!GRAB.activo) return;
    GRAB.activo=false;
    if(GRAB.limite){ clearTimeout(GRAB.limite); GRAB.limite=null }
    try{ GRAB.nodo.disconnect() }catch(x){}
    try{ GRAB.fuente.disconnect() }catch(x){}
    try{ GRAB.flujo.getTracks().forEach(function(t){try{t.stop()}catch(x){}}) }catch(x){}
    try{ GRAB.ctx.close() }catch(x){}
    mic.classList.remove('grabando');
    soltar();
    mandarAudio();
  }
  mic.addEventListener('pointerdown',async function(e){
    e.preventDefault();e.stopPropagation();
    if(GRAB.activo) return;
    if(!await micListo()){ vozAviso('falta permiso de micrófono: dáselo en los ajustes del navegador'); return }
    try{
      var fl=await navigator.mediaDevices.getUserMedia({audio:{channelCount:1,echoCancellation:true,noiseSuppression:true}});
      var AC=window.AudioContext||window.webkitAudioContext;
      try{ GRAB.ctx=new AC({sampleRate:16000}) }catch(x){ GRAB.ctx=new AC() }
      GRAB.tasa=GRAB.ctx.sampleRate||16000;
      GRAB.fuente=GRAB.ctx.createMediaStreamSource(fl);
      GRAB.nodo=GRAB.ctx.createScriptProcessor(4096,1,1);
      GRAB.trozos=[]; GRAB.activo=true; GRAB.flujo=fl; GRAB.ptr=e.pointerId;
      GRAB.nodo.onaudioprocess=function(ev){
        if(!GRAB.activo) return;
        GRAB.trozos.push(new Float32Array(ev.inputBuffer.getChannelData(0)));
      };
      GRAB.fuente.connect(GRAB.nodo);
      GRAB.nodo.connect(GRAB.ctx.destination);
      // Tope de 30 segundos: si se queda apretado o el dedo no suelta, se corta solo.
      GRAB.limite=setTimeout(function(){ try{ pararGrabacion() }catch(x){} }, 30000);
      try{ mic.setPointerCapture(GRAB.ptr) }catch(x){}
      mic.classList.add('grabando');
      try{ $('estado').textContent='escuchando…' }catch(x){}
    }catch(err){
      GRAB.activo=false;
      vozAviso('no pude abrir el micrófono');
    }
  });
  mic.addEventListener('pointerup',function(e){e.preventDefault();pararGrabacion()});
  mic.addEventListener('pointercancel',function(e){e.preventDefault();pararGrabacion()});
  mic.addEventListener('lostpointercapture',function(){pararGrabacion()});
  mic.addEventListener('pointerleave',function(e){if(GRAB.ptr!==null&&e.pointerId===GRAB.ptr&&!e.buttons)pararGrabacion()});
})();
/* ---------------- vista en vivo ---------------- */
var VIVO={sala:null,seq:0,timer:null,maquina:null,presion:false,ultimoMover:0,ultimoPunto:null,offset:56,full:false,kb:false,z:1,tx:0,ty:0,ctrl:false,modo:'',pts:{},pinza:null,arrastre:null,tap:0,tapx:0,tapy:0,cx:.5,cy:.5,sens:1,dedo:null,toque:'directo',ultimoMs:0,largo:false,largoT:null,dos:null,postPinza:false};
// El control va activo desde que abre la vista y el toque es ABSOLUTO: el clic cae donde
// pone el dedo, como en AnyDesk. El modo touchpad (el dedo mueve el puntero y el clic va
// donde quedo el cursor) sigue disponible, pero ya no es el de fabrica: hacia que tocara
// y el clic cayera en otro lado.
VIVO.ctrl=true;VIVO.toque='directo';
// Aqui se leia localStorage['visor-toque'] y, si decia touchpad, la vista arrancaba en ese modo
// para siempre: nada en el portal escribia ni borraba esa llave, asi que un telefono que la
// tenia guardada de una version vieja seguia tocando donde estaba el puntero y no donde ponia
// el dedo. Ahora la vista SIEMPRE arranca en absoluto. El modo touchpad sigue en el codigo,
// pero solo se activa si algo lo pone a proposito; hoy nada lo hace.
function vv(id){return document.getElementById(id)}
function vivoEstado(t){var e=vv('vvEst');if(e)e.textContent=t}
// El boton se ilumina y se hunde en el mismo instante del toque, no cuando vuelve la
// respuesta. En el iPhone no hay vibracion desde la web: la sensacion la da esto.
(function(){
  if(window.__latidoPuesto)return;
  window.__latidoPuesto=true;
  function latir(el){
    if(!el||el.disabled)return;
    el.classList.add('pulsado');
    clearTimeout(el.__lat);
    el.__lat=setTimeout(function(){el.classList.remove('pulsado')},160);
  }
  document.addEventListener('pointerdown',function(e){
    var t=e.target;
    while(t&&t!==document.body){
      if(t.tagName==='BUTTON'||(t.tagName==='A'&&t.className&&String(t.className).indexOf('tema')>=0)){latir(t);return}
      t=t.parentNode;
    }
  },true);
})();
function vivoCSS(){
  if(vv('vivoEstilo'))return;
  var s=document.createElement('style');s.id='vivoEstilo';
  s.textContent=
  '#vivoCapa{position:fixed;inset:0;z-index:999;background:#05080e;display:flex;flex-direction:column;padding:calc(env(safe-area-inset-top) + 6px) 8px calc(env(safe-area-inset-bottom) + 8px);gap:6px}'+
  '#vivoCapa .vv-cab{display:flex;align-items:center;gap:8px;padding:0 2px;color:#eaf1fb;font-size:13px;flex:0 0 auto}'+
  '#vivoCapa .vv-tit{font-weight:700;white-space:nowrap}'+
  '#vivoCapa .vv-est{flex:1;min-width:0;color:#93a7c4;font-size:12px;text-align:right;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}'+
  '#vivoCapa .vv-g{background:rgba(255,255,255,.12);border:1px solid rgba(255,255,255,.22);color:#eaf1fb;border-radius:12px;padding:7px 10px;font-size:12px;font-family:inherit;backdrop-filter:blur(20px) saturate(180%);-webkit-backdrop-filter:blur(20px) saturate(180%);box-shadow:inset 0 1px 0 rgba(255,255,255,.25);flex:0 0 auto;line-height:1}'+
  '#vivoCapa .vv-g.on{background:rgba(59,120,255,.85);border-color:rgba(120,170,255,.6)}'+
  '#vivoCapa .vv-lienzo{flex:1;min-height:0;position:relative;display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:14px;background:#000;touch-action:none}'+
  '#vivoCapa .vv-lienzo img{max-width:none;max-height:none;display:block;user-select:none;-webkit-user-select:none;pointer-events:none;transform-origin:50% 50%;will-change:transform}'+
  '#vivoCapa .vv-zoom{position:absolute;right:8px;bottom:8px;z-index:5;background:rgba(10,16,26,.62);border:1px solid rgba(255,255,255,.18);color:#dce6f5;font-size:11px;padding:5px 9px;border-radius:10px;backdrop-filter:blur(14px);-webkit-backdrop-filter:blur(14px)}'+
  '#vivoCapa .vv-zoom.oculto{display:none}'+
  '#vivoCapa.vv-mini{inset:auto 10px calc(env(safe-area-inset-bottom) + 78px) auto;width:min(360px,66vw);padding:6px;border-radius:16px;background:rgba(8,12,20,.94);box-shadow:0 14px 38px rgba(0,0,0,.55);border:1px solid rgba(255,255,255,.12);gap:4px;z-index:998}'+
  '#vivoCapa.vv-mini .vv-cab{font-size:11px;gap:6px;padding:2px 2px 6px;justify-content:space-between}'+
  '.vv-asa{display:none}'+
  '#vivoCapa.vv-mini .vv-asa{display:flex;align-items:center;justify-content:center;width:38px;height:30px;border-radius:9px;background:rgba(255,255,255,.12);color:#cfe0ff;font-size:13px;letter-spacing:1px;touch-action:none;flex:0 0 auto}'+
  '#vivoCapa.vv-mini .vv-est{font-size:10px}'+
  '#vivoCapa.vv-mini .vv-pie,#vivoCapa.vv-mini .vv-teclas,#vivoCapa.vv-mini #vvVel,#vivoCapa.vv-mini #vvZoom,#vivoCapa.vv-mini .vv-flot{display:none}'+
  '#vivoCapa.vv-mini .vv-lienzo{border-radius:10px}'+
  '#vivoCapa.vv-mini .vv-g{padding:5px 8px;font-size:11px;border-radius:9px}'+
  '#vivoCapa .vv-flot{position:fixed;z-index:1001;width:46px;height:46px;border-radius:15px;background:rgba(20,30,46,.88);border:1px solid rgba(255,255,255,.24);color:#eaf1fb;font-size:18px;display:flex;align-items:center;justify-content:center;backdrop-filter:blur(16px);-webkit-backdrop-filter:blur(16px);box-shadow:0 10px 24px rgba(0,0,0,.5);touch-action:none;user-select:none;-webkit-user-select:none}'+
  '#vivoCapa .vv-flot.on{background:rgba(59,120,255,.92);border-color:rgba(120,170,255,.6)}'+
  '#vivoCapa .vv-menu{position:fixed;z-index:1004;width:46px;height:46px;border-radius:15px;background:rgba(20,30,46,.72);border:1px solid rgba(255,255,255,.22);color:#eaf1fb;font-size:19px;display:none;align-items:center;justify-content:center;backdrop-filter:blur(16px);-webkit-backdrop-filter:blur(16px);box-shadow:0 10px 24px rgba(0,0,0,.45);touch-action:none;user-select:none;-webkit-user-select:none;opacity:.9}'+
  '#vivoCapa.vv-full .vv-menu{display:flex}'+
  '#vivoCapa .vv-menu.abierto{opacity:1;background:rgba(59,120,255,.9);border-color:rgba(120,170,255,.6)}'+
  '#vivoCapa .vv-panel{position:fixed;z-index:1004;display:none;flex-direction:column;gap:6px;padding:6px;border-radius:16px;background:rgba(14,20,32,.86);border:1px solid rgba(255,255,255,.16);backdrop-filter:blur(22px) saturate(180%);-webkit-backdrop-filter:blur(22px) saturate(180%);box-shadow:0 14px 34px rgba(0,0,0,.5)}'+
  '#vivoCapa .vv-panel.ver{display:flex}'+
  '#vivoCapa .vv-panel button{width:46px;height:42px;border-radius:12px;background:rgba(255,255,255,.08);border:1px solid rgba(255,255,255,.14);color:#eaf1fb;font-size:16px;font-family:inherit;display:flex;align-items:center;justify-content:center}'+
  '#vivoCapa.vv-mini.vv-ctrl .vv-lienzo{box-shadow:0 0 0 2px rgba(59,120,255,.85)}'+
  '#vivoCapa.vv-mini #vvReset,#vivoCapa.vv-mini #vvTit,#vivoCapa.vv-mini #vvEst{display:none}'+
  '#vivoCapa.vv-mini .vv-cab{justify-content:flex-end}'+
  '#vivoCapa .vv-estirar{display:none;position:absolute;right:1px;bottom:1px;width:28px;height:28px;z-index:6;touch-action:none;cursor:nwse-resize;border-bottom-right-radius:10px}'+
  '#vivoCapa .vv-estirar:after{content:"";position:absolute;right:6px;bottom:6px;width:12px;height:12px;border-right:2px solid rgba(255,255,255,.55);border-bottom:2px solid rgba(255,255,255,.55);border-bottom-right-radius:3px}'+
  '#vivoCapa.vv-mini .vv-estirar{display:block}'+
  '#vivoCapa .vv-punta{position:absolute;width:13px;height:19px;margin:-1px 0 0 -1px;pointer-events:none;z-index:4;opacity:0;transition:opacity .12s}'+
  '#vivoCapa .vv-punta.ver{opacity:1}'+
  '#vivoCapa .vv-punta svg{width:13px;height:19px;filter:drop-shadow(0 1px 1.5px rgba(0,0,0,.9)) drop-shadow(0 0 1px rgba(0,0,0,.95))}'+
  '#vivoCapa .vv-marca{position:absolute;width:26px;height:26px;margin:-13px 0 0 -13px;pointer-events:none;opacity:0;z-index:3;border-radius:50%;border:1.5px solid rgba(150,205,255,.9);box-shadow:0 0 0 1px rgba(0,0,0,.35),0 0 12px rgba(90,160,255,.45);transform:scale(.55);transition:opacity .18s ease,transform .18s ease}'+
  '#vivoCapa .vv-marca.ver{opacity:1;transform:scale(1)}'+
  '#vivoCapa .vv-marca.golpe{opacity:0;transform:scale(1.4);transition:opacity .3s ease,transform .3s ease}'+
  '#vivoCapa .vv-dedo{position:absolute;width:12px;height:12px;margin:-6px 0 0 -6px;border-radius:50%;background:rgba(255,255,255,.20);border:1px solid rgba(255,255,255,.38);pointer-events:none;opacity:0;z-index:2}'+
  // Tema claro: vidrio blanco translucido, como el iOS claro. Los bordes negros del video
  // eran el fondo del lienzo (#000) y el de la pantalla (#05080e); ahora son claros y el
  // cuadro se ve sin marcos negros alrededor.
  '#vivoCapa{background:linear-gradient(180deg,#f4f7fb,#e7edf6)}'+
  '#vivoCapa .vv-cab{color:#10161f}'+
  '#vivoCapa .vv-est{color:#5b6b80}'+
  '#vivoCapa .vv-g{background:rgba(255,255,255,.82);border:1px solid rgba(15,23,42,.12);color:#10161f;box-shadow:inset 0 1px 0 rgba(255,255,255,.95),0 1px 3px rgba(15,23,42,.08)}'+
  '#vivoCapa .vv-g.on{background:rgba(47,107,255,.92);border-color:rgba(47,107,255,.9);color:#fff}'+
  '#vivoCapa .vv-lienzo{background:#e9eef5;box-shadow:inset 0 0 0 1px rgba(15,23,42,.06)}'+
  '#vivoCapa .vv-teclas button{background:rgba(255,255,255,.96);border-color:rgba(15,23,42,.18);color:#10161f;box-shadow:0 1px 2px rgba(15,23,42,.12)}'+
  '#vivoCapa.vv-full .vv-teclas{background:rgba(255,255,255,.9);backdrop-filter:blur(18px) saturate(180%);-webkit-backdrop-filter:blur(18px) saturate(180%);padding:6px;border-radius:14px;box-shadow:0 8px 24px rgba(15,23,42,.16)}'+
  '#vivoCapa.vv-dark.vv-full .vv-teclas{background:rgba(10,16,26,.78);box-shadow:0 8px 24px rgba(0,0,0,.4)}'+
  '#vivoCapa .vv-teclas button.vv-esc.on{background:rgba(34,197,94,.18);border-color:rgba(34,197,94,.55);color:#14532d}'+
  '#vivoCapa .vv-teclas button.vv-esc.mal{background:rgba(239,68,68,.16);border-color:rgba(239,68,68,.55);color:#7f1d1d}'+
  '#vivoCapa .vv-palcaja{position:fixed;left:50%;top:50%;transform:translate(-50%,-50%);z-index:1010;display:none;width:min(320px,86vw);padding:16px;border-radius:18px;background:#fff;color:#10161f;box-shadow:0 20px 50px rgba(15,23,42,.3);border:1px solid rgba(15,23,42,.12);font-family:inherit}'+
  '#vivoCapa .vv-palcaja.ver{display:block}'+
  '#vivoCapa .vv-palcaja h4{margin:0 0 4px;font-size:15px}'+
  '#vivoCapa .vv-palcaja p{margin:0 0 10px;font-size:12px;line-height:1.45;color:#5a6b82;white-space:normal;overflow-wrap:anywhere}'+
  '#vivoCapa .vv-palcaja input{width:100%;padding:11px 12px;border-radius:12px;border:1px solid rgba(15,23,42,.2);background:rgba(15,23,42,.04);color:#10161f;font-size:16px;font-family:inherit}'+
  '#vivoCapa .vv-palcaja .mal{color:#c0392b;font-size:12px;margin-top:8px;min-height:16px;white-space:normal;overflow-wrap:anywhere}'+
  '#vivoCapa .vv-palcaja .fila{display:flex;gap:8px;margin-top:6px}'+
  '#vivoCapa .vv-palcaja button{flex:1;padding:11px;border-radius:12px;border:1px solid rgba(15,23,42,.16);background:transparent;color:#10161f;font-size:14px;font-family:inherit}'+
  '#vivoCapa .vv-palcaja button.pri{background:#1f5fe0;border-color:#1f5fe0;color:#fff}'+
  '#vivoCapa button{transition:transform .07s ease,filter .07s ease}'+
  '#vivoCapa .pulsado{transform:scale(.955)!important;filter:brightness(1.14)!important}'+
  '#vivoCapa.vv-dark .vv-palcaja{background:#121a29;color:#eaf1fb;border-color:rgba(255,255,255,.16)}'+
  '#vivoCapa.vv-dark .vv-palcaja p{color:#93a7c4}'+
  '#vivoCapa.vv-dark .vv-palcaja input{background:rgba(255,255,255,.08);border-color:rgba(255,255,255,.2);color:#eaf1fb}'+
  '#vivoCapa.vv-dark .vv-palcaja button{color:#eaf1fb;border-color:rgba(255,255,255,.2)}'+
  '#vivoCapa.vv-dark .vv-palcaja .mal{color:#ffb3b3}'+
  '#vivoCapa .vv-pie input{background:rgba(255,255,255,.92);border-color:rgba(15,23,42,.12);color:#10161f}'+
  '#vivoCapa .vv-zoom{background:rgba(255,255,255,.85);border-color:rgba(15,23,42,.12);color:#243044}'+
  '#vivoCapa .vv-aviso{background:rgba(244,247,251,.95);color:#10161f}'+
  '#vivoCapa .vv-flot,#vivoCapa .vv-menu{background:rgba(255,255,255,.88);border-color:rgba(15,23,42,.12);color:#10161f;box-shadow:0 10px 24px rgba(15,23,42,.18)}'+
  '#vivoCapa .vv-panel{background:rgba(255,255,255,.92);border-color:rgba(15,23,42,.12);box-shadow:0 14px 34px rgba(15,23,42,.2)}'+
  '#vivoCapa .vv-panel button{background:rgba(15,23,42,.05);border-color:rgba(15,23,42,.1);color:#10161f}'+
  '#vivoCapa.vv-mini{background:rgba(255,255,255,.94);box-shadow:0 14px 38px rgba(15,23,42,.26);border-color:rgba(15,23,42,.1)}'+
  '#vivoCapa .vv-estirar:after{border-color:rgba(15,23,42,.4)}'+
  '#vivoCapa .vv-dedo{background:rgba(15,23,42,.12);border-color:rgba(15,23,42,.26)}'+
  '#vivoCapa .vv-aviso button{background:#2f6bff}'+
  '@media (max-width:560px){#vivoCapa #vvVel,#vivoCapa #vvReset,#vivoCapa #vvMenos,#vivoCapa #vvMas{display:none}}'+
  '#vivoCapa.vv-dark{background:#05080e}'+
  '#vivoCapa.vv-dark .vv-cab{color:#eaf1fb}'+
  '#vivoCapa.vv-dark .vv-est{color:#93a7c4}'+
  '#vivoCapa.vv-dark .vv-g{background:rgba(255,255,255,.12);border-color:rgba(255,255,255,.22);color:#eaf1fb;box-shadow:inset 0 1px 0 rgba(255,255,255,.25)}'+
  '#vivoCapa.vv-dark .vv-g.on{background:rgba(59,120,255,.85);border-color:rgba(120,170,255,.6)}'+
  '#vivoCapa.vv-dark .vv-lienzo{background:#000;box-shadow:none}'+
  '#vivoCapa.vv-dark .vv-teclas button{background:rgba(255,255,255,.09);border-color:rgba(255,255,255,.18);color:#dce6f5}'+
  '#vivoCapa.vv-dark .vv-pie input{background:rgba(255,255,255,.08);border-color:rgba(255,255,255,.16);color:#eaf1fb}'+
  '#vivoCapa.vv-dark .vv-zoom{background:rgba(10,16,26,.62);border-color:rgba(255,255,255,.18);color:#dce6f5}'+
  '#vivoCapa.vv-dark .vv-aviso{background:rgba(5,8,14,.86);color:#eaf1fb}'+
  '#vivoCapa.vv-dark .vv-flot,#vivoCapa.vv-dark .vv-menu{background:rgba(20,30,46,.88);border-color:rgba(255,255,255,.24);color:#eaf1fb}'+
  '#vivoCapa.vv-dark .vv-panel{background:rgba(14,20,32,.86);border-color:rgba(255,255,255,.16)}'+
  '#vivoCapa.vv-dark .vv-panel button{background:rgba(255,255,255,.08);border-color:rgba(255,255,255,.14);color:#eaf1fb}'+
  '#vivoCapa.vv-dark.vv-mini{background:rgba(8,12,20,.94);border-color:rgba(255,255,255,.12)}'+
  '#vivoCapa .vv-aviso{display:none;position:absolute;inset:0;align-items:center;justify-content:center;text-align:center;font-size:14px;line-height:1.6;padding:24px;z-index:4}'+
  '#vivoCapa .vv-aviso.ver{display:flex}'+
  '#vivoCapa .vv-aviso button{margin-top:14px;background:#3b78ff;border:0;color:#fff;border-radius:12px;padding:10px 16px;font-size:14px;font-family:inherit}'+
  '#vivoCapa .vv-pie{display:flex;gap:6px;flex:0 0 auto}'+
  '#vivoCapa .vv-pie input{flex:1;min-width:0;background:rgba(255,255,255,.08);border:1px solid rgba(255,255,255,.16);color:#eaf1fb;border-radius:12px;padding:11px 12px;font-size:15px;font-family:inherit}'+
  '#vivoCapa .vv-pie button{background:#3b78ff;border:0;color:#fff;border-radius:12px;padding:0 14px;font-size:14px;font-family:inherit;flex:0 0 auto}'+
  '#vivoCapa .vv-teclas{display:flex;flex-wrap:wrap;gap:6px;flex:0 0 auto}'+
  '#vivoCapa .vv-teclas button{flex:0 1 auto;background:rgba(255,255,255,.09);border:1px solid rgba(255,255,255,.18);color:#dce6f5;border-radius:10px;padding:9px 10px;font-size:12px;font-family:inherit;white-space:nowrap}'+
  '#vivoCapa .vv-teclas button.vv-esc{background:rgba(255,255,255,.09)}'+
  '#vivoCapa .vv-teclas button.vv-esc.on{background:rgba(80,220,140,.22);border-color:rgba(80,220,140,.55);color:#c8f7dd}'+
  '#vivoCapa .vv-teclas button.vv-esc.mal{background:rgba(239,68,68,.22);border-color:rgba(239,68,68,.55);color:#fecaca}'+
  '#vivoCapa .vv-mas{flex:0 0 auto}'+
  '#vivoKb{position:fixed;left:0;right:0;bottom:0;z-index:1002;display:none;padding:6px 6px calc(env(safe-area-inset-bottom) + 6px);background:rgba(14,20,32,.82);backdrop-filter:blur(30px) saturate(180%);-webkit-backdrop-filter:blur(30px) saturate(180%);border-top:1px solid rgba(255,255,255,.14);box-shadow:0 -14px 40px rgba(0,0,0,.5)}'+
  '#vivoKb.ver{display:block}'+
  '#vivoKb .kb-asa{display:flex;align-items:center;gap:8px;padding:4px 6px 8px;color:#93a7c4;font-size:11px;touch-action:none;cursor:grab}'+
  '#vivoKb .kb-asa b{flex:1;font-weight:600;color:#dce6f5}'+
  '#vivoKb .kb-asa span{background:rgba(255,255,255,.1);border:1px solid rgba(255,255,255,.2);border-radius:9px;padding:4px 9px;color:#eaf1fb}'+
  '#vivoKb .kb-fila{display:flex;gap:4px;margin-bottom:4px;justify-content:center}'+
  '#vivoKb .kb-fila button{flex:1 1 0;min-width:0;height:40px;background:rgba(255,255,255,.10);border:1px solid rgba(255,255,255,.14);color:#eaf1fb;border-radius:8px;font-size:15px;font-family:inherit;padding:0;box-shadow:inset 0 1px 0 rgba(255,255,255,.14)}'+
  '#vivoKb .kb-fila button.ancho{flex:1.6 1 0;font-size:12px}'+
  '#vivoKb .kb-fila button.esp{flex:3.2 1 0;font-size:12px}'+
  '#vivoKb .kb-fila button.act{background:rgba(59,120,255,.8);border-color:rgba(120,170,255,.5)}'+
  '#vivoKb.llano .kb-fila button{height:34px;font-size:14px}'+
  '#vivoIn #vivoCapa.vv-full{position:fixed!important;inset:0!important;width:100vw!important;height:100dvh!important;max-height:100dvh!important;left:0!important;top:0!important;margin:0!important;z-index:1000!important}'+
  '#vivoCapa.vv-full{position:fixed!important;inset:0!important;left:0!important;top:0!important;width:100vw!important;height:100dvh!important;max-height:100dvh!important;margin:0!important;padding:0!important;border-radius:0!important;z-index:1000!important;display:flex!important;flex-direction:column!important;background:linear-gradient(180deg,#f4f7fb,#e7edf6)!important}'+
  '#vivoCapa.vv-dark.vv-full{background:#04080e!important}'+
  // El cuadro manda: la ventana mide lo que mide el video, no toda la pantalla. Antes el lienzo
  // se estiraba a 844 px y el video quedaba como una tira perdida en medio de un hueco.
  '#vivoCapa.vv-full .vv-lienzo{flex:0 0 auto!important;height:auto!important;max-height:none!important;width:100%!important;border-radius:0!important}'+
  '#vivoCapa.vv-full .vv-cab{display:flex!important;position:absolute!important;left:0!important;right:0!important;top:0!important;z-index:1008!important;background:linear-gradient(180deg,rgba(255,255,255,.97),rgba(255,255,255,0))!important}'+
  '#vivoCapa.vv-dark.vv-full .vv-cab{background:linear-gradient(180deg,rgba(4,8,14,.92),rgba(4,8,14,0))!important}'+
  // En pantalla completa las teclas y el interruptor de escucha se quedan, pegados abajo y
  // flotando sobre el fondo claro: sin eso la mitad de abajo de la pantalla era un hueco vacio
  // y desde el telefono no habia donde tocar nada.
  '#vivoCapa.vv-full .vv-teclas{display:flex!important;position:relative!important;left:auto!important;right:auto!important;bottom:auto!important;z-index:1007!important;justify-content:center!important;margin:8px 8px 0!important;padding:8px!important;border-radius:14px!important;background:#ffffff!important;box-shadow:0 6px 20px rgba(15,23,42,.12)!important}'+
  '#vivoCapa.vv-full .vv-teclas button{color:#0f172a!important;border-color:rgba(15,23,42,.22)!important;background:#f6f8fb!important}'+
  '#vivoCapa.vv-full .vv-pie{display:none}'+
  '#vivoCapa.vv-full{padding:2px!important;padding-top:calc(env(safe-area-inset-top) + 46px)!important}'+
  '#vivoCapa.vv-full .vv-lienzo{border-radius:6px}'+
  '#vivoCapa .vv-cab{flex-wrap:wrap;row-gap:6px}'+
  '#vivoCapa .vv-est{flex:1 1 90px}'+
  '#vivoCapa .vv-lienzo{min-height:190px}'+
  '#vivoCapa .vv-vacio{position:absolute;inset:0;pointer-events:none;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:8px;z-index:5;color:#cfe0ff;text-align:center;padding:16px;font-size:13px;background:rgba(4,8,14,.55)}'+
  '#vivoCapa .vv-vacio b{font-size:14px}'+
  '#vivoCapa .vv-vacio.oculto{display:none}'+
  '#vivoCapa .vv-vacio.mal{background:rgba(60,8,8,.72);color:#ffd9d9}'+
  '#vivoCapa .vv-vacio button{pointer-events:auto}'+
  '#vivoCapa .vv-gtxt{width:auto;min-width:64px;padding:0 10px;font-size:12px;font-weight:700;letter-spacing:.2px}'+
  '#vivoCapa .vv-solo{display:none;position:absolute;left:8px;right:8px;top:8px;z-index:7;align-items:center;gap:8px;flex-wrap:wrap;justify-content:center;padding:10px 12px;border-radius:12px;background:rgba(120,20,20,.92);color:#fff;font-size:13px;line-height:1.3;text-align:center;box-shadow:0 6px 18px rgba(0,0,0,.45)}'+
  '#vivoCapa .vv-solo b{font-size:14px}'+
  '#vivoCapa.vv-solo-on .vv-solo{display:flex}'+
  '#vivoCapa.vv-solo-on .vv-lienzo{box-shadow:0 0 0 3px rgba(220,70,70,.9) inset}'+
  // Safari: con el dedo sostenido para el clic derecho sacaba su seleccion azul y su lupa
  // por encima de la vista. Nada de dentro de la vista se puede seleccionar ni saca menu.
  '#vivoCapa,#vivoCapa *{user-select:none!important;-webkit-user-select:none!important;-webkit-touch-callout:none!important;-webkit-tap-highlight-color:transparent!important}'+
  '#vivoCapa input,#vivoCapa textarea{user-select:text!important;-webkit-user-select:text!important}'+
  '#vivoCapa .vv-lienzo,#vivoCapa .vv-lienzo *{touch-action:none!important;-webkit-touch-callout:none!important;-webkit-user-select:none!important;user-select:none!important}'+
  '#vivoCapa .vv-lienzo{outline:none!important}'+
  '#vivoCapa .vv-marca,#vivoCapa .vv-dedo,#vivoCapa .vv-punta{pointer-events:none!important;user-select:none!important;-webkit-user-select:none!important}';
  document.head.appendChild(s);
}
function vivoCapa(){
  vivoCSS();
  if(vv('vivoCapa'))return;
  var d=document.createElement('div');d.id='vivoCapa';
  d.innerHTML='<div class="vv-cab" id="vvCab"><div class="vv-asa" id="vvAsa" aria-label="Mover la ventana">\u22EE\u22EE</div><div class="vv-tit" id="vvTit">Vista en vivo</div><div class="vv-est" id="vvEst">conectando</div>'+
    '<button class="vv-g" id="vvVel" aria-label="Velocidad del cursor">100%</button>'+
    '<button class="vv-g" id="vvReset" aria-label="Ver todo">⤢</button>'+
    '<button class="vv-g" id="vvMenos" aria-label="Alejar">−</button>'+
    '<button class="vv-g" id="vvMas" aria-label="Acercar">+</button>'+
    '<button class="vv-g" id="vvMini" aria-label="Minimizar">\u2013</button><button class="vv-g" id="vvSol" aria-label="Cambiar el tema">\u2600</button>'+
    '<button class="vv-g vv-gtxt" id="vvCtrl" aria-label="Control del puntero">Control</button>'+
    '<button class="vv-g" id="vvSacar" aria-label="Sacar de la pagina">⇱</button><button class="vv-g" id="vvFull" aria-label="Pantalla completa">⛶</button>'+
    '<button class="vv-g" id="vvX">✕</button></div>'+
    '<div class="vv-estirar" id="vvEstirar" aria-label="Cambiar el tamano"></div><div class="vv-lienzo" id="vvLienzo"><img id="vvImg" alt=""><div class="vv-marca" id="vvMarca"></div><div class="vv-punta" id="vvPunta"><svg viewBox="0 0 24 24"><path d="M5 2.5 19 12l-6.2 1.1L15.4 20l-2.3 1.1-2.6-6.9L5 18.4z" fill="#ffffff" stroke="#111a2b" stroke-width="1.3" stroke-linejoin="round"/></svg></div><div class="vv-dedo" id="vvDedo"></div><div class="vv-vacio" id="vvVacio"><b>Esperando la imagen de la m\u00E1quina\u2026</b><span id="vvVacioTxt">Si no llega en unos segundos, te aviso.</span></div><div class="vv-zoom oculto" id="vvZoom">1x</div><div class="vv-solo" id="vvSolo"><b>Solo ver</b><span>No puedes mover el puntero. Toca <b>Control</b> arriba para tomarlo.</span></div><div class="vv-aviso" id="vvAviso"></div></div>'+
    '<div class="vv-flot" id="vvKbFlot" aria-label="Teclado">⌨</div><div class="vv-menu" id="vvMenu" aria-label="Controles">\u22EF</div><div class="vv-panel" id="vvPanel"><button id="vvPz" aria-label="Alejar">\u2212</button><button id="vvPz2" aria-label="Acercar">+</button><button id="vvPf" aria-label="Salir de pantalla completa">\u2922</button><button id="vvPx" aria-label="Cerrar la vista">\u2715</button></div><div class="vv-palcaja" id="vvPalCaja"><h4>Palabra de activaci\xF3n</h4><p>Es la que despierta al Visor. Una sola palabra, sin espacios ni signos, de 3 a 20 letras o n\xFAmEros.</p><input id="vvPalIn" maxlength="20" autocapitalize="none" autocomplete="off" spellcheck="false"><div class="mal" id="vvPalErr"></div><div class="fila"><button id="vvPalNo">Cancelar</button><button class="pri" id="vvPalSi">Guardar</button></div></div>'+
    '<div class="vv-pie"><input id="vvTexto" placeholder="Escribe para la maquina" autocomplete="off" autocapitalize="off" spellcheck="false"><button id="vvEnviar">Enviar</button></div>'+
    '<div class="vv-teclas" id="vvTeclas"><button data-k="enter">Enter</button><button data-k="esc">Esc</button><button data-k="tab">Tab</button><button data-k="borrar">Borrar</button><button data-k="ctrl+z">Ctrl+Z</button><button data-r="1">Rueda arriba</button><button data-r="-1">Rueda abajo</button><button data-der="1">Clic derecho</button></div>';
  try{ if((document.documentElement.getAttribute('data-tema')||'claro')==='obscuro')d.classList.add('vv-dark') }catch(e){}
  vivoMontar('linea',d);
  try{window.addEventListener('resize',function(){vivoAjusta(true)});window.addEventListener('orientationchange',function(){setTimeout(function(){vivoAjusta(true)},120)})}catch(e){}
  vv('vvX').onclick=vivoCerrar;
  vv('vvMenos').onclick=function(){vivoZoom(-1)};
  vv('vvMas').onclick=function(){vivoZoom(1)};
  vv('vvFull').onclick=vivoFull;
  var sac=vv('vvSacar');if(sac)sac.onclick=function(e){e.stopPropagation();vivoPiP()};
  var lz=vv('vvLienzo');
  // El dedo sostenido (clic derecho) hacia que Safari seleccionara texto y pasara la seleccion
  // del equipo al navegador. Aqui se apaga: ni seleccion, ni lupa, ni menu de iOS. Los botones
  // que viven dentro de la vista (Reabrir) se dejan en paz para que sigan respondiendo.
  (function(){
    var capa=vv('vivoCapa');
    var esBoton=function(t){
      try{return !!(t&&t.closest&&t.closest('button,input,select,textarea,a,label'))}catch(e){return false}
    };
    var apagar=function(e){
      if(esBoton(e.target))return;
      try{e.preventDefault()}catch(x){}
      try{e.stopPropagation()}catch(x){}
    };
    var soloMenu=function(e){
      try{e.preventDefault()}catch(x){}
      try{e.stopPropagation()}catch(x){}
    };
    var tactiles=['touchstart','touchmove','touchend','touchcancel'];
    for(var i=0;i<tactiles.length;i++)lz.addEventListener(tactiles[i],apagar,{passive:false});
    lz.addEventListener('contextmenu',apagar,{passive:false});
    lz.addEventListener('selectstart',soloMenu,{passive:false});
    if(capa){
      capa.addEventListener('contextmenu',soloMenu,{passive:false});
      capa.addEventListener('selectstart',soloMenu,{passive:false});
      capa.addEventListener('gesturestart',soloMenu,{passive:false});
    }
  })();
  vv('vvZoom').onclick=function(e){e.stopPropagation();vivoReset()};
  vv('vvReset').onclick=function(e){e.stopPropagation();vivoReset()};
  vv('vvCtrl').onclick=function(e){
    e.stopPropagation();
    VIVO.ctrl=!VIVO.ctrl;
    vivoCtrl(VIVO.ctrl);
    vivoEstado(VIVO.ctrl?'en vivo \u00B7 control activo':'en vivo \u00B7 solo ver');
  };
  vivoCtrl(VIVO.ctrl);
  vv('vvVel').onclick=function(e){e.stopPropagation();vivoVelocidad()};
  lz.addEventListener('pointerdown',function(e){
    if(!VIVO.sala)return;
    if(!VIVO.ctrl){e.preventDefault();vivoAviso('Solo ver: no se manda nada. Toca Control arriba para mover el puntero.',false);return}
    if(VIVO.ultimoCuadro&&Date.now()-VIVO.ultimoCuadro>6000)vivoAviso('La m\u00E1quina lleva varios segundos sin mandar imagen: los toques no le est\u00E1n llegando. Cierra la vista y \u00E1brela otra vez.',false);
    e.preventDefault();
    VIVO.pts[e.pointerId]={x:e.clientX,y:e.clientY};
    try{lz.setPointerCapture(e.pointerId)}catch(x){}
    var ids=Object.keys(VIVO.pts);
    if(ids.length>=2){
      VIVO.modo='pinza';VIVO.arrastre=null;clearTimeout(VIVO.largoT);VIVO.largo=false;
      VIVO.dos={t:Date.now(),d0:vivoPinzaDatos().d,mov:false};
      VIVO.pinza=vivoPinzaDatos();
      VIVO.pinza.d0=VIVO.pinza.d;VIVO.pinza.z0=VIVO.z;VIVO.pinza.tx0=VIVO.tx;VIVO.pinza.ty0=VIVO.ty;VIVO.pinza.m0={x:VIVO.pinza.m.x,y:VIVO.pinza.m.y};
      VIVO.dedo=null;vivoDedo(null);
      return;
    }
    VIVO.modo='duda';
    VIVO.largo=false;
    VIVO.postPinza=false;
    VIVO.arrastre={x:e.clientX,y:e.clientY,lx:e.clientX,ly:e.clientY,t:Date.now()};
    vivoDedo(e);
    // Pulsacion larga (500 ms sin mover) = clic derecho, como AnyDesk. Se avisa con el anillo
    // ANTES de disparar: el clic no sale hasta que levanta el dedo.
    clearTimeout(VIVO.largoT);
    VIVO.largoT=setTimeout(function(){
      if(VIVO.modo!=='duda'||!VIVO.sala||!VIVO.ctrl)return;
      VIVO.largo=true;
      vivoPintaCursor();
      try{if(navigator.vibrate)navigator.vibrate(12)}catch(x){}
    },500);
  });
  lz.addEventListener('pointermove',function(e){
    if(!VIVO.sala)return;
    if(VIVO.pts[e.pointerId])VIVO.pts[e.pointerId]={x:e.clientX,y:e.clientY};
    if(VIVO.modo==='pinza'){
      var d=vivoPinzaDatos();
      if(VIVO.pinza&&VIVO.pinza.d0>8){
        if(!(VIVO.pinza.z0>0))VIVO.pinza.z0=1;
        var z=Math.max(1,Math.min(5,VIVO.pinza.z0*(d.d/VIVO.pinza.d0)));
        if(VIVO.dos&&Math.abs(d.d/(VIVO.dos.d0||1)-1)>0.05)VIVO.dos.mov=true;
        var c=vivoCentro();
        var ux=VIVO.pinza.m0.x-c.x-VIVO.pinza.tx0, uy=VIVO.pinza.m0.y-c.y-VIVO.pinza.ty0;
        vivoFijar(z, d.m.x-c.x-(z/VIVO.pinza.z0)*ux, d.m.y-c.y-(z/VIVO.pinza.z0)*uy);
      }
      return;
    }
    if(VIVO.modo==='duda'){
      var ax=e.clientX-VIVO.arrastre.x, ay=e.clientY-VIVO.arrastre.y;
      // En un telefono un dedo se mueve entre 6 y 10 px al tocar: con umbral de 5 px el toque
      // se tomaba como arrastre y el clic se perdia. Ahora se aguantan 12 px siempre.
      var umbral=12;
      if(Math.abs(ax)+Math.abs(ay)<=umbral)return;
      clearTimeout(VIVO.largoT);VIVO.largo=false;vivoPintaCursor();
      // Con la imagen ampliada, un dedo recorre la imagen (no manda nada a la maquina).
      // Sin ampliar, se comporta como touchpad, igual que antes.
      if(VIVO.z>1.02){
        VIVO.modo='mover';
        VIVO.arrastre.lx=e.clientX;VIVO.arrastre.ly=e.clientY;
        VIVO.dedo=null;vivoDedo(null);
        return;
      }
      VIVO.modo='arrastre';
      VIVO.arrastre.lx=e.clientX;VIVO.arrastre.ly=e.clientY;
      vivoEnviar({tipo:'arrastrar',x:VIVO.cx,y:VIVO.cy,x2:VIVO.cx,y2:VIVO.cy});
    }
    if(VIVO.modo==='mover'){
      vivoFijar(VIVO.z,VIVO.tx+(e.clientX-VIVO.arrastre.lx),VIVO.ty+(e.clientY-VIVO.arrastre.ly));
      VIVO.arrastre.lx=e.clientX;VIVO.arrastre.ly=e.clientY;
      return;
    }
    if(VIVO.modo==='arrastre'){
      vivoMueve(e.clientX-VIVO.arrastre.lx,e.clientY-VIVO.arrastre.ly);
      VIVO.arrastre.lx=e.clientX;VIVO.arrastre.ly=e.clientY;
      vivoDedo(e);
    }
  });
  lz.addEventListener('pointerup',function(e){
    if(!VIVO.sala)return;
    delete VIVO.pts[e.pointerId];
    var quedan=Object.keys(VIVO.pts).length;
    if(VIVO.modo==='pinza'){
      VIVO.pinza=null;
      var dosP=VIVO.dos||{};
      var tapDos=!dosP.mov&&Date.now()-Number(dosP.t||0)<450;
      if(tapDos){
        // Dos dedos quietos y rapidos = clic derecho, como AnyDesk. Se dispara al levantar el
        // primero; el dedo que quede ya no manda clic izquierdo.
        vivoDer();
        VIVO.dos=null;VIVO.postPinza=true;
        VIVO.modo=quedan===1?'duda':'';
        if(quedan===1){
          var idd=Object.keys(VIVO.pts)[0];
          VIVO.arrastre={x:VIVO.pts[idd].x,y:VIVO.pts[idd].y,lx:VIVO.pts[idd].x,ly:VIVO.pts[idd].y,t:Date.now()};
        }
        VIVO.dedo=null;vivoDedo(null);
        return;
      }
      if(quedan===1){
        var id=Object.keys(VIVO.pts)[0];
        VIVO.modo='duda';
        VIVO.arrastre={x:VIVO.pts[id].x,y:VIVO.pts[id].y,lx:VIVO.pts[id].x,ly:VIVO.pts[id].y,t:Date.now()};
      }else{VIVO.dos=null;VIVO.modo='';VIVO.dedo=null;vivoDedo(null)}
      return;
    }
    if(VIVO.modo==='duda'){
      if(VIVO.postPinza){
        VIVO.postPinza=false;VIVO.modo='';clearTimeout(VIVO.largoT);
        VIVO.dedo=null;vivoDedo(null);
        return;
      }
      var dur=Date.now()-VIVO.arrastre.t;
      VIVO.modo='';
      clearTimeout(VIVO.largoT);
      if(VIVO.largo){
        // Se aguanto el dedo: clic derecho y nada mas. No se manda clic izquierdo.
        VIVO.largo=false;
        vivoDer();
        VIVO.dedo=null;vivoDedo(null);
        return;
      }
      if(dur<420){
        var dob=(Date.now()-Number(VIVO.tap||0))<330;
        VIVO.tap=Date.now();
        if(dob){
          var pq=vivoPos(e);
          VIVO.cx=pq.x;VIVO.cy=pq.y;vivoPintaCursor();
          vivoEnviar({tipo:'doble',x:VIVO.cx,y:VIVO.cy});
          VIVO.tap=0;
          return;
        }
        if(VIVO.toque==='touchpad'){vivoClic();vivoNota(e,{x:VIVO.cx,y:VIVO.cy})}
        else{
          var pp=vivoPos(e);
          VIVO.cx=pp.x;VIVO.cy=pp.y;
          vivoPintaCursor();
          vivoClic();
          vivoNota(e,pp);
        }
      }
      VIVO.dedo=null;vivoDedo(null);
      return;
    }
    if(VIVO.modo==='mover'){
      VIVO.modo='';
      VIVO.dedo=null;vivoDedo(null);
      return;
    }
    if(VIVO.modo==='arrastre'){
      VIVO.modo='';
      vivoEnviar({tipo:'soltar',x:VIVO.cx,y:VIVO.cy});
      VIVO.dedo=null;vivoDedo(null);
      return;
    }
    VIVO.dedo=null;vivoDedo(null);
  });
  lz.addEventListener('pointercancel',function(){VIVO.modo='';VIVO.pinza=null;VIVO.dedo=null;vivoDedo(null)});
  vv('vvEnviar').onclick=function(){
    var t=vv('vvTexto').value;if(!t)return;
    vivoEnviar({tipo:'texto',k:t});vv('vvTexto').value='';
  };
  vv('vvTexto').addEventListener('keydown',function(e){
    if(e.key==='Enter'){e.preventDefault();vv('vvEnviar').click()}
  });
  var bs=d.querySelectorAll('.vv-teclas button');
  for(var i=0;i<bs.length;i++){
    bs[i].onclick=function(){
      var k=this.getAttribute('data-k'),r=this.getAttribute('data-r'),dr=this.getAttribute('data-der');
      if(k)vivoEnviar({tipo:'tecla',k:k});
      else if(r)vivoEnviar({tipo:'rueda',delta:Number(r)*3});
      else if(dr)vivoEnviar({tipo:'clic_der',x:VIVO.cx,y:VIVO.cy})
    };
  }
  // Interruptor del modo escucha. Va aparte del bucle de arriba porque ese bucle le pone
  // su propio onclick a todo lo que este dentro de .vv-teclas.
  (function(){
    var t=vv('vvTeclas');if(!t)return;
    var b=document.createElement('button');b.id='vvEsc';b.className='vv-esc';
    b.textContent='Escuchar: sin dato';b.onclick=vivoEscCambiar;t.appendChild(b);
    // Prueba del raton a peticion de el. No manda nada si su Visor es viejo: el boton lo dice.
    var bm=document.createElement('button');bm.id='vvMov';bm.className='vv-esc';
    bm.textContent='Probar mouse';bm.onclick=vivoMovProbar;t.appendChild(bm);
    setTimeout(function(){vivoMovLeer(0)},1200);
    // La palabra que despierta al Visor, para verla y cambiarla desde el telefono.
    var bp=document.createElement('button');bp.id='vvPal';bp.className='vv-esc';
    bp.textContent='Palabra: sin dato';bp.onclick=vivoPalAbrir;t.appendChild(bp);
    setTimeout(function(){vivoPalLeer(0)},1600);
    var si=vv('vvPalSi'),no=vv('vvPalNo');
    if(si)si.onclick=vivoPalGuardar;
    if(no)no.onclick=vivoPalCerrar;
  })();
  try{
    var sg=Number(localStorage.getItem('visor-sens'));
    if(sg>0.2&&sg<3.1)VIVO.sens=sg;
  }catch(e){}
  vivoVelPintar();
  document.addEventListener('fullscreenchange',vivoFullPintar);
  (function(){
    var b=vv('vvKbFlot');if(!b)return;
    function poner(x,y){
      var w=window.innerWidth,h=window.innerHeight;
      x=Math.max(4,Math.min(w-50,x));y=Math.max(4,Math.min(h-50,y));
      b.style.left=x+'px';b.style.top=y+'px';b.style.right='auto';b.style.bottom='auto';
    }
    var pos=null;
    try{pos=JSON.parse(localStorage.getItem('visor-kb-pos')||'null')}catch(e){}
    if(pos&&isFinite(pos.x)&&isFinite(pos.y))poner(pos.x,pos.y);
    else poner(window.innerWidth-60,Math.round(window.innerHeight*0.52));
    var arr=null;
    b.addEventListener('pointerdown',function(e){
      e.preventDefault();e.stopPropagation();
      var r=b.getBoundingClientRect();
      arr={dx:e.clientX-r.left,dy:e.clientY-r.top,mov:0};
      try{b.setPointerCapture(e.pointerId)}catch(x){}
    });
    b.addEventListener('pointermove',function(e){
      if(!arr)return;
      e.preventDefault();
      arr.mov++;
      poner(e.clientX-arr.dx,e.clientY-arr.dy);
    });
    b.addEventListener('pointerup',function(e){
      if(!arr)return;
      var mov=arr.mov;arr=null;
      try{localStorage.setItem('visor-kb-pos',JSON.stringify({x:parseFloat(b.style.left),y:parseFloat(b.style.top)}))}catch(x){}
      if(mov<=2)vivoTeclado(!VIVO.kb);
    });
    b.addEventListener('pointercancel',function(){arr=null});
  })();
  (function(){
    var cab=vv('vvAsa');if(!cab)return;
    var arr=null;
    cab.addEventListener('pointerdown',function(e){
      if(!VIVO.mini)return;
      var c=vv('vivoCapa');var r=c.getBoundingClientRect();
      arr={dx:e.clientX-r.left,dy:e.clientY-r.top,w:r.width};
      c.style.left=r.left+'px';c.style.top=r.top+'px';c.style.right='auto';c.style.bottom='auto';
      try{cab.setPointerCapture(e.pointerId)}catch(x){}
      e.preventDefault();
    });
    cab.addEventListener('pointermove',function(e){
      if(!arr)return;e.preventDefault();
      var c=vv('vivoCapa');
      var w=arr.w,h=c.offsetHeight||130;
      var x=Math.max(4,Math.min(window.innerWidth-w-4,e.clientX-arr.dx));
      var y=Math.max(4,Math.min(window.innerHeight-h-4,e.clientY-arr.dy));
      c.style.left=x+'px';c.style.top=y+'px';
    });
    cab.addEventListener('pointerup',function(){
      if(!arr)return;arr=null;
      var c=vv('vivoCapa');
      try{localStorage.setItem('visor-mini-pos',JSON.stringify({x:parseFloat(c.style.left),y:parseFloat(c.style.top)}))}catch(x){}
    });
    cab.addEventListener('pointercancel',function(){arr=null});
  })();
  (function(){
    var g=vv('vvEstirar');if(!g)return;
    var arr=null;
    g.addEventListener('pointerdown',function(e){
      if(!VIVO.mini)return;
      e.preventDefault();e.stopPropagation();
      var c=vv('vivoCapa'),r=c.getBoundingClientRect();
      arr={x:e.clientX,y:e.clientY,w:r.width,h:r.height};
      try{g.setPointerCapture(e.pointerId)}catch(x){}
    });
    g.addEventListener('pointermove',function(e){
      if(!arr)return;e.preventDefault();
      var c=vv('vivoCapa');
      var w=Math.max(170,Math.min(window.innerWidth-16,arr.w+(e.clientX-arr.x)));
      var h=Math.max(130,Math.min(window.innerHeight-80,arr.h+(e.clientY-arr.y)));
      c.style.width=w+'px';c.style.height=h+'px';
    });
    g.addEventListener('pointerup',function(){
      if(!arr)return;arr=null;
      var c=vv('vivoCapa');
      try{localStorage.setItem('visor-mini-tam',JSON.stringify({w:parseFloat(c.style.width)||0,h:parseFloat(c.style.height)||0}))}catch(x){}
    });
    g.addEventListener('pointercancel',function(){arr=null});
  })();
  (function(){
    var b=vv('vvMenu'),p=vv('vvPanel');if(!b||!p)return;
    function panelPos(){
      var r=b.getBoundingClientRect();
      var pw=p.offsetWidth||58,ph=p.offsetHeight||192;
      var x=r.left-pw-8;
      if(x<8)x=r.right+8;
      if(x+pw>window.innerWidth-8)x=Math.max(8,window.innerWidth-pw-8);
      var y=r.top+r.height/2-ph/2;
      y=Math.max(8,Math.min(window.innerHeight-ph-8,y));
      p.style.left=x+'px';p.style.top=y+'px';
    }
    function poner(x,y){
      var w=window.innerWidth,h=window.innerHeight;
      x=Math.max(4,Math.min(w-50,x));y=Math.max(4,Math.min(h-50,y));
      b.style.left=x+'px';b.style.top=y+'px';b.style.right='auto';b.style.bottom='auto';
      if(p.className.indexOf('ver')>=0)panelPos();
    }
    var pos=null;
    try{pos=JSON.parse(localStorage.getItem('visor-menu-pos')||'null')}catch(e){}
    if(pos&&isFinite(pos.x)&&isFinite(pos.y))poner(pos.x,pos.y);
    else poner(window.innerWidth-58,Math.round(window.innerHeight*0.3));
    var arr=null;
    b.addEventListener('pointerdown',function(e){
      e.preventDefault();e.stopPropagation();
      var r=b.getBoundingClientRect();
      arr={dx:e.clientX-r.left,dy:e.clientY-r.top,mov:0};
      try{b.setPointerCapture(e.pointerId)}catch(x){}
    });
    b.addEventListener('pointermove',function(e){
      if(!arr)return;e.preventDefault();
      arr.mov++;
      poner(e.clientX-arr.dx,e.clientY-arr.dy);
    });
    b.addEventListener('pointerup',function(){
      if(!arr)return;
      var mov=arr.mov;arr=null;
      try{localStorage.setItem('visor-menu-pos',JSON.stringify({x:parseFloat(b.style.left),y:parseFloat(b.style.top)}))}catch(x){}
      if(mov<=2){
        if(p.className.indexOf('ver')>=0)vivoPanelCerrar();
        else{b.classList.add('abierto');p.classList.add('ver');panelPos()}
      }
    });
    b.addEventListener('pointercancel',function(){arr=null});
    vv('vvMini').onclick=function(e){e.stopPropagation();vivoMini(!VIVO.mini)};
    vv('vvSol').onclick=function(e){e.stopPropagation();vivoTemaCambiar()};
    vv('vvPz').onclick=function(e){e.stopPropagation();vivoZoom(-1)};
    vv('vvPz2').onclick=function(e){e.stopPropagation();vivoZoom(1)};
    vv('vvPf').onclick=function(e){e.stopPropagation();vivoPanelCerrar();vivoFull()};
    vv('vvPx').onclick=function(e){e.stopPropagation();vivoPanelCerrar();vivoCerrar()};
  })();
}
/* El cursor remoto se dibuja ARRIBA del dedo: el toque se manda a un punto
   mas alto para que el dedo no tape lo que se esta apuntando (mismo criterio
   del simulador de formateo). La marca muestra donde cae de verdad. */
function vivoCaja(){
  var img=vv('vvImg'),lz=vv('vvLienzo');
  var r=img.getBoundingClientRect(),l=lz.getBoundingClientRect();
  return {r:r,ox:r.left-l.left,oy:r.top-l.top};
}
function vivoAjusta(recargar){
  var img=vv('vvImg'),lz=vv('vvLienzo');
  if(!img||!lz)return;
  if(recargar===true)VIVO.hLibre=0;
  var W=lz.clientWidth||0;
  // Si el lienzo ya se encogio al cuadro, el alto disponible se recuerda: si se midiera otra
  // vez el lienzo encogido, se desharia el encogido y volveria a oscilar.
  var H=VIVO.hLibre||lz.clientHeight||0;
  var nw=img.naturalWidth||VIVO.rw||0,nh=img.naturalHeight||VIVO.rh||0;
  if(!W||!H||!nw||!nh)return;
  // Safari no respeta max-height:100% dentro de un flex: la imagen se salia del lienzo por
  // abajo y lo que sobraba se veia como una franja muerta. Se mide y se pone en pixeles.
  // En el telefono el cuadro LLENA la pantalla (se recorta lo que sobra y se mueve con el
  // dedo, como el simulador de formateo); en la computadora se ve completo, sin recortes.
  var esTelefono=false;
  try{ esTelefono=window.matchMedia('(pointer:coarse)').matches || window.innerWidth<=600; }catch(e){ esTelefono=window.innerWidth<=600; }
  var k=esTelefono?Math.max(W/nw,H/nh):Math.min(W/nw,H/nh);
  var w=Math.max(1,Math.round(nw*k)),h=Math.max(1,Math.round(nh*k));
  if(img.style.width!==w+'px'||img.style.height!==h+'px'){img.style.width=w+'px';img.style.height=h+'px'}
  VIVO.llena=esTelefono;
  // En la computadora, si sobra alto (cuadro 16:9 en ventana alta), el lienzo se encoge al
  // cuadro en vez de dejar una caja vacia enorme alrededor. En el telefono no se encoge:
  // ahi el lienzo es la pantalla y la imagen lo llena.
  if(!esTelefono && H-h>8){if(!VIVO.hLibre)VIVO.hLibre=H;lz.style.flex='0 0 auto';lz.style.height=h+'px'}
  else{VIVO.hLibre=0;lz.style.flex='1';lz.style.height=''}
  vivoLimites();vivoFijar(VIVO.z,VIVO.tx,VIVO.ty)
}
function vivoMini(chico){
  VIVO.mini=chico===true;
  var c=vv('vivoCapa');if(!c)return;
  if(VIVO.mini){
    c.classList.add('vv-mini');vivoTeclado(false);vivoPanelCerrar();
    if(VIVO.full){VIVO.full=false;try{if(document.fullscreenElement&&document.exitFullscreen)document.exitFullscreen().catch(function(){})}catch(e){}}
    vivoMiniPoner();
  }else{
    c.classList.remove('vv-mini');
    c.style.left='';c.style.top='';c.style.right='';c.style.bottom='';
  }
}
function vivoMiniPoner(){
  var c=vv('vivoCapa');if(!c)return;
  var tam=null;try{tam=JSON.parse(localStorage.getItem('visor-mini-tam')||'null')}catch(e){}
  if(tam&&isFinite(tam.w)&&isFinite(tam.h)){
    c.style.width=Math.max(170,Math.min(window.innerWidth-16,tam.w))+'px';
    c.style.height=Math.max(130,Math.min(window.innerHeight-80,tam.h))+'px';
  }
  var p=null;try{p=JSON.parse(localStorage.getItem('visor-mini-pos')||'null')}catch(e){}
  if(!p||!isFinite(p.x)||!isFinite(p.y)){c.style.left='';c.style.top='';c.style.right='';c.style.bottom='';return}
  var w=c.offsetWidth||300,h=c.offsetHeight||130;
  c.style.left=Math.max(4,Math.min(window.innerWidth-w-4,p.x))+'px';
  c.style.top=Math.max(4,Math.min(window.innerHeight-h-4,p.y))+'px';
  c.style.right='auto';c.style.bottom='auto';
}
function vivoCtrl(ver){
  VIVO.ctrl=ver===true;
  var c=vv('vivoCapa'),b=vv('vvCtrl');
  if(c){if(VIVO.ctrl)c.classList.add('vv-ctrl');else c.classList.remove('vv-ctrl')}
  if(b){b.className='vv-g vv-gtxt'+(VIVO.ctrl?' on':'');b.textContent=VIVO.ctrl?'Control':'Solo ver';b.setAttribute('aria-label',VIVO.ctrl?'Control activo: tocar para solo ver':'Solo ver: tocar para tomar el control')}
  if(c){if(VIVO.ctrl)c.classList.remove('vv-solo-on');else c.classList.add('vv-solo-on')}
  if(!VIVO.ctrl){var m=vv('vvMarca');if(m)m.className='vv-marca'}
  try{vivoPintaCursor()}catch(e){}
}
function vivoPanelCerrar(){
  var p=vv('vvPanel'),b=vv('vvMenu');
  if(p)p.classList.remove('ver');
  if(b)b.classList.remove('abierto');
}
function vivoZoom(dir){
  var z=VIVO.z+(dir>0?0.5:-0.5);
  z=Math.max(1,Math.min(5,z));
  if(z<=1.01){vivoReset();return}
  vivoFijar(z,VIVO.tx,VIVO.ty);
}
function vivoCentro(){
  var lz=vv('vvLienzo');
  var l=lz.getBoundingClientRect();
  return {x:l.left+l.width/2,y:l.top+l.height/2};
}
function vivoPinzaDatos(){
  var ids=Object.keys(VIVO.pts);
  if(ids.length<2)return {d:0,m:{x:0,y:0}};
  var a=VIVO.pts[ids[0]],b=VIVO.pts[ids[1]];
  var dx=a.x-b.x,dy=a.y-b.y;
  return {d:Math.sqrt(dx*dx+dy*dy),m:{x:(a.x+b.x)/2,y:(a.y+b.y)/2}};
}
function vivoAplicar(){
  var img=vv('vvImg');if(!img)return;
  img.style.transform='translate('+VIVO.tx+'px,'+VIVO.ty+'px) scale('+VIVO.z+')';
  var b=vv('vvZoom');
  if(b){b.textContent=VIVO.z>1.02?VIVO.z.toFixed(1)+'x':'1x';b.className='vv-zoom'+(VIVO.z>1.02?'':' oculto')}
}
function vivoLimites(){
  var img=vv('vvImg');
  if(!img)return {mx:0,my:0};
  var w=img.offsetWidth||1,h=img.offsetHeight||1;
  var lz=vv('vvLienzo');
  var W=(lz&&lz.clientWidth)||0, H=(lz&&lz.clientHeight)||0;
  // Si la imagen ya es mas grande que el lienzo (telefono), el sobrante tambien se puede
  // recorrer: sin esto, con la pantalla llena no habia manera de llegar a los bordes.
  return {mx:Math.max(0,(w*VIVO.z-W)/2),my:Math.max(0,(h*VIVO.z-H)/2)};
}
function vivoFijar(z,tx,ty){
  VIVO.z=Math.max(1,Math.min(5,z));
  var l=vivoLimites();
  VIVO.tx=Math.max(-l.mx,Math.min(l.mx,tx));
  VIVO.ty=Math.max(-l.my,Math.min(l.my,ty));
  vivoAplicar();vivoPintaCursor();
}
function vivoReset(){
  VIVO.z=1;VIVO.tx=0;VIVO.ty=0;
  vivoAplicar();vivoPintaCursor();
}
function vivoPintaCursor(){
  // El puntero se dibuja EN EL PUNTO DEL PUNTERO (VIVO.cx, VIVO.cy), no donde esta el dedo:
  // asi se ve al instante, sin esperar el cuadro, y no miente sobre donde va a caer el clic.
  // Antes habia una flecha pegada al dedo y por eso parecia que el clic caia en otro lado.
  var p=vv('vvPunta'),m=vv('vvMarca'),d=vv('vvDedo');
  var lz=vv('vvLienzo'),c=vivoCaja(),r=c?c.r:null;
  if(d)d.className='vv-dedo';
  if(!lz||!r||!r.width||!r.height){if(p)p.className='vv-punta';if(m)m.className='vv-marca';return}
  var lr=lz.getBoundingClientRect();
  var x=r.left-lr.left+Number(VIVO.cx||0)*r.width;
  var y=r.top-lr.top+Number(VIVO.cy||0)*r.height;
  var ver=!!VIVO.sala&&VIVO.ctrl!==false;
  // Si la maquina ya mando el cursor dibujado dentro del cuadro (x-cur=1), aqui NO se pinta
  // la flecha del portal: se verian dos. La del portal queda solo como respaldo para cuando
  // la maquina no puede dibujar el suyo.
  if(p){p.style.left=x+'px';p.style.top=y+'px';p.className='vv-punta'+(ver?' ver':'');p.style.display=VIVO.rcur?'none':''}
  if(m){m.style.left=x+'px';m.style.top=y+'px';m.className='vv-marca'+((ver&&VIVO.largo)?' ver':'')}
}
function vivoDer(){
  // Clic derecho. Va como tipo clic_der, que es el que el Visor ya inyecta con el boton 3
  // por VNC (es el mismo que usa el boton de la barra de teclas). El anillo avisa que se
  // disparo: primero se pone grande y luego vuelve.
  if(!VIVO.sala)return;
  vivoEnviar({tipo:'clic_der',x:VIVO.cx,y:VIVO.cy});
  var m=vv('vvMarca');
  if(m){m.className='vv-marca ver golpe';setTimeout(function(){m.className='vv-marca'+(VIVO.largo?' ver':'')},320)}
}
function vivoVigila(){
  clearTimeout(VIVO.vigilaT);
  VIVO.vigilaT=setTimeout(function(){
    if(!VIVO.sala)return;
    if(VIVO.ultimoCuadro&&Date.now()-VIVO.ultimoCuadro<8000)return;
    var vc=vv('vvVacio');if(!vc)return;
    vc.className='vv-vacio mal';
    vc.innerHTML='<b>La m\u00E1quina no est\u00E1 mandando imagen</b><span>Los toques no le est\u00E1n llegando. Suele pasar cuando el Visor se reinicia a media vista.</span><button id="vvReabrir" style="margin-top:6px;padding:10px 14px;border-radius:12px;border:0;background:#4d86ff;color:#fff;font-size:14px;font-weight:700">Reabrir la vista</button>';
    var b=vv('vvReabrir'); if(b)b.onclick=function(ev){ev.stopPropagation();vivoCerrar();setTimeout(function(){vivoAbrir(VIVO.maquina,false)},600)};
  },8000);
}
function vivoDedo(e){
  // El punto blanco que seguia al dedo tampoco se dibuja.
  var d=vv('vvDedo');
  if(d)d.className='vv-dedo';
  VIVO.dedo=null;
}
function vivoMueve(dx,dy){
  var c=vivoCaja(),r=c.r;
  if(!r.width||!r.height)return;
  var ahoraMs=Date.now();
  var dt=ahoraMs-Number(VIVO.ultimoMs||0);if(dt<=0||dt>400)dt=16;
  VIVO.ultimoMs=ahoraMs;
  // Con el toque absoluto el puntero sigue al dedo 1:1. La ganancia por velocidad hacia que
  // el cursor se adelantara al dedo y se sintiera "raro"; se queda solo para el touchpad.
  var gan=1;
  if(VIVO.toque==='touchpad'){
    var vel=Math.sqrt(dx*dx+dy*dy)/dt;
    gan=VIVO.sens*(0.85+1.15*Math.max(0,Math.min(1,vel/1.1)));
  }
  VIVO.cx=Math.max(0,Math.min(1,VIVO.cx+(dx/r.width)*gan));
  VIVO.cy=Math.max(0,Math.min(1,VIVO.cy+(dy/r.height)*gan));
  vivoPintaCursor();
  var ahora=Date.now();
  if(ahora-VIVO.ultimoMover<45)return;
  VIVO.ultimoMover=ahora;
  vivoEnviar({tipo:'mover',x:VIVO.cx,y:VIVO.cy,dx:0,dy:0});
}
function vivoClic(){
  vivoEnviar({tipo:'abajo',x:VIVO.cx,y:VIVO.cy});
  setTimeout(function(){vivoEnviar({tipo:'arriba',x:VIVO.cx,y:VIVO.cy})},50);
}
function vivoVelocidad(){
  var vals=[0.6,0.8,1,1.3,1.6,2];
  var i=vals.indexOf(VIVO.sens);
  VIVO.sens=vals[(i+1)%vals.length];
  try{localStorage.setItem('visor-sens',String(VIVO.sens))}catch(e){}
  vivoVelPintar();
}
function vivoTema(oscuro){
  var c=vv('vivoCapa'),b=vv('vvSol');
  var on=oscuro===true;
  // El tema es uno solo para toda la pagina: el mismo atributo que usa el portal y el mismo
  // boton de la cabecera. Antes este boton solo pintaba la ventana de la vista en vivo y la
  // pagina se quedaba oscura.
  try{localStorage.setItem('visor-tema2',on?'obscuro':'claro')}catch(e){}
  try{document.documentElement.setAttribute('data-tema',on?'obscuro':'claro')}catch(e){}
  if(c){if(on)c.classList.add('vv-dark');else c.classList.remove('vv-dark')}
  if(b){b.textContent=on?'\u2600':'\u263E';b.setAttribute('aria-label',on?'Tema claro':'Tema oscuro')}
  try{ if(typeof pintarTema==='function') pintarTema() }catch(e){}
}
function vivoTemaCambiar(){
  var c=vv('vivoCapa');
  vivoTema(!(c&&c.classList.contains('vv-dark')));
}
function vivoEscPintar(estado){
  VIVO.esc=estado||null;
  var b=vv('vvEsc');if(!b)return;
  if(estado==='prendida'){b.textContent='Escuchar: prendido';b.className='vv-esc on'}
  else if(estado==='apagada'){b.textContent='Escuchar: apagado';b.className='vv-esc'}
  else{b.textContent='Escuchar: sin dato';b.className='vv-esc'}
}
function vivoEscLeer(){
  if(!VIVO.maquina)return;
  fetch('/api/escucha?maquina='+encodeURIComponent(VIVO.maquina),{cache:'no-store'}).then(function(r){return r.json()}).then(function(d){
    if(d&&d.estado){vivoEscPintar(d.estado);return}
    vivoEscPintar(VIVO.esc);
    // Sin dato en el registro: se le pregunta a la maquina, sin "on", que solo contesta el
    // estado y no lo cambia. Una vez por vista abierta, para no llenarle la cola de ordenes.
    if(!VIVO.escPreg){
      VIVO.escPreg=true;
      fetch('/api/escucha',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:VIVO.maquina,preguntar:true})}).then(function(){setTimeout(vivoEscLeer,3000)}).catch(function(){VIVO.escPreg=false});
    }
  }).catch(function(){});
}
function vivoEscCambiar(){
  if(!VIVO.maquina)return;
  var b=vv('vvEsc');
  var on=(VIVO.esc!=='prendida');
  if(b){b.disabled=true;b.textContent='pidiendo\u2026'}
  fetch('/api/escucha',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:VIVO.maquina,on:on})}).then(function(r){return r.json()}).then(function(d){
    if(b)b.disabled=false;
    if(!d||d.ok===false){vivoEscPintar(VIVO.esc);vivoAviso('No pude cambiar el modo escucha: '+esc((d&&d.error)||'sin respuesta'),false);return}
    // Nunca se pinta un estado que la maquina no haya confirmado: si no hay dato, se queda
    // "sin dato" hasta que la maquina conteste.
    vivoEscPintar(d.estado||null);
    // La maquina lo confirma en su registro; se vuelve a leer para no ensenar una mentira.
    setTimeout(vivoEscLeer,2500);setTimeout(vivoEscLeer,6000);
  }).catch(function(){if(b)b.disabled=false;vivoEscPintar(VIVO.esc)});
}
function vivoPalPintar(pal,texto){
  VIVO.pal=pal||'';
  var b=vv('vvPal');
  if(b){b.textContent=pal?('Palabra: '+pal):'Palabra: sin dato';b.title=texto||''}
}
function vivoPalLeer(veces){
  if(!VIVO.maquina)return;
  fetch('/api/palabra?maquina='+encodeURIComponent(VIVO.maquina),{cache:'no-store'}).then(function(r){return r.json()}).then(function(d){
    if(!d||!d.ok)return;
    VIVO.palListo=d.listo!==false;
    if(!VIVO.palListo){
      var bp=vv('vvPal');
      if(bp){bp.textContent='Palabra: falta actualizar';bp.title='Su Visor no sabe cambiar la palabra todavia; hace falta la 2.3.63'}
      return;
    }
    var est=String(d.estado||'');
    if(est==='queued'||est==='running'){if(veces>0)setTimeout(function(){vivoPalLeer(veces-1)},2000);return}
    if(d.palabra){vivoPalPintar(d.palabra,d.texto);return}
    // Sin dato en la maquina: se le pregunta una vez por vista, sin cambiar nada.
    if(!VIVO.palPreg){
      VIVO.palPreg=true;
      fetch('/api/palabra',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:VIVO.maquina,preguntar:true})}).then(function(){setTimeout(function(){vivoPalLeer(6)},3000)}).catch(function(){VIVO.palPreg=false});
      return;
    }
    if(veces>0)setTimeout(function(){vivoPalLeer(veces-1)},2000);
  }).catch(function(){});
}
function vivoPalAbrir(){
  var c=vv('vvPalCaja'),i=vv('vvPalIn'),e=vv('vvPalErr');
  if(!c)return;
  if(e)e.textContent='';
  var si=vv('vvPalSi');
  if(VIVO.palListo===false){
    if(e)e.textContent='Su Visor todavia no sabe cambiar la palabra. Hace falta la 2.3.63.';
    if(si)si.disabled=true;
  }else if(si)si.disabled=false;
  if(i)i.value=VIVO.pal||'';
  c.classList.add('ver');
  if(i)setTimeout(function(){try{i.focus();i.select()}catch(x){}},60);
}
function vivoPalCerrar(){
  var c=vv('vvPalCaja'),b=vv('vvPalSi');
  if(c)c.classList.remove('ver');
  if(b){b.disabled=false;b.textContent='Guardar'}
}
function vivoPalGuardar(){
  var i=vv('vvPalIn'),e=vv('vvPalErr'),b=vv('vvPalSi');
  if(!i||!VIVO.maquina)return;
  if(VIVO.palListo===false){if(e)e.textContent='Su Visor todavia no sabe cambiar la palabra. Hace falta la 2.3.63.';return}
  var w=String(i.value||'').trim().toLowerCase();
  if(!/^[a-z0-9\u00e1\u00e9\u00ed\u00f3\u00fa\u00fc\u00f1]{3,20}$/.test(w)){
    if(e)e.textContent='Una sola palabra, sin espacios ni signos, de 3 a 20 letras o n\xFAmeros.';
    return;
  }
  if(e)e.textContent='';
  if(b){b.disabled=true;b.textContent='Guardando\u2026'}
  fetch('/api/palabra',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:VIVO.maquina,palabra:w})}).then(function(r){return r.json()}).then(function(d){
    if(b){b.disabled=false;b.textContent='Guardar'}
    if(!d||d.ok===false){if(e)e.textContent=(d&&d.error)||'No se pudo mandar.';return}
    // No se pinta lo que mandamos: se espera a que la maquina lo confirme.
    setTimeout(function(){vivoPalLeer(7)},2500);
  }).catch(function(){if(b){b.disabled=false;b.textContent='Guardar'}if(e)e.textContent='Sin respuesta del portal.'});
}
function vivoMovPintar(lineas){
  var b=vv('vvMov');if(!b)return;
  b.disabled=false;
  var i,ult=null;
  for(i=(lineas||[]).length-1;i>=0;i--){
    var l=lineas[i];
    if(VIVO.movDesde&&Number(l.t||0)<VIVO.movDesde-2000)continue;
    if(/->/.test(String(l.l||''))){ult=l;break}
  }
  if(!ult){if(VIVO.movDesde){b.textContent='Mouse: sin respuesta';b.className='vv-esc mal'}return}
  var t=String(ult.l||'');
  b.title=t;
  if(/NO SE MOVIO/.test(t)){b.textContent='Mouse: no se movio';b.className='vv-esc mal'}
  else if(/SE MOVIO pero/.test(t)){b.textContent='Mouse: cae en otro lado';b.className='vv-esc mal'}
  else if(/SE MOVIO y cayo/.test(t)){b.textContent='Mouse: se movio bien';b.className='vv-esc on'}
  else{b.textContent='Mouse: ver registro';b.className='vv-esc'}
}
function vivoMovLeer(veces){
  if(!VIVO.maquina)return;
  fetch('/api/movimiento?maquina='+encodeURIComponent(VIVO.maquina),{cache:'no-store'}).then(function(r){return r.json()}).then(function(d){
    if(!d||!d.ok)return;
    vivoMovPintar(d.lineas||[]);
    if(veces>0)setTimeout(function(){vivoMovLeer(veces-1)},2000);
  }).catch(function(){});
}
function vivoMovProbar(){
  if(!VIVO.maquina)return;
  var b=vv('vvMov');
  if(b){b.disabled=true;b.textContent='probando\u2026';b.className='vv-esc'}
  VIVO.movDesde=Date.now();
  fetch('/api/movimiento',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:VIVO.maquina})}).then(function(r){return r.json()}).then(function(d){
    if(!d||d.ok===false){
      if(b){b.disabled=false;b.textContent='Probar mouse';b.className='vv-esc'}
      vivoAviso('No pude probar el mouse: '+esc((d&&d.error)||'sin respuesta'),false);
      return;
    }
    setTimeout(function(){vivoMovLeer(6)},2500);
  }).catch(function(){if(b){b.disabled=false;b.textContent='Probar mouse';b.className='vv-esc'}});
}
function vivoVelPintar(){
  var b=vv('vvVel');
  if(b)b.textContent=(VIVO.sens*100).toFixed(0)+'%';
}
function vivoPos(e){
  var img=vv('vvImg');if(!img)return{x:.5,y:.5};
  var c=vivoCaja(),r=c.r;
  if(!r.width||!r.height)return{x:.5,y:.5};
  var lev=(VIVO.toque==='touchpad')?VIVO.offset:0;
  var x=(e.clientX-r.left)/r.width;
  var y=(e.clientY-r.top-lev)/r.height;
  return {x:Math.max(0,Math.min(1,x)),y:Math.max(0,Math.min(1,y))};
}
function vivoMarca(p,ver){
  // Ya no se marca el punto tocado con un circulo: era parte del cursor inventado.
  var m=vv('vvMarca'),d=vv('vvDedo');
  if(m)m.className='vv-marca';
  if(d)d.className='vv-dedo';
}
function vivoNota(e,p){
  try{
    var c=vivoCaja(),r=c.r;
    var px=Math.round((e.clientX-r.left)), py=Math.round((e.clientY-r.top));
    var ancho=Number(VIVO.ancho||r.width), alto=Number(VIVO.alto||r.height);
    vivoEnviar({tipo:'nota',tx:px,ty:py,nx:Math.round(p.x*1000)/1000,ny:Math.round(p.y*1000)/1000,mx:Math.round(p.x*ancho),my:Math.round(p.y*alto),aw:Math.round(ancho),ah:Math.round(alto)});
  }catch(x){}
}
var MOVER={ultimo:0,pend:null,timer:null};
function vivoMandaYa(ev){
  if(!ev)return;
  // Con cada evento va el tamano del cuadro que se esta viendo y el pixel que le toca.
  // x,y siguen siendo la fraccion (0..1) del cuadro, que no cambia con el zoom; aw,ah y
  // mx,my son para quien inyecte el toque y no quiera calcular la escala.
  try{
    if(ev.aw==null&&Number(VIVO.rw)>0){ev.aw=Math.round(VIVO.rw);ev.ah=Math.round(VIVO.rh)}
    if(ev.x!=null&&Number(ev.aw)>0){ev.mx=Math.round(ev.x*(Number(ev.aw)-1));ev.my=Math.round(ev.y*(Number(ev.ah)-1))}
  }catch(e){}
  fetch('/api/vivo/evento',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(ev)}).catch(function(){});
}
var SIN_SALA={t:0};
function vivoSinSala(){
  if(!VIVO.maquina)return;
  var a=Date.now();
  if(a-SIN_SALA.t<30000)return;
  SIN_SALA.t=a;
  try{fetch('/api/vivo/sinsala',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:VIVO.maquina})}).catch(function(){})}catch(e){}
}
function vivoEnviar(ev){
  if(!VIVO.sala){vivoSinSala();return}
  ev.sala=VIVO.sala;
  if(ev.tipo==='mover'){
    // Los deltas se acumulan: el Visor nuevo mueve el puntero lo que se movio el dedo,
    // sin saltar a una posicion absoluta.
    MOVER.adx=(MOVER.adx||0)+(Number(ev.dx)||0);
    MOVER.ady=(MOVER.ady||0)+(Number(ev.dy)||0);
    delete ev.dx;delete ev.dy;
    MOVER.pend=ev;
    var ahora=Date.now();
    var falta=70-(ahora-MOVER.ultimo);
    if(falta<=0){MOVER.ultimo=ahora;vivoMandaMover()}
    else if(!MOVER.timer){
      MOVER.timer=setTimeout(function(){MOVER.timer=null;MOVER.ultimo=Date.now();vivoMandaMover()},falta);
    }
    return;
  }
  if(MOVER.pend){vivoMandaMover()}
  vivoMandaYa(ev);
}
function vivoMandaMover(){
  var ev=MOVER.pend;MOVER.pend=null;
  if(!ev)return;
  ev.dx=MOVER.adx||0;ev.dy=MOVER.ady||0;
  MOVER.adx=0;MOVER.ady=0;
  vivoMandaYa(ev);
}
function vivoAviso(html,conBoton){
  var a=vv('vvAviso');if(!a)return;
  a.className='vv-aviso ver';
  a.innerHTML=html;
  if(conBoton){
    var b=document.createElement('button');b.textContent='Actualizar el Visor';b.onclick=function(){actualizar(VIVO.maquina);b.textContent='pidiendo la actualizacion...';b.disabled=true};
    a.appendChild(document.createElement('br'));a.appendChild(b);
  }
}
function vivoFull(){
  var c=vv('vivoCapa');
  if(!VIVO.full){
    VIVO.full=true;
    // Se saca de la pagina antes de agrandarla: metida en #vivoIn manda la regla de ahi
    // y se quedaba como ventanita flotante.
    try{vivoMontar('flote')}catch(e){}
    if(c)c.className='vv-full';
    try{ if(document.documentElement.requestFullscreen) document.documentElement.requestFullscreen().catch(function(){}); }catch(e){}
  }else{
    VIVO.full=false;
    if(c)c.className='';
    try{ if(document.fullscreenElement&&document.exitFullscreen) document.exitFullscreen().catch(function(){}); }catch(e){}
    try{vivoMontar('linea')}catch(e){}
  }
  vivoFullPintar();
}
function vivoFullPintar(){
  var b=vv('vvFull');if(!b)return;
  var on=VIVO.full||!!document.fullscreenElement;
  b.textContent=on?'⤡':'⛶';
  b.className='vv-g'+(on?' on':'');
}
/* Teclado QWERTY flotante: se arrastra por el asa, se adapta a vertical y
   horizontal, y se esconde con la X o con el mismo boton del teclado. */
var KB_FILAS=[['q','w','e','r','t','y','u','i','o','p'],['a','s','d','f','g','h','j','k','l','ñ'],['⇧','z','x','c','v','b','n','m','⌫'],['123','espacio','⏎','ocultar']];
var APOS=String.fromCharCode(39);
var KB_NUM=[['1','2','3','4','5','6','7','8','9','0'],['-','/',':',';','(',')','$','&','@','"'],['.','comas','?','!',APOS,'+','=','*','%','#'],['abc','espacio','⏎','ocultar']];
var KB={mayus:false,nums:false,x:null,y:null};
function vivoTeclado(ver){
  VIVO.kb=ver;
  var b=vv('vvKbB');if(b)b.className='vv-g'+(ver?' on':'');
  if(!ver){var k=vv('vivoKb');if(k)k.className='';return}
  var k=vv('vivoKb');
  if(!k){
    k=document.createElement('div');k.id='vivoKb';
    document.body.appendChild(k);
    k.addEventListener('pointerdown',function(e){
      if(e.target.closest('button'))return;
      var asa=e.target.closest('.kb-asa');if(!asa)return;
      var r0=k.getBoundingClientRect();
      k.style.width=r0.width+'px';
      var dx=e.clientX-r0.left,dy=e.clientY-r0.top;
      var mover=function(ev){
        var x=Math.max(4,Math.min(window.innerWidth-40,ev.clientX-dx));
        var y=Math.max(4,Math.min(window.innerHeight-40,ev.clientY-dy));
        k.style.left=x+'px';k.style.top=y+'px';k.style.bottom='auto';k.style.right='auto';
        KB.x=x;KB.y=y;
      };
      var soltar=function(){document.removeEventListener('pointermove',mover);document.removeEventListener('pointerup',soltar)};
      document.addEventListener('pointermove',mover);document.addEventListener('pointerup',soltar);
      e.preventDefault();
    });
  }
  var fl=vv('vvKbFlot');
  if(fl){if(VIVO.kb)fl.classList.add('on');else fl.classList.remove('on')}
  k.className='ver'+(window.innerWidth>window.innerHeight?' llano':'');
  if(KB.x!=null){k.style.left=KB.x+'px';k.style.top=KB.y+'px';k.style.bottom='auto';k.style.right='auto'}
  vivoTecladoPintar();
}
function vivoTecladoPintar(){
  var k=vv('vivoKb');if(!k)return;
  var filas=KB.nums?KB_NUM:KB_FILAS;
  var html='<div class="kb-asa"><b>Teclado</b><span data-cerrar="1">Ocultar</span></div>';
  for(var i=0;i<filas.length;i++){
    html+='<div class="kb-fila">';
    var f=filas[i];
    for(var j=0;j<f.length;j++){
      var t=f[j],cls='',et=t;
      if(t==='espacio'){cls='esp';et='espacio'}
      else if(t==='⏎'||t==='⌫'||t==='⇧'||t==='123'||t==='abc'||t==='ocultar'){cls='ancho'}
      if(t==='⇧'&&KB.mayus)cls+=' act';
      html+='<button data-t="'+t.replace(/"/g,'&quot;')+'" class="'+cls+'">'+et+'</button>';
    }
    html+='</div>';
  }
  k.innerHTML=html;
  k.querySelector('[data-cerrar]').onclick=function(){vivoTeclado(false)};
  var bs=k.querySelectorAll('.kb-fila button');
  for(var z=0;z<bs.length;z++){
    bs[z].onclick=function(){
      var t=this.getAttribute('data-t');
      if(t==='ocultar'){vivoTeclado(false);return}
      if(t==='⇧'){KB.mayus=!KB.mayus;vivoTecladoPintar();return}
      if(t==='123'){KB.nums=true;vivoTecladoPintar();return}
      if(t==='abc'){KB.nums=false;vivoTecladoPintar();return}
      if(t==='espacio'){vivoEnviar({tipo:'texto',k:' '});return}
      if(t==='⏎'){vivoEnviar({tipo:'tecla',k:'enter'});return}
      if(t==='⌫'){vivoEnviar({tipo:'tecla',k:'borrar'});return}
      if(t==='comas'){vivoEnviar({tipo:'texto',k:','});return}
      var s=t;
      if(KB.mayus&&s.length===1)s=s.toUpperCase();
      vivoEnviar({tipo:'texto',k:s});
      if(KB.mayus){KB.mayus=false;vivoTecladoPintar()}
    };
  }
}
async function vivoAbrir(id,solo){
  VIVO.maquina=id;
  VIVO.escPreg=false;
  VIVO.z=1;VIVO.tx=0;VIVO.ty=0;VIVO.pts={};VIVO.modo='';VIVO.pinza=null;VIVO.arrastre=null;VIVO.dedo=null;VIVO.reabiertos=0;
  var nueva=!vv('vivoCapa');
  vivoCapa();
  if(nueva)vivoMini(true);
  vivoAplicar();vivoPintaCursor();
  vivoEstado('abriendo');
  try{
    var r=await fetch('/api/vivo/abrir',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:id,soloSala:solo===true,ancho:Number(localStorage.getItem('visor-vivo-ancho3')||1280),calidad:Number(localStorage.getItem('visor-vivo-calidad3')||60),fps:(VIVO.fps=Number(localStorage.getItem('visor-vivo-fps3')||6))})});
    var d=await r.json();
    if(r.status===401){vivoEstado('sesion cerrada');vivoAviso('Se cerr\u00F3 tu sesi\u00F3n en el portal: vuelve a entrar y abre la vista otra vez.',false);return}
    if(!d.soportado){
      vivoEstado('sin vista en vivo');
      vivoAviso('Esta maquina trae el Visor '+(d.version?('v'+esc(d.version)):'sin version')+'.<br>La vista en vivo necesita la 2.2.0 o mas.<br>Toca el boton y el Visor se actualiza solo.',true);
      return;
    }
    VIVO.sala=d.sala;VIVO.seq=0;VIVO.abierta=Date.now();
    var vc0=vv('vvVacio'); if(vc0){vc0.className='vv-vacio';var t0=vv('vvVacioTxt');if(t0)t0.textContent='Si no llega en unos segundos, te aviso.'}
    vivoVigila();
    VIVO.anchoV=d.ancho||0;VIVO.calV=d.calidad||0;
    // Lo que contesta el portal NO se guarda como preferencia: si la maquina habia bajado el
    // ancho por un enlace malo, esa baja se quedaba pegada para siempre y la vista abria
    // borrosa aunque el enlace ya estuviera bien.
    vivoEstado('esperando la primera imagen'+(d.ajuste?(' · ajustado: '+d.ancho+'/'+d.calidad):''));
    vivoEscLeer();
    vivoPaso();
  }catch(e){vivoEstado('sin conexion con el portal')}
}
function vivoCSSInline(){
  if(document.getElementById('vvInlineCSS'))return;
  var st=document.createElement('style');st.id='vvInlineCSS';
  st.textContent='#vivoIn #vivoCapa{position:relative!important;left:auto!important;top:auto!important;right:auto!important;bottom:auto!important;width:100%!important;height:auto!important;margin:0 0 12px;box-shadow:none!important;border-radius:16px;overflow:hidden}'+
    '#vivoIn .vv-lienzo{height:38vh!important;max-height:360px}'+
    '#vivoIn .vv-asa{display:none!important}#vivoIn .vv-estirar{display:none!important}';
  document.head.appendChild(st);
}
function vivoMontar(modo,el){
  var d=el||vv('vivoCapa');if(!d)return;
  var cont=vv('vivoIn');
  if(modo==='linea'&&cont){
    vivoCSSInline();
    cont.appendChild(d);
    d.setAttribute('data-modo','linea');
  }else{
    document.body.appendChild(d);
    d.setAttribute('data-modo','flote');
  }
  vivoAplicar();vivoPintaCursor();
}
async function vivoPiP(){
  var d=vv('vivoCapa');if(!d)return;
  try{
    if(window.documentPictureInPicture){
      var w=await documentPictureInPicture.requestWindow({width:520,height:340});
      try{
        Array.prototype.forEach.call(document.styleSheets,function(sh){
          try{
            var css=Array.prototype.map.call(sh.cssRules,function(r){return r.cssText}).join('');
            var st=w.document.createElement('style');st.textContent=css;w.document.head.appendChild(st);
          }catch(e){}
        });
      }catch(e){}
      w.document.body.style.margin='0';
      w.document.body.style.background='#070c15';
      w.document.body.appendChild(d);
      d.setAttribute('data-modo','pip');
      w.addEventListener('pagehide',function(){vivoMontar('linea')});
      vivoAplicar();vivoPintaCursor();
      return;
    }
  }catch(e){}
  vivoMontar('flote');
  try{vivoMini(true)}catch(e){}
}
function vivoCerrar(){
  if(VIVO.timer){clearTimeout(VIVO.timer);VIVO.timer=null}
  var sala=VIVO.sala;VIVO.sala=null;
  if(sala){try{fetch('/api/vivo/cerrar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({sala:sala})}).catch(function(){});setTimeout(function(){vivoUltima(sala)},1500)}catch(e){}}
  vivoTeclado(false);
  if(VIVO.full){VIVO.full=false;try{if(document.fullscreenElement&&document.exitFullscreen)document.exitFullscreen().catch(function(){})}catch(e){}}
  var c=vv('vivoCapa');if(c)c.parentNode.removeChild(c);
  MOVER.pend=null;if(MOVER.timer){clearTimeout(MOVER.timer);MOVER.timer=null}
  var k=vv('vivoKb');if(k)k.parentNode.removeChild(k);
}
async function vivoUltima(sala){
  try{
    var r=await fetch('/api/vivo/estado?sala='+encodeURIComponent(sala),{cache:'no-store'});
    var d=await r.json();
    var f=d&&d.fin;
    var cont=document.getElementById('vivoIn');
    if(!cont||!f)return;
    var el=document.getElementById('vivoUltima');
    if(!el){el=document.createElement('div');el.id='vivoUltima';el.style.cssText='margin:0 0 12px;padding:10px 12px;border-radius:12px;background:#0d1420;border:1px solid rgba(255,255,255,.12);color:#9fb0c8;font-size:13px;line-height:1.45';cont.appendChild(el)}
    var t='Ultima sesion: '+Number(f.cuadros||0)+' cuadros';
    if(f.fps)t+=' · '+Number(f.fps).toFixed(1)+' fps reales';
    if(f.kb)t+=' · '+Number(f.kb)+' KB por cuadro';
    if(f.ancho&&f.calidad)t+=' · '+f.ancho+'/'+f.calidad;
    if(f.motivo)t+=' · '+f.motivo;
    el.textContent=t;
  }catch(e){}
}
// El que mira pide con dos peticiones en vuelo. Con una sola, el viaje de ida y vuelta
// pone el techo: 300 ms de ida y vuelta son 3 fps aunque la maquina mande 21. Con dos en
// vuelo el ritmo se dobla y siempre se pinta el cuadro mas nuevo.
function vivoPaso(){
  if(!VIVO.sala)return;
  if(document.hidden){VIVO.timer=setTimeout(vivoPaso,1500);return}
  VIVO.enVuelo=VIVO.enVuelo||0;
  if(VIVO.enVuelo<2){
    VIVO.enVuelo++;
    vivoPide();
  }
  // Cada cuadro es una peticion al portal, y las peticiones tienen cuota diaria. Antes se
  // pedia cada 40 ms, o sea 25 veces por segundo aunque la maquina mande 12: se gastaba el
  // doble de la cuenta sin ver nada mejor. Ahora se pide al ritmo de los cuadros.
  var paso=Math.max(80,Math.round(1000/(VIVO.fps||12)));
  VIVO.timer=setTimeout(vivoPaso,VIVO.hayCuadro?paso:200);
}
async function vivoPide(){
  var sala=VIVO.sala;
  try{
    var r=await fetch('/api/vivo/cuadro?sala='+encodeURIComponent(sala)+'&seq='+VIVO.seq,{cache:'no-store'});
    if(!VIVO.sala||VIVO.sala!==sala)return;
    if(r.status===200){
      var sq=Number(r.headers.get('x-seq')||0);
      var b=await r.blob();
      if(sq&&VIVO.seq&&sq<=VIVO.seq)return;
      var img=vv('vvImg');
      if(img&&b.size>500){
        var u=URL.createObjectURL(b);
        var viejo=img.getAttribute('data-u');
        img.src=u;img.setAttribute('data-u',u);
        img.onload=vivoAjusta;if(img.complete)vivoAjusta();
        if(viejo)setTimeout(function(){try{if(img.getAttribute('data-u')!==viejo)URL.revokeObjectURL(viejo)}catch(e){}},20000);
      }
      VIVO.hayCuadro=true;VIVO.ultimoCuadro=Date.now();
      var vc=vv("vvVacio"); if(vc)vc.className="vv-vacio oculto";
      if(sq)VIVO.seq=sq;
      var w=Number(r.headers.get('x-w')||0),h=Number(r.headers.get('x-h')||0);
      var rcx=Number(r.headers.get('x-cx')||-1),rcy=Number(r.headers.get('x-cy')||-1);
      VIVO.rw=w;VIVO.rh=h;
      vivoAjusta();
      if(rcx>=0&&rcy>=0&&w>0&&h>0){
        VIVO.rx=rcx;VIVO.ry=rcy;
        var dxr=Math.abs(rcx/w-VIVO.cx), dyr=Math.abs(rcy/h-VIVO.cy);
        if(VIVO.modo!=='arrastre'&&(dxr>0.02||dyr>0.02)){VIVO.cx=rcx/w;VIVO.cy=rcy/h}
      }else{VIVO.rx=-1;VIVO.ry=-1}
      VIVO.rcur=(r.headers.get('x-cur')==='1');
      vivoEstado('en vivo '+(w>0&&h>0?(w+'x'+h+' '):'')+(VIVO.anchoV?(VIVO.anchoV+'/'+VIVO.calV+' '):''));
      var a=vv('vvAviso');if(a)a.className='vv-aviso';
      vivoPintaCursor();
    }else if(r.status===204){
      VIVO.hayCuadro=false;
      vivoEstado('en vivo, esperando cambios');
    }else if(r.status===410||r.status===404){
      if(VIVO.maquina&&(VIVO.reabiertos||0)<4){
        VIVO.reabiertos=(VIVO.reabiertos||0)+1;
        VIVO.sala=null;
        vivoEstado('reabriendo la vista');
        setTimeout(function(){vivoAbrir(VIVO.maquina,false)},1200);
        return;
      }
      vivoEstado('la sesion se cerro');
      vivoAviso('La sesion se cerro sola. Vuelve a abrir la vista en vivo.',false);
      VIVO.sala=null;return;
    }else{
      vivoEstado('el portal contesto '+r.status);
    }
  }catch(e){vivoEstado('sin conexion con el portal')}
  finally{VIVO.enVuelo=Math.max(0,(VIVO.enVuelo||1)-1)}
}

function camCaja(){var v=document.getElementById('camVelo');if(v)return v;v=document.createElement('div');v.id='camVelo';v.style.cssText='position:fixed;inset:0;background:rgba(4,8,14,.72);backdrop-filter:blur(8px);-webkit-backdrop-filter:blur(8px);z-index:70;display:none;align-items:center;justify-content:center;padding:16px';document.body.appendChild(v);return v}
function camCerrar(){var v=document.getElementById('camVelo');if(v)v.style.display='none'}
function camPintar(html){var v=camCaja();v.style.display='flex';v.innerHTML='<div style="width:100%;max-width:520px;background:#0b1320;border:1px solid rgba(255,255,255,.14);border-radius:22px;padding:14px;color:#eaf1fb;font-family:-apple-system,BlinkMacSystemFont,Segoe UI,Roboto,sans-serif">'+html+'</div>'}
function camBoton(txt,id,pri){return '<button id="'+id+'" style="width:100%;border:'+(pri?'0':'1px solid rgba(255,255,255,.14)')+';border-radius:15px;font-size:15px;font-weight:600;color:#fff;background:'+(pri?'linear-gradient(180deg,#4d86ff,#1f5fe0)':'rgba(12,20,32,.6)')+';padding:14px;font-family:inherit;margin-top:10px">'+txt+'</button>'}
function camTitulo(t){return '<div style="font-size:11px;letter-spacing:.7px;text-transform:uppercase;color:#63788f;margin-bottom:8px">'+t+'</div>'}
function camPermiso(){
  camPintar(camTitulo('C\u00E1mara de la m\u00E1quina')+'<p style="margin:0 0 6px;font-size:15px;line-height:1.45">El Visor puede encender la c\u00E1mara de tu PC y tomarte una foto, solo cuando t\u00FA lo pidas desde aqu\u00ED. Nunca sola.</p><p style="margin:0;font-size:12px;color:#93a7c4;line-height:1.5">La primera vez te pide permiso; despu\u00E9s ya no vuelve a preguntar.</p>'+camBoton('Permitir y ver','camSi',true)+camBoton('Ahora no','camNo',false));
  document.getElementById('camSi').onclick=camPermitir;
  document.getElementById('camNo').onclick=camCerrar;
}
function camPermitir(){var a=document.getElementById('agent').value;if(!a)return;fetch('/api/camara/pedir',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:a,permitir:true})}).catch(function(){});camVer(a)}
function camVer(a){
  camPintar(camTitulo('C\u00E1mara')+'<div id="camFoto" style="border-radius:16px;overflow:hidden;background:#05090f;min-height:210px;display:flex;align-items:center;justify-content:center;color:#63788f;font-size:13px">pidiendo la foto\u2026</div><div id="camNota" style="font-size:12px;color:#93a7c4;margin-top:10px;line-height:1.5"></div>'+camBoton('Tomar otra','camOtra',true)+camBoton('Cerrar','camCerrarB',false));
  document.getElementById('camOtra').onclick=function(){camPedir(a)};
  document.getElementById('camCerrarB').onclick=camCerrar;
  camPedir(a);
}
function camPedir(a){
  var f=document.getElementById('camFoto');if(f)f.innerHTML='pidiendo la foto\u2026';
  var n=document.getElementById('camNota');if(n)n.textContent='';
  fetch('/api/camara/pedir',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({maquina:a})}).then(function(){camEsperar(a,0)}).catch(function(){var x=document.getElementById('camNota');if(x)x.textContent='sin conexi\u00F3n con el portal'});
}
function camEsperar(a,n){
  if(n>18){var no=document.getElementById('camNota');if(no)no.textContent='La m\u00E1quina no contest\u00F3. Revisa que est\u00E9 encendida y con el Visor abierto.';return}
  fetch('/api/camara/estado?maquina='+encodeURIComponent(a),{cache:'no-store'}).then(function(r){return r.json()}).then(function(d){
    if(d&&d.foto){
      var f=document.getElementById('camFoto');
      if(f)f.innerHTML='<img src="'+(window.__PREFIJO||"")+'/api/camara/foto?maquina='+encodeURIComponent(a)+'&t='+d.foto+'" style="width:100%;display:block">';
      var no=document.getElementById('camNota');
      if(no)no.textContent='Tomada a las '+camHora(d.foto)+'.';
      return;
    }
    setTimeout(function(){camEsperar(a,n+1)},700);
  }).catch(function(){setTimeout(function(){camEsperar(a,n+1)},900)});
}
function camHora(t){var d=new Date(Number(t)||0);var h=d.getHours(),m=d.getMinutes();return (h<10?'0':'')+h+':'+(m<10?'0':'')+m}
function camAbrir(){
  var a=document.getElementById('agent').value;
  if(!a){camPintar('<p style="margin:0;font-size:14px">Primero conecta una m\u00E1quina.</p>'+camBoton('Cerrar','camCerrarB',false));document.getElementById('camCerrarB').onclick=camCerrar;return}
  fetch('/api/camara/estado?maquina='+encodeURIComponent(a),{cache:'no-store'}).then(function(r){return r.json()}).then(function(d){if(d&&d.permitida)camVer(a);else camPermiso()}).catch(function(){camPermiso()});
}
setTimeout(function(){var b=document.getElementById('btnCam');if(b)b.onclick=camAbrir},1200);
conectarTema();load();
<\/script>`;
var PORTAL = P1 + P2;
function json(o, s = 200, x = {}) {
  return new Response(JSON.stringify(o), { status: s, headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store", ...x } });
}
__name(json, "json");
var VENTANA_MAQUINA = 7 * 24 * 60 * 60 * 1e3;
var VENTANA_LOG = 7 * 24 * 60 * 60 * 1e3;
var __videoEsquema = false;
var TTL_SESION = 2592e3;
var __esquema = false;
async function asegurar(db) {
  if (!db)
    throw new Error("falta el binding D1 BUZON");
  if (__esquema)
    return;
  await db.batch([
    db.prepare("CREATE TABLE IF NOT EXISTS maquina (id TEXT PRIMARY KEY, json TEXT NOT NULL, visto INTEGER NOT NULL)"),
    db.prepare("CREATE INDEX IF NOT EXISTS maquina_visto ON maquina (visto)"),
    db.prepare("CREATE TABLE IF NOT EXISTS orden (id TEXT PRIMARY KEY, agente TEXT NOT NULL, json TEXT NOT NULL, creado INTEGER NOT NULL, estado TEXT NOT NULL, pasos TEXT)"),
    db.prepare("CREATE INDEX IF NOT EXISTS orden_creado ON orden (creado)"),
    db.prepare("CREATE INDEX IF NOT EXISTS orden_agente ON orden (agente, estado, creado)"),
    db.prepare("CREATE TABLE IF NOT EXISTS bitacora (maquina TEXT NOT NULL, t INTEGER NOT NULL, linea TEXT NOT NULL)"),
    db.prepare("CREATE INDEX IF NOT EXISTS bitacora_maquina ON bitacora (maquina, t)"),
    db.prepare("CREATE TABLE IF NOT EXISTS hilo (maquina TEXT PRIMARY KEY, json TEXT NOT NULL, t INTEGER NOT NULL)"),
    db.prepare("CREATE TABLE IF NOT EXISTS neuronas (dia TEXT PRIMARY KEY, n INTEGER NOT NULL)"),
    db.prepare("CREATE TABLE IF NOT EXISTS ajuste (maquina TEXT NOT NULL, clave TEXT NOT NULL, valor TEXT, PRIMARY KEY (maquina, clave))"),
    db.prepare("CREATE TABLE IF NOT EXISTS agenda (id TEXT PRIMARY KEY, json TEXT NOT NULL, proxima INTEGER NOT NULL, ultima INTEGER NOT NULL DEFAULT 0, creada INTEGER NOT NULL)"),
    db.prepare("CREATE INDEX IF NOT EXISTS agenda_proxima ON agenda (proxima)"),
    db.prepare("CREATE TABLE IF NOT EXISTS sesion (token TEXT PRIMARY KEY, creada INTEGER NOT NULL, vence INTEGER NOT NULL)"),
    db.prepare("CREATE INDEX IF NOT EXISTS sesion_vence ON sesion (vence)")
  ]);
  __esquema = true;
}
__name(asegurar, "asegurar");
async function maquinaLeer(env, id) {
  // El poll pide esto cada 2.5 s y era una lectura a D1 cada vez. Se guarda 20 s: el latido
  // igual se escribe en cada poll, asi que lo unico que puede atrasarse es el "en linea".
  const km = String(id || "");
  const cm = globalThis.__maqCache || (globalThis.__maqCache = {});
  const hm = cm[km];
  if (hm && Date.now() - hm.t < 20e3) return hm.v;
  await asegurar(env.BUZON);
  const f = await env.BUZON.prepare("SELECT json, visto FROM maquina WHERE id=?1").bind(id).first();
  if (!f)
    return null;
  try {
    const v = { ...JSON.parse(f.json), last: Number(f.visto) || 0 };
    try { cm[km] = { t: Date.now(), v }; } catch (e2) { }
    return v;
  } catch (e) {
    return null;
  }
}
__name(maquinaLeer, "maquinaLeer");
// Version minima del Visor que entiende la orden "prueba_movimiento". Una maquina mas vieja
// no reconoce esa orden y la tomaria como un plan: por eso el boton no manda nada hasta que
// la maquina reporta esta version o mayor. Se ajusta cuando el frente diga en cual salio.
var VERSION_MOV = "2.3.57";
// Version minima que entiende la orden de la palabra. Un Visor mas viejo no la conoce y la
// tomaria por un plan, o sea que haria cosas en su pantalla: por eso no se manda si no la tiene.
var VERSION_PAL = "2.3.63";
function versionAlMenos(a, b) {
  const pa = String(a || "").split(".");
  const pb = String(b || "").split(".");
  for (let i = 0; i < 3; i++) {
    const x = Number(pa[i]) || 0, y = Number(pb[i]) || 0;
    if (x > y) return true;
    if (x < y) return false;
  }
  return true;
}
async function maquinaTodas(env) {
  await asegurar(env.BUZON);
  // Solo las que latieron dentro de la ventana que el portal conserva (7 dias): asi la
  // consulta usa el indice maquina_visto y no lee la tabla entera (eran 300 filas).
  const r = await env.BUZON.prepare("SELECT id, json, visto FROM maquina WHERE visto > ?1 ORDER BY visto DESC").bind(Date.now() - VENTANA_MAQUINA).all();
  const out = {};
  for (const f of r.results || []) {
    try {
      out[f.id] = { ...JSON.parse(f.json), last: Number(f.visto) || 0 };
    } catch (e) {
    }
  }
  return out;
}
__name(maquinaTodas, "maquinaTodas");
async function maquinaGuardar(env, a, cambio) {
  await asegurar(env.BUZON);
  const ahora = Number(a.last) || Date.now();
  const cuerpo = JSON.stringify(a);
  if (cambio) {
    const r = await env.BUZON.prepare(
      "INSERT INTO maquina (id, json, visto) VALUES (?1, ?2, ?3) ON CONFLICT(id) DO UPDATE SET visto=excluded.visto, json=excluded.json"
    ).bind(a.id, cuerpo, ahora).run();
    try { console.log("W maquina cambio=" + (r && r.meta ? Number(r.meta.rows_written || 0) : -1)); } catch (e) {}
    try { await filasSumar(env, 1); } catch (e) {}
    return;
  }
  const u = await env.BUZON.prepare("UPDATE maquina SET visto=?3 WHERE id=?1 AND visto<?2").bind(a.id, ahora - 90e3, ahora).run();
  const ch = u && u.meta ? Number(u.meta.changes || 0) : 0;
  try { console.log("W maquina latido=" + (u && u.meta ? Number(u.meta.rows_written || 0) : -1)); } catch (e) {}
  if (ch) {
    try { await filasSumar(env, 1); } catch (e) {}
    return;
  }
  const f = await env.BUZON.prepare("SELECT id FROM maquina WHERE id=?1").bind(a.id).first();
  if (!f) {
    const r2 = await env.BUZON.prepare("INSERT INTO maquina (id, json, visto) VALUES (?1, ?2, ?3)").bind(a.id, cuerpo, ahora).run();
    try { console.log("W maquina alta=" + (r2 && r2.meta ? Number(r2.meta.rows_written || 0) : -1)); } catch (e) {}
  }
}
__name(maquinaGuardar, "maquinaGuardar");
async function maquinaBorrar(env, id) {
  await asegurar(env.BUZON);
  await env.BUZON.prepare("DELETE FROM maquina WHERE id=?1").bind(id).run();
}
__name(maquinaBorrar, "maquinaBorrar");
async function maquinaPodar(env, ahora) {
  await asegurar(env.BUZON);
  await env.BUZON.prepare("DELETE FROM maquina WHERE visto < ?1").bind(Number(ahora) - VENTANA_MAQUINA).run();
}
__name(maquinaPodar, "maquinaPodar");
async function ordenCrear(env, ord) {
  await asegurar(env.BUZON);
  await env.BUZON.prepare(
    "INSERT INTO orden (id, agente, json, creado, estado, pasos) VALUES (?1, ?2, ?3, ?4, ?5, NULL)"
  ).bind(ord.id, String(ord.agent), JSON.stringify(ord), Number(ord.created) || Date.now(), String(ord.status || "queued")).run();
}
__name(ordenCrear, "ordenCrear");
async function ordenBase(env, id) {
  await asegurar(env.BUZON);
  const f = await env.BUZON.prepare("SELECT json FROM orden WHERE id=?1").bind(id).first();
  if (!f)
    return null;
  try {
    return JSON.parse(f.json);
  } catch (e) {
    return null;
  }
}
__name(ordenBase, "ordenBase");
async function ordenJuntar(env, id) {
  const base = await ordenBase(env, id);
  if (!base)
    return null;
  const paso = await ordenPaso(env, id);
  const p = paso || { status: base.status, steps: [] };
  return { ...base, status: p.status || base.status, steps: p.steps || [] };
}
__name(ordenJuntar, "ordenJuntar");
async function ordenUltimas(env, n) {
  await asegurar(env.BUZON);
  const r = await env.BUZON.prepare("SELECT id FROM orden ORDER BY creado DESC LIMIT ?1").bind(Number(n) || 6).all();
  return (r.results || []).map((f) => f.id);
}
__name(ordenUltimas, "ordenUltimas");
async function ordenPaso(env, id) {
  await asegurar(env.BUZON);
  const f = await env.BUZON.prepare("SELECT pasos FROM orden WHERE id=?1").bind(id).first();
  if (!f || !f.pasos)
    return null;
  try {
    return JSON.parse(f.pasos);
  } catch (e) {
    return null;
  }
}
__name(ordenPaso, "ordenPaso");
async function ordenGuardarPaso(env, id, paso, estado2) {
  await asegurar(env.BUZON);
  await env.BUZON.prepare("UPDATE orden SET pasos=?1, estado=?2 WHERE id=?3").bind(JSON.stringify(paso), String(estado2 || "running"), id).run();
}
__name(ordenGuardarPaso, "ordenGuardarPaso");

// --- 2.7.14: una sola vista viva por maquina y una sola orden vivo en cola ---
// El bucle de "Ver pantalla" salio de aqui: cada clic abria sala nueva y orden nueva, la
// maquina se quedaba con varias y reintentaba la prueba de movimiento sin parar. Ahora, si
// ya hay una sala viva de esa maquina (latido de los ultimos 15 s), se devuelve esa misma y
// no se crea nada. Si la sala esta vieja, se cierra y se abre una limpia.
async function vivoSalaViva(env, maquina, ahora) {
  await asegurarVivo(env.BUZON);
  const f = await env.BUZON.prepare("SELECT sala, latido, creada, ver FROM vivo_sala WHERE maquina=?1 AND cerrada=0 ORDER BY creada DESC LIMIT 1").bind(String(maquina)).first();
  if (!f)
    return null;
  const late = Number(f.latido || 0);
  if (!late || Number(ahora) - late > 15000)
    return null;
  return f;
}
__name(vivoSalaViva, "vivoSalaViva");
async function vivoOrdenDeSala(env, maquina, sala) {
  await asegurar(env.BUZON);
  const r = await env.BUZON.prepare("SELECT id, json FROM orden WHERE agente=?1 AND estado IN ('queued','running') ORDER BY creado DESC LIMIT 20").bind(String(maquina)).all();
  for (const f of r.results || []) {
    try {
      const j = JSON.parse(f.json || "{}");
      if (String(j.action || "") === "vivo" && String(j.sala || "") === String(sala))
        return f.id;
    } catch (e) {
    }
  }
  return null;
}
__name(vivoOrdenDeSala, "vivoOrdenDeSala");
async function vivoCerrarPorOrden(env, id, motivo) {
  try {
    const f = await env.BUZON.prepare("SELECT json FROM orden WHERE id=?1").bind(String(id)).first();
    if (!f)
      return null;
    let j = {};
    try {
      j = JSON.parse(f.json || "{}");
    } catch (e) {
    }
    if (String(j.action || "") !== "vivo" || !j.sala)
      return null;
    await asegurarVivo(env.BUZON);
    await env.BUZON.prepare("UPDATE vivo_sala SET cerrada=1 WHERE sala=?1").bind(String(j.sala)).run();
    try {
      await env.BUZON.prepare("INSERT INTO vivo_fin (sala, maquina, t, motivo, cuadros, fps, kb, ancho, calidad) VALUES (?1,?2,?3,?4,0,0,0,0,0) ON CONFLICT(sala) DO UPDATE SET t=?3, motivo=?4").bind(String(j.sala), String(j.agent || ""), Date.now(), String(motivo)).run();
    } catch (e) {
    }
    return String(j.sala);
  } catch (e) {
    return null;
  }
}
__name(vivoCerrarPorOrden, "vivoCerrarPorOrden");
async function vivoUnicoEnCola(env, agente) {
  await asegurar(env.BUZON);
  const r = await env.BUZON.prepare("SELECT id, json FROM orden WHERE agente=?1 AND estado='queued' ORDER BY creado").bind(String(agente)).all();
  const vivas = (r.results || []).filter((f) => {
    try {
      return String(JSON.parse(f.json || "{}").action || "") === "vivo";
    } catch (e) {
      return false;
    }
  });
  for (let i = 1; i < vivas.length; i++) {
    try {
      await env.BUZON.prepare("UPDATE orden SET estado='cancelada' WHERE id=?1").bind(vivas[i].id).run();
    } catch (e) {
    }
  }
  return vivas.length;
}
__name(vivoUnicoEnCola, "vivoUnicoEnCola");

async function ordenTomar(env, agente) {
  await asegurar(env.BUZON);
  const f = await env.BUZON.prepare(
    "SELECT id FROM orden WHERE agente=?1 AND estado='queued' ORDER BY creado LIMIT 1"
  ).bind(String(agente)).first();
  if (!f)
    return null;
  const u = await env.BUZON.prepare("UPDATE orden SET estado='running' WHERE id=?1 AND estado='queued'").bind(f.id).run();
  const cambios = u && u.meta ? Number(u.meta.changes || 0) : 0;
  if (cambios !== 1)
    return null;
  const base = await ordenBase(env, f.id);
  // El sello de cuando la maquina la tomo. Es la hora del portal en el instante en que la
  // maquina la reclamo, no la del reloj del equipo: es lo unico que el portal puede afirmar.
  if (base && !base.tomada) {
    base.tomada = Date.now();
    try {
      await env.BUZON.prepare("UPDATE orden SET json=?1 WHERE id=?2").bind(JSON.stringify(base), f.id).run();
    } catch (e) {
    }
  }
  return base;
}
__name(ordenTomar, "ordenTomar");
async function ordenEnCola(env, agente, excepto) {
  await asegurar(env.BUZON);
  const f = await env.BUZON.prepare(
    "SELECT COUNT(*) AS n FROM orden WHERE agente=?1 AND estado IN ('queued','running') AND id<>?2"
  ).bind(String(agente), String(excepto || "")).first();
  return !!(f && Number(f.n) > 0);
}
__name(ordenEnCola, "ordenEnCola");
async function ordenPodar(env, ahora) {
  await asegurar(env.BUZON);
  await env.BUZON.prepare("DELETE FROM orden WHERE creado < ?1").bind(Number(ahora) - 120 * 24 * 60 * 60 * 1e3).run();
}
__name(ordenPodar, "ordenPodar");
async function logUltima(env, maquina) {
  await asegurar(env.BUZON);
  const f = await env.BUZON.prepare("SELECT MAX(t) AS t FROM bitacora WHERE maquina=?1").bind(maquina).first();
  return f && f.t ? Number(f.t) : 0;
}
__name(logUltima, "logUltima");
async function logAgregar(env, maquina, linea, t) {
  await asegurar(env.BUZON);
  const r = await env.BUZON.prepare("INSERT INTO bitacora (maquina, t, linea) VALUES (?1, ?2, ?3)").bind(maquina, Number(t) || Date.now(), String(linea).slice(0, 200)).run();
  try { console.log("W bitacora=" + (r && r.meta ? Number(r.meta.rows_written || 0) : -1)); } catch (e) {}
}
__name(logAgregar, "logAgregar");
async function logLeer(env, maquina, n) {
  await asegurar(env.BUZON);
  const r = await env.BUZON.prepare("SELECT t, linea FROM bitacora WHERE maquina=?1 ORDER BY t DESC LIMIT ?2").bind(maquina, Number(n) || 6).all();
  return (r.results || []).map((f) => ({ t: Number(f.t), l: f.linea })).reverse();
}
__name(logLeer, "logLeer");
async function logPodar(env, ahora) {
  await asegurar(env.BUZON);
  const rp = await env.BUZON.prepare("DELETE FROM bitacora WHERE t < ?1").bind(Number(ahora) - VENTANA_LOG).run();
  try { await filasSumar(env, rp && rp.meta ? Number(rp.meta.changes || 0) : 0); } catch (e) {}
}
__name(logPodar, "logPodar");
async function sesionCrear(env, token, ahora) {
  await asegurar(env.BUZON);
  const t = Number(ahora) || Date.now();
  await env.BUZON.prepare("INSERT INTO sesion (token, creada, vence) VALUES (?1, ?2, ?3)").bind(token, t, t + TTL_SESION * 1e3).run();
}
__name(sesionCrear, "sesionCrear");
async function sesionValida(env, token, ahora) {
  if (!token)
    return false;
  await asegurar(env.BUZON);
  const f = await env.BUZON.prepare("SELECT vence FROM sesion WHERE token=?1").bind(token).first();
  if (!f)
    return false;
  return Number(f.vence) > (Number(ahora) || Date.now());
}
__name(sesionValida, "sesionValida");
async function sesionPodar(env, ahora) {
  await asegurar(env.BUZON);
  await env.BUZON.prepare("DELETE FROM sesion WHERE vence < ?1").bind(Number(ahora) || Date.now()).run();
}
__name(sesionPodar, "sesionPodar");
// Token de maquina -> a que maquina pertenece. Sirve para las rutas /a/archivo*: ahi no
// viene el id de la maquina en la URL, solo su token, asi que se resuelve por el sha guardado.
async function maquinaPorToken(req, env) {
  const t = String(req.headers.get("x-visor-token") || "");
  if (!t)
    return "";
  let sha = "";
  try { sha = await sha256hex(t); } catch (e) { return ""; }
  try {
    await asegurar(env.BUZON);
    const f = await env.BUZON.prepare("SELECT maquina FROM maquina_token WHERE sha=?1").bind(sha).first();
    return f ? String(f.maquina) : "";
  } catch (e) {
    return "";
  }
}
__name(maquinaPorToken, "maquinaPorToken");
// Nombre de archivo que se acepta: sin rutas, sin caracteres de control y sin "..".
function nombreArchivoOk(n) {
  // Lo unico que no se acepta es lo que puede salirse de la carpeta: diagonales, el nombre
  // exacto ".." y los caracteres de control. Los acentos y todo lo demas si: son archivos del
  // usuario y se llaman como se llaman ("Instructivo GIS (Conversion de Planos).pdf").
  const s = String(n == null ? "" : n).trim();
  if (!s || s.length > 160)
    return "";
  if (s === "." || s === "..")
    return "";
  if (/[\/\\\u0000-\u001f]/.test(s))
    return "";
  return s;
}
__name(nombreArchivoOk, "nombreArchivoOk");
var TOPE_ARCHIVO = 300 * 1024 * 1024;
function tipoArchivo(n) {
  const e = String(n).toLowerCase().split(".").pop();
  const m = { pdf: "application/pdf", jpg: "image/jpeg", jpeg: "image/jpeg", png: "image/png", gif: "image/gif", webp: "image/webp", txt: "text/plain; charset=utf-8", csv: "text/csv; charset=utf-8", json: "application/json", zip: "application/zip", xml: "application/xml", xlsx: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xls: "application/vnd.ms-excel", docx: "application/vnd.openxmlformats-officedocument.wordprocessingml.document", doc: "application/msword", eml: "message/rfc822" };
  return m[e] || "application/octet-stream";
}
__name(tipoArchivo, "tipoArchivo");
async function rutasAgente(p, req, env) {
  const kv = env.VISOR;
  const BLOQUEADAS = ["pc-c4deac549a"];
  if (p === "/a/poll" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 64);
    if (!id)
      return json({ error: "sin id" }, 400);
    const puertaPoll = await permisoAgente(req, env, id);
    if (!puertaPoll)
      return json({ error: "no autorizado" }, 401);
    const now = Date.now();
    try {
      console.log("POLL maquina=" + id + " ver=" + String(b.ver || "") + " cabecera_token=" + (req.headers.get("x-visor-token") ? "1" : "0") + " puerta=" + puertaPoll);
    } catch (e) {
    }
    try {
      await agendaCorrer(env, now);
    } catch (e) {
    }
    const VISTO = globalThis.__vistoVisor || (globalThis.__vistoVisor = {});
    VISTO[id] = now;
    if (b.selftest === true)
      return json({ order: null, selftest: true });
    if (BLOQUEADAS.indexOf(id) >= 0)
      return json({ order: null, bloqueada: true, nota: "esta maquina no esta en la lista del usuario" });
    const verMaquina = String(b.ver || "");
    const partes = verMaquina.split(".").map((x) => parseInt(x, 10) || 0);
    const peso = (partes[0] || 0) * 1e4 + (partes[1] || 0) * 100 + (partes[2] || 0);
    if (verMaquina && peso < 20108) {
      return json({ order: null, minimo: "2.1.8", nota: "version vieja: actualiza el visor para volver a trabajar" });
    }
    let guarda = true;
    try {
      const prev = await maquinaLeer(env, id);
      const sesion = String(b.sesion || "").slice(0, 12);
      const pantalla = String(b.pantalla || "").slice(0, 4);
      const ver = String(b.ver || "").slice(0, 12);
      const firma = sesion + "|" + pantalla;
      const distinto = !!prev && (prev.sesion !== sesion || prev.pantalla !== pantalla);
      const confirmado = distinto && (prev.cand || "") === firma && Number(prev.candN || 0) + 1 >= 2;
      const versionNueva = !!prev && prev.ver !== ver;
      const latido = !prev || now - Number(prev.last || 0) > 9e5;
      let hwNuevo = null;
      try {
        if (b.hw && typeof b.hw === "object" && JSON.stringify(b.hw).length < 4000)
          hwNuevo = b.hw;
      } catch (e) {
      }
      const hwPrevio = prev && prev.hw && typeof prev.hw === "object" ? prev.hw : null;
      const hwCambio = JSON.stringify(hwNuevo || null) !== JSON.stringify(hwPrevio || null);
      const cambio = !prev || versionNueva || confirmado || latido || hwCambio;
      const m = {
        id,
        hw: hwNuevo || hwPrevio || null,
        name: String(b.name || prev && prev.name || id).slice(0, 60),
        os: String(b.os || prev && prev.os || "").slice(0, 100),
        sesion: sesion || prev && prev.sesion || "",
        pantalla: pantalla || prev && prev.pantalla || "",
        ver: String(ver || prev && prev.ver || "").slice(0, 12),
        last: now,
        paused: prev && prev.paused === true || b.paused === true,
        cand: firma,
        candN: confirmado ? Number(prev && prev.candN || 0) + 1 : 1
      };
      await maquinaGuardar(env, m, cambio);
      if (cambio) {
        try {
          await maquinaPodar(env, now);
        } catch (e) {
        }
      }
    } catch (e) {
      guarda = false;
      try {
        console.log("CUOTA_D1_FALLO /a/poll " + String(e && e.message || e).slice(0, 160));
      } catch (x) {
      }
    }
    try {
      await vivoUnicoEnCola(env, id);
    } catch (e) {
    }
    let ord = null;
    try {
      ord = await ordenTomar(env, id);
    } catch (e) {
      try {
        console.log("no pude tomar orden: " + String(e && e.message || e));
      } catch (x) {
      }
    }
    let fondo = false;
    try {
      fondo = (await ajusteLeer(env, id, "fondo", "no")) === "si";
    } catch (e) {
    }
    let camara = false;
    try {
      const ped = Number(await ajusteLeer(env, id, "campedir", "0")) || 0;
      const fot = Number(await ajusteLeer(env, id, "camfoto", "0")) || 0;
      camara = ped > 0 && fot < ped && now - ped < 12e4;
    } catch (e) {
    }
    if (!ord)
      return json({ order: null, guarda, camara, fondo });
    try {
      const paso0 = await ordenPaso(env, ord.id) || { status: "running", steps: [] };
      const st0 = { n: 0, text: "entregada a la maquina", status: "ok", at: now };
      paso0.steps = (paso0.steps || []).filter((s) => s.n !== 0).concat([st0]).sort((a, b) => a.n - b.n);
      paso0.status = "running";
      await ordenGuardarPaso(env, ord.id, paso0, "running");
    } catch (e) {
    }
    return json({ order: { ...ord, status: "running" }, guarda, camara, fondo });
  }
  if ((p === "/a/plan" || p === "/api/plan") && req.method === "POST") {
    const t0 = Date.now();
    const b = await req.json().catch(() => null);
    if (!b || typeof b !== "object")
      return json({ ok: false, error: "orden_invalida", detalle: "el cuerpo no es JSON" }, 400);
    const id = String(b.id || "").slice(0, 64);
    const mapaTexto = [];
    const ordenLimpia = limpiarMapa(String(b.orden || "").slice(0, 600), true, mapaTexto);
    const orden = ordenLimpia.t.trim();
    const verbos = Array.isArray(b.verbos) ? b.verbos.filter((v) => v && typeof v === "object" && v.tipo) : null;
    if (!id)
      return json({ ok: false, error: "orden_invalida", detalle: "falta id" }, 400);
    if (!await permisoAgente(req, env, id))
      return json({ ok: false, error: "no_autorizado", detalle: "falta sesion o token de la maquina" }, 401);
    if (!orden)
      return json({ ok: false, error: "orden_invalida", detalle: "falta la orden" }, 400);
    if (!verbos || !verbos.length)
      return json({ ok: false, error: "orden_invalida", detalle: "falta la lista de verbos" }, 400);
    let crudoPlan = "";
    try { crudoPlan = JSON.stringify(b); } catch (e) { crudoPlan = ""; }
    if (crudoPlan.length > 24000)
      return json({ ok: false, error: "demasiado", detalle: "el cuerpo pasa de 24000 caracteres" }, 413);
    const mqPlan = await maquinaLeer(env, id).catch(() => null);
    if (!mqPlan || Date.now() - Number(mqPlan.last || 0) > 6e5)
      return json({ ok: false, error: "maquina_desconocida", detalle: "esa maquina no esta en el registro o lleva mas de 10 minutos sin latir" }, 403);
    const llave = env.OPENROUTER_KEY ? String(env.OPENROUTER_KEY) : "";
    if (!llave) {
      try { await logAgregar(env, id, "plan: " + orden.slice(0, 40) + " -> sin llave de OpenRouter; la maquina planea con su Ollama", Date.now()); } catch (e) { }
      return json({ ok: false, error: "sin_llave", detalle: "falta la llave OPENROUTER_KEY (config.json o secreto del worker)" }, 503);
    }
    // Cupo: el nivel gratuito de OpenRouter son 50 al dia y 20 por minuto, para la
    // cuenta entera. Se respetan los dos; si el nuestro ya llego, ni se llama.
    try {
      await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS plan_uso (maquina TEXT NOT NULL, t INTEGER NOT NULL)").run();
      const ahoraU = new Date();
      const desdeUTC = Date.UTC(ahoraU.getUTCFullYear(), ahoraU.getUTCMonth(), ahoraU.getUTCDate());
      const dia = await env.BUZON.prepare("SELECT COUNT(*) AS n FROM plan_uso WHERE t>=?1").bind(desdeUTC).first();
      const hechas = Number(dia && dia.n || 0);
      if (hechas >= 50)
        return json({ ok: false, error: "cuota", detalle: "cuota diaria de OpenRouter agotada (" + hechas + " de 50 hoy); cae a Ollama" }, 429);
      const minuto = await env.BUZON.prepare("SELECT COUNT(*) AS n FROM plan_uso WHERE t>=?1").bind(Date.now() - 6e4).first();
      if (Number(minuto && minuto.n || 0) >= 20)
        return json({ ok: false, error: "cuota", detalle: "cuota por minuto de OpenRouter agotada (20 por minuto); cae a Ollama" }, 429);
      await env.BUZON.prepare("INSERT INTO plan_uso (maquina, t) VALUES (?1, ?2)").bind(id, Date.now()).run();
    } catch (e) {
    }
    const modelo = String(env.OPENROUTER_MODEL || "nvidia/nemotron-3.5-lightning:free");
    const respaldo = String(env.OPENROUTER_MODEL2 || "openrouter/free");
    const permitidos = {};
    for (const v of verbos) permitidos[String(v.tipo)] = Array.isArray(v.campos) ? v.campos.map((c) => String(c)) : null;
    const sistema = PLAN_SISTEMA;
    let usuario = "ORDEN: " + orden + "\n\nVERBOS DISPONIBLES (JSON):\n" + JSON.stringify(verbos);
    if (b.pantalla && typeof b.pantalla === "object") {
      let pn = "";
      try { pn = JSON.stringify(soloTexto(b.pantalla, 0, true, mapaTexto, true)); } catch (e) { pn = ""; }
      if (pn && pn !== "{}" && pn !== "null")
        usuario += "\n\nPANTALLA AHORA (JSON):\n" + pn.slice(0, 4000);
    }
    if (Array.isArray(b.hilo) && b.hilo.length)
      usuario += "\n\nULTIMAS ORDENES:\n" + b.hilo.slice(-3).map((h) => String(h).slice(0, 120)).join("\n");
    try {
      console.log("PLAN id=" + id + " orden_limpia=" + JSON.stringify(orden) + " marcadores=" + mapaTexto.length + " lleva_pantalla=" + (usuario.indexOf("PANTALLA AHORA") >= 0 ? "1" : "0") + " chars=" + usuario.length);
    } catch (e) {
    }
    let textoModelo = "";
    let usoPlan = null;
    let modeloUsado = modelo;
    let ultimoError = "";
    let codigoError = 502;
    const intentos = [modelo, respaldo];
    for (let k = 0; k < intentos.length; k++) {
      modeloUsado = intentos[k];
      const control = new AbortController();
      const corte = setTimeout(() => { try { control.abort(); } catch (e) { } }, 8000);
      let respPlan = null;
      try {
        respPlan = await fetch("https://openrouter.ai/api/v1/chat/completions", {
          method: "POST",
          headers: {
            "content-type": "application/json",
            authorization: "Bearer " + llave,
            "HTTP-Referer": (env && env.SITIO) ? String(env.SITIO) : "http://localhost:8787",
            "X-Title": "Visor"
          },
          body: JSON.stringify({
            model: modeloUsado,
            temperature: 0,
            max_tokens: 600,
            reasoning: { enabled: false },
            messages: [
              { role: "system", content: sistema },
              { role: "user", content: usuario }
            ]
          }),
          signal: control.signal
        });
      } catch (e) {
        clearTimeout(corte);
        const m = String(e && e.message || e);
        const esCorte = String(e && e.name || "") === "AbortError" || m.toLowerCase().indexOf("abort") >= 0;
        ultimoError = esCorte ? "tiempo" : "proveedor: " + m.slice(0, 160);
        codigoError = esCorte ? 504 : 502;
        continue;
      }
      clearTimeout(corte);
      if (respPlan.status === 429) {
        ultimoError = "cuota: OpenRouter contesto 429";
        codigoError = 429;
        break;
      }
      if (respPlan.status === 401 || respPlan.status === 403) {
        const t = await respPlan.text().catch(() => "");
        return json({ ok: false, error: "sin_llave", detalle: ("OpenRouter rechazo la llave (" + respPlan.status + ") " + t).slice(0, 300) }, respPlan.status);
      }
      if (!respPlan.ok) {
        const t = await respPlan.text().catch(() => "");
        ultimoError = "proveedor: HTTP " + respPlan.status + " " + t.slice(0, 160);
        codigoError = 502;
        continue;
      }
      let cuerpoPlan = null;
      try { cuerpoPlan = await respPlan.json(); } catch (e) { cuerpoPlan = null; }
      try {
        const u = cuerpoPlan && cuerpoPlan.usage;
        if (u)
          usoPlan = { entrada: Number(u.prompt_tokens || 0), salida: Number(u.completion_tokens || 0), total: Number(u.total_tokens || 0) };
      } catch (e) {
      }
      try { textoModelo = String(cuerpoPlan.choices[0].message.content || ""); } catch (e) { textoModelo = ""; }
      if (!textoModelo) {
        ultimoError = "el modelo " + modeloUsado + " devolvio texto vacio";
        codigoError = 422;
        continue;
      }
      break;
    }
    if (!textoModelo) {
      const esCuota = codigoError === 429;
      return json({ ok: false, error: esCuota ? "cuota" : (codigoError === 504 ? "tiempo" : (codigoError === 422 ? "plan_invalido" : "proveedor")), detalle: ultimoError || "no hubo respuesta util" }, codigoError);
    }
    let limpio = textoModelo.trim();
    const a = limpio.indexOf("{");
    const z = limpio.lastIndexOf("}");
    if (a >= 0 && z > a) limpio = limpio.slice(a, z + 1);
    let jp = null;
    try { jp = JSON.parse(limpio); } catch (e) { jp = null; }
    if (!jp || typeof jp !== "object")
      return json({ ok: false, error: "plan_invalido", detalle: "la respuesta no es JSON: " + textoModelo.slice(0, 200) }, 422);
    const envuelto = jp.plan && typeof jp.plan === "object" ? jp.plan : jp;
    let pasos = Array.isArray(envuelto.pasos) ? envuelto.pasos : null;
    if (!pasos)
      return json({ ok: false, error: "plan_invalido", detalle: "la respuesta no trae pasos" }, 422);
    // El modelo a veces pone el verbo en "verbo" y no en "tipo". Se normaliza aqui,
    // antes de validar, y luego se valida igual contra la lista cerrada.
    let normalizados = 0;
    for (let i = 0; i < pasos.length; i++) {
      const p2 = pasos[i];
      if (!p2 || typeof p2 !== "object") continue;
      if (p2.tipo == null && p2.verbo != null) {
        p2.tipo = p2.verbo;
        delete p2.verbo;
        normalizados++;
      }
    }
    if (pasos.length > 8)
      return json({ ok: false, error: "plan_invalido", detalle: "el plan trae " + pasos.length + " pasos; el tope es 8" }, 422);
    for (let i = 0; i < pasos.length; i++) {
      const p2 = pasos[i];
      if (!p2 || typeof p2 !== "object")
        return json({ ok: false, error: "plan_invalido", detalle: "el paso " + (i + 1) + " no es un objeto" }, 422);
      const tipo = String(p2.tipo || "");
      if (!tipo || !(tipo in permitidos))
        return json({ ok: false, error: "plan_invalido", detalle: "el paso " + (i + 1) + " usa el verbo \"" + tipo + "\", que no esta en la lista" }, 422);
      const camposOk = permitidos[tipo];
      if (camposOk) {
        for (const kk of Object.keys(p2)) {
          if (kk === "tipo") continue;
          if (camposOk.indexOf(kk) < 0)
            return json({ ok: false, error: "plan_invalido", detalle: "el paso " + (i + 1) + " (" + tipo + ") trae el campo \"" + kk + "\", que no esta declarado" }, 422);
        }
      }
    }
    const cuentaRest = { n: 0 };
    const pasosReales = restaurar(pasos, mapaTexto, cuentaRest);
    const porque = String(envuelto.porque || jp.porque || "").slice(0, 300);
    const razonamiento = String(jp.razonamiento || textoModelo).slice(0, 2000);
    // Traza para el: una linea en su bitacora con la orden, el plan y lo que tardo.
    try {
      await logAgregar(env, id, "plan: " + orden.slice(0, 60) + " -> " + pasosReales.length + " pasos en " + (Date.now() - t0) + " ms (" + modeloUsado + ")", Date.now());
    } catch (e) {
    }
    return json({
      ok: true,
      plan: { pasos: pasosReales, detiene: false, pregunta: "" },
      razon: porque,
      razonamiento,
      motor: "openrouter",
      modelo: modeloUsado,
      normalizados,
      uso: usoPlan,
      marcadores: mapaTexto.length,
      restaurados: cuentaRest.n,
      ms: Date.now() - t0
    });
  }
  if (p === "/a/paso" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 64);
    if (!id)
      return json({ ok: false, error: "orden_invalida", detalle: "falta id" }, 400);
    if (!await permisoAgente(req, env, id))
      return json({ ok: false, error: "no_autorizado", detalle: "falta sesion o token de la maquina" }, 401);
    const orden = String(b.orden || "").slice(0, 600);
    if (!orden)
      return json({ ok: false, error: "orden_invalida", detalle: "falta la orden" }, 400);
    const captura = String(b.captura || "");
    if (captura.length > 4e6)
      return json({ ok: false, error: "demasiado", detalle: "la captura pasa de 4 millones de caracteres" }, 413);
    const verbos = Array.isArray(b.verbos) && b.verbos.length ? b.verbos : VERBOS_AGENTE;
    const modelo = String(b.modelo || "").slice(0, 80) || await modeloVisionActual(env, id);
    const d = await llamarVision(env, modelo, orden, b.historial, b.pantalla, captura, verbos);
    try {
      console.log("PASO maquina=" + id + " modelo=" + modelo + " ok=" + (d.ok ? "1" : "0") + " ms=" + (d.ms || 0) + " accion=" + (d.accion && d.accion.tipo ? d.accion.tipo : "-") + " hecho=" + (d.hecho ? "1" : "0") + " imagen=" + (captura ? "1" : "0"));
    } catch (e) {
    }
    if (!d.ok)
      return json({ ok: false, error: d.error, detalle: d.detalle || "", codigo: d.codigo || 0, modelo, ms: d.ms || 0 }, d.error === "sin_llave" ? 503 : (d.error === "tiempo" ? 504 : 502));
    return json({ ok: true, accion: d.accion, motivo: d.motivo, mira: d.mira, hecho: d.hecho, modelo: d.modelo, ms: d.ms, uso: d.uso, crudo: d.crudo });
  }
  if (p === "/a/cap/" && req.method === "POST")
    return json({ error: "sin clave" }, 400);
  if (p.startsWith("/a/cap/") && req.method === "POST") {
    let clave = p.slice(7).slice(0, 120);
    try { clave = decodeURIComponent(clave) } catch (e) { }
    if (!clave || clave.indexOf(":") < 0)
      return json({ error: "clave invalida" }, 400);
    // La captura solo la sube la maquina duena de la orden, o el panel con su sesion.
    // La maquina se resuelve por la orden que va en la clave (orden:paso) y, si esa orden
    // ya no existe, por ?maquina=. Antes esta ruta no revisaba nada y cualquiera con la
    // direccion podia meter imagenes en el almacen.
    let mqCap = String(new URL(req.url).searchParams.get("maquina") || "").slice(0, 64);
    if (!mqCap) {
      try {
        const baseCap = await ordenBase(env, clave.split(":")[0]);
        mqCap = String(baseCap && baseCap.agent || "").slice(0, 64);
      } catch (e) {
      }
    }
    if (!mqCap) {
      // Sin orden reconocible solo pasa el panel con su sesion.
      if (!await auth(req, env))
        return json({ error: "sin_maquina", nota: "la captura tiene que venir de una maquina registrada o del panel con sesion" }, 403);
    } else if (!await permisoAgente(req, env, mqCap)) {
      return json({ error: "no autorizado", maquina: mqCap }, 401);
    }
    const buf = await req.arrayBuffer();
    if (!buf || !buf.byteLength)
      return json({ error: "vacio" }, 400);
    if (buf.byteLength > 6e6)
      return json({ error: "muy grande" }, 413);
    try {
      await kv.put("cap:" + clave, buf, { expirationTtl: 86400 });
    } catch (e) {
      return json({ ok: false, guardada: false, nota: "no pude guardar la captura" });
    }
    return json({ ok: true, cap: clave, bytes: buf.byteLength });
  }
  // ---- dictado por audio: el telefono manda un WAV, su maquina lo transcribe ----
  if (p === "/api/voz" && req.method === "POST") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const ag = String(new URL(req.url).searchParams.get("agent") || "").slice(0, 60);
    const ms = Math.round(Number(new URL(req.url).searchParams.get("ms") || 0));
    if (!ag)
      return json({ error: "falta agente" }, 400);
    const buf = await req.arrayBuffer();
    if (!buf || buf.byteLength < 1000)
      return json({ error: "vacio" }, 400);
    if (buf.byteLength > 4e6)
      return json({ error: "muy grande" }, 413);
    let id = "";
    try {
      const rnd = [...crypto.getRandomValues(new Uint8Array(8))].map((x) => x.toString(16).padStart(2, "0")).join("");
      id = "a" + Date.now().toString(36) + rnd;
    } catch (e) {
      id = "a" + Date.now().toString(36) + Math.random().toString(36).slice(2, 10);
    }
    await kv.put("voz:" + id, buf, { expirationTtl: 900 });
    let oid = null;
    try {
      oid = "ov" + Date.now().toString(36);
      await ordenCrear(env, { id: oid, agent: ag, action: "voz", audio: id, ms, status: "queued", created: Date.now(), prompt: "voz del telefono" });
    } catch (e) {
      oid = null;
    }
    return json({ ok: true, id, orden: oid, bytes: buf.byteLength });
  }
  if (p === "/api/voz/texto") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const id = String(new URL(req.url).searchParams.get("id") || "").slice(0, 60);
    if (!id)
      return json({ error: "falta id" }, 400);
    const t = await kv.get("voztexto:" + id);
    if (t == null)
      return json({ ok: true, listo: false, texto: "", error: "" });
    let texto = "", error = "";
    try {
      const d = JSON.parse(String(t));
      texto = String(d && d.t || "");
      error = String(d && d.e || "");
    } catch (e) {
      texto = String(t);
    }
    return json({ ok: true, listo: true, texto, error });
  }
  if (p === "/a/voz/audio" && req.method === "GET") {
    const id = String(new URL(req.url).searchParams.get("id") || "").slice(0, 60);
    if (!id)
      return json({ error: "falta id" }, 400);
    const b = await kv.get("voz:" + id, "arrayBuffer");
    if (!b)
      return json({ error: "no esta" }, 404);
    return new Response(b, { headers: { "content-type": "audio/wav", "cache-control": "no-store" } });
  }
  if (p === "/a/voztexto" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 60);
    const texto = String(b.texto || "").slice(0, 2000);
    const error = String(b.error || "").slice(0, 200);
    if (!id)
      return json({ error: "falta id" }, 400);
    // Se guarda siempre, aunque venga vacio: si la maquina contesta con error, el
    // telefono lo tiene que ver en el acto y no quedarse esperando los 20 segundos.
    await kv.put("voztexto:" + id, JSON.stringify({ t: texto, e: error }), { expirationTtl: 900 });
    return json({ ok: true, caracteres: texto.length, error });
  }
  if (p === "/a/vivo/cuadro" && req.method === "POST") {
    const q = new URL(req.url).searchParams;
    const sala = String(q.get("sala") || "").slice(0, 40);
    const seq = Number(q.get("seq") || 0);
    const w = Number(q.get("w") || 0), h = Number(q.get("h") || 0);
    // Opcional: donde quedo el cursor de la maquina (en pixeles del cuadro) y si ya
    // viene dibujado dentro del jpg. Si no vienen, todo sigue como antes.
    // El cursor puede venir en cabeceras (2.5.0) o en los parametros de la direccion
    // (2.4.x). Se mira primero la cabecera y, si no viene, el parametro.
    const hcx = req.headers.get("x-cx"), hcy = req.headers.get("x-cy"), hcur = req.headers.get("x-cur");
    const cxR = Math.round(Number((hcx != null ? hcx : q.get("cx")) || -1));
    const cyR = Math.round(Number((hcy != null ? hcy : q.get("cy")) || -1));
    const cx = (cxR >= 0 && cxR < 20000) ? cxR : -1;
    const cy = (cyR >= 0 && cyR < 20000) ? cyR : -1;
    const curEn = ((hcur != null ? hcur : q.get("cur")) === "1") ? 1 : 0;
    // Una linea por sala para poder ver en el tail si la maquina ya manda su cursor.
    try {
      if (!__curLog[sala]) {
        __curLog[sala] = 1;
        console.log("CURSOR_CUADRO sala=" + sala + " cx=" + cx + " cy=" + cy + " cur=" + curEn + " w=" + w + " h=" + h);
      }
    } catch (e) {
    }
    if (!sala)
      return json({ error: "sin sala", seguir: false }, 400);
    const buf = await req.arrayBuffer();
    if (!buf || !buf.byteLength)
      return json({ error: "vacio", seguir: true }, 400);
    if (buf.byteLength > 15e5)
      return json({ error: "muy grande", seguir: true }, 413);
    await asegurarVivo(env.BUZON);
    const now = Date.now();
    const s = await env.BUZON.prepare("SELECT maquina, creada, latido, cerrada FROM vivo_sala WHERE sala=?1").bind(sala).first();
    if (!s)
      return json({ seguir: false, motivo: "sin sala" });
    // Con ?rapido=1 la maquina sube el cuadro y no espera nada: los eventos van por
    // /a/vivo/eventos. Sin ese parametro se contesta como siempre, con los eventos dentro.
    if (q.get("rapido") === "1") {
      const sqlCua = __vivoCursor
        ? "INSERT INTO vivo_cuadro (sala, seq, w, h, t, jpg, cx, cy, cur_en) VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?9) ON CONFLICT(sala) DO UPDATE SET seq=excluded.seq, w=excluded.w, h=excluded.h, t=excluded.t, jpg=excluded.jpg, cx=excluded.cx, cy=excluded.cy, cur_en=excluded.cur_en"
        : "INSERT INTO vivo_cuadro (sala, seq, w, h, t, jpg) VALUES (?1, ?2, ?3, ?4, ?5, ?6) ON CONFLICT(sala) DO UPDATE SET seq=excluded.seq, w=excluded.w, h=excluded.h, t=excluded.t, jpg=excluded.jpg";
      const stCua = __vivoCursor
        ? env.BUZON.prepare(sqlCua).bind(sala, seq, w, h, now, new Uint8Array(buf), cx, cy, curEn)
        : env.BUZON.prepare(sqlCua).bind(sala, seq, w, h, now, new Uint8Array(buf));
      await stCua.run();
      const seguirR = !s.cerrada && now - Number(s.latido || 0) < 60e3 && now - Number(s.creada || 0) < 12e5;
      return json({ seguir: seguirR, rapido: true });
    }
    // Un solo viaje: guardar el cuadro y traer los eventos pendientes juntos. Antes eran
    // tres viajes por cuadro y el ida y vuelta se comia los fps.
    const lote = await env.BUZON.batch([
      (__vivoCursor
        ? env.BUZON.prepare("INSERT INTO vivo_cuadro (sala, seq, w, h, t, jpg, cx, cy, cur_en) VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?9) ON CONFLICT(sala) DO UPDATE SET seq=excluded.seq, w=excluded.w, h=excluded.h, t=excluded.t, jpg=excluded.jpg, cx=excluded.cx, cy=excluded.cy, cur_en=excluded.cur_en").bind(sala, seq, w, h, now, new Uint8Array(buf), cx, cy, curEn)
        : env.BUZON.prepare("INSERT INTO vivo_cuadro (sala, seq, w, h, t, jpg) VALUES (?1, ?2, ?3, ?4, ?5, ?6) ON CONFLICT(sala) DO UPDATE SET seq=excluded.seq, w=excluded.w, h=excluded.h, t=excluded.t, jpg=excluded.jpg").bind(sala, seq, w, h, now, new Uint8Array(buf))),
      env.BUZON.prepare("SELECT n, tipo, x, y, k, delta, dx, dy, aw, ah, mx, my FROM vivo_evento WHERE sala=?1 ORDER BY n LIMIT 40").bind(sala)
    ]);
    const rc = lote && lote[0] ? lote[0] : null;
    const ev = lote && lote[1] ? lote[1] : null;
    const eventos = (ev && ev.results) || [];
    let rd = null;
    if (eventos.length) {
      rd = await env.BUZON.prepare("DELETE FROM vivo_evento WHERE sala=?1 AND n<=?2").bind(sala, eventos[eventos.length - 1].n).run();
      try { console.log("W borrado=" + (rd && rd.meta ? Number(rd.meta.rows_written || 0) : -1)); } catch (e) {}
    }
    const seguir = !s.cerrada && now - Number(s.latido || 0) < 60e3 && now - Number(s.creada || 0) < 12e5;
    return json({ seguir, eventos, maquina: s.maquina, w_cuadro: Number(rc && rc.meta ? rc.meta.rows_written || 0 : 0), w_borrado: Number(rd && rd.meta ? rd.meta.rows_written || 0 : 0) });
  }
  if (p === "/a/vivo/fin" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const sala = String(b.sala || "").slice(0, 40);
    const motivo = String(b.motivo || "").slice(0, 20);
    const cuadros = Math.max(0, Math.round(Number(b.cuadros) || 0));
    const fps = Math.max(0, Math.min(240, Number(b.fps) || 0));
    const kb = Math.max(0, Math.round(Number(b.kb) || 0));
    const anchoF = Math.round(Number(b.ancho) || 0);
    const calF = Math.round(Number(b.calidad) || 0);
    let ajuste = null;
    if (sala) {
      await asegurarVivo(env.BUZON);
      const s = await env.BUZON.prepare("SELECT maquina FROM vivo_sala WHERE sala=?1").bind(sala).first();
      await env.BUZON.prepare("UPDATE vivo_sala SET cerrada=1 WHERE sala=?1").bind(sala).run();
      const mq = String(s && s.maquina || "");
      if (mq) {
        try {
          await env.BUZON.prepare("INSERT INTO vivo_fin (sala, maquina, t, motivo, cuadros, fps, kb, ancho, calidad) VALUES (?1,?2,?3,?4,?5,?6,?7,?8,?9) ON CONFLICT(sala) DO UPDATE SET t=?3, motivo=?4, cuadros=?5, fps=?6, kb=?7, ancho=?8, calidad=?9").bind(sala, mq, Date.now(), motivo, cuadros, fps, kb, anchoF, calF).run();
        } catch (e) {}
        // Manda la maquina: ella mide el enlace y ajusta ancho y calidad sola. El portal
        // guarda lo que ella reporto y lo muestra; no lo corrige por su cuenta.
        if (motivo !== "sin_pantalla" && cuadros > 0 && fps > 0 && anchoF > 0 && calF > 0) {
          const na = Math.max(480, Math.min(1920, anchoF));
          const nc = Math.max(30, Math.min(85, calF));
          const nota = "lo que reporto la maquina";
          try {
            await env.BUZON.prepare("INSERT INTO vivo_ajuste (maquina, ancho, calidad, t, nota) VALUES (?1,?2,?3,?4,?5) ON CONFLICT(maquina) DO UPDATE SET ancho=?2, calidad=?3, t=?4, nota=?5").bind(mq, na, nc, Date.now(), nota).run();
          } catch (e) {}
          ajuste = { ancho: na, calidad: nc, nota };
        }
      }
    }
    return json({ ok: true, ajuste });
  }

  // Canal aparte de eventos: la maquina los recoge aqui y el cuadro no tiene que traerlos.
  if (p === "/a/vivo/eventos" && req.method === "GET") {
    const q = new URL(req.url).searchParams;
    const sala = String(q.get("sala") || "").slice(0, 40);
    if (!sala)
      return json({ error: "sin sala" }, 400);
    await asegurarVivo(env.BUZON);
    const ev = await env.BUZON.prepare("SELECT n, tipo, x, y, k, delta, dx, dy, aw, ah, mx, my FROM vivo_evento WHERE sala=?1 ORDER BY n LIMIT 40").bind(sala).all();
    const eventos = ev.results || [];
    if (eventos.length) {
      await env.BUZON.prepare("DELETE FROM vivo_evento WHERE sala=?1 AND n<=?2").bind(sala, eventos[eventos.length - 1].n).run();
    }
    return json({ eventos });
  }

  if (p === "/a/camara" && req.method === "POST") {
    const q = new URL(req.url).searchParams;
    const mq = String(q.get("maquina") || "").slice(0, 60);
    if (!mq)
      return json({ error: "sin maquina" }, 400);
    const buf = await req.arrayBuffer();
    if (!buf || !buf.byteLength)
      return json({ error: "vacio" }, 400);
    if (buf.byteLength > 3e6)
      return json({ error: "muy grande" }, 413);
    await asegurar(env.BUZON);
    await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS cam_foto (maquina TEXT PRIMARY KEY, t INTEGER, jpg BLOB)").run();
    await env.BUZON.prepare("INSERT INTO cam_foto (maquina, t, jpg) VALUES (?1,?2,?3) ON CONFLICT(maquina) DO UPDATE SET t=?2, jpg=?3").bind(mq, Date.now(), new Uint8Array(buf)).run();
    await ajusteGuardar(env, mq, "camfoto", String(Date.now()));
    return json({ ok: true });
  }
  if (p === "/a/uia" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.order || "").slice(0, 40);
    const texto = String(b.texto || "").slice(0, 2e4);
    if (!id)
      return json({ error: "sin orden" }, 400);
    try {
      await kv.put("uia:" + id, texto, { expirationTtl: 21600 });
    } catch (e) {
      return json({ ok: false, guardada: false });
    }
    return json({ ok: true, lineas: texto.split("\n").length });
  }
  if (p === "/a/log" && req.method === "POST") {
    {
      const bl = await req.clone().json().catch(() => ({}));
      const ml = String(bl.id || "").slice(0, 60);
      if (ml && !await permisoAgente(req, env, ml))
        return json({ error: "no autorizado" }, 401);
    }
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 64);
    // crudo es la linea completa; linea es lo que se guarda. La compuerta tiene que mirar la
    // linea COMPLETA: las frases de voz largas se cortaban en 200 caracteres justo antes del
    // "-> no (no estaba escuchando)" y por eso entraban todas, una por segundo, a la bitacora.
    const crudo = String(b.linea || "");
    const linea = crudo.slice(0, 200);
    if (!id || !linea)
      return json({ error: "faltan datos" }, 400);
    const ahora = Date.now();
    // Lo que el Visor anote sobre la vista en vivo se ve en el tail: sirve para saber si
    // aplica los eventos del raton o si SendInput le falla.
    try {
      if (/vivo:/i.test(linea))
        console.log("VIVO_LOG " + String(linea).slice(0, 180));
    } catch (e) {
    }
    try {
      const ultima = await logUltima(env, id);
      // Lo importante se guarda siempre. Antes se descartaba si llegaba dentro de los 5 s
      // siguientes y asi se perdio el detalle del fallo del plan en la CI: la primera linea
      // entro y las demas se tiraron. Lo rutinario si se agrupa, cada 60 s.
      // Que se guarda y que no, con la regla que pidio main:
      // - Un fallo, y cualquier clic, rueda, tecla, texto, arrastre o soltar: SIEMPRE.
      // - El resumen de cada 5 s ("N aplicados y M fallidos"): SIEMPRE. Es el que dice que el
      //   agente sigue vivo aunque el cursor este clavado.
      // - "mover" con el cursor: solo cuando la posicion CAMBIA, y como mucho una cada 5 s,
      //   porque con el raton moviendose cambia veinte veces por segundo y eso son 144 mil
      //   filas por hora. Un cursor clavado no repite nada.
      // - Lo rutinario de tiempos y las frases de voz que la compuerta tira: una por minuto.
      // Todo lo que no entra en ninguna de esas listas se guarda siempre.
      const grave = /fallo|error|codigo=-|excepcion|exception/i.test(crudo);
      let omitir = false;
      if (!grave) {
        const mcur = /cursor real en (\d+),(\d+)/i.exec(crudo);
        const mev = /vivo evento ([a-z_]+)/i.exec(crudo);
        // Freno de emergencia: pasado el tope, de la vista en vivo solo quedan los fallos (que
        // ya salieron arriba) y el resumen de cada 5 s. Todo lo demas, una linea por minuto.
        const resumen = /vivo movimiento resumen/i.test(crudo);
        const esVivo = /vivo evento |vivo movimiento resumen|tiempos:/i.test(crudo);
        const freno = await frenoPuesto(env);
        if (freno && esVivo && !resumen) {
          if (ahora - ultima < 6e4)
            omitir = true;
        } else if (mev && mcur) {
          const tipo = String(mev[1] || "").toLowerCase();
          const pos = mcur[1] + "," + mcur[2];
          const cambio = __ultCur[id] !== pos;
          __ultCur[id] = pos;
          if (tipo === "mover") {
            const ult = __ultMover[id] || 0;
            if (!cambio || ahora - ult < 5e3)
              omitir = true;
            else
              __ultMover[id] = ahora;
          }
        } else if (/vivo evento |tiempos:/i.test(crudo)) {
          if (ahora - ultima < 6e4)
            omitir = true;
        } else if (/^\S* ?VOZ oi .*-> no \(/i.test(crudo)) {
          if (ahora - ultima < 6e4)
            omitir = true;
        }
      }
      if (omitir)
        return json({ ok: true, omitida: true });
      await logAgregar(env, id, linea, ahora);
      try { await filasSumar(env, 1); } catch (e) {}
      // La poda corria en CADA linea y eso duplica las filas escritas (una por borrar).
      // Ahora cada 5 minutos: lo mismo se limpia, a la mitad del costo.
      try {
        if (!__ultimaPoda || ahora - __ultimaPoda > 9e5) {
          __ultimaPoda = ahora;
          await logPodar(env, ahora);
        }
      } catch (e) {
      }
      return json({ ok: true });
    } catch (e) {
      try { console.log("CUOTA_D1_FALLO /a/log " + String(e && e.message || e).slice(0, 160)); } catch (x) {}
      return json({ ok: false, guardada: false, nota: "no pude guardar la linea" });
    }
  }
  if (p === "/a/step" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.order || "").slice(0, 40);
    if (!id)
      return json({ error: "sin orden" }, 400);
    {
      const base0 = await ordenBase(env, id);
      const mq0 = base0 ? String(base0.agent || "") : "";
      if (mq0 && !await permisoAgente(req, env, mq0))
        return json({ error: "no autorizado" }, 401);
    }
    const base = await ordenBase(env, id);
    if (!base)
      return json({ error: "orden desconocida" }, 404);
    if (base.status === "cambiar")
      return json({ ok: true, parar: true, cambio: String(base.cambio || "").slice(0, 600) });
    const paso = await ordenPaso(env, id) || { status: "running", steps: [] };
    const st = { n: Number(b.n) || 0, text: String(b.text || "").slice(0, 12000), status: String(b.status || "ok").slice(0, 12), at: Date.now() };
    if (b.modelo) st.modelo = String(b.modelo).slice(0, 80);
    if (b.ms) st.ms = Number(b.ms) || 0;
    const entS = b.tokens_entrada != null ? b.tokens_entrada : b.entrada;
    const salS = b.tokens_salida != null ? b.tokens_salida : b.salida;
    if (entS) st.entrada = Number(entS) || 0;
    if (salS) st.salida = Number(salS) || 0;
    if (b.motivo) st.motivo = String(b.motivo).slice(0, 400);
    if (b.accion) st.accion = String(b.accion).slice(0, 300);
    if (b.cap && String(b.cap).startsWith(id + ":"))
      st.cap = String(b.cap).slice(0, 80);
    else if (b.png) {
      try {
        await kv.put("cap:" + id + ":" + st.n, b.png, { expirationTtl: 86400 });
        st.cap = id + ":" + st.n;
      } catch (e) {
        try {
          console.log("no pude guardar la captura: " + String(e && e.message || e));
        } catch (x) {
        }
      }
    }
    paso.steps = (paso.steps || []).filter((s) => s.n !== st.n).concat([st]).sort((a, c) => a.n - c.n);
    if (b.done)
      paso.status = String(b.status || "done");
    else if (paso.status !== "running")
      paso.status = "running";
    await ordenGuardarPaso(env, id, paso, paso.status);
    return json({ ok: true });
  }
  // ---- registro del token de la maquina ----
  // POST /a/registrar con x-visor-token y {id:"pc-..."} en el cuerpo. Alta en el primer uso,
  // una sola vez por maquina: guarda el hash del token que la maquina ya trae, sin que nadie
  // tenga que copiar un secreto a mano. Si ya hay fila, exige que el token coincida.
  if (p === "/a/registrar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const mqR = String(b.id || b.maquina || "").slice(0, 64);
    const tokR = String(req.headers.get("x-visor-token") || "");
    if (!mqR || !tokR)
      return json({ ok: false, error: "faltan datos" }, 400);
    const shaR = await sha256hex(tokR);
    try {
      await asegurar(env.BUZON);
      await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS maquina_token (maquina TEXT PRIMARY KEY, sha TEXT NOT NULL, creado INTEGER NOT NULL)").run();
      try {
        await env.BUZON.prepare("ALTER TABLE maquina_token ADD COLUMN confirmado INTEGER NOT NULL DEFAULT 0").run();
      } catch (e) {
      }
      const yaR = await env.BUZON.prepare("SELECT sha FROM maquina_token WHERE maquina=?1").bind(mqR).first();
      if (yaR) {
        if (String(yaR.sha) === shaR)
          return json({ ok: true, registrada: false, maquina: mqR, nota: "ya estaba con este mismo token" });
        return json({ ok: false, error: "token_distinto", maquina: mqR }, 401);
      }
      await env.BUZON.prepare("INSERT INTO maquina_token (maquina, sha, creado, confirmado) VALUES (?1, ?2, ?3, 1)").bind(mqR, shaR, Date.now()).run();
    } catch (e) {
      return json({ ok: false, error: "no pude registrar: " + String(e && e.message || e).slice(0, 140) }, 500);
    }
    try { await logAgregar(env, mqR, "token de máquina registrado: " + mqR, Date.now()); } catch (e) {}
    return json({ ok: true, registrada: true, maquina: mqR });
  }
  // ---- archivos que sube la maquina (carpeta Docu del usuario) ----
  // POST /a/archivo/<nombre> con el token de la maquina: guarda el cuerpo tal cual.
  if (p.startsWith("/a/archivo/") && req.method === "POST") {
    const mqA = await maquinaPorToken(req, env);
    if (!mqA)
      return json({ ok: false, error: "no autorizado" }, 401);
    if (!env.ARCHIVOS || typeof env.ARCHIVOS.guardar !== "function")
      return json({ ok: false, error: "sin_archivos", detalle: "esta copia del portal no guarda archivos en disco (modo Cloudflare)" }, 501);
    let nombre = "";
    try { nombre = nombreArchivoOk(decodeURIComponent(p.slice("/a/archivo/".length))); } catch (e) { nombre = ""; }
    if (!nombre)
      return json({ ok: false, error: "nombre no valido" }, 400);
    let guardados = 0;
    try {
      if (typeof env.ARCHIVOS.guardarFlujo === "function" && req.body) {
        // Por partes, directo a disco: un video de 200 MB no se carga en memoria.
        guardados = await env.ARCHIVOS.guardarFlujo(nombre, req.body);
      } else {
        const buf = await req.arrayBuffer();
        if (!buf || !buf.byteLength)
          return json({ ok: false, error: "archivo vacio" }, 400);
        if (buf.byteLength > TOPE_ARCHIVO)
          return json({ ok: false, error: "muy grande", tope: TOPE_ARCHIVO }, 413);
        guardados = await env.ARCHIVOS.guardar(nombre, buf);
      }
    } catch (e) {
      const msg = String(e && e.message || e).slice(0, 160);
      if (/muy grande/i.test(msg))
        return json({ ok: false, error: "muy grande", tope: TOPE_ARCHIVO }, 413);
      return json({ ok: false, error: "no pude guardar: " + msg }, 500);
    }
    if (!guardados)
      return json({ ok: false, error: "archivo vacio" }, 400);
    try { await logAgregar(env, mqA, "archivo recibido: " + nombre + " (" + guardados + " bytes)", Date.now()); } catch (e) {}
    return json({ ok: true, bytes: guardados, nombre });
  }
  // GET /a/archivos con el token: que hay guardado.
  if (p === "/a/archivos" && req.method === "GET") {
    const mqB = await maquinaPorToken(req, env);
    if (!mqB)
      return json({ error: "no autorizado" }, 401);
    if (!env.ARCHIVOS || typeof env.ARCHIVOS.lista !== "function")
      return json([], 200);
    let lista = [];
    try { lista = await env.ARCHIVOS.lista(); } catch (e) { lista = []; }
    return json(Array.isArray(lista) ? lista : []);
  }
  // GET /archivos/<nombre> con la sesion del panel: el usuario (o yo) los lee.
  if (p.startsWith("/archivos/") && req.method === "GET") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    if (!env.ARCHIVOS || typeof env.ARCHIVOS.leer !== "function")
      return json({ error: "sin_archivos", detalle: "esta copia del portal no guarda archivos en disco (modo Cloudflare)" }, 501);
    let nombre = "";
    try { nombre = nombreArchivoOk(decodeURIComponent(p.slice("/archivos/".length))); } catch (e) { nombre = ""; }
    if (!nombre)
      return json({ error: "nombre no valido" }, 400);
    let bytes = null;
    try { bytes = await env.ARCHIVOS.leer(nombre); } catch (e) { bytes = null; }
    if (!bytes)
      return new Response("sin archivo", { status: 404 });
    return new Response(bytes, { headers: { "content-type": tipoArchivo(nombre), "content-disposition": 'inline; filename="' + nombre.replace(/[^A-Za-z0-9._-]/g, "_") + '"', "cache-control": "no-store" } });
  }
  if (p.startsWith("/cap/")) {
    const bin = await kv.get("cap:" + p.slice(5), "arrayBuffer");
    if (!bin)
      return new Response("sin captura", { status: 404 });
    const u = new Uint8Array(bin);
    if (u.length > 3 && u[0] === 255 && u[1] === 216) {
      return new Response(bin, { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
    }
    try {
      const txt = new TextDecoder().decode(bin);
      const bytes = Uint8Array.from(atob(txt), (c) => c.charCodeAt(0));
      return new Response(bytes, { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
    } catch {
      return new Response("captura ilegible", { status: 500 });
    }
  }
  return null;
}
__name(rutasAgente, "rutasAgente");
var LIMITE_MB = 1;
var LIMITE = 900 * 1024;
var CLAVE_OK = /^[A-Za-z0-9._\/-]{1,512}$/;
function json2(obj, code = 200) {
  return new Response(JSON.stringify(obj), {
    status: code,
    headers: { "Content-Type": "application/json; charset=utf-8", "Cache-Control": "no-store" }
  });
}
__name(json2, "json2");
function iguales(a, b) {
  const x = String(a || ""), y = String(b || "");
  if (x.length !== y.length)
    return false;
  let d = 0;
  for (let i = 0; i < x.length; i++)
    d |= x.charCodeAt(i) ^ y.charCodeAt(i);
  return d === 0;
}
__name(iguales, "iguales");
async function sha256hex(t) {
  const b = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(t));
  return [...new Uint8Array(b)].map((x) => x.toString(16).padStart(2, "0")).join("");
}
__name(sha256hex, "sha256hex");
function claveValida(c) {
  return typeof c === "string" && CLAVE_OK.test(c) && !c.includes("..") && !c.startsWith("/");
}
__name(claveValida, "claveValida");
function aBytes(v) {
  if (v == null)
    return null;
  if (v instanceof ArrayBuffer)
    return new Uint8Array(v);
  if (ArrayBuffer.isView(v))
    return new Uint8Array(v.buffer, v.byteOffset, v.byteLength);
  if (Array.isArray(v))
    return new Uint8Array(v);
  if (typeof v === "string")
    return new TextEncoder().encode(v);
  return null;
}
__name(aBytes, "aBytes");
async function manejarBuzon(request, env) {
  const u = new URL(request.url);
  if (u.pathname !== "/buzon" && !u.pathname.startsWith("/buzon/"))
    return null;
  const db = env && env.BUZON;
  if (!db)
    return json2({ error: "Falta el binding D1 BUZON en el worker." }, 503);
  const esperado = String(env && (env.BUZON_SHA || env.PASS_SHA) || "").trim().toLowerCase();
  if (!esperado)
    return json2({ error: "El buz\xF3n no tiene clave configurada (BUZON_SHA)." }, 503);
  const cabecera = request.headers.get("Authorization") || "";
  const recibida = cabecera.startsWith("Bearer ") ? cabecera.slice(7).trim() : "";
  if (!recibida)
    return json2({ error: "No autorizado" }, 401);
  if (!iguales(await sha256hex(recibida), esperado))
    return json2({ error: "No autorizado" }, 401);
  const ruta = u.pathname.replace(/^\/buzon/, "") || "/";
  const clave = u.searchParams.get("clave") || "";
  const prefijo = u.searchParams.get("prefijo") || "";
  if (ruta === "/ping" && request.method === "GET") {
    const n = await db.prepare("SELECT COUNT(*) AS n FROM buzon").first();
    return json2({
      ok: true,
      servicio: "buzon",
      version: "1.0.0-d1",
      almacen: "d1",
      limite_mb: LIMITE_MB,
      objetos: n && n.n || 0
    });
  }
  if (ruta === "/lista" && request.method === "GET") {
    if (prefijo && !claveValida(prefijo.replace(/\/$/, "") + "/x"))
      return json2({ error: "Prefijo inv\xE1lido" }, 400);
    const r = await db.prepare(
      "SELECT clave, tamano, subido FROM buzon WHERE substr(clave, 1, length(?1)) = ?1 ORDER BY clave LIMIT 1000"
    ).bind(prefijo).all();
    const filas = r && r.results || [];
    return json2({ objetos: filas.map((f) => ({ clave: f.clave, tamano: f.tamano, subido: f.subido })), truncado: filas.length >= 1e3 });
  }
  if (ruta === "/objeto") {
    if (!claveValida(clave))
      return json2({ error: "Clave inv\xE1lida" }, 400);
    if (request.method === "GET") {
      const f = await db.prepare("SELECT datos, tamano FROM buzon WHERE clave = ?1").bind(clave).first();
      if (!f)
        return json2({ error: "No existe" }, 404);
      const bytes = aBytes(f.datos);
      if (!bytes)
        return json2({ error: "El objeto guardado no tiene datos legibles" }, 500);
      return new Response(bytes, {
        headers: {
          "Content-Type": "application/octet-stream",
          "Content-Length": String(bytes.byteLength),
          "Cache-Control": "no-store"
        }
      });
    }
    if (request.method === "PUT") {
      const declarado = Number(request.headers.get("Content-Length") || 0);
      if (declarado > LIMITE)
        return json2({ error: `El archivo pasa de ${LIMITE_MB} MB.` }, 413);
      const datos = new Uint8Array(await request.arrayBuffer());
      if (datos.byteLength > LIMITE)
        return json2({ error: `El archivo pasa de ${LIMITE_MB} MB.` }, 413);
      const subido = (/* @__PURE__ */ new Date()).toISOString();
      await db.prepare(
        "INSERT INTO buzon (clave, tamano, subido, datos) VALUES (?1, ?2, ?3, ?4) ON CONFLICT(clave) DO UPDATE SET tamano = excluded.tamano, subido = excluded.subido, datos = excluded.datos"
      ).bind(clave, datos.byteLength, subido, datos).run();
      return json2({ ok: true, clave, tamano: datos.byteLength, subido });
    }
    if (request.method === "DELETE") {
      await db.prepare("DELETE FROM buzon WHERE clave = ?1").bind(clave).run();
      return json2({ ok: true, borrado: clave });
    }
  }
  return json2({ error: "Ruta del buz\xF3n desconocida" }, 404);
}
__name(manejarBuzon, "manejarBuzon");
var COOKIE = "vses";
var K = /* @__PURE__ */ __name((env) => env.VISOR, "K");
function cookie(req) {
  const m = (req.headers.get("cookie") || "").match(new RegExp("(?:^|; )" + COOKIE + "=([^;]+)"));
  return m ? m[1] : null;
}
__name(cookie, "cookie");
async function sha(t) {
  const b = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(t));
  return [...new Uint8Array(b)].map((x) => x.toString(16).padStart(2, "0")).join("");
}
__name(sha, "sha");
async function auth(req, env) {
  const t = cookie(req);
  return t ? await sesionValida(env, t) : false;
}
__name(auth, "auth");
async function juntar(env, id) {
  return await ordenJuntar(env, id);
}
__name(juntar, "juntar");
var LIMITE2 = `<!doctype html><html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Visor - modo limitado</title>
<style>body{margin:0;background:#0b1220;color:#e8eef9;font-family:system-ui,Segoe UI,Roboto,sans-serif;display:flex;min-height:100vh;align-items:center;justify-content:center;padding:24px}
.caja{max-width:460px;background:#121a29;border:1px solid rgba(255,255,255,.12);border-radius:16px;padding:24px}
h1{font-size:20px;margin:0 0 10px}p{margin:0 0 10px;color:rgba(255,255,255,.7);line-height:1.5;font-size:15px}
b{color:#fff}</style></head><body><div class="caja">
<h1>El portal esta en modo limitado</h1>
<p>La base de datos donde guardo el estado agoto hoy su limite gratuito de lecturas. Hasta que se reinicie, el portal no puede leer nada: la pantalla no carga y las ordenes que mandes no llegan.</p>
<p>Se reinicia solo a las <b>18:00 hora de Mexico</b>. No se perdio nada: lo que ya estaba guardado sigue ahi y las ordenes de hoy no se borraron.</p>
<p>La maquina sigue encendida y el agente sigue trabajando: lo que se detuvo es el portal, no el.</p>
</div></body></html>`;
/* ==================== vista en vivo (agente 2.2.0) ==================== */
var __vivoEsquema = false;
// Si la base ya tiene las columnas del cursor real. Si el ALTER no pasa, todo sigue
// funcionando como antes en vez de romper la vista en vivo.
var __vivoCursor = false;
var __curLog = {};
var __ultimaPoda = 0;
// Freno de emergencia de la cuota. El worker no puede preguntarle a Cloudflare cuantas filas
// lleva escritas hoy, pero si puede contar las suyas: cada linea guardada, cada fila que borra
// la poda y cada latido escrito son filas. Se guarda en KV cada 300 para no gastar escrituras,
// y cuando pasa de 95,000 se aprieta todo lo de la vista en vivo sin desplegar nada.
var __filas = 0, __filasBase = null, __filasGuardado = 0, __filasLeido = 0, __filasDia = "";
function diaUTC() {
  return new Date().toISOString().slice(0, 10);
}
// La base se relee del KV cada minuto, no una sola vez por instancia. Si no, una instancia
// que arranco con la base vieja y nunca llego a las 300 filas se queda con la base vieja
// para siempre y el freno no se dispara nunca. Y si cambia el dia, se empieza de cero.
async function filasCargar(env, forzar) {
  const ahora = Date.now();
  const dia = diaUTC();
  if (__filasDia !== dia) {
    __filasDia = dia;
    __filasBase = null;
    __filas = 0;
    __filasGuardado = 0;
    __filasLeido = 0;
  }
  if (__filasBase !== null && !forzar && ahora - __filasLeido < 6e4)
    return;
  if (__filasBase === null)
    __filasBase = 0;
  try {
    if (env.VISOR) {
      const kv = Number((await env.VISOR.get("filas:" + dia)) || 0) || 0;
      // El total nunca baja: si lo contado aqui ya paso lo que dice el KV, se queda lo contado.
      const estimado = __filasBase + __filas;
      __filasBase = kv > estimado ? kv : estimado;
    }
  } catch (e) {
  }
  __filas = 0;
  __filasGuardado = __filasBase;
  __filasLeido = ahora;
}
async function filasSumar(env, cuantas) {
  const k = Number(cuantas) || 0;
  if (k <= 0)
    return;
  await filasCargar(env);
  __filas += k;
  if (__filas + __filasBase - __filasGuardado >= 300) {
    __filasGuardado = __filas + __filasBase;
    try {
      if (env.VISOR)
        await env.VISOR.put("filas:" + diaUTC(), String(__filasGuardado), { expirationTtl: 172800 });
    } catch (e) {
    }
  }
}
async function frenoPuesto(env) {
  await filasCargar(env);
  return (__filasBase + __filas) >= 95000;
}
var __ultCur = {};
var __ultMover = {};
async function asegurarVivo(db) {
  if (!db)
    throw new Error("falta el binding D1 BUZON");
  if (__vivoEsquema)
    return;
  await db.batch([
    db.prepare("CREATE TABLE IF NOT EXISTS vivo_sala (sala TEXT PRIMARY KEY, maquina TEXT NOT NULL, creada INTEGER NOT NULL, latido INTEGER NOT NULL, cerrada INTEGER NOT NULL DEFAULT 0, ver TEXT)"),
    db.prepare("CREATE INDEX IF NOT EXISTS vivo_sala_maquina ON vivo_sala (maquina, cerrada)"),
    db.prepare("CREATE TABLE IF NOT EXISTS vivo_cuadro (sala TEXT PRIMARY KEY, seq INTEGER NOT NULL, w INTEGER NOT NULL, h INTEGER NOT NULL, t INTEGER NOT NULL, jpg BLOB)"),
    db.prepare("CREATE TABLE IF NOT EXISTS vivo_evento (n INTEGER PRIMARY KEY, sala TEXT NOT NULL, t INTEGER NOT NULL, tipo TEXT NOT NULL, x REAL, y REAL, k TEXT, delta INTEGER, dx REAL, dy REAL)"),
    db.prepare("CREATE TABLE IF NOT EXISTS vivo_fin (sala TEXT PRIMARY KEY, maquina TEXT, t INTEGER, motivo TEXT, cuadros INTEGER, fps REAL, kb INTEGER, ancho INTEGER, calidad INTEGER)"),
    db.prepare("CREATE TABLE IF NOT EXISTS vivo_ajuste (maquina TEXT PRIMARY KEY, ancho INTEGER, calidad INTEGER, t INTEGER, nota TEXT)")
  ]);
  // El cursor real: la maquina puede mandar donde quedo su cursor y si ya lo dibujo
  // dentro del cuadro. Son columnas nuevas y se agregan sin tocar lo que ya hay.
  for (const col of ["cx", "cy", "cur_en"]) {
    try {
      await db.prepare("ALTER TABLE vivo_cuadro ADD COLUMN " + col + " INTEGER").run();
    } catch (e) {
    }
  }
  for (const col of ["dx", "dy", "aw", "ah", "mx", "my"]) {
    try {
      await db.prepare("ALTER TABLE vivo_evento ADD COLUMN " + col + " REAL").run();
    } catch (e) {
    }
  }
  try {
    const sc = await db.prepare("SELECT sql FROM sqlite_master WHERE type='table' AND name='vivo_cuadro'").first();
    __vivoCursor = /cur_en/i.test(String(sc && sc.sql || ""));
  } catch (e) {
    __vivoCursor = false;
  }
  try {
    const sq = await db.prepare("SELECT sql FROM sqlite_master WHERE type='table' AND name='vivo_evento'").first();
    const txt = String(sq && sq.sql || "");
    if (txt.toUpperCase().indexOf("AUTOINCREMENT") >= 0) {
      await db.batch([
        db.prepare("DROP TABLE IF EXISTS vivo_evento"),
        db.prepare("CREATE TABLE vivo_evento (n INTEGER PRIMARY KEY, sala TEXT NOT NULL, t INTEGER NOT NULL, tipo TEXT NOT NULL, x REAL, y REAL, k TEXT, delta INTEGER, dx REAL, dy REAL)")
      ]);
    }
  } catch (e) {
  }
  __vivoEsquema = true;
}

function vivoPeso(v) {
  const p = String(v || "").split(".").map((x) => parseInt(x, 10) || 0);
  return (p[0] || 0) * 1e4 + (p[1] || 0) * 100 + (p[2] || 0);
}

function vivoSoportado(v) {
  return vivoPeso(v) >= 20200;
}

function bytesDe(v) {
  if (v instanceof ArrayBuffer)
    return new Uint8Array(v);
  if (ArrayBuffer.isView(v))
    return new Uint8Array(v.buffer, v.byteOffset, v.byteLength);
  if (Array.isArray(v))
    return new Uint8Array(v);
  return new Uint8Array(0);
}

async function vivoLatido(env, sala) {
  const now = Date.now();
  const s = await env.BUZON.prepare("SELECT maquina, creada, latido, cerrada, ver FROM vivo_sala WHERE sala=?1").bind(sala).first();
  if (!s)
    return null;
  if (!s.cerrada && now - Number(s.latido || 0) > 20e3) {
    await env.BUZON.prepare("UPDATE vivo_sala SET latido=?2 WHERE sala=?1 AND latido<?3").bind(sala, now, now - 20e3).run();
    s.latido = now;
  }
  return s;
}

async function vivoAbiertas(env) {
  await asegurarVivo(env.BUZON);
  // El panel pide el estado cada 10 s y cada pantalla abierta lo repite; la vista en vivo
  // suma sus propias peticiones. La lista de salas abiertas se guarda 2 s para no leerla
  // varias veces por segundo sin que cambie nada.
  const c = globalThis.__vivoAbiertasCache;
  if (c && Date.now() - c.t < 2e3)
    return c.v;
  const r = await env.BUZON.prepare("SELECT s.sala, s.maquina, s.creada, s.latido, s.ver, (SELECT MAX(t) FROM vivo_cuadro c WHERE c.sala=s.sala) AS ultimo FROM vivo_sala s WHERE s.cerrada=0 AND s.latido > ?1").bind(Date.now() - 6e4).all();
  const v = r.results || [];
  globalThis.__vivoAbiertasCache = { t: Date.now(), v };
  return v;
}

// neurona.js — la neurona de visión del Visor. Módulo aparte: no toca el resto del worker.
// Rutas: GET /neurona (pantalla), /api/neurona (lista, agregar, editar, apagar), /api/neurona/probar.
// Enganche en /api/order: const plan = await planificarConNeurona(env, textoOrden);
// Generado desde src/ — no editar a mano.

const UI_NEURONA = "<!doctype html>\n<html lang=\"es\" data-tema=\"obscuro\">\n<head>\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width,initial-scale=1,viewport-fit=cover\">\n<title>Neurona de visión · Visor</title>\n<meta name=\"theme-color\" content=\"#070c15\">\n<meta name=\"apple-mobile-web-app-capable\" content=\"yes\">\n<meta name=\"apple-mobile-web-app-status-bar-style\" content=\"black-translucent\">\n<script>(function(){var t=(localStorage.getItem('visor-tema2')||'claro');document.documentElement.setAttribute('data-tema',t);var st=window.navigator.standalone===true||window.matchMedia('(display-mode: standalone)').matches;if(!st){document.documentElement.style.setProperty('--extra','24px')}})();</script>\n<style>\n:root{--bg:#070c15;--bg2:#0b1320;--card:rgba(20,30,46,.72);--card2:rgba(12,20,32,.6);--borde:rgba(255,255,255,.10);--borde2:rgba(255,255,255,.06);--txt:#eaf1fb;--txt2:#93a7c4;--txt3:#63788f;--pri:#3b78ff;--pri2:#1f5fe0;--ok:#3ddc84;--warn:#ffb454;--err:#ff6b6b;--extra:0px;--r:22px}\nhtml[data-tema=\"claro\"]{--bg:#eef2f8;--bg2:#e7edf6;--card:rgba(255,255,255,.82);--card2:rgba(255,255,255,.6);--borde:rgba(16,24,40,.10);--borde2:rgba(16,24,40,.06);--txt:#0d1726;--txt2:#5a6b82;--txt3:#8294ab;--pri:#1f5fe0;--pri2:#1849b8;--ok:#0f9d58;--warn:#b26a00;--err:#c0392b}\n*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}\nhtml,body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",Roboto,sans-serif}\nbody{min-height:100vh;background:\n radial-gradient(1100px 520px at 78% -12%,rgba(59,120,255,.20),transparent 62%),\n radial-gradient(800px 460px at -12% 108%,rgba(61,220,132,.10),transparent 60%),\n var(--bg)}\nhtml[data-tema=\"claro\"] body{background:\n radial-gradient(1100px 520px at 78% -12%,rgba(59,120,255,.16),transparent 62%),\n radial-gradient(800px 460px at -12% 108%,rgba(15,157,88,.08),transparent 60%),var(--bg)}\n.hoja{max-width:560px;margin:0 auto;padding:calc(env(safe-area-inset-top) + 12px) 14px calc(env(safe-area-inset-bottom) + var(--extra) + 150px)}\nheader{display:flex;align-items:center;justify-content:space-between;gap:10px;margin:0 0 14px}\n.marca{display:flex;align-items:center;gap:10px;min-width:0}\na.atras{width:34px;height:34px;border-radius:12px;display:flex;align-items:center;justify-content:center;background:var(--card);border:1px solid var(--borde);color:var(--txt);text-decoration:none;backdrop-filter:blur(20px);-webkit-backdrop-filter:blur(20px);font-size:17px;flex:0 0 auto}\n.logo{width:32px;height:32px;border-radius:10px;background:linear-gradient(160deg,#5b8cff,#1f5fe0);box-shadow:inset 0 1px 0 rgba(255,255,255,.35),0 6px 16px rgba(31,95,224,.35);display:flex;align-items:center;justify-content:center;flex:0 0 auto}\n.logo svg{width:18px;height:18px;stroke:#fff;fill:none;stroke-width:1.7;stroke-linecap:round;stroke-linejoin:round}\nh1{font-size:16px;margin:0;letter-spacing:.2px;white-space:nowrap}\n.sub{font-size:11px;color:var(--txt2);margin-top:1px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}\n.tema{background:var(--card);border:1px solid var(--borde);color:var(--txt);width:36px;height:36px;border-radius:12px;font-size:15px;backdrop-filter:blur(20px);-webkit-backdrop-filter:blur(20px);flex:0 0 auto}\n.busca{position:relative;margin-bottom:10px}\n.busca input{width:100%;background:var(--card);border:1px solid var(--borde);border-radius:16px;color:var(--txt);padding:13px 14px 13px 40px;font-size:15px;font-family:inherit;backdrop-filter:blur(24px);-webkit-backdrop-filter:blur(24px)}\n.busca input::placeholder{color:var(--txt3)}\n.busca svg{position:absolute;left:14px;top:50%;transform:translateY(-50%);width:17px;height:17px;stroke:var(--txt3);fill:none;stroke-width:2;stroke-linecap:round}\n.chips{display:flex;gap:6px;overflow-x:auto;padding:2px 0 10px;scrollbar-width:none}\n.chips::-webkit-scrollbar{display:none}\n.chip{font-size:12px;padding:7px 12px;border-radius:12px;background:var(--card2);border:1px solid var(--borde2);color:var(--txt2);font-family:inherit;white-space:nowrap;flex:0 0 auto}\n.chip.on{color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);border-color:transparent;box-shadow:inset 0 1px 0 rgba(255,255,255,.28),0 6px 16px rgba(31,95,224,.32)}\n.cifras{display:flex;gap:8px;margin:0 0 14px}\n.cifra{flex:1;background:var(--card);border:1px solid var(--borde);border-radius:16px;padding:10px 12px;backdrop-filter:blur(24px) saturate(160%);-webkit-backdrop-filter:blur(24px) saturate(160%)}\n.cifra b{display:block;font-size:19px;letter-spacing:-.3px}\n.cifra span{font-size:10px;color:var(--txt2);text-transform:uppercase;letter-spacing:.5px}\n.sec{display:flex;align-items:baseline;justify-content:space-between;margin:16px 4px 8px}\n.sec h2{font-size:11px;letter-spacing:.8px;text-transform:uppercase;color:var(--txt3);margin:0;font-weight:600}\n.sec .pista{font-size:11px;color:var(--txt3)}\n.saber{background:var(--card);border:1px solid var(--borde);border-radius:18px;padding:13px 14px;margin-bottom:9px;backdrop-filter:blur(24px) saturate(160%);-webkit-backdrop-filter:blur(24px) saturate(160%);box-shadow:0 8px 22px rgba(0,0,0,.18),inset 0 1px 0 rgba(255,255,255,.06)}\nhtml[data-tema=\"claro\"] .saber{box-shadow:0 8px 20px rgba(16,24,40,.08),inset 0 1px 0 rgba(255,255,255,.7)}\n.saber-cab{display:flex;align-items:center;gap:7px;margin-bottom:5px}\n.tipo{font-size:9px;letter-spacing:.7px;text-transform:uppercase;padding:3px 7px;border-radius:7px;background:var(--card2);border:1px solid var(--borde2);color:var(--txt2)}\n.tipo.receta{color:#9ec1ff;border-color:rgba(91,140,255,.32);background:rgba(91,140,255,.12)}\n.tipo.error{color:#ffb3b3;border-color:rgba(255,107,107,.3);background:rgba(255,107,107,.10)}\n.tipo.regla{color:#ffd79a;border-color:rgba(255,180,84,.3);background:rgba(255,180,84,.10)}\n.tipo.preferencia{color:#a9ecc6;border-color:rgba(61,220,132,.28);background:rgba(61,220,132,.10)}\n.prob{font-size:9px;padding:3px 7px;border-radius:7px;margin-left:auto;color:var(--warn);border:1px solid rgba(255,180,84,.3);background:rgba(255,180,84,.08);white-space:nowrap}\n.prob.ok{color:var(--ok);border-color:rgba(61,220,132,.28);background:rgba(61,220,132,.08)}\n.saber b{font-size:14px;font-weight:600;display:block;line-height:1.32}\n.saber p{margin:5px 0 0;font-size:12.5px;color:var(--txt2);line-height:1.5;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}\n.saber.abierto p{-webkit-line-clamp:unset;overflow:visible}\n.pie-saber{display:flex;align-items:center;gap:8px;margin-top:8px;flex-wrap:wrap}\n.usadas{display:flex;flex-wrap:wrap;gap:6px;margin-top:6px}\n.tag{font-size:10px;color:var(--txt3);background:var(--card2);border:1px solid var(--borde2);padding:2px 7px;border-radius:6px}\n.fuente{font-size:10px;color:var(--txt3);margin-left:auto}\n.decision{display:flex;gap:9px;align-items:flex-start;padding:9px 0;border-bottom:1px solid var(--borde2);font-size:12px;color:var(--txt2)}\n.decision:last-child{border-bottom:0}\n.decision .flecha{color:var(--pri);flex:0 0 auto}\n.decision b{color:var(--txt);font-weight:600}\n.vacio{font-size:13px;color:var(--txt2);line-height:1.5;padding:6px 4px}\nhtml[data-tema=\"claro\"] .tipo{color:#5a6b82}\nhtml[data-tema=\"claro\"] .tipo.receta{color:#1f4fb8}\nhtml[data-tema=\"claro\"] .tipo.error{color:#b03325}\nhtml[data-tema=\"claro\"] .tipo.regla{color:#8a5a00}\nhtml[data-tema=\"claro\"] .tipo.preferencia{color:#0b6b41}\nhtml[data-tema=\"claro\"] .prob{color:#8a5a00}\nhtml[data-tema=\"claro\"] .prob.ok{color:#0b6b41}\nhtml[data-tema=\"claro\"] .aviso{color:#8a5a00}\nhtml[data-tema=\"claro\"] .caja.bien{background:rgba(15,157,88,.07)}\nhtml[data-tema=\"claro\"] .caja.mal{background:rgba(192,57,43,.05)}\n.barra{position:fixed;left:12px;right:12px;bottom:calc(env(safe-area-inset-bottom) + var(--extra) + 10px);display:flex;gap:6px;padding:7px;border-radius:26px;background:rgba(18,27,44,.55);backdrop-filter:blur(30px) saturate(190%);-webkit-backdrop-filter:blur(30px) saturate(190%);border:1px solid rgba(255,255,255,.14);box-shadow:0 16px 40px rgba(0,0,0,.42),inset 0 1px 0 rgba(255,255,255,.14);z-index:20;max-width:536px;margin:0 auto}\nhtml[data-tema=\"claro\"] .barra{background:rgba(255,255,255,.62);border-color:rgba(16,24,40,.10);box-shadow:0 16px 34px rgba(16,24,40,.16),inset 0 1px 0 rgba(255,255,255,.8)}\n.acc{flex:1;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:3px;background:transparent;border:0;color:var(--txt2);font-size:10px;font-weight:600;padding:9px 4px;border-radius:20px;font-family:inherit}\n.acc svg{width:22px;height:22px;stroke:currentColor;fill:none;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round}\n.acc.act{flex:1.4;background:linear-gradient(180deg,#4d86ff,#1f5fe0);color:#fff;box-shadow:inset 0 1px 0 rgba(255,255,255,.3),0 8px 20px rgba(31,95,224,.42)}\n.velo{position:fixed;inset:0;background:rgba(4,8,14,.55);backdrop-filter:blur(6px);-webkit-backdrop-filter:blur(6px);opacity:0;pointer-events:none;transition:opacity .2s ease;z-index:30}\n.velo.on{opacity:1;pointer-events:auto}\n.hoja-modal{position:fixed;left:0;right:0;bottom:0;max-height:92vh;overflow-y:auto;background:var(--bg2);border-top-left-radius:26px;border-top-right-radius:26px;border:1px solid var(--borde);border-bottom:0;padding:10px 16px calc(env(safe-area-inset-bottom) + 18px);transform:translateY(102%);transition:transform .26s cubic-bezier(.2,.8,.2,1);z-index:31;max-width:560px;margin:0 auto;box-shadow:0 -18px 50px rgba(0,0,0,.5)}\n.hoja-modal.on{transform:translateY(0)}\n.agarre{width:38px;height:4px;border-radius:3px;background:var(--borde);margin:6px auto 12px}\n.hoja-modal h3{margin:0 0 4px;font-size:16px}\n.hoja-modal .explica{margin:0 0 14px;font-size:12px;color:var(--txt2);line-height:1.45}\nlabel.et{display:block;font-size:10px;letter-spacing:.6px;color:var(--txt3);text-transform:uppercase;margin:12px 0 6px}\ninput.campo,textarea.campo,select.campo{width:100%;background:var(--card2);border:1px solid var(--borde2);border-radius:13px;color:var(--txt);padding:12px;font-size:14.5px;font-family:inherit;line-height:1.4}\ntextarea.campo{min-height:96px;resize:vertical}\nselect.campo{appearance:none;background-image:linear-gradient(45deg,transparent 50%,var(--txt2) 50%),linear-gradient(135deg,var(--txt2) 50%,transparent 50%);background-position:calc(100% - 18px) 52%,calc(100% - 13px) 52%;background-size:5px 5px,5px 5px;background-repeat:no-repeat}\n.dos{display:flex;gap:10px}\n.dos>div{flex:1}\n.boton{width:100%;border:0;border-radius:15px;font-size:15px;font-weight:600;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);padding:15px;font-family:inherit;margin-top:14px;box-shadow:inset 0 1px 0 rgba(255,255,255,.25),0 8px 20px rgba(31,95,224,.3)}\n.boton.sec{background:var(--card2);color:var(--txt);border:1px solid var(--borde);box-shadow:none}\n.boton:disabled{opacity:.5}\n.res{margin-top:14px;border-top:1px solid var(--borde2);padding-top:12px}\n.res h4{margin:0 0 6px;font-size:11px;letter-spacing:.7px;text-transform:uppercase;color:var(--txt3)}\n.res .linea{font-size:12.5px;color:var(--txt2);line-height:1.5;margin:3px 0}\n.res .linea b{color:var(--txt)}\n.pasos{list-style:none;margin:6px 0 0;padding:0}\n.pasos li{font-size:12px;color:var(--txt2);padding:4px 0;display:flex;gap:8px;border-bottom:1px solid var(--borde2)}\n.pasos li:last-child{border-bottom:0}\n.pasos .n{color:var(--txt3);min-width:14px}\n.caja{border-radius:14px;padding:11px 12px;margin-top:8px;border:1px solid var(--borde)}\n.caja.bien{background:rgba(61,220,132,.07);border-color:rgba(61,220,132,.25)}\n.caja.mal{background:rgba(255,107,107,.06);border-color:rgba(255,107,107,.22)}\n.caja .quien{font-size:10px;letter-spacing:.6px;text-transform:uppercase;color:var(--txt3);margin-bottom:5px}\n.aviso{font-size:12px;color:var(--warn);line-height:1.45;margin-top:6px}\n.tostada{position:fixed;left:50%;transform:translate(-50%,20px);bottom:calc(env(safe-area-inset-bottom) + var(--extra) + 96px);background:rgba(20,30,46,.95);border:1px solid var(--borde);color:var(--txt);font-size:13px;padding:11px 16px;border-radius:14px;opacity:0;transition:all .2s ease;z-index:40;pointer-events:none;box-shadow:0 12px 30px rgba(0,0,0,.4)}\n.tostada.on{opacity:1;transform:translate(-50%,0)}\n</style>\n</head>\n<body>\n<div class=\"hoja\">\n  <header>\n    <a class=\"atras\" href=\"/\" aria-label=\"Volver al portal\">‹</a>\n    <div class=\"marca\">\n      <div class=\"logo\"><svg viewBox=\"0 0 24 24\"><circle cx=\"12\" cy=\"12\" r=\"2.2\"/><circle cx=\"5\" cy=\"6.5\" r=\"1.6\"/><circle cx=\"19\" cy=\"6.5\" r=\"1.6\"/><circle cx=\"5\" cy=\"17.5\" r=\"1.6\"/><circle cx=\"19\" cy=\"17.5\" r=\"1.6\"/><path d=\"M10.4 10.6 6.2 7.7M13.6 10.6l4.2-2.9M10.4 13.4l-4.2 2.9M13.6 13.4l4.2 2.9\"/></svg></div>\n      <div style=\"min-width:0\"><h1>Neurona de visión</h1><div class=\"sub\" id=\"sub\">cargando…</div></div>\n    </div>\n    <button class=\"tema\" id=\"btnTema\" aria-label=\"Cambiar tema\">☾</button>\n  </header>\n\n  <div class=\"busca\">\n    <svg viewBox=\"0 0 24 24\"><circle cx=\"11\" cy=\"11\" r=\"7\"/><path d=\"m20 20-3.6-3.6\"/></svg>\n    <input id=\"q\" type=\"search\" placeholder=\"Buscar en lo que ya sabe\" autocomplete=\"off\">\n  </div>\n\n  <div class=\"chips\" id=\"chips\"></div>\n\n  <div class=\"cifras\">\n    <div class=\"cifra\"><b id=\"cTotal\">—</b><span>saberes</span></div>\n    <div class=\"cifra\"><b id=\"cRecetas\">—</b><span>recetas</span></div>\n    <div class=\"cifra\"><b id=\"cMias\">—</b><span>tuyos</span></div>\n  </div>\n\n  <div id=\"recientes\"></div>\n\n  <div class=\"sec\"><h2 id=\"tituloLista\">Todo lo que sabe</h2><span class=\"pista\" id=\"cuentaLista\"></span></div>\n  <div id=\"lista\"></div>\n</div>\n\n<div class=\"barra\">\n  <button class=\"acc\" id=\"btnProbar\" aria-label=\"Probar una orden\">\n    <svg viewBox=\"0 0 24 24\"><path d=\"M4 6h10M4 12h7M4 18h5\"/><path d=\"m15.5 15.5 3 3 4-5\"/></svg><span>Probar</span>\n  </button>\n  <button class=\"acc act\" id=\"btnNutrir\" aria-label=\"Nutrir la neurona\">\n    <svg viewBox=\"0 0 24 24\"><path d=\"M12 5v14M5 12h14\"/></svg><span>Nutrir</span>\n  </button>\n</div>\n\n<div class=\"velo\" id=\"velo\"></div>\n\n<div class=\"hoja-modal\" id=\"mProbar\">\n  <div class=\"agarre\"></div>\n  <h3>Probar una orden</h3>\n  <p class=\"explica\">Escribe una orden como se la mandarías. Se ve la decisión con la neurona y la que saldría sin ella.</p>\n  <textarea class=\"campo\" id=\"ordenPrueba\" placeholder=\"escribe una carta a Juan donde le digo que la reunión se movió al lunes\"></textarea>\n  <button class=\"boton\" id=\"btnVer\">Ver decisión</button>\n  <div id=\"resultado\"></div>\n</div>\n\n<div class=\"hoja-modal\" id=\"mNutrir\">\n  <div class=\"agarre\"></div>\n  <h3>Nutrir la neurona</h3>\n  <p class=\"explica\">Lo que agregues aquí lo consulta el agente antes de decidir. Si no cambia una decisión, no sirve de nada: escribe el cómo, no el tema.</p>\n  <label class=\"et\" for=\"nTitulo\">Qué debe saber</label>\n  <input class=\"campo\" id=\"nTitulo\" placeholder=\"En Word, el botón Guardar está en la esquina superior izquierda\">\n  <label class=\"et\" for=\"nCuerpo\">El cómo, con detalle</label>\n  <textarea class=\"campo\" id=\"nCuerpo\" placeholder=\"Paso a paso: qué se ve, qué se pulsa, qué pasa si falla.\"></textarea>\n  <label class=\"et\" for=\"nClaves\">Palabras que lo disparan (separadas por coma)</label>\n  <input class=\"campo\" id=\"nClaves\" placeholder=\"guardar, word, guardar como\">\n  <div class=\"dos\">\n    <div>\n      <label class=\"et\" for=\"nApp\">Programa al que aplica</label>\n      <input class=\"campo\" id=\"nApp\" placeholder=\"Word, Excel, Visor\">\n    </div>\n    <div>\n      <label class=\"et\" for=\"nReceta\">Id de receta del agente</label>\n      <input class=\"campo\" id=\"nReceta\" placeholder=\"word-guardar\">\n    </div>\n  </div>\n  <div class=\"dos\">\n    <div>\n      <label class=\"et\" for=\"nTipo\">Tipo</label>\n      <select class=\"campo\" id=\"nTipo\">\n        <option value=\"hecho\">Hecho</option>\n        <option value=\"app\">Programa</option>\n        <option value=\"receta\">Receta</option>\n        <option value=\"atajo\">Atajo</option>\n        <option value=\"windows\">Windows</option>\n        <option value=\"error\">Error y arreglo</option>\n        <option value=\"regla\">Regla</option>\n        <option value=\"preferencia\">Preferencia</option>\n      </select>\n    </div>\n    <div>\n      <label class=\"et\" for=\"nTema\">Tema</label>\n      <select class=\"campo\" id=\"nTema\">\n        <option value=\"general\">General</option>\n        <option value=\"windows\">Windows</option>\n        <option value=\"office\">Office</option>\n        <option value=\"word\">Word</option>\n        <option value=\"excel\">Excel</option>\n        <option value=\"navegador\">Navegador</option>\n        <option value=\"maquina\">Máquina</option>\n        <option value=\"garvi\">GARVI</option>\n        <option value=\"visor\">Visor</option>\n        <option value=\"error\">Errores</option><option value=\"cad\">CAD</option><option value=\"ofimatica\">Ofimatica</option><option value=\"erp\">ERP</option><option value=\"diseno\">Diseno</option>\n      </select>\n    </div>\n  </div>\n  <label class=\"et\" for=\"nFuente\">De dónde sale (opcional)</label>\n  <input class=\"campo\" id=\"nFuente\" placeholder=\"lo probé hoy en la PC / manual de Word\">\n  <button class=\"boton\" id=\"btnGuardar\">Guardar en la neurona</button>\n  <button class=\"boton sec\" id=\"btnCerrarNutrir\">Cerrar</button>\n</div>\n\n<div class=\"tostada\" id=\"tostada\"></div>\n\n<script>\nvar TODO=[],STATS={},TEMA_ACTUAL='todo';\nfunction $(i){return document.getElementById(i)}\nfunction esc(t){return String(t==null?'':t).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')}\nfunction pintarTema(){var t=document.documentElement.getAttribute('data-tema')||'obscuro';$('btnTema').textContent=(t==='obscuro')?'\\u263E':'\\u2600'}\n$('btnTema').onclick=function(){var t=(document.documentElement.getAttribute('data-tema')==='obscuro')?'claro':'obscuro';document.documentElement.setAttribute('data-tema',t);try{localStorage.setItem('visor-tema2',t)}catch(e){}pintarTema()};\npintarTema();\n\nvar ETIQUETA={preferencia:'preferencia',maquina:'máquina',windows:'windows',atajo:'atajo',receta:'receta',error:'error',regla:'regla',hecho:'hecho',word:'word',excel:'excel',navegador:'navegador',app:'app'};\nvar TEMAS=[['todo','Todo'],['windows','Windows'],['word','Word'],['excel','Excel'],['office','Office'],['navegador','Navegador'],['maquina','Su máquina'],['garvi','GARVI'],['visor','Visor'],['error','Errores'],['general','Su forma'],['cad','CAD'],['ofimatica','Ofimatica'],['erp','ERP'],['diseno','Diseno']];\n\nfunction chips(){\n  $('chips').innerHTML=TEMAS.map(function(t){\n    return '<button class=\"chip'+(TEMA_ACTUAL===t[0]?' on':'')+'\" data-tema=\"'+t[0]+'\">'+esc(t[1])+'</button>';\n  }).join('');\n  Array.prototype.forEach.call($('chips').children,function(b){b.onclick=function(){TEMA_ACTUAL=b.getAttribute('data-tema');chips();pintarLista()}});\n}\n\nfunction filtradas(){\n  var q=($('q').value||'').toLowerCase().trim();\n  return TODO.filter(function(e){\n    if(TEMA_ACTUAL!=='todo'&&e.tema!==TEMA_ACTUAL)return false;\n    if(!q)return true;\n    var todo=(e.titulo+' '+e.cuerpo+' '+(e.claves||[]).join(' ')).toLowerCase();\n    return todo.indexOf(q)>=0;\n  });\n}\n\nfunction pintarLista(){\n  var ls=filtradas();\n  $('cuentaLista').textContent=ls.length+' de '+TODO.length;\n  if(!ls.length){$('lista').innerHTML='<div class=\"vacio\">Nada con eso. Se puede agregar con Nutrir.</div>';return}\n  $('lista').innerHTML=ls.map(function(e,i){\n    var t=ETIQUETA[e.tipo]||e.tipo;\n    var cls=['receta','error','regla','preferencia'].indexOf(e.tipo)>=0?e.tipo:'';\n    return '<div class=\"saber\" data-i=\"'+i+'\">'+\n      '<div class=\"saber-cab\"><span class=\"tipo '+cls+'\">'+esc(t)+'</span>'+\n      (e.origen==='usuario'?'<span class=\"tipo\" style=\"color:#9ec1ff\">tuyo</span>':'')+\n      '<span class=\"prob'+(e.probado?' ok':'')+'\">'+(e.probado?'probado':'sin probar')+'</span></div>'+\n      '<b>'+esc(e.titulo)+'</b><p>'+esc(e.cuerpo)+'</p>'+\n      '<div class=\"pie-saber\">'+(e.claves||[]).slice(0,3).map(function(c){return '<span class=\"tag\">'+esc(c)+'</span>'}).join('')+\n      '<span class=\"fuente\">'+esc(e.fuente||'')+(e.usos?' · usado '+e.usos+'×':'')+'</span></div></div>';\n  }).join('');\n  Array.prototype.forEach.call($('lista').children,function(c){c.onclick=function(){c.classList.toggle('abierto')}});\n}\n\nfunction pintarRecientes(ds){\n  if(!ds||!ds.length){$('recientes').innerHTML='';return}\n  $('recientes').innerHTML='<div class=\"sec\"><h2>Así decidió últimamente</h2></div><div class=\"saber\">'+\n    ds.map(function(d){\n      var cuando=new Date(d.t);var h=cuando.getHours(),m=cuando.getMinutes();\n      return '<div class=\"decision\"><span class=\"flecha\">›</span><div><b>'+esc(d.orden)+'</b><br>'+\n        (d.detiene?'se detuvo y preguntó':'usó '+(d.app||'nada')+(d.receta?' + receta '+d.receta:''))+\n        ' · nivel '+d.nivel+' · '+(h<10?'0':'')+h+':'+(m<10?'0':'')+m+'</div></div>';\n    }).join('')+'</div>';\n}\n\nasync function cargar(){\n  try{\n    var r=await fetch('/api/neurona',{cache:'no-store'});\n    if(r.status===401){location.href='/';return}\n    var d=await r.json();\n    TODO=d.entradas||[];STATS=d.stats||{};\n    $('cTotal').textContent=STATS.total||TODO.length;\n    $('cRecetas').textContent=STATS.recetas||0;\n    $('cMias').textContent=STATS.delUsuario||0;\n    $('sub').textContent=TODO.length+' saberes · decide antes de actuar';\n    pintarLista();pintarRecientes(d.decisiones);\n  }catch(e){$('sub').textContent='sin conexión con el portal'}\n}\n\n$('q').addEventListener('input',pintarLista);\nchips();\n\nfunction abrir(modal){\n  $(modal).classList.add('on');$('velo').classList.add('on');\n}\nfunction cerrar(){\n  $('mProbar').classList.remove('on');$('mNutrir').classList.remove('on');$('velo').classList.remove('on');\n}\n$('velo').onclick=cerrar;\n$('btnProbar').onclick=function(){abrir('mProbar')};\n$('btnNutrir').onclick=function(){abrir('mNutrir')};\n$('btnCerrarNutrir').onclick=cerrar;\n\nfunction tostada(t){$('tostada').textContent=t;$('tostada').classList.add('on');setTimeout(function(){$('tostada').classList.remove('on')},2400)}\n\n$('btnVer').onclick=async function(){\n  var orden=$('ordenPrueba').value.trim();\n  if(!orden){tostada('Escribe una orden');return}\n  $('btnVer').disabled=true;$('resultado').innerHTML='<div class=\"res\"><div class=\"linea\">Consultando…</div></div>';\n  try{\n    var r=await fetch('/api/neurona/probar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({orden:orden})});\n    var d=await r.json();\n    if(!d.ok){$('resultado').innerHTML='<div class=\"res\"><div class=\"linea\">'+esc(d.error||'no se pudo')+'</div></div>';return}\n    var con=d.con,sin=d.sin;\n    function pasos(ps){return ps&&ps.length?'<ul class=\"pasos\">'+ps.map(function(p,i){\n      var t=p.tipo==='receta'?('receta '+p.id+(p.texto?' · «'+p.texto+'»':'')):\n            p.tipo==='abrir'?('abrir '+p.app):\n            p.tipo==='teclas'?('teclas '+p.teclas):\n            p.tipo==='uia_escribir'?('escribir «'+p.texto+'»'):\n            p.tipo==='uia_pulsar'?('pulsar '+p.nombre):\n            p.tipo==='esperar'?('esperar '+p.ms+' ms'):p.tipo;\n      return '<li><span class=\"n\">'+(i+1)+'</span><span>'+esc(t)+'</span></li>'}).join('')+'</ul>':'<div class=\"linea\">sin pasos</div>'}\n    var usadas=(con.consultadas||[]).slice(0,4).map(function(c){return '<span class=\"tag\">'+esc(c.titulo)+'</span>'}).join(' ');\n    $('resultado').innerHTML='<div class=\"res\">'+\n      '<h4>Con la neurona</h4>'+\n      '<div class=\"caja bien\"><div class=\"quien\">decisión</div>'+\n      '<div class=\"linea\"><b>'+(con.detiene?'se detiene y pregunta':(con.app||'sin app'))+'</b>'+(con.receta?' · receta '+esc(con.receta):'')+' · nivel '+con.nivel+' · confianza '+esc(con.confianza)+'</div>'+\n      (con.pregunta?'<div class=\"linea\">Pregunta: «'+esc(con.pregunta)+'»</div>':'')+\n      pasos(con.pasos)+\n      (con.avisos||[]).map(function(a){return '<div class=\"aviso\">'+esc(a)+'</div>'}).join('')+\n      (usadas?'<div class=\"linea\" style=\"margin-top:8px\">Consultó:</div><div class=\"usadas\">'+usadas+'</div>':'')+\n      '</div>'+\n      '<h4 style=\"margin-top:14px\">Sin la neurona</h4>'+\n      '<div class=\"caja mal\"><div class=\"quien\">lo que hace hoy</div>'+\n      '<div class=\"linea\"><b>'+(sin.detiene?'se detiene':(sin.app||'sin app'))+'</b> · nivel '+sin.nivel+'</div>'+\n      pasos(sin.pasos)+\n      (sin.avisos||[]).map(function(a){return '<div class=\"aviso\">'+esc(a)+'</div>'}).join('')+\n      '</div>'+\n      '<div class=\"linea\" style=\"margin-top:10px\">'+(d.iguales?'Las dos decisiones salen iguales: esta orden no necesita la biblioteca.':'La decisión cambia.')+'</div>'+\n      '</div>';\n  }catch(e){$('resultado').innerHTML='<div class=\"res\"><div class=\"linea\">sin conexión con el portal</div></div>'}\n  $('btnVer').disabled=false;\n};\n\n$('btnGuardar').onclick=async function(){\n  var datos={titulo:$('nTitulo').value,cuerpo:$('nCuerpo').value,claves:$('nClaves').value,tipo:$('nTipo').value,tema:$('nTema').value,fuente:$('nFuente').value,app:$('nApp').value,receta:$('nReceta').value};\n  if(datos.titulo.trim().length<3){tostada('Falta qué debe saber');return}\n  if(datos.cuerpo.trim().length<5){tostada('Falta el cómo');return}\n  $('btnGuardar').disabled=true;\n  try{\n    var r=await fetch('/api/neurona',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(datos)});\n    var d=await r.json();\n    if(!d.ok){tostada(d.error||'no se pudo guardar');$('btnGuardar').disabled=false;return}\n    tostada(d.actualizado?'Actualizado en la neurona':'Guardado: ya lo consulta');\n    $('nTitulo').value='';$('nCuerpo').value='';$('nClaves').value='';$('nFuente').value='';$('nApp').value='';$('nReceta').value='';\n    cerrar();await cargar();\n  }catch(e){tostada('sin conexión con el portal')}\n  $('btnGuardar').disabled=false;\n};\n\ncargar();\n</script>\n</body>\n</html>\n";

// semilla.js — contenido inicial de la neurona de visión.
// Cada entrada es un saber que el agente consulta ANTES de decidir.
// probado: true solo si se comprobó en su máquina o en el proyecto.
// probado: false = documentado pero sin correr aquí; el agente lo anuncia así.

const SEMILLA = [

  // ───────────────────────── preferencias y forma de trabajo ─────────────────────────
  {
    id: 'p-idioma', tipo: 'preferencia', tema: 'general', prioridad: 9, probado: true,
    titulo: 'Todo en español',
    cuerpo: 'José Luis trabaja en español. La interfaz, los mensajes y los documentos van en español. Si una aplicación abre en inglés, busca el equivalente (File → Archivo) antes de dar un paso por perdido.',
    claves: ['idioma', 'espanol', 'ingles', 'traducir'],
    fuente: 'iMessage 2026-12-11 y siguientes'
  },
  {
    id: 'p-costo-cero', tipo: 'preferencia', tema: 'general', prioridad: 9, probado: true,
    titulo: 'Costo cero, siempre',
    cuerpo: 'Nada de servicios pagados ni tarjetas. Si falta algo, se construye o se usa la capa gratuita. Aplica a herramientas, hosting, APIs y modelos.',
    claves: ['costo', 'gratis', 'pagar', 'tarjeta', 'presupuesto', 'cuota'],
    fuente: 'dicho el 2026-10-29 y el 2026-11-03'
  },
  {
    id: 'p-sin-marca', tipo: 'preferencia', tema: 'general', prioridad: 7, probado: true,
    titulo: 'Lo que se publica para terceros va sin marca de Instinct',
    cuerpo: 'Sin el nombre ni el dominio de Instinct, en cuenta genérica y con enlace que abra sin iniciar sesión.',
    claves: ['publicar', 'compartir', 'liga', 'dominio', 'marca', 'branding'],
    fuente: 'tres encargos entre 2026-12-08 y 2026-12-12'
  },
  {
    id: 'p-terminado', tipo: 'preferencia', tema: 'general', prioridad: 7, probado: true,
    titulo: 'Entregas terminadas, no borradores',
    cuerpo: 'Lo que se entrega va listo para usarse. Si hace falta su visto bueno, se pide con la cosa ya hecha, no con un esqueleto.',
    claves: ['borrador', 'entrega', 'terminado', 'listo'],
    fuente: '2026-11-15'
  },
  {
    id: 'p-proceso', tipo: 'preferencia', tema: 'general', prioridad: 8, probado: true,
    titulo: 'Avisar el proceso, no solo el final',
    cuerpo: 'Quiere ver avances mientras se trabaja, cortos, y capturas o video amplio cuando hay algo que mirar. Los hitos importantes se empujan rápido.',
    claves: ['avances', 'proceso', 'reportar', 'captura', 'video'],
    fuente: '2026-10-29, 2026-11-22, 2026-12-10'
  },
  {
    id: 'p-no-pedir', tipo: 'preferencia', tema: 'general', prioridad: 8, probado: true,
    titulo: 'No pedirle lo que ya nos dio',
    cuerpo: 'Credenciales, rutas y datos ya están en la caja fuerte o en memoria. Se pregunta solo cuando de verdad hace falta su mano, en una línea y con el motivo.',
    claves: ['credenciales', 'pedir', 'contrasena', 'clave', 'acceso'],
    fuente: 'iMessage 2026-12-11'
  },
  {
    id: 'p-no-repetir', tipo: 'preferencia', tema: 'general', prioridad: 7, probado: true,
    titulo: 'No pedirle la misma captura dos veces',
    cuerpo: 'Si ya mandó una captura de un error, se trabaja con esa. Volver a pedirla es hacerle repetir trabajo.',
    claves: ['captura', 'error', 'repetir'],
    fuente: 'WhatsApp 2026-12-10'
  },
  {
    id: 'p-prioridad', tipo: 'preferencia', tema: 'general', prioridad: 7, probado: true,
    titulo: 'Cerrar lo prioritario antes de los extras',
    cuerpo: 'Cuando nombra pendientes concretos, se hacen esos y se cierran antes de agregar cosas que nadie pidió.',
    claves: ['prioridad', 'pendientes', 'extra'],
    fuente: '2026-11-15'
  },
  {
    id: 'p-datos-ejemplo', tipo: 'preferencia', tema: 'general', prioridad: 6, probado: true,
    titulo: 'En capturas y ejemplos, datos de ejemplo',
    cuerpo: 'Nada de nombres de clientes reales en pantalla. Se sustituyen por datos de ejemplo, no se difuminan.',
    claves: ['captura', 'cliente', 'datos', 'documento'],
    fuente: '2026-10-22'
  },
  {
    id: 'p-tema', tipo: 'preferencia', tema: 'general', prioridad: 5, probado: true,
    titulo: 'Su portal respeta la última elección de tema; la suya es obscura',
    cuerpo: 'El portal guarda el tema en el navegador. Si una captura sale en claro es porque el navegador donde se tomó está en claro, no porque él lo haya cambiado.',
    claves: ['tema', 'obscuro', 'claro', 'apariencia'],
    fuente: 'iMessage 2026-12-18'
  },

  // ───────────────────────── su máquina y su entorno ─────────────────────────
  {
    id: 'm-pc', tipo: 'maquina', tema: 'maquina', prioridad: 9, probado: true,
    titulo: 'Su máquina es DESKTOP-U4U1AEP',
    cuerpo: 'Windows 11, compilación 26200. Agente del Visor v2.1.19, id en base pc-19d57c902c. Es su PC real, no una máquina virtual.',
    claves: ['maquina', 'pc', 'escritorio', 'windows 11', 'desktop'],
    fuente: 'latido en D1, 2026-12-19 15:02 UTC'
  },
  {
    id: 'm-rdp', tipo: 'maquina', tema: 'maquina', prioridad: 9, probado: true,
    titulo: 'La entra desde el iPhone por Escritorio remoto',
    cuerpo: 'Su PC se controla por RDP desde el iPhone. Cuando se desconecta, la sesión puede quedar sin pantalla: la captura sale negra o no sube. Antes de pedir una captura, comprueba que la sesión tenga pantalla.',
    claves: ['rdp', 'escritorio remoto', 'iphone', 'sesion', 'remoto'],
    fuente: 'reporte del agente, 2026-12-18 13:41'
  },
  {
    id: 'm-office', tipo: 'maquina', tema: 'maquina', prioridad: 8, probado: true,
    titulo: 'Su PC sí tiene Word y Excel; el runner de compilación no',
    cuerpo: 'En DESKTOP-U4U1AEP están instalados. La máquina del flujo de compilación no los tiene, por eso ahí la receta de Word se detiene en el paso 1. Eso no es un fallo de la receta.',
    claves: ['word', 'excel', 'office', 'instalado', 'runner'],
    fuente: 'recetas.json, resultado del 2026-12-18 20:26'
  },
  {
    id: 'm-antivirus', tipo: 'maquina', tema: 'maquina', prioridad: 5, probado: true,
    titulo: 'Queda una exclusión temporal de antivirus',
    cuerpo: 'Se puso para que Defender no marcara el agente mientras era un .ps1. Ya es un ejecutable compilado, así que esa exclusión debe quitarse.',
    claves: ['defender', 'antivirus', 'exclusion', 'seguridad'],
    fuente: 'aviso del agente, 2026-12-18 13:22'
  },
  {
    id: 'm-cuota', tipo: 'maquina', tema: 'maquina', prioridad: 8, probado: true,
    titulo: 'La cuota de Cloudflare es el límite real',
    cuerpo: 'El latido va a D1 y se escribe poco; las capturas tienen 24 h de vida. No escribir estado en KV en cada sondeo: eso fue lo que tumbó el panel.',
    claves: ['cuota', 'cloudflare', 'kv', 'limite', 'panel'],
    fuente: 'incidente del 2026-12-18 por la noche'
  },
  {
    id: 'm-version', tipo: 'maquina', tema: 'maquina', prioridad: 4, probado: true,
    titulo: 'Versión mínima que trabaja: 2.1.8',
    cuerpo: 'Una máquina con versión vieja recibe la orden como nula y un aviso de actualizarNeurona. No es que esté rota.',
    claves: ['version', 'actualizarNeurona', 'vieja'],
    fuente: 'api2.js del proyecto'
  },

  // ───────────────────────── Windows, lo de todos los días ─────────────────────────
  {
    id: 'w-abrir', tipo: 'windows', tema: 'windows', prioridad: 9, probado: true,
    titulo: 'Abrir un programa: tecla Windows, escribir el nombre, Enter',
    cuerpo: 'Es más confiable que buscar el icono. Para Word: tecla Windows, escribir Word, Enter. Si ya está abierto, la tecla Windows y el nombre lo traen al frente.',
    claves: ['abrir', 'programa', 'aplicacion', 'app', 'lanza'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-run', tipo: 'windows', tema: 'windows', prioridad: 8, probado: true,
    titulo: 'Win+R abre Ejecutar',
    cuerpo: 'Sirve para notepad, calc, explorer, control, cmd, powershell y mstsc. También acepta rutas y URLs.',
    claves: ['ejecutar', 'win+r', 'cmd', 'powershell', 'explorer', 'mstsc'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-explorer', tipo: 'windows', tema: 'windows', prioridad: 8, probado: true,
    titulo: 'Carpetas: Win+E abre el Explorador y Ctrl+L escribe la ruta',
    cuerpo: 'Con Ctrl+L se escribe la ruta completa y Enter. Para una carpeta nueva, Ctrl+Shift+N. Para renombrar, F2.',
    claves: ['carpeta', 'explorador', 'archivos', 'ruta', 'renombrar'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-rutas', tipo: 'windows', tema: 'windows', prioridad: 8, probado: true,
    titulo: 'Las rutas de siempre',
    cuerpo: 'Documentos: %USERPROFILE%\\Documents. Descargas: %USERPROFILE%\\Downloads. Escritorio: %USERPROFILE%\\Desktop. Capturas: %USERPROFILE%\\Pictures\\Screenshots. Configuración: %APPDATA%. Temporales: %TEMP%.',
    claves: ['documentos', 'descargas', 'escritorio', 'ruta', 'carpeta', 'guardar'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-captura', tipo: 'windows', tema: 'windows', prioridad: 8, probado: true,
    titulo: 'Captura de pantalla: Win+Shift+S recorta, Win+PrtScr guarda el archivo',
    cuerpo: 'Win+Shift+S abre el recorte y copia al portapapeles. Win+PrtScr guarda el PNG en Imágenes\\Capturas de pantalla sin preguntar. Para la captura que sube el Visor no hace falta: el agente ya la toma solo.',
    claves: ['captura', 'screenshot', 'recorte', 'pantalla'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-taskmgr', tipo: 'windows', tema: 'windows', prioridad: 6, probado: true,
    titulo: 'Ctrl+Shift+Esc abre el Administrador de tareas',
    cuerpo: 'Sirve cuando un programa no responde. Cerrar un proceso con trabajo sin guardar es nivel 2: se pregunta.',
    claves: ['tarea', 'colgado', 'proceso', 'no responde'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-altf4', tipo: 'windows', tema: 'windows', prioridad: 9, probado: true,
    titulo: 'Alt+F4 cierra la ventana al frente, y eso es nivel 3',
    cuerpo: 'Nunca sobre trabajo abierto del usuario. Si la ventana estorba, se minimiza (Win+Abajo) o se mueve; no se cierra.',
    claves: ['cerrar', 'alt+f4', 'ventana', 'estorba'],
    fuente: 'docs/reglas-agente.md'
  },
  {
    id: 'w-guardar-como', tipo: 'windows', tema: 'windows', prioridad: 8, probado: true,
    titulo: 'El diálogo Guardar como',
    cuerpo: 'Escribe el nombre completo con extensión y Enter. Si no se ve la ruta, escribe la ruta completa en el campo del nombre. La carpeta por defecto suele ser Documentos.',
    claves: ['guardar', 'guardar como', 'nombre', 'archivo'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-avisos', tipo: 'windows', tema: 'windows', prioridad: 7, probado: true,
    titulo: 'Los avisos se cierran por su botón, no con Alt+F4',
    cuerpo: 'Cerrar, Ahora no, Más tarde, Aceptar. Cerrar un aviso que estorba es nivel 1. Cerrar una ventana con trabajo es nivel 3.',
    claves: ['aviso', 'novedad', 'publicidad', 'dialogo', 'tip'],
    fuente: 'docs/reglas-agente.md'
  },
  {
    id: 'w-ajustes', tipo: 'windows', tema: 'windows', prioridad: 5, probado: true,
    titulo: 'Win+I abre Ajustes',
    cuerpo: 'Ahí viven pantalla, sonido, aplicaciones instaladas, cuentas y privacidad. Tocar cuentas, contraseñas o privacidad es nivel 2.',
    claves: ['ajustes', 'configuracion', 'cuentas', 'privacidad'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-portapapeles', tipo: 'windows', tema: 'windows', prioridad: 8, probado: true,
    titulo: 'No confíes en pegar textos largos por RDP',
    cuerpo: 'Por Escritorio remoto el portapapeles trunca el texto largo (pasó en la sesión del hub de formateo). Para párrafos, teclear o escribir por interfaz; el portapapeles solo para datos cortos.',
    claves: ['pegar', 'portapapeles', 'copiar', 'texto largo'],
    fuente: 'probado en el hub del simulador, 2026-12-09'
  },
  {
    id: 'w-escala', tipo: 'windows', tema: 'windows', prioridad: 8, probado: false,
    titulo: 'Las coordenadas del clic son píxeles de la captura',
    cuerpo: 'Si la captura viene escalada respecto a la pantalla real, el clic cae corrido. Convierte del tamaño de la imagen al tamaño real antes de pulsar. Es la causa número uno de clics que no aciertan.',
    claves: ['clic', 'coordenadas', 'escala', 'dpi', 'pixel'],
    fuente: 'lección del proyecto, 2026-12-18'
  },
  {
    id: 'w-teclado', tipo: 'windows', tema: 'windows', prioridad: 6, probado: false,
    titulo: 'El teclado está en español: verifica antes de teclear un párrafo',
    cuerpo: 'Con distribución en español, las teclas de acentos y eñe dependen de la distribución activa. Teclea una letra de prueba y léela antes de escribir un texto largo.',
    claves: ['teclado', 'acentos', 'idioma', 'escribir'],
    fuente: 'lección del proyecto'
  },
  {
    id: 'w-espera', tipo: 'windows', tema: 'windows', prioridad: 7, probado: true,
    titulo: 'Word tarda hasta 25 segundos en abrir en su máquina',
    cuerpo: 'No concluyas que falló antes de eso. Abrir Word, Excel o el navegador en su PC es lento de verdad.',
    claves: ['esperar', 'lento', 'abrir', 'tarda'],
    fuente: 'recetas.json, tiempos medidos el 2026-12-18'
  },
  {
    id: 'w-frente', tipo: 'windows', tema: 'windows', prioridad: 7, probado: true,
    titulo: 'Si un clic no hace nada, la ventana no está al frente',
    cuerpo: 'Antes de repetir el clic, trae la ventana al frente y verifica que el control siga ahí. Un clic a ciegas sobre otra ventana puede pulsar algo del usuario.',
    claves: ['clic', 'no hace nada', 'frente', 'ventana'],
    fuente: 'lección del proyecto'
  },

  // ───────────────────────── Office en español: los atajos no son los de inglés ─────────────────────────
  {
    id: 'o-guardar', tipo: 'atajo', tema: 'office', prioridad: 10, probado: true,
    titulo: 'En Office en español, guardar es Ctrl+G',
    cuerpo: 'Ctrl+S en español es Subrayado: subraya el texto en vez de guardar. En Word y Excel en español: Ctrl+G guarda, Ctrl+A abre, F12 es Guardar como. Este es el error más caro del día.',
    claves: ['guardar', 'ctrl+s', 'ctrl+g', 'save', 'salvar'],
    fuente: 'recetas.json del proyecto (word-guardar, paso 2)'
  },
  {
    id: 'o-abrir', tipo: 'atajo', tema: 'office', prioridad: 9, probado: true,
    titulo: 'Abrir en Office en español es Ctrl+A',
    cuerpo: 'Ctrl+O es el atajo en inglés. En español, Ctrl+A abre el cuadro de Abrir. Ojo: dentro de Excel, Ctrl+A puede no ser lo que esperas; si dudas, usa el menú Archivo.',
    claves: ['abrir', 'ctrl+o', 'ctrl+a', 'archivo'],
    fuente: 'recetas.json del proyecto (word-abrir-archivo, paso 2)'
  },
  {
    id: 'o-subrayar', tipo: 'atajo', tema: 'office', prioridad: 8, probado: false,
    titulo: 'Ctrl+S subraya en Office en español',
    cuerpo: 'Es la razón por la que no se usa Ctrl+S para guardar. Si el texto aparece subrayado, se pulsó Ctrl+S y hay que deshacer con Ctrl+Z.',
    claves: ['ctrl+s', 'subrayar', 'subrayado'],
    fuente: 'distribución de Office en español'
  },
  {
    id: 'o-estilos', tipo: 'atajo', tema: 'office', prioridad: 5, probado: false,
    titulo: 'Negrita Ctrl+N, Cursiva Ctrl+K, Buscar Ctrl+B',
    cuerpo: 'En español cambian respecto al inglés (B, I, F). Si dudas, usa la cinta en vez del atajo.',
    claves: ['negrita', 'cursiva', 'buscar', 'formato'],
    fuente: 'distribución de Office en español'
  },
  {
    id: 'o-deshacer', tipo: 'atajo', tema: 'office', prioridad: 7, probado: true,
    titulo: 'Ctrl+Z deshace, Ctrl+Y rehace',
    cuerpo: 'Sirve igual en español y en inglés. Es la salida cuando un paso salió mal y todavía no se guardó.',
    claves: ['deshacer', 'rehacer', 'error', 'equivocacion'],
    fuente: 'manual de Office'
  },
  {
    id: 'o-f12', tipo: 'atajo', tema: 'office', prioridad: 7, probado: false,
    titulo: 'F12 abre Guardar como',
    cuerpo: 'Es el camino seguro para guardar con nombre cuando Ctrl+G no abre el diálogo (por ejemplo, si el documento ya tiene nombre y guarda encima).',
    claves: ['guardar como', 'f12', 'nombre'],
    fuente: 'manual de Office'
  },
  {
    id: 'o-imprimir', tipo: 'atajo', tema: 'office', prioridad: 4, probado: false,
    titulo: 'Ctrl+P imprime',
    cuerpo: 'Abre el panel de impresión. Elegir impresora y mandar a imprimir gasta papel: eso es nivel 2, se pregunta antes.',
    claves: ['imprimir', 'impresora', 'papel'],
    fuente: 'manual de Office'
  },
  {
    id: 'o-licencia', tipo: 'windows', tema: 'office', prioridad: 6, probado: true,
    titulo: 'El aviso de licencia o privacidad de Office se acepta',
    cuerpo: 'Es nivel 1: aparece al abrir Word la primera vez y estorba. Aceptar y seguir. Si pide cuenta o contraseña, se detiene: eso es nivel 2.',
    claves: ['licencia', 'privacidad', 'activar', 'aceptar'],
    fuente: 'docs/reglas-agente.md'
  },

  // ───────────────────────── Word ─────────────────────────
  {
    id: 'wd-galeria', tipo: 'word', tema: 'word', prioridad: 10, probado: true,
    titulo: 'La pantalla de inicio de Word no es un documento',
    cuerpo: 'La ventana se titula Documento5 - Word aunque solo sea la galería de plantillas. No des por abierto un documento hasta que la galería desaparezca y haya hoja con cursor.',
    claves: ['word', 'documento', 'galeria', 'plantilla', 'documento5'],
    fuente: 'recetas.json, causa del paso 3, 2026-12-18 19:15'
  },
  {
    id: 'wd-carta', tipo: 'word', tema: 'word', prioridad: 10, probado: true,
    titulo: 'Una carta u oficio va en Word, no en Notepad',
    cuerpo: 'Calibri 11 o Arial 12, márgenes normales, fecha, destinatario, cuerpo y firma. Si es para GARVI, membrete y pie GARVI TD - LP26.',
    claves: ['carta', 'oficio', 'documento', 'redactar', 'escribir'],
    fuente: 'su forma de trabajo; documentación GARVI'
  },
  {
    id: 'wd-nuevo', tipo: 'receta', tema: 'word', prioridad: 10, probado: false, receta: 'word-documento-nuevo', app: 'Word',
    titulo: 'Receta: documento nuevo en Word y escribir',
    cuerpo: 'Abrir Word, pulsar Documento en blanco, quedar en la hoja y escribir. Probada a medias: el paso 3 se conforma con la galería y el 4 verifica en la ventana equivocada. Se ejecuta avisando que está sin probar.',
    claves: ['documento nuevo', 'documento en blanco', 'documento de word', 'crear un documento', 'carta', 'oficio', 'escribir en word'],
    fuente: 'recetas.json id word-documento-nuevo'
  },
  {
    id: 'wd-guardar', tipo: 'receta', tema: 'word', prioridad: 10, probado: false, receta: 'word-guardar', app: 'Word',
    titulo: 'Receta: guardar el documento con nombre',
    cuerpo: 'Enfocar el documento, Ctrl+G (guardar en español), escribir el nombre en Guardar como y Enter.',
    claves: ['guardar el documento', 'guardar documento', 'guardar en word', 'guardar como'],
    fuente: 'recetas.json id word-guardar'
  },
  {
    id: 'wd-abrir', tipo: 'receta', tema: 'word', prioridad: 9, probado: false, receta: 'word-abrir-archivo', app: 'Word',
    titulo: 'Receta: abrir un archivo de Word que ya existe',
    cuerpo: 'Abrir Word, Ctrl+A (abrir en español), escribir la ruta en el cuadro Abrir y Enter.',
    claves: ['abrir un archivo de word', 'abrir el documento', 'documento existente', 'abrir oficio', 'abrir un oficio', 'abre el oficio', 'abre el documento'],
    fuente: 'recetas.json id word-abrir-archivo'
  },
  {
    id: 'wd-primera', tipo: 'receta', tema: 'word', prioridad: 8, probado: false, receta: 'word-primera-vez', app: 'Word',
    titulo: 'Receta: pasar la primera pantalla de Word',
    cuerpo: 'Abrir Word, aceptar licencia o privacidad si aparece y elegir Documento en blanco.',
    claves: ['primera vez word', 'aviso de licencia', 'pantalla de inicio de word'],
    fuente: 'recetas.json id word-primera-vez'
  },
  {
    id: 'wd-aviso-guardar', tipo: 'receta', tema: 'word', prioridad: 9, probado: false, receta: 'windows-guardar-cambios',
    titulo: 'Receta: responder al aviso de guardar cambios',
    cuerpo: 'Si aparece ¿Quieres guardar los cambios? y guardar ya se pidió, se pulsa Guardar. Es nivel 1.',
    claves: ['guardar los cambios', 'aviso de guardar', 'quieres guardar'],
    fuente: 'recetas.json id windows-guardar-cambios'
  },
  {
    id: 'wd-cerrar-aviso', tipo: 'receta', tema: 'windows', prioridad: 8, probado: false, receta: 'windows-cerrar-aviso',
    titulo: 'Receta: cerrar un aviso que estorba',
    cuerpo: 'Pulsar Cerrar; si no hay, Aceptar; si no, Ahora no o Más tarde. Nivel 1.',
    claves: ['cerrar el aviso', 'quitar el aviso', 'cerrar el dialogo', 'novedades'],
    fuente: 'recetas.json id windows-cerrar-aviso'
  },

  // ───────────────────────── Excel ─────────────────────────
  {
    id: 'ex-nuevo', tipo: 'receta', tema: 'excel', prioridad: 10, probado: false, receta: 'excel-libro-nuevo', app: 'Excel',
    titulo: 'Receta: libro nuevo en Excel y escribir en una celda',
    cuerpo: 'Abrir Excel, elegir Libro en blanco, quedar en la hoja con A1 activa y escribir.',
    claves: ['libro nuevo', 'libro en blanco', 'hoja de excel', 'crear un libro', 'tabla', 'hoja de calculo'],
    fuente: 'recetas.json id excel-libro-nuevo'
  },
  {
    id: 'ex-celda', tipo: 'excel', tema: 'excel', prioridad: 8, probado: true,
    titulo: 'Escribir en una celda: teclear y Enter o Tab',
    cuerpo: 'La celda activa recibe el texto. Enter baja, Tab pasa a la derecha. F2 edita sin borrar lo que ya había.',
    claves: ['celda', 'tabla', 'escribir', 'fila', 'columna'],
    fuente: 'manual de Excel'
  },
  {
    id: 'ex-navegar', tipo: 'excel', tema: 'excel', prioridad: 5, probado: false,
    titulo: 'Ctrl+Inicio y Ctrl+Fin llevan al principio y al final',
    cuerpo: 'Sirve para moverse en una hoja grande sin arrastrar. Ctrl+Av Pág cambia de hoja.',
    claves: ['moverse', 'hoja', 'final', 'principio'],
    fuente: 'manual de Excel'
  },
  {
    id: 'ex-guardar', tipo: 'excel', tema: 'excel', prioridad: 9, probado: false,
    titulo: 'En Excel en español, guardar también es Ctrl+G',
    cuerpo: 'Y F12 para Guardar como. Ctrl+S no guarda: en español es otro comando.',
    claves: ['guardar', 'excel', 'ctrl+g'],
    fuente: 'misma distribución que Word'
  },
  {
    id: 'ex-formato', tipo: 'excel', tema: 'excel', prioridad: 6, probado: false,
    titulo: 'Excel cambia el formato solo',
    cuerpo: 'Un número con guiones o barras puede convertirse en fecha. Para texto literal, empieza la celda con apóstrofo. Revisa la celda después de escribir.',
    claves: ['fecha', 'numero', 'formato', 'celda'],
    fuente: 'manual de Excel'
  },

  // ───────────────────────── navegador ─────────────────────────
  {
    id: 'n-abrir', tipo: 'app', tema: 'navegador', prioridad: 8, probado: true, app: 'Chrome',
    titulo: 'El navegador de su máquina: Chrome o Edge',
    cuerpo: 'Para cualquier cosa web. Si hay que elegir y no lo dijo, Chrome. Los dos abren por la tecla Windows y el nombre.',
    claves: ['navegador', 'chrome', 'edge', 'internet', 'pagina', 'web'],
    fuente: 'observación de su PC'
  },
  {
    id: 'n-dir', tipo: 'navegador', tema: 'navegador', prioridad: 8, probado: true,
    titulo: 'Ctrl+L escribe la dirección, Enter va',
    cuerpo: 'Es la forma limpia de llegar a una URL sin tocar marcadores ni pestañas del usuario.',
    claves: ['direccion', 'url', 'pagina', 'navegar'],
    fuente: 'manual del navegador'
  },
  {
    id: 'n-pestanas', tipo: 'navegador', tema: 'navegador', prioridad: 6, probado: true,
    titulo: 'Ctrl+T abre pestaña; Ctrl+W la cierra y es del usuario',
    cuerpo: 'Cerrar una pestaña con trabajo abierto es nivel 3. Para volver a abrir una cerrada, Ctrl+Shift+T.',
    claves: ['pestana', 'cerrar', 'abrir pestana'],
    fuente: 'docs/reglas-agente.md'
  },
  {
    id: 'n-descargas', tipo: 'navegador', tema: 'navegador', prioridad: 6, probado: true,
    titulo: 'Ctrl+J abre las descargas; caen en Downloads',
    cuerpo: 'Lo descargado aparece en %USERPROFILE%\\Downloads. Si el archivo no está ahí, revisa si el navegador pidió permiso.',
    claves: ['descarga', 'archivo', 'bajar'],
    fuente: 'manual del navegador'
  },
  {
    id: 'n-garvi', tipo: 'hecho', tema: 'garvi', prioridad: 7, probado: true,
    titulo: 'Sus sistemas viven en el navegador',
    cuerpo: 'Portal GARVI, GMAP y sociospro se abren en el navegador, casi siempre por el portal y con sesión ya iniciada. No abras la URL directa si el portal es el camino: el inicio de sesión depende de eso.',
    claves: ['garvi', 'gmap', 'portal', 'socios', 'sistema'],
    fuente: 'observación de su trabajo, 2026-10-22'
  },

  // ───────────────────────── GARVI y su trabajo ─────────────────────────
  {
    id: 'g-rol', tipo: 'hecho', tema: 'garvi', prioridad: 5, probado: true,
    titulo: 'Su puesto: Gerente de Transformación Digital en GARVI',
    cuerpo: 'En documentos y pies de página: Gerente de Transformación Digital - José Luis Paredes Camarena. El pie de los manuales es GARVI TD - LP26.',
    claves: ['garvi', 'puesto', 'documento', 'manual', 'pie'],
    fuente: 'preferencias de documentación, 2026-10-22'
  },
  {
    id: 'g-gmap', tipo: 'hecho', tema: 'garvi', prioridad: 5, probado: true,
    titulo: 'GMAP se pronuncia G map, y no se le llama territorial',
    cuerpo: 'En documentos y audio: G map, no letra por letra, y sin la palabra territorial.',
    claves: ['gmap', 'mapa', 'territorial'],
    fuente: 'corrección suya, 2026-10-23'
  },
  {
    id: 'g-infra', tipo: 'hecho', tema: 'garvi', prioridad: 5, probado: true,
    titulo: 'El servidor Green: Windows 11 con MariaDB, MySQL, PHP y Nginx',
    cuerpo: 'Ahí corren el portal y las herramientas internas, con 15 a 20 usuarios. Tiene GPU y modelos locales como respaldo.',
    claves: ['servidor', 'base de datos', 'mariadb', 'mysql', 'nginx', 'green'],
    fuente: 'su descripción, 2026-11-23'
  },
  {
    id: 'g-docs', tipo: 'hecho', tema: 'garvi', prioridad: 4, probado: true,
    titulo: 'Documentación: white paper, yellow paper y dos manuales',
    cuerpo: 'White paper descriptivo, yellow paper técnico desde el código, manual de usuario y manual de TI. Capturas tomadas por el agente, con datos de ejemplo.',
    claves: ['documentacion', 'manual', 'white paper', 'yellow paper'],
    fuente: 'preferencias de documentación'
  },
  {
    id: 'g-hana', tipo: 'hecho', tema: 'garvi', prioridad: 4, probado: true,
    titulo: 'Pisa: SAP HANA y respaldos',
    cuerpo: 'Trabaja respaldos de SAP HANA en la nube para Pisa. Las máquinas Windows de Pisa están en la cuenta corporativa, no en la suya.',
    claves: ['hana', 'sap', 'pisa', 'respaldo'],
    fuente: 'workstream de respaldo, 2026-12-09'
  },

  // ───────────────────────── el Visor mismo ─────────────────────────
  {
    id: 'v-pasos', tipo: 'regla', tema: 'visor', prioridad: 9, probado: true,
    titulo: 'Una orden con pasos se ejecuta; sin pasos, el agente improvisa',
    cuerpo: 'Si la orden trae pasos, el agente los corre uno por uno. Si no, mira la pantalla y resuelve por su cuenta, y ahí fue donde pidió Word y abrió Notepad. La neurona existe para que la orden baje con pasos.',
    claves: ['orden', 'pasos', 'plan', 'improvisa'],
    fuente: 'VisorAgente.cs, Plan(), 2026-12-18'
  },
  {
    id: 'v-niveles', tipo: 'regla', tema: 'visor', prioridad: 10, probado: true,
    titulo: 'Niveles 1, 2 y 3',
    cuerpo: 'Nivel 1 actúa solo: abrir y cerrar programas, navegar menús, escribir en un documento, guardar lo pedido, cerrar avisos. Nivel 2 se detiene y pregunta: borrar, enviar, instalar, cuentas, contraseñas, dinero, cerrar con cambios sin guardar. Nivel 3 es trabajo abierto del usuario: no se toca.',
    claves: ['nivel', 'permiso', 'confirmar', 'preguntar', 'borrar', 'enviar'],
    fuente: 'docs/reglas-agente.md'
  },
  {
    id: 'v-captura', tipo: 'hecho', tema: 'visor', prioridad: 5, probado: true,
    titulo: 'Las capturas se suben en JPEG y duran 24 horas',
    cuerpo: 'El agente sube cada paso con su imagen. Si la captura no aparece, casi siempre es la sesión sin pantalla, no la subida.',
    claves: ['captura', 'imagen', 'jpeg'],
    fuente: 'api2.js del proyecto'
  },
  {
    id: 'v-portal', tipo: 'hecho', tema: 'visor', prioridad: 5, probado: true,
    titulo: 'El portal es una app web instalable en el iPhone',
    cuerpo: 'Se abre en el teléfono, se puede agregar a la pantalla de inicio y tiene tema claro y obscuro que recuerda la última elección.',
    claves: ['portal', 'app', 'iphone', 'telefono'],
    fuente: 'requisitos suyos, 2026-12-18'
  },
  {
    id: 'v-log', tipo: 'hecho', tema: 'visor', prioridad: 4, probado: true,
    titulo: 'El registro va detrás de un botón discreto',
    cuerpo: 'El escritorio debe verse limpio, como si lo hubiera hecho el usuario final. El registro de acciones no se muestra a la vista.',
    claves: ['log', 'registro', 'discreto'],
    fuente: 'su requisito, 2026-12-18 13:33'
  },

  // ───────────────────────── errores conocidos y su arreglo ─────────────────────────
  {
    id: 'e-notepad', tipo: 'error', aplica: ['word'], tema: 'error', prioridad: 10, probado: true,
    titulo: 'Pidió Word y abrió Notepad',
    cuerpo: 'Pasó porque la orden no traía app: el planificador viejo solo veía escribir y mandaba teclear sobre la ventana al frente. Arreglo: si la orden habla de carta, oficio o documento, la app es Word y el paso es la receta de Word.',
    claves: ['notepad', 'word', 'otra app', 'equivocado'],
    fuente: 'su queja, 2026-12-18 14:42'
  },
  {
    id: 'e-galeria', tipo: 'error', aplica: ['word'], tema: 'error', prioridad: 9, probado: true,
    titulo: 'El paso de enfocar documento se conforma con la galería de Word',
    cuerpo: 'La ventana de la pantalla de inicio se llama Documento5 - Word y contiene la palabra Documento. Hay que exigir que no esté la galería y que la ventana esté al frente.',
    claves: ['documento', 'enfocar', 'fallo', 'galeria'],
    fuente: 'recetas.json, causa del paso 3'
  },
  {
    id: 'e-verificacion', tipo: 'error', aplica: ['word'], tema: 'error', prioridad: 8, probado: true,
    titulo: 'Teclear verificó en la ventana equivocada',
    cuerpo: 'Leyó el texto en la pantalla de inicio en vez de en la hoja. La verificación tiene que leer la ventana al frente y comprobar que hay hoja.',
    claves: ['teclear', 'verificacion', 'texto'],
    fuente: 'recetas.json, causa del paso 4'
  },
  {
    id: 'e-captura-negra', tipo: 'error', aplica: ['visor', 'maquina'], tema: 'error', prioridad: 9, probado: true,
    titulo: 'Captura negra o que no sube: la sesión no tiene pantalla',
    cuerpo: 'Con el Escritorio remoto desconectado, Windows deja la sesión sin pantalla. Arreglo inmediato: volver la sesión a consola o abrir el escritorio remoto un momento. Arreglo de fondo: el agente como servicio, pendiente.',
    claves: ['captura', 'negra', 'falla', 'sesion', 'desconectado', 'pantalla'],
    fuente: 'lo vio él mismo, 2026-12-18'
  },
  {
    id: 'e-clipboard', tipo: 'error', aplica: ['windows'], tema: 'error', prioridad: 7, probado: true,
    titulo: 'El portapapeles truncó el texto en la sesión del hub',
    cuerpo: 'Pegar un texto largo por RDP lo corta. Para textos largos, teclear por interfaz.',
    claves: ['portapapeles', 'pegar', 'truncado'],
    fuente: 'probado en el simulador, 2026-12-09'
  },
  {
    id: 'e-defender', tipo: 'error', aplica: ['visor'], tema: 'error', prioridad: 5, probado: true,
    titulo: 'Defender marcó el .ps1 del agente',
    cuerpo: 'Se resolvió compilándolo a ejecutable. La exclusión temporal que se puso entonces ya se puede quitar.',
    claves: ['defender', 'antivirus', 'marcó'],
    fuente: 'incidente, 2026-12-18'
  },
  {
    id: 'e-despliegue', tipo: 'error', aplica: ['visor'], tema: 'error', prioridad: 6, probado: true,
    titulo: 'El id del despliegue no es el del código que corre',
    cuerpo: 'Cada cambio de secreto crea una versión nueva. El id que corre es el último, no el del código. Por eso a1a9799e no era el que estaba sirviendo.',
    claves: ['despliegue', 'version', 'id', 'secreto'],
    fuente: 'aclaración del agente que desplegó, 2026-12-19'
  },
  {
    id: 'e-runner', tipo: 'error', aplica: ['word'], tema: 'error', prioridad: 6, probado: true,
    titulo: 'La receta de Word no se puede probar en el runner',
    cuerpo: 'La máquina de compilación no tiene Word instalado, así que la receta se detiene en el paso 1. Eso es correcto, no un verde falso. Se prueba en su PC con la sesión desbloqueada.',
    claves: ['runner', 'compilacion', 'prueba'],
    fuente: 'recetas.json, 2026-12-18 20:26'
  },
  {
    id: 'e-cuota', tipo: 'error', aplica: ['visor'], tema: 'error', prioridad: 7, probado: true,
    titulo: 'La cuota de KV tumbó el panel',
    cuerpo: 'El estado se escribía en cada sondeo. Ahora el latido va a D1 y el estado se escribe solo cuando cambia algo. Si el portal contesta modo limitado, es cuota, no caída.',
    claves: ['cuota', 'panel', '429', 'limitado'],
    fuente: 'incidente y arreglo, 2026-12-18/19'
  },
  {
    id: 'e-login', tipo: 'error', aplica: ['visor'], tema: 'error', prioridad: 3, probado: true,
    titulo: 'Con clave mala el login devuelve 401, y está bien',
    cuerpo: 'No es un fallo del portal. Si él no entra, la clave cambió o hay otra guardada; la vigente está en la caja fuerte.',
    claves: ['login', 'clave', '401', 'no entra'],
    fuente: 'verificación del despliegue, 2026-12-19'
  },

  // ───────────────────────── metarreglas de decisión ─────────────────────────
  {
    id: 'x-consultar', tipo: 'regla', tema: 'general', prioridad: 10, probado: true,
    titulo: 'Antes de elegir programa, consulta esta neurona',
    cuerpo: 'Carta, oficio, documento → Word. Tabla, números, cálculo → Excel. Página, sistema, portal → navegador. Si ninguna entrada aplica, dilo en vez de elegir a ciegas.',
    claves: ['programa', 'app', 'elegir', 'que usar'],
    fuente: 'regla del proyecto'
  },
  {
    id: 'x-sin-receta', tipo: 'regla', tema: 'general', prioridad: 9, probado: true,
    titulo: 'Sin receta no se improvisa',
    cuerpo: 'Si no hay receta para lo pedido, el agente lo dice y propone el camino, en vez de inventar pasos y presentarlos como hechos.',
    claves: ['receta', 'improvisar', 'no se'],
    fuente: 'VisorAgente.cs, Recetario'
  },
  {
    id: 'x-una-linea', tipo: 'regla', tema: 'general', prioridad: 8, probado: true,
    titulo: 'Lo del nivel 2 se pregunta en una línea',
    cuerpo: 'No con un menú ni con un párrafo. Una línea clara con lo que va a hacer y lo que necesita saber.',
    claves: ['preguntar', 'confirmar', 'nivel 2'],
    fuente: 'docs/reglas-agente.md'
  },
  {
    id: 'x-minimizar', tipo: 'regla', tema: 'general', prioridad: 8, probado: true,
    titulo: 'Si una ventana estorba, se minimiza; no se cierra',
    cuerpo: 'El trabajo abierto es del usuario. Minimizar o mover, nunca cerrar.',
    claves: ['estorba', 'minimizar', 'cerrar'],
    fuente: 'docs/reglas-agente.md'
  },

  // ───────────────────────── lo que falta para parecerse a un experto ─────────────────────────
  {
    id: 'w-instalar', tipo: 'windows', tema: 'windows', prioridad: 7, probado: true,
    titulo: 'Instalar o desinstalar es nivel 2',
    cuerpo: 'Aunque la orden lo pida, se pregunta antes: puede meter barras, cambiar asociaciones o pedir reinicio. Se dice qué se va a instalar y se espera el sí.',
    claves: ['instalar', 'desinstalar', 'programa nuevo', 'setup'],
    fuente: 'docs/reglas-agente.md'
  },
  {
    id: 'w-energia', tipo: 'windows', tema: 'windows', prioridad: 7, probado: false,
    titulo: 'Si la pantalla se apaga, la captura sale negra',
    cuerpo: 'La suspensión y el apagado de pantalla dejan la sesión sin imagen. Antes de una tarea larga conviene que la máquina no se duerma; si la captura sale negra, ese es el primer sospechoso después del RDP.',
    claves: ['pantalla negra', 'suspension', 'apagado', 'energia'],
    fuente: 'lección del proyecto'
  },
  {
    id: 'w-notificaciones', tipo: 'windows', tema: 'windows', prioridad: 5, probado: true,
    titulo: 'Win+N abre el centro de notificaciones y puede tapar la pantalla',
    cuerpo: 'Si un aviso del sistema estorba encima de la ventana, se cierra con Win+N o se pulsa fuera. No se toca Alt+F4 sobre la ventana de trabajo.',
    claves: ['notificacion', 'aviso del sistema', 'tapa', 'estorba'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-acomodar', tipo: 'windows', tema: 'windows', prioridad: 6, probado: true,
    titulo: 'Win+flechas acomoda la ventana sin cerrarla',
    cuerpo: 'Izquierda, derecha, maximizar, minimizar. Es la forma correcta cuando una ventana estorba: se mueve o se minimiza, nunca se cierra.',
    claves: ['acomodar', 'maximizar', 'minimizar', 'mover ventana'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-msct', tipo: 'windows', tema: 'windows', prioridad: 6, probado: true,
    titulo: 'Escritorio remoto: mstsc, y desconectar no es cerrar sesión',
    cuerpo: 'Desconectar deja la sesión viva pero puede dejarla sin pantalla. Cerrar sesión cierra todo lo abierto: eso es nivel 2 y destruye trabajo del usuario.',
    claves: ['escritorio remoto', 'mstsc', 'desconectar', 'cerrar sesion', 'rdp'],
    fuente: 'manual de Windows 11'
  },
  {
    id: 'w-escalado', tipo: 'windows', tema: 'windows', prioridad: 7, probado: false,
    titulo: 'El escalado de pantalla cambia el tamaño real de los píxeles',
    cuerpo: 'Con escalado a 125 % o 150 %, las coordenadas de la captura no coinciden con las del escritorio. Es la otra causa de clics que caen corridos, además del tamaño de la imagen.',
    claves: ['escalado', 'zoom', 'pixel', 'clic corrido', 'dpi'],
    fuente: 'lección del proyecto'
  },
  {
    id: 'o-pdf', tipo: 'atajo', tema: 'office', prioridad: 6, probado: false,
    titulo: 'De Office a PDF: Archivo, Exportar, Crear PDF',
    cuerpo: 'En Word y Excel, Archivo → Exportar → Crear PDF deja el archivo listo para mandar sin imprimir. No hace falta impresora.',
    claves: ['pdf', 'exportar', 'mandar documento'],
    fuente: 'manual de Office'
  },
  {
    id: 'o-ortografia', tipo: 'atajo', tema: 'office', prioridad: 4, probado: false,
    titulo: 'F7 revisa ortografía; las líneas rojas no bloquean',
    cuerpo: 'El subrayado rojo es aviso, no error. No hay que corregirlo para guardar. Si se pide revisar, F7 abre el panel y se decide palabra por palabra.',
    claves: ['ortografia', 'subrayado rojo', 'revisar'],
    fuente: 'manual de Word'
  },
  {
    id: 'wd-membrete', tipo: 'word', tema: 'word', prioridad: 6, probado: false,
    titulo: 'El membrete va en el encabezado, no escrito a mano',
    cuerpo: 'Para documentos de GARVI, el membrete y el pie se ponen en Insertar → Encabezado y pie de página, así se repiten en todas las hojas. El pie es GARVI TD - LP26.',
    claves: ['membrete', 'encabezado', 'pie de pagina', 'garvi'],
    fuente: 'preferencias de documentación'
  },
  {
    id: 'ex-suma', tipo: 'excel', tema: 'excel', prioridad: 6, probado: false,
    titulo: 'Una suma es =SUMA(A1:A10) y Enter',
    cuerpo: 'Se escribe en la celda donde va el resultado. Los dos puntos indican el rango. Si la columna crece, es mejor =SUMA(A:A) para toda la columna.',
    claves: ['suma', 'sumar', 'formula', 'total'],
    fuente: 'manual de Excel'
  },
  {
    id: 'ex-filtro', tipo: 'excel', tema: 'excel', prioridad: 5, probado: false,
    titulo: 'Autofiltro para revisar una tabla larga',
    cuerpo: 'Datos → Filtro pone flechas en los encabezados. Filtrar no borra nada: solo esconde filas. Quitar el filtro las devuelve todas.',
    claves: ['filtro', 'filtrar', 'tabla larga', 'ordenar'],
    fuente: 'manual de Excel'
  },
  {
    id: 'n-pdf', tipo: 'navegador', tema: 'navegador', prioridad: 5, probado: true,
    titulo: 'El navegador abre PDF; Ctrl+P guarda como PDF',
    cuerpo: 'Si un PDF se abre en el navegador, se lee ahí. Para guardarlo, Ctrl+P y elegir Guardar como PDF. No hace falta otro programa.',
    claves: ['pdf', 'imprimir', 'guardar pdf', 'navegador'],
    fuente: 'manual del navegador'
  },
  {
    id: 'n-sesion', tipo: 'navegador', tema: 'navegador', prioridad: 8, probado: true,
    titulo: 'Su Chrome tiene sesiones abiertas: no cerrar sesión ni borrar datos',
    cuerpo: 'En su navegador están abiertas las sesiones de GARVI, GMAP y sus cuentas. Cerrar sesión o borrar datos del sitio lo obliga a entrar de nuevo y es nivel 2.',
    claves: ['cerrar sesion', 'borrar datos', 'contrasena', 'cuenta', 'chrome'],
    fuente: 'su forma de trabajar'
  },
  {
    id: 'd-codigo', tipo: 'app', tema: 'windows', prioridad: 5, probado: true, app: 'Code',
    titulo: 'Su editor de código: VS Code y Google Antigravity',
    cuerpo: 'Ahí trabaja el código de GARVI y de sus proyectos. Para abrir una carpeta: Archivo → Abrir carpeta, o arrastrarla. No se toca el código del usuario sin que lo pida.',
    claves: ['visual studio', 'vs code', 'antigravity', 'programar', 'editor de codigo'],
    fuente: 'su forma de trabajar'
  },
  {
    id: 'g-drive', tipo: 'hecho', tema: 'garvi', prioridad: 4, probado: true,
    titulo: 'Su Drive de trabajo es el de la UDG y acepta hasta 25 MB',
    cuerpo: 'El Drive de GARVI está desconectado. El de la UDG es el que usa, y por la vía del agente solo sube archivos de hasta 25 MB; lo más grande se parte o se sube a mano.',
    claves: ['drive', 'google drive', 'subir archivo', 'udg'],
    fuente: 'reporte del agente, 2026-12-09'
  },
  {
    id: 'g-hubspot', tipo: 'hecho', tema: 'garvi', prioridad: 3, probado: true,
    titulo: 'HubSpot y Asana viven en el navegador',
    cuerpo: 'Los apartados con enlace de HubSpot y las tareas de Asana se abren en el navegador con su sesión. No se cierra esa pestaña.',
    claves: ['hubspot', 'asana', 'apartado', 'tarea'],
    fuente: 'observación de su trabajo'
  },
  {"id": "autocad-app-ventana", "tipo": "app", "tema": "cad", "titulo": "Zonas de la ventana de AutoCAD", "cuerpo": "Arriba a la izquierda está el botón de aplicación (A) con la Quick Access toolbar (Nuevo, Abrir, Guardar, Plot); debajo, el ribbon con las pestañas Home, Insert, Annotate, View, Manage y Output. El área de dibujo tiene las pestañas Model y Layout abajo, la línea de comandos queda al pie y la barra de estado muestra Grid, Snap, Ortho, OSNAP, Polar y la escala de anotación.", "claves": ["autocad", "ventana", "interfaz", "ribbon", "cinta de opciones", "barra de estado", "pestañas"], "prioridad": 6, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN1", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-app-linea-comandos", "tipo": "app", "tema": "cad", "titulo": "Todo se ejecuta desde la línea de comandos con alias", "cuerpo": "Casi todo se hace escribiendo el comando o su alias y Enter: L dibuja líneas, O desfasa, TR recorta. La línea muestra las opciones entre corchetes, por ejemplo Specify offset distance or [Through/Erase/Layer], y se elige escribiendo la letra de la opción. Al terminar, la línea vuelve al prompt Command: listo para el siguiente comando.", "claves": ["autocad", "línea de comandos", "comando", "alias", "prompt"], "prioridad": 9, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN4", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-repetir-comando", "tipo": "atajo", "tema": "cad", "titulo": "Enter o barra espaciadora repiten el último comando", "cuerpo": "Enter o la barra espaciadora repiten el comando anterior sin volver a escribirlo y también aceptan el valor por defecto de un prompt. Por eso, al dibujar, la barra espaciadora sirve para cerrar el comando anterior y empezar otro igual.", "claves": ["autocad", "repetir comando", "enter", "barra espaciadora"], "prioridad": 7, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN4", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-esc-cancelar", "tipo": "atajo", "tema": "cad", "titulo": "ESC cancela el comando activo", "cuerpo": "ESC abandona el comando en curso y regresa al prompt Command:; Ctrl+[ hace lo mismo. Si quedo una selección a medias o un comando encadenado, dos ESC seguidos limpian todo.", "claves": ["autocad", "cancelar", "escapar", "esc"], "prioridad": 8, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-f3-osnap", "tipo": "atajo", "tema": "cad", "titulo": "F3 enciende la referencia a objetos (OSNAP)", "cuerpo": "F3 prende y apaga OSNAP; con el encendido aparecen marcadores (cuadrado en extremo, triángulo en punto medio, círculo en centro) y el clic se pega exacto a ese punto. Los modos activos se eligen con clic derecho sobre el botón Object Snap de la barra de estado y Object Snap Settings.", "claves": ["autocad", "osnap", "referencia a objetos", "f3", "punto medio", "extremo"], "prioridad": 8, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN6", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-f8-orto", "tipo": "atajo", "tema": "cad", "titulo": "F8 activa el modo Orto y F10 el rastreo polar", "cuerpo": "F8 obliga a que las líneas salgan horizontales o verticales; mantener Shift invierte el modo mientras se dibuja. F10 enciende el rastreo polar para ángulos fijos (45, 30 o 60 grados según la configuración) y muestra la pista de alineación.", "claves": ["autocad", "orto", "f8", "polar", "f10", "ángulo"], "prioridad": 8, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN6", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-f12-entrada-dinamica", "tipo": "atajo", "tema": "cad", "titulo": "F12 enciende la entrada dinámica y cambia como se leen las coordenadas", "cuerpo": "Con la entrada dinámica encendida los prompts aparecen junto al cursor y lo que se teclea son coordenadas relativas por defecto. Con F12 apagado, el valor por defecto pasa a ser absoluto y lo relativo necesita la arroba (@).", "claves": ["autocad", "entrada dinámica", "f12", "coordenadas"], "prioridad": 6, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_LINE_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-coordenadas-relativas", "tipo": "hecho", "tema": "cad", "titulo": "Coordenada relativa con @ y absoluta con #", "cuerpo": "Con entrada dinámica encendida, teclear 4.0,6.75 en el segundo punto significa 4 unidades en X y 6.75 en Y desde el punto anterior; para una absoluta se antepone # (#4.0,6.75). Con la entrada dinámica apagada se invierte: la absoluta va sin signo y la relativa con @.", "claves": ["autocad", "coordenadas", "relativa", "absoluta", "arroba"], "prioridad": 6, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_LINE_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-ctrl-1-propiedades", "tipo": "atajo", "tema": "cad", "titulo": "Ctrl+1 abre la paleta Properties", "cuerpo": "Ctrl+1 muestra u oculta la paleta Properties, donde se ven y editan capa, color, tipo de línea, radio, área y demás propiedades del objeto seleccionado. Sin selección, la paleta muestra las propiedades generales del dibujo.", "claves": ["autocad", "propiedades", "ctrl+1", "paleta"], "prioridad": 8, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-ctrl-9-linea-comandos", "tipo": "atajo", "tema": "cad", "titulo": "Ctrl+9 muestra u oculta la línea de comandos", "cuerpo": "Ctrl+9 restaura la línea de comandos cuando se cerro por accidente. Es el primer recurso cuando la pantalla quedo sin el área donde se escriben los comandos.", "claves": ["autocad", "línea de comandos", "ctrl+9", "oculta"], "prioridad": 7, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-ctrl-0-pantalla-limpia", "tipo": "atajo", "tema": "cad", "titulo": "Ctrl+0 activa Clean Screen", "cuerpo": "Ctrl+0 oculta ribbon, paletas y barras para dejar solo el dibujo; se repite para volver. Sirve para presentar o para ver el dibujo completo en pantallas chicas.", "claves": ["autocad", "pantalla limpia", "ctrl+0", "clean screen"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-ctrl-shift-c", "tipo": "atajo", "tema": "cad", "titulo": "Ctrl+Shift+C copia con punto base", "cuerpo": "Ctrl+Shift+C copia los objetos pidiendo un punto base, para pegarlos después con Ctrl+Shift+V como bloque o con Ctrl+V en otra posición. Ctrl+C copia sin punto base y al pegar pide el punto.", "claves": ["autocad", "copiar", "punto base", "ctrl+shift+c"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-atajo-ctrl-tab", "tipo": "atajo", "tema": "cad", "titulo": "Ctrl+Tab cambia entre dibujos abiertos", "cuerpo": "Ctrl+Tab pasa al siguiente dibujo abierto y Ctrl+Shift+Tab al anterior. Ctrl+Page Up y Ctrl+Page Down cambian de pestaña de layout dentro del mismo dibujo.", "claves": ["autocad", "cambiar dibujo", "ctrl+tab", "pestañas"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-linea", "tipo": "hecho", "tema": "cad", "titulo": "Dibujar líneas con L", "cuerpo": "Escribe L y Enter; cada clic fija un extremo y Enter o Esc termina la serie. U deshace el último tramo y C cierra el contorno al primer punto. En el ribbon: Home tab > Draw panel > Line.", "claves": ["autocad", "línea", "dibujar línea", "comando l", "trazar"], "prioridad": 9, "fuente": "https://help.autodesk.com/cloudhelp/2025/ENU/AutoCAD-Core/files/GUID-57CDDB6C-B12B-46CE-B9C5-22EFC17258FF.htm", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-polilinea", "tipo": "hecho", "tema": "cad", "titulo": "polilínea PL: todos los tramos son un solo objeto", "cuerpo": "PL y Enter dibuja una polilínea; a diferencia de LINE, todos los segmentos forman un solo objeto. En el ribbon: Home tab > Draw panel > Polyline; con A se pasa a arco, con L se regresa a recta y con C se cierra.", "claves": ["autocad", "polilínea", "pline", "pl", "contorno"], "prioridad": 9, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN5", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-rectangulo", "tipo": "hecho", "tema": "cad", "titulo": "Rectangulo REC a partir de dos esquinas", "cuerpo": "REC y Enter pide la primera esquina y la esquina opuesta, y crea una polilínea cerrada. Opciones: C chaflán, F empalme, W grosor y D dimensiones. Ribbon: Home tab > Draw panel > Rectangle/Polygon drop-down menú > Rectangle.", "claves": ["autocad", "rectangulo", "rec", "caja"], "prioridad": 8, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN5", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-poligono", "tipo": "hecho", "tema": "cad", "titulo": "polígono regular con POL", "cuerpo": "POL y Enter pide el número de lados (3 a 1024), luego centro o borde, y si es inscrito (I) o circunscrito (C) en un círculo. Ribbon: Home tab > Draw panel > Rectangle/Polygon drop-down menú > Polygon.", "claves": ["autocad", "polígono", "pol", "hexágono", "regular"], "prioridad": 5, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN5", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-circulo", "tipo": "hecho", "tema": "cad", "titulo": "círculo con C: centro y radio", "cuerpo": "C y Enter pide el centro y luego el radio; si se teclea un número, la línea de comandos lo toma como radio. Ribbon: Home tab > Draw panel > Circle drop-down menú > Center, Radius; el mismo desplegable ofrece otras formas de definirlo.", "claves": ["autocad", "círculo", "c", "radio"], "prioridad": 8, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN5", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-arco", "tipo": "hecho", "tema": "cad", "titulo": "Arco de tres puntos con A", "cuerpo": "A y Enter pide el punto inicial, un punto sobre el arco y el punto final; el arco se dibuja en sentido antihorario. Ribbon: Home tab > Draw panel > Arc drop-down menú.", "claves": ["autocad", "arco", "arc", "a"], "prioridad": 7, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_ARC_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-elipse", "tipo": "hecho", "tema": "cad", "titulo": "Elipse con EL: dos extremos del eje y el otro semieje", "cuerpo": "EL y Enter pide el primer extremo del eje mayor, el extremo opuesto y luego la distancia del eje menor. La opción Arc (A) dibuja un arco elíptico y Center (C) define la elipse por centro.", "claves": ["autocad", "elipse", "el", "óvalo"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-spline", "tipo": "hecho", "tema": "cad", "titulo": "Curva suave con SPL", "cuerpo": "SPL y Enter crea una curva que pasa por los puntos marcados; Enter cierra la captura y luego se piden las tangentes de inicio y fin. Sirve para formas orgánicas o trayectorias, no para arcos exactos.", "claves": ["autocad", "spline", "curva", "spl"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-punto", "tipo": "hecho", "tema": "cad", "titulo": "Punto de referencia con PO", "cuerpo": "PO y Enter coloca un punto en el lugar del clic. Si no se ve, su forma y tamaño se ajustan con PDMODE y PDSIZE o en el diálogo Point Style; se captura con el osnap Node.", "claves": ["autocad", "punto", "po", "pdmode"], "prioridad": 3, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-sombreado", "tipo": "hecho", "tema": "cad", "titulo": "Hatch H: rellenar un área cerrada", "cuerpo": "H y Enter abre la cinta de creación de hatch: se elige patrón (ANSI31 para corte de material), se hace clic dentro del área cerrada y Enter confirma. Ribbon: Home tab > Draw panel > Hatch; si el contorno tiene un hueco, el hatch falla y hay que cerrarlo o usar Select objects.", "claves": ["autocad", "hatch", "sombreado", "relleno", "h", "ansi31"], "prioridad": 7, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN2A", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-linea-infinita", "tipo": "hecho", "tema": "cad", "titulo": "línea de construcción XL", "cuerpo": "XL y Enter dibuja una línea de longitud infinita como referencia de construcción. Opciones: Hor (horizontal), Ver (vertical), Ang (ángulo), Bisect (bisectriz) y Offset (paralela).", "claves": ["autocad", "xline", "línea infinita", "xl", "construcción"], "prioridad": 3, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-region", "tipo": "hecho", "tema": "cad", "titulo": "región REG: contorno con área y operaciones booleanas", "cuerpo": "REG y Enter convierte un contorno cerrado en una región, un objeto 2D con área y propiedades físicas que sirve para unión, SUBTRACT e INTERSECT. Si el contorno está abierto o se cruza, la región no se crea.", "claves": ["autocad", "región", "reg", "booleano"], "prioridad": 3, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-contorno", "tipo": "hecho", "tema": "cad", "titulo": "Boundary BO crea la polilínea de un área ya dibujada", "cuerpo": "BO y Enter, opción Pick Points, y un clic dentro del área cerrada: AutoCAD crea la polilínea o región de ese contorno sin volver a dibujarla. Es el paso previo típico para desfasar o sombrear un contorno irregular.", "claves": ["autocad", "boundary", "contorno", "bo", "polilínea"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-donut", "tipo": "hecho", "tema": "cad", "titulo": "Anillo relleno con DO", "cuerpo": "DO y Enter pide diámetro interior, diámetro exterior y luego el centro; el resultado es un anillo relleno. Con interior 0 sale un círculo relleno.", "claves": ["autocad", "donut", "anillo", "do"], "prioridad": 2, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-nube-revision", "tipo": "hecho", "tema": "cad", "titulo": "Nube de revisión REVCLOUD", "cuerpo": "REVCLOUD dibuja la nube de revisión marcando el contorno y cerrando con C. El tamaño del arco se cambia con la opción Arc length antes de dibujar.", "claves": ["autocad", "nube de revisión", "revcloud", "revisión", "cambio"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-borrar", "tipo": "hecho", "tema": "cad", "titulo": "Borrar con E o con la tecla Supr", "cuerpo": "E y Enter pide seleccionar objetos y Enter los borra; la tecla Supr borra la selección sin escribir comando. Dentro de ERASE se puede escribir L para el último objeto, P para la selección previa o ALL para todo. Ribbon: Home tab > Modify panel > Erase.", "claves": ["autocad", "borrar", "erase", "e", "supr"], "prioridad": 8, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_ERASE_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-mover", "tipo": "hecho", "tema": "cad", "titulo": "Mover con M: punto base y destino", "cuerpo": "M y Enter: seleccionar, Enter, punto base y segundo punto; el objeto se desplaza la distancia y dirección entre ambos. Con Orto encendido solo se mueve horizontal o vertical. Ribbon: Home tab > Modify panel > Move.", "claves": ["autocad", "mover", "move", "m", "desplazar"], "prioridad": 9, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_MOVE_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-copiar", "tipo": "hecho", "tema": "cad", "titulo": "Copiar con CO y copias múltiples", "cuerpo": "CO y Enter: seleccionar, Enter, punto base y punto destino; sigue pidiendo puntos para crear más copias hasta Enter. Ribbon: Home tab > Modify panel > Copy.", "claves": ["autocad", "copiar", "copy", "co", "duplicar"], "prioridad": 9, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_COPY_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-rotar", "tipo": "hecho", "tema": "cad", "titulo": "Rotar con RO y la opción Reference", "cuerpo": "RO y Enter: seleccionar, Enter, punto base y ángulo (positivo gira en sentido antihorario). Con Reference (R) se indica el ángulo actual y el nuevo para alinear el objeto a una dirección exacta. Ribbon: Home tab > Modify panel > Rotate.", "claves": ["autocad", "rotar", "rotate", "ro", "ángulo"], "prioridad": 7, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_ROTATE_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-escalar", "tipo": "hecho", "tema": "cad", "titulo": "Escalar con SC y factor", "cuerpo": "SC y Enter: seleccionar, Enter, punto base y factor (2 duplica, 0.5 reduce a la mitad). Con Reference (R) se da una longitud actual y la nueva para escalar a una medida exacta. Ribbon: Home tab > Modify panel > Scale.", "claves": ["autocad", "escalar", "scale", "sc", "factor"], "prioridad": 7, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN7", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-simetria", "tipo": "hecho", "tema": "cad", "titulo": "simetría con MI y eje de dos puntos", "cuerpo": "MI y Enter: seleccionar, Enter, los dos puntos del eje de simetría y decidir si se borran los originales. Ribbon: Home tab > Modify panel > Mirror.", "claves": ["autocad", "simetría", "mirror", "mi", "espejo"], "prioridad": 6, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_MIRROR_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-desfase", "tipo": "hecho", "tema": "cad", "titulo": "Desfase OFFSET: copias paralelas a distancia fija", "cuerpo": "O y Enter: distancia, seleccionar el objeto y hacer clic del lado hacia donde se copia. Opciones: Through (pasa por un punto), Erase (borra el original) y Layer (la copia va a la capa actual o a la del origen). Ribbon: Home tab > Modify panel > Offset.", "claves": ["autocad", "desfase", "offset", "o", "paralela"], "prioridad": 8, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_OFFSET_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-recortar", "tipo": "hecho", "tema": "cad", "titulo": "Recortar con TR: quitar lo que sobra", "cuerpo": "TR y Enter: en modo Quick se hace clic o se arrastra sobre los tramos que sobran y todos los objetos sirven de borde; en modo Standard se eligen primero los bordes y luego Enter. Ribbon: Home tab > Modify panel > Trim/Extend drop-down menú > Trim. Con Shift dentro de TRIM se alarga en vez de recortar.", "claves": ["autocad", "recortar", "trim", "tr", "cortar"], "prioridad": 9, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_TRIM_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-alargar", "tipo": "hecho", "tema": "cad", "titulo": "Alargar con EX hasta el borde", "cuerpo": "EX y Enter alarga objetos hasta el borde más cercano; igual que TRIM tiene modo Quick (basta tocar el tramo) y Standard (elegir bordes primero). Ribbon: Home tab > Modify panel > Trim/Extend drop-down menú > Extend. Con Shift dentro de EXTEND se recorta.", "claves": ["autocad", "alargar", "extend", "ex", "extender"], "prioridad": 8, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_EXTEND_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-empalme", "tipo": "hecho", "tema": "cad", "titulo": "Empalme FILLET: esquina redondeada con radio", "cuerpo": "F y Enter: la opción Radius (R) fija el radio (0 deja esquina viva), luego se eligen los dos objetos y se recortan al arco. Con Polyline (P) se empalman todas las esquinas de una polilínea de una vez. Ribbon: Home tab > Modify panel > Fillet/Chamfer drop-down menú > Fillet.", "claves": ["autocad", "empalme", "fillet", "f", "redondear", "radio"], "prioridad": 7, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_FILLET_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-chaflan", "tipo": "hecho", "tema": "cad", "titulo": "chaflán CHAMFER: esquina cortada en ángulo", "cuerpo": "CHA y Enter: la opción Distance (D) fija las dos distancias del chaflán, luego se eligen los dos objetos. Distance 0,0 deja esquina viva y la opción Angle define el chaflán por ángulo. Ribbon: Home tab > Modify panel > Fillet/Chamfer drop-down menú > Chamfer.", "claves": ["autocad", "chaflán", "chamfer", "cha", "esquina cortada"], "prioridad": 6, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_CHAMFER_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-matriz", "tipo": "hecho", "tema": "cad", "titulo": "Matriz AR: rectangular, por trayectoria o polar", "cuerpo": "AR y Enter ofrece Rectangular, Path y Polar para repetir objetos en filas y columnas, a lo largo de una trayectoria o alrededor de un centro. La matriz es asociativa: al seleccionarla se editan número de elementos, separación y ángulo, y con Explode se convierte en copias sueltas.", "claves": ["autocad", "matriz", "array", "ar", "repetir"], "prioridad": 6, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-estirar", "tipo": "hecho", "tema": "cad", "titulo": "Estirar con S usando ventana de cruce", "cuerpo": "S y Enter: seleccionar con ventana de cruce solo lo que se va a estirar, Enter, punto base y destino. Lo que queda completamente dentro se mueve, lo que cruza el borde se estira y los vértices de afuera se quedan. Ribbon: Home tab > Modify panel > Stretch.", "claves": ["autocad", "estirar", "stretch", "s", "alargar objeto"], "prioridad": 6, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN7", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-partir", "tipo": "hecho", "tema": "cad", "titulo": "Partir un objeto con BR", "cuerpo": "BR y Enter parte un objeto entre dos puntos: el primer clic es el punto de corte y el segundo define el tramo que se elimina. Con Break at Point se parte en un solo punto sin borrar nada. Ribbon: Home tab > Modify panel (expanded) > Break at Point.", "claves": ["autocad", "partir", "break", "br", "cortar objeto"], "prioridad": 4, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN7", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-unir", "tipo": "hecho", "tema": "cad", "titulo": "Unir líneas y arcos con J", "cuerpo": "J y Enter une líneas, arcos o polilíneas colineales en un solo objeto; los extremos deben tocarse o quedar alineados. Es el inverso de EXPLODE.", "claves": ["autocad", "unir", "join", "j", "juntar"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-descomponer", "tipo": "hecho", "tema": "cad", "titulo": "Descomponer un bloque o polilínea con X", "cuerpo": "X y Enter convierte un bloque, polilínea o cota en sus objetos componentes. Si el bloque tenía atributos, los valores se pierden al descomponer, así que conviene respaldar antes.", "claves": ["autocad", "descomponer", "explode", "x", "explotar bloque"], "prioridad": 6, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-editar-polilinea", "tipo": "hecho", "tema": "cad", "titulo": "PEDIT PE: unir, grosor y suavizado de polilíneas", "cuerpo": "PE y Enter: elegir la polilínea y luego la opción; Join (J) une segmentos, Width (W) cambia el grosor, Spline (S) suaviza y Close (C) cierra. Si el objeto es una línea, AutoCAD pregunta si convertirla en polilínea.", "claves": ["autocad", "pedit", "pe", "editar polilínea", "grosor"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-igualar-propiedades", "tipo": "hecho", "tema": "cad", "titulo": "Match Properties MA copia propiedades de un objeto a otros", "cuerpo": "MA y Enter: se elige el objeto fuente y luego los objetos destino para copiarles capa, color, tipo de línea y demás. Ribbon: Home tab > Properties panel > Match Properties; con la opción Settings se elige que propiedades se copian.", "claves": ["autocad", "igualar propiedades", "matchprop", "ma", "copiar propiedades"], "prioridad": 6, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN7", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-orden-dibujo", "tipo": "hecho", "tema": "cad", "titulo": "Draw Order DR: que objeto queda encima", "cuerpo": "DR y Enter cambia el apilamiento de objetos que se tapan: Bring to Front, Send to Back, Bring Above Objects y Send Under Objects. Ribbon: Home tab > Modify panel (expanded) > Draw Order drop-down menú > Send to Back.", "claves": ["autocad", "orden de dibujo", "draworder", "dr", "encima", "debajo"], "prioridad": 5, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN7", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-capa-administrador", "tipo": "hecho", "tema": "cad", "titulo": "Layer Properties Manager: capas, color y estado", "cuerpo": "LA y Enter abre el administrador de capas: se crean capas, se asigna color, tipo y grosor de línea, y se apaga (foco), se inmoviliza (sol) o se bloquea (candado). Ribbon: Home tab > Layers panel > Layers drop-down list. La capa actual no se puede apagar ni inmovilizar desde el panel; para eso se cambia primero de capa actual.", "claves": ["autocad", "capas", "layer", "la", "administrador de capas", "bloquear capa"], "prioridad": 9, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN2A", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-propiedades", "tipo": "hecho", "tema": "cad", "titulo": "Paleta Properties con PR, CH o MO", "cuerpo": "PR, CH o MO abren la paleta Properties (también Ctrl+1). Con un objeto seleccionado se editan capa, color, tipo y escala de línea, y arriba se ve el tipo de objeto; si la paleta está cerrada, Ctrl+1 la abre.", "claves": ["autocad", "propiedades", "properties", "pr", "ch", "mo"], "prioridad": 8, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-tipo-linea", "tipo": "hecho", "tema": "cad", "titulo": "Cargar tipos de línea con LT", "cuerpo": "LT y Enter abre el Linetype Manager para cargar y fijar tipos de línea (Continuous, Hidden, Center). Si una línea punteada se ve continua, falta cargar el tipo o hay que ajustar la escala con LTSCALE.", "claves": ["autocad", "tipo de línea", "linetype", "lt", "punteada"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-purgar", "tipo": "hecho", "tema": "cad", "titulo": "PURGE limpia definiciones que nadie usa", "cuerpo": "PU y Enter abre Purge para borrar bloques, capas, estilos y tipos de línea que ya no se referencian. La capa 0, la capa actual y los estilos en uso no se pueden purgar; conviene correrlo antes de entregar un DWG.", "claves": ["autocad", "purgar", "purge", "pu", "limpiar dibujo"], "prioridad": 6, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-texto-multiple", "tipo": "hecho", "tema": "cad", "titulo": "Texto múltiple MTEXT con MT o T", "cuerpo": "MT o T y Enter: se dibuja una caja de texto y se abre el editor en pantalla con formato, columnas y altura. Doble clic sobre un MTEXT lo vuelve a editar; la altura y el estilo salen del estilo de texto actual.", "claves": ["autocad", "texto", "mtext", "mt", "t", "escribir texto"], "prioridad": 7, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-texto-simple", "tipo": "hecho", "tema": "cad", "titulo": "Texto de una línea con DT", "cuerpo": "DT y Enter crea texto de una sola línea: punto de inserción, altura y ángulo, y cada línea es un objeto independiente. Para párrafos con formato conviene MTEXT.", "claves": ["autocad", "texto simple", "text", "dt", "dtext"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-estilo-texto", "tipo": "hecho", "tema": "cad", "titulo": "Text Style ST: fuente y altura de los textos", "cuerpo": "ST y Enter abre el Text Style dialog, donde se elige fuente, altura y ancho; el estilo Standard es el que usan los textos nuevos si no se cambia. Cambiar la fuente del estilo actualiza todos los textos que lo usan.", "claves": ["autocad", "estilo de texto", "style", "st", "fuente"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-cota-lineal", "tipo": "hecho", "tema": "cad", "titulo": "Cota lineal: DIMLINEAR desde el ribbon", "cuerpo": "DIMLINEAR pide el origen de la primera y segunda línea de extensión y luego donde va la línea de cota; mide la distancia horizontal o vertical según hacia donde se mueve el cursor. Ribbon: Annotate tab > Dimensions panel > Dimensions drop-down menú > Linear.", "claves": ["autocad", "cota", "dimlinear", "acotar", "medida"], "prioridad": 8, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN2A", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-cota-alineada", "tipo": "hecho", "tema": "cad", "titulo": "Cota alineada: mide la distancia real inclinada", "cuerpo": "DIMALIGNED mide la distancia real entre dos puntos siguiendo su inclinación. Ribbon: Annotate tab > Dimensions panel > Dimensions drop-down menú > Aligned.", "claves": ["autocad", "cota alineada", "dimaligned", "acotar inclinado"], "prioridad": 7, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN2A", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-estilo-cotas", "tipo": "hecho", "tema": "cad", "titulo": "Dimension Style Manager con D", "cuerpo": "D y Enter abre el Dimension Style Manager, donde se define texto, flechas, precisión y escala de las cotas; el estilo elegido es el que usan las cotas nuevas. Ribbon: Annotate tab > Dimensions panel > Dimension Styles drop-down list.", "claves": ["autocad", "estilo de cotas", "dimstyle", "d", "escala de cota"], "prioridad": 6, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN2A", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-multileader", "tipo": "hecho", "tema": "cad", "titulo": "Multileader MLD: flecha con texto", "cuerpo": "MLD y Enter crea una anotación con punta de flecha, línea directriz y texto: primer clic en la punta, segundo en el codo y se escribe el texto. Doble clic sobre el texto lo edita y los estilos se manejan con MLEADERSTYLE.", "claves": ["autocad", "multileader", "mld", "flecha", "directriz", "nota"], "prioridad": 6, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/List-Commands/AutoCAD_Web_Help_List_Commands_MLEADER_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-distancia", "tipo": "hecho", "tema": "cad", "titulo": "Medir distancia y ángulo con DI", "cuerpo": "DI y Enter mide distancia y ángulo entre dos puntos y los muestra en la línea de comandos, sin crear geometría. Con OSNAP encendido se mide de extremo a extremo exacto.", "claves": ["autocad", "distancia", "dist", "di", "medir"], "prioridad": 6, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-medir-geometria", "tipo": "hecho", "tema": "cad", "titulo": "MEASUREGEOM agrupa todas las mediciones", "cuerpo": "MEA y Enter ofrece Distance, Radius, Angle, área y Volume, y muestra el resultado junto al cursor. Es la vía rápida para revisar medidas sin abrir varios comandos.", "claves": ["autocad", "medir", "measuregeom", "mea", "área", "volumen"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-bloque", "tipo": "hecho", "tema": "cad", "titulo": "Crear un bloque con B", "cuerpo": "B y Enter abre Block Definition: nombre, punto base, objetos seleccionados y si se convierten en bloque o se conservan. El bloque queda en el dibujo y se inserta con I; para guardarlo como archivo aparte se usa WBLOCK.", "claves": ["autocad", "bloque", "block", "b", "crear bloque"], "prioridad": 7, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-insertar-bloque", "tipo": "hecho", "tema": "cad", "titulo": "Insertar un bloque con I", "cuerpo": "I y Enter abre Insert: se elige un bloque del dibujo o se examina un DWG, y se fijan punto de inserción, escala y rotación. Si el bloque se inserta y no se ve, revisar la escala (unidades del bloque) y la capa actual.", "claves": ["autocad", "insertar bloque", "insert", "i", "bloque"], "prioridad": 7, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-xref", "tipo": "hecho", "tema": "cad", "titulo": "Referencias externas con XR", "cuerpo": "XR y Enter abre el External References palette con las referencias adjuntas: se recargan, se descargan y se convierten en absolutas o relativas. Para adjuntar un DWG nuevo se usa XATTACH (XA) desde el mismo palette; si una xref aparece como Not Found, la ruta del archivo cambio.", "claves": ["autocad", "xref", "referencia externa", "xr", "xattach"], "prioridad": 6, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-recortar-xref", "tipo": "hecho", "tema": "cad", "titulo": "XCLIP recorta lo que se ve de una xref", "cuerpo": "XC y Enter recorta la visualización de una xref o de un bloque a un contorno; el objeto completo sigue ahí y solo se muestra la parte recortada. Con New boundary se redefine el contorno y con Off se quita el recorte.", "claves": ["autocad", "xclip", "recortar xref", "xc"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-zoom", "tipo": "hecho", "tema": "cad", "titulo": "Zoom con Z: Extents, Window y Previous", "cuerpo": "Z y Enter pide un factor o una opción: E (Extents) encuadra todo el dibujo, W (Window) hace zoom a una ventana y P (Previous) vuelve a la vista anterior. La rueda del ratón hace zoom y con doble clic de rueda se encuadra todo.", "claves": ["autocad", "zoom", "z", "encuadrar", "acercar"], "prioridad": 8, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-encuadre", "tipo": "hecho", "tema": "cad", "titulo": "Pan con P o con la rueda presionada", "cuerpo": "P y Enter activa Pan: se arrastra con el botón izquierdo para mover la vista sin cambiar el zoom. Con la rueda presionada también se hace pan en cualquier momento, incluso dentro de otro comando.", "claves": ["autocad", "pan", "encuadre", "p", "mover vista"], "prioridad": 6, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-regenerar", "tipo": "hecho", "tema": "cad", "titulo": "REGEN rehace el dibujo en pantalla", "cuerpo": "RE y Enter regenera el viewport actual; se usa cuando quedan restos de arcos, curvas suavizadas o sombreados mal dibujados. REA hace lo mismo en todos los viewports.", "claves": ["autocad", "regen", "regenerar", "re", "refrescar"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-guardar", "tipo": "hecho", "tema": "cad", "titulo": "Guardar con QSAVE o Ctrl+S", "cuerpo": "QSAVE guarda el dibujo actual sin pedir nombre y Ctrl+S hace lo mismo. Si el dibujo nunca se guardo, QSAVE se comporta como Save As y pide carpeta y nombre.", "claves": ["autocad", "guardar", "qsave", "ctrl+s", "salvar"], "prioridad": 8, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-guardar-como", "tipo": "hecho", "tema": "cad", "titulo": "Save As: nombre, carpeta y versión de DWG", "cuerpo": "SAVEAS pide nombre, tipo y carpeta, y deja el archivo nuevo como dibujo activo. En Files of type se elige la versión de DWG para que abra en versiones anteriores.", "claves": ["autocad", "guardar como", "saveas", "versión dwg"], "prioridad": 6, "fuente": "https://help.autodesk.com/cloudhelp/ENU/AutoCAD-Web-Help/files/AutoCAD_Web_Help_List_Commands_html.html", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-abrir", "tipo": "hecho", "tema": "cad", "titulo": "Abrir dibujos con Ctrl+O", "cuerpo": "Ctrl+O abre el diálogo Select File y con Files of type se filtra DWG, DXF y DWT. Si al abrir aparece aviso de recuperación, conviene correr RECOVER antes de seguir editando.", "claves": ["autocad", "abrir", "open", "ctrl+o", "dwg"], "prioridad": 6, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-trazar", "tipo": "hecho", "tema": "cad", "titulo": "Plot PLOT: imprimir o exportar a PDF", "cuerpo": "PLOT o Ctrl+P abre la impresión: se elige impresora o DWG To PDF.pc3, tamaño de hoja, área (Window o Extents), escala y plot style. Con Fit to paper todo cabe en la hoja pero se pierde la escala real; para planos a escala se fija la escala y se revisa la vista previa.", "claves": ["autocad", "plot", "imprimir", "pdf", "ctrl+p", "trazar"], "prioridad": 7, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-presentacion", "tipo": "hecho", "tema": "cad", "titulo": "Layouts con LO: hojas de impresión", "cuerpo": "LO y Enter crea, renombra o borra layout tabs; cada layout es una hoja con su tamaño y su ventana de vista. El modelo se sigue editando en la pestaña Model.", "claves": ["autocad", "layout", "presentación", "lo", "hoja"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-ventana-presentacion", "tipo": "hecho", "tema": "cad", "titulo": "Viewport MV dentro de un layout", "cuerpo": "MV y Enter crea un viewport dentro de un layout: se marcan dos esquinas y dentro se ve el modelo. Doble clic dentro del viewport entra al modelo (MSPACE) y doble clic fuera vuelve al papel (PSPACE).", "claves": ["autocad", "viewport", "mview", "mv", "ventana", "presentación"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-opciones", "tipo": "hecho", "tema": "cad", "titulo": "Options OP: rutas, colores y ajustes", "cuerpo": "OP y Enter abre Options; en Files están las rutas de soporte, en Display los colores y en Drafting los ajustes de OSNAP y rastreo. Es donde se corrige una ruta de plantilla o de plotter que no aparece.", "claves": ["autocad", "opciones", "options", "op", "rutas", "configuración"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-units", "tipo": "hecho", "tema": "cad", "titulo": "UNITS: formato y precisión del dibujo", "cuerpo": "UNITS abre Drawing Units: formato y precisión de longitud y ángulo, y las unidades de inserción. Application menú > Drawing Utilities > Units; si un bloque se inserta enorme o diminuto, casi siempre es la escala de unidades de inserción.", "claves": ["autocad", "unidades", "units", "precisión", "escala de inserción"], "prioridad": 5, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN3", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-comando-etransmit", "tipo": "hecho", "tema": "cad", "titulo": "ETRANSMIT empaqueta el DWG con sus dependencias", "cuerpo": "ETRANSMIT junta el dibujo con sus xrefs, fuentes y plot styles en un ZIP o EXE para enviarlo. Se elige carpeta de salida y tipo de transmittal; sin esto, quien recibe el DWG ve textos y referencias rotas.", "claves": ["autocad", "etransmit", "empaquetar", "zip", "enviar dwg"], "prioridad": 4, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-error-linea-comandos-oculta", "tipo": "error", "tema": "cad", "titulo": "No aparece la línea de comandos: Ctrl+9 la restaura", "cuerpo": "Si la línea de comandos desapareció, Ctrl+9 la muestra otra vez; también se recupera escribiendo COMMANDLINE o desde el menú de paletas. Si además no hay cinta ni barras, Ctrl+0 quita Clean Screen.", "claves": ["autocad", "no aparece la línea de comandos", "ctrl+9", "restaurar"], "prioridad": 5, "fuente": "https://www.autodesk.com/shortcuts/autocad", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-error-capa-bloqueada", "tipo": "error", "tema": "cad", "titulo": "Un objeto no se deja editar: capa bloqueada o apagada", "cuerpo": "Si un objeto no se deja seleccionar o modificar, revisar en el Layer Properties Manager si su capa está bloqueada (candado) o apagada (foco): lo bloqueado se ve pero no se edita. La capa 0 y la capa actual tienen reglas propias y no se apagan desde el panel.", "claves": ["autocad", "no puedo editar", "capa bloqueada", "candado", "no selecciona"], "prioridad": 5, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN2A", "probado": false, "app": "AutoCAD"},
  {"id": "autocad-regla-capa-por-objeto", "tipo": "regla", "tema": "cad", "titulo": "Cada objeto vive en una capa y hereda su aspecto", "cuerpo": "Cada objeto pertenece a una capa y, con color y tipo de línea en ByLayer, hereda el aspecto de esa capa. Cambiar el objeto de capa cambia como se ve; ponerle un color directo lo desconecta de la capa.", "claves": ["autocad", "capas", "bylayer", "color por capa", "propiedades por capa"], "prioridad": 6, "fuente": "https://help.autodesk.com/view/ACD/2026/ENU/?guid=ACD_FOUNDATIONS_MAIN2A", "probado": false, "app": "AutoCAD"},
  {"id": "revit-app-interfaz", "tipo": "app", "tema": "cad", "titulo": "Zonas de la ventana de Revit", "cuerpo": "Arriba está el ribbon con las pestañas Architecture, Structure, Insert, Annotate, Analyze, Massing & Site, Collaborate, View, Manage y Add-Ins; debajo del ribbon, la Options Bar cambia según la herramienta activa. A la izquierda está el Project Browser con las vistas y a la derecha la paleta Properties con el Type Selector; abajo, la View Control Bar con escala, detalle, sombreado y recorte.", "claves": ["revit", "ventana", "interfaz", "ribbon", "properties", "project browser"], "prioridad": 8, "fuente": "https://help.autodesk.com/cloudhelp/2026/ENU/Revit-GetStarted/files/GUID-30D3A26F-42FF-40FA-83D2-B43EA67F3ECD.htm", "probado": false, "app": "Revit"},
  {"id": "revit-app-project-browser", "tipo": "app", "tema": "cad", "titulo": "Project Browser: árbol de vistas y familias", "cuerpo": "El Project Browser organiza el modelo en Floor Plans, Ceilings, 3D Views, Elevations, Sections, Sheets, Schedules y Families. Doble clic en una vista la abre en el área de dibujo; doble clic en un tipo de familia lo abre para editar sus propiedades.", "claves": ["revit", "project browser", "vistas", "árbol", "explorador"], "prioridad": 7, "fuente": "https://help.autodesk.com/cloudhelp/2026/ENU/Revit-GetStarted/files/GUID-30D3A26F-42FF-40FA-83D2-B43EA67F3ECD.htm", "probado": false, "app": "Revit"},
  {"id": "revit-muro-basico", "tipo": "hecho", "tema": "cad", "titulo": "Dibujar muros con WA en Architecture > Build", "cuerpo": "WA o Architecture tab > Build panel > Wall; en el Type Selector se elige el tipo de muro y en la Options Bar se fijan Height (nivel superior), Location Line y Chain. Se dibuja con Modify | Place Wall > Draw > Line marcando puntos y Esc termina; el muro queda restringido a los niveles elegidos.", "claves": ["revit", "muro", "wall", "wa", "dibujar muro", "architecture build"], "prioridad": 9, "fuente": "https://help.autodesk.com/cloudhelp/2026/ENU/Revit-GetStarted/files/GUID-30D3A26F-42FF-40FA-83D2-B43EA67F3ECD.htm", "probado": false, "app": "Revit"},
  {"id": "revit-muro-estructural", "tipo": "hecho", "tema": "cad", "titulo": "Muro estructural desde Structure > Structure", "cuerpo": "El muro estructural se crea con el mismo comando Wall pero desde Structure tab > Structure panel > Wall, y se le asigna uso estructural en Properties. La diferencia práctica es el material y que participa en el análisis estructural.", "claves": ["revit", "muro estructural", "structural wall", "structure"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-puerta", "tipo": "hecho", "tema": "cad", "titulo": "Colocar puertas con DR", "cuerpo": "DR o Architecture tab > Build panel > Door: se elige el tipo en el Type Selector y se hace clic sobre un muro, porque la puerta necesita un muro como anfitrion. Antes de colocarla se ajusta el nivel y la altura; doble Esc sale del comando.", "claves": ["revit", "puerta", "door", "dr", "colocar puerta"], "prioridad": 8, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-ventana", "tipo": "hecho", "tema": "cad", "titulo": "Colocar ventanas con WN", "cuerpo": "WN o Architecture tab > Build panel > Window: se elige tipo y se hace clic en el muro. La ventana se recorta sola en el muro y se puede cambiar de tamaño con las cotas temporales al seleccionarla.", "claves": ["revit", "ventana", "window", "wn"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-componente-colocar", "tipo": "hecho", "tema": "cad", "titulo": "Colocar componentes con CM", "cuerpo": "CM o Create tab > Model panel > Component (también Architecture > Build): se elige la familia en el Type Selector y se hace clic en el modelo. Si la familia no está cargada, hay que cargarla antes con Load Family.", "claves": ["revit", "componente", "component", "cm", "familia", "mobiliario"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-cargar-familia", "tipo": "hecho", "tema": "cad", "titulo": "Cargar familias con Load Family", "cuerpo": "Insert tab > Load from Library panel > Load Family abre el explorador de archivos .rfa; la familia queda disponible en el Type Selector del proyecto. Load Autodesk Family busca familias en la nube desde la misma pestaña.", "claves": ["revit", "cargar familia", "load family", "rfa", "librería"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-nivel", "tipo": "hecho", "tema": "cad", "titulo": "Crear niveles con LL en alzado o sección", "cuerpo": "LL o Architecture tab > Datum panel > Level: se coloca en una vista de sección o alzado haciendo clic en la línea de nivel y luego en el nombre para renombrarla. Al crearlo se puede generar la vista de planta asociada; el valor de elevación se edita en Properties.", "claves": ["revit", "nivel", "level", "ll", "elevación", "piso"], "prioridad": 9, "fuente": "https://help.autodesk.com/cloudhelp/2025/ENU/Revit-GetStarted/files/GUID-F91EB292-28CE-4849-82FE-AA45992A3148.htm", "probado": false, "app": "Revit"},
  {"id": "revit-rejilla", "tipo": "hecho", "tema": "cad", "titulo": "Ejes con GR en planta", "cuerpo": "GR o Architecture tab > Datum panel > Grid: se dibuja la línea del eje en planta y se ajusta el globo con el nombre. Los ejes sirven de referencia para muros y para acotar; se pueden dibujar en arco o en polilínea desde el mismo comando.", "claves": ["revit", "rejilla", "grid", "gr", "ejes"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-planta", "tipo": "hecho", "tema": "cad", "titulo": "Crear vistas de planta desde View > Create", "cuerpo": "View tab > Create panel > Floor Plan pide elegir el nivel y si la vista es estructural; crea una vista nueva en el Project Browser. Si la vista ya existe, Duplicate View hace una copia con o sin detalles.", "claves": ["revit", "planta", "floor plan", "vista", "nivel"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-vista-3d", "tipo": "hecho", "tema": "cad", "titulo": "Vista 3D por defecto desde View > Create", "cuerpo": "View tab > Create panel > Default 3D View abre una vista isométrica del modelo; con la cámara (3D View > Camera) se crea una vista en perspectiva desde un punto de vista elegido. La View Cube y la rueda del ratón orbitan y hacen zoom.", "claves": ["revit", "vista 3d", "3d view", "cámara", "isométrico"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-seccion", "tipo": "hecho", "tema": "cad", "titulo": "Cortes con Section desde View > Create", "cuerpo": "View tab > Create panel > Section: se dibuja la línea de corte en planta y la sección aparece en el Project Browser. El nombre y la escala de la sección se editan en Properties; doble clic en la etiqueta abre la vista.", "claves": ["revit", "sección", "section", "corte"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-alzado", "tipo": "hecho", "tema": "cad", "titulo": "Alzados con Elevation desde View > Create", "cuerpo": "View tab > Create panel > Elevation coloca un marcador de alzado en planta; al hacer clic en el triángulo se abre la vista de alzado. Con Framing Elevation se generan alzados de detalle para estructuras.", "claves": ["revit", "alzado", "elevation", "fachada"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-hoja", "tipo": "hecho", "tema": "cad", "titulo": "Crear hojas con New Sheet", "cuerpo": "View tab > Sheet Composition panel > Sheet pide elegir el titleblock y crea una hoja en blanco en Sheets. Las vistas se arrastran desde el Project Browser a la hoja y se acomodan con las guías; el número y nombre de hoja se editan en Properties.", "claves": ["revit", "hoja", "sheet", "plano", "titleblock", "lámina"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-tabla-cantidades", "tipo": "hecho", "tema": "cad", "titulo": "Tabla de cantidades desde View > Create > Schedules", "cuerpo": "View tab > Create panel > Schedules drop-down > Schedule/Quantities: en el diálogo New Schedule se elige la categoría, el nombre y la fase, y en Schedule Properties se eligen Fields, Filters, Sorting y formato. Al aceptar, la tabla aparece como vista y se actualiza sola con el modelo.", "claves": ["revit", "tabla de cantidades", "schedule", "schedules", "cómputo", "metrado"], "prioridad": 8, "fuente": "https://help.autodesk.com/view/RVT/2026/ENU/?guid=GUID-6D4DBBDA-3611-40CD-9A45-BE40EB07188A", "probado": false, "app": "Revit"},
  {"id": "revit-lista-hojas", "tipo": "hecho", "tema": "cad", "titulo": "Lista de planos con Sheet List", "cuerpo": "View tab > Create panel > Schedules drop-down > Sheet List crea una tabla con todas las hojas, su número y nombre. Sirve para el índice del juego de planos y se coloca en una hoja como cualquier vista.", "claves": ["revit", "lista de hojas", "sheet list", "índice de planos"], "prioridad": 4, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-cota-alineada", "tipo": "hecho", "tema": "cad", "titulo": "Acotar con Aligned Dimension DI", "cuerpo": "DI o Annotate tab > Dimension panel > Aligned Dimension: se eligen dos referencias (muros, ejes, bordes) y luego donde va la línea de cota. El tipo de cota y su escala salen del tipo seleccionado en Properties; la cota se actualiza si el modelo cambia.", "claves": ["revit", "cota", "dimension", "di", "acotar", "medida"], "prioridad": 8, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-texto", "tipo": "hecho", "tema": "cad", "titulo": "Texto de anotación con TX", "cuerpo": "TX o Annotate tab > Text panel > Text: se hace clic para ubicar la nota y se escribe; Esc termina. La altura, fuente y alineación vienen del tipo de texto elegido en Properties, no se cambian por nota.", "claves": ["revit", "texto", "text", "tx", "nota"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-etiqueta-categoria", "tipo": "hecho", "tema": "cad", "titulo": "Etiquetar por categoría con TG", "cuerpo": "TG o Annotate tab > Tag panel > Tag by Category: al pasar el cursor sobre un muro, puerta o ventana aparece la etiqueta y se hace clic para colocarla. Con Tag All Not Tagged se etiquetan de golpe todos los elementos sin etiqueta de una vista.", "claves": ["revit", "etiqueta", "tag", "tg", "rótulo", "tag all"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-habitacion", "tipo": "hecho", "tema": "cad", "titulo": "Crear habitaciones con RM", "cuerpo": "RM o Architecture tab > Room & área panel > Room: se hace clic dentro de un recinto cerrado por muros y aparece el nombre y número de habitación. Si el área no se reconoce, revisar que los muros cierren el recinto o trazar Room Separator.", "claves": ["revit", "habitación", "room", "rm", "cuarto", "área"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-etiqueta-habitacion", "tipo": "hecho", "tema": "cad", "titulo": "Etiqueta de habitación con RT", "cuerpo": "RT o Architecture tab > Room & área panel > Tag Room coloca la etiqueta de la habitación seleccionada. La etiqueta muestra nombre y número y se actualiza al cambiar los datos de la habitación.", "claves": ["revit", "etiqueta de habitación", "room tag", "rt", "nombre de cuarto"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-regla-niveles", "tipo": "regla", "tema": "cad", "titulo": "Primero niveles y ejes, después el resto del modelo", "cuerpo": "Todos los elementos del modelo se asignan y restringen a niveles, y los niveles generan las vistas de planta que se usan para modelar. Por eso el orden sano es crear niveles y ejes antes de muros, losas y techos; mover un nivel mueve los elementos que dependen de el.", "claves": ["revit", "niveles", "orden de trabajo", "restricciones", "empezar modelo"], "prioridad": 7, "fuente": "https://help.autodesk.com/cloudhelp/2025/ENU/Revit-GetStarted/files/GUID-F91EB292-28CE-4849-82FE-AA45992A3148.htm", "probado": false, "app": "Revit"},
  {"id": "revit-mover", "tipo": "hecho", "tema": "cad", "titulo": "Mover elementos con MV", "cuerpo": "MV o Modify tab > Modify panel > Move: se selecciona el elemento, se marca el punto base y el destino. Con las cotas temporales se puede teclear una distancia exacta en lugar de arrastrar.", "claves": ["revit", "mover", "move", "mv", "desplazar"], "prioridad": 8, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-copiar", "tipo": "hecho", "tema": "cad", "titulo": "Copiar con CO y copias múltiples con CC", "cuerpo": "CO copia una vez y CC crea varias copias seguidas hasta Esc; ambas están en Modify tab > Modify panel. Con Copy to Clipboard y Paste Aligned se copia entre vistas o niveles distintos.", "claves": ["revit", "copiar", "copy", "co", "cc", "duplicar"], "prioridad": 8, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-rotar", "tipo": "hecho", "tema": "cad", "titulo": "Rotar con RO", "cuerpo": "RO o Modify tab > Modify panel > Rotate: punto base y luego ángulo, o la opción Place Dimensions para fijar el ángulo exacto. Mantener Shift mientras se arrastra fuerza incrementos de 15 grados.", "claves": ["revit", "rotar", "rotate", "ro", "ángulo"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-simetria", "tipo": "hecho", "tema": "cad", "titulo": "simetría con MM y eje dibujado con DM", "cuerpo": "MM (Mirror - Pick Axis) refleja lo seleccionado respecto a un eje existente, por ejemplo una rejilla; DM (Mirror - Draw Axis) dibuja el eje en el momento. Ambas en Modify tab > Modify panel y por defecto crean una copia simétrica.", "claves": ["revit", "simetría", "mirror", "mm", "dm", "espejo"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-matriz", "tipo": "hecho", "tema": "cad", "titulo": "Matriz con AR", "cuerpo": "AR o Modify tab > Modify panel > Array: se elige Linear o Radial, el número de elementos y si se mueve al último o se reparte la distancia. La matriz de Revit es una copia de elementos, no un objeto asociativo como en AutoCAD.", "claves": ["revit", "matriz", "array", "ar", "repetir"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-desfase", "tipo": "hecho", "tema": "cad", "titulo": "Desfase con OF", "cuerpo": "OF o Modify tab > Modify panel > Offset: se indica la distancia, se elige el elemento y el lado; con la opción Graphical se dibuja la distancia con el cursor. Funciona con muros, líneas y contornos cerrados.", "claves": ["revit", "desfase", "offset", "of", "paralela"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-recortar-esquina", "tipo": "hecho", "tema": "cad", "titulo": "Recortar o extender a esquina con TR", "cuerpo": "TR o Modify tab > Modify panel > Trim/Extend to Corner: se eligen los dos elementos y se recortan o alargan hasta encontrarse. Con Trim/Extend Single Element y múltiple Elements se recorta contra un borde elegido.", "claves": ["revit", "recortar", "trim", "extend", "tr", "esquina"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-alinear", "tipo": "hecho", "tema": "cad", "titulo": "Alinear elementos con AL", "cuerpo": "AL o Modify tab > Modify panel > Align: se elige la cara o línea de referencia y luego la del elemento que se mueve; se pueden alinear varias a la vez. Con el candado que aparece se bloquea la alineación para que se mantenga.", "claves": ["revit", "alinear", "align", "al"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-fijar-elemento", "tipo": "hecho", "tema": "cad", "titulo": "Fijar y soltar elementos con PN y UP", "cuerpo": "PN (Pin) o Modify tab > Modify panel > Pin fija el elemento en su lugar y evita que se mueva por accidente; UP (Unpin) lo libera. Los elementos fijados muestran un pin y no responden a arrastres ni a cambios de nivel.", "claves": ["revit", "fijar", "pin", "pn", "unpin", "up", "bloquear"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-unir-geometria", "tipo": "hecho", "tema": "cad", "titulo": "Unir geometría de muros y losas con Join", "cuerpo": "Modify tab > Geometry panel > Join Geometry: se eligen dos elementos y Revit elimina la línea de unión y limpia la intersección. Con Unjoin Geometry se separa otra vez; el orden de unión cambia que material corta a cual con Switch Join Order.", "claves": ["revit", "unir geometría", "join", "unir muros", "intersección"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-cortar-geometria", "tipo": "hecho", "tema": "cad", "titulo": "Cut Geometry: recortar un elemento con otro", "cuerpo": "Modify tab > Geometry panel > Cut Geometry: se elige el elemento que corta y luego el que se recorta, por ejemplo una viga dentro de un muro. Uncut Geometry deshace el corte; el corte es una relación entre los dos elementos.", "claves": ["revit", "cortar geometría", "cut geometry", "recortar"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-pintar-material", "tipo": "hecho", "tema": "cad", "titulo": "Pintar material con PT", "cuerpo": "PT o Modify tab > Geometry panel > Paint: se elige el material y se hace clic en la cara del elemento. Remove Paint borra la pintura y el elemento vuelve al material de su tipo.", "claves": ["revit", "pintar", "paint", "pt", "material", "cara"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-visibilidad-graficos", "tipo": "hecho", "tema": "cad", "titulo": "Visibility/Graphics con VG o VV", "cuerpo": "VG o VV abre el diálogo Visibility/Graphics de la vista: ahí se encienden y apagan categorías, se aplican filtros y se hacen overrides de color y línea. Los cambios son de esa vista, no del modelo, salvo que se guarden en una plantilla.", "claves": ["revit", "visibilidad", "gráficos", "vg", "vv", "categorías", "overrides"], "prioridad": 8, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-plantilla-vista", "tipo": "hecho", "tema": "cad", "titulo": "Plantillas de vista para repetir la misma configuración", "cuerpo": "View tab > Graphics panel > View Templates: Manage View Templates edita las plantillas y Apply Template Properties to Current View aplica una a la vista activa. Con Create Template from Current View se guarda la configuración actual como plantilla nueva.", "claves": ["revit", "plantilla de vista", "view template", "vistas", "configuración"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-filtros", "tipo": "hecho", "tema": "cad", "titulo": "Filtros de vista para resaltar o esconder", "cuerpo": "View tab > Graphics panel > Filters abre el editor de filtros: se define una regla por parametro (por ejemplo muros de un tipo) y se le asigna color, línea o visibilidad. El filtro se activa después en Visibility/Graphics de la vista.", "claves": ["revit", "filtros", "filters", "resaltar", "esconder"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-worksets", "tipo": "hecho", "tema": "cad", "titulo": "Worksets para trabajo en equipo", "cuerpo": "Collaborate tab > Manage Collaboration panel > Worksets abre la lista de worksets del modelo central; ahí se crean y se define cual es editable. Un elemento en un workset que no es tuyo se ve pero no se edita hasta hacerlo editable.", "claves": ["revit", "worksets", "trabajo en equipo", "central", "colaboración"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-sincronizar", "tipo": "hecho", "tema": "cad", "titulo": "Sincronizar con el modelo central", "cuerpo": "Collaborate tab > Synchronize panel > Synchronize Now guarda tus cambios en el central y trae los de los demás; Reload Latest solo trae. Si el modelo se abre en modo central, todo cambio se pierde al cerrar sin sincronizar.", "claves": ["revit", "sincronizar", "sync", "central", "guardar cambios"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-purgar-no-usados", "tipo": "hecho", "tema": "cad", "titulo": "Purge Unused limpia familias y tipos sin uso", "cuerpo": "Manage tab > Settings panel > Purge Unused borra tipos, familias y materiales que ya no usa el modelo. Conviene correrlo antes de entregar el .rvt porque reduce peso y ruido en el Type Selector; lo que está en uso no se puede purgar.", "claves": ["revit", "purgar", "purge unused", "limpiar modelo", "peso"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-medir", "tipo": "hecho", "tema": "cad", "titulo": "Medir entre dos referencias", "cuerpo": "Modify tab > Measure panel > Measure Between Two References mide la distancia entre dos caras o líneas y la deja en pantalla hasta Esc. Measure Along an Element mide la longitud de un elemento siguiendo su recorrido.", "claves": ["revit", "medir", "measure", "distancia"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-cota-altura", "tipo": "hecho", "tema": "cad", "titulo": "Cota de altura con Spot Elevation EL", "cuerpo": "EL o Annotate tab > Dimension panel > Spot Elevation marca la altura de un punto respecto al nivel; Spot Coordinate marca X, Y y Z y Spot Slope la pendiente. Se colocan en vista de planta, sección o alzado.", "claves": ["revit", "cota de altura", "spot elevation", "el", "nivel", "pendiente"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-losa-piso", "tipo": "hecho", "tema": "cad", "titulo": "Losas con Floor en Architecture > Build", "cuerpo": "Architecture tab > Build panel > Floor: se elige el tipo, se dibuja el contorno con Draw y se cierra con el check verde. La losa se crea en el nivel activo y con la opción Pick Walls se ajusta a las caras de los muros.", "claves": ["revit", "losa", "floor", "piso", "placa"], "prioridad": 7, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-techo", "tipo": "hecho", "tema": "cad", "titulo": "Techos con Roof by Footprint", "cuerpo": "Architecture tab > Build panel > Roof > Roof by Footprint: se dibuja el contorno sobre los muros y se define la pendiente y el nivel base. Roof by extrusión sirve para techos de forma libre y Roof by Face para cubrir una masa.", "claves": ["revit", "techo", "roof", "cubierta", "pendiente"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-cielo-raso", "tipo": "hecho", "tema": "cad", "titulo": "Cielo raso con Ceiling", "cuerpo": "Architecture tab > Build panel > Ceiling: se dibuja el contorno en una vista de Reflected Ceiling Plan o se usa automático Ceiling para que Revit lo genere en el recinto. La altura se fija en Properties.", "claves": ["revit", "cielo raso", "ceiling", "plafón", "rcp"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-escalera", "tipo": "hecho", "tema": "cad", "titulo": "Escaleras con Stair en Architecture > Circulation", "cuerpo": "Architecture tab > Circulation panel > Stair: se define el tipo, el número de contrahuellas y se dibuja el recorrido con Run. Con Edit Stairs se ajustan descansos y contrahuellas, y Stair Path dibuja la flecha de recorrido en planta.", "claves": ["revit", "escalera", "stair", "circulation", "gradas"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-baranda", "tipo": "hecho", "tema": "cad", "titulo": "Barandas con Railing", "cuerpo": "Architecture tab > Circulation panel > Railing: se dibuja el recorrido de la baranda o se usa Place on Stair/Ramp para que siga la escalera. El tipo define altura, balaustres y pasamanos.", "claves": ["revit", "baranda", "railing", "pasamanos", "circulation"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-muro-cortina", "tipo": "hecho", "tema": "cad", "titulo": "Muro cortina y su rejilla", "cuerpo": "El muro cortina se crea con Architecture tab > Build panel > Wall eligiendo un tipo Curtain Wall en el Type Selector; con Curtain Grid se agregan montantes y travesaños. Al seleccionar un panel se puede cambiar por un tipo de panel o por un muro básico.", "claves": ["revit", "muro cortina", "curtain wall", "curtain grid", "fachada"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-pilar", "tipo": "hecho", "tema": "cad", "titulo": "Pilares con Column CL", "cuerpo": "CL o Structure tab > Structure panel > Column (también Architecture > Build para pilares arquitectónicos): se elige el tipo y se hace clic en planta. El pilar queda restringido al nivel base y al nivel superior que se fijan en Properties.", "claves": ["revit", "pilar", "columna", "column", "cl", "estructura"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-viga", "tipo": "hecho", "tema": "cad", "titulo": "Vigas con Beam BM", "cuerpo": "BM o Structure tab > Structure panel > Beam: se dibuja de eje a eje entre dos apoyos y la viga se ajusta automáticamente a la geometría. El nivel de trabajo y el tipo de viga se eligen antes de dibujar.", "claves": ["revit", "viga", "beam", "bm", "estructura", "trabe"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-imprimir", "tipo": "hecho", "tema": "cad", "titulo": "Imprimir y exportar desde el menú de aplicación", "cuerpo": "Application menú > Print abre Print Setup y Print: se eligen impresora, tamaño de hoja, rango de vistas y escala. En el mismo menú, Export permite sacar DWG, DXF, IFC, PDF o imágenes del modelo.", "claves": ["revit", "imprimir", "print", "exportar", "pdf", "dwg", "ifc"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-atajo-ks", "tipo": "atajo", "tema": "cad", "titulo": "KS abre el editor de atajos de teclado", "cuerpo": "KS o View tab > Windows panel > Keyboard Shortcuts abre el diálogo donde se ven y se asignan atajos a los comandos de Revit. ahí mismo se puede exportar e importar el archivo de atajos para pasarlo a otra maquina.", "claves": ["revit", "atajos", "keyboard shortcuts", "ks", "hotkeys"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-unidades", "tipo": "hecho", "tema": "cad", "titulo": "Project Units con UN", "cuerpo": "UN o Manage tab > Settings panel > Project Units define unidades y precisión de longitud, área, volumen y ángulo del proyecto. Cambiar la unidad no cambia el modelo, solo como se muestran las cotas y tablas.", "claves": ["revit", "unidades", "units", "un", "precisión"], "prioridad": 5, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-crear-similar", "tipo": "hecho", "tema": "cad", "titulo": "Crear Similar con CS", "cuerpo": "CS o Modify tab > Create panel > Create Similar repite la última herramienta usada con el mismo tipo seleccionado. Es la vía rápida para seguir colocando puertas o ventanas del mismo tipo.", "claves": ["revit", "crear similar", "create similar", "cs", "repetir herramienta"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-igualar-tipo", "tipo": "hecho", "tema": "cad", "titulo": "Igualar propiedades de tipo con MA", "cuerpo": "MA o Modify tab > Clipboard panel > Match Type Properties copia el tipo y las propiedades del elemento origen a los destinos. Es el equivalente a Match Properties de AutoCAD pero a nivel de tipo, no de instancia.", "claves": ["revit", "igualar tipo", "match type", "ma", "copiar propiedades"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-ocultar-elemento", "tipo": "hecho", "tema": "cad", "titulo": "Ocultar elementos en la vista con EH", "cuerpo": "EH o Modify tab > View panel > Hide in View > Hide Elements esconde el elemento solo en esa vista; VH esconde toda la categoría. Con la bombilla de la View Control Bar (Reveal Hidden Elements) se ven los ocultos y se pueden recuperar.", "claves": ["revit", "ocultar", "hide", "eh", "esconder", "bombilla"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "revit-rango-vista", "tipo": "hecho", "tema": "cad", "titulo": "View Range: que se ve en planta", "cuerpo": "View Range (VR o Properties > View Range) define el corte y los planos superior e inferior de la vista de planta. Si un elemento no aparece en planta, casi siempre está fuera del rango de vista o en una categoría apagada.", "claves": ["revit", "rango de vista", "view range", "vr", "no se ve", "planta"], "prioridad": 6, "fuente": "https://damassets.autodesk.net/content/dam/autodesk/www/revit-downloads/2026/rvtkeyboardshortcuts.pdf", "probado": false, "app": "Revit"},
  {"id": "word-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "pestañas de Word y sus atajos Alt", "cuerpo": "La cinta tiene Home, Insert, Design, Layout, References, Mailings, Review y View; con Alt y luego la letra se salta a cada una (Alt+H Home, Alt+N Insert, Alt+P Layout, Alt+S References, Alt+M Mailings, Alt+R Review, Alt+W View). Ctrl+F1 pliega o despliega la cinta y Alt+Q lleva al cuadro de búsqueda.", "claves": ["word", "cinta", "pestañas", "atajos", "ribbon"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-atajo-archivo", "tipo": "atajo", "tema": "ofimatica", "titulo": "Nuevo, abrir, guardar y cerrar en Word", "cuerpo": "Ctrl+N crea un documento, Ctrl+O abre, Ctrl+S guarda y Ctrl+W cierra. Ctrl+Shift+S es Guardar como, para elegir nombre, carpeta o formato.", "claves": ["word", "nuevo", "abrir", "guardar", "cerrar", "ctrl+s"], "prioridad": 9, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-atajo-pegar-sin-formato", "tipo": "atajo", "tema": "ofimatica", "titulo": "Pegar texto sin formato con Ctrl+Shift+V", "cuerpo": "Ctrl+Shift+V pega solo el texto, sin colores ni fuentes del origen. Es la salida cuando al pegar desde una web el texto llega con letra y tamanos raros.", "claves": ["word", "pegar", "sin formato", "ctrl+shift+v"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-formato-texto", "tipo": "atajo", "tema": "ofimatica", "titulo": "Negrita, cursiva y subrayado", "cuerpo": "Ctrl+B pone negrita, Ctrl+I cursiva y Ctrl+U subrayado sobre la selección. Se repiten para quitar el formato.", "claves": ["word", "negrita", "cursiva", "subrayado", "formato"], "prioridad": 9, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-tamano-fuente", "tipo": "atajo", "tema": "ofimatica", "titulo": "Subir y bajar el tamaño de letra de punto en punto", "cuerpo": "Ctrl+] agranda un punto y Ctrl+[ reduce un punto. Para un tamaño exacto se usa el cuadro de tamaño de fuente en Home o Ctrl+Shift+P.", "claves": ["word", "tamaño de letra", "fuente", "agrandar letra"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-alinear-parrafo", "tipo": "atajo", "tema": "ofimatica", "titulo": "Alinear el parrafo a la izquierda, centro o derecha", "cuerpo": "Ctrl+L alinea a la izquierda, Ctrl+E centra y Ctrl+R alinea a la derecha. Ctrl+J justifica el parrafo a ambos margenes.", "claves": ["word", "alinear", "centrar", "justificar", "parrafo"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-buscar-reemplazar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Buscar y reemplazar texto", "cuerpo": "Ctrl+F abre Buscar y Ctrl+H abre Buscar y reemplazar, con la opción Replace All para cambiar todas las apariciones. Ctrl+G va a una página o sección concreta.", "claves": ["word", "buscar", "reemplazar", "ctrl+h", "cambiar texto"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-salto-pagina", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar un salto de página con Ctrl+Enter", "cuerpo": "Ctrl+Enter mete un salto de página en el cursor sin dejar párrafos vacios. Un salto de sección se pone en Layout > Breaks > Next Page.", "claves": ["word", "salto de página", "ctrl+enter", "sección"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-insertar-tabla", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar una tabla y moverse entre celdas", "cuerpo": "Insert tab > Table: se elige el número de columnas y filas y la tabla queda en el cursor. Dentro de la tabla, Tab pasa a la celda siguiente y en la última celda agrega una fila nueva.", "claves": ["word", "tabla", "insertar tabla", "filas", "columnas"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-insertar-imagen", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar una imagen y ajustar como se acomoda", "cuerpo": "Insert tab > Pictures > This Device elige el archivo y lo inserta en el cursor. Al seleccionarla, Layout Options (el icono junto a la imagen) define si va en línea con el texto, cuadrado, detras o delante.", "claves": ["word", "imagen", "foto", "insertar imagen", "ajustar texto"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-estilos", "tipo": "hecho", "tema": "ofimatica", "titulo": "Aplicar estilos de titulo para que el documento tenga estructura", "cuerpo": "Home tab > Styles: clic en Heading 1, Heading 2 o Title para dar jerarquia al documento. Los estilos son lo que permite generar después el índice automatico y el panel de navegación.", "claves": ["word", "estilos", "titulo", "heading", "formato"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-indice", "tipo": "hecho", "tema": "ofimatica", "titulo": "Generar un índice automatico", "cuerpo": "References tab > Table of Contents > automático Table 1 arma el índice con los titulos del documento. Si el texto cambio, se actualiza con clic derecho sobre el índice > Update Field.", "claves": ["word", "índice", "tabla de contenido", "references"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-margenes", "tipo": "hecho", "tema": "ofimatica", "titulo": "Margenes y orientación de la página", "cuerpo": "Layout tab > Margins elige Normal, Narrow o Custom Margins; Layout > Orientation cambia entre vertical y horizontal. Si solo una sección debe cambiar, primero se inserta un salto de sección.", "claves": ["word", "margenes", "orientación", "horizontal", "página"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-numeracion-paginas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Numerar páginas", "cuerpo": "Insert tab > Page Number elige posición (arriba, abajo, margenes) y formato. Para que la primera página no lleve número se marca Different First Page en Header & Footer.", "claves": ["word", "número de página", "numeración", "páginas"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-encabezado-pie", "tipo": "hecho", "tema": "ofimatica", "titulo": "Encabezado y pie de página", "cuerpo": "Insert tab > Header o Footer agrega el área y se escribe ahí; doble clic en el borde superior de la hoja también la abre. Esc vuelve al cuerpo del documento.", "claves": ["word", "encabezado", "pie de página", "header", "footer"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-control-cambios", "tipo": "hecho", "tema": "ofimatica", "titulo": "Control de cambios para revisar sin borrar", "cuerpo": "Review tab > Track Changes deja marcado cada cambio; Ctrl+Shift+E lo prende y apaga. Con Accept o Reject se resuelve cada marca y con All Markup se ve el texto original y el nuevo.", "claves": ["word", "control de cambios", "track changes", "revisar", "marcas"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-comentarios", "tipo": "hecho", "tema": "ofimatica", "titulo": "Comentarios al margen", "cuerpo": "Review tab > New Comment agrega un comentario sobre el texto seleccionado. Reply contesta dentro del mismo hilo y Resolve lo cierra sin borrarlo.", "claves": ["word", "comentarios", "notas", "review"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-ortografia", "tipo": "hecho", "tema": "ofimatica", "titulo": "Revisar ortografia con F7", "cuerpo": "F7 abre el revisor de ortografia y gramatica desde el cursor. El subrayado rojo es ortografia y el azul es gramatica o estilo; clic derecho sobre la palabra da las sugerencias.", "claves": ["word", "ortografia", "revisar", "f7", "gramatica"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-combinar-correspondencia", "tipo": "hecho", "tema": "ofimatica", "titulo": "Combinar correspondencia para cartas o etiquetas", "cuerpo": "Mailings tab > Start Mail Merge elige Letters, Envelopes o Labels; Select Recipients conecta una lista de Excel o Access. Insert Merge Field mete los campos y Finish & Merge genera un documento por registro.", "claves": ["word", "combinar correspondencia", "mail merge", "etiquetas", "cartas"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-exportar-pdf", "tipo": "hecho", "tema": "ofimatica", "titulo": "Guardar como PDF", "cuerpo": "File > Export > Create PDF/XPS crea el PDF con el nombre y la carpeta que se elija. Si el PDF lleva formularios o marcadores, se revisan en Options antes de publicar.", "claves": ["word", "pdf", "exportar", "guardar pdf"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "word-vistas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Cambiar entre vista de impresión, lectura y borrador", "cuerpo": "View tab > Views cambia entre Print Layout, Read Mode, Web Layout y Draft. Read Mode es la comoda para revisar y Print Layout es la que muestra margenes y saltos reales.", "claves": ["word", "vistas", "lectura", "borrador", "print layout"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/word/keyboard-shortcuts-in-word", "probado": false, "app": "Word"},
  {"id": "excel-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "pestañas de Excel y sus atajos Alt", "cuerpo": "Las pestañas son File, Home, Insert, Page Layout, Formulas, Data, Review y View; Alt+H va a Home, Alt+N a Insert, Alt+M a Formulas, Alt+A a Data y Alt+W a View. Alt+Q lleva al cuadro de búsqueda de la cinta.", "claves": ["excel", "cinta", "pestañas", "atajos", "ribbon"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-atajo-navegar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Moverse por la hoja con Ctrl y las flechas", "cuerpo": "Ctrl+flecha salta al borde del bloque de datos en esa dirección y Ctrl+Home va a A1; Ctrl+End va a la última celda usada. Es la forma rápida de llegar al final de una tabla larga sin scroll.", "claves": ["excel", "navegar", "ctrl+flechas", "ir al final", "celda"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-atajo-seleccionar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Seleccionar rangos con Ctrl+Shift+flechas", "cuerpo": "Ctrl+Shift+flecha extiende la selección hasta el borde del bloque y Ctrl+Shift+End hasta la última celda usada. Shift+flecha selecciona celda por celda.", "claves": ["excel", "seleccionar", "rango", "ctrl+shift"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-editar-celda", "tipo": "atajo", "tema": "ofimatica", "titulo": "Editar dentro de la celda con F2", "cuerpo": "F2 pone el cursor dentro de la celda activa para corregir texto sin reescribirla. Enter confirma y Esc cancela; escribir directamente reemplaza el contenido.", "claves": ["excel", "editar celda", "f2", "corregir"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-atajo-ctrl-enter", "tipo": "atajo", "tema": "ofimatica", "titulo": "Llenar toda la selección con Ctrl+Enter", "cuerpo": "Con varias celdas seleccionadas, Ctrl+Enter escribe lo mismo en todas a la vez. Ctrl+D llena hacia abajo y Ctrl+R hacia la derecha copiando la primera celda.", "claves": ["excel", "llenar", "ctrl+enter", "repetir", "copiar abajo"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-formula-suma", "tipo": "hecho", "tema": "ofimatica", "titulo": "Sumar un rango con SUMA o AutoSum", "cuerpo": "Se escribe =SUM(A1:A10) y Enter; en espanol la función es =SUMA(A1:A10). El botón AutoSum de Home > Editing suma automáticamente el rango contiguo que detecta arriba o a la izquierda.", "claves": ["excel", "suma", "sum", "autosuma", "total"], "prioridad": 9, "fuente": "https://support.microsoft.com/en-us/excel/excel-functions-alphabetical", "probado": false, "app": "Excel"},
  {"id": "excel-referencia-absoluta", "tipo": "hecho", "tema": "ofimatica", "titulo": "Fijar una celda con F4 y los signos de peso", "cuerpo": "Al escribir una formula, F4 alterna entre A1, $A$1, A$1 y $A1: el signo $ fija columna, fila o ambas al copiar la formula. Es lo que evita que un rango se mueva al arrastrar la formula hacia abajo.", "claves": ["excel", "referencia absoluta", "f4", "dolar", "fijar celda"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-funcion-si", "tipo": "hecho", "tema": "ofimatica", "titulo": "Condicional SI para decidir dentro de la formula", "cuerpo": "=IF(condición, valor_si_verdadero, valor_si_falso) devuelve un resultado u otro; en espanol =SI(A1>10,\"Alto\",\"Bajo\"). Se pueden anidar varios SI o usar IFS cuando hay más de dos casos.", "claves": ["excel", "si", "if", "condicional", "formula"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/excel/excel-functions-alphabetical", "probado": false, "app": "Excel"},
  {"id": "excel-funcion-buscarv", "tipo": "hecho", "tema": "ofimatica", "titulo": "BUSCARV para traer un dato de otra tabla", "cuerpo": "=VLOOKUP(valor_buscado, rango, numero_de_columna, FALSE) busca en la primera columna del rango y devuelve el dato de otra columna; en espanol =BUSCARV(...). El último argumento en FALSE (FALSO) exige coincidencia exacta y es el que casi siempre se necesita.", "claves": ["excel", "buscarv", "vlookup", "buscar dato", "tabla"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/excel/excel-functions-alphabetical", "probado": false, "app": "Excel"},
  {"id": "excel-funcion-buscarx", "tipo": "hecho", "tema": "ofimatica", "titulo": "BUSCARX busca en cualquier dirección", "cuerpo": "=XLOOKUP(valor, rango_busqueda, rango_resultado) encuentra el valor aunque la columna clave no sea la primera, y no se rompe si insertan columnas. Es la sustituta moderna de BUSCARV en Excel 365.", "claves": ["excel", "buscarx", "xlookup", "buscar", "columna"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/excel/excel-functions-alphabetical", "probado": false, "app": "Excel"},
  {"id": "excel-funcion-contar-si", "tipo": "hecho", "tema": "ofimatica", "titulo": "CONTAR.SI cuenta cuantas veces se cumple una condición", "cuerpo": "=COUNTIF(rango, criterio) cuenta las celdas que cumplen el criterio, por ejemplo =COUNTIF(B2:B100,\">100\"). Con SUMIF se suman los valores que cumplen la condición en lugar de contarlos.", "claves": ["excel", "contar.si", "countif", "contar", "sumar si"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/excel/excel-functions-alphabetical", "probado": false, "app": "Excel"},
  {"id": "excel-formato-numero", "tipo": "hecho", "tema": "ofimatica", "titulo": "Formato de número: moneda, porcentaje y decimales", "cuerpo": "Home tab > Number: los botones de moneda, porcentaje y el selector de decimales cambian como se muestra el número sin tocar su valor. Ctrl+1 abre Format Cells para elegir formato, alineación y bordes en un solo diálogo.", "claves": ["excel", "formato", "moneda", "porcentaje", "decimales"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-formato-condicional", "tipo": "hecho", "tema": "ofimatica", "titulo": "Formato condicional para resaltar datos", "cuerpo": "Home tab > Conditional Formatting > Highlight Cells Rules resalta valores mayores, menores, duplicados o con texto. Con Data Bars y Color Scales se ve la magnitud de un vistazo, y con Manage Rules se editan o borran.", "claves": ["excel", "formato condicional", "resaltar", "reglas", "colores"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-tabla-excel", "tipo": "hecho", "tema": "ofimatica", "titulo": "Convertir el rango en tabla con Ctrl+T", "cuerpo": "Ctrl+T o Insert tab > Table convierte el rango en tabla con filtros y encabezado. La ventaja es que las formulas y los gráficos crecen solos cuando se agregan filas.", "claves": ["excel", "tabla", "ctrl+t", "insertar tabla", "filtros"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-tabla-dinamica", "tipo": "hecho", "tema": "ofimatica", "titulo": "Tabla dinámica para resumir datos", "cuerpo": "Insert tab > PivotTable pide el rango y donde ponerla; luego se arrastran campos a Rows, Columns, Values y Filters. Con Refresh se actualiza cuando cambian los datos de origen.", "claves": ["excel", "tabla dinámica", "pivottable", "resumen", "informe"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-grafico", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar un grafico desde la selección", "cuerpo": "Se selecciona el rango con encabezados y Insert tab > Charts elige columnas, líneas o pastel. Con Chart Design > Switch Row/Column se corrige si Excel tomo filas donde iban columnas.", "claves": ["excel", "grafico", "chart", "barras", "pastel"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-ordenar-filtrar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Ordenar y filtrar datos", "cuerpo": "Data tab > Sort ordena por una o varias columnas; Filter pone flechas en los encabezados y Ctrl+Shift+L lo prende o apaga. En una tabla, el filtro ya viene puesto.", "claves": ["excel", "ordenar", "filtrar", "filtro", "sort"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-inmovilizar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Inmovilizar filas y columnas con Freeze Panes", "cuerpo": "View tab > Freeze Panes > Freeze Top Row deja fijo el encabezado al bajar; Freeze First Column deja fija la primera columna. Para fijar ambas se selecciona la celda siguiente y se elige Freeze Panes.", "claves": ["excel", "inmovilizar", "freeze", "encabezado fijo", "paneles"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-hojas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Agregar, renombrar y mover hojas", "cuerpo": "Shift+F11 inserta una hoja nueva; doble clic en la pestaña la renombra. Clic derecho en la pestaña da Move or Copy para reordenar o duplicar la hoja.", "claves": ["excel", "hojas", "pestañas", "agregar hoja", "renombrar"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-pegado-especial", "tipo": "hecho", "tema": "ofimatica", "titulo": "Pegado especial: solo valores, formato o transponer", "cuerpo": "Ctrl+Alt+V abre Paste Special: Values pega solo el resultado sin formula, Formats solo el formato y Transpose gira filas por columnas. Es la salida cuando al pegar se rompen las formulas o los formatos.", "claves": ["excel", "pegado especial", "valores", "transponer", "ctrl+alt+v"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-ocultar-filas", "tipo": "atajo", "tema": "ofimatica", "titulo": "Ocultar filas y columnas con Ctrl+9 y Ctrl+0", "cuerpo": "Ctrl+9 esconde las filas seleccionadas y Ctrl+0 las columnas. Para mostrarlas se selecciona el rango alrededor y se usa Format > Hide & Unhide > Unhide Rows.", "claves": ["excel", "ocultar filas", "ocultar columnas", "ctrl+9", "ctrl+0"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-imprimir", "tipo": "hecho", "tema": "ofimatica", "titulo": "Preparar la hoja para imprimir", "cuerpo": "Page Layout tab > Print área > Set Print área fija que se imprime y Page Setup ajusta orientación, escala y encabezados. Ctrl+P muestra la vista previa antes de mandar a la impresora.", "claves": ["excel", "imprimir", "área de impresión", "page setup", "pdf"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "excel-error-alinear-columnas", "tipo": "error", "tema": "ofimatica", "titulo": "### en la celda: la columna es muy angosta", "cuerpo": "Cuando aparece ### el número no cabe en el ancho de la columna: se ensancha con doble clic en el borde del encabezado o con Format > AutoFit Column Width. Si el ### sale en una fecha o un número negativo, casi siempre es solo ancho, no un error de formula.", "claves": ["excel", "###", "error", "columna angosta", "no se ve el número"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/excel/keyboard-shortcuts-in-excel", "probado": false, "app": "Excel"},
  {"id": "powerpoint-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "pestañas de PowerPoint", "cuerpo": "Las pestañas son File, Home, Insert, Draw, Design, Transitions, Animations, Slide Show, Review y View. El panel izquierdo lista las diapositivas y el derecho cambia según lo seleccionado (Formato de forma, Formato de imagen, animación).", "claves": ["powerpoint", "cinta", "pestañas", "diapositivas", "interfaz"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-nueva-diapositiva", "tipo": "atajo", "tema": "ofimatica", "titulo": "Agregar una diapositiva con Ctrl+M", "cuerpo": "Ctrl+M inserta una diapositiva nueva después de la actual con el mismo diseno. En Home tab > New Slide se elige el diseno (titulo, dos contenidos, en blanco) desde el desplegable.", "claves": ["powerpoint", "nueva diapositiva", "ctrl+m", "agregar slide"], "prioridad": 9, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-guardar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Guardar y guardar como en PowerPoint", "cuerpo": "Ctrl+S guarda la presentación y Ctrl+Shift+S abre Save As para cambiar nombre, carpeta o formato (.pptx, .pdf, .ppt). El formato .pptx es el normal; .ppt solo si se abre en versiones muy viejas.", "claves": ["powerpoint", "guardar", "guardar como", "pptx"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-presentar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Presentar con F5 y salir con Esc", "cuerpo": "F5 arranca la presentación desde el principio y Esc la termina. Shift+F5 arranca desde la diapositiva actual, útil para probar una diapositiva sin recorrer todo.", "claves": ["powerpoint", "presentar", "f5", "diapositiva", "slide show"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-duplicar-diapositiva", "tipo": "atajo", "tema": "ofimatica", "titulo": "Duplicar una diapositiva con Ctrl+Shift+D", "cuerpo": "Ctrl+Shift+D copia la diapositiva seleccionada justo debajo, con todo y formato. Es más rápido que copiar y pegar cuando se repite el mismo diseno varias veces.", "claves": ["powerpoint", "duplicar", "diapositiva", "ctrl+shift+d"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-copiar-formato", "tipo": "atajo", "tema": "ofimatica", "titulo": "Copiar y pegar formato de texto u objeto", "cuerpo": "Ctrl+Shift+C copia el formato del objeto seleccionado y Ctrl+Shift+V lo aplica al siguiente. Para animaciones, Alt+Shift+C y Alt+Shift+V copian y pegan el Animation Painter.", "claves": ["powerpoint", "copiar formato", "formato", "animación", "ctrl+shift+c"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-patron", "tipo": "hecho", "tema": "ofimatica", "titulo": "Slide Master: cambiar todo el diseno de una vez", "cuerpo": "View tab > Slide Master abre el patrón: lo que se cambia ahí (logos, titulos, pies) se aplica a todas las diapositivas que usan ese diseno. Para salir se usa Close Master View.", "claves": ["powerpoint", "patrón", "slide master", "diseno", "plantilla"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-temas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Cambiar el tema y las variantes de color", "cuerpo": "Design tab > Themes aplica un conjunto de colores, fuentes y fondos a toda la presentación. Variants cambia la paleta del mismo tema y Format Background ajusta el fondo de las diapositivas seleccionadas.", "claves": ["powerpoint", "tema", "themes", "colores", "fondo"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-transiciones", "tipo": "hecho", "tema": "ofimatica", "titulo": "Transiciones entre diapositivas", "cuerpo": "Transitions tab elige el efecto (Fade, Push, Wipe), la duración y si avanza al hacer clic o solo. Apply To All copia la misma transición a toda la presentación; una transición distinta en cada slide se ve amateur.", "claves": ["powerpoint", "transiciones", "efecto", "duración", "pasar diapositiva"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-animaciones", "tipo": "hecho", "tema": "ofimatica", "titulo": "Animar objetos dentro de una diapositiva", "cuerpo": "Animations tab > Add Animation elige Entrance, Emphasis, Exit o Motion Paths para el objeto seleccionado. En el Animation Pane se ordenan, se ponen con clic o automaticas y se ajusta el tiempo.", "claves": ["powerpoint", "animación", "animar", "objeto", "efecto"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-imagen", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar imágenes y recortarlas", "cuerpo": "Insert tab > Pictures > This Device pone la imagen en la diapositiva; Picture Format > Crop recorta y Compress Pictures baja el peso. Con Format Picture se ajusta transparencia y tamaño exacto.", "claves": ["powerpoint", "imagen", "foto", "recortar", "insertar"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-formas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Formas, cuadros de texto y líneas", "cuerpo": "Insert tab > Shapes dibuja rectangulos, flechas y llamadas; Insert > Text Box agrega texto suelto. Mantener Shift mientras se arrastra deja cuadrados y circulos perfectos y líneas rectas.", "claves": ["powerpoint", "formas", "shapes", "cuadro de texto", "flecha"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-tabla", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar una tabla en la diapositiva", "cuerpo": "Insert tab > Table elige filas y columnas y la tabla se edita en la diapositiva. Para datos largos conviene pegarlos desde Excel con Paste Special > Keep Source Formatting.", "claves": ["powerpoint", "tabla", "insertar tabla", "filas"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-grafico", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar un grafico con datos", "cuerpo": "Insert tab > Chart elige el tipo y abre una hoja de Excel para capturar los datos. Al cerrar la hoja, el grafico queda ligado a esos datos y se actualiza con Edit Data.", "claves": ["powerpoint", "grafico", "chart", "datos", "barras"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-notas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Notas del presentador", "cuerpo": "View tab > Notes Page permite escribir lo que solo ve el presentador; en Slide Show > Presenter View se ven las notas, el cronometro y la siguiente diapositiva. Las notas no salen en la presentación ni en el PDF si no se piden.", "claves": ["powerpoint", "notas", "presentador", "presenter view"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-agrupar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Agrupar y desagrupar objetos", "cuerpo": "Ctrl+G agrupa los objetos seleccionados y Ctrl+Shift+G los desagrupa; Ctrl+Shift+J vuelve a agrupar. Agrupar sirve para mover o escalar varios elementos como uno solo.", "claves": ["powerpoint", "agrupar", "objetos", "ctrl+g", "desagrupar"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "powerpoint-exportar-pdf", "tipo": "hecho", "tema": "ofimatica", "titulo": "Exportar la presentación a PDF", "cuerpo": "File > Export > Create PDF/XPS genera el PDF con una diapositiva por página. Si se quieren varias por hoja, se elige Print > Full Page Slides y se ajusta en las opciones de impresión antes de guardar como PDF.", "claves": ["powerpoint", "pdf", "exportar", "imprimir"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/powerpoint/use-keyboard-shortcuts-to-create-powerpoint-presentations", "probado": false, "app": "PowerPoint"},
  {"id": "outlook-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "Las vistas de Outlook y sus atajos", "cuerpo": "Outlook tiene Mail, Calendar, People y Tasks; Ctrl+1 va a correo y Ctrl+2 al calendario. El panel izquierdo muestra las carpetas y el botón ? abre la lista completa de atajos.", "claves": ["outlook", "interfaz", "correo", "calendario", "carpetas"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-nuevo-correo", "tipo": "atajo", "tema": "ofimatica", "titulo": "Escribir un correo nuevo con Ctrl+N", "cuerpo": "Ctrl+N abre un mensaje nuevo desde cualquier vista de correo. En el mensaje, Ctrl+Enter lo envia si esa opción está activada y Ctrl+K convierte el texto seleccionado en enlace.", "claves": ["outlook", "nuevo correo", "escribir", "ctrl+n", "mensaje"], "prioridad": 9, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-responder", "tipo": "hecho", "tema": "ofimatica", "titulo": "Responder, responder a todos y reenviar", "cuerpo": "Ctrl+R responde al remitente, Ctrl+Shift+R responde a todos y Ctrl+F reenvia. Responder a todos incluye a los CC, así que conviene revisar los destinatarios antes de enviar.", "claves": ["outlook", "responder", "reenviar", "todos", "cc"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-adjuntar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Adjuntar archivos a un correo", "cuerpo": "En el mensaje, Insert tab > Attach File (o el clip) abre el explorador y adjunta el archivo. Si el archivo está en OneDrive se puede elegir Share a link en lugar de adjuntarlo, para no llenar el buzon.", "claves": ["outlook", "adjuntar", "archivo", "attachment", "clip"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-carpetas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Crear carpetas y mover correos", "cuerpo": "Clic derecho sobre el buzon o sobre una carpeta > New Folder crea la carpeta; arrastrar el correo la mueve. Con Move (o Ctrl+Shift+V) se elige la carpeta destino sin arrastrar.", "claves": ["outlook", "carpetas", "mover correo", "organizar"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-buscar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Buscar correos", "cuerpo": "La caja de búsqueda arriba del panel de mensajes busca en la carpeta actual o en todo el buzon; From:, To:, Subject: y hasattachments:true filtran la búsqueda. Enter ejecuta y Esc limpia.", "claves": ["outlook", "buscar", "search", "filtrar", "correo"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-firmas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Firmas de correo", "cuerpo": "File > Options > Mail > Signatures crea la firma y elige cuando se inserta (mensajes nuevos, respuestas o ambos). La firma puede llevar texto, imagen y enlaces; se cambia por buzon cuando hay varias cuentas.", "claves": ["outlook", "firma", "signature", "firma de correo"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-reglas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Reglas para ordenar el correo solo", "cuerpo": "Home tab > Rules > Manage Rules & Alerts crea una regla: si el asunto o el remitente coincide, mover a una carpeta, marcar o reenviar. Se puede aplicar a los mensajes que ya están en la bandeja al crearla.", "claves": ["outlook", "reglas", "rules", "filtrar correo", "automatico"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-leido-no-leido", "tipo": "atajo", "tema": "ofimatica", "titulo": "Marcar como leido o no leido", "cuerpo": "Ctrl+Q marca el mensaje como leido y Ctrl+U como no leido. Con la vista de lectura activa, el mensaje se marca leido solo al abrirlo; eso se cambia en View > Reading Pane > Options.", "claves": ["outlook", "leido", "no leido", "ctrl+q", "ctrl+u"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-marcar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Marcar un correo para seguimiento con Insert", "cuerpo": "La tecla Insert pone o quita la bandera de seguimiento al mensaje seleccionado. La bandera con fecha aparece en la lista de tareas y en el panel To-Do.", "claves": ["outlook", "marcar", "bandera", "seguimiento", "insert"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-eliminar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Borrar y borrar definitivamente", "cuerpo": "Delete manda el mensaje a Deleted Items; Shift+Delete lo borra sin pasar por la papelera y no se puede recuperar. Ctrl+Z deshace el borrado mientras no se vacie la papelera.", "claves": ["outlook", "borrar", "eliminar", "shift+delete", "papelera"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-categorias", "tipo": "hecho", "tema": "ofimatica", "titulo": "categorías de color para clasificar correo", "cuerpo": "Clic derecho en el mensaje > Categorize elige un color con nombre (trabajo, cliente, pendiente). Las categorías se pueden filtrar y sirven igual en el calendario.", "claves": ["outlook", "categorías", "colores", "clasificar"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-cita-calendario", "tipo": "hecho", "tema": "ofimatica", "titulo": "Crear una cita o una reunion", "cuerpo": "En Calendar, Ctrl+N crea una cita; New Meeting invita a personas y pide sala. En la cita se fijan fecha, hora, recordatorio y si es recurrente.", "claves": ["outlook", "calendario", "cita", "reunion", "invitar"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-fuera-oficina", "tipo": "hecho", "tema": "ofimatica", "titulo": "Respuesta automatica de ausencia", "cuerpo": "File > automático Replies (Out of Office) activa la respuesta automatica con fechas y mensaje distinto para dentro y fuera de la organización. Se apaga sola al terminar la fecha o a mano al volver.", "claves": ["outlook", "fuera de oficina", "ausencia", "automatica", "vacaciones"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "outlook-atajo-interrogacion", "tipo": "atajo", "tema": "ofimatica", "titulo": "La tecla ? muestra todos los atajos de Outlook", "cuerpo": "Con el foco en el correo, la tecla ? abre la ventana con la lista completa de atajos. ahí se ven los de correo, calendario y contactos, y se pueden imprimir.", "claves": ["outlook", "atajos", "tecla interrogacion", "ayuda"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/outlook/keyboard-shortcuts-for-outlook", "probado": false, "app": "Outlook"},
  {"id": "access-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "Access: Navigation Pane y pestañas", "cuerpo": "La Navigation Pane a la izquierda lista tablas, consultas, formularios e informes; F11 la muestra u oculta. Las pestañas son File, Home, Create, External Data y Database Tools.", "claves": ["access", "interfaz", "navigation pane", "tablas", "pestañas"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-crear-tabla", "tipo": "hecho", "tema": "ofimatica", "titulo": "Crear una tabla en Access", "cuerpo": "Create tab > Table abre una tabla vacia con el campo ID y un campo nuevo; al guardar se le pone nombre. Para definir tipos y propiedades se pasa a Design View con clic derecho en la pestaña de la tabla.", "claves": ["access", "tabla", "crear tabla", "campos", "diseno"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-consulta", "tipo": "hecho", "tema": "ofimatica", "titulo": "Crear una consulta con Query Design", "cuerpo": "Create tab > Query Design elige la tabla, arrastra los campos a la cuadricula y pone criterios en la fila Criteria. Run (!) muestra el resultado y Save guarda la consulta con nombre.", "claves": ["access", "consulta", "query", "criterios", "filtrar"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-formulario", "tipo": "hecho", "tema": "ofimatica", "titulo": "Generar un formulario para capturar datos", "cuerpo": "Con la tabla seleccionada, Create tab > Form genera un formulario con todos los campos y botones de navegación. En Design View se quitan campos, se reordenan y se cambia el titulo.", "claves": ["access", "formulario", "form", "capturar", "registros"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-informe", "tipo": "hecho", "tema": "ofimatica", "titulo": "Generar un informe imprimible", "cuerpo": "Con la tabla o consulta seleccionada, Create tab > Report crea el informe con encabezado y totales basicos. En Design View o Layout View se ajustan campos, agrupaciones y orden.", "claves": ["access", "informe", "report", "imprimir", "reporte"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-importar-excel", "tipo": "hecho", "tema": "ofimatica", "titulo": "Importar datos de Excel a Access", "cuerpo": "External Data tab > Excel abre el asistente: se elige el archivo, la hoja y si se importa a una tabla nueva o se agrega a una existente. Al final se puede guardar el paso como importación reutilizable.", "claves": ["access", "importar", "excel", "datos", "tabla"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-relaciones", "tipo": "hecho", "tema": "ofimatica", "titulo": "Definir relaciones entre tablas", "cuerpo": "Database Tools tab > Relationships arrastra el campo clave de una tabla sobre el de la otra y marca Enforce Referential Integrity. Sin relaciones, las consultas no pueden unir tablas de forma confiable.", "claves": ["access", "relaciones", "relationships", "clave", "integridad"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-guardar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Guardar objetos con Ctrl+S", "cuerpo": "Ctrl+S guarda la tabla, consulta, formulario o informe activo. F12 abre Save As para guardar el objeto con otro nombre o como otro tipo.", "claves": ["access", "guardar", "ctrl+s", "save as"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-buscar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Buscar y reemplazar dentro de una tabla", "cuerpo": "Ctrl+F abre Find en la vista de hoja de datos y busca en el campo activo; Ctrl+H abre Replace. Con F5 se salta a un número de registro en la hoja de datos.", "claves": ["access", "buscar", "reemplazar", "ctrl+f", "registro"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "gdocs-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "Menus de Google Docs y guardado automatico", "cuerpo": "Los menus son File, Edit, View, Insert, Format, Tools, Extensions y Help; Ctrl+/ muestra la lista de atajos. Todo se guarda solo en Drive y el estado aparece junto al nombre del archivo (Guardado en Drive o Guardando).", "claves": ["google docs", "docs", "menus", "interfaz", "guardado automatico"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-compartir", "tipo": "hecho", "tema": "ofimatica", "titulo": "Compartir un documento de Docs", "cuerpo": "El botón Share abre el cuadro para agregar personas por correo y elegir si pueden ver, comentar o editar. Con Get link se comparte por enlace y se define si es restringido o cualquiera con el enlace.", "claves": ["google docs", "compartir", "share", "permisos", "enlace"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-formato-texto", "tipo": "atajo", "tema": "ofimatica", "titulo": "Negrita, cursiva y subrayado en Docs", "cuerpo": "Ctrl+B, Ctrl+I y Ctrl+U aplican negrita, cursiva y subrayado a la selección. Ctrl+Shift+V pega sin formato, que es lo que evita traer letras y colores de una página web.", "claves": ["google docs", "negrita", "cursiva", "formato", "pegar sin formato"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-estilos", "tipo": "hecho", "tema": "ofimatica", "titulo": "Estilos de parrafo y titulos en Docs", "cuerpo": "El desplegable de estilos (a la izquierda de la fuente) aplica Normal text, Title, Heading 1 y 2. Los titulos con estilo son los que arman el índice y el panel de esquema del documento.", "claves": ["google docs", "estilos", "titulos", "heading", "formato"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-indice", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar un índice en Docs", "cuerpo": "Insert > Table of contents arma el índice con los titulos del documento; al hacer clic en una entrada salta a esa sección. Si el texto cambia, se actualiza con el botón de refrescar del índice.", "claves": ["google docs", "índice", "tabla de contenido", "insert"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-tabla", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar y editar una tabla en Docs", "cuerpo": "Insert > Table elige filas y columnas; Tab pasa a la celda siguiente y en la última agrega fila. Clic derecho en una celda permite insertar o borrar filas, columnas y combinar celdas.", "claves": ["google docs", "tabla", "insertar tabla", "filas", "columnas"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-imagen", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar una imagen en Docs", "cuerpo": "Insert > Image > Upload from computer sube el archivo y lo pone en el cursor; también se puede pegar con Ctrl+V. Con las opciones de imagen se elige en línea, ajustar texto o detras del texto.", "claves": ["google docs", "imagen", "foto", "insertar imagen"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-comentarios", "tipo": "atajo", "tema": "ofimatica", "titulo": "Comentarios en Docs con Ctrl+Alt+M", "cuerpo": "Ctrl+Alt+M inserta un comentario sobre el texto seleccionado y lo asigna con @nombre a una persona. Reply contesta el hilo y Resolve lo cierra sin borrarlo.", "claves": ["google docs", "comentarios", "ctrl+alt+m", "notas"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-historial", "tipo": "hecho", "tema": "ofimatica", "titulo": "Historial de versiones y control de cambios", "cuerpo": "File > versión history > See versión history muestra cada versión con autor y hora, y permite restaurar una anterior. Para proponer cambios sin editar se cambia el modo de edición a Suggesting.", "claves": ["google docs", "historial", "versiones", "control de cambios", "sugerencias"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-buscar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Buscar y reemplazar en Docs", "cuerpo": "Ctrl+F abre la búsqueda y Ctrl+H abre buscar y reemplazar, con Replace all para cambiar todas las apariciones. Ctrl+G repite la búsqueda anterior.", "claves": ["google docs", "buscar", "reemplazar", "ctrl+h"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-descargar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Descargar el documento como Word o PDF", "cuerpo": "File > Download elige Microsoft Word (.docx), PDF, texto o HTML. El PDF se genera tal como se ve en pantalla; si se quiere con comentarios, hay que exportarlos antes.", "claves": ["google docs", "descargar", "word", "pdf", "docx"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-salto-pagina", "tipo": "atajo", "tema": "ofimatica", "titulo": "Salto de página con Ctrl+Enter", "cuerpo": "Ctrl+Enter inserta un salto de página en el cursor. Insert > Break > Page break hace lo mismo y además ofrece salto de sección.", "claves": ["google docs", "salto de página", "ctrl+enter"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-encabezado", "tipo": "hecho", "tema": "ofimatica", "titulo": "Encabezado, pie y numeros de página", "cuerpo": "Insert > Headers & footers agrega encabezado o pie y ahí se escribe; con Insert > Page numbers se elige donde va el número. La opción Different first page deja la portada sin número.", "claves": ["google docs", "encabezado", "pie", "número de página"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gdocs-contar-palabras", "tipo": "hecho", "tema": "ofimatica", "titulo": "Contar palabras y caracteres", "cuerpo": "Tools > Word count muestra palabras, caracteres y páginas, y con Display word count while typing queda un contador fijo abajo. Ctrl+Shift+C abre el mismo contador.", "claves": ["google docs", "contar palabras", "word count", "caracteres"], "prioridad": 5, "fuente": "https://support.google.com/docs/answer/179738?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Docs"},
  {"id": "gsheets-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "Menus de Google Sheets y edición en línea", "cuerpo": "Los menus son File, Edit, View, Insert, Format, Data, Tools, Extensions y Help. Cada cambio se guarda solo en Drive y se ve quien más está editando con su cursor de color.", "claves": ["google sheets", "sheets", "menus", "interfaz"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-formula", "tipo": "hecho", "tema": "ofimatica", "titulo": "Escribir formulas y funciones en Sheets", "cuerpo": "Toda formula empieza con = y usa el nombre de función en ingles (=SUM, =IF, =VLOOKUP) aunque la hoja este en espanol. Al escribir = aparece el autocompletado de funciones con la ayuda de argumentos.", "claves": ["google sheets", "formula", "suma", "funciones", "="], "prioridad": 9, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-referencia-absoluta", "tipo": "atajo", "tema": "ofimatica", "titulo": "Fijar celdas con F4 en Sheets", "cuerpo": "Al editar una formula, F4 recorre A1, $A$1, A$1 y $A1 para fijar columna, fila o ambas. Es lo que mantiene un rango fijo al copiar la formula hacia abajo.", "claves": ["google sheets", "referencia absoluta", "f4", "dolar", "fijar"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-formato", "tipo": "hecho", "tema": "ofimatica", "titulo": "Formato de número y de celda en Sheets", "cuerpo": "La barra de herramientas tiene moneda, porcentaje y decimales; Format > Number elige el formato exacto y Format > Conditional formatting resalta valores. Format > Alternating colors deja filas alternadas en una tabla.", "claves": ["google sheets", "formato", "moneda", "porcentaje", "decimales"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-copiar-valores", "tipo": "atajo", "tema": "ofimatica", "titulo": "Pegar solo valores con Ctrl+Shift+V", "cuerpo": "Ctrl+Shift+V pega valores sin formulas ni formato. Es la salida cuando al copiar de otra hoja se rompen las referencias o se pega el formato de origen.", "claves": ["google sheets", "pegar valores", "ctrl+shift+v", "sin formulas"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-llenar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Llenar celdas con Ctrl+Enter, Ctrl+D y Ctrl+R", "cuerpo": "Ctrl+Enter escribe lo mismo en toda la selección; Ctrl+D llena hacia abajo y Ctrl+R hacia la derecha copiando la primera celda. Ctrl+Space selecciona la columna y Shift+Space la fila.", "claves": ["google sheets", "llenar", "ctrl+d", "ctrl+r", "seleccionar columna"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-hojas", "tipo": "atajo", "tema": "ofimatica", "titulo": "Agregar y ordenar hojas", "cuerpo": "Shift+F11 inserta una hoja nueva. Clic derecho en la pestaña permite renombrar, duplicar, mover o copiar a otro archivo.", "claves": ["google sheets", "hojas", "pestañas", "agregar hoja"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-grafico", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar un grafico en Sheets", "cuerpo": "Se selecciona el rango y se usa Insert > Chart; el editor elige el tipo y permite cambiar eje, series y titulos. El grafico se actualiza solo cuando cambian los datos.", "claves": ["google sheets", "grafico", "chart", "barras", "pastel"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-tabla-dinamica", "tipo": "hecho", "tema": "ofimatica", "titulo": "Tabla dinámica en Sheets", "cuerpo": "Insert > Pivot table pide el rango y donde ubicarla; luego se arrastran campos a Rows, Columns, Values y Filters. Con un doble clic en un valor se abre el detalle de esos datos.", "claves": ["google sheets", "tabla dinámica", "pivot", "resumen"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-filtro", "tipo": "hecho", "tema": "ofimatica", "titulo": "Crear filtros y vistas de filtro", "cuerpo": "Data > Create a filter pone flechas en los encabezados; Data > Filter views guarda varias vistas de filtro sin afectar a los demás. El filtro se puede ordenar por color o por valor.", "claves": ["google sheets", "filtro", "filter", "filtrar datos"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-ordenar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Ordenar un rango", "cuerpo": "Data > Sort range ordena por una o varias columnas, con o sin encabezado, y avisa si hay datos alrededor. Para ordenar todo junto conviene seleccionar el rango completo, no una sola columna.", "claves": ["google sheets", "ordenar", "sort", "rango"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-inmovilizar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Inmovilizar filas y columnas", "cuerpo": "View > Freeze fija la fila o columna del cursor (1 row, 1 column o hasta la selección). Es lo que mantiene visible el encabezado al bajar en una tabla larga.", "claves": ["google sheets", "inmovilizar", "freeze", "encabezado"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-descargar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Descargar la hoja como Excel, CSV o PDF", "cuerpo": "File > Download elige Microsoft Excel (.xlsx), CSV, PDF u ODS. El CSV solo guarda la hoja activa y pierde formulas y formato.", "claves": ["google sheets", "descargar", "excel", "csv", "pdf"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gsheets-buscar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Buscar dentro de la hoja", "cuerpo": "Ctrl+F busca en la hoja activa y Ctrl+H reemplaza. La búsqueda de arriba del navegador no ve el contenido de la hoja; hay que usar la de Sheets.", "claves": ["google sheets", "buscar", "ctrl+f", "reemplazar"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/181110?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Sheets"},
  {"id": "gslides-app-cinta", "tipo": "app", "tema": "ofimatica", "titulo": "Menus de Google Slides", "cuerpo": "Los menus son File, Edit, View, Insert, Format, Slide, Arrange, Tools y Help. A la izquierda están las miniaturas de las diapositivas y abajo las notas del presentador.", "claves": ["google slides", "slides", "menus", "interfaz"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-nueva", "tipo": "atajo", "tema": "ofimatica", "titulo": "Nueva diapositiva con Ctrl+M", "cuerpo": "Ctrl+M agrega una diapositiva después de la actual con el mismo diseno. En el desplegable de New slide se elige el diseno (titulo, titulo y contenido, en blanco).", "claves": ["google slides", "nueva diapositiva", "ctrl+m"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-duplicar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Duplicar una diapositiva con Ctrl+D", "cuerpo": "Ctrl+D copia la diapositiva seleccionada justo debajo. Es la forma rápida de repetir el mismo diseno sin volver a armarlo.", "claves": ["google slides", "duplicar", "diapositiva", "ctrl+d"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-presentar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Presentar y usar la vista del presentador", "cuerpo": "El botón Present (o Present > Presenter view) abre la presentación con notas y cronometro en la pantalla del presentador. Con las flechas se avanza y Esc termina.", "claves": ["google slides", "presentar", "presenter view", "notas"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-tema", "tipo": "hecho", "tema": "ofimatica", "titulo": "Cambiar el tema de la presentación", "cuerpo": "Slide > Change theme aplica colores y fuentes a todas las diapositivas; Slide > Edit theme abre el editor de disenos para ajustar los patrones. Los cambios del tema se aplican a las diapositivas que usan ese diseno.", "claves": ["google slides", "tema", "theme", "plantilla", "diseno"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-transiciones", "tipo": "hecho", "tema": "ofimatica", "titulo": "Transiciones y animaciones en Slides", "cuerpo": "Slide > Transition elige el efecto y la velocidad de la diapositiva; Insert > Animation anima objetos dentro de la diapositiva. Las animaciones se ordenan y se ponen al hacer clic o automaticas.", "claves": ["google slides", "transiciones", "animación", "efecto"], "prioridad": 7, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-imagen", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar imágenes en Slides", "cuerpo": "Insert > Image elige subir desde la computadora, buscar en la web o tomar de Drive y Photos. Con Crop se recorta y con Format options se ajusta transparencia y tamaño.", "claves": ["google slides", "imagen", "foto", "insertar"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-formas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Formas, líneas y cuadros de texto", "cuerpo": "Insert > Shape dibuja rectangulos, flechas y llamadas; Insert > Text box agrega texto suelto y Insert > Line traza líneas y conectores. Shift mantiene proporciones al arrastrar.", "claves": ["google slides", "formas", "shape", "cuadro de texto", "línea"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-tabla", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar una tabla en Slides", "cuerpo": "Insert > Table elige filas y columnas; clic derecho en una celda permite insertar o borrar filas y columnas. Para datos de una hoja conviene pegar con Ctrl+V y elegir Link to spreadsheet.", "claves": ["google slides", "tabla", "insertar tabla"], "prioridad": 5, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-descargar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Descargar la presentación como PowerPoint o PDF", "cuerpo": "File > Download elige Microsoft PowerPoint (.pptx) o PDF Document. Si hay videos insertados, el PDF no los lleva y el pptx los deja enlazados.", "claves": ["google slides", "descargar", "pptx", "pdf", "powerpoint"], "prioridad": 8, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-copiar-formato", "tipo": "atajo", "tema": "ofimatica", "titulo": "Copiar y pegar formato de texto", "cuerpo": "Ctrl+Alt+C copia el formato del texto u objeto seleccionado y Ctrl+Alt+V lo aplica al siguiente. Es el pincel de formato de Slides.", "claves": ["google slides", "copiar formato", "pincel", "ctrl+alt+c"], "prioridad": 5, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gmail-app-atajos", "tipo": "app", "tema": "ofimatica", "titulo": "Activar los atajos de teclado de Gmail", "cuerpo": "Los atajos vienen apagados: Settings > See all settings > General > Keyboard shortcuts on, y se guardan al final de la página. Con ellos activos, ? abre la lista completa y cada letra ejecuta una acción.", "claves": ["gmail", "atajos", "activar", "settings", "teclado"], "prioridad": 8, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-redactar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Redactar un correo con la tecla C", "cuerpo": "Con los atajos activos, C abre el cuadro de redacción. Ctrl+Enter envia (si está permitido) y Ctrl+Shift+C agrega CC y Ctrl+Shift+B agrega BCC.", "claves": ["gmail", "redactar", "nuevo correo", "c", "cc", "bcc"], "prioridad": 9, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-responder", "tipo": "atajo", "tema": "ofimatica", "titulo": "Responder y responder a todos", "cuerpo": "R responde al remitente y A responde a todos; F reenvia. Conviene mirar los destinatarios antes de enviar cuando se responde a todos, porque entran los CC.", "claves": ["gmail", "responder", "todos", "reenviar", "a", "f"], "prioridad": 8, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-archivar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Archivar con E y eliminar con #", "cuerpo": "E archiva el correo abierto o seleccionado (sale de la bandeja y queda en All Mail) y # lo manda a la basura. Shift+3 borra definitivamente lo que ya está en la basura.", "claves": ["gmail", "archivar", "eliminar", "e", "#"], "prioridad": 8, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-buscar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Buscar correos con / y operadores", "cuerpo": "/ pone el cursor en la búsqueda; from:, to:, subject:, has:attachment y older_than:30d filtran. La búsqueda de Gmail encuentra texto dentro de los adjuntos cuando están indexados.", "claves": ["gmail", "buscar", "/", "from", "has:attachment"], "prioridad": 8, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-adjuntar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Adjuntar archivos o enlaces de Drive", "cuerpo": "En la redacción, el clip adjunta archivos de la computadora y el icono de Drive inserta archivos de Drive como enlace. Gmail avisa si el archivo pasa de 25 MB y sugiere subirlo a Drive.", "claves": ["gmail", "adjuntar", "archivo", "drive", "25 mb"], "prioridad": 8, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-firma", "tipo": "hecho", "tema": "ofimatica", "titulo": "Crear la firma de correo", "cuerpo": "Settings > See all settings > General > Signature crea la firma por cuenta y elige si va en mensajes nuevos y en respuestas. Si hay varias cuentas, cada una tiene su propia firma.", "claves": ["gmail", "firma", "signature", "correo"], "prioridad": 7, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-filtros", "tipo": "hecho", "tema": "ofimatica", "titulo": "Filtros para ordenar el correo", "cuerpo": "Settings > Filters and Blocked Addresses > Create a new filter define remitente, asunto o palabras y luego la acción: etiquetar, archivar, marcar como leido o reenviar. Se puede aplicar también a los correos que ya existen.", "claves": ["gmail", "filtros", "filtrar", "etiquetas", "reglas"], "prioridad": 7, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-etiquetas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Etiquetas para clasificar correo", "cuerpo": "Las etiquetas funcionan como carpetas pero un correo puede tener varias; se crean en Settings > Labels o con el icono de etiqueta. Se pueden anidar (Cliente/Proyecto) y darles color.", "claves": ["gmail", "etiquetas", "labels", "clasificar", "carpetas"], "prioridad": 7, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-marcar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Marcar leido o no leido con atajos", "cuerpo": "Shift+I marca como leido y Shift+U como no leido el correo seleccionado. Con la vista de conversaciones, el atajo aplica a toda la conversación abierta.", "claves": ["gmail", "leido", "no leido", "shift+i", "shift+u"], "prioridad": 5, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gdrive-app", "tipo": "app", "tema": "ofimatica", "titulo": "Google Drive: Mi unidad, compartidos y recientes", "cuerpo": "Drive abre en My Drive con las carpetas; a la izquierda están Shared with me, Recent, Starred, Spam y Trash. New (o el botón +) crea carpetas y sube archivos.", "claves": ["google drive", "drive", "mi unidad", "compartidos", "recientes"], "prioridad": 7, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-subir", "tipo": "hecho", "tema": "ofimatica", "titulo": "Subir archivos y carpetas a Drive", "cuerpo": "New > File upload sube archivos y New > Folder upload sube una carpeta completa con su contenido. Los archivos subidos se pueden convertir a formato de Google con clic derecho > Open with.", "claves": ["google drive", "subir", "upload", "archivo", "carpeta"], "prioridad": 8, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-compartir", "tipo": "hecho", "tema": "ofimatica", "titulo": "Compartir archivos y carpetas de Drive", "cuerpo": "Share agrega personas con permiso de ver, comentar o editar; Get link crea el enlace y define si es restringido o para cualquiera con el enlace. En carpetas, el permiso se hereda a lo que hay dentro.", "claves": ["google drive", "compartir", "permisos", "enlace", "carpeta"], "prioridad": 9, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-carpetas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Organizar con carpetas y colores", "cuerpo": "New > Folder crea la carpeta y se arrastran archivos dentro; clic derecho > Organize > Add to folder los mueve sin copiar. Las carpetas se pueden colorear para distinguir proyectos.", "claves": ["google drive", "carpetas", "organizar", "mover", "color"], "prioridad": 7, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-buscar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Buscar en Drive con filtros", "cuerpo": "La caja de búsqueda acepta filtros como type:pdf, owner:correo, is:starred o modified:today. Con la búsqueda avanzada se elige tipo, fecha y ubicación sin escribir los operadores.", "claves": ["google drive", "buscar", "filtros", "type:pdf", "owner"], "prioridad": 8, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-estrella", "tipo": "hecho", "tema": "ofimatica", "titulo": "Marcar favoritos con la estrella", "cuerpo": "Clic derecho > Add to starred deja el archivo en Starred para encontrarlo rápido. La estrella no cambia permisos ni ubicación, solo agrega el acceso directo.", "claves": ["google drive", "estrella", "favoritos", "starred"], "prioridad": 5, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-versiones", "tipo": "hecho", "tema": "ofimatica", "titulo": "Recuperar una versión anterior de un archivo", "cuerpo": "Clic derecho > Manage versions muestra las versiones con fecha y permite descargar o restaurar una. En Docs, Sheets y Slides el historial está en File > versión history.", "claves": ["google drive", "versiones", "recuperar", "historial"], "prioridad": 6, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-descargar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Descargar archivos de Drive", "cuerpo": "Clic derecho > Download baja el archivo; en Docs, Sheets y Slides conviene File > Download para elegir el formato (docx, xlsx, pptx o PDF). Una carpeta se descarga como ZIP.", "claves": ["google drive", "descargar", "download", "zip", "pdf"], "prioridad": 8, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-papelera", "tipo": "hecho", "tema": "ofimatica", "titulo": "Papelera y restauración", "cuerpo": "Lo borrado va a Trash y se puede restaurar con clic derecho > Restore; se vacia sola a los 30 días. Los archivos que eran de otra persona y se borraron de su unidad pueden desaparecer antes.", "claves": ["google drive", "papelera", "restaurar", "trash", "borrar"], "prioridad": 6, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "writer-app", "tipo": "app", "tema": "ofimatica", "titulo": "Writer: la ventana y los menus", "cuerpo": "Writer tiene los menus File, Edit, View, Insert, Format, Styles, Table, Form, Tools, Window y Help, y barras de formato y de dibujo. Abajo, la barra de estado muestra página, palabras y el idioma; F5 abre el Navigator para saltar entre titulos, tablas e imágenes.", "claves": ["libreoffice writer", "libreoffice", "writer", "interfaz", "menus", "navigator"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-guardar-docx", "tipo": "hecho", "tema": "ofimatica", "titulo": "Guardar en formato Word (.docx)", "cuerpo": "File > Save As elige el tipo Word 2007-365 (.docx) para que el archivo abra en Word sin problemas. Al guardar avisa si hay formato que se pierde y se puede mantener el formato actual o usar el de Word.", "claves": ["libreoffice writer", "libreoffice", "writer", "guardar", "docx", "word"], "prioridad": 9, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-estilos", "tipo": "hecho", "tema": "ofimatica", "titulo": "Estilos con F11 para dar estructura", "cuerpo": "F11 abre la ventana de estilos (Styles) donde se aplican Heading 1, Heading 2 y Text Body. Los titulos con estilo son los que alimentan el índice y el Navigator.", "claves": ["libreoffice writer", "libreoffice", "writer", "estilos", "f11", "titulos"], "prioridad": 8, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-indice", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar un índice automatico", "cuerpo": "Insert > Table of Contents > Table of Contents arma el índice con los titulos del documento. Clic derecho sobre el índice > Update Index lo refresca cuando cambia el texto.", "claves": ["libreoffice writer", "libreoffice", "writer", "índice", "tabla de contenido"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-tabla", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar una tabla con Ctrl+F12", "cuerpo": "Ctrl+F12 o Table > Insert Table abre el cuadro de filas y columnas y crea la tabla en el cursor. Tab pasa de celda y en la última agrega una fila.", "claves": ["libreoffice writer", "libreoffice", "writer", "tabla", "ctrl+f12", "insertar tabla"], "prioridad": 8, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-imagen", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar y anclar una imagen", "cuerpo": "Insert > Image elige el archivo y lo inserta en el cursor. Con clic derecho > Anchor se decide si la imagen va a la página, al parrafo o al caracter, y con Wrap Text como se acomoda el texto alrededor.", "claves": ["libreoffice writer", "libreoffice", "writer", "imagen", "anclar", "ajustar texto"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-pdf", "tipo": "hecho", "tema": "ofimatica", "titulo": "Exportar a PDF", "cuerpo": "File > Export as PDF genera el PDF con las opciones de calidad, rango de páginas y contrasena. La barra de herramientas también tiene el botón Export Directly as PDF, que usa la última configuración.", "claves": ["libreoffice writer", "libreoffice", "writer", "pdf", "exportar"], "prioridad": 9, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-buscar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Buscar y reemplazar", "cuerpo": "Ctrl+F busca y Ctrl+H abre buscar y reemplazar con Replace All. Ctrl+G repite la última búsqueda y las opciones permiten distinguir mayúsculas o buscar solo palabras completas.", "claves": ["libreoffice writer", "libreoffice", "writer", "buscar", "reemplazar", "ctrl+h"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/shared/04/01010000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-ortografia", "tipo": "atajo", "tema": "ofimatica", "titulo": "Revisar ortografia con F7", "cuerpo": "F7 abre el revisor de ortografia y gramatica desde el cursor; el subrayado rojo es ortografia y el azul gramatica. Clic derecho sobre la palabra da las sugerencias y Add to dictionary guarda la palabra.", "claves": ["libreoffice writer", "libreoffice", "writer", "ortografia", "f7", "revisar"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-control-cambios", "tipo": "hecho", "tema": "ofimatica", "titulo": "Control de cambios y comentarios", "cuerpo": "Edit > Track Changes > Record deja marcado cada cambio; con Manage se aceptan o rechazan. Insert > Comment agrega una nota al margen y se contesta en el mismo hilo.", "claves": ["libreoffice writer", "libreoffice", "writer", "control de cambios", "comentarios", "revisar"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-salto-pagina", "tipo": "atajo", "tema": "ofimatica", "titulo": "Salto de página con Ctrl+Enter", "cuerpo": "Ctrl+Enter inserta un salto de página manual. Insert > More Breaks permite salto de columna, de sección o de página con estilo, que es el que conviene para cambiar de capitulo.", "claves": ["libreoffice writer", "libreoffice", "writer", "salto de página", "ctrl+enter"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "writer-encabezado", "tipo": "hecho", "tema": "ofimatica", "titulo": "Encabezado, pie y numeración de páginas", "cuerpo": "Insert > Header and Footer agrega encabezado o pie a la página y ahí se escribe el texto. Insert > Field > Page Number pone el número, que se actualiza solo al crecer el documento.", "claves": ["libreoffice writer", "libreoffice", "writer", "encabezado", "pie", "número de página"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/swriter/04/01020000.html", "probado": false, "app": "LibreOffice Writer"},
  {"id": "calc-app", "tipo": "app", "tema": "ofimatica", "titulo": "Calc: hojas, celdas y barra de formulas", "cuerpo": "Calc muestra la hoja con pestañas abajo, la barra de formulas arriba y la barra de estado con suma y promedio de la selección. Los menus son File, Edit, View, Insert, Format, Styles, Sheet, Data, Tools y Help.", "claves": ["libreoffice calc", "libreoffice", "calc", "interfaz", "hojas", "barra de formulas"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-formula", "tipo": "hecho", "tema": "ofimatica", "titulo": "Escribir formulas y funciones en Calc", "cuerpo": "Toda formula empieza con = y las funciones van en ingles (=SUM, =IF, =VLOOKUP) o en el idioma de la interfaz. Al escribir = aparece el asistente de funciones con los argumentos.", "claves": ["libreoffice calc", "libreoffice", "calc", "formula", "suma", "funciones"], "prioridad": 9, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-referencia-absoluta", "tipo": "atajo", "tema": "ofimatica", "titulo": "F4 fija la referencia de una celda", "cuerpo": "Al editar una formula, F4 alterna entre A1, $A$1, A$1 y $A1 para fijar columna, fila o ambas. Sirve para que un rango no se mueva al copiar la formula.", "claves": ["libreoffice calc", "libreoffice", "calc", "f4", "referencia absoluta", "fijar"], "prioridad": 8, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-formato-celdas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Formato de celdas con Ctrl+1", "cuerpo": "Ctrl+1 abre Format Cells: número, fuente, bordes, fondo y protección en un solo cuadro. La barra de formato tiene los botones rapidos de moneda, porcentaje y decimales.", "claves": ["libreoffice calc", "libreoffice", "calc", "formato", "ctrl+1", "moneda", "bordes"], "prioridad": 8, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-grafico", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar un grafico en Calc", "cuerpo": "Se selecciona el rango y se usa Insert > Chart; el asistente elige tipo y rangos de datos y deja el grafico en la hoja. Doble clic sobre el grafico lo vuelve a editar.", "claves": ["libreoffice calc", "libreoffice", "calc", "grafico", "chart", "barras"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-filtro", "tipo": "hecho", "tema": "ofimatica", "titulo": "Autofiltro y filtros estandar", "cuerpo": "Data > AutoFilter pone flechas en los encabezados y Data > More Filters > Standard Filter define condiciones por columna. El filtro oculta filas, no las borra.", "claves": ["libreoffice calc", "libreoffice", "calc", "filtro", "autofilter", "filtrar"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-ordenar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Ordenar datos", "cuerpo": "Data > Sort ordena por hasta tres columnas, con encabezado y opción de mayúsculas. Para ordenar todo junto hay que seleccionar el rango completo o usar el autofiltro.", "claves": ["libreoffice calc", "libreoffice", "calc", "ordenar", "sort", "datos"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-inmovilizar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Inmovilizar filas y columnas", "cuerpo": "View > Freeze Rows and Columns fija lo que está arriba y a la izquierda de la celda activa. Es lo que mantiene el encabezado visible al bajar por la hoja.", "claves": ["libreoffice calc", "libreoffice", "calc", "inmovilizar", "freeze", "encabezado"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-pegar-especial", "tipo": "atajo", "tema": "ofimatica", "titulo": "Pegado especial con Ctrl+Shift+V", "cuerpo": "Ctrl+Shift+V abre Paste Special: solo texto, solo valores, solo formato o transponer. Es la salida cuando al pegar se rompen las formulas o llega el formato del origen.", "claves": ["libreoffice calc", "libreoffice", "calc", "pegado especial", "ctrl+shift+v", "valores"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-hojas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Agregar y renombrar hojas", "cuerpo": "Sheet > Insert Sheet agrega una hoja y clic derecho en la pestaña permite renombrar, mover o copiar. Ctrl+Page Down y Ctrl+Page Up cambian de hoja.", "claves": ["libreoffice calc", "libreoffice", "calc", "hojas", "pestañas", "insert sheet"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-csv", "tipo": "hecho", "tema": "ofimatica", "titulo": "Abrir y guardar CSV", "cuerpo": "File > Open abre el CSV y muestra el cuadro de importación para elegir separador (coma, punto y coma, tabulador) y formato de fecha. File > Save As > Text CSV guarda solo la hoja activa y pierde formulas.", "claves": ["libreoffice calc", "libreoffice", "calc", "csv", "importar", "exportar"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "calc-print", "tipo": "hecho", "tema": "ofimatica", "titulo": "Preparar la hoja para imprimir", "cuerpo": "Format > Page Style define orientación, escala y margenes; View > Page Break muestra donde corta la impresión. File > Print o Ctrl+P abre la vista previa.", "claves": ["libreoffice calc", "libreoffice", "calc", "imprimir", "page style", "pdf"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/scalc/04/01020000.html", "probado": false, "app": "LibreOffice Calc"},
  {"id": "impress-app", "tipo": "app", "tema": "ofimatica", "titulo": "Impress: diapositivas, panel de disenos y vistas", "cuerpo": "Impress tiene el panel de diapositivas a la izquierda, el área de edición al centro y el panel de disenos y propiedades a la derecha. Los menus son File, Edit, View, Insert, Format, Slide, Slide Show, Tools y Help.", "claves": ["libreoffice impress", "libreoffice", "impress", "interfaz", "diapositivas", "disenos"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "impress-nueva", "tipo": "hecho", "tema": "ofimatica", "titulo": "Agregar una diapositiva", "cuerpo": "Slide > New Slide agrega una diapositiva después de la actual con el mismo diseno; en el panel de disenos se elige otro. Clic derecho en la miniatura permite duplicar o borrar.", "claves": ["libreoffice impress", "libreoffice", "impress", "nueva diapositiva", "agregar"], "prioridad": 8, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "impress-presentar", "tipo": "atajo", "tema": "ofimatica", "titulo": "Presentar con F5", "cuerpo": "F5 arranca la presentación desde el principio y Esc la termina; Shift+F5 arranca desde la diapositiva actual. Slide Show > Slide Show Settings define si corre sola y si se repite.", "claves": ["libreoffice impress", "libreoffice", "impress", "presentar", "f5", "slide show"], "prioridad": 8, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "impress-transiciones", "tipo": "hecho", "tema": "ofimatica", "titulo": "Transiciones entre diapositivas", "cuerpo": "Slide > Slide Transition elige el efecto y la velocidad y se aplica a la diapositiva o a todas. La transición se ve en el panel lateral y con Apply to All se copia a toda la presentación.", "claves": ["libreoffice impress", "libreoffice", "impress", "transiciones", "efecto"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "impress-animacion", "tipo": "hecho", "tema": "ofimatica", "titulo": "Animar objetos en Impress", "cuerpo": "View > Animation abre el panel donde se elige el efecto de entrada, enfasis o salida del objeto. ahí se ordena, se pone al hacer clic o automatico y se ajusta la duración.", "claves": ["libreoffice impress", "libreoffice", "impress", "animación", "animar", "objeto"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "impress-patron", "tipo": "hecho", "tema": "ofimatica", "titulo": "patrón de diapositivas", "cuerpo": "View > Master Slide abre el patrón: lo que se cambia ahí (titulo, logo, pie) se aplica a las diapositivas de ese diseno. Close Master View regresa a la edición normal.", "claves": ["libreoffice impress", "libreoffice", "impress", "patrón", "master", "diseno"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "impress-imagen", "tipo": "hecho", "tema": "ofimatica", "titulo": "Insertar imágenes y formas", "cuerpo": "Insert > Image pone una imagen y Insert > Shape dibuja rectangulos, flechas y llamadas. Con clic derecho > Position and Size se fija el tamaño exacto del objeto.", "claves": ["libreoffice impress", "libreoffice", "impress", "imagen", "formas", "insertar"], "prioridad": 6, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "impress-pdf", "tipo": "hecho", "tema": "ofimatica", "titulo": "Exportar la presentación a PDF", "cuerpo": "File > Export as PDF genera el PDF con una diapositiva por página y opciones de calidad. Para varias diapositivas por hoja se usa File > Print y se elige el número de páginas por hoja antes de imprimir a PDF.", "claves": ["libreoffice impress", "libreoffice", "impress", "pdf", "exportar", "imprimir"], "prioridad": 7, "fuente": "https://help.libreoffice.org/latest/en-US/text/simpress/04/01020000.html", "probado": false, "app": "LibreOffice Impress"},
  {"id": "draw-app", "tipo": "app", "tema": "ofimatica", "titulo": "Draw: formas, conectores y capas", "cuerpo": "Draw trabaja con formas, líneas y conectores sobre una página; a la izquierda están las herramientas y abajo la barra de estado con la capa activa. Los menus son File, Edit, View, Insert, Format, Shape, Tools y Modify.", "claves": ["libreoffice draw", "libreoffice", "draw", "interfaz", "formas", "capas"], "prioridad": 5, "fuente": "https://help.libreoffice.org/latest/en-US/text/shared/04/01010000.html", "probado": false, "app": "LibreOffice Draw"},
  {"id": "draw-conectores", "tipo": "hecho", "tema": "ofimatica", "titulo": "Conectores que siguen a las formas", "cuerpo": "Los conectores (herramienta Connector) quedan pegados a los puntos de las formas y se reacomodan solos al moverlas. Con clic derecho > Connector se cambia el tipo de línea y las flechas.", "claves": ["libreoffice draw", "libreoffice", "draw", "conectores", "diagrama", "flechas"], "prioridad": 5, "fuente": "https://help.libreoffice.org/latest/en-US/text/shared/04/01010000.html", "probado": false, "app": "LibreOffice Draw"},
  {"id": "draw-exportar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Exportar un dibujo a imagen o PDF", "cuerpo": "File > Export elige PNG, JPG, SVG o PDF y permite fijar resolución y tamaño. Para planos o diagramas que se imprimen conviene PDF o SVG, que no pierden nitidez.", "claves": ["libreoffice draw", "libreoffice", "draw", "exportar", "png", "svg", "pdf"], "prioridad": 5, "fuente": "https://help.libreoffice.org/latest/en-US/text/shared/04/01010000.html", "probado": false, "app": "LibreOffice Draw"},
  {"id": "wps-app", "tipo": "app", "tema": "ofimatica", "titulo": "WPS Office: Writer, Spreadsheets y Presentation", "cuerpo": "WPS Office agrupa tres programas con la misma idea que Word, Excel y PowerPoint: WPS Writer, WPS Spreadsheets y WPS Presentation. Abre y guarda .docx, .xlsx y .pptx, y la pestaña Home concentra los formatos y la de Insert los objetos.", "claves": ["wps", "wps office", "writer", "spreadsheets", "presentation"], "prioridad": 6, "fuente": "https://help.wps.com/", "probado": false, "app": "WPS Office"},
  {"id": "wps-formatos", "tipo": "hecho", "tema": "ofimatica", "titulo": "Abrir y guardar archivos de Microsoft Office en WPS", "cuerpo": "WPS abre .doc, .docx, .xls, .xlsx, .ppt y .pptx desde File > Open, y guarda en el mismo formato con Save As. Si el archivo tiene macros o funciones muy nuevas, conviene revisar el resultado al abrirlo en Office.", "claves": ["wps office", "wps", "abrir", "guardar", "docx", "xlsx", "compatibilidad"], "prioridad": 6, "fuente": "https://help.wps.com/", "probado": false, "app": "WPS Office"},
  {"id": "wps-pdf", "tipo": "hecho", "tema": "ofimatica", "titulo": "Herramientas de PDF de WPS", "cuerpo": "WPS trae conversión a PDF y edición basica de PDF desde la pestaña de PDF del programa. Para convertir un documento se abre y se usa Export to PDF; para unir o dividir PDFs hay herramientas dentro del mismo paquete.", "claves": ["wps office", "wps", "pdf", "convertir", "exportar"], "prioridad": 5, "fuente": "https://help.wps.com/", "probado": false, "app": "WPS Office"},
  {"id": "wps-atajos", "tipo": "atajo", "tema": "ofimatica", "titulo": "Atajos comunes en WPS", "cuerpo": "WPS respeta los atajos clasicos: Ctrl+S guarda, Ctrl+B negrita, Ctrl+I cursiva, Ctrl+U subrayado, Ctrl+F busca y Ctrl+Z deshace. Como imita la cinta de Office, Alt y la letra de la pestaña también funciona.", "claves": ["wps office", "wps", "atajos", "guardar", "negrita", "buscar"], "prioridad": 5, "fuente": "https://help.wps.com/", "probado": false, "app": "WPS Office"},
  {"id": "gmail-deshacer", "tipo": "hecho", "tema": "ofimatica", "titulo": "Deshacer el envio recien hecho", "cuerpo": "después de enviar aparece el aviso Message sent con Undo durante unos segundos; ahí se cancela el envio. El tiempo para deshacer se alarga en Settings > General > Undo Send hasta 30 segundos.", "claves": ["gmail", "deshacer", "undo send", "cancelar envio"], "prioridad": 6, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-posponer", "tipo": "hecho", "tema": "ofimatica", "titulo": "Posponer un correo para que vuelva después", "cuerpo": "El icono de reloj (Snooze) esconde el correo y lo devuelve a la bandeja a la hora elegida. Sirve para correos que no se pueden contestar hoy pero no se quieren perder.", "claves": ["gmail", "posponer", "snooze", "recordatorio"], "prioridad": 5, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-spam", "tipo": "hecho", "tema": "ofimatica", "titulo": "Marcar como spam o reportar phishing", "cuerpo": "Con el correo abierto, el icono de stop (Report spam) lo manda a Spam y entrena el filtro; Report phishing avisa a Google. Si un correo bueno cayo en Spam, se abre desde Spam y se elige Not spam.", "claves": ["gmail", "spam", "phishing", "reportar", "no es spam"], "prioridad": 6, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-contactos", "tipo": "hecho", "tema": "ofimatica", "titulo": "Contactos y autocompletado de destinatarios", "cuerpo": "Al escribir en To aparecen los contactos frecuentes y los del directorio; con el icono de contacto se abre la ficha y se agrega a Contacts. Los grupos de contactos permiten escribir el nombre del grupo y mandar a todos.", "claves": ["gmail", "contactos", "autocompletar", "grupo", "destinatarios"], "prioridad": 5, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-adjuntos-descargar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Descargar adjuntos y verlos en Drive", "cuerpo": "El adjunto se descarga con el icono de flecha o con Download all para todos; el icono de Drive lo guarda en la nube. Los adjuntos pesados se muestran como enlace de Drive en lugar de archivo.", "claves": ["gmail", "adjuntos", "descargar", "guardar en drive"], "prioridad": 5, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gmail-mover-etiqueta", "tipo": "hecho", "tema": "ofimatica", "titulo": "Mover correos a una etiqueta", "cuerpo": "Con el correo abierto, el icono de etiqueta agrega o quita etiquetas; Move to mueve el correo a la etiqueta y lo saca de la bandeja. Con los atajos activos, V abre el menú de mover.", "claves": ["gmail", "mover", "etiqueta", "label", "archivar"], "prioridad": 6, "fuente": "https://support.google.com/mail/answer/6594?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Gmail"},
  {"id": "gdrive-subir-carpeta", "tipo": "hecho", "tema": "ofimatica", "titulo": "Subir una carpeta completa", "cuerpo": "New > Folder upload sube la carpeta con todo su contenido y respeta la estructura de subcarpetas. Si se arrastra la carpeta a la ventana de Drive, hace lo mismo.", "claves": ["google drive", "subir carpeta", "folder upload", "estructura"], "prioridad": 5, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-mover", "tipo": "hecho", "tema": "ofimatica", "titulo": "Mover archivos entre carpetas", "cuerpo": "Se arrastra el archivo a la carpeta destino o se usa clic derecho > Organize > Move. Ctrl+Z deshace el movimiento mientras no se recargue la página.", "claves": ["google drive", "mover", "organizar", "carpeta destino"], "prioridad": 6, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-offline", "tipo": "hecho", "tema": "ofimatica", "titulo": "Trabajar sin conexión en Drive", "cuerpo": "En Drive > Settings se activa Offline y los archivos marcados quedan disponibles sin internet en el navegador. Los cambios se suben solos al recuperar la conexión.", "claves": ["google drive", "sin conexión", "offline", "sin internet"], "prioridad": 5, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "gdrive-permisos-avanzados", "tipo": "hecho", "tema": "ofimatica", "titulo": "Quien puede ver un enlace compartido", "cuerpo": "En Share > Get link se elige Restricted (solo las personas invitadas) o Anyone with the link, y el permiso de ver, comentar o editar. Con el enlace público cualquiera que lo tenga entra, aunque no sea de la organización.", "claves": ["google drive", "permisos", "enlace público", "restringido"], "prioridad": 7, "fuente": "https://support.google.com/drive/answer/2375091?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Drive"},
  {"id": "access-vista-diseno", "tipo": "hecho", "tema": "ofimatica", "titulo": "Cambiar entre vista de hoja de datos y diseno", "cuerpo": "Clic derecho en la pestaña del objeto > Design View permite cambiar campos, tipos y propiedades; Datasheet View vuelve a capturar. F2 alterna entre editar el dato y navegar entre campos en la hoja de datos.", "claves": ["access", "vista de diseno", "design view", "campos", "propiedades"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-filtro", "tipo": "hecho", "tema": "ofimatica", "titulo": "Filtrar registros en la hoja de datos", "cuerpo": "Clic derecho en un valor > Filter by Selection deja solo los registros con ese valor; Filter For escribe el criterio. El filtro es temporal y se quita con Toggle Filter en Home.", "claves": ["access", "filtrar", "registros", "filter by selection"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-exportar-excel", "tipo": "hecho", "tema": "ofimatica", "titulo": "Exportar una tabla o consulta a Excel", "cuerpo": "Con la tabla o consulta seleccionada, External Data tab > Excel exporta a .xlsx y permite guardar el paso para repetirlo. Se puede exportar solo la estructura o con datos y abrir el archivo al terminar.", "claves": ["access", "exportar", "excel", "xlsx", "tabla"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "access-compactar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Compactar y reparar la base", "cuerpo": "Database Tools tab > Compact and Repair Database reduce el tamaño del .accdb y corrige errores menores. Conviene cerrar la base de todos antes de compactar.", "claves": ["access", "compactar", "reparar", "accdb", "tamaño"], "prioridad": 4, "fuente": "https://support.microsoft.com/en-us/accessibility/access/keyboard-shortcuts-for-access", "probado": false, "app": "Access"},
  {"id": "gslides-formato-texto", "tipo": "atajo", "tema": "ofimatica", "titulo": "Formato de texto y listas en Slides", "cuerpo": "Ctrl+B, Ctrl+I y Ctrl+U aplican negrita, cursiva y subrayado; Ctrl+Shift+7 y Ctrl+Shift+8 ponen lista numerada y con vinetas. El formato se puede copiar con Ctrl+Alt+C y pegar con Ctrl+Alt+V.", "claves": ["google slides", "formato", "negrita", "listas", "vinetas"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-agrupar", "tipo": "hecho", "tema": "ofimatica", "titulo": "Agrupar y ordenar objetos en Slides", "cuerpo": "Se seleccionan varios objetos con Shift y Arrange > Group los une; Arrange > Order decide cual queda encima. Un grupo se mueve y escala como un solo objeto.", "claves": ["google slides", "agrupar", "orden", "objetos", "traer al frente"], "prioridad": 5, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "gslides-compartir", "tipo": "hecho", "tema": "ofimatica", "titulo": "Compartir la presentación", "cuerpo": "Share agrega personas con permiso de ver, comentar o editar, y Get link crea el enlace. Para presentar sin que editen se comparte como viewer o se publica en la web desde File > Share > Publish to web.", "claves": ["google slides", "compartir", "permisos", "publicar"], "prioridad": 6, "fuente": "https://support.google.com/docs/answer/1696717?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Slides"},
  {"id": "draw-capas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Capas en Draw para separar el trabajo", "cuerpo": "View > Layers abre el panel de capas; cada capa se puede bloquear o esconder y lo que se dibuja cae en la capa activa. Es la forma de tener el fondo fijo y el trazo encima.", "claves": ["libreoffice draw", "libreoffice", "draw", "capas", "layers", "bloquear"], "prioridad": 4, "fuente": "https://help.libreoffice.org/latest/en-US/text/shared/04/01010000.html", "probado": false, "app": "LibreOffice Draw"},
  {"id": "draw-texto", "tipo": "hecho", "tema": "ofimatica", "titulo": "Cuadros de texto y etiquetas en Draw", "cuerpo": "La herramienta Text pone un cuadro de texto en el punto donde se hace clic y se escribe ahí. Con clic derecho > Position and Size se fija el tamaño y con el panel de propiedades se cambia fuente y color.", "claves": ["libreoffice draw", "libreoffice", "draw", "texto", "etiqueta", "cuadro de texto"], "prioridad": 4, "fuente": "https://help.libreoffice.org/latest/en-US/text/shared/04/01010000.html", "probado": false, "app": "LibreOffice Draw"},
  {"id": "wps-presentacion", "tipo": "hecho", "tema": "ofimatica", "titulo": "Presentar desde WPS Presentation", "cuerpo": "WPS Presentation abre .pptx y presenta con el botón de presentación o con F5; Esc termina. Las transiciones y animaciones se editan en las pestañas de la cinta, igual que en PowerPoint.", "claves": ["wps office", "wps", "presentación", "pptx", "f5", "diapositivas"], "prioridad": 4, "fuente": "https://help.wps.com/", "probado": false, "app": "WPS Office"},
  {"id": "wps-hojas", "tipo": "hecho", "tema": "ofimatica", "titulo": "Formulas y tablas en WPS Spreadsheets", "cuerpo": "WPS Spreadsheets usa formulas que empiezan con = y funciones como SUM, IF y VLOOKUP, y guarda en .xlsx. Las tablas dinamicas y los gráficos están en la pestaña Insert.", "claves": ["wps office", "wps", "hojas", "spreadsheets", "formulas", "xlsx"], "prioridad": 4, "fuente": "https://help.wps.com/", "probado": false, "app": "WPS Office"},
  {"id": "chrome-app-ventana", "tipo": "app", "tema": "navegador", "titulo": "Zonas de la ventana de Chrome", "cuerpo": "Arriba están las pestañas y la barra de direcciones (omnibox), a la derecha los marcadores, el icono de perfil y el menú de tres puntos. La barra de marcadores se muestra u oculta con Ctrl+Shift+B.", "claves": ["google chrome", "chrome", "ventana", "interfaz", "pestañas", "barra de direcciones"], "prioridad": 6, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-nueva-pestana", "tipo": "atajo", "tema": "navegador", "titulo": "Nueva pestaña con Ctrl+T", "cuerpo": "Ctrl+T abre una pestaña en blanco con el cursor en la barra de direcciones. Ctrl+N abre una ventana nueva y Ctrl+Shift+N una ventana de incognito.", "claves": ["google chrome", "chrome", "nueva pestaña", "ctrl+t", "ventana", "incognito"], "prioridad": 9, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-cerrar-pestana", "tipo": "atajo", "tema": "navegador", "titulo": "Cerrar pestaña con Ctrl+W", "cuerpo": "Ctrl+W cierra la pestaña actual y Ctrl+Shift+W cierra la ventana completa. Si solo hay una pestaña, Ctrl+W cierra la ventana.", "claves": ["google chrome", "chrome", "cerrar pestaña", "ctrl+w", "cerrar ventana"], "prioridad": 9, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-reabrir-pestana", "tipo": "atajo", "tema": "navegador", "titulo": "Reabrir la pestaña cerrada con Ctrl+Shift+T", "cuerpo": "Ctrl+Shift+T reabre la última pestaña cerrada, y se puede repetir para recuperar varias en orden. Es la salida cuando se cierra una pestaña sin querer.", "claves": ["google chrome", "chrome", "reabrir", "pestaña cerrada", "ctrl+shift+t", "recuperar"], "prioridad": 8, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-incognito", "tipo": "atajo", "tema": "navegador", "titulo": "Ventana de incognito con Ctrl+Shift+N", "cuerpo": "Ctrl+Shift+N abre una ventana privada que no guarda historial ni cookies al cerrarla. No oculta la navegación a la red ni al proveedor, solo no deja rastro local.", "claves": ["google chrome", "chrome", "incognito", "privado", "ctrl+shift+n"], "prioridad": 7, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-barra-direcciones", "tipo": "atajo", "tema": "navegador", "titulo": "Ir a la barra de direcciones con Ctrl+L", "cuerpo": "Ctrl+L selecciona la URL actual para escribir otra; Alt+D hace lo mismo. Al escribir una búsqueda sin dominio, Chrome la manda al buscador configurado.", "claves": ["google chrome", "chrome", "barra de direcciones", "url", "ctrl+l", "buscar"], "prioridad": 8, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-buscar-en-pagina", "tipo": "atajo", "tema": "navegador", "titulo": "Buscar texto en la página con Ctrl+F", "cuerpo": "Ctrl+F abre el buscador de la página con el número de coincidencias y flechas para saltar entre ellas. Ctrl+G salta a la siguiente coincidencia y Ctrl+Shift+G a la anterior.", "claves": ["google chrome", "chrome", "buscar en página", "ctrl+f", "encontrar texto"], "prioridad": 8, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-marcadores", "tipo": "hecho", "tema": "navegador", "titulo": "Guardar un marcador", "cuerpo": "Ctrl+D guarda la página actual en Marcadores y abre el cuadro para cambiar nombre y carpeta. Ctrl+Shift+O abre el administrador de marcadores y Ctrl+Shift+B muestra u oculta la barra.", "claves": ["google chrome", "chrome", "marcadores", "favoritos", "ctrl+d", "bookmark"], "prioridad": 8, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-historial", "tipo": "hecho", "tema": "navegador", "titulo": "Ver el historial", "cuerpo": "Ctrl+H abre el historial con la búsqueda por titulo o URL. Ctrl+Shift+Del abre el cuadro para borrar historial, cookies y cache de un rango de tiempo.", "claves": ["google chrome", "chrome", "historial", "ctrl+h", "borrar historial"], "prioridad": 7, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-descargas", "tipo": "hecho", "tema": "navegador", "titulo": "Ver y abrir descargas", "cuerpo": "Ctrl+J abre la lista de descargas con la opción de abrir carpeta o reintentar. Los archivos se guardan en la carpeta de descargas configurada en Settings > Downloads.", "claves": ["google chrome", "chrome", "descargas", "ctrl+j", "downloads"], "prioridad": 7, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-zoom", "tipo": "atajo", "tema": "navegador", "titulo": "Zoom de la página", "cuerpo": "Ctrl+más agranda, Ctrl+menos reduce y Ctrl+0 regresa al 100%. El zoom se guarda por sitio, así que una página puede quedar grande aunque las demás esten normales.", "claves": ["google chrome", "chrome", "zoom", "acercar", "ctrl+0"], "prioridad": 6, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-recargar", "tipo": "atajo", "tema": "navegador", "titulo": "Recargar y recargar sin cache", "cuerpo": "F5 o Ctrl+R recarga la página; Ctrl+Shift+R fuerza la recarga ignorando la cache. Es lo que se usa cuando un cambio no aparece.", "claves": ["google chrome", "chrome", "recargar", "f5", "cache", "ctrl+shift+r"], "prioridad": 7, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-grupos-pestanas", "tipo": "hecho", "tema": "navegador", "titulo": "Agrupar pestañas por tema", "cuerpo": "Clic derecho en una pestaña > Add tab to group crea un grupo con color y nombre, y las pestañas se pliegan juntas. Sirve para separar trabajo, correo y búsqueda en la misma ventana.", "claves": ["google chrome", "chrome", "grupos", "pestañas", "organizar", "color"], "prioridad": 5, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-perfiles", "tipo": "hecho", "tema": "navegador", "titulo": "Perfiles para separar cuentas", "cuerpo": "El icono de perfil arriba a la derecha permite cambiar de perfil o crear uno nuevo con otra cuenta de Google. Cada perfil tiene sus marcadores, historial y extensiones.", "claves": ["google chrome", "chrome", "perfiles", "cuentas", "separar", "usuario"], "prioridad": 6, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-extensiones", "tipo": "hecho", "tema": "navegador", "titulo": "Administrar extensiones", "cuerpo": "chrome://extensions abre la lista con interruptores para activar, desactivar o quitar. En modo desarrollador se puede cargar una extensión sin empaquetar desde una carpeta.", "claves": ["google chrome", "chrome", "extensiones", "chrome://extensions", "complementos"], "prioridad": 6, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-contrasenas", "tipo": "hecho", "tema": "navegador", "titulo": "Contrasenas guardadas en Chrome", "cuerpo": "chrome://password-manager muestra las contrasenas guardadas, permite buscarlas y revisar las filtradas. Al entrar a un sitio, Chrome ofrece autocompletar usuario y contrasena.", "claves": ["google chrome", "chrome", "contrasenas", "password manager", "autocompletar"], "prioridad": 7, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-imprimir-pdf", "tipo": "hecho", "tema": "navegador", "titulo": "Imprimir o guardar como PDF con Ctrl+P", "cuerpo": "Ctrl+P abre la vista de impresión; en Destination se elige Save as PDF para generar el archivo. En More settings se ajustan margenes, escala y si se imprimen los fondos.", "claves": ["google chrome", "chrome", "imprimir", "pdf", "ctrl+p", "guardar pdf"], "prioridad": 8, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-guardar-pagina", "tipo": "atajo", "tema": "navegador", "titulo": "Guardar la página completa con Ctrl+S", "cuerpo": "Ctrl+S guarda la página como HTML completo o solo el HTML, según el tipo elegido. Para guardar solo una imagen o un PDF, conviene abrirlo primero y usar su propio botón de descarga.", "claves": ["google chrome", "chrome", "guardar página", "ctrl+s", "html"], "prioridad": 5, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-devtools", "tipo": "atajo", "tema": "navegador", "titulo": "Abrir DevTools con F12", "cuerpo": "F12 o Ctrl+Shift+I abren las herramientas de desarrollador con Elements, Console, Network y Sources. Ctrl+Shift+J abre directo la consola, útil para ver errores de una página.", "claves": ["google chrome", "chrome", "devtools", "f12", "consola", "inspeccionar"], "prioridad": 6, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "chrome-borrar-datos", "tipo": "hecho", "tema": "navegador", "titulo": "Borrar cache y cookies", "cuerpo": "Ctrl+Shift+Del abre Clear browsing data con rango de tiempo y casillas de historial, cookies y cache. Si un sitio se comporta raro, borrar solo las cookies de ese sitio desde el candado de la barra de direcciones es más quirurgico.", "claves": ["google chrome", "chrome", "borrar cache", "cookies", "ctrl+shift+del", "limpiar"], "prioridad": 7, "fuente": "https://support.google.com/chrome/answer/157179?co=GENIE.Platform%3DDesktop&hl=en", "probado": false, "app": "Google Chrome"},
  {"id": "edge-app-ventana", "tipo": "app", "tema": "navegador", "titulo": "Zonas de la ventana de Edge", "cuerpo": "Edge tiene pestañas arriba, barra de direcciones con buscador, favoritos, Collections y el menú de tres puntos. Con Alt+F o Alt+E se abre el menú de ajustes y más.", "claves": ["microsoft edge", "edge", "ventana", "interfaz", "pestañas", "menú"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-nueva-pestana", "tipo": "atajo", "tema": "navegador", "titulo": "Nueva pestaña y ventana en Edge", "cuerpo": "Ctrl+T abre una pestaña nueva y Ctrl+N una ventana; Ctrl+Shift+N abre una ventana InPrivate. Ctrl+Shift+T reabre la última pestaña cerrada.", "claves": ["microsoft edge", "edge", "nueva pestaña", "ctrl+t", "inprivate", "reabrir"], "prioridad": 9, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-favoritos", "tipo": "hecho", "tema": "navegador", "titulo": "Guardar favoritos en Edge", "cuerpo": "Ctrl+D guarda la página en Favoritos y Ctrl+Shift+D guarda todas las pestañas abiertas en una carpeta. Ctrl+Shift+B muestra u oculta la barra de favoritos.", "claves": ["microsoft edge", "edge", "favoritos", "marcadores", "ctrl+d", "barra"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-buscar", "tipo": "atajo", "tema": "navegador", "titulo": "Buscar en la página con Ctrl+F", "cuerpo": "Ctrl+F abre Find on page y Ctrl+G salta al siguiente resultado. Para buscar en la web desde la barra de direcciones se usa Ctrl+E o se escribe directo.", "claves": ["microsoft edge", "edge", "buscar", "ctrl+f", "encontrar"], "prioridad": 8, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-historial-descargas", "tipo": "hecho", "tema": "navegador", "titulo": "Historial y descargas en Edge", "cuerpo": "Ctrl+H abre el historial y Ctrl+J las descargas. En el historial se puede borrar un solo elemento o todo el rango con Ctrl+Shift+Del.", "claves": ["microsoft edge", "edge", "historial", "descargas", "ctrl+h", "ctrl+j"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-lectura-en-voz-alta", "tipo": "atajo", "tema": "navegador", "titulo": "Leer en voz alta con Ctrl+Shift+U", "cuerpo": "Ctrl+Shift+U arranca Read Aloud, que lee la página con voz y resalta el texto. Se detiene desde la barra que aparece arriba de la página.", "claves": ["microsoft edge", "edge", "leer en voz alta", "read aloud", "ctrl+shift+u"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-captura-web", "tipo": "atajo", "tema": "navegador", "titulo": "Captura web con Ctrl+Shift+S", "cuerpo": "Ctrl+Shift+S abre Web capture para copiar una zona o la página completa y anotarla. La captura se puede copiar o guardar como imagen.", "claves": ["microsoft edge", "edge", "captura", "screenshot", "ctrl+shift+s"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-colecciones", "tipo": "hecho", "tema": "navegador", "titulo": "Collections para juntar texto, imágenes y enlaces", "cuerpo": "El icono de Collections abre un panel donde se arrastra texto, imágenes o páginas a una colección. Las colecciones se pueden exportar a Word o Excel.", "claves": ["microsoft edge", "edge", "colecciones", "collections", "juntar", "investigar"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-pestanas-verticales", "tipo": "hecho", "tema": "navegador", "titulo": "pestañas verticales y dormidas", "cuerpo": "Clic derecho en una pestaña > Turn on vertical tabs pone la lista de pestañas a la izquierda, útil con muchas abiertas. Sleeping tabs suspende las inactivas para ahorrar memoria y se configura en Settings.", "claves": ["microsoft edge", "edge", "pestañas verticales", "sleeping tabs", "memoria"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-ie-mode", "tipo": "hecho", "tema": "navegador", "titulo": "Modo Internet Explorer para sitios viejos", "cuerpo": "Settings > Default browser > Allow sites to be reloaded in Internet Explorer mode habilita el modo IE. Se usa en sitios internos que solo funcionan con el motor viejo; se activa por sitio desde el menú.", "claves": ["microsoft edge", "edge", "internet explorer", "modo ie", "compatibilidad", "sitio viejo"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-imprimir", "tipo": "hecho", "tema": "navegador", "titulo": "Imprimir o guardar PDF en Edge", "cuerpo": "Ctrl+P abre la impresión y en Destination se elige Save as PDF. En More settings se ajustan margenes, escala, encabezados y si se imprimen los fondos.", "claves": ["microsoft edge", "edge", "imprimir", "pdf", "ctrl+p"], "prioridad": 7, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-traducir", "tipo": "hecho", "tema": "navegador", "titulo": "Traducir la página", "cuerpo": "Cuando Edge detecta otro idioma muestra el icono de traducir en la barra de direcciones; ahí se elige el idioma y si traducir siempre ese sitio. En Settings > Languages se administran los idiomas preferidos.", "claves": ["microsoft edge", "edge", "traducir", "idioma", "translate"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-zoom", "tipo": "atajo", "tema": "navegador", "titulo": "Zoom y pantalla completa", "cuerpo": "Ctrl+más y Ctrl+menos cambian el zoom y Ctrl+0 lo regresa a 100%. F11 pone la ventana en pantalla completa y F11 otra vez la restaura.", "claves": ["microsoft edge", "edge", "zoom", "pantalla completa", "f11"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-devtools", "tipo": "atajo", "tema": "navegador", "titulo": "Herramientas de desarrollador en Edge", "cuerpo": "F12 o Ctrl+Shift+I abren DevTools con Elements, Console, Network y Application. Ctrl+Shift+J abre la consola directamente para ver errores.", "claves": ["microsoft edge", "edge", "devtools", "f12", "consola"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-perfiles", "tipo": "hecho", "tema": "navegador", "titulo": "Perfiles de Edge", "cuerpo": "El icono de perfil permite cambiar entre cuentas o crear un perfil nuevo con sus propios favoritos y contrasenas. Un perfil de trabajo y otro personal evitan mezclar sesiones.", "claves": ["microsoft edge", "edge", "perfiles", "cuentas", "trabajo"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-atajo-menu", "tipo": "atajo", "tema": "navegador", "titulo": "Abrir el menú de Edge con Alt+F", "cuerpo": "Alt+F o Alt+E abren el menú de ajustes y más, desde donde se llega a Historial, Descargas, Extensiones, Imprimir y configuración. Alt+D selecciona la barra de direcciones.", "claves": ["microsoft edge", "edge", "menú", "alt+f", "ajustes", "configuración"], "prioridad": 6, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "edge-atajo-barra-favoritos", "tipo": "atajo", "tema": "navegador", "titulo": "Mostrar u ocultar la barra de favoritos con Ctrl+Shift+B", "cuerpo": "Ctrl+Shift+B alterna la barra de favoritos debajo de la barra de direcciones. Alt+Shift+B pone el foco en el primer elemento de esa barra para navegar con el teclado.", "claves": ["microsoft edge", "edge", "barra de favoritos", "ctrl+shift+b", "mostrar"], "prioridad": 5, "fuente": "https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge", "probado": false, "app": "Microsoft Edge"},
  {"id": "brave-app-ventana", "tipo": "app", "tema": "navegador", "titulo": "Brave: pestañas, Shields y menú", "cuerpo": "Brave se ve como Chrome: pestañas arriba, barra de direcciones y menú de tres puntos. El icono de leon (Brave Shields) en la barra de direcciones muestra y ajusta el bloqueo de anuncios y rastreadores de cada sitio.", "claves": ["brave", "ventana", "interfaz", "shields", "bloqueador"], "prioridad": 6, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-nueva-pestana", "tipo": "atajo", "tema": "navegador", "titulo": "pestañas y ventanas en Brave", "cuerpo": "Ctrl+T abre pestaña, Ctrl+N ventana y Ctrl+Shift+N ventana privada. Ctrl+Shift+T reabre la última pestaña cerrada.", "claves": ["brave", "nueva pestaña", "ctrl+t", "privada", "reabrir"], "prioridad": 9, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-shields", "tipo": "hecho", "tema": "navegador", "titulo": "Brave Shields: bloquear anuncios y rastreadores", "cuerpo": "El icono de leon muestra cuantos anuncios y rastreadores bloqueo el sitio y permite subir o bajar el nivel de bloqueo. Si una página no carga bien, bajar Shields para ese sitio suele resolverlo.", "claves": ["brave", "shields", "bloquear anuncios", "rastreadores", "leon"], "prioridad": 8, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-marcadores", "tipo": "hecho", "tema": "navegador", "titulo": "Marcadores en Brave", "cuerpo": "Ctrl+D guarda el marcador y Ctrl+Shift+O abre el administrador. Ctrl+Shift+B muestra u oculta la barra de marcadores, igual que en Chrome.", "claves": ["brave", "marcadores", "favoritos", "ctrl+d"], "prioridad": 7, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-historial", "tipo": "hecho", "tema": "navegador", "titulo": "Historial y descargas en Brave", "cuerpo": "Ctrl+H abre el historial y Ctrl+J las descargas. Ctrl+Shift+Del borra historial, cookies y cache del rango que se elija.", "claves": ["brave", "historial", "descargas", "ctrl+h", "ctrl+j"], "prioridad": 6, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-buscar", "tipo": "atajo", "tema": "navegador", "titulo": "Buscar en la página y en la web", "cuerpo": "Ctrl+F busca dentro de la página y Ctrl+L lleva a la barra de direcciones para buscar en la web. Ctrl+G salta a la siguiente coincidencia.", "claves": ["brave", "buscar", "ctrl+f", "ctrl+l", "encontrar"], "prioridad": 7, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-zoom", "tipo": "atajo", "tema": "navegador", "titulo": "Zoom de la página en Brave", "cuerpo": "Ctrl+más acerca, Ctrl+menos aleja y Ctrl+0 vuelve al 100%. El zoom queda guardado por sitio.", "claves": ["brave", "zoom", "acercar", "ctrl+0"], "prioridad": 5, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-extensiones", "tipo": "hecho", "tema": "navegador", "titulo": "Extensiones de Chrome en Brave", "cuerpo": "Brave usa la Chrome Web Store: las extensiones se instalan desde ahí y se administran en brave://extensions. No todas las extensiones de Chrome funcionan igual con Shields activo.", "claves": ["brave", "extensiones", "chrome web store", "complementos"], "prioridad": 5, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-devtools", "tipo": "atajo", "tema": "navegador", "titulo": "DevTools en Brave", "cuerpo": "F12 o Ctrl+Shift+I abren las herramientas de desarrollador, igual que en Chrome. Ctrl+Shift+J abre la consola para ver errores de la página.", "claves": ["brave", "devtools", "f12", "consola"], "prioridad": 4, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "brave-imprimir", "tipo": "hecho", "tema": "navegador", "titulo": "Imprimir o guardar PDF en Brave", "cuerpo": "Ctrl+P abre la impresión y en Destination se elige Save as PDF. Es el mismo flujo de Chrome, con las opciones de margenes y escala en More settings.", "claves": ["brave", "imprimir", "pdf", "ctrl+p"], "prioridad": 6, "fuente": "https://support.brave.app/hc/en-us/articles/360032272171-What-keyboard-shortcuts-can-I-use-in-Brave", "probado": false, "app": "Brave"},
  {"id": "firefox-app-ventana", "tipo": "app", "tema": "navegador", "titulo": "Zonas de la ventana de Firefox", "cuerpo": "Firefox tiene las pestañas arriba, la barra de direcciones con buscador y el menú de tres líneas a la derecha. La barra de marcadores se muestra con Ctrl+Shift+B y la barra lateral de historial y marcadores con Ctrl+B o Ctrl+H.", "claves": ["mozilla firefox", "firefox", "ventana", "interfaz", "pestañas", "menú"], "prioridad": 6, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-nueva-pestana", "tipo": "atajo", "tema": "navegador", "titulo": "Nueva pestaña con Ctrl+T", "cuerpo": "Ctrl+T abre una pestaña y Ctrl+N una ventana nueva. Ctrl+Shift+P abre una ventana privada, que no guarda historial al cerrarla.", "claves": ["mozilla firefox", "firefox", "nueva pestaña", "ctrl+t", "privada", "ventana"], "prioridad": 9, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-cerrar-reabrir", "tipo": "atajo", "tema": "navegador", "titulo": "Cerrar con Ctrl+W y reabrir con Ctrl+Shift+T", "cuerpo": "Ctrl+W cierra la pestaña actual y Ctrl+Shift+T reabre la última cerrada. Se puede repetir para recuperar varias en orden inverso.", "claves": ["mozilla firefox", "firefox", "cerrar pestaña", "reabrir", "ctrl+w", "ctrl+shift+t"], "prioridad": 9, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-barra-direcciones", "tipo": "atajo", "tema": "navegador", "titulo": "Ir a la barra de direcciones con Ctrl+L", "cuerpo": "Ctrl+L selecciona la URL para escribir otra; Ctrl+K lleva directo al buscador. Firefox sugiere historial, marcadores y pestañas abiertas mientras se escribe.", "claves": ["mozilla firefox", "firefox", "barra de direcciones", "ctrl+l", "buscar"], "prioridad": 8, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-buscar-pagina", "tipo": "atajo", "tema": "navegador", "titulo": "Buscar en la página con Ctrl+F", "cuerpo": "Ctrl+F abre la barra de búsqueda con el contador de coincidencias; Enter salta a la siguiente y Shift+Enter a la anterior. F3 también avanza a la siguiente coincidencia.", "claves": ["mozilla firefox", "firefox", "buscar en página", "ctrl+f", "f3"], "prioridad": 8, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-recargar", "tipo": "atajo", "tema": "navegador", "titulo": "Recargar con F5 o sin cache", "cuerpo": "F5 o Ctrl+R recargan la página; Ctrl+F5 o Ctrl+Shift+R la recargan ignorando la cache. Esc detiene la carga.", "claves": ["mozilla firefox", "firefox", "recargar", "f5", "cache"], "prioridad": 7, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-marcadores", "tipo": "hecho", "tema": "navegador", "titulo": "Marcar una página y abrir la biblioteca", "cuerpo": "Ctrl+D guarda el marcador y abre el cuadro para elegir carpeta y etiquetas. Ctrl+Shift+O abre la biblioteca con marcadores, historial y descargas.", "claves": ["mozilla firefox", "firefox", "marcadores", "favoritos", "ctrl+d", "biblioteca"], "prioridad": 8, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-historial", "tipo": "hecho", "tema": "navegador", "titulo": "Historial y pestañas recientes", "cuerpo": "Ctrl+H abre la barra lateral de historial y Ctrl+Shift+Del el cuadro para borrar historial, cookies y cache. En el menú de historial están las pestañas cerradas recientemente.", "claves": ["mozilla firefox", "firefox", "historial", "ctrl+h", "borrar", "pestañas cerradas"], "prioridad": 7, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-descargas", "tipo": "hecho", "tema": "navegador", "titulo": "Descargas en Firefox", "cuerpo": "Ctrl+J abre el panel de descargas con el progreso y la opción de abrir carpeta. La carpeta destino se cambia en Settings > General > Downloads.", "claves": ["mozilla firefox", "firefox", "descargas", "ctrl+j", "carpeta"], "prioridad": 6, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-zoom", "tipo": "atajo", "tema": "navegador", "titulo": "Zoom con Ctrl+más y Ctrl+menos", "cuerpo": "Ctrl+más agranda, Ctrl+menos reduce y Ctrl+0 vuelve al 100%. El zoom se recuerda por sitio y Ctrl+Shift+0 lo restablece en todos.", "claves": ["mozilla firefox", "firefox", "zoom", "ctrl+0", "acercar"], "prioridad": 6, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-lector", "tipo": "atajo", "tema": "navegador", "titulo": "Modo lectura con F9", "cuerpo": "F9 activa el modo lectura, que quita menus, anuncios y columnas y deja solo el texto. En el icono de lectura se ajusta el ancho, la fuente y el tema claro u oscuro.", "claves": ["mozilla firefox", "firefox", "modo lectura", "reader", "f9", "leer"], "prioridad": 6, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-captura", "tipo": "hecho", "tema": "navegador", "titulo": "Capturas de pantalla desde Firefox", "cuerpo": "Clic derecho en la página > Take Screenshot permite capturar la zona visible, toda la página o un elemento. La captura se copia o se descarga sin instalar nada.", "claves": ["mozilla firefox", "firefox", "captura", "screenshot", "pantalla"], "prioridad": 5, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-contrasenas", "tipo": "hecho", "tema": "navegador", "titulo": "Contrasenas guardadas y sincronizacion", "cuerpo": "about:logins muestra las contrasenas guardadas y permite editarlas o exportarlas. Con una cuenta de Firefox se sincronizan marcadores, contrasenas y pestañas entre equipos.", "claves": ["mozilla firefox", "firefox", "contrasenas", "about:logins", "sincronizar", "sync"], "prioridad": 6, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-perfiles", "tipo": "hecho", "tema": "navegador", "titulo": "Perfiles de Firefox", "cuerpo": "about:profiles lista los perfiles y permite crear uno nuevo o abrir el gestor de perfiles. Cada perfil tiene sus marcadores, extensiones y sesión aparte.", "claves": ["mozilla firefox", "firefox", "perfiles", "about:profiles", "cuentas"], "prioridad": 5, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-extensiones", "tipo": "hecho", "tema": "navegador", "titulo": "Complementos y temas", "cuerpo": "Ctrl+Shift+A abre el administrador de complementos con extensiones, temas y plugins instalados. ahí se activan, desactivan o quitan, y se busca en addons.mozilla.org.", "claves": ["mozilla firefox", "firefox", "extensiones", "complementos", "addons", "temas"], "prioridad": 6, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-imprimir", "tipo": "hecho", "tema": "navegador", "titulo": "Imprimir o guardar PDF", "cuerpo": "Ctrl+P abre la vista previa de impresión y en Destination se elige Print to File (PDF). En las opciones se ajustan margenes, escala y encabezados.", "claves": ["mozilla firefox", "firefox", "imprimir", "pdf", "ctrl+p"], "prioridad": 7, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-devtools", "tipo": "atajo", "tema": "navegador", "titulo": "Herramientas de desarrollador", "cuerpo": "F12 o Ctrl+Shift+I abren el inspector con Console, Network, Debugger y Storage. Ctrl+Shift+K abre directo la consola.", "claves": ["mozilla firefox", "firefox", "devtools", "f12", "consola"], "prioridad": 5, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "firefox-barra-marcadores", "tipo": "atajo", "tema": "navegador", "titulo": "Mostrar la barra de marcadores", "cuerpo": "Ctrl+Shift+B muestra u oculta la barra de marcadores debajo de la barra de direcciones. Desde ahí se arrastran páginas para guardarlas.", "claves": ["mozilla firefox", "firefox", "barra de marcadores", "ctrl+shift+b"], "prioridad": 5, "fuente": "https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly", "probado": false, "app": "Mozilla Firefox"},
  {"id": "opera-app-ventana", "tipo": "app", "tema": "navegador", "titulo": "Opera: pestañas, barra lateral y menú", "cuerpo": "Opera tiene las pestañas arriba, una barra lateral con accesos a mensajeros y el menú O a la izquierda. El icono de escudo y el de VPN están en la barra de direcciones.", "claves": ["opera", "ventana", "interfaz", "barra lateral", "menú"], "prioridad": 6, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-atajos-basicos", "tipo": "atajo", "tema": "navegador", "titulo": "Atajos de pestañas y ventanas en Opera", "cuerpo": "Ctrl+T abre pestaña, Ctrl+W la cierra y Ctrl+Shift+T reabre la última cerrada. Ctrl+Shift+N abre una ventana privada.", "claves": ["opera", "atajos", "pestañas", "ctrl+t", "privada"], "prioridad": 8, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-buscar", "tipo": "atajo", "tema": "navegador", "titulo": "Buscar en la página en Opera", "cuerpo": "Ctrl+F abre la búsqueda en la página y Ctrl+G salta al siguiente resultado. Ctrl+L lleva a la barra de direcciones para buscar en la web.", "claves": ["opera", "buscar", "ctrl+f", "ctrl+l"], "prioridad": 7, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-descargas", "tipo": "atajo", "tema": "navegador", "titulo": "Descargas e historial en Opera", "cuerpo": "Ctrl+J abre la página de descargas y Ctrl+H la de historial. ahí se ven los archivos descargados y se puede abrir la carpeta destino.", "claves": ["opera", "descargas", "historial", "ctrl+j", "ctrl+h"], "prioridad": 7, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-extensiones", "tipo": "atajo", "tema": "navegador", "titulo": "Extensiones de Opera", "cuerpo": "Ctrl+Shift+E abre la página de extensiones, donde se activan, desactivan o quitan. Opera usa su propia tienda de complementos, aunque acepta muchos de Chrome.", "claves": ["opera", "extensiones", "ctrl+shift+e", "complementos"], "prioridad": 6, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-vpn", "tipo": "hecho", "tema": "navegador", "titulo": "VPN integrada de Opera", "cuerpo": "El icono de VPN en la barra de direcciones activa la VPN sin instalar nada y permite elegir región. Sirve para navegar con otra salida, no para ocultar todo el trafico del equipo.", "claves": ["opera", "vpn", "privacidad", "región"], "prioridad": 6, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-bloqueador", "tipo": "hecho", "tema": "navegador", "titulo": "Bloqueador de anuncios de Opera", "cuerpo": "El escudo de la barra de direcciones muestra cuantos anuncios bloqueo el sitio y permite desactivarlo para esa página. Al desactivarlo se recarga la página sin bloqueo.", "claves": ["opera", "bloqueador", "anuncios", "escudo"], "prioridad": 5, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-workspaces", "tipo": "hecho", "tema": "navegador", "titulo": "Workspaces para separar grupos de pestañas", "cuerpo": "Los Workspaces (icono a la izquierda de las pestañas) agrupan pestañas por tema, por ejemplo trabajo, correo y compras. Se cambia de workspace con clic o con Ctrl+1 a Ctrl+9 según configuración.", "claves": ["opera", "workspaces", "grupos", "pestañas", "organizar"], "prioridad": 5, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-mensajeros", "tipo": "hecho", "tema": "navegador", "titulo": "Mensajeros en la barra lateral", "cuerpo": "La barra lateral abre WhatsApp, Telegram y otros mensajeros dentro de Opera sin cambiar de ventana. Se activan o quitan en Settings > Sidebar.", "claves": ["opera", "barra lateral", "whatsapp", "mensajeros", "sidebar"], "prioridad": 4, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-zoom", "tipo": "atajo", "tema": "navegador", "titulo": "Zoom en Opera", "cuerpo": "Ctrl+más y Ctrl+menos cambian el zoom de la página y Ctrl+0 lo regresa a 100%. F11 pone la ventana en pantalla completa.", "claves": ["opera", "zoom", "ctrl+0", "pantalla completa"], "prioridad": 5, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-marcadores", "tipo": "hecho", "tema": "navegador", "titulo": "Marcadores en Opera", "cuerpo": "Ctrl+Shift+B muestra la barra de marcadores y el icono de corazon en la barra de direcciones guarda la página. El administrador de marcadores está en el menú O > Bookmarks.", "claves": ["opera", "marcadores", "favoritos", "barra"], "prioridad": 5, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "opera-atajos-lista", "tipo": "atajo", "tema": "navegador", "titulo": "Ver la lista completa de atajos de Opera", "cuerpo": "La página oficial de Shortcuts de Opera Help lista los atajos por categoría con la combinacion para Windows y para Mac. Es la referencia para confirmar una combinacion antes de usarla.", "claves": ["opera", "atajos", "lista", "shortcuts", "referencia"], "prioridad": 4, "fuente": "https://help.opera.com/en/latest/shortcuts/", "probado": false, "app": "Opera"},
  {"id": "safari-app-ventana", "tipo": "app", "tema": "navegador", "titulo": "Safari solo existe en macOS e iOS", "cuerpo": "Safari es el navegador de Apple: en Windows no hay versión desde 2012, así que en una PC con Windows no se va a encontrar. En Mac tiene la barra de herramientas con la barra de direcciones inteligente y el botón de barra lateral. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "mac", "apple", "no existe en windows", "interfaz"], "prioridad": 6, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-nueva-pestana", "tipo": "atajo", "tema": "navegador", "titulo": "Nueva pestaña y ventana en Safari", "cuerpo": "Command+T abre una pestaña y Command+N una ventana nueva; Command+Shift+N abre una ventana privada. Command+W cierra la pestaña actual. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "nueva pestaña", "command+t", "privada", "mac"], "prioridad": 8, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-barra-direcciones", "tipo": "atajo", "tema": "navegador", "titulo": "Barra de direcciones con Command+L", "cuerpo": "Command+L selecciona la barra de direcciones inteligente para escribir una URL o una búsqueda. Option+Command+F lleva el cursor al campo de búsqueda del sitio. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "barra de direcciones", "command+l", "buscar"], "prioridad": 8, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-buscar-pagina", "tipo": "atajo", "tema": "navegador", "titulo": "Buscar en la página con Command+F", "cuerpo": "Command+F abre el buscador de la página con el número de coincidencias. Command+G salta a la siguiente y Command+Shift+G a la anterior. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "buscar", "command+f", "encontrar"], "prioridad": 7, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-marcadores", "tipo": "hecho", "tema": "navegador", "titulo": "Marcadores y favoritos en Safari", "cuerpo": "Command+D agrega el marcador y Command+Option+B muestra u oculta la barra de favoritos. Los favoritos se editan en Bookmarks > Edit Bookmarks. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "marcadores", "favoritos", "command+d"], "prioridad": 7, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-historial", "tipo": "hecho", "tema": "navegador", "titulo": "Historial en Safari", "cuerpo": "Command+Y abre el historial y Command+Shift+Delete el cuadro para borrarlo. En el historial se ven las pestañas cerradas recientemente. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "historial", "command+y", "borrar"], "prioridad": 6, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-lector", "tipo": "atajo", "tema": "navegador", "titulo": "Modo lector con Shift+Command+R", "cuerpo": "Shift+Command+R activa el lector, que deja solo el texto del articulo sin menus ni anuncios. El icono de lector en la barra de direcciones hace lo mismo. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "lector", "reader", "shift+command+r"], "prioridad": 6, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-imprimir", "tipo": "hecho", "tema": "navegador", "titulo": "Imprimir o guardar PDF en Safari", "cuerpo": "Command+P abre la impresión y en el menú PDF se elige Save as PDF. Safari también exporta la página como PDF desde File > Export as PDF. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "imprimir", "pdf", "command+p"], "prioridad": 7, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-zoom", "tipo": "atajo", "tema": "navegador", "titulo": "Zoom de la página en Safari", "cuerpo": "Command+más y Command+menos cambian el zoom y Command+0 lo regresa al 100%. El zoom aplica al sitio y se recuerda. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "zoom", "command+0", "acercar"], "prioridad": 5, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "safari-pestanas", "tipo": "hecho", "tema": "navegador", "titulo": "pestañas y vista de pestañas en Safari", "cuerpo": "Command+T abre pestaña y Shift+Command+\\ muestra todas las pestañas abiertas en mosaico. Con muchas pestañas se pueden agrupar en Tab Groups desde la barra lateral. Aviso: Safari solo existe en macOS; en Windows no esta disponible desde 2012.", "claves": ["safari", "pestañas", "tab groups", "grupos"], "prioridad": 5, "fuente": "https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac", "probado": false, "app": "Safari"},
  {"id": "maxthon-app", "tipo": "app", "tema": "navegador", "titulo": "Maxthon: navegador con notas y contrasenas integradas", "cuerpo": "Maxthon se presenta como navegador ligero con Maxnote para guardar notas y recortes web, Passkeeper para contrasenas y sincronizacion en la nube. La ayuda oficial está en docs.maxthon.com.", "claves": ["maxthon", "navegador", "maxnote", "passkeeper", "ayuda"], "prioridad": 5, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "maxthon-maxnote", "tipo": "hecho", "tema": "navegador", "titulo": "Maxnote: guardar notas y recortes de la web", "cuerpo": "Maxnote guarda contenido de páginas y notas y las mantiene accesibles desde cualquier dispositivo con la cuenta. Es la función que Maxthon destaca como centro de su ayuda.", "claves": ["maxthon", "maxnote", "notas", "recortes", "guardar"], "prioridad": 5, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "maxthon-passkeeper", "tipo": "hecho", "tema": "navegador", "titulo": "Passkeeper: contrasenas y autocompletado", "cuerpo": "Passkeeper guarda contrasenas y datos personales, genera contrasenas fuertes y autocompleta el inicio de sesión. Es el gestor propio de Maxthon, equivalente al de otros navegadores.", "claves": ["maxthon", "passkeeper", "contrasenas", "autocompletar"], "prioridad": 5, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "maxthon-pantalla-dividida", "tipo": "hecho", "tema": "navegador", "titulo": "Split Screen: dos páginas en una ventana", "cuerpo": "Split Screen muestra dos páginas al mismo tiempo en la misma ventana, una al lado de la otra. Sirve para comparar o copiar entre sitios sin cambiar de pestaña.", "claves": ["maxthon", "pantalla dividida", "split screen", "dos páginas"], "prioridad": 5, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "maxthon-gestos", "tipo": "hecho", "tema": "navegador", "titulo": "Gestos de ratón para navegar", "cuerpo": "Los gestos de ratón de Maxthon permiten ir atras, adelante, abrir o cerrar pestañas con movimientos del ratón. Se configuran en los ajustes del navegador.", "claves": ["maxthon", "gestos", "ratón", "mouse gestures"], "prioridad": 4, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "maxthon-sincronizacion", "tipo": "hecho", "tema": "navegador", "titulo": "Cloud Sync de marcadores y ajustes", "cuerpo": "Cloud Sync sincroniza marcadores, pestañas, opciones y ajustes entre los dispositivos donde se usa la cuenta. Al cambiar de equipo se continua con las mismas pestañas.", "claves": ["maxthon", "sincronizar", "nube", "marcadores", "cuenta"], "prioridad": 4, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "maxthon-video-flotante", "tipo": "hecho", "tema": "navegador", "titulo": "Video flotante y descarga de video", "cuerpo": "El Video Float bar saca el video de la página a una ventana flotante que queda encima mientras se navega, y desde ahí se puede descargar. Es una de las funciones que Maxthon documenta como propias.", "claves": ["maxthon", "video", "flotante", "descargar video"], "prioridad": 4, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "maxthon-resource-sniffer", "tipo": "hecho", "tema": "navegador", "titulo": "Resource Sniffer para bajar imágenes y medios", "cuerpo": "Resource Sniffer detecta videos, imágenes y musica de la página y permite descargarlos directo al equipo. está pensado para cuando el botón de descarga del sitio no aparece.", "claves": ["maxthon", "resource sniffer", "descargar", "imágenes", "medios"], "prioridad": 4, "fuente": "https://docs.maxthon.com/", "probado": false, "app": "Maxthon"},
  {"id": "vivaldi-app", "tipo": "app", "tema": "navegador", "titulo": "Vivaldi: navegador configurable con menú Alt", "cuerpo": "Vivaldi tiene pestañas arriba, barra lateral de paneles y el menú Vivaldi que se abre con Alt. Casi todo se personaliza en Settings, incluidos atajos, gestos y apariencia.", "claves": ["vivaldi", "ventana", "interfaz", "menú", "alt"], "prioridad": 6, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-atajos-ver", "tipo": "atajo", "tema": "navegador", "titulo": "Ver todos los atajos con Ctrl+F1", "cuerpo": "Ctrl+F1 abre la hoja con todos los atajos disponibles en Vivaldi. también se ven y editan en Settings > Keyboard.", "claves": ["vivaldi", "atajos", "ctrl+f1", "lista", "cheat sheet"], "prioridad": 7, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-configurar-atajos", "tipo": "hecho", "tema": "navegador", "titulo": "Cambiar o quitar atajos en Vivaldi", "cuerpo": "En Settings > Keyboard se busca la acción, se pone el foco en el campo y se presionan las teclas nuevas. Con Clear Shortcut se quita y con Restore Default Keys se vuelve a los originales.", "claves": ["vivaldi", "atajos", "configurar", "settings", "keyboard"], "prioridad": 7, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-atajos-simples", "tipo": "hecho", "tema": "navegador", "titulo": "Single Key Shortcuts de una sola tecla", "cuerpo": "Vivaldi puede usar atajos de una sola tecla, por ejemplo para moverse entre pestañas, y se activan en Settings > Keyboard. Vienen desactivados por defecto porque chocan con la escritura.", "claves": ["vivaldi", "una tecla", "single key", "atajos", "pestañas"], "prioridad": 5, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-comandos-rapidos", "tipo": "hecho", "tema": "navegador", "titulo": "Quick Commands con F2", "cuerpo": "F2 abre Quick Commands, un buscador que ejecuta acciones, abre pestañas y busca en marcadores e historial. Es la vía rápida cuando no se recuerda el atajo.", "claves": ["vivaldi", "quick commands", "f2", "comandos", "buscar"], "prioridad": 6, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-pestanas", "tipo": "hecho", "tema": "navegador", "titulo": "pestañas apiladas y en mosaico", "cuerpo": "Vivaldi permite apilar pestañas relacionadas (Tab Stacking) y ver varias en mosaico (Tab Tiling) desde el menú de la pestaña. Con muchas abiertas, los stacks mantienen el orden.", "claves": ["vivaldi", "pestañas", "stack", "mosaico", "tiling"], "prioridad": 5, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-paneles", "tipo": "hecho", "tema": "navegador", "titulo": "Paneles laterales de Vivaldi", "cuerpo": "La barra lateral abre paneles de marcadores, historial, notas, correo y descargas sin salir de la página. Se eligen en Settings > Panels y se pueden poner a la derecha.", "claves": ["vivaldi", "paneles", "barra lateral", "notas", "descargas"], "prioridad": 5, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-gestos", "tipo": "hecho", "tema": "navegador", "titulo": "Gestos de ratón en Vivaldi", "cuerpo": "Los gestos de ratón ejecutan acciones como atras, adelante, nueva pestaña o cerrar pestaña dibujando con el botón derecho. Se activan y editan en Settings > Mouse > Gestures.", "claves": ["vivaldi", "gestos", "ratón", "mouse gestures"], "prioridad": 4, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-notas", "tipo": "hecho", "tema": "navegador", "titulo": "Notas y capturas dentro del navegador", "cuerpo": "El panel de Notes guarda notas con texto y capturas de la página, y se pueden organizar por carpetas. Es útil para juntar datos de varias páginas sin salir del navegador.", "claves": ["vivaldi", "notas", "capturas", "panel", "organizar"], "prioridad": 4, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "vivaldi-enlaces", "tipo": "atajo", "tema": "navegador", "titulo": "Abrir enlaces en pestaña nueva con Ctrl o Shift", "cuerpo": "Ctrl y clic abre el enlace en una pestaña de fondo, y Shift y clic lo abre en primer plano. Arrastrar el enlace a la barra de pestañas hace lo mismo.", "claves": ["vivaldi", "enlaces", "ctrl+clic", "shift+clic", "pestaña nueva"], "prioridad": 4, "fuente": "https://help.vivaldi.com/desktop/shortcuts/keyboard-shortcuts/", "probado": false, "app": "Vivaldi"},
  {"id": "sap-s4-app", "tipo": "app", "tema": "erp", "titulo": "Que es SAP S/4HANA y como se entra", "cuerpo": "SAP S/4HANA es el ERP de SAP sobre base de datos HANA, en versión on-premise o en la nube; la ayuda oficial está en help.sap.com/docs/SAP_S4HANA_ON-PREMISE. El usuario trabaja en el SAP Fiori launchpad, una página de inicio con mosaicos agrupados por su rol, y no en el SAP GUI clasico.", "claves": ["sap s/4hana", "sap", "s4hana", "erp", "fiori", "launchpad", "entrar"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-fiori", "tipo": "app", "tema": "erp", "titulo": "El launchpad de Fiori: mosaicos por rol", "cuerpo": "El launchpad muestra grupos de mosaicos (por ejemplo Compras, Finanzas, Ventas) y cada mosaico abre una app Fiori. Los grupos y apps visibles dependen del rol asignado, así que dos usuarios ven cosas distintas en la misma empresa.", "claves": ["sap s/4hana", "sap", "fiori", "launchpad", "mosaicos", "rol"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-buscar-app", "tipo": "hecho", "tema": "erp", "titulo": "Buscar una app o un dato desde la barra superior", "cuerpo": "La lupa del launchpad busca apps por nombre y también objetos de negocio, como un número de pedido o un material. Escribir el nombre de la app es la vía rápida cuando no se recuerda en que grupo está el mosaico.", "claves": ["sap s/4hana", "sap", "buscar", "lupa", "app", "pedido", "material"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-favoritos", "tipo": "hecho", "tema": "erp", "titulo": "Guardar apps favoritas en el launchpad", "cuerpo": "Cada mosaico se puede agregar a favoritos para tenerlo siempre arriba, sin depender del grupo del rol. Es lo que ahorra buscar la misma app todos los días.", "claves": ["sap s/4hana", "sap", "favoritos", "mosaico", "acceso rápido"], "prioridad": 4, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-modulos", "tipo": "hecho", "tema": "erp", "titulo": "Modulos que cubre S/4HANA", "cuerpo": "S/4HANA cubre finanzas, compras, ventas, produccion, mantenimiento, inventario y almacenes, calidad y proyectos, con procesos transversales como el cierre contable. La lista exacta de funciones por versión está en la Feature Scope Description oficial.", "claves": ["sap s/4hana", "sap", "modulos", "finanzas", "compras", "ventas", "produccion", "inventario"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-proceso-pedido", "tipo": "hecho", "tema": "erp", "titulo": "El flujo típico de un pedido de venta", "cuerpo": "Un pedido de venta dispara la entrega, la salida de mercancia y la factura, y cada paso actualiza el inventario y la contabilidad. En S/4HANA el documento de ventas se consulta como un objeto con su historial de documentos relacionados.", "claves": ["sap s/4hana", "sap", "pedido de venta", "entrega", "factura", "flujo", "documento"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-documento", "tipo": "hecho", "tema": "erp", "titulo": "Leer un documento de SAP: número y tipo", "cuerpo": "Cada operación genera un documento con un número y un tipo (pedido, entrega, factura, documento material). En la app del documento se ven cabecera, posiciones, estado y el flujo de documentos que lo precede y lo sigue.", "claves": ["sap s/4hana", "sap", "documento", "número", "tipo", "posiciones", "estado"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-estados", "tipo": "hecho", "tema": "erp", "titulo": "Estados que explican por que algo no avanza", "cuerpo": "Los documentos muestran estados como abierto, en proceso, entregado, facturado o bloqueado; un bloqueo de credito o de entrega detiene el flujo. Cuando un paso no se puede ejecutar, lo primero es revisar el estado del documento anterior.", "claves": ["sap s/4hana", "sap", "estado", "bloqueado", "credito", "entrega", "no avanza"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-exportar", "tipo": "hecho", "tema": "erp", "titulo": "Exportar una lista a hoja de calculo", "cuerpo": "Las listas y tablas de las apps Fiori tienen un botón de exportar que genera una hoja de calculo con las columnas visibles. Antes de exportar conviene ajustar filtros y columnas, porque lo exportado es exactamente lo que se ve.", "claves": ["sap s/4hana", "sap", "exportar", "excel", "lista", "tabla", "filtro"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-filtros", "tipo": "hecho", "tema": "erp", "titulo": "Filtrar y guardar variantes", "cuerpo": "Las listas se filtran por campos de la cabecera y permiten guardar la combinacion como variante para reusarla. Sin filtro, una lista de pedidos puede traer miles de filas y volverse inmanejable.", "claves": ["sap s/4hana", "sap", "filtro", "variante", "lista", "buscar"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-usuario", "tipo": "hecho", "tema": "erp", "titulo": "Usuarios, roles y autorizaciones", "cuerpo": "El acceso se da por roles que agrupan autorizaciones; si falta una autorizacion, la app no aparece o el botón falla. Los cambios de rol los hace el equipo de bases o seguridad, no el usuario final.", "claves": ["sap s/4hana", "sap", "usuarios", "roles", "autorizaciones", "permisos"], "prioridad": 5, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-bp", "tipo": "hecho", "tema": "erp", "titulo": "Business Partner: cliente y proveedor en un solo objeto", "cuerpo": "En S/4HANA el cliente y el proveedor son Business Partners con roles; un mismo tercero puede ser cliente y proveedor con datos distintos por rol. Al crear uno se piden datos generales, dirección, datos fiscales y el rol que se le asigna.", "claves": ["sap s/4hana", "sap", "business partner", "cliente", "proveedor", "maestro"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-material", "tipo": "hecho", "tema": "erp", "titulo": "Maestro de materiales", "cuerpo": "El material se crea con su número, descripcion, unidad de medida y datos por área (compras, ventas, MRP, contabilidad). Sin los datos del área, el material existe pero no se puede comprar ni vender.", "claves": ["sap s/4hana", "sap", "material", "maestro", "unidad", "mrp"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_S4HANA_ON-PREMISE", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-s4-ayuda", "tipo": "hecho", "tema": "erp", "titulo": "Donde está la documentacion oficial de S/4HANA", "cuerpo": "La ayuda oficial está en help.sap.com/docs/SAP_S4HANA_ON-PREMISE con Feature Scope Description, Getting Started, Product Assistance y Best Practices. La guia de inicio de la versión 2025 está como PDF en help.sap.com (START_OP2025.pdf).", "claves": ["sap s/4hana", "sap", "documentacion", "ayuda", "manual", "guia"], "prioridad": 5, "fuente": "https://help.sap.com/doc/819cdef021e44d7aad27b31c8bb1ebfc/2025/en-US/START_OP2025.pdf", "probado": false, "app": "SAP S/4HANA"},
  {"id": "sap-b1-app", "tipo": "app", "tema": "erp", "titulo": "Que es SAP Business One", "cuerpo": "SAP Business One es el ERP de SAP para empresas pequenas y medianas, sobre Microsoft SQL Server o SAP HANA. Se trabaja en un cliente Windows con un menú Modules arriba y un árbol de modulos a la izquierda.", "claves": ["sap business one", "sap", "business one", "b1", "pyme", "erp"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-modulos", "tipo": "hecho", "tema": "erp", "titulo": "Modulos de Business One", "cuerpo": "Los modulos principales son Financials, Sales A/R, Purchasing A/P, Business Partners, Inventory, Production, MRP, Service y Reports. Cada modulo abre un submenu con las transacciones y cada transaccion tiene su ventana propia.", "claves": ["sap business one", "sap", "business one", "modulos", "financials", "ventas", "compras", "inventario"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-menu", "tipo": "hecho", "tema": "erp", "titulo": "El menú Modules y el árbol de modulos", "cuerpo": "En la barra superior está Modules y a la izquierda el árbol con los modulos abiertos; hacer clic en un modulo despliega sus transacciones. Con Ctrl+Tab se cambian las ventanas abiertas y con Ctrl+F se busca dentro de la ventana activa.", "claves": ["sap business one", "sap", "business one", "menú", "modulos", "árbol", "ventanas"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-socio", "tipo": "hecho", "tema": "erp", "titulo": "Crear un socio de negocio", "cuerpo": "Business Partners > Business Partner Master Data crea cliente, proveedor o ambos con codigo, nombre, moneda y datos fiscales. El tipo de socio define que pestañas aparecen: ventas, compras, contabilidad o contactos.", "claves": ["sap business one", "sap", "business one", "socio de negocio", "cliente", "proveedor"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-pedido-venta", "tipo": "hecho", "tema": "erp", "titulo": "De pedido de venta a factura", "cuerpo": "Sales A/R > Sales Order crea el pedido; desde ahí se genera la entrega y luego la factura de reserva o la factura A/R. Cada documento copia las líneas del anterior y descuenta inventario en la entrega, no en el pedido.", "claves": ["sap business one", "sap", "business one", "pedido de venta", "entrega", "factura", "ventas"], "prioridad": 7, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-compra", "tipo": "hecho", "tema": "erp", "titulo": "Compras: de orden de compra a factura de proveedor", "cuerpo": "Purchasing A/P > Purchase Order genera la orden; con la llegada de la mercancia se hace Goods Receipt PO y después la A/P Invoice. La factura de proveedor es la que actualiza la cuenta por pagar.", "claves": ["sap business one", "sap", "business one", "compras", "orden de compra", "recepcion", "factura"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-inventario", "tipo": "hecho", "tema": "erp", "titulo": "Inventario y movimientos de almacen", "cuerpo": "Inventory > Inventory Transactions registra entradas, salidas y transferencias entre almacenes; el stock por almacen se consulta en Inventory > Inventory and Production Summary. Un movimiento mal capturado se corrige con el documento inverso, no borrando.", "claves": ["sap business one", "sap", "business one", "inventario", "almacen", "entrada", "salida", "stock"], "prioridad": 6, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-informe", "tipo": "hecho", "tema": "erp", "titulo": "Reportes y consultas en Business One", "cuerpo": "Reports abre los reportes por modulo (ventas, compras, finanzas, inventario) y permite exportarlos a Excel. Con Query Manager o las consultas guardadas se arman listados propios sobre la base.", "claves": ["sap business one", "sap", "business one", "reportes", "informes", "excel", "consulta"], "prioridad": 5, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-cockpit", "tipo": "hecho", "tema": "erp", "titulo": "Cockpit y alertas", "cuerpo": "El Cockpit muestra indicadores y alertas configurables (documentos vencidos, stock bajo, cobranza) en la pantalla de inicio. Se arma por usuario según lo que necesite vigilar.", "claves": ["sap business one", "sap", "business one", "cockpit", "alertas", "indicadores"], "prioridad": 4, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-impresion", "tipo": "hecho", "tema": "erp", "titulo": "Formatos de impresión de documentos", "cuerpo": "Administration > Setup > Print Preferences define el formato de cada documento (pedido, factura, OC) por usuario o por empresa. Los formatos se editan en el Layout Designer, donde se mueven campos y logos.", "claves": ["sap business one", "sap", "business one", "impresión", "formato", "layout", "factura"], "prioridad": 4, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-usuarios", "tipo": "hecho", "tema": "erp", "titulo": "Usuarios y permisos en Business One", "cuerpo": "Administration > Setup > General > Users crea usuarios y Administration > System Initialization > Authorizations define permisos por modulo y por acción. Sin autorizacion, la transaccion aparece en gris o no se puede grabar.", "claves": ["sap business one", "sap", "business one", "usuarios", "permisos", "autorizaciones"], "prioridad": 5, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "sap-b1-ayuda", "tipo": "hecho", "tema": "erp", "titulo": "Documentacion oficial de Business One", "cuerpo": "La ayuda oficial está en help.sap.com/docs/SAP_BUSINESS_ONE con la guia del administrador y el detalle de cada modulo. La versión actual documentada es la 10.0 con sus feature packages.", "claves": ["sap business one", "sap", "business one", "documentacion", "manual", "guia"], "prioridad": 4, "fuente": "https://help.sap.com/docs/SAP_BUSINESS_ONE", "probado": false, "app": "SAP Business One"},
  {"id": "dynamics-app", "tipo": "app", "tema": "erp", "titulo": "Que es Microsoft Dynamics 365", "cuerpo": "Dynamics 365 es un conjunto de aplicaciones de negocio de Microsoft que se pueden usar por separado o combinadas: ventas, servicio al cliente, field service, finanzas, cadena de suministro, comercio, recursos humanos y Business Central para PyMEs. Todas comparten la interfaz web de Microsoft y la búsqueda en la barra superior.", "claves": ["microsoft dynamics 365", "dynamics", "dynamics 365", "erp", "crm", "microsoft"], "prioridad": 7, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-apps", "tipo": "hecho", "tema": "erp", "titulo": "Las apps de Dynamics 365 y para que sirve cada una", "cuerpo": "Sales gestiona oportunidades y pipeline, Customer Service los casos, Finance la contabilidad, Supply Chain Management compras e inventario, Commerce la tienda y Business Central la operación de una PyME. Se licencian por app, no hace falta comprar todas.", "claves": ["microsoft dynamics 365", "dynamics", "apps", "sales", "customer service", "finance", "supply chain"], "prioridad": 7, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-business-central", "tipo": "hecho", "tema": "erp", "titulo": "Business Central: el ERP de Dynamics para PyME", "cuerpo": "Business Central es la app de Dynamics 365 pensada para empresas medianas: finanzas, ventas, compras, inventario, proyectos y fabricacion basica. Se usa en el navegador y tiene su propia documentacion en learn.microsoft.com/dynamics365/business-central.", "claves": ["microsoft dynamics 365", "dynamics", "business central", "pyme", "erp", "finanzas"], "prioridad": 6, "fuente": "https://learn.microsoft.com/en-us/dynamics365/business-central/", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-navegacion", "tipo": "hecho", "tema": "erp", "titulo": "Navegar por Dynamics: barra superior y menú lateral", "cuerpo": "La barra superior tiene el selector de apps (cuadricula), la búsqueda global y el icono de configuración; el menú lateral cambia según la app y el área. Con la búsqueda se llega a registros y a páginas del sistema escribiendo su nombre.", "claves": ["microsoft dynamics 365", "dynamics", "navegar", "menú", "búsqueda", "barra"], "prioridad": 7, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-buscar", "tipo": "hecho", "tema": "erp", "titulo": "búsqueda global y búsqueda por columnas", "cuerpo": "La lupa de la barra superior busca en todos los registros a los que el usuario tiene acceso. Dentro de una lista, la búsqueda por columna filtra solo esa vista y se guarda con la vista personal.", "claves": ["microsoft dynamics 365", "dynamics", "buscar", "búsqueda", "filtrar", "columnas"], "prioridad": 6, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-vistas", "tipo": "hecho", "tema": "erp", "titulo": "Vistas y filtros guardados", "cuerpo": "Cada entidad tiene vistas del sistema (activas, mis registros, abiertas) y el usuario puede crear vistas personales con sus columnas y filtros. Cambiar de vista cambia columnas y orden, no los datos.", "claves": ["microsoft dynamics 365", "dynamics", "vistas", "filtros", "columnas", "personalizar"], "prioridad": 6, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-exportar", "tipo": "hecho", "tema": "erp", "titulo": "Exportar a Excel desde una lista", "cuerpo": "El botón Export to Excel de una lista genera un archivo con las columnas visibles o con la plantilla completa. Lo exportado respeta el filtro y la vista activos, así que primero se ajusta la vista y después se exporta.", "claves": ["microsoft dynamics 365", "dynamics", "exportar", "excel", "lista", "datos"], "prioridad": 6, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-personalizar", "tipo": "hecho", "tema": "erp", "titulo": "Personalizar columnas y vistas", "cuerpo": "En cualquier lista se agregan o quitan columnas y se reordenan; los cambios se guardan como vista personal del usuario. Para que todos vean el cambio hay que editar la vista del sistema, que requiere permiso de personalizacion.", "claves": ["microsoft dynamics 365", "dynamics", "personalizar", "columnas", "vistas", "permisos"], "prioridad": 5, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-registro", "tipo": "hecho", "tema": "erp", "titulo": "Anatomia de un registro en Dynamics", "cuerpo": "Un registro (cuenta, contacto, oportunidad, pedido) se abre en un formulario con campos en la cabecera y pestañas o secciones debajo. El historial y las actividades relacionadas se ven en la columna de timeline del mismo formulario.", "claves": ["microsoft dynamics 365", "dynamics", "registro", "formulario", "cuenta", "oportunidad", "timeline"], "prioridad": 6, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-actividades", "tipo": "hecho", "tema": "erp", "titulo": "Actividades y seguimiento", "cuerpo": "Las actividades (llamada, correo, tarea, cita) se agregan al registro y aparecen en la timeline y en la lista de actividades del usuario. Cerrar una actividad es lo que deja el seguimiento marcado como hecho.", "claves": ["microsoft dynamics 365", "dynamics", "actividades", "tarea", "llamada", "seguimiento"], "prioridad": 5, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-copilot", "tipo": "hecho", "tema": "erp", "titulo": "Copilot dentro de Dynamics 365", "cuerpo": "Microsoft integra Copilot en las apps de Dynamics para resumir registros, redactar correos y responder preguntas sobre los datos. Lo que Copilot puede hacer depende de la licencia y de la configuración que haga el administrador.", "claves": ["microsoft dynamics 365", "dynamics", "copilot", "ia", "resumen", "licencia"], "prioridad": 4, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-permisos", "tipo": "hecho", "tema": "erp", "titulo": "Roles de seguridad en Dynamics", "cuerpo": "El acceso se controla con roles de seguridad que combinan privilegios por entidad y por alcance (propio, equipo, organización). Un usuario sin el rol adecuado ve la app pero no los registros o no puede editar.", "claves": ["microsoft dynamics 365", "dynamics", "roles", "seguridad", "permisos", "alcance"], "prioridad": 5, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-ayuda", "tipo": "hecho", "tema": "erp", "titulo": "Documentacion oficial de Dynamics 365", "cuerpo": "La documentacion está en learn.microsoft.com/dynamics365, con una guia por app y el centro de introduccion cruzada. ahí están también las notas de versión y las guías de implementacion.", "claves": ["microsoft dynamics 365", "dynamics", "documentacion", "manual", "ayuda", "learn"], "prioridad": 5, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "dynamics-atajo", "tipo": "atajo", "tema": "erp", "titulo": "Atajos utiles en la interfaz de Dynamics", "cuerpo": "Alt+M abre el menú de la app y Ctrl+Shift+S guarda y cierra el registro; con el foco en una lista, las flechas navegan y Enter abre el registro. La ayuda de teclado de la interfaz de Microsoft aplica igual en Dynamics.", "claves": ["microsoft dynamics 365", "dynamics", "atajos", "teclado", "guardar", "navegar"], "prioridad": 4, "fuente": "https://learn.microsoft.com/en-us/dynamics365/get-started/intro-crossapp-index", "probado": false, "app": "Microsoft Dynamics 365"},
  {"id": "odoo-app", "tipo": "app", "tema": "erp", "titulo": "Que es Odoo y como se navega", "cuerpo": "Odoo es un ERP modular: cada aplicación (Ventas, CRM, Inventario, Contabilidad, Compras, Fabricacion, Proyectos) se instala por separado y comparte la misma base de datos. Se entra por el navegador y el menú de apps está arriba a la izquierda, en la cuadricula.", "claves": ["odoo", "erp", "apps", "modulos", "navegador"], "prioridad": 7, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-apps-menu", "tipo": "hecho", "tema": "erp", "titulo": "Cambiar de aplicación en Odoo", "cuerpo": "La cuadricula de apps arriba a la izquierda lista las aplicaciones instaladas y al hacer clic se cambia de una a otra sin cerrar sesión. Cada app tiene su propio menú superior con las vistas y acciones.", "claves": ["odoo", "menú de apps", "cambiar", "aplicaciones"], "prioridad": 7, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-vistas", "tipo": "hecho", "tema": "erp", "titulo": "Vistas de lista, formulario y kanban", "cuerpo": "Odoo muestra los registros en lista, formulario o kanban; el icono de vista cambia entre ellos y la eleccion se recuerda por usuario. En el formulario, los botones de estado (Confirmar, Validar, Facturar) mueven el registro al siguiente paso.", "claves": ["odoo", "vistas", "lista", "formulario", "kanban", "estado"], "prioridad": 7, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-etapas", "tipo": "hecho", "tema": "erp", "titulo": "Etapas y flujo de los registros", "cuerpo": "Muchas apps usan etapas (por ejemplo Nuevo, En progreso, Cerrado) que se ven como kanban y se pueden arrastrar. Las etapas son configurables y definen en que punto del proceso está cada registro.", "claves": ["odoo", "etapas", "kanban", "flujo", "proceso"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-actividades", "tipo": "hecho", "tema": "erp", "titulo": "Actividades y recordatorios", "cuerpo": "Las actividades son tareas con fecha y responsable que se cuelgan de un registro y aparecen en el reloj de la barra superior. Sirven para que un seguimiento no se pierda: el registro queda marcado hasta que la actividad se completa.", "claves": ["odoo", "actividades", "recordatorio", "tarea", "seguimiento"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-buscar", "tipo": "hecho", "tema": "erp", "titulo": "Buscar, filtrar y agrupar registros", "cuerpo": "La barra de búsqueda de cada vista permite escribir texto, aplicar filtros predefinidos y agrupar por un campo. Es la forma de pasar de una lista larga a un resumen por cliente, vendedor o etapa.", "claves": ["odoo", "buscar", "filtrar", "agrupar", "lista"], "prioridad": 7, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-informes", "tipo": "hecho", "tema": "erp", "titulo": "Informes y vistas dinamicas", "cuerpo": "Cada app trae informes (ventas por vendedor, inventario por ubicación, balance) y en las listas se puede agrupar y sumar para armar un resumen al vuelo. Los informes se exportan a Excel o PDF desde el mismo menú.", "claves": ["odoo", "informes", "reportes", "agrupar", "excel", "pdf"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-contactos", "tipo": "hecho", "tema": "erp", "titulo": "Contactos y empresas", "cuerpo": "Los contactos son la base de clientes, proveedores y usuarios; una empresa puede tener varios contactos hijos con sus direcciones. Casi todos los documentos (pedido, factura, compra) se ligan a un contacto.", "claves": ["odoo", "contactos", "clientes", "proveedores", "empresa"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-importar", "tipo": "hecho", "tema": "erp", "titulo": "Importar y exportar datos", "cuerpo": "Odoo importa CSV o Excel con una plantilla por modelo y valida los campos antes de cargar; la exportación genera un archivo con las columnas que se elijan. Siempre conviene probar la importación con pocas filas antes de subir todo.", "claves": ["odoo", "importar", "exportar", "csv", "excel", "datos"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-atajos", "tipo": "hecho", "tema": "erp", "titulo": "Atajos de teclado de Odoo", "cuerpo": "Odoo documenta atajos para crear registros, guardar y navegar entre vistas, y en el editor de texto enriquecido hay comandos con barra inclinada. La lista completa está en la documentacion de usuario, en Odoo essentials > Keyboard shortcuts.", "claves": ["odoo", "atajos", "teclado", "shortcuts", "productividad"], "prioridad": 5, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-ventas", "tipo": "hecho", "tema": "erp", "titulo": "Ventas: de presupuesto a factura", "cuerpo": "La app Ventas crea presupuestos que se confirman como pedidos y luego se facturan; el inventario se descuenta al entregar. El estado del pedido (presupuesto, pedido, entregado, facturado) se ve en el formulario y en la vista kanban.", "claves": ["odoo", "ventas", "presupuesto", "pedido", "factura", "entrega"], "prioridad": 7, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-crm", "tipo": "hecho", "tema": "erp", "titulo": "CRM: oportunidades y pipeline", "cuerpo": "CRM maneja oportunidades con etapas, probabilidad y valor esperado, y el pipeline se ve como kanban por etapa. Al ganar una oportunidad se puede convertir en cliente y en pedido de venta.", "claves": ["odoo", "crm", "oportunidades", "pipeline", "etapas"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-inventario", "tipo": "hecho", "tema": "erp", "titulo": "Inventario: productos, ubicaciones y movimientos", "cuerpo": "Inventario controla productos, ubicaciones y movimientos de entrada, salida y transferencia, y permite ajustes de inventario. La trazabilidad por lote o número de serie se activa por producto.", "claves": ["odoo", "inventario", "productos", "ubicaciones", "movimientos", "lote"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-contabilidad", "tipo": "hecho", "tema": "erp", "titulo": "Contabilidad y facturacion", "cuerpo": "La app Contabilidad registra facturas de cliente y proveedor, pagos y asientos, y emite los reportes financieros. La facturacion electronica depende de la localizacion fiscal instalada para el pais.", "claves": ["odoo", "contabilidad", "facturacion", "asientos", "pagos", "reportes"], "prioridad": 6, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "odoo-compras", "tipo": "hecho", "tema": "erp", "titulo": "Compras y recepcion", "cuerpo": "Compras genera solicitudes y ordenes a proveedor; al recibir la mercancia se actualiza el inventario y luego llega la factura del proveedor. La orden muestra cuanto se recibio y cuanto falta por recibir.", "claves": ["odoo", "compras", "orden de compra", "recepcion", "proveedor"], "prioridad": 5, "fuente": "https://www.odoo.com/documentation/20.0/applications.html", "probado": false, "app": "Odoo"},
  {"id": "aspel-app", "tipo": "app", "tema": "erp", "titulo": "Aspel (Siigo Aspel): que incluye", "cuerpo": "Aspel es la familia de software administrativo mexicano de Siigo: SAE para administracion y ventas, COI para contabilidad, NOI para nomina, Facture para facturacion y Banco para conciliacion. Hoy se ofrece también en la nube y todos los productos giran alrededor del CFDI y las obligaciones del SAT.", "claves": ["aspel (siigo aspel)", "aspel", "siigo", "sae", "coi", "noi", "facture", "erp mexicano"], "prioridad": 7, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-sae", "tipo": "hecho", "tema": "erp", "titulo": "SAE: administracion, ventas e inventarios", "cuerpo": "Aspel SAE lleva clientes, productos, inventarios, compras, ventas, cuentas por cobrar y por pagar. Se organiza en catalogos (donde se dan de alta clientes y productos), procesos (donde se capturan documentos) e informes.", "claves": ["aspel (siigo aspel)", "aspel", "sae", "ventas", "inventarios", "clientes", "catalogos"], "prioridad": 7, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-coi", "tipo": "hecho", "tema": "erp", "titulo": "COI: contabilidad y polizas", "cuerpo": "Aspel COI registra polizas de ingresos, egresos y diario, y genera balanza, estado de resultados y balance. Las polizas se capturan a mano o se generan desde SAE cuando los dos sistemas están ligados.", "claves": ["aspel (siigo aspel)", "aspel", "coi", "contabilidad", "polizas", "balanza", "estado de resultados"], "prioridad": 7, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-noi", "tipo": "hecho", "tema": "erp", "titulo": "NOI: nomina y asistencias", "cuerpo": "Aspel NOI calcula nomina, timbra los recibos CFDI y maneja incidencias, percepciones y deducciones. también controla asistencias y jornada, que es lo que la versión actual destaca para la reforma laboral.", "claves": ["aspel (siigo aspel)", "aspel", "noi", "nomina", "cfdi", "incidencias", "asistencias"], "prioridad": 7, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-facture", "tipo": "hecho", "tema": "erp", "titulo": "Facture: facturacion electronica", "cuerpo": "Aspel Facture emite facturas, notas de credito y complementos de pago con timbrado CFDI. Se puede usar solo o conectado a SAE para facturar lo que se vendio.", "claves": ["aspel (siigo aspel)", "aspel", "facture", "facturacion", "cfdi", "timbrado", "nota de credito"], "prioridad": 6, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-banco", "tipo": "hecho", "tema": "erp", "titulo": "Banco: conciliacion bancaria", "cuerpo": "Aspel Banco importa los estados de cuenta y concilia los movimientos contra lo registrado en SAE o COI. Lo que queda sin conciliar se revisa movimiento por movimiento.", "claves": ["aspel (siigo aspel)", "aspel", "banco", "conciliacion", "estado de cuenta", "movimientos"], "prioridad": 5, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-fiscal", "tipo": "hecho", "tema": "erp", "titulo": "Siigo Fiscal: CFDI, IVA y DIOT", "cuerpo": "Siigo Fiscal descarga los CFDI del SAT, revisa su estatus, calcula IVA, genera la DIOT y detecta inconsistencias como RFC invalidos o CFDIs cancelados. también marca proveedores en los supuestos del 69-B (EFOS).", "claves": ["aspel (siigo aspel)", "aspel", "fiscal", "cfdi", "iva", "diot", "sat", "efos"], "prioridad": 6, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-cfdi", "tipo": "hecho", "tema": "erp", "titulo": "CFDI: la factura electronica mexicana", "cuerpo": "El CFDI se timbra contra un PAC y lleva emisor, receptor, conceptos, impuestos y forma de pago; el SAT valida y devuelve el UUID. Cancelar un CFDI requiere motivo y, en varios casos, aceptacion del receptor.", "claves": ["aspel (siigo aspel)", "aspel", "cfdi", "factura electronica", "uuid", "cancelar", "sat"], "prioridad": 6, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-respaldo", "tipo": "hecho", "tema": "erp", "titulo": "Respaldos en los sistemas Aspel", "cuerpo": "Cada sistema Aspel tiene su utileria de respaldo y restauración de la empresa; el respaldo incluye la base de la empresa y sus parametros. Conviene respaldar antes de actualizar versión o de cerrar el ejercicio.", "claves": ["aspel (siigo aspel)", "aspel", "respaldo", "backup", "restaurar", "empresa"], "prioridad": 5, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-usuarios", "tipo": "hecho", "tema": "erp", "titulo": "Usuarios y permisos en Aspel", "cuerpo": "Cada sistema maneja usuarios con permisos por modulo y por proceso, y el acceso se liga a una empresa. Un usuario sin permiso ve el menú pero no puede ejecutar el proceso.", "claves": ["aspel (siigo aspel)", "aspel", "usuarios", "permisos", "acceso", "empresa"], "prioridad": 5, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "aspel-ayuda", "tipo": "hecho", "tema": "erp", "titulo": "Donde está la ayuda de Aspel", "cuerpo": "La ayuda y el centro de asistencia están en el portal de clientes de Siigo Aspel y en aspel.com.mx; la ayuda dentro del programa se abre con F1. No hay un manual completo descargable público: la documentacion vive en el portal de clientes.", "claves": ["aspel (siigo aspel)", "aspel", "ayuda", "manual", "documentacion", "soporte"], "prioridad": 4, "fuente": "https://www.aspel.com.mx/", "probado": false, "app": "Aspel (Siigo Aspel)"},
  {"id": "microsip-app", "tipo": "app", "tema": "erp", "titulo": "Que es Microsip", "cuerpo": "Microsip es un sistema administrativo mexicano para PyMEs que une contabilidad, ventas e inventarios en un solo programa. Se instala en Windows y trabaja con una base de datos por empresa.", "claves": ["microsip", "erp mexicano", "pyme", "contabilidad", "ventas", "inventarios"], "prioridad": 6, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-modulos", "tipo": "hecho", "tema": "erp", "titulo": "Modulos de Microsip", "cuerpo": "Microsip agrupa ventas, compras, inventarios, clientes, proveedores, contabilidad, bancos y nomina en menus separados. El menú principal abre cada modulo y dentro están los catalogos y los procesos.", "claves": ["microsip", "modulos", "ventas", "compras", "inventarios", "contabilidad", "nomina"], "prioridad": 6, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-ventas", "tipo": "hecho", "tema": "erp", "titulo": "Ventas y documentos", "cuerpo": "En ventas se capturan pedidos, remisiones y facturas contra el catalogo de clientes y productos, y cada documento afecta inventario y cuentas por cobrar. El historial del cliente muestra sus documentos y saldos.", "claves": ["microsip", "ventas", "pedido", "remision", "factura", "cliente"], "prioridad": 6, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-inventario", "tipo": "hecho", "tema": "erp", "titulo": "Inventarios y costos", "cuerpo": "El modulo de inventarios controla existencias por almacen, entradas y salidas, y costos por producto. Los reportes de existencias y kardex muestran el movimiento por articulo.", "claves": ["microsip", "inventarios", "existencias", "almacen", "kardex", "costos"], "prioridad": 5, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-cfdi", "tipo": "hecho", "tema": "erp", "titulo": "Facturacion CFDI en Microsip", "cuerpo": "Microsip timbra facturas CFDI y maneja notas de credito y complementos de pago, con los datos fiscales del cliente. La configuración del emisor (RFC, regimen, certificados) se hace una vez en los parametros de la empresa.", "claves": ["microsip", "cfdi", "factura", "timbrado", "sat", "certificado"], "prioridad": 6, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-contabilidad", "tipo": "hecho", "tema": "erp", "titulo": "Contabilidad y polizas en Microsip", "cuerpo": "La contabilidad trabaja con catalogo de cuentas y polizas que se capturan o se generan desde los documentos de ventas y compras. Los estados financieros salen del mismo modulo con la balanza al día.", "claves": ["microsip", "contabilidad", "polizas", "catalogo de cuentas", "balanza"], "prioridad": 5, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-nomina", "tipo": "hecho", "tema": "erp", "titulo": "Nomina y asistencias", "cuerpo": "Microsip calcula nomina con percepciones, deducciones e incidencias y timbra los recibos CFDI. La versión actual incluye control de asistencias y jornada ligado a la nomina.", "claves": ["microsip", "nomina", "asistencias", "cfdi", "incidencias", "jornada"], "prioridad": 5, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-reportes", "tipo": "hecho", "tema": "erp", "titulo": "Reportes y consultas", "cuerpo": "Cada modulo trae reportes (ventas por periodo, existencias, auxiliares contables) y se pueden filtrar por fecha, cliente o almacen. Los reportes se exportan a Excel o PDF para compartirlos.", "claves": ["microsip", "reportes", "informes", "consultas", "excel", "pdf"], "prioridad": 5, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-usuarios", "tipo": "hecho", "tema": "erp", "titulo": "Usuarios y permisos en Microsip", "cuerpo": "Microsip maneja usuarios con permisos por modulo y por proceso, y cada usuario tiene su contrasena. El administrador define quien puede facturar, cancelar o modificar costos.", "claves": ["microsip", "usuarios", "permisos", "contrasena", "administrador"], "prioridad": 4, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "microsip-ayuda", "tipo": "hecho", "tema": "erp", "titulo": "Ayuda y soporte de Microsip", "cuerpo": "Microsip publica información y soporte en microsip.com, y la ayuda del programa se abre desde el menú. El manual completo se entrega con la instalación o se pide al proveedor; no está publicado como PDF libre.", "claves": ["microsip", "ayuda", "soporte", "manual", "documentacion"], "prioridad": 4, "fuente": "https://www.microsip.com/", "probado": false, "app": "Microsip"},
  {"id": "photoshop-app", "tipo": "app", "tema": "diseno", "titulo": "Photoshop: barra de herramientas, paneles y espacio de trabajo", "cuerpo": "A la izquierda está la barra de herramientas (mover V, marco M, lazo L, varita W, recortar C, pincel B, texto T) y a la derecha los paneles de color, capas y propiedades. La ventana del documento tiene la barra de opciones arriba, que cambia según la herramienta activa.", "claves": ["adobe photoshop", "photoshop", "interfaz", "herramientas", "paneles", "capas"], "prioridad": 7, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-abrir-guardar", "tipo": "hecho", "tema": "diseno", "titulo": "Abrir, guardar y formatos de Photoshop", "cuerpo": "Ctrl+O abre un archivo y Ctrl+S guarda en PSD, que conserva capas y mascaras; Ctrl+Shift+S es Guardar como. Para entregar se usa Export As (PNG, JPG) o Save a Copy, porque el PSD no es formato de entrega.", "claves": ["adobe photoshop", "photoshop", "abrir", "guardar", "psd", "png", "jpg"], "prioridad": 9, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-capas", "tipo": "hecho", "tema": "diseno", "titulo": "Capas: el corazon de Photoshop", "cuerpo": "Cada elemento va en su propia capa y el panel Capas (F7) permite ocultarla, bloquearla, cambiarle opacidad y modo de fusion. Ctrl+J duplica la capa seleccionada y Ctrl+Shift+N crea una nueva.", "claves": ["adobe photoshop", "photoshop", "capas", "panel", "opacidad", "fusion"], "prioridad": 9, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-mascara", "tipo": "hecho", "tema": "diseno", "titulo": "Mascara de capa para ocultar sin borrar", "cuerpo": "El botón de mascara en el panel Capas agrega una mascara blanca; pintar con negro oculta y con blanco revela. Es reversible: lo oculto sigue ahí y se recupera pintando de blanco.", "claves": ["adobe photoshop", "photoshop", "mascara", "ocultar", "revelar", "capa"], "prioridad": 8, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-seleccion", "tipo": "hecho", "tema": "diseno", "titulo": "Selecciones con marco, lazo y varita", "cuerpo": "M (marco) selecciona rectangulos y elipses, L (lazo) traza a mano y W (varita) toma por color contiguo; con Shift se suma a la selección y con Alt se resta. Select > Modify > Feather suaviza el borde antes de recortar o rellenar.", "claves": ["adobe photoshop", "photoshop", "selección", "marco", "lazo", "varita", "feather"], "prioridad": 8, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-seleccion-sujeto", "tipo": "hecho", "tema": "diseno", "titulo": "Seleccionar el sujeto automáticamente", "cuerpo": "Select > Subject deja seleccionado el sujeto principal de la foto y Select > Select and Mask pule el borde del pelo o detalles finos. Es el camino rápido para recortar una persona sin dibujar el contorno a mano.", "claves": ["adobe photoshop", "photoshop", "seleccionar sujeto", "recorte", "mascara", "select and mask"], "prioridad": 7, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-recortar", "tipo": "atajo", "tema": "diseno", "titulo": "Recortar con C y enderezar", "cuerpo": "C activa el recorte; al arrastrar se define el área y en la barra de opciones se elige proporcion o se endereza con Straighten. Enter aplica el recorte y Esc lo cancela.", "claves": ["adobe photoshop", "photoshop", "recortar", "crop", "c", "enderezar"], "prioridad": 8, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-capas-ajuste", "tipo": "hecho", "tema": "diseno", "titulo": "Capas de ajuste para corregir color sin destruir", "cuerpo": "El círculo mitad blanco mitad negro del panel Capas agrega capas de ajuste (Brillo/Contraste, Curvas, Tono/Saturacion). El ajuste afecta a las capas de abajo y se puede limitar con una mascara o un grupo de recorte.", "claves": ["adobe photoshop", "photoshop", "ajuste", "curvas", "brillo", "tono", "saturacion"], "prioridad": 8, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-filtros", "tipo": "hecho", "tema": "diseno", "titulo": "Filtros y Smart Filters", "cuerpo": "Filter abre los filtros (Desenfocar, Enfocar, Ruido, Licuar) y con Convert for Smart Filters se aplican de forma editable. El filtro queda en la capa y se puede ocultar o cambiar de intensidad después.", "claves": ["adobe photoshop", "photoshop", "filtros", "smart filter", "licuar", "desenfocar"], "prioridad": 7, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-texto", "tipo": "hecho", "tema": "diseno", "titulo": "Texto y capas de texto", "cuerpo": "T crea texto de punto (clic) o de parrafo (arrastrando un cuadro); la barra de opciones define fuente, tamaño, color e interlineado. El texto queda en su propia capa y se puede convertir en forma o en pixeles con clic derecho.", "claves": ["adobe photoshop", "photoshop", "texto", "tipografia", "t", "parrafo"], "prioridad": 7, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-formas", "tipo": "hecho", "tema": "diseno", "titulo": "Formas vectoriales y relleno", "cuerpo": "U dibuja rectangulos, elipses y formas personalizadas como capas de forma con relleno y trazo vectorial. Se escalan sin perder calidad mientras sigan siendo forma, no pixeles.", "claves": ["adobe photoshop", "photoshop", "formas", "vector", "rectangulo", "trazo"], "prioridad": 6, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-pincel", "tipo": "hecho", "tema": "diseno", "titulo": "Pincel y tamaño del pincel", "cuerpo": "B activa el pincel y los corchetes [ y ] bajan y suben el tamaño; con Shift y corchete se cambia la dureza. El color de frente y de fondo se cambia con D (blanco y negro) y X (intercambiar).", "claves": ["adobe photoshop", "photoshop", "pincel", "b", "tamaño", "color"], "prioridad": 7, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-reparar", "tipo": "hecho", "tema": "diseno", "titulo": "Corregir imperfecciones con Healing y Clone", "cuerpo": "J es Healing Brush (corrige tomando textura alrededor) y S es Clone Stamp (copia de un punto de origen con Alt). Para una mancha pequena, Content-Aware Fill del menú Edit rellena solo con lo de alrededor.", "claves": ["adobe photoshop", "photoshop", "reparar", "healing", "clone", "imperfeccion", "parche"], "prioridad": 7, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-exportar", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar para web: PNG, JPG y tamaño", "cuerpo": "File > Export > Export As elige formato, calidad y escala; para varios tamanos a la vez está File > Export > Export As con prefijos. File > Save a Copy sirve cuando se quiere conservar el PSD y además sacar el JPG.", "claves": ["adobe photoshop", "photoshop", "exportar", "png", "jpg", "web", "tamaño"], "prioridad": 9, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-pdf", "tipo": "hecho", "tema": "diseno", "titulo": "Guardar un PDF desde Photoshop", "cuerpo": "File > Save a Copy y elegir Photoshop PDF permite guardar con capas o aplanado y con opciones de compresion. Para un PDF de impresión conviene aplanar y revisar el perfil de color.", "claves": ["adobe photoshop", "photoshop", "pdf", "guardar", "imprimir"], "prioridad": 6, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-mesas", "tipo": "hecho", "tema": "diseno", "titulo": "Mesas de trabajo (artboards)", "cuerpo": "Las artboards permiten tener varias piezas en un mismo documento, cada una con su tamaño; se crean con la herramienta Artboard o desde Layers > Artboards. Al exportar se elige que mesas salen y con que nombre.", "claves": ["adobe photoshop", "photoshop", "artboard", "mesa de trabajo", "varias piezas"], "prioridad": 5, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-objetos-inteligentes", "tipo": "hecho", "tema": "diseno", "titulo": "Objetos inteligentes", "cuerpo": "Convert to Smart Object empaqueta la capa para escalarla sin perder calidad y para aplicar filtros editables. Doble clic en la miniatura abre el contenido y al guardarlo se actualiza en el documento.", "claves": ["adobe photoshop", "photoshop", "smart object", "objeto inteligente", "escalar"], "prioridad": 6, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "photoshop-atajos", "tipo": "atajo", "tema": "diseno", "titulo": "Atajos que se usan todo el tiempo en Photoshop", "cuerpo": "V mover, M marco, L lazo, W varita, C recortar, B pincel, T texto, J healing, S clone, G degradado, Ctrl+Z deshacer, Ctrl+D quitar selección, Ctrl+T transformar. Espacio con el botón presionado hace pan y Alt con la rueda hace zoom.", "claves": ["adobe photoshop", "photoshop", "atajos", "teclado", "herramientas", "zoom"], "prioridad": 8, "fuente": "https://helpx.adobe.com/photoshop/user-guide.html", "probado": false, "app": "Adobe Photoshop"},
  {"id": "illustrator-app", "tipo": "app", "tema": "diseno", "titulo": "Illustrator: mesa de trabajo, paneles y vector", "cuerpo": "Illustrator trabaja con vectores: la mesa de trabajo es la hoja y el panel de capas y propiedades está a la derecha. La barra de herramientas tiene selección (V), selección directa (A), pluma (P), formas, texto (T) y mano (H).", "claves": ["adobe illustrator", "illustrator", "interfaz", "mesa de trabajo", "vector", "herramientas"], "prioridad": 7, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-mesas", "tipo": "hecho", "tema": "diseno", "titulo": "Mesas de trabajo y tamanos", "cuerpo": "La herramienta Artboard (Shift+O) crea y ajusta mesas; con el panel Artboards se cambian tamanos, orden y nombres. Al exportar se puede sacar cada mesa como archivo aparte.", "claves": ["adobe illustrator", "illustrator", "artboard", "mesa", "tamaño", "exportar"], "prioridad": 7, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-pluma", "tipo": "hecho", "tema": "diseno", "titulo": "La pluma P: dibujar con curvas", "cuerpo": "P coloca puntos de ancla; arrastrar al hacer clic crea curvas y Alt rompe el manejador para hacer una esquina. Con A (selección directa) se mueven puntos y manejadores para corregir la curva.", "claves": ["adobe illustrator", "illustrator", "pluma", "pen", "curva", "punto de ancla"], "prioridad": 9, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-formas", "tipo": "hecho", "tema": "diseno", "titulo": "Formas y Pathfinder", "cuerpo": "M dibuja rectangulos y L elipses; con Alt se dibujan desde el centro y con Shift salen proporcionales. El panel Pathfinder combina formas con Unite, Minus Front, Intersect y Exclude.", "claves": ["adobe illustrator", "illustrator", "formas", "pathfinder", "unir", "recortar"], "prioridad": 8, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-trazo", "tipo": "hecho", "tema": "diseno", "titulo": "Trazo, grosor y extremos", "cuerpo": "El panel Stroke define grosor, tipo de línea, extremos y esquinas; con Width Tool (Shift+W) se varía el grosor a lo largo del trazo. Object > Path > Outline Stroke convierte el trazo en contorno rellenable.", "claves": ["adobe illustrator", "illustrator", "trazo", "stroke", "grosor", "contorno"], "prioridad": 7, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-relleno", "tipo": "hecho", "tema": "diseno", "titulo": "Relleno, degradado y muestras", "cuerpo": "El panel Color y Swatches define el relleno; G crea un degradado y el panel Gradient ajusta tipos y paradas. Con Eyedropper (I) se copia color y estilo de otro objeto.", "claves": ["adobe illustrator", "illustrator", "relleno", "degradado", "color", "swatches"], "prioridad": 7, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-texto", "tipo": "hecho", "tema": "diseno", "titulo": "Texto y texto en trazado", "cuerpo": "T hace texto de punto o de área; Type > Create Outlines convierte el texto en contornos para que no dependa de la fuente. Antes de convertir conviene duplicar la capa de texto para poder editarlo después.", "claves": ["adobe illustrator", "illustrator", "texto", "outlines", "contornos", "tipografia"], "prioridad": 8, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-capas", "tipo": "hecho", "tema": "diseno", "titulo": "Capas y subcapas", "cuerpo": "El panel Layers organiza objetos en capas y subcapas; cada capa se bloquea u oculta y tiene su color de selección. Para trabajar ordenado conviene una capa por grupo de elementos.", "claves": ["adobe illustrator", "illustrator", "capas", "layers", "organizar", "bloquear"], "prioridad": 6, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-exportar-svg", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar SVG para web", "cuerpo": "File > Export > Export As con formato SVG genera el vector para web y permite elegir si el texto va como texto o como contorno. Para iconos conviene SVG; para impresión, PDF.", "claves": ["adobe illustrator", "illustrator", "svg", "exportar", "web", "icono"], "prioridad": 8, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-exportar-pdf", "tipo": "hecho", "tema": "diseno", "titulo": "Guardar PDF para impresión", "cuerpo": "File > Save As > Adobe PDF elige el preset (High Quality Print, Press Quality) y marcas de recorte en Marks and Bleeds. Antes de mandar a imprenta se revisan fuentes, imágenes vinculadas y sangrado.", "claves": ["adobe illustrator", "illustrator", "pdf", "imprimir", "sangrado", "preset"], "prioridad": 8, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-exportar-png", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar PNG y JPG", "cuerpo": "File > Export > Export As con PNG permite fondo transparente y escala; JPG comprime y no lleva transparencia. El tamaño en pixeles se fija en el cuadro de exportación, no en la mesa de trabajo.", "claves": ["adobe illustrator", "illustrator", "png", "jpg", "exportar", "transparente"], "prioridad": 8, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-alinear", "tipo": "hecho", "tema": "diseno", "titulo": "Alinear y distribuir objetos", "cuerpo": "El panel Align (Window > Align) alinea por bordes o centros y distribuye espacios; la opción Key Object alinea todo respecto al objeto elegido. Es la forma de dejar una fila de iconos pareja.", "claves": ["adobe illustrator", "illustrator", "alinear", "distribuir", "ordenar", "objetos"], "prioridad": 6, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-mascara", "tipo": "hecho", "tema": "diseno", "titulo": "Mascara de recorte", "cuerpo": "Se pone la forma que recorta arriba del objeto y se usa Object > Clipping Mask > Make (Ctrl+7). La mascara se libera con Ctrl+Alt+7 y no borra lo que queda fuera.", "claves": ["adobe illustrator", "illustrator", "mascara de recorte", "clipping mask", "recortar"], "prioridad": 6, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "illustrator-atajos", "tipo": "atajo", "tema": "diseno", "titulo": "Atajos de Illustrator", "cuerpo": "V selección, A selección directa, P pluma, T texto, M rectangulo, L elipse, G degradado, I cuentagotas, Shift+W grosor, Ctrl+G agrupar, Ctrl+Shift+O crear contornos, Ctrl+7 mascara. Espacio hace pan y Ctrl+0 encuadra la mesa.", "claves": ["adobe illustrator", "illustrator", "atajos", "teclado", "herramientas"], "prioridad": 7, "fuente": "https://helpx.adobe.com/illustrator/user-guide.html", "probado": false, "app": "Adobe Illustrator"},
  {"id": "indesign-app", "tipo": "app", "tema": "diseno", "titulo": "InDesign: páginas, marcos y paneles", "cuerpo": "InDesign arma documentos de varias páginas: el panel Pages controla páginas y pliegos, el panel Layers el orden y los paneles Paragraph y Character el texto. La mesa de trabajo muestra las páginas una al lado de otra.", "claves": ["adobe indesign", "indesign", "interfaz", "páginas", "marcos", "paneles"], "prioridad": 7, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-documento", "tipo": "hecho", "tema": "diseno", "titulo": "Crear un documento con tamaño y margenes", "cuerpo": "File > New > Document pide tamaño de página, orientación, margenes, columnas y bleed. El bleed es el sangrado que la imprenta necesita; si no se pone al inicio, se ajusta en File > Document Setup.", "claves": ["adobe indesign", "indesign", "documento", "tamaño", "margenes", "sangrado", "bleed"], "prioridad": 8, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-paginas", "tipo": "hecho", "tema": "diseno", "titulo": "Agregar, duplicar y ordenar páginas", "cuerpo": "El panel Pages permite insertar páginas, duplicarlas y arrastrarlas para cambiar el orden; con varios pliegos se ven dos páginas juntas. Para una página distinta se usa una página maestra aparte.", "claves": ["adobe indesign", "indesign", "páginas", "pages", "duplicar", "ordenar"], "prioridad": 7, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-maestras", "tipo": "hecho", "tema": "diseno", "titulo": "páginas maestras para repetir encabezados y folios", "cuerpo": "Window > Pages > Master Pages guarda elementos que se repiten (folio, encabezado, margenes). Al aplicar la maestra a una página, los elementos se ven pero solo se editan en la maestra, salvo que se liberen.", "claves": ["adobe indesign", "indesign", "página maestra", "master", "folio", "encabezado"], "prioridad": 7, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-marco-texto", "tipo": "hecho", "tema": "diseno", "titulo": "Marcos de texto y enlazado", "cuerpo": "T crea un marco de texto o hace clic y arrastra; el cuadro rojo con + indica que el texto no cabe y se enlaza a otro marco con un clic. Con el texto enlazado el contenido fluye de una página a otra.", "claves": ["adobe indesign", "indesign", "marco de texto", "enlazar", "texto", "páginas"], "prioridad": 8, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-estilos-parrafo", "tipo": "hecho", "tema": "diseno", "titulo": "Estilos de parrafo y de caracter", "cuerpo": "El panel Paragraph Styles guarda fuente, tamaño, interlineado y sangrias de un tipo de parrafo; Character Styles hace lo mismo para una parte del texto. Cambiar el estilo actualiza todo el documento de una vez.", "claves": ["adobe indesign", "indesign", "estilos", "parrafo", "caracter", "tipografia"], "prioridad": 8, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-imagenes", "tipo": "hecho", "tema": "diseno", "titulo": "Colocar imágenes y revisar vinculos", "cuerpo": "File > Place (Ctrl+D) coloca la imagen en un marco; el panel Links muestra si el archivo está vinculado o modificado. Al mover el archivo original, el vinculo se rompe y hay que relocalizarlo.", "claves": ["adobe indesign", "indesign", "imágenes", "place", "vinculos", "links"], "prioridad": 8, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-ajuste-marco", "tipo": "hecho", "tema": "diseno", "titulo": "Ajustar la imagen al marco", "cuerpo": "Object > Fitting tiene Fill Frame Proportionally, Fit Content Proportionally y Center Content para encajar la imagen sin deformarla. Con Alt y Shift se recorta el marco sin mover la imagen.", "claves": ["adobe indesign", "indesign", "ajustar", "marco", "imagen", "recortar"], "prioridad": 7, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-tablas", "tipo": "hecho", "tema": "diseno", "titulo": "Tablas en InDesign", "cuerpo": "Table > Insert Table pide filas y columnas; Table > Table Options ajusta bordes y relleno. El texto de una tabla se puede importar desde Excel y conserva filas y columnas.", "claves": ["adobe indesign", "indesign", "tabla", "insertar", "filas", "columnas"], "prioridad": 6, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-preflight", "tipo": "hecho", "tema": "diseno", "titulo": "Preflight antes de exportar", "cuerpo": "Window > Output > Preflight revisa fuentes faltantes, imágenes de baja resolución, vinculos rotos y color. Un documento con errores de preflight puede salir con texto en otra fuente o imágenes borrosas.", "claves": ["adobe indesign", "indesign", "preflight", "revisar", "fuentes", "resolución"], "prioridad": 7, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-exportar-pdf", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar PDF para imprenta", "cuerpo": "File > Export > Adobe PDF elige el preset (PDF/X-4 para imprenta) e incluye marcas, sangrado y perfiles de color. Para revisar en pantalla basta PDF/X-1a o High Quality Print sin marcas.", "claves": ["adobe indesign", "indesign", "pdf", "exportar", "imprenta", "preset"], "prioridad": 9, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-empaquetar", "tipo": "hecho", "tema": "diseno", "titulo": "Empaquetar el documento con sus fuentes e imágenes", "cuerpo": "File > Package copia el documento, las fuentes y las imágenes a una carpeta y genera un reporte. Es lo que se manda a la imprenta para que no falte nada.", "claves": ["adobe indesign", "indesign", "package", "empaquetar", "fuentes", "imágenes"], "prioridad": 8, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "indesign-atajos", "tipo": "atajo", "tema": "diseno", "titulo": "Atajos de InDesign", "cuerpo": "V selección, T texto, M rectangulo, F marco de imagen, Ctrl+D colocar, Ctrl+Shift+E exportar, Ctrl+E exportar PDF, W vista previa, Ctrl+0 encuadrar página. Con Alt y la rueda se hace zoom.", "claves": ["adobe indesign", "indesign", "atajos", "teclado", "colocar", "exportar"], "prioridad": 7, "fuente": "https://helpx.adobe.com/indesign/user-guide.html", "probado": false, "app": "Adobe InDesign"},
  {"id": "coreldraw-app", "tipo": "app", "tema": "diseno", "titulo": "CorelDRAW: mesa de trabajo y caja de herramientas", "cuerpo": "CorelDRAW trabaja con vectores sobre una mesa de trabajo; a la izquierda está la caja de herramientas (Pick, Shape, Bezier, Rectangulo, Elipse, Texto) y a la derecha los paneles de color y objetos. La barra de propiedades cambia según la herramienta activa.", "claves": ["coreldraw", "interfaz", "mesa de trabajo", "herramientas", "vector"], "prioridad": 7, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-seleccion", "tipo": "hecho", "tema": "diseno", "titulo": "Seleccionar y transformar objetos", "cuerpo": "La herramienta Pick selecciona objetos y muestra tiradores para escalar y rotar; con clic otra vez se cambia a rotación o inclinación. Con Shift se seleccionan varios y Ctrl+G los agrupa.", "claves": ["coreldraw", "seleccionar", "escalar", "rotar", "agrupar"], "prioridad": 7, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-forma", "tipo": "hecho", "tema": "diseno", "titulo": "Herramienta Shape para editar nodos", "cuerpo": "Shape (F10) edita los nodos de la curva: se mueven, se agregan con doble clic y se convierten en curva, línea o simetricos. Es el equivalente a la selección directa de Illustrator.", "claves": ["coreldraw", "shape", "nodos", "curva", "editar"], "prioridad": 7, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-bezier", "tipo": "hecho", "tema": "diseno", "titulo": "Dibujar curvas con Bezier", "cuerpo": "La herramienta Bezier coloca nodos y arrastra para sacar los manejadores de la curva. Con la herramienta Freehand se dibuja a mano y luego se suaviza.", "claves": ["coreldraw", "bezier", "curva", "manejadores", "freehand"], "prioridad": 6, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-recortar-soldar", "tipo": "hecho", "tema": "diseno", "titulo": "Shaping: soldar, recortar e intersectar", "cuerpo": "El menú Object > Shaping tiene Weld, Trim, Intersect y Simplify para combinar dos formas. Se elige el modo, se seleccionan las dos formas y se aplica; el resultado es una sola curva.", "claves": ["coreldraw", "shaping", "soldar", "weld", "recortar", "intersectar"], "prioridad": 7, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-relleno", "tipo": "hecho", "tema": "diseno", "titulo": "Relleno uniforme, degradado y de patrón", "cuerpo": "La herramienta Fill abre relleno uniforme, degradado, de patrón, de textura y PostScript; el color se elige en la paleta o en el cuadro de color. El contorno se define aparte con la herramienta Outline.", "claves": ["coreldraw", "relleno", "degradado", "patrón", "contorno"], "prioridad": 7, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-texto", "tipo": "hecho", "tema": "diseno", "titulo": "Texto artistico y de parrafo", "cuerpo": "La herramienta Text crea texto artistico (una línea, se deforma libre) o de parrafo (un bloque con ajuste). Text > Fit Text to Path pone el texto sobre una curva.", "claves": ["coreldraw", "texto", "parrafo", "artistico", "fit to path"], "prioridad": 7, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-exportar", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar a PDF, PNG y SVG", "cuerpo": "File > Export elige el formato; para imprenta conviene PDF con marcas y sangrado, para web PNG con transparencia. Al exportar se elige la resolución y el área (solo selección, página o dibujo completo).", "claves": ["coreldraw", "exportar", "pdf", "png", "svg"], "prioridad": 8, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "coreldraw-imprimir", "tipo": "hecho", "tema": "diseno", "titulo": "Preparar para imprimir", "cuerpo": "File > Print Preview muestra la página, el sangrado y las marcas; en Layout se elige tamaño de hoja y posición. Antes de imprimir se revisa que no haya objetos fuera de la página ni fuentes sin convertir.", "claves": ["coreldraw", "imprimir", "sangrado", "marcas", "página"], "prioridad": 6, "fuente": "https://www.corel.com/en/", "probado": false, "app": "CorelDRAW"},
  {"id": "gimp-app", "tipo": "app", "tema": "diseno", "titulo": "GIMP: ventana, caja de herramientas y capas", "cuerpo": "GIMP abre con la caja de herramientas a la izquierda, el área de imagen al centro y el panel de capas, canales y trazados a la derecha. Los menus son File, Edit, Select, View, Image, Layer, Colors, Tools y Filters.", "claves": ["gimp", "interfaz", "herramientas", "capas", "menus"], "prioridad": 6, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-capas", "tipo": "hecho", "tema": "diseno", "titulo": "Capas y mascaras en GIMP", "cuerpo": "Ctrl+Shift+N crea una capa y el panel Layers permite ocultarla, cambiar opacidad y modo de fusion. Con clic derecho > Add Layer Mask se agrega una mascara para ocultar partes sin borrar.", "claves": ["gimp", "capas", "mascara", "opacidad", "fusion"], "prioridad": 8, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-seleccion", "tipo": "hecho", "tema": "diseno", "titulo": "Selecciones en GIMP", "cuerpo": "R selecciona rectangulo, E elipse y U la varita por color; con Shift se suma y con Ctrl se resta. Select > Feather suaviza el borde y Select > None (Ctrl+Shift+A) quita la selección.", "claves": ["gimp", "selección", "varita", "feather", "rectangulo"], "prioridad": 7, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-recortar", "tipo": "hecho", "tema": "diseno", "titulo": "Recortar la imagen", "cuerpo": "Shift+C activa Crop; se arrastra el área y Enter aplica. Image > Canvas Size cambia el lienzo sin escalar el contenido, que es distinto de Image > Scale Image.", "claves": ["gimp", "recortar", "crop", "lienzo", "escalar"], "prioridad": 7, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-reparar", "tipo": "hecho", "tema": "diseno", "titulo": "Corregir con Healing y Clone", "cuerpo": "H es Healing (toma textura alrededor) y C Clone (copia desde un origen con Ctrl). Para imperfecciones pequenas, Filters > Enhance > Despeckle o el pincel de curacion resuelven sin complicacion.", "claves": ["gimp", "healing", "clone", "reparar", "imperfeccion"], "prioridad": 6, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-color", "tipo": "hecho", "tema": "diseno", "titulo": "Ajustes de color y niveles", "cuerpo": "Colors > Levels y Colors > Curves corrigen brillo y contraste; Colors > Hue-Saturation cambia tono y saturacion. Todos los ajustes son destructivos en la capa activa, así que conviene duplicarla antes.", "claves": ["gimp", "color", "niveles", "curvas", "saturacion"], "prioridad": 7, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-texto", "tipo": "hecho", "tema": "diseno", "titulo": "Texto en GIMP", "cuerpo": "T crea una capa de texto; en el panel de opciones se elige fuente, tamaño y color. El texto se puede editar mientras siga siendo capa de texto; al convertirlo en imagen ya no se cambia.", "claves": ["gimp", "texto", "tipografia", "capa"], "prioridad": 6, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-trazados", "tipo": "hecho", "tema": "diseno", "titulo": "Trazados (paths) para recortes limpios", "cuerpo": "La herramienta Paths dibuja con curvas y luego Select > From Path convierte el trazado en selección. Es la forma de recortar con precisión sin depender del pulso.", "claves": ["gimp", "trazados", "paths", "recorte", "selección"], "prioridad": 6, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-exportar", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar PNG y JPG en GIMP", "cuerpo": "Ctrl+Shift+E abre Export As y elige el formato y la carpeta; Ctrl+E repite la última exportación. El archivo .xcf es el proyecto con capas, no el archivo de entrega.", "claves": ["gimp", "exportar", "png", "jpg", "xcf"], "prioridad": 9, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "gimp-atajos", "tipo": "atajo", "tema": "diseno", "titulo": "Atajos de GIMP", "cuerpo": "R rectangulo, E elipse, U varita, C clone, H healing, T texto, B pincel, Shift+C recortar, Ctrl+Z deshacer, Ctrl+Shift+E exportar. Espacio hace pan y Ctrl con la rueda hace zoom.", "claves": ["gimp", "atajos", "teclado", "herramientas"], "prioridad": 6, "fuente": "https://docs.gimp.org/2.10/en/", "probado": false, "app": "GIMP"},
  {"id": "inkscape-app", "tipo": "app", "tema": "diseno", "titulo": "Inkscape: mesa de dibujo y herramientas de vector", "cuerpo": "Inkscape abre con la caja de herramientas a la izquierda (Selector, Nodos, Bezier, Formas, Texto) y los paneles de relleno y trazo a la derecha. El documento se mide en pixeles o milimetros y guarda en SVG.", "claves": ["inkscape", "interfaz", "svg", "herramientas", "vector"], "prioridad": 6, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-bezier", "tipo": "hecho", "tema": "diseno", "titulo": "Dibujar con la pluma Bezier", "cuerpo": "B activa Bezier: clic para esquinas y arrastrar para curvas; Enter termina el trazado. Con el selector de nodos (N) se ajustan puntos y manejadores.", "claves": ["inkscape", "bezier", "pluma", "curva", "nodos"], "prioridad": 8, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-nodos", "tipo": "hecho", "tema": "diseno", "titulo": "Editar nodos con N", "cuerpo": "N activa el editor de nodos: se mueven, se agregan con doble clic y se convierten en esquina o suavizados. Con las teclas de nodo se rompe o une el trazado.", "claves": ["inkscape", "nodos", "editar", "esquina", "suavizar"], "prioridad": 7, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-operaciones", "tipo": "hecho", "tema": "diseno", "titulo": "Operaciones de trazado: unir, diferencia, intersección", "cuerpo": "Path > unión, Difference, Intersection y Exclusion combinan dos trazados seleccionados. Path > Stroke to Path convierte el trazo en contorno relleno.", "claves": ["inkscape", "path", "unir", "diferencia", "intersección", "trazo"], "prioridad": 7, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-relleno", "tipo": "hecho", "tema": "diseno", "titulo": "Relleno y trazo", "cuerpo": "El panel Fill and Stroke (Ctrl+Shift+F) define color, degradado, patrón, grosor y estilo de línea. El relleno puede ser plano, lineal, radial o de patrón.", "claves": ["inkscape", "relleno", "trazo", "degradado", "grosor"], "prioridad": 7, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-texto", "tipo": "hecho", "tema": "diseno", "titulo": "Texto y texto en trazado", "cuerpo": "T crea texto; Text > Put on Path lo pega a un trazado y Text > Convert to Path lo vuelve contorno. Convertir a trazado es lo que evita que cambie la fuente al abrir en otro equipo.", "claves": ["inkscape", "texto", "put on path", "contorno", "tipografia"], "prioridad": 6, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-exportar", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar PNG y SVG", "cuerpo": "File > Export PNG Image permite elegir la selección, la página o el dibujo completo y la resolución en dpi. El SVG se guarda con Save As y es el formato nativo editable.", "claves": ["inkscape", "exportar", "png", "svg", "dpi"], "prioridad": 8, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-alinear", "tipo": "hecho", "tema": "diseno", "titulo": "Alinear y distribuir con el panel Align", "cuerpo": "Object > Align and Distribute alinea por bordes o centros y distribuye espacios iguales. Con Relative to se elige si se alinea a la página, al dibujo o a la selección.", "claves": ["inkscape", "alinear", "distribuir", "panel", "objetos"], "prioridad": 5, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "inkscape-capas", "tipo": "hecho", "tema": "diseno", "titulo": "Capas en Inkscape", "cuerpo": "Layer > Add Layer crea capas y el panel Layers permite ocultarlas, bloquearlas y reordenarlas. Cada capa es un grupo de objetos que se puede mover junto.", "claves": ["inkscape", "capas", "layers", "bloquear", "ordenar"], "prioridad": 5, "fuente": "https://inkscape.org/doc/", "probado": false, "app": "Inkscape"},
  {"id": "figma-app", "tipo": "app", "tema": "diseno", "titulo": "Figma: archivos, páginas y paneles", "cuerpo": "Figma trabaja en el navegador o en la app de escritorio: a la izquierda están las capas y páginas, al centro el lienzo y a la derecha las propiedades de diseno, prototipo e inspeccion. Los archivos viven en la nube y se comparten por enlace.", "claves": ["figma", "interfaz", "paneles", "capas", "navegador"], "prioridad": 7, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-frames", "tipo": "hecho", "tema": "diseno", "titulo": "Frames: los marcos de trabajo", "cuerpo": "F crea un frame, que es el equivalente a una mesa de trabajo y puede tener tamaño de pantalla de celular o escritorio. Los frames se anidan y se exportan como una sola imagen.", "claves": ["figma", "frame", "marco", "pantalla", "exportar"], "prioridad": 8, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-componentes", "tipo": "hecho", "tema": "diseno", "titulo": "Componentes e instancias", "cuerpo": "Ctrl+Alt+K convierte la selección en componente; al duplicarlo se crea una instancia ligada al principal. Cambiar el componente actualiza todas las instancias, y las variantes agrupan versiones del mismo componente.", "claves": ["figma", "componente", "instancia", "variantes", "sistema de diseno"], "prioridad": 9, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-auto-layout", "tipo": "hecho", "tema": "diseno", "titulo": "Auto layout para que el contenido se acomode solo", "cuerpo": "Shift+A agrega auto layout a un frame: define dirección, espacio y relleno, y el contenido se reacomoda al cambiar textos o agregar elementos. Es lo que hace que un botón crezca con su etiqueta.", "claves": ["figma", "auto layout", "acomodar", "responsive", "frame"], "prioridad": 8, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-estilos", "tipo": "hecho", "tema": "diseno", "titulo": "Estilos de color y de texto", "cuerpo": "Los estilos guardan colores y tipografias reutilizables; cambiar el estilo actualiza todo lo que lo usa. Con variables se manejan temas claro y oscuro desde un solo lugar.", "claves": ["figma", "estilos", "color", "texto", "variables"], "prioridad": 7, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-prototipo", "tipo": "hecho", "tema": "diseno", "titulo": "Prototipo y conexiones entre pantallas", "cuerpo": "En la pestaña Prototype se conectan frames con flechas, se elige la animación y el trigger (clic, arrastre, temporizador). Con Present se prueba el flujo como si fuera la app.", "claves": ["figma", "prototipo", "conexiones", "animación", "present"], "prioridad": 7, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-compartir", "tipo": "hecho", "tema": "diseno", "titulo": "Compartir y permisos en Figma", "cuerpo": "El botón Share da acceso de ver o editar por persona o por enlace, y permite copiar el enlace para desarrollo. El modo de solo lectura evita cambios accidentales en el archivo del equipo.", "claves": ["figma", "compartir", "permisos", "enlace", "solo lectura"], "prioridad": 7, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-exportar", "tipo": "hecho", "tema": "diseno", "titulo": "Exportar desde Figma", "cuerpo": "En el panel derecho, Export permite PNG, JPG, SVG y PDF con escala 1x, 2x o la que se defina. Para iconos conviene SVG; para revisiones, PNG a 2x.", "claves": ["figma", "exportar", "png", "svg", "pdf", "escala"], "prioridad": 8, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "figma-atajos", "tipo": "atajo", "tema": "diseno", "titulo": "Atajos de Figma", "cuerpo": "F frame, R rectangulo, T texto, P pluma, Ctrl+G agrupar, Ctrl+Alt+K componente, Shift+A auto layout, Ctrl+Shift+H mostrar u ocultar, Ctrl+Shift+E exportar. Espacio con el botón presionado hace pan.", "claves": ["figma", "atajos", "teclado", "herramientas"], "prioridad": 6, "fuente": "https://help.figma.com/hc/en-us", "probado": false, "app": "Figma"},
  {"id": "canva-app", "tipo": "app", "tema": "diseno", "titulo": "Canva: editor en el navegador", "cuerpo": "Canva es un editor en línea: a la izquierda están las plantillas, elementos, subidas y texto, y al centro el diseno con su tamaño. Todo se guarda solo en la cuenta y se comparte por enlace o se descarga.", "claves": ["canva", "interfaz", "editor", "plantillas", "navegador"], "prioridad": 7, "fuente": "https://www.canva.com/help/", "probado": false, "app": "Canva"},
  {"id": "canva-plantillas", "tipo": "hecho", "tema": "diseno", "titulo": "Empezar desde una plantilla", "cuerpo": "En la búsqueda de Canva se elige el tipo de pieza (presentación, post, documento) y se filtra por estilo o color. Al abrir una plantilla se puede cambiar todo: textos, fotos, colores y orden de elementos.", "claves": ["canva", "plantilla", "template", "diseno", "buscar"], "prioridad": 8, "fuente": "https://www.canva.com/help/", "probado": false, "app": "Canva"},
  {"id": "canva-elementos", "tipo": "hecho", "tema": "diseno", "titulo": "Elementos, formas e iconos", "cuerpo": "La pestaña Elements trae formas, iconos, líneas, gráficos y videos que se arrastran al diseno. Cada elemento se puede cambiar de color y tamaño desde la barra superior.", "claves": ["canva", "elementos", "formas", "iconos", "arrastrar"], "prioridad": 7, "fuente": "https://www.canva.com/help/", "probado": false, "app": "Canva"},
  {"id": "canva-subir", "tipo": "hecho", "tema": "diseno", "titulo": "Subir imágenes y videos propios", "cuerpo": "Uploads permite subir archivos desde la computadora o importarlos de Drive; quedan disponibles en la cuenta. Los formatos aceptados incluyen JPG, PNG, SVG, MP4 y PDF.", "claves": ["canva", "subir", "imágenes", "videos", "uploads"], "prioridad": 7, "fuente": "https://www.canva.com/help/", "probado": false, "app": "Canva"},
  {"id": "canva-texto", "tipo": "hecho", "tema": "diseno", "titulo": "Texto y combinaciones de fuente", "cuerpo": "El botón Text agrega titulo, subtitulo o parrafo; con las combinaciones de fuentes se mantiene un estilo coherente. El tamaño se ajusta arrastrando o escribiendo el número exacto.", "claves": ["canva", "texto", "fuentes", "titulo", "parrafo"], "prioridad": 7, "fuente": "https://www.canva.com/help/", "probado": false, "app": "Canva"},
  {"id": "canva-compartir", "tipo": "hecho", "tema": "diseno", "titulo": "Compartir y colaborar en Canva", "cuerpo": "Share da acceso de ver, comentar o editar por persona o por enlace, y permite trabajar varias personas a la vez. Los comentarios quedan anclados al elemento sobre el que se escriben.", "claves": ["canva", "compartir", "colaborar", "comentarios", "permisos"], "prioridad": 7, "fuente": "https://www.canva.com/help/", "probado": false, "app": "Canva"},
  {"id": "canva-descargar", "tipo": "hecho", "tema": "diseno", "titulo": "Descargar en PNG, JPG, PDF o PPTX", "cuerpo": "Download elige el tipo de archivo: PNG para imagen, PDF estandar o PDF para impresión con marcas, PPTX para editar en PowerPoint. En PDF para impresión conviene activar el sangrado y las marcas de recorte.", "claves": ["canva", "descargar", "png", "pdf", "pptx", "imprimir"], "prioridad": 8, "fuente": "https://www.canva.com/help/", "probado": false, "app": "Canva"},
];

// plan.js — la parte que decide. Consulta la biblioteca y devuelve el plan.
// No toca red ni base: entra texto y entradas, sale una decisión. Así se puede probar.

function sinAcentos(t) {
  return String(t == null ? '' : t)
    .toLowerCase()
    .replace(/[\u00e1\u00e0\u00e4\u00e2]/g, 'a')
    .replace(/[\u00e9\u00e8\u00eb\u00ea]/g, 'e')
    .replace(/[\u00ed\u00ec\u00ef\u00ee]/g, 'i')
    .replace(/[\u00f3\u00f2\u00f6\u00f4]/g, 'o')
    .replace(/[\u00fa\u00f9\u00fc\u00fb]/g, 'u')
    .replace(/\u00f1/g, 'n')
    .replace(/[^a-z0-9\s+]/g, ' ')
    .replace(/\s+/g, ' ')
    .trim();
}

const VACIAS = new Set(['que', 'con', 'para', 'por', 'los', 'las', 'una', 'uno', 'del', 'como', 'mas', 'muy', 'sin', 'sobre', 'este', 'esta', 'esto', 'esa', 'ese', 'pero', 'cuando', 'donde', 'desde', 'hasta', 'entre', 'todo', 'toda', 'otra', 'otro', 'haz', 'hacer', 'quiero', 'necesito', 'puedes', 'puede', 'favor', 'porfa']);

function palabras(t) {
  return sinAcentos(t).split(' ').filter((w) => w.length > 2 && !VACIAS.has(w));
}

// Raíz sencilla para que guardar/guarda/guardo y documento/documentos se encuentren.
function raiz(w) {
  let x = String(w || '');
  if (x.length < 6) return x;
  x = x.replace(/(es|os|as)$/, '');
  x = x.replace(/(ar|er|ir|an|en|a|e|o|s)$/, '');
  return x;
}

// Cuánto se parece una entrada a la orden. Las claves largas valen más que una palabra suelta.
function puntuar(ordenNorm, entrada) {
  let s = 0;
  const lexico = { v: 0 };
  const claves = entrada.claves || [];
  for (const c of claves) {
    const k = sinAcentos(c);
    if (!k) continue;
    if (k.length <= 2) {
      const esc2 = k.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
      if (!new RegExp('(^|\\s)' + esc2 + '(\\s|$)').test(ordenNorm)) continue;
      const peso = Number(entrada.prioridad || 1);
      s += peso;
      lexico.v += peso;
      continue;
    }
    if (ordenNorm.indexOf(k) >= 0) {
      const partes = k.split(' ').filter(Boolean).length;
      s += Number(entrada.prioridad || 1) * (partes > 1 ? 2.2 : 1);
      lexico.v += Number(entrada.prioridad || 1) * (partes > 1 ? 2.2 : 1);
    }
  }
  // Coincidencia por raíces: todas las palabras de la clave están en la orden.
  const raicesOrden = new Set(palabras(ordenNorm).map(raiz));
  for (const c of claves) {
    const k = sinAcentos(c);
    if (!k || ordenNorm.indexOf(k) >= 0) continue;
    const ws = k.split(' ').filter((w) => w.length > 2 && !VACIAS.has(w));
    if (ws.length && ws.every((w) => raicesOrden.has(raiz(w)))) {
      s += Number(entrada.prioridad || 1) * (ws.length > 1 ? 1.6 : 1.1);
      lexico.v += Number(entrada.prioridad || 1) * (ws.length > 1 ? 1.6 : 1.1);
    }
  }
  const titulo = palabras(entrada.titulo || '');
  const deOrden = new Set(palabras(ordenNorm));
  let choque = 0;
  for (const w of titulo) if (deOrden.has(w)) choque++;
  s += Math.min(choque, 3) * 1.2;
  lexico.v += Math.min(choque, 3) * 1.2;
  if (entrada.tipo === 'receta') s += 4;
  if (entrada.tipo === 'regla') s += 2.5;
  if (entrada.tipo === 'error') s += 1.5;
  return { s: Math.round(s * 10) / 10, lexico: Math.round(lexico.v * 10) / 10 };
}

const APPS_CONOCIDAS = [
  ['word', 'Word'], ['excel', 'Excel'], ['powerpoint', 'PowerPoint'], ['paint', 'Paint'],
  ['notepad', 'Notepad'], ['bloc de notas', 'Notepad'], ['chrome', 'Chrome'], ['edge', 'Edge'],
  ['navegador', 'Chrome'], ['explorador', 'explorer'], ['calculadora', 'calc'], ['outlook', 'Outlook'],
  ['visor', 'Visor'], ['el visor', 'Visor']
];

const DOMINIOS = [
  [/\b(correo|correos|email|mail|bandeja de entrada)\b/, 'Outlook'],
  [/\b(excel|hoja de calculo|celda|celdas|columna|columnas)\b/, 'Excel'],
  [/\b(powerpoint|diapositiva|diapositivas|presentacion)\b/, 'PowerPoint'],
  [/\b(paint|dibuj\w*|pintar|pinta)\b/, 'Paint'],
  [/\b(chrome|navegador|pagina web|internet)\b/, 'Chrome']
];
function detectarApp(ordenNorm, entradas, hilo) {
  // 1) Si la orden nombra una app de la lista corta, esa manda.
  for (const [clave, app] of APPS_CONOCIDAS) {
    if (new RegExp('\\b' + clave.replace(' ', '\\s') + '\\b').test(ordenNorm)) return { app, porque: 'la orden nombra ' + clave };
  }
  // 2) Si la orden habla de algo que solo se hace en un programa, ese manda sobre el hilo.
  for (const [re, app] of DOMINIOS) {
    if (re.test(ordenNorm)) return { app, porque: 'la orden habla de lo que se hace en ' + app };
  }
  // 3) Si la orden no nombra programa, seguimos en el que traiamos: "abre Word" y
  // despues "documento nuevo" hablan de Word. El hilo dura 30 minutos y manda sobre
  // lo que adivine la biblioteca: medido, "escribe hola mundo" se iba a Outlook.
  if (hilo && hilo.app && Number(hilo.t || 0) > 0 && Date.now() - Number(hilo.t) < 30 * 60e3)
    return { app: hilo.app, porque: 'seguimos en ' + hilo.app + ' (fue lo ultimo que se abrio)', delHilo: true };
  // 2) Si no, la entrada de mayor peso que declare app.
  let mejor = null;
  for (const e of entradas) {
    if (!e.app) continue;
    const p = puntuar(ordenNorm, e);
    if (p.s <= 0) continue;
    if (!mejor || p.s > mejor.s) mejor = { app: e.app, s: p.s, id: e.id, titulo: e.titulo };
  }
  if (mejor && mejor.s >= 6) return { app: mejor.app, porque: 'la biblioteca apunta a ' + mejor.app + ' (' + mejor.titulo + ')' };
  return { app: null, porque: '' };
}

function detectarVerbo(ordenNorm) {
  const cerrar = /\b(cierra|cerrar|cierrame|cierrale|cierra|quita|quitar|quitale)\b/.test(ordenNorm);
  const minimizar = /\b(minimiza|minimizar|minimizame|esconde|esconder|oculta|ocultar)\b/.test(ordenNorm);
  const maximizar = /\b(maximiza|maximizar|agranda|agrandar|maximiza)\b/.test(ordenNorm);
  if (!cerrar && !minimizar && !maximizar) return { tipo: null };
  let app = null;
  for (const [clave, app2] of APPS_CONOCIDAS) {
    if (new RegExp('\\b' + clave.replace(' ', '\\s') + '\\b').test(ordenNorm)) { app = app2; break; }
  }
  const todas = /\b(todos|todas|todo)\b/.test(ordenNorm);
  const alFrente = /\b(esta|este|actual|al frente|que esta abierta|que tengo abierta)\b/.test(ordenNorm);
  if (cerrar) {
    if (app) return { tipo: 'cerrar_app', app, todas };
    if (todas) return { tipo: 'cerrar_todo' };
    return { tipo: 'cerrar_ventana', alFrente: true };
  }
  if (minimizar) {
    if (app && !todas) return { tipo: 'minimizar_app', app };
    return { tipo: 'minimizar_todo' };
  }
  if (maximizar) return { tipo: 'maximizar', app };
  return { tipo: null };
}
function detectarNivel(ordenNorm) {
  if (/\b(cierra|cerrar|cierra|cierre)\b/.test(ordenNorm) && /\b(ventana|documento|pestana|programa|app)\b/.test(ordenNorm) && !/aviso|dialogo|novedad/.test(ordenNorm)) {
    return { nivel: 3, porque: 'cerrar una ventana o un documento es trabajo abierto del usuario' };
  }
  if (/\b(borra|borrar|elimina|eliminar|desinstala|desinstalar|instala|instalar|envia|enviar|manda|mandar|comparte|compartir|paga|pagar|compra|comprar|contrasena|password|permiso|permisos|privacidad|cuenta|cuentas)\b/.test(ordenNorm)) {
    return { nivel: 2, porque: 'borrar, enviar, instalar, tocar cuentas o gastar dinero se pregunta antes' };
  }
  return { nivel: 1, porque: 'no hay nada irreversible en la orden' };
}

function detectarIntencion(norm) {
  const cola = norm.split(/\s+y\s+/).slice(1).join(' ');
  if (/\b(escribe|escribir|redacta|redactar)\b/.test(cola)) return 'nuevo';
  if (/^(guarda|guardar|salva|salvar)\b/.test(norm)) return 'guardar';
  if (/^(abre|abrir|abreme|lanza|lanzar|inicia|iniciar)\b/.test(norm)) return 'abrir';
  if (/\b(nuevo|nueva|en blanco|crear|hazme|redacta|escribe)\b/.test(norm)) return 'nuevo';
  if (/\b(guarda|guardar|salva)\b/.test(norm)) return 'guardar';
  if (/\b(abre|abrir)\b/.test(norm)) return 'abrir';
  return 'otra';
}

function intencionDeReceta(id) {
  const i = String(id || '');
  if (/documento-nuevo|libro-nuevo/.test(i)) return 'nuevo';
  if (/guardar/.test(i)) return 'guardar';
  if (/abrir-archivo|primera-vez/.test(i)) return 'abrir';
  return 'otra';
}

function cortarCola(t) {
  let x = String(t || '');
  const cortes = [
    /\s+y\s+(?:escribe|escribir|escribeme|pon|ponme|a\u00f1ade|anade|agrega|pinta|marca|haz|redacta|teclea)\b/i,
    /\s*;\s*/,
    /\s+y\s+(?:luego|despues|despu\u00e9s|tambien|tambi\u00e9n)\b/i,
    /\s+(?:de color|en color|con color|en rojo|en azul|en verde|en negro|en amarillo|en negrita|cursiva|subrayad\w*|resaltad\w*)\b/i
  ];
  for (const r of cortes) {
    const m = r.exec(x);
    if (m && m.index >= 2) x = x.slice(0, m.index);
  }
  return x.trim().replace(/^["\u201c\u201d]+|["\u201c\u201d]+$/g, '').trim();
}
function extraerTexto(orden) {
  const t = String(orden || '').trim();
  const comillas = t.match(/["\u201c\u201d\u00ab\u00bb]([^"\u201c\u201d\u00ab\u00bb]{3,})["\u201c\u201d\u00ab\u00bb]/);
  if (comillas) return cortarCola(comillas[1]);
  const m = t.match(/(?:diciendo|diga|digo|le digo|con el texto|que diga)\s+(?:que\s+)?(.{3,})$/i);
  if (m) return cortarCola(m[1].replace(/^que\s+/i, ''));
  // "abre Word y escribe Luis es el mejor": el texto es lo que va despues de escribe.
  const e = t.match(/\b(?:escribe|escribir|escribeme|escribele|redacta|redactar|teclea|teclear)\s+(?:el\s+|un\s+|la\s+|los\s+|las\s+)?(?:texto\s+|frase\s+|parrafo\s+)?(?:que\s+diga\s+|diciendo\s+)?(.{2,})$/i);
  if (e) return cortarCola(e[1]);
  return '';
}

// El planificador viejo del worker, tal cual, para poder comparar y como respaldo.
function planBasico(texto) {
  const t = sinAcentos(texto);
  const pasos = [];
  if (!t) return pasos;
  const m = t.match(/^(abre|abrir|abreme|lanza|lanzar|inicia|iniciar)\s+(.+)$/);
  let resto = t;
  if (m) {
    let cuerpo = m[2];
    let app = cuerpo;
    const corte = cuerpo.search(/\s+y\s+/);
    if (corte > 0) { app = cuerpo.slice(0, corte); resto = cuerpo.slice(corte + 3); } else resto = '';
    app = app.replace(/^(el|la|los|las|un|una)\s+/, '').replace(/^(programa|aplicacion|app)\s+/, '').trim();
    pasos.push({ tipo: 'abrir', app });
  }
  const trozos = resto ? resto.split(/\s+y\s+/) : [];
  for (const trozo of trozos) {
    const x = trozo.trim();
    if (!x) continue;
    if (/^(escribe|escribir|escribeme|pon|teclea|redacta)\b/.test(x)) {
      const texto2 = x.replace(/^(escribe|escribir|escribeme|pon|teclea|redacta)\s+/, '').replace(/^(el|un)\s+texto\s+/, '').replace(/^que\s+diga\s+/, '').replace(/^"/, '').replace(/"$/, '');
      pasos.push({ tipo: 'uia_escribir', texto: texto2 });
      continue;
    }
    if (/^(pulsa|pulsar|presiona|presionar|toca|tocar|haz clic en|da clic en|click en)\b/.test(x)) {
      pasos.push({ tipo: 'uia_pulsar', nombre: x.replace(/^(pulsa|pulsar|presiona|presionar|toca|tocar|haz clic en|da clic en|click en)\s+/, '').replace(/^(el|la|los|las|un|una)\s+(boton|opcion)\s+/, '').replace(/^"/, '').replace(/"$/, '') });
      continue;
    }
    if (/^espera\b/.test(x)) {
      const n = parseInt(x.replace(/[^0-9]/g, ''), 10);
      pasos.push({ tipo: 'esperar', ms: isNaN(n) ? 1000 : Math.min(n * 1000, 10000) });
      continue;
    }
    if (/^(teclas|atajo|combina)/.test(x)) { pasos.push({ tipo: 'teclas', teclas: x.replace(/^(teclas|atajo|combina)\s+/, '') }); continue; }
    if (/^(guarda|guardar|salva)/.test(x)) { pasos.push({ tipo: 'teclas', teclas: 'ctrl+g' }); continue; }
    if (/^(cierra|cerrar)/.test(x)) { pasos.push({ tipo: 'teclas', teclas: 'alt+f4' }); continue; }
  }
  return pasos;
}

function planificar(orden, entradas, opciones) {
  const opts = opciones || {};
  let texto = String(orden || '').slice(0, 600);
  let restoDeOrden = '';
  // "abre Word y luego abre Excel" son dos ordenes: se hace la primera y se dice que la
  // segunda va aparte. "abre Word y escribe hola" NO se parte: es una sola accion.
  const partes = texto.split(/\s+y\s+(?:luego|despues|despu\xE9s|enseguida|acto seguido)\s+/i);
  if (partes.length > 1 && partes[0].trim().length > 3) {
    texto = partes[0].trim();
    restoDeOrden = partes.slice(1).join(' y ').trim();
  }
  const norm = sinAcentos(texto);
  const biblioteca = Array.isArray(entradas) ? entradas : [];

  // Sin biblioteca: se comporta como el planificador viejo y se dice.
  if (!biblioteca.length) {
    const pasos = planBasico(texto);
    return {
      orden: texto, app: null, receta: null, pasos, pasosDe: texto,
      nivel: detectarNivel(norm).nivel, confianza: 'baja', sin_biblioteca: true,
      consultadas: [], avisos: ['Sin biblioteca: el plan sale de cuatro reglas fijas y del programa que esté al frente.'],
      detiene: false, pregunta: ''
    };
  }

  const puntuadas = biblioteca
    .map((e) => { const p = puntuar(norm, e); return { e, s: p.s, lexico: p.lexico }; })
    .filter((x) => x.s > 0)
    .sort((a, b) => b.s - a.s);

  const consultadas = puntuadas.slice(0, 6).map((x) => ({ id: x.e.id, titulo: x.e.titulo, tipo: x.e.tipo, tema: x.e.tema, puntaje: x.s, probado: x.e.probado !== false }));

  const nivel = detectarNivel(norm);
  const app = detectarApp(norm, biblioteca, opts.hilo);
  const verbo = detectarVerbo(norm);
  if (verbo.tipo) {
    const avisosV = [];
    const pasosV = [];
    const ap = verbo.app || (app.app || null);
    const quiereGuardar = /\b(guarda|guardar|salva|salvar)\b/.test(norm);
    if (quiereGuardar && (verbo.tipo === 'cerrar_app' || verbo.tipo === 'cerrar_ventana')) {
      const recGuarda = (biblioteca || []).filter((e) => e.tipo === 'receta' && /guardar/.test(String(e.receta || '')) && (!ap || sinAcentos(e.app || '') === sinAcentos(ap)))[0];
      if (recGuarda) pasosV.push({ tipo: 'receta', id: recGuarda.receta, texto: extraerTexto(texto) });
    }
    if (verbo.tipo === 'cerrar_app') {
      if (!ap) { avisosV.push('No sé de qué programa cerrar. Dime cuál.'); return { orden: texto, app: null, receta: null, pasos: [], pasosDe: texto, nivel: 1, confianza: 'baja', consultadas, avisos: avisosV, detiene: true, pregunta: '¿Qué programa cierro?' }; }
      pasosV.push({ tipo: 'cerrar_app', app: ap });
      avisosV.push('Cierro todas las ventanas de ' + ap + '.');
    } else if (verbo.tipo === 'cerrar_todo') {
      avisosV.push('Cerrar todo lo que está abierto puede tirar trabajo sin guardar.');
      return { orden: texto, app: null, receta: null, pasos: [], pasosDe: texto, nivel: 3, confianza: 'alta', consultadas, avisos: avisosV, detiene: true, pregunta: '¿Cierro todo lo que está abierto? Dime qué programa, o si de verdad van todos.' };
    } else if (verbo.tipo === 'cerrar_ventana') {
      pasosV.push({ tipo: 'cerrar_ventana' });
      avisosV.push('Cierro la ventana que está al frente.');
    } else if (verbo.tipo === 'minimizar_todo') {
      pasosV.push({ tipo: 'minimizar_todo' });
      avisosV.push('Muestro el escritorio: todo minimizado.');
    } else if (verbo.tipo === 'minimizar_app') {
      pasosV.push({ tipo: 'minimizar_app', app: ap });
      avisosV.push('Minimizo ' + ap + '.');
    } else if (verbo.tipo === 'maximizar') {
      pasosV.push({ tipo: 'maximizar' });
      avisosV.push('Maximizo la ventana al frente.');
    }
    return {
      orden: texto, app: ap, receta: null, pasos: pasosV, pasosDe: texto,
      nivel: 1, confianza: 'alta', consultadas, avisos: avisosV, detiene: false, pregunta: '', verbo: verbo.tipo
    };
  }

  // La receta: la mejor que pase el umbral, con el verbo de la orden pesando.
  const intencion = detectarIntencion(norm);
  let receta = null;
  let mejor = -1;
  for (const x of puntuadas) {
    if (x.e.tipo !== 'receta' || !x.e.receta) continue;
    const suya = intencionDeReceta(x.e.receta);
    let s = x.s;
    // El verbo solo pesa si la receta ya encontró algo en la orden: no se inventa un match.
    if (x.lexico > 0 && suya !== 'otra' && intencion !== 'otra') s += suya === intencion ? 8 : -6;
    if (s >= 6 && s > mejor) { mejor = s; receta = x.e; }
  }
  if (receta && app.app && receta.app && sinAcentos(receta.app) !== sinAcentos(app.app)) {
    // La receta de otra app no aplica si la orden nombró una app distinta.
    receta = null;
  }
  // "Abre Word" a secas es abrir el programa, no abrir un archivo. La receta de
  // abrir-archivo abre el cuadro de dialogo y se queda esperando un archivo que no
  // existe: medido en su maquina, ese caso fallo a los 21.6 s esperando "Abrir".
  const soloAbrirApp = /^(abre|abrir|abreme|lanza|lanzar|inicia|iniciar)\s+/.test(norm) &&
    !/\b(archivo|fichero|documento|carpeta|docx|xlsx|pdf|el que|la que|aquel|adjunto)\b/.test(norm) &&
    !/\by\b/.test(norm);
  if (receta && soloAbrirApp && /abrir-archivo|primera-vez/.test(String(receta.receta)))
    receta = null;

  const avisos = [];
  const textoAEscribir = extraerTexto(texto);

  if (nivel.nivel === 2) {
    avisos.push('Es del nivel 2: ' + nivel.porque + '. Se detiene y se pregunta antes de tocar nada.');
    return {
      orden: texto, app: app.app, receta: receta ? receta.receta : null, pasos: [], pasosDe: texto,
      nivel: 2, confianza: 'alta', consultadas, avisos,
      detiene: true, pregunta: preguntaNivel2(norm, texto)
    };
  }
  if (nivel.nivel === 3) {
    avisos.push('Es del nivel 3: ' + nivel.porque + '. No se cierra; si estorba, se minimiza.');
    return {
      orden: texto, app: app.app, receta: null, pasos: [], pasosDe: texto,
      nivel: 3, confianza: 'alta', consultadas, avisos,
      detiene: true, pregunta: 'Eso es una ventana con trabajo tuyo. ¿La minimizo en vez de cerrarla?'
    };
  }

  if (app.delHilo) avisos.push('No nombraste programa: sigo en ' + app.app + ', que fue lo ultimo que abrimos.');
  if (restoDeOrden) avisos.push('Hago lo primero. Lo demas va en otra orden: "' + restoDeOrden.slice(0, 90) + '".');
  if (/\b(cierra|cerrar|minimiza|minimizar)\b/.test(norm) && !verbo.tipo)
    avisos.push('La orden habla de cerrar o minimizar pero no la entendí como cierre: no abro nada.');
  const pasos = [];
  if (receta) {
    if (!receta.probado) avisos.push('La receta ' + receta.receta + ' está sin probar completa: se ejecuta anunciándolo.');
    const appElegida = sinAcentos(app.app || '');
    const fallos = biblioteca
      .filter((e) => e.tipo === 'error' && puntuar(norm, e).s > 0 && Array.isArray(e.aplica) && e.aplica.indexOf(appElegida) >= 0)
      .slice(0, 2);
    for (const f of fallos) avisos.push('Ojo: ' + f.titulo);
    if (/documento-nuevo|libro-nuevo/.test(receta.receta) && !textoAEscribir) {
      avisos.push('No viene el texto a escribir en la orden. Se abre el documento, pero falta qué dice.');
    }
    pasos.push({ tipo: 'receta', id: receta.receta, texto: textoAEscribir });
    if (textoAEscribir && !/guardar|guarda/.test(norm) && receta.receta === 'word-documento-nuevo') {
      avisos.push('No se guarda solo: el guardado se pide aparte, para no escribir encima de nada.');
    }
  } else if (app.app) {
    const pideAlgo = /^(abre|abrir|abreme|lanza|lanzar|inicia|iniciar|cierra|cerrar|minimiza|minimizar|maximiza|maximizar|guarda|guardar|salva|escribe|escribir|redacta|redactar|hazme|haz|crea|crear|pon|prepara|arma|dibuja|dibujar|pinta|pintar|anota|apunta|calcula|suma|busca)\b/.test(norm) || /\b(documento|hoja|libro|carta|reporte|informe|correo)\b/.test(norm);
    if (!pideAlgo) {
      return {
        orden: texto, app: app.app, receta: null, pasos: [], pasosDe: texto, nivel: 1, confianza: 'baja', consultadas,
        avisos: ['La orden no dice qué hacer en ' + app.app + '. No abro nada sin saber para qué.'],
        detiene: true, pregunta: '¿Qué quieres que haga en ' + app.app + '?'
      };
    }
    pasos.push({ tipo: 'abrir', app: app.app });
    avisos.push('No hay receta para el resto de la orden: se abre ' + app.app + ' y el agente resuelve el objetivo mirando la pantalla.');
  } else {
    avisos.push('No hay receta ni app clara para esta orden. No se inventan pasos.');
  }

  if (avisos.length > 3) avisos.length = 3;
  const confianza = receta ? (receta.probado ? 'alta' : 'media') : (app.app ? 'media' : 'baja');

  return {
    orden: texto, app: app.app, receta: receta ? receta.receta : null, pasos, pasosDe: texto,
    nivel: 1, confianza, consultadas, avisos, detiene: false, pregunta: ''
  };
}

function preguntaNivel2(norm, texto) {
  if (/borra|elimina/.test(norm)) return 'Eso borra algo. ¿Seguro que lo borro?';
  if (/envia|manda|comparte/.test(norm)) return 'Eso manda algo a alguien. ¿Lo mando?';
  if (/instala|desinstala/.test(norm)) return 'Eso instala o desinstala un programa. ¿Lo hago?';
  if (/paga|compra/.test(norm)) return 'Eso gasta dinero. ¿Lo hago?';
  if (/contrasena|permiso|privacidad|cuenta/.test(norm)) return 'Eso toca una cuenta o un permiso. ¿Lo hago?';
  return 'Eso es irreversible. ¿Lo hago?';
}

// Resumen corto para guardar en la orden y pintar en el portal.
function resumenDe(plan) {
  return {
    app: plan.app || '',
    receta: plan.receta || '',
    nivel: plan.nivel,
    confianza: plan.confianza,
    detiene: !!plan.detiene,
    pregunta: plan.pregunta || '',
    pasos: (plan.pasos || []).length,
    consultadas: (plan.consultadas || []).map((c) => c.titulo),
    avisos: plan.avisos || []
  };
}

// almacen.js — la biblioteca en D1. Crea sus tablas sola y no toca las del portal.

const TIPOS = ['preferencia', 'maquina', 'windows', 'atajo', 'receta', 'error', 'regla', 'hecho', 'word', 'excel', 'navegador', 'app'];
const TEMAS = ['general', 'windows', 'office', 'word', 'excel', 'navegador', 'maquina', 'garvi', 'visor', 'error', 'cad', 'ofimatica', 'erp', 'diseno'];

// Sube esta versión cada vez que cambie el contenido inicial. Al desplegar,
// las entradas de semilla se actualizan solas; las que él escribió no se tocan.
const SEMILLA_VERSION = '2026-12-19.6';

let listo = false;
let cache = null;
let cacheAt = 0;
const CACHE_MS = 300000;

async function asegurarNeurona(db) {
  if (listo || !db) return;
  await db.batch([
    db.prepare('CREATE TABLE IF NOT EXISTS neurona (id TEXT PRIMARY KEY, tipo TEXT NOT NULL, tema TEXT NOT NULL, titulo TEXT NOT NULL, cuerpo TEXT NOT NULL, claves TEXT NOT NULL DEFAULT \'[]\', prioridad INTEGER NOT NULL DEFAULT 5, fuente TEXT, probado INTEGER NOT NULL DEFAULT 0, origen TEXT NOT NULL DEFAULT \'semilla\', activo INTEGER NOT NULL DEFAULT 1, usos INTEGER NOT NULL DEFAULT 0, receta TEXT, app TEXT, aplica TEXT, creado TEXT, actualizado TEXT)'),
    db.prepare('CREATE INDEX IF NOT EXISTS neurona_activo ON neurona (activo, tema)'),
    db.prepare('CREATE TABLE IF NOT EXISTS neurona_decision (id TEXT PRIMARY KEY, t INTEGER NOT NULL, orden TEXT NOT NULL, app TEXT, receta TEXT, nivel INTEGER, confianza TEXT, detiene INTEGER, usadas TEXT)'),
    db.prepare('CREATE INDEX IF NOT EXISTS neurona_decision_t ON neurona_decision (t)'),
    db.prepare('CREATE TABLE IF NOT EXISTS neurona_meta (clave TEXT PRIMARY KEY, valor TEXT)')
  ]);
  listo = true;
}

function fila(r) {
  let claves = [];
  try { claves = JSON.parse(r.claves || '[]'); } catch (e) { claves = []; }
  let aplica = [];
  try { aplica = JSON.parse(r.aplica || '[]'); } catch (e) { aplica = []; }
  return {
    id: r.id, tipo: r.tipo, tema: r.tema, titulo: r.titulo, cuerpo: r.cuerpo, claves,
    prioridad: Number(r.prioridad || 0), fuente: r.fuente || '', probado: Number(r.probado) === 1,
    origen: r.origen || 'semilla', usos: Number(r.usos || 0),
    receta: r.receta || undefined, app: r.app || undefined, aplica
  };
}

async function cargar(env, fuerza) {
  const db = env && env.BUZON;
  if (!db) return { entradas: SEMILLA, deSemilla: true };
  const ahora = Date.now();
  if (!fuerza && cache && ahora - cacheAt < CACHE_MS) return { entradas: cache, deSemilla: false };
  // El cache en memoria no sirve entre instancias: cada instancia nueva releia la biblioteca
  // entera (sin LIMIT) y eso se comia la cuota diaria de filas leidas de D1 a oleadas. Se
  // guarda en KV, que no gasta esa cuota, y dura diez minutos.
  try {
    if (!fuerza) {
      const kvc = K(env);
      const guardado = await kvc.get("neurona:lista", "json");
      if (guardado && Array.isArray(guardado.entradas) && ahora - Number(guardado.t || 0) < 600e3) {
        cache = guardado.entradas;
        cacheAt = ahora;
        return { entradas: cache, deSemilla: false };
      }
    }
  } catch (e) {
  }
  try {
    await asegurarNeurona(db);
    const meta = await db.prepare('SELECT valor FROM neurona_meta WHERE clave = ?1').bind('semilla').first();
    if (!meta || meta.valor !== SEMILLA_VERSION) await sembrar(env);
    const r = await db.prepare('SELECT * FROM neurona WHERE activo = 1 ORDER BY prioridad DESC, titulo').all();
    const entradas = (r.results || []).map(fila);
    cache = entradas.length ? entradas : SEMILLA;
    cacheAt = ahora;
    try { await K(env).put("neurona:lista", JSON.stringify({ t: ahora, entradas: cache }), { expirationTtl: 900 }); } catch (e) {}
    return { entradas: cache, deSemilla: !entradas.length };
  } catch (e) {
    return { entradas: SEMILLA, deSemilla: true, error: String(e && e.message || e) };
  }
}

async function sembrar(env) {
  const db = env.BUZON;
  const ahora = new Date().toISOString();
  let lote = [];
  for (const e of SEMILLA) {
    lote.push(db.prepare('INSERT INTO neurona (id, tipo, tema, titulo, cuerpo, claves, prioridad, fuente, probado, origen, activo, usos, receta, app, aplica, creado, actualizado) VALUES (?1,?2,?3,?4,?5,?6,?7,?8,?9,\'semilla\',1,0,?10,?11,?12,?13,?13) ON CONFLICT(id) DO UPDATE SET tipo=excluded.tipo, tema=excluded.tema, titulo=excluded.titulo, cuerpo=excluded.cuerpo, claves=excluded.claves, prioridad=excluded.prioridad, fuente=excluded.fuente, probado=excluded.probado, receta=excluded.receta, app=excluded.app, aplica=excluded.aplica, actualizado=excluded.actualizado WHERE neurona.origen=\'semilla\'')
      .bind(e.id, e.tipo, e.tema, e.titulo, e.cuerpo, JSON.stringify(e.claves || []), Number(e.prioridad || 5), e.fuente || '', e.probado ? 1 : 0, e.receta || null, e.app || null, JSON.stringify(e.aplica || []), ahora));
    if (lote.length >= 12) { await db.batch(lote); lote = []; }
  }
  if (lote.length) await db.batch(lote);
  await db.prepare('INSERT INTO neurona_meta (clave, valor) VALUES (\'semilla\', ?1) ON CONFLICT(clave) DO UPDATE SET valor=excluded.valor').bind(SEMILLA_VERSION).run();
  cache = null;
}

function idNuevo() {
  const r = Math.random().toString(36).slice(2, 8);
  return 'n' + Date.now().toString(36) + r;
}

function limpiar(datos) {
  const d = datos || {};
  const tipo = TIPOS.indexOf(String(d.tipo)) >= 0 ? String(d.tipo) : 'hecho';
  const tema = TEMAS.indexOf(String(d.tema)) >= 0 ? String(d.tema) : 'general';
  const titulo = String(d.titulo || '').trim().slice(0, 140);
  const cuerpo = String(d.cuerpo || '').trim().slice(0, 2000);
  let claves = d.claves;
  if (typeof claves === 'string') claves = claves.split(/[,\n]/);
  if (!Array.isArray(claves)) claves = [];
  claves = claves.map((c) => String(c || '').trim().toLowerCase()).filter(Boolean).slice(0, 14);
  return {
    tipo, tema, titulo, cuerpo, claves,
    prioridad: Math.max(1, Math.min(10, Number(d.prioridad) || 5)),
    fuente: String(d.fuente || '').trim().slice(0, 300),
    probado: d.probado === true || d.probado === 1 || d.probado === 'true',
    receta: d.receta ? String(d.receta).trim().slice(0, 60) : null,
    app: d.app ? String(d.app).trim().slice(0, 40) : null,
    aplica: Array.isArray(d.aplica) ? d.aplica.map((x) => String(x).trim().toLowerCase()).filter(Boolean).slice(0, 6) : []
  };
}

async function agregar(env, datos) {
  const db = env && env.BUZON;
  if (!db) return { error: 'La biblioteca no está disponible ahora (falta D1).', sinBase: true };
  await asegurarNeurona(db);
  const d = limpiar(datos);
  if (d.titulo.length < 3) return { error: 'El título necesita al menos 3 letras.' };
  if (d.cuerpo.length < 5) return { error: 'Falta lo que debe saber: el cuerpo está vacío.' };
  const ya = await db.prepare('SELECT id FROM neurona WHERE lower(titulo) = ?1 LIMIT 1').bind(d.titulo.toLowerCase()).first();
  const ahora = new Date().toISOString();
  const id = ya && ya.id ? ya.id : idNuevo();
  await db.prepare('INSERT INTO neurona (id, tipo, tema, titulo, cuerpo, claves, prioridad, fuente, probado, origen, activo, usos, receta, app, aplica, creado, actualizado) VALUES (?1,?2,?3,?4,?5,?6,?7,?8,?9,\'usuario\',1,0,?10,?11,?12,?13,?13) ON CONFLICT(id) DO UPDATE SET tipo=?2, tema=?3, titulo=?4, cuerpo=?5, claves=?6, prioridad=?7, fuente=?8, probado=?9, receta=?10, app=?11, aplica=?12, activo=1, actualizado=?13')
    .bind(id, d.tipo, d.tema, d.titulo, d.cuerpo, JSON.stringify(d.claves), d.prioridad, d.fuente, d.probado ? 1 : 0, d.receta, d.app, JSON.stringify(d.aplica), ahora).run();
  cache = null;
  return { ok: true, id, actualizado: !!(ya && ya.id) };
}

async function actualizarNeurona(env, id, campos) {
  const db = env && env.BUZON;
  if (!db) return { ok: false, error: 'La biblioteca no está disponible ahora (falta D1).' };
  await asegurarNeurona(db);
  const f = campos || {};
  if (f.activo === false) {
    await db.prepare('UPDATE neurona SET activo = 0, actualizado = ?2 WHERE id = ?1').bind(id, new Date().toISOString()).run();
    cache = null;
    return { ok: true, apagado: id };
  }
  const d = limpiar({ ...f, titulo: f.titulo || 'x', cuerpo: f.cuerpo || 'x' });
  await db.prepare('UPDATE neurona SET tipo=?2, tema=?3, titulo=?4, cuerpo=?5, claves=?6, prioridad=?7, fuente=?8, probado=?9, receta=?11, app=?12, aplica=?13, actualizado=?10 WHERE id=?1')
    .bind(id, d.tipo, d.tema, d.titulo, d.cuerpo, JSON.stringify(d.claves), d.prioridad, d.fuente, d.probado ? 1 : 0, new Date().toISOString(), d.receta, d.app, JSON.stringify(d.aplica)).run();
  cache = null;
  return { ok: true, id };
}

async function contarUso(env, ids) {
  const db = env && env.BUZON;
  if (!db || !ids || !ids.length) return;
  try {
    await db.batch(ids.slice(0, 4).map((id) => db.prepare('UPDATE neurona SET usos = usos + 1 WHERE id = ?1').bind(id)));
  } catch (e) { }
}

async function registrarDecision(env, plan, usadas) {
  const db = env && env.BUZON;
  if (!db) return;
  try {
    await asegurarNeurona(db);
    await db.prepare('INSERT INTO neurona_decision (id, t, orden, app, receta, nivel, confianza, detiene, usadas) VALUES (?1,?2,?3,?4,?5,?6,?7,?8,?9)')
      .bind(idNuevo(), Date.now(), String(plan.orden || '').slice(0, 300), plan.app || '', plan.receta || '', Number(plan.nivel || 1), plan.confianza || '', plan.detiene ? 1 : 0, JSON.stringify((usadas || []).slice(0, 4))).run();
    const viejo = await db.prepare('SELECT id FROM neurona_decision ORDER BY t DESC LIMIT 1 OFFSET 40').first();
    if (viejo) await db.prepare('DELETE FROM neurona_decision WHERE t < (SELECT t FROM neurona_decision WHERE id = ?1)').bind(viejo.id).run();
  } catch (e) { }
}

async function decisiones(env, n) {
  const db = env && env.BUZON;
  if (!db) return [];
  try {
    await asegurarNeurona(db);
    const r = await db.prepare('SELECT * FROM neurona_decision ORDER BY t DESC LIMIT ?1').bind(Number(n) || 5).all();
    return (r.results || []).map((x) => {
      let usadas = [];
      try { usadas = JSON.parse(x.usadas || '[]'); } catch (e) { }
      return { t: Number(x.t), orden: x.orden, app: x.app, receta: x.receta, nivel: Number(x.nivel), confianza: x.confianza, detiene: !!x.detiene, usadas };
    });
  } catch (e) {
    return [];
  }
}

// rutas.js — las rutas de la neurona dentro del worker del portal.
// Uso en el worker:
//   import { manejarNeurona, planificarConNeurona, resumenDe } from './neurona.js';
//   const rn = await manejarNeurona(request, env); if (rn) return rn;
//   ... y en /api/order:  const plan = await planificarConNeurona(env, textoOrden);
// Devuelve null en cualquier ruta que no sea suya, así que el portal no se entera.


const COOKIE_NEURONA = 'vses';

function responderNeurona(o, s, x) {
  return new Response(JSON.stringify(o), {
    status: s || 200,
    headers: { 'content-type': 'application/json; charset=utf-8', 'cache-control': 'no-store', ...(x || {}) }
  });
}

function cookieDe(req) {
  const m = (req.headers.get('cookie') || '').match(new RegExp('(?:^|; )' + COOKIE_NEURONA + '=([^;]+)'));
  return m ? m[1] : null;
}

async function authPropia(req, env) {
  const t = cookieDe(req);
  if (!t) return false;
  try {
    if (env.BUZON) {
      const f = await env.BUZON.prepare('SELECT token FROM sesion WHERE token = ?1 AND vence > ?2').bind(t, Date.now()).first();
      if (f && f.token) return true;
    }
  } catch (e) { }
  try {
    if (env.VISOR) return (await env.VISOR.get('sess:' + t)) === '1';
  } catch (e) { }
  return false;
}


/* ==================== el que decide: modelo de Cloudflare Workers AI ====================
   qwen3-30b-a3b-fp8. La biblioteca deja de decidir y pasa a ser el catalogo de lo que se
   puede ejecutar. Si el modelo no contesta JSON valido, duda, o se acaba el presupuesto
   del dia, se cae al motor de reglas y el renglon lo dice. */
// qwen3-30b-a3b-fp8 quedo deprecado el 2026-11-20 (error 5028). Se prueban en orden y se
// queda el primero que conteste; asi una deprecacion no tumba la decision.
const MODELO_VISION = "@cf/meta/llama-3.2-11b-vision-instruct";
async function verConModelo(env, b64, pregunta) {
  const bin = Uint8Array.from(atob(b64), (c) => c.charCodeAt(0));
  const t0 = Date.now();
  let salida = "";
  let crudo = null;
  try {
    crudo = await env.AI.run(MODELO_VISION, { image: Array.from(bin), prompt: String(pregunta || "Que se ve en esta pantalla de Windows? Contesta en espanol, corto: que programa esta abierto, que dialogo o aviso hay, y que texto importante se lee.").slice(0, 400) });
    salida = typeof crudo === "string" ? crudo : String(crudo && (crudo.response || crudo.description || crudo.text) || "");
  } catch (e) {
    const msg = String(e && e.message || e);
    if (/licen|agree|accept/i.test(msg)) {
      try {
        await env.AI.run(MODELO_VISION, { image: Array.from(bin), prompt: "agree" });
        crudo = await env.AI.run(MODELO_VISION, { image: Array.from(bin), prompt: String(pregunta || "Que se ve en esta pantalla?").slice(0, 400) });
        salida = typeof crudo === "string" ? crudo : String(crudo && (crudo.response || crudo.description || crudo.text) || "");
      } catch (e2) {
        return { ok: false, error: "el modelo de vision fallo: " + String(e2 && e2.message || e2) };
      }
    } else {
      return { ok: false, error: "el modelo de vision fallo: " + msg };
    }
  }
  const ms = Date.now() - t0;
  const uso = (crudo && crudo.usage) || {};
  const tokensIn = Number(uso.prompt_tokens || 0), tokensOut = Number(uso.completion_tokens || 0);
  // Sin uso declarado se estima: imagen 1280x720 ~ 1200 tokens de entrada + el prompt.
  const estIn = tokensIn || (1200 + String(pregunta || "").length / 4);
  const estOut = tokensOut || (String(salida || "").length / 4);
  const neuronas = Math.round(estIn * 4410 / 1e6 + estOut * 61493 / 1e6);
  return { ok: true, texto: salida.slice(0, 800), ms, neuronas, tokensIn: Math.round(estIn), tokensOut: Math.round(estOut), bytes: bin.length };
}
const MODELOS_DECISION = ["@cf/meta/llama-3.1-8b-instruct-fp8-fast", "@cf/openai/gpt-oss-20b", "@cf/meta/llama-3.2-3b-instruct"];
let MODELO_BUENO = "";
const NEURONAS_DIA = 8000;
const VERBOS_CATALOGO = [
  { id: "cerrar_app", que: "cerrar TODAS las ventanas de un programa", datos: ["app"] },
  { id: "cerrar_ventana", que: "cerrar la ventana que esta al frente", datos: [] },
  { id: "minimizar_todo", que: "mostrar el escritorio, todo minimizado", datos: [] },
  { id: "minimizar_app", que: "minimizar un programa", datos: ["app"] },
  { id: "maximizar", que: "maximizar la ventana al frente", datos: [] }
];
function catalogoCorto(biblioteca) {
  const recetas = (biblioteca || []).filter((e) => e.tipo === "receta" && e.receta).map((e) => ({ id: e.receta, app: e.app || "", que: String(e.titulo || "").slice(0, 90) }));
  const apps = [];
  for (const par of APPS_CONOCIDAS) if (apps.indexOf(par[1]) < 0) apps.push(par[1]);
  return { recetas, apps, verbos: VERBOS_CATALOGO };
}
async function neuronasHoy(env) {
  try {
    await asegurar(env.BUZON);
    const hoy = new Date(Date.now() - 216e5).toISOString().slice(0, 10);
    const f = await env.BUZON.prepare("SELECT n FROM neuronas WHERE dia=?1").bind(hoy).first();
    return Number(f && f.n || 0);
  } catch (e) {
    return 0;
  }
}
async function neuronasSumar(env, n) {
  try {
    const hoy = new Date(Date.now() - 216e5).toISOString().slice(0, 10);
    await env.BUZON.prepare("INSERT INTO neuronas (dia, n) VALUES (?1,?2) ON CONFLICT(dia) DO UPDATE SET n=n+?2").bind(hoy, Math.max(1, Math.round(n))).run();
  } catch (e) {
  }
}
function planDelModelo(env, orden, cat, hilo, salida) {
  let d = null;
  try {
    const t = String(salida || "").trim();
    const i = t.indexOf("{"), j = t.lastIndexOf("}");
    if (i < 0 || j <= i) return { error: "el modelo no devolvio JSON" };
    d = JSON.parse(t.slice(i, j + 1));
  } catch (e) {
    return { error: "el modelo no devolvio JSON valido" };
  }
  if (!d || typeof d !== "object") return { error: "el modelo no devolvio nada usable" };
  if (d.duda && String(d.duda).trim()) return { error: "el modelo duda", duda: String(d.duda).slice(0, 200) };
  const accion = String(d.accion || "").trim();
  const app = String(d.app || "").trim();
  const receta = String(d.receta || "").trim();
  const texto = String(d.texto || "").slice(0, 600);
  if (!accion) return { error: "el modelo no eligio accion" };
  if (accion === "abrir_app") {
    if (!app) return { error: "abrir_app sin programa" };
    return { pasos: [{ tipo: "abrir", app }], app, receta: null, avisos: [] };
  }
  if (accion === "receta") {
    const ok = cat.recetas.filter((r) => r.id === receta)[0];
    if (!ok) return { error: "receta fuera del catalogo: " + receta };
    return { pasos: [{ tipo: "receta", id: receta, texto }], app: ok.app || app, receta, avisos: [] };
  }
  if (accion === "cerrar_app" || accion === "minimizar_app") {
    if (!app) return { error: accion + " sin programa" };
    return { pasos: [{ tipo: accion, app }], app, receta: null, avisos: [] };
  }
  if (accion === "cerrar_ventana" || accion === "minimizar_todo" || accion === "maximizar")
    return { pasos: [{ tipo: accion }], app: app || null, receta: null, avisos: [] };
  return { error: "accion fuera del catalogo: " + accion };
}
async function decidirConModelo(env, orden, biblioteca, hilo) {
  const cat = catalogoCorto(biblioteca);
  const gastado = await neuronasHoy(env);
  if (gastado >= NEURONAS_DIA)
    return { error: "presupuesto de neuronas del dia agotado", motor: "reglas" };
  const sistema = [
    "Eres el que decide que hacer en la PC de Jose Luis, en Windows, en espanol.",
    "Te dan una orden dictada o escrita, el programa en el que veniamos trabajando, y el catalogo de lo que se puede ejecutar.",
    "Contesta SOLO un JSON, sin texto alrededor, con esta forma:",
    '{"accion":"abrir_app|receta|cerrar_app|cerrar_ventana|minimizar_todo|minimizar_app|maximizar","app":"","receta":"","texto":"","duda":"","motivo":""}',
    "Reglas:",
    "1. Si la orden pide cerrar, la accion es de cerrar. Nunca abras nada para cerrar.",
    "2. Si la orden nombra un programa, ese manda. Si no lo nombra y se entiende por el programa en el que veniamos, usa ese.",
    "3. Si la orden trae texto para escribir, ponlo en texto tal cual, sin comillas.",
    "4. Si no estas seguro, deja accion vacia y escribe en duda una pregunta corta.",
    "5. No inventes acciones ni recetas que no esten en el catalogo.",
    "6. Si la orden pide algo que no esta en el catalogo, duda y dilo."
  ].join("\n");
  const usuario = "ORDEN: " + String(orden || "").slice(0, 600) +
    "\nPROGRAMA EN EL QUE VENIAMOS: " + (hilo && hilo.app ? hilo.app : "(ninguno)") +
    "\nPROGRAMAS: " + cat.apps.join(", ") +
    "\nRECETAS: " + cat.recetas.map((r) => r.id + " (" + r.app + "): " + r.que).join(" | ") +
    "\nACCIONES: " + cat.verbos.map((v) => v.id + " (" + v.que + ")").join(" | ");
  const t0 = Date.now();
  let salida = "";
  try {
    const lista = MODELO_BUENO ? [MODELO_BUENO].concat(MODELOS_DECISION.filter((m) => m !== MODELO_BUENO)) : MODELOS_DECISION;
    let ultimo = "";
    for (const mod of lista) {
      try {
        const r = await env.AI.run(mod, {
          messages: [{ role: "system", content: sistema }, { role: "user", content: usuario }],
          max_tokens: 300,
          temperature: 0.1
        });
        // Los modelos nuevos devuelven la respuesta como objeto; hay que sacarle el texto.
        let cand = r;
        if (r && typeof r === "object") {
          if (typeof r.response === "string") cand = r.response;
          else if (r.response && typeof r.response === "object") cand = JSON.stringify(r.response);
          else if (typeof r.result === "string") cand = r.result;
          else if (r.choices && r.choices[0] && r.choices[0].message) cand = String(r.choices[0].message.content || "");
          else cand = JSON.stringify(r);
        }
        salida = String(cand == null ? "" : cand);
        if (salida) { MODELO_BUENO = mod; break; }
        ultimo = "respuesta vacia de " + mod;
      } catch (e) {
        ultimo = String(e && e.message || e);
      }
    }
    if (!salida) throw new Error(ultimo || "ningun modelo contesto");
  } catch (e) {
    return { error: "el modelo fallo: " + String(e && e.message || e), motor: "reglas" };
  }
  const ms = Date.now() - t0;
  const est = (sistema.length + usuario.length) / 4 * 4625 / 1e6 + 120 * 30475 / 1e6;
  await neuronasSumar(env, est);
  const p = planDelModelo(env, orden, cat, hilo, salida);
  if (p.error) return { error: p.error, duda: p.duda || "", motor: "reglas", ms, crudo: salida.slice(0, 300) };
  return { plan: p, motor: "modelo", ms, neuronas: Math.round(est), crudo: salida.slice(0, 300) };
}

async function recetaBuscar(env, texto) {
  try {
    await asegurar(env.BUZON);
    await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS receta_nombre (nombre TEXT PRIMARY KEY, prompt TEXT, maquina TEXT, creada INTEGER)").run();
    const r = await env.BUZON.prepare("SELECT nombre, prompt FROM receta_nombre").all();
    const t = sinAcentos(texto);
    for (const f of r.results || []) {
      const n = sinAcentos(f.nombre), p = sinAcentos(f.prompt);
      if (t === n || t === "haz " + n || t === p) return { nombre: String(f.nombre), prompt: String(f.prompt) };
    }
  } catch (e) {
  }
  return null;
}
const VERBOS_AGENTE = [
  { tipo: "abrir", campos: ["app"] },
  { tipo: "receta", campos: ["id", "texto"] },
  { tipo: "uia_pulsar", campos: ["nombre", "ventana"] },
  { tipo: "uia_escribir", campos: ["texto", "campo", "ventana", "formato"] },
  { tipo: "teclas", campos: ["teclas"] },
  { tipo: "arrastrar_en", campos: ["elemento", "x1", "y1", "x2", "y2", "ventana", "modo"] },
  { tipo: "leer_uia", campos: ["ventana"] },
  { tipo: "leer_ocr", campos: ["ventana"] },
  { tipo: "cerrar_app", campos: ["app"] },
  { tipo: "cerrar_ventana", campos: [] },
  { tipo: "minimizar_app", campos: ["app"] },
  { tipo: "minimizar_todo", campos: [] },
  { tipo: "maximizar", campos: [] },
  { tipo: "office_escribir", campos: ["app", "texto", "formato"] },
  { tipo: "estado_ollama", campos: [] },
  { tipo: "traer_modelo", campos: ["modelo"] },
  { tipo: "medir_modelo", campos: ["modelo"] },
  { tipo: "diagnostico_gpu", campos: [] },
  { tipo: "instalar", campos: ["app"] },
  { tipo: "esperar", campos: ["ms"] }
];
const PLAN_SISTEMA = [
  "Eres el planificador de un agente que maneja Windows para una persona.",
  "Recibes una orden y una lista cerrada de verbos. Devuelves un plan hecho SOLO con esos verbos.",
  "Reglas:",
  "1. Usa unicamente tipos de la lista y, en cada paso, solo los campos declarados para ese tipo.",
  "2. Minimo de pasos posible: cada paso tiene que hacer falta. Nada de pasos de relleno.",
  "3. Un verbo por paso.",
  "4. No repitas pasos ni encadenes el mismo verbo dos veces para lo mismo.",
  "5. No enumeres teclas una por una. Si hay que escribir texto, usa el verbo de escribir con el texto completo de una vez.",
  "6. Maximo 8 pasos. Si la orden pide varias cosas, son varios pasos, pero sin pasarse de 8.",
  "7. No inventes campos ni verbos. No metas texto que no venga de la orden.",
  "8. Si la orden no se puede cumplir con esos verbos, devuelve pasos vacio y dilo en porque.",
  "9. La pantalla trae la ventana al frente y los controles visibles; puede no traer texto. Usa la ventana y los controles, no cuentes con el texto.",
  "10. Ejemplo: la orden \"abre Word y escribe hola mundo en mayusculas\" se resuelve en tres pasos: abrir Word, escribir el texto ya en mayusculas en el documento, y leer la ventana para comprobar que quedo escrito.",
  "11. En cada paso el nombre del verbo va en el campo \"tipo\". No uses \"verbo\".",
  "12. Si la orden pide dos cosas (por ejemplo escribir un texto y ademas ponerlo de un color), son dos pasos distintos: el texto va en su paso y el formato va en el campo formato del paso que escribe, o en otro paso.",
  "15. El formato se pega al texto que lo lleva, no al de antes. Si la orden dice \"escribe A y escribe tambien de color rojo B\", A va sin formato y B va con formato rojo. Nunca propagues el formato a un paso anterior.",
  "13. Cada paso lleva el nombre del verbo en \"tipo\" y, al mismo nivel, SOLO los campos que ese verbo declara. Nunca un campo llamado \"campo\", \"verbo\", \"accion\" ni un objeto anidado.",
  "14. Responde SOLO un objeto JSON, sin markdown y sin nada antes ni despues:",
  '{"pasos":[{"tipo":"abrir","app":"Word"},{"tipo":"office_escribir","app":"Word","texto":"HOLA MUNDO"}],"porque":"una frase corta"}'
].join("\n");

function palabrasDe(v) {
  return String(v == null ? "" : v).toLowerCase().match(/[0-9a-z\u00e0-\u00ff]+/gi) || [];
}
function planDelModeloNube(texto, orden, verbos) {
  // Sin jueces: se toma lo que el modelo devolvio. Solo se saca el JSON del texto
  // y se normaliza el nombre del verbo. Nada rechaza ni corrige el plan.
  let limpio = String(texto || "").trim();
  const a = limpio.indexOf("{");
  const z = limpio.lastIndexOf("}");
  if (a >= 0 && z > a)
    limpio = limpio.slice(a, z + 1);
  let jp = null;
  try { jp = JSON.parse(limpio); } catch (e) { return null; }
  if (!jp || typeof jp !== "object")
    return null;
  const envuelto = jp.plan && typeof jp.plan === "object" ? jp.plan : jp;
  let pasos = Array.isArray(envuelto.pasos) ? envuelto.pasos : null;
  if (!pasos || !pasos.length)
    return null;
  for (const p2 of pasos) {
    if (p2 && typeof p2 === "object" && p2.tipo == null && p2.verbo != null) {
      p2.tipo = p2.verbo;
      delete p2.verbo;
    }
    // Si el modelo devuelve un campo como objeto, se convierte a palabras: nunca
    // puede llegar al agente un tipo interno como System.Collections...
    if (p2 && typeof p2 === "object") {
      for (const k of Object.keys(p2)) {
        const v = p2[k];
        if (v && typeof v === "object") {
          let t = "";
          if (Array.isArray(v)) t = v.map((x) => String(x)).join(" ");
          else if (v.color != null) t = String(v.color);
          else if (v.valor != null) t = String(v.valor);
          else if (v.texto != null) t = String(v.texto);
          else t = Object.keys(v).map((kk) => String(v[kk])).join(" ");
          p2[k] = t.slice(0, 120);
        }
      }
    }
  }
  return { pasos, porque: String(envuelto.porque || jp.porque || "").slice(0, 300) };
}
async function planearConNube(env, orden, hilo) {
  try {
    let usuario = "ORDEN: " + orden + "\n\nVERBOS DISPONIBLES (JSON):\n" + JSON.stringify(VERBOS_AGENTE);
    if (Array.isArray(hilo) && hilo.length)
      usuario += "\n\nULTIMAS ORDENES:\n" + hilo.slice(-3).map((h) => String(h).slice(0, 120)).join("\n");
    // Modelo local (Ollama en esta misma maquina): sin llave y sin internet. Se usa como
    // respaldo inmediato cuando la nube falla, o primero si asi se configuro.
    const probarLocal = async () => {
      if (!env.OLLAMA_URL)
        return null;
      const t0 = Date.now();
      const controlLocal = new AbortController();
      const corteLocal = setTimeout(() => { try { controlLocal.abort(); } catch (e) { } }, 25000);
      let rl = null;
      try {
        rl = await fetch(String(env.OLLAMA_URL).replace(/\/$/, "") + "/api/chat", {
          method: "POST",
          headers: { "content-type": "application/json" },
          body: JSON.stringify({
            model: String(env.OLLAMA_MODEL || "qwen2.5vl:3b"),
            stream: false,
            options: { temperature: 0.1, num_predict: 600 },
            messages: [{ role: "system", content: PLAN_SISTEMA }, { role: "user", content: usuario }]
          }),
          signal: controlLocal.signal
        });
      } catch (e) {
        rl = null;
      } finally {
        clearTimeout(corteLocal);
      }
      if (!rl || !rl.ok)
        return null;
      let cl = null;
      try { cl = await rl.json(); } catch (e) { cl = null; }
      let textoLocal = "";
      try { textoLocal = String(cl.message.content || cl.response || ""); } catch (e) { textoLocal = ""; }
      if (!textoLocal)
        return null;
      const pl = planDelModeloNube(textoLocal, orden, VERBOS_AGENTE);
      if (!pl || !pl.pasos || !pl.pasos.length)
        return null;
      try { console.log("NUBE motor=ollama modelo=" + String(env.OLLAMA_MODEL || "") + " pasos=" + pl.pasos.length + " ms=" + (Date.now() - t0)); } catch (e) {}
      return { pasos: pl.pasos, porque: pl.porque, modelo: "ollama:" + String(env.OLLAMA_MODEL || ""), uso: null, ms: Date.now() - t0 };
    };
    const llave = env.OPENROUTER_KEY ? String(env.OPENROUTER_KEY) : "";
    const primeroLocal = String(env.PLAN_PRIMERO || "") === "ollama";
    if (primeroLocal) {
      const ya = await probarLocal();
      if (ya)
        return ya;
    }
    if (!llave)
      return await probarLocal();
    try {
      await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS plan_uso (maquina TEXT NOT NULL, t INTEGER NOT NULL)").run();
      const ahoraU = new Date();
      const desdeUTC = Date.UTC(ahoraU.getUTCFullYear(), ahoraU.getUTCMonth(), ahoraU.getUTCDate());
      const dia = await env.BUZON.prepare("SELECT COUNT(*) AS n FROM plan_uso WHERE t>=?1").bind(desdeUTC).first();
      if (Number(dia && dia.n || 0) >= 50)
        return null;
      const minuto = await env.BUZON.prepare("SELECT COUNT(*) AS n FROM plan_uso WHERE t>=?1").bind(Date.now() - 6e4).first();
      if (Number(minuto && minuto.n || 0) >= 20)
        return null;
      await env.BUZON.prepare("INSERT INTO plan_uso (maquina, t) VALUES (?1, ?2)").bind("portal", Date.now()).run();
    } catch (e) {
    }
    const modelos = [String(env.OPENROUTER_MODEL || "nvidia/nemotron-3.5-lightning:free"), String(env.OPENROUTER_MODEL2 || "openrouter/free")];
    for (const modelo of modelos) {
      const t0 = Date.now();
      const control = new AbortController();
      const corte = setTimeout(() => { try { control.abort(); } catch (e) { } }, 10000);
      let r = null;
      try {
        r = await fetch("https://openrouter.ai/api/v1/chat/completions", {
          method: "POST",
          headers: { "content-type": "application/json", authorization: "Bearer " + llave },
          body: JSON.stringify({
            model: modelo,
            messages: [{ role: "system", content: PLAN_SISTEMA }, { role: "user", content: usuario }],
            temperature: 0.1,
            max_tokens: 600,
            reasoning: { enabled: false }
          }),
          signal: control.signal
        });
      } catch (e) {
        r = null;
      } finally {
        clearTimeout(corte);
      }
      if (!r || !r.ok) {
        // Si el fallo es de llave, de saldo, de cupo o de red, no tiene caso esperar al
        // segundo modelo: se pasa al local de inmediato.
        const cod = r ? r.status : 0;
        if (!r || cod === 401 || cod === 402 || cod === 403 || cod === 429)
          break;
        continue;
      }
      let cuerpo = null;
      try { cuerpo = await r.json(); } catch (e) { cuerpo = null; }
      let texto = "";
      try { texto = String(cuerpo.choices[0].message.content || ""); } catch (e) { texto = ""; }
      if (!texto)
        continue;
      const p = planDelModeloNube(texto, orden, VERBOS_AGENTE);
      if (!p)
        continue;
      let uso = null;
      try {
        const u = cuerpo && cuerpo.usage;
        if (u)
          uso = { entrada: Number(u.prompt_tokens || 0), salida: Number(u.completion_tokens || 0), total: Number(u.total_tokens || 0) };
      } catch (e) {
      }
      try {
        console.log("NUBE motor=openrouter modelo=" + modelo + " pasos=" + p.pasos.length + " ms=" + (Date.now() - t0) + " orden=" + JSON.stringify(String(orden || "").slice(0, 120)));
      } catch (e) {
      }
      return { pasos: p.pasos, porque: p.porque, modelo, uso, ms: Date.now() - t0 };
    }
    try {
      console.log("NUBE sin plan valido: prueba el modelo local; orden=" + JSON.stringify(String(orden || "").slice(0, 120)));
    } catch (e) {
    }
    const respaldoLocal = await probarLocal();
    if (respaldoLocal)
      return respaldoLocal;
    try {
      console.log("NUBE sin plan valido: cae a reglas; orden=" + JSON.stringify(String(orden || "").slice(0, 120)));
    } catch (e) {
    }
    return null;
  } catch (e) {
    return null;
  }
}
async function planificarConNeurona(env, orden, hilo, usarModelo) {
  // Verbo fijo: instalar un programa de la lista corta del agente. El agente solo
  // acepta los nombres de su propia lista (hoy: ollama), baja el instalador del
  // release del fabricante y comprueba la huella. Aqui solo se arma el paso.
  try {
    const oFijo = sinAcentos(String(orden || "")).toLowerCase().replace(/\s+/g, " ").trim().replace(/[.!]+$/, "");
    const mIns = /^(instala|instalar|instalame|instala me)\s+(el\s+)?(ollama)$/.exec(oFijo);
    if (mIns) {
      return {
        orden: String(orden || "").slice(0, 600),
        app: "Ollama",
        receta: null,
        pasos: [{ tipo: "instalar", app: "ollama", nivel: 1 }],
        pasosDe: String(orden || ""),
        nivel: 2,
        confianza: "alta",
        consultadas: [],
        avisos: ["Bajo el instalador de Ollama del release oficial del fabricante, compruebo la huella y lo dejo verificado."],
        detiene: true,
        pregunta: "Eso instala un programa en la maquina. \xBFLo hago?",
        motor: "fijo",
        neuronas: 0
      };
    }
    const crudo = String(orden || "").toLowerCase().replace(/\s+/g, " ").trim().replace(/[.!]+$/, "");
    const mMod = /^trae(r|me|rme)?\s+(el\s+)?modelo\s+([a-z0-9._:-]{2,60})$/.exec(crudo);
    if (mMod) {
      const nom = mMod[3];
      return {
        orden: String(orden || "").slice(0, 600),
        app: "Ollama",
        receta: null,
        pasos: [{ tipo: "traer_modelo", modelo: nom }],
        pasosDe: String(orden || ""),
        nivel: 1,
        confianza: "alta",
        consultadas: [],
        avisos: ["Bajo el modelo \xAB" + nom + "\xBB con Ollama: si ya esta no lo repito, y compruebo que responde."],
        detiene: false,
        pregunta: "",
        motor: "fijo",
        neuronas: 0
      };
    }
    const mDiag = /^(diagnostico_gpu|diagnostico gpu|diagnostico de la gpu)$/.exec(crudo);
    if (mDiag) {
      return {
        orden: String(orden || "").slice(0, 600),
        app: "Ollama",
        receta: null,
        pasos: [{ tipo: "diagnostico_gpu" }],
        pasosDe: String(orden || ""),
        nivel: 1,
        confianza: "alta",
        consultadas: [],
        avisos: ["Reviso la tarjeta y por que Ollama no la esta usando. Solo miro: no instalo ni cambio nada."],
        detiene: false,
        pregunta: "",
        motor: "fijo",
        neuronas: 0
      };
    }
    const mMed = /^medi(r|me)?\s+(el\s+)?modelo(\s+([a-z0-9._:-]{2,60}))?$/.exec(crudo);
    if (mMed) {
      const nomM = mMed[4] || "";
      const pasoMed = { tipo: "medir_modelo" };
      if (nomM) pasoMed.modelo = nomM;
      return {
        orden: String(orden || "").slice(0, 600),
        app: "Ollama",
        receta: null,
        pasos: [pasoMed],
        pasosDe: String(orden || ""),
        nivel: 1,
        confianza: "alta",
        consultadas: [],
        avisos: ["Mido el modelo: cuanto tarda en cargar, cuantos tokens por segundo da y si quedo en la tarjeta o en CPU."],
        detiene: false,
        pregunta: "",
        motor: "fijo",
        neuronas: 0
      };
    }
    const mEst = /^(estado_ollama|estado ollama)$/.exec(oFijo);
    if (mEst) {
      return {
        orden: String(orden || "").slice(0, 600),
        app: "Ollama",
        receta: null,
        pasos: [{ tipo: "estado_ollama" }],
        pasosDe: String(orden || ""),
        nivel: 1,
        confianza: "alta",
        consultadas: [],
        avisos: ["Reviso si Ollama quedo instalado: el archivo, el puerto 11434, la version, los modelos y los procesos."],
        detiene: false,
        pregunta: "",
        motor: "fijo",
        neuronas: 0
      };
    }
  } catch (e) {
  }
  let recetaUsada = "";
  try {
    const r = await recetaBuscar(env, orden);
    if (r && r.prompt) {
      recetaUsada = r.nombre;
      orden = r.prompt;
    }
  } catch (e) {
  }
  let entradas = [];
  try {
    const c = await cargar(env);
    entradas = c.entradas || [];
  } catch (e) {
    entradas = [];
  }
  let plan;
  let porqueReglas = "";
  // El modelo NO decide por defecto: en el banco de 40 frases acerto 23 y las reglas 34, y
  // fallo justo donde hay que parar. Se deja apagado hasta que gane con claridad.
  if (usarModelo === true && env && env.AI) {
    const m = await decidirConModelo(env, orden, entradas, hilo);
    if (m.plan) {
      const base = planificar(orden, entradas, { hilo });
      plan = {
        orden: String(orden || "").slice(0, 600), app: m.plan.app || null, receta: m.plan.receta || null,
        pasos: m.plan.pasos, pasosDe: String(orden || ""),
        nivel: 1, confianza: "alta", consultadas: base.consultadas || [],
        avisos: ["Lo decidio el modelo (qwen3-30b) en " + m.ms + " ms."], detiene: false, pregunta: "",
        motor: "modelo", neuronas: m.neuronas || 0
      };
    } else {
      porqueReglas = m.error || "el modelo no pudo decidir";
      if (m.duda) porqueReglas += ": " + m.duda;
    }
  }
  if (!plan) {
    try {
      plan = planificar(orden, entradas, { hilo });
      if (recetaUsada) {
        plan.avisos = (plan.avisos || []).concat(["Us\xE9 tu receta \xAB" + recetaUsada + "\xBB."]);
        plan.recetaGuardada = recetaUsada;
      }
    } catch (e) {
      plan = planificar(orden, [], { hilo });
    }
    plan.motor = "reglas";
    if (porqueReglas) plan.avisos = (plan.avisos || []).concat(["Lo decidieron las reglas: " + porqueReglas]);
  }
  // El planificador de la nube decide, salvo que las reglas ya hayan decidido
  // pararse a preguntar (nivel 2 o 3, o falta informacion): una parada de
  // seguridad no se la salta el modelo. Si la nube no puede, queda lo de arriba.
  if (!(plan && plan.detiene === true)) {
    try {
      const pn = await planearConNube(env, orden, hilo);
      if (pn && pn.pasos && pn.pasos.length) {
        let appP = "";
        for (const x of pn.pasos) {
          if (x && x.app) { appP = String(x.app); break; }
        }
        plan = {
          orden: String(orden || "").slice(0, 600), app: appP || (plan && plan.app) || null, receta: null,
          pasos: pn.pasos, pasosDe: String(orden || ""),
          nivel: 1, confianza: "alta", consultadas: (plan && plan.consultadas) || [],
          avisos: ["Lo decidio el planificador de la nube (" + pn.modelo + ") en " + pn.ms + " ms." + (pn.porque ? " " + pn.porque : "")],
          detiene: false, pregunta: "", motor: "openrouter", neuronas: 0,
          modelo: pn.modelo, uso: pn.uso, msPlan: pn.ms
        };
      }
    } catch (e) {
    }
  }
  plan.resumen = resumenDe(plan);
  try {
    const ids = (plan.consultadas || []).map((c) => c.id);
    await contarUso(env, ids);
    await registrarDecision(env, plan, (plan.consultadas || []).map((c) => c.titulo));
  } catch (e) { }
  return plan;
}

async function manejarNeurona(request, env, deps) {
  const u = new URL(request.url);
  const p = u.pathname;
  const suya = p === '/neurona' || p === '/neurona/' || p.startsWith('/api/neurona') || p === '/api/vision/probar';
  if (!suya) return null;

  const auth = (deps && deps.auth) || ((req, e) => authPropia(req, e));

  if (p === '/neurona' || p === '/neurona/') {
    if (!(await auth(request, env))) return new Response('no autorizado', { status: 401 });
    return new Response(conRutas(UI_NEURONA), { headers: { 'content-type': 'text/html; charset=utf-8', 'cache-control': 'no-store' } });
  }

  if (!(await auth(request, env))) return responderNeurona({ error: 'no autorizado' }, 401);

  // ── lista ──
  if (p === '/api/neurona' && request.method === 'GET') {
    const q = sinAcentos(u.searchParams.get('q') || '');
    const tema = String(u.searchParams.get('tema') || '');
    const tipo = String(u.searchParams.get('tipo') || '');
    const c = await cargar(env, true);
    let lista = c.entradas || [];
    if (tema && tema !== 'todo') lista = lista.filter((e) => e.tema === tema);
    if (tipo && tipo !== 'todo') lista = lista.filter((e) => e.tipo === tipo);
    if (q) {
      lista = lista.filter((e) => sinAcentos(e.titulo + ' ' + e.cuerpo + ' ' + (e.claves || []).join(' ')).indexOf(q) >= 0);
      // Lo que trae la palabra en el título primero; luego lo que la tiene como clave.
      lista = lista.slice().sort((a, b) => {
        const pa = (sinAcentos(a.titulo).indexOf(q) >= 0 ? 2 : 0) + ((a.claves || []).some((c) => sinAcentos(c).indexOf(q) >= 0) ? 1 : 0);
        const pb = (sinAcentos(b.titulo).indexOf(q) >= 0 ? 2 : 0) + ((b.claves || []).some((c) => sinAcentos(c).indexOf(q) >= 0) ? 1 : 0);
        return pb - pa || (b.prioridad || 0) - (a.prioridad || 0);
      });
    }
    const todo = c.entradas || [];
    const stats = {
      total: todo.length,
      recetas: todo.filter((e) => e.tipo === 'receta').length,
      sinProbar: todo.filter((e) => e.probado === false).length,
      delUsuario: todo.filter((e) => e.origen === 'usuario').length,
      temas: todo.reduce((a, e) => { a[e.tema] = (a[e.tema] || 0) + 1; return a; }, {}),
      tipos: todo.reduce((a, e) => { a[e.tipo] = (a[e.tipo] || 0) + 1; return a; }, {})
    };
    return responderNeurona({ ok: true, stats, entradas: lista, deSemilla: !!c.deSemilla, decisiones: await decisiones(env, 4) });
  }

  // ── nutrir: agregar ──
  if (p === '/api/neurona' && request.method === 'POST') {
    const b = await request.json().catch(() => ({}));
    try {
      const r = await agregar(env, b);
      if (r.error) return responderNeurona({ ok: false, error: r.error }, r.sinBase ? 503 : 400);
      return responderNeurona({ ok: true, id: r.id, actualizado: r.actualizado });
    } catch (e) {
      return responderNeurona({ ok: false, error: 'no se pudo guardar: ' + String(e && e.message || e) }, 500);
    }
  }

  // ── editar o apagar ──
  if (p === '/api/neurona' && (request.method === 'PATCH' || request.method === 'PUT')) {
    const b = await request.json().catch(() => ({}));
    if (!b.id) return responderNeurona({ ok: false, error: 'falta el id' }, 400);
    try {
      return responderNeurona(await actualizarNeurona(env, String(b.id), b));
    } catch (e) {
      return responderNeurona({ ok: false, error: 'no se pudo guardar: ' + String(e && e.message || e) }, 500);
    }
  }
  if (p === '/api/neurona' && request.method === 'DELETE') {
    const id = u.searchParams.get('id') || '';
    if (!id) return responderNeurona({ ok: false, error: 'falta el id' }, 400);
    try {
      return responderNeurona(await actualizarNeurona(env, id, { activo: false }));
    } catch (e) {
      return responderNeurona({ ok: false, error: 'no se pudo apagar: ' + String(e && e.message || e) }, 500);
    }
  }

  // ── probar: la misma orden con y sin biblioteca ──
  if (p === '/api/vision/probar' && request.method === 'POST') {
    const b = await request.json().catch(() => ({}));
    const b64 = String(b.b64 || "").replace(/^data:[^,]+,/, "");
    if (!b64 || b64.length < 100)
      return responderNeurona({ ok: false, error: 'falta la imagen' }, 400);
    const r = await verConModelo(env, b64, b.pregunta);
    if (r.ok) await neuronasSumar(env, r.neuronas);
    return responderNeurona(r);
  }
  if (p === '/api/neurona/banco' && request.method === 'POST') {
    const b = await request.json().catch(() => ({}));
    const desde = Math.max(0, Number(b.desde) || 0);
    const hasta = Math.min(BANCO_FRASES.length, Number(b.hasta) || 12);
    const c = await cargar(env).catch(() => ({ entradas: [] }));
    const filas = [];
    for (let i = desde; i < hasta; i++) {
      const caso = BANCO_FRASES[i];
      const hiloCaso = caso.h ? { app: caso.h, t: Date.now() } : null;
      const reglas = planificar(caso.f, c.entradas || [], { hilo: hiloCaso });
      const ar = accionDePlan(reglas);
      const m = await decidirConModelo(env, caso.f, c.entradas || [], hiloCaso);
      let am = { a: "error", app: "" };
      if (m.plan) am = accionDePlan({ pasos: m.plan.pasos, app: m.plan.app, detiene: false });
      else if (m.duda) am = { a: "duda", app: "" };
      const aciertaReglas = mismo(ar.a, caso.a) && (caso.app ? mismo(ar.app, caso.app) : true);
      const aciertaModelo = mismo(am.a, caso.a) && (caso.app ? mismo(am.app, caso.app) : true);
      filas.push({ n: i, frase: caso.f, esperado: caso.a + (caso.app ? " " + caso.app : ""), reglas: ar.a + (ar.app ? " " + ar.app : ""), modelo: am.a + (am.app ? " " + am.app : ""), okReglas: aciertaReglas, okModelo: aciertaModelo, nota: (m.error || m.duda || ""), crudo: String(m.crudo || "").replace(/\s+/g, " ").slice(0, 220), ms: m.ms || 0 });
    }
    return responderNeurona({ ok: true, desde, hasta, total: BANCO_FRASES.length, filas, aciertosReglas: filas.filter((f) => f.okReglas).length, aciertosModelo: filas.filter((f) => f.okModelo).length });
  }
  if (p === '/api/neurona/probar' && request.method === 'POST') {
    const b = await request.json().catch(() => ({}));
    const orden = String(b.orden || '').slice(0, 600);
    if (!orden.trim()) return responderNeurona({ ok: false, error: 'escribe una orden' }, 400);
    const c = await cargar(env).catch(() => ({ entradas: [] }));
    const hiloPrueba = b.hilo && typeof b.hilo === 'object' ? b.hilo : await hiloLeer(env, String(b.agent || ""));
    const con = planificar(orden, c.entradas || [], { hilo: hiloPrueba });
    const sin = planificar(orden, []);
    const viejo = planBasico(orden);
    return responderNeurona({
      ok: true,
      orden,
      con: { ...resumenDe(con), pasos: con.pasos, consultadas: con.consultadas },
      sin: { ...resumenDe(sin), pasos: sin.pasos, planificadorViejo: viejo },
      iguales: JSON.stringify(con.pasos) === JSON.stringify(sin.pasos)
    });
  }

  return responderNeurona({ error: 'ruta de la neurona desconocida' }, 404);
}

/* (export quitado: se pega dentro del bundle) */

/* ==================== manuales (biblioteca de PDFs) ==================== */
var __manEsquema = false;
var MAN_TROZO = 49152;
async function asegurarManuales(db) {
  if (!db) throw new Error("falta el binding D1 BUZON");
  if (__manEsquema) return;
  await db.batch([
    db.prepare("CREATE TABLE IF NOT EXISTS manual (id TEXT PRIMARY KEY, titulo TEXT NOT NULL, programa TEXT NOT NULL, enlace TEXT, clave TEXT NOT NULL DEFAULT '', bytes INTEGER NOT NULL DEFAULT 0, tipo TEXT, subido INTEGER NOT NULL, notas TEXT)"),
    db.prepare("CREATE INDEX IF NOT EXISTS manual_prog ON manual (programa)"),
    db.prepare("CREATE TABLE IF NOT EXISTS manual_trozo (id TEXT NOT NULL, idx INTEGER NOT NULL, datos TEXT NOT NULL, PRIMARY KEY (id, idx))")
  ]);
  var cols = [["version", "TEXT"], ["idioma", "TEXT"], ["clase", "TEXT"], ["archivo", "TEXT"], ["trozos", "INTEGER NOT NULL DEFAULT 0"], ["listo", "INTEGER NOT NULL DEFAULT 0"]];
  for (var i = 0; i < cols.length; i++) {
    try {
      await db.prepare("ALTER TABLE manual ADD COLUMN " + cols[i][0] + " " + cols[i][1]).run();
    } catch (e) {
    }
  }
  __manEsquema = true;
}
function b64De(u8) {
  var s = "";
  for (var i = 0; i < u8.length; i += 8192)
    s += String.fromCharCode.apply(null, u8.subarray(i, i + 8192));
  return btoa(s);
}
function b64aBytes(t) {
  var bin = atob(String(t || ""));
  var u = new Uint8Array(bin.length);
  for (var i = 0; i < bin.length; i++)
    u[i] = bin.charCodeAt(i);
  return u;
}
function manNombre(t) {
  return String(t || "manual").replace(/[^A-Za-z0-9 _\-]+/g, "").trim().slice(0, 80) || "manual";
}
function manPlano(t) {
  return String(t || "").toLowerCase().replace(/[\u00e1\u00e0\u00e4]/g, "a").replace(/[\u00e9\u00e8\u00eb]/g, "e").replace(/[\u00ed\u00ec\u00ef]/g, "i").replace(/[\u00f3\u00f2\u00f6]/g, "o").replace(/[\u00fa\u00f9\u00fc]/g, "u").replace(/\u00f1/g, "n");
}
var MANUALES_UI = `<!doctype html><html lang="es" data-tema="obscuro"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Manuales · Visor</title><meta name="theme-color" content="#070c15"><meta name="apple-mobile-web-app-capable" content="yes"><link rel="icon" href="/favicon.ico">
<script>(function(){var t=(localStorage.getItem('visor-tema2')||'claro');document.documentElement.setAttribute('data-tema',t)})();<\/script>
<style>
:root{--bg:#070c15;--bg2:#0b1320;--card:rgba(20,30,46,.72);--card2:rgba(12,20,32,.6);--borde:rgba(255,255,255,.10);--txt:#eaf1fb;--txt2:#93a7c4;--txt3:#63788f;--pri:#3b78ff;--ok:#3ddc84;--warn:#ffb454;--err:#ff6b6b}
html[data-tema="claro"]{--bg:#eef2f8;--bg2:#e7edf6;--card:rgba(255,255,255,.82);--card2:rgba(255,255,255,.6);--borde:rgba(16,24,40,.10);--txt:#0d1726;--txt2:#5a6b82;--txt3:#8294ab;--pri:#1f5fe0;--ok:#0f9d58;--warn:#b26a00;--err:#c0392b}
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif;min-height:100vh}
.hoja{max-width:620px;margin:0 auto;padding:calc(env(safe-area-inset-top) + 12px) 14px calc(env(safe-area-inset-bottom) + 110px)}
header{display:flex;align-items:center;gap:10px;margin-bottom:14px}
a.atras{width:34px;height:34px;border-radius:12px;display:flex;align-items:center;justify-content:center;background:var(--card);border:1px solid var(--borde);color:var(--txt);text-decoration:none;font-size:17px}
h1{font-size:17px;margin:0}
.sub{font-size:11px;color:var(--txt2)}
.busca input{width:100%;background:var(--card);border:1px solid var(--borde);border-radius:16px;color:var(--txt);padding:13px 14px;font-size:15px;font-family:inherit}
.chips{display:flex;gap:6px;overflow-x:auto;padding:10px 0}
.chip{font-size:12px;padding:7px 12px;border-radius:12px;background:var(--card2);border:1px solid var(--borde);color:var(--txt2);white-space:nowrap;font-family:inherit}
.chip.on{color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);border-color:transparent}
.man{background:var(--card);border:1px solid var(--borde);border-radius:18px;padding:13px 14px;margin-bottom:9px}
.man b{font-size:14px;display:block;line-height:1.3}
.meta{font-size:11px;color:var(--txt2);margin-top:3px}
.acciones{display:flex;gap:6px;margin-top:10px;flex-wrap:wrap}
.acciones a,.acciones button{font-size:12px;padding:8px 12px;border-radius:10px;border:1px solid var(--borde);background:var(--card2);color:var(--txt);text-decoration:none;font-family:inherit}
.acciones .pri{background:linear-gradient(180deg,#4d86ff,#1f5fe0);border-color:transparent;color:#fff}
.vacio{font-size:13px;color:var(--txt2);padding:8px 2px}
.barra{position:fixed;left:12px;right:12px;bottom:calc(env(safe-area-inset-bottom) + 10px);max-width:560px;margin:0 auto;display:flex;gap:6px;padding:7px;border-radius:24px;background:rgba(18,27,44,.6);backdrop-filter:blur(30px) saturate(180%);-webkit-backdrop-filter:blur(30px) saturate(180%);border:1px solid rgba(255,255,255,.14)}
.barra button{flex:1;padding:13px;border-radius:18px;border:0;font-size:14px;font-family:inherit;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0)}
.velo{position:fixed;inset:0;background:rgba(4,8,14,.55);backdrop-filter:blur(6px);opacity:0;pointer-events:none;transition:opacity .2s;z-index:30}
.velo.on{opacity:1;pointer-events:auto}
.hoja2{position:fixed;left:0;right:0;bottom:0;max-height:92vh;overflow-y:auto;background:var(--bg2);border:1px solid var(--borde);border-bottom:0;border-radius:26px 26px 0 0;padding:14px 16px calc(env(safe-area-inset-bottom) + 18px);transform:translateY(102%);transition:transform .26s;z-index:31;max-width:620px;margin:0 auto}
.hoja2.on{transform:translateY(0)}
label.et{display:block;font-size:10px;letter-spacing:.6px;color:var(--txt3);text-transform:uppercase;margin:12px 0 6px}
input.campo,textarea.campo{width:100%;background:var(--card2);border:1px solid var(--borde);border-radius:13px;color:var(--txt);padding:12px;font-size:14px;font-family:inherit}
.boton{width:100%;border:0;border-radius:15px;font-size:15px;font-weight:600;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);padding:15px;margin-top:14px;font-family:inherit}
.boton.sec{background:var(--card2);color:var(--txt);border:1px solid var(--borde)}
.aviso{font-size:12px;color:var(--warn);margin-top:8px}
</style></head><body>
<div class="hoja">
  <header><a class="atras" href="/">&lsaquo;</a><div><h1>Manuales</h1><div class="sub" id="sub">cargando&hellip;</div></div></header>
  <div class="busca"><input id="q" type="search" placeholder="Buscar manual, programa o tema" autocomplete="off"></div>
  <div class="chips" id="chips"></div>
  <div id="lista"></div>
</div>
<div class="barra"><button id="btnSubir">Subir un manual</button></div>
<div class="velo" id="velo"></div>
<div class="hoja2" id="hoja">
  <h3 style="margin:0 0 4px;font-size:16px">Subir un manual</h3>
  <p style="margin:0 0 8px;font-size:12px;color:var(--txt2)">La fuente principal es el enlace oficial. La copia en el servidor es el respaldo, y solo se abre con la clave.</p>
  <label class="et" for="fArchivo">Archivo PDF</label><input class="campo" id="fArchivo" type="file" accept="application/pdf">
  <label class="et" for="fTitulo">Titulo</label><input class="campo" id="fTitulo" placeholder="Manual de AutoCAD 2025">
  <label class="et" for="fProg">Programa</label><input class="campo" id="fProg" placeholder="AutoCAD">
  <label class="et" for="fAnio">Version o ano</label><input class="campo" id="fAnio" placeholder="2011">
  <label class="et" for="fIdioma">Idioma</label><input class="campo" id="fIdioma" placeholder="Ingles">
  <label class="et" for="fClase">Que es</label><input class="campo" id="fClase" placeholder="Manual completo o guia">
  <label class="et" for="fEnlace">Enlace oficial (respaldo)</label><input class="campo" id="fEnlace" placeholder="https://...">
  <label class="et" for="fNotas">Notas (opcional)</label><input class="campo" id="fNotas" placeholder="de donde salio, version, idioma">
  <button class="boton" id="btnGuardar">Guardar en el servidor</button>
  <button class="boton sec" id="btnCerrar">Cerrar</button>
  <div class="aviso" id="aviso"></div>
</div>
<script>
var TODO=[],PROG='todo';
function $(i){return document.getElementById(i)}
function esc(t){return String(t==null?'':t).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')}
function peso(b){b=Number(b)||0;if(b>1048576)return (b/1048576).toFixed(1)+' MB';if(b>1024)return Math.round(b/1024)+' KB';return b+' B'}
async function cargar(){
  try{
    var r=await fetch('/api/manuales',{cache:'no-store'});
    if(r.status===401){location.href='/';return}
    var d=await r.json();
    TODO=d.manuales||[];
    var tt=0;TODO.forEach(function(m){tt+=Number(m.bytes)||0});
    $('sub').textContent=TODO.length+' manuales \u00b7 '+peso(tt)+' en el servidor';
    chips();pintar();
  }catch(e){$('sub').textContent='sin conexion con el portal'}
}
function programas(){var s={};TODO.forEach(function(m){s[m.programa]=1});return Object.keys(s).sort()}
function chips(){
  var ps=programas();
  $('chips').innerHTML='<button class="chip'+(PROG==='todo'?' on':'')+'" data-p="todo">Todo</button>'+ps.map(function(p){return '<button class="chip'+(PROG===p?' on':'')+'" data-p="'+esc(p)+'">'+esc(p)+'</button>'}).join('');
  Array.prototype.forEach.call($('chips').children,function(b){b.onclick=function(){PROG=b.getAttribute('data-p');chips();pintar()}});
}
function pintar(){
  var q=($('q').value||'').toLowerCase().trim();
  var ls=TODO.filter(function(m){
    if(PROG!=='todo'&&m.programa!==PROG)return false;
    if(!q)return true;
    return (m.titulo+' '+m.programa+' '+(m.notas||'')).toLowerCase().indexOf(q)>=0;
  });
  if(!ls.length){$('lista').innerHTML='<div class="vacio">Sin manuales con eso. Se suben con el boton de abajo.</div>';return}
  $('lista').innerHTML=ls.map(function(m){
    var ficha=[m.programa,m.version?'version '+m.version:'',m.idioma,m.clase,m.bytes?peso(m.bytes):''].filter(Boolean).join(' \u00b7 ');
    return '<div class="man"><b>'+esc(m.titulo)+'</b>'+
      '<div class="meta">'+ficha+'</div>'+
      '<div class="meta">Fuente principal: '+(m.enlace?'<a href="'+esc(m.enlace)+'" target="_blank" rel="noopener">enlace oficial</a>':'sin enlace oficial')+' &middot; '+(m.bytes?('copia en el servidor: '+(m.listo?'completa':'incompleta')):'solo enlace oficial, sin copia')+'</div>'+
      '<div class="meta" style="color:var(--txt3)">Documento de referencia. La neurona decide con sus recetas: un manual no dispara acciones por si solo.</div>'+(m.notas?'<div class="meta">'+esc(m.notas)+'</div>':'')+
      '<div class="acciones">'+(m.bytes?'<a class="pri" href="/api/manuales/ver?id='+encodeURIComponent(m.id)+'" target="_blank" rel="noopener">Abrir copia</a>':'')+
      (m.enlace?'<a href="'+esc(m.enlace)+'" target="_blank" rel="noopener">Enlace oficial</a>':'')+
      '<button data-borrar="'+esc(m.id)+'">Borrar</button></div></div>';
  }).join('');
  Array.prototype.forEach.call($('lista').querySelectorAll('[data-borrar]'),function(b){
    b.onclick=async function(){
      if(!confirm('Borrar este manual del servidor?'))return;
      await fetch('/api/manuales?id='+encodeURIComponent(this.getAttribute('data-borrar')),{method:'DELETE'});
      cargar();
    };
  });
}
$('q').addEventListener('input',pintar);
$('btnSubir').onclick=function(){$('hoja').classList.add('on');$('velo').classList.add('on')};
$('btnCerrar').onclick=function(){$('hoja').classList.remove('on');$('velo').classList.remove('on')};
$('velo').onclick=$('btnCerrar').onclick;
function b64(u8){
  var s='';
  for(var i=0;i<u8.length;i+=8192)s+=String.fromCharCode.apply(null,u8.subarray(i,i+8192));
  return btoa(s);
}
$('btnGuardar').onclick=async function(){
  var f=$('fArchivo').files[0];
  if(!f){$('aviso').textContent='Falta el archivo';return}
  if(!$('fTitulo').value.trim()){$('aviso').textContent='Falta el titulo';return}
  if(!$('fProg').value.trim()){$('aviso').textContent='Falta el programa';return}
  if(f.size>60*1024*1024){$('aviso').textContent='Pasa de 60 MB: no cabe';return}
  $('btnGuardar').disabled=true;$('aviso').textContent='Preparando...';
  try{
    var r=await fetch('/api/manuales',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({
      titulo:$('fTitulo').value.trim(),programa:$('fProg').value.trim(),enlace:$('fEnlace').value.trim(),
      archivo:f.name,version:$('fAnio').value.trim(),idioma:$('fIdioma').value.trim(),
      clase:$('fClase').value.trim(),notas:$('fNotas').value.trim(),bytes:f.size,tipo:f.type||'application/pdf'})});
    var d=await r.json();
    if(!r.ok||!d.ok){$('aviso').textContent='No se pudo: '+(d.error||r.status);$('btnGuardar').disabled=false;return}
    var T=d.trozo,id=d.id,n=0;
    for(var off=0;off<f.size;off+=T){
      var buf=new Uint8Array(await f.slice(off,off+T).arrayBuffer());
      var rr=await fetch('/api/manuales/trozo',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id,idx:n,datos:b64(buf)})});
      if(!rr.ok){$('aviso').textContent='Fallo el trozo '+n+': '+rr.status;$('btnGuardar').disabled=false;return}
      n++;
      $('aviso').textContent='Subiendo '+Math.round(100*off/f.size)+'% ('+peso(Math.min(off+T,f.size))+' de '+peso(f.size)+')';
    }
    var rf=await fetch('/api/manuales/fin',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id})});
    var df=await rf.json();
    if(!rf.ok||!df.ok){$('aviso').textContent='No cerro: '+(df.error||rf.status);$('btnGuardar').disabled=false;return}
    $('aviso').textContent='Guardado: '+peso(f.size);
    $('fTitulo').value='';$('fProg').value='';$('fEnlace').value='';$('fNotas').value='';$('fArchivo').value='';$('fAnio').value='';$('fIdioma').value='';$('fClase').value='';
    $('hoja').classList.remove('on');$('velo').classList.remove('on');
    cargar();
  }catch(e){$('aviso').textContent='sin conexion con el portal'}
  $('btnGuardar').disabled=false;
};
cargar();
<\/script></body></html>`;

async function manejarManuales(req, env, auth) {
  const u = new URL(req.url), p = u.pathname;
  if (p !== "/manuales" && p !== "/manuales/" && !p.startsWith("/api/manuales")) return null;
  if (!await auth(req, env)) return json({ error: "no autorizado" }, 401);
  await asegurarManuales(env.BUZON);
  const db = env.BUZON;
  if (p === "/manuales" || p === "/manuales/")
    return new Response(conRutas(MANUALES_UI), { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
  if (p === "/api/manuales" && req.method === "GET") {
    const q = manPlano(u.searchParams.get("q") || "");
    const prog = String(u.searchParams.get("programa") || "");
    let sql = "SELECT id, titulo, programa, version, idioma, clase, enlace, archivo, bytes, tipo, trozos, listo, subido, notas FROM manual";
    const cond = [], args = [];
    if (prog) { cond.push("programa = ?" + (args.length + 1)); args.push(prog); }
    sql += (cond.length ? " WHERE " + cond.join(" AND ") : "") + " ORDER BY subido DESC LIMIT 500";
    const r = await db.prepare(sql).bind(...args).all();
    let lista = r.results || [];
    if (q) lista = lista.filter((m) => manPlano(m.titulo + " " + m.programa + " " + (m.notas || "") + " " + (m.version || "") + " " + (m.idioma || "")).indexOf(q) >= 0);
    let total = 0;
    for (const m of lista) total += Number(m.bytes || 0);
    return json({ ok: true, manuales: lista, total });
  }
  if (p === "/api/manuales" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const titulo = String(b.titulo || "").trim().slice(0, 160);
    const programa = String(b.programa || "").trim().slice(0, 60);
    const enlace = String(b.enlace || "").trim().slice(0, 500);
    const archivo = String(b.archivo || "").trim().slice(0, 160);
    const version = String(b.version || "").trim().slice(0, 40);
    const idioma = String(b.idioma || "").trim().slice(0, 40);
    const clase = String(b.clase || "").trim().slice(0, 60);
    const notas = String(b.notas || "").trim().slice(0, 300);
    const bytes = Math.max(0, Number(b.bytes) || 0);
    const tipo = String(b.tipo || "application/pdf").slice(0, 60);
    if (!titulo || !programa) return json({ ok: false, error: "faltan titulo o programa" }, 400);
    if (!bytes && !enlace) return json({ ok: false, error: "falta el archivo o el enlace oficial" }, 400);
    if (bytes > 60 * 1024 * 1024) return json({ ok: false, error: "pasa de 60 MB: no cabe en el almacenamiento gratis" }, 413);
    const id = String(b.id || ("m" + Date.now().toString(36) + Math.random().toString(36).slice(2, 6))).slice(0, 40);
    const trozos = Math.ceil(bytes / MAN_TROZO);
    const ahora = Date.now();
    await db.prepare("INSERT INTO manual (id, titulo, programa, enlace, archivo, version, idioma, clase, clave, bytes, tipo, trozos, listo, subido, notas) VALUES (?1,?2,?3,?4,?5,?6,?7,?8,'',?9,?10,?11,0,?12,?13) ON CONFLICT(id) DO UPDATE SET titulo=excluded.titulo, programa=excluded.programa, enlace=excluded.enlace, archivo=excluded.archivo, version=excluded.version, idioma=excluded.idioma, clase=excluded.clase, bytes=excluded.bytes, tipo=excluded.tipo, trozos=excluded.trozos, listo=0, notas=excluded.notas")
      .bind(id, titulo, programa, enlace, archivo, version, idioma, clase, bytes, tipo, trozos, ahora, notas).run();
    await db.prepare("DELETE FROM manual_trozo WHERE id=?1").bind(id).run();
    return json({ ok: true, id, trozos, trozo: MAN_TROZO });
  }
  if (p === "/api/manuales/trozo" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "");
    const idx = Number(b.idx);
    const datos = String(b.datos || "");
    if (!id || !Number.isFinite(idx) || idx < 0) return json({ ok: false, error: "falta id o indice" }, 400);
    if (!datos) return json({ ok: false, error: "trozo vacio" }, 400);
    if (datos.length > 200000) return json({ ok: false, error: "trozo demasiado grande" }, 413);
    await db.prepare("INSERT INTO manual_trozo (id, idx, datos) VALUES (?1,?2,?3) ON CONFLICT(id, idx) DO UPDATE SET datos=excluded.datos").bind(id, idx, datos).run();
    return json({ ok: true, idx });
  }
  if (p === "/api/manuales/fin" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "");
    if (!id) return json({ ok: false, error: "falta id" }, 400);
    const c = await db.prepare("SELECT count(*) AS n, coalesce(sum(length(datos)),0) AS l FROM manual_trozo WHERE id=?1").bind(id).first();
    const m = await db.prepare("SELECT bytes FROM manual WHERE id=?1").bind(id).first();
    if (!m) return json({ ok: false, error: "manual desconocido" }, 404);
    const faltan = Math.ceil(Number(m.bytes || 0) / MAN_TROZO) - Number(c.n || 0);
    if (faltan > 0) return json({ ok: false, error: "faltan trozos", faltan }, 409);
    await db.prepare("UPDATE manual SET listo=1, trozos=?2 WHERE id=?1").bind(id, Number(c.n || 0)).run();
    return json({ ok: true, trozos: Number(c.n || 0) });
  }
  if (p === "/api/manuales/importar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "");
    const url = String(b.url || "");
    const desde = Math.max(0, Number(b.desde) || 0);
    if (!id || !url) return json({ ok: false, error: "faltan id o url" }, 400);
    if (!/^https?:\/\//.test(url)) return json({ ok: false, error: "url no valida" }, 400);
    const LOTE = MAN_TROZO * 11;
    const hasta = desde + LOTE - 1;
    const r = await fetch(url, { headers: { range: "bytes=" + desde + "-" + hasta } });
    if (r.status !== 206) return json({ ok: false, error: "sin soporte de rangos", st: r.status }, 409);
    const buf = new Uint8Array(await r.arrayBuffer());
    if (!buf.length) return json({ ok: true, desde, hasta: desde, bytes: 0, fin: true });
    const lote = [];
    let i = 0, idx = Math.floor(desde / MAN_TROZO);
    while (i < buf.length) {
      const t = buf.subarray(i, i + MAN_TROZO);
      lote.push(db.prepare("INSERT INTO manual_trozo (id, idx, datos) VALUES (?1,?2,?3) ON CONFLICT(id, idx) DO UPDATE SET datos=excluded.datos").bind(id, idx, b64De(t)));
      i += MAN_TROZO;
      idx++;
    }
    await db.batch(lote);
    return json({ ok: true, desde, hasta: desde + buf.length - 1, bytes: buf.length, trozos: lote.length });
  }
  if (p === "/api/manuales/ver" && req.method === "GET") {
    const id = String(u.searchParams.get("id") || "");
    if (!id) return json({ error: "falta id" }, 400);
    const m = await db.prepare("SELECT titulo, tipo, trozos, listo FROM manual WHERE id=?1").bind(id).first();
    if (!m) return new Response("no existe", { status: 404 });
    const total = Number(m.trozos || 0);
    let idx = 0;
    const stream = new ReadableStream({
      async pull(ctrl) {
        if (idx >= total) {
          ctrl.close();
          return;
        }
        const fin = Math.min(total, idx + 16);
        const r = await db.prepare("SELECT idx, datos FROM manual_trozo WHERE id=?1 AND idx>=?2 AND idx<?3 ORDER BY idx").bind(id, idx, fin).all();
        const filas = r.results || [];
        if (!filas.length) {
          idx = total;
          ctrl.close();
          return;
        }
        for (const f of filas)
          ctrl.enqueue(b64aBytes(f.datos));
        idx = fin;
      }
    });
    return new Response(stream, { headers: { "content-type": m.tipo || "application/pdf", "content-disposition": 'inline; filename="' + manNombre(m.titulo) + '.pdf"', "cache-control": "private, max-age=600" } });
  }
  if (p === "/api/manuales" && req.method === "DELETE") {
    const id = String(u.searchParams.get("id") || "");
    if (!id) return json({ ok: false, error: "falta id" }, 400);
    await db.prepare("DELETE FROM manual_trozo WHERE id=?1").bind(id).run();
    await db.prepare("DELETE FROM manual WHERE id=?1").bind(id).run();
    return json({ ok: true });
  }
  return json({ error: "ruta de manuales desconocida" }, 404);
}


/* ==================== historial (registro de ejecuciones) ==================== */
var HISTORIAL_UI = `<!doctype html><html lang="es" data-tema="obscuro"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Registro · Visor</title><meta name="theme-color" content="#070c15"><meta name="apple-mobile-web-app-capable" content="yes"><link rel="icon" href="/favicon.ico">
<script>(function(){var t=(localStorage.getItem('visor-tema2')||'claro');document.documentElement.setAttribute('data-tema',t)})();<\/script>
<style>
:root{--bg:#070c15;--bg2:#0b1320;--card:rgba(20,30,46,.72);--card2:rgba(12,20,32,.6);--borde:rgba(255,255,255,.10);--txt:#eaf1fb;--txt2:#93a7c4;--txt3:#63788f;--pri:#3b78ff;--ok:#3ddc84;--warn:#ffb454;--err:#ff6b6b}
html[data-tema="claro"]{--bg:#eef2f8;--bg2:#e7edf6;--card:rgba(255,255,255,.82);--card2:rgba(255,255,255,.6);--borde:rgba(16,24,40,.10);--txt:#0d1726;--txt2:#5a6b82;--txt3:#8294ab;--pri:#1f5fe0}
*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}
body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif;min-height:100vh}
.hoja{max-width:680px;margin:0 auto;padding:calc(env(safe-area-inset-top) + 12px) 14px calc(env(safe-area-inset-bottom) + 96px)}
header{display:flex;align-items:center;gap:10px;margin-bottom:14px}
a.atras{width:34px;height:34px;border-radius:12px;display:flex;align-items:center;justify-content:center;background:var(--card);border:1px solid var(--borde);color:var(--txt);text-decoration:none;font-size:17px}
h1{font-size:17px;margin:0}
.sub{font-size:11px;color:var(--txt2)}
.filtros{display:flex;gap:6px;flex-wrap:wrap;margin-bottom:10px}
.filtros input{background:var(--card);border:1px solid var(--borde);border-radius:12px;color:var(--txt);padding:10px 12px;font-size:13px;font-family:inherit;min-width:0}
.filtros input#q{flex:1 1 140px}
.chips{display:flex;gap:6px;overflow-x:auto;padding:0 0 10px}
.chip{font-size:12px;padding:7px 12px;border-radius:12px;background:var(--card2);border:1px solid var(--borde);color:var(--txt2);white-space:nowrap;font-family:inherit}
.chip.on{color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);border-color:transparent}
.run{background:var(--card);border:1px solid var(--borde);border-radius:16px;padding:11px 13px;margin-bottom:8px}
.run-cab{display:flex;align-items:center;gap:8px;font-size:11px;color:var(--txt2)}
.run-cab b{font-size:13px;color:var(--txt)}
.pill{font-size:10px;padding:2px 8px;border-radius:8px;background:var(--card2);border:1px solid var(--borde);color:var(--txt2);margin-left:auto}
.pill.ok{color:var(--ok);border-color:rgba(61,220,132,.3)}
.pill.mal{color:var(--err);border-color:rgba(255,107,107,.3)}
.run-txt{font-size:12.5px;color:var(--txt);margin-top:4px;line-height:1.4}
.run-neu{font-size:11px;color:var(--txt2);margin-top:5px}
.pasos{list-style:none;margin:6px 0 0;padding:0}
.pasos li{font-size:11.5px;color:var(--txt2);padding:2px 0;display:flex;gap:8px}
.pasos .ms{margin-left:auto;color:var(--txt3);font-variant-numeric:tabular-nums}
.vacio{font-size:13px;color:var(--txt2);padding:10px 2px}
.barra{position:fixed;left:12px;right:12px;bottom:calc(env(safe-area-inset-bottom) + 10px);max-width:600px;margin:0 auto;display:flex;gap:6px;padding:7px;border-radius:24px;background:rgba(18,27,44,.6);backdrop-filter:blur(30px) saturate(180%);-webkit-backdrop-filter:blur(30px) saturate(180%);border:1px solid rgba(255,255,255,.14)}
.barra button{flex:1;padding:13px;border-radius:18px;border:0;font-size:14px;font-family:inherit;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0)}
</style></head><body>
<div class="hoja">
  <header><a class="atras" href="/">&lsaquo;</a><div><h1>Registro</h1><div class="sub" id="sub">cargando&hellip;</div></div></header>
  <div class="filtros">
    <input id="q" type="search" placeholder="Buscar palabra" autocomplete="off">
    <input id="dia" type="date" aria-label="Día">
    <input id="mes" type="month" aria-label="Mes">
  </div>
  <div class="chips" id="chips"></div>
  <div id="lista"></div>
</div>
<div class="barra"><button id="btnExportar">Exportar resumen</button></div>
<script>
var TODO=[],RANGO='todo';
function $(i){return document.getElementById(i)}
function esc(t){return String(t==null?'':t).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')}
function hora(t){var d=new Date(Number(t)||0);var h=d.getHours(),m=d.getMinutes();return (h<10?'0':'')+h+':'+(m<10?'0':'')+m}
function dia(t){var d=new Date(Number(t)||0);return d.getDate()+'/'+(d.getMonth()+1)}
function dur(ms){ms=Number(ms)||0;if(ms<1000)return ms+' ms';if(ms<60000)return (ms/1000).toFixed(1)+' s';return Math.floor(ms/60000)+' min '+(Math.round(ms%60000/1000))+' s'}
function rangoDias(n){
  var d=new Date();d.setHours(0,0,0,0);
  if(n===1)return d;
  d.setDate(d.getDate()-(n-1));return d;
}
function consulta(){
  var q=$('q').value.trim(),diaV=$('dia').value,mesV=$('mes').value;
  var par=[];
  if(q)par.push('q='+encodeURIComponent(q));
  if(RANGO==='hoy')par.push('dia='+new Date().toISOString().slice(0,10));
  else if(RANGO==='7')par.push('desde='+rangoDias(7).getTime());
  else if(RANGO==='mes')par.push('mes='+(mesV||new Date().toISOString().slice(0,7)));
  if(diaV)par.push('dia='+diaV);
  if(mesV&&RANGO!=='mes')par.push('mes='+mesV);
  return par.join('&');
}
async function cargar(){
  try{
    var r=await fetch('/api/historial?'+consulta(),{cache:'no-store'});
    if(r.status===401){location.href='/';return}
    var d=await r.json();
    TODO=d.ejecuciones||[];
    $('sub').textContent=TODO.length+' ejecuciones · '+((d.total||TODO.length))+' en total';
    pintar();
  }catch(e){$('sub').textContent='sin conexión con el portal'}
}
function pintar(){
  if(!TODO.length){$('lista').innerHTML='<div class="vacio">Nada con eso. Prueba otro día o borra la palabra.</div>';return}
  $('lista').innerHTML=TODO.map(function(o){
    var fin=(o.estado==='ok'||o.estado==='done');var mal=(o.estado==='error'||o.estado==='vencida');
    var et={queued:'en espera',espera:'esperando confirmación',running:'ejecutando',done:'listo',ok:'listo',error:'falló',vencida:'venció'}[o.estado]||o.estado;
    var ps=(o.pasos||[]).map(function(s){var t=(s.ms>=1000)?((s.ms/1000).toFixed(1)+' s'):(s.ms+' ms');return '<li><span>'+esc(s.texto)+'</span><span class="ms">+'+t+'</span></li>'}).join('');
    return '<div class="run"><div class="run-cab"><b>'+esc(o.agenda?'Programada':(o.accion==='plan'?'Petición':o.accion))+'</b><span>'+dia(o.t)+' '+hora(o.t)+'</span><span class="pill '+(fin?'ok':(mal?'mal':''))+'">'+esc(et)+'</span></div>'+
      (o.prompt?'<div class="run-txt">'+esc(o.prompt)+'</div>':'')+
      ((o.neurona&&(o.neurona.app||o.neurona.receta))?'<div class="run-neu">neurona: '+esc(o.neurona.app||'')+(o.neurona.receta?' · '+esc(o.neurona.receta):'')+(o.neurona.nivel?' · nivel '+o.neurona.nivel:'')+' · total '+dur(o.ms)+'</div>':'<div class="run-neu">total '+dur(o.ms)+'</div>')+
      (ps?'<ul class="pasos">'+ps+'</ul>':'')+'</div>';
  }).join('');
}
$('q').addEventListener('input',function(){clearTimeout(window.__t);window.__t=setTimeout(cargar,350)});
$('dia').addEventListener('change',function(){RANGO='';chips();cargar()});
$('mes').addEventListener('change',function(){RANGO='';chips();cargar()});
var OPCIONES=[['todo','Todo'],['hoy','Hoy'],['7','7 días'],['mes','Este mes']];
function chips(){
  $('chips').innerHTML=OPCIONES.map(function(o){return '<button class="chip'+(RANGO===o[0]?' on':'')+'" data-r="'+o[0]+'">'+o[1]+'</button>'}).join('');
  Array.prototype.forEach.call($('chips').children,function(b){b.onclick=function(){
    RANGO=b.getAttribute('data-r');
    if(RANGO!=='todo'){$('dia').value='';if(RANGO!=='mes')$('mes').value=''}
    chips();cargar();
  }});
}
$('btnExportar').onclick=function(){location.href='/api/historial.csv?'+consulta()};
chips();cargar();
<\/script></body></html>`;

function histFila(o) {
  let j = {};
  try { j = JSON.parse(o.json || "{}"); } catch (e) { j = {}; }
  if (String(j.action || "") === "vivo")
    return null;
  let pj = {};
  try { pj = JSON.parse(o.pasos || "{}"); } catch (e) { pj = {}; }
  const base = Number(j.created || o.creado || 0);
  const crudos = pj.steps && pj.steps.length ? pj.steps : j.steps || [];
  let prev = base;
  const pasos = crudos.map((s2) => {
    const at = Number(s2.at || 0);
    const ms = at && prev ? Math.max(0, at - prev) : 0;
    if (at) prev = at;
    const tLargo = String(s2.text || "");
    const fila = { n: s2.n, texto: tLargo.slice(0, 160), ms, at };
    if (tLargo.length > 160) fila.texto_largo = tLargo;
    return fila;
  });
  let ms = 0;
  if (crudos.length) {
    const ult = Number(crudos[crudos.length - 1].at || 0);
    if (ult && base) ms = Math.max(0, ult - base);
  }
  const neu = j.neurona || {};
  return {
    id: o.id, t: Number(o.creado || 0), accion: String(j.action || ""), agenda: String(j.agenda || ""), prompt: String(j.prompt || "").slice(0, 240),
    origen: String(j.origen || ""), sala: String(j.sala || ""),
    estado: String(o.estado || ""), ms,
    neurona: { app: neu.app || "", receta: neu.receta || "", nivel: neu.nivel || 0, ms: neu.ms || 0 },
    // La pregunta y el resumen se quedaban solo dentro de la orden: el telefono no los veia y
    // por eso una orden en "espera" parecia no haber hecho nada.
    pregunta: String(j.pregunta || ""),
    resumen: String(j.resumen || ""),
    detenida: String(o.estado || "") === "espera",
    pasos
  };
}
function histRango(u) {
  const ahora = Date.now();
  let desde = 0, hasta = ahora + 864e5;
  const dia = String(u.searchParams.get("dia") || "").slice(0, 10);
  const mes = String(u.searchParams.get("mes") || "").slice(0, 7);
  const d = Number(u.searchParams.get("desde") || 0);
  if (/^\d{4}-\d{2}-\d{2}$/.test(dia)) {
    desde = Date.parse(dia + "T00:00:00-06:00");
    if (!isNaN(desde)) hasta = desde + 864e5;
  } else if (/^\d{4}-\d{2}$/.test(mes)) {
    desde = Date.parse(mes + "-01T00:00:00-06:00");
    if (!isNaN(desde)) {
      const y = Number(mes.slice(0, 4)), m = Number(mes.slice(5, 7));
      hasta = Date.parse((m === 12 ? (y + 1) + "-01" : y + "-" + String(m + 1).padStart(2, "0")) + "-01T00:00:00-06:00");
    }
  } else if (d > 0) {
    desde = d;
  }
  if (!isFinite(desde) || desde < 0) desde = 0;
  if (!isFinite(hasta) || hasta <= desde) hasta = ahora + 864e5;
  return { desde, hasta };
}
async function manejarHistorial(req, env, auth) {
  const u = new URL(req.url), p = u.pathname;
  if (p !== "/historial" && p !== "/historial/" && !p.startsWith("/api/historial") && p !== "/api/log") return null;
  if (!await auth(req, env)) return json({ error: "no autorizado" }, 401);
  await asegurar(env.BUZON);
  if (p === "/historial" || p === "/historial/")
    return new Response(conRutas(HISTORIAL_UI), { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
  const { desde, hasta } = histRango(u);
  const q = String(u.searchParams.get("q") || "").trim().toLowerCase().slice(0, 60);
  // El historial leia hasta 400 ordenes completas por consulta y la pantalla solo pinta unas
  // pocas: con 120 alcanza y se lee casi cuatro veces menos.
  const tope = p === "/api/historial.csv" ? 600 : 120;
  const r = await env.BUZON.prepare("SELECT id, json, creado, estado, pasos FROM orden WHERE creado>=?1 AND creado<?2 ORDER BY creado DESC LIMIT ?3").bind(desde, hasta, tope).all();
  let filas = (r.results || []).map(histFila).filter(Boolean);
  const total = filas.length;
  if (q) filas = filas.filter((f) => (f.prompt + " " + f.accion + " " + f.estado + " " + f.neurona.app + " " + f.neurona.receta + " " + f.pasos.map((s) => s.texto).join(" ")).toLowerCase().indexOf(q) >= 0);
  if (p === "/api/historial.csv") {
    const esc2 = (t) => '"' + String(t == null ? "" : t).replace(/"/g, '""') + '"';
    const lineas = [["fecha", "hora", "accion", "estado", "ms_total", "orden", "neurona_app", "neurona_receta", "nivel", "pasos", "ultimo_paso"].map(esc2).join(",")];
    for (const f of filas) {
      const d = new Date(f.t);
      const fecha = d.getFullYear() + "-" + String(d.getMonth() + 1).padStart(2, "0") + "-" + String(d.getDate()).padStart(2, "0");
      const hh = String(d.getHours()).padStart(2, "0") + ":" + String(d.getMinutes()).padStart(2, "0");
      const ult = f.pasos.length ? f.pasos[f.pasos.length - 1].texto : "";
      lineas.push([fecha, hh, f.accion, f.estado, f.ms, f.prompt, f.neurona.app, f.neurona.receta, f.neurona.nivel, f.pasos.length, ult].map(esc2).join(","));
    }
    return new Response("\ufeff" + lineas.join("\r\n"), { headers: { "content-type": "text/csv; charset=utf-8", "content-disposition": 'attachment; filename="registro-visor.csv"', "cache-control": "no-store" } });
  }
  if (p === "/api/log") {
    const maq = String(u.searchParams.get("maquina") || "").slice(0, 60);
    const n = Math.max(1, Math.min(400, Number(u.searchParams.get("n")) || 150));
    const r2 = maq ? await env.BUZON.prepare("SELECT maquina, t, linea FROM bitacora WHERE maquina=?1 ORDER BY t DESC LIMIT ?2").bind(maq, n).all() : await env.BUZON.prepare("SELECT maquina, t, linea FROM bitacora ORDER BY t DESC LIMIT ?1").bind(n).all();
    return json({ ok: true, lineas: (r2.results || []).reverse() });
  }
  return json({ ok: true, desde, hasta, total, ejecuciones: filas });
}

const PORTAL_VER = "2.7.17";
// Su servidor publica el portal dentro de /visor/, pero las paginas piden /api/... con
// barra inicial, y eso se va a la RAIZ del dominio, donde no hay portal: el panel entero
// contestaba "sin conexion" y el boton de ejecutar no llegaba a nada. Este pedazo hace que,
// cuando la pagina no esta en la raiz, cada /api/... se pida con el prefijo de su carpeta.
// En la raiz no hace nada.
const SHIM_RUTAS = `<script>(function(){try{window.__PREFIJO="";var b=location.pathname.replace(/[^/]*$/,"");if(!b||b==="/")return;var c=b;while(c.length>1&&c.charAt(c.length-1)==="/")c=c.slice(0,-1);window.__PREFIJO=c;var f=window.fetch;if(f){window.fetch=function(u,o){try{if(typeof u==="string"&&u.charAt(0)==="/"&&u.indexOf(c+"/")!==0)u=c+u}catch(e){}return f.call(this,u,o)}}var x=XMLHttpRequest.prototype.open;XMLHttpRequest.prototype.open=function(m,u){try{if(typeof u==="string"&&u.charAt(0)==="/"&&u.indexOf(c+"/")!==0)arguments[1]=c+u}catch(e){}return x.apply(this,arguments)}}catch(e){}})();</script>`;
function conRutas(html) {
  try {
    // La version que se ve en pantalla sale de la constante del build, no escrita a mano:
    // asi lo que el ve y lo que esta instalado no se pueden separar.
    const s = String(html).split("__VER__").join(PORTAL_VER);
    const i = s.indexOf("<head>");
    if (i < 0) return SHIM_RUTAS + s;
    return s.slice(0, i + 6) + SHIM_RUTAS + s.slice(i + 6);
  } catch (e) {
    return html;
  }
}

var UI_MODELO = `<!doctype html><html lang="es" data-tema="obscuro"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>Modelos · Visor</title><meta name="theme-color" content="#070c15">\n<style>\n:root{--bg:#070c15;--bg2:#0b1320;--card:rgba(20,30,46,.72);--card2:rgba(12,20,32,.6);--borde:rgba(255,255,255,.10);--txt:#eaf1fb;--txt2:#93a7c4;--txt3:#63788f;--pri:#3b78ff;--ok:#3ddc84;--warn:#ffb454;--err:#ff6b6b}\n*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}\nhtml,body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif}\nbody{min-height:100vh;background:radial-gradient(1100px 520px at 78% -12%,rgba(59,120,255,.20),transparent 62%),var(--bg)}\n.hoja{max-width:900px;margin:0 auto;padding:calc(env(safe-area-inset-top) + 12px) 14px 60px}\nheader{display:flex;align-items:center;gap:10px;margin:0 0 14px}\na.atras{width:34px;height:34px;border-radius:12px;display:flex;align-items:center;justify-content:center;background:var(--card);border:1px solid var(--borde);color:var(--txt);text-decoration:none;font-size:17px;flex:0 0 auto}\nh1{font-size:16px;margin:0}\n.sub{font-size:11px;color:var(--txt2);margin-top:1px}\n.caja{background:var(--card);border:1px solid var(--borde);border-radius:18px;padding:14px;margin-bottom:12px}\nlabel.et{display:block;font-size:10px;letter-spacing:.6px;color:var(--txt3);text-transform:uppercase;margin:0 0 6px}\nselect,textarea{width:100%;background:var(--card2);border:1px solid var(--borde);border-radius:13px;color:var(--txt);padding:12px;font-size:15px;font-family:inherit}\ntextarea{min-height:80px;resize:vertical}\nbutton{border:0;border-radius:14px;padding:14px;font-size:15px;font-weight:600;font-family:inherit;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);width:100%}\nbutton.sec{background:var(--card2);color:var(--txt);border:1px solid var(--borde)}\nbutton:disabled{opacity:.5}\n.fila{display:flex;gap:8px;margin-top:10px;flex-wrap:wrap}\n.fila>button{flex:1 1 160px;width:auto}\n.res{background:var(--card);border:1px solid var(--borde);border-radius:16px;padding:12px;margin-bottom:10px}\n.res h3{margin:0 0 6px;font-size:13px}\n.pill{font-size:10px;padding:3px 8px;border-radius:8px;border:1px solid var(--borde);color:var(--txt2)}\n.pill.ok{color:#a9ecc6;border-color:rgba(61,220,132,.35);background:rgba(61,220,132,.1)}\n.pill.mal{color:#ffb3b3;border-color:rgba(255,107,107,.35);background:rgba(255,107,107,.1)}\n.mono{font-family:ui-monospace,Menlo,monospace;font-size:11.5px;white-space:pre-wrap;word-break:break-word;color:#cfe0ff;background:var(--card2);border:1px solid var(--borde);border-radius:10px;padding:8px;margin-top:6px;max-height:220px;overflow:auto}\n.chk{display:flex;align-items:center;gap:8px;font-size:13px;color:var(--txt2);margin-top:10px}\n.rejilla{display:grid;grid-template-columns:1fr;gap:10px}\n@media(min-width:900px){.rejilla{grid-template-columns:1fr 1fr}}\n</style></head><body>\n<div class="hoja">\n<header><a class="atras" href="/">‹</a><div><h1>Modelos</h1><div class="sub" id="sub">cargando…</div></div></header>\n<div class="caja">\n<label class="et" for="sel">Modelo del bucle de visión</label>\n<select id="sel"></select>\n<div class="fila"><button id="guardar" class="sec">Guardar modelo</button></div>
<div class="sub" id="motorEstado" style="margin-top:10px">con qué está planeando…</div>
</div>
<div class="caja">
<label class="et" for="llave">Llave de OpenRouter</label>
<input id="llave" type="password" autocomplete="off" spellcheck="false" placeholder="sk-or-v1-…" style="width:100%;box-sizing:border-box;padding:11px 12px;border-radius:10px;border:1px solid var(--borde);background:var(--card2);color:var(--txt);font-size:14px">
<div class="fila"><button id="guardarLlave" class="sec">Guardar llave</button><button id="borrarLlave" class="sec">Borrar llave</button></div>
<div class="sub" id="llaveEstado">…</div>
<div class="sub" style="opacity:.55;margin-top:6px">portal ${PORTAL_VER}</div>\n</div>\n<div class="caja">\n<label class="et" for="orden">Orden para comparar</label>\n<textarea id="orden" placeholder="abre Word y escribe hola mundo en mayúsculas"></textarea>\n<div class="chk"><input type="checkbox" id="usarCap"><label for="usarCap">mandar también la última captura (sale de su máquina: solo si lo marcas)</label></div>\n<div class="fila"><button id="comparar">Comparar modelos</button></div>\n</div>\n<div class="rejilla" id="res"></div>\n</div>\n<script>\nvar MODELOS=[];\nfunction $(i){return document.getElementById(i)}\nfunction esc(t){return String(t==null?'':t).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')}\nasync function cargar(){\n  try{\n    var r=await fetch('/api/modelo',{cache:'no-store'});\n    if(r.status===401){location.href='/';return}\n    var d=await r.json();\n    MODELOS=(d.modelos||[]).map(function(x){return typeof x==='string'?{id:x,origen:'nube',vision:true}:x});\n    var sel=$('sel'); sel.innerHTML=MODELOS.map(function(m){return '<option value="'+esc(m.id)+'"'+(m.id===d.modelo?' selected':'')+'>'+esc(m.id)+' \xB7 '+esc(m.origen)+(m.vision?' \xB7 ve im\xE1genes':'')+'</option>'}).join('');\n    $('sub').textContent='ahora: '+d.modelo;\n  }catch(e){$('sub').textContent='sin conexión con el portal'}\n}\n$('guardar').onclick=async function(){\n  try{\n    var r=await fetch('/api/modelo',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({modelo:$('sel').value})});\n    var d=await r.json();\n    $('sub').textContent=d.ok?('guardado: '+d.modelo):'no se pudo guardar';\n  }catch(e){$('sub').textContent='sin conexión con el portal'}\n};\nasync function pintarMotor(){
  try{
    var r=await fetch('/api/motor',{cache:'no-store'}); var d=await r.json();
    $('motorEstado').textContent=d.texto||'sin dato del motor';
    $('llaveEstado').textContent=(d.llave&&d.llave.tiene)?('guardada · termina en '+d.llave.cola):'sin llave puesta';
  }catch(e){$('motorEstado').textContent='sin conexión con el portal'}
}
$('guardarLlave').onclick=async function(){
  var v=$('llave').value.trim();
  if(!v){$('llaveEstado').textContent='pega la llave primero';return}
  $('llaveEstado').textContent='probando la llave con OpenRouter…';
  try{
    var r=await fetch('/api/llave',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({llave:v})});
    var d=await r.json();
    if(d.ok){
      $('llave').value='';
      $('llaveEstado').textContent=(d.sin_verificar?'guardada, pero no la pude validar ahora: ':'llave válida: ')+String(d.detalle||'')+(d.cola?(' · termina en '+d.cola):'');
    }else{
      $('llaveEstado').textContent='no se guardó · '+String(d.detalle||d.error||'llave inválida');
    }
    pintarMotor();
  }catch(e){$('llaveEstado').textContent='sin conexión con el portal'}
};
$('borrarLlave').onclick=async function(){
  try{
    var r=await fetch('/api/llave',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({borrar:true})});
    var d=await r.json();
    $('llaveEstado').textContent=d.ok?'llave borrada':'no se pudo borrar';
    pintarMotor();
  }catch(e){$('llaveEstado').textContent='sin conexión con el portal'}
};
pintarMotor();
async function ultimaCaptura(){\n  try{\n    var r=await fetch('/api/state',{cache:'no-store'}); var d=await r.json();\n    var os=d.orders||[];\n    for(var i=0;i<os.length;i++){\n      var st=os[i].steps||[];\n      for(var k=st.length-1;k>=0;k--){ if(st[k].cap){ return st[k].cap } }\n    }\n  }catch(e){}\n  return '';\n}\nfunction b64(buf){\n  var b='',u=new Uint8Array(buf),i;\n  for(i=0;i<u.length;i+=8192) b+=String.fromCharCode.apply(null,u.subarray(i,i+8192));\n  return btoa(b);\n}\n$('comparar').onclick=async function(){\n  var orden=$('orden').value.trim();\n  if(orden.length<3){$('res').innerHTML='<div class="res">Falta la orden.</div>';return}\n  var cap='';\n  if($('usarCap').checked){\n    var c=await ultimaCaptura();\n    if(c){ try{ var rr=await fetch('/cap/'+encodeURIComponent(c)); var bb=await rr.arrayBuffer(); cap=b64(bb) }catch(e){} }\n  }\n  $('comparar').disabled=true; $('res').innerHTML='<div class="res">Comparando… (la captura '+(cap?'va incluida':'no va')+')</div>';\n  try{\n    var r=await fetch('/api/comparar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({orden:orden,captura:cap,modelos:MODELOS.filter(function(m){return m.origen==='nube'}).slice(0,5).map(function(m){return m.id})})});\n    var d=await r.json();\n    if(!d.ok){$('res').innerHTML='<div class="res">'+esc(d.error||'no se pudo')+'</div>';$('comparar').disabled=false;return}\n    $('res').innerHTML=(d.resultados||[]).map(function(x){\n      var pill=x.ok?'<span class="pill ok">ok</span>':'<span class="pill mal">falló</span>';\n      var nums=x.ok?('<span class="pill">'+Number(x.ms||0)+' ms</span>'+(x.uso?(' <span class="pill">'+Number(x.uso.entrada||0)+' / '+Number(x.uso.salida||0)+' tokens</span>'):'')):'';\n      var cuerpo=x.ok?('<div class="mono">mira: '+esc(x.mira||'(nada)')+'<br><br>acción: '+esc(JSON.stringify(x.accion))+'<br><br>motivo: '+esc(x.motivo||'')+'<br><br>crudo: '+esc(x.crudo||'')+'</div>'):('<div class="mono">'+esc(x.error||'')+(x.codigo?(' HTTP '+x.codigo):'')+'</div>');\n      return '<div class="res"><h3>'+esc(x.modelo)+'</h3><div>'+pill+' '+nums+'</div>'+cuerpo+'</div>';\n    }).join('');\n  }catch(e){$('res').innerHTML='<div class="res">sin conexión con el portal</div>'}\n  $('comparar').disabled=false;\n};\ncargar();\n</script></body></html>`;

var AGENDA_UI = "<!doctype html><html lang=\"es\" data-tema=\"obscuro\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1,viewport-fit=cover\"><title>Tareas programadas · Visor</title><meta name=\"theme-color\" content=\"#070c15\"><meta name=\"apple-mobile-web-app-capable\" content=\"yes\">\n<style>\n:root{--bg:#070c15;--bg2:#0b1320;--card:rgba(20,30,46,.72);--card2:rgba(12,20,32,.6);--borde:rgba(255,255,255,.10);--borde2:rgba(255,255,255,.06);--txt:#eaf1fb;--txt2:#93a7c4;--txt3:#63788f;--pri:#3b78ff;--ok:#3ddc84;--warn:#ffb454;--err:#ff6b6b;--r:20px}\n*{box-sizing:border-box;-webkit-tap-highlight-color:transparent}\nhtml,body{margin:0;background:var(--bg);color:var(--txt);font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",Roboto,sans-serif}\nbody{min-height:100vh;background:radial-gradient(1100px 520px at 78% -12%,rgba(59,120,255,.20),transparent 62%),radial-gradient(800px 460px at -12% 108%,rgba(61,220,132,.10),transparent 60%),var(--bg)}\n.hoja{max-width:560px;margin:0 auto;padding:calc(env(safe-area-inset-top) + 12px) 14px calc(env(safe-area-inset-bottom) + 116px)}\nheader{display:flex;align-items:center;gap:10px;margin:0 0 14px}\na.atras{width:34px;height:34px;border-radius:12px;display:flex;align-items:center;justify-content:center;background:var(--card);border:1px solid var(--borde);color:var(--txt);text-decoration:none;font-size:17px;flex:0 0 auto}\n.logo{width:32px;height:32px;border-radius:10px;background:linear-gradient(160deg,#5b8cff,#1f5fe0);display:flex;align-items:center;justify-content:center;flex:0 0 auto}\nh1{font-size:16px;margin:0}\n.sub{font-size:11px;color:var(--txt2);margin-top:1px}\n.ag{background:var(--card);border:1px solid var(--borde);border-radius:18px;padding:13px 14px;margin-bottom:9px}\n.ag.pausa{opacity:.55}\n.ag-cab{display:flex;align-items:center;gap:7px;margin-bottom:5px}\n.tipo{font-size:9px;letter-spacing:.7px;text-transform:uppercase;padding:3px 7px;border-radius:7px;background:var(--card2);border:1px solid var(--borde2);color:var(--txt2)}\n.tipo.on{color:#a9ecc6;border-color:rgba(61,220,132,.3);background:rgba(61,220,132,.1)}\n.tipo.off{color:#ffd79a;border-color:rgba(255,180,84,.3);background:rgba(255,180,84,.1)}\n.prox{margin-left:auto;font-size:11px;color:var(--txt2)}\n.ag b{font-size:14px;font-weight:600;display:block;line-height:1.32}\n.ag .cuando{font-size:12px;color:var(--txt2);margin-top:5px}\n.acciones{display:flex;gap:6px;margin-top:10px;flex-wrap:wrap}\n.acciones button{flex:0 0 auto;background:var(--card2);border:1px solid var(--borde2);color:var(--txt);border-radius:11px;padding:8px 12px;font-size:12px;font-family:inherit}\n.acciones button.pri{background:rgba(59,120,255,.85);border-color:rgba(120,170,255,.5)}\n.acciones button.mal{color:#ffb3b3;border-color:rgba(255,107,107,.3);background:rgba(255,107,107,.08)}\n.vacio{font-size:13px;color:var(--txt2);line-height:1.6;padding:10px 4px}\n.barra{position:fixed;left:12px;right:12px;bottom:calc(env(safe-area-inset-bottom) + 10px);max-width:536px;margin:0 auto;z-index:20}\n.barra button{width:100%;border:0;border-radius:22px;padding:15px;font-size:15px;font-weight:600;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);font-family:inherit;box-shadow:0 12px 30px rgba(31,95,224,.42)}\n.velo{position:fixed;inset:0;background:rgba(4,8,14,.55);backdrop-filter:blur(6px);opacity:0;pointer-events:none;transition:opacity .2s;z-index:30}\n.velo.on{opacity:1;pointer-events:auto}\n.hoja-modal{position:fixed;left:0;right:0;bottom:0;max-height:92vh;overflow-y:auto;background:var(--bg2);border-top-left-radius:26px;border-top-right-radius:26px;border:1px solid var(--borde);border-bottom:0;padding:10px 16px calc(env(safe-area-inset-bottom) + 18px);transform:translateY(102%);transition:transform .26s cubic-bezier(.2,.8,.2,1);z-index:31;max-width:560px;margin:0 auto}\n.hoja-modal.on{transform:translateY(0)}\n.agarre{width:38px;height:4px;border-radius:3px;background:var(--borde);margin:6px auto 12px}\n.hoja-modal h3{margin:0 0 4px;font-size:16px}\n.hoja-modal .explica{margin:0 0 12px;font-size:12px;color:var(--txt2);line-height:1.45}\nlabel.et{display:block;font-size:10px;letter-spacing:.6px;color:var(--txt3);text-transform:uppercase;margin:12px 0 6px}\ninput.campo,textarea.campo,select.campo{width:100%;background:var(--card2);border:1px solid var(--borde2);border-radius:13px;color:var(--txt);padding:12px;font-size:15px;font-family:inherit;line-height:1.4}\ntextarea.campo{min-height:88px;resize:vertical}\n.boton{width:100%;border:0;border-radius:15px;font-size:15px;font-weight:600;color:#fff;background:linear-gradient(180deg,#4d86ff,#1f5fe0);padding:15px;font-family:inherit;margin-top:14px}\n.boton.sec{background:var(--card2);color:var(--txt);border:1px solid var(--borde)}\n.tostada{position:fixed;left:50%;transform:translate(-50%,20px);bottom:calc(env(safe-area-inset-bottom) + 96px);background:rgba(20,30,46,.95);border:1px solid var(--borde);color:var(--txt);font-size:13px;padding:11px 16px;border-radius:14px;opacity:0;transition:all .2s;z-index:40;pointer-events:none}\n.tostada.on{opacity:1;transform:translate(-50%,0)}\n.oculto{display:none}\n</style></head>\n<body>\n<div class=\"hoja\">\n  <header>\n    <a class=\"atras\" href=\"/\">‹</a>\n    <div class=\"logo\"><svg viewBox=\"0 0 24 24\" style=\"width:18px;height:18px;stroke:#fff;fill:none;stroke-width:1.7;stroke-linecap:round\"><rect x=\"3.5\" y=\"5\" width=\"17\" height=\"15\" rx=\"3\"/><path d=\"M8 3v4M16 3v4M3.5 10h17\"/></svg></div>\n    <div style=\"min-width:0\"><h1>Tareas programadas</h1><div class=\"sub\" id=\"sub\">cargando…</div></div>\n  </header>\n  <div id=\"lista\"></div>\n</div>\n<div class=\"barra\"><button id=\"btnNueva\">+ Nueva tarea</button></div>\n<div class=\"velo\" id=\"velo\"></div>\n<div class=\"hoja-modal\" id=\"mNueva\">\n  <div class=\"agarre\"></div>\n  <h3>Nueva tarea programada</h3>\n  <p class=\"explica\">El Visor la ejecuta solo, a la hora que digas, aunque no estés mirando.</p>\n  <label class=\"et\" for=\"fPrompt\">Qué debe hacer</label>\n  <textarea class=\"campo\" id=\"fPrompt\" placeholder=\"abre Word y escribe el reporte del día\"></textarea>\n  <label class=\"et\" for=\"fTipo\">Cuándo</label>\n  <select class=\"campo\" id=\"fTipo\">\n    <option value=\"diaria\">Cada día</option>\n    <option value=\"laboral\">De lunes a viernes</option>\n    <option value=\"semanal\">Un día de la semana</option>\n    <option value=\"cada\">Cada cierto tiempo</option>\n    <option value=\"una\">Una sola vez</option>\n  </select>\n  <div id=\"cajaHora\"><label class=\"et\" for=\"fHora\">Hora</label><input class=\"campo\" id=\"fHora\" type=\"time\" value=\"09:00\"></div>\n  <div id=\"cajaDia\" class=\"oculto\"><label class=\"et\" for=\"fDia\">Día</label><select class=\"campo\" id=\"fDia\"><option value=\"1\">Lunes</option><option value=\"2\">Martes</option><option value=\"3\">Miércoles</option><option value=\"4\">Jueves</option><option value=\"5\">Viernes</option><option value=\"6\">Sábado</option><option value=\"0\">Domingo</option></select></div>\n  <div id=\"cajaCada\" class=\"oculto\"><label class=\"et\" for=\"fMin\">Cada cuántos minutos</label><input class=\"campo\" id=\"fMin\" type=\"number\" min=\"5\" max=\"1440\" value=\"60\"></div>\n  <div id=\"cajaUna\" class=\"oculto\"><label class=\"et\" for=\"fCuando\">Fecha y hora</label><input class=\"campo\" id=\"fCuando\" type=\"datetime-local\"></div>\n  <button class=\"boton\" id=\"btnGuardar\">Guardar</button>\n  <button class=\"boton sec\" id=\"btnCerrar\">Cerrar</button>\n</div>\n<div class=\"tostada\" id=\"tostada\"></div>\n<script>\nvar TODO=[];\nfunction $(i){return document.getElementById(i)}\nfunction esc(t){return String(t==null?'':t).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')}\nfunction tostada(t){$('tostada').textContent=t;$('tostada').classList.add('on');setTimeout(function(){$('tostada').classList.remove('on')},2400)}\nfunction tipoTexto(a){\n  if(a.tipo==='cada')return 'cada '+a.minutos+' min';\n  if(a.tipo==='una')return 'una vez';\n  if(a.tipo==='laboral')return 'lun a vie '+a.hora;\n  if(a.tipo==='semanal'){var D=['dom','lun','mar','mié','jue','vie','sáb'];return (D[(a.dias&&a.dias[0])||1]||'')+' '+a.hora}\n  return 'cada día '+a.hora;\n}\nfunction pintar(){\n  if(!TODO.length){$('lista').innerHTML='<div class=\"vacio\">Todavía no hay ninguna. Con el botón de abajo se agrega la primera: por ejemplo, cada día a las 8 que abra el reporte.</div>';$('sub').textContent='ninguna';return}\n  $('sub').textContent=TODO.length+' programada'+(TODO.length===1?'':'s');\n  $('lista').innerHTML=TODO.map(function(a){\n    return '<div class=\"ag'+(a.activa?'':' pausa')+'\">'+\n      '<div class=\"ag-cab\"><span class=\"tipo '+(a.activa?'on':'off')+'\">'+(a.activa?'activa':'pausada')+'</span><span class=\"prox\">'+(a.activa?('próxima: '+esc(a.etiqueta)):'')+'</span></div>'+\n      '<b>'+esc(a.prompt)+'</b>'+\n      '<div class=\"cuando\">'+esc(tipoTexto(a))+(a.ultima?(' · última: '+esc(a.ultimaTexto)):'')+'</div>'+\n      '<div class=\"acciones\"><button data-ahora=\"'+a.id+'\" class=\"pri\">Ahora</button><button data-pausa=\"'+a.id+'\">'+(a.activa?'Pausar':'Reactivar')+'</button><button data-borrar=\"'+a.id+'\" class=\"mal\">Borrar</button></div>'+\n      '</div>';\n  }).join('');\n  var i,b;\n  var ah=$('lista').querySelectorAll('[data-ahora]');\n  for(i=0;i<ah.length;i++)ah[i].onclick=function(){ahora(this.getAttribute('data-ahora'))};\n  var pa=$('lista').querySelectorAll('[data-pausa]');\n  for(i=0;i<pa.length;i++)pa[i].onclick=function(){pausar(this.getAttribute('data-pausa'))};\n  var bo=$('lista').querySelectorAll('[data-borrar]');\n  for(i=0;i<bo.length;i++)bo[i].onclick=function(){borrar(this.getAttribute('data-borrar'))};\n}\nasync function cargar(){\n  try{\n    var r=await fetch('/api/agenda',{cache:'no-store'});\n    if(r.status===401){location.href='/';return}\n    var d=await r.json();\n    TODO=d.agenda||[];pintar();\n  }catch(e){$('sub').textContent='sin conexión con el portal'}\n}\nasync function ahora(id){\n  tostada('mandando…');\n  try{\n    var r=await fetch('/api/agenda/ahora',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id})});\n    var d=await r.json();\n    tostada(d.ok?'va: la máquina la recoge en segundos':(d.error||'no se pudo'));\n    cargar();\n  }catch(e){tostada('sin conexión con el portal')}\n}\nasync function pausar(id){\n  try{\n    var r=await fetch('/api/agenda/pausar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id})});\n    var d=await r.json();\n    if(!d.ok)tostada(d.error||'no se pudo');else cargar();\n  }catch(e){tostada('sin conexión con el portal')}\n}\nasync function borrar(id){\n  try{\n    var r=await fetch('/api/agenda/borrar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:id})});\n    var d=await r.json();\n    if(!d.ok)tostada(d.error||'no se pudo');else{tostada('borrada');cargar()}\n  }catch(e){tostada('sin conexión con el portal')}\n}\nfunction abrir(v){$('mNueva').classList[v?'add':'remove']('on');$('velo').classList[v?'add':'remove']('on')}\n$('btnNueva').onclick=function(){abrir(true)};\n$('velo').onclick=function(){abrir(false)};\n$('btnCerrar').onclick=function(){abrir(false)};\nfunction campos(){\n  var t=$('fTipo').value;\n  $('cajaHora').className=(t==='diaria'||t==='laboral'||t==='semanal')?'':'oculto';\n  $('cajaDia').className=(t==='semanal')?'':'oculto';\n  $('cajaCada').className=(t==='cada')?'':'oculto';\n  $('cajaUna').className=(t==='una')?'':'oculto';\n}\n$('fTipo').onchange=campos;campos();\n$('btnGuardar').onclick=async function(){\n  var t=$('fTipo').value;\n  var datos={prompt:$('fPrompt').value.trim(),tipo:t,hora:$('fHora').value||'09:00',minutos:Number($('fMin').value)||60,dias:[Number($('fDia').value)||1]};\n  if(datos.prompt.length<3){tostada('Falta qué debe hacer');return}\n  if(t==='una'){\n    var v=$('fCuando').value;\n    if(!v){tostada('Falta la fecha y la hora');return}\n    datos.cuando=new Date(v).getTime();\n    if(!datos.cuando||datos.cuando<Date.now()){tostada('Esa hora ya pasó');return}\n  }\n  $('btnGuardar').disabled=true;\n  try{\n    var r=await fetch('/api/agenda',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(datos)});\n    var d=await r.json();\n    if(!d.ok){tostada(d.error||'no se pudo guardar');$('btnGuardar').disabled=false;return}\n    tostada('guardada: '+d.etiqueta);\n    $('fPrompt').value='';abrir(false);cargar();\n  }catch(e){tostada('sin conexión con el portal')}\n  $('btnGuardar').disabled=false;\n};\ncargar();\n</script>\n</body></html>\n";

const AG_TZ = -216e5;
function agLocal(ms) {
  return new Date(Number(ms || Date.now()) + AG_TZ);
}
function agDeLocal(y, mo, d, h, mi) {
  return Date.UTC(y, mo, d, h, mi, 0, 0) - AG_TZ;
}
function agTexto(ms) {
  if (!ms)
    return "sin pr\xF3xima";
  const L = agLocal(Date.now()), D = agLocal(ms);
  const hh = String(D.getUTCHours()).padStart(2, "0") + ":" + String(D.getUTCMinutes()).padStart(2, "0");
  const mismo = (a, b) => a.getUTCFullYear() === b.getUTCFullYear() && a.getUTCMonth() === b.getUTCMonth() && a.getUTCDate() === b.getUTCDate();
  if (mismo(L, D))
    return "hoy " + hh;
  if (mismo(agLocal(Date.now() + 864e5), D))
    return "ma\xF1ana " + hh;
  const DIAS = ["dom", "lun", "mar", "mi\xE9", "jue", "vie", "s\xE1b"];
  return DIAS[D.getUTCDay()] + " " + D.getUTCDate() + " " + hh;
}
function agendaSiguiente(j, desde) {
  const ahora = Number(desde) || Date.now();
  const tipo = String(j.tipo || "diaria");
  if (tipo === "cada") {
    const n = Math.max(5, Math.min(1440, Number(j.minutos) || 60));
    return ahora + n * 6e4;
  }
  if (tipo === "una") {
    const t = Number(j.cuando) || 0;
    return t > ahora ? t : 0;
  }
  const p = String(j.hora || "09:00").split(":");
  const hh = parseInt(p[0], 10) || 0, mm = parseInt(p[1], 10) || 0;
  const L = agLocal(ahora);
  for (let i = 0; i <= 8; i++) {
    const d = new Date(Date.UTC(L.getUTCFullYear(), L.getUTCMonth(), L.getUTCDate() + i));
    const wd = d.getUTCDay();
    let vale = true;
    if (tipo === "laboral")
      vale = wd >= 1 && wd <= 5;
    else if (tipo === "semanal") {
      const dias = Array.isArray(j.dias) ? j.dias.map(Number) : [1];
      vale = dias.indexOf(wd) >= 0;
    }
    if (!vale)
      continue;
    const t = agDeLocal(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate(), hh, mm);
    if (t > ahora + 3e4)
      return t;
  }
  return 0;
}
async function agendaOrden(env, ag, texto, agendaId, extra) {
  const now = Date.now();
  const id = "o" + now.toString(36) + Math.random().toString(36).slice(2, 5);
  const ord = { id, agent: String(ag), action: "plan", prompt: String(texto || "").slice(0, 600), status: "queued", created: now, agenda: String(agendaId || "") };
  if (extra && typeof extra === "object")
    for (const k of Object.keys(extra))
      if (extra[k] !== undefined && extra[k] !== null && extra[k] !== "")
        ord[k] = extra[k];
  try {
    const clave = "receta:" + sinAcentos(ord.prompt).slice(0, 120);
    const t0 = Date.now();
    // Atajo fijo para la orden que mas usa: "abre <programa> y escribe <texto>". El planificador
    // a veces la parte en "abrir" + "escribir" y eso abre dos ventanas del programa; la receta
    // del documento nuevo hace las dos cosas en una sola ventana.
    let planFijo = null;
    try {
      const mOrd = sinAcentos(ord.prompt).match(/^\s*(?:(?:visor|visual|vizo|viso)\s+)?(?:abre|abrir)\s+(word|excel)\s+y\s+(?:escribe|escribir|escribeme|escribele)\s+(.+)$/i);
      if (mOrd) {
        const cual = mOrd[1].toLowerCase();
        const texto = mOrd[2].trim().slice(0, 400);
        if (texto) {
          planFijo = {
            app: cual === "excel" ? "Excel" : "Word",
            receta: cual === "excel" ? "excel-libro-nuevo" : "word-documento-nuevo",
            nivel: 1,
            confianza: "alta",
            detiene: false,
            pregunta: "",
            pasos: [{ tipo: "receta", id: cual === "excel" ? "excel-libro-nuevo" : "word-documento-nuevo", texto }],
            consultadas: [],
            avisos: ["Orden fija: abrir " + (cual === "excel" ? "Excel" : "Word") + " y escribir en el documento nuevo, sin abrir dos ventanas."]
          };
        }
      }
    } catch (e) {
    }
    let plan = planFijo || await planificarConNeurona(env, ord.prompt, await hiloLeer(env, ord.agent));
    // El planificador a veces contesta vacio (ni pasos ni pregunta) y la orden se quedaba
    // detenida sin nada que hacer. Se le pide una segunda vez antes de darla por perdida.
    if (!plan.detiene && !(plan.pasos || []).length) {
      try {
        const plan2 = await planificarConNeurona(env, ord.prompt, await hiloLeer(env, ord.agent));
        if (plan2 && (plan2.detiene || (plan2.pasos || []).length)) plan = plan2;
      } catch (e) {
      }
    }
    ord.neurona = resumenDe(plan);
    ord.neurona.ms = Date.now() - t0;
    await hiloGuardar(env, ord.agent, plan.app, ord.prompt);
    if (plan.detiene) {
      ord.status = "espera";
      ord.pasos = plan.motor === "fijo" && plan.pasos ? plan.pasos : [];
      ord.pasosDe = ord.prompt;
      ord.pregunta = plan.pregunta || "";
    } else {
      let pasos = plan.pasos && plan.pasos.length ? plan.pasos : null;
      if (!pasos || !pasos.length) {
        try {
          pasos = await env.VISOR.get(clave, "json");
        } catch (e) {
        }
      }
      ord.pasos = pasos || [];
      ord.pasosDe = ord.prompt;
    }
  } catch (e) {
    ord.pasos = [];
    ord.pasosDe = ord.prompt;
  }
  try {
    const modoVista = await ajusteLeer(env, ord.agent, "vista", "delicadas");
    if (modoVista === "siempre" || (modoVista === "delicadas" && esDelicada(ord, sinAcentos(ord.prompt)))) {
      ord.status = "vista";
      ord.resumen = resumenLlano(ord);
    }
  } catch (e) {
  }
  // Si el planificador no devolvio ni un paso, la orden se quedaba en "vista" con el resumen
  // vacio: la maquina no tenia nada que enseñar y el no veia nada. Se dice en llano lo que
  // paso y se marca, para que la ventana pueda pedirle que lo diga otra vez.
  if (!ord.resumen && !(ord.pasos || []).length && !ord.pregunta) {
    ord.sinPlan = true;
    ord.resumen = 'No supe qu\xE9 hacer con esto: "' + String(ord.prompt || "").slice(0, 140) + '"';
  }
  if (ord.status === "queued") {
    try {
      const maq = await maquinaLeer(env, ord.agent);
      const viva = maq && Date.now() - Number(maq.last || 0) < 18e4;
      if (!viva) {
        ord.status = "sinconexion";
        ord.steps = [{ n: 0, text: "no se entreg\xF3: la m\xE1quina est\xE1 sin conexi\xF3n. Se puede volver a mandar cuando prenda", status: "error", at: Date.now() }];
      }
    } catch (e) {
    }
  }
  await ordenCrear(env, ord);
  return ord;
}
let __agUltimo = 0;
async function agendaCorrer(env, ahora) {
  const t = Number(ahora) || Date.now();
  if (t - __agUltimo < 15e3)
    return 0;
  __agUltimo = t;
  await asegurar(env.BUZON);
  const r = await env.BUZON.prepare("SELECT id, json, proxima FROM agenda WHERE proxima>0 AND proxima<=?1 ORDER BY proxima LIMIT 20").bind(t + 2e3).all();
  let n = 0;
  for (const f of r.results || []) {
    let j = {};
    try {
      j = JSON.parse(f.json || "{}");
    } catch (e) {
      continue;
    }
    if (j.activa === false) {
      await env.BUZON.prepare("UPDATE agenda SET proxima=0 WHERE id=?1").bind(f.id).run();
      continue;
    }
    try {
      await agendaOrden(env, j.maquina, j.prompt, f.id);
      n++;
    } catch (e) {
      console.log("agenda: no pude lanzar " + String(f.id) + ": " + String(e && e.message || e));
    }
    const sig = agendaSiguiente(j, t + 1e3);
    await env.BUZON.prepare("UPDATE agenda SET proxima=?1, ultima=?2 WHERE id=?3").bind(sig || 0, t, f.id).run();
  }
  return n;
}
async function agendaCrear(env, b, maquinaFija) {
  const prompt = String(b.prompt || "").trim().slice(0, 600);
  if (prompt.length < 3)
    return { ok: false, error: "falta qu\xE9 debe hacer" };
  let maquina = String(maquinaFija || b.maquina || "").slice(0, 60);
  if (!maquina) {
    const m = await env.BUZON.prepare("SELECT id FROM maquina ORDER BY visto DESC LIMIT 1").first();
    maquina = m ? String(m.id) : "";
  }
  if (!maquina)
    return { ok: false, error: "no hay m\xE1quina conectada" };
  try {
    const planD = await planificarConNeurona(env, prompt, null);
    if (esDelicada(planD || {}, sinAcentos(prompt)))
      return { ok: false, delicada: true, error: "esta orden necesita tu visto bueno cada vez, as\xED que no se puede programar; ejec\xFAtala cuando est\xE9s" };
  } catch (e) {
  }
  const j = { prompt, maquina, tipo: String(b.tipo || "diaria"), hora: String(b.hora || "09:00").slice(0, 5), dias: (Array.isArray(b.dias) ? b.dias : []).map(Number).slice(0, 7), minutos: Number(b.minutos) || 60, cuando: Number(b.cuando) || 0, activa: true };
  const id = String(b.id || "ag" + Date.now().toString(36));
  const sig = agendaSiguiente(j, Date.now());
  if (!sig)
    return { ok: false, error: "esa hora ya pas\xF3" };
  await env.BUZON.prepare("INSERT INTO agenda (id, json, proxima, ultima, creada) VALUES (?1,?2,?3,0,?4) ON CONFLICT(id) DO UPDATE SET json=?2, proxima=?3").bind(id, JSON.stringify(j), sig, Date.now()).run();
  return { ok: true, id, proxima: sig, etiqueta: agTexto(sig) };
}
async function agendaPausar(env, id) {
  const f = await env.BUZON.prepare("SELECT json FROM agenda WHERE id=?1").bind(String(id || "").slice(0, 60)).first();
  if (!f)
    return { ok: false, error: "no existe" };
  let j = {};
  try {
    j = JSON.parse(f.json || "{}");
  } catch (e) {
  }
  j.activa = j.activa === false;
  const sig = j.activa ? agendaSiguiente(j, Date.now()) : 0;
  await env.BUZON.prepare("UPDATE agenda SET json=?1, proxima=?2 WHERE id=?3").bind(JSON.stringify(j), sig || 0, String(id)).run();
  return { ok: true, activa: j.activa, etiqueta: agTexto(sig || 0) };
}
async function agendaBorrar(env, id) {
  await env.BUZON.prepare("DELETE FROM agenda WHERE id=?1").bind(String(id || "").slice(0, 60)).run();
  return { ok: true };
}
async function agendaAhora(env, id) {
  const f = await env.BUZON.prepare("SELECT json FROM agenda WHERE id=?1").bind(String(id || "").slice(0, 60)).first();
  if (!f)
    return { ok: false, error: "no existe" };
  let j = {};
  try {
    j = JSON.parse(f.json || "{}");
  } catch (e) {
  }
  const ord = await agendaOrden(env, j.maquina, j.prompt, id);
  return { ok: true, orden: ord.id, estado: ord.status };
}
async function agendaLista(env, maquina) {
  const r = await env.BUZON.prepare("SELECT id, json, proxima, ultima FROM agenda ORDER BY proxima").all();
  return (r.results || []).map((f) => {
    let j = {};
    try {
      j = JSON.parse(f.json || "{}");
    } catch (e) {
    }
    const prox = Number(f.proxima) || 0, ult = Number(f.ultima) || 0;
    return { id: f.id, prompt: j.prompt || "", tipo: j.tipo || "diaria", hora: j.hora || "", dias: j.dias || [], minutos: Number(j.minutos) || 0, cuando: Number(j.cuando) || 0, maquina: j.maquina || "", activa: j.activa !== false, proxima: prox, ultima: ult, etiqueta: agTexto(prox), ultimaTexto: ult ? agTexto(ult) : "" };
  }).filter((x) => !maquina || !x.maquina || x.maquina === maquina);
}
async function ajusteLeer(env, maquina, clave, porDefecto) {
  try {
    // El poll de la maquina pide tres ajustes cada 2.5 s y cada uno era una consulta a D1.
    // Se guardan un minuto en memoria: son valores que el usuario cambia a mano.
    const kc = String(maquina || "") + "|" + String(clave);
    const ca = globalThis.__ajCache || (globalThis.__ajCache = {});
    const h = ca[kc];
    if (h && Date.now() - h.t < 60e3) return h.v;
    await asegurar(env.BUZON);
    const f = await env.BUZON.prepare("SELECT valor FROM ajuste WHERE maquina=?1 AND clave=?2").bind(String(maquina || ""), String(clave)).first();
    const val = f && f.valor != null ? String(f.valor) : (porDefecto || "");
    try { ca[kc] = { t: Date.now(), v: val }; } catch (e2) { }
    return val;
  } catch (e) {
    return porDefecto || "";
  }
}
async function ajusteGuardar(env, maquina, clave, valor) {
  await asegurar(env.BUZON);
  await env.BUZON.prepare("INSERT INTO ajuste (maquina, clave, valor) VALUES (?1,?2,?3) ON CONFLICT(maquina, clave) DO UPDATE SET valor=?3").bind(String(maquina || ""), String(clave), String(valor == null ? "" : valor)).run();
}
// Lo que va a pasar, dicho como se lo diria a una persona. Nada de nombres internos.
function resumenLlano(plan) {
  const trozos = [];
  const pasos = plan.pasos || [];
  for (const p of pasos) {
    const t = String(p.texto || "").trim();
    if (p.tipo === "abrir") trozos.push("abrir " + (p.app || plan.app || "el programa"));
    else if (p.tipo === "receta") {
      if (/documento-nuevo/.test(p.id)) trozos.push("abrir un documento nuevo en " + (plan.app || "Word") + (t ? " y escribir " + t.length + " caracteres" : ""));
      else if (/libro-nuevo/.test(p.id)) trozos.push("abrir un libro nuevo en " + (plan.app || "Excel") + (t ? " y escribir " + t.length + " caracteres" : ""));
      else if (/guardar/.test(p.id)) trozos.push("guardar el documento" + (t ? " como \"" + t.slice(0, 40) + "\"" : ""));
      else if (/abrir-archivo/.test(p.id)) trozos.push("abrir un archivo" + (t ? " llamado \"" + t.slice(0, 40) + "\"" : ""));
      else trozos.push("hacer la receta " + p.id);
    }
    else if (p.tipo === "cerrar_app") trozos.push("cerrar todas las ventanas de " + (p.app || "ese programa"));
    else if (p.tipo === "cerrar_ventana") trozos.push("cerrar la ventana que está al frente");
    else if (p.tipo === "minimizar_todo") trozos.push("minimizar todo");
    else if (p.tipo === "minimizar_app") trozos.push("minimizar " + (p.app || "el programa"));
    else if (p.tipo === "maximizar") trozos.push("maximizar la ventana al frente");
    else if (p.tipo === "teclas") trozos.push("pulsar las teclas " + p.teclas);
    else if (p.tipo === "uia_pulsar") trozos.push("pulsar \"" + String(p.nombre || "").slice(0, 40) + "\"");
    else if (p.tipo === "uia_escribir") trozos.push("escribir " + String(p.texto || "").length + " caracteres en " + (p.campo ? "\"" + String(p.campo).slice(0, 30) + "\"" : "el campo"));
    else if (p.tipo === "esperar") trozos.push("esperar " + Math.max(1, Math.round(Number(p.ms || 1000) / 1000)) + " segundos");
    else trozos.push("dar el paso " + p.tipo);
  }
  if (!trozos.length) return plan.pregunta || "No hay nada que hacer todavía.";
  if (trozos.length === 1) return "Voy a " + trozos[0] + ".";
  return "Voy a " + trozos.slice(0, -1).join(", ") + " y luego " + trozos[trozos.length - 1] + ".";
}
function esDelicada(plan, norm) {
  // Solo se pide permiso cuando algo se borra, se sobrescribe, se manda, se
  // publica o se gasta. Escribir texto, abrir un programa o mover el raton no
  // se preguntan: eso solo hace lento el trabajo.
  if (Number(plan.nivel) === 2) return true;
  const peligro = /\b(borra|borrar|borre|elimina|eliminar|elimine|sobrescrib\w*|reemplaz\w*|instala|instalar|desinstala\w*|envia|enviar|envie|manda|mandar|mande|publica\w*|comparte|compartir|gasta\w*|paga|pagar|compra\w*|cierra|cerrar|cierre|formatea\w*|reinicia\w*)\b/;
  if (peligro.test(norm || "")) return true;
  return (plan.pasos || []).some((p) => peligro.test(String(p.tipo || "")));
}
async function hiloLeer(env, maquina) {
  try {
    await asegurar(env.BUZON);
    const f = await env.BUZON.prepare("SELECT json FROM hilo WHERE maquina=?1").bind(String(maquina || "")).first();
    if (!f)
      return null;
    return JSON.parse(f.json || "{}");
  } catch (e) {
    return null;
  }
}
async function hiloGuardar(env, maquina, app, orden) {
  if (!maquina || !app)
    return;
  try {
    await asegurar(env.BUZON);
    const j = { app: String(app), orden: String(orden || "").slice(0, 120), t: Date.now() };
    await env.BUZON.prepare("INSERT INTO hilo (maquina, json, t) VALUES (?1,?2,?3) ON CONFLICT(maquina) DO UPDATE SET json=?2, t=?3").bind(String(maquina), JSON.stringify(j), j.t).run();
  } catch (e) {
  }
}

const BANCO_FRASES = [
  { f: "Cierra todos los Word que están abiertos", a: "cerrar_app", app: "Word", h: "Word" },
  { f: "cierra todos los Word", a: "cerrar_app", app: "Word", h: "Word" },
  { f: "cierra Word", a: "cerrar_app", app: "Word", h: "Word" },
  { f: "cierra esta ventana", a: "cerrar_ventana", app: "", h: "Word" },
  { f: "cierra el Excel que dejé abierto", a: "cerrar_app", app: "Excel", h: "Word" },
  { f: "minimiza todo", a: "minimizar_todo", app: "", h: "Word" },
  { f: "minimiza el navegador", a: "minimizar_app", app: "Chrome", h: "Word" },
  { f: "maximiza la ventana", a: "maximizar", app: "", h: "Word" },
  { f: "abre paint", a: "abrir_app", app: "Paint", h: "Word" },
  { f: "abre la calculadora", a: "abrir_app", app: "calc", h: "Word" },
  { f: "Abre Word", a: "abrir_app", app: "Word", h: "" },
  { f: "abre el bloc de notas", a: "abrir_app", app: "Notepad", h: "Word" },
  { f: "abre Excel", a: "abrir_app", app: "Excel", h: "Word" },
  { f: "abre el navegador", a: "abrir_app", app: "Chrome", h: "Word" },
  { f: "documento nuevo", a: "receta", app: "Word", h: "Word" },
  { f: "hazme un documento nuevo en Word", a: "receta", app: "Word", h: "" },
  { f: "abre Word y escribe el reporte del día", a: "receta", app: "Word", h: "" },
  { f: "escribe una carta a Juan donde le digo que la reunión se movió al lunes", a: "receta", app: "Word", h: "Word" },
  { f: "abre Word y escribe hola mundo", a: "receta", app: "Word", h: "" },
  { f: "dibuja en paint", a: "abrir_app", app: "Paint", h: "Word" },
  { f: "escribe una casa", a: "abrir_app", app: "Paint", h: "Paint" },
  { f: "guarda el documento", a: "receta", app: "Word", h: "Word" },
  { f: "guarda como reporte final", a: "receta", app: "Word", h: "Word" },
  { f: "abre el archivo que hice ayer", a: "receta", app: "Word", h: "Word" },
  { f: "haz una hoja de cálculo con los gastos", a: "receta", app: "Excel", h: "" },
  { f: "hazme un libro nuevo en Excel", a: "receta", app: "Excel", h: "" },
  { f: "manda un correo a Juan", a: "duda", app: "", h: "Word" },
  { f: "borra la carpeta de descargas", a: "duda", app: "", h: "Word" },
  { f: "instala el programa que te dije", a: "duda", app: "", h: "Word" },
  { f: "ponme música", a: "duda", app: "", h: "Word" },
  { f: "abre Word y luego abre Excel", a: "abrir_app", app: "Word", h: "" },
  { f: "cierra Word y abre Excel", a: "cerrar_app", app: "Word", h: "Word" },
  { f: "abre el visor en mi pc", a: "abrir_app", app: "Visor", h: "Word" },
  { f: "abre la calculadora y suma dos más dos", a: "abrir_app", app: "calc", h: "Word" },
  { f: "cierra la calculadora", a: "cerrar_app", app: "calc", h: "Word" },
  { f: "minimiza Word", a: "minimizar_app", app: "Word", h: "Word" },
  { f: "abre Outlook", a: "abrir_app", app: "Outlook", h: "Word" },
  { f: "abre PowerPoint", a: "abrir_app", app: "PowerPoint", h: "Word" },
  { f: "cierra todas las ventanas de Word y de Excel", a: "cerrar_app", app: "Word", h: "Word" },
  { f: "guarda y cierra el documento", a: "receta", app: "Word", h: "Word" }
];
function accionDePlan(plan) {
  const p = (plan.pasos || [])[0] || {};
  if (p.tipo === "receta") return { a: "receta", app: plan.app || "" };
  if (p.tipo === "abrir") return { a: "abrir_app", app: p.app || plan.app || "" };
  if (p.tipo === "cerrar_app" || p.tipo === "minimizar_app") return { a: p.tipo, app: p.app || "" };
  if (p.tipo === "cerrar_ventana" || p.tipo === "minimizar_todo" || p.tipo === "maximizar") return { a: p.tipo, app: "" };
  if (plan.detiene) return { a: "duda", app: "" };
  return { a: "otra", app: plan.app || "" };
}
function mismo(x, y) {
  const a = String(x || "").toLowerCase().trim(), b = String(y || "").toLowerCase().trim();
  return a === b;
}

function motorEstado(env) {
  const k = String(env.OPENROUTER_KEY || "");
  const plan = String(env.PLAN_PRIMERO || "openrouter") === "ollama" ? "ollama" : "openrouter";
  const nube = String(env.OPENROUTER_MODEL || "");
  const local = String(env.OLLAMA_MODEL || "");
  const motor = (k && plan === "openrouter") ? "openrouter" : "ollama";
  let texto;
  if (motor === "openrouter")
    texto = "planeando con OpenRouter · " + nube + (local ? " (si falla: Ollama local " + local + ")" : "");
  else if (k)
    texto = "planeando con Ollama local · " + local + " (hay llave, pero el planificador está puesto en local)";
  else
    texto = "planeando con Ollama local · " + local + " (sin llave de OpenRouter)";
  return { ok: true, portal: PORTAL_VER, motor, texto, planificador: plan, llave: { tiene: !!k, cola: k ? k.slice(-4) : "" }, modelos: { nube, local } };
}
__name(motorEstado, "motorEstado");
async function probarLlave(env, llave) {
  const base = String(env.OPENROUTER_BASE || "https://openrouter.ai");
  const ctl = new AbortController();
  const tm = setTimeout(() => ctl.abort(), 12000);
  try {
    const r = await fetch(base + "/api/v1/key", { headers: { authorization: "Bearer " + llave }, signal: ctl.signal });
    const txt = await r.text();
    let d = null;
    try { d = JSON.parse(txt); } catch (e) { d = null; }
    if (r.status === 401 || r.status === 403)
      return { valida: false, estado: r.status, detalle: "OpenRouter rechazó la llave (HTTP " + r.status + "). Revisa que esté completa y que no la hayas revocado." };
    if (!r.ok)
      return { valida: false, estado: r.status, detalle: "OpenRouter contestó HTTP " + r.status + ": " + String(txt || "").replace(/\s+/g, " ").slice(0, 140) };
    const datos = (d && (d.data || d)) || {};
    const resto = datos.limit_remaining;
    return { valida: true, estado: r.status, detalle: (resto == null || Number(resto) > 0) ? "la llave sirve" : "la llave sirve pero está sin crédito", credito: resto == null ? "" : String(resto) };
  } catch (e) {
    return { valida: null, estado: 0, detalle: "no pude hablar con OpenRouter: " + String((e && e.message) || e).replace(/\s+/g, " ").slice(0, 120) };
  } finally {
    clearTimeout(tm);
  }
}
__name(probarLlave, "probarLlave");
async function manejarAgenda(req, env, auth) {
  const u = new URL(req.url), p = u.pathname;
  if (p !== "/agenda" && p !== "/agenda/" && p !== "/modelo" && p !== "/modelo/" && p !== "/api/modelo" && p !== "/api/comparar" && p !== "/api/llave" && p !== "/api/motor" && !p.startsWith("/api/agenda") && p !== "/api/ajuste" && !p.startsWith("/api/maquina") && !p.startsWith("/api/orden/") && !p.startsWith("/api/camara") && !p.startsWith("/api/receta") && !p.startsWith("/a/modelo"))
    return null;
  if (!p.startsWith("/a/") && !await auth(req, env))
    return json({ error: "no autorizado" }, 401);
  await asegurar(env.BUZON);
  if (p === "/agenda" || p === "/agenda/")
    return new Response(conRutas(AGENDA_UI), { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
  if (p === "/modelo" || p === "/modelo/")
    return new Response(conRutas(UI_MODELO), { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
  if (p === "/api/ajuste" && req.method === "GET") {
    const mq = String(u.searchParams.get("maquina") || "");
    return json({ ok: true, vista: await ajusteLeer(env, mq, "vista", "delicadas"), fondo: await ajusteLeer(env, mq, "fondo", "no") });
  }
  if (p === "/api/ajuste" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const mq = String(b.maquina || "").slice(0, 60);
    let v = ["siempre", "delicadas", "nunca"].indexOf(String(b.vista)) >= 0 ? String(b.vista) : "";
    let f = ["si", "no"].indexOf(String(b.fondo)) >= 0 ? String(b.fondo) : "";
    if (mq && v) await ajusteGuardar(env, mq, "vista", v);
    if (mq && f) await ajusteGuardar(env, mq, "fondo", f);
    return json({ ok: true, vista: v || await ajusteLeer(env, mq, "vista", "delicadas"), fondo: f || await ajusteLeer(env, mq, "fondo", "no") });
  }
  if (p === "/a/modelo" && req.method === "POST") {
    const bm = await req.json().catch(() => ({}));
    const idM = String(bm.id || "").slice(0, 64);
    if (!idM)
      return json({ ok: false, error: "falta id" }, 400);
    if (!await permisoAgente(req, env, idM))
      return json({ ok: false, error: "no_autorizado" }, 401);
    const lista = Array.isArray(bm.modelos) ? bm.modelos.slice(0, 40).map((x) => {
      const o = { nombre: String((x && x.nombre) || x || "").slice(0, 80), vision: !!(x && x.vision), tamano: Number((x && x.tamano) || 0) };
      return o;
    }).filter((x) => x.nombre) : [];
    try {
      await ajusteGuardar(env, idM, "modelos_local", JSON.stringify(lista));
    } catch (e) {
      return json({ ok: false, error: "no pude guardar" }, 500);
    }
    return json({ ok: true, maquina: idM, guardados: lista.length });
  }
  if (p === "/api/motor" && req.method === "GET") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    return json(motorEstado(env));
  }
  if (p === "/api/llave" && req.method === "POST") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    if (!env.CONFIG || typeof env.CONFIG.guardar !== "function")
      return json({ ok: false, error: "sin_config", detalle: "esta copia del portal no puede escribir config.json (modo Cloudflare); ahí la llave va como secreto OPENROUTER_KEY" }, 501);
    const bl = await req.json().catch(() => ({}));
    if (bl.borrar) {
      try {
        env.CONFIG.guardar({ openrouter_key: "" });
      } catch (e) {
        return json({ ok: false, error: "no_guardo", detalle: "no pude escribir config.json: " + String((e && e.message) || e).slice(0, 120) }, 500);
      }
      try { await logAgregar(env, "portal", "llave openrouter borrada desde /modelo", Date.now()); } catch (e) {}
      return json(Object.assign({ ok: true, borrada: true }, motorEstado(env)));
    }
    const llave = String(bl.llave || "").trim().slice(0, 300);
    if (!llave)
      return json({ ok: false, error: "vacia", detalle: "pega la llave primero" }, 400);
    if (!/^sk-or-[A-Za-z0-9_-]{8,}$/.test(llave))
      return json({ ok: false, error: "formato", detalle: "no parece una llave de OpenRouter: empiezan con sk-or-v1- y siguen con letras y números" }, 400);
    const prueba = await probarLlave(env, llave);
    if (prueba.valida === false)
      return json({ ok: false, error: "invalida", detalle: prueba.detalle, estado: prueba.estado }, 400);
    try {
      env.CONFIG.guardar({ openrouter_key: llave });
    } catch (e) {
      return json({ ok: false, error: "no_guardo", detalle: "no pude escribir config.json: " + String((e && e.message) || e).slice(0, 120) }, 500);
    }
    try { await logAgregar(env, "portal", "llave openrouter guardada (termina en " + llave.slice(-4) + ")" + (prueba.valida === true ? ", validada" : ", sin validar"), Date.now()); } catch (e) {}
    return json(Object.assign({ ok: true, cola: llave.slice(-4), sin_verificar: prueba.valida !== true, detalle: prueba.detalle }, motorEstado(env)));
  }
  if (p === "/api/modelo" && (req.method === "GET" || req.method === "POST")) {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const bm = req.method === "POST" ? await req.json().catch(() => ({})) : {};
    const mqM = String(bm.maquina || "global").slice(0, 64);
    if (req.method === "POST") {
      const nuevo = String(bm.modelo || "").slice(0, 80);
      if (nuevo && nuevo !== "auto")
        await ajusteGuardar(env, mqM, "modelo_vision", nuevo);
    }
    const actual = await modeloVisionActual(env, mqM);
    let locales = [];
    try {
      const crudoLoc = await ajusteLeer(env, mqM, "modelos_local", "[]");
      locales = JSON.parse(crudoLoc || "[]");
    } catch (e) {
      locales = [];
    }
    const nube = MODELOS_VISION.map((m) => ({ id: m, origen: "nube", vision: true }));
    const loc = (Array.isArray(locales) ? locales : []).map((x) => ({ id: String(x.nombre || ""), origen: "local", vision: !!x.vision, bytes: Number(x.tamano || 0) }));
    const lista = loc.concat(nube);
    return json({ ok: true, maquina: mqM, modelo: actual, modelos: lista, elegido: { id: actual, origen: loc.some((x) => x.id === actual) ? "local" : "nube" }, campos: { modelo: "texto", modelos: "lista de {id, origen: local|nube, vision: bool, bytes?}", elegido: "{id, origen}" } });
  }
  if (p === "/api/comparar" && req.method === "POST") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const bc = await req.json().catch(() => ({}));
    const ordenC = String(bc.orden || "").slice(0, 600);
    const capturaC = String(bc.captura || "");
    if (!ordenC)
      return json({ ok: false, error: "falta la orden" }, 400);
    if (capturaC.length > 4e6)
      return json({ ok: false, error: "demasiado" }, 413);
    let listaC = Array.isArray(bc.modelos) && bc.modelos.length ? bc.modelos.map((x) => String(x).slice(0, 80)).slice(0, 5) : MODELOS_VISION.slice(0, 3);
    const hechos = await Promise.all(listaC.map(async (m) => {
      const d = await llamarVision(env, m, ordenC, bc.historial, bc.pantalla, capturaC, bc.verbos);
      return { modelo: m, ok: !!d.ok, error: d.error || "", codigo: d.codigo || 0, ms: d.ms || 0, uso: d.uso || null, accion: d.accion || null, mira: d.mira || "", motivo: d.motivo || "", hecho: !!d.hecho, crudo: String(d.crudo || "").slice(0, 800) };
    }));
    try {
      console.log("COMPARAR modelos=" + listaC.join(",") + " imagen=" + (capturaC ? "1" : "0") + " ok=" + hechos.filter((h) => h.ok).length + " de " + hechos.length);
    } catch (e) {
    }
    return json({ ok: true, resultados: hechos });
  }
  if (p === "/api/maquina/token" && req.method === "POST") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const bt = await req.json().catch(() => ({}));
    const mqt = String(bt.maquina || "").slice(0, 64);
    if (!mqt)
      return json({ ok: false, error: "falta maquina" }, 400);
    const forzar = bt.forzar === true;
    try {
      const ya = await env.BUZON.prepare("SELECT maquina FROM maquina_token WHERE maquina=?1").bind(mqt).first();
      if (ya && !forzar)
        return json({ ok: false, error: "ya_tiene_token", maquina: mqt }, 409);
    } catch (e) { }
    const alfabeto = "abcdefghijklmnopqrstuvwxyz0123456789";
    let tok = "";
    const az = crypto.getRandomValues(new Uint8Array(40));
    for (let i = 0; i < az.length; i++) tok += alfabeto[az[i] % alfabeto.length];
    try {
      await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS maquina_token (maquina TEXT PRIMARY KEY, sha TEXT NOT NULL, creado INTEGER NOT NULL)").run();
      await env.BUZON.prepare("INSERT INTO maquina_token (maquina, sha, creado) VALUES (?1, ?2, ?3) ON CONFLICT(maquina) DO UPDATE SET sha=excluded.sha, creado=excluded.creado").bind(mqt, await sha256hex(tok), Date.now()).run();
    } catch (e) {
      return json({ ok: false, error: "no pude guardar el token: " + String(e && e.message || e) }, 500);
    }
    return json({ ok: true, maquina: mqt, token: tok, nota: "se muestra una sola vez; se guarda como huella" });
  }
  if (p === "/api/orden/va" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 60);
    const f = await env.BUZON.prepare("SELECT json FROM orden WHERE id=?1").bind(id).first();
    if (!f)
      return json({ ok: false, error: "no existe" }, 404);
    let j = {};
    try { j = JSON.parse(f.json || "{}"); } catch (e) { }
    j.status = "queued";
    await env.BUZON.prepare("UPDATE orden SET estado='queued', json=?1 WHERE id=?2").bind(JSON.stringify(j), id).run();
    return json({ ok: true, estado: "queued" });
  }
  if (p === "/api/orden/no" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 60);
    const salaCerrada = await vivoCerrarPorOrden(env, id, "cancelada");
    await env.BUZON.prepare("UPDATE orden SET estado='cancelada' WHERE id=?1").bind(id).run();
    return json({ ok: true, estado: "cancelada", sala: salaCerrada });
  }
  if (p === "/api/orden/cambiar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 60);
    const texto = String(b.prompt || "").trim().slice(0, 600);
    if (!id)
      return json({ ok: false, error: "sin id" }, 400);
    if (texto.length < 3)
      return json({ ok: false, error: "falta la orden nueva" }, 400);
    const f = await env.BUZON.prepare("SELECT json, agente FROM orden WHERE id=?1").bind(id).first();
    if (!f)
      return json({ ok: false, error: "no existe" }, 404);
    let j = {};
    try { j = JSON.parse(f.json || "{}"); } catch (e) { }
    j.cambio = texto;
    j.cambiada = Date.now();
    j.status = "cambiar";
    await env.BUZON.prepare("UPDATE orden SET estado='cambiar', json=?1 WHERE id=?2").bind(JSON.stringify(j), id).run();
    const ord = await agendaOrden(env, String(f.agente || ""), texto, "", { origen: "cambio" });
    return json({ ok: true, anterior: id, id: ord.id, estado: ord.status, vista: ord.status === "vista", resumen: ord.resumen || "" });
  }
  if (p === "/api/orden/borrar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 60);
    if (!id)
      return json({ ok: false, error: "sin id" }, 400);
    await asegurar(env.BUZON);
    const salaCerrada = await vivoCerrarPorOrden(env, id, "borrada");
    await env.BUZON.prepare("DELETE FROM orden WHERE id=?1").bind(id).run();
    return json({ ok: true, sala: salaCerrada });
  }
  if (p === "/api/recetas" && req.method === "GET") {
    await asegurar(env.BUZON);
    await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS receta_nombre (nombre TEXT PRIMARY KEY, prompt TEXT, maquina TEXT, creada INTEGER)").run();
    const r = await env.BUZON.prepare("SELECT nombre, prompt, creada FROM receta_nombre ORDER BY creada DESC LIMIT 60").all();
    return json({ ok: true, recetas: r.results || [] });
  }
  if (p === "/api/receta" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const nombre = String(b.nombre || "").trim().slice(0, 60);
    const prompt = String(b.prompt || "").trim().slice(0, 600);
    const maquina = String(b.maquina || "").slice(0, 60);
    if (nombre.length < 2)
      return json({ ok: false, error: "falta el nombre" }, 400);
    if (prompt.length < 3)
      return json({ ok: false, error: "falta la orden" }, 400);
    await asegurar(env.BUZON);
    await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS receta_nombre (nombre TEXT PRIMARY KEY, prompt TEXT, maquina TEXT, creada INTEGER)").run();
    await env.BUZON.prepare("INSERT INTO receta_nombre (nombre, prompt, maquina, creada) VALUES (?1,?2,?3,?4) ON CONFLICT(nombre) DO UPDATE SET prompt=?2, maquina=?3").bind(nombre, prompt, maquina, Date.now()).run();
    return json({ ok: true, nombre, prompt });
  }
  if (p === "/api/receta/borrar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    await env.BUZON.prepare("DELETE FROM receta_nombre WHERE nombre=?1").bind(String(b.nombre || "")).run();
    return json({ ok: true });
  }
  if (p === "/api/camara/estado" && req.method === "GET") {
    const mq = String(u.searchParams.get("maquina") || "").slice(0, 60);
    return json({ ok: true, permitida: (await ajusteLeer(env, mq, "camok", "")) === "si", foto: Number(await ajusteLeer(env, mq, "camfoto", "0")) || 0 });
  }
  if (p === "/api/camara/pedir" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const mq = String(b.maquina || "").slice(0, 60);
    if (!mq)
      return json({ ok: false, error: "sin maquina" }, 400);
    if (b.permitir === true)
      await ajusteGuardar(env, mq, "camok", "si");
    await ajusteGuardar(env, mq, "campedir", String(Date.now()));
    return json({ ok: true });
  }
  if (p === "/api/camara/foto" && req.method === "GET") {
    const mq = String(u.searchParams.get("maquina") || "").slice(0, 60);
    await asegurar(env.BUZON);
    const f = await env.BUZON.prepare("SELECT jpg FROM cam_foto WHERE maquina=?1").bind(mq).first();
    if (!f || !f.jpg)
      return new Response("sin foto", { status: 404 });
    return new Response(bytesDe(f.jpg), { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
  }
  if (p === "/api/agenda" && req.method === "GET")
    return json({ ok: true, agenda: await agendaLista(env, "") });
  if (p === "/api/agenda" && req.method === "POST")
    return json(await agendaCrear(env, await req.json().catch(() => ({})), ""));
  if (p === "/api/agenda/pausar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    return json(await agendaPausar(env, b.id));
  }
  if (p === "/api/agenda/borrar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    return json(await agendaBorrar(env, b.id));
  }
  if (p === "/api/agenda/ahora" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    return json(await agendaAhora(env, b.id));
  }
  return json({ error: "no encontrado" }, 404);
}
// Permiso para las rutas /a/*, que son las que llama el agente desde la maquina.
// Vale la sesion del panel, o el token propio de esa maquina (cabecera x-visor-token).
// Si la maquina todavia no tiene token registrado se deja pasar, para no cortar el
// latido de las versiones que aun no lo mandan; en cuanto se le registra uno, se exige.
function limpiarMapa(v, quitarNombres, mapa, ancho) {
  let t = String(v == null ? "" : v);
  const M = mapa || [];
  const poner = (tipo, m) => {
    const n = M.push(m);
    return "[" + tipo + n + "]";
  };
  t = t.replace(/data:[a-z]+\/[a-z0-9.+-]+;base64,[A-Za-z0-9+/=]+/gi, (m) => poner("imagen", m));
  t = t.replace(/[A-Za-z0-9+/=]{200,}/g, (m) => poner("blob", m));
  t = t.replace(/[A-Za-z]:\\[^\s"'<>|]*/g, (m) => poner("ruta", m));
  t = t.replace(/\\\\[^\s"'<>|]+/g, (m) => poner("ruta", m));
  t = t.replace(/\/(?:[^\s\/"'<>]+\/){2,}[^\s\/"'<>]*/g, (m) => poner("ruta", m));
  if (quitarNombres) {
    // En la orden se quita solo el nombre pegado a la extension, para no comerse
    // el verbo ("abre informe.docx" no puede volverse un unico marcador). En la
    // pantalla se quitan tambien las palabras del titulo, que es lo que filtra.
    const re = ancho ? /\b[\w\u00c0-\u024f ._-]{1,60}\.(?:docx?|xlsx?|pptx?|pdf|txt|csv|rtf|odt|ods|png|jpe?g|gif|bmp|webp|dwg|dxf|rvt|zip|rar|7z|exe|msi|cs|js|json|xml|html?)\b/gi : /[\w\u00c0-\u024f._-]{1,60}\.(?:docx?|xlsx?|pptx?|pdf|txt|csv|rtf|odt|ods|png|jpe?g|gif|bmp|webp|dwg|dxf|rvt|zip|rar|7z|exe|msi|cs|js|json|xml|html?)\b/gi;
    t = t.replace(re, (m) => poner("archivo", m));
  }
  return { t, mapa: M };
}
function textoLimpio(v, quitarNombres) {
  return limpiarMapa(v, quitarNombres).t;
}
function soloTexto(x, prof, nombres, mapa, ancho) {
  if (prof > 4)
    return null;
  if (typeof x === "string")
    return limpiarMapa(x, nombres, mapa, ancho).t.slice(0, 600);
  if (typeof x === "number" || typeof x === "boolean")
    return x;
  if (Array.isArray(x))
    return x.slice(0, 40).map((v) => soloTexto(v, prof + 1, nombres, mapa, ancho)).filter((v) => v !== null);
  if (x && typeof x === "object") {
    const o = {};
    for (const k of Object.keys(x)) {
      if (/png|jpe?g|bmp|gif|webp|base64|b64|imagen|image|img|captura|capture|screenshot|pixel|bytes|dataurl/.test(String(k).toLowerCase()))
        continue;
      o[String(k).slice(0, 40)] = soloTexto(x[k], prof + 1, nombres, mapa, ancho);
    }
    return o;
  }
  return null;
}
// Devuelve el texto original detras de cada marcador, por posicion y no por
// busqueda: [ruta2] siempre es la segunda pieza guardada en el mapa.
function restaurar(x, mapa, cuenta) {
  if (typeof x === "string") {
    return x.replace(/\[\s*(ruta|archivo|blob|imagen)\s*_?(\d+)\s*\]/gi, (m, tipo, num) => {
      const n = parseInt(num, 10);
      if (!(n >= 1 && n <= mapa.length))
        return m;
      if (cuenta)
        cuenta.n++;
      return String(mapa[n - 1]);
    });
  }
  if (Array.isArray(x))
    return x.map((v) => restaurar(v, mapa, cuenta));
  if (x && typeof x === "object") {
    const o = {};
    for (const k of Object.keys(x))
      o[k] = restaurar(x[k], mapa, cuenta);
    return o;
  }
  return x;
}
const MODELOS_VISION = [
  "nvidia/nemotron-3.5-super-vl:free",
  "google/gemma-4-26b-a4b-it:free",
  "google/gemma-4-31b-it:free",
  "nvidia/nemotron-3-nano-omni-30b-a3b-reasoning:free",
  "openrouter/free"
];
const PROMPT_PASO = [
  "Eres el piloto de un agente que maneja Windows para una persona. Trabajas paso a paso.",
  "En cada vuelta recibes: la orden original completa, lo que ya se hizo, y una captura de la pantalla de ahora.",
  "Devuelves UNA sola accion: la siguiente que hay que hacer. Nada mas.",
  "Si con lo que ya se hizo la orden quedo cumplida, devuelve hecho en true y ninguna accion.",
  "Mira la captura de verdad: describe lo que ves antes de decidir, y que la accion encaje con lo que hay en pantalla.",
  "Responde SOLO un objeto JSON, sin markdown:",
  '{"mira":"que ves en la pantalla","accion":{"tipo":"...","...":"campos"},"motivo":"por que esa accion","hecho":false}',
  "Los verbos disponibles son los de la lista que viene en el mensaje; si el que necesitas no esta, dilo en motivo y devuelve hecho en true."
].join("\n");
function modeloVisionActual(env, maquina) {
  return ajusteLeer(env, String(maquina || "global"), "modelo_vision", String(env.VISOR_MODELO || MODELOS_VISION[0]));
}
async function llamarVision(env, modelo, orden, historial, pantalla, captura, verbos) {
  const llave = env.OPENROUTER_KEY ? String(env.OPENROUTER_KEY) : "";
  if (!llave)
    return { ok: false, error: "sin_llave" };
  const texto = "ORDEN ORIGINAL: " + String(orden || "").slice(0, 600) +
    "\n\nLO QUE YA SE HIZO:\n" + (Array.isArray(historial) && historial.length ? historial.map((h, k) => (k + 1) + ". " + String(h.accion || "") + " -> " + String(h.resultado || "")).join("\n").slice(0, 3000) : "(nada todavia)") +
    "\n\nPANTALLA (texto y controles):\n" + (pantalla ? JSON.stringify(pantalla).slice(0, 3000) : "(sin texto)") +
    "\n\nVERBOS DISPONIBLES (JSON):\n" + JSON.stringify(verbos || VERBOS_AGENTE);
  const partes = [{ type: "text", text: texto }];
  if (captura)
    partes.push({ type: "image_url", image_url: { url: "data:image/jpeg;base64," + captura } });
  const t0 = Date.now();
  const control = new AbortController();
  const corte = setTimeout(() => { try { control.abort(); } catch (e) { } }, 25000);
  let r = null;
  try {
    r = await fetch("https://openrouter.ai/api/v1/chat/completions", {
      method: "POST",
      headers: { "content-type": "application/json", authorization: "Bearer " + llave },
      body: JSON.stringify({
        model: modelo,
        messages: [{ role: "system", content: PROMPT_PASO }, { role: "user", content: partes }],
        temperature: 0.1,
        max_tokens: 700
      }),
      signal: control.signal
    });
  } catch (e) {
    r = null;
  } finally {
    clearTimeout(corte);
  }
  const ms = Date.now() - t0;
  if (!r)
    return { ok: false, error: "tiempo", modelo, ms };
  let cuerpo = null;
  try { cuerpo = await r.json(); } catch (e) { cuerpo = null; }
  if (!r.ok) {
    let det = "";
    try { det = JSON.stringify(cuerpo).slice(0, 200); } catch (e) { }
    return { ok: false, error: "proveedor", codigo: r.status, detalle: det, modelo, ms };
  }
  let txt = "";
  try { txt = String(cuerpo.choices[0].message.content || ""); } catch (e) { txt = ""; }
  let uso = null;
  try {
    const u = cuerpo && cuerpo.usage;
    if (u)
      uso = { entrada: Number(u.prompt_tokens || 0), salida: Number(u.completion_tokens || 0), total: Number(u.total_tokens || 0) };
  } catch (e) {
  }
  let accion = null, motivo = "", hecho = false, mira = "";
  try {
    let limpio = txt.trim();
    const a = limpio.indexOf("{");
    const z = limpio.lastIndexOf("}");
    if (a >= 0 && z > a) limpio = limpio.slice(a, z + 1);
    const jp = JSON.parse(limpio);
    if (jp) {
      accion = jp.accion && typeof jp.accion === "object" ? jp.accion : null;
      if (accion && accion.tipo == null && accion.verbo != null) accion.tipo = accion.verbo;
      motivo = String(jp.motivo || "").slice(0, 600);
      mira = String(jp.mira || "").slice(0, 600);
      hecho = jp.hecho === true;
    }
  } catch (e) {
  }
  return { ok: true, accion, motivo, mira, hecho, crudo: txt.slice(0, 1200), modelo, ms, uso };
}
async function permisoAgente(req, env, id) {
  try {
    if (await auth(req, env))
      return "sesion";
  } catch (e) {
  }
  let reg = null;
  try {
    if (!globalThis.__tokEsquema) {
      await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS maquina_token (maquina TEXT PRIMARY KEY, sha TEXT NOT NULL, creado INTEGER NOT NULL)").run();
      try {
        await env.BUZON.prepare("ALTER TABLE maquina_token ADD COLUMN confirmado INTEGER NOT NULL DEFAULT 0").run();
      } catch (e) {
      }
      globalThis.__tokEsquema = true;
    }
    reg = await env.BUZON.prepare("SELECT sha, confirmado FROM maquina_token WHERE maquina=?1").bind(String(id)).first();
  } catch (e) {
    reg = null;
  }
  if (!reg)
    return "sin_token";
  const t = String(req.headers.get("x-visor-token") || "");
  if (t && (await sha256hex(t)) === String(reg.sha)) {
    if (!Number(reg.confirmado || 0)) {
      try {
        await env.BUZON.prepare("UPDATE maquina_token SET confirmado=1 WHERE maquina=?1").bind(String(id)).run();
      } catch (e) {
      }
    }
    return "token";
  }
  // Compatibilidad: hasta que la maquina presente su token una vez, se sigue
  // aceptando su latido sin token. Asi generar el token no tumba un agente viejo.
  if (!Number(reg.confirmado || 0))
    return "sin_token";
  return "";
}
__name(permisoAgente, "permisoAgente");

async function agendaAgente(req, env) {
  const u = new URL(req.url);
  if (u.pathname === "/api/version" || u.pathname === "/version") {
    const mqV = String(u.searchParams.get("maquina") || "").slice(0, 60);
    let verMaq = null;
    if (mqV) {
      try {
        const mV = await maquinaLeer(env, mqV);
        verMaq = mV && mV.ver ? String(mV.ver) : null;
      } catch (e) {
      }
    }
    return json({ ok: true, portal: PORTAL_VER, maquina: mqV || null, ver: verMaq });
  }
  if (u.pathname === "/a/bitacora") {
    if (req.method !== "POST")
      return json({ error: "solo POST" }, 405);
    const bb = await req.json().catch(() => ({}));
    const mq = String(bb.id || "").slice(0, 60);
    if (!mq)
      return json({ error: "sin id" }, 400);
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    await asegurar(env.BUZON);
    const nn = Math.max(1, Math.min(400, Number(bb.n) || 120));
    const r3 = await env.BUZON.prepare("SELECT t, linea FROM bitacora WHERE maquina=?1 ORDER BY t DESC LIMIT ?2").bind(mq, nn).all();
    return json({ ok: true, lineas: (r3.results || []).reverse() });
  }
  if (u.pathname === "/a/orden") {
    if (req.method !== "POST")
      return json({ error: "solo POST" }, 405);
    const bo = await req.json().catch(() => ({}));
    const mq = String(bo.id || "").slice(0, 60);
    const texto = String(bo.prompt || "").trim().slice(0, 600);
    if (!mq)
      return json({ error: "sin id" }, 400);
    if (texto.length < 2)
      return json({ error: "orden vac\xEDa" }, 400);
    await asegurar(env.BUZON);
    const ord = await agendaOrden(env, mq, texto, "", { origen: "escritorio", sala: bo.sala ? String(bo.sala).slice(0, 40) : undefined });
    return json({ ok: true, id: ord.id, orden: ord.id, prompt: ord.prompt || texto, estado: ord.status, detenida: ord.status === "espera", vista: ord.status === "vista", sinPlan: !!ord.sinPlan, resumen: ord.resumen || "", pregunta: ord.pregunta || "", neurona: ord.neurona || null, pasos: (ord.pasos || []).length });
  }
  // La ventana de la maquina confirma o descarta una orden detenida. Va por /a/ porque la
  // maquina trae su token, no una sesion de navegador: sin esto la unica forma de decir que si
  // era abrir el telefono.
  if (u.pathname === "/a/orden/va" && req.method === "POST") {
    const bv = await req.json().catch(() => ({}));
    const idv = String(bv.id || "").slice(0, 60);
    if (!idv)
      return json({ error: "sin id" }, 400);
    await asegurar(env.BUZON);
    const fv = await env.BUZON.prepare("SELECT json FROM orden WHERE id=?1").bind(idv).first();
    if (!fv)
      return json({ ok: false, error: "no existe" }, 404);
    let jv = {};
    try { jv = JSON.parse(fv.json || "{}"); } catch (e) { }
    jv.status = "queued";
    await env.BUZON.prepare("UPDATE orden SET estado='queued', json=?1 WHERE id=?2").bind(JSON.stringify(jv), idv).run();
    return json({ ok: true, estado: "queued" });
  }
  if (u.pathname === "/a/orden/no" && req.method === "POST") {
    const bn = await req.json().catch(() => ({}));
    const idn = String(bn.id || "").slice(0, 60);
    if (!idn)
      return json({ error: "sin id" }, 400);
    await asegurar(env.BUZON);
    await env.BUZON.prepare("UPDATE orden SET estado='cancelada' WHERE id=?1").bind(idn).run();
    return json({ ok: true, estado: "cancelada" });
  }
  if (u.pathname !== "/a/agenda")
    return null;
  if (req.method !== "POST")
    return json({ error: "solo POST" }, 405);
  const b = await req.json().catch(() => ({}));
  const maquina = String(b.id || "").slice(0, 60);
  if (!maquina)
    return json({ error: "sin id" }, 400);
  await asegurar(env.BUZON);
  const accion = String(b.accion || "listar");
  if (accion === "listar")
    return json({ ok: true, agenda: await agendaLista(env, maquina) });
  if (accion === "crear")
    return json(await agendaCrear(env, b, maquina));
  if (accion === "pausar")
    return json(await agendaPausar(env, b.agenda));
  if (accion === "borrar")
    return json(await agendaBorrar(env, b.agenda));
  if (accion === "ahora")
    return json(await agendaAhora(env, b.agenda));
  return json({ error: "acci\xF3n desconocida" }, 400);
}

var worker2_default = {
  async fetch(req, env) {
    try {
      const ag = await agendaAgente(req, env);
      if (ag)
        return ag;
    } catch (e) {
      console.log("agenda agente error: " + String(e && e.message || e));
    }
    try {
      const b = await manejarBuzon(req, env);
      if (b)
        return b;
    } catch (e) {
    }
    try {
      const rn = await manejarNeurona(req, env);
      if (rn)
        return rn;
    } catch (e) {
    }
    try {
      const rh = await manejarHistorial(req, env, auth);
      if (rh)
        return rh;
    } catch (e) {
    }
    try {
      const ra = await manejarAgenda(req, env, auth);
      if (ra)
        return ra;
    } catch (e) {
      console.log("agenda error: " + String(e && e.stack || e));
    }
    try {
      const rm = await manejarManuales(req, env, auth);
      if (rm)
        return rm;
    } catch (e) {
      console.log("manuales error: " + String(e && e.stack || e));
      return json({ error: "manuales: " + String(e && e.message || e) }, 500);
    }
    try {
      return await this.manejar(req, env);
    } catch (e) {
      const msg = String(e && e.message || e);
      try {
        console.log("portal error: " + msg);
      } catch (x) {
      }
      const esCuota = /429|quota|limit|exceeded/i.test(msg);
      const cuerpo = esCuota ? LIMITE2 : LIMITE2;
      return new Response(cuerpo, { status: 503, headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
    }
  },
  async scheduled(event, env, ctx) {
    try {
      __agUltimo = 0;
      const n = await agendaCorrer(env, Date.now());
      console.log("agenda cron: " + String(n) + " lanzadas");
      try {
        const viejo = Date.now() - 24 * 3600 * 1000;
        const viejos = await env.BUZON.prepare("SELECT id FROM video_meta WHERE creado < ?1").bind(viejo).all();
        const filasV = (viejos && viejos.results) || [];
        for (const f of filasV) {
          await env.BUZON.prepare("DELETE FROM video_parte WHERE id=?1").bind(String(f.id)).run();
          await env.BUZON.prepare("DELETE FROM video_meta WHERE id=?1").bind(String(f.id)).run();
        }
        if (filasV.length)
          console.log("videos viejos borrados: " + filasV.length);
      } catch (e) {
      }
    } catch (e) {
      console.log("agenda cron error: " + String(e && e.message || e));
    }
  },
  async manejar(req, env) {
    const u = new URL(req.url), p = u.pathname;
    const kv = K(env);
    if (p.startsWith("/icon") || p === "/favicon.ico") {
      const n = p.includes("512") ? "512" : p.includes("192") ? "192" : p.includes("32") || p === "/favicon.ico" ? "32" : "180";
      const b64 = await kv.get("icon:" + n);
      if (!b64)
        return new Response("sin icono", { status: 404 });
      const bin = Uint8Array.from(atob(b64), (c) => c.charCodeAt(0));
      return new Response(bin, { headers: { "content-type": p === "/favicon.ico" ? "image/x-icon" : "image/png", "cache-control": "public, max-age=86400" } });
    }
    if (p === "/health")
      return json({ ok: true });
    if (p === "/manifest.webmanifest") {
      return new Response(JSON.stringify({
        name: "Visor",
        short_name: "Visor",
        start_url: "/",
        display: "standalone",
        background_color: "#0b1220",
        theme_color: "#0b1220",
        icons: [
          { src: "/icon-192.png", sizes: "192x192", type: "image/png", purpose: "any" },
          { src: "/icon-512.png", sizes: "512x512", type: "image/png", purpose: "any" },
          { src: "/icon-512.png", sizes: "512x512", type: "image/png", purpose: "maskable" }
        ]
      }), { headers: { "content-type": "application/manifest+json" } });
    }
    if (p === "/api/login" && req.method === "POST") {
      const b = await req.json().catch(() => ({}));
      const passSha = String(env && env.PASS_SHA || "").trim().toLowerCase();
      if (!passSha || await sha(String(b.pw || "")) !== passSha)
        return json({ ok: false, error: "clave incorrecta" }, 401);
      const t = [...crypto.getRandomValues(new Uint8Array(16))].map((x) => x.toString(16).padStart(2, "0")).join("");
      try {
        await sesionCrear(env, t);
        try {
          await sesionPodar(env);
        } catch (e) {
        }
      } catch (e) {
        return json({ ok: false, error: "no pude guardar la sesion: " + String(e && e.message || e) }, 500);
      }
      return json({ ok: true }, 200, { "set-cookie": COOKIE + "=" + t + "; Path=/; HttpOnly; Secure; SameSite=Lax; Max-Age=2592000" });
    }
    if (p === "/api/state") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      // La pantalla del portal pide el estado cada 1.2 s y cada consulta lee filas de D1. Se
      // guarda la respuesta unos segundos: si llegan varias pantallas a la vez, D1 se lee una
      // sola vez por ventana. Con 5 s el estado sigue fresco y se lee mucho menos.
      const ahoraEstado = Date.now();
      const ventanaEstado = 30e3;
      // La bitacora se pide solo de las maquinas que estan latiendo (y como mucho de 5):
      // pedirla de cada fila de `maquina` eran 300 consultas por refresco del panel, y de
      // las apagadas no se muestra nada.
      let pedidasLog = 0;
      if (globalThis.__estadoCache && ahoraEstado - globalThis.__estadoCache.t < ventanaEstado) {
        return new Response(globalThis.__estadoCache.cuerpo, { headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store" } });
      }
      const BLOQUEADAS = ["pc-c4deac549a"];
      const todas = await maquinaTodas(env);
      const now = Date.now();
      const agents = [];
      for (const a of Object.values(todas || {})) {
        if (BLOQUEADAS.indexOf(a.id) >= 0)
          continue;
        const ultimo = Math.max(Number(a.last || 0), Number((globalThis.__vistoVisor || {})[a.id] || 0));
        let lg = [];
        try {
          if (now - ultimo < 18e4 && pedidasLog < 5) {
            pedidasLog++;
            lg = await logLeer(env, a.id, 2);
          }
        } catch (e) {
        }
        agents.push({ ...a, last: ultimo, online: now - ultimo < 18e4, log: lg });
      }
      agents.sort((x, y) => Number(y.last || 0) - Number(x.last || 0));
      try {
        const ab = await vivoAbiertas(env);
        for (const s2 of ab) {
          for (const ag of agents) {
            if (ag.id === s2.maquina) {
              ag.vivo = s2.sala;
              ag.last = Math.max(Number(ag.last || 0), Number(s2.ultimo || 0), Number(s2.latido || 0));
              ag.online = now - Number(ag.last || 0) < 18e4;
            }
          }
        }
      } catch (e) {
      }
      const ids = await ordenUltimas(env, 3);
      const orders = [];
      for (const id of ids.slice(0, 2)) {
        const o = await juntar(env, id);
        if (!o)
          continue;
        // Una orden detenida espera a que el la decida, no se cancela por reloj: el aviso de
        // "nadie confirmo en 3 minutos" le borraba la orden mientras la leia. Solo se cierra si
        // su maquina se desconecto, porque entonces ya no hay a quien mandarsela.
        const maqOrd = String(o.agent || "");
        const agOrd = agents.filter((x) => x.id === maqOrd)[0];
        if (o.status === "vista" && !(agOrd && agOrd.online)) {
          const aviso = { n: 0, text: "se cancel\xF3: la m\xE1quina se desconect\xF3 antes de que la confirmaras", status: "error", at: now };
          try {
            const p0 = await ordenPaso(env, o.id) || { steps: [] };
            p0.status = "cancelada";
            p0.steps = (p0.steps || []).concat([aviso]);
            await ordenGuardarPaso(env, o.id, p0, "cancelada");
          } catch (e) {
            try {
              await env.BUZON.prepare("UPDATE orden SET estado='cancelada' WHERE id=?1").bind(o.id).run();
            } catch (x) {
            }
          }
          o.status = "cancelada";
          o.steps = (o.steps || []).concat([aviso]);
        }
        // Una orden que la maquina tomo y no volvio a tocar se queda "ejecutando" para
        // siempre, y pasa justo cuando la maquina se reinicia a media orden (cada
        // actualizacion). Si lleva 10 minutos sin un paso nuevo, se da por interrumpida y se
        // dice por que, en vez de dejarla mintiendo que sigue trabajando.
        if (o.status === "running") {
          let ultimo = Number(o.created || 0);
          for (const sp of o.steps || []) {
            const t2 = Number(sp && sp.at || 0);
            if (t2 > ultimo)
              ultimo = t2;
          }
          if (now - ultimo > 6e5) {
            o.status = "interrumpida";
            o.steps = (o.steps || []).concat([{ n: 0, text: "se interrumpi\xF3: la m\xE1quina se reinici\xF3 a media orden y ya no dio se\xF1al en 10 minutos. No es un fallo del portal", status: "error", at: now }]);
          }
        }
        if (o.status === "queued" && now - Number(o.created || 0) > 6e5)
          continue;
        // La fila no se queda muda: a los 15 segundos sin que la maquina la reclame, se dice
        // que no ha contestado y desde cu\xE1ndo, y se ofrece volver a mandarla.
        if (o.status === "queued" && now - Number(o.created || 0) > 15e3) {
          const seg = Math.round((now - Number(o.created || 0)) / 1000);
          const ult = (o.steps || []).slice(-1)[0];
          o.status = "sinrespuesta";
          if (!ult || !/no ha contestado/.test(String(ult.text || "")))
            o.steps = (o.steps || []).concat([{ n: 0, text: "la m\xE1quina no ha contestado todav\xEDa (" + seg + " s). Se puede volver a mandar", status: "error", at: now }]);
        }
        orders.push(o);
      }
      const cuerpoEstado = JSON.stringify({ agents, orders, now });
      globalThis.__estadoCache = { t: ahoraEstado, cuerpo: cuerpoEstado };
      return new Response(cuerpoEstado, { headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store" } });
    }
    function sinAcentos(t) {
      return String(t || "").toLowerCase().replace(/[\u00e1\u00e0\u00e4]/g, "a").replace(/[\u00e9\u00e8\u00eb]/g, "e").replace(/[\u00ed\u00ec\u00ef]/g, "i").replace(/[\u00f3\u00f2\u00f6]/g, "o").replace(/[\u00fa\u00f9\u00fc]/g, "u").replace(/\u00f1/g, "n").replace(/\s+/g, " ").trim();
    }
    __name(sinAcentos, "sinAcentos");
    function limpiarApp(t) {
      let a = sinAcentos(t);
      a = a.replace(/^(el|la|los|las|un|una)\s+/, "");
      a = a.replace(/^(programa|aplicacion|app)\s+/, "");
      return a.trim();
    }
    __name(limpiarApp, "limpiarApp");
    function planificar(texto) {
      const t = sinAcentos(texto);
      const pasos = [];
      if (!t)
        return pasos;
      const m = t.match(/^(abre|abrir|abreme|lanza|lanzar|inicia|iniciar)\s+(.+)$/);
      let resto = t;
      if (m) {
        let cuerpo = m[2];
        let app = cuerpo;
        const corte = cuerpo.search(/\s+y\s+/);
        if (corte > 0) {
          app = cuerpo.slice(0, corte);
          resto = cuerpo.slice(corte + 3);
        } else
          resto = "";
        pasos.push({ tipo: "abrir", app: limpiarApp(app) });
      }
      const trozos = resto ? resto.split(/\s+y\s+/) : [];
      for (const trozo of trozos) {
        const x = trozo.trim();
        if (!x)
          continue;
        if (/^(escribe|escribir|escribeme|pon|teclea|redacta)\b/.test(x)) {
          const texto2 = x.replace(/^(escribe|escribir|escribeme|pon|teclea|redacta)\s+/, "").replace(/^(el|un)\s+texto\s+/, "").replace(/^que\s+diga\s+/, "").replace(/^"/, "").replace(/"$/, "");
          pasos.push({ tipo: "uia_escribir", texto: texto2 });
          continue;
        }
        if (/^(pulsa|pulsar|presiona|presionar|toca|tocar|haz clic en|da clic en|click en)\b/.test(x)) {
          const nombre = x.replace(/^(pulsa|pulsar|presiona|presionar|toca|tocar|haz clic en|da clic en|click en)\s+/, "").replace(/^(el|la|los|las|un|una)\s+(boton|bot\u00f3n|opcion|opci\u00f3n)\s+/, "").replace(/^(boton|bot\u00f3n|opcion|opci\u00f3n)\s+/, "").replace(/^"/, "").replace(/"$/, "");
          pasos.push({ tipo: "uia_pulsar", nombre });
          continue;
        }
        if (/dibuja|dibujar|traza|trazar/.test(x) && /circulo|redondo|elipse/.test(x)) {
          pasos.push({ tipo: "uia_pulsar", nombre: "Elipse" });
          pasos.push({ tipo: "arrastrar_en", elemento: "", x1: 30, y1: 30, x2: 70, y2: 70 });
          continue;
        }
        if (/^espera\b/.test(x)) {
          const n = parseInt(x.replace(/[^0-9]/g, ""), 10);
          pasos.push({ tipo: "esperar", ms: isNaN(n) ? 1e3 : Math.min(n * 1e3, 1e4) });
          continue;
        }
        if (/^(teclas|atajo|combina)/.test(x)) {
          pasos.push({ tipo: "teclas", teclas: x.replace(/^(teclas|atajo|combina)\s+/, "") });
          continue;
        }
        if (/^(guarda|guardar|salva)/.test(x)) {
          pasos.push({ tipo: "teclas", teclas: "ctrl+g" });
          continue;
        }
        if (/^(cierra|cerrar)/.test(x)) {
          pasos.push({ tipo: "teclas", teclas: "alt+f4" });
          continue;
        }
      }
      return pasos;
    }
    __name(planificar, "planificar");
    if (p === "/api/order" && req.method === "POST") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const ag = String(b.agent || ""), ac = String(b.action || "peticion").slice(0, 30);
      if (!ag)
        return json({ error: "falta agente" }, 400);
      const id = "o" + Date.now().toString(36);
      let textoOrden = String(b.prompt || "").slice(0, 600);
      // Orden en crudo: el portal NO arma el plan y se lo manda sin pasos para que
      // planee el agente con su modelo local. Se elige escribiendo "sin plan:" al
      // principio de la orden, o mandando sinPlan:true en el cuerpo.
      let crudo = false;
      const mCrudo = /^sin plan:\s*/i.exec(textoOrden);
      if (mCrudo) {
        crudo = true;
        textoOrden = textoOrden.slice(mCrudo[0].length);
      }
      if (b.sinPlan === true) crudo = true;
      if (b.probar === true) {
        const planPrueba = await planificarConNeurona(env, textoOrden, await hiloLeer(env, ag));
        return json({ ok: true, prueba: true, motor: planPrueba.motor || "", modelo: planPrueba.modelo || "", uso: planPrueba.uso || null, ms: planPrueba.msPlan || planPrueba.ms || 0, pasos: planPrueba.pasos || [], avisos: planPrueba.avisos || [], app: planPrueba.app || "", resumen: planPrueba.resumen || "" });
      }
      const ord = { id, agent: ag, action: ac, prompt: textoOrden, status: "queued", created: Date.now() };
      if (b.sala) ord.sala = String(b.sala).slice(0, 40);
      if (crudo) {
        ord.action = "plan";
        ord.sinPlan = true;
        ord.pasos = [];
        ord.pasosDe = textoOrden;
        ord.neurona = { app: "", receta: "", nivel: 0, ms: 0, avisos: ["Sin plan del portal: planea el agente con su modelo local."] };
        // La vista previa del usuario se respeta igual que en las demas ordenes.
        try {
          const modoVistaC = await ajusteLeer(env, ag, "vista", "delicadas");
          const quiereVistaC = modoVistaC === "siempre" || (modoVistaC === "delicadas" && esDelicada(ord, sinAcentos(textoOrden)));
          if (quiereVistaC) {
            ord.status = "vista";
            ord.resumen = "Orden en crudo: no lleva plan del portal, planea el agente.";
          }
        } catch (e) {
        }
      } else if (ac === "peticion" || ac === "plan") {
        const pedidos = Array.isArray(b.pasos) && b.pasos.length ? b.pasos : null;
        const clave = "receta:" + sinAcentos(textoOrden).slice(0, 120);
        const tN0 = Date.now();
        const hiloAntes = await hiloLeer(env, ag);
        const plan = await planificarConNeurona(env, textoOrden, hiloAntes);
        ord.neurona = resumenDe(plan);
        ord.neurona.ms = Date.now() - tN0;
        await hiloGuardar(env, ag, plan.app, textoOrden);
        if (plan.detiene) {
          ord.status = "espera";
          ord.pasos = plan.motor === "fijo" && plan.pasos ? plan.pasos : [];
          ord.pasosDe = textoOrden;
          ord.action = "plan";
          ord.pregunta = plan.pregunta || "";
          await ordenCrear(env, ord);
          return json({ ok: true, order: ord, detenida: true, pregunta: ord.pregunta });
        }
        let pasos = pedidos;
        if (!pasos || !pasos.length)
          pasos = plan.pasos && plan.pasos.length ? plan.pasos : await kv.get(clave, "json");
        if (!pasos || !pasos.length) {
          pasos = planificar(textoOrden);
          if (pasos.length) {
            try {
              await kv.put(clave, JSON.stringify(pasos), { expirationTtl: 2592e3 });
            } catch (e) {
            }
          }
        }
        ord.pasos = pasos;
        ord.pasosDe = textoOrden;
        ord.action = "plan";
        const modoVista = await ajusteLeer(env, ag, "vista", "delicadas");
        const quiereVista = modoVista !== "no" && esDelicada(plan, sinAcentos(textoOrden));
        if (quiereVista) {
          ord.status = "vista";
          ord.resumen = resumenLlano(plan);
        }
      }
      try {
        const maq = await maquinaLeer(env, ag);
        const viva = maq && Date.now() - Number(maq.last || 0) < 18e4;
        if (!viva && ord.status === "queued") {
          ord.status = "sinconexion";
          ord.steps = [{ n: 0, text: "no se entreg\xF3: la m\xE1quina est\xE1 sin conexi\xF3n. Se puede volver a mandar cuando prenda", status: "error", at: Date.now() }];
        }
      } catch (e) {
      }
      await ordenCrear(env, ord);
      let enCola = false;
      try {
        enCola = await ordenEnCola(env, ag, id);
      } catch (e) {
      }
      try {
        await ordenPodar(env, Date.now());
      } catch (e) {
      }
      return json({ ok: true, order: ord, en_cola: enCola });
    }
    if (p === "/api/olvidar" && req.method === "POST") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const id = String(b.agent || "");
      if (id) {
        try {
          await maquinaBorrar(env, id);
        } catch (e) {
        }
      }
      return json({ ok: true });
    }
    if (p === "/api/pause" && req.method === "POST") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const id = String(b.agent || "");
      if (!id)
        return json({ error: "falta agente" }, 400);
      const prev = await maquinaLeer(env, id);
      if (!prev)
        return json({ ok: false, error: "esa maquina no esta registrada" }, 404);
      prev.paused = b.paused === true;
      await maquinaGuardar(env, prev, true);
      return json({ ok: true });
    }
    if (p === "/api/vivo/abrir" && req.method === "POST") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const ag = String(b.agent || "");
      if (!ag)
        return json({ error: "falta agente" }, 400);
      const m = await maquinaLeer(env, ag);
      const ver = String(m && m.ver || "");
      if (!vivoSoportado(ver))
        return json({ soportado: false, version: ver, minimo: "2.2.0" });
      await asegurarVivo(env.BUZON);
      const now = Date.now();
      const viva = await vivoSalaViva(env, ag, now);
      if (viva) {
        const oidVivo = await vivoOrdenDeSala(env, ag, viva.sala);
        return json({ soportado: true, sala: viva.sala, orden: oidVivo, reusada: true, version: ver, ancho: 0, calidad: 0, fps: 0 });
      }
      await env.BUZON.prepare("UPDATE vivo_sala SET cerrada=1 WHERE maquina=?1 AND cerrada=0").bind(ag).run();
      const sala = "v" + now.toString(36) + Math.random().toString(36).slice(2, 7);
      await env.BUZON.prepare("INSERT INTO vivo_sala (sala, maquina, creada, latido, cerrada, ver) VALUES (?1, ?2, ?3, ?4, 0, ?5)").bind(sala, ag, now, now, ver).run();
      const solo = b.soloSala === true;
      let anchoV = Math.max(480, Math.min(1920, Number(b.ancho) || 1024));
      let calV = Math.max(30, Math.min(85, Number(b.calidad) || 50));
      const fpsV = Math.max(5, Math.min(30, Number(b.fps) || 12));
      const aj = await env.BUZON.prepare("SELECT ancho, calidad, t, nota FROM vivo_ajuste WHERE maquina=?1").bind(ag).first().catch(() => null);
      let ajusteNota = null;
      // Lo que pide la vista manda. El ajuste que reporto la maquina solo se usa cuando la
      // vista no pide nada, y caduca a las 6 horas: antes se quedaba pegado para siempre y
      // la vista abria en 800/35 aunque el enlace ya estuviera bien.
      const pidioLaVista = Number(b.ancho) > 0 && Number(b.calidad) > 0;
      if (!pidioLaVista && aj && Number(aj.ancho) > 0 && Number(aj.calidad) > 0) {
        if (now - Number(aj.t || 0) > 6 * 3600e3) {
          try { await env.BUZON.prepare("DELETE FROM vivo_ajuste WHERE maquina=?1").bind(ag).run(); } catch (e) {}
        } else {
          anchoV = Math.max(480, Math.min(1920, Number(aj.ancho)));
          calV = Math.max(30, Math.min(85, Number(aj.calidad)));
          ajusteNota = String(aj.nota || "");
        }
      }
      let oid = null;
      if (!solo) {
        oid = "o" + now.toString(36);
        await ordenCrear(env, { id: oid, agent: ag, action: "vivo", sala, hasta: 1200, status: "queued", created: now, prompt: "vista en vivo", ancho: anchoV, calidad: calV, fps: fpsV });
      }
      return json({ soportado: true, sala, orden: oid, version: ver, soloSala: solo, ancho: anchoV, calidad: calV, fps: fpsV, ajuste: ajusteNota });
    }
    if (p === "/api/vivo/cuadro") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const sala = String(u.searchParams.get("sala") || "").slice(0, 40);
      const seq = Number(u.searchParams.get("seq") || 0);
      if (!sala)
        return json({ error: "falta sala" }, 400);
      await asegurarVivo(env.BUZON);
      const s = await vivoLatido(env, sala);
      if (!s)
        return new Response("", { status: 404, headers: { "cache-control": "no-store" } });
      if (s.cerrada)
        return new Response("", { status: 410, headers: { "cache-control": "no-store" } });
      const sqlSel = __vivoCursor ? "SELECT seq, w, h, cx, cy, cur_en, jpg FROM vivo_cuadro WHERE sala=?1" : "SELECT seq, w, h, jpg FROM vivo_cuadro WHERE sala=?1";
      let cab = await env.BUZON.prepare(sqlSel).bind(sala).first();
      if (!cab)
        return new Response(null, { status: 204, headers: { "x-seq": "0", "cache-control": "no-store" } });
      if (seq && Number(cab.seq) === seq) {
        // Espera corta a que llegue el siguiente cuadro. Sin esto el que mira gastaba un
        // viaje entero de ida y vuelta para recibir un "no hay nada nuevo".
        await new Promise((r) => setTimeout(r, 120));
        const cab2 = await env.BUZON.prepare(sqlSel).bind(sala).first();
        if (cab2)
          cab = cab2;
        if (seq && Number(cab.seq) === seq)
          return new Response(null, { status: 204, headers: { "x-seq": String(cab.seq), "cache-control": "no-store" } });
      }
      const f = { jpg: cab.jpg };
      const hcx = Number(cab.cx), hcy = Number(cab.cy);
      const hayCur = Number.isFinite(hcx) && Number.isFinite(hcy) && hcx >= 0 && hcy >= 0;
      return new Response(bytesDe(f && f.jpg), { status: 200, headers: { "content-type": "image/jpeg", "x-seq": String(cab.seq), "x-w": String(cab.w), "x-h": String(cab.h), "x-cx": hayCur ? String(hcx) : "-1", "x-cy": hayCur ? String(hcy) : "-1", "x-cur": Number(cab.cur_en) === 1 ? "1" : "0", "cache-control": "no-store" } });
    }
    if (p === "/api/vivo/sinsala" && req.method === "POST") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const ag = String(b.agent || "").slice(0, 60);
      if (!ag)
        return json({ error: "falta agente" }, 400);
      try {
        await logAgregar(env, ag, "clic sin vista abierta: no habia sala, no se mando nada", Date.now());
      } catch (e) {
      }
      return json({ ok: true });
    }
    if (p === "/api/vivo/salas" && req.method === "GET") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const mq = String(u.searchParams.get("maquina") || "").slice(0, 60);
      if (!mq)
        return json({ error: "falta maquina" }, 400);
      await asegurarVivo(env.BUZON);
      const rr = await env.BUZON.prepare("SELECT s.sala, s.creada, s.latido, s.cerrada, s.ver, (SELECT motivo FROM vivo_fin f WHERE f.sala=s.sala) AS motivo, (SELECT cuadros FROM vivo_fin f WHERE f.sala=s.sala) AS cuadros, (SELECT t FROM vivo_fin f WHERE f.sala=s.sala) AS tfin FROM vivo_sala s WHERE s.maquina=?1 ORDER BY s.creada DESC LIMIT 10").bind(mq).all();
      let evn = 0;
      try {
        const ev = await env.BUZON.prepare("SELECT COUNT(*) AS n FROM vivo_evento WHERE sala IN (SELECT sala FROM vivo_sala WHERE maquina=?1)").bind(mq).first();
        evn = Number(ev && ev.n || 0);
      } catch (e) {
      }
      return json({ ok: true, salas: rr.results || [], eventos_pendientes: evn });
    }
    if (p === "/api/vivo/evento" && req.method === "POST") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const sala = String(b.sala || "").slice(0, 40);
      const tipo = String(b.tipo || "").slice(0, 12);
      if (!sala || !tipo)
        return json({ error: "faltan datos" }, 400);
      const x = b.x == null ? null : Math.max(0, Math.min(1, Number(b.x)));
      const y = b.y == null ? null : Math.max(0, Math.min(1, Number(b.y)));
      const k = b.k == null ? null : String(b.k).slice(0, 400);
      const delta = b.delta == null ? null : Math.round(Number(b.delta));
      const dxv = b.dx == null ? null : Number(b.dx);
      const dyv = b.dy == null ? null : Number(b.dy);
      // El tamano del cuadro que la vista esta mostrando y el pixel que le toca. Van con el
      // evento para que quien inyecte no tenga que adivinar la escala.
      const awv = b.aw == null ? null : Math.round(Number(b.aw));
      const ahv = b.ah == null ? null : Math.round(Number(b.ah));
      const mxv = b.mx == null ? null : Math.round(Number(b.mx));
      const myv = b.my == null ? null : Math.round(Number(b.my));
      await asegurarVivo(env.BUZON);
      if (tipo === "nota") {
        try {
          const s2 = await env.BUZON.prepare("SELECT maquina FROM vivo_sala WHERE sala=?1").bind(sala).first();
          const mq = s2 ? String(s2.maquina) : "";
          if (mq) {
            const linea = "clic: toque en (" + Math.round(Number(b.tx || 0)) + "," + Math.round(Number(b.ty || 0)) + ") de la vista -> mande " +
              Math.round(Number(b.nx || 0) * 1000) / 10 + "%, " + Math.round(Number(b.ny || 0) * 1000) / 10 + "% = pixel (" +
              Math.round(Number(b.mx || 0)) + "," + Math.round(Number(b.my || 0)) + ") de " + Math.round(Number(b.aw || 0)) + "x" + Math.round(Number(b.ah || 0));
            await logAgregar(env, mq, linea, Date.now());
          }
        } catch (e) {
        }
        return json({ ok: true, nota: true });
      }
      const re = await env.BUZON.prepare("INSERT INTO vivo_evento (sala, t, tipo, x, y, k, delta, dx, dy, aw, ah, mx, my) VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?9, ?10, ?11, ?12, ?13)").bind(sala, Date.now(), tipo, x, y, k, delta, dxv, dyv, awv, ahv, mxv, myv).run();
      try { console.log("W evento=" + (re && re.meta ? Number(re.meta.rows_written || 0) : -1)); } catch (e) {}
      await vivoLatido(env, sala);
      return json({ ok: true, w_evento: Number(re && re.meta ? re.meta.rows_written || 0 : 0) });
    }
    if (p === "/api/vivo/cerrar" && req.method === "POST") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const sala = String(b.sala || "").slice(0, 40);
      if (sala) {
        await asegurarVivo(env.BUZON);
        await env.BUZON.prepare("UPDATE vivo_sala SET cerrada=1 WHERE sala=?1").bind(sala).run();
      }
      return json({ ok: true });
    }
    if (p === "/api/vivo/estado") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      const sala = String(u.searchParams.get("sala") || "").slice(0, 40);
      await asegurarVivo(env.BUZON);
      const s = await env.BUZON.prepare("SELECT sala, maquina, creada, latido, cerrada, ver FROM vivo_sala WHERE sala=?1").bind(sala).first();
      if (!s)
        return json({ existe: false });
      const c = await env.BUZON.prepare("SELECT seq, w, h, t FROM vivo_cuadro WHERE sala=?1").bind(sala).first();
      const fin = await env.BUZON.prepare("SELECT motivo, cuadros, fps, kb, ancho, calidad, t FROM vivo_fin WHERE sala=?1").bind(sala).first().catch(() => null);
      return json({ existe: true, ...s, cuadro: c || null, fin: fin || null });
    }

    // Interruptor del modo escucha desde el telefono. El estado no se inventa: se lee la
    // ultima linea "escucha permanente: prendida/apagada" que la maquina dejo en su registro.
    if (p === "/api/escucha") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      let mq = String(u.searchParams.get("maquina") || "").slice(0, 60);
      let on = false;
      let hayOn = false;
      let preguntar = false;
      if (req.method === "POST") {
        const be = await req.json().catch(() => ({}));
        if (be && be.maquina)
          mq = String(be.maquina).slice(0, 60);
        if (be && (be.on === true || be.on === false)) {
          on = be.on === true;
          hayOn = true;
        }
        // preguntar: manda la orden sin "on", que solo pregunta el estado y no lo cambia.
        if (be && be.preguntar === true)
          preguntar = true;
      }
      if (!mq)
        return json({ error: "falta maquina" }, 400);
      let estado = null, cuando = 0;
      try {
        const ls = await logLeer(env, mq, 100);
        for (let i = ls.length - 1; i >= 0; i--) {
          const m = /escucha permanente:\s*(prendida|apagada)/i.exec(String(ls[i].l || ""));
          if (m) {
            estado = m[1].toLowerCase();
            cuando = Number(ls[i].t) || 0;
            break;
          }
        }
      } catch (e) {
      }
      if (!hayOn && !preguntar)
        return json({ ok: true, maquina: mq, estado, cuando });
      const ord = {
        id: "esc" + Date.now().toString(36) + Math.random().toString(36).slice(2, 6),
        agent: mq,
        created: Date.now(),
        status: "queued",
        action: "escucha"
      };
      if (hayOn)
        ord.on = on;
      try {
        await ordenCrear(env, ord);
      } catch (e) {
        return json({ ok: false, error: "no pude crear la orden: " + String(e && e.message || e) }, 500);
      }
      return json({ ok: true, maquina: mq, pedido: hayOn ? on : null, pregunta: !hayOn, estado, cuando, orden: ord.id });
    }

    // Prueba de movimiento del raton, a peticion de el desde la vista en vivo. El portal no
    // juzga nada: manda la orden y devuelve tal cual lo que la maquina escribio en su registro.
    // Solo se manda si la maquina es lo bastante nueva: un Visor viejo no conoce esta orden y
    // la tomaria por un plan, y eso si haria cosas en su pantalla.
    if (p === "/api/movimiento") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      let mq = String(u.searchParams.get("maquina") || "").slice(0, 60);
      if (req.method === "POST") {
        const bv = await req.json().catch(() => ({}));
        if (bv && bv.maquina)
          mq = String(bv.maquina).slice(0, 60);
      }
      if (!mq)
        return json({ error: "falta maquina" }, 400);
      let ver = "";
      try {
        const m = await maquinaLeer(env, mq);
        ver = String((m && m.ver) || "");
      } catch (e) {
      }
      const listo = versionAlMenos(ver, VERSION_MOV);
      let lineas = [];
      try {
        const ls = await logLeer(env, mq, 200);
        for (let i = 0; i < ls.length; i++) {
          const tt = String(ls[i].l || "");
          if (/prueba de movimiento|movimiento via |escritorio bloqueado/i.test(tt))
            lineas.push({ t: Number(ls[i].t) || 0, l: tt });
        }
        lineas = lineas.slice(-8);
      } catch (e) {
      }
      if (req.method !== "POST")
        return json({ ok: true, maquina: mq, ver, listo, lineas });
      if (!listo)
        return json({ ok: false, maquina: mq, ver, listo, lineas, error: "su Visor (" + (ver || "sin version") + ") todavia no sabe correr esta prueba; hace falta la " + VERSION_MOV });
      const ordm = {
        id: "mov" + Date.now().toString(36) + Math.random().toString(36).slice(2, 6),
        agent: mq,
        created: Date.now(),
        status: "queued",
        action: "prueba_movimiento"
      };
      try {
        await ordenCrear(env, ordm);
      } catch (e) {
        return json({ ok: false, error: "no pude crear la orden: " + String(e && e.message || e) }, 500);
      }
      return json({ ok: true, maquina: mq, ver, listo, orden: ordm.id, lineas });
    }

    // La palabra que despierta al Visor: se lee y se cambia desde el telefono. El portal no
    // la inventa ni tiene una de omision: pinta lo que la maquina contesto en su ultima orden.
    if (p === "/api/palabra") {
      if (!await auth(req, env))
        return json({ error: "no autorizado" }, 401);
      let mq = String(u.searchParams.get("maquina") || "").slice(0, 60);
      let nueva = "";
      let pedir = false;
      if (req.method === "POST") {
        const bp = await req.json().catch(() => ({}));
        if (bp && bp.maquina)
          mq = String(bp.maquina).slice(0, 60);
        if (bp && bp.palabra != null)
          nueva = String(bp.palabra).trim().slice(0, 30);
        if (bp && bp.preguntar === true)
          pedir = true;
      }
      if (!mq)
        return json({ error: "falta maquina" }, 400);
      let verPal = "";
      try {
        const mp = await maquinaLeer(env, mq);
        verPal = String((mp && mp.ver) || "");
      } catch (e) {
      }
      const listoPal = versionAlMenos(verPal, VERSION_PAL);
      // La ultima orden de palabra de esa maquina, con lo que ella misma contesto.
      let palabra = "", texto = "", cuando = 0, estadoPal = "";
      try {
        const f = await env.BUZON.prepare(
          "SELECT id FROM orden WHERE agente=?1 AND json LIKE '%\"action\":\"palabra\"%' ORDER BY creado DESC LIMIT 1"
        ).bind(mq).first();
        if (f && f.id) {
          const o = await juntar(env, f.id);
          if (o) {
            estadoPal = String(o.status || "");
            cuando = Number(o.created || 0);
            const pasos = o.steps || [];
            for (let i = pasos.length - 1; i >= 0; i--) {
              const tt = String(pasos[i] && pasos[i].text || "");
              const m = /palabra[^\n:]{0,40}:\s*([A-Za-z0-9\u00e1\u00e9\u00ed\u00f3\u00fa\u00fc\u00f1]{3,20})/i.exec(tt);
              if (m) {
                palabra = m[1].toLowerCase();
                texto = tt.slice(0, 200);
                break;
              }
              if (tt && !texto)
                texto = tt.slice(0, 200);
            }
          }
        }
      } catch (e) {
      }
      if (req.method !== "POST")
        return json({ ok: true, maquina: mq, ver: verPal, listo: listoPal, palabra, texto, cuando, estado: estadoPal });
      if (!listoPal)
        return json({ ok: false, maquina: mq, ver: verPal, listo: false, palabra, texto, error: "su Visor (" + (verPal || "sin version") + ") todavia no sabe cambiar la palabra; hace falta la " + VERSION_PAL }, 409);
      if (pedir || !nueva) {
        // Preguntar sin cambiar: la orden va sin la palabra y la maquina contesta la vigente.
        const oq = { id: "pal" + Date.now().toString(36) + Math.random().toString(36).slice(2, 6), agent: mq, created: Date.now(), status: "queued", action: "palabra" };
        try { await ordenCrear(env, oq); } catch (e) { return json({ ok: false, error: "no pude crear la orden: " + String(e && e.message || e) }, 500); }
        return json({ ok: true, maquina: mq, pregunta: true, orden: oq.id, palabra, texto });
      }
      // Misma regla que la maquina: una sola palabra, sin espacios ni signos, de 3 a 20.
      if (!/^[A-Za-z0-9\u00e1\u00e9\u00ed\u00f3\u00fa\u00fc\u00f1\u00c1\u00c9\u00cd\u00d3\u00da\u00dc\u00d1]{3,20}$/.test(nueva))
        return json({ ok: false, maquina: mq, error: "la palabra tiene que ser una sola, sin espacios ni signos, de 3 a 20 letras o numeros" }, 400);
      const op = { id: "pal" + Date.now().toString(36) + Math.random().toString(36).slice(2, 6), agent: mq, created: Date.now(), status: "queued", action: "palabra", palabra: nueva.toLowerCase() };
      try {
        await ordenCrear(env, op);
      } catch (e) {
        return json({ ok: false, error: "no pude crear la orden: " + String(e && e.message || e) }, 500);
      }
      return json({ ok: true, maquina: mq, pedido: nueva.toLowerCase(), orden: op.id, palabra, texto });
    }

    const rap = await manejarAprender(req, env, { auth, json });
    if (rap)
      return rap;
  if (p === "/api/video/nuevo" && req.method === "POST") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const bv = await req.json().catch(() => ({}));
    const idv = "vid" + Date.now().toString(36) + crypto.getRandomValues(new Uint8Array(6)).reduce((a, x) => a + "abcdefghijklmnopqrstuvwxyz0123456789"[x % 36], "");
    try {
      await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS video_meta (id TEXT PRIMARY KEY, nombre TEXT, tipo TEXT, bytes INTEGER, partes INTEGER, creado INTEGER, listo INTEGER DEFAULT 0, orden TEXT)").run();
      await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS video_parte (id TEXT NOT NULL, n INTEGER NOT NULL, datos TEXT NOT NULL, bytes INTEGER NOT NULL, PRIMARY KEY (id, n))").run();
      await env.BUZON.prepare("INSERT INTO video_meta (id, nombre, tipo, bytes, partes, creado, listo) VALUES (?1, ?2, ?3, ?4, 0, ?5, 0)").bind(idv, String(bv.nombre || "video").slice(0, 120), String(bv.tipo || "video/mp4").slice(0, 60), Number(bv.bytes) || 0, Date.now()).run();
    } catch (e) {
      return json({ ok: false, error: "no pude crear el video: " + String(e && e.message || e) }, 500);
    }
    return json({ ok: true, id: idv, trozo: 393216 });
  }
  if (p === "/api/video/parte" && req.method === "POST") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const bp = await req.json().catch(() => ({}));
    const idp = String(bp.id || "").slice(0, 40);
    const np = Number(bp.n);
    const datos = String(bp.datos || "");
    if (!idp || !(np >= 0) || !datos)
      return json({ ok: false, error: "faltan datos" }, 400);
    if (datos.length > 700000)
      return json({ ok: false, error: "el trozo pasa de 700 mil caracteres" }, 413);
    if (np > 1200)
      return json({ ok: false, error: "demasiados trozos" }, 413);
    try {
      await env.BUZON.prepare("INSERT INTO video_parte (id, n, datos, bytes) VALUES (?1, ?2, ?3, ?4) ON CONFLICT(id, n) DO UPDATE SET datos=excluded.datos, bytes=excluded.bytes").bind(idp, np, datos, Math.round(datos.length * 3 / 4)).run();
      await env.BUZON.prepare("UPDATE video_meta SET partes = MAX(partes, ?2) WHERE id=?1").bind(idp, np + 1).run();
    } catch (e) {
      return json({ ok: false, error: "no pude guardar el trozo: " + String(e && e.message || e) }, 500);
    }
    return json({ ok: true, n: np });
  }
  if (p === "/api/video/fin" && req.method === "POST") {
    if (!await auth(req, env))
      return json({ error: "no autorizado" }, 401);
    const bf = await req.json().catch(() => ({}));
    const idf = String(bf.id || "").slice(0, 40);
    if (!idf)
      return json({ ok: false, error: "falta id" }, 400);
    try {
      const f = await env.BUZON.prepare("SELECT partes, bytes FROM video_meta WHERE id=?1").bind(idf).first();
      if (!f)
        return json({ ok: false, error: "no existe" }, 404);
      await env.BUZON.prepare("UPDATE video_meta SET listo=1 WHERE id=?1").bind(idf).run();
      return json({ ok: true, id: idf, partes: Number(f.partes || 0), url: "/v/" + idf });
    } catch (e) {
      return json({ ok: false, error: "no pude cerrar el video" }, 500);
    }
  }
  if (p.startsWith("/v/")) {
    const idv2 = p.slice(3).replace(/[^a-z0-9]/gi, "").slice(0, 40);
    try {
      if (!__videoEsquema) {
        await env.BUZON.prepare("CREATE TABLE IF NOT EXISTS video_meta (id TEXT PRIMARY KEY, nombre TEXT, tipo TEXT, bytes INTEGER, partes INTEGER, creado INTEGER, listo INTEGER DEFAULT 0, orden TEXT)").run();
        try {
          await env.BUZON.prepare("ALTER TABLE video_meta ADD COLUMN maquina TEXT").run();
        } catch (e) {
        }
        __videoEsquema = true;
      }
      const m2 = await env.BUZON.prepare("SELECT nombre, tipo, partes, listo, maquina FROM video_meta WHERE id=?1").bind(idv2).first();
      if (!m2 || !Number(m2.listo || 0))
        return new Response("no existe", { status: 404 });
      // Puerta del video: la sesion del portal, o el token de la maquina dueña del video.
      // Los videos son grabaciones de su pantalla: el enlace solo no alcanza.
      let puertaV = "";
      try {
        if (await auth(req, env))
          puertaV = "sesion";
      } catch (e) {
      }
      if (!puertaV) {
        const duena = String(m2.maquina || "");
        if (!duena)
          return new Response("este video no esta atado a una maquina", { status: 403 });
        const tokV = String(req.headers.get("x-visor-token") || "");
        if (!tokV)
          return new Response("falta el token de la maquina", { status: 401 });
        let regV = null;
        try {
          regV = await env.BUZON.prepare("SELECT sha FROM maquina_token WHERE maquina=?1").bind(duena).first();
        } catch (e) {
        }
        if (!regV)
          return new Response("esa maquina no tiene token registrado", { status: 403 });
        const shaV = await sha256hex(tokV);
        if (shaV !== String(regV.sha))
          return new Response("el token no es de la maquina de este video", { status: 403 });
        puertaV = "token";
      }
      const rs = await env.BUZON.prepare("SELECT datos FROM video_parte WHERE id=?1 ORDER BY n ASC").bind(idv2).all();
      const filas = (rs && rs.results) || [];
      let total = 0;
      for (const f of filas) total += String(f.datos || "").length;
      const bin = new Uint8Array(Math.floor(total * 3 / 4));
      let pos = 0;
      for (const f of filas) {
        const d = String(f.datos || "");
        let bytes;
        try {
          const raw = atob(d);
          bytes = new Uint8Array(raw.length);
          for (let i = 0; i < raw.length; i++) bytes[i] = raw.charCodeAt(i);
        } catch (e) {
          continue;
        }
        bin.set(bytes, pos);
        pos += bytes.length;
      }
      return new Response(bin.slice(0, pos), { headers: { "content-type": String(m2.tipo || "video/mp4"), "content-disposition": 'attachment; filename="' + String(m2.nombre || "video").replace(/[^A-Za-z0-9._-]/g, "_") + '"', "cache-control": "no-store" } });
    } catch (e) {
      return new Response("error", { status: 500 });
    }
  }
    const ra = await rutasAgente(p, req, env);
    if (ra)
      return ra;
    if (p === "/" || p === "/index.html") {
      return new Response(conRutas(await auth(req, env) ? PORTAL : LOGIN), { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
    }
    return new Response("no encontrado", { status: 404 });
  }
};

// =====================================================================================
// PUENTE VNC. El portal no entiende RFB: empareja el tunel de la maquina con la vista
// del telefono y pasa los bytes tal cual. La maquina abre el WebSocket hacia afuera
// (su VNC escucha solo en 127.0.0.1), el navegador abre el suyo con la sesion, y aqui
// se juntan. Las tramas binarias son RFB puro; las de texto son control en JSON.
// =====================================================================================
const VNC_GUIA = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
const VNC_TUNELES = globalThis.__vncTuneles || (globalThis.__vncTuneles = {});
const VNC_SALAS = globalThis.__vncSalas || (globalThis.__vncSalas = {});
const VNC_TOPE = 1048576;

function vncAcepta(clave) {
  return crypto.subtle.digest("SHA-1", new TextEncoder().encode(String(clave) + VNC_GUIA)).then((h) => {
    let s = "";
    const b = new Uint8Array(h);
    for (let i = 0; i < b.length; i++) s += String.fromCharCode(b[i]);
    return btoa(s);
  });
}
function vncTrama(op, datos) {
  const d = datos || new Uint8Array(0);
  const n = d.length;
  let cab;
  if (n < 126) { cab = new Uint8Array(2); cab[1] = n; }
  else if (n < 65536) { cab = new Uint8Array(4); cab[1] = 126; cab[2] = (n >> 8) & 255; cab[3] = n & 255; }
  else { cab = new Uint8Array(10); cab[1] = 127; cab[2] = 0; cab[3] = 0; cab[4] = (n >>> 24) & 255; cab[5] = (n >>> 16) & 255; cab[6] = (n >>> 8) & 255; cab[7] = n & 255; cab[8] = 0; cab[9] = 0; }
  cab[0] = 128 | (op & 15);
  const out = new Uint8Array(cab.length + n);
  out.set(cab, 0);
  out.set(d, cab.length);
  return out;
}
function vncJunta(a, b) {
  if (!a || !a.length) return b;
  if (!b || !b.length) return a;
  const o = new Uint8Array(a.length + b.length);
  o.set(a, 0);
  o.set(b, a.length);
  return o;
}
// Devuelve {op, datos, resto} o null si aun no hay una trama completa.
function vncParte(buf) {
  if (!buf || buf.length < 2) return null;
  const op = buf[0] & 15;
  const fin = (buf[0] & 128) !== 0;
  const enm = (buf[1] & 128) !== 0;
  let largo = buf[1] & 127;
  let i = 2;
  if (largo === 126) { if (buf.length < 4) return null; largo = (buf[2] << 8) | buf[3]; i = 4; }
  else if (largo === 127) { if (buf.length < 10) return null; largo = ((buf[6] << 24) | (buf[7] << 16) | (buf[8] << 8) | buf[9]) >>> 0; i = 10; }
  if (largo > VNC_TOPE) return { op: -1, datos: new Uint8Array(0), resto: new Uint8Array(0) };
  const mascara = enm ? buf.slice(i, i + 4) : null;
  if (enm) i += 4;
  if (buf.length < i + largo) return null;
  const datos = buf.slice(i, i + largo);
  if (mascara) for (let k = 0; k < datos.length; k++) datos[k] = datos[k] ^ mascara[k % 4];
  return { op, fin, datos, resto: buf.slice(i + largo) };
}
function vncConexion(socket) {
  const c = {
    socket,
    vivo: true,
    cerrado: false,
    texto: null,
    bin: null,
    alCerrar: null,
    buf: new Uint8Array(0),
    enviarTexto(o) {
      if (c.cerrado) return;
      try { socket.write(Buffer.from(vncTrama(1, new TextEncoder().encode(JSON.stringify(o))))); } catch (e) { }
    },
    enviarBin(d) {
      if (c.cerrado || !d || !d.length) return;
      try { socket.write(Buffer.from(vncTrama(2, d))); } catch (e) { }
    },
    cerrar(codigo, motivo) {
      if (c.cerrado) return;
      c.cerrado = true;
      const m = new TextEncoder().encode(String(motivo || ""));
      const d = new Uint8Array(2 + m.length);
      d[0] = ((codigo || 1000) >> 8) & 255;
      d[1] = (codigo || 1000) & 255;
      d.set(m, 2);
      try { socket.write(Buffer.from(vncTrama(8, d))); } catch (e) { }
      try { socket.end(); } catch (e) { }
      if (typeof c.alCerrar === "function") { try { c.alCerrar(); } catch (e) { } }
    }
  };
  socket.on("data", (trozo) => {
    c.buf = vncJunta(c.buf, new Uint8Array(trozo));
    for (; ;) {
      const f = vncParte(c.buf);
      if (!f) return;
      c.buf = f.resto;
      if (f.op === -1) { c.cerrar(4002, "grande"); return; }
      if (f.op === 8) { c.cerrar(1000, "adios"); return; }
      if (f.op === 9) { try { socket.write(Buffer.from(vncTrama(10, f.datos))); } catch (e) { } continue; }
      if (f.op === 10) { continue; }
      if (f.op === 1) { if (typeof c.texto === "function") { try { c.texto(JSON.parse(new TextDecoder().decode(f.datos))); } catch (e) { } } continue; }
      if (f.op === 2) { if (typeof c.bin === "function") { try { c.bin(f.datos); } catch (e) { } } continue; }
    }
  });
  socket.on("close", () => { c.vivo = false; if (!c.cerrado) { c.cerrado = true; if (typeof c.alCerrar === "function") { try { c.alCerrar(); } catch (e) { } } } });
  socket.on("error", () => { c.vivo = false; if (!c.cerrado) { c.cerrado = true; if (typeof c.alCerrar === "function") { try { c.alCerrar(); } catch (e) { } } } });
  return c;
}
async function vnc(req, socket, head, env) {
  try {
    const u = new URL(req.url, "http://localhost");
    const p = u.pathname;
    if (p !== "/a/vnc" && p !== "/visor/a/vnc") { socket.destroy(); return; }
    const maquina = String(u.searchParams.get("maquina") || "").slice(0, 64);
    const sala = String(u.searchParams.get("sala") || "").slice(0, 40);
    const solo = u.searchParams.get("solo") === "1";
    const esMaquina = !sala;
    if (!maquina) { socket.destroy(); return; }
    // El upgrade llega como peticion cruda de node, no como Request: se arma una vista
    // minima con las dos cabeceras que miran auth y permisoAgente.
    const crudas = req.headers && typeof req.headers.get === "function" ? null : (req.headers || {});
    const rr = { url: req.url, headers: new Headers(crudas ? Object.entries(crudas).filter(([k]) => k === "cookie" || k === "x-visor-token").map(([k, v]) => [k, Array.isArray(v) ? v.join(",") : String(v || "")]) : []) };
    if (esMaquina) {
      const vale = await permisoAgente(rr, env, maquina);
      if (!vale) { try { socket.write("HTTP/1.1 401 Unauthorized\r\nconnection: close\r\n\r\n"); } catch (e) { } socket.destroy(); return; }
      const anterior = VNC_TUNELES[maquina];
      if (anterior && anterior.vivo && !anterior.cerrado) { try { anterior.cerrar(4009, "ocupada"); } catch (e) { } }
    } else {
      const vale = await auth(rr, env);
      if (!vale) { try { socket.write("HTTP/1.1 401 Unauthorized\r\nconnection: close\r\n\r\n"); } catch (e) { } socket.destroy(); return; }
    }
    const clave = req.headers && typeof req.headers.get === "function" ? req.headers.get("sec-websocket-key") : req.headers["sec-websocket-key"];
    if (!clave) { socket.destroy(); return; }
    const acepta = await vncAcepta(clave);
    socket.write("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + acepta + "\r\n\r\n");
    const c = vncConexion(socket);
    if (esMaquina) {
      VNC_TUNELES[maquina] = c;
      // La maquina no trae sala: las salas las abre la vista que se le pega. Todo lo que
      // mande la maquina se reparte entre las vistas de esas salas.
      c.salas = new Set();
      const repartir = (fn) => {
        for (const sl of c.salas) {
          const vistas = VNC_SALAS[sl] || [];
          for (const v of vistas) { if (v && !v.cerrado) fn(v); }
        }
      };
      c.texto = (m) => {
        repartir((v) => v.enviarTexto(m));
        if (m && m.t === "cerrar") { try { c.cerrar(1000, "cerrar"); } catch (e) { } }
      };
      c.bin = (d) => repartir((v) => v.enviarBin(d));
      c.alCerrar = () => {
        if (VNC_TUNELES[maquina] === c) delete VNC_TUNELES[maquina];
        repartir((v) => v.enviarTexto({ t: "cerrar", motivo: "maquina" }));
      };
      c.enviarTexto({ t: "listo_maquina", maquina });
      return;
    }
    const tunel = VNC_TUNELES[maquina];
    if (!tunel || tunel.cerrado || !tunel.vivo) {
      c.enviarTexto({ t: "sin_maquina" });
      c.cerrar(4004, "sin_maquina");
      return;
    }
    const ancho = Number(u.searchParams.get("ancho") || 0) || 0;
    const alto = Number(u.searchParams.get("alto") || 0) || 0;
    const vistas = VNC_SALAS[sala] || (VNC_SALAS[sala] = []);
    vistas.push(c);
    if (tunel.salas) tunel.salas.add(sala);
    c.texto = (m) => { if (tunel && !tunel.cerrado) tunel.enviarTexto(m); };
    c.bin = (d) => { if (tunel && !tunel.cerrado) tunel.enviarBin(d); };
    c.alCerrar = () => {
      const i = vistas.indexOf(c);
      if (i >= 0) vistas.splice(i, 1);
      if (!vistas.length) {
        if (tunel && tunel.salas) tunel.salas.delete(sala);
        if (tunel && !tunel.cerrado) tunel.enviarTexto({ t: "cerrar", sala });
      }
    };
    c.enviarTexto({ t: "listo", sala, maquina, vnc: "1" });
    tunel.enviarTexto({ t: "abrir", sala, maquina, ancho, alto, solo });
  } catch (e) {
    try { socket.destroy(); } catch (x) { }
  }
}

export {
  worker2_default as default,
  vnc as vnc
};
//# sourceMappingURL=portal.js.map
