import { P_HTML } from "./ui_p.js";
import { P_JS } from "./ui_p2.js";
export const ICON = "iVBORw0KGgoAAAANSUhEUgAAALQAAAC0CAYAAAA9zQYyAAAEiElEQVR42u3du1HrUBSFYekMOSEN0AAJbRBQD3OHoR4C2iChARogpAJufh9gy7K0H98fwsBI+/xaXrJkeZ6CcHl1/TUhLZ8f73OE7ZgJjEqCzyRGJblnEqOS3DORUUnsmcioJPYgM/ZkbWdmIqNSWg8yo1JaDzKjktQzkVGpggwyo1JaDzKjktSDzKgk9TAuVGKsfYQAe6b0IDMqST3IjEpS69Do0aGlMzKm9CAzKkmtcqB25ZDOyJzSEhp1E1o6I3tKS2jU7tBACaHVDVSoHRIaKgcQWmh1A1Vqh4SGygEQGtiAWX+GhAYIDRAaIDQIDRAaIDRAaIDQIDRAaIDQAKEBQoPQAKEBQgOEBggNQgOEBggNEBr4iwsjOI2714fV/+fL7ZPBLsSDZnYQlvCEbiku0QndSmCCNxe6g8Td5S4vdGeJO8pdUmgS95W7lNB7iHwOIarsB6EDLn7Ehe64z+WFdkHDPMoIvcbidTjr7zinVEKfukCdLzx0mV0KoU9ZDFfPes0zvNBLhk/ivvMNLfSxw4406EO2Pdv2ZpA6pNBZh1vhpTy72OGEPmagFUSusE+RpB5kjiPzOf7fFgdWpFsNwiT0oUPJ3Dsrnw9E2eZhYDGTNFLqHTr3CNuc4kOyL7dPrWSOKnWGt0NHdDmiDXFryaLdCvvTeuy9vYPM8eUidYHKQebcUu/FhQU6L883v/762f3bY/n9vnt92EX6kAldIZ2fb379U+affielEwpdPZ0PlXWJ1NlSun1CZ79T7lhJs0sdbb1Gh6N2q+1dKucxf1d5fuUS2n3MUrrkSWGHqtGtTxMaIDQIDRAaIHRpTr2c3eFyeDuhPTU0J5HWbXOhs73XfMz2Lk3ZY/6u8vxKVo7sKX2s1NmrRrT1Gh2O2qhSV+/Nbh8NetQvWZj7t8f/Cvvd7zIFQcRX04s9JelwEtj13Yu9Dr6wb9u5mV06pxM6+ieIo0iVTeY9t3dEl6S71GQuUjn+HGLGJwlVkjnaGoQWOtOjpraSzbPtlhHqcbqePpp336Jsc9qPYGV87CyZmyX0Ulk9wd/sQwtdYbi+Y4XQq6WeT4/3na/vKSRxqXn6JlkSl5qd7/omcak5pRR6rcWqJLl5JBf6nAsZfVE77nMbobdc6K0Wv8p+EDqxEFmpdi5RUmhy9z0hLi80uetL3FbobnJ3fN+9rdAVBXdVlNApRScuoVMJT1hCA9M0eZwuCA0QGiA0QGgQGiA0QGiA0AChQWiA0AChAUIDhAahAUIDhAYIDRAahAYIDews9OfH+2wMqMDnx/ssoaFyAIQGthJaj0aF/iyhoXIAKYRWO5C9bkhoqBxAGqHVDmSuGxIa9SuHlEbWdJbQ6HFSKKWRMZ2/TWhSI5vMKgd6VA4pjYzpfFBCkxpZZD64cpAaGWTWodGrQ0tpZErnoxOa1Igs86LKQWpElXmapukkOS+vrr+MHRFEXuWkUFojkswnC01qRJL55MqhgiCKyKsltLRGJGfOJqC0xh7hd/ZEJTa2fBXftCKQm8TnZrfOS24SlxKa4AQ+B78BUKJnr08M9SsAAAAASUVORK5CYII=";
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
