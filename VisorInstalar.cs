using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

// Visor - instalar un programa, pero solo los de una lista cerrada.
//
// El portal puede pedir "instalar ollama". No puede pedir una direccion: la lista de
// instaladores permitidos va COMPILADA aqui dentro, con nombre corto, URL exacta, tamano y
// huella. Si el nombre no esta en la lista, no se hace nada y se dice.
//
// Antes de ejecutar nada: se descarga a una carpeta temporal propia, se calcula el sha256 y
// se compara con el de la lista. Si no coincide, se borra el archivo, NO se ejecuta y se
// reportan las dos huellas. Y si el instalador se queda esperando algo que nadie va a
// contestar, se suelta con el mismo criterio que el cierre de las apps: tope y motivo.
namespace Visor
{
    static partial class Programa
    {
        internal class InstaladorPermitido
        {
            public string nombre;
            public string url;
            public long bytes;
            public string sha256;
            public string argumentos;
            public string queEs;
        }

        // La lista. Cada entrada se comprobo contra lo que publica el fabricante.
        static List<InstaladorPermitido> instaladores = null;

        internal static List<InstaladorPermitido> Instaladores()
        {
            if (instaladores != null) return instaladores;
            List<InstaladorPermitido> l = new List<InstaladorPermitido>();
            InstaladorPermitido ollama = new InstaladorPermitido();
            ollama.nombre = "ollama";
            ollama.queEs = "Ollama para Windows (motor local de modelos)";
            ollama.url = "https://github.com/ollama/ollama/releases/download/v0.40.24/OllamaSetup.exe";
            ollama.bytes = 2080988552;
            ollama.sha256 = "6de987ad5e448e57c198ced2e08bdbae612c622689590c9211cdae5ce350e3bb";
            ollama.argumentos = "/SILENT";
            l.Add(ollama);
            instaladores = l;
            return l;
        }

        internal static InstaladorPermitido BuscarInstalador(string nombre)
        {
            string n = Sin(nombre);
            List<InstaladorPermitido> l = Instaladores();
            for (int i = 0; i < l.Count; i++)
            {
                if (n.IndexOf(l[i].nombre) >= 0) return l[i];
            }
            return null;
        }

        static string Sha256DeArchivo(string ruta)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(ruta))
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        // Descarga, verifica y ejecuta. Devuelve la linea que va a la bitacora.
        internal static string InstalarPrograma(string nombre)
        {
            InstaladorPermitido ins = BuscarInstalador(nombre);
            if (ins == null)
            {
                List<InstaladorPermitido> l = Instaladores();
                StringBuilder hay = new StringBuilder();
                for (int i = 0; i < l.Count; i++) hay.Append(l[i].nombre + " ");
                throw new Exception("no tengo \"" + nombre + "\" en la lista de instaladores permitidos. Los que tengo: " + hay.ToString().Trim() +
                    ". No instalo nada que no esté en esa lista");
            }
            string carpetaTemp = Path.Combine(Path.GetTempPath(), "VisorInstala");
            Directory.CreateDirectory(carpetaTemp);
            string destino = Path.Combine(carpetaTemp, Path.GetFileName(new Uri(ins.url).LocalPath));
            DateTime t0 = DateTime.Now;
            long bajados = 0;
            try
            {
                if (File.Exists(destino)) File.Delete(destino);
                AnotarConsola("instalar: bajando " + ins.nombre + " de " + ins.url);
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(ins.url);
                req.Timeout = 60000;
                req.ReadWriteTimeout = 60000;
                req.UserAgent = "Visor/" + Version;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (Stream entrada = r.GetResponseStream())
                using (FileStream salida = File.Create(destino))
                {
                    byte[] buf = new byte[81920];
                    int n;
                    while ((n = entrada.Read(buf, 0, buf.Length)) > 0)
                    {
                        salida.Write(buf, 0, n);
                        bajados += n;
                    }
                }
                string visto = Sha256DeArchivo(destino);
                if (!string.Equals(visto, ins.sha256, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(destino); } catch { }
                    throw new Exception("la huella no coincide, no lo ejecuto. Esperaba " + ins.sha256 + " y vi " + visto +
                        " (" + bajados + " bytes descargados)");
                }
                AnotarConsola("instalar: huella correcta, ejecutando " + Path.GetFileName(destino));
                ProcessStartInfo psi = new ProcessStartInfo(destino, ins.argumentos);
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi))
                {
                    if (!p.WaitForExit(10 * 60 * 1000))
                    {
                        try { p.Kill(); } catch { }
                        string cual = "";
                        try { cual = p.ProcessName; } catch { }
                        bool sigue = false;
                        try { sigue = !p.HasExited; } catch { }
                        throw new Exception("el instalador de " + ins.nombre + " no terminó en 10 minutos y lo solté. " +
                            (sigue ? "El proceso " + cual + " sigue corriendo" : "El proceso ya no estaba corriendo") +
                            "; puede haberse quedado esperando algo en pantalla");
                    }
                    long ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                    // Que el instalador salga con 0 NO es que quedo instalado. Se comprueba.
                    string comprobado = ComprobarInstalado(ins.nombre);
                    string linea = "instalé " + ins.nombre + " (" + ins.queEs + "): " + bajados + " bytes, huella " + visto.Substring(0, 12) +
                        "… verificada, el instalador salió con código " + p.ExitCode + " en " + ms + " ms. " + comprobado;
                    AnotarConsola("instalar: " + linea);
                    try { File.Delete(destino); } catch { }
                    return linea;
                }
            }
            catch (Exception e)
            {
                long ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                try { if (File.Exists(destino)) File.Delete(destino); } catch { }
                Anotar("instalar: falló " + ins.nombre + " a los " + ms + " ms: " + Corto(e.Message));
                throw new Exception("no pude instalar " + ins.nombre + ": " + e.Message);
            }
        }

        // Comprueba que el programa quedo de verdad: archivo, servicio contestando y version.
        // Si el instalador "termino" pero no quedo nada, esto lo dice.
        internal static string ComprobarInstalado(string nombre)
        {
            string n = Sin(nombre);
            if (n.IndexOf("ollama") >= 0)
            {
                string exe = "";
                try { exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"); } catch { }
                bool hayExe = exe.Length > 0 && File.Exists(exe);
                string version = "";
                if (hayExe)
                {
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(exe, "--version");
                        psi.UseShellExecute = false;
                        psi.CreateNoWindow = true;
                        psi.RedirectStandardOutput = true;
                        psi.RedirectStandardError = true;
                        using (Process pv = Process.Start(psi))
                        {
                            version = (pv.StandardOutput.ReadToEnd() + pv.StandardError.ReadToEnd()).Trim();
                            pv.WaitForExit(8000);
                        }
                    }
                    catch { }
                }
                string modelos;
                bool contesta = OllamaVivo(out modelos);
                if (hayExe && contesta)
                    return "Comprobado: Ollama está (" + (version.Length > 0 ? version : "versión sin decir") + ") y localhost:11434 contesta. Modelos: " + (modelos.Length == 0 ? "ninguno todavía" : modelos);
                return "AVISO: el instalador terminó pero Ollama NO quedó listo. Archivo: " + (hayExe ? "sí" : "no") +
                    "; localhost:11434: " + (contesta ? "contesta" : "no contesta") + ". No lo doy por instalado";
            }
            return "instalador terminado; no tengo comprobación propia para " + nombre;
        }

        // Lo que hay en la lista, para poder decirlo sin instalar nada.
        internal static int VerInstaladores()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("INSTALADORES PERMITIDOS " + DateTime.Now.ToString("s"));
            List<InstaladorPermitido> l = Instaladores();
            for (int i = 0; i < l.Count; i++)
            {
                sb.AppendLine(l[i].nombre + " | " + l[i].queEs);
                sb.AppendLine("  url: " + l[i].url);
                sb.AppendLine("  bytes: " + l[i].bytes);
                sb.AppendLine("  sha256: " + l[i].sha256);
            }
            try { File.WriteAllText(Path.Combine(Carpeta, "instaladores.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return 0;
        }
    }
}
