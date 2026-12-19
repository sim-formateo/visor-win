using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

// Visor - diagnostico de la tarjeta, solo lectura.
//
// Lo que se quiere saber: por que Ollama corre en el procesador cuando hay una GTX 1060
// parada. Este paso no arregla nada: mira y dice. Una linea por dato, literal.
//
// El orden de causas que se quiere confirmar o descartar:
//   a) controlador de NVIDIA anterior a 551.61 (Ollama no usa la GPU por debajo de eso)
//   b) biblioteca CUDA en .tmp o en cero por la actualizacion automatica
//   c) CUDA_VISIBLE_DEVICES con un valor viejo, que esconde todas las tarjetas
//   d) tarjeta por debajo del minimo soportado
namespace Visor
{
    static partial class Programa
    {
        // El defecto conocido de Windows: la actualizacion automatica deja la biblioteca
        // CUDA como .tmp (o en cero) y Ollama se cae a CPU sin decir por que.
        internal static string ClasificarCuda(bool hayDll, long bytesDll, bool hayTmp, long bytesTmp)
        {
            if (hayTmp)
                return "cuda: la biblioteca está como .tmp (" + (bytesTmp / (1024 * 1024)) + " MB), no como .dll: " +
                    "ese es el defecto conocido de la actualización automática; se arregla reinstalando Ollama";
            if (hayDll && bytesDll <= 0)
                return "cuda: ggml-cuda.dll está en cero bytes: ese es el defecto conocido de la actualización automática; se arregla reinstalando Ollama";
            if (hayDll)
                return "cuda: ggml-cuda.dll presente, " + (bytesDll / (1024 * 1024)) + " MB (" + bytesDll + " bytes)";
            return "cuda: no encontré ggml-cuda.dll en la carpeta de Ollama (puede ser una instalación sin CUDA)";
        }

        // Solo las lineas del registro que hablan de la tarjeta. Nada del archivo entero.
        internal static List<string> LineasDeGpu(string[] lineas, int maximo)
        {
            List<string> salida = new List<string>();
            if (lineas == null) return salida;
            string[] marcas = new string[] { "cuda", "library", "gpu", "vram", "no compatible" };
            for (int i = 0; i < lineas.Length; i++)
            {
                string l = lineas[i] ?? "";
                if (l.Trim().Length == 0) continue;
                string baja = l.ToLowerInvariant();
                bool vale = false;
                for (int k = 0; k < marcas.Length; k++) if (baja.Contains(marcas[k])) vale = true;
                if (!vale) continue;
                salida.Add(l.Trim());
            }
            // Se queda con las ultimas: las de arranque mas reciente son las que importan.
            if (salida.Count > maximo) salida = salida.GetRange(salida.Count - maximo, maximo);
            return salida;
        }

        static string CorrerNvidiaSmi()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("nvidia-smi",
                    "--query-gpu=name,driver_version,memory.total,memory.used --format=csv,noheader");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string salida = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(20000);
                    salida = (salida ?? "").Trim();
                    if (salida.Length == 0) return "nvidia-smi: no dijo nada (código " + p.ExitCode + ")";
                    return "nvidia-smi: " + salida.Replace("\r", "").Replace("\n", " | ");
                }
            }
            catch (Exception e)
            {
                return "nvidia-smi: no lo pude correr (" + Corto(e.Message) + "): sin controlador de NVIDIA o fuera del PATH";
            }
        }

        static string VersionDelServidorOllama()
        {
            try
            {
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/version");
                req.Method = "GET";
                req.Timeout = 5000;
                req.ReadWriteTimeout = 5000;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    Dictionary<string, object> d = Json(sr.ReadToEnd());
                    string v = d == null ? "" : Str(d, "version");
                    return "ollama servidor: " + (v.Length == 0 ? "contestó sin versión" : v) + " (el que está corriendo, no el instalador)";
                }
            }
            catch (Exception e)
            {
                return "ollama servidor: no contesta en localhost:11434 (" + Corto(e.Message) + ")";
            }
        }

        static string VariableDeUsuario(string nombre)
        {
            string usuario = "";
            string maquina = "";
            try { usuario = Environment.GetEnvironmentVariable(nombre, EnvironmentVariableTarget.User) ?? ""; } catch { }
            try { maquina = Environment.GetEnvironmentVariable(nombre, EnvironmentVariableTarget.Machine) ?? ""; } catch { }
            if (usuario.Length == 0 && maquina.Length == 0) return nombre + ": no definida";
            if (usuario.Length > 0) return nombre + ": definida en el usuario = \"" + usuario + "\"" +
                (usuario.Trim() == "0" ? "" : " (ojo: un valor viejo esconde todas las tarjetas)");
            return nombre + ": definida en la máquina = \"" + maquina + "\"";
        }

        // El paso "diagnostico_gpu": solo mira. Devuelve una linea por dato.
        internal static string DiagnosticoGpu()
        {
            StringBuilder sb = new StringBuilder();
            int datos = 0;

            string smi = CorrerNvidiaSmi();
            sb.AppendLine(smi);
            if (!smi.StartsWith("nvidia-smi: no")) datos++;

            string ver = VersionDelServidorOllama();
            sb.AppendLine(ver);
            if (ver.StartsWith("ollama servidor: ") && !ver.Contains("no contesta")) datos++;

            string log = "";
            try { log = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ollama", "server.log"); } catch { }
            if (log.Length > 0 && File.Exists(log))
            {
                try
                {
                    string[] lineas = File.ReadAllLines(log);
                    List<string> utiles = LineasDeGpu(lineas, 40);
                    sb.AppendLine("registro GPU: " + utiles.Count + " líneas de " + lineas.Length + " en server.log");
                    for (int i = 0; i < utiles.Count; i++) sb.AppendLine("registro: " + utiles[i]);
                    if (utiles.Count > 0) datos++;
                }
                catch (Exception e) { sb.AppendLine("registro GPU: no pude leer server.log (" + Corto(e.Message) + ")"); }
            }
            else sb.AppendLine("registro GPU: no hay server.log en " + (log.Length > 0 ? log : "%LOCALAPPDATA%\\Ollama"));

            string carpeta = "";
            try { carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama"); } catch { }
            bool hayDll = false, hayTmp = false;
            long bytesDll = 0, bytesTmp = 0;
            try
            {
                if (carpeta.Length > 0 && Directory.Exists(carpeta))
                {
                    string dll = Path.Combine(carpeta, "ggml-cuda.dll");
                    string tmp = Path.Combine(carpeta, "ggml-cuda.dll.tmp");
                    hayDll = File.Exists(dll);
                    if (hayDll) bytesDll = new FileInfo(dll).Length;
                    hayTmp = File.Exists(tmp);
                    if (hayTmp) bytesTmp = new FileInfo(tmp).Length;
                }
            }
            catch { }
            string cuda = ClasificarCuda(hayDll, bytesDll, hayTmp, bytesTmp);
            sb.AppendLine(cuda);
            if (hayDll || hayTmp) datos++;

            string variable = VariableDeUsuario("CUDA_VISIBLE_DEVICES");
            sb.AppendLine(variable);
            // Que diga "no definida" no es un dato de la tarjeta: es la ausencia. Solo cuenta
            // si de verdad esta definida, que es cuando puede estar escondiendo las tarjetas.
            if (!variable.Contains(": no definida")) datos++;

            AnotarConsola("diagnostico_gpu: " + datos + " datos");
            if (datos == 0)
                throw new Exception("no pude leer ningún dato de la tarjeta: ni nvidia-smi, ni el servidor de Ollama, ni el registro. No invento un diagnóstico");
            return sb.ToString().TrimEnd();
        }

        // Prueba del paso diagnostico_gpu. En el runner no hay tarjeta ni Ollama, asi que lo
        // que se prueba es lo que se puede probar de verdad: el filtro del registro, la
        // clasificacion de la biblioteca CUDA (incluido el defecto del .tmp), el tope, que
        // sin nada que leer se detenga en vez de inventar, y que el paso exista en el ejecutor.
        internal static int PruebaDiagnosticoGpu()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA DIAGNOSTICO GPU " + DateTime.Now.ToString("s"));

            string[] registro = new string[] {
                "time=2026-12-19T15:00:00 level=INFO msg=\"Listening on 127.0.0.1:11434\"",
                "time=2026-12-19T15:00:01 level=INFO msg=\"looking for compatible GPUs\"",
                "time=2026-12-19T15:00:02 level=INFO msg=\"no compatible GPUs were discovered\"",
                "time=2026-12-19T15:00:03 level=INFO msg=\"library=CUDA compute=6.1 driver=560.94\"",
                "time=2026-12-19T15:00:04 level=INFO msg=\"total VRAM=6144 MiB\"",
                "time=2026-12-19T15:00:05 level=INFO msg=\"llama runner started\""
            };
            List<string> utiles = LineasDeGpu(registro, 40);
            bool okFiltro = (utiles.Count == 4);
            sb.AppendLine((okFiltro ? "ok   " : "FALLO") + "  del registro salen 4 líneas de 6 (las de GPU); salieron " + utiles.Count);
            if (!okFiltro) fallos++;
            bool traeNoCompatible = false;
            for (int i = 0; i < utiles.Count; i++) if (utiles[i].Contains("no compatible")) traeNoCompatible = true;
            sb.AppendLine((traeNoCompatible ? "ok   " : "FALLO") + "  la línea de \"no compatible\" no se pierde");
            if (!traeNoCompatible) fallos++;
            bool sinRuido = true;
            for (int i = 0; i < utiles.Count; i++) if (utiles[i].Contains("Listening on") || utiles[i].Contains("llama runner")) sinRuido = false;
            sb.AppendLine((sinRuido ? "ok   " : "FALLO") + "  el ruido del registro no se cuela");
            if (!sinRuido) fallos++;

            string normal = ClasificarCuda(true, 412L * 1024 * 1024, false, 0);
            bool okNormal = normal.Contains("ggml-cuda.dll presente") && normal.Contains("412 MB");
            sb.AppendLine((okNormal ? "ok   " : "FALLO") + "  " + normal);
            if (!okNormal) fallos++;
            string comoTmp = ClasificarCuda(false, 0, true, 412L * 1024 * 1024);
            bool okTmp = comoTmp.Contains(".tmp") && comoTmp.Contains("defecto conocido") && comoTmp.Contains("reinstalando");
            sb.AppendLine((okTmp ? "ok   " : "FALLO") + "  " + comoTmp);
            if (!okTmp) fallos++;
            string enCero = ClasificarCuda(true, 0, false, 0);
            bool okCero = enCero.Contains("cero bytes") && enCero.Contains("defecto conocido");
            sb.AppendLine((okCero ? "ok   " : "FALLO") + "  " + enCero);
            if (!okCero) fallos++;
            string sinNada = ClasificarCuda(false, 0, false, 0);
            bool okSin = sinNada.Contains("no encontré ggml-cuda.dll");
            sb.AppendLine((okSin ? "ok   " : "FALLO") + "  " + sinNada);
            if (!okSin) fallos++;

            Dictionary<string, object> o = new Dictionary<string, object>();
            o["id"] = "tope-diag";
            object[] pasos = new object[1];
            Dictionary<string, object> p1 = new Dictionary<string, object>();
            p1["tipo"] = "diagnostico_gpu";
            pasos[0] = p1;
            o["pasos"] = pasos;
            int tope = TopeDeOrden(o);
            bool okTope = (tope == 300);
            sb.AppendLine((okTope ? "ok   " : "FALLO") + "  tope de diagnostico_gpu: " + tope + " s (esperaba 300)");
            if (!okTope) fallos++;

            try
            {
                string r = DiagnosticoGpu();
                sb.AppendLine("aviso el diagnostico trajo datos en esta maquina:");
                string[] lineas = r.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lineas.Length && i < 12; i++) sb.AppendLine("       " + lineas[i]);
                bool cinco = r.Contains("nvidia-smi:") && r.Contains("ollama servidor:") && r.Contains("registro") && r.Contains("cuda:") && r.Contains("CUDA_VISIBLE_DEVICES:");
                sb.AppendLine((cinco ? "ok   " : "FALLO") + "  la salida trae las cinco secciones");
                if (!cinco) fallos++;
            }
            catch (Exception e)
            {
                bool dice = e.Message.Contains("no pude leer ningún dato");
                sb.AppendLine((dice ? "ok   " : "FALLO") + "  sin nada que leer se detiene con motivo: " + e.Message);
                if (!dice) fallos++;
            }

            string plan = Path.Combine(Carpeta, "plan.txt");
            try { if (File.Exists(plan)) File.Delete(plan); } catch { }
            try
            {
                Dictionary<string, object> orden = new Dictionary<string, object>();
                orden["id"] = "local";
                object[] ps = new object[1];
                Dictionary<string, object> q = new Dictionary<string, object>();
                q["tipo"] = "diagnostico_gpu";
                ps[0] = q;
                orden["pasos"] = ps;
                Plan(orden);
                string txt = File.Exists(plan) ? File.ReadAllText(plan) : "";
                bool corrio = txt.Contains("diagnostico_gpu -> ");
                bool conocido = !txt.Contains("paso desconocido");
                sb.AppendLine((corrio ? "ok   " : "FALLO") + "  la orden con el paso diagnostico_gpu corrio por el ejecutor");
                sb.AppendLine((conocido ? "ok   " : "FALLO") + "  el ejecutor conoce el paso (no dice paso desconocido)");
                if (!corrio) fallos++;
                if (!conocido) fallos++;
                sb.AppendLine("plan.txt: " + txt.Replace("\r", "").Replace("\n", " | ").Trim());
            }
            catch (Exception e) { sb.AppendLine("FALLO  la orden con diagnostico_gpu reviento: " + e.Message); fallos++; }

            sb.AppendLine(fallos == 0 ? "PRUEBA DIAGNOSTICO GPU OK" : ("PRUEBA DIAGNOSTICO GPU FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-diagnostico-gpu.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }
    }
}
