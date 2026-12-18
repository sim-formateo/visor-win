export const TEMA = `<script>(function(){var t=localStorage.getItem('visor-tema')||(window.matchMedia('(prefers-color-scheme: light)').matches?'claro':'obscuro');document.documentElement.setAttribute('data-tema',t);})();</script>`;
export const CSS = `<style>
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
