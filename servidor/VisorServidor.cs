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
using System.Net.NetworkInformation;
using System.Net.Sockets;

static class Servidor
{
    const string Version = "1.0.1";
    const int Iteraciones = 120000;
    static string Puerto = "8787";
    static string Carpeta = "";
    static string ArchivoDatos = "";
    static Dictionary<string, object> datos = null;
    static readonly object candado = new object();
    static JavaScriptSerializer js = new JavaScriptSerializer();
    static string IpPublica = "no disponible";
    static string IpLocal = "";
    static string ArchivoIp = "";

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
            ArchivoIp = Path.Combine(Carpeta, "ip.txt");
            Cargar();
            ArchivoClave = Path.Combine(Carpeta, "clave.txt");
            // La contrasena se guarda con hash y sal. Si no hay ninguna, se genera una
            // al azar, se guarda hasheada y se escribe UNA vez en el LEEME.
            if (!ClavePuesta())
            {
                string nueva = "Visor-" + Guid.NewGuid().ToString("N").Substring(0, 10);
                PonerClave(nueva);
                try { File.WriteAllText(Path.Combine(Carpeta, "clave-inicial.txt"), nueva); } catch { }
            }
            IpLocal = IpDeLaRed();
            try { if (File.Exists(ArchivoIp)) { string t = File.ReadAllText(ArchivoIp).Trim(); if (t.Length > 0) IpPublica = t; } } catch { }
            Thread vigia = new Thread(VigilarIp);
            vigia.IsBackground = true;
            vigia.Start();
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
            EscribirLeeme();
            while (true)
            {
                HttpListenerContext c = l.GetContext();
                ThreadPool.QueueUserWorkItem(delegate(object o) { Atender((HttpListenerContext)o); }, c);
            }
        }
    }

    // IP de la red local: la primera que no sea la de loopback.
    static string IpDeLaRed()
    {
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (UnicastIPAddressInformation u in ni.GetIPProperties().UnicastAddresses)
                {
                    if (u.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        string ip = u.Address.ToString();
                        if (ip.StartsWith("169.254.")) continue;
                        return ip;
                    }
                }
            }
        }
        catch { }
        return "no disponible";
    }

    // La IP publica se pregunta cada 15 minutos, con 5 segundos de paciencia como
    // mucho. Si no hay internet, dice "no disponible" y no se queda esperando: el
    // servidor tiene que arrancar igual.
    static void VigilarIp()
    {
        while (true)
        {
            string nueva = "no disponible";
            string[] fuentes = new string[] { "https://api.ipify.org", "https://ifconfig.me/ip", "https://icanhazip.com" };
            foreach (string u in fuentes)
            {
                try
                {
                    HttpWebRequest r = (HttpWebRequest)WebRequest.Create(u);
                    r.Timeout = 5000;
                    r.ReadWriteTimeout = 5000;
                    r.UserAgent = "Visor/" + Version;
                    using (HttpWebResponse resp = (HttpWebResponse)r.GetResponse())
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                    {
                        string t = sr.ReadToEnd().Trim();
                        if (t.Length > 6 && t.Length < 60) { nueva = t; break; }
                    }
                }
                catch { }
            }
            IpLocal = IpDeLaRed();
            if (nueva != IpPublica)
            {
                IpPublica = nueva;
                Anotar("ip publica: " + IpPublica + " ; ip local: " + IpLocal);
                try { File.WriteAllText(ArchivoIp, IpPublica); } catch { }
                EscribirLeeme();
            }
            Thread.Sleep(900000);
        }
    }

    // El resumen que se lee al terminar de instalar, con las dos formas de entrar.
    static void EscribirLeeme()
    {
        try
        {
            string t = "VISOR SERVIDOR - LEEME PRIMERO\r\n\r\n"
                + "QUE ES\r\n  El portal de vision corriendo en este equipo. No necesita internet para trabajar.\r\n\r\n"
                + "DONDE QUEDO\r\n  Programa:  " + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Visor Servidor") + "\r\n"
                + "  Datos:     " + Carpeta + "\r\n"
                + "  Bitacora:  " + Path.Combine(Carpeta, "servidor.log") + "\r\n\r\n"
                + "COMO SE ENTRA\r\n"
                + "  En este mismo equipo:        http://localhost:" + Puerto + "\r\n"
                + "  Desde otra maquina de la red: http://" + IpLocal + ":" + Puerto + "\r\n"
                + "  Desde fuera de la red:        http://" + IpPublica + ":" + Puerto + "   (solo si abres el puerto " + Puerto + " en el router)\r\n"
                + "  OJO: abrir el puerto en el router deja este servicio al alcance de internet.\r\n"
                + "  Para entrar desde fuera es mas seguro un tunel privado (Tailscale) que abrir el puerto.\r\n\r\n"
                + "LA CLAVE\r\n  La clave inicial del panel esta en " + Path.Combine(Carpeta, "clave-inicial.txt") + "\r\n"
                + "  Se guarda cifrada con hash y sal; si la pierdes, borra ese archivo y clave.txt y el servicio\r\n"
                + "  genera una nueva al arrancar.\r\n\r\n"
                + "SEGURIDAD\r\n  Bitacora de accesos: " + Path.Combine(Carpeta, "seguridad.log") + "\r\n"
                + "  Paises permitidos: crea " + Path.Combine(Carpeta, "paises.txt") + " con los codigos (por ejemplo MX US)\r\n"
                + "  Rangos por pais: " + Path.Combine(Carpeta, "rangos.csv") + " con lineas inicio,fin,PAIS\r\n"
                + "  Sin paises.txt no se filtra por pais. Con el, lo que no se pueda ubicar se bloquea.\r\n\r\n"
                + "EL SERVICIO\r\n  Ver estado:  sc query \"Visor servidor\"\r\n  Detener:     sc stop \"Visor servidor\"\r\n  Arrancar:    sc start \"Visor servidor\"\r\n\r\n"
                + "EL AGENTE\r\n  Corre al iniciar sesion y habla con http://localhost:" + Puerto + "\r\n  Ver la tarea:    schtasks /Query /TN \"Visor agente\"\r\n  Quitar la tarea: schtasks /Delete /F /TN \"Visor agente\"\r\n\r\n"
                + "COMO SE DESINSTALA\r\n  Panel de control > Programas > Visor servidor > Desinstalar.\r\n\r\n"
                + "SI ALGO NO ARRANCA\r\n  Mira " + Path.Combine(Carpeta, "servidor.log") + "\r\n";
            File.WriteAllText(Path.Combine(Carpeta, "LEEME-PRIMERO.txt"), t);
        }
        catch (Exception e) { Anotar("no pude escribir el LEEME: " + e.Message); }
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
                string ip = IpDe(c);
                string pais = PaisDe(ip);
                if (!PaisPermitido(pais))
                {
                    Seguridad(ip, pais, "login de pais no permitido", false);
                    Json(c, 403, new Dictionary<string, object> { { "error", "este pais no esta permitido" } });
                    return;
                }
                if (Ms() < bloqueadoHasta)
                {
                    Seguridad(ip, pais, "login bloqueado por intentos", false);
                    Json(c, 429, new Dictionary<string, object> { { "error", "demasiados intentos: espera un momento" } });
                    return;
                }
                if (!ClaveCorrecta(S(b, "pw")))
                {
                    fallos++;
                    long espera = Math.Min(60000, 1000L * (1L << Math.Min(fallos, 6)));
                    bloqueadoHasta = Ms() + espera;
                    Seguridad(ip, pais, "clave incorrecta (intento " + fallos + ")", false);
                    Json(c, 401, new Dictionary<string, object> { { "error", "no autorizado" } });
                    return;
                }
                fallos = 0; bloqueadoHasta = 0;
                string token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()).Replace("+", "").Replace("/", "").Replace("=", "");
                lock (candado)
                {
                    if (!datos.ContainsKey("sesiones")) datos["sesiones"] = new Dictionary<string, object>();
                    ((Dictionary<string, object>)datos["sesiones"])[token] = Ms() + 43200000;  // 12 horas
                }
                Guardar();
                Seguridad(ip, pais, "entro al panel", true);
                c.Response.Headers.Add("Set-Cookie", "visor=" + token + "; Path=/; HttpOnly; SameSite=Lax; Max-Age=43200");
                Json(c, 200, new Dictionary<string, object> { { "ok", true } });
                return;
            }

            if (p == "/api/state")
            {
                if (!Autorizado(c)) { Json(c, 401, new Dictionary<string, object> { { "error", "pon la clave" } }); return; }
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
                    r["ipPublica"] = IpPublica;
                    r["ipLocal"] = IpLocal;
                    r["puerto"] = Puerto;
                }
                Json(c, 200, r);
                return;
            }

            if (p == "/api/seguridad")
            {
                if (!Autorizado(c)) { Json(c, 401, new Dictionary<string, object> { { "error", "pon la clave" } }); return; }
                List<object> lineas = new List<object>();
                try
                {
                    string f = Path.Combine(Carpeta, "seguridad.log");
                    if (File.Exists(f))
                    {
                        string[] todas = File.ReadAllLines(f);
                        for (int i = Math.Max(0, todas.Length - 60); i < todas.Length; i++) lineas.Add(todas[i]);
                    }
                }
                catch { }
                Json(c, 200, new Dictionary<string, object> { { "lineas", lineas }, { "paises", PaisesActivos() } });
                return;
            }

            if (p == "/api/order" && metodo == "POST")
            {
                if (!Autorizado(c)) { Json(c, 401, new Dictionary<string, object> { { "error", "pon la clave" } }); return; }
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

    // ---- seguridad: contraseña con hash y sal (PBKDF2, lo que trae .NET sin
    // dependencias), intentos fallidos con espera creciente, y bitacora aparte.
    static string ArchivoClave = "";
    static int fallos = 0;
    static long bloqueadoHasta = 0;

    static string Hash(string clave, string sal)
    {
        using (System.Security.Cryptography.Rfc2898DeriveBytes k =
            new System.Security.Cryptography.Rfc2898DeriveBytes(clave, Convert.FromBase64String(sal), Iteraciones))
            return Convert.ToBase64String(k.GetBytes(32));
    }

    // Formato del archivo: iteraciones$sal$hash  (nunca la clave en texto plano)
    static bool ClavePuesta()
    {
        try { return File.Exists(ArchivoClave) && File.ReadAllText(ArchivoClave).Contains("$"); } catch { return false; }
    }

    static void PonerClave(string clave)
    {
        byte[] sal = new byte[16];
        using (System.Security.Cryptography.RandomNumberGenerator r = System.Security.Cryptography.RandomNumberGenerator.Create()) r.GetBytes(sal);
        string salB64 = Convert.ToBase64String(sal);
        File.WriteAllText(ArchivoClave, Iteraciones + "$" + salB64 + "$" + Hash(clave, salB64));
    }

    static bool ClaveCorrecta(string clave)
    {
        try
        {
            string[] p = File.ReadAllText(ArchivoClave).Split('$');
            if (p.Length != 3) return false;
            string calculado = Hash(clave, p[1]);
            // comparacion en tiempo constante: no se filtra por donde falla
            if (calculado.Length != p[2].Length) return false;
            int dif = 0;
            for (int i = 0; i < calculado.Length; i++) dif |= calculado[i] ^ p[2][i];
            return dif == 0;
        }
        catch { return false; }
    }

    static void Seguridad(string ip, string pais, string que, bool entro)
    {
        try
        {
            string f = Path.Combine(Carpeta, "seguridad.log");
            try
            {
                FileInfo fi = new FileInfo(f);
                if (fi.Exists && fi.Length > 2000000)
                {
                    if (File.Exists(f + ".1")) File.Delete(f + ".1");
                    File.Move(f, f + ".1");
                }
            }
            catch { }
            File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" + ip + "\t" + pais + "\t" + que + "\t" + (entro ? "entro" : "fallo") + "\r\n");
        }
        catch { }
    }

    static string IpDe(HttpListenerContext c)
    {
        try
        {
            string x = c.Request.Headers["X-Forwarded-For"];
            if (!string.IsNullOrEmpty(x)) return x.Split(',')[0].Trim();
            return c.Request.RemoteEndPoint.Address.ToString();
        }
        catch { return "?"; }
    }

    // Paises permitidos: si existe paises.txt con una lista (codigos ISO o rangos
    // "desde-hasta"), solo se deja entrar desde esos. Sin archivo, no se filtra.
    static string PaisDe(string ip) { return Ubicar(ip); }

    static string Ubicar(string ip)
    {
        try
        {
            string f = Path.Combine(Carpeta, "rangos.csv");
            if (!File.Exists(f)) return "sin base";
            long n = IpANumero(ip);
            if (n < 0) return "sin base";
            foreach (string linea in File.ReadAllLines(f))
            {
                string l = linea.Trim();
                if (l == "" || l.StartsWith("#")) continue;
                string[] p = l.Split(',');
                if (p.Length < 3) continue;
                long a = IpANumero(p[0].Trim()), b = IpANumero(p[1].Trim());
                if (a < 0 || b < 0) continue;
                if (n >= a && n <= b) return p[2].Trim();
            }
            return "desconocido";
        }
        catch { return "sin base"; }
    }

    static long IpANumero(string ip)
    {
        try
        {
            System.Net.IPAddress a = System.Net.IPAddress.Parse(ip);
            byte[] b = a.GetAddressBytes();
            if (b.Length != 4) return -1;
            return ((long)b[0] << 24) | ((long)b[1] << 16) | ((long)b[2] << 8) | b[3];
        }
        catch { return -1; }
    }

    static bool PaisPermitido(string pais)
    {
        try
        {
            string f = Path.Combine(Carpeta, "paises.txt");
            if (!File.Exists(f)) return true;   // sin lista no se filtra
            string t = File.ReadAllText(f).ToUpper();
            if (pais == "desconocido" || pais == "sin base")
                return t.Contains("PERMITIR_DESCONOCIDO");
            return t.Contains(pais.ToUpper());
        }
        catch { return true; }
    }

    static bool Autorizado(HttpListenerContext c)
    {
        try
        {
            Cookie ck = c.Request.Cookies["visor"];
            if (ck == null || string.IsNullOrEmpty(ck.Value)) return false;
            lock (candado)
            {
                if (!datos.ContainsKey("sesiones")) return false;
                Dictionary<string, object> ses = (Dictionary<string, object>)datos["sesiones"];
                if (!ses.ContainsKey(ck.Value)) return false;
                long hasta = L(ses, ck.Value);
                if (Ms() > hasta) { ses.Remove(ck.Value); return false; }
                return true;
            }
        }
        catch { return false; }
    }

    static string PaisesActivos()
    {
        try
        {
            string f = Path.Combine(Carpeta, "paises.txt");
            if (!File.Exists(f)) return "sin filtro";
            return File.ReadAllText(f).Trim().Replace("\r", " ").Replace("\n", " ");
        }
        catch { return "sin filtro"; }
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
            + "<div class=c><b>Como se entra</b><div>En este equipo: <code>http://localhost:" + Puerto + "</code></div>"
            + "<div>Desde la red: <code>http://" + IpLocal + ":" + Puerto + "</code></div>"
            + "<div>Desde fuera: <code>http://" + IpPublica + ":" + Puerto + "</code> "
            + (IpPublica == "no disponible" ? "(sin internet o sin IP publica ahora mismo)" : "(hay que abrir el puerto " + Puerto + " en el router; mejor un tunel privado)") + "</div></div>"
            + "<div class=c id=clave><b>Clave</b><div>La clave inicial esta en <code>C:\\ProgramData\\VisorServidor\\clave-inicial.txt</code> y se guarda cifrada con hash y sal.</div>"
            + "<input id=ck placeholder='pega aqui la clave'><button onclick=entrar()>Entrar</button></div>"
            + "<div class=c><b>Maquinas</b><div id=maquinas>cargando...</div></div>"
            + "<div class=c><b>Mandar una orden</b><br><br>"
            + "<input id=ag placeholder='maquina (por ejemplo DESKTOP-U4U1AEP)'><br><br>"
            + "<textarea id=pt rows=3 placeholder='que quieres que haga'></textarea>"
            + "<button onclick=enviar()>Enviar</button> <span id=aviso></span></div>"
            + "<div class=c><b>Ordenes</b><div id=ordenes></div></div>"
            + "<div class=c><b>Accesos (quien entro, desde donde, que hizo)</b><div id=seguridad>pon la clave</div></div>"
            + "<script>"
            + "async function entrar(){const k=document.getElementById('ck').value.trim();"
            + "await fetch('/api/login',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({pw:k})});ver();}"
            + "async function ver(){const r=await fetch('/api/state');if(r.status===401){document.getElementById('maquinas').innerHTML='pon la clave';return;}const d=await r.json();"
            + "document.getElementById('maquinas').innerHTML=(d.agents||[]).map(a=>'<div>'+a.name+' &middot; v'+a.ver+' &middot; '+(a.online?'en linea':'sin latido')+'</div>').join('')||'ninguna';"
            + "document.getElementById('ordenes').innerHTML=(d.orders||[]).map(o=>'<div><code>'+o.id+'</code> '+o.agent+' &rarr; '+(o.prompt||'')+' &middot; '+o.status+'</div>').join('')||'ninguna';}"
            + "async function enviar(){const ag=document.getElementById('ag').value.trim();const pt=document.getElementById('pt').value.trim();"
            + "if(!ag||!pt){document.getElementById('aviso').textContent='faltan datos';return;}"
            + "const r=await fetch('/api/order',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({agent:ag,prompt:pt,action:'objetivo'})});"
            + "document.getElementById('aviso').textContent=r.ok?'enviada':'no se pudo';document.getElementById('pt').value='';ver();}"
            + "async function verSeg(){const r=await fetch('/api/seguridad');if(r.status===401)return;const d=await r.json();"
            + "document.getElementById('seguridad').innerHTML='<div>Paises permitidos: '+d.paises+'</div>'+(d.lineas||[]).slice(-12).reverse().map(l=>'<div><code>'+l+'</code></div>').join('');}"
            + "ver();verSeg();setInterval(ver,5000);setInterval(verSeg,10000);</script></html>";
    }
}
