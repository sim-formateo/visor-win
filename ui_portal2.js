export const P2 = `<script>
var STATE={agents:[],orders:[]};
function $(i){return document.getElementById(i)}
function esc(t){return String(t==null?'':t).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;')}
function pintarTema(){var b=$('btnTema');if(!b)return;var t=document.documentElement.getAttribute('data-tema')||'obscuro';b.textContent=(t==='obscuro')?'\u263E':'\u2600'}
function conectarTema(){var b=$('btnTema');if(!b)return;b.onclick=function(){var t=(document.documentElement.getAttribute('data-tema')==='obscuro')?'claro':'obscuro';document.documentElement.setAttribute('data-tema',t);try{localStorage.setItem('visor-tema',t)}catch(e){}pintarTema()};pintarTema()}
function ajustarBarra(){if(!window.visualViewport)return;var st=window.navigator.standalone===true||window.matchMedia('(display-mode: standalone)').matches;if(st)return;var d=Math.max(0,window.innerHeight-window.visualViewport.height);var v=24+d;if(v>60)v=60;document.documentElement.style.setProperty('--extra',v+'px')}
async function load(){try{var r=await fetch('/api/state',{cache:'no-store'});if(r.status===401){location.href='/';return}if(r.status===429||r.status>=500){throw new Error('limite')}if(!r.ok){throw new Error('estado '+r.status)}STATE=await r.json();render()}catch(e){$('punto').style.background='var(--warn)';$('estado').textContent='sin conexion';if(String(e&&e.message)==='limite'){$('estado').textContent='modo limitado';$('agents').innerHTML='<div class="small">El portal esta en modo limitado: se agoto la cuota gratuita y se restablece el sabado a las 18:00. La maquina y el agente siguen trabajando; lo que no responde es el portal.</div>';$('orders').innerHTML='<div class="small">Sin ejecuciones nuevas por ahora.</div>';return}$('agents').innerHTML='<div class="small">No se pudo leer el estado del portal. Toca para reintentar.</div>';$('orders').innerHTML='<div class="small">Sin ejecuciones.</div>'}}
function agrupar(ls){
  var por={};
  for(var i=0;i<ls.length;i++){var a=ls[i];var k=String(a.name||a.id).toLowerCase();var p=por[k];
    if(!p||(a.last||0)>(p.last||0)){por[k]=a}}
  var out=[];for(var k2 in por){out.push(por[k2])}
  out.sort(function(x,y){return (y.last||0)-(x.last||0)});
  return out
}
function esCI(a){var n=String(a.name||'').toLowerCase();return n.indexOf('runner')>=0}
function render(){
  var todas=agrupar(STATE.agents||[]),ords=STATE.orders||[];
  var lista=todas.filter(function(a){return !esCI(a)});
  var pruebas=todas.filter(esCI);
  var on=lista.filter(function(a){return a.online}).length;
  $('punto').style.background=on?'var(--ok)':'var(--warn)';
  $('estado').textContent=on?(on+' en linea'):(lista.length?'ninguna en linea':'sin maquinas');
  var sel=$('agent'),cur=sel.value;
  if(lista.length){sel.innerHTML=lista.map(function(a){return '<option value="'+esc(a.id)+'">'+esc(a.name)+(a.online?'':' (sin conexión)')+'</option>'}).join('')}
  else{sel.innerHTML='<option value="">sin máquinas</option>'}
  if(cur){sel.value=cur}
  if(lista.length){
    $('agents').innerHTML=lista.map(function(a){
      var est=a.paused?'en pausa':(a.online?'en l\u00ednea':'sin conexi\u00f3n');
      var cls=a.paused?'pausa':(a.online?'on':'');
      var acc=a.paused?'Reanudar':'Pausar';
      var ses='';
      if(a.pantalla==='no'){ses='<span class="pill aviso">sin pantalla</span>'}
      else if(a.sesion==='bloqueada'){ses='<span class="pill aviso">sesion bloqueada</span>'}
      else if(a.sesion==='abierta'){ses='<span class="pill">sesion abierta</span>'}
      var olv=a.online?'':'<button class="pill btn-mini" data-olvidar="'+esc(a.id)+'">olvidar</button>';
      var act=a.online?'<button class="pill btn-mini" data-actualizar="'+esc(a.id)+'">Actualizar</button>':'';
      return '<div class="maq"><div style="min-width:0"><div style="font-size:13px">'+esc(a.name)+'</div><div class="small">'+esc(a.os||'')+(a.ver?' - v'+esc(a.ver):'')+'</div>'+(a.log&&a.log.length?'<div class="small" style="opacity:.65;font-size:11px">consola: '+esc(a.log[a.log.length-1].l)+'</div>':'')+'</div><div style="display:flex;gap:6px;align-items:center">'+ses+'<span class="pill '+cls+'">'+est+'</span>'+act+olv+'<button class="pill btn-mini" data-pausar="'+esc(a.id)+'" data-valor="'+(a.paused?0:1)+'">'+acc+'</button></div></div>'
    }).join('');
    var bs=$('agents').querySelectorAll('[data-pausar]');
    for(var i=0;i<bs.length;i++){bs[i].onclick=function(){pausar(this.getAttribute('data-pausar'),this.getAttribute('data-valor')==='1')}}
    var acs=$('agents').querySelectorAll('[data-actualizar]');
    for(var m=0;m<acs.length;m++){acs[m].onclick=function(){actualizarMaquina(this.getAttribute('data-actualizar'))}}
    var os=$('agents').querySelectorAll('[data-olvidar]');
    for(var k=0;k<os.length;k++){os[k].onclick=function(){olvidar(this.getAttribute('data-olvidar'))}}
  }else{
    $('agents').innerHTML='<div class="small">'+(pruebas.length?'Ninguna de tus máquinas está conectada. Las '+pruebas.length+' que aparecen en el portal son máquinas de prueba del build y no reciben órdenes tuyas.':'Ninguna máquina conectada. Enciende el visor en la PC y espera unos segundos.')+'</div>';
  }
  var sel2=null;
  for(var j=0;j<lista.length;j++){if(lista[j].id===sel.value){sel2=lista[j]}}
  var sinPantalla=!!(sel2&&sel2.pantalla==='no');
  var bloq=sinPantalla||!!(sel2&&sel2.sesion==='bloqueada');
  $('cap').disabled=bloq;
  $('run').disabled=bloq;
  if(sinPantalla){$('estado').textContent='sin pantalla: reconecta el Escritorio Remoto o espera el traspaso a la consola'}
  else if(bloq){$('estado').textContent='sesion bloqueada: desbloquee la PC'}
  if(ords.length){
    $('orders').innerHTML=ords.map(function(o){
      var st=(o.steps||[]).map(function(s){var txt=String(s.text||'');if(txt.indexOf('Controlador no v')>=0||txt.indexOf('BitBlt')>=0){txt='sin pantalla: reconecta el Escritorio Remoto o espera el traspaso a la consola'}return '<div class="step"><div class="n">'+esc(s.n)+'</div><div style="min-width:0"><div>'+esc(txt)+'</div>'+(s.cap?'<div><img class="cap" src="/cap/'+esc(s.cap)+'"><div class="small" style="display:flex;gap:8px;margin-top:4px"><a class="pill btn-mini" href="/cap/'+esc(s.cap)+'" download="captura-'+esc(s.n)+'.jpg">guardar</a><button class="pill btn-mini" data-compartir="/cap/'+esc(s.cap)+'" data-n="'+esc(s.n)+'">compartir</button></div></div>':'')+'</div></div>'}).join('');
      var stTxt={'queued':'en espera','running':'ejecutando','done':'listo','error':'falló','vencida':'venció','ok':'listo'}[o.status]||esc(o.status);
      return '<div class="ord"><h3><span>'+esc(o.action)+'</span><span class="pill '+(o.status==='done'?'on':'')+'">'+stTxt+'</span></h3><div class="small">'+esc(o.prompt||'')+'</div>'+st+'</div>'
    }).join('')
  }else{
    $('orders').innerHTML='<div class="small">Sin ejecuciones todavia.</div>'
  }
}
async function olvidar(id){try{await fetch('/api/olvidar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:id})})}catch(e){}load()}
async function pausar(id,v){try{await fetch('/api/pause',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:id,paused:v})})}catch(e){}load()}
async function actualizarMaquina(id){
  if(!id)return;
  try{
    await fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:id,action:'actualizar',prompt:'buscar actualización desde el portal'})});
  }catch(e){alert('Sin conexión con el portal')}
  load()
}
function compartirCaptura(url,n){
  var nombre='captura-'+n+'.jpg';
  fetch(url).then(function(r){return r.blob()}).then(function(b){
    var f=new File([b],nombre,{type:'image/jpeg'});
    if(navigator.canShare&&navigator.canShare({files:[f]})){return navigator.share({files:[f],title:'captura'})}
    var a=document.createElement('a');a.href=URL.createObjectURL(b);a.download=nombre;a.click();
  }).catch(function(){alert('No se pudo compartir la captura')})
}
async function lanzar(accion){
  var a=$('agent').value;
  if(!a){alert('No hay maquina conectada');return}
  var b=$('run');b.disabled=true;
  try{
    var r=await fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:a,action:accion,prompt:$('prompt').value})});
    if(!r.ok){alert('No se pudo enviar la orden')}
  }catch(e){alert('Sin conexion con el portal')}
  b.disabled=false;
  load()
}
var rec=null;
function conectarBotones(){
  $('run').onclick=function(){lanzar('peticion')};
  $('cap').onclick=function(){lanzar('capturar')};
  $('mic').onclick=function(){
    var SR=window.SpeechRecognition||window.webkitSpeechRecognition;
    if(!SR){alert('Este navegador no dicta. En iPhone usa el microfono del teclado.');return}
    if(rec){rec.stop();rec=null;$('mic').classList.remove('rec');return}
    rec=new SR();rec.lang='es-MX';rec.interimResults=true;rec.continuous=true;
    rec.onresult=function(e){var t='';for(var i=0;i<e.results.length;i++){t+=e.results[i][0].transcript}$('prompt').value=t};
    rec.onend=function(){$('mic').classList.remove('rec');rec=null};
    rec.start();$('mic').classList.add('rec')
  };
  $('agents').onclick=function(){if(!STATE.agents||!STATE.agents.length){load()}};
  var cs=document.querySelectorAll('[data-compartir]');
  for(var c=0;c<cs.length;c++){cs[c].onclick=function(){compartirCaptura(this.getAttribute('data-compartir'),this.getAttribute('data-n'))}}
}
conectarTema();ajustarBarra();conectarBotones();load();setInterval(load,10000);

</script>`;
