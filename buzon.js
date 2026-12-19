// buzon.js — rutas del buzón dentro del worker del portal, sobre D1.
// Uso en el worker:  import { manejarBuzon } from './buzon.js';
//                    const r = await manejarBuzon(request, env); if (r) return r;
// Devuelve null en cualquier ruta que no sea /buzon/*, así que el portal no se entera.
// Requiere: binding D1 llamado BUZON y el secreto BUZON_SHA (sha256 en hex de la clave
// del buzón). Si no hay BUZON_SHA usa PASS_SHA, el mismo del panel.
// Nada de KV ni de R2: los archivos viven en la tabla buzon(clave, tamano, subido, datos).

const LIMITE_MB = 1;
// D1 limita el tamaño de una fila a 1 MB, así que el tope real es más chico que los 20 MB
// que pedía la versión de R2. 900 KB deja aire para el sobre de la fila.
const LIMITE = 900 * 1024;
const CLAVE_OK = /^[A-Za-z0-9._\/-]{1,512}$/;

function json(obj, code = 200) {
  return new Response(JSON.stringify(obj), {
    status: code,
    headers: { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' },
  });
}

function iguales(a, b) {
  const x = String(a || ''), y = String(b || '');
  if (x.length !== y.length) return false;
  let d = 0;
  for (let i = 0; i < x.length; i++) d |= x.charCodeAt(i) ^ y.charCodeAt(i);
  return d === 0;
}

async function sha256hex(t) {
  const b = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(t));
  return [...new Uint8Array(b)].map((x) => x.toString(16).padStart(2, '0')).join('');
}

function claveValida(c) {
  return typeof c === 'string' && CLAVE_OK.test(c) && !c.includes('..') && !c.startsWith('/');
}

function aBytes(v) {
  if (v == null) return null;
  if (v instanceof ArrayBuffer) return new Uint8Array(v);
  if (ArrayBuffer.isView(v)) return new Uint8Array(v.buffer, v.byteOffset, v.byteLength);
  if (Array.isArray(v)) return new Uint8Array(v);
  if (typeof v === 'string') return new TextEncoder().encode(v);
  return null;
}

export async function manejarBuzon(request, env) {
  const u = new URL(request.url);
  if (u.pathname !== '/buzon' && !u.pathname.startsWith('/buzon/')) return null;

  const db = env && env.BUZON;
  if (!db) return json({ error: 'Falta el binding D1 BUZON en el worker.' }, 503);

  const esperado = String((env && (env.BUZON_SHA || env.PASS_SHA)) || '').trim().toLowerCase();
  if (!esperado) return json({ error: 'El buzón no tiene clave configurada (BUZON_SHA).' }, 503);

  const cabecera = request.headers.get('Authorization') || '';
  const recibida = cabecera.startsWith('Bearer ') ? cabecera.slice(7).trim() : '';
  if (!recibida) return json({ error: 'No autorizado' }, 401);
  if (!iguales(await sha256hex(recibida), esperado)) return json({ error: 'No autorizado' }, 401);

  const ruta = u.pathname.replace(/^\/buzon/, '') || '/';
  const clave = u.searchParams.get('clave') || '';
  const prefijo = u.searchParams.get('prefijo') || '';

  if (ruta === '/ping' && request.method === 'GET') {
    const n = await db.prepare('SELECT COUNT(*) AS n FROM buzon').first();
    return json({
      ok: true, servicio: 'buzon', version: '1.0.0-d1',
      almacen: 'd1', limite_mb: LIMITE_MB, objetos: (n && n.n) || 0,
    });
  }

  if (ruta === '/lista' && request.method === 'GET') {
    if (prefijo && !claveValida(prefijo.replace(/\/$/, '') + '/x')) return json({ error: 'Prefijo inválido' }, 400);
    const r = await db.prepare(
      'SELECT clave, tamano, subido FROM buzon WHERE substr(clave, 1, length(?1)) = ?1 ORDER BY clave LIMIT 1000'
    ).bind(prefijo).all();
    const filas = (r && r.results) || [];
    return json({ objetos: filas.map((f) => ({ clave: f.clave, tamano: f.tamano, subido: f.subido })), truncado: filas.length >= 1000 });
  }

  if (ruta === '/objeto') {
    if (!claveValida(clave)) return json({ error: 'Clave inválida' }, 400);

    if (request.method === 'GET') {
      const f = await db.prepare('SELECT datos, tamano FROM buzon WHERE clave = ?1').bind(clave).first();
      if (!f) return json({ error: 'No existe' }, 404);
      const bytes = aBytes(f.datos);
      if (!bytes) return json({ error: 'El objeto guardado no tiene datos legibles' }, 500);
      return new Response(bytes, {
        headers: {
          'Content-Type': 'application/octet-stream',
          'Content-Length': String(bytes.byteLength),
          'Cache-Control': 'no-store',
        },
      });
    }

    if (request.method === 'PUT') {
      const declarado = Number(request.headers.get('Content-Length') || 0);
      if (declarado > LIMITE) return json({ error: `El archivo pasa de ${LIMITE_MB} MB.` }, 413);
      const datos = new Uint8Array(await request.arrayBuffer());
      if (datos.byteLength > LIMITE) return json({ error: `El archivo pasa de ${LIMITE_MB} MB.` }, 413);
      const subido = new Date().toISOString();
      await db.prepare(
        'INSERT INTO buzon (clave, tamano, subido, datos) VALUES (?1, ?2, ?3, ?4) ' +
        'ON CONFLICT(clave) DO UPDATE SET tamano = excluded.tamano, subido = excluded.subido, datos = excluded.datos'
      ).bind(clave, datos.byteLength, subido, datos).run();
      return json({ ok: true, clave, tamano: datos.byteLength, subido });
    }

    if (request.method === 'DELETE') {
      await db.prepare('DELETE FROM buzon WHERE clave = ?1').bind(clave).run();
      return json({ ok: true, borrado: clave });
    }
  }

  return json({ error: 'Ruta del buzón desconocida' }, 404);
}
