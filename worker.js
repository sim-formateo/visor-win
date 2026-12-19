import { json, getCookie, token, authed, listPrefix, getJSON, COOKIE } from "./lib.js";
import { LOGIN, PORTAL, ICON } from "./ui.js";
import { rutasAgente } from "./api.js";

// Version vieja del worker, sin desplegar. El hash de la clave ya no vive en el codigo:
// el worker del portal lo lee del secreto PASS_SHA.
const PASS_SHA = "";

export default {
  async fetch(req, env) {
    const p = new URL(req.url).pathname;
    const ra = await rutasAgente(p, req, env);
    if (ra) return ra;

    if (p === "/favicon.ico" || p === "/icon.png" || p === "/apple-touch-icon.png") {
      const bin = Uint8Array.from(atob(ICON), (c) => c.charCodeAt(0));
      return new Response(bin, { headers: { "content-type": "image/png", "cache-control": "public, max-age=86400" } });
    }
    if (p === "/health") return json({ ok: true, t: Date.now() });

    if (p === "/manifest.webmanifest") {
      return new Response(JSON.stringify({ name: "Visor", short_name: "Visor", start_url: "/", display: "standalone", background_color: "#0b1220", theme_color: "#0b1220", icons: [{ src: "/icon.png", sizes: "48x48", type: "image/png", purpose: "any" }] }), { headers: { "content-type": "application/manifest+json" } });
    }

    if (p === "/api/login" && req.method === "POST") {
      const b = await req.json().catch(() => ({}));
      const buf = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(String(b.pw || "")));
      const hex = [...new Uint8Array(buf)].map((x) => x.toString(16).padStart(2, "0")).join("");
      if (hex !== PASS_SHA) return json({ ok: false, error: "clave incorrecta" }, 401);
      const t = token();
      await env.VISOR.put("sess:" + t, "1", { expirationTtl: 2592000 });
      return json({ ok: true }, 200, { "set-cookie": COOKIE + "=" + t + "; Path=/; HttpOnly; Secure; SameSite=Lax; Max-Age=2592000" });
    }
    if (p === "/api/logout" && req.method === "POST") {
      const t = getCookie(req, COOKIE);
      if (t) await env.VISOR.delete("sess:" + t);
      return json({ ok: true }, 200, { "set-cookie": COOKIE + "=; Path=/; Max-Age=0" });
    }

    if (p === "/api/state" && req.method === "GET") {
      if (!(await authed(req, env))) return json({ error: "no autorizado" }, 401);
      const agents = [];
      for (const k of await listPrefix(env, "agent:")) {
        const a = await getJSON(env, k, null);
        if (a) agents.push({ ...a, online: Date.now() - a.last < 45000 });
      }
      const orders = [];
      const ks = await listPrefix(env, "order:");
      for (const k of ks.slice(-12)) {
        const o = await getJSON(env, k, null);
        if (o) orders.push(o);
      }
      orders.sort((a, b) => b.created - a.created);
      return json({ agents, orders, now: Date.now() });
    }

    if (p === "/api/order" && req.method === "POST") {
      if (!(await authed(req, env))) return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const agent = String(b.agent || ""), action = String(b.action || "").slice(0, 40);
      if (!agent || !action) return json({ error: "falta agente o accion" }, 400);
      const id = "o" + Date.now().toString(36) + Math.random().toString(36).slice(2, 6);
      const ord = { id, agent, action, params: String(b.params || "").slice(0, 500), prompt: String(b.prompt || "").slice(0, 800), status: "queued", created: Date.now(), steps: [] };
      await env.VISOR.put("order:" + id, JSON.stringify(ord), { expirationTtl: 86400 });
      await env.VISOR.put("pending:" + agent, id, { expirationTtl: 3600 });
      return json({ ok: true, order: ord });
    }

    if (p === "/api/pause" && req.method === "POST") {
      if (!(await authed(req, env))) return json({ error: "no autorizado" }, 401);
      const b = await req.json().catch(() => ({}));
      const id = String(b.agent || "");
      const a = (await getJSON(env, "agent:" + id, null)) || { id, name: id, last: 0 };
      a.paused = b.paused === true;
      await env.VISOR.put("agent:" + id, JSON.stringify(a), { expirationTtl: 86400 });
      return json({ ok: true, paused: a.paused });
    }

    if (p === "/" || p === "/index.html") {
      return new Response((await authed(req, env)) ? PORTAL : LOGIN, { headers: { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" } });
    }
    return new Response("no encontrado", { status: 404 });
  },
};
