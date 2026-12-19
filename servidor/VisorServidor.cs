// VisorServidor: el portal de vision, corriendo en la maquina del usuario.
// Mismo contrato que el portal de la nube, sin Cloudflare y sin KV.
// Un solo ejecutable: servicio de Windows + API + pagina web.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.ServiceProcess;

static class Servidor
{
    const string Version = "1.0.0";
    static string Puerto = "8787";
    static string Carpeta = "";
    static string ArchivoDatos = "";
    static Dictionary<string, object> datos = null;
    static readonly object candado = new object();
    static JavaScriptSerializer js = new JavaScriptSerializer();

    // Servicio de Windows de verdad: el sistema espera que el proceso se registre
    // como servicio en los primeros segundos o lo mata. Un exe suelto registrado con
    // sc create arranca y se queda en STOPPED sin decir por que.
    class MiServicio : ServiceBase
    {
        Thread hilo = null;
        public MiServicio() { ServiceName = "Visor servidor"; CanStop = true; CanShutdown = true; AutoLog = true; }
        protected override void OnStart(string[] args)
        {
            hilo = new Thread(delegate() { try { Escuchar(); } catch (Exception e) { Anotar("servicio caido: " + e.Message); } });
            hilo.IsBackground = true;
            hilo.Start();
        }
        protected override void OnStop() { try { Environment.Exit(0); } catch { } }
    }

    static void Main(string[] args)
    {
        bool comoServicio = false;
        if (args != null)
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--servicio") comoServicio = true;
                if (args[i] == "--puerto" && i + 1 < args.Length) Puerto = args[i + 1];
                if (args[i].StartsWith("http://")) { try { Puerto = new Uri(args[i]).Port.ToString(); } catch { } }
            }
        try
        {
            Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "VisorServidor");
            Directory.CreateDirectory(Carpeta);
            Directory.CreateDirectory(Path.Combine(Carpeta, "capturas"));
            ArchivoDatos = Path.Combine(Carpeta, "datos.json");
            Cargar();
            if (comoServicio) { ServiceBase.Run(new MiServicio()); return; }
            Escuchar();
        }
        catch (Exception e)
        {
            Anotar("servidor caido: " + e.Message);
            Environment.Exit(1);
        }
    }

    static void Escuchar()
    {
        {
            string url = "http://localhost:" + Puerto + "/";
            HttpListener l = new HttpListener();
            l.Prefixes.Add(url);
            try { l.Start(); }
            catch (Exception e)
            {
                Anotar("no pude abrir el puerto " + Puerto + ": " + e.Message);
                // Se prueba tambien en todas las interfaces, por si el firewall o el
                // propio sistema no dejan escuchar solo en localhost.
                l = new HttpListener();
                l.Prefixes.Add("http://+:" + Puerto + "/");
                l.Start();
            }
            Anotar("servidor escuchando en " + url + " (datos en " + Carpeta + ")");
            while (true)
            {
                HttpListenerContext c = l.GetContext();
                ThreadPool.QueueUserWorkItem(delegate(object o) { Atender((HttpListenerContext)o); }, c);
            }
        }
    }

    static void Anotar(string linea)
    {
        try
        {
            File.AppendAllText(Path.Combine(Carpeta, "servidor.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + linea + "\r\n");
        }
        catch { }
    }

    static void Cargar()
    {
        lock (candado)
        {
            datos = null;
            if (File.Exists(ArchivoDatos))
            {
                try { datos = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(ArchivoDatos, Encoding.UTF8)); }
                catch { datos = null; }
            }
            if (datos == null) datos = new Dictionary<string, object>();
            // Primera vez: base vacia y a funcionar. Un servidor recien formateado
            // no tiene nada y el servicio no puede depender de que ya exista algo.
            if (!datos.ContainsKey("agents")) datos["agents"] = new Dictionary<string, object>();
            if (!datos.ContainsKey("orders")) datos["orders"] = new List<object>();
            if (!datos.ContainsKey("logs")) datos["logs"] = new Dictionary<string, object>();
        }
    }

    static void Guardar()
    {
        lock (candado)
        {
            try
            {
                string t = js.Serialize(datos);
                string tmp = ArchivoDatos + ".tmp";
                File.WriteAllText(tmp, t, Encoding.UTF8);
                if (File.Exists(ArchivoDatos)) File.Delete(ArchivoDatos);
                File.Move(tmp, ArchivoDatos);
            }
            catch (Exception e) { Anotar("no pude guardar: " + e.Message); }
        }
    }

    static Dictionary<string, object> Agents() { return (Dictionary<string, object>)datos["agents"]; }
    static List<object> Orders() { return (List<object>)datos["orders"]; }
    static Dictionary<string, object> Logs() { return (Dictionary<string, object>)datos["logs"]; }

    static void Atender(HttpListenerContext c)
    {
        try
        {
            string p = c.Request.Url.AbsolutePath;
            string metodo = c.Request.HttpMethod;
            if (p == "/health") { Texto(c, 200, "ok " + Version); return; }
            if (p == "/" ) { Texto(c, 200, Pagina(), "text/html; charset=utf-8"); return; }

            if (p == "/a/poll" && metodo == "POST")
            {
                Dictionary<string, object> b = Cuerpo(c);
                string id = S(b, "id");
                if (id == "") { Json(c, 400, new Dictionary<string, object> { { "error", "sin id" } }); return; }
                lock (candado)
                {
                    Dictionary<string, object> a = new Dictionary<string, object>();
                    a["id"] = id; a["name"] = S(b, "name"); a["os"] = S(b, "os");
                    a["ver"] = S(b, "ver"); a["sesion"] = S(b, "sesion");
                    a["pantalla"] = S(b, "pantalla"); a["last"] = Ms();
                    Agents()[id] = a;
                }
                Dictionary<string, object> orden = TomarOrden(id);
                Guardar();
                if (orden == null) Json(c, 200, new Dictionary<string, object> { { "order", null } });
                else Json(c, 200, new Dictionary<string, object> { { "order", orden } });
                return;
            }

            if (p == "/a/step" && metodo == "POST")
            {
                Dictionary<string, object> b = Cuerpo(c);
                string id = S(b, "order");
                lock (candado)
                {
                    Dictionary<string, object> o = BuscarOrden(id);
                    if (o != null)
                    {
                        List<object> pasos = o.ContainsKey("steps") ? (List<object>)o["steps"] : new List<object>();
                        Dictionary<string, object> paso = new Dictionary<string, object>();
                        paso["n"] = b.ContainsKey("n") ? b["n"] : 0;
                        paso["text"] = S(b, "text"); paso["status"] = S(b, "status");
                        paso["at"] = Ms();
                        pasos.Add(paso);
                        o["steps"] = pasos;
                        o["status"] = (S(b, "done") == "true" || S(b, "done") == "True") ? "done" : "running";
                    }
                }
                Guardar();
                Json(c, 200, new Dictionary<string, object> { { "ok", true } });
                return;
            }

            if (p.StartsWith("/a/cap/") && metodo == "POST")
            {
                string clave = p.Substring(7).Replace('/', '_').Replace(':', '_');
                using (FileStream f = File.Create(Path.Combine(Carpeta, "capturas", clave + ".jpg")))
                {
                    byte[] buf = new byte[8192]; int n;
                    while ((n = c.Request.InputStream.Read(buf, 0, buf.Length)) > 0) f.Write(buf, 0, n);
                }
                Json(c, 200, new Dictionary<string, object> { { "ok", true }, { "cap", clave } });
                return;
            }

            if (p.StartsWith("/cap/"))
            {
                string clave = p.Substring(5).Replace('/', '_').Replace(':', '_');
                string f = Path.Combine(Carpeta, "capturas", clave + ".jpg");
                if (!File.Exists(f)) { Texto(c, 404, "sin captura"); return; }
                byte[] img = File.ReadAllBytes(f);
                c.Response.StatusCode = 200;
                c.Response.ContentType = "image/jpeg";
                c.Response.ContentLength64 = img.Length;
                c.Response.OutputStream.Write(img, 0, img.Length);
                c.Response.OutputStream.Close();
                return;
            }

            if (p == "/a/log" && metodo == "POST")
            {
                Dictionary<string, object> b = Cuerpo(c);
                string id = S(b, "id"), linea = S(b, "linea");
                if (id == "" || linea == "") { Json(c, 400, new Dictionary<string, object> { { "error", "faltan datos" } }); return; }
                lock (candado)
                {
                    List<object> l = Logs().ContainsKey(id) ? (List<object>)Logs()[id] : new List<object>();
                    l.Add(new Dictionary<string, object> { { "t", Ms() }, { "l", linea } });
                    while (l.Count > 40) l.RemoveAt(0);
                    Logs()[id] = l;
                }
                Guardar();
                Json(c, 200, new Dictionary<string, object> { { "ok", true } });
                return;
            }

            if (p == "/api/login" && metodo == "POST")
            {
                Dictionary<string, object> b = Cuerpo(c);
                if (S(b, "pw") != Clave()) { Json(c, 401, new Dictionary<string, object> { { "error", "no autorizado" } }); return; }
                c.Response.Headers.Add("Set-Cookie", "visor=" + Clave() + "; Path=/; Max-Age=2592000");
                Json(c, 200, new Dictionary<string, object> { { "ok", true } });
                return;
            }

            if (p == "/api/state")
            {
                Dictionary<string, object> r = new Dictionary<string, object>();
                lock (candado)
                {
                    List<object> ags = new List<object>();
                    long ahora = Ms();
                    foreach (KeyValuePair<string, object> kv in Agents())
                    {
                        Dictionary<string, object> a = (Dictionary<string, object>)kv.Value;
                        Dictionary<string, object> copia = new Dictionary<string, object>(a);
                        copia["online"] = (ahora - L(a, "last")) < 180000;
                        List<object> lg = Logs().ContainsKey(kv.Key) ? (List<object>)Logs()[kv.Key] : new List<object>();
                        List<object> ult = new List<object>();
                        for (int i = Math.Max(0, lg.Count - 6); i < lg.Count; i++) ult.Add(lg[i]);
                        copia["log"] = ult;
                        ags.Add(copia);
                    }
                    r["agents"] = ags;
                    List<object> ords = new List<object>();
                    List<object> todas = Orders();
                    for (int i = todas.Count - 1; i >= 0 && ords.Count < 8; i--) ords.Add(todas[i]);
                    r["orders"] = ords;
                    r["version"] = Version;
                }
                Json(c, 200, r);
                return;
            }

            if (p == "/api/order" && metodo == "POST")
            {
                Dictionary<string, object> b = Cuerpo(c);
                string ag = S(b, "agent"), texto = S(b, "prompt");
                if (ag == "") { Json(c, 400, new Dictionary<string, object> { { "error", "falta agente" } }); return; }
                Dictionary<string, object> o = new Dictionary<string, object>();
                string id = "o" + Ms().ToString();
                o["id"] = id; o["agent"] = ag;
                o["action"] = S(b, "action") == "" ? "objetivo" : S(b, "action");
                o["prompt"] = texto;
                o["status"] = "queued";
                o["created"] = Ms();
                o["steps"] = new List<object>();
                lock (candado) { Orders().Add(o); }
                Guardar();
                Json(c, 200, new Dictionary<string, object> { { "ok", true }, { "order", o } });
                return;
            }

            Json(c, 404, new Dictionary<string, object> { { "error", "no existe" } });
        }
        catch (Exception e)
        {
            Anotar("error atendiendo " + c.Request.Url + ": " + e.Message);
            try { Json(c, 500, new Dictionary<string, object> { { "error", e.Message } }); } catch { }
        }
    }

    static string Clave()
    {
        string f = Path.Combine(Carpeta, "clave.txt");
        try
        {
            if (File.Exists(f)) { string t = File.ReadAllText(f).Trim(); if (t.Length > 0) return t; }
            string nueva = "Visor-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            File.WriteAllText(f, nueva);
            return nueva;
        }
        catch { return "Visor-Local"; }
    }

    static Dictionary<string, object> TomarOrden(string agente)
    {
        lock (candado)
        {
            List<object> todas = Orders();
            foreach (object o in todas)
            {
                Dictionary<string, object> ord = (Dictionary<string, object>)o;
                if (S(ord, "agent") != agente) continue;
                if (S(ord, "status") != "queued") continue;
                ord["status"] = "running";
                return ord;
            }
        }
        return null;
    }

    static Dictionary<string, object> BuscarOrden(string id)
    {
        foreach (object o in Orders())
        {
            Dictionary<string, object> ord = (Dictionary<string, object>)o;
            if (S(ord, "id") == id) return ord;
        }
        return null;
    }

    static Dictionary<string, object> Cuerpo(HttpListenerContext c)
    {
        using (StreamReader r = new StreamReader(c.Request.InputStream, Encoding.UTF8))
        {
            string t = r.ReadToEnd();
            if (string.IsNullOrEmpty(t)) return new Dictionary<string, object>();
            try { return js.Deserialize<Dictionary<string, object>>(t) ?? new Dictionary<string, object>(); }
            catch { return new Dictionary<string, object>(); }
        }
    }

    static string S(Dictionary<string, object> d, string k)
    {
        if (d == null || !d.ContainsKey(k) || d[k] == null) return "";
        return Convert.ToString(d[k]);
    }

    static long L(Dictionary<string, object> d, string k)
    {
        long v = 0;
        if (d != null && d.ContainsKey(k) && d[k] != null) long.TryParse(Convert.ToString(d[k]), out v);
        return v;
    }

    static long Ms() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds; }

    static void Json(HttpListenerContext c, int codigo, object o)
    {
        byte[] b = Encoding.UTF8.GetBytes(js.Serialize(o));
        c.Response.StatusCode = codigo;
        c.Response.ContentType = "application/json; charset=utf-8";
        c.Response.ContentLength64 = b.Length;
        c.Response.OutputStream.Write(b, 0, b.Length);
        c.Response.OutputStream.Close();
    }

    static void Texto(HttpListenerContext c, int codigo, string t) { Texto(c, codigo, t, "text/plain; charset=utf-8"); }

    static void Texto(HttpListenerContext c, int codigo, string t, string tipo)
    {
        byte[] b = Encoding.UTF8.GetBytes(t);
        c.Response.StatusCode = codigo;
        c.Response.ContentType = tipo;
        c.Response.ContentLength64 = b.Length;
        c.Response.OutputStream.Write(b, 0, b.Length);
        c.Response.OutputStream.Close();
    }

    static string Pagina()
    {
        string u = "http://localhost:" + Puerto + "/";
        return "<!doctype html><html lang=es><meta charset=utf-8><title>Visor</title>"
            + "<style>body{font-family:Segoe UI,system-ui;background:#0f1420;color:#e8eefc;margin:0;padding:24px}"
            + "h1{font-size:18px;font-weight:600;margin:0 0 4px}p.sub{color:#93a4c4;margin:0 0 20px;font-size:13px}"
            + ".c{background:#171e2e;border:1px solid #26304a;border-radius:12px;padding:16px;margin-bottom:14px}"
            + "input,textarea{width:100%;box-sizing:border-box;background:#0f1420;border:1px solid #2a3550;color:#e8eefc;border-radius:8px;padding:10px;font:inherit}"
            + "button{margin-top:10px;background:#2e60dc;color:#fff;border:0;border-radius:8px;padding:10px 16px;font:inherit;cursor:pointer}"
            + "code{color:#9fd0ff}table{width:100%;border-collapse:collapse;font-size:13px}td,th{text-align:left;padding:6px 4px;border-bottom:1px solid #222c44}</style>"
            + "<h1>Visor</h1><p class=sub>servidor local en <code>" + u + "</code> &middot; version " + Version + "</p>"
            + "<div class=c><b>Maquinas</b><div id=maquinas>cargando...</div></div>"
            + "<div class=c><b>Mandar una orden</b><br><br>"
            + "<input id=ag placeholder='maquina (por ejemplo DESKTOP-U4U1AEP)'><br><br>"
            + "<textarea id=pt rows=3 placeholder='que quieres que haga'></textarea>"
            + "<button onclick=enviar()>Enviar</button> <span id=aviso></span></div>"
            + "<div class=c><b>Ordenes</b><div id=ordenes></div></div>"
            + "<script>"
            + "async function ver(){const r=await fetch('/api/state');const d=await r.json();"
            + "document.getElementById('maquinas').innerHTML=(d.agents||[]).map(a=>'<div>'+a.name+' &middot; v'+a.ver+' &middot; '+(a.online?'en linea':'sin latido')+'</div>').join('')||'ninguna';"
            + "document.getElementById('ordenes').innerHTML=(d.orders||[]).map(o=>'<div><code>'+o.id+'</code> '+o.agent+' &rarr; '+(o.prompt||'')+' &middot; '+o.status+'</div>').join('')||'ninguna';}"
            + "async function enviar(){const ag=document.getElementById('ag').value.trim();const pt=document.getElementById('pt').value.trim();"
            + "if(!ag||!pt){document.getElementById('aviso').textContent='faltan datos';return;}"
            + "const r=await fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:ag,prompt:pt,action:'objetivo'})});"
            + "document.getElementById('aviso').textContent=r.ok?'enviada':'no se pudo';document.getElementById('pt').value='';ver();}"
            + "ver();setInterval(ver,5000);</script></html>";
    }
}
