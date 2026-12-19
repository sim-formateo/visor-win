using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;

// Visor - hablar con Ollama, que es el que va a decidir.
//
// Lo que hace este modulo, y nada mas:
//   - ver si Ollama esta corriendo en esta maquina (localhost:11434),
//   - bajar el modelo con "ollama pull" (un comando fijo, no texto que venga del portal),
//   - medir de verdad: cuanto tarda en cargar el modelo la primera vez y cuanto tarda una
//     decision con una imagen, leyendo los tiempos que reporta Ollama,
//   - decir si el modelo quedo en la tarjeta grafica o en la CPU. Si cae a CPU en una maquina
//     con poca memoria, esto no sirve y hay que decirlo, no esconderlo.
//
// No decide nada por su cuenta y no manda ordenes: eso es del planificador.
namespace Visor
{
    static partial class Programa
    {
        const string OllamaUrl = "http://127.0.0.1:11434";
        const string ModeloOllama = "qwen2.5vl:3b";

        static string RutaOllamaExe()
        {
            try
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe");
                if (File.Exists(p)) return p;
            }
            catch { }
            return "ollama.exe";
        }

        // Responde si Ollama esta escuchando, y que modelos tiene.
        internal static bool OllamaVivo(out string modelos)
        {
            modelos = "";
            try
            {
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/tags");
                req.Method = "GET";
                req.Timeout = 4000;
                req.ReadWriteTimeout = 4000;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string cuerpo = sr.ReadToEnd();
                    Dictionary<string, object> d = Json(cuerpo);
                    object o;
                    if (d != null && d.TryGetValue("models", out o) && o is System.Collections.IEnumerable)
                    {
                        List<string> nombres = new List<string>();
                        foreach (object m in (System.Collections.IEnumerable)o)
                        {
                            Dictionary<string, object> mm = m as Dictionary<string, object>;
                            if (mm != null) { string n = Str(mm, "name"); if (n.Length > 0) nombres.Add(n); }
                        }
                        modelos = string.Join(", ", nombres.ToArray());
                    }
                    return true;
                }
            }
            catch { return false; }
        }

        // Baja el modelo. Es un comando fijo: no se le pasa nada que venga del portal.
        internal static bool OllamaBajarModelo(out string error, out long ms)
        {
            return OllamaBajarModelo(ModeloOllama, 55 * 60 * 1000, out error, out ms);
        }

        // El mismo pull, con nombre ya validado y tope propio. El de 3.2 GB no cabe en 45 min
        // en una conexion lenta, y cuando se cumple el tope la linea dice que proceso sigue vivo.
        internal static bool OllamaBajarModelo(string nombre, int topeMs, out string error, out long ms)
        {
            error = ""; ms = 0;
            DateTime t0 = DateTime.Now;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(RutaOllamaExe(), "pull " + nombre);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    StringBuilder salida = new StringBuilder();
                    p.OutputDataReceived += delegate(object o, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) { salida.AppendLine(e.Data); AnotarConsola("ollama pull: " + Corto(e.Data)); }
                    };
                    p.ErrorDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) salida.AppendLine(e.Data); };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(topeMs))
                    {
                        string cual = "";
                        try { cual = p.ProcessName; } catch { }
                        bool sigue = false;
                        try { sigue = !p.HasExited; } catch { }
                        try { p.Kill(); } catch { }
                        ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                        error = "la descarga de " + nombre + " no terminó en " + (topeMs / 60000) + " minutos y la solté" +
                            (sigue ? "; el proceso " + cual + " seguía corriendo" : "; el proceso ya no estaba corriendo");
                        return false;
                    }
                    ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                    if (p.ExitCode != 0)
                    {
                        string t = salida.ToString().Trim();
                        if (t.Length > 200) t = t.Substring(t.Length - 200);
                        error = "ollama pull falló (código " + p.ExitCode + "): " + (t.Length == 0 ? "no dijo nada" : t);
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception e)
            {
                ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                error = "no pude correr ollama: " + Corto(e.Message) + ". ¿Está instalado Ollama en esta máquina?";
                return false;
            }
        }

        // Una imagen de prueba con texto, para medir una decision sin depender de la pantalla.
        static string ImagenDePrueba()
        {
            string ruta = Path.Combine(Carpeta, "ollama-prueba.png");
            using (Bitmap b = new Bitmap(900, 600))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (Font f = new Font("Arial", 28))
                using (SolidBrush br = new SolidBrush(Color.Black))
                {
                    g.DrawString("Documento de prueba", f, br, 40, 40);
                    g.DrawString("Escribe LUIS en mayúsculas y Paco en minúsculas", f, br, 40, 120);
                    g.DrawString("El documento está vacío.", f, br, 40, 200);
                }
                b.Save(ruta, ImageFormat.Png);
            }
            return ruta;
        }

        // Mide: carga del modelo y una decision con imagen. Lee los tiempos de Ollama.
        internal static string OllamaMedir(out string error, out string enTarjeta)
        {
            double segCarga, tokSeg, segTotal;
            long vram, total;
            string linea = OllamaMedir(out error, out enTarjeta, out segCarga, out tokSeg, out segTotal, out vram, out total);
            return linea;
        }

        static long Num64(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                try { return Convert.ToInt64(v); } catch { }
            }
            return 0;
        }

        // Lee la respuesta cruda de /api/ps y saca lo que hace falta, sin interpretar de mas.
        // Devuelve false si el modelo no aparece o si no trae size_vram: en ese caso NO se
        // puede decir "en CPU", porque no saberlo no es lo mismo que saberlo.
        internal static bool LeerPs(string jsonPs, string modelo, out long sizeVram, out long size, out bool haySizeVram, out string processor, out string motivo)
        {
            sizeVram = 0; size = 0; haySizeVram = false; processor = ""; motivo = "";
            Dictionary<string, object> ps = Json(jsonPs);
            if (ps == null) { motivo = "la respuesta de /api/ps no se pudo leer"; return false; }
            object o;
            if (!ps.TryGetValue("models", out o) || !(o is System.Collections.IEnumerable)) { motivo = "la respuesta de /api/ps no trae la lista models"; return false; }
            foreach (object m in (System.Collections.IEnumerable)o)
            {
                Dictionary<string, object> mm = m as Dictionary<string, object>;
                if (mm == null) continue;
                string n = Str(mm, "name");
                if (n.Length == 0) n = Str(mm, "model");
                if (modelo != null && n.Length > 0 && n != modelo.Trim()) continue;
                size = Num64(mm, "size");
                processor = Str(mm, "processor");
                object v;
                if (mm.TryGetValue("size_vram", out v) && v != null) { haySizeVram = true; sizeVram = Num64(mm, "size_vram"); }
                return true;
            }
            motivo = "el modelo no aparece en /api/ps";
            return false;
        }

        // Donde corre, con el dato crudo cuando no se puede saber. Sin deducir "CPU" de la nada.
        internal static string DondeCorre(bool hayModelo, bool haySizeVram, long sizeVram, long size, string processor, string crudoPs)
        {
            string proc = processor.Length == 0 ? "sin campo processor" : ("processor \"" + processor + "\"");
            if (!hayModelo) return "no pude saber dónde corre: " + proc + "; respuesta cruda de /api/ps: " + Corto(crudoPs);
            if (!haySizeVram) return "no pude saber dónde corre: /api/ps no trae size_vram en esta versión; " + proc + "; respuesta cruda: " + Corto(crudoPs);
            if (sizeVram <= 0) return "en CPU (size_vram 0 con el modelo cargado); " + proc;
            if (size > 0 && sizeVram >= size * 0.9) return "en la tarjeta (" + (sizeVram / (1024 * 1024)) + " MB de VRAM); " + proc;
            if (size > 0) return "en la tarjeta solo en parte (" + (sizeVram / (1024 * 1024)) + " MB de VRAM de " + (size / (1024 * 1024)) + " MB), el resto en CPU; " + proc;
            return "en la tarjeta (" + (sizeVram / (1024 * 1024)) + " MB de VRAM, sin tamaño total para comparar); " + proc;
        }

        static string LeerPsCrudo()
        {
            try
            {
                System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/ps");
                rq.Timeout = 8000;
                rq.ReadWriteTimeout = 8000;
                using (System.Net.HttpWebResponse rr = (System.Net.HttpWebResponse)rq.GetResponse())
                using (StreamReader sr = new StreamReader(rr.GetResponseStream(), Encoding.UTF8))
                    return sr.ReadToEnd();
            }
            catch (Exception e) { return "no pude leer /api/ps: " + Corto(e.Message); }
        }

        // Descarga el modelo del todo. Se llama al final, nunca antes de leer /api/ps.
        internal static void DescargarModelo(string nombre)
        {
            try
            {
                string cuerpo = "{\"model\":\"" + nombre + "\",\"keep_alive\":0}";
                byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/generate");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 30000;
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    sr.ReadToEnd();
                AnotarConsola("medición: descargué " + nombre + " al terminar");
            }
            catch (Exception e) { AnotarConsola("medición: no pude descargar el modelo al terminar: " + Corto(e.Message)); }
        }

        // La medicion, con los numeros aparte y con el orden correcto: primero la generacion
        // con el modelo cargado varios minutos, luego /api/ps mientras sigue cargado, y solo
        // al final se descarga. Antes se descargaba primero y /api/ps veia cero: eso decia
        // "en CPU" cuando el modelo estaba en la tarjeta.
        internal static string OllamaMedir(out string error, out string enTarjeta, out double segCarga, out double tokSeg, out double segTotal, out long vramBytes, out long totalBytes, out string donde)
        {
            error = ""; enTarjeta = "no se pudo saber";
            segCarga = 0; tokSeg = 0; segTotal = 0; vramBytes = 0; totalBytes = 0; donde = "";
            try
            {
                string imagen = ImagenDePrueba();
                byte[] bytes = File.ReadAllBytes(imagen);
                string b64 = Convert.ToBase64String(bytes);
                string cuerpo = "{\"model\":\"" + ModeloOllama + "\",\"prompt\":\"Responde solo con la palabra OK.\",\"images\":[\"" + b64 + "\"],\"stream\":false,\"keep_alive\":\"5m\",\"options\":{\"num_predict\":8,\"num_ctx\":2048}}";
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/generate");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 180000;
                req.ReadWriteTimeout = 180000;
                byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                string resp;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    resp = sr.ReadToEnd();
                Dictionary<string, object> d = Json(resp);
                if (d == null) { error = "Ollama contestó algo que no entiendo"; return ""; }
                long carga = Num64(d, "load_duration");
                long total = Num64(d, "total_duration");
                long eval = Num64(d, "eval_duration");
                long evalCount = Num64(d, "eval_count");
                tokSeg = eval > 0 ? (evalCount * 1000000000.0 / eval) : 0;
                segCarga = carga / 1000000000.0;
                segTotal = total / 1000000000.0;

                // Con el modelo todavia cargado (keep_alive 5m): aqui es donde /api/ps dice la verdad.
                string crudo = LeerPsCrudo();
                long size;
                bool haySizeVram;
                string processor, motivo;
                bool hayModelo = LeerPs(crudo, ModeloOllama, out vramBytes, out size, out haySizeVram, out processor, out motivo);
                totalBytes = size;
                donde = DondeCorre(hayModelo, haySizeVram, vramBytes, size, processor, crudo);
                enTarjeta = donde;
                AnotarConsola("medición /api/ps: " + Corto(crudo));

                // Y ahora si, se descarga.
                DescargarModelo(ModeloOllama);
                try { File.Delete(imagen); } catch { }
                return "carga " + (carga / 1000000) + " ms · decisión " + (total / 1000000) + " ms (" + Math.Round(tokSeg, 1) + " tok/s) · " + donde;
            }
            catch (Exception e)
            {
                error = "no pude medir con Ollama: " + Corto(e.Message);
                return "";
            }
        }

        // La de siempre, para quien solo quiere el resumen.
        internal static string OllamaMedir(out string error, out string enTarjeta, out double segCarga, out double tokSeg, out double segTotal, out long vramBytes, out long totalBytes)
        {
            string donde;
            return OllamaMedir(out error, out enTarjeta, out segCarga, out tokSeg, out segTotal, out vramBytes, out totalBytes, out donde);
        }

        // ---------- traer el modelo ----------
        // Lista cerrada y compilada. El nombre no viene del portal a la linea de comandos:
        // se compara con esta constante y si no es exactamente, no se toca nada.

        internal static bool ModeloPermitido(string nombre)
        {
            if (nombre == null) return false;
            return nombre.Trim() == ModeloOllama;
        }

        // ¿Ya esta en la lista de ollama? Se compara el nombre tal cual, sin adivinar etiquetas.
        internal static bool YaEstaEnLista(string nombre, string listado)
        {
            return NombreEnLista(nombre, listado);
        }

        static string[] CamposDeLinea(string linea)
        {
            return (linea ?? "").Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        internal static bool NombreEnLista(string nombre, string listado)
        {
            if (nombre == null || listado == null) return false;
            string[] lineas = listado.Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lineas.Length; i++)
            {
                string[] campos = CamposDeLinea(lineas[i]);
                if (campos.Length > 0 && campos[0] == nombre.Trim()) return true;
            }
            return false;
        }

        // El tamano que reporta "ollama list" para ese modelo (por ejemplo "3.2 GB").
        internal static string TamanoEnLista(string nombre, string listado)
        {
            if (nombre == null || listado == null) return "";
            string[] lineas = listado.Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lineas.Length; i++)
            {
                string[] campos = CamposDeLinea(lineas[i]);
                if (campos.Length < 2 || campos[0] != nombre.Trim()) continue;
                for (int k = 1; k + 1 < campos.Length; k++)
                {
                    string u = campos[k + 1].ToUpperInvariant();
                    if (u == "GB" || u == "MB" || u == "KB" || u == "B") return campos[k] + " " + campos[k + 1];
                }
            }
            return "";
        }

        // Corre ollama con argumentos fijos. Nada de lo que venga del portal llega aqui.
        internal static bool CorrerOllama(string argumentos, int topeMs, out string salida, out string error)
        {
            salida = ""; error = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(RutaOllamaExe(), argumentos);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    StringBuilder sb = new StringBuilder();
                    p.OutputDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) sb.AppendLine(e.Data); };
                    p.ErrorDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) sb.AppendLine(e.Data); };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(topeMs))
                    {
                        string cual = "";
                        try { cual = p.ProcessName; } catch { }
                        bool sigue = false;
                        try { sigue = !p.HasExited; } catch { }
                        try { p.Kill(); } catch { }
                        salida = sb.ToString().Trim();
                        error = "ollama " + argumentos + " no terminó en " + (topeMs / 1000) + " s; lo solté" +
                            (sigue ? "; el proceso " + cual + " seguía corriendo" : "; el proceso ya no estaba corriendo");
                        return false;
                    }
                    salida = sb.ToString().Trim();
                    if (p.ExitCode != 0)
                    {
                        error = "ollama " + argumentos + " falló (código " + p.ExitCode + "): " + (salida.Length == 0 ? "no dijo nada" : Corto(salida));
                        return false;
                    }
                    return true;
                }
            }
            catch (Exception e)
            {
                error = "no pude correr ollama: " + Corto(e.Message) + ". ¿Está instalado Ollama en esta máquina?";
                return false;
            }
        }

        // La prueba de que el modelo no solo esta en la lista: que conteste. Prompt fijo.
        internal static bool ModeloResponde(string nombre, out string detalle)
        {
            detalle = "";
            DateTime t0 = DateTime.Now;
            try
            {
                string cuerpo = "{\"model\":\"" + nombre + "\",\"prompt\":\"Responde solo con la palabra OK.\",\"stream\":false,\"options\":{\"num_predict\":8}}";
                byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/generate");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 300000;
                req.ReadWriteTimeout = 300000;
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string resp = sr.ReadToEnd();
                    Dictionary<string, object> d = Json(resp);
                    string texto = d == null ? "" : Str(d, "response").Trim();
                    double seg = (DateTime.Now - t0).TotalSeconds;
                    if (texto.Length == 0) { detalle = "contestó vacío"; return false; }
                    if (texto.Length > 60) texto = texto.Substring(0, 60);
                    detalle = "contestó \"" + texto.Replace("\n", " ").Replace("\r", " ") + "\" en " + seg.ToString("0.0") + " s";
                    return true;
                }
            }
            catch (Exception e) { detalle = "no contestó: " + Corto(e.Message); return false; }
        }


        // La linea del paso medir_modelo, en una funcion aparte para poder probar el formato
        // sin tener Ollama: lo que se prueba es que diga carga, velocidad, donde corre y total.
        internal static string LineaDeMedicion(string nombre, double segCarga, double tokSeg, double segTotal, string donde)
        {
            return "modelo " + nombre + ": cargó en " + segCarga.ToString("0.0") + " s; " + tokSeg.ToString("0.0") + " tokens por segundo; " + donde + "; respuesta completa en " + segTotal.ToString("0.0") + " s";
        }

        internal static string LineaDeMedicion(string nombre, double segCarga, double tokSeg, double segTotal, long vramBytes, long totalBytes)
        {
            return LineaDeMedicion(nombre, segCarga, tokSeg, segTotal, DondeCorre(true, true, vramBytes, totalBytes, "", ""));
        }

        // El paso "medir_modelo": llama a OllamaMedir como esta, con prompt e imagen fijos, y
        // devuelve una linea. Si no se puede medir, se detiene con motivo: la orden sale en rojo.
        internal static string MedirModelo(string nombre)
        {
            string modelo = (nombre == null || nombre.Trim().Length == 0) ? ModeloOllama : nombre.Trim();
            if (!ModeloPermitido(modelo))
                throw new Exception("ese modelo no está en la lista cerrada: solo " + ModeloOllama + ". No medí nada");

            string listado, err;
            if (!CorrerOllama("list", 30000, out listado, out err))
                throw new Exception("no pude preguntar qué modelos hay: " + err);
            if (!YaEstaEnLista(modelo, listado))
                throw new Exception("el modelo " + modelo + " no está en esta máquina; primero hay que traerlo, no puedo medir lo que no está");

            string enTarjeta, donde;
            double segCarga, tokSeg, segTotal;
            long vram, total;
            OllamaMedir(out err, out enTarjeta, out segCarga, out tokSeg, out segTotal, out vram, out total, out donde);
            if (err.Length > 0)
                throw new Exception("no pude medir: " + err);

            string linea = LineaDeMedicion(modelo, segCarga, tokSeg, segTotal, donde);
            AnotarConsola(linea);
            return linea;
        }

        // El verbo "traer modelo": comprobar, no repetir, bajar, verificar que responde.
        // Si cualquiera de esas cosas no se cumple, se lanza y la orden sale en rojo.
        internal static string TraerModelo(string nombre)
        {
            if (!ModeloPermitido(nombre))
                throw new Exception("ese modelo no está en la lista cerrada: solo " + ModeloOllama + ". No bajé nada");

            string listado, err;
            if (!CorrerOllama("list", 30000, out listado, out err))
                throw new Exception("no pude preguntar qué modelos hay: " + err);

            if (YaEstaEnLista(nombre, listado))
            {
                string tam0 = TamanoEnLista(nombre, listado);
                string prueba0;
                if (!ModeloResponde(nombre, out prueba0))
                    throw new Exception("el modelo ya estaba (" + (tam0.Length == 0 ? "sin tamaño en la lista" : tam0) + ") pero no responde: " + prueba0);
                return "ya estaba: " + nombre.Trim() + " (" + (tam0.Length == 0 ? "sin tamaño en la lista" : tam0) + "); no lo bajo otra vez; " + prueba0;
            }

            DateTime t0 = DateTime.Now;
            long ms;
            if (!OllamaBajarModelo(nombre.Trim(), 1500 * 1000, out err, out ms))
                throw new Exception("no quedó el modelo: " + err);
            long seg = (long)(DateTime.Now - t0).TotalSeconds;

            // Verificacion obligatoria: la lista lo muestra con tamano Y responde.
            string listado2;
            if (!CorrerOllama("list", 30000, out listado2, out err))
                throw new Exception("el modelo bajó pero no pude comprobar la lista: " + err);
            string tam = TamanoEnLista(nombre, listado2);
            if (tam.Length == 0)
                throw new Exception("el modelo bajó pero \"ollama list\" no lo muestra con tamaño: no lo doy por bueno");

            string prueba;
            if (!ModeloResponde(nombre, out prueba))
                throw new Exception("el modelo está en la lista (" + tam + ") pero no responde: " + prueba);

            AnotarConsola("modelo " + nombre.Trim() + " listo en " + seg + " s, tamaño " + tam);
            return "modelo " + nombre.Trim() + " listo en " + seg + " s; tamaño " + tam + "; " + prueba;
        }

        internal static string EstadoOllama()
        {
            string exe = "";
            try { exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"); } catch { }
            bool hay = exe.Length > 0 && File.Exists(exe);
            string version = "";
            if (hay)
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
            int procesos = 0;
            try { procesos = Process.GetProcessesByName("ollama").Length + Process.GetProcessesByName("ollama app").Length; } catch { }
            string linea = "Ollama: archivo " + (hay ? "sí" : "no") + "; localhost:11434 " + (contesta ? "contesta" : "no contesta") +
                "; versión " + (version.Length > 0 ? version : "sin decir") + "; modelos " + (modelos.Length == 0 ? "ninguno" : modelos) +
                "; procesos corriendo " + procesos;
            AnotarConsola("ollama estado: " + linea);
            return linea;
        }

        // Prueba completa: ¿está Ollama? ¿está el modelo? ¿cuánto tarda y dónde corre?
        internal static int PruebaOllama(string accion)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA OLLAMA " + DateTime.Now.ToString("s"));
            string modelos;
            bool vivo = OllamaVivo(out modelos);
            sb.AppendLine("ollama corriendo: " + (vivo ? "sí" : "no") + (vivo ? " (modelos: " + (modelos.Length == 0 ? "ninguno" : modelos) + ")" : ""));
            if (!vivo)
            {
                sb.AppendLine("OMITIDO Ollama no está corriendo en esta máquina: aquí no se puede medir nada");
                sb.AppendLine("PRUEBA OLLAMA OMITIDA");
                try { File.WriteAllText(Path.Combine(Carpeta, "prueba-ollama.txt"), sb.ToString()); } catch { }
                Console.Write(sb.ToString());
                return 2;
            }
            int fallos = 0;
            if (accion == "bajar")
            {
                string error; long ms;
                bool ok = OllamaBajarModelo(out error, out ms);
                sb.AppendLine((ok ? "ok    " : "FALLO ") + "descarga de " + ModeloOllama + " en " + (ms / 1000) + " s" + (ok ? "" : ": " + error));
                if (!ok) fallos++;
            }
            string error2; string enTarjeta;
            string medida = OllamaMedir(out error2, out enTarjeta);
            if (medida.Length == 0) { sb.AppendLine("FALLO " + error2); fallos++; }
            else sb.AppendLine("medición: " + medida);
            if (enTarjeta.StartsWith("parcial") || enTarjeta.StartsWith("no se pudo"))
            {
                sb.AppendLine("AVISO el modelo no quedó entero en la tarjeta: en esta máquina va a ir lento");
            }
            sb.AppendLine(fallos == 0 ? "PRUEBA OLLAMA OK" : ("PRUEBA OLLAMA FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-ollama.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Prueba del paso estado_ollama: dos cosas. Primero, que la linea traiga los tres
        // datos que importan (archivo, 11434, version) sin fingir cuando no hay Ollama.
        // Segundo, y mas importante, que el paso exista de verdad en el ejecutor de ordenes:
        // se arma una orden local con ese paso y se corre por el mismo camino que usa el
        // portal. Un paso que no existe se reporta como "paso desconocido" y esto se pone rojo.
        internal static int PruebaEstadoOllama()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA ESTADO OLLAMA " + DateTime.Now.ToString("s"));

            string exeP = "";
            try { exeP = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"); } catch { }
            bool habia = exeP.Length > 0 && File.Exists(exeP);

            string linea = "";
            try { linea = EstadoOllama(); }
            catch (Exception e) { sb.AppendLine("FALLO  EstadoOllama reviento: " + e.Message); fallos++; }
            sb.AppendLine("linea: " + linea);

            foreach (string campo in new string[] { "Ollama: archivo", "localhost:11434", "versión", "modelos", "procesos corriendo" })
            {
                bool ok = linea.Contains(campo);
                sb.AppendLine((ok ? "ok   " : "FALLO") + "  la linea trae \"" + campo + "\"");
                if (!ok) fallos++;
            }

            bool hay = linea.Contains("archivo sí");
            if (!hay)
            {
                bool dice = linea.Contains("archivo no") && linea.Contains("localhost:11434 no contesta");
                sb.AppendLine((dice ? "ok   " : "FALLO") + "  sin Ollama lo dice tal cual, sin inventar que si esta");
                if (!dice) fallos++;
            }
            else sb.AppendLine("ok   aqui si hay Ollama: " + (linea.Contains("localhost:11434 contesta") ? "y contesta" : "pero no contesta"));

            // El paso es de solo mirar: no puede dejar nada instalado.
            bool despues = exeP.Length > 0 && File.Exists(exeP);
            bool okNoInstala = (habia == despues);
            sb.AppendLine((okNoInstala ? "ok   " : "FALLO") + "  no instalo nada (antes " + (habia ? "si" : "no") + ", despues " + (despues ? "si" : "no") + ")");
            if (!okNoInstala) fallos++;

            // El camino de verdad: la orden con ese paso, por el ejecutor.
            string plan = Path.Combine(Carpeta, "plan.txt");
            try { if (File.Exists(plan)) File.Delete(plan); } catch { }
            try
            {
                Dictionary<string, object> orden = new Dictionary<string, object>();
                orden["id"] = "local";
                object[] pasos = new object[1];
                Dictionary<string, object> p1 = new Dictionary<string, object>();
                p1["tipo"] = "estado_ollama";
                pasos[0] = p1;
                orden["pasos"] = pasos;
                Plan(orden);
                string txt = File.Exists(plan) ? File.ReadAllText(plan) : "";
                bool corrio = txt.Contains("estado_ollama -> ok:");
                bool conocido = !txt.Contains("paso desconocido");
                sb.AppendLine((corrio ? "ok   " : "FALLO") + "  la orden con el paso estado_ollama corrio por el ejecutor");
                sb.AppendLine((conocido ? "ok   " : "FALLO") + "  el ejecutor conoce el paso (no dice paso desconocido)");
                if (!corrio) fallos++;
                if (!conocido) fallos++;
                sb.AppendLine("plan.txt: " + txt.Replace("\r", "").Replace("\n", " | ").Trim());
            }
            catch (Exception e) { sb.AppendLine("FALLO  la orden con el paso estado_ollama reviento: " + e.Message); fallos++; }

            sb.AppendLine(fallos == 0 ? "PRUEBA ESTADO OLLAMA OK" : ("PRUEBA ESTADO OLLAMA FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-estado-ollama.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Prueba del verbo "traer modelo". En el runner no hay Ollama, asi que lo que se
        // prueba aqui es: la lista cerrada, que no repita lo que ya esta, el presupuesto,
        // que sin Ollama falle con motivo (rojo de verdad) y que el paso exista en el ejecutor.
        internal static int PruebaTraerModelo()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA TRAER MODELO " + DateTime.Now.ToString("s"));

            // 1) Lista cerrada.
            string[] siPermitidos = new string[] { "qwen2.5vl:3b", "  qwen2.5vl:3b  " };
            for (int i = 0; i < siPermitidos.Length; i++)
            {
                bool ok = ModeloPermitido(siPermitidos[i]);
                sb.AppendLine((ok ? "ok   " : "FALLO") + "  permitido \"" + siPermitidos[i] + "\"");
                if (!ok) fallos++;
            }
            string[] noPermitidos = new string[] { "", "llama3", "qwen2.5vl", "qwen2.5vl:7b", "Qwen2.5VL:3B", "qwen2.5vl:3b extra", "qwen2.5vl:3b\r\nrm -rf /" };
            for (int i = 0; i < noPermitidos.Length; i++)
            {
                bool ok = !ModeloPermitido(noPermitidos[i]);
                sb.AppendLine((ok ? "ok   " : "FALLO") + "  rechazado \"" + noPermitidos[i].Replace("\r", "").Replace("\n", " ") + "\"");
                if (!ok) fallos++;
            }

            // 2) Ya esta en la lista: no se vuelve a bajar.
            string listado = "NAME\tID\tSIZE\tMODIFIED\nqwen2.5vl:3b\ta1b2c3\t3.2 GB\t2 hours ago\n";
            bool ya = YaEstaEnLista("qwen2.5vl:3b", listado);
            sb.AppendLine((ya ? "ok   " : "FALLO") + "  ya esta en la lista -> no se baja otra vez");
            if (!ya) fallos++;
            bool otro = YaEstaEnLista("qwen2.5vl:7b", listado);
            sb.AppendLine((!otro ? "ok   " : "FALLO") + "  otro modelo no cuenta como que ya esta");
            if (otro) fallos++;
            bool vacio = YaEstaEnLista("qwen2.5vl:3b", "");
            sb.AppendLine((!vacio ? "ok   " : "FALLO") + "  lista vacia no cuenta como que ya esta");
            if (vacio) fallos++;

            // 3) El tamano se lee de la lista, que es parte de la verificacion.
            string tam = TamanoEnLista("qwen2.5vl:3b", listado);
            bool okTam = (tam == "3.2 GB");
            sb.AppendLine((okTam ? "ok   " : "FALLO") + "  tamaño en la lista: \"" + tam + "\" (esperaba \"3.2 GB\")");
            if (!okTam) fallos++;

            // 4) Presupuesto propio del verbo.
            Dictionary<string, object> o = new Dictionary<string, object>();
            o["id"] = "tope-traer";
            object[] pasos = new object[1];
            Dictionary<string, object> p1 = new Dictionary<string, object>();
            p1["tipo"] = "traer_modelo";
            p1["modelo"] = ModeloOllama;
            pasos[0] = p1;
            o["pasos"] = pasos;
            int tope = TopeDeOrden(o);
            bool okTope = (tope == 1800);
            sb.AppendLine((okTope ? "ok   " : "FALLO") + "  tope de traer modelo: " + tope + " s (esperaba 1800)");
            if (!okTope) fallos++;

            // 5) Un nombre que no esta en la lista se rechaza antes de tocar nada.
            try
            {
                TraerModelo("llama3");
                sb.AppendLine("FALLO  acepto un modelo que no esta en la lista");
                fallos++;
            }
            catch (Exception e)
            {
                bool dice = e.Message.Contains("lista cerrada");
                sb.AppendLine((dice ? "ok   " : "FALLO") + "  rechaza llama3: " + e.Message);
                if (!dice) fallos++;
            }

            // 6) Sin Ollama, el verbo tiene que fallar con motivo (rojo, no verde).
            string exeP = "";
            try { exeP = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"); } catch { }
            bool hayOllama = exeP.Length > 0 && File.Exists(exeP);
            try
            {
                string r = TraerModelo(ModeloOllama);
                if (hayOllama) sb.AppendLine("ok   hay Ollama en esta maquina: " + r);
                else { sb.AppendLine("FALLO  sin Ollama dijo que si: " + r); fallos++; }
            }
            catch (Exception e)
            {
                if (hayOllama) sb.AppendLine("AVISO hay Ollama y el verbo se detuvo: " + e.Message);
                else
                {
                    bool dice = e.Message.ToLower().Contains("ollama");
                    sb.AppendLine((dice ? "ok   " : "FALLO") + "  sin Ollama se detiene con motivo: " + e.Message);
                    if (!dice) fallos++;
                }
            }

            // 7) El paso existe en el ejecutor: la orden corre y su linea queda en plan.txt.
            string plan = Path.Combine(Carpeta, "plan.txt");
            try { if (File.Exists(plan)) File.Delete(plan); } catch { }
            try
            {
                Dictionary<string, object> orden = new Dictionary<string, object>();
                orden["id"] = "local";
                object[] ps = new object[1];
                Dictionary<string, object> q = new Dictionary<string, object>();
                q["tipo"] = "traer_modelo";
                q["modelo"] = ModeloOllama;
                ps[0] = q;
                orden["pasos"] = ps;
                Plan(orden);
                string txt = File.Exists(plan) ? File.ReadAllText(plan) : "";
                bool corrio = txt.Contains("traer_modelo -> ");
                bool conocido = !txt.Contains("paso desconocido");
                sb.AppendLine((corrio ? "ok   " : "FALLO") + "  la orden con el paso traer_modelo corrio por el ejecutor");
                sb.AppendLine((conocido ? "ok   " : "FALLO") + "  el ejecutor conoce el paso (no dice paso desconocido)");
                if (!corrio) fallos++;
                if (!conocido) fallos++;
                if (!hayOllama)
                {
                    bool rojo = txt.Contains("FALLO:");
                    sb.AppendLine((rojo ? "ok   " : "FALLO") + "  sin Ollama el paso sale en rojo, no en verde");
                    if (!rojo) fallos++;
                }
                sb.AppendLine("plan.txt: " + txt.Replace("\r", "").Replace("\n", " | ").Trim());
            }
            catch (Exception e) { sb.AppendLine("FALLO  la orden con traer_modelo reviento: " + e.Message); fallos++; }

            sb.AppendLine(fallos == 0 ? "PRUEBA TRAER MODELO OK" : ("PRUEBA TRAER MODELO FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-traer-modelo.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Prueba del paso medir_modelo: el formato de la linea (con numeros inventados, que es
        // lo que se puede probar sin Ollama), el tope, que un modelo que no esta se rechace,
        // que sin Ollama se detenga con motivo y que por el ejecutor la orden salga en rojo.
        internal static int PruebaMedirModelo()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA MEDIR MODELO " + DateTime.Now.ToString("s"));

            // 1) El formato pedido: carga, velocidad, donde corre, total.
            string lTarjeta = LineaDeMedicion(ModeloOllama, 3.2, 24.7, 48.6, 3400L * 1024 * 1024, 3500L * 1024 * 1024);
            string esperadoTarjeta = "modelo " + ModeloOllama + ": cargó en 3.2 s; 24.7 tokens por segundo; en la tarjeta (3400 MB de VRAM); sin campo processor; respuesta completa en 48.6 s";
            bool okTarjeta = (lTarjeta == esperadoTarjeta);
            sb.AppendLine((okTarjeta ? "ok   " : "FALLO") + "  linea en tarjeta: " + lTarjeta);
            if (!okTarjeta) { sb.AppendLine("       esperaba: " + esperadoTarjeta); fallos++; }

            string lCpu = LineaDeMedicion(ModeloOllama, 61.0, 4.5, 120.3, 0, 3500L * 1024 * 1024);
            bool okCpu = lCpu.Contains("en CPU") && lCpu.Contains("cargó en 61.0 s") && lCpu.Contains("4.5 tokens por segundo") && lCpu.Contains("respuesta completa en 120.3 s");
            sb.AppendLine((okCpu ? "ok   " : "FALLO") + "  linea en CPU: " + lCpu);
            if (!okCpu) fallos++;

            string lParcial = LineaDeMedicion(ModeloOllama, 5.0, 10.0, 20.0, 1000L * 1024 * 1024, 3500L * 1024 * 1024);
            bool okParcial = lParcial.Contains("solo en parte") && lParcial.Contains("1000 MB") && lParcial.Contains("3500 MB");
            sb.AppendLine((okParcial ? "ok   " : "FALLO") + "  linea a medias (parte en tarjeta): " + lParcial);
            if (!okParcial) fallos++;


            // 1b) /api/ps de verdad: los dos casos que importan, con la respuesta cruda.
            string psTarjeta = "{\"models\":[{\"name\":\"qwen2.5vl:3b\",\"size\":5800000000,\"size_vram\":5400000000,\"processor\":\"gpu\"}]}";
            long sv, sz; bool haySv; string proc, motivo;
            bool m1 = LeerPs(psTarjeta, ModeloOllama, out sv, out sz, out haySv, out proc, out motivo);
            string d1 = DondeCorre(m1, haySv, sv, sz, proc, psTarjeta);
            bool okD1 = m1 && haySv && sv == 5400000000 && d1.Contains("en la tarjeta (5149 MB de VRAM)") && d1.Contains("processor \"gpu\"");
            sb.AppendLine((okD1 ? "ok   " : "FALLO") + "  ps con size_vram mayor que cero: " + d1);
            if (!okD1) fallos++;

            string psCero = "{\"models\":[{\"name\":\"qwen2.5vl:3b\",\"size\":5800000000,\"size_vram\":0,\"processor\":\"cpu\"}]}";
            bool m2 = LeerPs(psCero, ModeloOllama, out sv, out sz, out haySv, out proc, out motivo);
            string d2 = DondeCorre(m2, haySv, sv, sz, proc, psCero);
            bool okD2 = m2 && haySv && sv == 0 && d2.StartsWith("en CPU") && d2.Contains("processor \"cpu\"");
            sb.AppendLine((okD2 ? "ok   " : "FALLO") + "  ps con size_vram en cero: " + d2);
            if (!okD2) fallos++;

            string psSinVram = "{\"models\":[{\"name\":\"qwen2.5vl:3b\",\"size\":5800000000}]}";
            bool m3 = LeerPs(psSinVram, ModeloOllama, out sv, out sz, out haySv, out proc, out motivo);
            string d3 = DondeCorre(m3, haySv, sv, sz, proc, psSinVram);
            bool okD3 = m3 && !haySv && d3.Contains("no trae size_vram") && d3.Contains("respuesta cruda");
            sb.AppendLine((okD3 ? "ok   " : "FALLO") + "  ps sin size_vram no se convierte en \"en CPU\": " + d3);
            if (!okD3) fallos++;

            string psVacio = "{\"models\":[]}";
            bool m4 = LeerPs(psVacio, ModeloOllama, out sv, out sz, out haySv, out proc, out motivo);
            string d4 = DondeCorre(m4, haySv, sv, sz, proc, psVacio);
            bool okD4 = !m4 && d4.Contains("no pude saber") && d4.Contains("respuesta cruda");
            sb.AppendLine((okD4 ? "ok   " : "FALLO") + "  modelo ausente en ps: " + d4);
            if (!okD4) fallos++;

            // 2) Tope propio del paso.
            Dictionary<string, object> o = new Dictionary<string, object>();
            o["id"] = "tope-medir";
            object[] pasos = new object[1];
            Dictionary<string, object> p1 = new Dictionary<string, object>();
            p1["tipo"] = "medir_modelo";
            p1["modelo"] = ModeloOllama;
            pasos[0] = p1;
            o["pasos"] = pasos;
            int tope = TopeDeOrden(o);
            bool okTope = (tope == 600);
            sb.AppendLine((okTope ? "ok   " : "FALLO") + "  tope de medir modelo: " + tope + " s (esperaba 600)");
            if (!okTope) fallos++;

            // 3) Nombre fuera de la lista: se rechaza antes de medir nada.
            try
            {
                MedirModelo("llama3");
                sb.AppendLine("FALLO  midio un modelo que no esta en la lista");
                fallos++;
            }
            catch (Exception e)
            {
                bool dice = e.Message.Contains("lista cerrada");
                sb.AppendLine((dice ? "ok   " : "FALLO") + "  rechaza llama3: " + e.Message);
                if (!dice) fallos++;
            }

            // 4) Sin Ollama (o sin el modelo): se detiene con motivo, no devuelve numeros falsos.
            string exeP = "";
            try { exeP = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"); } catch { }
            bool hayOllama = exeP.Length > 0 && File.Exists(exeP);
            try
            {
                string r = MedirModelo(ModeloOllama);
                if (hayOllama) sb.AppendLine("ok   hay Ollama en esta maquina: " + r);
                else { sb.AppendLine("FALLO  sin Ollama devolvio una medicion: " + r); fallos++; }
            }
            catch (Exception e)
            {
                if (hayOllama) sb.AppendLine("AVISO hay Ollama y la medicion se detuvo: " + e.Message);
                else
                {
                    bool dice = e.Message.ToLower().Contains("ollama");
                    sb.AppendLine((dice ? "ok   " : "FALLO") + "  sin Ollama se detiene con motivo: " + e.Message);
                    if (!dice) fallos++;
                }
            }

            // 5) El paso existe en el ejecutor y su linea queda en plan.txt.
            string plan = Path.Combine(Carpeta, "plan.txt");
            try { if (File.Exists(plan)) File.Delete(plan); } catch { }
            try
            {
                Dictionary<string, object> orden = new Dictionary<string, object>();
                orden["id"] = "local";
                object[] ps = new object[1];
                Dictionary<string, object> q = new Dictionary<string, object>();
                q["tipo"] = "medir_modelo";
                q["modelo"] = ModeloOllama;
                ps[0] = q;
                orden["pasos"] = ps;
                Plan(orden);
                string txt = File.Exists(plan) ? File.ReadAllText(plan) : "";
                bool corrio = txt.Contains("medir_modelo -> ");
                bool conocido = !txt.Contains("paso desconocido");
                sb.AppendLine((corrio ? "ok   " : "FALLO") + "  la orden con el paso medir_modelo corrio por el ejecutor");
                sb.AppendLine((conocido ? "ok   " : "FALLO") + "  el ejecutor conoce el paso (no dice paso desconocido)");
                if (!corrio) fallos++;
                if (!conocido) fallos++;
                if (!hayOllama)
                {
                    bool rojo = txt.Contains("FALLO:");
                    sb.AppendLine((rojo ? "ok   " : "FALLO") + "  sin Ollama el paso sale en rojo, no en verde");
                    if (!rojo) fallos++;
                }
                sb.AppendLine("plan.txt: " + txt.Replace("\r", "").Replace("\n", " | ").Trim());
            }
            catch (Exception e) { sb.AppendLine("FALLO  la orden con medir_modelo reviento: " + e.Message); fallos++; }

            sb.AppendLine(fallos == 0 ? "PRUEBA MEDIR MODELO OK" : ("PRUEBA MEDIR MODELO FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-medir-modelo.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }
    }
}
