using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Visor - tareas programadas o repetitivas.
//
// Lo que el usuario pidio: lo que se repite, que quede como accion guardada y se
// dispare sola o con un toque, sin volver a escribirla.
//
// Como se cumple:
//   - Se crean hablando (o escribiendo en el portal) con la palabra "programa":
//       "programa cada 30 minutos abre word"
//       "programa a las 8:30 abre word"
//       "programa de lunes a viernes a las 9:00 abre word"
//       "programa los lunes a las 18:00 abre excel"
//   - Se guardan en %LOCALAPPDATA%\Visor\tareas.json, con lo que sobreviven a un
//     reinicio del programa y de la maquina.
//   - Un hilo propio las revisa cada 15 segundos. Una tarea diaria corre una sola vez
//     al dia, en su minuto; una de cada N minutos respeta su ultima corrida.
//   - "lista las tareas" dice que hay; "borra la tarea <nombre>" la quita; y desde el
//     menu de la bandeja se puede correr cualquiera con un toque.
//   - Todo lo que corre queda en tareas.log con la hora y el resultado.
namespace Visor
{
    static partial class Programa
    {
        public class Tarea
        {
            public string id = "";
            public string nombre = "";
            public string texto = "";
            public int cada_min = 0;
            public string hora = "";
            public int[] dias = new int[0];
            public bool activo = true;
            public string ultima = "";
        }

        internal static class Tareas
        {
            static readonly object candado = new object();
            static List<Tarea> lista = null;

            internal static string Archivo()
            {
                return Path.Combine(Carpeta, "tareas.json");
            }

            internal static string Registro()
            {
                return Path.Combine(Carpeta, "tareas.log");
            }

            internal static void AnotarTarea(string linea)
            {
                try { File.AppendAllText(Registro(), DateTime.Now.ToString("s") + "  " + linea + Environment.NewLine); } catch { }
            }

            internal static List<Tarea> Cargar()
            {
                lock (candado)
                {
                    if (lista != null) return lista;
                    lista = new List<Tarea>();
                    try
                    {
                        string f = Archivo();
                        if (File.Exists(f))
                        {
                            string json = File.ReadAllText(f);
                            if (!string.IsNullOrEmpty(json))
                            {
                                JavaScriptSerializer js = new JavaScriptSerializer();
                                List<Tarea> leidas = js.Deserialize<List<Tarea>>(json);
                                if (leidas != null) lista = leidas;
                            }
                        }
                    }
                    catch (Exception e) { Anotar("tareas: no pude leer tareas.json: " + e.Message); }
                    return lista;
                }
            }

            internal static void Guardar()
            {
                lock (candado)
                {
                    try
                    {
                        JavaScriptSerializer js = new JavaScriptSerializer();
                        File.WriteAllText(Archivo(), js.Serialize(Cargar()));
                    }
                    catch (Exception e) { Anotar("tareas: no pude guardar tareas.json: " + e.Message); }
                }
            }

            internal static void Iniciar()
            {
                try
                {
                    Cargar();
                    Thread h = new Thread(Bucle);
                    h.IsBackground = true;
                    h.Start();
                    Anotar("tareas: " + Cargar().Count + " guardadas");
                }
                catch (Exception e) { Anotar("tareas: no arranco el reloj: " + e.Message); }
            }

            static void Bucle()
            {
                while (true)
                {
                    try
                    {
                        List<Tarea> todas = Cargar();
                        DateTime ahora = DateTime.Now;
                        for (int i = 0; i < todas.Count; i++)
                        {
                            Tarea t = todas[i];
                            if (!Toca(t, ahora)) continue;
                            t.ultima = ahora.ToString("s");
                            Guardar();
                            Correr(t, "reloj");
                        }
                    }
                    catch (Exception e) { AnotarTarea("reloj fallo: " + e.Message); }
                    Thread.Sleep(15000);
                }
            }

            // Decide si a esta tarea le toca en este minuto. Es la regla dura del
            // programador: una diaria no se repite el mismo dia y una de cada N
            // minutos espera su tiempo desde la ultima vez.
            internal static bool Toca(Tarea t, DateTime ahora)
            {
                if (t == null || !t.activo) return false;
                if (t.cada_min > 0)
                {
                    DateTime u;
                    if (string.IsNullOrEmpty(t.ultima) || !DateTime.TryParse(t.ultima, out u)) return true;
                    return (ahora - u).TotalMinutes >= t.cada_min;
                }
                if (!string.IsNullOrEmpty(t.hora))
                {
                    int hh, mm;
                    if (!PartirHora(t.hora, out hh, out mm)) return false;
                    if (ahora.Hour != hh || ahora.Minute != mm) return false;
                    if (t.dias != null && t.dias.Length > 0 && Array.IndexOf(t.dias, (int)ahora.DayOfWeek) < 0) return false;
                    DateTime u;
                    if (!string.IsNullOrEmpty(t.ultima) && DateTime.TryParse(t.ultima, out u))
                    {
                        if (u.Date == ahora.Date && u.Hour == hh && u.Minute == mm) return false;
                    }
                    return true;
                }
                return false;
            }

            internal static bool PartirHora(string hora, out int hh, out int mm)
            {
                hh = 0; mm = 0;
                if (string.IsNullOrEmpty(hora)) return false;
                string[] partes = hora.Split(':');
                if (partes.Length == 0) return false;
                if (!int.TryParse(partes[0], out hh)) return false;
                if (partes.Length > 1 && !int.TryParse(partes[1], out mm)) mm = 0;
                if (hh < 0 || hh > 23 || mm < 0 || mm > 59) return false;
                return true;
            }

            internal static void Correr(Tarea t, string origen)
            {
                if (t == null) return;
                try
                {
                    if (Pausado) { AnotarTarea("en pausa, no corre: " + t.nombre); return; }
                    if (Ocupado) { AnotarTarea("ocupado, se salta esta vuelta: " + t.nombre); return; }
                    AnotarTarea("corre (" + origen + "): " + t.nombre + " -> " + t.texto);
                    AnotarConsola("TAREA " + t.nombre + ": " + t.texto);
                    Thread h = new Thread(delegate()
                    {
                        try
                        {
                            Dictionary<string, object> o = new Dictionary<string, object>();
                            o["id"] = "local";
                            o["prompt"] = t.texto;
                            // Marca de origen: una receta aprendida necesita su propia
                            // aprobacion para correr sola en una tarea programada.
                            o["tarea"] = t.nombre;
                            Plan(o);
                            AnotarTarea("termino: " + t.nombre);
                        }
                        catch (Exception e) { AnotarTarea("fallo " + t.nombre + ": " + e.Message); }
                    });
                    h.IsBackground = true;
                    h.Start();
                }
                catch (Exception e) { AnotarTarea("no pude correr " + t.nombre + ": " + e.Message); }
            }

            // Acciones con las que el portal puede pedir correr una tarea. Se aceptan varios
            // nombres porque el portal y el agente no se despliegan siempre a la vez.
            internal static bool EsAccionDeTarea(string accion)
            {
                if (accion == null) return false;
                string a = accion.Trim().ToLowerInvariant();
                // "ejecutar" a secas NO entra: puede ser otra cosa y desviarla a las tareas
                // seria peor que no hacer nada. Si el portal usa ese nombre, la bitacora lo
                // dira ("ORDEN accion desconocida: ejecutar") y se anade con el dato delante.
                return a == "tarea" || a == "ejecutar_tarea" || a == "correr_tarea" || a == "run_task";
            }

            internal static bool AccionConocida(string accion)
            {
                if (accion == null) return false;
                string a = accion.Trim().ToLowerInvariant();
                if (a.Length == 0) return true;
                if (a == "capturar" || a == "actualizar" || a == "prueba" || a == "vivo" || a == "escucha"
                    || a == "prueba_movimiento" || a == "palabra") return true;
                // "plan" es la accion de siempre (una orden con objetivo y pasos): no estaba en
                // la lista y el registro decia "ORDEN accion desconocida: plan" en cada orden,
                // aunque el planificador la ejecutaba igual. Eso mandaba a buscar un fallo que
                // no existia.
                if (a == "plan" || a == "orden" || a == "objetivo" || a == "instalar_vnc" || a == "actualizar_portal" || a == "reiniciar_portal" || a == "subir_archivos") return true;
                if (EsAccionDeTarea(a)) return true;
                try { if (AccionDeVoz(a)) return true; } catch { }
                return false;
            }

            // El nombre de la tarea puede venir en "tarea", en "nombre" o en el prompt.
            internal static string NombreDeTareaDeLaOrden(Dictionary<string, object> orden)
            {
                if (orden == null) return "";
                string[] llaves = new string[] { "tarea", "nombre", "task", "prompt", "texto" };
                for (int i = 0; i < llaves.Length; i++)
                {
                    object v;
                    if (orden.TryGetValue(llaves[i], out v) && v != null)
                    {
                        string s = Convert.ToString(v).Trim();
                        if (s.Length > 0) return s;
                    }
                }
                return "";
            }

            internal static void CorrerTareaDelPortal(Dictionary<string, object> orden)
            {
                string idOrden = Str(orden, "id");
                string nombre = NombreDeTareaDeLaOrden(orden);
                if (nombre.Length == 0)
                {
                    AnotarConsola("TAREA el portal pidio ejecutar una tarea sin nombre");
                    if (idOrden != "local") Paso(idOrden, 1, 1, "El portal pidio ejecutar una tarea pero la orden no trae el nombre. No ejecute nada.", "error", true, null);
                    return;
                }
                Tarea t = PorNombre(nombre);
                if (t == null)
                {
                    string hay = string.Join(", ", Cargar().ConvertAll(delegate(Tarea x) { return x.nombre; }).ToArray());
                    AnotarConsola("TAREA no encontre \"" + nombre + "\"; hay: " + (hay.Length == 0 ? "ninguna" : hay));
                    if (idOrden != "local") Paso(idOrden, 1, 1, "No tengo una tarea que se llame \"" + nombre + "\". Las que hay: " + (hay.Length == 0 ? "ninguna" : hay), "error", true, null);
                    return;
                }
                AnotarConsola("TAREA el portal pide ejecutar \"" + t.nombre + "\" (" + t.texto + ")");
                if (idOrden != "local") Paso(idOrden, 1, 2, "Ejecuto la tarea \"" + t.nombre + "\": " + t.texto, "ok", false, null);
                Correr(t, "portal");
                if (idOrden != "local") Paso(idOrden, 2, 2, "Tarea \"" + t.nombre + "\" lanzada", "ok", true, null);
            }

            internal static string Lista()
            {
                List<Tarea> todas = Cargar();
                if (todas.Count == 0) return "no hay tareas programadas";
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < todas.Count; i++)
                {
                    Tarea t = todas[i];
                    if (sb.Length > 0) sb.Append("; ");
                    sb.Append(t.nombre).Append(": ").Append(t.texto).Append(" (");
                    if (t.cada_min > 0) sb.Append("cada ").Append(t.cada_min).Append(" min");
                    else sb.Append("a las ").Append(t.hora).Append(t.dias != null && t.dias.Length > 0 ? (" " + DiasTexto(t.dias)) : " todos los dias");
                    sb.Append(t.activo ? "" : ", en pausa").Append(")");
                }
                return sb.ToString();
            }

            internal static string DiasTexto(int[] dias)
            {
                string[] nombres = new string[] { "domingo", "lunes", "martes", "miercoles", "jueves", "viernes", "sabado" };
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < dias.Length; i++)
                {
                    int d = dias[i];
                    if (d < 0 || d > 6) continue;
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(nombres[d]);
                }
                return sb.ToString();
            }

            internal static Tarea PorNombre(string nombre)
            {
                if (string.IsNullOrEmpty(nombre)) return null;
                string n = LimpiarDictado(nombre);
                List<Tarea> todas = Cargar();
                for (int i = 0; i < todas.Count; i++)
                {
                    if (LimpiarDictado(todas[i].nombre) == n) return todas[i];
                }
                for (int i = 0; i < todas.Count; i++)
                {
                    if (LimpiarDictado(todas[i].nombre).IndexOf(n) >= 0) return todas[i];
                }
                return null;
            }

            internal static List<string> Nombres()
            {
                List<string> r = new List<string>();
                List<Tarea> todas = Cargar();
                for (int i = 0; i < todas.Count; i++) r.Add(todas[i].nombre);
                return r;
            }

            internal static bool Borrar(string nombre, out string respuesta)
            {
                Tarea t = PorNombre(nombre);
                if (t == null) { respuesta = "no encontre una tarea que se llame \"" + nombre + "\""; return true; }
                Cargar().Remove(t);
                Guardar();
                respuesta = "borre la tarea " + t.nombre;
                AnotarTarea("borrada: " + t.nombre);
                return true;
            }

            // ---------- reconocer la orden de programar ----------

            internal static bool IntentarOrden(string texto, out string respuesta)
            {
                respuesta = "";
                string t = LimpiarDictado(texto);
                if (t.Length == 0) return false;

                if (t.StartsWith("programa ") || t.StartsWith("programar ") || t.StartsWith("agenda ") || t.StartsWith("agendar "))
                {
                    string resto = t.Substring(t.IndexOf(' ') + 1).Trim();
                    return Programar(resto, out respuesta);
                }
                if (t == "lista las tareas" || t == "lista mis tareas" || t == "que tareas tengo" || t == "lista de tareas" || t == "mis tareas")
                {
                    respuesta = Lista();
                    return true;
                }
                if (t.StartsWith("borra la tarea ") || t.StartsWith("borrar la tarea ") || t.StartsWith("quita la tarea "))
                {
                    string nombre = t.Substring(t.IndexOf("tarea ") + 6).Trim();
                    return Borrar(nombre, out respuesta);
                }
                if (t.StartsWith("corre la tarea ") || t.StartsWith("ejecuta la tarea "))
                {
                    string nombre = t.Substring(t.IndexOf("tarea ") + 6).Trim();
                    Tarea x = PorNombre(nombre);
                    if (x == null) { respuesta = "no encontre una tarea que se llame \"" + nombre + "\""; return true; }
                    Correr(x, "a mano");
                    respuesta = "corri la tarea " + x.nombre;
                    return true;
                }
                return false;
            }

            // "cada 30 minutos abre word" / "a las 8:30 abre word" /
            // "de lunes a viernes a las 9 abre word" / "los lunes a las 18:00 abre excel"
            internal static bool Programar(string resto, out string respuesta)
            {
                respuesta = "";
                string r = resto.Trim();
                if (r.Length == 0) { respuesta = "me falta la orden que quieres programar"; return true; }

                int[] dias = new int[0];
                int cada = 0;
                string hora = "";

                if (r.StartsWith("cada "))
                {
                    r = r.Substring(5).Trim();
                    int i = 0;
                    while (i < r.Length && r[i] >= '0' && r[i] <= '9') i++;
                    if (i == 0) { respuesta = "despues de \"cada\" me falta un numero"; return true; }
                    int n = 0;
                    if (!int.TryParse(r.Substring(0, i), out n) || n <= 0) { respuesta = "el numero de \"cada\" no me sirve"; return true; }
                    string restoNum = r.Substring(i).Trim();
                    if (restoNum.StartsWith("hora")) { cada = n * 60; restoNum = restoNum.Substring(4).Trim(); }
                    else if (restoNum.StartsWith("minuto")) { cada = n; restoNum = restoNum.Substring(6).Trim(); }
                    else { respuesta = "despues del numero esperaba minutos u horas"; return true; }
                    if (restoNum.StartsWith("s ")) restoNum = restoNum.Substring(2).Trim();
                    r = restoNum;
                    if (cada < 1) cada = 1;
                }
                else
                {
                    // dias
                    string[] nombres = new string[] { "domingo", "lunes", "martes", "miercoles", "jueves", "viernes", "sabado" };
                    if (r.StartsWith("todos los dias ")) r = r.Substring("todos los dias ".Length).Trim();
                    else if (r.StartsWith("de lunes a viernes ")) { dias = new int[] { 1, 2, 3, 4, 5 }; r = r.Substring("de lunes a viernes ".Length).Trim(); }
                    else if (r.StartsWith("de lunes a sabado ")) { dias = new int[] { 1, 2, 3, 4, 5, 6 }; r = r.Substring("de lunes a sabado ".Length).Trim(); }
                    else
                    {
                        for (int d = 0; d < 7; d++)
                        {
                            string pref = (d == 0 || d == 6 ? "los " : "los ") + nombres[d] + " ";
                            if (r.StartsWith(pref)) { dias = new int[] { d }; r = r.Substring(pref.Length).Trim(); break; }
                        }
                    }
                    // hora: "a las 8" / "a las 8:30" / "a la 1"
                    if (r.StartsWith("a las ")) r = r.Substring(6).Trim();
                    else if (r.StartsWith("a la ")) r = r.Substring(5).Trim();
                    int j = 0;
                    while (j < r.Length && r[j] >= '0' && r[j] <= '9') j++;
                    if (j == 0) { respuesta = "me falta la hora, por ejemplo \"a las 8:30\""; return true; }
                    int hh = 0;
                    if (!int.TryParse(r.Substring(0, j), out hh)) { respuesta = "la hora no me sirve"; return true; }
                    int mm = 0;
                    string restoHora = r.Substring(j).Trim();
                    if (restoHora.StartsWith(":"))
                    {
                        restoHora = restoHora.Substring(1).Trim();
                        int k = 0;
                        while (k < restoHora.Length && restoHora[k] >= '0' && restoHora[k] <= '9') k++;
                        if (k > 0) int.TryParse(restoHora.Substring(0, k), out mm);
                        restoHora = restoHora.Substring(k).Trim();
                    }
                    if (hh < 0 || hh > 23 || mm < 0 || mm > 59) { respuesta = "la hora tiene que estar entre 0 y 23"; return true; }
                    hora = hh.ToString("00") + ":" + mm.ToString("00");
                    r = restoHora;
                }

                string orden = r.Trim();
                if (orden.Length == 0) { respuesta = "me falta la orden que quieres programar"; return true; }

                Tarea t = new Tarea();
                t.id = DateTime.Now.ToString("yyyyMMddHHmmss") + "-" + (Cargar().Count + 1);
                t.nombre = orden.Length > 40 ? orden.Substring(0, 40) : orden;
                t.texto = orden;
                t.cada_min = cada;
                t.hora = hora;
                t.dias = dias;
                t.activo = true;
                t.ultima = "";
                Cargar().Add(t);
                Guardar();
                AnotarTarea("creada: " + t.nombre + " -> " + t.texto + (cada > 0 ? (" cada " + cada + " min") : (" a las " + hora)));
                respuesta = "programe \"" + t.texto + "\" " + (cada > 0 ? ("cada " + cada + " minutos") : ("a las " + hora + (dias.Length > 0 ? (" los " + DiasTexto(dias)) : " todos los dias")));
                return true;
            }
        }

        // ---------- prueba sin reloj real ----------

        internal static int PruebaTareas()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA TAREAS " + DateTime.Now.ToString("s"));
            string previo = null;
            string archivo = Tareas.Archivo();
            try { if (File.Exists(archivo)) previo = File.ReadAllText(archivo); } catch { }
            try
            {
                // Se trabaja sobre una lista vacia en memoria para no tocar las del usuario.
                File.WriteAllText(archivo, "[]");
                typeof(Tareas).GetField("lista", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);

                // 1. reconocer la orden de programar
                fallos += ProbarProgramar(sb, "programa cada 30 minutos abre word", true, "abre word", 30, "");
                fallos += ProbarProgramar(sb, "programa cada 2 horas abre excel", true, "abre excel", 120, "");
                fallos += ProbarProgramar(sb, "programa a las 8:30 abre word", true, "abre word", 0, "08:30");
                fallos += ProbarProgramar(sb, "programa todos los dias a las 7 abre configuracion", true, "abre configuracion", 0, "07:00");
                fallos += ProbarProgramar(sb, "programa de lunes a viernes a las 9 abre word", true, "abre word", 0, "09:00");
                fallos += ProbarProgramar(sb, "programa los lunes a las 18:15 abre excel", true, "abre excel", 0, "18:15");

                // 1b. lo guardado se vuelve a leer igual: el archivo es la memoria
                Tareas.Guardar();
                int cuantas = Tareas.Cargar().Count;
                typeof(Tareas).GetField("lista", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
                List<Tarea> releidas = Tareas.Cargar();
                bool iguales = releidas.Count == cuantas && cuantas > 0;
                if (iguales)
                {
                    Tarea r0 = releidas[0];
                    iguales = r0.texto.Length > 0 && r0.nombre.Length > 0 && r0.activo;
                }
                sb.AppendLine((iguales ? "ok   " : "FALLO") + "  guardar y volver a leer: " + releidas.Count + " de " + cuantas);
                if (!iguales) fallos++;

                // 2. una diaria corre una sola vez al dia, en su minuto
                Tarea d = new Tarea();
                d.nombre = "diaria"; d.texto = "abre word"; d.hora = "08:30"; d.activo = true;
                bool a = Tareas.Toca(d, new DateTime(2026, 12, 19, 8, 30, 5));
                d.ultima = new DateTime(2026, 12, 19, 8, 30, 5).ToString("s");
                bool b = Tareas.Toca(d, new DateTime(2026, 12, 19, 8, 30, 40));
                bool c = Tareas.Toca(d, new DateTime(2026, 12, 20, 8, 30, 2));
                bool fuera = Tareas.Toca(d, new DateTime(2026, 12, 19, 8, 31, 0));
                sb.AppendLine((a && !b && c && !fuera ? "ok   " : "FALLO") + "  diaria: primera vez=" + a + " mismo minuto=" + b + " dia siguiente=" + c + " otro minuto=" + fuera);
                if (!(a && !b && c && !fuera)) fallos++;

                // 3. una de cada 15 minutos respeta su ultima corrida
                Tarea n = new Tarea();
                n.nombre = "cada15"; n.texto = "abre word"; n.cada_min = 15; n.activo = true;
                bool primera = Tareas.Toca(n, new DateTime(2026, 12, 19, 10, 0, 0));
                n.ultima = new DateTime(2026, 12, 19, 10, 0, 0).ToString("s");
                bool antes = Tareas.Toca(n, new DateTime(2026, 12, 19, 10, 14, 0));
                bool despues = Tareas.Toca(n, new DateTime(2026, 12, 19, 10, 15, 0));
                sb.AppendLine((primera && !antes && despues ? "ok   " : "FALLO") + "  cada 15: primera=" + primera + " a los 14 min=" + antes + " a los 15 min=" + despues);
                if (!(primera && !antes && despues)) fallos++;

                // 4. los dias: un lunes programado no corre en domingo
                Tarea l = new Tarea();
                l.nombre = "lunes"; l.texto = "abre word"; l.hora = "09:00"; l.dias = new int[] { 1 }; l.activo = true;
                bool lunes = Tareas.Toca(l, new DateTime(2026, 12, 21, 9, 0, 10));
                bool domingo = Tareas.Toca(l, new DateTime(2026, 12, 20, 9, 0, 10));
                sb.AppendLine((lunes && !domingo ? "ok   " : "FALLO") + "  dias: lunes=" + lunes + " domingo=" + domingo);
                if (!(lunes && !domingo)) fallos++;

                // 5. lo que no es una orden de tareas no se toca
                string resp = "";
                bool toca = Tareas.IntentarOrden("abre word", out resp);
                sb.AppendLine((!toca ? "ok   " : "FALLO") + "  \"abre word\" no se toma como tarea");
                if (toca) fallos++;

                sb.AppendLine(fallos == 0 ? "PRUEBA TAREAS OK" : ("PRUEBA TAREAS FALLOS " + fallos));
            }
            catch (Exception e)
            {
                sb.AppendLine("FALLO la prueba de tareas: " + e.Message);
                fallos++;
            }
            finally
            {
                try
                {
                    if (previo != null) File.WriteAllText(archivo, previo); else if (File.Exists(archivo)) File.Delete(archivo);
                    typeof(Tareas).GetField("lista", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
                }
                catch { }
            }
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-tareas.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        static int ProbarProgramar(StringBuilder sb, string frase, bool debeTomar, string ordenEsperada, int cadaEsperado, string horaEsperada)
        {
            string resp = "";
            bool tomo = Tareas.IntentarOrden(frase, out resp);
            Tarea ultima = null;
            List<Tarea> todas = Tareas.Cargar();
            if (todas.Count > 0) ultima = todas[todas.Count - 1];
            bool ok = tomo == debeTomar;
            if (ok && debeTomar && ultima != null)
            {
                ok = ultima.texto == ordenEsperada && ultima.cada_min == cadaEsperado && ultima.hora == horaEsperada;
            }
            sb.AppendLine((ok ? "ok   " : "FALLO") + "  programar \"" + frase + "\" -> " + (ultima == null ? "(nada)" : ("texto=\"" + ultima.texto + "\" cada=" + ultima.cada_min + " hora=\"" + ultima.hora + "\" dias=" + (ultima.dias == null ? 0 : ultima.dias.Length))) + " | " + resp);
            return ok ? 0 : 1;
        }
    }
}
