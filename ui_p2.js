export const P_JS = `<script>
let STATE={agents:[],orders:[]};
const $=id=>document.getElementById(id);
async function load(){
const r=await fetch('/api/state');
if(r.status===401){location.href='/';return;}
STATE=await r.json();
render();
}
function render(){
const on=STATE.agents.filter(a=>a.online).length;
$('dot').style.background = on? '#37d67a':'#8a5a00';
$('who').textContent = on? (on+' en línea'):'sin agentes';
const sel=$('agent'), cur=sel.value;
sel.innerHTML=STATE.agents.map(a=>'<option value="'+a.id+'">'+a.name+(a.online?'':' (offline)')+'</option>').join('') || '<option value="">sin máquinas</option>';
if(cur) sel.value=cur;
$('agents').innerHTML = STATE.agents.length? STATE.agents.map(a=>
'<div class="agent"><div><div style="font-size:13px">'+a.name+'</div><div class="small">'+a.os+'</div></div>'+
'<div style="display:flex;gap:6px;align-items:center">'+
'<span class="pill '+(a.paused?'pause':(a.online?'on':''))+'">'+(a.paused?'en pausa':(a.online?'en línea':'offline'))+'</span>'+
'<button class="'+(a.paused?'ghost':'warn')+'" style="min-width:0;padding:7px 10px;font-size:12px" onclick="pausar(\\''+a.id+'\\','+(!a.paused)+')">'+(a.paused?'Reanudar':'Pausar')+'</button>'+
'</div></div>').join('') : '<div class="small">Ninguna máquina conectada.</div>';
$('orders').innerHTML = STATE.orders.length? STATE.orders.slice(0,6).map(o=>{
const st=o.steps.map(s=>'<div class="step"><div class="n">'+s.n+'</div><div><div>'+s.text+'</div>'+
(s.cap?'<img class="cap" src="/cap/'+s.cap+'">':'')+'</div></div>').join('');
return '<div class="ord"><h3>'+o.action+' <span class="pill '+(o.status==='done'?'on':'')+'">'+o.status+'</span></h3>'+
'<div class="small">'+(o.prompt||o.params||'')+'</div><div class="steps">'+st+'</div></div>';
}).join('') : '<div class="small">Sin ejecuciones todavía.</div>';
}
async function pausar(id,val){
await fetch('/api/pause',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:id,paused:val})});
load();
}
async function lanzar(action,params){
const agent=$('agent').value;
if(!agent){alert('No hay máquina conectada');return;}
const r=await fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},
body:JSON.stringify({agent,action,params,prompt:$('prompt').value})});
if(!r.ok){const e=await r.json().catch(()=>({}));alert(e.error||'no se pudo enviar');return;}
load();
}
$('run').onclick=()=>lanzar('peticion',$('prompt').value);
$('cap').onclick=()=>lanzar('capturar','');
let rec=null;
$('mic').onclick=()=>{
const SR=window.SpeechRecognition||window.webkitSpeechRecognition;
if(!SR){alert('Este navegador no dicta. En iPhone usa el micrófono del teclado.');return;}
if(rec){rec.stop();rec=null;$('mic').classList.remove('rec');return;}
rec=new SR();rec.lang='es-MX';rec.interimResults=true;rec.continuous=true;
rec.onresult=e=>{let t='';for(const r of e.results)t+=r[0].transcript;$('prompt').value=t;};
rec.onend=()=>{$('mic').classList.remove('rec');rec=null;};
rec.start();$('mic').classList.add('rec');
};
load(); setInterval(load, 3000);
</script></body></html>`;
