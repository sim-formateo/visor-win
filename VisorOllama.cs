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
            error = ""; ms = 0;
            DateTime t0 = DateTime.Now;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(RutaOllamaExe(), "pull " + ModeloOllama);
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
                    if (!p.WaitForExit(45 * 60 * 1000))
                    {
                        try { p.Kill(); } catch { }
                        ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                        error = "la descarga del modelo no terminó en 45 minutos";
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
            error = ""; enTarjeta = "no se pudo saber";
            try
            {
                string imagen = ImagenDePrueba();
                byte[] bytes = File.ReadAllBytes(imagen);
                string b64 = Convert.ToBase64String(bytes);
                string cuerpo = "{\"model\":\"" + ModeloOllama + "\",\"prompt\":\"Responde solo con la palabra OK.\",\"images\":[\"" + b64 + "\"],\"stream\":false,\"keep_alive\":\"0s\",\"options\":{\"num_predict\":8,\"num_ctx\":2048}}";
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
                double tokSeg = eval > 0 ? (evalCount * 1000000000.0 / eval) : 0;
                // En que se cargo: /api/ps dice cuanto ocupa en la tarjeta.
                try
                {
                    System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/ps");
                    rq.Timeout = 5000;
                    using (System.Net.HttpWebResponse rr = (System.Net.HttpWebResponse)rq.GetResponse())
                    using (StreamReader sr2 = new StreamReader(rr.GetResponseStream(), Encoding.UTF8))
                    {
                        Dictionary<string, object> ps = Json(sr2.ReadToEnd());
                        object o;
                        if (ps != null && ps.TryGetValue("models", out o) && o is System.Collections.IEnumerable)
                        {
                            foreach (object m in (System.Collections.IEnumerable)o)
                            {
                                Dictionary<string, object> mm = m as Dictionary<string, object>;
                                if (mm == null) continue;
                                long vram = Num64(mm, "size_vram");
                                long tam = Num64(mm, "size");
                                if (tam > 0 && vram > 0)
                                    enTarjeta = vram >= tam * 0.9 ? ("sí, " + (vram / (1024 * 1024)) + " MB en la tarjeta") : ("parcial: " + (vram / (1024 * 1024)) + " MB en tarjeta de " + (tam / (1024 * 1024)) + " MB");
                                break;
                            }
                        }
                    }
                }
                catch { }
                try { File.Delete(imagen); } catch { }
                return "carga " + (carga / 1000000) + " ms · decisión " + (total / 1000000) + " ms (" + Math.Round(tokSeg, 1) + " tok/s) · en tarjeta: " + enTarjeta;
            }
            catch (Exception e)
            {
                error = "no pude medir con Ollama: " + Corto(e.Message);
                return "";
            }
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

        // El estado, para una orden que solo quiere saber si Ollama quedó. Sin instalar nada.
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
    }
}
