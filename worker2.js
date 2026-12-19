import { LOGIN, PORTAL } from "./ui2.js";
import { rutasAgente } from "./api2.js";
import { json, estado } from "./lib2.js";
import { manejarBuzon } from "./buzon.js";

const COOKIE = "vses";
// El hash de la clave del panel vive en el secreto PASS_SHA del worker, no en el codigo.
const PASS_SHA = "";
const K = (env) => env.VISOR;

function cookie(req) {
  const m = (req.headers.get("cookie") || "").match(new RegExp("(?:^|; )" + COOKIE + "=([^;]+)"));
  return m ? m[1] : null;
}
async function sha(t) {
  const b = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(t));
  return [...new Uint8Array(b)].map((x) => x.toString(16).padStart(2, "0")).join("");
}
async function auth(req, env) {
  const t = cookie(req);
  return t ? (await K(env).get("sess:" + t)) === "1" : false;
}

// Une la orden inmutable con lo que el agente fue reportando.
async function juntar(kv, id) {
  const base = await kv.get("ord:" + id, "json");
  if (!base) return null;
  const paso = (await kv.get("paso:" + id, "json")) || { status: base.status, steps: [] };
  return { ...base, status: paso.status || base.status, steps: paso.steps || [] };
}

// Cuando la cuota gratuita de KV se agota, el portal no tira un 500 crudo:
// dice en espanol que esta en modo limitado y cuando se restablece.
const LIMITE = `<!doctype html><html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Visor - modo limitado</title>
<style>body{margin:0;background:#0b1220;color:#e8eef9;font-family:system-ui,Segoe UI,Roboto,sans-serif;display:flex;min-height:100vh;align-items:center;justify-content:center;padding:24px}
.caja{max-width:460px;background:#121a29;border:1px solid rgba(255,255,255,.12);border-radius:16px;padding:24px}
h1{font-size:20px;margin:0 0 10px}p{margin:0 0 10px;color:rgba(255,255,255,.7);line-height:1.5;font-size:15px}
b{color:#fff}</style></head><body><div class="caja">
<h1>El portal esta en modo limitado</h1>
<p>Se agoto la cuota gratuita de este mes del servicio donde guardo el estado.</p>
<p>Se restablece el <b>sabado a las 18:00</b>. Hasta entonces el portal puede no cargar o tardar; las ordenes que mandes pueden no llegar.</p>
<p>La maquina sigue encendida y el agente sigue trabajando: lo que se detiene es el portal, no el.</p>
</div></body></html>`;

export default {
  async fetch(req, env) {
    // El buzón va primero: devuelve null fuera de /buzon/* y nunca tumba al portal.
    try { const b = await manejarBuzon(req, env); if (b) return b; } catch (e) { }
    try { return await this.manejar(req, env); }
    catch (e) {
      const msg = String((e && e.message) || e);
      try { console.log("portal error: " + msg); } catch (x) { }
      const esCuota = /429|quota|limit|exceeded/i.test(msg);
      const cuerpo = esCuota ? LIMITE : LIMITE;
      return new Response(cuerpo, { status: 503, headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
    }
  },
  async manejar(req, env) {
    const u = new URL(req.url), p = u.pathname;
    const kv = K(env);

    if (p.startsWith("/icon") || p === "/favicon.ico") {
      const n = p.includes("512") ? "512" : p.includes("192") ? "192" : (p.includes("32") || p === "/favicon.ico") ? "32" : "180";
      const b64 = await kv.get("icon:" + n);
      if (!b64) return new Response("sin icono", { status: 404 });
      const bin = Uint8Array.from(atob(b64), (c) => c.charCodeAt(0));
      return new Response(bin, { headers: { "content-type": p === "/favicon.ico" ? "image/x-icon" : "image/png", "cache-control": "public, max-age=86400" } });
    }
    if (p === "/health") return json({ ok: true });

    if (p === "/manifest.webmanifest") {
      return new Response(JSON.stringify({
        name: "Visor", short_name: "Visor", start_url: "/", display: "standalone",
        background_color: "#0b1220", theme_color: "#0b1220",
        icons: [
          { src: "/icon-192.png", sizes: "192x192", type: "image/png", purpose: "any" },
          { src: "/icon-512.png", sizes: "512x512", type: "image/png", purpose: "any" },
          { src: "/icon-512.png", sizes: "512x512", type: "image/png", purpose: "maskable" }
        ]
      }), { headers: { "content-type": "application/manifest+json" } });
    }

    if (p === "/api/login" && req.method === "POST") {
      const b = await req.json().catch(() => ({}));
      const passSha = String((env && env.PASS_SHA) || "").trim().toLowerCase();
      if (!passSha || (await sha(String(b.pw || ""))) !== passSha) return json({ ok: false, error: "clave incorrecta" }, 401);
      const t = [...crypto.getRandomValues(new Uint8Array(16))].map((x) => x.toString(16).padStart(2, "0")).join("");
      await kv.put("sess:" + t, "1", { expirationTtl: 2592000 });
      return json({ ok: true }, 200, { "set-cookie": COOKIE + "=" + t + "; Path=/; HttpOnly; Secure; SameSite=Lax; Max-Age=2592000" });
    }

    if (p === "/api/state") {
      if (!(await auth(req, env))) return json({ error: "no autorizado" }, 401);
      const e = await estado(env);
      const now = Date.now();
      const agents = [];
      // El bloque de estado se escribe cada 15 minutos (cuota), pero el agente sondea
      // cada 5 segundos: la ultima vez que se le vio se guarda en memoria del worker y
      // se usa para mostrarlo fresco, sin escribir nada en KV.
      const visto = globalThis.__vistoVisor || {};
      const BLOQUEADAS = ["pc-c4deac549a"];
      for (const a of Object.values(e.agents || {})) {
        if (BLOQUEADAS.indexOf(a.id) >= 0) continue;
        const ultimo = Math.max(Number(a.last || 0), Number(visto[a.id] || 0));
        if (!(now - ultimo < 1800000)) continue;
        const lg = (await kv.get("log:" + a.id, "json")) || [];
        agents.push({ ...a, last: ultimo, online: now - ultimo < 180000, log: lg.slice(-6) });
      }
      const ids = (await kv.get("ultimas", "json")) || [];
      const orders = [];
      for (const id of ids.slice(0, 4)) {
        const o = await juntar(kv, id);
        if (!o) continue;
        if (o.status === "queued" && now - Number(o.created || 0) > 600000) continue;
        if (o.status === "queued" && now - Number(o.created || 0) > 60000) {
          o.status = "vencida";
          o.steps = (o.steps || []).concat([{ n: 0, text: "venció sin entregarse: la máquina no la recogió en un minuto", status: "error", at: now }]);
        }
        orders.push(o);
      }
      return json({ agents, orders, now });
    }


function sinAcentos(t) {
  return String(t || "").toLowerCase()
    .replace(/[\u00e1\u00e0\u00e4]/g, "a").replace(/[\u00e9\u00e8\u00eb]/g, "e")
    .replace(/[\u00ed\u00ec\u00ef]/g, "i").replace(/[\u00f3\u00f2\u00f6]/g, "o")
    .replace(/[\u00fa\u00f9\u00fc]/g, "u").replace(/\u00f1/g, "n")
    .replace(/\s+/g, " ").trim();
}

function limpiarApp(t) {
  let a = sinAcentos(t);
  a = a.replace(/^(el|la|los|las|un|una)\s+/, "");
  a = a.replace(/^(programa|aplicacion|app)\s+/, "");
  return a.trim();
}

// convierte una instruccion en lenguaje natural en una lista de pasos
function planificar(texto) {
  const t = sinAcentos(texto);
  const pasos = [];
  if (!t) return pasos;
  const m = t.match(/^(abre|abrir|abreme|lanza|lanzar|inicia|iniciar)\s+(.+)$/);
  let resto = t;
  if (m) {
    let cuerpo = m[2];
    let app = cuerpo;
    const corte = cuerpo.search(/\s+y\s+/);
    if (corte > 0) { app = cuerpo.slice(0, corte); resto = cuerpo.slice(corte + 3); }
    else resto = "";
    pasos.push({ tipo: "abrir", app: limpiarApp(app) });
  }
  const trozos = resto ? resto.split(/\s+y\s+/) : [];
  for (const trozo of trozos) {
    const x = trozo.trim();
    if (!x) continue;
    if (/^(escribe|escribir|escribeme|pon|teclea|redacta)\b/.test(x)) {
      const texto2 = x.replace(/^(escribe|escribir|escribeme|pon|teclea|redacta)\s+/, "").replace(/^(el|un)\s+texto\s+/, "").replace(/^que\s+diga\s+/, "").replace(/^"/, "").replace(/"$/, "");
      pasos.push({ tipo: "uia_escribir", texto: texto2 });
      continue;
    }
    if (/^(pulsa|pulsar|presiona|presionar|toca|tocar|haz clic en|da clic en|click en)\b/.test(x)) {
      const nombre = x.replace(/^(pulsa|pulsar|presiona|presionar|toca|tocar|haz clic en|da clic en|click en)\s+/, "").replace(/^(el|la|los|las|un|una)\s+(boton|bot\u00f3n|opcion|opci\u00f3n)\s+/, "").replace(/^(boton|bot\u00f3n|opcion|opci\u00f3n)\s+/, "").replace(/^"/, "").replace(/"$/, "");
      pasos.push({ tipo: "uia_pulsar", nombre: nombre });
      continue;
    }
    if (/dibuja|dibujar|traza|trazar/.test(x) && /circulo|redondo|elipse/.test(x)) {
      pasos.push({ tipo: "uia_pulsar", nombre: "Elipse" });
      pasos.push({ tipo: "arrastrar_en", elemento: "", x1: 30, y1: 30, x2: 70, y2: 70 });
      continue;
    }
    if (/^espera\b/.test(x)) {
      const n = parseInt(x.replace(/[^0-9]/g, ""), 10);
      pasos.push({ tipo: "esperar", ms: isNaN(n) ? 1000 : Math.min(n * 1000, 10000) });
      continue;
    }
    if (/^(teclas|atajo|combina)/.test(x)) {
      pasos.push({ tipo: "teclas", teclas: x.replace(/^(teclas|atajo|combina)\s+/, "") });
      continue;
    }
    if (/^(guarda|guardar|salva)/.test(x)) { pasos.push({ tipo: "teclas", teclas: "ctrl+g" }); continue; }
    if (/^(cierra|cerrar)/.test(x)) { pasos.push({ tipo: "teclas", teclas: "alt+f4" }); continue; }
  }
  return pasos;
}

    if (p === "/api/order" && req.method === "POST") {
      if (!(await auth(req, env))) return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const ag = String(b.agent || ""), ac = String(b.action || "peticion").slice(0, 30);
      if (!ag) return json({ error: "falta agente" }, 400);
      const id = "o" + Date.now().toString(36);
      const textoOrden = String(b.prompt || "").slice(0, 600);
      const ord = { id, agent: ag, action: ac, prompt: textoOrden, status: "queued", created: Date.now() };
      if (ac === "peticion" || ac === "plan") {
        // Si el plan viene ya armado (por ejemplo una receta con sus pasos y su
        // estado esperado), se respeta tal cual: el portal no lo reescribe.
        const pedidos = Array.isArray(b.pasos) && b.pasos.length ? b.pasos : null;
        const clave = "receta:" + sinAcentos(textoOrden).slice(0, 120);
        let pasos = pedidos || (await kv.get(clave, "json"));
        if (!pasos || !pasos.length) {
          pasos = planificar(textoOrden);
          if (pasos.length) await kv.put(clave, JSON.stringify(pasos), { expirationTtl: 2592000 });
        }
        ord.pasos = pasos;
        // De que orden salio este plan. El agente lo compara con el texto que le llega
        // y se niega a ejecutar un plan que no corresponde a la orden nueva.
        ord.pasosDe = textoOrden;
        ord.action = "plan";
      }
      // Si la maquina no da senal, la orden nace sabiendo que no hay a quien entregarla.
      try {
        const est = await estado(env);
        const maq = (est.agents || {})[ag] || null;
        const viva = maq && Date.now() - Number(maq.last || 0) < 180000;
        if (!viva) {
          ord.status = "vencida";
          ord.steps = [{ n: 0, text: "no se entregó: la máquina está sin conexión", status: "error", at: Date.now() }];
        }
      } catch (e) { }
      await kv.put("ord:" + id, JSON.stringify(ord), { expirationTtl: 21600 });
      const prev = (await kv.get("ultimas", "json")) || [];
      await kv.put("ultimas", JSON.stringify([id, ...prev].slice(0, 6)));
      let libre = true;
      const pend = await kv.get("pend:" + ag);
      if (pend) {
        const oP = await kv.get("ord:" + pend, "json");
        const pP = await kv.get("paso:" + pend, "json");
        const viva = oP && !(pP && pP.status && pP.status !== "queued" && pP.status !== "running");
        libre = !viva;
      }
      if (libre) await kv.put("pend:" + ag, id, { expirationTtl: 3600 });
      return json({ ok: true, order: ord, en_cola: !libre });
    }

    if (p === "/api/olvidar" && req.method === "POST") {
      if (!(await auth(req, env))) return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const id = String(b.agent || "");
      const e = await estado(env);
      if (id && (e.agents || {})[id]) { delete e.agents[id]; await kv.put("estado", JSON.stringify(e)); }
      return json({ ok: true });
    }

    if (p === "/api/pause" && req.method === "POST") {
      if (!(await auth(req, env))) return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const e = await estado(env);
      const a = (e.agents || {})[b.agent] || { id: b.agent, name: b.agent, last: 0 };
      a.paused = b.paused === true;
      e.agents[b.agent] = a;
      await kv.put("estado", JSON.stringify(e));
      return json({ ok: true });
    }

    const ra = await rutasAgente(p, req, env);
    if (ra) return ra;

    if (p === "/" || p === "/index.html") {
      return new Response((await auth(req, env)) ? PORTAL : LOGIN, { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
    }

    return new Response("no encontrado", { status: 404 });
  }
};
