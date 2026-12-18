import { LOGIN, PORTAL } from "./ui2.js";
import { rutasAgente } from "./api2.js";
import { json, estado } from "./lib2.js";

const COOKIE = "vses";
const PASS_SHA = "ac3585befd8e9f212b7666902e460162861d1eda32c6e0092ed6d0d5e8de95d1";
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

export default {
  async fetch(req, env) {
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
      if ((await sha(String(b.pw || ""))) !== PASS_SHA) return json({ ok: false, error: "clave incorrecta" }, 401);
      const t = [...crypto.getRandomValues(new Uint8Array(16))].map((x) => x.toString(16).padStart(2, "0")).join("");
      await kv.put("sess:" + t, "1", { expirationTtl: 2592000 });
      return json({ ok: true }, 200, { "set-cookie": COOKIE + "=" + t + "; Path=/; HttpOnly; Secure; SameSite=Lax; Max-Age=2592000" });
    }

    if (p === "/api/state") {
      if (!(await auth(req, env))) return json({ error: "no autorizado" }, 401);
      const e = await estado(env);
      const now = Date.now();
      const agents = [];
      for (const a of Object.values(e.agents || {})) {
        if (!(now - Number(a.last || 0) < 600000)) continue;
        const lg = (await kv.get("log:" + a.id, "json")) || [];
        agents.push({ ...a, online: now - a.last < 180000, log: lg.slice(-6) });
      }
      const ids = (await kv.get("ultimas", "json")) || [];
      const orders = [];
      for (const id of ids.slice(0, 4)) {
        const o = await juntar(kv, id);
        if (!o) continue;
        if (o.status === "queued" && now - Number(o.created || 0) > 600000) continue;
        orders.push(o);
      }
      return json({ agents, orders, now });
    }

    if (p === "/api/order" && req.method === "POST") {
      if (!(await auth(req, env))) return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const ag = String(b.agent || ""), ac = String(b.action || "peticion").slice(0, 30);
      if (!ag) return json({ error: "falta agente" }, 400);
      const id = "o" + Date.now().toString(36);
      const ord = { id, agent: ag, action: ac, prompt: String(b.prompt || "").slice(0, 600), status: "queued", created: Date.now() };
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
