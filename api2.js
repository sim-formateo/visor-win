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

  if (p === "/a/step" && req.method === "POST") {
      const b = await req.json().catch(() => ({}));
      const e = await estado(env);
      const ord = (e.orders || []).find((o) => o.id === b.order);
      if (!ord) return json({ error: "orden desconocida" }, 404);
      const st = { n: Number(b.n) || 0, text: String(b.text || "").slice(0, 240), status: String(b.status || "ok").slice(0, 12), at: Date.now() };
      if (b.png) {
        await kv.put("cap:" + ord.id + ":" + st.n, b.png, { expirationTtl: 86400 });
        st.cap = ord.id + ":" + st.n;
      }
      ord.steps = (ord.steps || []).filter((s) => s.n !== st.n).concat([st]).sort((a, c) => a.n - c.n);
      if (b.done) ord.status = String(b.status || "done");
      await kv.put("estado", JSON.stringify(e));
      return json({ ok: true });
    }

  if (p.startsWith("/cap/")) {
      const b64 = await kv.get("cap:" + p.slice(5));
      if (!b64) return new Response("sin captura", { status: 404 });
      return new Response(Uint8Array.from(atob(b64), (c) => c.charCodeAt(0)), { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
    }

  return null;
}
