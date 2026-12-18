export const COOKIE = "vses";
export function json(o, s = 200, x = {}) {
  return new Response(JSON.stringify(o), { status: s, headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store", ...x } });
}
export function getCookie(req, n) {
  const m = (req.headers.get("cookie") || "").match(new RegExp("(?:^|; )" + n + "=([^;]+)"));
  return m ? m[1] : null;
}
export function token() {
  const b = new Uint8Array(24); crypto.getRandomValues(b);
  return [...b].map((x) => x.toString(16).padStart(2, "0")).join("");
}
export async function authed(req, env) {
  const t = getCookie(req, COOKIE);
  if (!t) return false;
  return (await env.VISOR.get("sess:" + t)) === "1";
}
export async function listPrefix(env, prefix) {
  const out = []; let cursor;
  do {
    const r = await env.VISOR.list({ prefix, cursor });
    for (const k of r.keys) out.push(k.name);
    cursor = r.list_complete ? null : r.cursor;
  } while (cursor);
  return out;
}
export async function getJSON(env, key, def = null) {
  const v = await env.VISOR.get(key, "json");
  return v === null ? def : v;
}
