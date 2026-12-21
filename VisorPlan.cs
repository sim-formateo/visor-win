using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Automation;

// Visor - el planificador.
//
// La idea, en palabras del usuario: "No estemos programando cada acción que será inviable".
// El modelo local decide qué pasos hacen falta; el código impone lo que no se negocia.
//
// Reparto de responsabilidades, y no se mezcla:
//   - El modelo elige entre los verbos que YA existen. No inventa verbos ni campos.
//   - El código valida: verbo de la lista cerrada, campos obligatorios, y que el plan traiga
//     al menos un paso que compruebe algo. Si no, no se ejecuta.
//   - El texto que hay que escribir sale del modelo. Las órdenes de formato (mayúsculas,
//     minúsculas) se aplican como acciones sobre ese texto, no se escriben literales: él lo
//     corrigió así, "mayúsculas y minúsculas son acciones, no cosas que tiene que escribir".
//   - Si el modelo no contesta, tarda o devuelve algo inválido, se cae al planificador de
//     reglas de siempre y la línea lo dice. Nunca un plan a medias.
namespace Visor
{
    static partial class Programa
    {
        // Para poder probar el planificador sin modelo: la prueba inyecta una respuesta falsa.
        internal delegate string LlamarModelo(string prompt);

        // Lo que costo el ultimo plan: tokens generados y milisegundos. Va a la bitacora.
        internal static int ultimosTokensPlan = 0;
        internal static int ultimosTokensPrompt = 0;
        internal static int ultimoMsPlan = 0;

        // La lista cerrada, con los campos que usa cada verbo. Es la misma que ejecuta el
        // agente: si algo no esta aqui, el ejecutor tampoco lo sabe hacer.
        internal static string ListaDeVerbos()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("- abrir: app (nombre del programa)");
            sb.AppendLine("- receta: id, texto");
            sb.AppendLine("- uia_pulsar: nombre, ventana");
            sb.AppendLine("- uia_escribir: texto, campo, ventana, formato (mayusculas|minusculas|primera_mayuscula, opcional)");
            sb.AppendLine("- teclas: teclas (por ejemplo ctrl+s)");
            sb.AppendLine("- arrastrar_en: elemento, x1, y1, x2, y2, ventana, modo (opcional)");
            sb.AppendLine("- leer_uia: ventana");
            sb.AppendLine("- leer_ocr: ventana");
            sb.AppendLine("- cerrar_app: app");
            sb.AppendLine("- cerrar_ventana: (sin campos)");
            sb.AppendLine("- minimizar_app: app");
            sb.AppendLine("- minimizar_todo: (sin campos)");
            sb.AppendLine("- maximizar: (sin campos)");
            sb.AppendLine("- office_escribir: app, texto, formato (opcional), color (opcional: rojo, azul, verde, negro)");
            sb.AppendLine("- estado_ollama: (sin campos)");
            sb.AppendLine("- traer_modelo: modelo");
            sb.AppendLine("- medir_modelo: modelo");
            sb.AppendLine("- diagnostico_gpu: (sin campos)");
            sb.AppendLine("- instalar: app");
            sb.AppendLine("- esperar: ms");
            return sb.ToString();
        }

        internal static bool VerboPermitido(string tipo)
        {
            string[] verbos = new string[] { "abrir", "receta", "uia_pulsar", "uia_escribir", "teclas", "arrastrar_en",
                "leer_uia", "leer_ocr", "cerrar_app", "cerrar_ventana", "minimizar_app", "minimizar_todo", "maximizar",
                "office_escribir", "estado_ollama", "traer_modelo", "medir_modelo", "diagnostico_gpu", "instalar", "esperar" };
            for (int i = 0; i < verbos.Length; i++) if (verbos[i] == tipo) return true;
            return false;
        }

        // Un paso que comprueba el resultado por si mismo.
        internal static bool PasoQueComprueba(string tipo)
        {
            string[] si = new string[] { "leer_uia", "leer_ocr", "cerrar_app", "cerrar_ventana", "minimizar_todo",
                "minimizar_app", "maximizar", "office_escribir", "uia_escribir", "traer_modelo", "medir_modelo",
                "diagnostico_gpu", "estado_ollama" };
            for (int i = 0; i < si.Length; i++) if (si[i] == tipo) return true;
            return false;
        }

        // Las ordenes de formato se aplican al texto; no se escriben.
        internal static string AplicarFormato(string texto, string formato)
        {
            if (texto == null) return "";
            string f = (formato ?? "").Trim().ToLowerInvariant();
            if (f == "mayusculas" || f == "mayúsculas") return texto.ToUpperInvariant();
            if (f == "minusculas" || f == "minúsculas") return texto.ToLowerInvariant();
            if (f == "primera_mayuscula" || f == "primera mayúscula")
                return texto.Length == 0 ? texto : (texto.Substring(0, 1).ToUpperInvariant() + texto.Substring(1));
            return texto;
        }

        // Si el modelo escribio la orden de formato dentro del texto, el plan no sirve.
        internal static string FormatoEscritoComoTexto(string texto)
        {
            if (texto == null) return "";
            string t = texto.ToLowerInvariant();
            string[] marcas = new string[] { "en mayúsculas", "en mayusculas", "en minúsculas", "en minusculas",
                "todo mayúsculas", "todo mayusculas", "con negritas", "en negritas", "en negrita" };
            for (int i = 0; i < marcas.Length; i++) if (t.Contains(marcas[i])) return marcas[i];
            return "";
        }

        // Del texto del modelo se saca el JSON: lo que venga antes o despues se ignora.
        internal static string ExtraerJson(string texto)
        {
            if (texto == null) return "";
            int a = texto.IndexOf('{');
            int b = texto.LastIndexOf('}');
            if (a < 0 || b <= a) return "";
            return texto.Substring(a, b - a + 1);
        }

        // La validacion que impone el codigo. Devuelve "" si el plan se puede ejecutar.
        internal static string RevisarPlan(Dictionary<string, object> plan)
        {
            if (plan == null) return "el modelo no devolvió un plan";
            object o;
            if (!plan.TryGetValue("pasos", out o) || !(o is System.Collections.IEnumerable) || o is string)
                return "el plan no trae la lista de pasos";
            object[] pasos = o as object[];
            if (pasos == null)
            {
                List<object> lista = new List<object>();
                foreach (object x in (System.Collections.IEnumerable)o) lista.Add(x);
                pasos = lista.ToArray();
            }
            if (pasos.Length == 0) return "el plan viene vacío";
            if (pasos.Length > 8) return "plan demasiado largo para la orden: " + pasos.Length + " pasos; el tope es 8";
            bool comprueba = false;
            for (int i = 0; i < pasos.Length; i++)
            {
                Dictionary<string, object> p = pasos[i] as Dictionary<string, object>;
                if (p == null) return "el paso " + (i + 1) + " no es un objeto";
                string tipo = Str(p, "tipo");
                if (tipo.Length == 0) return "el paso " + (i + 1) + " no dice qué verbo es";
                if (!VerboPermitido(tipo)) return "el paso " + (i + 1) + " usa un verbo que no existe en el agente: \"" + tipo + "\"";
                if (PasoQueComprueba(tipo)) comprueba = true;
                string falta = CampoQueFalta(tipo, p);
                if (falta.Length > 0) return "al paso " + (i + 1) + " (" + tipo + ") le falta el campo " + falta;
                string malo = FormatoEscritoComoTexto(Str(p, "texto"));
                if (malo.Length > 0)
                    return "el paso " + (i + 1) + " escribió \"" + malo + "\" dentro del texto: eso es una acción de formato, va en el campo formato";
            }
            if (!comprueba) return "ningún paso comprueba el resultado; así la orden no puede darse por buena";
            return "";
        }

        internal static string CampoQueFalta(string tipo, Dictionary<string, object> p)
        {
            if (tipo == "abrir" || tipo == "cerrar_app" || tipo == "minimizar_app" || tipo == "instalar") return Str(p, "app").Length == 0 ? "app" : "";
            if (tipo == "teclas") return Str(p, "teclas").Length == 0 ? "teclas" : "";
            if (tipo == "uia_escribir" || tipo == "office_escribir") return Str(p, "texto").Length == 0 ? "texto" : "";
            if (tipo == "uia_pulsar") return Str(p, "nombre").Length == 0 ? "nombre" : "";
            if (tipo == "receta") return Str(p, "id").Length == 0 ? "id" : "";
            if (tipo == "traer_modelo" || tipo == "medir_modelo") return Str(p, "modelo").Length == 0 ? "modelo" : "";
            if (tipo == "esperar") return Num(p, "ms", 0) <= 0 ? "ms" : "";
            return "";
        }

        internal static string PromptDePlan(string orden, string pantalla)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Eres el planificador de Visor, un agente que opera Windows. Recibes una orden en español y devuelves SOLO un JSON.");
            sb.AppendLine("Formato exacto: {\"pasos\":[{\"tipo\":\"...\",...}],\"porque\":\"una frase\"}");
            sb.AppendLine("Usa únicamente estos verbos, con estos campos:");
            sb.Append(ListaDeVerbos());
            sb.AppendLine("Reglas del plan, en orden de importancia:");
            sb.AppendLine("1. El mínimo de pasos posible. Si la orden se resuelve en dos pasos, son dos. Si en tres, son tres.");
            sb.AppendLine("2. Un verbo por paso. Nunca dos acciones en el mismo paso.");
            sb.AppendLine("3. No repitas el mismo paso. Si abres Word una vez, no lo abras otra vez.");
            sb.AppendLine("4. No enumeres teclas una por una: si hay que teclear, usa el verbo que escribe el texto completo.");
            sb.AppendLine("5. Al menos un paso tiene que comprobar el resultado: leer la ventana o el OCR, cerrar, escribir por automatización, o medir.");
            sb.AppendLine("6. El texto que hay que escribir va en el campo texto, tal cual debe quedar. Si la orden pide mayúsculas o minúsculas, usa el campo formato y no escribas esas palabras dentro del texto.");
            sb.AppendLine("7. No inventes verbos ni campos. Si la orden no se puede cumplir con estos verbos, devuelve {\"pasos\":[],\"porque\":\"motivo\"}.");
            sb.AppendLine("8. Nada de planes largos: ocho pasos es el máximo, y una orden normal no pasa de tres.");
            sb.AppendLine("9b. Si la orden dice una celda (E4, B15), va en el campo celda del paso que escribe, tal cual, en mayúsculas. Y si dice que use el programa que ya está abierto, se pone modo=abierto; si no lo dice, no.");
            sb.AppendLine("9. La ventana que está al frente NO es la orden: es solo el sitio donde está el foco. Si la orden no pide tocar esa ventana ni escribir en ella, no la uses. Ejemplo: con Word al frente, la orden \"pon música\" NO se convierte en una acción sobre Word; si no hay verbo para lo que pide la orden, devuelve {\"pasos\":[],\"porque\":\"motivo\"}.");
            sb.AppendLine();
            sb.AppendLine("Ejemplo 1. Orden: \"Abre Word y escribe hola mundo en mayúsculas\"");
            sb.AppendLine("{\"pasos\":[{\"tipo\":\"abrir\",\"app\":\"Word\"},{\"tipo\":\"office_escribir\",\"app\":\"Word\",\"texto\":\"hola mundo\",\"formato\":\"mayusculas\"},{\"tipo\":\"leer_uia\",\"ventana\":\"Word\"}],\"porque\":\"abro Word, escribo el texto en mayúsculas y compruebo la ventana\"}");
            sb.AppendLine("Ejemplo 2. Orden: \"Cierra Word\"");
            sb.AppendLine("{\"pasos\":[{\"tipo\":\"cerrar_app\",\"app\":\"Word\"}],\"porque\":\"cerrar ya comprueba que la ventana desaparezca\"}");
            sb.AppendLine("Ejemplo 3. Orden: \"Abre el Bloc de notas y escribe la lista de la compra\"");
            sb.AppendLine("{\"pasos\":[{\"tipo\":\"abrir\",\"app\":\"Notepad\"},{\"tipo\":\"uia_escribir\",\"texto\":\"lista de la compra\"},{\"tipo\":\"leer_uia\",\"ventana\":\"Notepad\"}],\"porque\":\"abro, escribo y compruebo\"}");
            sb.AppendLine();
            if (!string.IsNullOrEmpty(pantalla)) sb.AppendLine("Contexto, solo para saber dónde está el foco (no es parte de la orden): " + pantalla);
            sb.AppendLine("Orden del usuario: " + orden);
            sb.AppendLine("Responde solo con el JSON.");
            return sb.ToString();
        }

        // El planificador de verdad: pide el plan al modelo y lo valida. Devuelve null si no
        // se puede usar, y deja el motivo en como. Quien llama decide caer a reglas.
        internal static object[] PlanificarConModelo(string orden, string pantalla, LlamarModelo llamar, out string como)
        {
            como = "";
            if (string.IsNullOrEmpty(orden)) { como = "no hay orden que planear"; return null; }
            string prompt = PromptDePlan(orden, pantalla);
            string respuesta = "";
            try { respuesta = llamar(prompt); }
            catch (Exception e) { como = "el modelo no contestó (" + Corto(e.Message) + "); se planea con reglas"; return null; }
            if (respuesta == null || respuesta.Trim().Length == 0) { como = "el modelo contestó vacío; se planea con reglas"; return null; }
            // Se guarda siempre lo que propuso el modelo, tal cual, para poder corregir el
            // prompt con datos y no a ciegas. Recortado para no llenar la bitacora.
            string crudo = respuesta.Length > 2000 ? respuesta.Substring(0, 2000) + " …(recortado)" : respuesta;
            AnotarConsola("plan del modelo: " + crudo);

            string json = ExtraerJson(respuesta);
            if (json.Length == 0) { como = "el modelo no devolvió JSON; se planea con reglas"; return null; }
            Dictionary<string, object> plan = null;
            try { plan = Json(json); } catch { }
            if (plan == null) { como = "el JSON del modelo no se pudo leer; se planea con reglas"; return null; }

            string motivo = RevisarPlan(plan);
            if (motivo.Length > 0) { como = motivo + "; se planea con reglas"; return null; }

            object o;
            plan.TryGetValue("pasos", out o);
            object[] pasos = o as object[];
            if (pasos == null)
            {
                List<object> lista = new List<object>();
                foreach (object x in (System.Collections.IEnumerable)o) lista.Add(x);
                pasos = lista.ToArray();
            }
            como = "plan del modelo con " + pasos.Length + " pasos" + (Str(plan, "porque").Length > 0 ? ": " + Str(plan, "porque") : "");
            return pasos;
        }

        // La llamada de verdad al modelo local. keep_alive largo para que quede caliente.
        internal static string LlamarModeloLocal(string prompt)
        {
            string cuerpo = "{\"model\":\"" + ModeloOllama + "\",\"prompt\":" + JsonTexto(prompt) + ",\"stream\":false,\"keep_alive\":\"30m\",\"options\":{\"temperature\":0,\"num_predict\":700,\"num_ctx\":4096}}";
            byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
            System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(OllamaUrl + "/api/generate");
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Timeout = 60000;
            req.ReadWriteTimeout = 60000;
            req.ContentLength = datos.Length;
            using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
            System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
            using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
            {
                Dictionary<string, object> d = Json(sr.ReadToEnd());
                reloj.Stop();
                if (d != null)
                {
                    ultimosTokensPlan = (int)Num64(d, "eval_count");
                    ultimosTokensPrompt = (int)Num64(d, "prompt_eval_count");
                    ultimoMsPlan = (int)reloj.ElapsedMilliseconds;
                    AnotarConsola("plan del modelo: " + ultimosTokensPlan + " tokens generados (" + ultimosTokensPrompt + " de entrada) en " + ultimoMsPlan + " ms");
                }
                return d == null ? "" : Str(d, "response");
            }
        }

        static string JsonTexto(string s)
        {
            if (s == null) return "\"\"";
            StringBuilder sb = new StringBuilder("\"");
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < ' ') sb.Append(' ');
                else sb.Append(c);
            }
            sb.Append("\"");
            return sb.ToString();
        }


        // ---------- la cadena: OpenRouter, Ollama, reglas ----------
        // El orden lo decidió el usuario: OpenRouter primero, Ollama local si aquel falla,
        // y las reglas como último recurso. Las tres etapas pasan por las mismas
        // validaciones: verbos de la lista cerrada, verificación obligatoria, formato como
        // acción y tope de 8 pasos. Ninguna etapa se salta el filtro.

        // La etapa de OpenRouter NO la llama el agente: la llave vive en el portal y nunca
        // toca la máquina del usuario. El agente le pide el plan al portal y el portal habla
        // con OpenRouter. Si el portal falla, tarda o no tiene llave, se cae a Ollama local.

        internal const string RutaPlanPortal = "/a/plan";

        // La lista cerrada, tipada como la pide el portal: arreglo de {tipo, campos}.
        internal static string VerbosJson()
        {
            string[][] tabla = new string[][] {
                new string[] { "abrir", "app" },
                new string[] { "receta", "id", "texto" },
                new string[] { "uia_pulsar", "nombre", "ventana" },
                new string[] { "uia_escribir", "texto", "campo", "ventana", "formato" },
                new string[] { "teclas", "teclas" },
                new string[] { "arrastrar_en", "elemento", "x1", "y1", "x2", "y2", "ventana", "modo" },
                new string[] { "leer_uia", "ventana" },
                new string[] { "leer_ocr", "ventana" },
                new string[] { "cerrar_app", "app" },
                new string[] { "cerrar_ventana" },
                new string[] { "minimizar_app", "app" },
                new string[] { "minimizar_todo" },
                new string[] { "maximizar" },
                new string[] { "office_escribir", "app", "texto", "formato", "color" },
                new string[] { "estado_ollama" },
                new string[] { "traer_modelo", "modelo" },
                new string[] { "medir_modelo", "modelo" },
                new string[] { "diagnostico_gpu" },
                new string[] { "instalar", "app" },
                new string[] { "esperar", "ms" }
            };
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < tabla.Length; i++)
            {
                if (i > 0) sb.Append(",");
                sb.Append("{\"tipo\":" + JsonTexto(tabla[i][0]) + ",\"campos\":[");
                for (int k = 1; k < tabla[i].Length; k++)
                {
                    if (k > 1) sb.Append(",");
                    sb.Append(JsonTexto(tabla[i][k]));
                }
                sb.Append("]}");
            }
            sb.Append("]");
            return sb.ToString();
        }

        // La pantalla como objeto: ventana al frente, su texto y sus controles.
        internal static string PantallaJson()
        {
            string ventana = "", elementos = "";
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    AutomationElement w = AutomationElement.FromHandle(fg);
                    if (w != null)
                    {
                        ventana = w.Current.Name;
                        try { elementos = BotonesVisibles(w); } catch { }
                    }
                }
            }
            catch { }
            return "{\"ventana\":" + JsonTexto(ventana) + ",\"texto\":" + JsonTexto("") + ",\"elementos\":" + JsonTexto(elementos) + "}";
        }

        // El planificador pidió detenerse y preguntar: no es un fallo, es una decisión del
        // portal, y el modelo local no la pisa.
        internal class PlanPidePreguntar : Exception
        {
            public PlanPidePreguntar(string pregunta) : base(pregunta) { }
        }

        internal static bool planDetiene = false;
        internal static string planPregunta = "";



        // Una etapa de la cadena. Devuelve el texto del plan y, aparte, el razonamiento.
        // Devuelve null o lanza si la etapa no puede: quien llama cae a la siguiente.
        internal delegate string LlamarEtapa(string prompt, string orden, string pantalla, out string razonamiento);

        // La llamada al portal, con el contrato que decidió el frente del portal:
        //   POST /a/plan {id, orden, verbos:[{tipo,campos}], pantalla:{ventana,texto,elementos}, hilo}
        //   200 {ok, plan:{pasos,detiene,pregunta}, razon, motor, modelo, ms, uso}
        //   errores con código estable: 400 orden_invalida, 403 maquina_desconocida, 413 demasiado,
        //   422 plan_invalido, 429 cuota, 503 sin_llave, 504 tiempo. Los siete caen a Ollama.
        internal static string LlamarPortalPlan(string prompt, string orden, string pantalla, out string razonamiento)
        {
            razonamiento = "";
            string hilo = "";
            try { hilo = Str(ordenActualParaPlan, "id"); } catch { }
            string cuerpo = "{\"id\":" + JsonTexto(Id) +
                ",\"orden\":" + JsonTexto(orden == null ? "" : orden) +
                ",\"verbos\":" + VerbosJson() +
                ",\"pantalla\":" + (pantalla != null && pantalla.StartsWith("{") ? pantalla : PantallaJson()) +
                ",\"hilo\":" + JsonTexto(hilo) + "}";
            byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
            System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(Servidor + RutaPlanPortal);
            PonerToken(req);
            req.Method = "POST";
            req.ContentType = "application/json";
            // El portal corta a los 12 s (504); el agente espera 20 s y no más.
            req.Timeout = 20000;
            req.ReadWriteTimeout = 20000;
            req.ContentLength = datos.Length;
            try
            {
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string resp = sr.ReadToEnd();
                    Dictionary<string, object> d = Json(resp);
                    if (d == null) throw new Exception("el portal devolvió algo que no es JSON");
                    razonamiento = Str(d, "razon");
                    string modelo = Str(d, "modelo");
                    if (modelo.Length > 0) ultimoModeloPortal = modelo;
                    object op;
                    Dictionary<string, object> plan = null;
                    if (d.TryGetValue("plan", out op)) plan = op as Dictionary<string, object>;
                    if (plan == null) return "";
                    object det;
                    if (plan.TryGetValue("detiene", out det) && det != null)
                    {
                        bool si = false;
                        try { si = Convert.ToBoolean(det); } catch { }
                        if (si) throw new PlanPidePreguntar(Str(plan, "pregunta"));
                    }
                    // Se devuelve normalizado con los pasos como arreglo de verdad, para que
                    // el mismo filtro de siempre lo revise.
                    object pasosObj;
                    if (!plan.TryGetValue("pasos", out pasosObj) || pasosObj == null) return "";
                    string pasosJson = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(pasosObj);
                    return "{\"pasos\":" + pasosJson + "}";
                }
            }
            catch (PlanPidePreguntar) { throw; }
            catch (System.Net.WebException we)
            {
                int codigo = 0;
                string detalle = "";
                try
                {
                    using (System.Net.HttpWebResponse r2 = (System.Net.HttpWebResponse)we.Response)
                    {
                        codigo = (int)r2.StatusCode;
                        using (StreamReader sr2 = new StreamReader(r2.GetResponseStream(), Encoding.UTF8)) detalle = sr2.ReadToEnd();
                    }
                }
                catch { }
                string clave = CodigoDeError(codigo, detalle);
                throw new Exception("el portal no pudo planear: " + clave + (codigo > 0 ? " (HTTP " + codigo + ")" : "") + (detalle.Length > 0 ? ": " + Corto(detalle) : ""));
            }
        }

        // El código estable del error, tal como lo manda el portal, o el HTTP si no viene.
        internal static string CodigoDeError(int codigoHttp, string cuerpo)
        {
            try
            {
                Dictionary<string, object> d = Json(cuerpo);
                if (d != null)
                {
                    string e = Str(d, "error");
                    if (e.Length == 0) e = Str(d, "code");
                    if (e.Length > 0) return e;
                }
            }
            catch { }
            if (codigoHttp == 400) return "orden_invalida";
            if (codigoHttp == 403) return "maquina_desconocida";
            if (codigoHttp == 413) return "demasiado";
            if (codigoHttp == 422) return "plan_invalido";
            if (codigoHttp == 429) return "cuota";
            if (codigoHttp == 503) return "sin_llave";
            if (codigoHttp == 504) return "tiempo";
            return codigoHttp > 0 ? ("HTTP " + codigoHttp) : "sin respuesta";
        }

        internal static Dictionary<string, object> ordenActualParaPlan = null;

        internal static string ultimoModeloPortal = "";

        // La cadena completa. Devuelve los pasos ya validados, y en quien dice quién planeó.
        // openrouter u ollama pueden venir en null: esa etapa no está disponible.
        internal static object[] PlanificarCadena(string orden, string pantalla, LlamarEtapa openrouter, LlamarEtapa ollama, out string quien, out string como)
        {
            quien = "reglas"; como = "";
            if (string.IsNullOrEmpty(orden)) { como = "no hay orden que planear"; return null; }
            string prompt = PromptDePlan(orden, pantalla);
            string motivoAnterior = "";

            if (openrouter != null)
            {
                System.Diagnostics.Stopwatch r1 = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    string razonamiento;
                    string texto = openrouter(prompt, orden, pantalla, out razonamiento);
                    r1.Stop();
                    if (razonamiento != null && razonamiento.Trim().Length > 0)
                    {
                        string rz = razonamiento.Length > 2000 ? razonamiento.Substring(0, 2000) + " …(recortado)" : razonamiento;
                        AnotarConsola("razonamiento: " + rz);
                    }
                    object[] pasos = PlanDeTexto(texto, out como);
                    if (pasos != null)
                    {
                        quien = "portal/" + (ultimoModeloPortal.Length > 0 ? ultimoModeloPortal : "openrouter");
                        como = "plan de " + quien + " con " + pasos.Length + " pasos en " + r1.ElapsedMilliseconds + " ms" + (como.Length > 0 ? " (" + como + ")" : "");
                        AnotarConsola("planificador: " + como);
                        return pasos;
                    }
                    motivoAnterior = "portal: " + como + " (" + r1.ElapsedMilliseconds + " ms)";
                }
                catch (PlanPidePreguntar pp)
                {
                    // El portal decidió detenerse y preguntar. No es un fallo y el modelo local
                    // no lo pisa: la orden para y la pregunta sube tal cual.
                    r1.Stop();
                    planDetiene = true;
                    planPregunta = pp.Message;
                    quien = "portal/" + (ultimoModeloPortal.Length > 0 ? ultimoModeloPortal : "openrouter");
                    como = "planificador: " + quien + " pidió detenerse y preguntar en " + r1.ElapsedMilliseconds + " ms: " + pp.Message;
                    AnotarConsola(como);
                    return null;
                }
                catch (Exception e)
                {
                    r1.Stop();
                    motivoAnterior = "portal: " + Corto(e.Message) + " (" + r1.ElapsedMilliseconds + " ms)";
                }
            }
            else motivoAnterior = "portal: no disponible";

            if (ollama != null)
            {
                System.Diagnostics.Stopwatch r2 = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    string razonamiento;
                    string texto = ollama(prompt, orden, pantalla, out razonamiento);
                    r2.Stop();
                    object[] pasos = PlanDeTexto(texto, out como);
                    if (pasos != null)
                    {
                        quien = "ollama/" + ModeloOllama;
                        como = "plan de " + quien + " con " + pasos.Length + " pasos en " + r2.ElapsedMilliseconds + " ms; antes, " + motivoAnterior;
                        AnotarConsola("planificador: " + como);
                        return pasos;
                    }
                    motivoAnterior = motivoAnterior + "; ollama: " + como + " (" + r2.ElapsedMilliseconds + " ms)";
                }
                catch (Exception e)
                {
                    r2.Stop();
                    motivoAnterior = motivoAnterior + "; ollama: " + Corto(e.Message) + " (" + r2.ElapsedMilliseconds + " ms)";
                }
            }
            else motivoAnterior = motivoAnterior + "; ollama: no disponible";

            System.Diagnostics.Stopwatch r3 = System.Diagnostics.Stopwatch.StartNew();
            r3.Stop();
            quien = "reglas";
            como = "planificador: reglas (" + motivoAnterior + "; reglas en " + r3.ElapsedMilliseconds + " ms)";
            AnotarConsola(como);
            return null;
        }

        // Del texto de cualquier etapa al plan validado. Es el mismo filtro para las tres.
        internal static object[] PlanDeTexto(string respuesta, out string como)
        {
            como = "";
            if (respuesta == null || respuesta.Trim().Length == 0) { como = "contestó vacío"; return null; }
            string crudo = respuesta.Length > 2000 ? respuesta.Substring(0, 2000) + " …(recortado)" : respuesta;
            AnotarConsola("plan del modelo: " + crudo);
            string json = ExtraerJson(respuesta);
            if (json.Length == 0) { como = "no devolvió JSON"; return null; }
            Dictionary<string, object> plan = null;
            try { plan = Json(json); } catch { }
            if (plan == null) { como = "el JSON no se pudo leer"; return null; }
            string motivo = RevisarPlan(plan);
            if (motivo.Length > 0) { como = motivo; return null; }
            object o;
            plan.TryGetValue("pasos", out o);
            object[] pasos = o as object[];
            if (pasos == null)
            {
                List<object> lista = new List<object>();
                foreach (object x in (System.Collections.IEnumerable)o) lista.Add(x);
                pasos = lista.ToArray();
            }
            string porque = Str(plan, "porque");
            if (porque.Length > 0) como = porque;
            return pasos;
        }

        // Lo que hay al frente, para que el modelo sepa dónde está parado.
        internal static string EstadoParaPlan()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return "";
                AutomationElement w = AutomationElement.FromHandle(fg);
                string t = w == null ? "" : w.Current.Name;
                string b = "";
                try { b = BotonesVisibles(w); } catch { }
                string r = "ventana al frente: \"" + t + "\"";
                if (b.Length > 0) r += "; controles: " + b;
                return r;
            }
            catch { return ""; }
        }

        // Planificar: la cadena completa (OpenRouter, Ollama, reglas). Devuelve null si toca reglas.
        internal static object[] Planificar(string orden, out string como)
        {
            string quien;
            LlamarEtapa portal = LlamarPortalPlan;
            LlamarEtapa local = delegate(string p, string o, string pa, out string raz) { raz = ""; return LlamarModeloLocal(p); };
            return PlanificarCadena(orden, EstadoParaPlan(), portal, local, out quien, out como);
        }

        // Prueba del planificador con el modelo simulado: aqui se prueba lo que el codigo
        // impone, que es justo lo que no puede quedar a criterio del modelo.
        internal static int PruebaPlanModelo()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA PLAN MODELO " + DateTime.Now.ToString("s"));

            string orden = "abre Word y escribe hola mundo";

            // 1) Verbo inventado: se rechaza y no se ejecuta nada.
            LlamarModelo inventado = delegate(string p) { return "{\"pasos\":[{\"tipo\":\"teletransportar\",\"app\":\"Word\"}],\"porque\":\"x\"}"; };
            string como;
            object[] r1 = PlanificarConModelo(orden, "", inventado, out como);
            bool ok1 = r1 == null && como.Contains("no existe");
            sb.AppendLine((ok1 ? "ok   " : "FALLO") + "  verbo inventado: " + como);
            if (!ok1) fallos++;

            // 2) Paso sin verificacion: se rechaza.
            LlamarModelo sinVerif = delegate(string p) { return "{\"pasos\":[{\"tipo\":\"abrir\",\"app\":\"Word\"}],\"porque\":\"x\"}"; };
            object[] r2 = PlanificarConModelo(orden, "", sinVerif, out como);
            bool ok2 = r2 == null && como.Contains("ningún paso comprueba");
            sb.AppendLine((ok2 ? "ok   " : "FALLO") + "  paso sin verificación: " + como);
            if (!ok2) fallos++;

            // 3) La orden de formato escrita como texto: se rechaza, y como accion se aplica.
            LlamarModelo formatoLiteral = delegate(string p) { return "{\"pasos\":[{\"tipo\":\"office_escribir\",\"app\":\"Word\",\"texto\":\"hola mundo en mayúsculas\"}],\"porque\":\"x\"}"; };
            object[] r3 = PlanificarConModelo(orden, "", formatoLiteral, out como);
            bool ok3 = r3 == null && como.Contains("acción de formato");
            sb.AppendLine((ok3 ? "ok   " : "FALLO") + "  formato escrito como texto: " + como);
            if (!ok3) fallos++;
            bool okFmt = AplicarFormato("hola mundo", "mayusculas") == "HOLA MUNDO" && AplicarFormato("HOLA", "minusculas") == "hola" && AplicarFormato("hola", "primera_mayuscula") == "Hola";
            sb.AppendLine((okFmt ? "ok   " : "FALLO") + "  el formato se aplica como acción sobre el texto");
            if (!okFmt) fallos++;

            // 4) Modelo caido: se cae a reglas, sin plan a medias.
            LlamarModelo caido = delegate(string p) { throw new Exception("connection refused"); };
            object[] r4 = PlanificarConModelo(orden, "", caido, out como);
            bool ok4 = r4 == null && como.Contains("no contestó") && como.Contains("reglas");
            sb.AppendLine((ok4 ? "ok   " : "FALLO") + "  modelo caído: " + como);
            if (!ok4) fallos++;

            // 4b) Modelo que contesta basura.
            LlamarModelo basura = delegate(string p) { return "no sé qué hacer con eso"; };
            object[] r4b = PlanificarConModelo(orden, "", basura, out como);
            bool ok4b = r4b == null && como.Contains("no devolvió JSON");
            sb.AppendLine((ok4b ? "ok   " : "FALLO") + "  modelo que no devuelve JSON: " + como);
            if (!ok4b) fallos++;

            // 4c) Plan vacio del modelo (no se puede cumplir con estos verbos).
            LlamarModelo vacio = delegate(string p) { return "{\"pasos\":[],\"porque\":\"no hay verbo para eso\"}"; };
            object[] r4c = PlanificarConModelo(orden, "", vacio, out como);
            bool ok4c = r4c == null && como.Contains("vacío");
            sb.AppendLine((ok4c ? "ok   " : "FALLO") + "  plan vacío: " + como);
            if (!ok4c) fallos++;

            // 5) Un plan bueno pasa y conserva sus pasos.
            LlamarModelo bueno = delegate(string p) { return "{\"pasos\":[{\"tipo\":\"abrir\",\"app\":\"Word\"},{\"tipo\":\"office_escribir\",\"app\":\"Word\",\"texto\":\"hola mundo\",\"formato\":\"mayusculas\"}],\"porque\":\"abrir y escribir\"}"; };
            object[] r5 = PlanificarConModelo(orden, "", bueno, out como);
            bool ok5 = r5 != null && r5.Length == 2 && como.Contains("plan del modelo con 2 pasos");
            sb.AppendLine((ok5 ? "ok   " : "FALLO") + "  plan bueno: " + como);
            if (!ok5) fallos++;


            // 5b) Plan demasiado largo: nueve pasos se rechazan con su motivo.
            StringBuilder largo = new StringBuilder("{\"pasos\":[");
            for (int i = 0; i < 9; i++) { if (i > 0) largo.Append(","); largo.Append("{\"tipo\":\"esperar\",\"ms\":100}"); }
            largo.Append("],\"porque\":\"x\"}");
            string jsonLargo = largo.ToString();
            LlamarModelo demasiado = delegate(string p) { return jsonLargo; };
            object[] r5b = PlanificarConModelo(orden, "", demasiado, out como);
            bool ok5b = r5b == null && como.Contains("demasiado largo") && como.Contains("tope es 8");
            sb.AppendLine((ok5b ? "ok   " : "FALLO") + "  plan de 9 pasos: " + como);
            if (!ok5b) fallos++;

            // 5c) El plan crudo del modelo queda en la bitacora, tambien cuando se acepta.
            LlamarModelo marcado = delegate(string p) { return "{\"pasos\":[{\"tipo\":\"abrir\",\"app\":\"Word\"},{\"tipo\":\"leer_uia\",\"ventana\":\"Word\"}],\"porque\":\"marca-de-prueba\"}"; };
            string comoM;
            object[] r5c = PlanificarConModelo(orden, "", marcado, out comoM);
            string consolaPlan = "";
            try
            {
                string f = Path.Combine(Carpeta, "consola.log");
                if (File.Exists(f))
                {
                    string[] todo = File.ReadAllLines(f);
                    int desde = Math.Max(0, todo.Length - 40);
                    for (int i = desde; i < todo.Length; i++) consolaPlan += todo[i] + "\n";
                }
            }
            catch { }
            bool ok5c = r5c != null && consolaPlan.Contains("plan del modelo:") && consolaPlan.Contains("marca-de-prueba");
            sb.AppendLine((ok5c ? "ok   " : "FALLO") + "  el plan crudo del modelo queda en la bitácora");
            if (!ok5c) fallos++;

            // 5d) El prompt trae las reglas nuevas y el ejemplo exacto.
            string promptReglas = PromptDePlan(orden, "");
            bool okReglas = promptReglas.Contains("El mínimo de pasos posible") && promptReglas.Contains("Un verbo por paso") && promptReglas.Contains("No repitas el mismo paso") && promptReglas.Contains("Abre Word y escribe hola mundo en mayúsculas") && promptReglas.Contains("ocho pasos es el máximo");
            sb.AppendLine((okReglas ? "ok   " : "FALLO") + "  el prompt trae las reglas y el ejemplo exacto");
            if (!okReglas) fallos++;


            // 8) La cadena: portal, Ollama, reglas. Los cuatro casos que pidió el usuario.
            string buenPlan = "{\"pasos\":[{\"tipo\":\"abrir\",\"app\":\"Word\"},{\"tipo\":\"leer_uia\",\"ventana\":\"Word\"}],\"porque\":\"abrir y comprobar\"}";
            string quien, comoCadena;

            LlamarEtapa portalOk = delegate(string p, string o, string pa, out string raz) { raz = "pienso que hay que abrir Word"; ultimoModeloPortal = "deepseek/deepseek-r1:free"; return buenPlan; };
            LlamarEtapa ollamaOk = delegate(string p, string o, string pa, out string raz) { raz = ""; return buenPlan; };
            object[] c1 = PlanificarCadena("abre Word", "", portalOk, ollamaOk, out quien, out comoCadena);
            bool okC1 = c1 != null && quien.StartsWith("portal/") && comoCadena.Contains("portal/");
            sb.AppendLine((okC1 ? "ok   " : "FALLO") + "  cadena: planea el portal -> " + quien + " | " + comoCadena);
            if (!okC1) fallos++;

            LlamarEtapa portal429 = delegate(string p, string o, string pa, out string raz) { raz = ""; throw new Exception("el portal no pudo planear: cuota agotada (HTTP 429)"); };
            object[] c2 = PlanificarCadena("abre Word", "", portal429, ollamaOk, out quien, out comoCadena);
            bool okC2 = c2 != null && quien.StartsWith("ollama/") && comoCadena.Contains("429");
            sb.AppendLine((okC2 ? "ok   " : "FALLO") + "  429 del portal: cae a Ollama -> " + quien + " | " + comoCadena);
            if (!okC2) fallos++;

            LlamarEtapa portalLento = delegate(string p, string o, string pa, out string raz) { raz = ""; throw new Exception("el portal no pudo planear: no contestó a tiempo o se cortó la conexión"); };
            object[] c3 = PlanificarCadena("abre Word", "", portalLento, ollamaOk, out quien, out comoCadena);
            bool okC3 = c3 != null && quien.StartsWith("ollama/") && comoCadena.Contains("no contestó");
            sb.AppendLine((okC3 ? "ok   " : "FALLO") + "  portal lento: cae a Ollama -> " + quien + " | " + comoCadena);
            if (!okC3) fallos++;

            LlamarEtapa portalMalo = delegate(string p, string o, string pa, out string raz) { raz = ""; return "{\"pasos\":[{\"tipo\":\"teletransportar\"}],\"porque\":\"x\"}"; };
            object[] c4 = PlanificarCadena("abre Word", "", portalMalo, ollamaOk, out quien, out comoCadena);
            bool okC4 = c4 != null && quien.StartsWith("ollama/") && comoCadena.Contains("no existe");
            sb.AppendLine((okC4 ? "ok   " : "FALLO") + "  plan inválido del portal: cae a Ollama -> " + quien + " | " + comoCadena);
            if (!okC4) fallos++;

            object[] c5 = PlanificarCadena("abre Word", "", null, ollamaOk, out quien, out comoCadena);
            bool okC5 = c5 != null && quien.StartsWith("ollama/") && comoCadena.Contains("no disponible");
            sb.AppendLine((okC5 ? "ok   " : "FALLO") + "  sin portal: arranca en Ollama -> " + quien + " | " + comoCadena);
            if (!okC5) fallos++;

            LlamarEtapa ollamaCaido = delegate(string p, string o, string pa, out string raz) { raz = ""; throw new Exception("connection refused"); };
            object[] c6 = PlanificarCadena("abre Word", "", portal429, ollamaCaido, out quien, out comoCadena);
            bool okC6 = c6 == null && quien == "reglas" && comoCadena.Contains("planificador: reglas");
            sb.AppendLine((okC6 ? "ok   " : "FALLO") + "  los dos caen: reglas -> " + quien + " | " + comoCadena);
            if (!okC6) fallos++;

            // El razonamiento se guarda y no se ejecuta.
            string consolaCadena = "";
            try
            {
                string f = Path.Combine(Carpeta, "consola.log");
                if (File.Exists(f))
                {
                    string[] todo = File.ReadAllLines(f);
                    int desde = Math.Max(0, todo.Length - 60);
                    for (int i = desde; i < todo.Length; i++) consolaCadena += todo[i] + "\n";
                }
            }
            catch { }
            bool okRaz = consolaCadena.Contains("razonamiento: pienso que hay que abrir Word") && !buenPlan.Contains("razonamiento");
            sb.AppendLine((okRaz ? "ok   " : "FALLO") + "  el razonamiento se guarda aparte y no va en el plan");
            if (!okRaz) fallos++;


            // 9) El portal pide detenerse y preguntar: no se ejecuta nada y NO se cae a Ollama.
            LlamarEtapa portalPregunta = delegate(string p, string o, string pa, out string raz) { raz = ""; throw new PlanPidePreguntar("¿en qué documento quiere escribirlo?"); };
            planDetiene = false; planPregunta = "";
            object[] c7 = PlanificarCadena("escribe hola", "", portalPregunta, ollamaOk, out quien, out comoCadena);
            bool okC7 = c7 == null && planDetiene && planPregunta.Contains("documento") && quien.StartsWith("portal/") && comoCadena.Contains("pidió detenerse");
            sb.AppendLine((okC7 ? "ok   " : "FALLO") + "  el portal pide preguntar: no se ejecuta y no se cae a Ollama -> " + comoCadena);
            if (!okC7) fallos++;
            planDetiene = false; planPregunta = "";

            // 10) La lista tipada y la pantalla como objeto, que es lo que espera el portal.
            string verbosJson = VerbosJson();
            bool okVerbos = verbosJson.Contains("\"tipo\":\"office_escribir\"") && verbosJson.Contains("\"campos\":[\"app\",\"texto\",\"formato\",\"color\"]") && verbosJson.StartsWith("[");
            sb.AppendLine((okVerbos ? "ok   " : "FALLO") + "  la lista de verbos va tipada con sus campos");
            if (!okVerbos) fallos++;
            string pantallaJson = PantallaJson();
            bool okPantalla = pantallaJson.Contains("\"ventana\"") && pantallaJson.Contains("\"texto\"") && pantallaJson.Contains("\"elementos\"");
            sb.AppendLine((okPantalla ? "ok   " : "FALLO") + "  la pantalla va como objeto con ventana, texto y elementos");
            if (!okPantalla) fallos++;

            // 6) El prompt lleva la lista cerrada y la orden, y no deja inventar.
            string prompt = PromptDePlan(orden, "ventana al frente: \"Documento1\"");
            bool okPrompt = prompt.Contains("office_escribir") && prompt.Contains(orden) && prompt.Contains("No inventes verbos") && prompt.Contains("Documento1");
            sb.AppendLine((okPrompt ? "ok   " : "FALLO") + "  el prompt lleva la lista cerrada, la orden y la pantalla");
            if (!okPrompt) fallos++;

            // 7) La latencia de un plan de verdad, si hay modelo en esta maquina.
            string exeP = "";
            try { exeP = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"); } catch { }
            if (exeP.Length > 0 && File.Exists(exeP))
            {
                try
                {
                    System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
                    string comoReal;
                    object[] real = Planificar("abre Word y escribe hola mundo en mayúsculas", out comoReal);
                    reloj.Stop();
                    sb.AppendLine("medición: un plan tardó " + reloj.ElapsedMilliseconds + " ms; " + comoReal);
                    if (reloj.ElapsedMilliseconds > 10000)
                        sb.AppendLine("AVISO el plan pasó de 10 s: " + reloj.ElapsedMilliseconds + " ms");
                    if (real == null) sb.AppendLine("aviso el plan real cayó a reglas: " + comoReal);
                }
                catch (Exception e) { sb.AppendLine("aviso no pude medir el plan real: " + Corto(e.Message)); }
            }
            else sb.AppendLine("medición: en este runner no hay modelo; la latencia se mide en su máquina");

            sb.AppendLine(fallos == 0 ? "PRUEBA PLAN MODELO OK" : ("PRUEBA PLAN MODELO FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-plan-modelo.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }
    }
}
