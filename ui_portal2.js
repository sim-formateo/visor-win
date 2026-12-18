export const P2 = `<script>
var STATE={agents:[],orders:[]};
function $(i){return document.getElementById(i)}
function pintarTema(){var t=document.documentElement.getAttribute("data-tema")||"obscuro";$("btnTema").textContent=(t==="obscuro")?"\u263E":"\u2600"}
$("btnTema").onclick=function(){var t=(document.documentElement.getAttribute("data-tema")==="obscuro")?"claro":"obscuro";document.documentElement.setAttribute("data-tema",t);localStorage.setItem("visor-tema",t);pintarTema()};
pintarTema();
if(window.visualViewport){window.visualViewport.addEventListener("resize",function(){var st=window.navigator.standalone===true||window.matchMedia("(display-mode: standalone)").matches;if(!st){var d=Math.max(0,(window.innerHeight-window.visualViewport.height));document.documentElement.style.setProperty("--extra",(24+d>60?60:24+d)+"px")}})}
async function load(){var r=await fetch("/api/state");if(r.status===401){location.href="/";return}STATE=await r.json();render()}
function render(){var on=STATE.agents.filter(function(a){return a.online}).length;$("punto").style.background=on?"var(--ok)":"var(--warn)";$("estado").textContent=on?(on+" en línea"):"sin agentes";
var sel=$("agent"),cur=sel.value;
sel.innerHTML=STATE.agents.length?STATE.agents.map(function(a){return "<option value=\""+a.id+"\">"+a.name+(a.online?"":" (offline)")+"</option>"}).join(""):"<option value=\"\">sin máquinas</option>";
if(cur)sel.value=cur;
$("agents").innerHTML=STATE.agents.length?STATE.agents.map(function(a){return "<div class=\"maq\"><div style=\"min-width:0\"><div style=\"font-size:13px\">"+a.name+"</div><div class=\"small\">"+(a.os||"")+"</div></div><div style=\"display:flex;gap:6px;align-items:center\"><span class=\"pill "+(a.paused?"pausa":(a.online?"on":""))+"\">"+(a.paused?"en pausa":(a.online?"en línea":"offline"))+"</span><button class=\"pill\" style=\"border:0;padding:7px 10px;font-size:12px\" onclick=\"pausar('"+a.id+"',"+(!a.paused)+")\">"+(a.paused?"Reanudar":"Pausar")+"</button></div></div>"}).join(""):"<div class=\"small\">Ninguna máquina conectada.</div>";
$("orders").innerHTML=STATE.orders.length?STATE.orders.map(function(o){var st=(o.steps||[]).map(function(s){return "<div class=\"step\"><div class=\"n\">"+s.n+"</div><div style=\"min-width:0\"><div>"+s.text+"</div>"+(s.cap?"<img class=\"cap\" src=\"/cap/"+s.cap+"\">":"")+"</div></div>"}).join("");return "<div class=\"ord\"><h3><span>"+o.action+"</span><span class=\"pill "+(o.status==="done"?"on":"")+"\">"+o.status+"</span></h3><div class=\"small\">"+(o.prompt||"")+"</div>"+st+"</div>"}).join(""):"<div class=\"small\">Sin ejecuciones todavía.</div>"}
async function pausar(id,v){await fetch("/api/pause",{method:"POST",headers:{"content-type":"application/json"},body:JSON.stringify({agent:id,paused:v})});load()}
async function lanzar(accion){var a=$("agent").value;if(!a){alert("No hay máquina conectada");return}
var r=await fetch("/api/order",{method:"POST",headers:{"content-type":"application/json"},body:JSON.stringify({agent:a,action:accion,prompt:$("prompt").value})});
if(!r.ok){alert("No se pudo enviar");return}load()}
$("run").onclick=function(){lanzar("peticion")};
$("cap").onclick=function(){lanzar("capturar")};
var rec=null;
$("mic").onclick=function(){var SR=window.SpeechRecognition||window.webkitSpeechRecognition;if(!SR){alert("Este navegador no dicta. En iPhone usa el micrófono del teclado.");return}
if(rec){rec.stop();rec=null;$("mic").classList.remove("rec");return}
rec=new SR();rec.lang="es-MX";rec.interimResults=true;rec.continuous=true;
rec.onresult=function(e){var t="";for(var i=0;i<e.results.length;i++)t+=e.results[i][0].transcript;$("prompt").value=t};
rec.onend=function(){$("mic").classList.remove("rec");rec=null};rec.start();$("mic").classList.add("rec")};
load();setInterval(load,10000);
</script></body></html>
`;
