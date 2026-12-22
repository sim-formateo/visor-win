// Servidor local del Visor. Corre el mismo portal de Cloudflare, pero en esta maquina:
// la base de datos es un archivo SQLite y los datos sueltos son archivos. No habla con
// Cloudflare ni gasta cuota de nadie.
//
// Uso:  node servidor.mjs        (o el .bat, que hace lo mismo)
// Puerto y clave se leen de config.json.

import http from 'node:http';
import { Readable } from 'node:stream';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { DatabaseSync } from 'node:sqlite';

const AQUI = path.dirname(fileURLToPath(import.meta.url));
const CFG_RUTA = path.join(AQUI, 'config.json');

function leerConfig() {
  let cfg = {};
  try { cfg = JSON.parse(fs.readFileSync(CFG_RUTA, 'utf8')); } catch (e) { cfg = {}; }
  if (!cfg.puerto) cfg.puerto = 8787;
  // Solo se escribe config.json cuando falta la clave, y se escribe el objeto COMPLETO tal
  // como se leyo: cualquier campo que no conozcamos (por ejemplo openrouter_key, que la pone
  // el dueño) se conserva intacto. En ningun otro momento se toca ese archivo.
  if (!cfg.clave) {
    cfg.clave = crypto.randomBytes(4).toString('hex');
    try { fs.writeFileSync(CFG_RUTA, JSON.stringify(cfg, null, 2) + '\n'); } catch (e) {}
    console.log('Clave de acceso nueva: ' + cfg.clave + '  (quedo guardada en config.json)');
  }
  return cfg;
}

const cfg = leerConfig();
const sha = (t) => crypto.createHash('sha256').update(String(t)).digest('hex');

/* ---------------- base de datos: el mismo D1, pero en un archivo ---------------- */
class Sentencia {
  constructor(db, sql) { this.db = db; this.sql = sql; this.args = []; }
  bind(...a) { const s = Object.create(Sentencia.prototype); s.db = this.db; s.sql = this.sql; s.args = a; return s; }
  _stmt() { return this.db.prepare(this.sql); }
  async first(col) {
    const fila = this._stmt().get(...this.args);
    if (!fila) return null;
    if (col) return fila[col];
    return fila;
  }
  async all() {
    const filas = this._stmt().all(...this.args);
    return { results: filas, success: true, meta: { changes: 0, rows_written: 0, rows_read: filas.length } };
  }
  async run() {
    const info = this._stmt().run(...this.args);
    const n = Number(info.changes || 0);
    return { success: true, meta: { changes: n, rows_written: n, last_row_id: Number(info.lastInsertRowid || 0) } };
  }
}
class BaseLocal {
  constructor(archivo) {
    this.db = new DatabaseSync(archivo);
    try { this.db.exec('PRAGMA journal_mode=WAL'); } catch (e) {}
    try { this.db.exec('PRAGMA busy_timeout=4000'); } catch (e) {}
  }
  prepare(sql) { return new Sentencia(this.db, sql); }
  async batch(lista) { const out = []; for (const s of lista) out.push(await s.run()); return out; }
  async exec(sql) { this.db.exec(sql); return { success: true }; }
}

/* ---------------- datos sueltos: los mismos de KV, pero archivos ---------------- */
class DatosLocal {
  constructor(dir) { this.dir = dir; fs.mkdirSync(dir, { recursive: true }); }
  _ruta(k) { return path.join(this.dir, encodeURIComponent(String(k))); }
  async get(k, tipo) {
    try {
      const buf = fs.readFileSync(this._ruta(k));
      if (tipo === 'json') return JSON.parse(buf.toString('utf8'));
      if (tipo === 'arrayBuffer') return buf.buffer.slice(buf.byteOffset, buf.byteOffset + buf.byteLength);
      return buf.toString('utf8');
    } catch (e) { return null; }
  }
  async put(k, v, opciones) {
    const datos = (v && typeof v === 'object' && !(v instanceof ArrayBuffer)) ? JSON.stringify(v) : v;
    fs.writeFileSync(this._ruta(k), typeof datos === 'string' ? datos : Buffer.from(datos));
    return { ok: true };
  }
  async delete(k) { try { fs.unlinkSync(this._ruta(k)); } catch (e) {} return { ok: true }; }
  async list() {
    const claves = fs.readdirSync(this.dir).map((f) => decodeURIComponent(f));
    return { keys: claves.map((name) => ({ name })), list_complete: true };
  }
}

/* ---------------- archivos que sube la maquina (carpeta Docu del usuario) ----------------
   Van tal cual a datos/archivos/<nombre>, sin pasar por la base: son archivos del usuario y
   tienen que poder abrirse con cualquier programa, no quedar enterrados en el .db. */
class ArchivosLocal {
  constructor(dir) { this.dir = dir; fs.mkdirSync(dir, { recursive: true }); }
  _ruta(nombre) { return path.join(this.dir, path.basename(String(nombre))); }
  async guardar(nombre, bytes) {
    const b = Buffer.from(bytes);
    fs.writeFileSync(this._ruta(nombre), b);
    return b.length;
  }
  async guardarFlujo(nombre, flujo) {
    const ruta = this._ruta(nombre);
    const tmp = ruta + '.parcial';
    const salida = fs.createWriteStream(tmp);
    const lector = flujo.getReader();
    let total = 0;
    try {
      for (;;) {
        const { done, value } = await lector.read();
        if (done) break;
        const trozo = Buffer.from(value);
        total += trozo.length;
        if (total > 300 * 1024 * 1024) {
          const e = new Error('muy grande');
          e.muyGrande = true;
          throw e;
        }
        if (!salida.write(trozo)) await new Promise((r) => salida.once('drain', r));
      }
      await new Promise((res, rej) => salida.end((err) => (err ? rej(err) : res())));
      fs.renameSync(tmp, ruta);
      return total;
    } catch (e) {
      try { salida.destroy(); } catch (x) {}
      try { fs.unlinkSync(tmp); } catch (x) {}
      throw e;
    }
  }
  async leer(nombre) {
    try {
      const b = fs.readFileSync(this._ruta(nombre));
      return new Uint8Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength));
    } catch (e) { return null; }
  }
  async lista() {
    let salida = [];
    let nombres = [];
    try { nombres = fs.readdirSync(this.dir); } catch (e) { return []; }
    for (const f of nombres) {
      if (String(f).startsWith('.')) continue;
      try {
        const st = fs.statSync(path.join(this.dir, f));
        if (!st.isFile()) continue;
        salida.push({ nombre: f, bytes: st.size, fecha: st.mtimeMs });
      } catch (e) {}
    }
    salida.sort((a, b) => Number(b.fecha || 0) - Number(a.fecha || 0));
    return salida;
  }
}

try { fs.mkdirSync(path.join(AQUI, 'datos'), { recursive: true }); } catch (e) {}
const db = new BaseLocal(path.join(AQUI, 'datos', 'visor.db'));
const kv = new DatosLocal(path.join(AQUI, 'kv'));
const archivos = new ArchivosLocal(path.join(AQUI, 'datos', 'archivos'));

// Lo que el portal espera del entorno de Cloudflare.
const env = {
  BUZON: db,
  VISOR: kv,
  MANUALES: kv,
  ARCHIVOS: archivos,
  PASS_SHA: sha(cfg.clave),
  OPENROUTER_MODEL: process.env.OPENROUTER_MODEL || 'nvidia/nemotron-3.5-lightning:free',
  OPENROUTER_MODEL2: process.env.OPENROUTER_MODEL2 || 'openrouter/free',
  OPENROUTER_KEY: process.env.OPENROUTER_KEY || cfg.openrouter_key || '',
  OPENROUTER_BASE: process.env.OPENROUTER_BASE || '',
  // Planificador: por defecto la nube (OpenRouter) y el modelo local como respaldo inmediato.
  // Con "planificador": "ollama" se invierte el orden.
  PLAN_PRIMERO: String(cfg.planificador || 'openrouter'),
  OLLAMA_URL: String(cfg.ollama_url || 'http://127.0.0.1:11434'),
  OLLAMA_MODEL: String(cfg.ollama_modelo || 'qwen2.5vl:3b'),
  AI: { async run() { throw new Error('sin IA local'); } }
};

/* ---------------- guardar ajustes en caliente ----------------
   La pantalla Modelos escribe aqui en vez de pedir que se edite el archivo a mano
   y se reinicie el servicio. Se escribe config.json completo (conservando lo que no
   conocemos) y se recarga el entorno en el acto: es el mismo objeto `env` que ya
   usa el portal, asi que el siguiente plan ya sale con la llave nueva. */
function leerConfigCrudo() {
  // Si el archivo existe pero no se puede leer, NO se devuelve {} en silencio: escribir
  // encima borraria la clave de acceso y el puerto. Mejor fallar y no tocar nada.
  let txt = '';
  try { txt = fs.readFileSync(CFG_RUTA, 'utf8'); } catch (e) { return {}; }
  if (!String(txt).trim()) return {};
  try { return JSON.parse(txt) || {}; } catch (e) {
    throw new Error('config.json existe pero no se puede leer (JSON invalido): no lo toco');
  }
}
function aplicarConfig(c) {
  env.OPENROUTER_KEY = String(c.openrouter_key || '');
  env.PLAN_PRIMERO = String(c.planificador || 'openrouter');
  if (c.openrouter_modelo) env.OPENROUTER_MODEL = String(c.openrouter_modelo);
  if (c.openrouter_modelo2) env.OPENROUTER_MODEL2 = String(c.openrouter_modelo2);
  if (c.ollama_modelo) env.OLLAMA_MODEL = String(c.ollama_modelo);
  if (c.ollama_url) env.OLLAMA_URL = String(c.ollama_url);
}
env.CONFIG = {
  ver() {
    try { leerConfigCrudo(); } catch (e) {}
    const k = String(env.OPENROUTER_KEY || '');
    return {
      planificador: String(env.PLAN_PRIMERO || 'openrouter'),
      llave: { tiene: !!k, cola: k ? k.slice(-4) : '' },
      modelos: { nube: env.OPENROUTER_MODEL, nube2: env.OPENROUTER_MODEL2, local: env.OLLAMA_MODEL }
    };
  },
  guardar(parcial) {
    const c = leerConfigCrudo();
    const p = parcial || {};
    for (const k of Object.keys(p)) {
      if (p[k] === null || p[k] === '') delete c[k]; else c[k] = p[k];
    }
    try { if (!fs.existsSync(CFG_RUTA + '.bak')) fs.copyFileSync(CFG_RUTA, CFG_RUTA + '.bak'); } catch (e) {}
    fs.writeFileSync(CFG_RUTA, JSON.stringify(c, null, 2) + '\n');
    aplicarConfig(c);
    return this.ver();
  }
};


const modPortal = await import('./portal.js');
const portal = modPortal.default;
const vnc = modPortal.vnc;
/* ---------------- el servidor ---------------- */
const servidor = http.createServer(async (req, res) => {
  const inicio = process.hrtime.bigint();
  try {
    // Las subidas de archivos van por flujo, sin juntar el cuerpo en memoria: hay archivos de
    // cientos de MB que se mandan por partes directo a disco. Todo lo demas se junta como antes.
    const esSubida = req.method === 'POST' && /^\/a\/archivo\//.test(String(req.url || ''));
    let cuerpo;
    if (req.method === 'GET' || req.method === 'HEAD') {
      cuerpo = undefined;
    } else if (esSubida) {
      cuerpo = Readable.toWeb(req);
    } else {
      const partes = [];
      for await (const trozo of req) partes.push(trozo);
      cuerpo = partes.length ? Buffer.concat(partes) : undefined;
    }
    const url = 'http://' + (req.headers.host || ('127.0.0.1:' + cfg.puerto)) + req.url;
    const peticion = new Request(url, {
      method: req.method,
      headers: req.headers,
      body: (req.method === 'GET' || req.method === 'HEAD') ? undefined : cuerpo,
      duplex: 'half'
    });
    const salida = await portal.fetch(peticion, env);
    const cabeceras = {};
    for (const [k, v] of salida.headers) if (k.toLowerCase() !== 'set-cookie') cabeceras[k] = v;
    const galletas = typeof salida.headers.getSetCookie === 'function' ? salida.headers.getSetCookie() : [];
    if (galletas.length) cabeceras['set-cookie'] = galletas;
    const bin = Buffer.from(await salida.arrayBuffer());
    res.writeHead(salida.status, cabeceras);
    res.end(bin);
  } catch (e) {
    res.writeHead(500, { 'content-type': 'text/plain; charset=utf-8' });
    res.end('error en el servidor local: ' + (e && e.message || e));
    console.log('ERROR ' + req.method + ' ' + req.url + ' :: ' + (e && e.stack || e));
  } finally {
    const ms = Number(process.hrtime.bigint() - inicio) / 1e6;
    if (ms > 400) console.log(req.method + ' ' + req.url + ' ' + Math.round(ms) + ' ms');
  }
});

// El puente VNC necesita el upgrade del WebSocket, que no pasa por fetch: se atiende
// aqui y se le entrega al portal, que es quien empareja maquina y vista.
servidor.on('upgrade', (req, socket, head) => {
  try {
    if (typeof vnc !== 'function') { socket.destroy(); return; }
    Promise.resolve(vnc(req, socket, head, env)).catch(() => { try { socket.destroy(); } catch (e) {} });
  } catch (e) { try { socket.destroy(); } catch (x) {} }
});

servidor.listen(cfg.puerto, '127.0.0.1', () => {
  console.log('Visor local escuchando en http://127.0.0.1:' + cfg.puerto);
  console.log('Clave de acceso: ' + cfg.clave);
  console.log('Datos en: ' + path.join(AQUI, 'datos', 'visor.db'));
});

// La maquina del Visor apunta aqui. Todo queda en este equipo.
