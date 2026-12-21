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
        internal const string VersionPortalEsperada = "2.7.9";
        internal const string ShaPortalJs = "b71fb7054c338ab2e37ac0fb73e83b384454ff68666b0452558a134b92801cee";
        internal const string ShaServidorMjs = "201bac7c48ee04cb890867317e1d6e872e4c9013235b55902f9b85aef1246ba7";
        internal const string CarpetaPortalPorDefecto = @"C:\BLUE\public\Visor\Portal Visor";
        internal const string TareaDelPortal = "Visor local";
        internal const string UrlMotorLocal = "http://127.0.0.1:8789/api/motor";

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
        internal static string VersionDelPortalLocal()
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(UrlMotorLocal);
                req.Method = "GET";
                req.Timeout = 4000;
                req.ReadWriteTimeout = 4000;
                req.UserAgent = "Visor/" + Version;
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string t = sr.ReadToEnd();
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
            if (c == null || c.Trim().Length == 0) c = CarpetaPortalPorDefecto;
            return c.Trim();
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

        static void ArrancarElPortal()
        {
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("schtasks.exe", "/Run /TN \"" + TareaDelPortal + "\"");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si)) { p.StandardOutput.ReadToEnd(); p.WaitForExit(15000); }
            }
            catch { }
        }

        // Baja un archivo del release y lo deja en destino solo si el sha256 coincide.
        static string BajarVerificado(string nombre, string shaEsperado, string destino)
        {
            string url = "https://github.com/sim-formateo/visor-win/releases/download/v" + Version + "/" + nombre;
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

        // Actualiza el portal local. Devuelve la linea de la bitacora. Nunca lanza.
        internal static string ActualizarPortalLocal(bool soloSiAtrasado)
        {
            string carpeta = "";
            string problema = "";
            try { problema = RevisarLaCarpetaDelPortal(out carpeta); }
            catch (Exception e) { problema = "no pude mirar la carpeta del portal (" + Corto(e.Message) + ")"; }
            if (problema.Length > 0) return TextoDelPortal(false, false, problema, false, "", false);

            string version = "";
            try { version = VersionDelPortalLocal(); } catch { }
            if (version == VersionPortalEsperada)
                return TextoDelPortal(true, false, "", false, version, false);
            // Al arrancar, si el portal no contesta no se dice nada: no esta corriendo y ya.
            if (soloSiAtrasado && version.Length == 0) return "";

            // Ni con la vista en vivo abierta ni con una orden corriendo: reiniciar el portal
            // en medio de una orden deja al usuario mirando una pantalla muerta.
            bool ocupado = false;
            try { ocupado = VivoAbierto() || Ocupado; } catch { }
            if (ocupado) return TextoDelPortal(false, true, "", false, version, false);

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

            MatarNodeDelPortal();
            System.Threading.Thread.Sleep(1200);
            ArrancarElPortal();

            string nueva = "";
            for (int i = 0; i < 30; i++)
            {
                System.Threading.Thread.Sleep(1000);
                try { nueva = VersionDelPortalLocal(); } catch { }
                if (nueva == VersionPortalEsperada) break;
            }
            if (nueva == VersionPortalEsperada) return TextoDelPortal(false, false, "", true, nueva, false);

            // No quedo: se devuelve todo a como estaba y se arranca otra vez.
            try
            {
                string b1 = Path.Combine(carpeta, "portal.js.bak");
                string b2 = Path.Combine(carpeta, "servidor.mjs.bak");
                if (File.Exists(b1)) File.Copy(b1, Path.Combine(carpeta, "portal.js"), true);
                if (File.Exists(b2)) File.Copy(b2, Path.Combine(carpeta, "servidor.mjs"), true);
            }
            catch { }
            MatarNodeDelPortal();
            System.Threading.Thread.Sleep(1200);
            ArrancarElPortal();
            return TextoDelPortal(false, false, "el portal no dijo la " + VersionPortalEsperada + " despues de reiniciar (dijo \"" + (nueva.Length > 0 ? nueva : "nada") + "\")", false, nueva, true);
        }
    }
}
