// aprender.js — aprender de un video: rutas dentro del worker del portal.
//
// Uso en worker2.js (dos lineas, arriba y en manejar()):
//   import { manejarAprender } from "./aprender.js";
//   const ra = await manejarAprender(req, env, { auth, json, estado }); if (ra) return ra;
// Va antes de `const ra = await rutasAgente(...)` para que /a/aprender no caiga en 404.
//
// Lo que hace:
//   - POST /a/aprender           el Visor manda la receta que aprendio de un video
//   - GET  /api/aprender         lista de lo aprendido (para pintarlo)
//   - POST /api/aprender/borrar  quitar una receta aprendida
//   - POST /api/video            crear la orden "aprende de este video <url>"
//   - POST /api/aprender/usar    crear la orden "usa la receta aprendida <id>"
//   - GET  /aprender             pagina suelta, por si el panel todavia no la integra
//
// El video no se sube aqui: la orden lleva un enlace que el Visor baja a su maquina.
// El archivo desde el iPhone (subirlo en pedazos) queda pendiente: necesita una tabla
// en D1 o un bucket, y eso lo hace quien lleve el despliegue.

const K_REC = "rec:";
const K_LISTA = "rec:lista";
const TOPE = 60;

function ahora() { return Date.now(); }

async function listaDeRecetas(kv) {
  const ids = (await kv.get(K_LISTA, "json")) || [];
  const salida = [];
  for (const id of ids.slice(0, TOPE)) {
    const r = await kv.get(K_REC + id, "json");
    if (!r) continue;
    salida.push({
      id: r.id, titulo: r.titulo || "", app: r.app || "", fuente: r.fuente || "",
      pasos: (r.pasos || []).length, origen: r.origen || "", aprendida: r.aprendida === true,
      probada: r.probada === true, fecha: r.fecha || 0,
    });
  }
  return salida;
}

async function crearOrden(kv, ag, ord) {
  const id = "o" + ahora().toString(36);
  const o = { id, agent: ag, action: ord.action || "aprender", prompt: String(ord.prompt || "").slice(0, 600), status: "queued", created: ahora() };
  if (ord.video) { o.video = String(ord.video).slice(0, 1000); o.videoNombre = String(ord.videoNombre || "").slice(0, 120); }
  if (ord.pasos) { o.pasos = ord.pasos; o.pasosDe = o.prompt; o.action = "plan"; }
  await kv.put("ord:" + id, JSON.stringify(o), { expirationTtl: 21600 });
  const prev = (await kv.get("ultimas", "json")) || [];
  await kv.put("ultimas", JSON.stringify([id, ...prev].slice(0, 6)));
  await kv.put("pend:" + ag, id, { expirationTtl: 3600 });
  return o;
}

export async function manejarAprender(req, env, ayudas) {
  const kv = env.VISOR;
  const { auth, json } = ayudas;
  const u = new URL(req.url);
  const p = u.pathname;
  const esAprender = p === "/a/aprender" || p.startsWith("/api/aprender") || p === "/api/video" || p === "/aprender";
  if (!esAprender) return null;

  // 1. El Visor manda lo que aprendio. Sin sesion: lo manda la maquina del usuario.
  if (p === "/a/aprender" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const r = b.receta || null;
    if (!r || !r.id) return json({ error: "sin receta" }, 400);
    r.fecha = ahora();
    r.order = String(b.order || "").slice(0, 40);
    await kv.put(K_REC + r.id, JSON.stringify(r), { expirationTtl: 60 * 60 * 24 * 180 });
    const ids = (await kv.get(K_LISTA, "json")) || [];
    await kv.put(K_LISTA, JSON.stringify([r.id, ...ids.filter((x) => x !== r.id)].slice(0, TOPE)));
    return json({ ok: true, id: r.id, pasos: (r.pasos || []).length });
  }

  if (!(await auth(req, env))) return json({ error: "no autorizado" }, 401);

  // 2. Lista y detalle.
  if (p === "/api/aprender" && req.method === "GET") {
    return json({ recetas: await listaDeRecetas(kv) });
  }
  if (p.startsWith("/api/aprender/") && req.method === "GET") {
    const id = decodeURIComponent(p.slice("/api/aprender/".length));
    const r = await kv.get(K_REC + id, "json");
    if (!r) return json({ error: "no existe" }, 404);
    return json({ receta: r });
  }

  // 3. Borrar.
  if (p === "/api/aprender/borrar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "");
    if (!id) return json({ error: "falta id" }, 400);
    await kv.delete(K_REC + id);
    const ids = (await kv.get(K_LISTA, "json")) || [];
    await kv.put(K_LISTA, JSON.stringify(ids.filter((x) => x !== id)));
    return json({ ok: true });
  }

  // 4. Usarla: es una orden normal, con la frase que el Visor ya entiende.
  if (p === "/api/aprender/usar" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || ""), ag = String(b.agent || "");
    if (!id || !ag) return json({ error: "faltan datos" }, 400);
    const r = await kv.get(K_REC + id, "json");
    if (!r) return json({ error: "no existe" }, 404);
    const o = await crearOrden(kv, ag, { prompt: "usa la receta aprendida " + id, action: "peticion" });
    return json({ ok: true, order: o });
  }

  // 5. Crear la orden de aprender de un video.
  if (p === "/api/video" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const url = String(b.url || "").trim();
    const ag = String(b.agent || "");
    const nombre = String(b.nombre || "").slice(0, 120);
    if (!ag) return json({ error: "falta la maquina" }, 400);
    if (!/^https?:\/\//i.test(url)) return json({ error: "el video tiene que ser un enlace http(s) que la máquina pueda bajar (mp4, webm, mov)" }, 400);
    const o = await crearOrden(kv, ag, {
      action: "aprender",
      prompt: "aprende de este video " + url + (nombre ? " " + nombre : ""),
      video: url, videoNombre: nombre,
    });
    return json({ ok: true, order: o });
  }

  // 6. Pagina suelta, por si el panel todavia no la integra.
  if (p === "/aprender") {
    return new Response(PAGINA, { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
  }
  return json({ error: "no encontrado" }, 404);
}

const PAGINA = `<!doctype html><html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<title>Visor - aprender de un video</title>
<style>
:root{color-scheme:dark}
body{margin:0;background:#0b1220;color:#e8eef9;font-family:system-ui,Segoe UI,Roboto,sans-serif;padding:20px 16px 40px}
h1{font-size:19px;margin:0 0 4px}
p.n{color:rgba(255,255,255,.6);font-size:14px;margin:0 0 18px}
.caja{background:#121a29;border:1px solid rgba(255,255,255,.12);border-radius:16px;padding:14px;margin:0 0 14px}
label{display:block;font-size:13px;color:rgba(255,255,255,.65);margin:0 0 6px}
input,select{width:100%;box-sizing:border-box;background:#0d1420;color:#e8eef9;border:1px solid rgba(255,255,255,.16);border-radius:10px;padding:11px 12px;font-size:16px}
button{margin-top:10px;width:100%;background:#2a6df4;color:#fff;border:0;border-radius:12px;padding:13px;font-size:16px;font-weight:600}
button.sec{background:#1b2536;border:1px solid rgba(255,255,255,.14);font-weight:500}
.rec{border-top:1px solid rgba(255,255,255,.08);padding:12px 0}
.rec:first-child{border-top:0}
.t{font-weight:600;font-size:15px}
.m{color:rgba(255,255,255,.55);font-size:13px;margin-top:3px}
ol{margin:8px 0 0 18px;padding:0;font-size:14px;color:rgba(255,255,255,.8)}
li{margin:3px 0}
</style></head><body>
<h1>Aprender de un video</h1>
<p class="n">Pega el enlace del video. El Visor lo baja a tu máquina, lee los cuadros con el modelo local y guarda los pasos como una receta que después puedes pedir por su nombre.</p>
<div class="caja">
  <label>Enlace del video (mp4, webm, mov)</label>
  <input id="url" placeholder="https://...">
  <label style="margin-top:12px">Nombre de la tarea (opcional)</label>
  <input id="nombre" placeholder="por ejemplo: sacar el reporte de ventas">
  <label style="margin-top:12px">Máquina</label>
  <select id="maq"></select>
  <button id="enviar">Aprender de este video</button>
  <div id="aviso" class="m"></div>
</div>
<div class="caja"><div class="t" style="margin-bottom:8px">Lo aprendido</div><div id="lista" class="m">cargando…</div></div>
<script>
async function estado(){ const r = await fetch('/api/state'); const d = await r.json(); return d; }
async function pintarMaquinas(){
  try{ const d = await estado(); const s=document.getElementById('maq'); s.innerHTML='';
    (d.agents||[]).forEach(a=>{ const o=document.createElement('option'); o.value=a.id; o.textContent=a.name||a.id; s.appendChild(o); });
    if(!(d.agents||[]).length) s.innerHTML='<option value="">sin máquina en línea</option>';
  }catch(e){}
}
async function pintarLista(){
  const c=document.getElementById('lista');
  try{
    const r=await fetch('/api/aprender'); const d=await r.json();
    const rs=d.recetas||[];
    if(!rs.length){ c.textContent='todavía no hay nada aprendido'; return; }
    c.innerHTML='';
    for(const x of rs){
      const det=await (await fetch('/api/aprender/'+encodeURIComponent(x.id))).json();
      const div=document.createElement('div'); div.className='rec';
      const pasos=((det.receta&&det.receta.pasos)||[]);
      div.innerHTML='<div class="t">'+x.titulo+'</div><div class="m">'+x.id+' · '+(x.pasos)+' pasos · '+x.origen+'</div>'+
        '<ol>'+pasos.map(p=>'<li>'+p.tipo+' '+(p.app||p.control||p.texto||p.teclas||'')+'</li>').join('')+'</ol>';
      const b1=document.createElement('button'); b1.className='sec'; b1.textContent='Usar ahora';
      b1.onclick=async()=>{ const m=document.getElementById('maq').value; if(!m) return;
        await fetch('/api/aprender/usar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:x.id,agent:m})});
        document.getElementById('aviso').textContent='mandada a la máquina: '+x.id; };
      const b2=document.createElement('button'); b2.className='sec'; b2.textContent='Borrar';
      b2.onclick=async()=>{ await fetch('/api/aprender/borrar',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({id:x.id})}); pintarLista(); };
      div.appendChild(b1); div.appendChild(b2); c.appendChild(div);
    }
  }catch(e){ c.textContent='no pude leer lo aprendido'; }
}
document.getElementById('enviar').onclick=async()=>{
  const url=document.getElementById('url').value.trim();
  const nombre=document.getElementById('nombre').value.trim();
  const m=document.getElementById('maq').value;
  const av=document.getElementById('aviso');
  if(!url){ av.textContent='falta el enlace'; return; }
  if(!m){ av.textContent='no hay máquina en línea'; return; }
  const r=await fetch('/api/video',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({url,agent:m,nombre})});
  const d=await r.json();
  av.textContent = d.ok ? 'orden creada: la máquina va a bajar el video y leerlo' : ('no se pudo: '+(d.error||''));
};
pintarMaquinas(); pintarLista();
</script></body></html>`;
