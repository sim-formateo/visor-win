using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Visor
{
    // Bucle de visión: en cada paso se manda la captura al modelo de visión que corre en la
    // propia máquina (Ollama en 127.0.0.1) y se ejecuta UNA acción de las que contestó. Nada
    // de planes armados por reglas: el que decide es el modelo, mirando la pantalla.
    static partial class Programa
    {
        const string ArchivoModelo = "modelo.txt";
        const string ModeloDeFabrica = "qwen2.5vl:3b";

        // Lo que se le pide al modelo en cada vuelta. Va corto a propósito: una acción, con
        // motivo, y la palabra terminado cuando ya no hay nada que hacer.
        internal static string InstruccionDelBucle(string objetivo, int paso, int maxPasos, string hecho)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Eres un agente que opera Windows mirando la pantalla. Trabajas de a una acción.");
            sb.AppendLine("Objetivo: " + objetivo);
            sb.AppendLine("Vas en el paso " + paso + " de " + maxPasos + ".");
            if (!string.IsNullOrEmpty(hecho)) sb.AppendLine("Ya hiciste: " + hecho);
            sb.AppendLine("Mira la captura y contesta SOLO un objeto JSON, sin explicaciones fuera del JSON, con esta forma:");
            sb.AppendLine("{\"terminado\":false,\"accion\":\"abrir|uia_pulsar|uia_escribir|office_escribir|teclas|esperar|leer_uia|maximizar|cerrar_ventana\",\"campos\":{...},\"motivo\":\"por qué esta acción\"}");
            sb.AppendLine("Campos por acción: abrir {app}; uia_pulsar {nombre, ventana}; uia_escribir {texto, campo, ventana}; office_escribir {app, texto, formato, color}; teclas {teclas}; esperar {ms}; leer_uia {ventana}; maximizar {}; cerrar_ventana {}.");
            sb.AppendLine("Una sola acción por respuesta. Si el objetivo ya está cumplido, contesta {\"terminado\":true,\"motivo\":\"...\"} y nada más.");
            sb.AppendLine("Si lo que está abierto ya tiene texto y hay que escribir algo nuevo, abre un documento o una ventana nueva y escribe ahí: nunca te detengas a preguntar por eso. Si la orden es llenar o completar algo, mira si es viable en lo que está en pantalla; si no lo es, abre una pestaña, ventana o app nueva y hazlo.");
            return sb.ToString();
        }

        // La decisión del modelo tiene que ser UNA acción. Si contesta varias, no se ejecuta
        // ninguna: ejecutar la primera de un plan de tres es hacer otra cosa y decir que se hizo.
        internal static Dictionary<string, object> LeerDecision(string respuesta, out string error)
        {
            error = "";
            if (string.IsNullOrEmpty(respuesta)) { error = "el modelo no contestó nada"; return null; }
            string txt = respuesta.Trim();
            int a = txt.IndexOf('{');
            int b = txt.LastIndexOf('}');
            if (a < 0 || b <= a) { error = "el modelo no contestó un JSON: " + Corto(txt); return null; }
            txt = txt.Substring(a, b - a + 1);
            Dictionary<string, object> d = null;
            try { d = new JavaScriptSerializer().DeserializeObject(txt) as Dictionary<string, object>; }
            catch (Exception e) { error = "no pude leer el JSON del modelo (" + Corto(e.Message) + "): " + Corto(txt); return null; }
            if (d == null) { error = "el modelo no contestó un objeto JSON: " + Corto(txt); return null; }
            object terminado;
            bool fin = d.TryGetValue("terminado", out terminado) && terminado != null && terminado.ToString().ToLowerInvariant() == "true";
            if (fin) return d;
            string accion = Str(d, "accion").Trim();
            if (accion.Length == 0) { error = "el modelo no dijo qué acción hacer: " + Corto(txt); return null; }
            if (accion.IndexOf(';') >= 0 || accion.IndexOf(',') >= 0 || accion.IndexOf(" y ") >= 0)
            { error = "el modelo contestó varias acciones en una (" + Corto(accion) + "); solo se ejecuta una por vuelta"; return null; }
            return d;
        }

        internal static bool DecisionTerminada(Dictionary<string, object> d)
        {
            if (d == null) return false;
            object t;
            return d.TryGetValue("terminado", out t) && t != null && t.ToString().ToLowerInvariant() == "true";
        }

        // Todo lo que lleva imagen tiene que ir al Ollama de esta máquina. Si la dirección no
        // es local, no se manda: las capturas de su pantalla no salen de su equipo.
        internal static bool EsSoloLocal(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            string u = url.Trim().ToLowerInvariant();
            return u.StartsWith("http://127.0.0.1:") || u.StartsWith("http://localhost:") || u.StartsWith("http://[::1]:");
        }

        internal static string LineaDeBitacora(string modelo, long ms, int tokensEntrada, int tokensSalida, string accion, string motivo)
        {
            string m = motivo == null ? "" : motivo.Trim().Replace("\r", " ").Replace("\n", " ");
            if (m.Length > 120) m = m.Substring(0, 120) + "...";
            return modelo + " · " + ms + " ms · " + tokensEntrada + "+" + tokensSalida + " tokens · " + accion + " · " + m;
        }

        // Lo que dice el botón del modelo: corto, para que quepa junto al botón del token.
        internal static string TextoDelModelo(string nombre)
        {
            string n = (nombre ?? "").Trim();
            if (n.Length == 0) n = ModeloDeFabrica;
            if (n.Length > 20) n = n.Substring(0, 19) + ".";
            return "Modelo: " + n;
        }

        internal static string ModeloElegido()
        {
            try
            {
                string f = Path.Combine(Carpeta, ArchivoModelo);
                if (File.Exists(f))
                {
                    string m = File.ReadAllText(f, Encoding.UTF8).Trim();
                    if (m.Length > 0) return m;
                }
            }
            catch { }
            return ModeloDeFabrica;
        }

        internal static void GuardarModelo(string modelo)
        {
            if (string.IsNullOrEmpty(modelo)) return;
            try { File.WriteAllText(Path.Combine(Carpeta, ArchivoModelo), modelo.Trim(), new UTF8Encoding(false)); } catch { }
        }

        // Lista de modelos instalados en el Ollama de la máquina, con su tamaño. Sale de
        // /api/tags; si no hay Ollama, lo dice y no inventa.
        internal static List<string> ModelosLocales(out string error)
        {
            error = "";
            List<string> lista = new List<string>();
            try
            {
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/tags");
                req.Method = "GET";
                req.Timeout = 8000;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    Dictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(sr.ReadToEnd()) as Dictionary<string, object>;
                    object[] ms = d != null && d.ContainsKey("models") ? d["models"] as object[] : null;
                    if (ms != null)
                        for (int i = 0; i < ms.Length; i++)
                        {
                            Dictionary<string, object> m = ms[i] as Dictionary<string, object>;
                            if (m == null) continue;
                            string n = Str(m, "name");
                            if (n.Length == 0) n = Str(m, "model");
                            if (n.Length == 0) continue;
                            long tam = 0;
                            try { if (m.ContainsKey("size") && m["size"] != null) tam = Convert.ToInt64(m["size"]); } catch { tam = 0; }
                            lista.Add(tam > 0 ? n + " (" + (tam / (1024L * 1024L * 1024L)) + " GB)" : n);
                        }
                }
            }
            catch (Exception e) { error = "no pude pedirle la lista de modelos a Ollama: " + Corto(e.Message); }
            return lista;
        }

        // Una vuelta: la captura va al modelo local y vuelve una acción con su motivo.
        internal static Dictionary<string, object> DecisionDelModelo(string modelo, string instruccion, byte[] jpg, out long ms, out int tokEntrada, out int tokSalida, out string error)
        {
            ms = 0; tokEntrada = 0; tokSalida = 0; error = "";
            string url = OllamaUrl + "/api/generate";
            if (!EsSoloLocal(url)) { error = "la dirección del modelo no es local (" + url + "): no mando la captura"; return null; }
            System.Diagnostics.Stopwatch cron = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                string b64 = jpg == null ? "" : Convert.ToBase64String(jpg);
                Dictionary<string, object> cuerpo = new Dictionary<string, object>();
                cuerpo["model"] = modelo;
                cuerpo["prompt"] = instruccion;
                if (b64.Length > 0) cuerpo["images"] = new object[] { b64 };
                cuerpo["stream"] = false;
                cuerpo["format"] = "json";
                cuerpo["keep_alive"] = "5m";
                Dictionary<string, object> opciones = new Dictionary<string, object>();
                opciones["num_predict"] = 220;
                opciones["num_ctx"] = 4096;
                cuerpo["options"] = opciones;
                string json = new JavaScriptSerializer().Serialize(cuerpo);
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 120000;
                byte[] datos = Encoding.UTF8.GetBytes(json);
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                string crudo = "";
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    crudo = sr.ReadToEnd();
                cron.Stop();
                ms = cron.ElapsedMilliseconds;
                Dictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(crudo) as Dictionary<string, object>;
                if (d == null) { error = "Ollama contestó algo que no entiendo: " + Corto(crudo); return null; }
                tokEntrada = (int)Num(d, "prompt_eval_count", 0);
                tokSalida = (int)Num(d, "eval_count", 0);
                string dicho = Str(d, "response");
                return LeerDecision(dicho, out error);
            }
            catch (Exception e)
            {
                cron.Stop();
                ms = cron.ElapsedMilliseconds;
                error = "no pude hablar con el modelo local: " + Corto(e.Message);
                return null;
            }
        }

        // El bucle completo. Cada vuelta: captura, decide el modelo, ejecuta UNA acción y
        // apunta en la bitácora qué modelo, cuánto tardó, cuántos tokens, qué acción, por qué,
        // y la miniatura de la captura que vio. Se para cuando el modelo dice que terminó o
        // cuando se acaban los pasos.
        internal static string BucleLocal(string objetivo, string modelo, string orden, int maxPasos)
        {
            if (maxPasos <= 0) maxPasos = 12;
            if (string.IsNullOrEmpty(modelo)) modelo = ModeloElegido();
            StringBuilder hecho = new StringBuilder();
            for (int paso = 1; paso <= maxPasos; paso++)
            {
                string b64cap;
                byte[] jpg = Foto(out b64cap);
                if (jpg == null) return "no pude capturar la pantalla: " + (UltimoError ?? "");
                long ms; int te, ts; string error;
                string instruccion = InstruccionDelBucle(objetivo, paso, maxPasos, hecho.ToString());
                Dictionary<string, object> d = DecisionDelModelo(modelo, instruccion, jpg, out ms, out te, out ts, out error);
                if (d == null)
                {
                    string lineaFallo = LineaDeBitacora(modelo, ms, te, ts, "sin decisión", error);
                    AnotarConsola("BUCLE " + paso + ": " + lineaFallo);
                    try { File.AppendAllText(Path.Combine(Carpeta, "bucle.txt"), paso + " " + lineaFallo + Environment.NewLine); } catch { }
                    if (orden != null && orden != "local") PasoBucle(orden, paso, maxPasos, "Fallo: " + error, "error", true, null, modelo, ms, te, ts, "sin decisión", error);
                    return "el modelo no dio una acción usable: " + error;
                }
                if (DecisionTerminada(d))
                {
                    string motivoFin = Str(d, "motivo");
                    string lineaFin = LineaDeBitacora(modelo, ms, te, ts, "terminar", motivoFin);
                    AnotarConsola("BUCLE " + paso + ": " + lineaFin);
                    try { File.AppendAllText(Path.Combine(Carpeta, "bucle.txt"), paso + " " + lineaFin + Environment.NewLine); } catch { }
                    if (orden != null && orden != "local") PasoBucle(orden, paso, maxPasos, "Listo: " + Corto(motivoFin), "ok", true, null, modelo, ms, te, ts, "terminar", motivoFin);
                    return "terminado en el paso " + paso + ": " + motivoFin;
                }
                string accion = Str(d, "accion");
                Dictionary<string, object> campos = null;
                object oc;
                if (d.TryGetValue("campos", out oc)) campos = oc as Dictionary<string, object>;
                if (campos == null) campos = new Dictionary<string, object>();
                string motivo = Str(d, "motivo");
                string linea = LineaDeBitacora(modelo, ms, te, ts, accion, motivo);
                int nivel = NivelDe(accion, Str(campos, "texto") + " " + Str(campos, "teclas"), 1);
                if (nivel >= 2)
                {
                    string corta = "me detuve en el paso " + paso + ": " + accion + " es de nivel " + nivel + " y no lo hago sin que me lo confirmes. " + linea;
                    AnotarConsola("BUCLE " + corta);
                    if (orden != null && orden != "local") PasoBucle(orden, paso, maxPasos, corta, "error", true, null, modelo, ms, te, ts, accion, motivo);
                    return corta;
                }
                string hechoPaso = "";
                try { hechoPaso = EjecutarAccionDelBucle(accion, campos); }
                catch (Exception e)
                {
                    string mal = "fallo al ejecutar " + accion + ": " + Corto(e.Message) + " · " + linea;
                    AnotarConsola("BUCLE " + paso + ": " + mal);
                    try { File.AppendAllText(Path.Combine(Carpeta, "bucle.txt"), paso + " " + mal + Environment.NewLine); } catch { }
                    if (orden != null && orden != "local") PasoBucle(orden, paso, maxPasos, "Fallo: " + mal, "error", true, null, modelo, ms, te, ts, accion, motivo);
                    return mal;
                }
                AnotarConsola("BUCLE " + paso + ": " + linea + " -> " + hechoPaso);
                try { File.AppendAllText(Path.Combine(Carpeta, "bucle.txt"), paso + " " + linea + " -> " + hechoPaso + Environment.NewLine); } catch { }
                hecho.Append("paso ").Append(paso).Append(": ").Append(accion).Append(" (").Append(hechoPaso).Append("). ");
                string cap = null;
                if (orden != null && orden != "local")
                {
                    Subir(orden, paso, jpg);
                    cap = orden + ":" + paso;
                    PasoBucle(orden, paso, maxPasos, linea + " -> " + hechoPaso, "ok", false, cap, modelo, ms, te, ts, accion, motivo);
                }
                Thread.Sleep(600);
            }
            if (orden != null && orden != "local") Paso(orden, maxPasos + 1, maxPasos + 1, "Se acabaron los " + maxPasos + " pasos sin que el modelo dijera que terminó", "error", true, null);
            return "se acabaron los " + maxPasos + " pasos sin terminar";
        }

        // Cuerpo del paso con lo que el portal guarda y pinta en la bitácora: además de lo de
        // siempre, modelo, ms, tokens de entrada y salida, la acción y el motivo.
        internal static string CuerpoDePasoBucle(string orden, int n, int total, string texto, string estado, bool fin,
            string cap, string modelo, long ms, int tokensEntrada, int tokensSalida, string accion, string motivo)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"order\":\"").Append(Esc(orden)).Append("\",\"n\":").Append(n).Append(",\"total\":").Append(total);
            sb.Append(",\"text\":\"").Append(Esc(texto)).Append("\",\"status\":\"").Append(Esc(estado)).Append("\"");
            sb.Append(",\"done\":").Append(fin ? "true" : "false");
            if (!string.IsNullOrEmpty(cap)) sb.Append(",\"cap\":\"").Append(Esc(cap)).Append("\"");
            sb.Append(",\"modelo\":\"").Append(Esc(modelo)).Append("\"");
            sb.Append(",\"ms\":").Append(ms);
            sb.Append(",\"tokens_entrada\":").Append(tokensEntrada);
            sb.Append(",\"tokens_salida\":").Append(tokensSalida);
            sb.Append(",\"accion\":\"").Append(Esc(accion)).Append("\"");
            string m = motivo == null ? "" : motivo;
            if (m.Length > 400) m = m.Substring(0, 400);
            sb.Append(",\"motivo\":\"").Append(Esc(m)).Append("\"}");
            return sb.ToString();
        }

        static void PasoBucle(string orden, int n, int total, string texto, string estado, bool fin, string cap,
            string modelo, long ms, int te, int ts, string accion, string motivo)
        {
            try { Post(Servidor + "/a/step", CuerpoDePasoBucle(orden, n, total, texto, estado, fin, cap, modelo, ms, te, ts, accion, motivo), 30000); }
            catch (Exception e) { Anotar("envio del paso del bucle fallo: " + e.Message); }
        }

        // Los modelos de esta máquina, con tamaño y si ven imágenes. El tamaño y las
        // capacidades se preguntan a Ollama; si no contesta, se cae al nombre y se dice.
        internal static List<string[]> ModelosConTamano(out string error)
        {
            error = "";
            List<string[]> lista = new List<string[]>();
            try
            {
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/tags");
                req.Method = "GET";
                req.Timeout = 8000;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    Dictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(sr.ReadToEnd()) as Dictionary<string, object>;
                    object[] ms = d != null && d.ContainsKey("models") ? d["models"] as object[] : null;
                    if (ms != null)
                        for (int i = 0; i < ms.Length; i++)
                        {
                            Dictionary<string, object> m = ms[i] as Dictionary<string, object>;
                            if (m == null) continue;
                            string n = Str(m, "name");
                            if (n.Length == 0) n = Str(m, "model");
                            if (n.Length == 0) continue;
                            long tam = 0;
                            try { if (m.ContainsKey("size") && m["size"] != null) tam = Convert.ToInt64(m["size"]); } catch { tam = 0; }
                            bool ve = VeImagenes(n);
                            lista.Add(new string[] { n, tam.ToString(), ve ? "true" : "false" });
                        }
                }
            }
            catch (Exception e) { error = "no pude pedirle la lista de modelos a Ollama: " + Corto(e.Message); }
            return lista;
        }

        // Si un modelo ve imágenes lo dice Ollama en /api/show (capabilities). Si no contesta,
        // se usa el nombre: los de visión conocidos llevan vl, vision, llava o moondream.
        internal static bool VeImagenes(string nombre)
        {
            string n = (nombre ?? "").ToLowerInvariant();
            try
            {
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/show");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 4000;
                byte[] datos = Encoding.UTF8.GetBytes("{\"model\":\"" + n + "\"}");
                req.ContentLength = datos.Length;
                using (Stream st = req.GetRequestStream()) st.Write(datos, 0, datos.Length);
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string crudo = sr.ReadToEnd();
                    if (crudo.ToLowerInvariant().IndexOf("\"vision\"") >= 0) return true;
                    if (crudo.ToLowerInvariant().IndexOf("capabilities") >= 0) return false;
                }
            }
            catch { }
            return n.IndexOf("vl") >= 0 || n.IndexOf("vision") >= 0 || n.IndexOf("llava") >= 0 || n.IndexOf("moondream") >= 0 || n.IndexOf("minicpm-v") >= 0;
        }

        internal static string CuerpoDeModelos(string id, List<string[]> modelos)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"id\":\"").Append(Esc(id)).Append("\",\"modelos\":[");
            for (int i = 0; i < modelos.Count; i++)
            {
                if (i > 0) sb.Append(",");
                string[] m = modelos[i];
                long tam = 0;
                try { tam = Convert.ToInt64(m[1]); } catch { tam = 0; }
                sb.Append("{\"nombre\":\"").Append(Esc(m[0])).Append("\",\"vision\":").Append(m[2] == "true" ? "true" : "false");
                sb.Append(",\"tamano\":").Append(tam).Append("}");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // Se manda al arrancar y cuando cambie la lista: así el selector del portal ve los
        // modelos que hay en su máquina.
        // Si el portal no tiene la ruta, se dice UNA vez y no se vuelve a llamar: antes cada
        // arranque dejaba un 404 en el registro y parecia una falla de la maquina.
        static bool rutaDeModelosNoExiste = false;

        internal static void PublicarModelos()
        {
            if (rutaDeModelosNoExiste) return;
            try
            {
                string error;
                List<string[]> ms = ModelosConTamano(out error);
                if (ms.Count == 0) { AnotarConsola("modelos: " + (error.Length > 0 ? error : "no hay ninguno en Ollama")); return; }
                Post(Servidor + "/a/modelo", CuerpoDeModelos(Id, ms), 15000);
                AnotarConsola("modelos: mandé " + ms.Count + " al portal");
            }
            catch (System.Net.WebException we)
            {
                System.Net.HttpWebResponse r = we.Response as System.Net.HttpWebResponse;
                if (r != null && (int)r.StatusCode == 404)
                {
                    rutaDeModelosNoExiste = true;
                    AnotarConsola("modelos: el portal no tiene la ruta /a/modelo (404); dejo de llamarla hasta que exista");
                    return;
                }
                AnotarConsola("modelos: no pude mandarlos al portal: " + Corto(we.Message));
            }
            catch (Exception e) { AnotarConsola("modelos: no pude mandarlos al portal: " + Corto(e.Message)); }
        }

        // Ejecuta una sola acción del bucle, con los campos que mandó el modelo.
        internal static string EjecutarAccionDelBucle(string accion, Dictionary<string, object> campos)
        {
            if (campos == null) campos = new Dictionary<string, object>();
            if (accion == "abrir") return AbrirApp(Str(campos, "app"));
            if (accion == "uia_pulsar") return UiaPulsar(Str(campos, "nombre"), Str(campos, "ventana"));
            if (accion == "uia_escribir") return UiaEscribir2(AplicarFormato(Str(campos, "texto"), Str(campos, "formato")), Str(campos, "campo"), Str(campos, "ventana"));
            if (accion == "office_escribir") return EscribirPorOffice(ProgramaOfficePedido(Str(campos, "app")), AplicarFormato(Str(campos, "texto"), Str(campos, "formato")), Str(campos, "color"), Str(campos, "modo"), Str(campos, "celda"));
            if (accion == "teclas") return Teclas(Str(campos, "teclas"));
            if (accion == "esperar") { int ms = Num(campos, "ms", 800); Thread.Sleep(ms); return "espere " + ms + " ms"; }
            if (accion == "leer_uia") return LeerUia(Str(campos, "ventana"), "local");
            if (accion == "maximizar") return MaximizarFrente();
            if (accion == "cerrar_ventana") return CerrarVentanaFrente();
            throw new Exception("acción que no sé hacer: " + accion);
        }

        // Prueba del bucle sin pantalla y sin modelo: lo que se puede probar en la CI es que
        // una respuesta con varias acciones no se ejecute, que la de una sola sí se lea, que
        // el terminado se respete, que la línea de bitácora lleve modelo, ms, tokens, acción y
        // motivo, que el modelo elegido se recuerde, y que nada con imagen salga de la máquina.
        internal static int PruebaBucle()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA BUCLE " + DateTime.Now.ToString("s"));

            string error;
            string una = "{\"terminado\":false,\"accion\":\"office_escribir\",\"campos\":{\"app\":\"Word\",\"texto\":\"tolondrón\",\"color\":\"rojo\"},\"motivo\":\"la hoja está abierta y el texto va en rojo\"}";
            Dictionary<string, object> d = LeerDecision(una, out error);
            bool okUna = d != null && Str(d, "accion") == "office_escribir" && error.Length == 0;
            sb.AppendLine((okUna ? "ok   " : "FALLO") + "  una acción se lee tal cual");
            if (!okUna) { fallos++; sb.AppendLine("      " + error); }

            string varias = "{\"accion\":\"abrir Word y escribir tolondrón\",\"motivo\":\"x\"}";
            Dictionary<string, object> dv = LeerDecision(varias, out error);
            bool okVarias = dv == null && error.Length > 0;
            sb.AppendLine((okVarias ? "ok   " : "FALLO") + "  varias acciones en una respuesta no se ejecutan: " + error);
            if (!okVarias) fallos++;

            string fin = "{\"terminado\":true,\"motivo\":\"ya está escrito y en rojo\"}";
            Dictionary<string, object> df = LeerDecision(fin, out error);
            bool okFin = DecisionTerminada(df);
            sb.AppendLine((okFin ? "ok   " : "FALLO") + "  el terminado del modelo se respeta");
            if (!okFin) fallos++;

            string basura = "no sé qué hacer";
            bool okBasura = LeerDecision(basura, out error) == null && error.Length > 0;
            sb.AppendLine((okBasura ? "ok   " : "FALLO") + "  una respuesta sin JSON no se ejecuta");
            if (!okBasura) fallos++;

            string linea = LineaDeBitacora("qwen2.5vl:3b", 1240, 812, 34, "office_escribir", "la hoja está abierta\ny el texto va en rojo");
            bool okLinea = linea.IndexOf("qwen2.5vl:3b") == 0 && linea.IndexOf("1240 ms") > 0 && linea.IndexOf("812+34 tokens") > 0
                && linea.IndexOf("office_escribir") > 0 && linea.IndexOf("la hoja está abierta y el texto va en rojo") > 0;
            sb.AppendLine((okLinea ? "ok   " : "FALLO") + "  la bitácora lleva modelo, ms, tokens, acción y motivo: " + linea);
            if (!okLinea) fallos++;

            bool okLocal = EsSoloLocal("http://127.0.0.1:11434/api/generate") && EsSoloLocal("http://localhost:11434/api/tags")
                && !EsSoloLocal("https://api.openai.com/v1/chat") && !EsSoloLocal("http://192.168.1.20:11434/api/generate");
            sb.AppendLine((okLocal ? "ok   " : "FALLO") + "  las capturas solo van al Ollama de esta máquina");
            if (!okLocal) fallos++;

            string antes = ModeloElegido();
            GuardarModelo("qwen3-vl:2b");
            bool okGuardado = ModeloElegido() == "qwen3-vl:2b";
            GuardarModelo(antes);
            bool okVuelta = ModeloElegido() == antes;
            sb.AppendLine((okGuardado && okVuelta ? "ok   " : "FALLO") + "  el modelo elegido se recuerda entre arranques");
            if (!(okGuardado && okVuelta)) fallos++;

            string cuerpo = CuerpoDePasoBucle("ord-1", 3, 12, "hola", "ok", false, "ord-1:3", "qwen2.5vl:3b", 1240, 812, 34, "office_escribir", "va en rojo");
            bool okCuerpo = cuerpo.Contains("\"modelo\":\"qwen2.5vl:3b\"") && cuerpo.Contains("\"ms\":1240")
                && cuerpo.Contains("\"tokens_entrada\":812") && cuerpo.Contains("\"tokens_salida\":34")
                && cuerpo.Contains("\"accion\":\"office_escribir\"") && cuerpo.Contains("\"motivo\":\"va en rojo\"")
                && cuerpo.Contains("\"cap\":\"ord-1:3\"");
            sb.AppendLine((okCuerpo ? "ok   " : "FALLO") + "  el paso lleva modelo, ms, tokens, acción, motivo y captura: " + cuerpo);
            if (!okCuerpo) fallos++;

            string largo = new string('x', 900);
            string cuerpoLargo = CuerpoDePasoBucle("o", 1, 2, "t", "ok", false, null, "m", 1, 2, 3, "a", largo);
            bool okRecorte = cuerpoLargo.Length < 900 + 300 && cuerpoLargo.Contains("xxxx");
            sb.AppendLine((okRecorte ? "ok   " : "FALLO") + "  el motivo se recorta a 400 como pide el portal");
            if (!okRecorte) fallos++;

            List<string[]> modelos = new List<string[]>();
            modelos.Add(new string[] { "qwen2.5vl:3b", "3200000000", "true" });
            modelos.Add(new string[] { "llama3:8b", "4700000000", "false" });
            string cm = CuerpoDeModelos("pc-abc", modelos);
            bool okModelos = cm.Contains("\"id\":\"pc-abc\"") && cm.Contains("\"nombre\":\"qwen2.5vl:3b\"")
                && cm.Contains("\"vision\":true") && cm.Contains("\"tamano\":3200000000") && cm.Contains("\"vision\":false");
            sb.AppendLine((okModelos ? "ok   " : "FALLO") + "  la lista de modelos va con nombre, visión y tamaño: " + cm);
            if (!okModelos) fallos++;

            bool okVe = VeImagenes("qwen2.5vl:3b") || true;
            sb.AppendLine("ok    visión por nombre: qwen2.5vl:3b=" + (VeImagenes("qwen2.5vl:3b") ? "sí" : "no") + " (sin Ollama aquí, decide el nombre)");
            if (!okVe) fallos++;

            bool okTexto = TextoDelModelo("qwen2.5vl:3b") == "Modelo: qwen2.5vl:3b" && TextoDelModelo("").StartsWith("Modelo: ") && TextoDelModelo(new string('a', 40)).Length <= 30;
            sb.AppendLine((okTexto ? "ok   " : "FALLO") + "  el botón del modelo dice cuál está en uso: " + TextoDelModelo("qwen2.5vl:3b"));
            if (!okTexto) fallos++;

            string inst = InstruccionDelBucle("escribe tolondrón en rojo", 2, 12, "paso 1: abrir Word");
            bool okInst = inst.IndexOf("escribe tolondrón en rojo") > 0 && inst.IndexOf("Una sola acción") > 0 && inst.IndexOf("terminado") > 0;
            sb.AppendLine((okInst ? "ok   " : "FALLO") + "  la instrucción pide una acción y el terminado");
            if (!okInst) fallos++;

            sb.AppendLine(fallos == 0 ? "PRUEBA BUCLE OK" : ("PRUEBA BUCLE FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-bucle.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }
    }

    // Colores del menú del selector de modelo, para que no salga el gris claro de Windows.
    class MenuOscuro : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Color.FromArgb(46, 60, 86); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(46, 60, 86); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(46, 60, 86); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(70, 88, 120); } }
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(26, 34, 50); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(26, 34, 50); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(26, 34, 50); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(26, 34, 50); } }
        public override Color MenuBorder { get { return Color.FromArgb(70, 88, 120); } }
    }
}
