import { P_HTML } from "./ui_p.js";
import { P_JS } from "./ui_p2.js";
export const ICON = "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";
export const LOGIN = `<!doctype html>
<html lang="es"><head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
<title>Visor</title>
<meta name="theme-color" content="#0b1220">
<meta name="apple-mobile-web-app-capable" content="yes">
<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent">
<meta name="apple-mobile-web-app-title" content="Visor">
<link rel="manifest" href="/manifest.webmanifest">
<style>
html,body{height:100%;margin:0;background:#0b1220;color:#e8eef8;font-family:-apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,sans-serif}
.wrap{height:100%;display:flex;align-items:center;justify-content:center;padding:24px}
.card{width:100%;max-width:340px;background:#131d2e;border:1px solid #1f2c42;border-radius:18px;padding:26px}
h1{font-size:19px;margin:0 0 4px}
p.sub{margin:0 0 18px;color:#8ba0bd;font-size:12px}
input{width:100%;box-sizing:border-box;background:#0d1626;border:1px solid #24334c;border-radius:11px;color:#e8eef8;padding:13px;font-size:15px}
button{width:100%;margin-top:12px;background:#2f6df6;border:0;border-radius:11px;color:#fff;padding:13px;font-size:15px;font-weight:600}
.err{color:#ff8080;font-size:12px;height:16px;margin-top:10px}
</style></head><body>
<div class="wrap"><div class="card">
<h1>Visor</h1><p class="sub">Acceso al panel de agentes</p>
<input id="pw" type="password" placeholder="Clave de acceso" autocomplete="current-password">
<button id="go">Entrar</button>
<div class="err" id="err"></div>
</div></div>
<script>
async function entrar(){
const pw=document.getElementById('pw').value;
const r=await fetch('/api/login',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({pw})});
if(r.ok){location.href='/';}else{document.getElementById('err').textContent='Clave incorrecta';}
}
document.getElementById('go').onclick=entrar;
document.getElementById('pw').addEventListener('keydown',e=>{if(e.key==='Enter')entrar();});
</script></body></html>`;
export const PORTAL = P_HTML + P_JS;
