import { json, estado } from "./lib2.js";

export async function rutasAgente(p, req, env) {
  const kv = env.VISOR;

  // Maquinas que no son del usuario y no deben aparecer en su panel ni gastar cuota.
  // Se contestan al instante, sin leer ni escribir nada.
  const BLOQUEADAS = ["pc-c4deac549a"];

  if (p === "/a/poll" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 64);
    if (!id) return json({ error: "sin id" }, 400);
    const now = Date.now();
    // Quien latio hace un momento, en memoria del worker: asi el panel puede decir
    // "hace 20 s" sin escribir el bloque de estado en KV cada dos minutos.
    const VISTO = globalThis.__vistoVisor || (globalThis.__vistoVisor = {});
    VISTO[id] = now;
    if (b.selftest === true) return json({ order: null, selftest: true });

    // Cuota: una maquina con version vieja no puede hacer nada util y su sondeo cada 5
    // segundos solo gasta. Se le contesta al instante, sin leer ni escribir nada.
    if (BLOQUEADAS.indexOf(id) >= 0) return json({ order: null, bloqueada: true, nota: "esta maquina no esta en la lista del usuario" });
    const verMaquina = String(b.ver || "");
    const partes = verMaquina.split(".").map((x) => parseInt(x, 10) || 0);
    const peso = (partes[0] || 0) * 10000 + (partes[1] || 0) * 100 + (partes[2] || 0);
    if (verMaquina && peso < 20108) {
      return json({ order: null, minimo: "2.1.8", nota: "version vieja: actualiza el visor para volver a trabajar" });
    }

    // registro de la maquina: clave compartida, la escriben solo los agentes
    const e0 = await estado(env);
    const prev = (e0.agents || {})[id];
    const sesion = String(b.sesion || "").slice(0, 12);
    const pantalla = String(b.pantalla || "").slice(0, 4);
    const ver = String(b.ver || "").slice(0, 12);
    // Cuota: escribir el bloque solo cuando cambia algo de verdad.
    // 1) Una maquina del CI se da de alta una vez y no vuelve a latir: la prueba
    //    solo necesita verla aparecer.
    const esCI = /^runner/i.test(String(b.name || "")) || /^runner/i.test(id);
    // 2) Anti-parpadeo: un cambio de sesion o pantalla tiene que repetirse dos
    //    vueltas seguidas antes de escribir. Un parpadeo ya no reescribe el bloque.
    const firma = sesion + "|" + pantalla;
    const cand = (prev && prev.cand) || "";
    const candN = Number((prev && prev.candN) || 0);
    const distinto = !!prev && (prev.sesion !== sesion || prev.pantalla !== pantalla);
    const confirmado = distinto && cand === firma && candN + 1 >= 2;
    const versionNueva = !!prev && prev.ver !== ver;
    const latido = !prev || now - Number(prev.last || 0) > 900000;  // cuota: el bloque de estado se escribe cada 15 min, no cada 2
    const tocaEscribir = !prev || versionNueva || confirmado || (!esCI && latido);
    if (tocaEscribir) {
      for (const k of Object.keys(e0.agents || {})) {
        if (now - Number(e0.agents[k].last || 0) > 1800000) delete e0.agents[k];
      }
      e0.agents[id] = { id, name: String(b.name || id).slice(0, 60), os: String(b.os || "").slice(0, 100), sesion: sesion || (prev && prev.sesion) || "", pantalla: pantalla || (prev && prev.pantalla) || "", ver: String(b.ver || (prev && prev.ver) || "").slice(0, 12), last: now, paused: (prev && prev.paused === true) || b.paused === true, cand: firma, candN: cand === firma ? candN + 1 : 1 };
      try { await kv.put("estado", JSON.stringify(e0)); }
      catch (e) { sinGuardar = true; }
    }

    let sinGuardar = false;
    // entrega: primero el pendiente, y si no hay, la orden mas vieja que siga en cola.
    // Cuota: el resultado se guarda 10 segundos en la memoria del propio worker, para
    // que los sondeos seguidos (cada 5 s) no lean KV cinco veces cada uno.
    const COLA = globalThis.__colaVisor || (globalThis.__colaVisor = new Map());
    let pid = null;
    let vinoDePend = false;
    const guardado = COLA.get(id);
    if (guardado && now - guardado.at < 10000) {
      pid = guardado.pid;
      vinoDePend = guardado.pend;
    } else {
      pid = await kv.get("pend:" + id);
      vinoDePend = !!pid;
      if (!pid) {
        const ult = await kv.get("ultimas", "json");
        for (const oid of (ult || []).slice().reverse()) {
          const o2 = await kv.get("ord:" + oid, "json");
          if (!o2 || o2.agent !== id) continue;
          const p2 = await kv.get("paso:" + oid, "json");
          if (p2 && p2.status && p2.status !== "queued") continue;
          pid = oid;
          break;
        }
      }
      COLA.set(id, { at: now, pid, pend: vinoDePend });
    }
    if (!pid) return json({ order: null, guarda: !sinGuardar });
    const ord = await kv.get("ord:" + pid, "json");
    if (!ord) {
      if (vinoDePend) await kv.delete("pend:" + id);
      return json({ order: null });
    }
    await kv.put("paso:" + pid, JSON.stringify({ status: "running", steps: [] }), { expirationTtl: 21600 });
    if (vinoDePend) await kv.delete("pend:" + id);
    COLA.delete(id);
    return json({ order: { ...ord, status: "running" } });
  }

  if (p === "/a/cap/" && req.method === "POST") return json({ error: "sin clave" }, 400);

  if (p.startsWith("/a/cap/") && req.method === "POST") {
    const clave = p.slice(7).slice(0, 80);
    if (!clave || clave.indexOf(":") < 0) return json({ error: "clave invalida" }, 400);
    const buf = await req.arrayBuffer();
    if (!buf || !buf.byteLength) return json({ error: "vacio" }, 400);
    if (buf.byteLength > 6000000) return json({ error: "muy grande" }, 413);
    await kv.put("cap:" + clave, buf, { expirationTtl: 86400 });
    return json({ ok: true, cap: clave, bytes: buf.byteLength });
  }

  if (p === "/a/uia" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.order || "").slice(0, 40);
    const texto = String(b.texto || "").slice(0, 20000);
    if (!id) return json({ error: "sin orden" }, 400);
    await kv.put("uia:" + id, texto, { expirationTtl: 21600 });
    return json({ ok: true, lineas: texto.split("\n").length });
  }

  if (p === "/a/log" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.id || "").slice(0, 64);
    const linea = String(b.linea || "").slice(0, 200);
    if (!id || !linea) return json({ error: "faltan datos" }, 400);
    const k = "log:" + id;
    const prev = (await kv.get(k, "json")) || [];
    const ahora = Date.now();
    const ultima = prev.length ? Number(prev[prev.length - 1].t || 0) : 0;
    // Cuota: una escritura cada 20 segundos por maquina para el ruido repetitivo.
    // Pero lo que sirve de prueba NO se agrupa jamas: arranque, actualizacion,
    // error y fallo de receta se escriben siempre y de inmediato. La cuota no se
    // dispara por un arranque, y perder esa linea es perder la prueba.
    const importante = /arranque|actualiz|error|fallo|no pude|no se pudo|receta|reinici/i.test(linea);
    if (!importante && ahora - ultima < 20000) return json({ ok: true, guardadas: Math.min(prev.length, 12), omitida: true });
    prev.push({ t: ahora, l: linea });
    await kv.put(k, JSON.stringify(prev.slice(-12)), { expirationTtl: 604800 });
    return json({ ok: true, guardadas: Math.min(prev.length, 12) });
  }

  if (p === "/a/step" && req.method === "POST") {
    const b = await req.json().catch(() => ({}));
    const id = String(b.order || "").slice(0, 40);
    if (!id) return json({ error: "sin orden" }, 400);
    const base = await kv.get("ord:" + id, "json");
    if (!base) return json({ error: "orden desconocida" }, 404);
    const paso = (await kv.get("paso:" + id, "json")) || { status: "running", steps: [] };
    const st = { n: Number(b.n) || 0, text: String(b.text || "").slice(0, 400), status: String(b.status || "ok").slice(0, 12), at: Date.now() };
    if (b.cap && String(b.cap).startsWith(id + ":")) st.cap = String(b.cap).slice(0, 80);
    else if (b.png) {
      await kv.put("cap:" + id + ":" + st.n, b.png, { expirationTtl: 86400 });
      st.cap = id + ":" + st.n;
    }
    paso.steps = (paso.steps || []).filter((s) => s.n !== st.n).concat([st]).sort((a, c) => a.n - c.n);
    if (b.done) paso.status = String(b.status || "done");
    else if (paso.status !== "running") paso.status = "running";
    await kv.put("paso:" + id, JSON.stringify(paso), { expirationTtl: 21600 });
    if (b.done) {
      try {
        const pend = await kv.get("pend:" + base.agent);
        if (!pend) {
          const ult = (await kv.get("ultimas", "json")) || [];
          for (const oid of ult) {
            if (oid === id) continue;
            const o2 = await kv.get("ord:" + oid, "json");
            if (!o2 || o2.agent !== base.agent) continue;
            const p2 = await kv.get("paso:" + oid, "json");
            if (p2 && p2.status && p2.status !== "queued") continue;
            await kv.put("pend:" + base.agent, oid, { expirationTtl: 3600 });
            break;
          }
        }
      } catch (e) { }
    }
    return json({ ok: true });
  }

  if (p.startsWith("/cap/")) {
    const bin = await kv.get("cap:" + p.slice(5), "arrayBuffer");
    if (!bin) return new Response("sin captura", { status: 404 });
    const u = new Uint8Array(bin);
    if (u.length > 3 && u[0] === 0xff && u[1] === 0xd8) {
      return new Response(bin, { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
    }
    try {
      const txt = new TextDecoder().decode(bin);
      const bytes = Uint8Array.from(atob(txt), (c) => c.charCodeAt(0));
      return new Response(bytes, { headers: { "content-type": "image/jpeg", "cache-control": "no-store" } });
    } catch {
      return new Response("captura ilegible", { status: 500 });
    }
  }

  return null;
}
