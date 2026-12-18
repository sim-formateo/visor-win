import { json, estado } from "./lib2.js";

export async function rutasAgente(p, req, env) {
  const kv = env.VISOR;

  if (p === "/a/poll" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 64);
    if (!id) return json({ error: "sin id" }, 400);
    const pid = await kv.get("pend:" + id);
    const now = Date.now();
    const e0 = await estado(env);
    const prev = e0.agents[id];
    if (!prev || now - Number(prev.last || 0) > 120000) {
      for (const k of Object.keys(e0.agents || {})) {
        if (now - Number(e0.agents[k].last || 0) > 1800000) delete e0.agents[k];
      }
      e0.agents[id] = { id, name: String(b.name || id).slice(0, 60), os: String(b.os || "").slice(0, 100), last: now, paused: (prev && prev.paused === true) || b.paused === true };
      await kv.put("estado", JSON.stringify(e0));
    }
    if (!pid) return json({ order: null });
    const ord = await kv.get("order:" + pid, "json");
    await kv.delete("pend:" + id);
    if (!ord) return json({ order: null });
    ord.status = "running";
    return json({ order: ord });
  }

  if (p === "/a/cap/" && req.method === "POST") {
    return json({ error: "sin clave" }, 400);
  }

  if (p.startsWith("/a/cap/") && req.method === "POST") {
    const clave = p.slice(7).slice(0, 80);
    if (!clave || clave.indexOf(":") < 0) return json({ error: "clave invalida" }, 400);
    const buf = await req.arrayBuffer();
    if (!buf || !buf.byteLength) return json({ error: "vacio" }, 400);
    if (buf.byteLength > 6000000) return json({ error: "muy grande" }, 413);
    await kv.put("cap:" + clave, buf, { expirationTtl: 86400 });
    return json({ ok: true, cap: clave, bytes: buf.byteLength });
  }

  if (p === "/a/step" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const e = await estado(env);
    const ord = (e.orders || []).find((o) => o.id === b.order);
    if (!ord) return json({ error: "orden desconocida" }, 404);
    const st = { n: Number(b.n) || 0, text: String(b.text || "").slice(0, 240), status: String(b.status || "ok").slice(0, 12), at: Date.now() };
    if (b.cap && String(b.cap).startsWith(ord.id + ":")) {
      st.cap = String(b.cap).slice(0, 80);
    } else if (b.png) {
      await kv.put("cap:" + ord.id + ":" + st.n, b.png, { expirationTtl: 86400 });
      st.cap = ord.id + ":" + st.n;
    }
    ord.steps = (ord.steps || []).filter((s) => s.n !== st.n).concat([st]).sort((a, c) => a.n - c.n);
    if (b.done) ord.status = String(b.status || "done");
    await kv.put("estado", JSON.stringify(e));
    return json({ ok: true });
  }

  if (p.startsWith("/cap/")) {
    const k = "cap:" + p.slice(5);
    const bin = await kv.get(k, "arrayBuffer");
    if (!bin) return new Response("sin captura", { status: 404 });
    const u = new Uint8Array(bin);
    if (u.length > 3 && u[0] === 0xff && u[1] === 0xd8) {
      return new Response(bin, { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
    }
    const txt = new TextDecoder().decode(bin);
    try {
      const bytes = Uint8Array.from(atob(txt), (c) => c.charCodeAt(0));
      return new Response(bytes, { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
    } catch {
      return new Response("captura ilegible", { status: 500 });
    }
  }

  return null;
}
