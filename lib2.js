export function json(o, s = 200, x = {}) {
  return new Response(JSON.stringify(o), { status: s, headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store", ...x } });
}
export async function estado(env) {
  return (await env.VISOR.get("estado", "json")) || { agents: {}, orders: [] };
}
