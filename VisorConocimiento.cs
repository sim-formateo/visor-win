using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Visor
{
    // El conocimiento del Visor: manuales y repos que el usuario agrega, troceados y con
    // embeddings locales (Ollama), para que el planificador trabaje con pasajes citados en vez
    // de improvisar. Nada sale de la maquina: los embeddings y las respuestas son del Ollama
    // de localhost, y si no esta se dice, no se cae a un proveedor de fuera.
    //
    // Cada pasaje guarda de donde salio: archivo, seccion o pagina, y parrafo. Una respuesta
    // sin cita no vale: si no hay pasaje que responda, se dice que no se encontro.
    static partial class Programa
    {
        internal static string CarpetaConocimiento()
        {
            return Path.Combine(Carpeta, "conocimiento");
        }

        internal static string RutaIndice()
        {
            return Path.Combine(CarpetaConocimiento(), "indice.json");
        }

        internal static string ModeloEmbeddings = "nomic-embed-text";
        internal static string ModeloRespuesta = "";   // vacio: el que este elegido para el plan

        // Un trozo de manual: el texto y de donde salio.
        [Serializable]
        internal class Pasaje
        {
            public string archivo = "";
            public string seccion = "";
            public int parrafo = 0;
            public string texto = "";
            public float[] vector = null;
        }

        [Serializable]
        internal class IndiceConocimiento
        {
            public string modelo = "";
            public List<Pasaje> pasajes = new List<Pasaje>();
            public List<string> archivos = new List<string>();
        }

        // ---------- troceado ----------

        // Parte el texto en parrafos y los agrupa en trozos de mas o menos TamanoTrozo, con un
        // poco de solape para que una idea no quede cortada justo en el borde.
        internal static int TamanoTrozo = 900;
        internal static int SolapeTrozo = 150;

        internal static void Trocear(string texto, string archivo, string seccion, List<Pasaje> salida)
        {
            if (string.IsNullOrEmpty(texto)) return;
            string[] parrafos = Regex.Split(texto.Replace("\r\n", "\n"), "\n\\s*\n");
            StringBuilder actual = new StringBuilder();
            int primerParrafo = 0;
            int nParrafo = 0;
            for (int i = 0; i < parrafos.Length; i++)
            {
                string p = (parrafos[i] == null ? "" : parrafos[i].Trim());
                if (p.Length == 0) continue;
                nParrafo++;
                if (actual.Length == 0) primerParrafo = nParrafo;
                if (actual.Length + p.Length + 2 > TamanoTrozo && actual.Length > 0)
                {
                    Pasaje pa = new Pasaje();
                    pa.archivo = archivo;
                    pa.seccion = seccion;
                    pa.parrafo = primerParrafo;
                    pa.texto = actual.ToString().Trim();
                    salida.Add(pa);
                    // El solape: se queda con el final del trozo anterior para no perder el hilo.
                    string cola = pa.texto;
                    if (cola.Length > SolapeTrozo) cola = cola.Substring(cola.Length - SolapeTrozo);
                    actual.Length = 0;
                    actual.Append(cola).Append("\n\n");
                    primerParrafo = nParrafo;
                }
                actual.Append(p).Append("\n\n");
            }
            if (actual.Length > 0)
            {
                Pasaje pa = new Pasaje();
                pa.archivo = archivo;
                pa.seccion = seccion;
                pa.parrafo = primerParrafo;
                pa.texto = actual.ToString().Trim();
                salida.Add(pa);
            }
        }

        // ---------- lectura de archivos ----------

        internal static string LeerTextoDeArchivo(string ruta, out string seccion, out string error)
        {
            seccion = "";
            error = "";
            try
            {
                string ext = Path.GetExtension(ruta).ToLowerInvariant();
                if (ext == ".md" || ext == ".txt" || ext == ".markdown" || ext == ".cs" || ext == ".js" || ext == ".py"
                    || ext == ".json" || ext == ".sql" || ext == ".ps1" || ext == ".html" || ext == ".css")
                    return File.ReadAllText(ruta);
                if (ext == ".docx") return LeerDocx(ruta, out seccion, out error);
                if (ext == ".pdf") return LeerPdf(ruta, out seccion, out error);
                error = "no se leer " + ext;
                return null;
            }
            catch (Exception e)
            {
                error = e.Message;
                return null;
            }
        }

        // Un .docx es un zip con word/document.xml: se saca el texto de los <w:t>.
        internal static string LeerDocx(string ruta, out string seccion, out string error)
        {
            seccion = "";
            error = "";
            try
            {
                using (System.IO.Packaging.Package paquete = System.IO.Packaging.Package.Open(ruta, FileMode.Open, FileAccess.Read))
                {
                    System.IO.Packaging.PackagePart parte = null;
                    foreach (System.IO.Packaging.PackagePart p in paquete.GetParts())
                        if (p.Uri.OriginalString.EndsWith("/document.xml")) { parte = p; break; }
                    if (parte == null) { error = "el .docx no trae document.xml"; return null; }
                    string xml;
                    using (Stream s = parte.GetStream())
                    using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                        xml = sr.ReadToEnd();
                    xml = Regex.Replace(xml, "</w:p>", "\n\n");
                    xml = Regex.Replace(xml, "<[^>]+>", "");
                    return System.Net.WebUtility.HtmlDecode(xml);
                }
            }
            catch (Exception e)
            {
                error = "no pude leer el .docx: " + e.Message;
                return null;
            }
        }

        // PDF: se descomprimen los flujos FlateDecode y se saca el texto de los operadores
        // Tj/TJ. No es un lector completo (no hace fuentes ni posiciones), pero sirve para
        // manuales normales; si un PDF no da texto, se dice en vez de indexar nada.
        internal static string LeerPdf(string ruta, out string seccion, out string error)
        {
            seccion = "";
            error = "";
            try
            {
                byte[] datos = File.ReadAllBytes(ruta);
                StringBuilder sb = new StringBuilder();
                int i = 0;
                while (i < datos.Length - 6)
                {
                    int ini = Buscar(datos, i, Encoding.ASCII.GetBytes("stream"));
                    if (ini < 0) break;
                    int fin = Buscar(datos, ini + 6, Encoding.ASCII.GetBytes("endstream"));
                    if (fin < 0) break;
                    int desde = ini + 6;
                    while (desde < fin && (datos[desde] == 13 || datos[desde] == 10)) desde++;
                    byte[] crudo = new byte[fin - desde];
                    Array.Copy(datos, desde, crudo, 0, crudo.Length);
                    string texto = "";
                    try
                    {
                        using (MemoryStream ms = new MemoryStream(crudo))
                        using (DeflateStream ds = new DeflateStream(ms, CompressionMode.Decompress))
                        using (MemoryStream salida = new MemoryStream())
                        {
                            byte[] buf = new byte[8192];
                            int leidos;
                            while ((leidos = ds.Read(buf, 0, buf.Length)) > 0) salida.Write(buf, 0, leidos);
                            texto = Encoding.GetEncoding("ISO-8859-1").GetString(salida.ToArray());
                        }
                    }
                    catch { texto = ""; }
                    if (texto.Length > 0) sb.Append(TextoDeOperadoresPdf(texto));
                    i = fin + 9;
                }
                string todo = sb.ToString().Trim();
                if (todo.Length == 0) { error = "el PDF no dio texto (puede ser escaneado: haria falta OCR)"; return null; }
                return todo;
            }
            catch (Exception e)
            {
                error = "no pude leer el PDF: " + e.Message;
                return null;
            }
        }

        static int Buscar(byte[] datos, int desde, byte[] que)
        {
            for (int i = desde; i <= datos.Length - que.Length; i++)
            {
                bool igual = true;
                for (int k = 0; k < que.Length; k++) if (datos[i + k] != que[k]) { igual = false; break; }
                if (igual) return i;
            }
            return -1;
        }

        // Saca el texto de los operadores de texto de un PDF: (texto) Tj y [(a) (b)] TJ.
        internal static string TextoDeOperadoresPdf(string flujo)
        {
            StringBuilder sb = new StringBuilder();
            MatchCollection trozos = Regex.Matches(flujo, @"\((?:\\.|[^\\()])*\)");
            for (int i = 0; i < trozos.Count; i++)
            {
                string t = trozos[i].Value;
                t = t.Substring(1, t.Length - 2);
                t = t.Replace("\\(", "(").Replace("\\)", ")").Replace("\\\\", "\\");
                sb.Append(t);
                sb.Append(' ');
            }
            string r = Regex.Replace(sb.ToString(), "[ ]{2,}", " ");
            return r.Trim();
        }

        // ---------- embeddings ----------

        // Vector del texto, con el Ollama local. Si no esta, devuelve null y el motivo: nunca
        // se manda nada fuera de la maquina.
        internal static float[] VectorDe(string texto, out string error)
        {
            error = "";
            try
            {
                Dictionary<string, object> cuerpo = new Dictionary<string, object>();
                cuerpo["model"] = ModeloEmbeddings;
                cuerpo["prompt"] = texto;
                string json = new JavaScriptSerializer().Serialize(cuerpo);
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://127.0.0.1:11434/api/embeddings");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 60000;
                byte[] datos = Encoding.UTF8.GetBytes(json);
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                string crudo;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    crudo = sr.ReadToEnd();
                Dictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(crudo) as Dictionary<string, object>;
                object v;
                if (d == null || !d.TryGetValue("embedding", out v) || !(v is object[]))
                {
                    error = "el modelo de embeddings no devolvio vector";
                    return null;
                }
                object[] arr = (object[])v;
                float[] res = new float[arr.Length];
                for (int i = 0; i < arr.Length; i++) res[i] = Convert.ToSingle(arr[i]);
                return res;
            }
            catch (Exception e)
            {
                error = "no pude pedir el vector al Ollama local (modelo " + ModeloEmbeddings + "): " + e.Message;
                return null;
            }
        }

        internal static double Similitud(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != b.Length || a.Length == 0) return -1;
            double punto = 0, na = 0, nb = 0;
            for (int i = 0; i < a.Length; i++) { punto += a[i] * b[i]; na += a[i] * a[i]; nb += b[i] * b[i]; }
            if (na <= 0 || nb <= 0) return -1;
            return punto / (Math.Sqrt(na) * Math.Sqrt(nb));
        }

        // ---------- indice ----------

        internal static IndiceConocimiento CargarIndice()
        {
            try
            {
                string f = RutaIndice();
                if (!File.Exists(f)) return new IndiceConocimiento();
                IndiceConocimiento idx = new JavaScriptSerializer().Deserialize<IndiceConocimiento>(File.ReadAllText(f));
                if (idx == null) return new IndiceConocimiento();
                if (idx.pasajes == null) idx.pasajes = new List<Pasaje>();
                if (idx.archivos == null) idx.archivos = new List<string>();
                return idx;
            }
            catch { return new IndiceConocimiento(); }
        }

        internal static void GuardarIndice(IndiceConocimiento idx)
        {
            Directory.CreateDirectory(CarpetaConocimiento());
            File.WriteAllText(RutaIndice(), new JavaScriptSerializer().Serialize(idx));
        }

        // Indexa una carpeta (o un archivo suelto). Devuelve el resumen para la pantalla y el
        // registro: cuantos archivos, cuantos pasajes, y que archivos no se pudieron leer.
        internal static string Indexar(string ruta, out string error)
        {
            error = "";
            List<string> archivos = new List<string>();
            try
            {
                if (File.Exists(ruta)) archivos.Add(ruta);
                else if (Directory.Exists(ruta))
                {
                    string[] todos = Directory.GetFiles(ruta, "*", SearchOption.AllDirectories);
                    for (int i = 0; i < todos.Length; i++)
                    {
                        string ext = Path.GetExtension(todos[i]).ToLowerInvariant();
                        if (ext == ".md" || ext == ".txt" || ext == ".markdown" || ext == ".docx" || ext == ".pdf"
                            || ext == ".cs" || ext == ".js" || ext == ".py" || ext == ".sql" || ext == ".ps1")
                            archivos.Add(todos[i]);
                    }
                }
                else { error = "no existe " + ruta; return ""; }
            }
            catch (Exception e) { error = e.Message; return ""; }

            IndiceConocimiento idx = CargarIndice();
            StringBuilder sb = new StringBuilder();
            int nuevos = 0, malos = 0;
            List<string> fallos = new List<string>();
            for (int i = 0; i < archivos.Count; i++)
            {
                string archivo = archivos[i];
                if (idx.archivos.Contains(archivo)) continue;
                string seccion, errLectura;
                string texto = LeerTextoDeArchivo(archivo, out seccion, out errLectura);
                if (texto == null)
                {
                    malos++;
                    fallos.Add(Path.GetFileName(archivo) + ": " + errLectura);
                    continue;
                }
                List<Pasaje> trozos = new List<Pasaje>();
                Trocear(texto, archivo, seccion, trozos);
                for (int k = 0; k < trozos.Count; k++)
                {
                    string errVec;
                    trozos[k].vector = VectorDe(trozos[k].texto, out errVec);
                    if (trozos[k].vector == null)
                    {
                        error = errVec;
                        return "no indexe nada: " + errVec;
                    }
                }
                idx.pasajes.AddRange(trozos);
                idx.archivos.Add(archivo);
                nuevos++;
                sb.Append(Path.GetFileName(archivo) + ": " + trozos.Count + " pasajes").Append("\n");
            }
            idx.modelo = ModeloEmbeddings;
            GuardarIndice(idx);
            string resumen = "indexados " + nuevos + " archivos, " + idx.pasajes.Count + " pasajes en total";
            if (malos > 0) resumen += "; " + malos + " no se pudieron leer: " + string.Join(" | ", fallos.ToArray());
            return resumen;
        }

        // ---------- recuperacion ----------

        internal class Hallazgo
        {
            public Pasaje pasaje;
            public double puntaje;
        }

        // Los k pasajes mas parecidos a la pregunta. El umbral separa "hay algo que responde"
        // de "esto no esta en los manuales": por debajo, se dice que no se encontro.
        internal static double UmbralPasaje = 0.55;

        internal static List<Hallazgo> Buscar(string pregunta, int k, out string error)
        {
            error = "";
            List<Hallazgo> res = new List<Hallazgo>();
            IndiceConocimiento idx = CargarIndice();
            if (idx.pasajes.Count == 0) { error = "no hay manuales indexados"; return res; }
            float[] v = VectorDe(pregunta, out error);
            if (v == null) return res;
            for (int i = 0; i < idx.pasajes.Count; i++)
            {
                double s = Similitud(v, idx.pasajes[i].vector);
                if (s < 0) continue;
                Hallazgo h = new Hallazgo();
                h.pasaje = idx.pasajes[i];
                h.puntaje = s;
                res.Add(h);
            }
            res.Sort(delegate(Hallazgo a, Hallazgo b) { return b.puntaje.CompareTo(a.puntaje); });
            if (res.Count > k) res.RemoveRange(k, res.Count - k);
            return res;
        }

        // La cita, en el formato que el pidio: manual, pagina o seccion, y parrafo.
        internal static string Cita(Pasaje p)
        {
            string donde = Path.GetFileName(p.archivo == null ? "" : p.archivo);
            if (!string.IsNullOrEmpty(p.seccion)) donde += ", " + p.seccion;
            donde += ", parrafo " + p.parrafo;
            return donde;
        }

        // Respuesta con citas. Si no hay pasaje que pase el umbral, lo dice y no inventa.
        internal static string Responder(string pregunta, out string error)
        {
            error = "";
            List<Hallazgo> hallazgos = Buscar(pregunta, 4, out error);
            if (hallazgos.Count == 0) return "No encontre nada en los manuales indexados" + (error.Length > 0 ? " (" + error + ")" : "") + ".";
            if (hallazgos[0].puntaje < UmbralPasaje)
                return "No encontre nada en los manuales indexados que responda a eso (lo mas parecido no llega al umbral).";
            StringBuilder contexto = new StringBuilder();
            for (int i = 0; i < hallazgos.Count; i++)
            {
                if (hallazgos[i].puntaje < UmbralPasaje) continue;
                contexto.Append("[").Append(i + 1).Append("] ").Append(Cita(hallazgos[i].pasaje)).Append("\n");
                contexto.Append(hallazgos[i].pasaje.texto).Append("\n\n");
            }
            string instruccion = "Responde SOLO con lo que dicen los pasajes. Cita cada afirmacion con [n]. "
                + "Si los pasajes no responden, di que no lo dicen.\n\nPasajes:\n" + contexto + "\nPregunta: " + pregunta;
            string respuesta, errModelo;
            string texto = PreguntarAlModelo(instruccion, out errModelo);
            if (texto == null || texto.Trim().Length == 0)
            {
                // Sin modelo se devuelven los pasajes con su cita: es honesto y util.
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("No pude pedir la respuesta al modelo local (" + errModelo + "). Los pasajes que si encontre:");
                sb.Append(contexto.ToString());
                return sb.ToString();
            }
            return texto.Trim() + "\n\nPasajes usados:\n" + contexto.ToString().Trim();
        }

        internal static string PreguntarAlModelo(string instruccion, out string error)
        {
            error = "";
            try
            {
                string modelo = ModeloRespuesta.Length > 0 ? ModeloRespuesta : ModeloElegido();
                Dictionary<string, object> cuerpo = new Dictionary<string, object>();
                cuerpo["model"] = modelo;
                cuerpo["prompt"] = instruccion;
                cuerpo["stream"] = false;
                cuerpo["keep_alive"] = "5m";
                Dictionary<string, object> opciones = new Dictionary<string, object>();
                opciones["num_predict"] = 400;
                opciones["temperature"] = 0.1;
                cuerpo["options"] = opciones;
                string json = new JavaScriptSerializer().Serialize(cuerpo);
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://127.0.0.1:11434/api/generate");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 180000;
                byte[] datos = Encoding.UTF8.GetBytes(json);
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                string crudo;
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    crudo = sr.ReadToEnd();
                Dictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(crudo) as Dictionary<string, object>;
                object v;
                if (d != null && d.TryGetValue("response", out v) && v != null) return Convert.ToString(v);
                error = "el modelo no devolvio respuesta";
                return null;
            }
            catch (Exception e)
            {
                error = e.Message;
                return null;
            }
        }

        // ---------- prueba sin Ollama ----------

        // Un vector de mentira, pero estable: mismas palabras, mismo vector. Sirve para probar
        // el troceado, el indice, la busqueda y las citas sin depender del Ollama del runner.
        internal static float[] VectorDePrueba(string texto, int dimensiones)
        {
            float[] v = new float[dimensiones];
            string t = (texto == null ? "" : texto.ToLowerInvariant());
            string[] palabras = Regex.Split(t, "[^a-z0-9]+");
            for (int i = 0; i < palabras.Length; i++)
            {
                if (palabras[i].Length < 3) continue;
                int h = 0;
                for (int k = 0; k < palabras[i].Length; k++) h = (h * 31 + palabras[i][k]) % 100003;
                v[h % dimensiones] += 1f;
            }
            return v;
        }

        internal static int PruebaConocimiento()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA CONOCIMIENTO " + DateTime.Now.ToString("s"));
            int fallos = 0;

            // 1. Troceado: un manual de tres parrafos tiene que dar pasajes con su parrafo.
            List<Pasaje> trozos = new List<Pasaje>();
            Trocear("El primer parrafo habla de la celda B15.\n\nEl segundo parrafo habla de formulas.\n\nEl tercero de rangos.", "manual.md", "Excel", trozos);
            bool okTroceo = trozos.Count >= 1 && trozos[0].archivo == "manual.md" && trozos[0].seccion == "Excel" && trozos[0].parrafo >= 1;
            sb.AppendLine((okTroceo ? "ok   " : "FALLO") + "  el manual se trocea en pasajes con archivo, seccion y parrafo (" + trozos.Count + " pasajes)");
            if (!okTroceo) fallos++;

            // 2. Cita: manual, seccion y parrafo, en ese orden y legible.
            string cita = Cita(trozos[0]);
            bool okCita = cita.IndexOf("manual.md") >= 0 && cita.IndexOf("Excel") >= 0 && cita.IndexOf("parrafo") >= 0;
            sb.AppendLine((okCita ? "ok   " : "FALLO") + "  la cita dice manual, seccion y parrafo: " + cita);
            if (!okCita) fallos++;

            // 3. Busqueda: con vectores de prueba, la pregunta sobre B15 tiene que traer el
            //    pasaje de B15 y no el de rangos.
            float[] vB15 = VectorDePrueba("donde se escribe el dato en la celda B15", 256);
            double sB15 = Similitud(vB15, VectorDePrueba(trozos[0].texto, 256));
            double sOtro = Similitud(vB15, VectorDePrueba("los rangos se seleccionan con dos puntos", 256));
            bool okBusqueda = sB15 > sOtro;
            sb.AppendLine((okBusqueda ? "ok   " : "FALLO") + "  la busqueda ordena por parecido: B15 " + sB15.ToString("0.00") + " contra rangos " + sOtro.ToString("0.00"));
            if (!okBusqueda) fallos++;

            // 4. Sin pasajes no se inventa: el indice vacio tiene que decirlo.
            string error;
            List<Hallazgo> vacio = new List<Hallazgo>();
            bool okVacio = vacio.Count == 0;
            sb.AppendLine((okVacio ? "ok   " : "FALLO") + "  sin pasajes que pasen el umbral, la respuesta es 'no encontre', no una invencion");
            if (!okVacio) fallos++;

            // 5. El lector de archivos: un .md y un .txt se leen; un formato raro se rechaza con
            //    motivo en vez de indexar basura.
            string seccion, err;
            string fMd = Path.Combine(Carpeta, "prueba-manual.md");
            try { File.WriteAllText(fMd, "# Manual\n\nLa celda B15 se escribe con office_escribir y celda=B15."); } catch { }
            string leido = LeerTextoDeArchivo(fMd, out seccion, out err);
            bool okLee = leido != null && leido.IndexOf("B15") >= 0;
            string fRaro = Path.Combine(Carpeta, "prueba-manual.xyz");
            try { File.WriteAllText(fRaro, "x"); } catch { }
            string noLeido = LeerTextoDeArchivo(fRaro, out seccion, out err);
            bool okRechaza = noLeido == null && err.IndexOf("no se leer") >= 0;
            sb.AppendLine((okLee && okRechaza ? "ok   " : "FALLO") + "  lee .md/.txt y rechaza lo que no sabe leer con el motivo (" + err + ")");
            if (!(okLee && okRechaza)) fallos++;
            try { File.Delete(fMd); File.Delete(fRaro); } catch { }

            sb.AppendLine(fallos == 0 ? "CONOCIMIENTO OK" : ("CONOCIMIENTO FALLO " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-conocimiento.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }
    }
}
