export const P_HTML = `<!doctype html>
<html lang="es"><head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
<title>Visor</title>
<meta name="theme-color" content="#0b1220">
<meta name="apple-mobile-web-app-capable" content="yes">
<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent">
<meta name="apple-mobile-web-app-title" content="Visor">
<link rel="manifest" href="/manifest.webmanifest"><link rel="icon" href="/icon.png" type="image/png"><link rel="apple-touch-icon" href="/apple-touch-icon.png"><link rel="shortcut icon" href="/favicon.ico">
<link rel="apple-touch-icon" href="/icon.png">
<style>
*{box-sizing:border-box}
body{margin:0;background:#0b1220;color:#e8eef8;font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif;padding:calc(env(safe-area-inset-top) + 14px) 14px calc(env(safe-area-inset-bottom) + 20px)}
header{display:flex;align-items:center;justify-content:space-between;margin-bottom:14px}
.logo{display:flex;align-items:center;gap:9px}
.dot{width:9px;height:9px;border-radius:50%;background:#37d67a;box-shadow:0 0 10px #37d67a}
h1{font-size:17px;margin:0;letter-spacing:.4px}
.small{font-size:11px;color:#7d90ad}
.card{background:#131d2e;border:1px solid #1f2c42;border-radius:16px;padding:15px;margin-bottom:12px}
label{display:block;font-size:11px;color:#8ba0bd;margin-bottom:6px;text-transform:uppercase;letter-spacing:.6px}
textarea,input,select{width:100%;background:#0d1626;border:1px solid #24334c;border-radius:11px;color:#e8eef8;padding:12px;font-size:14px;font-family:inherit}
textarea{min-height:74px;resize:vertical}
.row{display:flex;gap:8px;margin-top:10px;flex-wrap:wrap}
button{border:0;border-radius:11px;padding:12px 14px;font-size:14px;font-weight:600;color:#fff;background:#2f6df6;flex:1;min-width:110px}
button.ghost{background:#1b2740;color:#b9c9e0}
button.mic{background:#1b2740;flex:0 0 auto;min-width:52px}
button.rec{background:#c0392b}
button.warn{background:#8a5a00}
.agent{display:flex;align-items:center;justify-content:space-between;gap:10px;padding:9px 0;border-bottom:1px solid #1b273c}
.agent:last-child{border-bottom:0}
.pill{font-size:10px;padding:3px 8px;border-radius:99px;background:#1b2740;color:#9fb4d0}
.pill.on{background:#12351f;color:#5fe3a1}
.pill.pause{background:#3a2a12;color:#ffbe5c}
.steps{margin-top:6px}
.step{display:flex;gap:10px;padding:8px 0;border-bottom:1px solid #1b273c;font-size:13px}
.step:last-child{border-bottom:0}
.n{width:22px;height:22px;border-radius:7px;background:#1b2740;color:#9fb4d0;font-size:11px;display:flex;align-items:center;justify-content:center;flex:0 0 auto}
.ok{color:#5fe3a1}.err{color:#ff8080}
img.cap{width:100%;border-radius:11px;margin-top:8px;border:1px solid #24334c;display:block}
.ord{border:1px solid #1f2c42;border-radius:13px;padding:11px;margin-bottom:10px;background:#101a29}
.ord h3{margin:0 0 4px;font-size:13px;font-weight:600}
</style></head><body>
<header>
<div class="logo"><div class="dot" id="dot"></div><h1>Visor</h1></div>
<div class="small" id="who">—</div>
</header>
<div class="card">
<label>Petición</label>
<textarea id="prompt" placeholder="Ejemplo: abre el bloc de notas, escribe la factura F-1002 con total 1,234.56 y guarda una captura"></textarea>
<div class="row">
<button class="mic" id="mic" title="Dictar">🎙</button>
<select id="agent" style="flex:2"></select>
</div>
<div class="row">
<button class="ghost" id="cap">Solo capturar</button>
<button id="run">Ejecutar</button>
</div>
</div>
<div class="card">
<label>Máquinas</label>
<div id="agents"><div class="small">Buscando agentes…</div></div>
</div>
<div class="card">
<label>Ejecuciones</label>
<div id="orders"><div class="small">Sin ejecuciones todavía.</div></div>
</div>
`;
