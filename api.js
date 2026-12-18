import { json, getJSON } from "./lib.js";

export async function rutasAgente(p, req, env) {
  if (p === "/a/poll" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 64);
    if (!id) return json({ error: "sin id" }, 400);
    const now = Date.now();
    const prev = (await getJSON(env, "agent:" + id, {})) || {};
    const ag = { id, name: String(b.name || prev.name || id).slice(0, 64), os: String(b.os || prev.os || "").slice(0, 120), ver: String(b.ver || "").slice(0, 20), paused: b.paused === true || prev.paused === true, last: now };
    await env.VISOR.put("agent:" + id, JSON.stringify(ag), { expirationTtl: 86400 });
    const fin = now + 18000;
    while (Date.now() < fin) {
      const pend = await getJSON(env, "pending:" + id, null);
      if (pend) {
        const ord = await getJSON(env, "order:" + pend, null);
        if (ord && ord.status === "queued") {
          ord.status = "running"; ord.started = Date.now();
          await env.VISOR.put("order:" + ord.id, JSON.stringify(ord));
          await env.VISOR.delete("pending:" + id);
          return json({ order: ord, paused: ag.paused });
        }
        await env.VISOR.delete("pending:" + id);
      }
      await new Promise((r) => setTimeout(r, 1200));
    }
    return json({ order: null, paused: ag.paused });
  }

  if (p === "/a/step" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const ord = await getJSON(env, "order:" + b.order, null);
    if (!ord) return json({ error: "orden desconocida" }, 404);
    const st = { n: Number(b.n) || 0, total: Number(b.total) || 0, text: String(b.text || "").slice(0, 300), status: String(b.status || "ok").slice(0, 20), at: Date.now(), cap: null };
    if (b.png) {
      const key = "cap:" + ord.id + ":" + st.n;
      await env.VISOR.put(key, b.png, { expirationTtl: 86400 });
      st.cap = key;
    }
    ord.steps = (ord.steps || []).filter((s) => s.n !== st.n);
    ord.steps.push(st); ord.steps.sort((a, b2) => a.n - b2.n);
    if (b.done) { ord.status = String(b.status || "done"); ord.ended = Date.now(); }
    await env.VISOR.put("order:" + ord.id, JSON.stringify(ord));
    return json({ ok: true });
  }

  if (p.startsWith("/cap/") && req.method === "GET") {
    const b64 = await env.VISOR.get(p.slice(5));
    if (!b64) return new Response("sin captura", { status: 404 });
    const bin = Uint8Array.from(atob(b64), (c) => c.charCodeAt(0));
    return new Response(bin, { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
  }
  return null;
}
