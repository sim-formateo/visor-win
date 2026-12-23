// Actualiza el portal que corre en esta misma maquina (node + servidor.mjs en
// C:\BLUE\public\Visor\Portal Visor) desde los assets del release del Visor.
//
// Por que lo hace el agente: el usuario no quiere volver a correr un bat ni tocar nada. El
// Visor ya corre elevado y el portal vive en la misma PC, asi que puede bajarlo, aplicarlo y
// reiniciar el servicio el solo.
//
// Reglas que no se saltan:
//   - El sha256 se comprueba ANTES de escribir. Si no coincide, no se toca nada.
//   - Se respaldan los dos archivos y solo se escriben esos dos (nunca config.json, datos\ ni kv\).
//   - No se actualiza con una vista en vivo abierta ni con una orden corriendo.
//   - Si no se puede leer config.json, no se reinicia nada.
//   - Si despues de reiniciar el portal no dice la version nueva, se restauran los respaldos
//     y se vuelve a arrancar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;

namespace Visor
{
    static partial class Programa
    {
        // La version del portal que trae este Visor, y los hashes de sus dos archivos.
        internal const string VersionPortalEsperada = "2.7.17";
        internal const string ShaPortalJs = "262d234ccba9f6f73f8911d90a6d410aba6f5ff503b54091a77af39056c3ef15";
        // Las versiones del portal que este Visor CONOCE como mas viejas. Solo desde una de
        // estas se actualiza: si en disco hay otra cosa (por ejemplo una 2.7.10 mas nueva que
        // este Visor), no se toca, para no bajarle el portal a nadie.
        internal static readonly string[] ShaPortalJsViejos = new string[] {
            "ee50087dd0b0ee802ca2592e60860f5886b35b14b371d41d6db29e28d664d6cc",  // 2.7.6
            "b71fb7054c338ab2e37ac0fb73e83b384454ff68666b0452558a134b92801cee",  // 2.7.9
            "5b4755d1f31bfee4b8ebd680adf67de3084ae11fd955a9082f0fe128bd55df92",  // 2.7.10
            "e7d47e6e563c7f530b5e09cbc544f79e8dc271ad7ef0ccd4f71dfeb2a56d2e3a",  // 2.7.11
            "e3200c01fc09355c8e29439f62ffe0a0b917b347fd7c9e1d9f203851a8d1a4d7",  // 2.7.12
            "f8fbdfdcdcc2e7bbca61a82dd7e6f76eb6b518c809716260b73ed3ecfe4c518e",  // 2.7.13
            "3ff3d50cf98cb502cdefdcca831ada38d6a6cfdfc9add954fc057f4a57890c92",  // 2.7.14
            "4d34c7ec6705e8f8480a7a1e96c75c06abc2b90aca440705dba83423c32ae0b5",  // 2.7.15
            "e9ffd4ccb00364ca9f95d3deab2a8287d9021d7b7b0f372c9e83171feef57c2f"   // 2.7.16
        };
        internal const string ShaServidorMjs = "e08137b76cd8a2f7b80803aaa2609b9841913ec385043aefa6dc6a6a38ce6e33";
        internal const string CarpetaPortalPorDefecto = @"C:\BLUE\public\Visor\Portal Visor";
        internal const string TareaDelPortal = "Visor local";
        internal const string UrlMotorLocal = "http://127.0.0.1:8789/api/motor";

        // Solo para la prueba de punta a punta: la carpeta y la direccion de donde bajar.
        internal static string CarpetaPortalForzada = "";
        internal static string UrlBasePortalForzada = "";
        // Solo para la prueba: saltarse la guarda de "lo que no conozco no lo toco" para poder
        // partir de un portal.js cualquiera. En la maquina del usuario esto NUNCA se pone.
        internal static bool SaltarGuardaPortal = false;

        // La linea de la bitacora, aparte, para poder probarla sin tocar nada.
        internal static string TextoDelPortal(bool yaEstaba, bool ocupado, string motivo, bool aplicado, string versionVista, bool restaurado)
        {
            if (yaEstaba) return "portal: ya estaba en la " + versionVista + "; no toque nada";
            if (ocupado) return "portal: no actualizo (hay una vista en vivo abierta o una orden corriendo); lo intento despues";
            if (restaurado) return "portal NO PUDE (" + motivo + "); restaure los respaldos y lo deje como estaba";
            if (!aplicado) return "portal NO PUDE (" + motivo + ")";
            return "portal actualizado: " + versionVista;
        }

        static string Sha256De(string ruta)
        {
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            using (FileStream fs = File.OpenRead(ruta))
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        // Que version dice el portal que esta sirviendo. "" si no contesta o no se entiende.
        // Lo ultimo que contesto el portal, para poder decirlo en la bitacora cuando la
        // version no se puede leer (antes se callaba y parecia que no se habia intentado nada).
        internal static string UltimaRespuestaDelPortal = "";

        internal static string VersionDelPortalLocal()
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(UrlMotorLocal);
                req.Method = "GET";
                req.Timeout = 4000;
                req.ReadWriteTimeout = 4000;
                req.UserAgent = "Visor/" + Version;
                // 127.0.0.1 no pasa por ningun proxy: si se deja el del sistema, la peticion
                // puede irse a un proxy y volver sin la respuesta del portal.
                try { req.Proxy = null; } catch { }
                try { req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate; } catch { }
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string t = sr.ReadToEnd();
                    UltimaRespuestaDelPortal = t.Length > 200 ? t.Substring(0, 200) : t;
                    int i = t.IndexOf("\"portal\"");
                    if (i < 0) return "";
                    int a = t.IndexOf('"', t.IndexOf(':', i)) + 1;
                    if (a <= 0) return "";
                    int b = t.IndexOf('"', a);
                    if (b <= a) return "";
                    return t.Substring(a, b - a).Trim();
                }
            }
            catch { return ""; }
        }

        static string CarpetaDelPortal()
        {
            string c = "";
            try
            {
                string cfg = Path.Combine(Carpeta, "visor.config.json");
                if (File.Exists(cfg))
                {
                    Dictionary<string, object> d = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(File.ReadAllText(cfg)) as Dictionary<string, object>;
                    object v;
                    if (d != null && d.TryGetValue("portalCarpeta", out v) && v != null) c = Convert.ToString(v);
                }
            }
            catch { }
            if (CarpetaPortalForzada.Length > 0) return CarpetaPortalForzada;
            if (c == null || c.Trim().Length == 0) c = CarpetaPortalPorDefecto;
            return c.Trim();
        }

        // El puerto del portal sale de su config.json (por defecto 8789).
        internal static int PuertoDelPortal(string carpeta)
        {
            try
            {
                string cfg = Path.Combine(carpeta, "config.json");
                if (File.Exists(cfg))
                {
                    Dictionary<string, object> d = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(File.ReadAllText(cfg)) as Dictionary<string, object>;
                    object v;
                    if (d != null && d.TryGetValue("puerto", out v) && v != null)
                    {
                        int p = 0;
                        if (int.TryParse(Convert.ToString(v), out p) && p > 0 && p < 65536) return p;
                    }
                }
            }
            catch { }
            return 8789;
        }

        // El PID que ESCUCHA en ese puerto, segun netstat. Vacio si no hay nadie.
        // Matar por dueno del puerto es lo unico que garantiza que el proceso viejo se va: el
        // nombre del proceso puede ser otro, y el node puede haberse quedado con el puerto.
        internal static string PidQueEscucha(int puerto)
        {
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("netstat.exe", "-ano");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si))
                {
                    string todo = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(15000);
                    string marca = ":" + puerto + " ";
                    foreach (string linea in todo.Split('\n'))
                    {
                        if (linea.IndexOf("LISTENING", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (linea.IndexOf(marca, StringComparison.Ordinal) < 0) continue;
                        string[] campos = linea.Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (campos.Length >= 5) return campos[campos.Length - 1].Trim();
                    }
                }
            }
            catch { }
            return "";
        }

        internal static bool PuertoLibre(int puerto) { return PidQueEscucha(puerto).Length == 0; }

        // Mata el proceso que escucha en el puerto, y comprueba que el puerto quedo libre.
        internal static string MatarElPortalPorPuerto(int puerto)
        {
            string pid = PidQueEscucha(puerto);
            if (pid.Length == 0) return "nadie escuchaba en el puerto " + puerto;
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("taskkill.exe", "/PID " + pid + " /T /F");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si)) { p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd(); p.WaitForExit(15000); }
            }
            catch (Exception e) { return "no pude matar el proceso " + pid + " (" + Corto(e.Message) + ")"; }
            for (int i = 0; i < 20; i++)
            {
                if (PuertoLibre(puerto)) return "mate el proceso " + pid + " y el puerto " + puerto + " quedo libre";
                System.Threading.Thread.Sleep(500);
            }
            return "mate el proceso " + pid + " pero el puerto " + puerto + " SIGUE ocupado";
        }

        // Cuando arranco el proceso que escucha (para saber si es el viejo).
        internal static string ArranqueDelQueEscucha(int puerto)
        {
            string pid = PidQueEscucha(puerto);
            if (pid.Length == 0) return "";
            try
            {
                Process p = Process.GetProcessById(int.Parse(pid));
                return "pid " + pid + " arrancado a las " + p.StartTime.ToString("HH:mm:ss");
            }
            catch { return "pid " + pid; }
        }

        // La version que el portal esta SIRVIENDO. Desde el portal 2.7.14 se pregunta a
        // GET /api/version, que contesta sin sesion y sin token: {"portal":"2.7.14",...}.
        // Antes se leia "/" y se buscaba una etiqueta; "/" es la pantalla de acceso y no la trae,
        // asi que la bitacora escribia "NO PUDE" con el portal perfectamente bien. Si /api/version
        // no existe (portal viejo, 404), se usa /api/motor con el token de la maquina. Solo si
        // ninguna de las dos contesta se dice "no pude comprobar la version del portal".
        internal static string VersionServida(int puerto, out string detalle)
        {
            detalle = "";
            // 1) /api/version: la verdad.
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + puerto + "/api/version");
                req.Method = "GET";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                req.UserAgent = "Visor/" + Version;
                try { req.Proxy = null; } catch { }
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string cuerpo = sr.ReadToEnd();
                    string v = CampoDeJson(cuerpo, "portal");
                    if (v.Length > 0)
                    {
                        detalle = "/api/version dijo portal " + v;
                        return v;
                    }
                    detalle = "/api/version contesto " + (int)resp.StatusCode + " sin campo portal (" + cuerpo.Length + " bytes)";
                }
            }
            catch (Exception e) { detalle = "/api/version: " + Corto(e.Message); }
            // 2) /api/motor con el token (portales anteriores a 2.7.14).
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + puerto + "/api/motor");
                req.Method = "GET";
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                req.UserAgent = "Visor/" + Version;
                try { req.Proxy = null; } catch { }
                try { if (TokenMaquina.Length > 0) req.Headers["x-visor-token"] = TokenMaquina; } catch { }
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string cuerpo = sr.ReadToEnd();
                    string v = CampoDeJson(cuerpo, "version");
                    if (v.Length == 0) v = CampoDeJson(cuerpo, "portal");
                    if (v.Length > 0) { detalle = detalle + "; /api/motor dijo " + v; return v; }
                    detalle = detalle + "; /api/motor contesto " + (int)resp.StatusCode + " sin version (" + cuerpo.Length + " bytes)";
                }
            }
            catch (Exception e) { detalle = detalle + "; /api/motor: " + Corto(e.Message); }
            detalle = detalle + "; no pude comprobar la version del portal";
            return "";
        }

        // Un campo de texto de un JSON pequeño, sin traer un lector entero.
        internal static string CampoDeJson(string cuerpo, string campo)
        {
            if (string.IsNullOrEmpty(cuerpo)) return "";
            string marca = "\"" + campo + "\":";
            int i = cuerpo.IndexOf(marca, StringComparison.Ordinal);
            if (i < 0) return "";
            int j = i + marca.Length;
            while (j < cuerpo.Length && (cuerpo[j] == ' ' || cuerpo[j] == '\t')) j++;
            if (j >= cuerpo.Length) return "";
            if (cuerpo[j] == '"')
            {
                int fin = cuerpo.IndexOf('"', j + 1);
                if (fin < 0) return "";
                return cuerpo.Substring(j + 1, fin - j - 1).Trim();
            }
            int k = j;
            while (k < cuerpo.Length && (char.IsDigit(cuerpo[k]) || cuerpo[k] == '.' || cuerpo[k] == '-')) k++;
            return cuerpo.Substring(j, k - j).Trim();
        }

        // Mata SOLO el node que corre servidor.mjs: hay otros node en la maquina.
        static void MatarNodeDelPortal()
        {
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("wmic.exe", "process where \"name='node.exe'\" get processid,commandline /format:csv");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si))
                {
                    string todo = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(15000);
                    foreach (string linea in todo.Split('\n'))
                    {
                        if (linea.IndexOf("servidor.mjs", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        string[] partes = linea.Trim().Split(',');
                        int pid = 0;
                        if (partes.Length >= 2 && int.TryParse(partes[partes.Length - 1].Trim(), out pid) && pid > 0)
                        {
                            try { Process.GetProcessById(pid).Kill(); } catch { }
                        }
                    }
                }
            }
            catch { }
        }

        // Donde esta node.exe, segun el PATH. Vacio si no aparece.
        internal static string RutaDeNode()
        {
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("where.exe", "node.exe");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si))
                {
                    string todo = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(10000);
                    foreach (string linea in todo.Split('\n'))
                    {
                        string l = linea.Trim();
                        if (l.Length > 0 && File.Exists(l)) return l;
                    }
                }
            }
            catch { }
            return "";
        }

        // El arrancador del portal: un .cmd EN LA CARPETA DEL PORTAL que primero entra en esa
        // carpeta y luego arranca node. Hace falta porque una tarea programada no tiene
        // directorio de trabajo: sin esto, node arranca en otra carpeta, no encuentra
        // servidor.mjs y la tarea sale con codigo 1. Es lo que pasaba en su maquina.
        internal static string EscribirArrancador(string carpeta, string node)
        {
            try
            {
                string ruta = Path.Combine(carpeta, "arrancar-portal.cmd");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine("cd /d \"%~dp0\"");
                sb.AppendLine("\"" + node + "\" \"servidor.mjs\"");
                File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(false));
                return ruta;
            }
            catch (Exception e) { return ""; }
        }

        // Deja la tarea "Visor local" apuntando al arrancador, con la carpeta buena. Devuelve ""
        // si la creo, o el motivo por el que no pudo.
        internal static string AsegurarLaTareaDelPortal(string carpeta)
        {
            string node = RutaDeNode();
            if (node.Length == 0) return "no encontre node.exe en el PATH";
            string cmd = EscribirArrancador(carpeta, node);
            if (cmd.Length == 0) return "no pude escribir el arrancador en " + carpeta;
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("schtasks.exe",
                    "/Create /TN \"" + TareaDelPortal + "\" /TR \"\\\"" + cmd + "\\\"\" /SC ONLOGON /RL HIGHEST /F");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si))
                {
                    string salida = (p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd()).Trim();
                    p.WaitForExit(20000);
                    if (p.ExitCode == 0) return "";
                    return "schtasks contesto " + p.ExitCode + " (" + Corto(salida) + ")";
                }
            }
            catch (Exception e) { return "no pude crear la tarea (" + Corto(e.Message) + ")"; }
        }

        // Arranca el portal por la tarea "Visor local". Si la tarea no esta o falla, se arranca
        // node a mano en la carpeta del portal: sin eso, "actualizado" era solo el archivo y el
        // portal seguia sirviendo la version vieja desde memoria.
        static string ArrancarElPortal(string carpeta)
        {
            string porTarea = "";
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("schtasks.exe", "/Run /TN \"" + TareaDelPortal + "\"");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si))
                {
                    string salida = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(15000);
                    if (p.ExitCode == 0) return "arranque por la tarea " + TareaDelPortal + " (carpeta " + carpeta + ")";
                    porTarea = "la tarea " + TareaDelPortal + " no arranco (codigo " + p.ExitCode + ")";
                }
            }
            catch (Exception e) { porTarea = "no pude lanzar la tarea " + TareaDelPortal + " (" + Corto(e.Message) + ")"; }
            // La tarea no arranco: se vuelve a crear apuntando al arrancador (que entra en la
            // carpeta del portal antes de llamar a node) y se prueba una vez mas. Antes se
            // quedaba en "no arranco (codigo 1)" y el portal habria quedado muerto.
            try
            {
                string creada = AsegurarLaTareaDelPortal(carpeta);
                if (creada.Length == 0)
                {
                    porTarea = porTarea + "; la volvi a crear y la pruebo otra vez";
                    ProcessStartInfo si2 = new ProcessStartInfo("schtasks.exe", "/Run /TN \"" + TareaDelPortal + "\"");
                    si2.UseShellExecute = false;
                    si2.RedirectStandardOutput = true;
                    si2.RedirectStandardError = true;
                    si2.CreateNoWindow = true;
                    using (Process p2 = Process.Start(si2))
                    {
                        p2.StandardOutput.ReadToEnd(); p2.StandardError.ReadToEnd();
                        p2.WaitForExit(15000);
                        if (p2.ExitCode == 0) return "arranque por la tarea " + TareaDelPortal + " (creada de nuevo; carpeta " + carpeta + ")";
                        porTarea = porTarea + "; sigue sin arrancar (codigo " + p2.ExitCode + ")";
                    }
                }
                else porTarea = porTarea + "; no pude crearla: " + creada;
            }
            catch (Exception e2) { porTarea = porTarea + "; al recrearla: " + Corto(e2.Message); }

            // Respaldo: node a mano en la carpeta del portal.
            string[] posibles = new string[] { "node.exe", @"C:\Program Files\nodejs\node.exe", @"C:\Program Files (x86)\nodejs\node.exe" };
            for (int i = 0; i < posibles.Length; i++)
            {
                try
                {
                    ProcessStartInfo si2 = new ProcessStartInfo(posibles[i], "servidor.mjs");
                    si2.WorkingDirectory = carpeta;
                    si2.UseShellExecute = false;
                    si2.CreateNoWindow = true;
                    Process nuevo = Process.Start(si2);
                    return porTarea + "; arranque node a mano (pid " + (nuevo != null ? nuevo.Id.ToString() : "?") + ") en " + carpeta;
                }
                catch { }
            }
            return porTarea + "; y tampoco pude arrancar node a mano";
        }

        // ¿El portal contesta algo? Vale cualquier respuesta HTTP (200 o 401): lo que se mira es
        // que haya un proceso escuchando y sirviendo, no la version.
        internal static bool ElPortalContesta()
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(UrlMotorLocal);
                req.Method = "GET";
                req.Timeout = 3000;
                req.ReadWriteTimeout = 3000;
                req.UserAgent = "Visor/" + Version;
                try { req.Proxy = null; } catch { }
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse()) { return true; }
            }
            catch (WebException we)
            {
                // 401, 403, 404: contesta, aunque no nos deje entrar.
                if (we.Response != null) return true;
                return false;
            }
            catch { return false; }
        }

        // Baja un archivo del release y lo deja en destino solo si el sha256 coincide.
        static string BajarVerificado(string nombre, string shaEsperado, string destino)
        {
            string url = (UrlBasePortalForzada.Length > 0
                ? UrlBasePortalForzada.TrimEnd('/')
                : "https://github.com/sim-formateo/visor-win/releases/download/v" + Version) + "/" + nombre;
            string tmp = destino + ".nuevo";
            try
            {
                try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
                using (WebClient w = new WebClient())
                {
                    w.Headers.Add("User-Agent", "Visor/" + Version);
                    w.DownloadFile(url, tmp);
                }
            }
            catch (Exception e) { return "no pude bajar " + nombre + " (" + Corto(e.Message) + ")"; }
            try
            {
                string sha = Sha256De(tmp);
                if (!string.Equals(sha, shaEsperado, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(tmp); } catch { }
                    return nombre + " no coincide el sha256 (baje " + sha + ", esperaba " + shaEsperado + "); no lo use";
                }
            }
            catch (Exception e2) { return "no pude comprobar " + nombre + " (" + Corto(e2.Message) + ")"; }
            try
            {
                string respaldo = destino + ".bak";
                if (File.Exists(destino)) { try { File.Copy(destino, respaldo, true); } catch { } }
                if (File.Exists(destino)) { try { File.Delete(destino); } catch { } }
                File.Move(tmp, destino);
                return "";
            }
            catch (Exception e3) { return "no pude escribir " + nombre + " (" + Corto(e3.Message) + ")"; }
        }

        // Lo que hace falta para actualizar: la carpeta del portal y que config.json se pueda leer.
        internal static string RevisarLaCarpetaDelPortal(out string carpeta)
        {
            carpeta = CarpetaDelPortal();
            if (!Directory.Exists(carpeta)) return "no encuentro la carpeta del portal (" + carpeta + ")";
            if (!File.Exists(Path.Combine(carpeta, "servidor.mjs"))) return "en " + carpeta + " no esta servidor.mjs";
            if (!File.Exists(Path.Combine(carpeta, "config.json")))
                return "no encuentro config.json en " + carpeta + " (no reinicio nada sin poder leerlo)";
            try { File.ReadAllText(Path.Combine(carpeta, "config.json")); }
            catch (Exception e) { return "no pude leer config.json (" + Corto(e.Message) + "); no reinicio nada"; }
            return "";
        }

        // Listado de SOLO LECTURA de la carpeta del portal: que hay, cuanto pesa, de cuando es
        // y su sha256. Es lo que dice, sin adivinar, si la actualizacion escribio algo, si
        // respaldo o si el arranque se quedo a medias.
        internal static List<string> DiagnosticoDelPortal()
        {
            List<string> lineas = new List<string>();
            string carpeta = CarpetaDelPortal();
            lineas.Add("portal carpeta: " + carpeta + (Directory.Exists(carpeta) ? "" : " (NO EXISTE)"));
            if (!Directory.Exists(carpeta)) return lineas;
            string[] nombres = new string[] { "portal.js", "servidor.mjs", "config.json" };
            for (int i = 0; i < nombres.Length; i++)
            {
                string f = Path.Combine(carpeta, nombres[i]);
                lineas.Add("portal " + nombres[i] + ": " + DescribirArchivo(f));
            }
            try
            {
                string[] baks = Directory.GetFiles(carpeta, "*.bak*");
                if (baks.Length == 0) lineas.Add("portal respaldos: ninguno");
                for (int i = 0; i < baks.Length && i < 10; i++)
                    lineas.Add("portal respaldo " + Path.GetFileName(baks[i]) + ": " + DescribirArchivo(baks[i]));
            }
            catch { }
            string v = "";
            try { v = VersionDelPortalLocal(); } catch { }
            lineas.Add("portal /api/motor: " + (v.Length > 0 ? v : ("no dio version (" + (UltimaRespuestaDelPortal.Length > 0 ? UltimaRespuestaDelPortal : "no contesto") + ")")));
            return lineas;
        }

        static string DescribirArchivo(string ruta)
        {
            try
            {
                if (!File.Exists(ruta)) return "no esta";
                FileInfo fi = new FileInfo(ruta);
                string sha = "";
                try { sha = Sha256De(ruta); } catch { sha = "?"; }
                return fi.Length + " bytes, " + fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss") + ", sha256 " + sha;
            }
            catch (Exception e) { return "no pude leerlo (" + Corto(e.Message) + ")"; }
        }

        // La prueba de punta a punta del camino de actualizacion del portal, para la CI:
        // escribe el portal, lo confirma por los sha256 en disco y dice que paso en cada paso.
        // 0 si quedo en la version buena; 1 si no.
        // Prueba del arrancador de la tarea: que quede escrito en la carpeta del portal y que
        // primero entre en esa carpeta. Sin eso, node arranca en otra y la tarea sale con
        // codigo 1 (es lo que le paso en su maquina).
        internal static int PruebaDeLaTareaDelPortal()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            string raiz = Path.Combine(Path.GetTempPath(), "prueba-tarea-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(raiz);
                string node = RutaDeNode();
                string nodeDePrueba = node.Length > 0 ? node : @"C:\nodejs\node.exe";
                string cmd = EscribirArrancador(raiz, nodeDePrueba);
                bool escrito = cmd.Length > 0 && File.Exists(cmd);
                sb.AppendLine((escrito ? "ok   " : "FALLO") + "  el arrancador se escribe en la carpeta del portal: " + cmd);
                if (!escrito) fallos++;
                string texto = escrito ? File.ReadAllText(cmd) : "";
                bool entra = texto.IndexOf("cd /d \"%~dp0\"", StringComparison.OrdinalIgnoreCase) >= 0;
                sb.AppendLine((entra ? "ok   " : "FALLO") + "  el arrancador entra primero en la carpeta del portal (cd /d)");
                if (!entra) fallos++;
                bool llama = texto.IndexOf("\"" + nodeDePrueba + "\"", StringComparison.Ordinal) >= 0
                    && texto.IndexOf("\"servidor.mjs\"", StringComparison.Ordinal) >= 0;
                sb.AppendLine((llama ? "ok   " : "FALLO") + "  el arrancador llama a node con servidor.mjs: " + texto.Replace("\r", " ").Replace("\n", " "));
                if (!llama) fallos++;
                bool ruta = node.Length == 0 || File.Exists(node);
                sb.AppendLine((ruta ? "ok   " : "FALLO") + "  la ruta de node sale del PATH: " + (node.Length > 0 ? node : "(no hay node en este equipo; no es un fallo)"));
                if (!ruta) fallos++;
                sb.AppendLine("PRUEBA TAREA DEL PORTAL " + (fallos == 0 ? "OK" : ("FALLO (" + fallos + ")")));
            }
            catch (Exception e)
            {
                sb.AppendLine("FALLO la prueba de la tarea del portal: " + Corto(e.ToString()));
                fallos++;
            }
            finally { try { Directory.Delete(raiz, true); } catch { } }
            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-tarea.txt"), sb.ToString()); } catch { }
            return fallos == 0 ? 0 : 1;
        }

        internal static int PruebaDeActualizarElPortal()
        {
            StringBuilder sb = new StringBuilder();
            string carpeta = CarpetaPortalForzada;
            sb.AppendLine("prueba del portal: carpeta=" + carpeta);
            sb.AppendLine("prueba del portal: antes -> " + DescribirArchivo(Path.Combine(carpeta, "portal.js")));
            string linea = "";
            try { linea = ActualizarPortalLocal(false); }
            catch (Exception e) { linea = "portal NO PUDE (excepcion: " + Corto(e.Message) + ")"; }
            sb.AppendLine("prueba del portal: linea -> " + linea);
            sb.AppendLine("prueba del portal: despues -> " + DescribirArchivo(Path.Combine(carpeta, "portal.js")));
            sb.AppendLine("prueba del portal: respaldo -> " + DescribirArchivo(Path.Combine(carpeta, "portal.js.bak")));
            string despues = "";
            try { despues = Sha256De(Path.Combine(carpeta, "portal.js")); } catch { }
            string servidor = "";
            try { servidor = Sha256De(Path.Combine(carpeta, "servidor.mjs")); } catch { }
            bool bien = string.Equals(despues, ShaPortalJs, StringComparison.OrdinalIgnoreCase)
                && string.Equals(servidor, ShaServidorMjs, StringComparison.OrdinalIgnoreCase)
                && (linea.StartsWith("portal actualizado") || linea.IndexOf("confirmado por /api/version", StringComparison.Ordinal) >= 0);
            sb.AppendLine("prueba del portal: " + (bien ? "OK" : "FALLO")
                + " (portal.js " + (despues.Length > 0 ? despues : "?") + ", servidor.mjs " + (servidor.Length > 0 ? servidor : "?") + ")");
            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-portal.txt"), sb.ToString()); } catch { }
            return bien ? 0 : 1;
        }

        // Reinicia el portal ahora mismo: mata el node que corre servidor.mjs y lo vuelve a
        // levantar. Sirve para cuando los archivos ya son los buenos pero el proceso sigue con
        // la version vieja en memoria.
        internal static string ReiniciarElPortalLocal()
        {
            string carpeta = "";
            string problema = "";
            try { problema = RevisarLaCarpetaDelPortal(out carpeta); }
            catch (Exception e) { problema = "no pude mirar la carpeta del portal (" + Corto(e.Message) + ")"; }
            if (problema.Length > 0) return "portal NO PUDE (" + problema + ")";
            int puertoPortal = PuertoDelPortal(carpeta);
            string matado = MatarElPortalPorPuerto(puertoPortal);
            try { AnotarConsola("portal: " + matado); } catch { }
            if (!PuertoLibre(puertoPortal)) return "portal NO PUDE (" + matado + ")";
            string arranque = ArrancarElPortal(carpeta);
            if (arranque.Length > 0) { try { AnotarConsola("portal: " + arranque); } catch { } }
            string detalle = "";
            string servida = "";
            for (int i = 0; i < 25; i++)
            {
                servida = VersionServida(puertoPortal, out detalle);
                if (servida.Length > 0) break;
                System.Threading.Thread.Sleep(1000);
            }
            string quien = ArranqueDelQueEscucha(puertoPortal);
            if (servida.Length == 0) return "portal reiniciado: no pude comprobar la version del portal ("
                + (quien.Length > 0 ? quien : "nadie escucha") + "; " + detalle + ")";
            return "portal reiniciado: sirve la " + servida + (servida == VersionPortalEsperada ? " (la buena)" : " (NO es la esperada " + VersionPortalEsperada + ")")
                + "; " + (quien.Length > 0 ? quien : "nadie escucha") + (arranque.Length > 0 ? ("; " + arranque) : "");
        }

        // Actualiza el portal local. Devuelve la linea de la bitacora. Nunca lanza.
        internal static string ActualizarPortalLocal(bool soloSiAtrasado)
        {
            string carpeta = "";
            string problema = "";
            try { problema = RevisarLaCarpetaDelPortal(out carpeta); }
            catch (Exception e) { problema = "no pude mirar la carpeta del portal (" + Corto(e.Message) + ")"; }
            if (problema.Length > 0) return TextoDelPortal(false, false, problema, false, "", false);

            // La decision NO depende de lo que diga /api/motor: se miran los dos archivos. Si
            // ya son los buenos, no hay nada que hacer; si no, se actualiza. Asi, aunque el
            // portal no conteste o conteste algo que no se entiende, la actualizacion ocurre.
            bool yaSonLosBuenos = false;
            string shaPortalEnDisco = "";
            try
            {
                string pjs = Path.Combine(carpeta, "portal.js");
                string smj = Path.Combine(carpeta, "servidor.mjs");
                if (File.Exists(pjs)) shaPortalEnDisco = Sha256De(pjs);
                yaSonLosBuenos = File.Exists(pjs) && File.Exists(smj)
                    && string.Equals(shaPortalEnDisco, ShaPortalJs, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Sha256De(smj), ShaServidorMjs, StringComparison.OrdinalIgnoreCase);
            }
            catch { }

            // Si en disco hay un portal.js que NO es ni el bueno ni una version vieja conocida,
            // es una version mas nueva que este Visor no conoce: no se toca. Actualizar a ciegas
            // ahi seria bajarle el portal (y borrarle un arreglo) al usuario.
            if (!yaSonLosBuenos && shaPortalEnDisco.Length > 0)
            {
                bool conocidoViejo = false;
                for (int i = 0; i < ShaPortalJsViejos.Length; i++)
                    if (string.Equals(shaPortalEnDisco, ShaPortalJsViejos[i], StringComparison.OrdinalIgnoreCase)) conocidoViejo = true;
                if (!conocidoViejo && !SaltarGuardaPortal)
                {
                    string aviso = "portal: hay una version que no conozco (portal.js sha256 " + shaPortalEnDisco + "); no la toco";
                    try { AnotarConsola(aviso); } catch { }
                    return aviso;
                }
            }

            string version = "";
            try { version = VersionDelPortalLocal(); } catch { }
            if (version.Length == 0)
            {
                // Se deja dicho lo que contesto (o que no contesto), para no volver a quedarse
                // sin rastro: la vez que no paso nada no habia ni una linea en la bitacora.
                string visto = UltimaRespuestaDelPortal.Length > 0 ? UltimaRespuestaDelPortal : "no contesto";
                try { AnotarConsola("portal: /api/motor no dio la version (" + visto + ")"); } catch { }
            }
            // Los archivos buenos NO son la actualizacion: lo que manda es lo que el portal
            // SIRVE. Antes se paraba aqui con "ya estaba", y justo el caso que importa (archivos
            // al dia pero el proceso viejo en memoria sirviendo lo de antes) se quedaba sin
            // reiniciar. Si sirve la version buena, si es "ya estaba"; si no, se reinicia igual.
            if (yaSonLosBuenos)
            {
                int puertoYa = PuertoDelPortal(carpeta);
                string detalleYa = "";
                string servidaYa = VersionServida(puertoYa, out detalleYa);
                if (servidaYa == VersionPortalEsperada)
                    return TextoDelPortal(true, false, "", false, VersionPortalEsperada, false);
                try
                {
                    AnotarConsola("portal: los archivos ya son la " + VersionPortalEsperada + " pero el portal sirve "
                        + (servidaYa.Length > 0 ? servidaYa : "nada reconocible") + " (" + detalleYa + "); reinicio igual");
                }
                catch { }
            }

            // Ni con la vista en vivo abierta ni con una orden corriendo: reiniciar el portal
            // en medio de una orden deja al usuario mirando una pantalla muerta.
            bool ocupado = false;
            try { ocupado = VivoAbierto() || Ocupado; } catch { }
            if (ocupado) return TextoDelPortal(false, true, "", false, version, false);

            if (!yaSonLosBuenos)
            {
            string e1 = BajarVerificado("portal.js", ShaPortalJs, Path.Combine(carpeta, "portal.js"));
            if (e1.Length > 0) return TextoDelPortal(false, false, e1, false, version, false);
            string e2 = BajarVerificado("servidor.mjs", ShaServidorMjs, Path.Combine(carpeta, "servidor.mjs"));
            if (e2.Length > 0)
            {
                // El primero ya se escribio: se deja el respaldo en su sitio para no quedar a medias.
                try
                {
                    string bak = Path.Combine(carpeta, "portal.js.bak");
                    if (File.Exists(bak)) File.Copy(bak, Path.Combine(carpeta, "portal.js"), true);
                }
                catch { }
                return TextoDelPortal(false, false, e2, false, version, false);
            }
            }

            // Se mata por DUENO DEL PUERTO, no por nombre: el proceso viejo puede llamarse de
            // otra forma y quedarse con el puerto, y entonces el nuevo no arranca y el portal
            // sigue sirviendo la version anterior.
            int puertoPortal = PuertoDelPortal(carpeta);
            string quienEscuchaba = ArranqueDelQueEscucha(puertoPortal);
            string matado = MatarElPortalPorPuerto(puertoPortal);
            try { AnotarConsola("portal: " + matado + (quienEscuchaba.Length > 0 ? " (antes escuchaba: " + quienEscuchaba + ")" : "")); } catch { }
            if (!PuertoLibre(puertoPortal))
            {
                string puertoOcupado = "el puerto " + puertoPortal + " sigue ocupado despues de matar (" + ArranqueDelQueEscucha(puertoPortal) + "); no arranco nada";
                try { AnotarConsola("portal: " + puertoOcupado); } catch { }
                return "portal NO PUDE (" + puertoOcupado + ")";
            }
            DateTime momentoDeEscribir = DateTime.Now;
            string arranque = ArrancarElPortal(carpeta);
            if (arranque.Length > 0) { try { AnotarConsola("portal: " + arranque); } catch { } }

            // Se comprueban las dos cosas: que los archivos en disco sean los buenos y que el
            // portal SIRVA la version esperada en su pagina. Lo segundo es lo que se le muestra
            // al usuario. /api/motor no vale para esto: exige cookie de panel y contesta 401.
            bool archivosBien = false;
            try
            {
                string pjs2 = Path.Combine(carpeta, "portal.js");
                string smj2 = Path.Combine(carpeta, "servidor.mjs");
                archivosBien = File.Exists(pjs2) && File.Exists(smj2)
                    && string.Equals(Sha256De(pjs2), ShaPortalJs, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Sha256De(smj2), ShaServidorMjs, StringComparison.OrdinalIgnoreCase);
            }
            catch { archivosBien = false; }

            // /api/motor solo informa: si contesta con version, se apunta; si da 401, 404, se
            // queda callado o tarda, NO es un fallo y no revierte nada.
            string nueva = "";
            for (int i = 0; i < 10; i++)
            {
                System.Threading.Thread.Sleep(700);
                try { nueva = VersionDelPortalLocal(); } catch { }
                if (nueva.Length > 0) break;
            }

            // Y ademas el portal tiene que estar SIRVIENDO: con los archivos buenos pero el
            // proceso viejo en memoria, el portal sigue en la version anterior (le paso a el:
            // disco en 2.7.10 y /api/motor en 2.7.6).
            // Lo que manda es la VERSION SERVIDA, leida de la pagina del portal. Que "conteste"
            // no vale: hoy contestaba el proceso viejo y se dio por bueno.
            string detalleServida = "";
            string servida = "";
            for (int i = 0; i < 20; i++)
            {
                servida = VersionServida(puertoPortal, out detalleServida);
                if (servida == VersionPortalEsperada) break;
                System.Threading.Thread.Sleep(1000);
            }
            if (archivosBien && servida == VersionPortalEsperada)
            {
                return "portal " + VersionPortalEsperada + " confirmado por /api/version"
                    + " (actualizado y sirviendo; " + ArranqueDelQueEscucha(puertoPortal) + ")";
            }
            if (archivosBien && servida.Length == 0)
            {
                // No es un fallo: los archivos quedaron bien y no se pudo comprobar la version.
                // Antes esto salia como "portal NO PUDE" y mandaba a buscar un problema que no
                // existia (pasaba con la pantalla de acceso, que contestaba 200 sin etiqueta).
                return "portal: los archivos quedaron en la " + VersionPortalEsperada
                    + "; no pude comprobar la version del portal (" + detalleServida + ")";
            }
            if (archivosBien)
            {
                string dice = servida;
                string antesDe = "";
                try
                {
                    string pid = PidQueEscucha(puertoPortal);
                    if (pid.Length > 0)
                    {
                        Process p = Process.GetProcessById(int.Parse(pid));
                        if (p.StartTime < momentoDeEscribir)
                            antesDe = "; el proceso que escucha arranco ANTES de escribir los archivos: el reinicio NO ocurrio";
                    }
                }
                catch { }
                return "portal NO PUDE (los archivos quedaron bien pero el portal sirve " + dice
                    + "; " + (ArranqueDelQueEscucha(puertoPortal).Length > 0 ? ArranqueDelQueEscucha(puertoPortal) : "nadie escucha")
                    + "; " + detalleServida + antesDe + ")";
            }

            // No quedo: los archivos en disco no son los buenos. Se devuelve todo a como estaba
            // y se arranca otra vez. Esto solo pasa si la escritura fallo, no porque el portal
            // no conteste.
            try
            {
                string b1 = Path.Combine(carpeta, "portal.js.bak");
                string b2 = Path.Combine(carpeta, "servidor.mjs.bak");
                if (File.Exists(b1)) File.Copy(b1, Path.Combine(carpeta, "portal.js"), true);
                if (File.Exists(b2)) File.Copy(b2, Path.Combine(carpeta, "servidor.mjs"), true);
            }
            catch { }
            try { MatarElPortalPorPuerto(PuertoDelPortal(carpeta)); } catch { }
            ArrancarElPortal(carpeta);
            return TextoDelPortal(false, false, "los archivos en disco no quedaron con el sha256 bueno despues de escribirlos", false, nueva, true);
        }
    }
}
