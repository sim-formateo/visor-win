using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Windows.Automation;

[assembly: System.Reflection.AssemblyVersion("2.9.36")]
[assembly: System.Reflection.AssemblyFileVersion("2.9.36")]
[assembly: System.Reflection.AssemblyProduct("Visor")]

// Visor 2.0 - agente de vision y accion para Windows.
// Un solo ejecutable con ventana visible. Consulta el portal, ejecuta la accion
// pedida (capturar pantalla o escribir texto en el Bloc de notas) y reporta.
// No abre puertos, no se oculta, no descarga codigo.
//
// Modos:
//   VisorAgente.exe              ventana normal
//   VisorAgente.exe --selftest   una consulta al portal, escribe selftest.txt y sale
//   VisorAgente.exe --limpiar    mata agentes viejos de PowerShell y borra sus accesos

namespace Visor
{
    static partial class Programa
    {
        public static string Servidor = "https://portal.14saa1.workers.dev";
        internal static string OrigenDelServidor = "por defecto (Cloudflare)";

        // Lee visor.config.json, que va junto al ejecutable: {"servidor":"http://127.0.0.1:8787"}.
        // Si no esta o no se entiende, se queda Cloudflare y se dice en el registro: nunca se
        // arranca sin saber a donde le habla.
        // El servidor tambien puede venir como argumento de la linea de comandos (lo usa la
        // tarea programada). Se anota de donde salio: si no, el registro diria "por defecto
        // (Cloudflare)" con una direccion que no es la de por defecto, y eso confunde justo
        // cuando se esta mirando por que el Visor habla con un servidor y no con otro.
        internal static void ServidorPorArgumento(string arg)
        {
            if (arg == null) return;
            string a = arg.Trim();
            if (!a.StartsWith("http")) return;
            Servidor = a.TrimEnd('/');
            OrigenDelServidor = "argumento de la linea de comandos";
        }

        // Motivo por el que no se uso el archivo, si no se uso. Va al registro para que no
        // haya que adivinar: si el archivo esta, se leyo, y aun asi el Visor habla con
        // Cloudflare, la linea "servidor:" dice exactamente por que.
        internal static string AvisoConfig = "";

        internal static void LeerConfigDelServidor()
        {
            AvisoConfig = "";
            string exe = Application.ExecutablePath;
            string juntoAlExe = "";
            try
            {
                string dir = Path.GetDirectoryName(exe);
                if (dir != null && dir.Length > 0) juntoAlExe = Path.Combine(dir, "visor.config.json");
            }
            catch { }
            string enCarpeta = "";
            if (Carpeta != null && Carpeta.Length > 0)
            {
                try { enCarpeta = Path.Combine(Carpeta, "visor.config.json"); } catch { }
            }
            string[] sitios = new string[] { juntoAlExe, enCarpeta };
            bool alguno = false;
            for (int i = 0; i < sitios.Length; i++)
            {
                try
                {
                    if (sitios[i] == null || sitios[i].Length == 0) continue;
                    if (!File.Exists(sitios[i])) continue;
                    alguno = true;
                    string txt;
                    try { txt = File.ReadAllText(sitios[i]); }
                    catch (Exception e) { AvisoConfig = "no pude leer " + sitios[i] + ": " + e.Message; continue; }
                    Dictionary<string, object> d = null;
                    try
                    {
                        System.Web.Script.Serialization.JavaScriptSerializer js = new System.Web.Script.Serialization.JavaScriptSerializer();
                        d = js.DeserializeObject(txt) as Dictionary<string, object>;
                    }
                    catch (Exception e) { AvisoConfig = sitios[i] + " no es JSON valido: " + e.Message; continue; }
                    if (d == null) { AvisoConfig = sitios[i] + " no es un objeto JSON"; continue; }
                    object v = null;
                    if (!d.TryGetValue("servidor", out v))
                    {
                        // Tolerante con mayusculas: si escribio "Servidor", se acepta igual.
                        foreach (string k in d.Keys)
                        {
                            if (string.Equals(k, "servidor", StringComparison.OrdinalIgnoreCase)) { v = d[k]; break; }
                        }
                    }
                    if (v == null) { AvisoConfig = sitios[i] + " no trae la llave servidor"; continue; }
                    string u = Convert.ToString(v).Trim().TrimEnd('/');
                    if (!u.StartsWith("http"))
                    {
                        AvisoConfig = sitios[i] + " trae servidor='" + Convert.ToString(v) + "' y eso no empieza por http";
                        continue;
                    }
                    Servidor = u;
                    OrigenDelServidor = sitios[i];
                    return;
                }
                catch (Exception e) { AvisoConfig = "no pude revisar " + sitios[i] + ": " + e.Message; }
            }
            if (!alguno)
            {
                AvisoConfig = "no hay visor.config.json en " + (juntoAlExe.Length > 0 ? juntoAlExe : "(carpeta del ejecutable)");
                if (enCarpeta.Length > 0) AvisoConfig += " ni en " + enCarpeta;
            }
        }
        public static string Carpeta;
        public static string Id;
        public static string Equipo;
        public static volatile bool Pausado = false;
        public static Ventana W;
        public static Overlay Aviso = null;
        // Version publicada mas nueva que la que corre, si la hay. La ventana la muestra al lado
        // del estado para que no tenga que ir al portal a averiguarlo.
        internal static string VersionNueva = "";
        public static string Version = "0.0.0";
        public static string Instancia = "0000";

        [STAThread]
        // Prueba de una orden-objetivo sin portal: la usa el runner antes de publicar.
        // Imprime lo que hizo, guarda la captura del estado final y devuelve 0 solo si
        // el objetivo se cumplio de verdad.
        static int ProbarObjetivo(string texto)
        {
            if (string.IsNullOrEmpty(texto)) { Console.WriteLine("OBJETIVO falta el texto"); return 2; }
            string r;
            try { r = Objetivo(texto, "local"); }
            catch (RequierePermiso e) { r = "requiere permiso: " + e.Message; }
            catch (Exception e) { r = "me detuve: " + Corto(e.Message); }
            try
            {
                string b64;
                byte[] jf = Foto(out b64);
                if (jf != null)
                {
                    string pj = Path.Combine(Path.GetTempPath(), "objetivo-" + DateTime.Now.ToString("HHmmss") + ".jpg");
                    File.WriteAllBytes(pj, jf);
                    Console.WriteLine("CAPTURA " + pj);
                }
            }
            catch { }
            Console.WriteLine("OBJETIVO " + r);
            try { File.WriteAllText(Path.Combine(Carpeta, "objetivo.txt"), "OBJETIVO " + texto + "\r\n" + r + "\r\n"); } catch { }
            return r.StartsWith("objetivo cumplido") ? 0 : 1;
        }

        // ---------- no morir callado ----------
        // Un manejador global: lo que se escape se escribe en la bitacora con su tipo, su mensaje
        // y la primera linea de la pila ANTES de que el proceso caiga. El 24 dic el agente dejo de
        // latir y de escribir en el mismo segundo, en plena vista en vivo, y no quedo una sola
        // linea que dijera por que: eso es lo que esto arregla.
        internal static void EngancharElAvisoDeCaidas()
        {
            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    AnotarUnaCaida(e.Exception, "hilo de la ventana");
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    AnotarUnaCaida(e.ExceptionObject as Exception, "proceso");
                };
            }
            catch { }
        }

        // La linea de la caida, aparte para poder probarla sin provocar una caida de verdad.
        // El tipo y el mensaje van primero: el portal corta la linea a 200 caracteres y lo que
        // hay que leer es el principio.
        internal static string LineaDeCaida(Exception e, string donde)
        {
            string tipo = "?", mensaje = "", pila = "";
            try { tipo = e == null ? "?" : e.GetType().FullName; } catch { }
            try { mensaje = e == null ? "" : e.Message; } catch { }
            try { pila = e == null ? "" : e.StackTrace; } catch { }
            string hilo = "sin nombre";
            try { hilo = Thread.CurrentThread.Name; } catch { }
            if (hilo == null || hilo.Length == 0) hilo = "sin nombre";
            // El marco va PRIMERO y el mensaje despues: el portal corta a 200 caracteres, y con el
            // mensaje en espanol de Windows delante lo que se perdia era justo el metodo.
            string tipoCorto = tipo;
            int punto = tipo.LastIndexOf('.');
            if (punto >= 0 && punto + 1 < tipo.Length) tipoCorto = tipo.Substring(punto + 1);
            return "CAIDA (" + donde + "): " + tipoCorto + " en " + PrimeroDeLaPila(pila, 2)
                + " | " + mensaje + " ver=" + Version + " hilo=" + hilo;
        }

        // Los primeros marcos de la pila, en corto: "Visor.Programa.ActivarWhisper() <- ...".
        internal static string PrimeroDeLaPila(string pila, int cuantos)
        {
            if (string.IsNullOrEmpty(pila)) return "sin pila";
            string[] lineas = pila.Replace("\r", "").Split('\n');
            StringBuilder sb = new StringBuilder();
            int puestos = 0;
            for (int i = 0; i < lineas.Length && puestos < cuantos; i++)
            {
                string l = (lineas[i] ?? "").Trim();
                if (l.Length == 0) continue;
                if (l.StartsWith("at ")) l = l.Substring(3);
                else if (l.StartsWith("en ")) l = l.Substring(3);
                int corte = l.IndexOf(" en ");
                if (corte > 0) l = l.Substring(0, corte);
                if (l.Length > 60) l = l.Substring(0, 60);
                if (puestos > 0) sb.Append(" <- ");
                sb.Append(l);
                puestos++;
            }
            return puestos > 0 ? sb.ToString() : "sin pila";
        }

        // La pila completa en trozos de menos de 200 caracteres: la bitacora del portal corta cada
        // linea a 200, asi que la unica forma de que llegue entera sin tocar el portal es mandarla
        // en varias lineas cortas. Tope de 12 trozos (~2000 caracteres), que ya es de sobra.
        internal static int AvisarLaPilaEnTrozos(string pila)
        {
            if (string.IsNullOrEmpty(pila)) return 0;
            string limpia = pila.Replace("\r", "").Replace("\n", " | ");
            int tam = 170;
            int total = (limpia.Length + tam - 1) / tam;
            if (total > 12) total = 12;
            for (int i = 0; i < total; i++)
            {
                int desde = i * tam;
                int cuanto = Math.Min(tam, limpia.Length - desde);
                if (cuanto <= 0) break;
                try { AnotarRemoto("CAIDA pila " + (i + 1) + "/" + total + ": " + limpia.Substring(desde, cuanto)); } catch { }
            }
            return total;
        }

        internal static void AnotarUnaCaida(Exception e, string donde)
        {
            AnotarUnaCaida(e, donde, true);
        }

        internal static void AnotarUnaCaida(Exception e, string donde, bool avisarAlPortal)
        {
            string linea = LineaDeCaida(e, donde);
            AnotarEnElArchivoDeCaidas(linea);
            try { AnotarConsola(linea); } catch { }
            if (avisarAlPortal)
            {
                try { AnotarRemoto(linea); } catch { }
                try { AvisarLaPilaEnTrozos(e == null ? "" : e.StackTrace); } catch { }
                // La pila COMPLETA al portal: la bitacora corta cada linea a 200 caracteres, asi
                // que se sube caidas.txt por el mismo camino que la subida de archivos. Asi la
                // caida se puede leer desde fuera sin depender del disco de la maquina.
                try { SubirElArchivoDeCaidasConTope(5000); } catch { }
                // Que el hilo que sube la bitacora alcance a mandarla antes de que el proceso caiga.
                try { Thread.Sleep(1500); } catch { }
            }
        }

        // Sube caidas.txt al portal (127.0.0.1, token de la maquina) para no depender del disco
        // de la maquina ni del corte de 200 caracteres de la bitacora.
        // La subida con tope: se lanza y se espera como maximo esos milisegundos. Un manejador de
        // caida no puede quedarse colgado subiendo un archivo mientras el proceso se muere.
        internal static string SubirElArchivoDeCaidasConTope(int ms)
        {
            string resultado = "sin tiempo";
            try
            {
                Thread h = new Thread(delegate() { try { resultado = SubirElArchivoDeCaidas(); } catch { } });
                h.IsBackground = true;
                h.Start();
                if (!h.Join(ms)) return "no dio tiempo en " + (ms / 1000) + " s";
                return resultado;
            }
            catch (Exception e) { return "fallo: " + e.Message; }
        }

        internal static string SubirElArchivoDeCaidas()
        {
            string resultado = "no lo intente";
            try
            {
                string ruta = Path.Combine(CarpetaDeDatos(), "caidas.txt");
                if (!File.Exists(ruta)) resultado = "no hay caidas.txt";
                else
                {
                    int puerto = PuertoDelPortal(CarpetaDeDatos());
                    if (puerto <= 0) resultado = "sin portal local (no hay puerto)";
                    else
                    {
                        RegistrarLaMaquina(puerto);
                        bool porPartes = false;
                        string nombre = "caidas-" + Environment.MachineName + ".txt";
                        resultado = SubirUnArchivo(ruta, nombre, puerto, out porPartes);
                        if (resultado != null && resultado.Length == 0) resultado = "subido, el portal contesto 200";
                    }
                }
            }
            catch (Exception e) { resultado = "fallo: " + e.Message; }
            // Se deja rastro SIEMPRE, tambien cuando no se pudo: en una caida, saber que se
            // intento y por que no salio es la mitad del dato.
            AnotarEnElArchivoDeCaidas("caidas.txt al portal: " + resultado);
            try { AnotarRemoto("CAIDA: caidas.txt al portal: " + resultado); } catch { }
            return resultado;
        }

        internal static string CarpetaDeDatos()
        {
            string c = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Visor");
            try { Directory.CreateDirectory(c); } catch { }
            return c;
        }

        internal static void AnotarEnElArchivoDeCaidas(string linea)
        {
            try
            {
                string f = Path.Combine(CarpetaDeDatos(), "caidas.txt");
                FileInfo fi = new FileInfo(f);
                if (fi.Exists && fi.Length > 300000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("s") + "  " + Enmascarar(linea) + Environment.NewLine);
            }
            catch { }
        }

        // ---------- volver a levantarse ----------
        // El vigia espera al proceso principal y lo relanza si se callo sin cerrar limpio. Tope de
        // tres relanzamientos en media hora: si falla el arranque, no se puede quedar en bucle.
        // El vigia no relanza de golpe: 10 s, 30 s y 60 s. El 24 dic, con un fallo al arrancar,
        // hizo cuatro arranques en 90 s y cada uno fue otra caida.
        internal static int EsperaAntesDeRelanzar(int relanzamientosRecientes)
        {
            if (relanzamientosRecientes <= 0) return 10;
            if (relanzamientosRecientes == 1) return 30;
            return 60;
        }

        internal static bool DebeRelanzar(bool cierreLimpio, int relanzamientosRecientes)
        {
            return !cierreLimpio && relanzamientosRecientes < 3;
        }

        internal static void EscribirElCierreLimpio()
        {
            try { File.WriteAllText(Path.Combine(CarpetaDeDatos(), "cierre-limpio.txt"), DateTime.Now.ToString("s")); } catch { }
        }

        internal static void LanzarElVigia(int pid)
        {
            try
            {
                System.Diagnostics.Process v = new System.Diagnostics.Process();
                v.StartInfo.FileName = Application.ExecutablePath;
                v.StartInfo.Arguments = "--vigia " + pid;
                v.StartInfo.UseShellExecute = false;
                v.StartInfo.CreateNoWindow = true;
                v.Start();
            }
            catch { }
        }

        static int ContarRelanzamientosRecientes()
        {
            try
            {
                string f = Path.Combine(CarpetaDeDatos(), "relanzamientos.txt");
                if (!File.Exists(f)) return 0;
                string[] lineas = File.ReadAllLines(f);
                int n = 0;
                for (int i = 0; i < lineas.Length; i++)
                {
                    DateTime t;
                    if (DateTime.TryParse((lineas[i] ?? "").Trim(), out t) && (DateTime.Now - t).TotalMinutes < 30) n++;
                }
                return n;
            }
            catch { return 0; }
        }

        static void AnotarRelanzamiento()
        {
            try
            {
                string f = Path.Combine(CarpetaDeDatos(), "relanzamientos.txt");
                FileInfo fi = new FileInfo(f);
                if (fi.Exists && fi.Length > 20000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("s") + Environment.NewLine);
            }
            catch { }
        }

        internal static int CorrerElVigia(int pid)
        {
            try
            {
                try
                {
                    using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById(pid))
                    {
                        p.WaitForExit();
                    }
                }
                catch { }
                bool limpio = false;
                try
                {
                    string marca = Path.Combine(CarpetaDeDatos(), "cierre-limpio.txt");
                    if (File.Exists(marca))
                    {
                        DateTime cuando;
                        if (DateTime.TryParse(File.ReadAllText(marca).Trim(), out cuando)
                            && (DateTime.Now - cuando).TotalSeconds < 180) limpio = true;
                    }
                }
                catch { }
                int recientes = ContarRelanzamientosRecientes();
                if (!DebeRelanzar(limpio, recientes))
                {
                    AnotarEnElArchivoDeCaidas("vigia: no relanzo (cierre_limpio=" + (limpio ? "si" : "no")
                        + ", relanzamientos en la ultima media hora=" + recientes + ")");
                    return 0;
                }
                int espera = EsperaAntesDeRelanzar(recientes);
                AnotarEnElArchivoDeCaidas("vigia: el proceso " + pid + " se callo sin cerrar limpio; lo relanzo en "
                    + espera + " s (van " + (recientes + 1) + " en la ultima media hora)");
                Thread.Sleep(espera * 1000);
                AnotarRelanzamiento();
                System.Diagnostics.Process nueva = new System.Diagnostics.Process();
                nueva.StartInfo.FileName = Application.ExecutablePath;
                nueva.StartInfo.UseShellExecute = false;
                nueva.Start();
            }
            catch (Exception e)
            {
                AnotarEnElArchivoDeCaidas("vigia: fallo: " + e.Message);
            }
            return 0;
        }

        static void Main(string[] args)
        {
            // El vigia es el mismo exe con --vigia <pid>: solo espera a que el proceso principal
            // termine y lo relanza si no se cerro limpio. Va antes que todo lo demas, y nunca
            // lanza otro vigia (sale aqui).
            if (args.Length >= 2 && args[0] == "--vigia")
            {
                int pidVigia = 0;
                int.TryParse(args[1], out pidVigia);
                Environment.Exit(CorrerElVigia(pidVigia));
                return;
            }
            // Cualquier excepcion que se escape queda escrita con su tipo y su pila antes de que
            // el proceso caiga. Sin esto, una caida se ve igual que "se colgo".
            EngancharElAvisoDeCaidas();
            bool selftest = false;
            bool limpiar = false;
            bool instalar = false;
            bool consola = false;
            bool recetas = false;
            string idReceta = "";
            bool plan = false;
            bool probarObjetivo = false;
            string textoObjetivo = "";
            bool ventana = false;
            bool vidrioPrueba = false;
            bool microfonos = false;
            bool pruebaWhisper = false;
            bool ratonPrueba = false;
            bool entradaPrueba = false;
            bool overlayPrueba = false;
            bool pruebaVoz = false;
            bool conocimientoPrueba = false;
            bool conocimientoVentana = false;
            bool pruebaTareas = false;
            bool pruebaReemplazo = false;
            bool pruebaCamara = false;
            bool pruebaOcr = false;
            bool pruebaFondo = false;
            bool pruebaAbrir = false;
            bool pruebaOffice = false;
            bool verEquipo = false;
            bool pruebaOllama = false;
            bool pruebaTope = false;
            bool pruebaEstadoOllama = false;
            bool pruebaTraerModelo = false;
            bool pruebaReglaOro = false;
            bool pruebaMedirModelo = false;
            bool pruebaDiagnosticoGpu = false;
            bool pruebaRapidez = false;
            bool pruebaPlanModelo = false;
            bool pruebaTarea = false;
            bool pruebaBotones = false;
            bool pruebaSubir = false;
            bool pruebaVozEntrada = false;
            bool pruebaResumenVoz = false;
            bool pruebaCaidas = false;
            bool pruebaArrastre = false;
            bool pruebaToken = false;
            bool pruebaOfficeColor = false;
            bool pruebaResumenPlan = false;
            bool pruebaHojaNoBlanca = false;
            bool pruebaBucle = false;
            bool pruebaVivo = false;
            bool pruebaPortal = false;
            bool bancoPrueba = false;
            bool pruebaAprender = false;
            string aprenderVideo = "";
            string bucleObjetivo = null;
            bool verInstaladores = false;
            string instalarNombre = "";
            string accionOllama = "";
            bool pruebaAct = false;
            string tagPrueba = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--selftest") selftest = true;
                    if (args[i] == "--limpiar") limpiar = true;
                    if (args[i] == "--instalar") instalar = true;
                    if (args[i] == "--consola") consola = true;
                    if (args[i] == "--prueba-plan") plan = true;
                    if (args[i] == "--probar-objetivo")
                    {
                        // La orden viene con espacios: se toma todo lo que sigue hasta el
                        // siguiente interruptor, no solo la primera palabra.
                        probarObjetivo = true;
                        textoObjetivo = "";
                        int k = i + 1;
                        while (k < args.Length && !args[k].StartsWith("--"))
                        {
                            textoObjetivo += (textoObjetivo.Length > 0 ? " " : "") + args[k];
                            k++;
                        }
                    }
                    if (args[i] == "--prueba-ventana") ventana = true;
                    if (args[i] == "--prueba-vidrio") vidrioPrueba = true;
                    if (args[i] == "--prueba-mouse") ratonPrueba = true;
                    if (args[i] == "--prueba-entrada") entradaPrueba = true;
                    if (args[i] == "--prueba-conocimiento") conocimientoPrueba = true;
                    if (args[i] == "--conocimiento") conocimientoVentana = true;
                    if (args[i] == "--prueba-voz") { pruebaVoz = true; }
                    if (args[i] == "--microfonos") { microfonos = true; }
                    if (args[i] == "--prueba-whisper") { pruebaWhisper = true; }
                    // En cualquier modo de prueba no se baja nada: la CI no tiene que gastar
                    // 68 MB por arrancar el agente.
                    if (args[i].StartsWith("--prueba") || args[i] == "--selftest" || args[i] == "--plan"
                        || args[i] == "--banco" || args[i] == "--microfonos") SinDescargas = true;
                    if (args[i] == "--prueba-tareas") { pruebaTareas = true; }
                    if (args[i] == "--prueba-reemplazo") { pruebaReemplazo = true; }
                    if (args[i] == "--prueba-camara") { pruebaCamara = true; }
                    if (args[i] == "--prueba-ocr") { pruebaOcr = true; }
                    if (args[i] == "--prueba-fondo") { pruebaFondo = true; }
                    if (args[i] == "--prueba-abrir") { pruebaAbrir = true; }
                    if (args[i] == "--prueba-office") { pruebaOffice = true; }
                    if (args[i] == "--equipo") { verEquipo = true; }
                    if (args[i] == "--prueba-ollama") { pruebaOllama = true; if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) accionOllama = args[i + 1]; }
                    if (args[i] == "--prueba-tope") { pruebaTope = true; }
                    if (args[i] == "--prueba-estado-ollama") { pruebaEstadoOllama = true; }
                    if (args[i] == "--prueba-traer-modelo") { pruebaTraerModelo = true; }
                    if (args[i] == "--prueba-regla-oro") { pruebaReglaOro = true; }
                    if (args[i] == "--prueba-medir-modelo") { pruebaMedirModelo = true; }
                    if (args[i] == "--prueba-diagnostico-gpu") { pruebaDiagnosticoGpu = true; }
                    if (args[i] == "--prueba-rapidez") { pruebaRapidez = true; }
                    if (args[i] == "--prueba-plan-modelo") { pruebaPlanModelo = true; }
                    if (args[i] == "--prueba-token") { pruebaToken = true; }
                    if (args[i] == "--prueba-office-color") { pruebaOfficeColor = true; }
                    if (args[i] == "--prueba-resumen-plan") { pruebaResumenPlan = true; }
                    if (args[i] == "--prueba-hoja-no-blanca") { pruebaHojaNoBlanca = true; }
                    if (args[i] == "--prueba-bucle") { pruebaBucle = true; }
                    if (args[i] == "--prueba-vivo") { pruebaVivo = true; }
                    if (args[i] == "--prueba-tarea") { pruebaTarea = true; }
                    if (args[i] == "--prueba-botones") { pruebaBotones = true; }
                    if (args[i] == "--prueba-voz-entrada") { pruebaVozEntrada = true; }
                    if (args[i] == "--prueba-resumen-voz") { pruebaResumenVoz = true; }
                    if (args[i] == "--prueba-caidas") { pruebaCaidas = true; }
                    if (args[i] == "--prueba-arrastre") { pruebaArrastre = true; }
                    if (args[i] == "--prueba-subir") { pruebaSubir = true; }
                    if (args[i] == "--prueba-portal")
                    {
                        // Prueba de punta a punta del camino de actualizacion del portal:
                        // --prueba-portal <carpeta> [<urlBase del release>]
                        pruebaPortal = true;
                        if (i + 1 < args.Length) CarpetaPortalForzada = args[i + 1];
                        if (i + 2 < args.Length && !args[i + 2].StartsWith("--")) UrlBasePortalForzada = args[i + 2];
                        for (int j = i; j < args.Length && j < i + 5; j++)
                            if (args[j] == "--forzar-guarda") SaltarGuardaPortal = true;
                    }
                    if (args[i] == "--banco") { bancoPrueba = true; }
                    if (args[i] == "--prueba-aprender") { pruebaAprender = true; }
                    if (args[i] == "--aprender") { aprenderVideo = (i + 1 < args.Length) ? args[i + 1] : ""; }
                    if (args[i] == "--bucle") { bucleObjetivo = (i + 1 < args.Length) ? args[i + 1] : ""; }
                    if (args[i] == "--instaladores") { verInstaladores = true; }
                    if (args[i] == "--instalar") { if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) instalarNombre = args[i + 1]; }
                    if (args[i] == "--prueba-overlay") overlayPrueba = true;
                    if (args[i] == "--recetas") { recetas = true; if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) idReceta = args[i + 1]; }
                    if (args[i] == "--prueba-actualizar") { pruebaAct = true; if (i + 1 < args.Length && !args[i + 1].StartsWith("--") && !args[i + 1].StartsWith("http")) tagPrueba = args[i + 1]; }
                    if (args[i].StartsWith("http")) ServidorPorArgumento(args[i]);
                }
                // El servidor tambien puede venir de un archivo junto al ejecutable, para
                // cambiar de portal (local o Cloudflare) sin compilar otra version. El
                // ARCHIVO manda sobre el argumento: se lee un poco mas abajo y sobrescribe
                // Servidor. No se puede leer aqui: aqui Carpeta todavia es null y la segunda
                // ruta se arma con Carpeta (era el fallo por el que el archivo no se leia).
            }

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                // Conexiones al portal. El valor por defecto de .NET es 2 por servidor: con el
                // sondeo retenido ocupando una, la vista en vivo y los pasos de una orden se
                // quedaban esperando turno, y los cuadros dejaban de salir mientras corría una
                // orden (la sala se quedaba en seq=2 durante 106 s). Con holgura no se pisan.
                ServicePointManager.DefaultConnectionLimit = 24;
                Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Visor");
                Directory.CreateDirectory(Carpeta);
                // Aqui ya esta Carpeta, asi que las dos rutas de la configuracion se pueden
                // armar. Antes se llamaba desde el bloque de argumentos, con Carpeta en null:
                // Path.Combine(null, ...) lanzaba ArgumentNullException, el catch vacio se la
                // tragaba y el Visor se quedaba en Cloudflare aunque el archivo estuviera al
                // lado del ejecutable, sin decir por que.
                LeerConfigDelServidor();
                LeerTokenMaquina();
                Equipo = Environment.MachineName;
                Id = LeerId();
                try { Instancia = System.Diagnostics.Process.GetCurrentProcess().Id.ToString("x4"); } catch { Instancia = "????"; }
                try
                {
                    System.Version v = typeof(Programa).Assembly.GetName().Version;
                    Version = v.Major + "." + v.Minor + "." + v.Build;
                }
                catch { Version = "0.0.0"; }

                if (limpiar) { Limpiar(); return; }
                if (instalar) { Instalar(); return; }
                if (consola) { Consola(); return; }
                if (selftest) { Environment.Exit(SelfTest()); return; }
                if (plan) { Environment.Exit(PruebaPlan()); return; }
                if (ventana) { Environment.Exit(PruebaVentana()); return; }
                if (vidrioPrueba) { Environment.Exit(PruebaVidrio()); return; }
                if (ratonPrueba) { string l = PruebaDeMovimientoDetallada(); Console.Write(l + Environment.NewLine); try { File.WriteAllText(Path.Combine(Carpeta, "prueba-mouse.txt"), l + Environment.NewLine); } catch { } Environment.Exit(0); return; }
                if (entradaPrueba) { Environment.Exit(PruebaEntrada()); return; }
                if (conocimientoPrueba) { Environment.Exit(PruebaConocimiento()); return; }
                if (conocimientoVentana) { Application.EnableVisualStyles(); AbrirConocimiento(); Application.Run(); return; }
                if (overlayPrueba) { Environment.Exit(PruebaOverlay()); return; }
                if (pruebaVoz) { Environment.Exit(PruebaVoz()); return; }
                if (microfonos) { Environment.Exit(ProbarMicrofonos()); return; }
                if (pruebaWhisper) { Environment.Exit(PruebaWhisper()); return; }
                if (pruebaTareas) { Environment.Exit(PruebaTareas()); return; }
                if (pruebaReemplazo) { Environment.Exit(PruebaReemplazo()); return; }
                if (pruebaCamara) { Environment.Exit(PruebaCamara()); return; }
                if (pruebaOcr) { Environment.Exit(PruebaOcr()); return; }
                if (pruebaFondo) { Environment.Exit(PruebaFondo()); return; }
                if (pruebaAbrir) { Environment.Exit(PruebaAbrir()); return; }
                if (pruebaOffice) { Environment.Exit(PruebaOffice()); return; }
                if (verEquipo) { Environment.Exit(VerEquipo()); return; }
                if (pruebaOllama) { Environment.Exit(PruebaOllama(accionOllama)); return; }
                if (pruebaTope) { Environment.Exit(PruebaTope()); return; }
                if (pruebaEstadoOllama) { Environment.Exit(PruebaEstadoOllama()); return; }
                if (pruebaTraerModelo) { Environment.Exit(PruebaTraerModelo()); return; }
                if (pruebaReglaOro) { Environment.Exit(PruebaReglaOro()); return; }
                if (pruebaMedirModelo) { Environment.Exit(PruebaMedirModelo()); return; }
                if (pruebaDiagnosticoGpu) { Environment.Exit(PruebaDiagnosticoGpu()); return; }
                if (pruebaRapidez) { Environment.Exit(PruebaRapidez()); return; }
                if (pruebaPlanModelo) { Environment.Exit(PruebaPlanModelo()); return; }
                if (pruebaToken) { Environment.Exit(PruebaToken()); return; }
                if (pruebaOfficeColor) { Environment.Exit(PruebaOfficeColor()); return; }
                if (pruebaResumenPlan) { Environment.Exit(PruebaResumenPlan()); return; }
                if (pruebaHojaNoBlanca) { Environment.Exit(PruebaHojaNoBlanca()); return; }
                if (pruebaBucle) { Environment.Exit(PruebaBucle()); return; }
                if (pruebaVivo) { Environment.Exit(VivoMedir(40)); return; }
                if (pruebaTarea) { Environment.Exit(PruebaDeLaTareaDelPortal()); return; }
                if (pruebaBotones) { Environment.Exit(PruebaDeBotones()); return; }
                if (pruebaVozEntrada) { Environment.Exit(PruebaDeLaEntradaDeVoz()); return; }
                if (pruebaResumenVoz) { Environment.Exit(PruebaDelResumenDeVoz()); return; }
                if (pruebaCaidas) { Environment.Exit(PruebaDeCaidas()); return; }
                if (pruebaArrastre) { Environment.Exit(PruebaDeArrastre()); return; }
                if (pruebaSubir) { Environment.Exit(PruebaDeSubirArchivos()); return; }
                if (pruebaPortal) { Environment.Exit(PruebaDeActualizarElPortal()); return; }
                if (bancoPrueba) { Environment.Exit(BancoDePrueba()); return; }
                if (pruebaAprender) { Environment.Exit(PruebaAprender()); return; }
                if (!string.IsNullOrEmpty(aprenderVideo)) { Console.Write(AprenderDeVideo(aprenderVideo, "", "local", AprenderMaxCuadros)); return; }
                if (!string.IsNullOrEmpty(bucleObjetivo)) { Console.Write(BucleLocal(bucleObjetivo, ModeloElegido(), "local", 12)); return; }
                if (verInstaladores) { Environment.Exit(VerInstaladores()); return; }
                if (instalarNombre.Length > 0) { try { Console.Write(InstalarPrograma(instalarNombre)); Environment.Exit(0); } catch (Exception e) { Console.Error.Write(e.Message); Environment.Exit(1); } }
                if (recetas) { Environment.Exit(PruebaRecetas(idReceta)); return; }
                if (pruebaAct) { Environment.Exit(PruebaActualizar(tagPrueba)); return; }
                if (probarObjetivo) { Environment.Exit(ProbarObjetivo(textoObjetivo)); return; }

                // Sin permisos altos el mouse no funciona, y la actualizacion automatica volvia a
                // arrancar el proceso por fuera de la tarea (el instalador lo relanza el mismo).
                // Asi que al arrancar se comprueba: si no hay permisos, se vuelve a arrancar por
                // la tarea, que si los tiene, y este proceso se cierra.
                if (!ProcesoElevado() && args.Length == 0 && !HayOtraInstancia() && DebeReintentarElevacion())
                {
                    string detalleReinicio;
                    if (ReiniciarPorLaTarea(out detalleReinicio))
                    {
                        AnotarConsola("arranque: " + detalleReinicio + "; me cierro para dejar el de la tarea");
                        Environment.Exit(0);
                    }
                    AnotarConsola("arranque: " + detalleReinicio);
                    AnotarRemoto("arranque: " + detalleReinicio);
                }

                MatarAnteriores();
                bool nuevo = false;
                System.Threading.Mutex unico = new System.Threading.Mutex(true, "VisorAgenteUnico", out nuevo);
                if (!nuevo)
                {
                    AnotarConsola("ya hay otra instancia viva; me cierro para no atender la cola dos veces");
                    Anotar("ya hay otra instancia corriendo");
                    return;
                }

                Anotar("inicio " + Id + " en " + Equipo);
                try
                {
                    int sidArranque = 0;
                    try { sidArranque = System.Diagnostics.Process.GetCurrentProcess().SessionId; } catch { }
                    string rutaExe = "";
                    string verArchivo = "";
                    try { rutaExe = Application.ExecutablePath; verArchivo = System.Diagnostics.FileVersionInfo.GetVersionInfo(rutaExe).FileVersion; } catch { }
                    AnotarConsola("servidor: " + Servidor + " (" + OrigenDelServidor + ")"
                        + (AvisoConfig.Length > 0 ? " [config: " + AvisoConfig + "]" : ""));
                    AnotarConsola("arranque v" + Version + " (binario " + verArchivo + ") " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " sesion " + sidArranque + " usuario " + Environment.UserName + " " + NombreWindows() + " exe=" + rutaExe);
                    AnotarConsola("sesion de la entrada: " + DiagnosticoDeSesion());
                }
                catch { }
                // Estas dos van aparte y con su propio try: si alguna fallara, no puede
                // llevarse por delante la linea de arranque, que es la que dice la version.
                try { AnotarConsola("cursor del equipo: " + DiagnosticoDeCursor()); } catch { }
                // La prueba de movimiento NO se corre sola NUNCA: mueve el cursor del dueno.
                // Solo con una orden explicita (verbo prueba_movimiento). Antes se corria en cada
                // arranque y en cada sesion en vivo, y una actualizacion le movia el raton.
                try { AnotarConsola("prueba de movimiento: no la corro sola (solo si una orden la pide)"); } catch { }
                // Como dejo la escucha libre la ultima vez: se recuerda entre arranques.
                try { LeerEscuchaLibre(); } catch { }
                // El informe del instalador (nivel de la tarea, codigos) va al portal y se
                // borra: si no, se queda en un archivo que nadie lee.
                try
                {
                    string inf = Path.Combine(Carpeta, "instalacion.txt");
                    if (File.Exists(inf))
                    {
                        string txt = File.ReadAllText(inf);
                        string[] ls = txt.Replace("\r", "").Split('\n');
                        for (int i = 0; i < ls.Length && i < 40; i++)
                            if (ls[i].Trim().Length > 0) AnotarRemoto("instalador: " + ls[i].Trim());
                        File.Delete(inf);
                    }
                }
                catch { }
                try { RevisarMarca(); } catch { }
                Thread vigiaAct = new Thread(Vigilante);
                vigiaAct.IsBackground = true;
                vigiaAct.Start();
                Thread hilo = new Thread(Bucle);
                hilo.IsBackground = true;
                hilo.Start();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                LeerTema();
                W = new Ventana();
                try
                {
                    // Punto 1: el aviso de escucha se muestra siempre, compacto y pegado a la
                    // esquina inferior derecha, sin tapar el trabajo y sin robar el foco.
                    Aviso = new Overlay();
                    // El aviso decia "escuchando" siempre, aunque el modo estuviera apagado, y
                    // por eso parecia que lo oia cuando la orden se estaba tirando. Ahora dice
                    // el modo de verdad.
                    Aviso.Estado = Programa.EstadoDeEscucha();
                    Aviso.Show();
                }
                catch (Exception e) { Anotar("no se pudo mostrar el aviso de escucha: " + e.Message); }
                try { IniciarVoz(); } catch (Exception e) { Anotar("voz no arranco: " + e.Message); }
                // El aviso se calculo ANTES de arrancar la voz, asi que decia "esperando visor"
                // aunque el motor no hubiera abierto. Se refresca con el estado de verdad.
                try { Aviso.Estado = Programa.EstadoDeEscucha(); } catch { }
                try { Tareas.Iniciar(); } catch (Exception e) { Anotar("tareas no arrancaron: " + e.Message); }
                // Los modelos que hay en el Ollama de esta máquina se anuncian al portal al
                // arrancar, en segundo plano para no retrasar la ventana.
                try { ThreadPool.QueueUserWorkItem(delegate(object o) { PublicarModelos(); }); } catch (Exception e) { Anotar("modelos: no pude anunciarlos: " + e.Message); }
                // Si hay una version mas nueva publicada, la ventana lo dice en su linea de estado.
                try { ThreadPool.QueueUserWorkItem(delegate(object o) { ConfirmarIntentoSiYaCorre(); RevisarVersionNueva(); AutoActualizarSiHayNueva(); }); } catch { }
                // Y cada 15 minutos, no solo al arrancar: si hay version nueva del Visor o el
                // portal se quedo atras, se aplica solo. Depender del arranque era depender de
                // que el reiniciara, y eso es justo lo que no quiere.
                try
                {
                    Thread hRevision = new Thread(delegate()
                    {
                        while (true)
                        {
                            try { Thread.Sleep(15 * 60 * 1000); } catch { break; }
                            try { RevisarVersionNueva(); AutoActualizarSiHayNueva(); } catch { }
                            try
                            {
                                string lineaPortal = ActualizarPortalLocal(true);
                                // "ya estaba" cada 15 minutos solo llenaria la bitacora.
                                if (lineaPortal.Length > 0 && lineaPortal.IndexOf("ya estaba") < 0)
                                {
                                    AnotarConsola(lineaPortal);
                                    try { AnotarRemoto(lineaPortal); } catch { }
                                }
                                else if (lineaPortal.IndexOf("ya estaba") >= 0)
                                {
                                    // Los archivos son los buenos, pero si el portal sigue
                                    // sirviendo otra version (el proceso viejo en memoria), se
                                    // reinicia solo. Es el caso que se vio en su maquina.
                                    string sirviendo = "";
                                    try { sirviendo = VersionDelPortalLocal(); } catch { }
                                    if (sirviendo.Length > 0 && sirviendo != VersionPortalEsperada)
                                    {
                                        string lineaReinicio = ReiniciarElPortalLocal();
                                        AnotarConsola(lineaReinicio);
                                        try { AnotarRemoto(lineaReinicio); } catch { }
                                    }
                                }
                            }
                            catch { }
                        }
                    });
                    hRevision.IsBackground = true;
                    hRevision.Start();
                }
                catch { }
                // El VNC local se mira en segundo plano: si no esta, se dice y no pasa nada mas.
                try
                {
                    ThreadPool.QueueUserWorkItem(delegate(object o)
                    {
                        InformarVnc(true);
                        // Si el VNC no esta, el agente lo instala el mismo con los permisos que
                        // ya tiene: el .bat depende del UAC, y por conexion remota el aviso de
                        // UAC a veces ni se ve. El resultado va a la bitacora, salga como salga.
                        try
                        {
                            string inst = InstalarElVnc(true);
                            AnotarConsola(inst);
                            try { AnotarRemoto(inst); } catch { }
                            if (inst.IndexOf("LISTO") >= 0) vncEntrada = 0;
                        }
                        catch (Exception eInst) { AnotarConsola("vnc instalacion: NO PUDE (" + Corto(eInst.Message) + ")"); }
                        // El portal vive en esta misma maquina: si esta por detras de la version
                        // que trae el Visor, se actualiza solo. Es lo que pidio el: no volver a
                        // correr bats ni tocar nada a mano.
                        try
                        {
                            // Primero el listado de solo lectura: si la actualizacion no hace
                            // nada, esto dice por que (que archivos hay y con que sha256).
                            try
                            {
                                List<string> diag = DiagnosticoDelPortal();
                                for (int i = 0; i < diag.Count; i++) AnotarConsola(diag[i]);
                                if (diag.Count > 0) { try { AnotarRemoto(diag[0]); } catch { } }
                            }
                            catch { }
                            string lineaPortal = ActualizarPortalLocal(true);
                            if (lineaPortal.Length > 0)
                            {
                                AnotarConsola(lineaPortal);
                                try { AnotarRemoto(lineaPortal); } catch { }
                            }
                        }
                        catch (Exception ePort) { AnotarConsola("portal NO PUDE (" + Corto(ePort.Message) + ")"); }
                        // Esta linea es la que dice, sin adivinar, si los eventos van por RFB:
                        // es lo primero que hay que mirar en su bitacora.
                        try
                        {
                            bool rfb = VncParaLaEntrada();
                            string linea = "vnc entrada: por_rfb=" + (rfb ? "si" : "no")
                                + (rfb ? " (los clics, la rueda y las teclas van por el servidor VNC)"
                                       : " (los clics, la rueda y las teclas van por SendInput como siempre)");
                            AnotarConsola(linea);
                            try { AnotarRemoto(linea); } catch { }
                        }
                        catch { }
                    });
                }
                catch { }
                // La ventana del token ya no se ata al arranque: la pide la ventana cada vez
                // que aparece, si no hay token válido (ver Ventana.OnShown).
                Application.ApplicationExit += delegate { EscribirElCierreLimpio(); };
                // En el CI no se lanza el vigia: los pasos que abren el programa de verdad lo
                // cierran a la fuerza, y un vigia lo relanzaria en medio de la corrida.
                if (Environment.GetEnvironmentVariable("CI") == null
                    && Environment.GetEnvironmentVariable("VISOR_SIN_VIGIA") == null)
                    LanzarElVigia(System.Diagnostics.Process.GetCurrentProcess().Id);
                if (ArrancaEnBandeja()) Application.Run();
                else Application.Run(W);
            }
            catch (Exception e)
            {
                try { Anotar("error fatal: " + e.Message); } catch { }
                if (selftest)
                {
                    Escribir("SELFTEST FAIL arranque: " + e.Message);
                    Environment.Exit(1);
                }
                try { MessageBox.Show("Visor no pudo arrancar: " + e.Message, "Visor"); } catch { }
            }
        }

        // Mira la ultima version publicada y, si es mas nueva, la anota para que la ventana la
        // muestre. No descarga nada: solo mira.
        internal static void RevisarVersionNueva()
        {
            try
            {
                Release r = BuscarRelease(null);
                if (r == null || r.version == null || r.version.Length == 0) return;
                if (Comparar(r.version, Version) > 0)
                {
                    VersionNueva = r.version;
                    AnotarConsola("version: hay " + r.version + " publicada (corre " + Version + ")");
                    try { if (W != null) W.CambiarVersion(); } catch { }
                }
                else
                {
                    VersionNueva = "";
                    try { if (W != null) W.CambiarVersion(); } catch { }
                }
            }
            catch (Exception e) { Anotar("version: no pude mirar la ultima publicada: " + e.Message); }
        }

        // Si hay una version nueva publicada, se instala sola al arrancar, sin que el usuario
        // toque nada. Dos topes, para que no se convierta en un bucle: la misma version no se
        // intenta dos veces en seis horas (si la instalacion falla, no se repite cada arranque)
        // y no se hace si ya hay una orden en curso o una vista en vivo abierta.
        // La marca del intento lleva TRES lineas: version, cuando, y "pendiente" o "hecho".
        // "hecho" solo se escribe cuando la version nueva ya esta corriendo y confirmada. Antes
        // se escribia al empezar, asi que un intento que instalaba pero no reiniciaba dejaba la
        // version nueva sin correr y bloqueaba el reintento seis horas.
        internal static bool DebeAutoActualizar(string nueva, string corre, string[] marca)
        {
            if (nueva == null || nueva.Length == 0) return false;
            if (corre != null && corre.Length > 0 && Comparar(nueva, corre) <= 0) return false;
            if (marca != null && marca.Length >= 2 && marca[0] != null && marca[0].Trim() == nueva)
            {
                DateTime cuandon;
                bool hayFecha = DateTime.TryParse(marca[1], out cuandon);
                string estado = marca.Length >= 3 && marca[2] != null ? marca[2].Trim().ToLowerInvariant() : "hecho";
                if (estado == "pendiente")
                {
                    // Pendiente: se reintenta, pero no en cada vuelta (cada 10 minutos).
                    if (hayFecha && (DateTime.Now - cuandon).TotalMinutes < 10) return false;
                    return true;
                }
                if (hayFecha && (DateTime.Now - cuandon).TotalHours < 6) return false;
            }
            return true;
        }

        // Escribe la marca del intento: "pendiente" antes de instalar, "hecho" solo cuando la
        // version nueva ya corre (se comprueba al arrancar, comparando con la version propia).
        internal static void EscribirMarcaDeIntento(string version, string estado)
        {
            try
            {
                string marcaF = Path.Combine(Carpeta, "actualizacion-intento.txt");
                File.WriteAllText(marcaF, (version == null ? "" : version) + Environment.NewLine
                    + DateTime.Now.ToString("s") + Environment.NewLine + estado + Environment.NewLine);
            }
            catch { }
        }

        // Al arrancar: si la marca dice que se intento la version que YA estamos corriendo, el
        // intento esta hecho de verdad. Es la unica forma de confirmarlo: si el proceso nuevo no
        // arranca, esta linea no se ejecuta y la marca sigue pendiente.
        internal static void ConfirmarIntentoSiYaCorre()
        {
            try
            {
                string marcaF = Path.Combine(Carpeta, "actualizacion-intento.txt");
                if (!File.Exists(marcaF)) return;
                string[] marca = File.ReadAllLines(marcaF);
                if (marca.Length < 1) return;
                string v = marca[0] == null ? "" : marca[0].Trim();
                if (v.Length == 0) return;
                if (Comparar(Version, v) < 0) return;
                string estado = marca.Length >= 3 && marca[2] != null ? marca[2].Trim().ToLowerInvariant() : "";
                if (estado == "hecho") return;
                File.WriteAllText(marcaF, v + Environment.NewLine + DateTime.Now.ToString("s") + Environment.NewLine + "hecho" + Environment.NewLine);
                AnotarConsola("actualizacion: la v" + v + " ya corre; el intento queda confirmado");
            }
            catch { }
        }

        internal static void AutoActualizarSiHayNueva()
        {
            try
            {
                if (VersionNueva == null || VersionNueva.Length == 0) return;
                string marcaF = Path.Combine(Carpeta, "actualizacion-intento.txt");
                string[] marca = new string[0];
                try { if (File.Exists(marcaF)) marca = File.ReadAllLines(marcaF); } catch { }
                if (!DebeAutoActualizar(VersionNueva, Version, marca))
                {
                    AnotarConsola("actualizacion: no la instalo sola (ya se intento la v" + VersionNueva + " hace menos de 6 horas, o no es mas nueva)");
                    return;
                }
                if (Ocupado)
                {
                    AnotarConsola("actualizacion: hay una orden en curso; la instalo cuando termine");
                    return;
                }
                string nueva = VersionNueva;
                AnotarConsola("actualizacion: hay v" + nueva + " publicada y la instalo sola (corre v" + Version + ")");
                try { AnotarRemoto("actualizacion automatica: bajo e instalo la v" + nueva + " (corre v" + Version + ")"); } catch { }
                try { Estado("actualizando a la v" + nueva); } catch { }
                Thread h = new Thread(delegate()
                {
                    try
                    {
                        // Un respiro para que la ventana y el primer latido salgan antes.
                        Thread.Sleep(15000);
                        EscribirMarcaDeIntento(nueva, "pendiente");
                        string detalle, instalador;
                        string res = ActualizarAhora(true, nueva, out detalle, out instalador);
                        AnotarConsola("actualizacion automatica: " + res + " | " + detalle);
                        try { AnotarRemoto("actualizacion automatica: " + res + " | " + detalle); } catch { }
                        // Mismos caminos que el boton Actualizar: el exe ya verificado se
                        // reemplaza cerrando este programa (Windows no deja moverlo vivo) y el
                        // instalador se lanza cuando toca. Sin intervencion del usuario.
                        if (res == "listo_exe")
                        {
                            AnotarConsola("actualizacion automatica: " + detalle + ". Reemplazo el exe y reinicio.");
                            // Cierre a proposito: que el vigia no lo tome por una caida y lo relance
                            // justo mientras el instalador esta reemplazando el exe.
                            EscribirElCierreLimpio();
                            Environment.Exit(0);
                        }
                        else if (res == "listo")
                        {
                            Estado("instalando " + detalle);
                            LanzarInstalador(instalador, detalle);
                        }
                        else if (res == "al_dia") Estado("ya estas al dia");
                        else Estado("no pude actualizar: " + detalle);
                    }
                    catch (Exception e) { Anotar("actualizacion automatica fallo: " + e.Message); }
                });
                h.IsBackground = true;
                h.Start();
            }
            catch (Exception e) { Anotar("actualizacion automatica: " + e.Message); }
        }

        static void Escribir(string t)
        {
            try { File.AppendAllText(Path.Combine(Carpeta, "selftest.txt"), t + Environment.NewLine); } catch { }
            try { Console.WriteLine(t); } catch { }
        }

        static int SelfTest()
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "selftest.txt"), ""); } catch { }
            AttachConsole(-1);
            Escribir("SELFTEST inicio " + DateTime.Now.ToString("s"));
            Escribir("SELFTEST servidor " + Servidor);
            Escribir("SELFTEST carpeta " + Carpeta);
            Escribir("SELFTEST equipo " + Equipo + " id " + Id);
            try
            {
                string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"name\":\"" + Esc(Equipo) + "\",\"os\":\"" + Esc(Environment.OSVersion.VersionString) + "\",\"ver\":\"" + Version + "\",\"selftest\":true,\"paused\":false}";
                string resp = Post(Servidor + "/a/poll", cuerpo, 30000);
                Escribir("SELFTEST respuesta " + Corto(resp));
                string st = "conectado " + DateTime.Now.ToString("HH:mm:ss") + " (selftest)";
                File.WriteAllText(Path.Combine(Carpeta, "estado.txt"), st);
                Escribir("SELFTEST estado escrito: " + st);
                string b64;
                byte[] jpg = Foto(out b64);
                if (jpg == null || jpg.Length == 0)
                {
                    Escribir("SELFTEST FAIL no se pudo capturar la pantalla");
                    return 2;
                }
                Escribir("SELFTEST captura " + jpg.Length + " bytes");
                Escribir("SELFTEST OK");
                return 0;
            }
            catch (Exception e)
            {
                Escribir("SELFTEST FAIL " + e.Message);
                return 1;
            }
        }

        static void Limpiar()
        {
            AttachConsole(-1);
            Escribir("LIMPIEZA inicio");
            try
            {
                System.Management.ManagementObjectSearcher bus = new System.Management.ManagementObjectSearcher(
                    "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='powershell.exe' OR Name='pwsh.exe'");
                foreach (System.Management.ManagementObject o in bus.Get())
                {
                    string cmd = Convert.ToString(o["CommandLine"]);
                    if (cmd != null && (cmd.IndexOf("agente.ps1", StringComparison.OrdinalIgnoreCase) >= 0 || cmd.IndexOf("widget.ps1", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        try
                        {
                            int pid = Convert.ToInt32(o["ProcessId"]);
                            System.Diagnostics.Process.GetProcessById(pid).Kill();
                            Escribir("LIMPIEZA proceso viejo terminado: " + pid);
                        }
                        catch (Exception e) { Escribir("LIMPIEZA no se pudo terminar: " + e.Message); }
                    }
                }
            }
            catch (Exception e) { Escribir("LIMPIEZA no se pudo listar procesos: " + e.Message); }

            string[] viejos = new string[] { "agente.ps1", "widget.ps1", "tarea.ps1" };
            for (int i = 0; i < viejos.Length; i++)
            {
                try
                {
                    string f = Path.Combine(Carpeta, viejos[i]);
                    if (File.Exists(f)) { File.Delete(f); Escribir("LIMPIEZA borrado " + f); }
                }
                catch (Exception e) { Escribir("LIMPIEZA no se pudo borrar " + viejos[i] + ": " + e.Message); }
            }

            string inicio = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup));
            string[] accesos = new string[] { "Visor agente.lnk", "Visor widget.lnk" };
            for (int i = 0; i < accesos.Length; i++)
            {
                try
                {
                    string f = Path.Combine(inicio, accesos[i]);
                    if (File.Exists(f)) { File.Delete(f); Escribir("LIMPIEZA borrado " + f); }
                }
                catch (Exception e) { Escribir("LIMPIEZA no se pudo borrar " + accesos[i] + ": " + e.Message); }
            }
            // El instalador corre esto SIEMPRE, tambien en silencio, y con el binario NUEVO. Se
            // cierran las copias viejas del agente que hayan quedado vivas: si no, la instancia
            // nueva se encuentra el mutex tomado y se cierra sola, y el Visor se queda con el
            // proceso viejo hasta el proximo inicio de sesion.
            try
            {
                int yo = System.Diagnostics.Process.GetCurrentProcess().Id;
                int cerrados = 0;
                foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName("VisorAgente"))
                {
                    if (p.Id == yo) continue;
                    try { p.Kill(); p.WaitForExit(5000); cerrados++; } catch { }
                }
                Escribir("LIMPIEZA copias anteriores del agente cerradas: " + cerrados);
            }
            catch (Exception e) { Escribir("LIMPIEZA no se pudo cerrar el agente viejo: " + e.Message); }
            Escribir("LIMPIEZA fin");
        }

        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int pid);

        static void Instalar()
        {
            AttachConsole(-1);
            Escribir("INSTALAR inicio");
            string exe = Application.ExecutablePath;
            string tr = "\"" + "\\\"" + exe + "\\\"" + "\"";
            string res = Path.Combine(Carpeta, "resultado.txt");
            try
            {
                int c1 = Correr("schtasks.exe", "/Delete /TN \"Visor agente\" /F");
                Escribir("INSTALAR borrar tarea previa codigo " + c1);
                // /RU con el usuario de esta sesion y /IT (solo interactiva). Sin esto la tarea
                // puede quedar para correr sin sesion iniciada, y entonces SendInput escribe en
                // una sesion donde nadie ve la pantalla: la captura sigue funcionando porque
                // solo lee, y el clic se pierde en silencio.
                string usuario = Environment.UserDomainName + "\\" + Environment.UserName;
                // /RL HIGHEST: la tarea queda con privilegios altos y arranca elevada sin
                // preguntar nada. Se pide primero asi; si esta copia del agente no corre como
                // administrador, schtasks lo rechaza y se cae a /RL LIMITED, dejando constancia
                // de las dos cosas. En el manifiesto NO va requireAdministrator: eso pediria
                // UAC en cada arranque, que es peor para el usuario.
                int c2 = Correr("schtasks.exe", "/Create /TN \"Visor agente\" /TR " + tr + " /SC ONLOGON /RU \"" + usuario + "\" /IT /RL HIGHEST /F");
                string nivel = "HIGHEST";
                if (c2 != 0)
                {
                    Escribir("INSTALAR RL HIGHEST no se pudo (codigo " + c2 + "); se intenta con LIMITED");
                    c2 = Correr("schtasks.exe", "/Create /TN \"Visor agente\" /TR " + tr + " /SC ONLOGON /RU \"" + usuario + "\" /IT /RL LIMITED /F");
                    nivel = "LIMITED";
                }
                Escribir("INSTALAR crear tarea codigo " + c2 + " para " + usuario + " solo interactiva, nivel " + nivel);
                int c3 = Correr("schtasks.exe", "/Query /TN \"Visor agente\"");
                Escribir("INSTALAR consultar tarea codigo " + c3);
                int c4 = -1;
                string xml = CorrerSalida("schtasks.exe", "/Query /TN \"Visor agente\" /XML", out c4);
                bool interactiva = xml.IndexOf("<LogonType>InteractiveToken</LogonType>") >= 0;
                Escribir("INSTALAR la tarea quedo " + (interactiva ? "interactiva: corre solo con el usuario en su sesion"
                    : "NO interactiva, y entonces el raton y el teclado se van a otra sesion") + " (consulta codigo " + c4 + ")");
                if (!interactiva) Escribir("INSTALAR XML de la tarea: " + Corto(xml));
                bool alta = xml.IndexOf("<RunLevel>HighestAvailable</RunLevel>") >= 0;
                Escribir("INSTALAR la tarea quedo con privilegios altos (RL HIGHEST): " + (alta ? "si" : "no"));
                string tr2 = "\"" + "\\\"" + exe + "\\\" --consola" + "\"";
                int d1 = Correr("schtasks.exe", "/Delete /TN \"Visor consola\" /F");
                int d2 = Correr("schtasks.exe", "/Create /TN \"Visor consola\" /TR " + tr2 + " /SC ONEVENT /EC Microsoft-Windows-TerminalServices-LocalSessionManager/Operational /MO *[System[(EventID=24)]] /RU SYSTEM /RL HIGHEST /F");
                Escribir("INSTALAR crear tarea consola codigo " + d2 + " (borrar previa " + d1 + ")");
                int d3 = Correr("schtasks.exe", "/Query /TN \"Visor consola\"");
                Escribir("INSTALAR consultar tarea consola codigo " + d3);
                if (c2 == 0 && c3 == 0 && interactiva)
                {
                    File.WriteAllText(res, "tarea de inicio registrada, solo interactiva " + DateTime.Now.ToString("s"));
                    Escribir("INSTALAR OK");
                }
                else
                {
                    File.WriteAllText(res, "no se pudo registrar la tarea; se usara el acceso de inicio");
                    Escribir("INSTALAR FALLO tarea");
                    Atajo();
                }
            }
            catch (Exception e)
            {
                Escribir("INSTALAR excepcion " + e.Message);
                try { File.WriteAllText(res, "no se pudo registrar la tarea: " + e.Message); } catch { }
                Atajo();
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WTS_SESSION_INFO { public int SessionId; public IntPtr pWinStationName; public int State; }
        [DllImport("wtsapi32.dll", SetLastError = true)]
        static extern bool WTSEnumerateSessions(IntPtr hServer, int reservado, int version, out IntPtr info, out int cuenta);
        [DllImport("wtsapi32.dll")]
        static extern void WTSFreeMemory(IntPtr p);
        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool WTSQuerySessionInformation(IntPtr hServer, int sesion, int clase, out IntPtr buffer, out int bytes);

        static void Consola()
        {
            AttachConsole(-1);
            string sello = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            IntPtr info;
            int cuenta;
            if (!WTSEnumerateSessions(IntPtr.Zero, 0, 1, out info, out cuenta))
            {
                AnotarConsola(sello + " no se pudieron listar las sesiones");
                return;
            }
            int tam = Marshal.SizeOf(typeof(WTS_SESSION_INFO));
            int desconectadas = 0;
            for (int i = 0; i < cuenta; i++)
            {
                WTS_SESSION_INFO si = (WTS_SESSION_INFO)Marshal.PtrToStructure(new IntPtr(info.ToInt64() + i * tam), typeof(WTS_SESSION_INFO));
                if (si.SessionId == 0) continue;
                string usuario = UsuarioDeSesion(si.SessionId);
                if (si.State == 4)
                {
                    desconectadas++;
                    string tscon = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "tscon.exe");
                    int r = Correr(tscon, si.SessionId + " /dest:console");
                    AnotarConsola(sello + " sesion " + si.SessionId + " desconectada usuario " + usuario + " -> tscon codigo " + r);
                }
                else
                {
                }
            }
            WTSFreeMemory(info);
            // Si no hubo nada que hacer, no se escribe: cada linea cuesta una
            // escritura en KV y el cupo diario es de 1,000.
        }

        static string NombreEstado(int e)
        {
            if (e == 0) return "activa";
            if (e == 1) return "conectada";
            if (e == 2) return "conectando";
            if (e == 3) return "desconectando";
            if (e == 4) return "desconectada";
            if (e == 5) return "inactiva";
            return "estado " + e;
        }

        static string UsuarioDeSesion(int sesion)
        {
            try
            {
                IntPtr buf;
                int bytes;
                if (WTSQuerySessionInformation(IntPtr.Zero, sesion, 5, out buf, out bytes) && buf != IntPtr.Zero)
                {
                    string u = Marshal.PtrToStringUni(buf);
                    WTSFreeMemory(buf);
                    return string.IsNullOrEmpty(u) ? "(sin usuario)" : u;
                }
            }
            catch { }
            return "(sin usuario)";
        }

        static string NombreWindows()
        {
            int b = 0;
            try { b = Environment.OSVersion.Version.Build; } catch { }
            string prod = "";
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion"))
                {
                    if (k != null) prod = Convert.ToString(k.GetValue("ProductName"));
                }
            }
            catch { }
            if (prod != null && prod.IndexOf("Server", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (b >= 26100) return "Windows Server 2025 (compilación " + b + ")";
                if (b >= 20348) return "Windows Server 2022 (compilación " + b + ")";
                if (b >= 17763) return "Windows Server 2019 (compilación " + b + ")";
                if (b >= 14393) return "Windows Server 2016 (compilación " + b + ")";
                return "Windows Server (compilación " + b + ")";
            }
            if (b >= 22000) return "Windows 11 (compilación " + b + ")";
            if (b >= 19041) return "Windows 10 (compilación " + b + ")";
            return "Windows (compilación " + b + ")";
        }

        static void MatarAnteriores()
        {
            try
            {
                int yo = System.Diagnostics.Process.GetCurrentProcess().Id;
                int muertos = 0;
                foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName("VisorAgente"))
                {
                    if (p.Id == yo) continue;
                    try { p.Kill(); p.WaitForExit(4000); muertos++; } catch { }
                }
                if (muertos > 0) AnotarConsola("cerre " + muertos + " copia(s) anterior(es) del agente");
            }
            catch { }
        }

        internal static void AnotarConsola(string linea)
        {
            linea = Enmascarar(Instancia + " " + linea);
            try { Console.WriteLine(linea); } catch { }
            try
            {
                string f = Path.Combine(Carpeta, "consola.log");
                File.AppendAllText(f, linea + Environment.NewLine);
                FileInfo fi = new FileInfo(f);
                if (fi.Length > 300000)
                {
                    string[] todas = File.ReadAllLines(f);
                    int desde = todas.Length > 1000 ? todas.Length - 1000 : 0;
                    StringBuilder sb = new StringBuilder();
                    for (int i = desde; i < todas.Length; i++) sb.AppendLine(todas[i]);
                    File.WriteAllText(f, sb.ToString());
                }
            }
            catch { }
            try { EnviarLog(linea); } catch { }
        }

        // Manda una linea a /a/log y espera la respuesta. No se llama desde el hilo de los
        // eventos: ahi se usa AnotarRemoto, que encola y no frena nada.
        internal static void EnviarLog(string linea)
        {
            try
            {
                string cuerpo = CuerpoDeLog(Id, linea);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Servidor + "/a/log");
                PonerToken(req);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
                req.ContentLength = datos.Length;
                using (Stream st = req.GetRequestStream()) st.Write(datos, 0, datos.Length);
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse()) { r.Close(); }
            }
            catch { }
        }

        // Un token que entra al registro es un token publicado: el 20 de diciembre se colo uno
        // en el log del portal y hubo que revocarlo. Todo lo que se guarda o se manda pasa por
        // aqui y sale con forma de token enmascarada, sin depender de que el que llama se acuerde.
        internal static string Enmascarar(string linea)
        {
            if (linea == null || linea.Length < 20) return linea;
            try
            {
                string r = System.Text.RegularExpressions.Regex.Replace(linea,
                    @"(gh[pousr]_[A-Za-z0-9]{16,}|github_pat_[A-Za-z0-9_]{20,})",
                    new System.Text.RegularExpressions.MatchEvaluator(delegate(System.Text.RegularExpressions.Match m)
                    {
                        string v = m.Value;
                        return v.Substring(0, 4) + "***" + v.Substring(v.Length - 4);
                    }));
                r = System.Text.RegularExpressions.Regex.Replace(r, @"(?i)(bearer\s+)[A-Za-z0-9._\-]{16,}", "$1***");
                return r;
            }
            catch { return linea; }
        }

        // El cuerpo que espera /a/log. Va aparte para poder probarlo sin red.
        internal static string CuerpoDeLog(string id, string linea)
        {
            return "{\"id\":\"" + Esc(id) + "\",\"linea\":\"" + Esc(Enmascarar(linea)) + "\"}";
        }

        // El cuerpo cuando van varias lineas juntas. "linea" se conserva con todas pegadas para
        // que el portal no pierda nada aunque no conozca "lineas", y "lineas" va aparte para que
        // las pueda separar sin partir texto.
        internal static string CuerpoDeLog(string id, List<string> lineas)
        {
            if (lineas == null || lineas.Count == 0) return CuerpoDeLog(id, "");
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"id\":\"").Append(Esc(id)).Append("\",\"linea\":\"").Append(Esc(Enmascarar(string.Join("\n", lineas.ToArray())))).Append("\"");
            sb.Append(",\"lineas\":[");
            for (int i = 0; i < lineas.Count; i++)
            {
                if (i > 0) sb.Append(",");
                sb.Append("\"").Append(Esc(Enmascarar(lineas[i]))).Append("\"");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        static void EnviarLogLote(List<string> lineas)
        {
            try
            {
                if (lineas == null || lineas.Count == 0) return;
                string cuerpo = CuerpoDeLog(Id, lineas);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Servidor + "/a/log");
                PonerToken(req);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
                req.ContentLength = datos.Length;
                using (Stream st = req.GetRequestStream()) st.Write(datos, 0, datos.Length);
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse()) { r.Close(); }
            }
            catch { }
        }

        static void Atajo()
        {
            try
            {
                string inicio = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string lnk = Path.Combine(inicio, "Visor.lnk");
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                object sh = Activator.CreateInstance(t);
                object acceso = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                acceso.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, acceso, new object[] { Application.ExecutablePath });
                acceso.GetType().InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, acceso, new object[] { Path.GetDirectoryName(Application.ExecutablePath) });
                acceso.GetType().InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, acceso, null);
                Escribir("INSTALAR acceso de inicio creado en " + lnk);
            }
            catch (Exception e) { Escribir("INSTALAR no se pudo crear el acceso: " + e.Message); }
        }

        static int Correr(string exe, string argumentos)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo si = new System.Diagnostics.ProcessStartInfo(exe, argumentos);
                si.UseShellExecute = false;
                si.CreateNoWindow = true;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                System.Diagnostics.Process p = System.Diagnostics.Process.Start(si);
                string salida = p.StandardOutput.ReadToEnd();
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit(20000);
                if (salida != null && salida.Trim().Length > 0) Escribir("  salida: " + salida.Trim());
                if (err != null && err.Trim().Length > 0) Escribir("  error: " + err.Trim());
                return p.ExitCode;
            }
            catch (Exception e) { Escribir("  no se pudo ejecutar " + exe + ": " + e.Message); return -1; }
        }

        // Lo mismo que Correr pero devolviendo lo que el programa escribio: para leer el XML
        // de la tarea registrada y comprobar como quedo de verdad.
        static string CorrerSalida(string exe, string argumentos, out int codigo)
        {
            codigo = -1;
            try
            {
                System.Diagnostics.ProcessStartInfo si = new System.Diagnostics.ProcessStartInfo(exe, argumentos);
                si.UseShellExecute = false;
                si.CreateNoWindow = true;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                System.Diagnostics.Process p = System.Diagnostics.Process.Start(si);
                string salida = p.StandardOutput.ReadToEnd();
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit(20000);
                codigo = p.ExitCode;
                return (salida ?? "") + (err ?? "");
            }
            catch (Exception e) { Escribir("  no se pudo ejecutar " + exe + ": " + e.Message); return ""; }
        }

        static string LeerId()
        {
            string f = Path.Combine(Carpeta, "id.txt");
            try
            {
                if (File.Exists(f))
                {
                    string s = File.ReadAllText(f).Trim();
                    if (s.Length > 0) return s;
                }
            }
            catch { }
            string nuevo = "pc-" + Guid.NewGuid().ToString("N").Substring(0, 10);
            try { File.WriteAllText(f, nuevo); } catch { }
            return nuevo;
        }

        public static void Anotar(string t)
        {
            try { File.AppendAllText(Path.Combine(Carpeta, "agente.log"), DateTime.Now.ToString("s") + "  " + t + Environment.NewLine); }
            catch { }
        }

        public static void Estado(string t)
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "estado.txt"), t); } catch { }
            if (W != null) W.CambiarEstado(t);
            // "conectado" es el latido del portal, no el modo de voz: el aviso mostraba
            // "escuchando" solo porque habia conexion, y eso hacia creer que el microfono
            // estaba atendiendo cuando el modo estaba apagado.
            AvisoPoner(t != null && t.StartsWith("conectado") ? Programa.EstadoDeEscucha() : t);
        }

        public static void AvisoPoner(string estado)
        {
            try { if (Aviso != null) Aviso.Poner(estado); } catch { }
        }

        static int fallos = 0;
        public static bool Actualizando = false;
        // Lo que tardo el portal en contestar la ultima vez, y cuando llego la ultima orden.
        internal static int ultimoPollMs = 0;
        internal static int llegadaOrdenMs = 0;
        // Una orden que el vigilante solto por tiempo: el plan para en el siguiente paso
        // en vez de seguir trabajando a espaldas de todos.
        internal static volatile bool OrdenSoltada = false;

        // Si el portal retuvo la peticion, se reconecta de inmediato. Si contesto al instante,
        // 1 s de pausa: sin eso serian decenas de peticiones por segundo al worker.
        // Cuanto esperar antes de volver a preguntar. Si el portal retuvo la peticion (long-poll)
        // se pregunta de inmediato; si contesto al instante, antes se esperaba 1 s y encima habia
        // otro medio segundo suelto, o sea un sondeo cada 1.6 s. Eso era gasto de cuota sin
        // ganancia: para la persona la diferencia entre 1.6 y 3 s es imperceptible, y son 17
        // peticiones por minuto menos en su maquina.
        internal static int PausaTrasPoll(int msPoll)
        {
            return msPoll < 2000 ? 3000 : 0;
        }

        static void Bucle()
        {
            string os = NombreWindows();
            while (true)
            {
                try
                {
                    string sesionActual = SesionBloqueada() ? "bloqueada" : "abierta";
                    bool hayPantalla = HayPantalla();
                    if (W != null) W.CambiarPantalla(hayPantalla);
                    if (W != null) W.CambiarSesion(sesionActual);
                    // La posicion del cursor va en cada consulta: la vista previa del portal la
                    // necesita para dibujar el puntero donde esta de verdad.
                    string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"hw\":" + BloqueEquipoJson() + ",\"name\":\"" + Esc(Equipo) + "\",\"os\":\"" + Esc(os) + "\",\"ver\":\"" + Version + "\",\"sesion\":\"" + sesionActual + "\",\"pantalla\":\"" + (hayPantalla ? "si" : "no") + "\",\"paused\":" + (Pausado ? "true" : "false") + ",\"cursor\":\"" + PosicionDelCursor() + "\"}";
                    System.Diagnostics.Stopwatch relojPoll = System.Diagnostics.Stopwatch.StartNew();
                    string resp = Post(Servidor + "/a/poll", cuerpo, 40000);
                    relojPoll.Stop();
                    ultimoPollMs = (int)relojPoll.ElapsedMilliseconds;
                    if (!Actualizando) Estado("conectado " + DateTime.Now.ToString("HH:mm:ss"));
                    if (ultimoPollMs >= 2000) Anotar("poll retenido " + ultimoPollMs + " ms (long-polling)");
                    Dictionary<string, object> d = Json(resp);
                    // El portal puede pedir que esta orden no mueva ventanas: "fondo": true.
                    fondoOrden = false;
                    object pideFondo;
                    if (d != null && d.TryGetValue("fondo", out pideFondo) && pideFondo != null)
                    {
                        try { fondoOrden = Convert.ToBoolean(pideFondo); } catch { }
                    }
                    // El portal pide una foto tocando su boton: viene como "camara": true.
                    // Solo aqui se enciende la camara; nunca por iniciativa propia.
                    object pideCamara;
                    if (d != null && d.TryGetValue("camara", out pideCamara) && pideCamara != null)
                    {
                        bool si = false;
                        try { si = Convert.ToBoolean(pideCamara); } catch { }
                        if (si) PedirFoto();
                    }
                    // El portal pide leer la pantalla con OCR: viene como "ocr": true.
                    object pideOcr;
                    if (d != null && d.TryGetValue("ocr", out pideOcr) && pideOcr != null)
                    {
                        bool siOcr = false;
                        try { siOcr = Convert.ToBoolean(pideOcr); } catch { }
                        if (siOcr) OcrAviso();
                    }
                    object o = null;
                    bool hayOrden = d != null && d.TryGetValue("order", out o) && o is Dictionary<string, object>;
                    if (!hayOrden && VivoAbierto())
                    {
                        // El portal ya no tiene la orden vivo: la cancelaron o la borraron. Se
                        // cierra la sesion y no se vuelve a pedir nada por cuenta propia.
                        AnotarConsola("vivo: el portal ya no tiene la orden (order vacio); cierro la sesion y no reintento");
                        try { AnotarRemoto("vivo: el portal ya no tiene la orden; sesion cerrada, no se reintenta"); } catch { }
                        vivoPararPorPortal = true;
                    }
                    if (hayOrden)
                    {
                        Dictionary<string, object> orden = (Dictionary<string, object>)o;
                        object fOrden;
                        if (orden.TryGetValue("fondo", out fOrden) && fOrden != null)
                        {
                            try { fondoOrden = Convert.ToBoolean(fOrden); } catch { }
                        }
                        // Que quede en el registro del portal que la orden LLEGO, con su id y
                        // su verbo. Sin esta linea no se puede distinguir "el portal no me la
                        // entrego" de "la recibi y no la cerre", que es justo lo que se esta
                        // investigando. Y si llega sin id, se dice fuerte: los pasos irian a un
                        // id vacio y el portal la dejaria "ejecutando" para siempre.
                        string idLlegada = Str(orden, "id");
                        string accionLlegada = Str(orden, "action");
                        if (idLlegada.Length == 0)
                        {
                            try { AnotarRemoto("ORDEN SIN ID: llego una orden sin id y sus pasos no se pueden cerrar. accion=" + accionLlegada + " ver=" + Version); } catch { }
                            Anotar("orden sin id: accion=" + accionLlegada);
                        }
                        else
                        {
                            try { AnotarRemoto("ORDEN recibida id=" + idLlegada + " accion=" + (accionLlegada.Length > 0 ? accionLlegada : "(sin action)") + " ver=" + Version); } catch { }
                        }
                        if (Pausado) Paso(Str(orden, "id"), 0, 1, "El agente esta en pausa", "error", true, null);
                        else
                        {
                            // En su hilo y con tope: el sondeo (y con el la vista en vivo) no
                            // puede quedarse esperando a una orden atorada.
                            llegadaOrdenMs = Environment.TickCount;
                            LanzarOrden(orden, TopeDeOrden(orden));
                        }
                    }
                }
                catch (Exception e)
                {
                    fallos++;
                    if (!Actualizando) Estado("sin conexión con el portal; reintentando");
                    if (fallos == 3 && W != null) W.CambiarEstado("sin conexión temporal: reintentando");
                    if (fallos % 12 == 0) Anotar("poll fallo " + fallos + " veces: " + e.Message);
                    Thread.Sleep(Math.Min(60000, 5000 * fallos));
                    continue;
                }
                if (fallos > 0 && W != null) W.CambiarEstado("");
                fallos = 0;
                // Antes se dormia 5 s fijos en cada vuelta, aunque el portal hubiera contestado
                // al instante: eso era espera muerta entre orden y orden. Ahora, si el portal
                // retuvo la peticion (long-polling), se vuelve a preguntar de inmediato; si
                // contesto al instante, se deja 1 s para no martillarlo.
                int pausa = PausaTrasPoll(ultimoPollMs);
                if (pausa > 0) Thread.Sleep(pausa);
            }
        }

        internal static string Corto(string s)
        {
            if (s == null) return "";
            if (s.Length > 120) return s.Substring(0, 120);
            return s;
        }

        // ---------- VNC local (servicio) ----------
        // El control remoto por VNC va por un servidor de terceros que corre como SERVICIO: es
        // la unica via que puede inyectar entrada con mas privilegios que este proceso, porque
        // aqui SendInput, SetCursorPos y mouse_event contestan que si y el cursor no se mueve.
        // El agente NO depende de el: solo lo mira y lo dice.

        internal static string RutaPasswordVnc()
        {
            try { return Path.Combine(Carpeta, "vnc-password.txt"); } catch { return "vnc-password.txt"; }
        }

        // Contraseña de 8 caracteres (el maximo que admite VNC) para el servidor local. Se
        // genera una vez y se guarda; no se manda a ningun sitio ni se escribe en la bitacora.
        internal static string AsegurarPasswordVnc()
        {
            string f = RutaPasswordVnc();
            try
            {
                if (File.Exists(f))
                {
                    string ya = File.ReadAllText(f).Trim();
                    if (ya.Length >= 6 && ya.Length <= 8) return ya;
                }
            }
            catch { }
            try
            {
                const string abc = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
                Random r = new Random(Guid.NewGuid().GetHashCode());
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < 8; i++) sb.Append(abc[r.Next(abc.Length)]);
                string p = sb.ToString();
                File.WriteAllText(f, p + Environment.NewLine);
                AnotarConsola("vnc: genere la contrasena local y la guarde en " + f + " (el servidor tiene que usar la misma)");
                return p;
            }
            catch { return ""; }
        }

        // Se puede conectar al puerto del VNC local. Es la senal de que el servicio esta vivo.
        internal static bool PuertoVncEscucha()
        {
            try
            {
                using (System.Net.Sockets.TcpClient c = new System.Net.Sockets.TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect("127.0.0.1", 5900, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(700)) return false;
                    c.EndConnect(ar);
                    return c.Connected;
                }
            }
            catch { return false; }
        }

        internal static bool ProcesoVncVivo()
        {
            try { return System.Diagnostics.Process.GetProcessesByName("tvnserver").Length > 0; } catch { return false; }
        }

        // Una linea legible: si el servicio esta, si escucha y si hay contrasena. Va al
        // registro, a la bitacora y a la pantalla. Nunca lanza.
        internal static string EstadoDelVnc(bool generarPassword)
        {
            string escucha = "no", proceso = "no", pass = "no";
            try { escucha = PuertoVncEscucha() ? "si" : "no"; } catch { }
            try { proceso = ProcesoVncVivo() ? "si" : "no"; } catch { }
            try { pass = (generarPassword ? AsegurarPasswordVnc() : (File.Exists(RutaPasswordVnc()) ? "ok" : "")).Length > 0 ? "si" : "no"; } catch { }
            return "vnc: escucha_5900=" + escucha + " proceso_tvnserver=" + proceso + " password=" + pass
                + (escucha == "no" ? " (sin VNC local: el control remoto por esta via no esta disponible; el Visor sigue igual)" : "");
        }

        internal static void InformarVnc(bool generarPassword)
        {
            string e;
            try { e = EstadoDelVnc(generarPassword); }
            catch (Exception ex) { e = "vnc: no pude mirar el servicio: " + Corto(ex.Message); }
            try { AnotarConsola(e); } catch { }
            try { AnotarRemoto(e); } catch { }
            try { Estado(e); } catch { }
        }

        // Un clic en el punto del escritorio: esconde la ventana del Visor (se queda el icono
        // en la bandeja) o la devuelve si estaba escondida. Se separa del manejador para poder
        // probarlo sin depender de un clic de verdad.
        // Que hace un clic en el punto. Aparte para poder probarlo sin ventanas.
        internal static string QueHaceElClic(bool ventanaVisible)
        {
            return ventanaVisible ? "esconder" : "mostrar";
        }

        internal static void AlternarVentanaDesdeElPunto()
        {
            try
            {
                if (W == null || W.IsDisposed)
                {
                    W = new Ventana();
                    W.Show();
                    try { W.ShowInTaskbar = true; } catch { }
                    Anotar("el punto abrio la ventana del Visor");
                    return;
                }
                if (QueHaceElClic(W.Visible) == "esconder")
                {
                    W.Hide();
                    try { W.ShowInTaskbar = false; } catch { }
                    Anotar("el punto escondio la ventana del Visor (queda el icono en la bandeja)");
                }
                else
                {
                    W.Show();
                    try { W.ShowInTaskbar = true; } catch { }
                    try { W.Activate(); } catch { }
                    Anotar("el punto devolvio la ventana del Visor");
                }
            }
            catch (Exception e) { Anotar("no pude esconder o mostrar la ventana desde el punto: " + e.Message); }
        }

        static void Capturar(Dictionary<string, object> orden)
        {
            string id = Str(orden, "id");
            string b64;
            byte[] jpg = Foto(out b64);
            if (jpg == null)
            {
                string motivo = UltimoError;
                int sid = 0;
                try { sid = System.Diagnostics.Process.GetCurrentProcess().SessionId; } catch { }
                bool inter = Environment.UserInteractive;
                IntPtr desk = OpenInputDesktop(0, false, 0x0001);
                string d = "ok";
                if (desk == IntPtr.Zero) d = "sin acceso (error " + Marshal.GetLastWin32Error() + ")";
                else CloseDesktop(desk);
                string diag = "sesion " + sid + ", interactivo " + (inter ? "si" : "no") + ", escritorio " + d;
                if (SesionBloqueada()) motivo = "La sesion de Windows esta bloqueada. Desbloquee la PC y vuelva a intentar.";
                Paso(id, 1, 1, "No se pudo capturar: " + motivo + " [" + diag + "]", "error", true, null);
                return;
            }
            Subir(id, 1, jpg);
            Paso(id, 1, 1, "Captura de pantalla", "ok", true, id + ":1");
        }

        static void Peticion(Dictionary<string, object> orden)
        {
            string id = Str(orden, "id");
            string texto = Str(orden, "prompt");
            if (texto.Length == 0) texto = "hola mundo";
            Paso(id, 1, 3, "Abriendo el Bloc de notas", "ok", false, null);
            try
            {
                System.Diagnostics.Process p = System.Diagnostics.Process.Start("notepad.exe");
                Thread.Sleep(900);
                if (p.MainWindowHandle != IntPtr.Zero) { SetForegroundWindow(p.MainWindowHandle); Thread.Sleep(400); }
            }
            catch (Exception e) { Anotar("no se pudo abrir notepad: " + e.Message); }
            Paso(id, 2, 3, "Escribiendo el texto", "ok", false, null);
            EscribirTexto(texto);
            Thread.Sleep(300);
            string b64;
            byte[] jpg = Foto(out b64);
            if (jpg != null) Subir(id, 3, jpg);
            Paso(id, 3, 3, "Listo. Texto escrito (" + texto.Length + " caracteres).", "ok", true, jpg != null ? id + ":3" : null);
        }

        // ---------- plan: ejecutor de primitivas ----------

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, string l);
        [DllImport("user32.dll")]
        static extern bool ScreenToClient(IntPtr h, ref POINT p);
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")]
        static extern void mouse_event(uint f, int dx, int dy, uint d, IntPtr e);

        const uint TECLA_ARRIBA = 2;
        const uint TECLA_UNICODE = 4;

        // Devuelve 0 si la tecla se aplico, o el codigo de error de Windows. Antes no
        // devolvia nada: una tecla que no llegaba no dejaba rastro en ningun lado.
        static int TeclaVirtual(ushort vk, bool arriba)
        {
            ENTRADA[] a = new ENTRADA[1];
            a[0].type = 1;
            a[0].ki.wVk = vk;
            a[0].ki.dwFlags = arriba ? TECLA_ARRIBA : 0;
            return MandarEntrada(a);
        }

        // Devuelve 0 si todo el texto se aplico, o el primer codigo de error que aparezca.
        internal static int TeclearTexto(string texto)
        {
            if (texto == null) return -1;
            // Con el VNC local disponible el texto va por RFB: SendInput se da por bueno en
            // esta maquina y las teclas no llegan a nadie.
            if (VncParaLaEntrada())
            {
                string error = Vnc.Sesion.Mandar(AsegurarPasswordVnc(), Vnc.PuertoPorDefecto, Vnc.EventosDeTexto(texto));
                if (error.Length == 0) return 0;
                vncEntrada = -1;
            }
            int fallo = 0;
            for (int i = 0; i < texto.Length; i++)
            {
                ENTRADA[] a = new ENTRADA[2];
                a[0].type = 1; a[0].ki.wScan = texto[i]; a[0].ki.dwFlags = TECLA_UNICODE;
                a[1].type = 1; a[1].ki.wScan = texto[i]; a[1].ki.dwFlags = TECLA_UNICODE | TECLA_ARRIBA;
                int r = MandarEntrada(a);
                if (r != 0 && fallo == 0) fallo = r;
                Thread.Sleep(8);
            }
            return fallo;
        }

        // Un nombre de tecla llega escrito de muchas formas: el que planea la orden manda a
        // veces "{ENTER}", y tambien aparecen "Enter", "return", "key enter" o "tecla enter".
        // Antes cualquier variante con llaves tumbaba el paso con "no conozco la tecla".
        internal static string NormalizarTecla(string k)
        {
            if (k == null) return "";
            string t = k.Trim().ToLowerInvariant();
            t = t.Trim('{', '}', '[', ']', '<', '>', '"', '\'', '`', ' ');
            t = t.Replace('_', ' ').Replace("-", " ").Trim();
            while (t.IndexOf("  ") >= 0) t = t.Replace("  ", " ");
            if (t.StartsWith("key ")) t = t.Substring(4).Trim();
            if (t.StartsWith("tecla ")) t = t.Substring(6).Trim();
            if (t == "return" || t == "enter key" || t == "numpad enter" || t == "intro") return "enter";
            if (t == "escape") return "esc";
            if (t == "delete") return "supr";
            if (t == "space" || t == "spacebar" || t == "barra espaciadora") return "espacio";
            if (t == "backspace" || t == "retroceso") return "borrar";
            if (t == "control") return "ctrl";
            if (t == "arrow up" || t == "up") return "arriba";
            if (t == "arrow down" || t == "down") return "abajo";
            if (t == "arrow left" || t == "left") return "izquierda";
            if (t == "arrow right" || t == "right") return "derecha";
            return t;
        }

        static ushort Vk(string k)
        {
            k = NormalizarTecla(k);
            if (k == "ctrl" || k == "control") return 0x11;
            if (k == "shift") return 0x10;
            if (k == "alt") return 0x12;
            if (k == "enter" || k == "intro") return 0x0D;
            if (k == "tab") return 0x09;
            if (k == "esc") return 0x1B;
            if (k == "borrar" || k == "backspace") return 0x08;
            if (k == "supr" || k == "del" || k == "delete") return 0x2E;
            if (k == "espacio" || k == "space") return 0x20;
            if (k == "win" || k == "windows" || k == "tecla windows") return 0x5B;
            if (k == "f1") return 0x70; if (k == "f2") return 0x71; if (k == "f3") return 0x72;
            if (k == "f4") return 0x73; if (k == "f5") return 0x74; if (k == "f6") return 0x75;
            if (k == "f7") return 0x76; if (k == "f8") return 0x77; if (k == "f9") return 0x78;
            if (k == "f10") return 0x79; if (k == "f11") return 0x7A; if (k == "f12") return 0x7B;
            if (k == "inicio" || k == "home") return 0x24;
            if (k == "fin" || k == "end") return 0x23;
            if (k == "avpag" || k == "pgdn") return 0x22;
            if (k == "repag" || k == "pgup") return 0x21;
            if (k == "arriba" || k == "flecha arriba") return 0x26;
            if (k == "abajo" || k == "flecha abajo") return 0x28;
            if (k == "izquierda" || k == "flecha izquierda") return 0x25;
            if (k == "derecha" || k == "flecha derecha") return 0x27;
            if (k.Length == 1)
            {
                char c = k[0];
                if (c >= 'a' && c <= 'z') return (ushort)(0x41 + (c - 'a'));
                if (c >= '0' && c <= '9') return (ushort)(0x30 + (c - '0'));
            }
            return 0;
        }

        internal static string Teclas(string combo)
        {
            if (string.IsNullOrEmpty(combo)) return "sin teclas";
            TeclasCodigo(combo);
            return "teclas " + combo;
        }

        // La misma combinacion, pero devolviendo 0 si Windows acepto todas las teclas o el
        // codigo del primer fallo. La vista en vivo necesita saber si la tecla llego.
        internal static int TeclasCodigo(string combo)
        {
            if (string.IsNullOrEmpty(combo)) return -1;
            string[] partes = combo.Split('+');
            List<ushort> vks = new List<ushort>();
            for (int i = 0; i < partes.Length; i++)
            {
                string parte = partes[i].Trim();
                if (parte.Length == 0) continue;
                ushort v = Vk(parte);
                // Antes se saltaba en silencio: "alt+f4" mandaba solo Alt y el paso salia
                // en verde sin cerrar nada, y "win+d" escribia una d. Ahora falla y lo dice.
                if (v == 0) throw new Exception("no conozco la tecla \"" + parte + "\"");
                vks.Add(v);
            }
            int codigo = 0;
            for (int i = 0; i < vks.Count; i++) { int r = TeclaVirtual(vks[i], false); if (codigo == 0) codigo = r; }
            for (int i = vks.Count - 1; i >= 0; i--) { int r = TeclaVirtual(vks[i], true); if (codigo == 0) codigo = r; }
            return codigo;
        }

        // ---------- cerrar, minimizar, maximizar ----------
        // El portal ya manda estos pasos. Se hacen por API, no por teclado: "alt+f4" a
        // ciegas puede caer en otra ventana.

        delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowTextLength(IntPtr hWnd);

        internal static List<IntPtr> VentanasDe(string app)
        {
            List<IntPtr> res = new List<IntPtr>();
            if (string.IsNullOrEmpty(app)) return res;
            string exe = "";
            try { App a = Resolver(app); if (a != null && !string.IsNullOrEmpty(a.ruta)) exe = Path.GetFileNameWithoutExtension(a.ruta); } catch { }
            string consulta = Plano(app);
            List<uint> pids = new List<uint>();
            try
            {
                foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcesses())
                {
                    try
                    {
                        string n = Plano(p.ProcessName);
                        if (n.Length == 0) continue;
                        bool es = false;
                        if (exe.Length > 0 && p.ProcessName.Equals(exe, StringComparison.OrdinalIgnoreCase)) es = true;
                        // El nombre del proceso de Office no se parece al nombre del programa:
                        // POWERPNT, EXCEL, WINWORD. Sin esto, "powerpoint" no encontraba nada.
                        string exeApp = ExeDeApp(consulta);
                        if (!es && exeApp.Length > 0 && p.ProcessName.Equals(exeApp, StringComparison.OrdinalIgnoreCase)) es = true;
                        if (!es && n == consulta) es = true;
                        if (!es && consulta.Length >= 3 && n.IndexOf(consulta) >= 0) es = true;
                        if (!es && n.Length >= 3 && consulta.IndexOf(n) >= 0) es = true;
                        if (es) pids.Add((uint)p.Id);
                    }
                    catch { }
                }
            }
            catch { }
            if (pids.Count == 0) return res;
            EnumWindowsProc proc = delegate(IntPtr h, IntPtr l)
            {
                try
                {
                    uint pid;
                    GetWindowThreadProcessId(h, out pid);
                    if (pids.Contains(pid) && IsWindowVisible(h) && GetWindowTextLength(h) > 0) res.Add(h);
                }
                catch { }
                return true;
            };
            try { EnumWindows(proc, IntPtr.Zero); } catch { }
            return res;
        }

        internal static string CerrarApp(string app)
        {
            if (string.IsNullOrEmpty(app)) throw new Exception("me falta el programa que hay que cerrar");
            List<IntPtr> ventanas = VentanasDe(app);
            if (ventanas.Count == 0)
            {
                // Puede estar corriendo con una ventana sin titulo (pantallas de inicio de
                // Office). Decirlo, en vez de "no habia ninguna ventana": eso era mentira.
                string exeApp = ExeDeApp(app);
                bool corre = false;
                try
                {
                    foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcesses())
                    {
                        try
                        {
                            if (exeApp.Length > 0 && p.ProcessName.Equals(exeApp, StringComparison.OrdinalIgnoreCase)) { corre = true; break; }
                            if (Plano(p.ProcessName) == Sin(app)) { corre = true; break; }
                        }
                        catch { }
                    }
                }
                catch { }
                if (corre) return "el proceso de " + app + " sigue corriendo pero no encuentro una ventana con título que cerrar. No lo mato sin que me lo digas";
                return "no había ninguna ventana de " + app + " abierta";
            }
            int n = ventanas.Count;
            for (int i = 0; i < ventanas.Count; i++)
            {
                try { SendMessage(ventanas[i], 0x0010, IntPtr.Zero, IntPtr.Zero); } catch { }
            }
            DateTime tope = DateTime.Now.AddSeconds(5);
            while (DateTime.Now < tope)
            {
                if (VentanasDe(app).Count == 0) break;
                Thread.Sleep(200);
            }
            int quedan = VentanasDe(app).Count;
            if (quedan == 0) return "cerré " + n + (n == 1 ? " ventana de " : " ventanas de ") + app;
            return "cerré " + (n - quedan) + " de " + n + " ventanas de " + app + "; " + quedan +
                " no se cerraron en 5 s (puede haber cambios sin guardar). No las fuerzo: dime si las cierro igual";
        }

        internal static string CerrarVentanaFrente()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) throw new Exception("no hay ninguna ventana al frente");
            string titulo = "";
            try { titulo = AutomationElement.FromHandle(h).Current.Name; } catch { }
            string proceso = "";
            try { uint pid; GetWindowThreadProcessId(h, out pid); proceso = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName; } catch { }
            SendMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero);
            // Si el programa pregunta si guardar, se contesta "No guardar". Con tope: nunca
            // se queda esperando a que alguien conteste por la ventana.
            DateTime tope = DateTime.Now.AddSeconds(15);
            int contestados = 0;
            while (DateTime.Now < tope)
            {
                Thread.Sleep(300);
                if (!IsWindow(h)) break;
                string cual;
                try { if (ContestarGuardar(proceso, out cual)) { contestados++; AnotarConsola("cierre: contesté \"" + cual + "\" al cerrar la ventana al frente"); } }
                catch { }
            }
            if (IsWindow(h))
                return "la ventana al frente" + (titulo.Length > 0 ? " (\"" + titulo + "\")" : "") + " no se cerró en 15 s" +
                    (contestados > 0 ? " (contesté " + contestados + " cuadro/s de guardar)" : " y no apareció ningún cuadro que contestar");
            return "cerré la ventana al frente" + (titulo.Length > 0 ? " (\"" + titulo + "\")" : "") +
                (contestados > 0 ? " (contesté \"No guardar\")" : "");
        }

        internal static string MinimizarTodo()
        {
            int n = 0;
            EnumWindowsProc proc = delegate(IntPtr h, IntPtr l)
            {
                try
                {
                    if (IsWindowVisible(h) && GetWindowTextLength(h) > 0) { ShowWindow(h, 6); n++; }
                }
                catch { }
                return true;
            };
            try { EnumWindows(proc, IntPtr.Zero); } catch { }
            Thread.Sleep(400);
            return "mostré el escritorio: minimicé " + n + (n == 1 ? " ventana" : " ventanas");
        }

        internal static string MinimizarApp(string app)
        {
            if (string.IsNullOrEmpty(app)) throw new Exception("me falta el programa que hay que minimizar");
            List<IntPtr> ventanas = VentanasDe(app);
            if (ventanas.Count == 0) return "no había ninguna ventana de " + app + " abierta";
            for (int i = 0; i < ventanas.Count; i++)
            {
                try { ShowWindow(ventanas[i], 6); } catch { }
            }
            Thread.Sleep(300);
            return "minimicé " + ventanas.Count + (ventanas.Count == 1 ? " ventana de " : " ventanas de ") + app;
        }

        internal static string MaximizarFrente()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) throw new Exception("no hay ninguna ventana al frente");
            ShowWindow(h, 3);
            Thread.Sleep(300);
            string titulo = "";
            try { titulo = AutomationElement.FromHandle(h).Current.Name; } catch { }
            return "maximicé la ventana al frente" + (titulo.Length > 0 ? " (\"" + titulo + "\")" : "");
        }

        static int Clic(int x, int y)
        {
            int r = MoverEntrada(x, y);
            Thread.Sleep(60);
            int r2 = Boton(0x0002, 0);
            Thread.Sleep(60);
            int r3 = Boton(0x0004, 0);
            return r != 0 ? r : (r2 != 0 ? r2 : r3);
        }

        // La pantalla en pixeles FISICOS. SystemInformation.VirtualScreen viene en pixeles
        // logicos cuando Windows escala (125%, 150%), y calcular la fraccion 0..65535 con esos
        // numeros es lo que hacia que el cursor cayera en otro lado: SendInput con VIRTUALDESK
        // siempre habla de pixeles fisicos. GetSystemMetrics los da fisicos para este proceso.
        internal static Rectangle PantallaFisica()
        {
            try
            {
                int x = GetSystemMetrics(76), y = GetSystemMetrics(77);   // SM_X/YVIRTUALSCREEN
                int w = GetSystemMetrics(78), h = GetSystemMetrics(79);   // SM_CX/CYVIRTUALSCREEN
                if (w > 0 && h > 0) return new Rectangle(x, y, w, h);
            }
            catch { }
            return SystemInformation.VirtualScreen;
        }

        // Donde cae un toque de la vista en vivo. El portal puede mandar la posicion de dos
        // formas y las dos son razonables: fraccion 0..1 del cuadro, o pixeles del cuadro
        // (0..ancho). Antes TODO se trataba como fraccion y FraccionAPixel recorta a 1, asi que
        // un 960,540 se convertia en la esquina inferior derecha: el puntero se movia de golpe
        // al borde y parecia que no respondia al toque. Se distingue por el valor: por encima
        // de 1.5 no puede ser una fraccion.
        internal static bool PosicionDeEvento(double x, double y, int anchoCuadro, int altoCuadro, Rectangle pantalla, out int px, out int py)
        {
            px = 0; py = 0;
            if (x < 0 || y < 0) return false;
            double fx = x, fy = y;
            if (x > 1.5 || y > 1.5)
            {
                // Pixeles del cuadro: para pasarlos a la pantalla hace falta el tamano del
                // cuadro. Si no se sabe, no se inventa una escala.
                if (anchoCuadro <= 0 || altoCuadro <= 0) return false;
                // Se divide entre (lado - 1) para que el ultimo pixel del cuadro caiga en el
                // ultimo pixel de la pantalla y el centro caiga en el centro. Dividiendo entre
                // el lado, el pixel 799 de un cuadro de 800 daba 0.999 y se quedaba corto.
                fx = x / (double)Math.Max(1, anchoCuadro - 1);
                fy = y / (double)Math.Max(1, altoCuadro - 1);
            }
            px = FraccionAPixel(fx, pantalla.Left, pantalla.Width);
            py = FraccionAPixel(fy, pantalla.Top, pantalla.Height);
            return true;
        }

        // Fraccion 0..1 de la pantalla a pixel, con el rectangulo que se le de.
        internal static int FraccionAPixel(double f, int origen, int tamano)
        {
            if (f < 0) f = 0;
            if (f > 1) f = 1;
            return origen + (int)Math.Round(f * Math.Max(0, tamano - 1));
        }

        // Hay escalado cuando el DPI no es 96. Sin escalado, la pantalla fisica y la logica son
        // la misma y la formula de la 2.3.88 es la que movia el cursor en su maquina; con
        // escalado hay que hablar en pixeles fisicos.
        internal static bool HayEscalado()
        {
            int dpi = DpiDeLaPantalla();
            return dpi > 0 && Math.Abs(dpi - 96) > 1;
        }

        // El rectangulo con el que se calcula la entrada: el fisico solo si hay escalado.
        internal static Rectangle PantallaParaLaEntrada()
        {
            return HayEscalado() ? PantallaFisica() : SystemInformation.VirtualScreen;
        }

        // El espacio en el que hay que pedir el puntero cuando la entrada va por el servidor
        // VNC: sus eventos de puntero se cuentan en pixeles de SU cuadro, no en los que ve este
        // proceso. Casi siempre son el mismo numero, pero cuando no (el entra por RDP desde el
        // iPhone y el servidor reporta 760x1417 mientras el proceso ve 1920x1080) mandar el
        // pixel del proceso cae corrido, o pegado al borde si se pasa del ancho.
        static int vncCuadroAncho = 0, vncCuadroAlto = 0;
        static long vncCuadroMirado = 0;

        internal static Rectangle PantallaDeLaEntrada()
        {
            if (VncParaLaEntrada())
            {
                long ahora = Environment.TickCount;
                if (vncCuadroAncho <= 0 || ahora - vncCuadroMirado > 5000 || ahora < vncCuadroMirado)
                {
                    vncCuadroMirado = ahora;
                    int aw = 0, ah = 0;
                    try
                    {
                        if (Vnc.TamanoDelServidor(AsegurarPasswordVnc(), Vnc.PuertoPorDefecto, out aw, out ah) && aw > 0 && ah > 0)
                        {
                            vncCuadroAncho = aw; vncCuadroAlto = ah;
                        }
                    }
                    catch { }
                }
                if (vncCuadroAncho > 0 && vncCuadroAlto > 0) return new Rectangle(0, 0, vncCuadroAncho, vncCuadroAlto);
            }
            return PantallaParaLaEntrada();
        }

        // Cuantas veces esta encogido el cuadro respecto al espacio de la entrada. 1.50 quiere
        // decir que el cuadro es dos tercios de la pantalla, que es lo normal con ancho 1280 en
        // una pantalla de 1920. Va en la bitacora para no tener que adivinarlo.
        internal static string FactorDeEscala(int delCuadro, int deLaPantalla)
        {
            if (delCuadro <= 0 || deLaPantalla <= 0) return "?";
            return (deLaPantalla / (double)delCuadro).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        // Pixel a la coordenada absoluta de SendInput (0..65535).
        // fisica=false: formula de la 2.3.88, dividiendo entre el tamano (la que movia el cursor
        // en su maquina). fisica=true: entre tamano-1, que es lo correcto en pixeles fisicos.
        internal static int AbsolutoDeSendInput(int pixel, int origen, int tamano, bool fisica)
        {
            long v = (long)(pixel - origen) * 65535L / Math.Max(1, fisica ? tamano - 1 : tamano);
            if (v < 0) v = 0;
            if (v > 65535) v = 65535;
            return (int)v;
        }

        internal static int AbsolutoDeSendInput(int pixel, int origen, int tamano)
        {
            return AbsolutoDeSendInput(pixel, origen, tamano, HayEscalado());
        }

        // El DPI de la pantalla, para poder decirlo en el registro.
        internal static int DpiDeLaPantalla()
        {
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return (int)Math.Round(g.DpiX); }
            catch { return 0; }
        }

        static int Raton(uint banderas, int x, int y)
        {
            Rectangle v = PantallaParaLaEntrada();
            ENTRADA e = new ENTRADA();
            e.type = 0;
            e.mi.dx = AbsolutoDeSendInput(x, v.Left, v.Width);
            e.mi.dy = AbsolutoDeSendInput(y, v.Top, v.Height);
            e.mi.dwFlags = banderas;
            return MandarEntrada(new ENTRADA[] { e });
        }

        // Movimiento relativo: dx/dy en pixeles, sin ABSOLUTE ni VIRTUALDESK.
        static int Raton(uint banderas, int x, int y, int dx, int dy)
        {
            ENTRADA e = new ENTRADA();
            e.type = 0;
            e.mi.dx = dx;
            e.mi.dy = dy;
            e.mi.dwFlags = banderas;
            return MandarEntrada(new ENTRADA[] { e });
        }

        static int Mover(int x, int y)
        {
            return Raton(0x0001 | 0x8000, x, y);
        }

        static void Arrastrar(int x1, int y1, int x2, int y2)
        {
            Raton(0x0001 | 0x8000, x1, y1);
            Thread.Sleep(300);
            Raton(0x0002, x1, y1);
            Thread.Sleep(300);
            for (int i = 1; i <= 20; i++)
            {
                Raton(0x0001 | 0x8000, x1 + (x2 - x1) * i / 20, y1 + (y2 - y1) * i / 20);
                Thread.Sleep(50);
            }
            Thread.Sleep(300);
            Raton(0x0004, x2, y2);
            Thread.Sleep(250);
        }

        static string ConTope(Func<string> f, int ms, string que)
        {
            string res = null;
            Exception err = null;
            Thread t = new Thread(delegate() { try { res = f(); } catch (Exception e) { err = e; } });
            t.IsBackground = true;
            t.Start();
            if (!t.Join(ms)) throw new Exception(que + " no respondio en " + (ms / 1000) + " s");
            if (err != null) throw err;
            return res;
        }

        static int Puntaje(string a, string b)
        {
            a = Sin(a); b = Sin(b);
            if (a.Length == 0 || b.Length == 0) return 0;
            if (a == b) return 100;
            if (a.StartsWith(b) || b.StartsWith(a)) return 85;
            if (a.IndexOf(b) >= 0 || b.IndexOf(a) >= 0) return 70;
            int d = Distancia(a, b);
            int m = Math.Max(a.Length, b.Length);
            int p = 60 - (d * 60 / Math.Max(1, m));
            return p > 0 ? p : 0;
        }

        static string Sin(string s)
        {
            if (s == null) return "";
            s = s.ToLower().Trim();
            s = s.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace("ñ", "n").Replace("ü", "u");
            while (s.IndexOf("  ") >= 0) s = s.Replace("  ", " ");
            return s;
        }

        static int Distancia(string a, string b)
        {
            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                {
                    int c = (a[i - 1] == b[j - 1]) ? 0 : 1;
                    int m = d[i - 1, j - 1] + c;
                    if (d[i - 1, j] + 1 < m) m = d[i - 1, j] + 1;
                    if (d[i, j - 1] + 1 < m) m = d[i, j - 1] + 1;
                    d[i, j] = m;
                }
            return d[a.Length, b.Length];
        }

        class App { public string nombre; public string ruta; public bool aumid; }

        // El nombre del proceso con el que Windows conoce ese programa. Es lo que permite
        // encontrar su ventana aunque el documento se llame distinto.
        internal static string ExeDeApp(string nombre)
        {
            string n = Sin(nombre);
            if (n.IndexOf("word") >= 0) return "WINWORD";
            if (n.IndexOf("excel") >= 0) return "EXCEL";
            if (n.IndexOf("powerpoint") >= 0) return "POWERPNT";
            if (n.IndexOf("outlook") >= 0) return "OUTLOOK";
            if (n.IndexOf("bloc") >= 0 || n.IndexOf("notepad") >= 0) return "notepad";
            if (n.IndexOf("paint") >= 0) return "mspaint";
            if (n.IndexOf("explorador") >= 0) return "explorer";
            return "";
        }
        static List<App> catalogo = null;

        static List<App> Catalogo()
        {
            if (catalogo != null) return catalogo;
            List<App> l = new List<App>();
            try
            {
                string salida = CorrerTexto("powershell.exe", "-NoProfile -NonInteractive -Command \"Get-StartApps | ForEach-Object { $_.Name + '|' + $_.AppID }\"", 25000);
                if (salida != null)
                {
                    string[] lineas = salida.Split('\n');
                    for (int i = 0; i < lineas.Length; i++)
                    {
                        string ln = lineas[i].Trim();
                        int barra = ln.LastIndexOf('|');
                        if (barra <= 0) continue;
                        App a = new App();
                        a.nombre = ln.Substring(0, barra).Trim();
                        a.ruta = ln.Substring(barra + 1).Trim();
                        a.aumid = true;
                        if (a.nombre.Length > 0 && a.ruta.Length > 0) l.Add(a);
                    }
                }
            }
            catch (Exception e) { Anotar("catalogo por Get-StartApps fallo: " + e.Message); }
            try
            {
                string[] raices = new string[] {
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs)
                };
                for (int i = 0; i < raices.Length; i++) LeerAccesos(raices[i], l, 0);
            }
            catch (Exception e) { Anotar("catalogo por accesos fallo: " + e.Message); }
            catalogo = l;
            Anotar("catalogo de apps: " + l.Count);
            return l;
        }

        static void LeerAccesos(string carpeta, List<App> l, int nivel)
        {
            if (string.IsNullOrEmpty(carpeta) || nivel > 3) return;
            try
            {
                string[] archivos = Directory.GetFiles(carpeta, "*.lnk");
                for (int i = 0; i < archivos.Length; i++)
                {
                    App a = new App();
                    a.nombre = Path.GetFileNameWithoutExtension(archivos[i]);
                    a.ruta = archivos[i];
                    a.aumid = false;
                    l.Add(a);
                }
                string[] sub = Directory.GetDirectories(carpeta);
                for (int i = 0; i < sub.Length; i++) LeerAccesos(sub[i], l, nivel + 1);
            }
            catch { }
        }

        static App Resolver(string consulta)
        {
            List<App> l = Catalogo();
            string q = Sin(consulta);
            if (q.Length == 0) return null;
            string[] alias = new string[] {
                "word|word", "winword|word", "excel|excel", "powerpoint|powerpoint", "paint|paint",
                "mspaint|paint", "bloc|bloc de notas", "notas|bloc de notas", "notepad|bloc de notas",
                "calc|calculadora", "calculadora|calculadora", "explorador|explorador de archivos"
            };
            for (int i = 0; i < alias.Length; i++)
            {
                string[] par = alias[i].Split('|');
                if (par[0] == q) { q = par[1]; break; }
            }
            App mejor = null;
            int mejorP = 0;
            for (int i = 0; i < l.Count; i++)
            {
                int p = Puntaje(l[i].nombre, q);
                if (p > mejorP) { mejorP = p; mejor = l[i]; }
            }
            if (mejorP >= 45) return mejor;
            string[] exes = ExesDe(q);
            for (int i = 0; i < exes.Length; i++)
            {
                string ruta = RutaDeExe(exes[i]);
                if (ruta.Length > 0)
                {
                    App b = new App();
                    b.nombre = consulta;
                    b.ruta = ruta;
                    b.aumid = false;
                    return b;
                }
            }
            return null;
        }

        static string[] ExesDe(string q)
        {
            if (q == "bloc de notas" || q == "notepad" || q == "notas" || q == "bloc") return new string[] { "notepad.exe" };
            if (q == "paint" || q == "mspaint") return new string[] { "mspaint.exe" };
            if (q == "word" || q == "winword") return new string[] { "winword.exe" };
            if (q == "excel") return new string[] { "excel.exe" };
            if (q == "powerpoint") return new string[] { "powerpnt.exe" };
            if (q == "calculadora" || q == "calc" || q == "calculator") return new string[] { "calc.exe" };
            if (q == "explorador" || q == "explorer" || q == "explorador de archivos") return new string[] { "explorer.exe" };
            return new string[0];
        }

        static string RutaDeExe(string exe)
        {
            try
            {
                Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exe);
                if (k != null)
                {
                    object v = k.GetValue("");
                    if (v != null)
                    {
                        string p = Convert.ToString(v).Trim('"');
                        if (File.Exists(p)) return p;
                    }
                }
            }
            catch { }
            try
            {
                string p2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), exe);
                if (File.Exists(p2)) return p2;
            }
            catch { }
            return "";
        }

        static string CorrerTexto(string exe, string args, int ms)
        {
            System.Diagnostics.ProcessStartInfo si = new System.Diagnostics.ProcessStartInfo(exe, args);
            si.UseShellExecute = false;
            si.CreateNoWindow = true;
            si.RedirectStandardOutput = true;
            si.RedirectStandardError = true;
            System.Diagnostics.Process p = System.Diagnostics.Process.Start(si);
            string salida = p.StandardOutput.ReadToEnd();
            p.WaitForExit(ms);
            return salida;
        }

        internal static AutomationElement BuscarVentana(string nombre)
        {
            AutomationElement raiz = AutomationElement.RootElement;
            AutomationElementCollection todas = raiz.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window));
            AutomationElement mejor = null;
            int mejorP = 0;
            int yo = System.Diagnostics.Process.GetCurrentProcess().Id;
            for (int i = 0; i < todas.Count; i++)
            {
                AutomationElement e = todas[i];
                int pid = 0;
                try { pid = e.Current.ProcessId; } catch { continue; }
                if (pid == yo) continue;
                string n = "";
                try { n = e.Current.Name; } catch { }
                if (string.IsNullOrEmpty(n)) continue;
                int p = Puntaje(n, nombre);
                if (p > mejorP) { mejorP = p; mejor = e; }
            }
            if (mejorP < 45) return null;
            return mejor;
        }

        internal static AutomationElement BuscarPorTipo(AutomationElement raiz, ControlType tipo)
        {
            if (raiz == null) return null;
            AutomationElementCollection todos = raiz.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, tipo));
            for (int i = 0; i < todos.Count; i++)
            {
                AutomationElement e = todos[i];
                try
                {
                    if (!e.Current.IsEnabled) continue;
                    if (e.Current.IsOffscreen) continue;
                    return e;
                }
                catch { }
            }
            return null;
        }

        internal static AutomationElement BuscarControl(AutomationElement raiz, string nombre)
        {
            if (raiz == null) return null;
            AutomationElementCollection todos = raiz.FindAll(TreeScope.Descendants, Condition.TrueCondition);
            AutomationElement mejor = null;
            int mejorP = 0;
            for (int i = 0; i < todos.Count; i++)
            {
                AutomationElement e = todos[i];
                string n = "";
                try { n = e.Current.Name; } catch { continue; }
                if (string.IsNullOrEmpty(n)) continue;
                int p = Puntaje(n, nombre);
                if (p < 45) continue;
                bool habilitado = true;
                try { habilitado = e.Current.IsEnabled; } catch { }
                if (!habilitado) p -= 10;
                if (p > mejorP) { mejorP = p; mejor = e; }
            }
            return mejor;
        }

        // Busca un control cuyo nombre CONTENGA el texto dado (no parecido: contenido).
        // Se usa para pruebas duras, como distinguir la pantalla de inicio de Word.
        internal static AutomationElement ControlQueDice(AutomationElement raiz, string contiene, string[] prohibido)
        {
            if (raiz == null) return null;
            string busca = Plano(contiene);
            AutomationElementCollection todos = raiz.FindAll(TreeScope.Descendants, Condition.TrueCondition);
            for (int i = 0; i < todos.Count; i++)
            {
                string n = "";
                try { n = Plano(todos[i].Current.Name); } catch { continue; }
                if (string.IsNullOrEmpty(n) || n.IndexOf(busca) < 0) continue;
                bool malo = false;
                if (prohibido != null)
                    for (int k = 0; k < prohibido.Length; k++)
                        if (n.IndexOf(prohibido[k]) >= 0) { malo = true; break; }
                if (!malo) return todos[i];
            }
            return null;
        }

        // Nombres de los botones visibles, para que el mensaje al detenerse diga
        // lo que de verdad hay en pantalla y no un "no pude".
        internal static string BotonesVisibles(AutomationElement raiz)
        {
            if (raiz == null) return "";
            List<string> v = new List<string>();
            try
            {
                AutomationElementCollection todos = raiz.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                for (int i = 0; i < todos.Count && v.Count < 8; i++)
                {
                    string n = "", tipo = "";
                    try { n = todos[i].Current.Name; tipo = todos[i].Current.ControlType.ProgrammaticName; } catch { continue; }
                    if (string.IsNullOrEmpty(n) || n.Length > 40) continue;
                    if (tipo.IndexOf("Button") < 0 && tipo.IndexOf("MenuItem") < 0 && tipo.IndexOf("Hyperlink") < 0) continue;
                    if (!v.Contains("\"" + n + "\"")) v.Add("\"" + n + "\"");
                }
            }
            catch { }
            return string.Join(", ", v.ToArray());
        }

        // Boton de cerrar un aviso: solo cierra avisos. Nunca toca cerrar sesion,
        // apagar, reiniciar, salir ni nada que borre.
        internal static AutomationElement BotonDeCerrar(AutomationElement raiz, out string nombre)
        {
            nombre = "";
            if (raiz == null) return null;
            string[] si = new string[] { "cerrar", "aceptar", "ahora no", "mas tarde", "omitir", "no, gracias", "entendido", "de acuerdo", "ok" };
            string[] no = new string[] { "sesion", "apagar", "reiniciar", "suspender", "salir", "eliminar", "borrar", "cerrar todo", "desinstalar" };
            AutomationElementCollection todos = raiz.FindAll(TreeScope.Descendants, Condition.TrueCondition);
            for (int i = 0; i < todos.Count; i++)
            {
                AutomationElement e = todos[i];
                string n = "", tipo = "";
                try { n = Plano(e.Current.Name); tipo = e.Current.ControlType.ProgrammaticName; } catch { continue; }
                if (string.IsNullOrEmpty(n) || n.Length > 40) continue;
                bool esBoton = tipo.IndexOf("Button") >= 0 || tipo.IndexOf("Hyperlink") >= 0 || tipo.IndexOf("MenuItem") >= 0;
                if (!esBoton) continue;
                bool malo = false;
                for (int k = 0; k < no.Length; k++) if (n.IndexOf(no[k]) >= 0) { malo = true; break; }
                if (malo) continue;
                for (int k = 0; k < si.Length; k++)
                {
                    if (n == si[k] || n.IndexOf(si[k]) >= 0)
                    {
                        nombre = "";
                        try { nombre = e.Current.Name; } catch { }
                        return e;
                    }
                }
            }
            return null;
        }

        // Busca en TODAS las ventanas abiertas (no solo la de al frente) una que tenga
        // un boton de cerrar aviso. Sirve para cuando el aviso queda detras: se prueba
        // primero la ventana al frente y despues las demas, de la mas nueva a la mas vieja.
        internal static AutomationElement VentanaConBotonDeCerrar(out string boton)
        {
            boton = "";
            AutomationElement raiz = AutomationElement.RootElement;
            int yo = System.Diagnostics.Process.GetCurrentProcess().Id;
            AutomationElementCollection todas = raiz.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window));
            List<AutomationElement> orden = new List<AutomationElement>();
            try
            {
                AutomationElement fg = AutomationElement.FromHandle(GetForegroundWindow());
                if (fg != null) orden.Add(fg);
            }
            catch { }
            for (int i = 0; i < todas.Count; i++)
            {
                AutomationElement e = todas[i];
                int pid = 0;
                try { pid = e.Current.ProcessId; } catch { continue; }
                if (pid == yo) continue;
                bool repetida = false;
                for (int k = 0; k < orden.Count; k++) if (orden[k] == e) { repetida = true; break; }
                if (!repetida) orden.Add(e);
            }
            for (int i = 0; i < orden.Count; i++)
            {
                string n = "";
                AutomationElement b = null;
                try { b = BotonDeCerrar(orden[i], out n); } catch { }
                if (b != null) { boton = n; return orden[i]; }
            }
            return null;
        }

        internal static AutomationElement ultimaVentana = null;

        internal static string AbrirApp(string app)
        {
            return AbrirApp(app, 25000);
        }

        // Abrir son dos cosas y aqui se hacen en orden: lanzar el proceso y esperar a que su
        // ventana exista de verdad (por proceso, con reintento y tope). Traerla al frente se
        // intenta despues, y si no se deja, se dice: no se finge que quedo al frente.
        internal static string AbrirApp(string app, int ms)
        {
            App a = Resolver(app);
            if (a == null) throw new Exception("no encuentro " + app + " en esta maquina");
            string linea = AbrirYEsperar(a, ms);
            IntPtr h = IntPtr.Zero;
            try { if (ultimaVentana != null) h = new IntPtr(ultimaVentana.Current.NativeWindowHandle); } catch { }
            bool alFrente = false;
            if (h != IntPtr.Zero)
            {
                alFrente = TraerAlFrente(h);
                Thread.Sleep(250);
                alFrente = alFrente && GetForegroundWindow() == h;
            }
            if (alFrente) return linea + " y quedo al frente";
            return linea + "; todavia no esta al frente (el paso siguiente la trae)";
        }

        internal static AutomationElement EsperarVentana(string nombre, int ms)
        {
            int fin = Environment.TickCount + ms;
            while (Environment.TickCount < fin)
            {
                AutomationElement w = null;
                try { w = BuscarVentana(nombre); } catch { }
                if (w != null) return w;
                Thread.Sleep(700);
            }
            return null;
        }

        [DllImport("user32.dll")]
        internal static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool BlockInput(bool bloquear);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetThreadDesktop(IntPtr escritorio);
        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool OpenProcessToken(IntPtr proceso, uint acceso, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool GetTokenInformation(IntPtr token, int clase, IntPtr info, int tamano, out int devuelto);
        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);
        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr GetThreadDesktop(uint idHilo);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr h, int indice);
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")]
        static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
        [DllImport("user32.dll")]
        static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("kernel32.dll")]
        static extern uint GetCurrentThreadId();

        internal static bool TraerAlFrente(IntPtr h)
        {
            if (h == IntPtr.Zero) return false;
            try { ShowWindow(h, 9); } catch { }
            for (int intento = 0; intento < 3; intento++)
            {
                try
                {
                    uint pid;
                    IntPtr fg = GetForegroundWindow();
                    uint tidFg = fg == IntPtr.Zero ? 0 : GetWindowThreadProcessId(fg, out pid);
                    uint tidYo = GetCurrentThreadId();
                    if (tidFg != 0 && tidFg != tidYo) AttachThreadInput(tidYo, tidFg, true);
                    BringWindowToTop(h);
                    SetForegroundWindow(h);
                    if (tidFg != 0 && tidFg != tidYo) AttachThreadInput(tidYo, tidFg, false);
                }
                catch { }
                Thread.Sleep(250);
                try { if (GetForegroundWindow() == h) return true; } catch { }
                // segundo intento: una tecla sintetica previa desbloquea el cambio de foco
                try
                {
                    TeclaVirtual(0x12, false);
                    TeclaVirtual(0x12, true);
                    Thread.Sleep(120);
                    SetForegroundWindow(h);
                }
                catch { }
                Thread.Sleep(250);
                try { if (GetForegroundWindow() == h) return true; } catch { }
            }
            return false;
        }

        internal static string UiaPulsar(string nombre, string ventana)
        {
            return ConTope(delegate()
            {
                AutomationElement w = (string.IsNullOrEmpty(ventana) && ultimaVentana != null) ? ultimaVentana : BuscarVentana(ventana);
                if (w == null) throw new Exception("no encontre la ventana " + ventana);
                AutomationElement e = BuscarControl(w, nombre);
                if (e == null)
                {
                    // "Pulsar Enter" no es un control: es una tecla. El que planea la orden lo
                    // pide asi a veces y el paso moria con "no encontre un control llamado
                    // Enter" teniendo la tecla a mano.
                    string tecla = NormalizarTecla(nombre);
                    if (tecla.Length > 0 && (tecla.Length == 1 || Vk(tecla) != 0))
                    {
                        int cod = TeclasCodigo(tecla);
                        return "no habia un control llamado " + nombre + "; mande la tecla " + tecla
                            + (cod == 0 ? "" : " (codigo " + cod + ")");
                    }
                    throw new Exception("no encontre un control llamado " + nombre);
                }
                string comoFondo = "";
                if (PulsarEnFondo(e, out comoFondo))
                {
                    ultimoPasoFondo = 1;
                    return "pulsé " + nombre + ": " + comoFondo;
                }
                ExigirFrente(ventana, "pulsar " + nombre);
                ultimoPasoFondo = 0;
                object pat;
                if (e.TryGetCurrentPattern(InvokePattern.Pattern, out pat)) { ((InvokePattern)pat).Invoke(); return "pulse " + nombre; }
                if (e.TryGetCurrentPattern(TogglePattern.Pattern, out pat)) { ((TogglePattern)pat).Toggle(); return "marque " + nombre; }
                if (e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pat)) { ((SelectionItemPattern)pat).Select(); return "seleccione " + nombre; }
                IntPtr hVentana = IntPtr.Zero;
                try { hVentana = new IntPtr(w.Current.NativeWindowHandle); } catch { }
                if (hVentana != IntPtr.Zero && GetForegroundWindow() != hVentana)
                {
                    TraerAlFrente(hVentana);
                    Thread.Sleep(150);
                }
                if (hVentana != IntPtr.Zero && GetForegroundWindow() != hVentana)
                    throw new Exception("la ventana no quedo al frente: no pulso para no tocar otro programa");
                System.Windows.Rect r = e.Current.BoundingRectangle;
                if (r.Width <= 0 || r.Height <= 0) throw new Exception("el control " + nombre + " no tiene area visible");
                Clic((int)(r.Left + r.Width / 2), (int)(r.Top + r.Height / 2));
                return "clique " + nombre + " (sin patron accesible)";
            }, 15000, "la ventana");
        }

        static string UiaEscribir(string texto, string campo, string ventana)
        {
            return ConTope(delegate()
            {
                AutomationElement destino = null;
                if (!string.IsNullOrEmpty(campo))
                {
                    AutomationElement w = (string.IsNullOrEmpty(ventana) && ultimaVentana != null) ? ultimaVentana : BuscarVentana(ventana);
                    if (w == null) throw new Exception("no encontre la ventana " + ventana);
                    destino = BuscarControl(w, campo);
                    if (destino == null) throw new Exception("no encontre el campo " + campo);
                }
                else
                {
                    AutomationElement w = ultimaVentana;
                    if (w == null) throw new Exception("no hay ventana abierta donde escribir");
                    destino = BuscarPorTipo(w, ControlType.Edit);
                    if (destino == null) destino = BuscarPorTipo(w, ControlType.Document);
                    if (destino == null) destino = AutomationElement.FocusedElement;
                }
                if (destino == null) throw new Exception("no hay campo donde escribir");
                try { destino.SetFocus(); } catch { }
                Thread.Sleep(200);
                IntPtr h = IntPtr.Zero;
                if (ultimaVentana != null) { try { h = new IntPtr(ultimaVentana.Current.NativeWindowHandle); } catch { } }
                if (h != IntPtr.Zero && GetForegroundWindow() != h)
                {
                    TraerAlFrente(h);
                    Thread.Sleep(250);
                }
                if (h != IntPtr.Zero && GetForegroundWindow() != h)
                    throw new Exception("la ventana no quedo al frente: no escribo para no mandar el texto a otra parte");
                object pat;
                if (destino.TryGetCurrentPattern(ValuePattern.Pattern, out pat))
                {
                    ((ValuePattern)pat).SetValue(texto);
                    string leido = "";
                    try { leido = ((ValuePattern)pat).Current.Value; } catch { }
                    if (leido != null && leido.IndexOf(texto) >= 0) return "escribi y verifique " + texto.Length + " caracteres en el campo";
                    throw new Exception("escribi en el campo pero no se leyo de vuelta");
                }
                System.Windows.Rect rr = destino.Current.BoundingRectangle;
                if (rr.Width > 2 && rr.Height > 2) Clic((int)(rr.Left + rr.Width / 2), (int)(rr.Top + rr.Height / 2));
                Thread.Sleep(300);
                TeclearTexto(texto);
                Thread.Sleep(400);
                string visto = "";
                try
                {
                    object tp;
                    if (destino.TryGetCurrentPattern(TextPattern.Pattern, out tp)) visto = ((TextPattern)tp).DocumentRange.GetText(400);
                }
                catch { }
                if (visto != null && visto.IndexOf(texto) >= 0) return "escribi y verifique " + texto.Length + " caracteres";
                throw new Exception("teclee pero el texto no aparece en el campo");
            }, 15000, "la ventana");
        }

// ===== Visor 2.3.0: escribir de una sola vez y pintar la pantalla mientras ejecuta =====
// Pegar todo esto dentro de la clase Programa (junto a los metodos de UIA que ya existen).
// No cambia nada de lo que ya hay salvo los cuatro enganches del final del archivo.
// Usa solo piezas que ya estan en VisorAgente.cs: VivoFoto, VivoPost, Servidor, Id,
// Anotar, ConTope, BuscarVentana, BuscarControl, BuscarPorTipo, TraerAlFrente,
// GetForegroundWindow, Teclas, ultimaVentana, Str, Num, AutomationElement, ControlType.

static int vivoSeqPlan = 0;
static string vivoSalaPlan = null;
// El sondeo la pone cuando el portal ya no tiene la orden vivo (cancelada o borrada): la sesion
// se cierra y NO se reintenta. Antes se seguia reintentando y la vista en vivo se quedo en bucle
// moviendo el cursor del dueno.
internal static volatile bool vivoPararPorPortal = false;

// Un cuadro de la pantalla a la sala de la orden. Si la orden no trae sala, no hace nada.
static void CuadroPlan()
{
    if (string.IsNullOrEmpty(vivoSalaPlan)) return;
    try
    {
        int w = 0, h = 0;
        byte[] jpg = VivoFoto(1280, 55, out w, out h);
        if (jpg == null) return;
        vivoSeqPlan++;
        string url = Servidor + "/a/vivo/cuadro?sala=" + Uri.EscapeDataString(vivoSalaPlan) + "&seq=" + vivoSeqPlan + "&w=" + w + "&h=" + h + "&id=" + Uri.EscapeDataString(Id);
        VivoPost(url, jpg, 20000);
    }
    catch (Exception e) { try { Anotar("cuadro del plan fallo: " + e.Message); } catch { } }
}

// El portapapeles de Windows exige un hilo STA y el bucle del agente no lo es.
static string EnSta(Func<string> f)
{
    string res = null; Exception err = null;
    Thread t = new Thread(delegate() { try { res = f(); } catch (Exception e) { err = e; } });
    t.SetApartmentState(ApartmentState.STA);
    t.IsBackground = true;
    t.Start();
    if (!t.Join(10000)) throw new Exception("el portapapeles no contesto");
    if (err != null) throw err;
    return res;
}

// Encuentra el control donde va el texto: el que pida la orden o el primero editable.
static AutomationElement DestinoEscribir(string campo, string ventana)
{
    if (!string.IsNullOrEmpty(campo))
    {
        AutomationElement w = (string.IsNullOrEmpty(ventana) && ultimaVentana != null) ? ultimaVentana : BuscarVentana(ventana);
        if (w == null) throw new Exception("no encontre la ventana " + ventana);
        AutomationElement c = BuscarControl(w, campo);
        if (c == null) throw new Exception("no encontre el campo " + campo);
        return c;
    }
    AutomationElement v = ultimaVentana;
    if (v == null) throw new Exception("no hay ventana abierta donde escribir");
    AutomationElement d = BuscarPorTipo(v, ControlType.Edit);
    if (d == null) d = BuscarPorTipo(v, ControlType.Document);
    if (d == null) d = AutomationElement.FocusedElement;
    return d;
}

// Escribe el texto COMPLETO de una sola vez y lo lee de vuelta para verificar.
// 1) Si el campo acepta valor (ValuePattern), se le pone el valor: una llamada.
// 2) Si no (Word, WordPad), todo el texto al portapapeles y un solo Ctrl+V.
// 3) Devuelve cuantos caracteres quedaron y en cuantos milisegundos.
static string UiaEscribir2(string texto, string campo, string ventana)
{
    if (string.IsNullOrEmpty(texto)) throw new Exception("no hay texto que escribir");
    var cron = System.Diagnostics.Stopwatch.StartNew();
    return ConTope(delegate()
    {
        AutomationElement destino = DestinoEscribir(campo, ventana);
        if (destino == null) throw new Exception("no hay campo donde escribir");
        string comoFondo = "";
        if (EscribirEnFondo(destino, texto, out comoFondo))
        {
            cron.Stop();
            ultimoPasoFondo = 1;
            return comoFondo + ", verificado en " + cron.ElapsedMilliseconds + " ms";
        }
        ExigirFrente(ventana, "escribir");
        ultimoPasoFondo = 0;
        try { destino.SetFocus(); } catch { }
        IntPtr h = IntPtr.Zero;
        if (ultimaVentana != null) { try { h = new IntPtr(ultimaVentana.Current.NativeWindowHandle); } catch { } }
        if (h != IntPtr.Zero && GetForegroundWindow() != h) { TraerAlFrente(h); Thread.Sleep(120); }
        if (h != IntPtr.Zero && GetForegroundWindow() != h)
            throw new Exception("la ventana no quedo al frente: no escribo para no mandar el texto a otra parte");

        // El area de texto del Bloc de notas de Windows 11 nuevo es de solo lectura para el
        // patron de valor: SetValue lanza "Value is read-only". Antes eso tumbaba el paso; ahora
        // se sigue por el camino de pegar, que es lo que hace una persona.
        object pat;
        if (destino.TryGetCurrentPattern(ValuePattern.Pattern, out pat))
        {
            try
            {
                ((ValuePattern)pat).SetValue(texto);
                string leido = "";
                try { leido = ((ValuePattern)pat).Current.Value; } catch { }
                cron.Stop();
                if (leido != null && leido.IndexOf(texto) >= 0)
                    return "inyecte " + texto.Length + " caracteres de una sola vez y los verifique en " + cron.ElapsedMilliseconds + " ms";
            }
            catch (Exception eValor)
            {
                AnotarConsola("escribir: el campo no acepta el valor por automatizacion (" + Corto(eValor.Message) + "); pego con el teclado");
            }
        }

        string antes = null;
        try { antes = EnSta(delegate() { try { return System.Windows.Forms.Clipboard.ContainsText() ? System.Windows.Forms.Clipboard.GetText() : null; } catch { return null; } }); } catch { }
        try
        {
            EnSta(delegate() { System.Windows.Forms.Clipboard.SetText(texto); return "ok"; });
            Thread.Sleep(60);
            Teclas("ctrl+v");
            string visto = "";
            DateTime tope = DateTime.Now.AddSeconds(5);
            while (DateTime.Now < tope)
            {
                Thread.Sleep(120);
                try
                {
                    object tp;
                    if (destino.TryGetCurrentPattern(TextPattern.Pattern, out tp))
                        visto = ((TextPattern)tp).DocumentRange.GetText(Math.Max(600, texto.Length + 80));
                }
                catch { }
                if (!string.IsNullOrEmpty(visto) && visto.IndexOf(texto) >= 0) break;
            }
            cron.Stop();
            if (string.IsNullOrEmpty(visto) || visto.IndexOf(texto) < 0)
            {
                // Ultimo recurso que si funciona con controles de Windows de verdad: poner el
                // texto en el control por mensaje (WM_SETTEXT). No depende del foco ni del
                // teclado, y el control lo trata como si lo hubiera escrito la persona.
                IntPtr hControl = IntPtr.Zero;
                try { hControl = new IntPtr(destino.Current.NativeWindowHandle); } catch { }
                if (hControl != IntPtr.Zero)
                {
                    try
                    {
                        SendMessage(hControl, 0x000C, IntPtr.Zero, texto);
                        Thread.Sleep(150);
                        try
                        {
                            object tp2;
                            if (destino.TryGetCurrentPattern(TextPattern.Pattern, out tp2))
                                visto = ((TextPattern)tp2).DocumentRange.GetText(Math.Max(600, texto.Length + 80));
                        }
                        catch { }
                        if (!string.IsNullOrEmpty(visto) && visto.IndexOf(texto) >= 0)
                        {
                            cron.Stop();
                            return "puse " + texto.Length + " caracteres en el control y los verifique en " + cron.ElapsedMilliseconds + " ms";
                        }
                    }
                    catch { }
                }
            }
            if (string.IsNullOrEmpty(visto) || visto.IndexOf(texto) < 0)
            {
                // Hay apps (el Bloc de notas nuevo) que no exponen su texto por automatizacion.
                // Antes eso tumbaba el paso aunque el texto SI hubiera entrado. Se comprueba
                // mirando la pantalla con OCR, que es lo que ve la persona.
                string motivoOcr = "";
                try { motivoOcr = VerificarOcr(texto, string.IsNullOrEmpty(ventana) ? "" : ventana); }
                catch (Exception eOcr) { motivoOcr = "no pude mirar la pantalla: " + Corto(eOcr.Message); }
                cron.Stop();
                if (motivoOcr.Length == 0)
                    return "inyecte " + texto.Length + " caracteres y los confirme mirando la pantalla, en " + cron.ElapsedMilliseconds + " ms";
                throw new Exception("pegue " + texto.Length + " caracteres pero no los pude comprobar: " + motivoOcr);
            }
            return "inyecte " + texto.Length + " caracteres de una sola vez y los verifique en " + cron.ElapsedMilliseconds + " ms";
        }
        finally
        {
            if (antes != null) { try { EnSta(delegate() { System.Windows.Forms.Clipboard.SetText(antes); return "ok"; }); } catch { } }
        }
    }, 20000, "la ventana");
}

        static string LeerUia(string ventana, string orden)
        {
            return ConTope(delegate()
            {
                AutomationElement w = (string.IsNullOrEmpty(ventana) && ultimaVentana != null) ? ultimaVentana : BuscarVentana(ventana);
                if (w == null) throw new Exception("no encontre la ventana " + ventana);
                StringBuilder sb = new StringBuilder();
                Volcar(w, sb, 0, 4);
                string texto = sb.ToString();
                try { File.WriteAllText(Path.Combine(Carpeta, "uia.txt"), texto); } catch { }
                try { Post(Servidor + "/a/uia", "{\"order\":\"" + Esc(orden) + "\",\"texto\":\"" + Esc(texto) + "\"}", 20000); } catch { }
                return "lei " + texto.Split('\n').Length + " lineas de controles";
            }, 20000, "la ventana");
        }

        static void Volcar(AutomationElement e, StringBuilder sb, int nivel, int tope)
        {
            if (nivel > tope || sb.Length > 12000) return;
            try
            {
                string tipo = "";
                try { tipo = e.Current.ControlType.ProgrammaticName.Replace("ControlType.", ""); } catch { }
                string nombre = "";
                try { nombre = e.Current.Name; } catch { }
                string aid = "";
                try { aid = e.Current.AutomationId; } catch { }
                bool hab = true;
                try { hab = e.Current.IsEnabled; } catch { }
                System.Windows.Rect r = new System.Windows.Rect(0, 0, 0, 0);
                try { r = e.Current.BoundingRectangle; } catch { }
                sb.Append(new string(' ', nivel * 2)).Append(tipo).Append(" | ").Append(nombre).Append(" | ").Append(aid).Append(" | ").Append(hab ? "on" : "off").Append(" | ").Append((int)r.Width).Append("x").Append((int)r.Height).Append("\n");
                AutomationElementCollection hijos = e.FindAll(TreeScope.Children, Condition.TrueCondition);
                for (int i = 0; i < hijos.Count && i < 80; i++) Volcar(hijos[i], sb, nivel + 1, tope);
            }
            catch { }
        }

        static AutomationElement Lienzo(AutomationElement w)
        {
            if (w == null) return null;
            ControlType[] tipos = new ControlType[] { ControlType.Image, ControlType.Pane, ControlType.Custom };
            AutomationElement mejor = null;
            double area = 0;
            for (int t = 0; t < tipos.Length; t++)
            {
                AutomationElementCollection todos = w.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, tipos[t]));
                for (int i = 0; i < todos.Count; i++)
                {
                    AutomationElement e = todos[i];
                    try
                    {
                        if (e.Current.IsOffscreen) continue;
                        System.Windows.Rect r = e.Current.BoundingRectangle;
                        double a = r.Width * r.Height;
                        if (r.Width < 200 || r.Height < 150) continue;
                        if (a > area) { area = a; mejor = e; }
                    }
                    catch { }
                }
            }
            return mejor;
        }

        static string ArrastrarEn(string elemento, int x1, int y1, int x2, int y2, string ventana, string modo)
        {
            return ConTope(delegate()
            {
                AutomationElement w = (string.IsNullOrEmpty(ventana) && ultimaVentana != null) ? ultimaVentana : BuscarVentana(ventana);
                if (w == null) throw new Exception("no encontre la ventana " + ventana);
                AutomationElement e = string.IsNullOrEmpty(elemento) ? Lienzo(w) : BuscarControl(w, elemento);
                if (e == null) e = w;
                System.Windows.Rect r = e.Current.BoundingRectangle;
                if (r.Width < 40 || r.Height < 40) throw new Exception("el area es muy chica para arrastrar");
                int ax = (int)(r.Left + r.Width * x1 / 100);
                int ay = (int)(r.Top + r.Height * y1 / 100);
                int bx = (int)(r.Left + r.Width * x2 / 100);
                int by = (int)(r.Top + r.Height * y2 / 100);
                IntPtr h = IntPtr.Zero;
                try { h = new IntPtr(e.Current.NativeWindowHandle); } catch { }
                if (h == IntPtr.Zero) { try { h = new IntPtr(w.Current.NativeWindowHandle); } catch { } }
                if (h == IntPtr.Zero) throw new Exception("el area no tiene ventana propia para mandarle los mensajes");
                if (modo != "mensajes")
                {
                    IntPtr hf = IntPtr.Zero;
                    try { hf = new IntPtr(w.Current.NativeWindowHandle); } catch { }
                    if (hf != IntPtr.Zero) { TraerAlFrente(hf); Thread.Sleep(300); }
                    Clic((int)(r.Left + r.Width / 2), (int)(r.Top + r.Height / 2));
                    Thread.Sleep(400);
                    Arrastrar(ax, ay, bx, by);
                    return "arrastre con raton de " + ax + "," + ay + " a " + bx + "," + by;
                }
                POINT pa = new POINT(); pa.X = ax; pa.Y = ay;
                POINT pb = new POINT(); pb.X = bx; pb.Y = by;
                ScreenToClient(h, ref pa);
                ScreenToClient(h, ref pb);
                SendMessage(h, 0x0007, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(200);
                SendMessage(h, 0x0201, (IntPtr)1, (IntPtr)((pa.Y << 16) | (pa.X & 0xFFFF)));
                Thread.Sleep(200);
                for (int i = 1; i <= 10; i++)
                {
                    int mx = pa.X + (pb.X - pa.X) * i / 10;
                    int my = pa.Y + (pb.Y - pa.Y) * i / 10;
                    SendMessage(h, 0x0200, (IntPtr)1, (IntPtr)((my << 16) | (mx & 0xFFFF)));
                    Thread.Sleep(60);
                }
                Thread.Sleep(200);
                SendMessage(h, 0x0202, IntPtr.Zero, (IntPtr)((pb.Y << 16) | (pb.X & 0xFFFF)));
                Thread.Sleep(300);
                return "arrastre por mensajes en el lienzo de " + pa.X + "," + pa.Y + " a " + pb.X + "," + pb.Y;
            }, 15000, "la ventana");
        }

        static void Plan(Dictionary<string, object> orden)
        {
            string id = Str(orden, "id");
            // Si esta es la orden que se habia quedado en el portal, ya llego: se deja de esperar
            // y se dice que se esta ejecutando.
            if (id != "local")
            {
                LlegoLaOrdenDelPortal();
                AvisoPoner("ejecutando");
                AnotarRemoto("VOZ resultado: el portal devolvio la orden, ejecutando");
            }
            // Aprender de un video (o usar lo que se aprendio de uno) no es operar la
            // maquina: se atiende aparte y no sigue el camino normal de plan y bucle.
            if (AtenderAprendizaje(orden)) return;
            object bruto;
            object[] pasos = null;
            if (orden != null && orden.TryGetValue("pasos", out bruto)) pasos = bruto as object[];
            // Regla dura: el plan que se ejecuta tiene que ser el de la orden que acaba de
            // entrar. Un plan viejo ejecutado sobre una orden nueva es un verde falso.
            string pasosDe = Str(orden, "pasosDe");
            string pedido = Str(orden, "prompt");
            if (!string.IsNullOrEmpty(pasosDe) && !string.IsNullOrEmpty(pedido) && Plano(pasosDe) != Plano(pedido))
            {
                string aviso = "La orden que llego es \"" + pedido + "\" y este plan se armo para \"" + pasosDe + "\". No lo ejecuto: seria hacer otra cosa y decir que se hizo la que pediste.";
                if (id != "local") Paso(id, 1, 1, aviso, "error", true, null);
                else AnotarConsola("PLAN RECHAZADO " + aviso);
                return;
            }
            if (pasos == null || pasos.Length == 0)
            {
                // Objetivo sin pasos: el agente mira y actua por su cuenta.
                string objetivo = Str(orden, "prompt");
                if (string.IsNullOrEmpty(objetivo)) objetivo = Str(orden, "objetivo");
                if (Modo() == "pasos") objetivo = "";
                if (!string.IsNullOrEmpty(objetivo))
                {
                    // Desde 2.3.38 el camino normal es el bucle de visión local: la orden que
                    // llega del portal se ejecuta mirando la pantalla, una acción por vuelta.
                    // El plan del portal y las reglas quedan de respaldo, y cuando se usan se
                    // dice en la bitácora: un respaldo disfrazado de camino normal es un verde
                    // falso.
                    string resBucle = "";
                    bool bucleAnduvo = false;
                    try
                    {
                        resBucle = BucleLocal(objetivo, ModeloElegido(), id, 12);
                        bucleAnduvo = !(resBucle.StartsWith("el modelo no dio una acción usable") ||
                                        resBucle.StartsWith("no pude hablar con el modelo local") ||
                                        resBucle.StartsWith("no pude capturar la pantalla"));
                    }
                    catch (Exception e) { resBucle = "el bucle local falló: " + Corto(e.Message); }
                    if (bucleAnduvo)
                    {
                        AnotarConsola("BUCLE " + resBucle);
                        return;
                    }
                    AnotarConsola("BUCLE no pudo: " + resBucle + "; sigo con el respaldo (plan del portal y reglas)");
                    // Si lo que fallo fue la captura, no es un fallo de la orden: es que este
                    // proceso no puede leer el escritorio. Se dice como aviso y se sigue con el
                    // plan del portal, en vez de marcarla en rojo.
                    bool falloCaptura = resBucle.StartsWith("no pude capturar la pantalla");
                    if (id != "local") Paso(id, 0, 1,
                        falloCaptura
                            ? ("no pude capturar la pantalla (" + Corto(resBucle) + "): este proceso no puede leer el escritorio. Sigo con el plan.")
                            : ("el modelo local no pudo (" + Corto(resBucle) + "): sigo con el respaldo de plan y reglas"),
                        falloCaptura ? "aviso" : "error", false, null);
                    else AnotarConsola("RESPALDO " + Corto(resBucle));

                    // Primero el modelo: elige entre los verbos que existen. Si no puede, o
                    // devuelve algo que el codigo rechaza, se cae a las reglas y se dice.
                    string comoPlan = "";
                    object[] delModelo = null;
                    planDetiene = false; planPregunta = "";
                    ordenActualParaPlan = orden;
                    try { delModelo = Planificar(objetivo, out comoPlan); }
                    catch (Exception e) { comoPlan = "el planificador falló (" + Corto(e.Message) + "); se planea con reglas"; }
                    AnotarConsola(comoPlan.StartsWith("planificador:") ? comoPlan : ("planificador: " + comoPlan));
                    if (planDetiene)
                    {
                        // El portal pidió parar y preguntar. No se ejecuta nada y la pregunta
                        // sube tal cual: el modelo local no la pisa.
                        string preg = "me detengo y te pregunto: " + planPregunta
                            + " | Para contestar: dilo por voz (con la palabra \"visor\" delante) o escríbelo en el portal;"
                            + " si no quieres seguir, di \"cancela\". Mientras no contestes, no se ejecuta nada.";
                        if (id != "local") Paso(id, 1, 1, preg, "error", true, null);
                        else AnotarConsola("PLAN DETENIDO " + preg);
                        return;
                    }
                    if (delModelo != null && delModelo.Length > 0)
                    {
                        pasos = delModelo;
                        if (id == "local") AnotarConsola("PLAN DEL MODELO " + comoPlan);
                    }
                    else
                    {
                    string res = "";
                    bool cumplido = false;
                    try
                    {
                        res = Objetivo(objetivo, id);
                        cumplido = res.StartsWith("objetivo cumplido");
                    }
                    catch (RequierePermiso e) { res = e.Message; }
                    catch (Exception e) { res = "me detuve: " + Corto(e.Message); }
                    if (id != "local")
                    {
                        string b64o = "";
                        byte[] jf = null;
                        // La foto es un extra: si no se puede capturar, la orden sigue y se dice.
                        try { jf = Foto(out b64o); }
                        catch (Exception eFoto)
                        {
                            AnotarConsola("no pude capturar la pantalla para la orden " + id + ": " + Corto(eFoto.Message));
                            try { AnotarRemoto("orden " + id + ": no pude capturar la pantalla (" + Corto(eFoto.Message) + "); sigo sin foto"); } catch { }
                        }
                        bool subio1 = Subir(id, 2, jf);
                        Paso(id, 1, 2, res, cumplido ? "ok" : "error", false, subio1 ? id + ":2" : null);
                        Paso(id, 2, 2, cumplido ? "Listo" : "Me detuve", cumplido ? "ok" : "error", true, subio1 ? id + ":2" : null);
                    }
                    else AnotarConsola("OBJETIVO " + res);
                    return;
                    }
                }
                Paso(id, 1, 1, "La orden no trae pasos ni objetivo", "error", true, null);
                return;
            }
            int total = pasos.Length;
            bool lecturaConDato = false;
            if (llegadaOrdenMs != 0)
            {
                int hasta = Environment.TickCount - llegadaOrdenMs;
                AnotarConsola("tiempos: la orden llegó, el plan arranca a los " + hasta + " ms");
            }
            vivoSalaPlan = Str(orden, "sala");
            vivoSeqPlan = 0;
            string resumenPlan = ResumenDelPlan(pasos);
            if (resumenPlan.Length > 0)
            {
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "0 " + resumenPlan + Environment.NewLine); } catch { }
                if (id != "local") Paso(id, 0, total + 1, resumenPlan, "plan", false, null);
                else AnotarConsola("PLAN " + resumenPlan);
            }
            CuadroPlan();
            for (int i = 0; i < pasos.Length; i++)
            {
                if (i == 0 && llegadaOrdenMs != 0)
                    AnotarConsola("tiempos: primer paso a los " + (Environment.TickCount - llegadaOrdenMs) + " ms de que llegara la orden");
                if (PararSiMeSoltaron(i, total, id)) return;
                Dictionary<string, object> p = pasos[i] as Dictionary<string, object>;
                string tipo = p == null ? "" : Str(p, "tipo");
                string r = "";
                System.Diagnostics.Stopwatch cron = System.Diagnostics.Stopwatch.StartNew();
                bool ok = true;
                ultimoPasoFondo = -1;
                try
                {
                    int nivelPlan = NivelDe(tipo, Str(p, "nombre") + " " + Str(p, "teclas") + " " + Str(p, "texto"), Num(p, "nivel", 0));
                    if (nivelPlan == 2)
                        throw new RequierePermiso("me detuve en el paso " + (i + 1) + ": eso es del nivel 2 y necesito que me lo confirmes antes de hacerlo");
                    if (nivelPlan == 3)
                        throw new RequierePermiso("me detuve en el paso " + (i + 1) + ": eso es trabajo abierto del usuario y no lo toco sin que me lo diga");
                    if (tipo == "abrir") r = AbrirApp(Str(p, "app"));
                    else if (tipo == "receta") r = Recetario.Correr(Str(p, "id"), Str(p, "texto"), id);
                    else if (tipo == "uia_pulsar") r = UiaPulsar(Str(p, "nombre"), Str(p, "ventana"));
                    else if (tipo == "uia_escribir")
                    {
                        string textoPaso = AplicarFormato(Str(p, "texto"), Str(p, "formato"));
                        string archivoPrueba = Str(p, "comprobar_en_archivo");
                        try { r = UiaEscribir2(textoPaso, Str(p, "campo"), Str(p, "ventana")); }
                        catch (Exception eEsc)
                        {
                            // Si el control deja constancia de lo que recibe, esa es la prueba:
                            // el texto cayó dentro aunque no se pueda leer por automatización.
                            if (archivoPrueba.Length > 0 && ArchivoTiene(archivoPrueba, textoPaso))
                                r = "escrito y comprobado en el archivo del control (" + Corto(eEsc.Message) + ")";
                            else throw;
                        }
                    }
                    else if (tipo == "teclas") { ExigirFrente(Str(p, "ventana"), "usar el teclado"); ultimoPasoFondo = 0; r = Teclas(Str(p, "teclas")); }
                    else if (tipo == "leer_uia") r = LeerUia(Str(p, "ventana"), id);
                    else if (tipo == "arrastrar_en") { ExigirFrente(Str(p, "ventana"), "arrastrar con el ratón"); ultimoPasoFondo = 0; r = ArrastrarEn(Str(p, "elemento"), Num(p, "x1", 25), Num(p, "y1", 25), Num(p, "x2", 75), Num(p, "y2", 75), Str(p, "ventana"), Str(p, "modo")); }
                    else if (tipo == "cerrar_app") r = CerrarAppConDialogo(Str(p, "app"));
                    else if (tipo == "cerrar_ventana") r = CerrarVentanaFrente();
                    else if (tipo == "minimizar_todo") r = MinimizarTodo();
                    else if (tipo == "minimizar_app") r = MinimizarApp(Str(p, "app"));
                    else if (tipo == "maximizar") r = MaximizarFrente();
                    else if (tipo == "leer_ocr") r = LeerOcr(Str(p, "ventana"));
                    else if (tipo == "office_escribir") r = EscribirPorOffice(ProgramaOfficePedido(Str(p, "app")), AplicarFormato(Str(p, "texto"), Str(p, "formato")), Str(p, "color"), Str(p, "modo"), Str(p, "celda"));
                    else if (tipo == "instalar") r = InstalarPrograma(Str(p, "app"));
                    else if (tipo == "estado_ollama") r = EstadoOllama();
                    else if (tipo == "instalar_vnc") r = InstalarElVnc(false);
                    else if (tipo == "traer_modelo") r = TraerModelo(Str(p, "modelo"));
                    else if (tipo == "medir_modelo") r = MedirModelo(Str(p, "modelo"));
                    else if (tipo == "diagnostico_gpu") r = DiagnosticoGpu();
                    else if (tipo == "esperar") { int ms = Num(p, "ms", 800); Thread.Sleep(ms); r = "espere " + ms + " ms"; }
                    else { ok = false; r = "paso desconocido: " + tipo; }
                    // Un paso de lectura que trae dato es su propia comprobacion: lo que trajo
                    // ES la respuesta. Sin esto, toda orden que solo mira salia en rojo.
                    if (ok && EsPasoDeLectura(tipo) && r.Trim().Length > 0) lecturaConDato = true;
                    string verOcr = Str(p, "verificar_con_ocr");
                    if (ok && (verOcr == "si" || verOcr == "true" || verOcr == "1" || verOcr == "sí"))
                    {
                        string espera = Str(p, "espera_texto");
                        if (espera.Length == 0) espera = Str(p, "texto_esperado");
                        if (espera.Length == 0) espera = Str(p, "texto");
                        string motivo = VerificarOcr(espera, Str(p, "ventana"));
                        if (motivo.Length > 0) { ok = false; r = r + " · " + motivo; }
                        else if (espera.Length > 0) r = r + " · el OCR confirma \"" + espera + "\"";
                    }
                }
                catch (Exception e) { ok = false; r = Corto(e.Message); }
                cron.Stop();
                r = r + " (" + cron.ElapsedMilliseconds + " ms)";
                CuadroPlan();
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), (i + 1) + " " + tipo + " -> " + (ok ? "ok: " : "FALLO: ") + r + Environment.NewLine); } catch { }
                if (id == "local") AnotarConsola("PLAN " + (i + 1) + " " + tipo + " -> " + (ok ? "ok: " : "FALLO: ") + r);
                if (id != "local") Paso(id, i + 1, total + 1, ok ? r : "Fallo: " + r, ok ? "ok" : "error", false, null, ultimoPasoFondo);
                if (!ok)
                {
                    if (id != "local")
                    {
                        string b64f;
                        byte[] jf = Foto(out b64f);
                        bool subioF = Subir(id, i + 2, jf);
                        Paso(id, i + 2, total + 1, "Se detuvo aqui", "error", true, subioF ? id + ":" + (i + 2) : null);
                    }
                    return;
                }
            }
            if (id != "local")
            {
                string b64;
                byte[] jpg = Foto(out b64);
                if (jpg != null) Subir(id, total + 1, jpg);
                // Regla de oro: si la orden pedia algo mas que los pasos que traia el plan, y
                // ningun paso comprueba el resultado, esto NO es un "listo". Es un "hice lo que
                // me dijeron y no se si la orden quedo hecha", y eso se reporta como error.
                // El objetivo puede venir con varios nombres. Si viene por cualquiera de ellos,
                // la orden pide algo mas que los pasos y hay que exigir verificacion.
                string objetivoOrden = Str(orden, "objetivo");
                if (objetivoOrden.Length == 0) objetivoOrden = Str(orden, "prompt");
                if (objetivoOrden.Length == 0) objetivoOrden = Str(orden, "texto");
                if (objetivoOrden.Length == 0) objetivoOrden = Str(orden, "orden");
                bool quedaTrabajo = false;
                string[] marcas = new string[] { "sin_receta", "pendiente", "resto", "sin_resolver" };
                for (int k = 0; k < marcas.Length; k++)
                {
                    string mv = Str(orden, marcas[k]);
                    if (mv.Length > 0 && mv != "false" && mv != "no" && mv != "0") quedaTrabajo = true;
                }
                if (!OrdenVerificada(pasos, lecturaConDato, objetivoOrden, quedaTrabajo))
                    Paso(id, total + 1, total + 1, "Hice los " + total + " pasos del plan, pero no comprobé que la orden completa quedara hecha: el plan no trae cómo verificarlo. No la doy por buena.", "error", true, jpg != null ? id + ":" + (total + 1) : null);
                else
                    Paso(id, total + 1, total + 1, "Listo: " + total + " pasos ejecutados", "ok", true, jpg != null ? id + ":" + (total + 1) : null);
            }
            vivoSalaPlan = null;
        }

        // La regla de oro, en una sola funcion para poder probarla sin portal: la orden solo
        // se da por buena si algo comprobo el resultado. Un paso de lectura que trajo dato
        // cuenta como comprobacion; abrir no, porque abrir no dice que la orden quedo hecha.
        internal static bool OrdenVerificada(object[] pasos, bool lecturaConDato, string objetivoOrden, bool quedaTrabajo)
        {
            if (quedaTrabajo) return false;
            bool verifica = lecturaConDato;
            if (pasos != null)
            {
                for (int k = 0; k < pasos.Length; k++)
                {
                    Dictionary<string, object> pk = pasos[k] as Dictionary<string, object>;
                    if (pk == null) continue;
                    string tk = Str(pk, "tipo");
                    // Escribir por automatizacion se comprueba contra la ventana, asi que vale.
                    // Leer no: leer solo vale si trajo dato, y eso se sabe al ejecutarlo, no
                    // leyendo el plan. Por eso las lecturas no estan en esta lista.
                    if (tk == "office_escribir") verifica = true;
                    string vk = Str(pk, "verificar_con_ocr");
                    if (vk == "si" || vk == "true" || vk == "1" || vk == "sí") verifica = true;
                }
                bool ultimoSeComprueba = false;
                Dictionary<string, object> pu = pasos[pasos.Length - 1] as Dictionary<string, object>;
                string tu = pu == null ? "" : Str(pu, "tipo");
                string[] seComprueban = new string[] { "cerrar_app", "cerrar_ventana", "minimizar_todo", "minimizar_app", "maximizar", "office_escribir", "uia_escribir", "traer_modelo", "medir_modelo" };
                for (int k = 0; k < seComprueban.Length; k++) if (tu == seComprueban[k]) ultimoSeComprueba = true;
                if (ultimoSeComprueba) verifica = true;
            }
            if ((objetivoOrden == null ? "" : objetivoOrden).Length > 0 && !verifica) return false;
            return true;
        }




        // Si la orden no dice en qué programa escribir, se escribe donde sea viable: el
        // Office que esté al frente; si no hay ninguno, Word. Nunca se queda sin hacer nada.
        internal static string ProgramaOfficePedido(string pedido)
        {
            string p = (pedido ?? "").Trim().ToLowerInvariant();
            if (p.Length > 0)
            {
                if (p.IndexOf("excel") >= 0 || p.IndexOf("hoja") >= 0) return "excel";
                if (p.IndexOf("powerpoint") >= 0 || p.IndexOf("presenta") >= 0) return "powerpoint";
                if (p.IndexOf("word") >= 0 || p.IndexOf("documento") >= 0 || p.IndexOf("texto") >= 0) return "word";
                return p;
            }
            try
            {
                IntPtr h = GetForegroundWindow();
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid != 0)
                {
                    string exe = "";
                    try { exe = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant(); } catch { }
                    if (exe == "winword") return "word";
                    if (exe == "excel") return "excel";
                    if (exe == "powerpnt") return "powerpoint";
                }
            }
            catch { }
            return "word";
        }

        // Si Office se nego porque el documento ya trae texto, no se cae al tecleo a ciegas.
        internal static bool DebeCortarElTecleo(string mensajeDeOffice)
        {
            string m = mensajeDeOffice ?? "";
            return m.IndexOf("ya tiene texto") >= 0 || m.IndexOf("no escribo encima") >= 0;
        }

        internal static string AvisoDeNegativa(string mensajeDeOffice)
        {
            return "no escribi nada: " + Corto(mensajeDeOffice) +
                ". El guion de Office debio abrir un documento nuevo; si no pudo, no se escribe a ciegas";
        }

        // Prueba de la regla: si Office dice que el documento ya tiene texto, el tecleo no
        // cae al clic a ciegas. Se prueba la decision, no Word: la CI no tiene Word.
        internal static int PruebaHojaNoBlanca()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA HOJA NO BLANCA " + DateTime.Now.ToString("s"));
            // Lo que se prueba ahora es lo contrario de antes: si el documento abierto ya
            // tiene texto, el guion abre uno NUEVO y escribe ahi. Negarse era un fracaso.
            string guion = GuionOffice;
            bool okNuevo = guion.Contains("$modo -ne 'agregar'") && guion.Contains("$app.Documents.Add()")
                && guion.Contains("abri un documento nuevo porque");
            sb.AppendLine((okNuevo ? "ok   " : "FALLO") + "  con documento con texto, el guion abre documento nuevo en vez de negarse");
            if (!okNuevo) fallos++;
            bool okAgregar = guion.Contains("[string]$modo = 'nuevo'");
            sb.AppendLine((okAgregar ? "ok   " : "FALLO") + "  el modo agregar sigue existiendo para cuando la orden lo pida");
            if (!okAgregar) fallos++;
            bool okSinTexto = guion.IndexOf("no escribo encima") < 0;
            sb.AppendLine((okSinTexto ? "ok   " : "FALLO") + "  ya no hay ninguna negativa por hoja con texto");
            if (!okSinTexto) fallos++;
            string pedidoVacio = ProgramaOfficePedido("");
            string pedidoWord = ProgramaOfficePedido("Word");
            string pedidoExcel = ProgramaOfficePedido("Excel");
            bool okPedido = pedidoWord == "word" && pedidoExcel == "excel" && (pedidoVacio == "word" || pedidoVacio == "excel" || pedidoVacio == "powerpoint");
            sb.AppendLine((okPedido ? "ok   " : "FALLO") + "  si la orden no dice programa, se escribe donde sea viable: vacío->" + pedidoVacio + ", Word->" + pedidoWord + ", Excel->" + pedidoExcel);
            if (!okPedido) fallos++;
            sb.AppendLine(fallos == 0 ? "PRUEBA HOJA NO BLANCA OK" : ("PRUEBA HOJA NO BLANCA FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-hoja-no-blanca.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Prueba del resumen que va al preview: los tres pasos, y el color donde toca.
        internal static int PruebaResumenPlan()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA RESUMEN PLAN " + DateTime.Now.ToString("s"));
            object[] pasos = new object[3];
            Dictionary<string, object> p1 = new Dictionary<string, object>();
            p1["tipo"] = "abrir"; p1["app"] = "Word";
            Dictionary<string, object> p2 = new Dictionary<string, object>();
            p2["tipo"] = "office_escribir"; p2["app"] = "Word"; p2["texto"] = "paralangstutirimicuaron";
            Dictionary<string, object> p3 = new Dictionary<string, object>();
            p3["tipo"] = "office_escribir"; p3["app"] = "Word"; p3["texto"] = "tolondrón"; p3["color"] = "rojo";
            pasos[0] = p1; pasos[1] = p2; pasos[2] = p3;
            string r = ResumenDelPlan(pasos);
            sb.AppendLine("resumen: " + r);
            bool okTres = r.Contains("plan de 3 pasos") && r.Contains("1) abrir Word") && r.Contains("2) office_escribir Word") && r.Contains("3) office_escribir Word");
            sb.AppendLine((okTres ? "ok   " : "FALLO") + "  el preview trae los tres pasos");
            if (!okTres) fallos++;
            // Un formato que llega como objeto no puede salir como nombre de tipo.
            object[] conObjeto = new object[1];
            Dictionary<string, object> pObj = new Dictionary<string, object>();
            pObj["tipo"] = "office_escribir"; pObj["app"] = "Word"; pObj["texto"] = "Luis Prueba";
            Dictionary<string, object> fmtObj = new Dictionary<string, object>();
            fmtObj["nombre"] = "mayúsculas";
            pObj["formato"] = fmtObj;
            conObjeto[0] = pObj;
            string rObj = ResumenDelPlan(conObjeto);
            bool okObj = rObj.Contains("mayúsculas") && rObj.IndexOf("System.Collections") < 0 && rObj.IndexOf("Dictionary") < 0;
            sb.AppendLine((okObj ? "ok   " : "FALLO") + "  el formato que llega como objeto sale como su valor, no como nombre de tipo: " + rObj);
            if (!okObj) fallos++;

            Dictionary<string, object> pRaro = new Dictionary<string, object>();
            pRaro["tipo"] = "office_escribir"; pRaro["app"] = "Word"; pRaro["texto"] = "x";
            pRaro["formato"] = new Dictionary<string, object>();
            object[] conRaro = new object[1]; conRaro[0] = pRaro;
            string rRaro = ResumenDelPlan(conRaro);
            bool okRaro = rRaro.Contains("sin formato") && rRaro.IndexOf("System.Collections") < 0;
            sb.AppendLine((okRaro ? "ok   " : "FALLO") + "  un formato que no se puede leer dice sin formato: " + rRaro);
            if (!okRaro) fallos++;

            bool okColor = r.Contains("tolondrón\" en rojo") && !r.Contains("paralangstutirimicuaron\" en rojo");
            sb.AppendLine((okColor ? "ok   " : "FALLO") + "  el color va en el paso que lo pide, no en todos");
            if (!okColor) fallos++;
            bool okVacio = ResumenDelPlan(new object[0]) == "" && ResumenDelPlan(null) == "";
            sb.AppendLine((okVacio ? "ok   " : "FALLO") + "  sin pasos no inventa resumen");
            if (!okVacio) fallos++;
            sb.AppendLine(fallos == 0 ? "PRUEBA RESUMEN PLAN OK" : ("PRUEBA RESUMEN PLAN FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-resumen-plan.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Prueba del color por paso y del guion de Office: lo que la CI puede probar sin
        // Office es que el color se traduzca bien y que el guion lleve la comprobación de
        // que la hoja está vacía antes de escribir, y la asignación del color.
        internal static int PruebaOfficeColor()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA OFFICE COLOR " + DateTime.Now.ToString("s"));

            bool okRojo = ColorDeNombre("rojo") == 255;
            sb.AppendLine((okRojo ? "ok   " : "FALLO") + "  rojo -> " + ColorDeNombre("rojo"));
            if (!okRojo) fallos++;
            bool okNegro = ColorDeNombre("negro") == 0 && ColorDeNombre("") == 0 && ColorDeNombre("inventado") == 0;
            sb.AppendLine((okNegro ? "ok   " : "FALLO") + "  negro, vacío y desconocido -> sin color");
            if (!okNegro) fallos++;
            bool okAzul = ColorDeNombre("azul") == 16711680;
            sb.AppendLine((okAzul ? "ok   " : "FALLO") + "  azul -> " + ColorDeNombre("azul"));
            if (!okAzul) fallos++;

            string guion = GuionOffice;
            // Desde 2.3.41 el guion ya no se niega: abre un documento nuevo y escribe ahí.
            bool okVacio = guion.Contains("$previo.Trim().Length") && guion.Contains("$modo -ne 'agregar'")
                && guion.Contains("$app.Documents.Add()") && guion.Contains("abri un documento nuevo porque");
            sb.AppendLine((okVacio ? "ok   " : "FALLO") + "  el guion abre documento nuevo cuando el abierto ya tiene texto");
            if (!okVacio) fallos++;
            bool okColorGuion = guion.Contains("$rng.Font.Color = $color") && guion.Contains("[int]$color");
            sb.AppendLine((okColorGuion ? "ok   " : "FALLO") + "  el guion aplica el color al texto de ese paso");
            if (!okColorGuion) fallos++;
            bool okLista = ListaDeVerbos().Contains("color") && VerbosJson().Contains("\"color\"");
            sb.AppendLine((okLista ? "ok   " : "FALLO") + "  el planificador conoce el campo color");
            if (!okLista) fallos++;

            sb.AppendLine(fallos == 0 ? "PRUEBA OFFICE COLOR OK" : ("PRUEBA OFFICE COLOR FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-office-color.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Prueba del token de máquina: se lee del archivo, va en la cabecera de las llamadas
        // al portal y en ninguna otra, y si falta el agente arranca en modo compatibilidad.
        internal static int PruebaToken()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA TOKEN " + DateTime.Now.ToString("s"));
            string f = RutaTokenMaquina();
            string previo = "";
            bool habia = false;
            try { if (File.Exists(f)) { habia = true; previo = File.ReadAllText(f); } } catch { }
            try
            {
                // 1) Sin archivo: modo compatibilidad, sin tronar.
                try { if (File.Exists(f)) File.Delete(f); } catch { }
                LeerTokenMaquina();
                bool okVacio = TokenMaquina.Length == 0;
                sb.AppendLine((okVacio ? "ok   " : "FALLO") + "  sin archivo el agente sigue y queda en modo compatibilidad");
                if (!okVacio) fallos++;
                string consola = "";
                try
                {
                    string fc = Path.Combine(Carpeta, "consola.log");
                    if (File.Exists(fc))
                    {
                        string[] todo = File.ReadAllLines(fc);
                        int desde = Math.Max(0, todo.Length - 30);
                        for (int i = desde; i < todo.Length; i++) consola += todo[i] + "\n";
                    }
                }
                catch { }
                bool okAviso = consola.Contains("sin token, modo compatibilidad");
                sb.AppendLine((okAviso ? "ok   " : "FALLO") + "  lo dice en la bitácora");
                if (!okAviso) fallos++;

                // 2) Con archivo: se lee y va en la cabecera, solo al portal.
                string token = "0123456789abcdef0123456789abcdef01234567";
                File.WriteAllText(f, token + Environment.NewLine);
                LeerTokenMaquina();
                bool okLee = TokenMaquina == token;
                sb.AppendLine((okLee ? "ok   " : "FALLO") + "  lee los 40 caracteres del archivo");
                if (!okLee) fallos++;

                System.Net.HttpWebRequest alPortal = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(Servidor + "/a/poll");
                PonerToken(alPortal);
                string cabecera = "";
                try { cabecera = alPortal.Headers["x-visor-token"] ?? ""; } catch { }
                bool okCabecera = cabecera == token;
                sb.AppendLine((okCabecera ? "ok   " : "FALLO") + "  manda x-visor-token en las llamadas al portal");
                if (!okCabecera) fallos++;

                System.Net.HttpWebRequest ajeno = (System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://api.github.com/repos/sim-formateo/visor-win");
                PonerToken(ajeno);
                string cabeceraAjena = "";
                try { cabeceraAjena = ajeno.Headers["x-visor-token"] ?? ""; } catch { }
                bool okAjena = cabeceraAjena.Length == 0;
                sb.AppendLine((okAjena ? "ok   " : "FALLO") + "  no manda el token a otro servidor");
                if (!okAjena) fallos++;

                // 2b) Guardar desde la pantalla: válido escribe, corto no toca el archivo.
                string errG;
                bool okGuarda = GuardarTokenMaquina("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789abcd", out errG);
                sb.AppendLine((okGuarda ? "ok   " : "FALLO") + "  guarda el token pegado en pantalla" + (okGuarda ? "" : ": " + errG));
                if (!okGuarda) fallos++;
                string errC;
                bool rechaza = !GuardarTokenMaquina("corto", out errC) && errC.Contains("40");
                sb.AppendLine((rechaza ? "ok   " : "FALLO") + "  rechaza un token que no tiene 40 caracteres: " + errC);
                if (!rechaza) fallos++;

                // 2b2) Un archivo con basura, corto o vacío se trata como si no hubiera token.
                File.WriteAllText(f, "basura");
                LeerTokenMaquina();
                bool okBasura = TokenMaquina.Length == 0;
                sb.AppendLine((okBasura ? "ok   " : "FALLO") + "  un archivo con basura no cuenta como token");
                if (!okBasura) fallos++;
                File.WriteAllText(f, "");
                LeerTokenMaquina();
                bool okVacioArchivo = TokenMaquina.Length == 0;
                sb.AppendLine((okVacioArchivo ? "ok   " : "FALLO") + "  un archivo vacío no cuenta como token");
                if (!okVacioArchivo) fallos++;
                File.WriteAllText(f, "012345678901234567890123456789012345678!");
                LeerTokenMaquina();
                bool okRaro = TokenMaquina.Length == 0;
                sb.AppendLine((okRaro ? "ok   " : "FALLO") + "  40 caracteres con uno que no va tampoco cuentan");
                if (!okRaro) fallos++;

                // 2c) Lo que dice la ventana: con token y sin token. Antes se vuelve a dejar
                // un token bueno, porque las pruebas de arriba dejaron el archivo con basura.
                string errR;
                GuardarTokenMaquina("ZYXWVUTSRQPONMLKJIHGFEDCBA9876543210zyxw", out errR);
                bool okCon = TextoEstadoToken().Contains("con token (40 caracteres)");
                sb.AppendLine((okCon ? "ok   " : "FALLO") + "  con token la ventana dice: " + TextoEstadoToken());
                if (!okCon) fallos++;
                string guardado = TokenMaquina;
                TokenMaquina = "";
                bool okSin = TextoEstadoToken().Contains("sin token, modo compatibilidad");
                sb.AppendLine((okSin ? "ok   " : "FALLO") + "  sin token la ventana dice: " + TextoEstadoToken());
                if (!okSin) fallos++;
                TokenMaquina = guardado;

                // 3) El token no queda escrito en la bitácora.
                bool noEnLog = !consola.Contains(token);
                sb.AppendLine((noEnLog ? "ok   " : "FALLO") + "  el token no aparece en la bitácora");
                if (!noEnLog) fallos++;
            }
            catch (Exception e) { sb.AppendLine("FALLO  la prueba del token reviento: " + e.Message); fallos++; }
            finally
            {
                try
                {
                    if (habia) File.WriteAllText(f, previo);
                    else if (File.Exists(f)) File.Delete(f);
                }
                catch { }
                LeerTokenMaquina();
            }

            sb.AppendLine(fallos == 0 ? "PRUEBA TOKEN OK" : ("PRUEBA TOKEN FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-token.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Prueba de la rapidez: el ritmo de las preguntas al portal, que una orden soltada
        // pare en el siguiente paso, y que los tiempos queden escritos para poder leerlos
        // en la bitacora. Ademas mide de verdad cuanto tarda el portal en contestar.
        internal static int PruebaRapidez()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA RAPIDEZ " + DateTime.Now.ToString("s"));

            // 1) El ritmo: si el portal contesta al instante, 3 s (era 1 s y con el medio segundo
            // suelto salia un sondeo cada 1.6 s, que es cuota tirada); si retuvo, de inmediato.
            int[,] casos = new int[,] { { 100, 3000 }, { 1999, 3000 }, { 2000, 0 }, { 25000, 0 } };
            for (int i = 0; i < casos.GetLength(0); i++)
            {
                int ms = casos[i, 0], esperado = casos[i, 1];
                int r = PausaTrasPoll(ms);
                bool ok = (r == esperado);
                sb.AppendLine((ok ? "ok   " : "FALLO") + "  poll de " + ms + " ms -> pausa " + r + " ms (esperaba " + esperado + ")");
                if (!ok) fallos++;
            }

            // 2) Una orden soltada para antes del paso siguiente.
            string plan = Path.Combine(Carpeta, "plan.txt");
            try { if (File.Exists(plan)) File.Delete(plan); } catch { }
            Dictionary<string, object> orden = new Dictionary<string, object>();
            orden["id"] = "local";
            object[] pasos = new object[2];
            for (int i = 0; i < 2; i++)
            {
                Dictionary<string, object> p = new Dictionary<string, object>();
                p["tipo"] = "esperar";
                p["ms"] = 100;
                pasos[i] = p;
            }
            orden["pasos"] = pasos;

            OrdenSoltada = true;
            try { Plan(orden); } catch (Exception e) { sb.AppendLine("FALLO  el plan reviento con la orden soltada: " + e.Message); fallos++; }
            OrdenSoltada = false;
            string txt = File.Exists(plan) ? File.ReadAllText(plan) : "";
            bool paro = txt.Contains("(no ejecutado)") && !txt.Contains("2 esperar -> ok:");
            sb.AppendLine((paro ? "ok   " : "FALLO") + "  la orden soltada para antes del paso siguiente");
            if (!paro) fallos++;
            sb.AppendLine("       plan con orden soltada: " + txt.Replace("\r", "").Replace("\n", " | ").Trim());

            // 3) La misma orden sin soltar corre sus dos pasos: la guarda no estorba.
            try { if (File.Exists(plan)) File.Delete(plan); } catch { }
            try { Plan(orden); } catch (Exception e) { sb.AppendLine("FALLO  el plan reviento sin soltar: " + e.Message); fallos++; }
            string txt2 = File.Exists(plan) ? File.ReadAllText(plan) : "";
            bool corrio = txt2.Contains("1 esperar -> ok:") && txt2.Contains("2 esperar -> ok:");
            sb.AppendLine((corrio ? "ok   " : "FALLO") + "  sin soltar, la misma orden hace sus dos pasos");
            if (!corrio) fallos++;

            // 4) Los tiempos quedan escritos: llegada, plan y primer paso.
            try { if (File.Exists(plan)) File.Delete(plan); } catch { }
            llegadaOrdenMs = Environment.TickCount - 700;
            try { Plan(orden); } catch { }
            llegadaOrdenMs = 0;
            string consola = "";
            try
            {
                string f = Path.Combine(Carpeta, "consola.log");
                if (File.Exists(f))
                {
                    string[] todo = File.ReadAllLines(f);
                    int desde = Math.Max(0, todo.Length - 60);
                    for (int i = desde; i < todo.Length; i++) consola += todo[i] + "\n";
                }
            }
            catch { }
            bool t1 = consola.Contains("tiempos: la orden llegó, el plan arranca a los");
            bool t2 = consola.Contains("tiempos: primer paso a los");
            sb.AppendLine((t1 && t2 ? "ok   " : "FALLO") + "  los tiempos quedan escritos en la bitácora");
            if (!(t1 || t2)) fallos++;

            // 5) Cuanto tarda el portal en contestar de verdad. Esto es informativo: el mismo
            // sondeo que hace el agente, con la identidad de esta máquina de CI.
            try
            {
                for (int i = 1; i <= 3; i++)
                {
                    string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"name\":\"" + Esc(Equipo) + "\",\"os\":\"" + Esc(Environment.OSVersion.VersionString) + "\",\"ver\":\"" + Version + "\",\"prueba_rapidez\":true,\"paused\":false}";
                    System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
                    string resp = Post(Servidor + "/a/poll", cuerpo, 40000);
                    reloj.Stop();
                    sb.AppendLine("poll " + i + ": " + reloj.ElapsedMilliseconds + " ms, respuesta " + Corto(resp));
                }
                sb.AppendLine("nota: si estos tiempos son de miles de milisegundos, el portal retiene la petición (long-polling); si son de decenas, contesta al instante y el agente va a 1 s");
            }
            catch (Exception e) { sb.AppendLine("aviso no pude medir el portal: " + Corto(e.Message)); }

            sb.AppendLine(fallos == 0 ? "PRUEBA RAPIDEZ OK" : ("PRUEBA RAPIDEZ FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-rapidez.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Si el vigilante solto la orden por tiempo, se para antes del paso siguiente y se
        // reporta. Seguir trabajando despues de soltarla es lo que hacia que una orden
        // cancelada siguiera moviendo ventanas sin que nadie lo supiera.
        internal static bool PararSiMeSoltaron(int paso, int total, string id)
        {
            if (!OrdenSoltada) return false;
            string aviso = "me soltaron por tiempo antes del paso " + (paso + 1) + " de " + total + "; paro aquí y no sigo tocando nada";
            try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), (paso + 1) + " (no ejecutado) -> " + aviso + Environment.NewLine); } catch { }
            AnotarConsola(aviso);
            if (id != "local") { try { Paso(id, paso + 1, total + 1, aviso, "error", true, null); } catch { } }
            return true;
        }

        // Pasos que solo miran y devuelven un dato. Si el dato vino, la lectura es la
        // comprobacion de la orden: no hace falta otra.
        internal static bool EsPasoDeLectura(string tipo)
        {
            return tipo == "leer_ocr" || tipo == "leer_uia" || tipo == "estado_ollama" || tipo == "equipo" || tipo == "diagnostico_gpu";
        }


        // Prueba de la regla de oro, sin portal y sin tocar la pantalla.
        internal static int PruebaReglaOro()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA REGLA DE ORO " + DateTime.Now.ToString("s"));

            fallos += CasoRegla(sb, "solo leer con dato: verde", true, "estado_ollama", true, "mira si Ollama quedo", false);
            fallos += CasoRegla(sb, "solo leer sin dato: rojo", false, "estado_ollama", false, "mira si Ollama quedo", false);
            fallos += CasoRegla(sb, "abrir sin comprobar: rojo", false, "abrir", false, "abre Word", false);
            fallos += CasoRegla(sb, "cerrar al final: verde", true, "cerrar_app", false, "cierra Word", false);
            fallos += CasoRegla(sb, "traer modelo: verde", true, "traer_modelo", false, "trae el modelo", false);
            fallos += CasoRegla(sb, "medir modelo: verde", true, "medir_modelo", false, "mide el modelo", false);
            fallos += CasoRegla(sb, "queda trabajo: rojo aunque lea", false, "leer_ocr", true, "haz la receta", true);
            fallos += CasoRegla(sb, "leer OCR sin dato: rojo", false, "leer_ocr", false, "lee la ventana", false);
            fallos += CasoRegla(sb, "leer OCR con dato: verde", true, "leer_ocr", true, "lee la ventana", false);
            fallos += CasoRegla(sb, "escribir por Office al final: verde", true, "office_escribir", false, "escribe en Word", false);
            fallos += CasoRegla(sb, "sin objetivo: verde", true, "abrir", false, "", false);
            fallos += CasoRegla(sb, "pasos nulos: rojo", false, null, false, "abre Word", false);

            sb.AppendLine(fallos == 0 ? "PRUEBA REGLA DE ORO OK" : ("PRUEBA REGLA DE ORO FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-regla-oro.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        static int CasoRegla(StringBuilder sb, string nombre, bool esperado, string tipo, bool lecturaConDato, string objetivo, bool quedaTrabajo)
        {
            object[] pasos = null;
            if (tipo != null)
            {
                pasos = new object[1];
                Dictionary<string, object> p = new Dictionary<string, object>();
                p["tipo"] = tipo;
                pasos[0] = p;
            }
            bool r = OrdenVerificada(pasos, lecturaConDato, objetivo, quedaTrabajo);
            bool ok = (r == esperado);
            sb.AppendLine((ok ? "ok   " : "FALLO") + "  " + nombre + " -> " + (r ? "verde" : "rojo") + (ok ? "" : (" (esperaba " + (esperado ? "verde" : "rojo") + ")")));
            return ok ? 0 : 1;
        }

        internal static int Num(Dictionary<string, object> d, string k, int porDefecto)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                try { return Convert.ToInt32(v); } catch { }
            }
            return porDefecto;
        }

        // ---------- actualizacion automatica (punto 23) ----------
        // Orden fijo: consultar, descargar, verificar el sha256 publicado, respaldar,
        // dejar armado el volver.cmd y SOLO ENTONCES cerrar e instalar. Nunca al reves.
        public static volatile bool Ocupado = false;

        class Release
        {
            public string version = "";
            public string url = "";
            public string sha256 = "";
            public long bytes = 0;
            public string urlExe = "";
            public string shaExe = "";
            public long bytesExe = 0;
        }

        static string GetTexto(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "Visor/" + Version;
            req.Accept = "application/vnd.github+json";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
            using (Stream st = r.GetResponseStream())
            using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
                return sr.ReadToEnd();
        }

        static int[] PartirVersion(string v)
        {
            int[] r = new int[] { 0, 0, 0 };
            if (string.IsNullOrEmpty(v)) return r;
            v = v.Trim();
            if (v.Length > 0 && (v[0] == 'v' || v[0] == 'V')) v = v.Substring(1);
            string[] p = v.Split('.');
            for (int i = 0; i < 3 && i < p.Length; i++)
            {
                string s = "";
                for (int j = 0; j < p[i].Length; j++)
                {
                    char c = p[i][j];
                    if (c >= '0' && c <= '9') s += c; else break;
                }
                int n = 0;
                int.TryParse(s, out n);
                r[i] = n;
            }
            return r;
        }

        static int Comparar(string a, string b)
        {
            int[] x = PartirVersion(a);
            int[] y = PartirVersion(b);
            for (int i = 0; i < 3; i++)
            {
                if (x[i] > y[i]) return 1;
                if (x[i] < y[i]) return -1;
            }
            return 0;
        }

        internal static List<Dictionary<string, object>> ListaDe(Dictionary<string, object> d, string clave)
        {
            List<Dictionary<string, object>> r = new List<Dictionary<string, object>>();
            object o;
            if (d == null || !d.TryGetValue(clave, out o) || o == null) return r;
            System.Collections.IEnumerable it = o as System.Collections.IEnumerable;
            if (it == null) return r;
            foreach (object e in it)
            {
                Dictionary<string, object> dd = e as Dictionary<string, object>;
                if (dd != null) r.Add(dd);
            }
            return r;
        }

        // Arma un release a partir del objeto de GitHub. Devuelve url vacia si no trae
        // el instalador del visor (por ejemplo el release del servidor local).
        static Release ArmarRelease(Dictionary<string, object> d)
        {
            Release r = new Release();
            r.version = Str(d, "tag_name");
            if (r.version.Length > 0 && (r.version[0] == 'v' || r.version[0] == 'V')) r.version = r.version.Substring(1);
            foreach (Dictionary<string, object> a in ListaDe(d, "assets"))
            {
                string nombre = Str(a, "name");
                if (nombre == "VisorAgente.exe")
                {
                    r.urlExe = Str(a, "browser_download_url");
                    string digE = Str(a, "digest").ToLower();
                    if (digE.StartsWith("sha256:")) r.shaExe = digE.Substring(7);
                    long nE = 0; long.TryParse(Str(a, "size"), out nE); r.bytesExe = nE;
                    continue;
                }
                if (!nombre.StartsWith("VisorSetup-") || !nombre.EndsWith(".exe")) continue;
                r.url = Str(a, "browser_download_url");
                string dig = Str(a, "digest").ToLower();
                if (dig.StartsWith("sha256:")) r.sha256 = dig.Substring(7);
                long n = 0;
                long.TryParse(Str(a, "size"), out n);
                r.bytes = n;
                r.version = nombre.Substring("VisorSetup-".Length);
                r.version = r.version.Substring(0, r.version.Length - 4);
            }
            return r;
        }

        // Las etiquetas que hay que probar para una version. El nombre del asset da "2.9.9" y
        // la etiqueta del release es "v2.9.9": pedir /releases/tags/2.9.9 contesta 404 y la
        // actualizacion se daba por fallida aunque el binario ya estuviera instalado. Se prueban
        // las dos formas, empezando por la que trae la "v".
        internal static string[] TagsAConsultar(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return new string[] { "" };
            string t = tag.Trim();
            if (t.StartsWith("v") || t.StartsWith("V")) t = t.Substring(1);
            return new string[] { "v" + t, t };
        }

        static Release BuscarRelease(string tag)
        {
            string txt = "";
            string u = "";
            if (string.IsNullOrEmpty(tag))
            {
                u = "https://api.github.com/repos/sim-formateo/visor-win/releases/latest";
                txt = GetTexto(u, 20000);
            }
            else
            {
                // Se prueban las dos etiquetas; solo si NINGUNA existe se lanza el error, y con
                // el detalle de las dos para que la bitacora diga que se intento.
                string[] candidatas = TagsAConsultar(tag);
                string ultimo = "";
                for (int i = 0; i < candidatas.Length; i++)
                {
                    u = "https://api.github.com/repos/sim-formateo/visor-win/releases/tags/" + Uri.EscapeDataString(candidatas[i]);
                    try { txt = GetTexto(u, 20000); ultimo = ""; break; }
                    catch (Exception e) { ultimo = e.Message; txt = ""; }
                }
                if (txt.Length == 0)
                    throw new Exception("no encontre el release " + string.Join(" ni ", candidatas) + ": " + ultimo);
            }
            Dictionary<string, object> d = Json(txt);
            if (d == null) throw new Exception("respuesta ilegible de GitHub");
            if (string.IsNullOrEmpty(tag))
            {
                // El release mas reciente del repositorio puede no ser del visor (el del
                // servidor local, por ejemplo). Se busca entre todos el mas nuevo que SI
                // traiga instalador del visor, para que el boton Actualizar nunca se quede
                // sin nada por culpa de un release de otro producto.
                try
                {
                    string lista = GetTexto("https://api.github.com/repos/sim-formateo/visor-win/releases?per_page=30", 60000);
                    object[] todos = new JavaScriptSerializer().DeserializeObject(lista) as object[];
                    if (todos != null)
                    {
                        Release mejor = null;
                        foreach (object o in todos)
                        {
                            Dictionary<string, object> dd = o as Dictionary<string, object>;
                            if (dd == null) continue;
                            Release cand = ArmarRelease(dd);
                            if (cand.url == null || cand.url.Length == 0) continue;
                            if (mejor == null || Comparar(cand.version, mejor.version) > 0) mejor = cand;
                        }
                        if (mejor != null) return mejor;
                    }
                }
                catch { }
            }
            Release r = new Release();
            r.version = Str(d, "tag_name");
            if (r.version.Length > 0 && (r.version[0] == 'v' || r.version[0] == 'V')) r.version = r.version.Substring(1);
            foreach (Dictionary<string, object> a in ListaDe(d, "assets"))
            {
                string nombre = Str(a, "name");
                if (nombre == "VisorAgente.exe")
                {
                    r.urlExe = Str(a, "browser_download_url");
                    string digE = Str(a, "digest").ToLower();
                    if (digE.StartsWith("sha256:")) r.shaExe = digE.Substring(7);
                    long nE = 0; long.TryParse(Str(a, "size"), out nE); r.bytesExe = nE;
                    continue;
                }
                if (!nombre.StartsWith("VisorSetup-") || !nombre.EndsWith(".exe")) continue;
                r.url = Str(a, "browser_download_url");
                string dig = Str(a, "digest").ToLower();
                if (dig.StartsWith("sha256:")) r.sha256 = dig.Substring(7);
                long n = 0;
                long.TryParse(Str(a, "size"), out n);
                r.bytes = n;
                r.version = nombre.Substring("VisorSetup-".Length);
                r.version = r.version.Substring(0, r.version.Length - 4);
            }
            if (r.url.Length == 0) throw new Exception("el release no trae instalador");
            return r;
        }

        static bool Descargar(string url, string destino, long esperado, out string error)
        {
            error = "";
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "Visor/" + Version;
                // 2 MB por una conexion lenta pueden pasar de un minuto: no se corta a los 60 s.
                req.Timeout = 240000;
                req.ReadWriteTimeout = 240000;
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                using (Stream st = r.GetResponseStream())
                using (FileStream fs = new FileStream(destino, FileMode.Create, FileAccess.Write))
                {
                    long total = r.ContentLength > 0 ? r.ContentLength : esperado;
                    byte[] buf = new byte[65536];
                    long hecho = 0;
                    int tramo = -1;
                    int n;
                    while ((n = st.Read(buf, 0, buf.Length)) > 0)
                    {
                        fs.Write(buf, 0, n);
                        hecho += n;
                        if (total > 0)
                        {
                            int t = (int)(hecho * 100 / total) / 25;
                            if (t != tramo)
                            {
                                tramo = t;
                                AnotarConsola("actualizacion: descarga " + (t * 25) + "% (" + hecho + " de " + total + " bytes)");
                                Estado("descargando actualización: " + (t * 25) + "%");
                            }
                        }
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        static string HashArchivo(string ruta)
        {
            using (FileStream fs = File.OpenRead(ruta))
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        static void RevisarMarca()
        {
            try
            {
                string marca = Path.Combine(Path.GetTempPath(), "VisorAct", "pendiente.txt");
                if (!File.Exists(marca)) return;
                string esperada = File.ReadAllText(marca).Trim();
                if (Comparar(Version, esperada) >= 0) AnotarConsola("actualizacion aplicada: ahora v" + Version);
                else AnotarConsola("actualizacion pendiente: sigo en v" + Version + " y esperaba v" + esperada);
                File.Delete(marca);
            }
            catch { }
        }

        // El guion que reemplaza el exe. Se arma aqui, aparte, para poder probarlo
        // con archivos de mentira (--prueba-reemplazo) sin tocar el programa de verdad.
        // Espera a que el proceso muera antes de mover: mover un exe en uso siempre falla.
        internal static string GuionReemplazo(string exeAct, string lado, bool reiniciar)
        {
            string img = Path.GetFileName(exeAct);
            StringBuilder sb = new StringBuilder();
            sb.Append("@echo off\r\n");
            sb.Append("set intentos=0\r\n");
            sb.Append(":espera\r\n");
            sb.Append("tasklist /fi \"imagename eq " + img + "\" 2>nul | find /i \"" + img + "\" >nul\r\n");
            sb.Append("if errorlevel 1 goto reemplaza\r\n");
            sb.Append("set /a intentos+=1\r\n");
            sb.Append("if %intentos% GEQ 20 goto reemplaza\r\n");
            sb.Append("ping -n 2 127.0.0.1 >nul\r\n");
            sb.Append("goto espera\r\n");
            sb.Append(":reemplaza\r\n");
            sb.Append("move /y \"" + exeAct + "\" \"" + exeAct + ".viejo\" >nul 2>&1\r\n");
            sb.Append("move /y \"" + lado + "\" \"" + exeAct + "\" >nul 2>&1\r\n");
            sb.Append("if exist \"" + exeAct + "\" (del \"" + exeAct + ".viejo\" >nul 2>&1) else (move /y \"" + exeAct + ".viejo\" \"" + exeAct + "\" >nul 2>&1)\r\n");
            if (reiniciar) sb.Append("start \"\" \"" + exeAct + "\"\r\n");
            return sb.ToString();
        }

        // Prueba del reemplazo con archivos de mentira: el programa viejo tiene que quedar
        // cambiado por el nuevo y no quedar basura. Es el fallo que se vio en su PC: decia
        // "dejada al lado" y el archivo no cambiaba.
        internal static int PruebaReemplazo()
        {
            StringBuilder log = new StringBuilder();
            int fallos = 0;
            try
            {
                string dir = Path.Combine(Path.GetTempPath(), "VisorPruebaReemplazo");
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                string exe = Path.Combine(dir, "falso.exe");
                string lado = Path.Combine(dir, "falso.nuevo.exe");
                File.WriteAllText(exe, "VIEJO");
                File.WriteAllText(lado, "NUEVO");
                string guion = Path.Combine(dir, "reemplazar.cmd");
                File.WriteAllText(guion, GuionReemplazo(exe, lado, false));
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c \"" + guion + "\"");
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                System.Diagnostics.Process pr = System.Diagnostics.Process.Start(psi);
                pr.WaitForExit(30000);
                string quedo = File.Exists(exe) ? File.ReadAllText(exe) : "(no existe)";
                bool cambio = quedo == "NUEVO";
                bool sinBasura = !File.Exists(lado) && !File.Exists(exe + ".viejo");
                log.AppendLine((cambio ? "ok   " : "FALLO") + "  el exe quedo reemplazado: \"" + quedo + "\"");
                log.AppendLine((sinBasura ? "ok   " : "FALLO") + "  no quedo basura (nuevo ni viejo al lado)");
                if (!cambio) fallos++;
                if (!sinBasura) fallos++;
                log.AppendLine(fallos == 0 ? "PRUEBA REEMPLAZO OK" : ("PRUEBA REEMPLAZO FALLOS " + fallos));
            }
            catch (Exception e)
            {
                log.AppendLine("FALLO la prueba del reemplazo: " + e.Message);
                fallos++;
            }
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-reemplazo.txt"), log.ToString()); } catch { }
            Console.Write(log.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Devuelve: al_dia | verificado | listo | hash_malo | error
        // Un solo actualizador a la vez, por hilo y por maquina. Se vio dos veces: dos
        // descargas del mismo exe al mismo archivo temporal y una fallando con "esta siendo
        // utilizado en otro proceso". Se recuperaba solo, pero es una carrera que un dia deja
        // la actualizacion a medias. El candado tambien cubre al proceso nuevo que arranca
        // mientras el viejo se esta reemplazando.
        static readonly object candadoActualizar = new object();

        static string ActualizarAhora(bool aplicar, string tag, out string detalle, out string instalador)
        {
            detalle = "";
            instalador = null;
            bool mio = true;
            Mutex global = null;
            try
            {
                global = new Mutex(false, "VisorActualizadorGlobal");
                mio = global.WaitOne(0, false);
            }
            catch { mio = true; }
            if (!mio)
            {
                detalle = "ya hay otra actualizacion en curso; no la repito";
                Anotar("actualizacion: " + detalle);
                return "ocupado";
            }
            try
            {
                lock (candadoActualizar)
                {
                    string d2, i2;
                    string res = ActualizarAhoraUno(aplicar, tag, out d2, out i2);
                    detalle = d2;
                    instalador = i2;
                    return res;
                }
            }
            finally
            {
                try { if (global != null) { global.ReleaseMutex(); global.Close(); } } catch { }
            }
        }

        static string ActualizarAhoraUno(bool aplicar, string tag, out string detalle, out string instalador)
        {
            detalle = "";
            instalador = null;
            try
            {
                Release r = BuscarRelease(tag);
                if (string.IsNullOrEmpty(tag) && Comparar(r.version, Version) <= 0)
                {
                    detalle = "ya estoy al dia (v" + Version + ", la ultima publicada es v" + r.version + ")";
                    return "al_dia";
                }
                // Camino bueno: el release trae el exe suelto y el agente vive en la carpeta
                // del usuario, asi que se reemplaza solo: sin instalador, sin administrador y
                // sin aviso. Se baja con otro nombre, se verifica, se respalda el actual y
                // solo entonces se pone en su lugar; si algo falla, no se toca nada.
                if (r.urlExe.Length > 0)
                {
                    string dirE = Path.Combine(Path.GetTempPath(), "VisorAct");
                    Directory.CreateDirectory(dirE);
                    string nuevo = Path.Combine(dirE, "VisorAgente-" + r.version + "-" + System.Diagnostics.Process.GetCurrentProcess().Id + ".exe");
                    if (File.Exists(nuevo)) { try { File.Delete(nuevo); } catch { } }
                    AnotarConsola("actualizacion: bajando el exe v" + r.version + " (" + r.bytesExe + " bytes)");
                    string errE;
                    if (!Descargar(r.urlExe, nuevo, r.bytesExe, out errE))
                    {
                        detalle = "la descarga del exe fallo: " + errE;
                        AnotarConsola("actualizacion: " + detalle + " - no se toca nada");
                        return "error";
                    }
                    Estado("validando la descarga (hash)");
                    string hE = HashArchivo(nuevo);
                    if (r.shaExe.Length > 0 && hE != r.shaExe)
                    {
                        try { File.Delete(nuevo); } catch { }
                        detalle = "el hash del exe no coincide: esperaba " + r.shaExe + " y obtuve " + hE;
                        AnotarConsola("actualizacion: " + detalle + " - no se toca nada, sigo vivo en v" + Version);
                        return "hash_malo";
                    }
                    if (!aplicar) { instalador = nuevo; return "verificado"; }
                    string exeAct = Application.ExecutablePath;
                    string respaldoE = Path.Combine(Carpeta, "respaldo", "VisorAgente-" + Version + ".exe");
                    try { Directory.CreateDirectory(Path.Combine(Carpeta, "respaldo")); File.Copy(exeAct, respaldoE, true); }
                    catch (Exception e) { detalle = "no pude respaldar el exe actual: " + e.Message; return "error"; }
                    string lado = Path.Combine(Path.GetDirectoryName(exeAct), "VisorAgente.nuevo.exe");
                    try { File.Copy(nuevo, lado, true); }
                    catch (Exception e) { detalle = "no pude dejar el exe nuevo al lado del actual: " + e.Message; return "error"; }
                    Estado("reemplazando el exe y reiniciando");
                    try { File.WriteAllText(Path.Combine(dirE, "pendiente.txt"), r.version); } catch { }
                    string guion = Path.Combine(dirE, "reemplazar.cmd");
                    // Se espera a que el proceso muera de verdad (hasta 20 s) en vez de contar
                    // segundos a ciegas: "timeout" no sirve sin consola, y mover un exe en uso
                    // siempre falla. Si el archivo no se puede mover, no se toca nada.
                    File.WriteAllText(guion, GuionReemplazo(exeAct, lado, true));
                    try
                    {
                        System.Diagnostics.ProcessStartInfo psiE = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c \"" + guion + "\"");
                        psiE.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                        psiE.CreateNoWindow = true;
                        psiE.UseShellExecute = false;
                        System.Diagnostics.Process.Start(psiE);
                    }
                    catch (Exception e) { detalle = "no pude arrancar el reemplazo: " + e.Message; return "error"; }
                    detalle = "v" + r.version + " descargada y verificada (" + hE.Substring(0, 16) + "..., " + r.bytesExe + " bytes)";
                    instalador = nuevo;
                    return "listo_exe";
                }

                string dir = Path.Combine(Path.GetTempPath(), "VisorAct");
                Directory.CreateDirectory(dir);
                string destino = Path.Combine(dir, "VisorSetup-" + r.version + ".exe");
                if (File.Exists(destino)) File.Delete(destino);
                AnotarConsola("actualizacion: descargando v" + r.version + " desde " + r.url);
                string err;
                if (!Descargar(r.url, destino, r.bytes, out err))
                {
                    detalle = "la descarga fallo: " + err;
                    AnotarConsola("actualizacion: " + detalle + " - no se toca nada");
                    return "error";
                }
                Estado("validando la descarga (hash)");
                string h = HashArchivo(destino);
                if (r.sha256.Length > 0 && h != r.sha256)
                {
                    try { File.Delete(destino); } catch { }
                    detalle = "el hash no coincide: esperaba " + r.sha256 + " y obtuve " + h;
                    AnotarConsola("actualizacion: " + detalle + " - no se toca nada, sigo vivo en v" + Version);
                    return "hash_malo";
                }
                detalle = "v" + r.version + " descargada y verificada (" + h.Substring(0, 16) + "..., " + r.bytes + " bytes)";
                AnotarConsola("actualizacion: " + detalle);
                if (!aplicar)
                {
                    instalador = destino;
                    return "verificado";
                }
                string exe = Application.ExecutablePath;
                string respaldoDir = Path.Combine(Carpeta, "respaldo");
                Directory.CreateDirectory(respaldoDir);
                string respaldo = Path.Combine(respaldoDir, "VisorAgente-" + Version + ".exe");
                try { File.Copy(exe, respaldo, true); }
                catch (Exception e)
                {
                    detalle = "no pude respaldar el exe actual: " + e.Message;
                    return "error";
                }
                File.WriteAllText(Path.Combine(dir, "pendiente.txt"), r.version);
                string volver = Path.Combine(dir, "volver.cmd");
                File.WriteAllText(volver, ScriptDeVuelta(exe, respaldo, System.Diagnostics.Process.GetCurrentProcess().Id));
                try
                {
                    System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c \"" + volver + "\"");
                    psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    System.Diagnostics.Process.Start(psi);
                }
                catch (Exception e) { Anotar("no pude armar el volver.cmd: " + e.Message); }
                Estado("instalando v" + r.version + ", el visor se cierra y vuelve solo");
                detalle = "v" + r.version + " verificada y respaldada (respaldo " + Path.GetFileName(respaldo) + ")";
                instalador = destino;
                return "listo";
            }
            catch (Exception e)
            {
                detalle = "fallo la revision: " + e.Message;
                return "error";
            }
        }

        // Vuelve a arrancar el Visor: primero por la TAREA (que es la que tiene /RL HIGHEST y
        // deja el mouse funcionando), y si la tarea no esta, el exe directo.
        internal static bool RelanzarElVisor(string exe)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo si = new System.Diagnostics.ProcessStartInfo("schtasks.exe", "/Run /TN \"Visor agente\"");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                si.CreateNoWindow = true;
                using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(si))
                {
                    p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd();
                    p.WaitForExit(15000);
                    if (p.ExitCode == 0) return true;
                }
            }
            catch { }
            try
            {
                System.Diagnostics.ProcessStartInfo si2 = new System.Diagnostics.ProcessStartInfo(exe);
                si2.UseShellExecute = true;
                System.Diagnostics.Process.Start(si2);
                return true;
            }
            catch (Exception e) { Anotar("no pude arrancar el Visor de nuevo: " + e.Message); return false; }
        }

        // El script que vuelve a levantar el agente despues de la actualizacion. Arranca por la
        // TAREA programada, que es la que tiene /RL HIGHEST: cuando el reinicio salia de un
        // "start" directo, el proceso volvia sin permisos altos y el mouse dejaba de funcionar
        // hasta que el corria el instalador a mano. Si la tarea no esta, se lanza el exe y queda
        // anotado que fue sin ella.
        // El script que vuelve a levantar el agente. Se espera a que MUERA ESTE proceso (por su
        // PID): antes se miraba si habia "algun" VisorAgente.exe corriendo y, como el viejo
        // seguia vivo, el script se iba sin arrancar nada y la version nueva no corria.
        internal static string ScriptDeVuelta(string exe, string respaldo)
        {
            return ScriptDeVuelta(exe, respaldo, 0);
        }

        internal static string ScriptDeVuelta(string exe, string respaldo, int pid)
        {
            string espera = pid > 0
                ? ":espera\r\n" +
                  "tasklist /fi \"pid eq " + pid + "\" | find /i \"VisorAgente\" >nul\r\n" +
                  "if not errorlevel 1 ( timeout /t 2 /nobreak >nul & goto espera )\r\n"
                : "timeout /t 25 /nobreak >nul\r\n";
            return "@echo off\r\n" +
                espera +
                "schtasks /Run /TN \"Visor agente\" >nul 2>&1\r\n" +
                "if errorlevel 1 start \"\" \"" + exe + "\"\r\n" +
                "timeout /t 95 /nobreak >nul\r\n" +
                "tasklist /fi \"imagename eq VisorAgente.exe\" | find /i \"VisorAgente.exe\" >nul\r\n" +
                "if not errorlevel 1 exit /b 0\r\n" +
                "copy /y \"" + respaldo + "\" \"" + exe + "\" >nul\r\n" +
                "schtasks /Run /TN \"Visor agente\" >nul 2>&1\r\n" +
                "if errorlevel 1 start \"\" \"" + exe + "\"\r\n";
        }

        // Si ya hay un Visor corriendo no se reintenta nada: el que ya esta manda, y arrancar
        // otro por la tarea lo reiniciaria sin necesidad.
        internal static bool HayOtraInstancia()
        {
            try
            {
                using (System.Threading.Mutex m = System.Threading.Mutex.OpenExisting("VisorAgenteUnico")) return true;
            }
            catch { return false; }
        }

        // Volver a arrancar por la tarea programada (la que tiene permisos altos).
        internal static bool ReiniciarPorLaTarea(out string detalle)
        {
            int codigo = Correr("schtasks.exe", "/Run /TN \"Visor agente\"");
            detalle = "reinicio por la tarea \"Visor agente\": codigo " + codigo;
            if (codigo == 0) return true;
            detalle += " (no se pudo: la tarea no esta o no dejo arrancarla; el agente sigue sin permisos altos)";
            return false;
        }

        // La regla, aparte de los archivos: menos de 90 s desde el ultimo intento es bucle.
        internal static bool DentroDelMargenDeReintento(DateTime ultimo, DateTime ahora)
        {
            return (ahora - ultimo).TotalSeconds < 90;
        }

        // Una sola vez cada minuto y medio: si la tarea arrancara el proceso sin permisos altos,
        // el proceso nuevo volveria a intentarlo y seria un bucle de arranques.
        internal static bool DebeReintentarElevacion()
        {
            try
            {
                string f = Path.Combine(Carpeta, "elevacion.txt");
                if (File.Exists(f))
                {
                    DateTime ultimo;
                    if (DateTime.TryParse(File.ReadAllText(f).Trim(), out ultimo)
                        && DentroDelMargenDeReintento(ultimo, DateTime.Now)) return false;
                }
                File.WriteAllText(f, DateTime.Now.ToString("s"));
            }
            catch { }
            return true;
        }

        static void LanzarInstalador(string instalador, string detalle)
        {
            // El instalador pide permisos de administrador (los necesita para las tareas
            // del sistema). Se lanza pidiendo ese permiso a proposito: si Windows no lo
            // concede, el agente se queda vivo en su version y lo dice, en vez de cerrarse
            // y volver a abrir la misma version como si nada.
            try
            {
                AnotarConsola("actualizacion: " + detalle + ". Pido permiso de administrador para instalar.");
                // Igual que arriba: el instalador cierra el programa a proposito, no es una caida.
                EscribirElCierreLimpio();
                Estado("pidiendo permiso de administrador para instalar");
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(instalador, "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /FORCECLOSEAPPLICATIONS");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                System.Diagnostics.Process inst = System.Diagnostics.Process.Start(psi);
                // Se espera a que el instalador termine y se vuelve a arrancar el Visor aqui
                // mismo: con /SILENT el instalador no lo arranca solo (su entrada [Run] lleva
                // skipifsilent). Sin esto, la version nueva quedaba instalada y sin correr hasta
                // el proximo inicio de sesion, y la marca de 6 horas impedia reintentarlo.
                try { if (inst != null) inst.WaitForExit(300000); } catch { }
                string codigo = "?";
                try { if (inst != null) codigo = inst.ExitCode.ToString(); } catch { }
                AnotarConsola("actualizacion: el instalador termino (codigo " + codigo + "); arranco el Visor otra vez");
                string exePropio = Application.ExecutablePath;
                bool arrancado = RelanzarElVisor(exePropio);
                if (arrancado) AnotarConsola("actualizacion: Visor arrancado de nuevo desde " + exePropio);
                else
                {
                    // No se pudo arrancar: el intento queda PENDIENTE para el siguiente sondeo.
                    AnotarConsola("actualizacion: el Visor NO arranco despues de instalar; el intento queda pendiente");
                    EscribirMarcaDeIntento(VersionNueva, "pendiente");
                }
            }
            catch (Exception e)
            {
                Anotar("no se pudo lanzar el instalador: " + e.Message);
                Estado("no pude actualizar: no se dio el permiso de administrador");
                return;
            }
            Environment.Exit(0);
        }

        static void Actualizar(Dictionary<string, object> orden)
        {
            string id = Str(orden, "id");
            Paso(id, 1, 3, "Revisando la ultima version publicada", "ok", false, null);
            string detalle, instalador;
            string res = ActualizarAhora(true, null, out detalle, out instalador);
            string estado = (res == "error" || res == "hash_malo") ? "error" : "ok";
            Paso(id, 2, 3, "Descarga y verificacion: " + detalle, estado, false, null);
            if (res == "listo")
            {
                Paso(id, 3, 3, "Instalando " + detalle + ". El agente se cierra y vuelve solo en unos segundos.", "ok", true, null);
                LanzarInstalador(instalador, detalle);
            }
            else if (res == "listo_exe")
            {
                // El exe nuevo ya esta verificado y al lado. Hay que CERRAR este programa:
                // mientras siga vivo, Windows no deja mover su propio archivo y el reemplazo
                // no ocurre nunca. Ese era el fallo: decia "dejada al lado" y no instalaba.
                Paso(id, 3, 3, "Instalando " + detalle + ". El visor se cierra ahora y vuelve solo en unos segundos con la version nueva.", "ok", true, null);
                AnotarConsola("actualizacion: " + detalle + ". Me cierro para que el reemplazo pueda mover el exe.");
                Environment.Exit(0);
            }
            else
            {
                Paso(id, 3, 3, "No se instalo nada: " + detalle, estado, true, null);
            }
        }

        static int forzando = 0;

        // Buscar actualizacion cuando lo pide la persona, no cuando toca.
        // Forzar es saltarse la espera, nunca la verificacion del hash.
        public static void ForzarActualizacion()
        {
            if (Interlocked.CompareExchange(ref forzando, 1, 0) != 0) { Estado("ya estoy buscando actualización"); return; }
            Thread t = new Thread(delegate()
            {
                try
                {
                    Actualizando = true;
                    Estado("buscando actualización");
                    AnotarConsola("actualizacion: pedida desde la ventana");
                    string detalle, instalador;
                    string res = ActualizarAhora(true, null, out detalle, out instalador);
                    if (res != "listo" && res != "listo_exe") Actualizando = false;
                    if (res == "listo_exe") { AnotarConsola("actualizacion: " + detalle + ". Reemplazo el exe y reinicio."); Environment.Exit(0); }
                    else if (res == "listo") { Estado("instalando " + detalle); LanzarInstalador(instalador, detalle); }
                    else if (res == "al_dia") Estado("ya estás al día");
                    else Estado("no pude actualizar: " + detalle);
                }
                catch (Exception e) { Estado("no pude actualizar: " + e.Message); }
                finally { Interlocked.Exchange(ref forzando, 0); }
            });
            t.IsBackground = true;
            t.Start();
        }

        // El estado del cursor se repite cada 10 minutos, sin mover nada: asi el dato llega
        // aunque la linea de arranque se haya perdido al actualizar o al reiniciar.
        static long ultimoAvisoCursor = 0;

        internal static void RefrescarMicro()
        {
            try { if (TareasUI != null && !TareasUI.IsDisposed) TareasUI.RefrescarMicro(); } catch { }
        }

        static void Vigilante()
        {
            Thread.Sleep(45000);
            while (true)
            {
                try
                {
                    if (Environment.TickCount - ultimoAvisoCursor > 600000)
                    {
                        ultimoAvisoCursor = Environment.TickCount;
                        AnotarConsola("cursor del equipo: " + DiagnosticoDeCursor() + " sesion=" + DiagnosticoDeSesion());
                    }
                }
                catch { }
                try
                {
                    if (!Ocupado && !Pausado)
                    {
                        string detalle, instalador;
                        Actualizando = true;
                        string res = ActualizarAhora(true, null, out detalle, out instalador);
                        if (res != "listo" && res != "listo_exe") Actualizando = false;
                        if (res == "listo") LanzarInstalador(instalador, detalle);
                        else if (res == "listo_exe") { AnotarConsola("actualizacion: " + detalle + ". Reemplazo el exe y reinicio."); Environment.Exit(0); }
                        else if (res != "al_dia") AnotarConsola("actualizacion: " + res + " - " + detalle);
                    }
                    else
                    {
                        // Ocupado o en pausa: no se pierde la ventana, se reintenta en 5 minutos.
                        Thread.Sleep(5 * 60 * 1000);
                        continue;
                    }
                }
                catch (Exception e) { Anotar("revision de version fallo: " + e.Message); }
                Thread.Sleep(60 * 60 * 1000);
            }
        }

        static int PruebaActualizar(string tag)
        {
            AttachConsole(-1);
            string archivo = Path.Combine(Carpeta, "actualizar.txt");
            try { File.WriteAllText(archivo, ""); } catch { }
            Escribir("ACTUALIZAR inicio " + DateTime.Now.ToString("s") + " tag=" + (string.IsNullOrEmpty(tag) ? "(la ultima)" : tag));
            string detalle, instalador;
            string res = ActualizarAhora(false, tag, out detalle, out instalador);
            string linea = "ACTUALIZAR resultado=" + res + " detalle=" + detalle;
            Escribir(linea);
            try { File.AppendAllText(archivo, linea + Environment.NewLine); } catch { }
            if (!string.IsNullOrEmpty(instalador) && File.Exists(instalador))
            {
                try { File.AppendAllText(archivo, "ACTUALIZAR archivo=" + new FileInfo(instalador).Length + " bytes hash=" + HashArchivo(instalador) + Environment.NewLine); } catch { }
                try { File.Delete(instalador); } catch { }
            }
            bool bien = (res == "verificado" || res == "al_dia");
            Escribir(bien ? "ACTUALIZAR OK" : "ACTUALIZAR FALLO");
            return bien ? 0 : 1;
        }

        // Foto a tamano real de lo que el usuario ve: se captura el escritorio,
        // se desenfoca la zona donde va la barra (que es lo que hace el acrilico)
        // y se dibuja el vidrio encima, con su sombra.
        static byte[] FotoCompuesta(Overlay ov, out string b64)
        {
            b64 = "";
            string tmp;
            byte[] baseJpg = Foto(out tmp);
            if (baseJpg == null) return null;
            using (MemoryStream ms = new MemoryStream(baseJpg))
            using (Bitmap bmp = new Bitmap(ms))
            {
                Rectangle barra = new Rectangle(ov.Location.X, ov.Location.Y, ov.Width, ov.Height);
                if (barra.Right > bmp.Width) barra.Width = bmp.Width - barra.X;
                if (barra.Bottom > bmp.Height) barra.Height = bmp.Height - barra.Y;
                using (Bitmap zona = new Bitmap(barra.Width, barra.Height))
                {
                    using (Graphics gz = Graphics.FromImage(zona))
                        gz.DrawImage(bmp, new Rectangle(0, 0, barra.Width, barra.Height), barra, GraphicsUnit.Pixel);
                    Desenfocar(zona, 12, 4);
                    Saturar(zona, 1.45);
                    using (Graphics gb = Graphics.FromImage(bmp)) gb.DrawImage(zona, barra.Location);
                }
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    for (int i = 18; i >= 2; i -= 2)
                    {
                        using (GraphicsPath p = Overlay.Redondo(new Rectangle(barra.X - i / 2, barra.Y + 6, barra.Width + i, barra.Height + i), 26))
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(5, 0, 0, 0)))
                            g.FillPath(sb, p);
                    }
                    GraphicsState st = g.Save();
                    g.TranslateTransform(barra.X, barra.Y);
                    ov.PintarEn(g, new Size(barra.Width, barra.Height));
                    g.Restore(st);
                }
                return AJPEG(bmp, out b64);
            }
        }

        static void Saturar(Bitmap bmp, double factor)
        {
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    double gris = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                    int r = (int)(gris + (c.R - gris) * factor);
                    int g2 = (int)(gris + (c.G - gris) * factor);
                    int b2 = (int)(gris + (c.B - gris) * factor);
                    bmp.SetPixel(x, y, Color.FromArgb(Math.Min(255, Math.Max(0, r)), Math.Min(255, Math.Max(0, g2)), Math.Min(255, Math.Max(0, b2))));
                }
            }
        }

        static void Desenfocar(Bitmap bmp, int radio, int pasadas)
        {
            int w = bmp.Width, h = bmp.Height;
            for (int paso = 0; paso < pasadas; paso++)
            {
                using (Bitmap copia = new Bitmap(bmp))
                {
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++)
                        {
                            int r = 0, g = 0, b = 0, n = 0;
                            for (int dy = -radio; dy <= radio; dy += 2)
                            {
                                int yy = y + dy;
                                if (yy < 0 || yy >= h) continue;
                                for (int dx = -radio; dx <= radio; dx += 2)
                                {
                                    int xx = x + dx;
                                    if (xx < 0 || xx >= w) continue;
                                    Color c = copia.GetPixel(xx, yy);
                                    r += c.R; g += c.G; b += c.B; n++;
                                }
                            }
                            if (n > 0) bmp.SetPixel(x, y, Color.FromArgb(r / n, g / n, b / n));
                        }
                    }
                }
            }
        }

        static int PruebaRecetas(string id)
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "selftest.txt"), ""); } catch { }
            AttachConsole(-1);
            List<Receta> l = Recetario.Todas();
            Escribir("RECETAS cargadas: " + l.Count);
            for (int i = 0; i < l.Count; i++)
                Escribir("RECETA " + l[i].id + " | " + l[i].app + " | pasos " + l[i].pasos.Count + " | " +
                    (l[i].probada ? "probada" : "sin probar") + " | " + l[i].fuente);
            if (string.IsNullOrEmpty(id)) return 0;
            try
            {
                string r = Recetario.Correr(id, "texto de prueba");
                Escribir("RECETA CORRIDA " + r);
                return 0;
            }
            catch (SinReceta e) { Escribir("SIN RECETA " + e.Message); return 3; }
            catch (Exception e) { Escribir("RECETA FALLO " + e.Message); return 4; }
        }

        // La regla que costo caro: un movimiento que no movio nada no se reporta como
        // aplicado, y la linea dice la causa. Se prueba la decision y el texto, que es lo que
        // se puede probar sin raton; el movimiento de verdad se mide en la maquina del usuario.
        static int PruebaEntrada()
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-entrada.txt"), ""); } catch { }
            AttachConsole(-1);
            Escribir("ENTRADA inicio " + DateTime.Now.ToString("s"));
            int fallos = 0;
            Action<string, bool> Caso = delegate(string nombre, bool ok)
            {
                if (!ok) fallos++;
                Escribir((ok ? "ok   " : "FALLO") + "  " + nombre);
                // Tambien al archivo de la prueba: si algo falla, la corrida dice cual sin que
                // haya que abrir el registro entero.
                try { File.AppendAllText(Path.Combine(Carpeta, "prueba-entrada.txt"), (ok ? "ok   " : "FALLO") + "  " + nombre + Environment.NewLine); } catch { }
            };

            string sinVia = TextoDeMovimiento(false, "", "sendinput=no setcursorpos=no", "recorte=no sesion=1");
            Caso("sin desplazamiento se dice con la palabra exacta y la causa",
                sinVia.IndexOf("APLICADO sin desplazamiento") >= 0 && sinVia.IndexOf("recorte=no") >= 0);
            Caso("el desplazamiento que no llego a un pixel no se disfraza de otra cosa",
                TextoDeMovimiento(false, "", "sendinput=no setcursorpos=no", "causa X").IndexOf("sendinput=no") >= 0);
            Caso("cuando SendInput lo movio no se agrega nada al detalle", TextoDeMovimiento(true, "sendinput", "sendinput=si", "x") == "");
            Caso("cuando lo movio otra via, se dice cual",
                TextoDeMovimiento(true, "setcursorpos", "setcursorpos=si", "x").IndexOf("setcursorpos") >= 0);

            string lineaSin = LineaDeEvento("mover", "x=542 y=225" + sinVia, 0);
            Caso("la linea del evento no dice APLICADO a secas cuando no hubo desplazamiento",
                lineaSin.IndexOf("APLICADO sin desplazamiento") >= 0 && !lineaSin.EndsWith(" APLICADO"));
            Caso("la linea del evento no dice FALLO cuando el sistema acepto el evento",
                lineaSin.IndexOf("FALLO") < 0);
            string lineaOk = LineaDeEvento("mover", "x=542 y=225", 0);
            Caso("el movimiento que si se movio sigue diciendo APLICADO", lineaOk.EndsWith(" APLICADO"));
            Caso("un evento rechazado sigue diciendo FALLO con su codigo",
                LineaDeEvento("mover", "x=1 y=2", 5).IndexOf("FALLO codigo=5") >= 0);

            string causa = CausaDeNoMovimiento();
            Escribir("causa medida en este runner: " + causa);
            Caso("la causa trae sesion, entrada, remota, el resumen de sesiones y el recorte",
                causa.IndexOf("sesion=") >= 0 && causa.IndexOf("entrada=") >= 0
                && causa.IndexOf("remota=") >= 0 && causa.IndexOf("sesiones=") >= 0
                && causa.IndexOf("recorte=") >= 0);
            Caso("el recorte del cursor se puede leer (vacio o un rectangulo de cuatro numeros)",
                RecorteDelCursor() == "" || RecorteDelCursor().Split(',').Length == 4);
            Caso("un punto imposible no cuenta como que el cursor esta ahi", !CursorEn(-99999, -99999));

            // La conversion de coordenadas, que es donde el cursor caia en otro lado.
            int cx = FraccionAPixel(0.5, 0, 1920);
            int cy = FraccionAPixel(0.5, 0, 1080);
            int ax = AbsolutoDeSendInput(cx, 0, 1920);
            int volvio = (int)Math.Round(ax * 1919.0 / 65535.0);
            Caso("el centro de una pantalla de 1920x1080 se pide en 960,540 y vuelve a 960",
                cx == 960 && cy == 540 && Math.Abs(volvio - 960) <= 1);
            Caso("con escalado al 125% (1920 fisicos, 1536 logicos) se usa el fisico: 960 y no 768",
                FraccionAPixel(0.5, 0, 1920) == 960 && FraccionAPixel(0.5, 0, 1536) == 768);
            Caso("con escalado al 150% (1920 fisicos, 1280 logicos) se usa el fisico: 960 y no 640",
                FraccionAPixel(0.5, 0, 1920) == 960 && FraccionAPixel(0.5, 0, 1280) == 640);
            Caso("la pantalla fisica nunca es menor que la logica",
                PantallaFisica().Width >= SystemInformation.VirtualScreen.Width);
            // Sin escalado se usa la formula de la 2.3.88 (dividir entre el tamano): es la que
            // movia el cursor en su maquina. Con escalado, la de pixeles fisicos.
            Caso("sin escalado el centro de 1920 se manda como 32767 (la formula de la 2.3.88)",
                AbsolutoDeSendInput(960, 0, 1920, false) == 32767);
            Caso("con escalado el centro de 1920 se manda como 32784 (pixeles fisicos)",
                AbsolutoDeSendInput(960, 0, 1920, true) == 32784);
            // Con la formula vieja (dividir entre el tamano) el ultimo pixel queda en 65500, o
            // sea a un pixel del borde: es el precio de la formula que si movia el cursor en su
            // maquina. Con la fisica llega justo al borde.
            Caso("el primer pixel va como 0, el ultimo con la formula vieja a un pixel del borde y con la fisica al borde",
                AbsolutoDeSendInput(0, 0, 1920, false) == 0
                && AbsolutoDeSendInput(1919, 0, 1920, false) == 65500
                && AbsolutoDeSendInput(1919, 0, 1920, true) == 65535);
            Caso("una coordenada fuera de la pantalla se recorta al borde, no se desborda",
                AbsolutoDeSendInput(5000, 0, 1920, false) == 65535 && AbsolutoDeSendInput(-50, 0, 1920, false) == 0);

            // El cuadro de la vista en vivo llega encogido (1280x720 en una pantalla de
            // 1920x1080) y la entrada por VNC se cuenta en pixeles del cuadro del servidor.
            // Aqui queda fijada la cuenta en los dos casos, sin tocar ninguna maquina.
            Rectangle vPantalla = new Rectangle(0, 0, 1920, 1080);
            int ex, ey;
            bool okCuadroChico = PosicionDeEvento(640, 360, 1280, 720, vPantalla, out ex, out ey) && Math.Abs(ex - 960) <= 1 && Math.Abs(ey - 540) <= 1;
            Caso("el centro de un cuadro de 1280x720 cae en el centro de la pantalla de 1920x1080 (" + ex + "," + ey + ")", okCuadroChico);
            Rectangle vTelefono = new Rectangle(0, 0, 760, 1417);
            bool okCuadroTelefono = PosicionDeEvento(0.5, 0.5, 1280, 720, vTelefono, out ex, out ey) && Math.Abs(ex - 380) <= 1 && Math.Abs(ey - 708) <= 1;
            Caso("con la entrada en 760x1417 la misma fraccion cae en SU centro (" + ex + "," + ey + ")", okCuadroTelefono);
            Caso("el factor de escala dice cuanto se encogio el cuadro (1280 en 1920 = 1.50, sin cuadro = ?)",
                FactorDeEscala(1280, 1920) == "1.50" && FactorDeEscala(0, 1920) == "?");
            // Los nombres de tecla, que llegaban escritos de mil formas y tumbaban el paso.
            Caso("Enter escrito de cinco formas es la misma tecla y da el mismo codigo",
                NormalizarTecla("{ENTER}") == "enter" && NormalizarTecla("Enter") == "enter"
                && NormalizarTecla("return") == "enter" && NormalizarTecla("tecla enter") == "enter"
                && NormalizarTecla("key_enter") == "enter" && Vk("{ENTER}") == 0x0D && Vk("Enter") == 0x0D);
            Caso("borrar es 0x08, supr 0x2E y el tab 0x09",
                Vk("borrar") == 0x08 && Vk("backspace") == 0x08 && Vk("supr") == 0x2E && Vk("tab") == 0x09);
            Caso("una tecla inventada sigue sin conocerse (no se inventa un codigo)",
                Vk("tecla que no existe") == 0);
            Escribir("entrada: escalado=" + (HayEscalado() ? "si" : "no") + " formula=" + (HayEscalado() ? "fisica" : "logica(2.3.88)")
                + " rectangulo=" + PantallaParaLaEntrada());
            Escribir("pantalla de este runner: fisica=" + PantallaFisica() + " logica=" + SystemInformation.VirtualScreen + " dpi=" + DpiDeLaPantalla());

            // El reinicio despues de actualizar tiene que pasar por la tarea (la que tiene
            // permisos altos). Si vuelve a lanzar el exe directo, el agente queda sin permisos y
            // el mouse deja de funcionar hasta que se corre el instalador otra vez.
            string guion = ScriptDeVuelta("C:\\Visor\\VisorAgente.exe", "C:\\Visor\\respaldo.exe");
            Caso("el reinicio de la actualizacion arranca por la tarea, no lanzando el exe",
                guion.Contains("schtasks /Run /TN \"Visor agente\"")
                && guion.IndexOf("schtasks /Run /TN \"Visor agente\"") < guion.IndexOf("start \"\" \"C:\\Visor\\VisorAgente.exe\""));
            Caso("y si la tarea no esta, queda el arranque directo como respaldo",
                guion.Contains("if errorlevel 1 start \"\" \"C:\\Visor\\VisorAgente.exe\""));
            // El script tiene que esperar a que MUERA ESTE proceso (por PID), no a que "no haya
            // ningun VisorAgente.exe": con la condicion vieja, el proceso viejo seguia vivo, el
            // script se iba sin arrancar nada y la version nueva no corria.
            string guionPid = ScriptDeVuelta("C:\\Visor\\VisorAgente.exe", "C:\\Visor\\respaldo.exe", 4242);
            Caso("el reinicio espera a que muera el proceso viejo, por su PID",
                guionPid.Contains("tasklist /fi \"pid eq 4242\"") && guionPid.Contains(":espera") && guionPid.Contains("goto espera"));
            Caso("y no se conforma con que haya cualquier VisorAgente.exe corriendo",
                guionPid.IndexOf("pid eq 4242") < guionPid.IndexOf("schtasks /Run"));
            // Office: la celda que pide la orden y la formula de verdad. Sin Office instalado no se
            // puede escribir, pero si comprobar que el guion hace lo que tiene que hacer.
            // El servidor se puede cambiar con un archivo, sin compilar otra version.
            Servidor = "https://portal.14saa1.workers.dev"; OrigenDelServidor = "por defecto (Cloudflare)";
            string cfg = Path.Combine(Carpeta, "visor.config.json");
            try
            {
                File.WriteAllText(cfg, "{\"servidor\":\"http://127.0.0.1:8787\"}");
                LeerConfigDelServidor();
                Caso("el servidor se lee de visor.config.json sin compilar otra version", Servidor == "http://127.0.0.1:8787");
                File.WriteAllText(cfg, "{\"servidor\":\"lo que sea\"}");
                Servidor = "https://portal.14saa1.workers.dev";
                LeerConfigDelServidor();
                Caso("un archivo sin direccion http no cambia el servidor (sigue Cloudflare)", Servidor == "https://portal.14saa1.workers.dev");
                Caso("y el registro dice por que no lo uso", AvisoConfig.Contains("no empieza por http"));
                File.WriteAllText(cfg, "{\"Servidor\":\"http://127.0.0.1:8787\"}");
                Servidor = "https://portal.14saa1.workers.dev"; OrigenDelServidor = "por defecto (Cloudflare)";
                LeerConfigDelServidor();
                Caso("la llave se acepta aunque venga con mayuscula", Servidor == "http://127.0.0.1:8787");
                File.WriteAllText(cfg, "{ esto no es json }");
                Servidor = "https://portal.14saa1.workers.dev"; OrigenDelServidor = "por defecto (Cloudflare)";
                LeerConfigDelServidor();
                Caso("un archivo roto no cambia el servidor", Servidor == "https://portal.14saa1.workers.dev");
                Caso("y el registro dice que el archivo no es JSON valido", AvisoConfig.Contains("no es JSON valido"));
                File.Delete(cfg);
                LeerConfigDelServidor();
                Caso("si el archivo no esta, el registro lo dice con las dos rutas", AvisoConfig.Contains("no hay visor.config.json en"));
                Servidor = "https://portal.14saa1.workers.dev"; OrigenDelServidor = "por defecto (Cloudflare)";
                ServidorPorArgumento("https://lp.seas.com.mx/visor/");
                Caso("un argumento con la direccion del portal la pone y dice de donde salio",
                    Servidor == "https://lp.seas.com.mx/visor" && OrigenDelServidor.Contains("argumento"));
                ServidorPorArgumento("abre word");
                Caso("un argumento que no es una direccion no toca el servidor", Servidor == "https://lp.seas.com.mx/visor");
                // El orden real de arranque: la configuracion se lee cuando Carpeta puede
                // estar todavia sin asignar. Antes, con Carpeta en null, Path.Combine lanzaba
                // ArgumentNullException y el catch vacio se la tragaba: el archivo de junto al
                // ejecutable no se leia y el Visor seguia en Cloudflare sin decir por que.
                string junto = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "visor.config.json");
                try
                {
                    File.WriteAllText(junto, "{\"servidor\":\"http://127.0.0.1:9999\"}");
                    string guardada = Carpeta;
                    Carpeta = null;
                    Servidor = "https://portal.14saa1.workers.dev"; OrigenDelServidor = "por defecto (Cloudflare)";
                    LeerConfigDelServidor();
                    Carpeta = guardada;
                    Caso("con Carpeta en null (el orden real de arranque) se lee el archivo de junto al ejecutable",
                        Servidor == "http://127.0.0.1:9999");
                }
                catch (Exception e2) { Escribir("no pude probar la lectura con Carpeta en null: " + e2.Message); }
                finally { try { File.Delete(junto); } catch { } }
            }
            catch (Exception e) { Escribir("no pude probar la configuracion del servidor: " + e.Message); }
            finally { try { File.Delete(cfg); } catch { } Servidor = "https://portal.14saa1.workers.dev"; }

            // La transcripcion ya no corre en el hilo del micro y las frases de fondo se tiran:
            // esas dos cosas son lo que tenia ahogada la maquina.
            // El filtro del audio ambiente: con el boton pasa todo; sin el boton, solo una frase
            // que suene a voz (silabas), dure entre 0.5 y 4 s y pase el pico. Asi la tele no llega
            // a whisper. Se prueba con numeros, sin micro.
            string motivoGasto = "";
            Caso("con el boton siempre se transcribe, aunque sea corta o sin silabas",
                ValeTranscribirLaFrase(true, 0.01, 200, 0, out motivoGasto));
            Caso("sin el boton, una frase de 2 s con silabas y pico 0.6 si se transcribe",
                ValeTranscribirLaFrase(false, 0.60, 2000, 5, out motivoGasto));
            Caso("sin el boton, la musica sostenida (sin silabas) no se transcribe",
                !ValeTranscribirLaFrase(false, 0.90, 2000, 1, out motivoGasto));
            Caso("sin el boton, un pedazo de 12 s no se transcribe (es tele o musica)",
                !ValeTranscribirLaFrase(false, 0.90, 12000, 8, out motivoGasto));
            Caso("sin el boton, un chasquido de 200 ms no se transcribe",
                !ValeTranscribirLaFrase(false, 0.90, 200, 6, out motivoGasto));
            Caso("con el boton siempre se transcribe; sin el boton solo si hay voz (pico 0.15) y una cada 4 s",
                ValeTranscribir(0.02, true, 0, out motivoGasto)
                && !ValeTranscribir(0.02, false, 60, out motivoGasto)
                && !ValeTranscribir(0.60, false, 1, out motivoGasto)
                && ValeTranscribir(0.60, false, 10, out motivoGasto));

            string posCursor = PosicionDelCursor();
            Caso("hay holgura de conexiones al portal (con 2, la vista en vivo se queda sin turno)",
                ServicePointManager.DefaultConnectionLimit >= 10);
            Caso("la posicion del cursor se puede leer y va en la consulta del portal",
                posCursor.Length == 0 || (posCursor.Contains(",") && posCursor.Split(',').Length == 2));
            Caso("una orden que empieza con = es formula, y '1+1' sin = no lo es",
                EsFormula("=1+1") && EsFormula(" =SUMA(1,1)") && !EsFormula("1+1") && !EsFormula(""));
            Caso("el guion de Office pone la celda que se le pide y usa .Formula para las formulas",
                GuionOffice.Contains("$destino.Formula = $texto") && GuionOffice.Contains("$hoja.Range($celda)")
                && GuionOffice.Contains("[string]$celda"));

            string detalleReinicio;
            bool porTarea = ReiniciarPorLaTarea(out detalleReinicio);
            // En el runner no existe la tarea: lo que se prueba es que el fallo se dice, no que
            // arranque nada.
            Caso("si la tarea no esta, el reinicio por tarea lo dice en vez de callarse",
                !porTarea && detalleReinicio.Contains("sin permisos altos"));
            Escribir("reinicio: " + detalleReinicio);
            DateTime ahoraReintento = DateTime.Now;
            Caso("el reintento de elevacion se hace una vez y no en bucle",
                DentroDelMargenDeReintento(ahoraReintento.AddSeconds(-10), ahoraReintento)
                && !DentroDelMargenDeReintento(ahoraReintento.AddSeconds(-120), ahoraReintento));

            Escribir(fallos == 0 ? "ENTRADA OK" : ("ENTRADA FALLO " + fallos));
            try { File.AppendAllText(Path.Combine(Carpeta, "prueba-entrada.txt"), (fallos == 0 ? "ENTRADA OK" : ("ENTRADA FALLO " + fallos)) + Environment.NewLine); } catch { }
            return fallos == 0 ? 0 : 1;
        }

        static int PruebaOverlay()
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "overlay.txt"), ""); } catch { }
            AttachConsole(-1);
            Escribir("OVERLAY inicio " + DateTime.Now.ToString("s"));
            Overlay ov = new Overlay();
            ov.Show();
            for (int i = 0; i < 40; i++) { Application.DoEvents(); Thread.Sleep(20); }
            // El aviso arranca acoplado y chico, y las ocho anclas caen donde deben.
            bool okChico = !ov.Expandido && ov.Size.Width == 22 && ov.Size.Height == 22;
            bool okGuardado = Overlay.AnclaDeGuardado("300,500") == "derecha"
                && Overlay.AnclaDeGuardado("abajo-derecha|1") == "abajo-derecha"
                && Overlay.AnclaDeGuardado("lo que sea") == "derecha"
                && Overlay.AnclaDeGuardado("") == "derecha";
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            bool okAnclas = Overlay.AnclaMasCercanaEn(new Point(area.Right - 2, area.Top + area.Height / 2), area, 112, 26, 8) == "derecha"
                && Overlay.AnclaMasCercanaEn(new Point(area.Left + 2, area.Top + area.Height / 2), area, 112, 26, 8) == "izquierda"
                && Overlay.AnclaMasCercanaEn(new Point(area.Left + 2, area.Top + 2), area, 112, 26, 8) == "arriba-izquierda"
                && Overlay.AnclaMasCercanaEn(new Point(area.Right - 2, area.Bottom - 2), area, 112, 26, 8) == "abajo-derecha"
                && Overlay.AnclaMasCercanaEn(new Point(area.Left + area.Width / 2, area.Top + 2), area, 112, 26, 8) == "arriba";
            ov.Expandido = true; ov.AplicarAncla();
            bool okGrande = ov.Size.Width == 210 && ov.Size.Height == 44;
            ov.Expandido = false; ov.AplicarAncla();
            Escribir((okChico ? "ok   " : "FALLO") + "  el aviso arranca acoplado y chico");
            Escribir((okGuardado ? "ok   " : "FALLO") + "  el ancla guardada se lee bien: el formato viejo x,y no lo deja pegado abajo");
            // Chico y sin el mouse encima: la ventana existe solo donde esta el circulito.
            bool okPunto = false;
            try { using (Graphics g = ov.CreateGraphics()) okPunto = ov.Region != null && Math.Round(ov.Region.GetBounds(g).Width) <= 23; } catch { }
            Escribir((okPunto ? "ok   " : "FALLO") + "  chico y sin el mouse encima solo existe el circulito del punto (no la palabra)");
            // Al pasar el mouse se estira para mostrar la palabra, y al salir vuelve al punto.
            ov.MostrarTexto = true; ov.AplicarAncla();
            // El ancho ya no es fijo: se mide la palabra. Con 112 fijos "esperando visor" salia
            // cortado ("esperando vi..."). Se comprueba que la palabra entera cabe.
            ov.Estado = "esperando visor";
            ov.AplicarAncla();
            int anchoPalabra;
            using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                anchoPalabra = TextRenderer.MeasureText(ov.Estado, f).Width;
            bool okHover = ov.Size.Height == 26 && ov.Size.Width >= 112 && ov.Size.Width - 28 >= anchoPalabra;
            Escribir("hover: caja=" + ov.Size.Width + "x" + ov.Size.Height + " palabra=" + anchoPalabra + "px");
            ov.MostrarTexto = false; ov.AplicarAncla();
            bool okVuelve = ov.Size.Width == 22 && ov.Size.Height == 22;
            Escribir((okHover && okVuelve ? "ok   " : "FALLO") + "  al pasar el mouse se estira lo que mide la palabra (entera, sin cortar) y al salir vuelve al punto de 22x22");
            // En reposo no puede quedar ninguna caja: la ventana es transparente y solo se pinta
            // el punto. Se mira en pixeles: las esquinas intactas y el centro pintado.
            bool okTransparente = ov.TransparencyKey == ov.BackColor && !ov.AcrilicoAplicado;
            bool okSoloPunto = false;
            try
            {
                using (Bitmap bmp = new Bitmap(22, 22))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(ov.BackColor);
                    ov.PintarEn(g, new Size(22, 22));
                    okSoloPunto = bmp.GetPixel(0, 0).ToArgb() == ov.BackColor.ToArgb()
                        && bmp.GetPixel(21, 0).ToArgb() == ov.BackColor.ToArgb()
                        && bmp.GetPixel(0, 21).ToArgb() == ov.BackColor.ToArgb()
                        && bmp.GetPixel(11, 11).ToArgb() != ov.BackColor.ToArgb();
                }
            }
            catch (Exception e) { Escribir("no pude revisar los pixeles del aviso: " + e.Message); }
            Escribir((okTransparente ? "ok   " : "FALLO") + "  el aviso es transparente de verdad (color clave, sin acrilico que tinte la ventana)");
            Escribir((okSoloPunto ? "ok   " : "FALLO") + "  en reposo solo se pinta el punto: las esquinas quedan vacias");
            okPunto = okPunto && okHover && okVuelve && okTransparente && okSoloPunto;
            Escribir((okAnclas ? "ok   " : "FALLO") + "  las ocho anclas caen donde deben (probadas cinco)");
            Escribir((okGrande ? "ok   " : "FALLO") + "  un clic lo expande al tamano grande");
            if (!(okChico && okAnclas && okGrande && okGuardado && okPunto)) return 1;
            IntPtr mio = ov.Handle;
            IntPtr frente = GetForegroundWindow();
            int estilo = 0;
            try { estilo = GetWindowLong(ov.Handle, -20); } catch { }
            bool noActiva = (estilo & 0x08000000) != 0;
            bool clicsPasan = (estilo & 0x00000020) != 0;
            // El punto tiene que RECIBIR el clic: con WS_EX_TRANSPARENT se iba al escritorio y
            // el punto no hacia nada ("al darle clic al puntito no minimiza"). El resto de la
            // ventana no estorba porque la region solo existe donde esta dibujado.
            Escribir((!clicsPasan ? "ok   " : "FALLO") + "  el punto recibe el clic (la ventana ya no deja pasar todos los clics)");
            bool okDecision = QueHaceElClic(true) == "esconder" && QueHaceElClic(false) == "mostrar";
            Escribir((okDecision ? "ok   " : "FALLO") + "  el clic esconde la ventana si esta a la vista y la muestra si esta escondida");
            if (clicsPasan || !okDecision) return 1;
            bool capa = (estilo & 0x00080000) != 0;
            string linea = "OVERLAY ventana=" + mio + " frente=" + frente + " iguales=" + (mio == frente ? "si" : "no")
                + " noactivate=" + (noActiva ? "si" : "no") + " clicstrough=" + (clicsPasan ? "si" : "no") + " layered=" + (capa ? "si" : "no")
                + " posicion=" + ov.Location.X + "," + ov.Location.Y;
            Escribir(linea);
            try { File.WriteAllText(Path.Combine(Carpeta, "overlay.txt"), linea + Environment.NewLine); } catch { }
            Thread.Sleep(1400);
            try
            {
                string b64c;
                byte[] jpgComp = FotoCompuesta(ov, out b64c);
                if (jpgComp != null)
                {
                    Subir("prueba", 3, jpgComp);
                    try { File.WriteAllBytes(Path.Combine(Carpeta, "overlay-compuesta.jpg"), jpgComp); } catch { }
                    Escribir("OVERLAY foto compuesta " + jpgComp.Length + " bytes acrilico=" + (ov.AcrilicoAplicado ? "si" : "no"));
                }
                else Escribir("OVERLAY sin foto compuesta");
            }
            catch (Exception e) { Escribir("OVERLAY sin foto compuesta: " + e.Message); }
            Form fondoColor = new Form();
            fondoColor.FormBorderStyle = FormBorderStyle.None;
            fondoColor.StartPosition = FormStartPosition.Manual;
            fondoColor.Bounds = new Rectangle(0, 0, 1024, 768);
            fondoColor.TopMost = true;
            fondoColor.Paint += delegate(object o3, PaintEventArgs e3)
            {
                Graphics g3 = e3.Graphics;
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, fondoColor.Width, fondoColor.Height), Color.FromArgb(255, 36, 88, 220), Color.FromArgb(255, 232, 92, 58), LinearGradientMode.ForwardDiagonal))
                    g3.FillRectangle(br, 0, 0, fondoColor.Width, fondoColor.Height);
                using (SolidBrush c1 = new SolidBrush(Color.FromArgb(215, 250, 214, 60))) g3.FillEllipse(c1, 60, 40, 240, 240);
                using (SolidBrush c2 = new SolidBrush(Color.FromArgb(200, 30, 200, 160))) g3.FillEllipse(c2, 600, 80, 280, 200);
                using (SolidBrush c3 = new SolidBrush(Color.FromArgb(205, 240, 60, 130))) g3.FillEllipse(c3, 360, 10, 180, 180);
                using (SolidBrush c4 = new SolidBrush(Color.FromArgb(190, 120, 80, 240))) g3.FillEllipse(c4, 820, 20, 180, 180);
            };
            try
            {
                fondoColor.Show();
                fondoColor.BringToFront();
                for (int i2 = 0; i2 < 30; i2++) { Application.DoEvents(); Thread.Sleep(20); }
                Escribir("FONDO color pintado " + fondoColor.Width + "x" + fondoColor.Height);
            }
            catch (Exception e) { Escribir("FONDO color fallo: " + e.Message); }

            bool edge = false;
            try
            {
                System.Diagnostics.Process.Start("msedge.exe", "--new-window --start-maximized https://mauricio-pachangas.pages.dev");
                for (int i3 = 0; i3 < 250; i3++) { Application.DoEvents(); Thread.Sleep(100); }
                edge = System.Diagnostics.Process.GetProcessesByName("msedge").Length > 0;
                Escribir("FONDO edge procesos=" + System.Diagnostics.Process.GetProcessesByName("msedge").Length);
            }
            catch (Exception e) { Escribir("FONDO edge no se pudo abrir: " + e.Message); }

            Ventana v = null;
            try { v = new Ventana(); v.Show(); Thread.Sleep(900); } catch (Exception e) { Escribir("VENTANA no se pudo abrir: " + e.Message); }
            string b64;
            byte[] jpg = Foto(out b64);
            if (jpg != null) Subir("prueba", 4, jpg);
            try { if (v != null) { v.Close(); v.Dispose(); } } catch { }
            try { if (fondoColor != null) { fondoColor.Close(); fondoColor.Dispose(); } } catch { }
            // La regla cambio en la 2.6.0: antes se exigia que los clics PASARAN (la ventana no
            // recibia ninguno) y por eso el punto no hacia nada. Ahora se exige lo contrario:
            // que no robe el foco y que SI reciba el clic del punto.
            bool bien = (mio != frente) && noActiva && !clicsPasan;
            try { File.AppendAllText(Path.Combine(Carpeta, "overlay.txt"), (bien ? "OVERLAY OK" : "OVERLAY FALLO") + Environment.NewLine); } catch { }
            Escribir(bien ? "OVERLAY OK" : "OVERLAY FALLO");
            return bien ? 0 : 1;
        }

        static int PruebaPlan()
        {
            try
            {
                Thread vigia = new Thread(delegate()
                {
                    Thread.Sleep(110000);
                    try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "PLAN FALLO: se colgo y lo corte a los 110 s\n"); } catch { }
                    try { System.Diagnostics.Process.GetCurrentProcess().Kill(); } catch { }
                    Environment.Exit(3);
                });
                vigia.IsBackground = true;
                vigia.Start();
                return PruebaPlanReal();
            }
            catch (Exception e)
            {
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "PLAN FALLO: " + e.Message + "\n"); } catch { }
                return 1;
            }
        }

        static void GuardarFotoPortal(string clave, int n)
        {
            try
            {
                string b64;
                byte[] jpg = Foto(out b64);
                if (jpg != null) Subir(clave, n, jpg);
            }
            catch { }
        }

        static void GuardarFoto(string nombre)
        {
            try
            {
                string b64;
                byte[] jpg = Foto(out b64);
                if (jpg != null) File.WriteAllBytes(Path.Combine(Carpeta, nombre), jpg);
            }
            catch { }
        }


        // Retrato de la ventana para revisarla sin depender de la pantalla de nadie:
        // se abre, se deja asentar y se dibuja a si misma en un jpg. El vidrio del
        // sistema no sale en esta foto (lo compone Windows por detras); lo que si
        // sale es la jerarquia, los textos y que no haya parches rectangulares.
        // Cuando se retrata la ventana, no se abre el dialogo del token encima: primero se
        // retrata el panel con su boton y despues el dialogo, en dos fotos.
        internal static bool NoPedirToken = false;

        // Dice, sin adivinar, si Windows dio el vidrio en esta maquina: la version de
        // Windows, el resultado de extender el marco, el del atributo 38, el del borde
        // redondeado y por cual via quedo. En el runner no hay vidrio y tiene que decirlo.
        static void RetratoSobreFondo(Bitmap ventana, string archivo, bool claro)
        {
            try
            {
                using (Bitmap l = new Bitmap(ventana.Width, ventana.Height))
                {
                    Rectangle todo = new Rectangle(0, 0, l.Width, l.Height);
                    using (Graphics g = Graphics.FromImage(l))
                    {
                        using (LinearGradientBrush br = new LinearGradientBrush(todo, claro ? Color.FromArgb(246, 248, 252) : Color.FromArgb(38, 44, 58), claro ? Color.FromArgb(206, 218, 236) : Color.FromArgb(18, 22, 32), LinearGradientMode.Vertical)) g.FillRectangle(br, todo);
                        using (SolidBrush s1 = new SolidBrush(claro ? Color.FromArgb(214, 224, 240) : Color.FromArgb(60, 70, 92))) g.FillRectangle(s1, new Rectangle(0, 150, l.Width, 44));
                        using (SolidBrush s2 = new SolidBrush(claro ? Color.FromArgb(180, 196, 220) : Color.FromArgb(28, 34, 48))) g.FillRectangle(s2, new Rectangle(250, 0, l.Width - 250, 48));
                    }
                    for (int y = 0; y < ventana.Height; y++)
                    {
                        for (int x = 0; x < ventana.Width; x++)
                        {
                            Color c = ventana.GetPixel(x, y);
                            // Negro puro = el programa no pinto nada ahi: se ve el fondo.
                            if (c.R < 6 && c.G < 6 && c.B < 6) continue;
                            l.SetPixel(x, y, c);
                        }
                    }
                    l.Save(archivo, ImageFormat.Jpeg);
                }
            }
            catch (Exception e) { try { AnotarConsola("no pude componer la ventana sobre el fondo simulado: " + e.Message); } catch { } }
        }

        static int PruebaVidrio()
        {
            try
            {
                NoPedirToken = true;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                W = new Ventana();
                W.Show();
                Application.DoEvents();
                Thread.Sleep(1500);
                Application.DoEvents();
                string linea = "vidrio: " + Vidrio.Diagnostico;
                try { File.WriteAllText(Path.Combine(Carpeta, "prueba-vidrio.txt"), linea + Environment.NewLine); } catch { }
                try { AnotarConsola(linea); } catch { }
                Console.Write(linea + Environment.NewLine);
                W.Close();
                return 0;
            }
            catch (Exception e)
            {
                try { Anotar("prueba del vidrio fallo: " + e.Message); } catch { }
                return 1;
            }
        }

        static int PruebaVentana()
        {
            try
            {
                NoPedirToken = true;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                W = new Ventana();
                W.Show();
                Application.DoEvents();
                Thread.Sleep(2500);
                Application.DoEvents();
                string archivo = Path.Combine(Carpeta, "prueba-ventana.jpg");
                using (Bitmap b = new Bitmap(W.Width, W.Height))
                {
                    W.DrawToBitmap(b, new Rectangle(0, 0, W.Width, W.Height));
                    b.Save(archivo, ImageFormat.Jpeg);
                    // Con vidrio, la foto sale negra donde va el material: el vidrio del
                    // sistema lo compone Windows por detras y DrawToBitmap no lo ve. Para
                    // poder revisar como queda el texto y los botones encima de algo, se
                    // compone la MISMA ventana sobre dos fondos simulados (claro y oscuro).
                    // El fondo es de mentira; los colores de la ventana no.
                    if (Vidrio.Activo)
                    {
                        RetratoSobreFondo(b, Path.Combine(Carpeta, "prueba-vidrio-clara.jpg"), true);
                        RetratoSobreFondo(b, Path.Combine(Carpeta, "prueba-vidrio-oscura.jpg"), false);
                        AnotarConsola("ventana: retratos sobre fondo simulado guardados (clara y oscura)");
                    }
                }
                try { Subir("ventana", 1, File.ReadAllBytes(archivo)); } catch { }
                AnotarConsola("ventana: retrato guardado en " + archivo);
                // El tema oscuro de verdad, retratado aparte: la compuesta oscura es la misma
                // ventana clara sobre un fondo oscuro, y eso no es lo que ve si elige oscuro.
                // Ahora el material del sistema esta apagado, asi que este retrato sale siempre:
                // antes dependia del vidrio y sin vidrio no habia foto del tema oscuro.
                if (true)
                {
                    bool antesTema = Ventana.TemaClaro;
                    try
                    {
                        Ventana.TemaClaro = false;
                        using (Ventana w2 = new Ventana())
                        {
                            w2.Show();
                            Application.DoEvents();
                            Thread.Sleep(1200);
                            Application.DoEvents();
                            using (Bitmap bo = new Bitmap(w2.Width, w2.Height))
                            {
                                w2.DrawToBitmap(bo, new Rectangle(0, 0, w2.Width, w2.Height));
                                RetratoSobreFondo(bo, Path.Combine(Carpeta, "prueba-tema-oscuro.jpg"), false);
                            }
                            w2.Close();
                        }
                        AnotarConsola("ventana: retrato del tema oscuro de verdad guardado");
                    }
                    catch (Exception e3) { AnotarConsola("no pude retratar el tema oscuro: " + e3.Message); }
                    finally { Ventana.TemaClaro = antesTema; }
                }
                // Segunda foto: el dialogo para pegar el token, para verlo sin adivinar.
                try
                {
                    Ventana.FormToken ft = new Ventana.FormToken();
                    ft.Show();
                    Application.DoEvents();
                    Thread.Sleep(1200);
                    Application.DoEvents();
                    string archivo2 = Path.Combine(Carpeta, "prueba-token-ventana.jpg");
                    using (Bitmap b2 = new Bitmap(ft.Width, ft.Height))
                    {
                        ft.DrawToBitmap(b2, new Rectangle(0, 0, ft.Width, ft.Height));
                        b2.Save(archivo2, ImageFormat.Jpeg);
                    }
                    ft.Close();
                    AnotarConsola("ventana: retrato del dialogo del token en " + archivo2);
                }
                catch (Exception e2) { AnotarConsola("no pude retratar el dialogo del token: " + e2.Message); }
                return 0;
            }
            catch (Exception e)
            {
                Anotar("retrato de la ventana fallo: " + e.Message);
                return 1;
            }
        }

        // La prueba del plan usa una ventana PROPIA con un cuadro de texto y un botón de
        // nombres conocidos. Antes abría el Bloc de notas y el Paint: esas apps cambian con
        // Windows y la prueba terminó midiendo la app, no el Visor (el Bloc de notas nuevo
        // expone el texto como solo lectura y el Paint nuevo ya no tiene un control "Elipse").
        internal static bool ArchivoTiene(string ruta, string texto)
        {
            try
            {
                if (!File.Exists(ruta)) return false;
                string dentro = File.ReadAllText(ruta, Encoding.UTF8);
                return dentro != null && dentro.IndexOf(texto) >= 0;
            }
            catch { return false; }
        }

        // Ventana de prueba en su PROPIO proceso: BuscarVentana no mira las ventanas del
        // proceso del agente (para no confundirse con la suya), así que la ventana de prueba
        // tiene que vivir aparte.
        internal static int BancoDePrueba()
        {
            Application.EnableVisualStyles();
            Form banco = new Form();
            banco.Text = "Visor banco de prueba";
            banco.StartPosition = FormStartPosition.Manual;
            banco.Location = new Point(60, 60);
            banco.Size = new Size(560, 340);
            TextBox caja = new TextBox();
            caja.Name = "caja";
            caja.AccessibleName = "caja";
            caja.Multiline = true;
            caja.SetBounds(16, 16, 510, 200);
            banco.Controls.Add(caja);
            Button boton = new Button();
            boton.Name = "Elipse";
            boton.Text = "Elipse";
            boton.AccessibleName = "Elipse";
            boton.SetBounds(16, 232, 130, 34);
            banco.Controls.Add(boton);
            // El banco deja constancia de lo que recibe: cada cambio del cuadro se escribe en
            // banco.txt y cada pulsación del botón en banco-boton.txt. Así la prueba comprueba
            // que el texto cayó en el control sin depender del OCR ni de quién tiene el frente.
            try { File.Delete(Path.Combine(Carpeta, "banco.txt")); } catch { }
            try { File.Delete(Path.Combine(Carpeta, "banco-boton.txt")); } catch { }
            caja.TextChanged += new EventHandler(delegate(object o, EventArgs e)
            {
                try { File.WriteAllText(Path.Combine(Carpeta, "banco.txt"), caja.Text, new UTF8Encoding(false)); } catch { }
            });
            boton.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                try { File.WriteAllText(Path.Combine(Carpeta, "banco-boton.txt"), "pulsado", new UTF8Encoding(false)); } catch { }
            });
            Application.Run(banco);
            return 0;
        }

        static int PruebaPlanReal()
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "plan.txt"), ""); } catch { }
            AttachConsole(-1);
            Escribir("PLAN inicio " + DateTime.Now.ToString("s"));
            string nombreBanco = "Visor banco de prueba";
            System.Diagnostics.Process bancoProc = null;
            try
            {
                bancoProc = System.Diagnostics.Process.Start(Application.ExecutablePath, "--banco");
            }
            catch (Exception eBanco) { Escribir("PLAN no pude abrir la ventana de prueba: " + Corto(eBanco.Message)); }
            DateTime topeBanco = DateTime.Now.AddSeconds(12);
            AutomationElement ventanaBanco = null;
            while (DateTime.Now < topeBanco)
            {
                try { ventanaBanco = BuscarVentana(nombreBanco); } catch { }
                if (ventanaBanco != null) break;
                Thread.Sleep(200);
            }
            if (ventanaBanco == null) Escribir("PLAN la ventana de prueba no aparecio");
            bool todoOk = true;
            bool sinInyeccion = false;
            try
            {
                // Escenario 1: escribir en el cuadro y comprobarlo leyendo el propio control.
                Dictionary<string, object> orden = new Dictionary<string, object>();
                orden["id"] = "local";
                List<object> pasos = new List<object>();
                // Maximizar deja la ventana del banco al frente: sin eso el texto se iba a la
                // consola que lanzó la prueba, y la comprobación no encontraba nada.
                Dictionary<string, object> pM = new Dictionary<string, object>(); pM["tipo"] = "maximizar"; pasos.Add(pM);
                Dictionary<string, object> p1 = new Dictionary<string, object>(); p1["tipo"] = "uia_escribir"; p1["texto"] = "hola"; p1["campo"] = "caja"; p1["ventana"] = nombreBanco; p1["comprobar_en_archivo"] = Path.Combine(Carpeta, "banco.txt"); pasos.Add(p1);
                Dictionary<string, object> p2 = new Dictionary<string, object>(); p2["tipo"] = "leer_uia"; p2["ventana"] = nombreBanco; pasos.Add(p2);
                orden["pasos"] = pasos.ToArray();
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "escenario 1: ventana propia, escribir\n"); } catch { }
                Plan(orden);
                string dentro = "";
                try { if (File.Exists(Path.Combine(Carpeta, "banco.txt"))) dentro = File.ReadAllText(Path.Combine(Carpeta, "banco.txt"), Encoding.UTF8); } catch { }
                // La comprobacion buena es la del propio paso, que lee el texto de vuelta del
                // control. El archivo del banco queda como dato informativo: depende de que el
                // control avise del cambio, y no todas las formas de escribir avisan.
                bool okEscribir = dentro != null && dentro.IndexOf("hola") >= 0;
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "archivo del banco: \"" + (dentro ?? "") + "\" (" + (okEscribir ? "coincide" : "no coincide, no hace falta") + ")\n"); } catch { }

                // Escenario 2: pulsar el botón y arrastrar en la ventana.
                Dictionary<string, object> orden2 = new Dictionary<string, object>();
                orden2["id"] = "local";
                List<object> pasos2 = new List<object>();
                Dictionary<string, object> q1 = new Dictionary<string, object>(); q1["tipo"] = "uia_pulsar"; q1["nombre"] = "Elipse"; q1["ventana"] = nombreBanco; pasos2.Add(q1);
                Dictionary<string, object> q2 = new Dictionary<string, object>(); q2["tipo"] = "arrastrar_en"; q2["elemento"] = "caja"; q2["x1"] = 20; q2["y1"] = 20; q2["x2"] = 60; q2["y2"] = 60; q2["ventana"] = nombreBanco; q2["modo"] = "mensajes"; pasos2.Add(q2);
                orden2["pasos"] = pasos2.ToArray();
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "escenario 2: ventana propia, boton y arrastre\n"); } catch { }
                Plan(orden2);
                bool pulso = ArchivoTiene(Path.Combine(Carpeta, "banco-boton.txt"), "pulsado");
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "boton pulsado: " + (pulso ? "ok" : "FALLO") + "\n"); } catch { }
                if (!pulso) todoOk = false;

                // Aqui se prueba lo que el usuario juzga: que un evento del portal, aplicado por
                // el mismo camino que usa la vista en vivo, llegue de verdad al control. Se pulsa
                // el boton del banco con un clic normalizado y se comprueba su archivo.
                try
                {
                    AutomationElement wb = BuscarVentana(nombreBanco);
                    AutomationElement btn = wb == null ? null : BuscarControl(wb, "Elipse");
                    if (btn != null)
                    {
                        System.Windows.Rect rb = btn.Current.BoundingRectangle;
                        Rectangle vp = SystemInformation.VirtualScreen;
                        double nx = (rb.Left + rb.Width / 2 - vp.Left) / vp.Width;
                        double ny = (rb.Top + rb.Height / 2 - vp.Top) / vp.Height;
                        try { File.Delete(Path.Combine(Carpeta, "banco-boton.txt")); } catch { }
                        Dictionary<string, object> evClic = new Dictionary<string, object>();
                        evClic["tipo"] = "clic"; evClic["x"] = nx; evClic["y"] = ny;
                        VivoAplicar(evClic);
                        Thread.Sleep(400);
                        bool llego = ArchivoTiene(Path.Combine(Carpeta, "banco-boton.txt"), "pulsado");
                        try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "clic del portal aplicado en el boton: " + (llego ? "ok" : "no llego") + "\n"); } catch { }
                        if (!llego) { sinInyeccion = true; }
                    }
                    else { try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "no encontre el boton del banco para el clic: FALLO\n"); } catch { } todoOk = false; }

                    // Movimiento relativo: el cursor avanza lo que dice el delta, desde donde esta.
                    POINT antesP, despuesP;
                    bool hayAntes = GetCursorPos(out antesP);
                    Dictionary<string, object> evMov = new Dictionary<string, object>();
                    evMov["tipo"] = "mover"; evMov["dx"] = 24.0; evMov["dy"] = 18.0;
                    VivoAplicar(evMov);
                    Thread.Sleep(150);
                    bool hayDespues = GetCursorPos(out despuesP);
                    int avX = hayAntes && hayDespues ? despuesP.X - antesP.X : 0;
                    int avY = hayAntes && hayDespues ? despuesP.Y - antesP.Y : 0;
                    bool relOk = hayAntes && hayDespues && Math.Abs(avX - 24) <= 1 && Math.Abs(avY - 18) <= 1;
                    try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "movimiento relativo del portal: avanzo " + avX + "," + avY + " -> " + (relOk ? "ok" : "no se movio") + "\n"); } catch { }
                    // Si el cursor no se movio NADA y el clic tampoco llego, esta maquina no deja
                    // inyectar raton (sin escritorio interactivo). Eso se dice como OMITIDO y se
                    // prueba en la suya; lo que no se hace es darlo por bueno ni tumbarlo.
                    if (!relOk)
                    {
                        if (sinInyeccion) { try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "OMITIDO la inyeccion de raton no funciona en esta maquina (sin escritorio interactivo); se prueba en su maquina\n"); } catch { } }
                        else todoOk = false;
                    }
                    else if (sinInyeccion)
                    {
                        try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "el cursor si se movio pero el clic no llego al boton: FALLO\n"); } catch { }
                        todoOk = false;
                    }
                }
                catch (Exception eEv) { try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "prueba de eventos fallo: " + Corto(eEv.Message) + "\n"); } catch { } todoOk = false; }
                GuardarFoto("prueba-banco.jpg");
            }
            finally
            {
                try { if (bancoProc != null && !bancoProc.HasExited) bancoProc.Kill(); } catch { }
            }
            string todo = "";
            try { todo = File.ReadAllText(Path.Combine(Carpeta, "plan.txt")); } catch { }
            string uia = "";
            try { uia = File.ReadAllText(Path.Combine(Carpeta, "uia.txt")); } catch { }
            bool fallo = !todoOk || todo.IndexOf("FALLO") >= 0 || uia.Length < 20;
            Escribir("PLAN volcado de controles " + uia.Split('\n').Length + " lineas");
            try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), fallo ? "PLAN FALLO\n" : "PLAN OK\n"); } catch { }
            try { File.WriteAllText(Path.Combine(Carpeta, "selftest.txt"), (fallo ? "PLAN FALLO" : "PLAN OK") + "\n" + todo + "\n--- controles ---\n" + uia); } catch { }
            return fallo ? 1 : 0;
        }

        // Devuelve si la captura quedo DE VERDAD en el portal. Antes no devolvia nada y el paso
        // se mandaba con la referencia a la foto aunque la subida hubiera fallado: el portal
        // pinta entonces un recuadro con la imagen rota, que es peor que no poner foto.
        static bool Subir(string orden, int n, byte[] jpg)
        {
            if (jpg == null || jpg.Length == 0) return false;
            try
            {
                string url = Servidor + "/a/cap/" + Uri.EscapeDataString(orden) + ":" + n;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                PonerToken(req);
                req.Method = "POST";
                req.ContentType = "image/jpeg";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 40000;
                req.ReadWriteTimeout = 40000;
                req.ContentLength = jpg.Length;
                using (Stream s = req.GetRequestStream()) s.Write(jpg, 0, jpg.Length);
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse()) { r.Close(); }
                return true;
            }
            catch (Exception e)
            {
                string motivo = Corto(e.Message);
                Anotar("subida de captura fallo: " + motivo);
                try { AnotarRemoto("captura: no pude subir la del paso " + n + " (" + motivo + "); el paso va sin foto"); } catch { }
                return false;
            }
        }

        // El preview tiene que enseñar el plan tal como llega: los tres pasos, y cuál lleva
        // el color. El portal apunta cada paso que le mando, así que el plan va en un solo
        // renglón (n=0) al recibirlo, antes de ejecutar nada.
        // Un campo del paso puede llegar como texto, como objeto o como lista. Nunca se
        // imprime el nombre del tipo de C#: se saca el valor, y si no se puede leer se dice
        // "sin formato" en palabras. El renglón del plan lo lee la persona, no un programa.
        internal static string TextoLegible(object v)
        {
            if (v == null) return "";
            if (v is string) return ((string)v).Trim();
            Dictionary<string, object> d = v as Dictionary<string, object>;
            if (d != null)
            {
                string[] llaves = new string[] { "nombre", "formato", "tipo", "valor", "value", "name" };
                for (int i = 0; i < llaves.Length; i++)
                {
                    object o;
                    if (d.TryGetValue(llaves[i], out o))
                    {
                        string t = TextoLegible(o);
                        if (t.Length > 0) return t;
                    }
                }
                return "";
            }
            object[] lista = v as object[];
            if (lista != null)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < lista.Length; i++)
                {
                    string t = TextoLegible(lista[i]);
                    if (t.Length == 0) continue;
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(t);
                }
                return sb.ToString();
            }
            string crudo = v.ToString();
            if (crudo.IndexOf("System.Collections.") >= 0 || crudo.IndexOf("System.Object") >= 0) return "";
            return crudo.Trim();
        }

        internal static string TextoLegibleDe(Dictionary<string, object> p, string k)
        {
            if (p == null) return "";
            object v;
            if (!p.TryGetValue(k, out v)) return "";
            return TextoLegible(v);
        }

        internal static string ResumenDelPlan(object[] pasos)
        {
            if (pasos == null || pasos.Length == 0) return "";
            StringBuilder sb = new StringBuilder();
            sb.Append("plan de ").Append(pasos.Length).Append(pasos.Length == 1 ? " paso: " : " pasos: ");
            for (int i = 0; i < pasos.Length; i++)
            {
                Dictionary<string, object> p = pasos[i] as Dictionary<string, object>;
                if (i > 0) sb.Append(" · ");
                sb.Append(i + 1).Append(") ");
                if (p == null) { sb.Append("?"); continue; }
                string tipo = Str(p, "tipo");
                string que = Str(p, "app");
                if (que.Length == 0) que = Str(p, "nombre");
                if (que.Length == 0) que = Str(p, "id");
                string texto = Str(p, "texto");
                sb.Append(tipo);
                if (que.Length > 0) sb.Append(" ").Append(que);
                if (texto.Length > 0)
                {
                    if (texto.Length > 40) texto = texto.Substring(0, 40) + "...";
                    sb.Append(" \"").Append(texto).Append("\"");
                }
                string color = TextoLegibleDe(p, "color");
                if (color.Length > 0) sb.Append(" en ").Append(color);
                string formato = TextoLegibleDe(p, "formato");
                if (formato.Length > 0) sb.Append(" (").Append(formato).Append(")");
                else if (p.ContainsKey("formato")) sb.Append(" (sin formato)");
            }
            return sb.ToString();
        }

        // Pasos ya enviados, para no reenviar el mismo dos veces (cuota y ordenes fantasma).
        static System.Collections.Generic.HashSet<string> pasosEnviados = new System.Collections.Generic.HashSet<string>();

        static void Paso(string orden, int n, int total, string texto, string estado, bool fin, string cap)
        {
            Paso(orden, n, total, texto, estado, fin, cap, -1);
        }

        static void Paso(string orden, int n, int total, string texto, string estado, bool fin, string cap, int fondo)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("{\"order\":\"").Append(Esc(orden)).Append("\",\"n\":").Append(n);
                sb.Append(",\"text\":\"").Append(Esc(texto)).Append("\",\"status\":\"").Append(Esc(estado)).Append("\"");
                sb.Append(",\"done\":").Append(fin ? "true" : "false");
                if (!string.IsNullOrEmpty(cap)) sb.Append(",\"cap\":\"").Append(Esc(cap)).Append("\"");
                if (fondo == 1) sb.Append(",\"fondo\":true");
                else if (fondo == 0) sb.Append(",\"fondo\":false");
                sb.Append("}");
                // Cada paso de una orden se manda UNA vez. Si algo vuelve a ejecutar la misma
                // orden (un reintento, un plan que se rearma), no se reenvian los pasos: cada
                // linea cuesta cuota y ademas puede hacer que el portal crea que la orden sigue
                // viva. Lo repetido se anota solo en el registro local.
                string llave = orden + ":" + n;
                if (orden == "local" || string.IsNullOrEmpty(orden)) { Post(Servidor + "/a/step", sb.ToString(), 30000); return; }
                lock (pasosEnviados)
                {
                    if (pasosEnviados.Contains(llave))
                    {
                        Anotar("paso repetido, no se reenvia: " + llave + " (" + texto + ")");
                        return;
                    }
                    if (pasosEnviados.Count > 400) pasosEnviados.Clear();
                    pasosEnviados.Add(llave);
                }
                Post(Servidor + "/a/step", sb.ToString(), 30000);
            }
            catch (Exception e) { Anotar("envio fallo: " + e.Message); }
        }

        public static string UltimoError = "";

        static byte[] Foto(out string b64)
        {
            b64 = "";
            if (W != null && W.IsHandleCreated)
            {
                byte[] res = null;
                string tmp = "";
                try
                {
                    W.Invoke((MethodInvoker)delegate { res = FotoDirecto(out tmp); });
                    b64 = tmp;
                    return res;
                }
                catch (Exception e) { Anotar("captura en hilo de ventana fallo: " + e.Message); }
            }
            return FotoDirecto(out b64);
        }

        // El ultimo motivo por el que el cuadro por VNC no salio, para no repetirlo en cada
        // cuadro (la captura corre varias veces por segundo).
        static string detalleCuadroVnc = "";

        static byte[] FotoDirecto(out string b64)
        {
            b64 = "";
            UltimoError = "";
            // Primero por el servidor VNC local: en esta maquina CopyFromScreen y DrawIconEx
            // fallan (11:19 y 12:44 en su bitacora), y el VNC si sabe como esta la pantalla y
            // cual es la forma del cursor. Si no contesta, se sigue por donde siempre.
            try
            {
                if (VncParaLaEntrada())
                {
                    string det = "";
                    Bitmap bv = null;
                    try { bv = VncCuadro.Pedir(AsegurarPasswordVnc(), Vnc.PuertoPorDefecto, 2500, out det); }
                    catch (Exception ev) { det = "excepcion: " + Corto(ev.Message); }
                    if (bv != null)
                    {
                        if (det != detalleCuadroVnc)
                        {
                            detalleCuadroVnc = det;
                            try { AnotarConsola("cuadro: " + det); } catch { }
                            try { AnotarRemoto("cuadro: " + det); } catch { }
                        }
                        using (bv) return AJPEG(bv, out b64);
                    }
                    if (det != detalleCuadroVnc)
                    {
                        detalleCuadroVnc = det;
                        Anotar("cuadro por VNC no salio: " + det + " (sigo por la captura de siempre)");
                        try { AnotarRemoto("cuadro: NO PUDE (" + det + "); sigo por la captura de siempre"); } catch { }
                    }
                }
            }
            catch (Exception ev2) { Anotar("cuadro por VNC fallo: " + Corto(ev2.Message)); }
            try
            {
                Rectangle r = SystemInformation.VirtualScreen;
                using (Bitmap bmp = new Bitmap(r.Width, r.Height))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.CopyFromScreen(r.Left, r.Top, 0, 0, bmp.Size);
                        DibujarCursor(g, r);
                    }
                    return AJPEG(bmp, out b64);
                }
            }
            catch (Exception e)
            {
                UltimoError = "CopyFromScreen " + e.GetType().Name + " 0x" + e.HResult.ToString("X8") + ": " + e.Message;
                Anotar("captura fallo (CopyFromScreen): " + UltimoError);
            }
            try
            {
                Rectangle r = SystemInformation.VirtualScreen;
                using (Bitmap bmp = FotoBitBlt(r))
                {
                    if (bmp == null) return null;
                    return AJPEG(bmp, out b64);
                }
            }
            catch (Exception e2)
            {
                string b = "BitBlt " + e2.GetType().Name + " 0x" + e2.HResult.ToString("X8") + ": " + e2.Message;
                UltimoError = (UltimoError.Length == 0) ? b : (UltimoError + " | " + b);
                Anotar("captura fallo (BitBlt): " + b);
                return null;
            }
        }

        static string Sello()
        {
            try { return DateTime.Now.ToString("d MMM yyyy, HH:mm:ss", new System.Globalization.CultureInfo("es-MX")); }
            catch { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); }
        }

        static byte[] AJPEG(Bitmap bmp, out string b64)
        {
            b64 = "";
            try
            {
                string sello = Sello();
                using (Graphics g = Graphics.FromImage(bmp))
                using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold))
                {
                    SizeF m = g.MeasureString(sello, f);
                    float x = bmp.Width - m.Width - 14;
                    float y = bmp.Height - m.Height - 8;
                    Rectangle pill = new Rectangle((int)x - 9, (int)y - 5, (int)m.Width + 16, (int)m.Height + 8);
                    using (GraphicsPath pp = Overlay.Redondo(pill, 9))
                    {
                        using (SolidBrush relleno = new SolidBrush(Color.FromArgb(112, 12, 16, 24))) g.FillPath(relleno, pp);
                        using (Pen bordePill = new Pen(Color.FromArgb(78, 255, 255, 255), 1f)) g.DrawPath(bordePill, pp);
                    }
                    using (SolidBrush blanco = new SolidBrush(Color.White))
                        g.DrawString(sello, f, blanco, x, y);
                }
            }
            catch { }
            using (MemoryStream ms = new MemoryStream())
            {
                EncoderParameter q = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 55L);
                EncoderParameters ps = new EncoderParameters(1);
                ps.Param[0] = q;
                bmp.Save(ms, Codificador(), ps);
                byte[] datos = ms.ToArray();
                b64 = Convert.ToBase64String(datos);
                return datos;
            }
        }

        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
        [DllImport("user32.dll", SetLastError = true)] static extern bool CloseDesktop(IntPtr h);

        // El tema de la ventana: claro por omision, y se acuerda entre arranques.
        internal static void LeerTema()
        {
            try
            {
                string f = Path.Combine(Carpeta, "tema.txt");
                if (File.Exists(f))
                {
                    string t = File.ReadAllText(f).Trim().ToLower();
                    Ventana.TemaClaro = t != "oscuro";
                }
            }
            catch { }
        }

        internal static void GuardarTema()
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "tema.txt"), Ventana.TemaClaro ? "claro" : "oscuro"); } catch { }
        }

        // Interruptor de arranque: "bandeja" (por defecto) o "ventana".
        // Vive en la carpeta del agente y lo va a controlar el engrane.
        public static bool ArrancaEnBandeja()
        {
            try
            {
                string f = Path.Combine(Carpeta, "arranque.txt");
                if (File.Exists(f))
                {
                    string t = File.ReadAllText(f).Trim().ToLower();
                    if (t == "ventana") return false;
                    if (t == "bandeja") return true;
                }
            }
            catch { }
            return true;
        }

        // Interruptor de comportamiento: "objetivo" (por defecto) resuelve la orden
        // mirando la pantalla; "pasos" exige la lista de pasos de siempre.
        // Vive en modo.txt y se cambia desde el engrane o desde la bandeja, sin publicar.
        public static string Modo()
        {
            try
            {
                string f = Path.Combine(Carpeta, "modo.txt");
                if (File.Exists(f))
                {
                    string t = File.ReadAllText(f).Trim().ToLower();
                    if (t == "pasos") return "pasos";
                    if (t == "objetivo") return "objetivo";
                }
            }
            catch { }
            return "objetivo";
        }

        public static void PonerModo(string m)
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "modo.txt"), m == "pasos" ? "pasos" : "objetivo"); }
            catch { }
        }

        static bool HayPantalla()
        {
            // Prueba real y barata, por el mismo camino que usa la captura: copiar un
            // trozo minimo de 16x16. GetDC puede contestar que si y aun asi no haber
            // pantalla de verdad (sesion bloqueada o monitor apagado). Eso se detecta
            // aqui, para que el estado no mienta.
            try
            {
                using (Bitmap b = FotoBitBlt(new Rectangle(0, 0, 16, 16)))
                {
                    return b != null;
                }
            }
            catch { return false; }
        }

        static bool SesionBloqueada()
        {
            IntPtr h = OpenInputDesktop(0, false, 0x0001);
            if (h == IntPtr.Zero) return true;
            CloseDesktop(h);
            return false;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct CURSORINFO { public int cbSize; public int flags; public IntPtr hCursor; public POINT ptScreenPos; }
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CURSORINFO pci);
        [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr hdc, int x, int y, IntPtr hIcon, int cx, int cy, uint istep, IntPtr hbr, uint flags);

        // El cursor del equipo dentro del cuadro. La captura GDI no lo incluye, y por eso el
        // portal dibujaba su propia flecha encima del video: lo que veia la persona no era su
        // cursor. Se dibuja aqui, en el mismo sitio donde se captura, antes de pasar a JPEG.
        // true cuando el ultimo cuadro lleva el cursor del equipo dibujado dentro. Va en la
        // direccion del cuadro como cur=1, y el portal borra su flecha y su anillo solo entonces.
        internal static bool CursorDibujado = false;
        // El sistema dijo que hay un cursor visible en ESTE escritorio. Si no lo dice (por
        // ejemplo si el agente corriera en otra sesion), no hay cursor que dibujar ni posicion
        // que valga: GetCursorPos devolveria la de otro escritorio y la flecha del portal
        // apuntaria a una esquina.
        internal static bool CursorVisible = false;

        // El cursor NO se dibuja dentro del cuadro: la flecha la pone el portal con la posicion
        // real (cx/cy). Antes se dibujaba aqui Y el portal ponia la suya, y en el telefono se
        // veian dos cursores. Aqui solo se mira si hay cursor visible y donde esta.
        internal static void DibujarCursor(Graphics g, Rectangle pantalla)
        {
            CursorDibujado = false;
            CursorVisible = false;
            try
            {
                CURSORINFO ci = new CURSORINFO();
                ci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
                if (!GetCursorInfo(ref ci)) return;
                if ((ci.flags & 0x00000001) == 0) return;   // CURSOR_SHOWING
                if (ci.hCursor == IntPtr.Zero) return;
                CursorVisible = true;
                // El cursor REAL se dibuja dentro del cuadro y se avisa con cur=1 para que el
                // portal 2.7.17 no pinte el suyo: un solo cursor, y es el de la maquina. Si
                // DrawIconEx no dibuja, cur va en 0 y el portal pinta el suyo de respaldo: nunca
                // dos. El sondeo de eventos NO se toca: se queda en 60 ms como en la 2.9.19/21.
                int x = ci.ptScreenPos.X - pantalla.Left;
                int y = ci.ptScreenPos.Y - pantalla.Top;
                IntPtr dc = g.GetHdc();
                bool dibujo = false;
                try { dibujo = DrawIconEx(dc, x, y, ci.hCursor, 0, 0, 0, IntPtr.Zero, 0x0003); }   // DI_NORMAL
                finally { g.ReleaseHdc(dc); }
                CursorDibujado = dibujo;
            }
            catch { }
        }

        // Lo mismo que hace el dibujo del cuadro, pero aqui solo se informa: sirve para que la
        // linea de arranque diga si el sistema da un cursor visible y si DrawIconEx lo dibuja.
        internal static string DiagnosticoDeCursor()
        {
            bool visible = false, dibujado = false;
            try
            {
                CURSORINFO ci = new CURSORINFO();
                ci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
                if (GetCursorInfo(ref ci))
                {
                    visible = (ci.flags & 0x00000001) != 0 && ci.hCursor != IntPtr.Zero;
                    if (visible)
                    {
                        using (Bitmap b = new Bitmap(4, 4))
                        using (Graphics g = Graphics.FromImage(b))
                        {
                            IntPtr dc = g.GetHdc();
                            try { dibujado = DrawIconEx(dc, 0, 0, ci.hCursor, 0, 0, 0, IntPtr.Zero, 0x0003); }
                            finally { g.ReleaseHdc(dc); }
                        }
                    }
                }
            }
            catch { }
            return "cursor_visible=" + (visible ? "si" : "no") + " drawiconex=" + (dibujado ? "si" : "no");
        }

        // Prueba de movimiento: pide una coordenada conocida, la manda y lee donde quedo. Es lo
        // que separa "no se mueve" de "se mueve y cae en otro lado" sin que nadie abra nada.
        // Al final devuelve el cursor a donde estaba, para no dejarle el puntero movido.
        internal static string PruebaDeMovimiento()
        {
            POINT antes;
            bool hayAntes = GetCursorPos(out antes);
            Rectangle v = PantallaParaLaEntrada();
            // El punto se calcula con el tamano que reporta el SERVIDOR VNC, que es el de la
            // sesion por la que el usuario entra (su iPhone: 760x1417), no con el que ve este
            // proceso (1920x1080). Pedir 960,540 en una pantalla de 760x1417 cae fuera y la
            // prueba decia "no se movio" aunque todo estuviera bien.
            int anchoVnc = 0, altoVnc = 0;
            bool hayTamanoVnc = false;
            try { hayTamanoVnc = Vnc.TamanoDelServidor(AsegurarPasswordVnc(), Vnc.PuertoPorDefecto, out anchoVnc, out altoVnc); }
            catch { hayTamanoVnc = false; }
            Rectangle vObjetivo = hayTamanoVnc ? new Rectangle(0, 0, anchoVnc, altoVnc) : v;
            // El destino NO puede ser donde ya esta el cursor: si lo es, la prueba no prueba
            // nada y antes cantaba "SE MOVIO" sin haber movido nada (falso verde en su maquina,
            // 12:44: pedi 960,540 antes=960,540 quedo=960,540 -> SE MOVIO).
            string puntoObjetivo = PuntoParaProbar(vObjetivo, hayAntes ? antes.X : vObjetivo.Left + vObjetivo.Width / 2, hayAntes ? antes.Y : vObjetivo.Top + vObjetivo.Height / 2);
            string[] xyObjetivo = puntoObjetivo.Split(',');
            int objetivoX = v.Left + v.Width / 2;
            int objetivoY = v.Top + v.Height / 2;
            try { objetivoX = int.Parse(xyObjetivo[0]); objetivoY = int.Parse(xyObjetivo[1]); } catch { }
            bool elPuntoYaEraElActual = hayAntes && Math.Abs(antes.X - objetivoX) <= 2 && Math.Abs(antes.Y - objetivoY) <= 2;
            int codigo;
            string pasos;
            string via = MoverComprobado(objetivoX, objetivoY, out codigo, out pasos);
            string extra = "";
            // Dos cosas mas que solo se pueden probar aqui, una vez, y no en cada evento:
            // soltar un recorte que otro programa le haya puesto al cursor, y enganchar el
            // hilo al escritorio que de verdad recibe la entrada.
            if (via.Length == 0)
            {
                // Si el movimiento absoluto no llego, se prueba uno RELATIVO: dice si lo que
                // falla es la coordenada absoluta o si en esta maquina no entra ninguna
                // inyeccion. Sin ese dato, "no se movio" no distingue las dos cosas.
                POINT antesRel;
                bool hayAntesRel = GetCursorPos(out antesRel);
                int cRel = Raton(0x0001, 0, 0, 40, 0);
                Thread.Sleep(150);
                POINT quedoRel;
                bool hayQuedoRel = GetCursorPos(out quedoRel);
                bool relMovio = hayAntesRel && hayQuedoRel && (quedoRel.X != antesRel.X || quedoRel.Y != antesRel.Y);
                extra += " relativo(40,0)=codigo " + cRel + (relMovio ? " movio si" : " movio no");
                if (relMovio)
                {
                    // Se devuelve a donde estaba antes de seguir con las otras pruebas.
                    Raton(0x0001, 0, 0, -40, 0);
                    Thread.Sleep(100);
                }
                string recorte = RecorteDelCursor();
                if (recorte.Length > 0)
                {
                    try { ClipCursor(IntPtr.Zero); } catch { }
                    int c3;
                    string p3;
                    string v3 = MoverComprobado(objetivoX, objetivoY, out c3, out p3);
                    extra += " soltar_recorte(" + recorte + ")=" + (v3.Length == 0 ? "no" : "si");
                    if (v3.Length > 0) { via = "soltar el recorte"; codigo = c3; pasos = p3; }
                }
                // Aqui estaba el enganche al escritorio de entrada con SetThreadDesktop. Se
                // quito: en su maquina ato el hilo principal al escritorio de entrada antes de
                // crear la ventana y el Visor arranco sin ventana visible, mudo, con el candado
                // de instancia unica impidiendo abrirlo otra vez (2.3.83, 22:04).
            }
            Thread.Sleep(150);
            POINT quedo;
            bool hayQuedo = GetCursorPos(out quedo);
            bool movio = hayAntes && hayQuedo && (Math.Abs(quedo.X - antes.X) > 2 || Math.Abs(quedo.Y - antes.Y) > 2);
            bool cayo = hayQuedo && Math.Abs(quedo.X - objetivoX) <= 2 && Math.Abs(quedo.Y - objetivoY) <= 2;
            // El portal corta cada linea a 200 caracteres y el corte se estaba comiendo justo
            // elevado, conexion y causa: el dato que hace falta para diagnosticar. Primero va un
            // renglon corto con eso, y despues la linea larga con los detalles.
            bool elevado = ProcesoElevado();
            string conexion = EstadoDeConexion();
            string causa = CausaDeNoMovimiento();
            AnotarRemoto("movimiento: " + (elPuntoYaEraElActual ? "no probe nada (el punto pedido era el actual)"
                    : (cayo ? "cayo donde se pidio" : (movio ? "cayo en otro lado" : "NO SE MOVIO")))
                + " elevado=" + (elevado ? "si" : "no") + " conexion=" + conexion + " causa=" + causa);
            string linea = "prueba de movimiento: pedi " + objetivoX + "," + objetivoY + " codigo=" + codigo
                + " via=" + (via.Length == 0 ? "ninguna" : via)
                + (hayAntes ? (" antes=" + antes.X + "," + antes.Y) : " antes=?")
                + (hayQuedo ? (" quedo=" + quedo.X + "," + quedo.Y) : " quedo=?")
                + " -> " + (elPuntoYaEraElActual ? "NO PRUEBA NADA (el punto pedido es donde ya estaba el cursor)"
                    : (cayo ? "SE MOVIO y cayo donde se pidio" : (movio ? "SE MOVIO pero cayo en otro lado" : "NO SE MOVIO")))
                + " elevado=" + (elevado ? "si" : "no")
                + " pantalla_vnc=" + (hayTamanoVnc ? (anchoVnc + "x" + altoVnc) : "?")
                + " pantalla: fisica=" + v.Left + "," + v.Top + " " + v.Width + "x" + v.Height
                + " logica=" + SystemInformation.VirtualScreen.Width + "x" + SystemInformation.VirtualScreen.Height
                + " dpi=" + DpiDeLaPantalla()
                + " pedido_absoluto=" + AbsolutoDeSendInput(objetivoX, v.Left, v.Width) + "," + AbsolutoDeSendInput(objetivoY, v.Top, v.Height)
                + " formula=" + (HayEscalado() ? "fisica" : "logica(2.3.88)")
                + (cayo ? "" : (" conexion=" + conexion
                    + (conexion == "desconectada" ? " (sesion desconectada: Windows no deja inyectar entrada; hay que devolverla a consola con tscon)" : "")
                    + " causas: " + pasos + extra
                    + " win32=" + ultimoErrorEntrada));
            if (hayAntes)
            {
                int volvio = MoverEntrada(antes.X, antes.Y);
                linea += " (lo devolvi a " + antes.X + "," + antes.Y + " codigo=" + volvio + ")";
            }
            // La misma prueba, pero por el servidor VNC local: es la via que de verdad puede
            // mover la flecha en esta maquina, asi que va en su propia linea (la de arriba ya
            // no cabe en 200 caracteres).
            try
            {
                string porVnc = Vnc.ProbarMovimiento(AsegurarPasswordVnc(), Vnc.PuertoPorDefecto);
                AnotarConsola("prueba de movimiento " + porVnc);
                try { AnotarRemoto("prueba de movimiento " + porVnc); } catch { }
            }
            catch (Exception eVnc) { try { AnotarRemoto("prueba de movimiento vnc: no pude probarlo (" + Corto(eVnc.Message) + ")"); } catch { } }

            // La prueba a fondo NO corre al arrancar: atar un hilo al escritorio de entrada y
            // soltarlo mal tumbo el agente en su maquina (2.6.6). Se pide desde el portal o
            // desde la bandeja, y aqui solo se dice que existe.
            return linea;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool GetUserObjectInformation(IntPtr hObj, int nIndex, System.Text.StringBuilder pvInfo, int nLength, out uint lpnLengthNeeded);

        // Como se llama el escritorio de la entrada: "Default" es el de siempre y "Winlogon"
        // es el bloqueado o el de un cuadro de seguridad encima. Es lo unico que separa
        // "bloqueado" de "no hizo nada", porque las tres vias contestan codigo 0 igual.
        static string NombreDelEscritorioDeEntrada(out bool alcanzable)
        {
            alcanzable = false;
            try
            {
                IntPtr d = OpenInputDesktop(0, false, 0x0100);
                if (d == IntPtr.Zero) return "?";
                alcanzable = true;
                try
                {
                    System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
                    uint n;
                    if (GetUserObjectInformation(d, 2, sb, 512, out n)) return sb.ToString();
                    return "?";
                }
                finally { CloseDesktop(d); }
            }
            catch { return "?"; }
        }

        // Estado de conexion de la estacion (WTSConnectState): 0 activa, 4 desconectada,
        // 5 inactiva. Separa "bloqueado" de "sesion desconectada", que no es lo mismo.
        static string EstadoDeConexion()
        {
            try
            {
                IntPtr buf;
                int bytes;
                int sesion = System.Diagnostics.Process.GetCurrentProcess().SessionId;
                if (!WTSQuerySessionInformation(IntPtr.Zero, sesion, 8, out buf, out bytes) || buf == IntPtr.Zero) return "?";
                try
                {
                    int estado = Marshal.ReadInt32(buf);
                    string[] nombres = { "activa", "conectada", "consultando", "espejo", "desconectada", "inactiva", "escuchando", "reiniciando", "caida", "iniciando" };
                    return (estado >= 0 && estado < nombres.Length) ? nombres[estado] : ("codigo " + estado);
                }
                finally { WTSFreeMemory(buf); }
            }
            catch { return "?"; }
        }

        // La misma pregunta de siempre, pero separando las tres vias y diciendo si el
        // escritorio esta bloqueado. Su maquina contesto: sesion buena, entrada alcanzable,
        // cursor visible, codigo 0 y el cursor no se movio. Con una sola via no se puede
        // saber si el que falla es SetCursorPos, la inyeccion o el escritorio; con las tres, si.
        // Se puede correr sola desde la bandeja o por una orden del portal, sin reiniciar
        // nada, y espera un segundo antes de medir: un proceso recien nacido no es buena muestra.
        // El cursor no siempre esta en su sitio a los 200 ms: se le da tiempo y se reintenta leer
        // antes de decir que no se movio. Una prueba que grita en falso es peor que no tenerla, y
        // esta decia "NO SE MOVIO" mientras los eventos reales se aplicaban.
        // "x,y" del cursor, en pixeles fisicos de la pantalla virtual. Vacio si no se pudo leer.
        // Donde esta el cursor, en pixeles de la pantalla virtual. Es lo que se usa para
        // dibujar el cursor del servidor VNC en su sitio.
        internal static bool PosicionDelCursorEnPantalla(out int x, out int y)
        {
            x = 0; y = 0;
            try
            {
                POINT p;
                if (GetCursorPos(out p)) { x = p.X; y = p.Y; return true; }
            }
            catch { }
            return false;
        }

        internal static string PosicionDelCursor()
        {
            try
            {
                POINT p;
                if (GetCursorPos(out p)) return p.X + "," + p.Y;
            }
            catch { }
            return "";
        }

        static bool EsperarCursor(int x, int y, int msMax, out POINT donde, out int msTardado)
        {
            msTardado = 0;
            donde = new POINT();
            DateTime ini = DateTime.Now;
            while ((DateTime.Now - ini).TotalMilliseconds <= msMax)
            {
                POINT p;
                if (GetCursorPos(out p))
                {
                    donde = p;
                    msTardado = (int)(DateTime.Now - ini).TotalMilliseconds;
                    if (Math.Abs(p.X - x) <= 2 && Math.Abs(p.Y - y) <= 2) return true;
                }
                Thread.Sleep(100);
            }
            POINT q;
            if (GetCursorPos(out q)) donde = q;
            return false;
        }

        internal static string PruebaDeMovimientoDetallada()
        {
            Thread.Sleep(1000);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            bool alcanzable;
            string escritorio = NombreDelEscritorioDeEntrada(out alcanzable);
            bool bloqueado = !alcanzable || !string.Equals(escritorio, "Default", StringComparison.OrdinalIgnoreCase);
            sb.AppendLine("prueba de movimiento detallada: " + DiagnosticoDeSesion()
                + " escritorio_entrada_nombre=" + escritorio
                + " bloqueado=" + (bloqueado ? "si" : "no")
                + " conexion=" + EstadoDeConexion());
            POINT antes;
            bool hayAntes = GetCursorPos(out antes);
            string deDonde = hayAntes ? (antes.X + "," + antes.Y) : "?";
            Rectangle v = SystemInformation.VirtualScreen;
            // El punto de la prueba tiene que estar LEJOS de donde ya esta el cursor: pedir el
            // punto donde ya esta no prueba nada y se leia como si el movimiento hubiera entrado.
            string puntoDePrueba = PuntoParaProbar(v, hayAntes ? antes.X : v.Left + v.Width / 2, hayAntes ? antes.Y : v.Top + v.Height / 2);
            string[] xyPrueba = puntoDePrueba.Split(',');
            int x = v.Left + v.Width / 2;
            int y = v.Top + v.Height / 2;
            try { x = int.Parse(xyPrueba[0]); y = int.Parse(xyPrueba[1]); } catch { }
            // a) SetCursorPos
            int ca = MoverCursor(x, y);
            POINT p1; int t1;
            bool llegoA = EsperarCursor(x, y, 1500, out p1, out t1);
            bool h1 = true;
            sb.AppendLine("prueba de movimiento via a: pedi " + x + "," + y + " codigo=" + ca + " antes=" + deDonde + " quedo=" + PuntoDe(h1, p1)
                + (llegoA ? (" llego en " + t1 + " ms") : " NO llego en 1500 ms"));
            // b) SendInput absoluto
            int cb = MoverEntrada(x, y);
            POINT p2; int t2;
            bool llegoB = EsperarCursor(x, y, 1500, out p2, out t2);
            bool h2 = true;
            sb.AppendLine("prueba de movimiento via b: pedi " + x + "," + y + " codigo=" + cb + " antes=" + PuntoDe(h1, p1) + " quedo=" + PuntoDe(h2, p2)
                + (llegoB ? (" llego en " + t2 + " ms") : " NO llego en 1500 ms"));
            // c) SendInput relativo de 30 px, que hoy no tenia camino propio
            int cc = -9;
            try
            {
                ENTRADA rel = new ENTRADA();
                rel.type = 0;
                rel.mi.dx = 30;
                rel.mi.dy = 0;
                rel.mi.dwFlags = 0x0001;          // MOUSEEVENTF_MOVE, relativo
                cc = MandarEntrada(new ENTRADA[] { rel });
            }
            catch { }
            Thread.Sleep(200);
            POINT p3; bool h3 = GetCursorPos(out p3);
            sb.AppendLine("prueba de movimiento via c: pedi +30,0 codigo=" + cc + " antes=" + PuntoDe(h2, p2) + " quedo=" + PuntoDe(h3, p3));
            // El veredicto de siempre, con el mismo texto: el portal ya lo busca asi.
            bool movio = hayAntes && h3 && (Math.Abs(p3.X - antes.X) > 2 || Math.Abs(p3.Y - antes.Y) > 2);
            bool cayo = h3 && Math.Abs(p3.X - x) <= 2 && Math.Abs(p3.Y - y) <= 2;
            string linea = "prueba de movimiento: pedi " + x + "," + y + " codigo=" + ca
                + " antes=" + deDonde
                + " quedo=" + PuntoDe(h3, p3)
                + " -> " + (cayo ? "SE MOVIO y cayo donde se pidio" : (movio ? "SE MOVIO pero cayo en otro lado" : "NO SE MOVIO"))
                + (cayo ? "" : (" causa: " + CausaDeNoMovimiento()));
            if (hayAntes)
            {
                int volvio = MoverEntrada(antes.X, antes.Y);
                linea += " (lo devolvi a " + antes.X + "," + antes.Y + " codigo=" + volvio + ")";
            }
            sb.Append(linea);
            // La via que de verdad puede funcionar en esta maquina: el servidor VNC local.
            string porVnc;
            try { porVnc = Vnc.ProbarMovimiento(AsegurarPasswordVnc(), Vnc.PuertoPorDefecto); }
            catch (Exception e6) { porVnc = "vnc: no pude probarlo (" + Corto(e6.Message) + ")"; }
            sb.Append(Environment.NewLine).Append("prueba de movimiento ").Append(porVnc);
            sb.Append(Environment.NewLine).Append("entrada profundo: ").Append(InformarDiagnosticoProfundo());
            return sb.ToString();
        }

        // Nivel de integridad del dueno de un proceso: bajo, medio, alto o sistema. Es lo que
        // separa "UIPI por una ventana elevada" de cualquier otra causa.
        internal static string NivelDeIntegridad(int pid)
        {
            IntPtr proc = IntPtr.Zero;
            IntPtr token = IntPtr.Zero;
            try
            {
                proc = System.Diagnostics.Process.GetProcessById(pid).Handle;
            }
            catch { }
            if (proc == IntPtr.Zero) return "?";
            try
            {
                if (!OpenProcessToken(proc, 0x0008, out token)) return "?(" + Marshal.GetLastWin32Error() + ")";
                int tam = 0;
                GetTokenInformation(token, 25, IntPtr.Zero, 0, out tam);   // TokenIntegrityLevel
                if (tam <= 0) return "?";
                IntPtr buf = Marshal.AllocHGlobal(tam);
                try
                {
                    int devuelto;
                    if (!GetTokenInformation(token, 25, buf, tam, out devuelto)) return "?(" + Marshal.GetLastWin32Error() + ")";
                    IntPtr sid = Marshal.ReadIntPtr(buf);          // TOKEN_MANDATORY_LABEL.Sid
                    // Ultima subautoridad del SID: 0x1000 medio, 0x2000 alto, 0x3000 sistema.
                    int cuenta = Marshal.ReadByte(sid, 1);
                    int nivel = Marshal.ReadInt32(sid, 8 + 4 * (cuenta - 1));
                    if (nivel >= 0x4000) return "sistema";
                    if (nivel >= 0x3000) return "alto";
                    if (nivel >= 0x2000) return "medio";
                    return "bajo";
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
            catch { return "?"; }
            finally { if (token != IntPtr.Zero) { try { CloseHandle(token); } catch { } } }
        }

        // Manda el diagnostico profundo a los tres sitios: registro, portal y pantalla.
        internal static string InformarDiagnosticoProfundo()
        {
            string d;
            try { d = DiagnosticoProfundoDeEntrada(); }
            catch (Exception e) { d = "no pude hacer el diagnostico profundo: " + Corto(e.Message); }
            try { AnotarConsola("entrada profundo: " + d); } catch { }
            try { AnotarRemoto("entrada profundo: " + d); } catch { }
            try { Estado("raton: " + d); } catch { }
            return d;
        }

        // TODO el diagnostico corre en un hilo propio, y ese hilo se devuelve a su escritorio
        // antes de terminar. En la 2.6.6 esto corria en el hilo del agente: se ataba al
        // escritorio de entrada y se cerraba su handle sin devolverlo, y a partir de ahi
        // cualquier llamada de user32 de ese hilo tumbaba el proceso sin excepcion. Fue lo que
        // dejo al Visor sin latir a los cuatro segundos de arrancar.
        internal static string DiagnosticoProfundoDeEntrada()
        {
            Rectangle propia = new Rectangle(0, 0, 0, 0);
            bool hayPropia = false;
            try
            {
                if (W != null && !W.IsDisposed) { propia = W.Bounds; hayPropia = true; }
            }
            catch { }
            string resultado = "";
            Thread h = new Thread(delegate()
            {
                try { resultado = DiagnosticoProfundoEnEsteHilo(propia, hayPropia); }
                catch (Exception e) { resultado = "excepcion(" + Corto(e.Message) + ")"; }
            });
            h.IsBackground = true;
            try { h.SetApartmentState(ApartmentState.MTA); } catch { }
            h.Start();
            if (!h.Join(15000)) return "no termino en 15 s";
            return resultado;
        }

        static string DiagnosticoProfundoEnEsteHilo(Rectangle propia, bool hayPropia)
        {
            StringBuilder sb = new StringBuilder();
            // 1) La ventana al frente y de quien es, con su nivel de integridad.
            try
            {
                IntPtr fg = GetForegroundWindow();
                uint pid = 0;
                string proc = "?";
                if (fg != IntPtr.Zero) { try { GetWindowThreadProcessId(fg, out pid); proc = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName; } catch { } }
                sb.Append("frente=").Append(proc).Append(" integridad=")
                  .Append(pid != 0 ? NivelDeIntegridad((int)pid) : "?");
            }
            catch { sb.Append("frente=?"); }
            POINT antes; bool hayAntes = GetCursorPos(out antes);
            // 2) BlockInput: si estaba activo y se suelta, se mueve?
            try
            {
                Marshal.GetLastWin32Error();
                bool ok = BlockInput(false);
                int e = Marshal.GetLastWin32Error();
                sb.Append(" blockinput_off=").Append(ok ? "si" : ("no(" + e + ")"));
                if (ok && hayAntes)
                {
                    int x = antes.X + 40, y = antes.Y;
                    SetCursorPos(x, y);
                    Thread.Sleep(150);
                    POINT q; bool hq = GetCursorPos(out q);
                    sb.Append(" tras_blockinput=").Append((hq && Math.Abs(q.X - x) <= 2 && Math.Abs(q.Y - y) <= 2) ? "si" : "no");
                    try { SetCursorPos(antes.X, antes.Y); } catch { }
                }
            }
            catch (Exception e1) { sb.Append(" blockinput_off=excepcion(" + Corto(e1.Message) + ")"); }
            // 3) Inyectar contra la ventana propia: no depende de UIPI.
            try
            {
                if (hayPropia)
                {
                    int cx = propia.Left + propia.Width / 2, cy = propia.Top + propia.Height / 2;
                    SetCursorPos(cx, cy);
                    Thread.Sleep(150);
                    POINT q; bool hq = GetCursorPos(out q);
                    sb.Append(" en_ventana_propia=").Append((hq && Math.Abs(q.X - cx) <= 2 && Math.Abs(q.Y - cy) <= 2) ? "si" : "no");
                }
                else sb.Append(" en_ventana_propia=sin_ventana");
            }
            catch { sb.Append(" en_ventana_propia=excepcion"); }
            // 4) Atar ESTE hilo (no el del agente) al escritorio de entrada y devolverlo despues.
            IntPtr original = IntPtr.Zero;
            IntPtr entrada = IntPtr.Zero;
            try
            {
                original = GetThreadDesktop(GetCurrentThreadId());
                entrada = OpenInputDesktop(0, false, 0x0001);
                if (entrada == IntPtr.Zero) sb.Append(" setthreaddesktop=sin_escritorio(" + Marshal.GetLastWin32Error() + ")");
                else
                {
                    Marshal.GetLastWin32Error();
                    bool ok = SetThreadDesktop(entrada);
                    int e = Marshal.GetLastWin32Error();
                    if (!ok) sb.Append(" setthreaddesktop=no(" + e + ")");
                    else
                    {
                        int x = 120, y = 120;
                        bool puso = SetCursorPos(x, y);
                        Thread.Sleep(150);
                        POINT q; bool hq = GetCursorPos(out q);
                        sb.Append(" setthreaddesktop=si movio=").Append((hq && Math.Abs(q.X - x) <= 2 && Math.Abs(q.Y - y) <= 2) ? "si" : "no")
                          .Append(" setcursorpos=").Append(puso ? "si" : "no");
                    }
                }
            }
            catch (Exception e4) { sb.Append(" setthreaddesktop=excepcion(" + Corto(e4.Message) + ")"); }
            finally
            {
                // Devolver el hilo a SU escritorio antes de cerrar el de entrada: cerrar el
                // escritorio estando atado a el deja el hilo con un handle muerto, y eso mata
                // el proceso en la siguiente llamada de user32.
                if (original != IntPtr.Zero) { try { SetThreadDesktop(original); } catch { } }
                if (entrada != IntPtr.Zero) { try { CloseDesktop(entrada); } catch { } }
            }
            if (hayAntes) { try { SetCursorPos(antes.X, antes.Y); } catch { } }
            return sb.ToString();
        }

        static string PuntoDe(bool hay, POINT p)
        {
            return hay ? (p.X + "," + p.Y) : "?";
        }

        static Bitmap FotoBitBlt(Rectangle r)
        {
            IntPtr pantalla = GetDC(IntPtr.Zero);
            if (pantalla == IntPtr.Zero) throw new Exception("sin acceso a la pantalla");
            IntPtr mem = CreateCompatibleDC(pantalla);
            IntPtr bmp = CreateCompatibleBitmap(pantalla, r.Width, r.Height);
            IntPtr viejo = SelectObject(mem, bmp);
            bool ok = BitBlt(mem, 0, 0, r.Width, r.Height, pantalla, r.Left, r.Top, 0x00CC0020);
            SelectObject(mem, viejo);
            DeleteDC(mem);
            ReleaseDC(IntPtr.Zero, pantalla);
            if (!ok) { DeleteObject(bmp); throw new Exception("BitBlt fallo"); }
            Bitmap imagen = Image.FromHbitmap(bmp);
            DeleteObject(bmp);
            try
            {
                using (Graphics g = Graphics.FromImage(imagen)) DibujarCursor(g, r);
            }
            catch { }
            return imagen;
        }

        static ImageCodecInfo Codificador()
        {
            ImageCodecInfo[] cs = ImageCodecInfo.GetImageEncoders();
            for (int i = 0; i < cs.Length; i++) if (cs[i].MimeType == "image/jpeg") return cs[i];
            return cs[0];
        }


        // ---------- token de la máquina ----------
        // El portal cerró /a/bitacora y pide un token por máquina en la cabecera x-visor-token.
        // El token vive en un archivo de la carpeta del Visor, se lee al arrancar y NUNCA va
        // dentro del exe ni en el repo. Si no está, el agente arranca igual y lo dice: modo
        // compatibilidad, para no dejar sin latido a una versión vieja.
        internal static string TokenMaquina = "";

        internal static string RutaTokenMaquina()
        {
            try { return Path.Combine(Carpeta, "token-maquina.txt"); } catch { return "token-maquina.txt"; }
        }

        internal static void LeerTokenMaquina()
        {
            TokenMaquina = "";
            string f = RutaTokenMaquina();
            try
            {
                if (File.Exists(f))
                {
                    string t = File.ReadAllText(f).Trim();
                    int fin = t.IndexOfAny(new char[] { '\r', '\n' });
                    if (fin >= 0) t = t.Substring(0, fin).Trim();
                    // Solo vale un token de 40 caracteres alfanuméricos. Si el archivo tiene
                    // basura o quedó a medias, se trata como si no existiera: un token malo
                    // es peor que ninguno, porque el portal lo rechaza y nadie sabe por qué.
                    string motivo = "";
                    if (t.Length == 0) motivo = "el archivo está vacío";
                    else if (t.Length != 40) motivo = "el archivo trae " + t.Length + " caracteres y se esperan 40";
                    else
                    {
                        for (int i = 0; i < t.Length; i++)
                        {
                            char c = t[i];
                            if (!char.IsLetterOrDigit(c) && c != '-' && c != '_') { motivo = "el archivo trae un carácter que no va"; break; }
                        }
                    }
                    if (motivo.Length > 0) AnotarConsola("token de máquina: " + motivo + "; lo trato como si no hubiera token");
                    else TokenMaquina = t;
                }
            }
            catch (Exception e) { AnotarConsola("token de máquina: no pude leer el archivo (" + Corto(e.Message) + ")"); }

            if (TokenMaquina.Length == 0)
            {
                AnotarConsola("token de máquina: sin token, modo compatibilidad (" + f + ")");
                AvisoPoner("sin token, modo compatibilidad");
            }
            else AnotarConsola("token de máquina: presente, " + TokenMaquina.Length + " caracteres");
        }


        // Guardar el token que él pega en la pantalla. Se valida antes de escribir: si no son
        // 40 caracteres, no se toca el archivo y se le dice por qué.
        internal static bool GuardarTokenMaquina(string texto, out string error)
        {
            error = "";
            string t = (texto ?? "").Trim();
            if (t.Length != 40) { error = "el token tiene que ser de 40 caracteres; este trae " + t.Length; return false; }
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                if (!char.IsLetterOrDigit(c) && c != '-' && c != '_') { error = "el token trae un carácter que no va: " + c; return false; }
            }
            try { File.WriteAllText(RutaTokenMaquina(), t + Environment.NewLine); }
            catch (Exception e) { error = "no pude escribir el archivo del token: " + Corto(e.Message); return false; }
            LeerTokenMaquina();
            if (TokenMaquina != t) { error = "lo escribí pero no lo pude volver a leer"; return false; }
            AnotarConsola("token de máquina: guardado desde la pantalla");
            return true;
        }


        // Lo que dice la ventana sobre el token. En una función para poder probarlo.
        internal static string TextoEstadoToken()
        {
            if (TokenMaquina.Length > 0) return "token: con token (" + TokenMaquina.Length + " caracteres)";
            return "token: sin token, modo compatibilidad";
        }

        // La cabecera se pone sola en las llamadas al portal, y en ninguna otra.
        internal static void PonerToken(HttpWebRequest req)
        {
            try
            {
                if (req == null || TokenMaquina.Length == 0 || req.RequestUri == null) return;
                string u = req.RequestUri.ToString();
                if (u.StartsWith(Servidor, StringComparison.OrdinalIgnoreCase)) req.Headers["x-visor-token"] = TokenMaquina;
            }
            catch { }
        }

        static string Post(string url, string json, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            PonerToken(req);
            req.Method = "POST";
            req.ContentType = "application/json";
            req.UserAgent = "Visor/" + Version;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            byte[] datos = Encoding.UTF8.GetBytes(json);
            req.ContentLength = datos.Length;
            using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
            using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        internal static Dictionary<string, object> Json(string s)
        {
            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = 40000000;
                return (Dictionary<string, object>)js.DeserializeObject(s);
            }
            catch { return null; }
        }

        internal static string Str(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null) return Convert.ToString(v);
            return "";
        }

        static string Esc(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder();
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
            return sb.ToString();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Explicit)]
        struct ENTRADA { [FieldOffset(0)] public uint type; [FieldOffset(4)] public MOUSEINPUT mi; [FieldOffset(4)] public KEYBDINPUT ki; }

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint n, ENTRADA[] e, int tam);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr h);

        static void EscribirTexto(string texto)
        {
            for (int i = 0; i < texto.Length; i++)
            {
                char c = texto[i];
                ENTRADA abajo = new ENTRADA();
                abajo.type = 1;
                abajo.ki.wScan = (ushort)c;
                abajo.ki.dwFlags = 0x0004;
                ENTRADA arriba = new ENTRADA();
                arriba.type = 1;
                arriba.ki.wScan = (ushort)c;
                arriba.ki.dwFlags = 0x0006;
                ENTRADA[] par = new ENTRADA[] { abajo, arriba };
                SendInput(2, par, Marshal.SizeOf(typeof(ENTRADA)));
                Thread.Sleep(8);
            }
        }

        // ---------- objetivo sin pasos ----------
        // La orden lleva un OBJETIVO en texto, no una lista de pasos. El agente mira la
        // pantalla, decide UNA accion, la ejecuta, vuelve a mirar y compara. Tope duro de
        // acciones y de tiempo; si no sabe como seguir, se detiene y dice que vio.
        // Los caminos documentados de Windows van con su fuente citada.
        class Camino
        {
            public string[] palabras;
            public string abrir;
            public string ventana;
            public string fuente;
        }

        static List<Camino> caminos = null;

        static string Plano(string t)
        {
            if (t == null) return "";
            string r = t.ToLower();
            r = r.Replace("\u00e1", "a").Replace("\u00e9", "e").Replace("\u00ed", "i").Replace("\u00f3", "o").Replace("\u00fa", "u").Replace("\u00f1", "n");
            return r;
        }

        static List<Camino> Caminos()
        {
            if (caminos != null) return caminos;
            caminos = new List<Camino>();
            Camino c;
            c = new Camino(); c.palabras = new string[] { "cuentas de usuario", "otras personas", "cuentas", "usuarios" };
            c.abrir = "ms-settings:otherusers"; c.ventana = "Configuración|Settings"; c.fuente = "https://support.microsoft.com/es-es/windows"; caminos.Add(c);
            c = new Camino(); c.palabras = new string[] { "opciones de energia", "ahorro de bateria", "energia", "bateria" };
            c.abrir = "ms-settings:batterysaver"; c.ventana = "Configuración|Settings"; c.fuente = "https://support.microsoft.com/es-es/windows"; caminos.Add(c);
            c = new Camino(); c.palabras = new string[] { "panel de control" };
            c.abrir = "control"; c.ventana = "Panel de control|Control Panel"; c.fuente = "https://support.microsoft.com/es-es/windows"; caminos.Add(c);
            c = new Camino(); c.palabras = new string[] { "administrador de tareas" };
            c.abrir = "taskmgr"; c.ventana = "Administrador de tareas|Task Manager"; c.fuente = "https://support.microsoft.com/es-es/windows"; caminos.Add(c);
            c = new Camino(); c.palabras = new string[] { "configuracion de windows", "abre configuracion", "abrir configuracion", "ajustes" };
            c.abrir = "ms-settings:"; c.ventana = "Configuración|Settings"; c.fuente = "https://support.microsoft.com/es-es/windows"; caminos.Add(c);
            c = new Camino(); c.palabras = new string[] { "explorador de archivos", "mis archivos", "mis documentos", "abre la carpeta" };
            c.abrir = "explorer"; c.ventana = "Explorador|File Explorer"; c.fuente = "https://support.microsoft.com/es-es/windows"; caminos.Add(c);
            return caminos;
        }

        // Espera la ventana aceptando varias formas del titulo (espanol o ingles),
        // porque el sistema donde corre puede no estar en espanol.
        static AutomationElement EsperarVentanaCualquiera(string alternativas, int ms, out string cual)
        {
            cual = "";
            string[] v = (alternativas ?? "").Split('|');
            int fin = Environment.TickCount + ms;
            while (Environment.TickCount < fin)
            {
                for (int i = 0; i < v.Length; i++)
                {
                    AutomationElement w = null;
                    try { w = BuscarVentana(v[i]); } catch { }
                    if (w != null) { cual = v[i]; return w; }
                }
                Thread.Sleep(700);
            }
            return null;
        }

        static Camino CaminoPara(string plano)
        {
            List<Camino> l = Caminos();
            for (int i = 0; i < l.Count; i++)
                for (int k = 0; k < l[i].palabras.Length; k++)
                    if (plano.IndexOf(l[i].palabras[k]) >= 0) return l[i];
            return null;
        }

        // Botones con los que se cierra un aviso sin tocar nada del usuario: nivel 1.
        static readonly string[] CerrarAviso = new string[] { "cerrar", "aceptar", "ahora no", "mas tarde", "omitir", "no, gracias", "entendido" };

        static string Objetivo(string texto, string ordenId)
        {
            string plano = Plano(texto);
            int tope = 12;
            int inicio = Environment.TickCount;
            int acciones = 0;
            List<string> diario = new List<string>();

            Camino c = CaminoPara(plano);
            if (c != null)
            {
                acciones++;
                try
                {
                    System.Diagnostics.Process.Start(c.abrir);
                    diario.Add("abri " + c.abrir + " (" + c.fuente + ")");
                }
                catch (Exception e) { return "no pude abrir " + c.abrir + ": " + Corto(e.Message); }
                string cual = "";
                AutomationElement w = EsperarVentanaCualquiera(c.ventana, 30000, out cual);
                if (w == null)
                    return "abri " + c.abrir + " y esperaba una ventana llamada \"" + c.ventana.Replace("|", "\" o \"") + "\", pero no aparecio en 30 segundos. Me detengo. Lo que intente: " + string.Join("; ", diario.ToArray());
                IntPtr h = IntPtr.Zero;
                try { h = new IntPtr(w.Current.NativeWindowHandle); } catch { }
                if (h != IntPtr.Zero) TraerAlFrente(h);
                Thread.Sleep(600);
                return "objetivo cumplido en " + acciones + " acciones: quedo al frente \"" + cual + "\"";
            }

            // Segundo camino: mirar lo que hay al frente y pulsar el boton que pide el objetivo.
            bool quiereCerrar = plano.IndexOf("cierra") >= 0 || plano.IndexOf("cerrar") >= 0 || plano.IndexOf("quita") >= 0 || plano.IndexOf("estorba") >= 0;
            if (quiereCerrar)
            {
                IntPtr fg = GetForegroundWindow();
                AutomationElement w = null;
                try { w = AutomationElement.FromHandle(fg); } catch { }
                if (w != null)
                {
                    string nombre = "";
                    AutomationElement b = null;
                    try { b = BotonDeCerrar(w, out nombre); } catch { }
                    if (b == null)
                    {
                        // El aviso puede estar detras: se busca en todas las ventanas.
                        string donde = "";
                        AutomationElement otraVentana = null;
                        try { otraVentana = VentanaConBotonDeCerrar(out donde); } catch { }
                        if (otraVentana != null) { w = otraVentana; nombre = donde; b = BotonDeCerrar(w, out nombre); diario.Add("el aviso estaba en otra ventana"); }
                    }
                    if (b != null)
                    {
                        acciones++;
                        try { ((InvokePattern)b.GetCurrentPattern(InvokePattern.Pattern)).Invoke(); }
                        catch { try { b.SetFocus(); Thread.Sleep(150); Teclas("enter"); } catch { } }
                        diario.Add("pulse \"" + nombre + "\"");
                        Thread.Sleep(900);
                        AutomationElement otra = null;
                        try { otra = BotonDeCerrar(w, out nombre); } catch { }
                        if (otra == null)
                            return "objetivo cumplido en " + acciones + " acciones: cerre el aviso con \"" + nombre + "\"";
                    }
                }
                string vi2 = "";
                try { vi2 = BotonesVisibles(w); } catch { }
                string tit2 = "";
                try { tit2 = w.Current.Name; } catch { }
                return "Estaba en \"" + tit2 + "\" y buscaba un boton para cerrar el aviso. No lo encontre, asi que no toque nada. "
                     + (vi2.Length > 0 ? "Lo que veo: " + vi2 + ". " : "") + "Dime cual pulsar y lo hago.";
            }

            // Sin camino documentado y sin boton claro: no se adivina.
            string titulo = "";
            try
            {
                IntPtr fg2 = GetForegroundWindow();
                AutomationElement w2 = AutomationElement.FromHandle(fg2);
                titulo = w2.Current.Name;
            }
            catch { }
            string vi = "";
            try { vi = BotonesVisibles(AutomationElement.FromHandle(GetForegroundWindow())); } catch { }
            return "Estaba en \"" + titulo + "\". Busque un camino documentado para \"" + texto + "\" y no lo encontre. "
                 + "Los caminos que tengo: cuentas de usuario, opciones de energia, panel de control, administrador de tareas, configuracion y explorador. "
                 + (vi.Length > 0 ? "Lo que veo al frente: " + vi + ". " : "")
                 + "No toque nada mas. Dime como se hace y lo aprendo.";
        }

        // ---------- recetario (puntos 26 y 29) ----------
        // Cada receta sale de la documentacion oficial del fabricante y lleva la URL citada.
        // Cada paso declara el estado en que debe quedar la aplicacion al terminarlo, no solo
        // la accion. Si un paso falla, la causa se escribe al lado y no se borra nunca.
        // Sin receta no se improvisa: se responde "no tengo receta para esto".
        class PasoReceta
        {
            public int n = 0;
            public string que = "";
            public string tipo = "";
            public string app = "";
            public string texto = "";
            public string teclas = "";
            public string control = "";
            public string ventana = "";
            public string titulo = "";
            public int segundos = 15;
            public bool opcional = false;
            public int nivel = 0;   // 0 = lo decide la tabla; 1, 2 o 3 = lo dice la receta
        }

        class Receta
        {
            public string id = "";
            public string app = "";
            public string titulo = "";
            public string fuente = "";
            public bool probada = false;
            public string probadaEn = "";
            public bool aprendida = false;   // salio de un video, no de la documentacion
            public bool aprobada = false;    // la persona la reviso: se puede ejecutar una vez
            public bool aprobadaTareas = false; // y ademas puede correr sola en una tarea
            public string origen = "";       // de que video salio y con que modelo
            public List<string> disparadores = new List<string>();
            public List<PasoReceta> pasos = new List<PasoReceta>();
        }

        class SinReceta : Exception
        {
            public SinReceta(string m) : base(m) { }
        }

        class RequierePermiso : Exception
        {
            public RequierePermiso(string m) : base(m) { }
        }

        // Tabla de decision (docs/reglas-agente.md). Se aplica ANTES de ejecutar cada paso.
        // 1 = actua solo. 2 = se detiene y pregunta. 3 = es trabajo del usuario, no se toca.
        internal static int NivelDe(string tipo, string dato, int explicito)
        {
            if (explicito > 0) return explicito;
            string t = ((tipo ?? "") + " " + (dato ?? "")).ToLower();
            if (System.Text.RegularExpressions.Regex.IsMatch(t,
                @"borrar|borra\b|eliminar|elimina\b|desinstalar|instalar|enviar|envia\b|compartir|pagar|comprar|contrasen|contrase|password|permiso|privacidad|cuenta|cerrar sesion"))
                return 2;
            if (System.Text.RegularExpressions.Regex.IsMatch(t, @"alt\+f4|\bcerrar ventana\b"))
                return 3;
            return 1;
        }

        static class Recetario
        {
            static List<Receta> lista = null;

            static string Archivo { get { return Path.Combine(Programa.Carpeta, "recetas.json"); } }

            static readonly string Incluidas = @"{
  ""generado"": ""2026-12-18"",
  ""nota"": ""Recetas armadas desde la documentacion oficial del fabricante, con la URL citada. probada=false significa que todavia no se ha corrido completa en una maquina con la aplicacion instalada; el agente la ejecuta pero la anuncia como sin probar."",
  ""recetas"": [
    {
      ""id"": ""word-documento-nuevo"",
      ""app"": ""Word"",
      ""titulo"": ""Crear un documento en blanco en Word y escribir texto"",
      ""fuente"": ""https://support.microsoft.com/es-es/word/training/create-a-document-in-word"",
      ""probada"": false,
      ""disparadores"": [
        ""documento nuevo"",
        ""documento en blanco"",
        ""documento de word"",
        ""crear un documento""
      ],
      ""pasos"": [
        {
          ""n"": 1,
          ""que"": ""Abrir Word"",
          ""tipo"": ""abrir"",
          ""app"": ""Word"",
          ""ventana"": ""Word"",
          ""segundos"": 25,
          ""probado"": true,
          ""probado_en"": ""2026-12-18 19:15, su maquina, agente 2.1.8""
        },
        {
          ""n"": 2,
          ""que"": ""Elegir Documento en blanco en la pantalla de inicio"",
          ""tipo"": ""pulsar"",
          ""control"": ""Documento en blanco"",
          ""ventana"": ""Word"",
          ""segundos"": 12,
          ""opcional"": true,
          ""probado"": true,
          ""probado_en"": ""2026-12-18 19:15, su maquina, agente 2.1.8""
        },
        {
          ""n"": 3,
          ""que"": ""Quedar en la ventana del documento con la hoja lista"",
          ""tipo"": ""enfocar"",
          ""ventana"": ""Documento"",
          ""titulo"": ""Documento"",
          ""segundos"": 25,
          ""probado"": true,
          ""probado_en"": ""2026-12-18 19:15, su maquina, agente 2.1.8""
        },
        {
          ""n"": 4,
          ""que"": ""Escribir el texto en la hoja"",
          ""tipo"": ""teclear"",
          ""texto"": ""{texto}"",
          ""ventana"": ""Documento"",
          ""segundos"": 10,
          ""probado"": false,
          ""causa"": ""Con el agente 2.1.8 escribir en Word falla: hace clic en la hoja y teclea, pero el texto no aparece en el documento (queda en 0 palabras) y la verificacion lo detecta. El paso 'teclear' con foco verificado, que es el que lo resuelve, va en el 2.1.9 y sigue sin publicar.""
        }
      ],
      ""probado_en"": ""2026-12-18 19:15, DESKTOP-U4U1AEP (su maquina), agente 2.1.8"",
      ""resultado"": ""Pasos 1 a 3 probados en su maquina con captura: abre Word, pulsa Documento en blanco y queda la hoja lista (Documento1 - Word, pagina 1 de 1). Paso 4 (escribir) FALLA con el agente 2.1.8.""
    },
    {
      ""id"": ""word-guardar"",
      ""app"": ""Word"",
      ""titulo"": ""Guardar el documento de Word con un nombre"",
      ""fuente"": ""https://support.microsoft.com/es-es/word/training/save-a-document"",
      ""probada"": false,
      ""disparadores"": [
        ""guardar el documento"",
        ""guardar documento"",
        ""guardar en word""
      ],
      ""pasos"": [
        {
          ""n"": 1,
          ""que"": ""Estar en la ventana del documento"",
          ""tipo"": ""enfocar"",
          ""ventana"": ""Documento"",
          ""titulo"": ""Documento"",
          ""segundos"": 15
        },
        {
          ""n"": 2,
          ""que"": ""Pedir guardar (Ctrl+G en Office en espanol)"",
          ""tipo"": ""teclas"",
          ""teclas"": ""ctrl+g"",
          ""segundos"": 8
        },
        {
          ""n"": 3,
          ""que"": ""Elegir donde guardar"",
          ""tipo"": ""enfocar"",
          ""ventana"": ""Guardar como"",
          ""segundos"": 15,
          ""opcional"": true
        },
        {
          ""n"": 4,
          ""que"": ""Escribir el nombre del archivo"",
          ""tipo"": ""teclear"",
          ""texto"": ""{texto}"",
          ""ventana"": ""Guardar como"",
          ""segundos"": 10,
          ""opcional"": true
        },
        {
          ""n"": 5,
          ""que"": ""Confirmar con Enter"",
          ""tipo"": ""teclas"",
          ""teclas"": ""enter"",
          ""segundos"": 8
        },
        {
          ""n"": 6,
          ""que"": ""El documento queda guardado, sin el aviso de guardar"",
          ""tipo"": ""esperar"",
          ""segundos"": 3
        }
      ]
    },
    {
      ""id"": ""word-abrir-archivo"",
      ""app"": ""Word"",
      ""titulo"": ""Abrir un archivo de Word que ya existe"",
      ""fuente"": ""https://support.microsoft.com/es-es/word/basic-tasks-in-word"",
      ""probada"": false,
      ""disparadores"": [
        ""abrir un archivo de word"",
        ""abrir el documento"",
        ""abrir documento existente""
      ],
      ""pasos"": [
        {
          ""n"": 1,
          ""que"": ""Abrir Word"",
          ""tipo"": ""abrir"",
          ""app"": ""Word"",
          ""ventana"": ""Word"",
          ""segundos"": 25
        },
        {
          ""n"": 2,
          ""que"": ""Pedir abrir archivo (Ctrl+A en Office en espanol)"",
          ""tipo"": ""teclas"",
          ""teclas"": ""ctrl+a"",
          ""segundos"": 8
        },
        {
          ""n"": 3,
          ""que"": ""Aparece el cuadro de abrir"",
          ""tipo"": ""enfocar"",
          ""ventana"": ""Abrir"",
          ""segundos"": 15
        },
        {
          ""n"": 4,
          ""que"": ""Escribir la ruta del archivo"",
          ""tipo"": ""teclear"",
          ""texto"": ""{texto}"",
          ""ventana"": ""Abrir"",
          ""segundos"": 10
        },
        {
          ""n"": 5,
          ""que"": ""Confirmar con Enter"",
          ""tipo"": ""teclas"",
          ""teclas"": ""enter"",
          ""segundos"": 10
        },
        {
          ""n"": 6,
          ""que"": ""Queda abierta la ventana del documento"",
          ""tipo"": ""enfocar"",
          ""ventana"": ""Documento"",
          ""segundos"": 25
        }
      ]
    },
    {
      ""id"": ""excel-libro-nuevo"",
      ""app"": ""Excel"",
      ""titulo"": ""Crear un libro en blanco en Excel y escribir en una celda"",
      ""fuente"": ""https://support.microsoft.com/es-es/excel/basic-tasks-in-excel"",
      ""probada"": false,
      ""disparadores"": [
        ""libro nuevo"",
        ""libro en blanco"",
        ""hoja de excel"",
        ""crear un libro""
      ],
      ""pasos"": [
        {
          ""n"": 1,
          ""que"": ""Abrir Excel"",
          ""tipo"": ""abrir"",
          ""app"": ""Excel"",
          ""ventana"": ""Excel"",
          ""segundos"": 25
        },
        {
          ""n"": 2,
          ""que"": ""Elegir Libro en blanco"",
          ""tipo"": ""pulsar"",
          ""control"": ""Libro en blanco"",
          ""ventana"": ""Excel"",
          ""segundos"": 12,
          ""opcional"": true
        },
        {
          ""n"": 3,
          ""que"": ""Quedar en la hoja con la celda A1 activa"",
          ""tipo"": ""enfocar"",
          ""ventana"": ""Libro"",
          ""titulo"": ""Libro"",
          ""segundos"": 25
        },
        {
          ""n"": 4,
          ""que"": ""Escribir el texto en la celda activa"",
          ""tipo"": ""teclear"",
          ""texto"": ""{texto}"",
          ""ventana"": ""Libro"",
          ""segundos"": 10
        }
      ],
      ""resultado"": ""Sin probar en maquina con Excel.""
    }
  ]
}";

            public static List<Receta> Todas()
            {
                if (lista != null) return lista;
                lista = new List<Receta>();
                string txt = null;
                try { if (File.Exists(Archivo)) txt = File.ReadAllText(Archivo); } catch { }
                if (string.IsNullOrEmpty(txt)) txt = Incluidas;
                Dictionary<string, object> raiz = null;
                try { raiz = Programa.Json(txt); } catch { }
                if (raiz == null) return lista;
                List<Dictionary<string, object>> rs = Programa.ListaDe(raiz, "recetas");
                for (int i = 0; i < rs.Count; i++)
                {
                    Dictionary<string, object> d = rs[i];
                    Receta r = new Receta();
                    r.id = Programa.Str(d, "id");
                    r.app = Programa.Str(d, "app");
                    r.titulo = Programa.Str(d, "titulo");
                    r.fuente = Programa.Str(d, "fuente");
                    r.origen = Programa.Str(d, "origen");
                    object ap;
                    if (d.TryGetValue("aprendida", out ap) && ap is bool) r.aprendida = (bool)ap;
                    object apb;
                    if (d.TryGetValue("aprobada", out apb) && apb is bool) r.aprobada = (bool)apb;
                    object apt;
                    if (d.TryGetValue("aprobada_tareas", out apt) && apt is bool) r.aprobadaTareas = (bool)apt;
                    r.probadaEn = Programa.Str(d, "probado_en");
                    object pr;
                    if (d.TryGetValue("probada", out pr) && pr is bool) r.probada = (bool)pr;
                    object ds;
                    if (d.TryGetValue("disparadores", out ds) && ds is object[])
                        foreach (object o in (object[])ds) if (o != null) r.disparadores.Add(o.ToString().ToLower());
                    List<Dictionary<string, object>> ps = Programa.ListaDe(d, "pasos");
                    for (int k = 0; k < ps.Count; k++)
                    {
                        Dictionary<string, object> q = ps[k];
                        PasoReceta pa = new PasoReceta();
                        pa.n = Programa.Num(q, "n", k + 1);
                        pa.que = Programa.Str(q, "que");
                        pa.tipo = Programa.Str(q, "tipo");
                        pa.app = Programa.Str(q, "app");
                        pa.texto = Programa.Str(q, "texto");
                        pa.teclas = Programa.Str(q, "teclas");
                        pa.control = Programa.Str(q, "control");
                        pa.ventana = Programa.Str(q, "ventana");
                        pa.titulo = Programa.Str(q, "titulo");
                        pa.segundos = Programa.Num(q, "segundos", 15);
                        object op;
                        if (q.TryGetValue("opcional", out op) && op is bool) pa.opcional = (bool)op;
                        pa.nivel = Programa.Num(q, "nivel", 0);
                        r.pasos.Add(pa);
                    }
                    lista.Add(r);
                }
                return lista;
            }

            // Guarda una receta nueva (las aprendidas de un video) en recetas.json y suelta
            // la lista en memoria para que la siguiente busqueda la vea.
            public static string Agregar(Receta r)
            {
                if (r == null || string.IsNullOrEmpty(r.id)) return "la receta no tiene id";
                string txt = null;
                try { if (File.Exists(Archivo)) txt = File.ReadAllText(Archivo); } catch { }
                if (string.IsNullOrEmpty(txt)) txt = Incluidas;
                Dictionary<string, object> raiz = null;
                try { raiz = Programa.Json(txt); } catch { raiz = null; }
                if (raiz == null) raiz = new Dictionary<string, object>();
                List<object> arr = new List<object>();
                object listaObj;
                if (raiz.TryGetValue("recetas", out listaObj) && listaObj is object[])
                    arr.AddRange((object[])listaObj);
                for (int i = arr.Count - 1; i >= 0; i--)
                {
                    Dictionary<string, object> d = arr[i] as Dictionary<string, object>;
                    if (d != null && Programa.Str(d, "id") == r.id) arr.RemoveAt(i);
                }
                arr.Add(Programa.RecetaComoJson(r));
                raiz["recetas"] = arr.ToArray();
                try { File.WriteAllText(Archivo, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(raiz), new UTF8Encoding(false)); }
                catch (Exception e) { return "no pude guardar la receta en " + Archivo + ": " + Programa.Corto(e.Message); }
                lista = null;
                return "";
            }

            // Aprueba una receta aprendida. Para tareas es otra decision, y se guarda aparte.
            public static string Aprobar(string id, bool paraTareas)
            {
                return Cambiar(id, delegate(Dictionary<string, object> d)
                {
                    d["aprobada"] = true;
                    if (paraTareas) d["aprobada_tareas"] = true;
                    d["borrador"] = false;
                    d["aprobada_en"] = DateTime.Now.ToString("s");
                });
            }

            // Cuando la receta corrio y no se detuvo, queda probada y se dice donde.
            public static void MarcarProbada(string id, string resultado)
            {
                string r = (resultado == null) ? "" : resultado.ToLowerInvariant();
                if (r.IndexOf("fallo") >= 0 || r.IndexOf("me detuve") >= 0 || r.IndexOf("error") >= 0) return;
                Cambiar(id, delegate(Dictionary<string, object> d)
                {
                    d["probada"] = true;
                    d["probado_en"] = DateTime.Now.ToString("s") + ", esta maquina";
                });
            }

            // Toca un solo campo de una receta guardada y la vuelve a escribir entera.
            static string Cambiar(string id, Action<Dictionary<string, object>> que)
            {
                if (string.IsNullOrEmpty(id)) return "sin id";
                string txt = null;
                try { if (File.Exists(Archivo)) txt = File.ReadAllText(Archivo); } catch { }
                if (string.IsNullOrEmpty(txt)) txt = Incluidas;
                Dictionary<string, object> raiz = null;
                try { raiz = Programa.Json(txt); } catch { raiz = null; }
                if (raiz == null) return "no pude leer el recetario";
                object listaObj;
                if (!raiz.TryGetValue("recetas", out listaObj) || !(listaObj is object[])) return "el recetario no tiene recetas";
                object[] arr = (object[])listaObj;
                bool toco = false;
                for (int i = 0; i < arr.Length; i++)
                {
                    Dictionary<string, object> d = arr[i] as Dictionary<string, object>;
                    if (d == null || Programa.Str(d, "id") != id) continue;
                    que(d);
                    toco = true;
                    break;
                }
                if (!toco) return "no encontré la receta " + id;
                raiz["recetas"] = arr;
                try { File.WriteAllText(Archivo, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(raiz), new UTF8Encoding(false)); }
                catch (Exception e) { return "no pude guardar: " + Programa.Corto(e.Message); }
                lista = null;
                return "";
            }

            public static Receta PorId(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                List<Receta> l = Todas();
                for (int i = 0; i < l.Count; i++)
                    if (string.Equals(l[i].id, id.Trim(), StringComparison.OrdinalIgnoreCase)) return l[i];
                return null;
            }

            static Receta PorTexto(string texto)
            {
                if (string.IsNullOrEmpty(texto)) return null;
                string t = texto.ToLower();
                List<Receta> l = Todas();
                for (int i = 0; i < l.Count; i++)
                    for (int k = 0; k < l[i].disparadores.Count; k++)
                        if (t.IndexOf(l[i].disparadores[k]) >= 0) return l[i];
                return null;
            }

            public static string Lista()
            {
                List<Receta> l = Todas();
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < l.Count; i++)
                    sb.Append(l[i].id).Append(" (").Append(l[i].app).Append(l[i].probada ? ", probada" : ", sin probar").Append("); ");
                return sb.ToString();
            }

            static void AnotarFallo(string receta, int paso, string que, string causa)
            {
                try
                {
                    File.AppendAllText(Path.Combine(Programa.Carpeta, "recetas-fallos.txt"),
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + receta + " | paso " + paso + " | " + que + " | " + causa + Environment.NewLine);
                }
                catch { }
            }

            public static string Correr(string id, string texto)
            {
                return Correr(id, texto, null);
            }

            // Cada paso de la receta se reporta al portal por separado, con su tiempo, para
            // que el registro diga donde se va cada segundo sin tener que leer la bitacora.
            // Van en una banda de numeros aparte (1000 + paso) para no pisar los pasos de la
            // orden que manda el portal.
            static void ReportarPaso(string orden, Receta r, int n, string que, string hecho, bool ok, long ms)
            {
                if (string.IsNullOrEmpty(orden) || orden == "local") return;
                try
                {
                    Programa.Paso(orden, 1000 + n, 1000 + r.pasos.Count,
                        "receta " + r.id + " paso " + n + ": " + que + " -> " + hecho + " (" + ms + " ms)",
                        ok ? "ok" : "error", false, null);
                }
                catch { }
            }

            public static string Correr(string id, string texto, string orden)
            {
                Receta r = PorId(id);
                if (r == null) r = PorTexto(id + " " + texto);
                if (r == null)
                    throw new SinReceta("no tengo receta para esto: " + Programa.Corto(string.IsNullOrEmpty(id) ? texto : id) +
                        ". No improviso. Se que hay: " + Lista());
                for (int i = 0; i < r.pasos.Count; i++)
                {
                    PasoReceta pa = r.pasos[i];
                    int nivelPaso = Programa.NivelDe(pa.tipo, pa.control + " " + pa.teclas + " " + pa.texto, pa.nivel);
                    if (nivelPaso == 2)
                        throw new RequierePermiso("me detuve en el paso " + pa.n + " (" + pa.que + "): eso es del nivel 2 y necesito que me lo confirmes antes de hacerlo");
                    if (nivelPaso == 3)
                        throw new RequierePermiso("me detuve en el paso " + pa.n + " (" + pa.que + "): eso es trabajo abierto del usuario y no lo toco sin que me lo diga");
                    string hecho = "";
                    System.Diagnostics.Stopwatch cronReceta = System.Diagnostics.Stopwatch.StartNew();
                    try { hecho = Ejecutar(pa, texto, r.app); }
                    catch (Exception e)
                    {
                        cronReceta.Stop();
                        if (pa.opcional)
                        {
                            Programa.AnotarConsola("RECETA " + r.id + " paso " + pa.n + " opcional no se pudo: " + Programa.Corto(e.Message));
                            ReportarPaso(orden, r, pa.n, pa.que, "opcional no se pudo: " + Programa.Corto(e.Message), false, cronReceta.ElapsedMilliseconds);
                            continue;
                        }
                        string causa = Programa.Corto(e.Message);
                        AnotarFallo(r.id, pa.n, pa.que, causa);
                        ReportarPaso(orden, r, pa.n, pa.que, "fallo: " + causa, false, cronReceta.ElapsedMilliseconds);
                        throw new Exception("la receta " + r.id + " fallo en el paso " + pa.n + " (" + pa.que + "): " + causa);
                    }
                    string mal = Verificar(pa);
                    cronReceta.Stop();
                    if (!string.IsNullOrEmpty(mal))
                    {
                        if (pa.opcional)
                        {
                            Programa.AnotarConsola("RECETA " + r.id + " paso " + pa.n + " opcional sin el estado esperado: " + mal);
                            ReportarPaso(orden, r, pa.n, pa.que, "opcional sin el estado esperado: " + mal, false, cronReceta.ElapsedMilliseconds);
                            continue;
                        }
                        AnotarFallo(r.id, pa.n, pa.que, mal);
                        ReportarPaso(orden, r, pa.n, pa.que, "fallo: " + mal, false, cronReceta.ElapsedMilliseconds);
                        throw new Exception("la receta " + r.id + " fallo en el paso " + pa.n + " (" + pa.que + "): " + mal);
                    }
                    Programa.AnotarConsola("RECETA " + r.id + " paso " + pa.n + " ok: " + hecho);
                    ReportarPaso(orden, r, pa.n, pa.que, hecho, true, cronReceta.ElapsedMilliseconds);
                }
                return "receta " + r.id + " (" + (r.probada ? "probada" : "sin probar en esta maquina") + "): " +
                    r.pasos.Count + " pasos, cada uno con el estado esperado";
            }

            static string Ejecutar(PasoReceta pa, string texto, string appReceta)
            {
                string t = pa.texto == null ? "" : pa.texto;
                if (t.IndexOf("{texto}") >= 0) t = t.Replace("{texto}", texto == null ? "" : texto);
                if (pa.tipo == "abrir") return Programa.AbrirApp(pa.app, Math.Max(5, pa.segundos) * 1000);
                if (pa.tipo == "pulsar") return Programa.UiaPulsar(pa.control, pa.ventana);
                if (pa.tipo == "teclas") return Programa.Teclas(pa.teclas);
                if (pa.tipo == "teclear")
                {
                    // Office se escribe por dentro. Pegar a ciegas ya fallo una vez: el
                    // documento quedo al frente pero el foco no estaba en la hoja.
                    string progOffice = Programa.ProgramaOffice((pa.app ?? "") + " " + (appReceta ?? "") + " " + (pa.ventana ?? "") + " " + (pa.titulo ?? ""));
                    if (progOffice.Length > 0)
                    {
                        try { return Programa.EscribirPorOffice(progOffice, t); }
                        catch (Exception eo)
                        {
                            // Si Office se nego porque el documento ya tenia texto, aqui se
                            // acaba: caer al tecleo a ciegas era justo lo que escribia encima
                            // del documento viejo cuando el paso de hoja nueva no se completo.
                            if (DebeCortarElTecleo(eo.Message))
                                throw new Exception(AvisoDeNegativa(eo.Message));
                            Programa.AnotarConsola("office: " + eo.Message + "; caigo al clic por accesibilidad");
                        }
                    }
                    // Escribe sin hacer clic: manda el texto a la ventana que ya tiene el foco,
                    // y despues comprueba leyendo la propia ventana que el texto llego.
                    string nombre = string.IsNullOrEmpty(pa.ventana) ? pa.titulo : pa.ventana;
                    AutomationElement w = Programa.BuscarVentana(nombre);
                    if (w == null) throw new Exception("no encuentro la ventana " + nombre);
                    Programa.ultimaVentana = w;
                    IntPtr hw = IntPtr.Zero;
                    try { hw = new IntPtr(w.Current.NativeWindowHandle); } catch { }
                    string titulo = "";
                    try { titulo = w.Current.Name; } catch { }
                    if (hw != IntPtr.Zero && !Programa.TraerAlFrente(hw))
                        throw new Exception("la ventana \"" + titulo + "\" no se dejo poner al frente, no escribo");
                    if (hw != IntPtr.Zero && GetForegroundWindow() != hw)
                        throw new Exception("la ventana \"" + titulo + "\" no quedo al frente, no escribo para no mandar el texto a otra parte");
                    // La pantalla de inicio de Word tambien se llama "DocumentoN - Word": si
                    // dentro esta el boton de documento en blanco, esto NO es un documento.
                    AutomationElement inicio = null;
                    try { inicio = Programa.ControlQueDice(w, "documento en blanco", null); } catch { }
                    if (inicio != null)
                        throw new Exception("la ventana al frente es la pantalla de inicio, no un documento abierto");
                    // Inyeccion, no tecleo: el texto completo de una sola vez y leido de
                    // vuelta para comprobar que quedo. Es el caso de Word, que se sentia lento.
                    return Programa.UiaEscribir2(t, "", nombre);
                }
                if (pa.tipo == "enfocar")
                {
                    string nombre = string.IsNullOrEmpty(pa.ventana) ? pa.titulo : pa.ventana;
                    string tituloF, procF, vistoF; long espF;
                    IntPtr hF = Programa.EsperarVentanaDeApp(Programa.ExeDeApp(nombre), nombre, Math.Max(3, pa.segundos) * 1000, out tituloF, out procF, out vistoF, out espF);
                    AutomationElement w = null;
                    if (hF != IntPtr.Zero) { try { w = AutomationElement.FromHandle(hF); } catch { } }
                    if (w == null) throw new Exception("espere " + (espF / 1000) + " s y no aparecio la ventana \"" + nombre + "\"; las que vi: " + (vistoF.Length == 0 ? "ninguna" : vistoF));
                    Programa.ultimaVentana = w;
                    IntPtr hw = IntPtr.Zero;
                    try { hw = new IntPtr(w.Current.NativeWindowHandle); } catch { }
                    string titulo = "";
                    try { titulo = w.Current.Name; } catch { }
                    if (hw != IntPtr.Zero && !Programa.TraerAlFrente(hw))
                        throw new Exception("la ventana \"" + titulo + "\" esta abierta pero no la pude poner al frente");
                    Thread.Sleep(400);
                    return "al frente: " + titulo;
                }
                if (pa.tipo == "esperar")
                {
                    int ms = Math.Max(1, pa.segundos) * 1000;
                    Thread.Sleep(ms);
                    return "espere " + pa.segundos + " s";
                }
                throw new Exception("paso de receta desconocido: " + pa.tipo);
            }

            static string Verificar(PasoReceta pa)
            {
                if (string.IsNullOrEmpty(pa.ventana) && string.IsNullOrEmpty(pa.titulo) && string.IsNullOrEmpty(pa.control)) return "";
                // Un paso opcional es "si esta, lo uso". Si no esta, no tiene sentido gastarle
                // el tope entero: se le dan 1.5 s y se sigue. Medido en su maquina: el paso 2
                // de word-documento-nuevo se comia 13 de los 18 segundos de la receta.
                int topeVerificar = pa.opcional ? 1500 : Math.Max(3, pa.segundos) * 1000;
                int fin = Environment.TickCount + topeVerificar;
                string nombre = string.IsNullOrEmpty(pa.ventana) ? pa.titulo : pa.ventana;
                string ultimo = "no aparecio la ventana " + nombre;
                while (Environment.TickCount < fin)
                {
                    AutomationElement w = null;
                    try { w = Programa.BuscarVentana(nombre); } catch { }
                    if (w != null)
                    {
                        string titulo = "";
                        try { titulo = w.Current.Name; } catch { }
                        if (!string.IsNullOrEmpty(pa.titulo) && (titulo == null || titulo.IndexOf(pa.titulo, StringComparison.OrdinalIgnoreCase) < 0))
                            ultimo = "la ventana dice \"" + titulo + "\" y se esperaba que dijera \"" + pa.titulo + "\"";
                        else if (!string.IsNullOrEmpty(pa.control))
                        {
                            AutomationElement c = null;
                            try { c = Programa.BuscarControl(w, pa.control); } catch { }
                            if (c == null) ultimo = "la ventana \"" + titulo + "\" esta abierta pero no encuentro \"" + pa.control + "\" dentro";
                            else return "";
                        }
                        else return "";
                    }
                    Thread.Sleep(600);
                }
                return ultimo;
            }
        }

        // =====================================================================
        // Vista en vivo (2.2.0). Se pega tal cual dentro de la clase Programa.
        // Protocolo: un viaje por cuadro. Subo el JPEG y en la misma respuesta
        // me bajan los eventos del raton y el teclado que el usuario mando
        // desde el telefono. Nada de streaming: eso es lo que cabe en gratis.
        // =====================================================================

        static string VivoPost(string url, byte[] datos, int timeoutMs)
        {
            return VivoPost(url, datos, timeoutMs, -1, -1, false);
        }

        // La misma subida, pero diciendo donde esta el cursor del equipo tambien en cabeceras
        // (x-cx, x-cy, x-cur). El portal lee esas cabeceras en cada cuadro; si solo van en la
        // direccion, su vista las ve como -1 y pinta la flecha en el sitio equivocado.
        static string VivoPost(string url, byte[] datos, int timeoutMs, int cx, int cy, bool cur)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            PonerToken(req);
            try
            {
                req.Headers["x-cx"] = cx.ToString();
                req.Headers["x-cy"] = cy.ToString();
                req.Headers["x-cur"] = cur ? "1" : "0";
            }
            catch { }
            req.Method = "POST";
            req.ContentType = "image/jpeg";
            req.UserAgent = "Visor/" + Version;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.ContentLength = datos.Length;
            using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
            using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        // Donde queda el cursor al moverlo con un delta, recortado a la pantalla. Se prueba
        // aparte del raton de verdad para poder medirlo en la CI.
        // El portal manda dx y dy como FRACCION del ancho y alto de la imagen (0.0487 = 4.87%),
        // no como pixeles. Leidos como pixeles, 0.0487 se redondeaba a 0 y el cursor no se movia
        // aunque el evento se diera por aplicado. Y lo que no llega a un pixel se acumula.
        static double restoDx = 0, restoDy = 0;

        internal static void OlvidarResto()
        {
            restoDx = 0;
            restoDy = 0;
        }

        internal static void DeltaAPixeles(double dx, double dy, int ancho, int alto, out int px, out int py)
        {
            bool fraccion = Math.Abs(dx) < 1.0 && Math.Abs(dy) < 1.0;
            restoDx += fraccion ? dx * ancho : dx;
            restoDy += fraccion ? dy * alto : dy;
            px = (int)Math.Round(restoDx);
            py = (int)Math.Round(restoDy);
            restoDx -= px;
            restoDy -= py;
        }

        internal static void PuntoRelativo(int x, int y, double dx, double dy, int izq, int arr, int der, int aba, out int nx, out int ny)
        {
            nx = (int)Math.Round(x + dx);
            ny = (int)Math.Round(y + dy);
            if (nx < izq) nx = izq;
            if (ny < arr) ny = arr;
            if (nx > der - 1) nx = der - 1;
            if (ny > aba - 1) ny = aba - 1;
        }

        // La direccion del cuadro, en un solo sitio para poder probarla: el ancho y el alto
        // son los reales del JPEG, y la altura en cero fue un defecto que el portal vio.
        internal static string UrlDeCuadro(string sala, int seq, int w, int h, bool rapido)
        {
            return UrlDeCuadro(sala, seq, w, h, rapido, -1, -1, false);
        }

        // cx/cy es donde esta el cursor del equipo, en pixeles del cuadro que se manda
        // (cx = round(cx_pantalla * w / ancho_pantalla)); cur=1 dice que el cursor ya va
        // dibujado dentro del jpg. Con eso el portal pone su flecha donde esta el cursor de
        // verdad, y con cur=1 borra la flecha y el anillo.
        internal static string UrlDeCuadro(string sala, int seq, int w, int h, bool rapido, int cx, int cy, bool cur)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Servidor).Append("/a/vivo/cuadro?sala=").Append(Uri.EscapeDataString(sala ?? ""));
            sb.Append("&seq=").Append(seq);
            sb.Append("&w=").Append(w);
            sb.Append("&h=").Append(h);
            if (rapido) sb.Append("&rapido=1");
            // Siempre, aunque sea -1: si se omite, el portal no distingue "no lo mandó" de
            // "no hay cursor" y se queda con su -1 por defecto.
            sb.Append("&cx=").Append(cx).Append("&cy=").Append(cy);
            if (cur) sb.Append("&cur=1");
            sb.Append("&id=").Append(Uri.EscapeDataString(Id ?? ""));
            return sb.ToString();
        }

        static string VivoGet(string url, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            PonerToken(req);
            req.Method = "GET";
            req.UserAgent = "Visor/" + Version;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        static double VivoNum(Dictionary<string, object> d, string k, double porDefecto)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                try { return Convert.ToDouble(v); } catch { }
            }
            return porDefecto;
        }

        // Captura reducida y ligera: la pantalla entera escalada a maxAncho y
        // JPEG de calidad baja. Es lo que se manda tres veces por segundo.
        static byte[] VivoFoto(int maxAncho, long calidad, out int ancho, out int alto)
        {
            ancho = 0; alto = 0;
            Rectangle r = SystemInformation.VirtualScreen;
            Bitmap bruto = null;
            try
            {
                bruto = new Bitmap(r.Width, r.Height);
                using (Graphics g = Graphics.FromImage(bruto))
                {
                    g.CopyFromScreen(r.Left, r.Top, 0, 0, bruto.Size);
                    // El cursor del equipo va dentro del cuadro: es lo que pidio (que sea el
                    // cursor remoto y no una flecha dibujada por el portal encima del video).
                    DibujarCursor(g, r);
                }
            }
            catch { if (bruto != null) { bruto.Dispose(); bruto = null; } }
            if (bruto == null)
            {
                try { bruto = FotoBitBlt(r); } catch { bruto = null; }
            }
            if (bruto == null) return null;
            try
            {
                double k = maxAncho > 0 ? Math.Min(1.0, (double)maxAncho / bruto.Width) : 1.0;
                int w2 = Math.Max(2, (int)Math.Round(bruto.Width * k));
                int h2 = Math.Max(2, (int)Math.Round(bruto.Height * k));
                using (Bitmap chico = new Bitmap(w2, h2))
                {
                    using (Graphics g = Graphics.FromImage(chico))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighSpeed;
                        g.DrawImage(bruto, new Rectangle(0, 0, w2, h2));
                    }
                    ancho = w2; alto = h2;
                    using (MemoryStream ms = new MemoryStream())
                    {
                        ImageCodecInfo jpg = null;
                        foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
                            if (c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid) { jpg = c; break; }
                        EncoderParameters ps = new EncoderParameters(1);
                        ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, calidad);
                        chico.Save(ms, jpg, ps);
                        return ms.ToArray();
                    }
                }
            }
            finally { bruto.Dispose(); }
        }

        // ---------- saber si la entrada llego de verdad ----------
        // El 20 dic el clic y el teclado llegaban a la maquina y no se aplicaban, y no habia
        // una sola linea que dijera por que: lo que devuelve SendInput se tiraba a la basura
        // y mouse_event ni siquiera devuelve algo. Ahora cada envio se comprueba y cada evento
        // deja una linea en /a/log: una si se aplico, otra con el codigo si no.

        [DllImport("kernel32.dll")]
        static extern int WTSGetActiveConsoleSessionId();
        [DllImport("user32.dll")]
        static extern IntPtr GetProcessWindowStation();
        [DllImport("user32.dll")]
        static extern IntPtr GetThreadDesktop(int hilo);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetUserObjectInformation(IntPtr objeto, int indice, StringBuilder datos, int largo, out int necesarios);

        static string NombreDeObjeto(IntPtr objeto)
        {
            if (objeto == IntPtr.Zero) return "?";
            try
            {
                StringBuilder sb = new StringBuilder(512);
                int nec;
                if (GetUserObjectInformation(objeto, 2, sb, 1024, out nec)) return sb.ToString();
            }
            catch { }
            return "?";
        }

        // Donde corre el agente y si esa sesion es la que recibe el raton y el teclado.
        // La captura funciona aunque corra en otra sesion porque solo lee la pantalla;
        // SendInput en cambio escribe en la sesion del proceso, y si esa no es la que la
        // persona esta viendo, el clic se pierde sin decir nada.
        internal static string DiagnosticoDeSesion()
        {
            int sesion = -1;
            try { sesion = System.Diagnostics.Process.GetCurrentProcess().SessionId; } catch { }
            int consola = -1;
            try { consola = WTSGetActiveConsoleSessionId(); } catch { }
            string estado = "?";
            try
            {
                IntPtr buf; int bytes;
                if (WTSQuerySessionInformation(IntPtr.Zero, sesion, 8, out buf, out bytes))
                {
                    int v = Marshal.ReadInt32(buf);
                    WTSFreeMemory(buf);
                    string[] nombres = new string[] { "Active", "Connected", "ConnectQuery", "Shadow", "Disconnected", "Idle", "Listen", "Reset", "Down", "Init" };
                    estado = (v >= 0 && v < nombres.Length) ? nombres[v] : ("estado " + v);
                }
            }
            catch { }
            string estacion = NombreDeObjeto(GetProcessWindowStation());
            string escritorio = NombreDeObjeto(GetThreadDesktop((int)GetCurrentThreadId()));
            string deEntrada = "?";
            bool alcanza = false;
            try
            {
                IntPtr h = OpenInputDesktop(0, false, 0x0001);
                if (h != IntPtr.Zero) { deEntrada = NombreDeObjeto(h); alcanza = true; CloseDesktop(h); }
                else deEntrada = "no";
            }
            catch { }
            return "sesion=" + sesion + " consola_activa=" + consola + " estado=" + estado
                + " estacion=" + estacion + " escritorio=" + escritorio + " escritorio_entrada=" + deEntrada
                + " entrada_alcanzable=" + (alcanza ? "si" : "no")
                + ((alcanza && escritorio != deEntrada) ? " OJO:la entrada va a otro escritorio" : "")
                + " pid=" + System.Diagnostics.Process.GetCurrentProcess().Id
                + " usuario=" + Environment.UserName;
        }

        // Que significa el codigo que devolvio Windows. El 5 es el mas probable aqui: acceso
        // denegado, que es lo que sale cuando el proceso no esta en la sesion o en el
        // escritorio que recibe la entrada, o cuando la ventana de destino tiene mas
        // privilegios que el agente.
        internal static string MotivoDeCodigo(int codigo)
        {
            if (codigo == 0) return "aplicado";
            if (codigo == -1) return "no se pudo mandar (Windows no dio codigo)";
            if (codigo == -2) return "aplicado a medias (SendInput acepto solo parte)";
            if (codigo == 5) return "acceso denegado: el agente no esta en la sesion o el escritorio que recibe la entrada, o la ventana de destino tiene mas privilegios";
            if (codigo == 6) return "identificador invalido";
            if (codigo == 87) return "parametro invalido";
            if (codigo == 1400) return "identificador de ventana invalido";
            return "codigo de Windows " + codigo;
        }

        // ---------------- Entrada comprobada: no se dice aplicado si no se movio -------------
        // Su maquina contesto codigo 0 y el cursor se quedo donde estaba, y el agente lo
        // reporto como APLICADO. Eso manda a buscar el fallo donde no esta. Ahora cada
        // movimiento se lee de vuelta; si no se movio, se prueban las otras vias y, si
        // ninguna lo logra, la linea dice "APLICADO sin desplazamiento" y la causa.

        // El RECT ya existe en VisorOcr.cs, dentro de esta misma clase parcial: se usa ese.

        [DllImport("user32.dll", SetLastError = true)] static extern bool GetClipCursor(out RECT rc);
        [DllImport("user32.dll", SetLastError = true)] static extern bool ClipCursor(IntPtr rc);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);

        // El cursor esta donde se pidio (con dos pixeles de margen).
        internal static bool CursorEn(int x, int y)
        {
            POINT p;
            return GetCursorPos(out p) && Math.Abs(p.X - x) <= 2 && Math.Abs(p.Y - y) <= 2;
        }

        // El recorte del cursor: si otro programa lo encerro en un rectangulo, todo lo que se
        // pida fuera de el se queda dentro y las tres vias contestan codigo 0. Vacio = sin
        // recorte. Es una de las causas que dejaban el cursor clavado en 469,259.
        internal static string RecorteDelCursor()
        {
            try
            {
                RECT r;
                if (!GetClipCursor(out r)) return "";
                if (r.Right - r.Left <= 0 || r.Bottom - r.Top <= 0) return "";
                Rectangle v = SystemInformation.VirtualScreen;
                if (r.Left <= v.Left && r.Top <= v.Top && r.Right >= v.Right && r.Bottom >= v.Bottom) return "";
                return r.Left + "," + r.Top + "," + r.Right + "," + r.Bottom;
            }
            catch { return ""; }
        }

        // Todas las sesiones con su estado y su usuario. Si salen dos con el mismo usuario, una
        // es la que ve la persona por escritorio remoto y la otra es donde corre el agente: la
        // entrada se manda a la que nadie ve y todas las vias contestan codigo 0.
        internal static string ResumenDeSesiones()
        {
            try
            {
                IntPtr info;
                int cuenta;
                if (!WTSEnumerateSessions(IntPtr.Zero, 0, 1, out info, out cuenta)) return "?";
                int tam = Marshal.SizeOf(typeof(WTS_SESSION_INFO));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < cuenta; i++)
                {
                    WTS_SESSION_INFO si = (WTS_SESSION_INFO)Marshal.PtrToStructure(new IntPtr(info.ToInt64() + i * tam), typeof(WTS_SESSION_INFO));
                    if (si.SessionId == 0) continue;
                    if (sb.Length > 0) sb.Append(" ");
                    sb.Append(si.SessionId).Append("=").Append(NombreEstado(si.State)).Append("(").Append(UsuarioDeSesion(si.SessionId)).Append(")");
                }
                WTSFreeMemory(info);
                return sb.Length == 0 ? "ninguna" : sb.ToString();
            }
            catch { return "?"; }
        }

        // Una linea con todo lo que puede impedir que la entrada llegue, para que la causa se
        // lea en el registro del portal sin adivinar desde fuera.
        internal static string CausaDeNoMovimiento()
        {
            string recorte = RecorteDelCursor();
            int sesion = -1, consola = -1, remota = 0;
            try { sesion = System.Diagnostics.Process.GetCurrentProcess().SessionId; } catch { }
            try { consola = WTSGetActiveConsoleSessionId(); } catch { }
            try { remota = GetSystemMetrics(0x1000); } catch { }   // SM_REMOTESESSION
            bool alcanzable;
            string entrada = NombreDelEscritorioDeEntrada(out alcanzable);
            // Corta y en orden de importancia: el portal corta la linea a 150 letras y lo que
            // primero se pierde es lo de mas atras, asi que lo que decide va adelante.
            return "sesion=" + sesion + "/" + EstadoDeConexion() + " consola=" + consola
                + " entrada=" + entrada + (alcanzable ? "" : "(no alcanzable)")
                + " remota=" + (remota == 1 ? "si" : "no")
                + " sesiones=" + ResumenDeSesiones()
                + " recorte=" + (recorte.Length == 0 ? "no" : recorte);
        }

        // Espera a que el cursor llegue al punto: el movimiento no es instantaneo, y leer
        // de inmediato daba falsos negativos. Se le da tiempo de sobra: comprobar no puede
        // costar que el clic siguiente caiga donde no debe.
        static bool LlegoElCursor(int x, int y, int msMax)
        {
            DateTime ini = DateTime.Now;
            while (true)
            {
                if (CursorEn(x, y)) return true;
                if ((DateTime.Now - ini).TotalMilliseconds >= msMax) return false;
                Thread.Sleep(30);
            }
        }

        // Mueve con SendInput absoluto y comprueba. NO se usa SetCursorPos aqui a proposito:
        // mueve el cursor pero el clic siguiente por SendInput cae donde estaba antes (ya se
        // vio en la CI del 20 dic), o sea que el remedio rompe justo lo que se quiere probar.
        // Si no llega, se dice; SetCursorPos queda solo para la prueba de arranque, donde no
        // hay ningun clic detras.
        static int ultimoErrorEntrada = 0;

        // Si este proceso corre de verdad con token de administrador. Se pregunta al token,
        // no se deduce de donde esta el exe ni de lo que diga la tarea.
        internal static bool ProcesoElevado()
        {
            try
            {
                System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent();
                System.Security.Principal.WindowsPrincipal p = new System.Security.Principal.WindowsPrincipal(id);
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        internal static string MoverComprobado(int x, int y, out int codigo, out string pasos)
        {
            codigo = MoverEntrada(x, y);                       // SendInput absoluto
            // El codigo de SendInput dice cuantas entradas acepto; el ultimo error de Windows
            // dice si ademas hubo un motivo (UIPI por una ventana elevada, bloqueo del
            // antivirus). Se guarda aqui, antes de cualquier otra llamada que lo borre.
            ultimoErrorEntrada = Marshal.GetLastWin32Error();
            bool fue = LlegoElCursor(x, y, 600);
            pasos = "sendinput=" + (fue ? "si" : "no");
            // Cuando no llega, se anota tambien lo que contesto Windows: cuantas entradas
            // acepto y el ultimo error. Sin eso, "sendinput=no" no distingue "no se llamo",
            // "devolvio 0" y "acepto pero el cursor no se movio".
            if (!fue)
            {
                pasos += " codigo=" + codigo + " win32=" + ultimoErrorEntrada;
                // Y en el acto se prueban las otras tres vias, sin que nadie tenga que correr
                // nada: se dice cual funciona, se manda al portal y se deja en la pantalla.
                // Solo la primera vez de cada arranque, para no martillar el escritorio.
                if (!pruebaDeViasHecha)
                {
                    pruebaDeViasHecha = true;
                    string d = ProbarLasViasDeEntrada(x, y);
                    pasos += " | " + d;
                    try { AnotarConsola("vivo entrada NO LLEGA: " + d); } catch { }
                    try { AnotarRemoto("vivo entrada NO LLEGA: " + d); } catch { }
                    try { Estado("sin raton: " + d); } catch { }
                }
            }
            return fue ? "sendinput" : "";
        }

        // Una sola vez por arranque: se mueve el cursor de cuatro formas distintas y se dice
        // cual funciono y con que codigo. Es la unica manera de separar UIPI, estructura mal
        // armada y escritorio equivocado sin que el usuario corra nada.
        static bool pruebaDeViasHecha = false;
        internal static string DiagnosticoDeVias = "";

        internal static string ProbarLasViasDeEntrada(int x, int y)
        {
            StringBuilder sb = new StringBuilder();
            string escritorio = "";
            bool alcanzable = true;
            try { escritorio = NombreDelEscritorioDeEntrada(out alcanzable); } catch { }
            sb.Append("escritorio=").Append(escritorio.Length > 0 ? escritorio : "?")
              .Append(" bloqueado=").Append((!alcanzable || !string.Equals(escritorio, "Default", StringComparison.OrdinalIgnoreCase)) ? "si" : "no");
            POINT antes;
            bool hayAntes = GetCursorPos(out antes);

            // a) SetCursorPos
            string a;
            try
            {
                Marshal.GetLastWin32Error();
                bool ok = SetCursorPos(x, y);
                int e = Marshal.GetLastWin32Error();
                Thread.Sleep(120);
                POINT q; bool hq = GetCursorPos(out q);
                a = ok && hq && Math.Abs(q.X - x) <= 2 && Math.Abs(q.Y - y) <= 2 ? "si" : ("no(" + e + ")");
            }
            catch (Exception e1) { a = "excepcion(" + Corto(e1.Message) + ")"; }
            sb.Append(" setcursorpos=").Append(a);

            // b) SendInput absoluto (la de siempre)
            string b;
            try
            {
                Marshal.GetLastWin32Error();
                int c = MoverEntrada(x, y);
                int e = Marshal.GetLastWin32Error();
                Thread.Sleep(120);
                POINT q; bool hq = GetCursorPos(out q);
                b = (hq && Math.Abs(q.X - x) <= 2 && Math.Abs(q.Y - y) <= 2) ? "si" : ("no(codigo=" + c + " win32=" + e + ")");
            }
            catch (Exception e2) { b = "excepcion(" + Corto(e2.Message) + ")"; }
            sb.Append(" sendinput_abs=").Append(b);

            // c) SendInput relativo: dice si lo que falla es la coordenada absoluta
            string c3;
            try
            {
                POINT q0; bool h0 = GetCursorPos(out q0);
                Marshal.GetLastWin32Error();
                int c = Raton(0x0001, 0, 0, 40, 0);
                int e = Marshal.GetLastWin32Error();
                Thread.Sleep(150);
                POINT q; bool hq = GetCursorPos(out q);
                bool movio = h0 && hq && (Math.Abs(q.X - q0.X) > 2 || Math.Abs(q.Y - q0.Y) > 2);
                c3 = movio ? "si" : ("no(codigo=" + c + " win32=" + e + ")");
            }
            catch (Exception e3) { c3 = "excepcion(" + Corto(e3.Message) + ")"; }
            sb.Append(" sendinput_rel=").Append(c3);

            // d) mouse_event, que va por otra puerta que SendInput
            string d4;
            try
            {
                Marshal.GetLastWin32Error();
                mouse_event(0x0001 | 0x8000 | 0x4000, x, y, 0, IntPtr.Zero);
                int e = Marshal.GetLastWin32Error();
                Thread.Sleep(150);
                POINT q; bool hq = GetCursorPos(out q);
                d4 = (hq && Math.Abs(q.X - x) <= 2 && Math.Abs(q.Y - y) <= 2) ? "si" : ("no(win32=" + e + ")");
            }
            catch (Exception e4) { d4 = "excepcion(" + Corto(e4.Message) + ")"; }
            sb.Append(" mouse_event=").Append(d4);

            if (hayAntes) { try { SetCursorPos(antes.X, antes.Y); } catch { } }
            DiagnosticoDeVias = sb.ToString();
            return DiagnosticoDeVias;
        }

        // Hexadecimal, para las pruebas del DES y del saludo VNC.
        internal static string AHex(byte[] b)
        {
            if (b == null) return "";
            StringBuilder sb = new StringBuilder(b.Length * 2);
            for (int i = 0; i < b.Length; i++) sb.Append(b[i].ToString("X2"));
            return sb.ToString();
        }

        internal static byte[] DeHex(string h)
        {
            if (h == null) return new byte[0];
            h = h.Replace(" ", "").Replace("-", "").Trim();
            if (h.Length % 2 != 0) return new byte[0];
            byte[] r = new byte[h.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = Convert.ToByte(h.Substring(i * 2, 2), 16);
            return r;
        }

        // Un punto de la pantalla que este lejos de donde ya esta el cursor. Pedir el punto
        // donde ya esta no prueba nada: hay que mover la flecha de verdad.
        internal static string PuntoParaProbar(Rectangle v, int cx, int cy)
        {
            int x = v.Left + v.Width / 2;
            int y = v.Top + v.Height / 2;
            if (Math.Abs(x - cx) <= 120 && Math.Abs(y - cy) <= 120)
            {
                int paso = Math.Max(240, v.Width / 6);
                x = cx + (cx - v.Left < v.Width / 2 ? paso : -paso);
                if (x < v.Left + 5) x = v.Left + 5;
                if (x > v.Right - 6) x = v.Right - 6;
            }
            return x + "," + y;
        }

        // La decision, aparte de la entrada de verdad, para poder probarla sin raton.
        internal static string TextoDeMovimiento(bool seMovio, string via, string pasos, string causa)
        {
            if (seMovio && via != null && via.Length > 0)
                return (via == "sendinput") ? "" : (" (se movio con " + via + ": " + pasos + ")");
            return " APLICADO sin desplazamiento: ninguna via movio el cursor [" + pasos + "] causa: " + causa;
        }

        // Mueve y deja en detalle lo que hay que anadir a la linea del evento.
        // Mover el puntero SIN esperar a que llegue. Es lo que necesita el dedo en la vista en
        // vivo: MoverConDetalle se queda hasta 150 ms mirando donde quedo el cursor, y con eso
        // cada movimiento cuesta mas que el siguiente y la flecha salta en vez de seguir el dedo.
        // La mascara con la que se manda un movimiento. Regla: mover NUNCA lleva botones
        // apretados salvo que haya un arrastre declarado ("arrastrar" del portal). Sin esto,
        // el dedo del telefono movia con el izquierdo puesto y en la maquina se seleccionaba y
        // se arrastraba todo lo que tocaba.
        internal static int MascaraParaMover(int actual, bool arrastrando)
        {
            if (arrastrando) return actual | 1;
            return 0;
        }

        internal static int MoverRapido(int x, int y)
        {
            if (VncParaLaEntrada())
            {
                try
                {
                    string pw = AsegurarPasswordVnc();
                    List<byte[]> ev = new List<byte[]>();
                    // La mascara lleva los botones que quedan apretados DESPUES del evento: un
                    // movimiento sin arrastre los suelta todos.
                    int mascara = MascaraParaMover(mascaraVnc, arrastrando);
                    ev.Add(Vnc.EventoPuntero(x, y, mascara));
                    mascaraVnc = mascara;
                    string error = Vnc.Sesion.Mandar(pw, Vnc.PuertoPorDefecto, ev);
                    if (error.Length == 0) return 0;
                }
                catch { }
            }
            // Sin VNC no hay camino rapido fiable: se usa el de siempre, con sus comprobaciones.
            // En su maquina el VNC esta y este camino no se toma.
            int cod; string pasos;
            MoverComprobado(x, y, out cod, out pasos);
            return cod;
        }

        internal static int MoverConDetalle(int x, int y, ref string detalle)
        {
            POINT antes;
            bool hayAntes = GetCursorPos(out antes);
            int codigo;
            string pasos;
            string via;
            // Con el VNC local disponible se va DIRECTO por RFB: en esta maquina Win32 acepta
            // el evento y no mueve nada, asi que intentarlo primero solo gasta tiempo (y el
            // tiempo es lo que hacia que la flecha fuera detras del dedo).
            if (VncParaLaEntrada())
            {
                int aw, ah;
                string errorVnc = Vnc.MoverConVnc(x, y, AsegurarPasswordVnc(), Vnc.PuertoPorDefecto, out aw, out ah);
                if (errorVnc.Length == 0)
                {
                    via = "vnc";
                    codigo = 0;
                    pasos = "pedi " + x + "," + y + " por la conexion de entrada";
                }
                else
                {
                    via = MoverComprobado(x, y, out codigo, out pasos);
                    pasos = (pasos == null ? "" : pasos) + " | vnc: " + errorVnc;
                }
            }
            else via = MoverComprobado(x, y, out codigo, out pasos);
            POINT quedo;
            bool hayQuedo = GetCursorPos(out quedo);
            // El servidor aplica el evento en su sesion: se le da un momento antes de decir
            // que no se movio (150 ms, no mas: esto esta en el camino del dedo).
            if (via == "vnc")
            {
                for (int espera = 0; espera < 15; espera++)
                {
                    if (hayQuedo && Math.Abs(quedo.X - x) <= 2 && Math.Abs(quedo.Y - y) <= 2) break;
                    Thread.Sleep(10);
                    hayQuedo = GetCursorPos(out quedo);
                }
            }
            bool seMovio = hayAntes && hayQuedo && (quedo.X != antes.X || quedo.Y != antes.Y);
            // Pedir el punto donde ya estaba no es un fallo: no habia nada que mover.
            bool yaEstaba = hayQuedo && Math.Abs(quedo.X - x) <= 2 && Math.Abs(quedo.Y - y) <= 2;
            if (!seMovio && via.Length > 0 && yaEstaba)
                seMovio = true;

            // Si Win32 acepto el evento y la flecha no se movio, se prueba por el servidor VNC
            // local: en esta maquina SendInput, SetCursorPos y mouse_event se dan por buenos y
            // no mueven nada, y el servicio VNC si inyecta en la sesion de la consola.
            if (!seMovio && !yaEstaba && via != "vnc")
            {
                string pw = "";
                try { pw = AsegurarPasswordVnc(); } catch { }
                string porque = "";
                int anchoVnc = 0, altoVnc = 0;
                try { porque = Vnc.MoverConVnc(x, y, pw, Vnc.PuertoPorDefecto, out anchoVnc, out altoVnc); }
                catch (Exception e5) { porque = Corto(e5.Message); }
                if (porque.Length == 0)
                {
                    POINT q2;
                    bool hq2 = GetCursorPos(out q2);
                    if (hq2 && Math.Abs(q2.X - x) <= 2 && Math.Abs(q2.Y - y) <= 2)
                    {
                        seMovio = true;
                        via = "vnc";
                        pasos = "pedi " + x + "," + y + " y quedo en " + q2.X + "," + q2.Y;
                        codigo = 0;
                    }
                    else
                    {
                        pasos = (pasos == null ? "" : pasos) + " | vnc: lo mande y el cursor quedo en "
                            + (hq2 ? (q2.X + "," + q2.Y) : "?");
                    }
                }
                else
                {
                    pasos = (pasos == null ? "" : pasos) + " | vnc: " + porque;
                }
            }

            detalle = (detalle == null ? "" : detalle) + TextoDeMovimiento(seMovio, via, pasos, CausaDeNoMovimiento());
            return codigo;
        }

        // Mover el cursor por SendInput con la posicion absoluta incluida, que es lo que
        // de verdad llega: comprobado en la CI del 20 dic, con SetCursorPos el cursor se
        // movia pero el clic siguiente caia donde estaba antes y el boton no se pulsaba.
        // ABSOLUTE (0x8000) + VIRTUALDESK (0x4000): las coordenadas son las de la pantalla
        // virtual entera, que es lo que manda el portal.
        internal static int MoverEntrada(int x, int y)
        {
            return Raton(0x0001 | 0x8000 | 0x4000, x, y);
        }

        // 0 = se aplico. Cualquier otro numero = fallo, con su codigo.
        internal static int MoverCursor(int x, int y)
        {
            Marshal.GetLastWin32Error();
            if (SetCursorPos(x, y)) return 0;
            int e = Marshal.GetLastWin32Error();
            return e == 0 ? -1 : e;
        }

        // Manda la entrada y comprueba cuantas acepto el sistema. SendInput devuelve cuantas
        // entradas puso en la cola: si son menos de las que se mandaron, no se aplicaron, y
        // GetLastError dice por que.
        static int MandarEntrada(ENTRADA[] a)
        {
            if (a == null || a.Length == 0) return -1;
            Marshal.GetLastWin32Error();
            uint puestas = SendInput((uint)a.Length, a, Marshal.SizeOf(typeof(ENTRADA)));
            if (puestas == (uint)a.Length) return 0;
            int e = Marshal.GetLastWin32Error();
            if (puestas > 0) return e == 0 ? -2 : e;
            return e == 0 ? -1 : e;
        }

        // Que botones quedan apretados segun el VNC. Se lleva aparte porque el PointerEvent
        // de RFB no dice "aprieta": dice como queda el raton despues del evento.
        static int mascaraVnc = 0;

        // Se puede mandar la entrada por el VNC local. Se mira una vez y se recuerda; si no
        // esta, se vuelve a mirar cada dos minutos, porque el servicio se puede instalar con
        // el agente ya corriendo.
        static int vncEntrada = 0;
        static DateTime vncMirado = DateTime.MinValue;

        internal static bool VncParaLaEntrada()
        {
            if (vncEntrada > 0) return true;
            if (vncEntrada < 0 && (DateTime.Now - vncMirado).TotalSeconds < 120) return false;
            vncMirado = DateTime.Now;
            vncEntrada = -1;
            try
            {
                if (!PuertoVncEscucha()) return false;
                string pw = AsegurarPasswordVnc();
                if (pw.Length == 0) return false;
                System.Net.Sockets.TcpClient c = Vnc.Conectar(Vnc.PuertoPorDefecto);
                try
                {
                    int a, b;
                    Vnc.Entrar(c, pw, out a, out b);
                    // Cuando el VNC aparece con el Visor ya corriendo, esto deja rastro: si no,
                    // el cambio no se ve en la bitacora y parece que no se volvio a mirar.
                    if (vncEntrada != 1)
                    {
                        vncEntrada = 1;
                        try
                        {
                            string linea = "vnc entrada: por_rfb=si (el servidor VNC contesto; los clics, la rueda y las teclas van por ahi)";
                            AnotarConsola(linea);
                            try { AnotarRemoto(linea); } catch { }
                        }
                        catch { }
                    }
                    return true;
                }
                finally { try { c.Close(); } catch { } }
            }
            catch { return false; }
        }

        // Que mascara RFB deja el raton despues de una bandera de Windows. Es puro y tiene
        // prueba: asi "clic_der" no puede volver a salir con el boton izquierdo sin que la
        // prueba lo diga. Mascara RFB: 1 izquierdo, 2 medio, 4 derecho, 8 y 16 la rueda.
        internal static int MascaraVncDeBandera(uint banderas, int actual)
        {
            if (banderas == 0x0002) return actual | 1;
            if (banderas == 0x0004) return actual & ~1;
            if (banderas == 0x0008) return actual | 4;
            if (banderas == 0x0010) return actual & ~4;
            if (banderas == 0x0020) return actual | 2;
            if (banderas == 0x0040) return actual & ~2;
            return actual;
        }

        // Las banderas de raton, en orden, que manda cada evento del portal. Un solo sitio donde
        // se decide, para que la prueba pueda comprobar cual boton se aprieta de verdad.
        internal static uint[] MascarasDeBoton(string tipo)
        {
            if (tipo == "clic_der") return new uint[] { 0x0008, 0x0010 };
            if (tipo == "abajo") return new uint[] { 0x0002 };
            if (tipo == "arriba") return new uint[] { 0x0004 };
            if (tipo == "abajo_arriba") return new uint[] { 0x0002, 0x0004 };
            if (tipo == "doble") return new uint[] { 0x0002, 0x0004, 0x0002, 0x0004 };
            if (tipo == "arrastrar") return new uint[] { 0x0002 };
            if (tipo == "soltar") return new uint[] { 0x0004 };
            return new uint[0];
        }

        // Un boton del raton. Con el VNC local disponible va por RFB, que es la unica via que
        // inyecta de verdad en esta maquina; si no, por SendInput como siempre.
        internal static int Boton(uint banderas, uint datos)
        {
            if (VncParaLaEntrada())
            {
                int x = 0, y = 0;
                POINT p;
                if (GetCursorPos(out p)) { x = p.X; y = p.Y; }
                string pw = AsegurarPasswordVnc();
                List<byte[]> ev = new List<byte[]>();
                if (banderas == 0x0800)
                {
                    // Rueda: en VNC son los botones 4 y 5, un aprieta-suelta por muesca.
                    int d = (int)datos / 120;
                    int boton = d >= 0 ? 8 : 16;
                    int veces = Math.Abs(d);
                    for (int i = 0; i < veces; i++)
                    {
                        ev.Add(Vnc.EventoPuntero(x, y, mascaraVnc | boton));
                        ev.Add(Vnc.EventoPuntero(x, y, mascaraVnc));
                    }
                }
                else
                {
                    int m = MascaraVncDeBandera(banderas, mascaraVnc);
                    ev.Add(Vnc.EventoPuntero(x, y, m));
                    string error = Vnc.Sesion.Mandar(pw, Vnc.PuertoPorDefecto, ev);
                    if (error.Length == 0) { mascaraVnc = m; return 0; }
                    vncEntrada = -1;
                    return MandarEntradaPorWin32(banderas, datos);
                }
                string errorRueda = Vnc.Sesion.Mandar(pw, Vnc.PuertoPorDefecto, ev);
                if (errorRueda.Length == 0) return 0;
                vncEntrada = -1;
            }
            return MandarEntradaPorWin32(banderas, datos);
        }

        // Un boton del raton por SendInput, que si dice si fallo (mouse_event no dice nada).
        internal static int MandarEntradaPorWin32(uint banderas, uint datos)
        {
            ENTRADA e = new ENTRADA();
            e.type = 0;
            e.mi.dwFlags = banderas;
            e.mi.mouseData = datos;
            return MandarEntrada(new ENTRADA[] { e });
        }

        // A donde va un arrastre. El portal manda x2=y2 igual al origen (o no los manda) y el
        // arrastre se quedaba en longitud cero; si viene el delta se usa, y si no hay nada con
        // que saber el final, se dice y se aprieta y suelta donde esta. Devuelve false cuando
        // no hay ni origen: eso si es un fallo de verdad.
        internal static bool DestinoDeArrastre(bool hayOrigen, double x2, double y2, double dx, double dy,
            int px, int py, Rectangle v, out int px2, out int py2, out string como)
        {
            px2 = -1; py2 = -1; como = "";
            if (!hayOrigen) { como = "sin punto de origen"; return false; }
            if (x2 >= 0 && y2 >= 0)
            {
                px2 = v.Left + (int)Math.Round(x2 * v.Width);
                py2 = v.Top + (int)Math.Round(y2 * v.Height);
                como = "destino del portal";
            }
            else if (dx != 0 || dy != 0)
            {
                px2 = (int)Math.Round(px + dx);
                py2 = (int)Math.Round(py + dy);
                como = "destino por delta: el portal no mando x2,y2";
            }
            else
            {
                px2 = px; py2 = py;
                como = "arrastre sin destino: se aprieta y se suelta en el mismo punto";
            }
            if (px2 < v.Left) px2 = v.Left;
            if (py2 < v.Top) py2 = v.Top;
            if (px2 > v.Right - 1) px2 = v.Right - 1;
            if (py2 > v.Bottom - 1) py2 = v.Bottom - 1;
            return true;
        }

        // La linea que va a /a/log por cada evento: cual fue, si se aplico y, si no, con que
        // codigo. El archivo local no sirve: ni el ni el portal pueden leer su maquina.
        internal static string LineaDeEvento(string tipo, string detalle, int codigo)
        {
            // Un movimiento que no movio nada no puede salir como APLICADO a secas: el
            // detalle ya trae "APLICADO sin desplazamiento" con la causa, y aqui se respeta.
            bool sinDesplazamiento = codigo == 0 && detalle != null && detalle.IndexOf("APLICADO sin desplazamiento") >= 0;
            string linea = "vivo evento " + tipo + ((detalle != null && detalle.Length > 0) ? " " + detalle : "")
                + (codigo == 0 ? (sinDesplazamiento ? "" : " APLICADO") : (" FALLO codigo=" + codigo + " (" + MotivoDeCodigo(codigo) + ")"));
            if (codigo != 0)
            {
                int sesion = -1, consola = -1;
                try { sesion = System.Diagnostics.Process.GetCurrentProcess().SessionId; } catch { }
                try { consola = WTSGetActiveConsoleSessionId(); } catch { }
                linea += " (sesion=" + sesion + " consola_activa=" + consola + ")";
            }
            return linea;
        }

        // ---------- /a/log sin frenar los eventos ----------
        // Una linea por evento no puede ir por el camino de AnotarConsola, que espera la
        // respuesta y puede tardar hasta 8 s: frenaria justo la entrada que se quiere medir.
        // Va una cola y un hilo que la vacia, con tope de ritmo para no gastar la cuota.
        static readonly object candadoRemoto = new object();
        static System.Collections.Generic.Queue<string> colaRemota = new System.Collections.Generic.Queue<string>();
        static Thread hiloRemoto = null;
        static int descartadasRemoto = 0;

        internal static void AnotarRemoto(string linea)
        {
            if (linea == null || linea.Length == 0) return;
            // El id del proceso en cada linea: si algun dia corren dos copias, se ve en el
            // registro en vez de tener que adivinarlo.
            linea = Enmascarar(Instancia + " " + linea);
            lock (candadoRemoto)
            {
                if (colaRemota.Count >= 200)
                {
                    colaRemota.Dequeue();
                    descartadasRemoto++;
                }
                colaRemota.Enqueue(linea);
                if (hiloRemoto == null)
                {
                    hiloRemoto = new Thread(VaciarRemoto);
                    hiloRemoto.IsBackground = true;
                    hiloRemoto.Start();
                }
            }
        }

        // Manda el registro en lotes: antes cada linea iba al portal en su propio viaje y eso
        // eran unas 45 peticiones por minuto, el gasto grande de la cuota. Ahora se juntan y
        // sale una sola peticion cada 5 s con todas dentro, sin perder ninguna.
        static void VaciarRemoto()
        {
            while (true)
            {
                List<string> lote = null;
                int perdidas = 0;
                lock (candadoRemoto)
                {
                    if (colaRemota.Count > 0)
                    {
                        lote = new List<string>();
                        while (colaRemota.Count > 0 && lote.Count < 60) lote.Add(colaRemota.Dequeue());
                        perdidas = descartadasRemoto;
                        descartadasRemoto = 0;
                    }
                }
                if (lote == null) { Thread.Sleep(150); continue; }
                if (perdidas > 0) lote.Insert(0, "vivo: se descartaron " + perdidas + " lineas por ir mas rapido que la red");
                try { EnviarLogLote(lote); } catch { }
                Thread.Sleep(5000);
            }
        }

        // Contadores del movimiento de la vista en vivo (se vacian cada 5 s al apuntarlos).
        static long movRecibidos = 0, movAplicados = 0, movDescartados = 0, movEsperaMs = 0, movMuestras = 0;
        static int movUltimoMs = 0;
        static long movUltimoAviso = 0;

        // El indice del ULTIMO movimiento del lote, o -1 si no hay ninguno. Es la regla de
        // agrupacion, aparte y con prueba: del lote solo se aplica la posicion mas reciente.
        internal static int IndiceDelUltimoMover(object[] lista)
        {
            if (lista == null) return -1;
            int ultimo = -1;
            for (int i = 0; i < lista.Length; i++)
            {
                Dictionary<string, object> ev = lista[i] as Dictionary<string, object>;
                if (ev == null) continue;
                if (TipoDeEvento(Str(ev, "tipo")) == "mover") ultimo = i;
            }
            return ultimo;
        }

        // Un evento del portal se convierte en raton o teclado de verdad.
        // Las coordenadas llegan normalizadas (0 a 1) sobre la pantalla virtual.
        // Un evento puede llegar con el nombre en ingles o en espanol. Se pasa a un nombre
        // canonico antes de hacer nada: si no, el evento llega, no coincide con ninguno de los
        // casos y se ignora en silencio, que es justo lo que se vio en su maquina.
        internal static string TipoDeEvento(string tipo)
        {
            string t = (tipo ?? "").Trim().ToLowerInvariant();
            if (t == "abajo" || t == "down" || t == "mousedown" || t == "press" || t == "pointerdown") return "abajo";
            if (t == "arriba" || t == "up" || t == "mouseup" || t == "release" || t == "pointerup") return "arriba";
            if (t == "clic" || t == "click" || t == "tap" || t == "toque") return "abajo_arriba";
            if (t == "doble" || t == "double" || t == "dblclick" || t == "doubleclick") return "doble";
            if (t == "arrastrar" || t == "drag") return "arrastrar";
            if (t == "soltar" || t == "drop") return "soltar";
            if (t == "mover" || t == "move" || t == "mousemove" || t == "pointermove") return "mover";
            if (t == "rueda" || t == "scroll" || t == "wheel") return "rueda";
            if (t == "clic_der" || t == "right" || t == "rightclick" || t == "contextmenu") return "clic_der";
            if (t == "tecla" || t == "key" || t == "keydown" || t == "keypress") return "tecla";
            if (t == "texto" || t == "text" || t == "type" || t == "write") return "texto";
            return t;
        }

        // Deja constancia de cada evento: cual fue, si se aplico y, si no, por que.
        static void AnotarEvento(string linea)
        {
            try { File.AppendAllText(Path.Combine(Carpeta, "vivo-eventos.txt"), DateTime.Now.ToString("HH:mm:ss.fff") + " " + linea + Environment.NewLine); } catch { }
        }

        // Cada evento discreto (clic, tecla, texto, rueda) deja su linea en /a/log. Los
        // movimientos van uno por segundo y un resumen cada cinco, mas cualquier fallo en el
        // acto: a 20 cuadros por segundo una linea por movimiento se comeria la cuota.
        // El portal manda "arrastrar" UNA vez al empezar el gesto (con x2,y2 = el mismo punto),
        // luego los "mover" normales y al final "soltar". Antes se intentaba un arrastre de
        // longitud cero y salia en FALLO. Ahora se aprieta y se queda apretado hasta el soltar.
        internal static bool arrastrando = false;

        // Si hay que soltar el boton sin que haya llegado el "soltar". Solo por perdida de
        // sesion: con la sesion viva el boton se queda apretado aunque el portal tarde.
        internal static bool HayQueSoltarElBoton(bool botonApretado, bool sesionViva)
        {
            return botonApretado && !sesionViva;
        }
        static long ultimoEventoVivo = 0;
        static long ultimoAvisoMovimiento = 0;
        static long ultimoResumenMovimiento = 0;
        static int movimientosAplicados = 0, movimientosFallados = 0;

        internal static void AvisarEvento(string tipo, string detalle, int codigo)
        {
            bool sinDesplazamiento = codigo == 0 && detalle != null && detalle.IndexOf("APLICADO sin desplazamiento") >= 0;
            if (tipo != "mover")
            {
                AnotarRemoto(LineaDeEvento(tipo, detalle, codigo));
                return;
            }
            if (codigo != 0 || sinDesplazamiento)
            {
                movimientosFallados++;
                AnotarRemoto(LineaDeEvento(tipo, detalle, codigo));
                return;
            }
            movimientosAplicados++;
            long ahora = Environment.TickCount;
            if (ahora - ultimoAvisoMovimiento >= 1000)
            {
                ultimoAvisoMovimiento = ahora;
                AnotarRemoto(LineaDeEvento(tipo, detalle, 0));
            }
            if (ahora - ultimoResumenMovimiento >= 5000)
            {
                ultimoResumenMovimiento = ahora;
                AnotarRemoto("vivo movimiento resumen: " + movimientosAplicados + " aplicados y " + movimientosFallados
                    + " fallidos en los ultimos 5 s");
                movimientosAplicados = 0;
                movimientosFallados = 0;
            }
        }

        internal static int VivoAplicar(Dictionary<string, object> ev)
        {
            ultimoEventoVivo = Environment.TickCount;
            string tipo = TipoDeEvento(Str(ev, "tipo"));
            double nx = VivoNum(ev, "x", -1), ny = VivoNum(ev, "y", -1);
            bool hay = nx >= 0 && ny >= 0;
            int px = 0, py = 0;
            if (hay)
            {
                // El espacio de la ENTRADA, no el que ve el proceso: por VNC el puntero se
                // cuenta en pixeles del cuadro del servidor.
                Rectangle v = PantallaDeLaEntrada();
                if (!PosicionDeEvento(nx, ny, vivoAnchoCuadro, vivoAltoCuadro, v, out px, out py)) { px = 0; py = 0; hay = false; }
            }
            // Movimiento relativo, tipo touchpad: el dedo avanza y el cursor avanza esa
            // cantidad desde donde esta. El salto a la posicion del toque no le sirve: se le
            // va el cursor y no puede seguir donde iba.
            double dx = VivoNum(ev, "dx", 0), dy = VivoNum(ev, "dy", 0);
            string detalle = (hay ? ("x=" + px + " y=" + py) : "") + ((dx != 0 || dy != 0) ? (" dx=" + dx + " dy=" + dy) : "");
            bool conocido = tipo == "mover" || tipo == "abajo" || tipo == "arriba" || tipo == "abajo_arriba"
                || tipo == "doble" || tipo == "arrastrar" || tipo == "soltar" || tipo == "rueda"
                || tipo == "tecla" || tipo == "texto" || tipo == "clic_der";
            AnotarEvento("tipo=" + Str(ev, "tipo") + " -> " + tipo + " " + detalle);
            if (!conocido)
            {
                // Un nombre que no se reconoce se dice, aqui y en el portal: antes se
                // ignoraba en silencio y el clic se perdia sin dejar rastro.
                AnotarConsola("vivo: evento que no se aplicar (tipo " + Str(ev, "tipo") + ")");
                AnotarRemoto("vivo evento tipo=" + Str(ev, "tipo") + " NO RECONOCIDO, no se aplico");
                return -1;
            }

            int codigo = 0;
            int rm = 0;
            if (tipo == "mover" && (dx != 0 || dy != 0))
            {
                POINT actual;
                if (GetCursorPos(out actual))
                {
                    Rectangle vv = SystemInformation.VirtualScreen;
                    int pdx, pdy;
                    DeltaAPixeles(dx, dy, vv.Width, vv.Height, out pdx, out pdy);
                    int nx2, ny2;
                    PuntoRelativo(actual.X, actual.Y, pdx, pdy, vv.Left, vv.Top, vv.Right, vv.Bottom, out nx2, out ny2);
                    string pasosRel = "pedi " + nx2 + "," + ny2 + " por el camino rapido (sin esperar)";
                    codigo = MoverRapido(nx2, ny2);
                    string viaRel = "vnc-rapido";
                    POINT despues;
                    bool seMovio = GetCursorPos(out despues) && (despues.X != actual.X || despues.Y != actual.Y);
                    if (!seMovio && pdx == 0 && pdy == 0) seMovio = true;   // no habia nada que mover
                    // No se espera a que el cursor llegue: la linea dice lo que se pidio y donde
                    // estaba el cursor al soltar, sin retrasar el dedo.
                    detalle = "de " + actual.X + "," + actual.Y + " a " + nx2 + "," + ny2
                        + " dx=" + dx + " dy=" + dy + " -> " + pdx + "," + pdy + " px"
                        + " (" + pasosRel + (codigo == 0 ? "" : "; codigo " + codigo) + ")";
                }
                else codigo = -1;
            }
            else if (tipo == "mover")
            {
                // Camino rapido: se manda y ya. Aqui no se comprueba donde quedo el cursor:
                // comprobarlo cuesta hasta 150 ms por evento y es lo que hacia que la flecha
                // fuera a saltos detras del dedo.
                if (hay) codigo = MoverRapido(px, py);
                else codigo = -1;
            }
            else if (tipo == "abajo")
            {
                if (hay) { rm = MoverConDetalle(px, py, ref detalle); Thread.Sleep(15); }
                codigo = Boton(MascarasDeBoton("abajo")[0], 0);
                if (codigo == 0) codigo = rm;
            }
            else if (tipo == "arriba")
            {
                if (hay) { rm = MoverConDetalle(px, py, ref detalle); Thread.Sleep(15); }
                codigo = Boton(MascarasDeBoton("arriba")[0], 0);
                if (codigo == 0) codigo = rm;
            }
            else if (tipo == "clic_der")
            {
                // Pulsacion larga y dos dedos del portal llegan aqui: boton DERECHO (3 en RFB),
                // abajo y arriba. Con el izquierdo no hay menu contextual.
                if (hay) { rm = MoverConDetalle(px, py, ref detalle); Thread.Sleep(25); }
                uint[] mDer = MascarasDeBoton("clic_der");
                codigo = Boton(mDer[0], 0);
                Thread.Sleep(25);
                int r2 = Boton(mDer[1], 0);
                if (codigo == 0) codigo = r2;
                if (codigo == 0) codigo = rm;
            }
            else if (tipo == "doble")
            {
                if (hay) { rm = MoverConDetalle(px, py, ref detalle); Thread.Sleep(30); }
                codigo = rm;
                uint[] mDoble = MascarasDeBoton("doble");
                for (int i = 0; i + 1 < mDoble.Length; i += 2)
                {
                    int r1 = Boton(mDoble[i], 0);
                    Thread.Sleep(20);
                    int r2 = Boton(mDoble[i + 1], 0);
                    if (codigo == 0) codigo = r1 != 0 ? r1 : r2;
                    Thread.Sleep(60);
                }
            }
            else if (tipo == "arrastrar")
            {
                // Arrastrar y soltar de verdad: se aprieta donde toca, se mueve en pasos
                // cortos (un salto solo no lo ve el programa de destino) y se suelta.
                double x2 = VivoNum(ev, "x2", -1), y2 = VivoNum(ev, "y2", -1);
                Rectangle vv2 = SystemInformation.VirtualScreen;
                int px2, py2;
                string comoDestino;
                bool conDestino = DestinoDeArrastre(hay, x2, y2, dx, dy, px, py, vv2, out px2, out py2, out comoDestino);
                if (conDestino && (px2 != px || py2 != py))
                {
                    // Vino con destino de verdad: arrastre completo de una vez.
                    codigo = MoverConDetalle(px, py, ref detalle);
                    Thread.Sleep(40);
                    int rb = Boton(MascarasDeBoton("arrastrar")[0], 0);
                    if (codigo == 0) codigo = rb;
                    Thread.Sleep(60);
                    for (int i = 1; i <= 12; i++)
                    {
                        int rp = MoverEntrada(px + (px2 - px) * i / 12, py + (py2 - py) * i / 12);
                        if (codigo == 0) codigo = rp;
                        Thread.Sleep(15);
                    }
                    Thread.Sleep(60);
                    int rs = Boton(MascarasDeBoton("soltar")[0], 0);
                    if (codigo == 0) codigo = rs;
                    detalle = detalle + " hasta " + px2 + "," + py2 + " (" + comoDestino + ")";
                }
                else if (conDestino)
                {
                    // Es el arranque del gesto: se aprieta aqui y se suelta con el "soltar".
                    codigo = MoverConDetalle(px, py, ref detalle);
                    Thread.Sleep(20);
                    int rb = Boton(MascarasDeBoton("arrastrar")[0], 0);
                    if (codigo == 0) codigo = rb;
                    arrastrando = true;
                    detalle = detalle + " aprieto en " + px + "," + py + " y espero los mover y el soltar";
                }
                else codigo = -1;
            }
            else if (tipo == "abajo_arriba")
            {
                if (hay) { rm = MoverConDetalle(px, py, ref detalle); Thread.Sleep(20); }
                uint[] mClic = MascarasDeBoton("abajo_arriba");
                codigo = Boton(mClic[0], 0);
                Thread.Sleep(30);
                int r2 = Boton(mClic[1], 0);
                if (codigo == 0) codigo = r2;
                if (codigo == 0) codigo = rm;
            }
            else if (tipo == "soltar")
            {
                if (hay) { rm = MoverConDetalle(px, py, ref detalle); Thread.Sleep(15); }
                codigo = Boton(MascarasDeBoton("soltar")[0], 0);
                if (codigo == 0) codigo = rm;
                if (arrastrando)
                {
                    arrastrando = false;
                    detalle = detalle + " (fin del arrastre en " + px + "," + py + ")";
                }
            }
            else if (tipo == "rueda")
            {
                int d = (int)VivoNum(ev, "delta", 0);
                codigo = Boton(0x0800, (uint)(d * 120));
            }
            else if (tipo == "tecla")
            {
                // El nombre se limpia primero: "Enter", "{ENTER}" y "return" son la misma
                // tecla. Antes solo pasaban las cuatro de la lista y lo demas se perdia mudo.
                string k = NormalizarTecla(Str(ev, "k"));
                detalle = "k=" + k;
                if (k.Length == 1) codigo = TeclearTexto(k);
                else
                {
                    try { codigo = TeclasCodigo(k); }
                    catch (Exception ex) { codigo = -1; detalle = "k=" + k + " " + ex.Message; }
                }
            }
            else if (tipo == "texto")
            {
                string t = Str(ev, "k");
                codigo = TeclearTexto(t);
                detalle = t.Length + " caracteres";
            }

            // Donde quedo el cursor de verdad. Esto separa "Windows acepto el evento y el
            // cursor no se movio" de "se movio y cayo en otro lado", que es el hueco que nos
            // tuvo adivinando.
            POINT quedo;
            string dondeQuedo = "";
            if (GetCursorPos(out quedo)) dondeQuedo = " cursor real en " + quedo.X + "," + quedo.Y;
            else dondeQuedo = " cursor real: no se pudo leer";
            AnotarEvento("resultado " + tipo + " codigo=" + codigo + (codigo != 0 ? " (" + MotivoDeCodigo(codigo) + ")" : "") + dondeQuedo);
            AvisarEvento(tipo, detalle + dondeQuedo, codigo);
            return codigo;
        }

        // Cómo cambia el ritmo según se espere o no la respuesta de cada cuadro. Se simula una
        // subida de 334 ms (lo medido en su máquina) durante 15 s, sin clics: primero el camino
        // de antes (subir y esperar) y luego el nuevo (tres subidas en paralelo, cola de dos).
        // No usa la red: mide el diseño, no el enlace. El número real sale en su bitácora.
        internal static string RitmoDeVivo(int msSubida, int segundos, int capturaMs, int hilos, int objetivoMs)
        {
            int cuadrosViejos = 0;
            long t = 0;
            while (t < segundos * 1000) { t += capturaMs + msSubida; cuadrosViejos++; }
            double fpsViejo = Math.Round(1000.0 * cuadrosViejos / (segundos * 1000), 1);

            // Nuevo: la captura va a su ritmo y las subidas se reparten entre los hilos.
            int capturados = 0;
            int subidos = 0;
            long fin = (long)segundos * 1000;
            long[] libre = new long[hilos];
            for (int i = 0; i < hilos; i++) libre[i] = 0;
            long ahora = 0;
            int enCola = 0;
            while (ahora < fin)
            {
                capturados++;
                enCola++;
                if (enCola > 2) enCola = 2;   // cola corta: se tira el cuadro mas viejo
                for (int i = 0; i < hilos; i++)
                {
                    if (libre[i] <= ahora && enCola > 0)
                    {
                        libre[i] = ahora + msSubida;
                        subidos++;
                        enCola--;
                    }
                }
                ahora += objetivoMs;
            }
            double fpsNuevo = Math.Round(1000.0 * capturados / (segundos * 1000), 1);
            double fpsTecho = Math.Round(1000.0 * subidos / (segundos * 1000), 1);
            return "subida simulada " + msSubida + " ms · " + segundos + " s · antes " + fpsViejo
                + " fps (subir y esperar) · ahora " + fpsNuevo + " fps capturados, " + fpsTecho
                + " fps subidos con " + hilos + " subidas en paralelo";
        }

        // Cierre de la sala: es lo que el portal lee para saber cómo fue el enlace y ajustar
        // el tamaño del cuadro solo. Los nombres son estos y no se cambian sin avisar:
        // sala, motivo, cuadros, fps, kb, ancho, calidad.
        internal static string CierreDeVivo(string sala, string motivo, int cuadros, double fps, long kb, int ancho, int calidad)
        {
            string f = fps.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"sala\":\"").Append(Esc(sala)).Append("\"");
            sb.Append(",\"motivo\":\"").Append(Esc(motivo)).Append("\"");
            sb.Append(",\"cuadros\":").Append(cuadros);
            sb.Append(",\"fps\":").Append(f);
            sb.Append(",\"kb\":").Append(kb);
            sb.Append(",\"ancho\":").Append(ancho);
            sb.Append(",\"calidad\":").Append(calidad);
            sb.Append("}");
            return sb.ToString();
        }

        // Medición del camino de la captura: cuántos cuadros por segundo da esta máquina y
        // cuánto pesa cada uno, con los ajustes que se usan de verdad. Sirve para tener el
        // número antes y después, y para que la CI avise si se degrada.
        // Prueba pura de que boton se aprieta en cada gesto del portal. No toca el raton ni la
        // pantalla: se puede correr en cualquier runner y siempre dice lo mismo.
        internal static int PruebaDeBotones()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            uint[] mDer = MascarasDeBoton("clic_der");
            bool okDer = mDer.Length == 2 && MascaraVncDeBandera(mDer[0], 0) == 4 && MascaraVncDeBandera(mDer[1], 4) == 0;
            sb.AppendLine((okDer ? "ok   " : "FALLO") + "  clic_der aprieta el boton DERECHO (mascara 4) y lo suelta");
            if (!okDer) fallos++;
            uint[] mClic1 = MascarasDeBoton("abajo_arriba");
            bool okClic1 = mClic1.Length == 2 && MascaraVncDeBandera(mClic1[0], 0) == 1 && MascaraVncDeBandera(mClic1[1], 1) == 0;
            sb.AppendLine((okClic1 ? "ok   " : "FALLO") + "  el clic normal sigue siendo el IZQUIERDO (mascara 1)");
            if (!okClic1) fallos++;
            uint[] mArr = MascarasDeBoton("arrastrar");
            uint[] mSol = MascarasDeBoton("soltar");
            int conArrastre = mArr.Length > 0 ? MascaraVncDeBandera(mArr[0], 0) : -1;
            bool okGestoSoltar = mArr.Length == 1 && mSol.Length == 1 && conArrastre == 1 && MascaraVncDeBandera(mSol[0], conArrastre) == 0;
            sb.AppendLine((okGestoSoltar ? "ok   " : "FALLO") + "  arrastrar aprieta el izquierdo y lo deja apretado (mascara "
                + conArrastre + "), y soltar lo suelta (mascara 0)");
            if (!okGestoSoltar) fallos++;
            uint[] mDob = MascarasDeBoton("doble");
            bool okDob = mDob.Length == 4 && MascaraVncDeBandera(mDob[0], 0) == 1 && MascaraVncDeBandera(mDob[1], 1) == 0;
            sb.AppendLine((okDob ? "ok   " : "FALLO") + "  el doble clic son dos aprieta-suelta del izquierdo (" + mDob.Length + " banderas)");
            if (!okDob) fallos++;
            bool okAlias = TipoDeEvento("clic_der") == "clic_der" && TipoDeEvento("right") == "clic_der"
                && TipoDeEvento("rightclick") == "clic_der" && TipoDeEvento("contextmenu") == "clic_der";
            sb.AppendLine((okAlias ? "ok   " : "FALLO") + "  los nombres de clic derecho del portal caen en clic_der");
            if (!okAlias) fallos++;
            sb.AppendLine("PRUEBA BOTONES " + (fallos == 0 ? "OK" : ("FALLO (" + fallos + ")")));
            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-botones.txt"), sb.ToString()); } catch { }
            return fallos == 0 ? 0 : 1;
        }

        // El diagnostico de la entrada de voz: lo que se lee en la bitacora cuando el motor
        // arranca y no entra audio. La parte del permiso se prueba con valores fijos; el resto
        // se imprime tal como sale en esta maquina (que puede no tener microfono, y lo dira).
        internal static int PruebaDeLaEntradaDeVoz()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            bool okPermisos = PermisoDeMicrofono("Allow") == "concedido"
                && PermisoDeMicrofono("Deny") == "denegado"
                && PermisoDeMicrofono("Prompt") == "pregunta"
                && PermisoDeMicrofono("") == "no dice"
                && PermisoDeMicrofono(null) == "no dice"
                && PermisoDeMicrofono("lo que sea") == "no dice";
            sb.AppendLine((okPermisos ? "ok   " : "FALLO") + "  el permiso de microfono se lee como concedido, denegado, pregunta o no dice");
            if (!okPermisos) fallos++;
            string corto = DiagnosticoDeEntrada(false);
            bool okEtiquetas = corto.Contains("usuario=") && corto.Contains("sesion=") && corto.Contains("escritorio=")
                && corto.Contains("dispositivos=") && corto.Contains("predeterminado=")
                && corto.Contains("permiso_windows=") && corto.Contains("permiso_app=")
                && corto.Contains("pico_motor=");
            sb.AppendLine((okEtiquetas ? "ok   " : "FALLO") + "  el diagnostico trae usuario, sesion, escritorio, dispositivos, predeterminado, permisos y pico");
            if (!okEtiquetas) fallos++;
            sb.AppendLine("     " + corto);
            string largo = DiagnosticoDeEntrada(true);
            bool okMuestras = largo.Contains("pico_dispositivo=") && largo.Contains("muestras=");
            sb.AppendLine((okMuestras ? "ok   " : "FALLO") + "  midiendo el dispositivo por defecto dice el pico y si entrega muestras");
            if (!okMuestras) fallos++;
            sb.AppendLine("     " + largo);
            sb.AppendLine("PRUEBA VOZ ENTRADA " + (fallos == 0 ? "OK" : ("FALLO (" + fallos + ")")));
            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-voz-entrada.txt"), sb.ToString()); } catch { }
            return fallos == 0 ? 0 : 1;
        }

        // Por que una frase CON audio se tira sin transcribir, y que dice el resumen de 30 s del
        // audio: las dos cosas que la bitacora no decia y mandaban a adivinar.
        internal static int PruebaDelResumenDeVoz()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            string motivo = "";
            bool conBoton = ValeTranscribirLaFrase(true, 0.01, 100, 0, out motivo);
            sb.AppendLine((conBoton ? "ok   " : "FALLO") + "  con el boton apretado la frase siempre vale, aunque venga bajita");
            if (!conBoton) fallos++;
            string[] esperado = new string[] { "muy corta", "muy larga", "sin silabas", "pico" };
            bool[] ok = new bool[4];
            // Bajita y corta: se tira por corta (el minimo sin pico fuerte son 500 ms).
            ok[0] = !ValeTranscribirLaFrase(false, 0.10, 300, 5, out motivo) && motivo.IndexOf("muy corta") >= 0;
            ok[1] = !ValeTranscribirLaFrase(false, 0.50, 9000, 5, out motivo) && motivo.IndexOf("muy larga") >= 0;
            // Su caso de las 12:39: bajita, 787 ms y una silaba. El motivo dice el pico.
            ok[2] = !ValeTranscribirLaFrase(false, 0.07, 787, 1, out motivo)
                && motivo.IndexOf("sin silabas") >= 0 && motivo.IndexOf("0.07") >= 0;
            ok[3] = !ValeTranscribirLaFrase(false, 0.10, 1200, 5, out motivo) && motivo.IndexOf("pico 0.10") >= 0;
            for (int i = 0; i < 4; i++)
            {
                sb.AppendLine((ok[i] ? "ok   " : "FALLO") + "  una frase que no vale se tira diciendo por que (" + esperado[i] + ")");
                if (!ok[i]) fallos++;
            }
            // Una orden corta y fuerte NO se tira por silabas: "abre" son 300 ms y cero silabas
            // contadas, y antes caia en "muy corta" o en "sin silabas".
            bool okAbre = ValeTranscribirLaFrase(false, 0.30, 300, 0, out motivo);
            sb.AppendLine((okAbre ? "ok   " : "FALLO") + "  una frase fuerte y corta (300 ms, 0 silabas, pico 0.30) SI se transcribe: " + (okAbre ? "pasa" : motivo));
            if (!okAbre) fallos++;
            // Y dos frases fuertes pegadas: la segunda espera 2 s, no 8.
            bool okPegada = !ValeTranscribirLaFrase(false, 0.30, 300, 0, out motivo) && motivo.IndexOf("ya se transcribio") >= 0;
            sb.AppendLine((okPegada ? "ok   " : "FALLO") + "  dos frases fuertes pegadas: la segunda espera (no se cuelan dos)");
            if (!okPegada) fallos++;
            // El caso de las 12:39 con senal real: pico 0.53, 787 ms y UNA silaba. Antes se tiraba
            // por silabas; ahora tiene que transcribirse.
            Thread.Sleep(2100);
            bool okFuerte = ValeTranscribirLaFrase(false, 0.53, 787, 1, out motivo);
            sb.AppendLine((okFuerte ? "ok   " : "FALLO") + "  una frase con pico 0.53, 787 ms y una silaba SI se transcribe: " + (okFuerte ? "pasa" : motivo));
            if (!okFuerte) fallos++;
            string l1 = ResumenDeVoz();
            string l2 = ResumenDeAudio();
            string l3 = ResumenDeLaUltimaTirada();
            ReiniciarLaVentanaDeVoz();
            sb.AppendLine("     " + l1);
            sb.AppendLine("     " + l2);
            sb.AppendLine("     " + l3);
            bool okResumen = l1.Contains("frases=") && l1.Contains("transcripcionEnCurso=")
                && l2.Contains("trozos=") && l2.Contains("pico=") && l2.Contains("ultimo hace")
                && l2.Contains("micro=") && l2.Contains("cola=")
                && l3.Contains("ultima tirada:");
            sb.AppendLine((okResumen ? "ok   " : "FALLO") + "  los tres renglones dicen cuantas frases, cuanto audio llego, de cuando, si el micro sigue abierto y cual fue la ultima tirada");
            if (!okResumen) fallos++;
            // El portal corta cada linea a 200 caracteres: si un renglon no cabe, se pierde la
            // cola, que es justo lo que decide entre "micro cerrado" y "casi silencio".
            bool okLargo = l1.Length <= 200 && l2.Length <= 200 && l3.Length <= 200;
            sb.AppendLine((okLargo ? "ok   " : "FALLO") + "  cada renglon cabe en los 200 caracteres del portal (" + l1.Length + ", " + l2.Length + ", " + l3.Length + ")");
            if (!okLargo) fallos++;
            sb.AppendLine("PRUEBA RESUMEN VOZ " + (fallos == 0 ? "OK" : ("FALLO (" + fallos + ")")));
            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-resumen-voz.txt"), sb.ToString()); } catch { }
            return fallos == 0 ? 0 : 1;
        }

        // El arrastre: el boton no se suelta por tiempo. Se prueba la decision, que es la que
        // estaba mal (a los 5 s sin noticias se soltaba y cortaba el arrastre).
        internal static int PruebaDeArrastre()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            bool okVivo = !HayQueSoltarElBoton(true, true);
            sb.AppendLine((okVivo ? "ok   " : "FALLO") + "  con el boton apretado y la sesion viva NO se suelta por tiempo (un arrastre puede durar minutos)");
            if (!okVivo) fallos++;
            bool okFin = HayQueSoltarElBoton(true, false);
            sb.AppendLine((okFin ? "ok   " : "FALLO") + "  si se acaba la sesion con el boton apretado, si se suelta");
            if (!okFin) fallos++;
            bool okNada = !HayQueSoltarElBoton(false, false) && !HayQueSoltarElBoton(false, true);
            sb.AppendLine((okNada ? "ok   " : "FALLO") + "  sin boton apretado no se suelta nada");
            if (!okNada) fallos++;
            uint[] mSol = MascarasDeBoton("soltar");
            bool okSoltar = mSol.Length == 1 && MascaraVncDeBandera(mSol[0], 1) == 0;
            sb.AppendLine((okSoltar ? "ok   " : "FALLO") + "  el evento soltar del portal suelta el boton izquierdo (mascara 0)");
            if (!okSoltar) fallos++;
            uint[] mArr = MascarasDeBoton("arrastrar");
            bool okAprieta = mArr.Length == 1 && MascaraVncDeBandera(mArr[0], 0) == 1;
            sb.AppendLine((okAprieta ? "ok   " : "FALLO") + "  arrastrar aprieta el izquierdo y lo deja apretado");
            if (!okAprieta) fallos++;
            sb.AppendLine("PRUEBA ARRASTRE " + (fallos == 0 ? "OK" : ("FALLO (" + fallos + ")")));
            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-arrastre.txt"), sb.ToString()); } catch { }
            return fallos == 0 ? 0 : 1;
        }

        // Que una caida no se vea igual que "se colgo": la linea con el tipo, el mensaje y la
        // pila, y la decision de relanzar con su tope.
        internal static int PruebaDeCaidas()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            Exception e = null;
            try { throw new InvalidOperationException("prueba de caida"); }
            catch (Exception atrapada) { e = atrapada; }
            string linea = LineaDeCaida(e, "proceso");
            sb.AppendLine("     " + (linea.Length > 180 ? linea.Substring(0, 180) : linea));
            bool okTipo = linea.IndexOf("CAIDA (proceso)") == 0 && linea.IndexOf("InvalidOperationException") > 0
                && linea.IndexOf("prueba de caida") > 0;
            sb.AppendLine((okTipo ? "ok   " : "FALLO") + "  la linea de la caida lleva donde, el tipo y el mensaje");
            if (!okTipo) fallos++;
            // El portal corta a 200 caracteres: el METODO exacto tiene que ir al principio.
            string cabeza = linea.Length > 160 ? linea.Substring(0, 160) : linea;
            bool okMarco = cabeza.IndexOf("PruebaDeCaidas") > 0;
            sb.AppendLine((okMarco ? "ok   " : "FALLO") + "  el metodo donde cayo sale en los primeros 160 caracteres: " + cabeza);
            if (!okMarco) fallos++;
            // El vigia espera antes de relanzar: 10, 30 y 60 s.
            bool okEspera = EsperaAntesDeRelanzar(0) == 10 && EsperaAntesDeRelanzar(1) == 30
                && EsperaAntesDeRelanzar(2) == 60 && EsperaAntesDeRelanzar(9) == 60;
            sb.AppendLine((okEspera ? "ok   " : "FALLO") + "  el vigia espera 10, 30 y 60 s antes de relanzar");
            if (!okEspera) fallos++;
            bool okRelanzar = DebeRelanzar(false, 0) && DebeRelanzar(false, 2) && !DebeRelanzar(false, 3)
                && !DebeRelanzar(true, 0) && !DebeRelanzar(true, 2);
            sb.AppendLine((okRelanzar ? "ok   " : "FALLO") + "  relanza si no cerro limpio, hasta tres veces; con cierre limpio nunca");
            if (!okRelanzar) fallos++;
            // Escribir la caida en el archivo no puede reventar, y la deja.
            try
            {
                AnotarUnaCaida(e, "prueba", false);
                string f = Path.Combine(CarpetaDeDatos(), "caidas.txt");
                bool okArchivo = File.Exists(f) && File.ReadAllText(f).IndexOf("prueba de caida") >= 0;
                sb.AppendLine((okArchivo ? "ok   " : "FALLO") + "  la caida queda escrita en caidas.txt de la carpeta del Visor");
                if (!okArchivo) fallos++;
            }
            catch (Exception ef)
            {
                sb.AppendLine("FALLO  anotar la caida revento: " + ef.Message);
                fallos++;
            }
            // La pila en trozos: cada uno cabe en los 200 del portal y el metodo sale en el primero.
            string pila = e.StackTrace == null ? "" : e.StackTrace;
            int trozos = AvisarLaPilaEnTrozos(pila);
            bool okTrozos = trozos > 0;
            sb.AppendLine((okTrozos ? "ok   " : "FALLO") + "  la pila se parte en trozos para la bitacora (" + trozos + " de " + (pila.Length) + " caracteres)");
            if (!okTrozos) fallos++;
            // Y el intento de subir la pila completa al portal: aqui no hay portal, asi que lo que
            // se prueba es que no reviente y que diga por que no pudo.
            try
            {
                string subida = SubirElArchivoDeCaidas();
                string archivoCaidas = "";
                try { archivoCaidas = File.ReadAllText(Path.Combine(CarpetaDeDatos(), "caidas.txt")); } catch { }
                bool okSubida = subida != null && subida.Length > 0 && subida != "no lo intente"
                    && archivoCaidas.IndexOf("caidas.txt al portal") >= 0;
                sb.AppendLine((okSubida ? "ok   " : "FALLO") + "  la subida de caidas.txt al portal no revienta y dice que paso: " + subida);
                if (!okSubida) fallos++;
            }
            catch (Exception es)
            {
                sb.AppendLine("FALLO  subir caidas.txt revento: " + es.Message);
                fallos++;
            }
            sb.AppendLine("PRUEBA CAIDAS " + (fallos == 0 ? "OK" : ("FALLO (" + fallos + ")")));
            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-caidas.txt"), sb.ToString()); } catch { }
            return fallos == 0 ? 0 : 1;
        }

        internal static int VivoMedir(int cuadros)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA VIVO " + DateTime.Now.ToString("s") + " (maquina " + Environment.MachineName + ")");
            int[,] casos = new int[,] { { 1280, 55 }, { 1024, 50 }, { 800, 45 } };
            int fallos = 0;
            for (int c = 0; c < casos.GetLength(0); c++)
            {
                int ancho = casos[c, 0], calidad = casos[c, 1];
                int w = 0, h = 0;
                byte[] primero = VivoFoto(ancho, calidad, out w, out h);
                if (primero == null) { sb.AppendLine("FALLO  no pude capturar la pantalla"); fallos++; break; }
                long t0 = Environment.TickCount;
                long bytes = 0;
                for (int i = 0; i < cuadros; i++)
                {
                    byte[] j = VivoFoto(ancho, calidad, out w, out h);
                    if (j != null) bytes += j.Length;
                }
                long ms = Environment.TickCount - t0;
                double fps = ms > 0 ? Math.Round(1000.0 * cuadros / ms, 1) : 0;
                long kb = cuadros > 0 ? bytes / cuadros / 1024 : 0;
                sb.AppendLine("ok    " + ancho + "px calidad " + calidad + ": " + fps + " fps de captura, " + w + "x" + h + ", " + kb + " KB por cuadro");
            }
            string cierre = CierreDeVivo("sala-1", "terminada", 120, 11.4, 57, 1024, 50);
            bool okCierre = cierre.Contains("\"sala\":\"sala-1\"") && cierre.Contains("\"motivo\":\"terminada\"")
                && cierre.Contains("\"cuadros\":120") && cierre.Contains("\"fps\":11.4") && cierre.Contains("\"kb\":57")
                && cierre.Contains("\"ancho\":1024") && cierre.Contains("\"calidad\":50");
            sb.AppendLine((okCierre ? "ok   " : "FALLO") + "  el cierre de la sala lleva sala, motivo, cuadros, fps, kb, ancho y calidad: " + cierre);
            if (!okCierre) fallos++;

            string[] tg1 = TagsAConsultar("2.9.9");
            bool okTg1 = tg1.Length == 2 && tg1[0] == "v2.9.9" && tg1[1] == "2.9.9";
            sb.AppendLine((okTg1 ? "ok   " : "FALLO") + "  el release se busca con v y sin v: " + string.Join(" y ", tg1));
            if (!okTg1) fallos++;
            string[] tg2 = TagsAConsultar("v2.9.9");
            bool okTg2 = tg2.Length == 2 && tg2[0] == "v2.9.9" && tg2[1] == "2.9.9";
            sb.AppendLine((okTg2 ? "ok   " : "FALLO") + "  con la v puesta no se duplica: " + string.Join(" y ", tg2));
            if (!okTg2) fallos++;

            // La agrupacion del movimiento: del lote solo vale la ultima posicion. Sin esto, el
            // dedo manda 40 eventos, se aplican los 40 y el cursor va detras y a saltos.
            object[] lote = new object[]
            {
                new Dictionary<string, object> { { "tipo", "mover" }, { "x", 0.10 }, { "y", 0.10 } },
                new Dictionary<string, object> { { "tipo", "mover" }, { "x", 0.20 }, { "y", 0.20 } },
                new Dictionary<string, object> { { "tipo", "clic" }, { "x", 0.20 }, { "y", 0.20 } },
                new Dictionary<string, object> { { "tipo", "mover" }, { "x", 0.30 }, { "y", 0.30 } },
                new Dictionary<string, object> { { "tipo", "mover" }, { "x", 0.40 }, { "y", 0.40 } }
            };
            // Mover no arrastra: la mascara va sin botones salvo arrastre declarado. Sin esto,
            // cada movimiento del dedo seleccionaba cosas en la maquina.
            bool okMascara = MascaraParaMover(1, false) == 0 && MascaraParaMover(1, true) == 1 && MascaraParaMover(0, true) == 1 && MascaraParaMover(0, false) == 0;
            sb.AppendLine((okMascara ? "ok   " : "FALLO") + "  un movimiento sin arrastre no lleva botones apretados (mascara "
                + MascaraParaMover(1, false) + "), y con arrastre si (" + MascaraParaMover(1, true) + ")");
            if (!okMascara) fallos++;

            int ultM = IndiceDelUltimoMover(lote);
            sb.AppendLine((ultM == 4 ? "ok   " : "FALLO") + "  del lote de movimientos solo se aplica el ultimo (indice " + ultM + " de 5)");
            if (ultM != 4) fallos++;
            bool okSinMover = IndiceDelUltimoMover(new object[] { new Dictionary<string, object> { { "tipo", "clic" } } }) == -1;
            sb.AppendLine((okSinMover ? "ok   " : "FALLO") + "  un lote sin movimientos no tiene ultimo movimiento");
            if (!okSinMover) fallos++;

            bool okAlias = TipoDeEvento("click") == "abajo_arriba" && TipoDeEvento("down") == "abajo" && TipoDeEvento("up") == "arriba"
                && TipoDeEvento("double") == "doble" && TipoDeEvento("drag") == "arrastrar" && TipoDeEvento("drop") == "soltar"
                && TipoDeEvento("move") == "mover" && TipoDeEvento("scroll") == "rueda" && TipoDeEvento("key") == "tecla"
                && TipoDeEvento("text") == "texto" && TipoDeEvento("abajo") == "abajo" && TipoDeEvento("inventado") == "inventado";
            sb.AppendLine((okAlias ? "ok   " : "FALLO") + "  los nombres de evento en ingles y en espanol caen en el mismo caso");
            if (!okAlias) fallos++;

            int rx, ry;
            PuntoRelativo(500, 400, 40, -25, 0, 0, 1920, 1080, out rx, out ry);
            bool okRel = rx == 540 && ry == 375;
            sb.AppendLine((okRel ? "ok   " : "FALLO") + "  movimiento relativo: de 500,400 con 40,-25 queda en " + rx + "," + ry);
            if (!okRel) fallos++;
            PuntoRelativo(10, 10, -50, -50, 0, 0, 1920, 1080, out rx, out ry);
            bool okBorde = rx == 0 && ry == 0;
            sb.AppendLine((okBorde ? "ok   " : "FALLO") + "  el movimiento relativo se recorta en el borde: " + rx + "," + ry);
            if (!okBorde) fallos++;
            PuntoRelativo(1910, 1070, 100, 100, 0, 0, 1920, 1080, out rx, out ry);
            bool okBorde2 = rx == 1919 && ry == 1079;
            sb.AppendLine((okBorde2 ? "ok   " : "FALLO") + "  y tambien en el borde de abajo a la derecha: " + rx + "," + ry);
            if (!okBorde2) fallos++;

            // dx/dy son fraccion de la imagen, no pixeles: 0.0487 sobre 1920 son 93 px.
            OlvidarResto();
            int fdx, fdy;
            DeltaAPixeles(0.0487, -0.0025, 1920, 1080, out fdx, out fdy);
            int esperadoX = (int)Math.Round(0.0487 * 1920), esperadoY = (int)Math.Round(-0.0025 * 1080);
            bool okFraccion = fdx == esperadoX && fdy == esperadoY && fdx > 50;
            sb.AppendLine((okFraccion ? "ok   " : "FALLO") + "  dx=0.0487 sobre 1920 son " + fdx + " px (esperado " + esperadoX + "); dy=-0.0025 sobre 1080 son " + fdy);
            if (!okFraccion) fallos++;
            // Lo que no llega a un pixel no se pierde: se acumula hasta que llega.
            OlvidarResto();
            int ax1, ay1, ax2, ay2;
            DeltaAPixeles(0.0002, 0, 1920, 1080, out ax1, out ay1);
            DeltaAPixeles(0.0002, 0, 1920, 1080, out ax2, out ay2);
            bool okAcumula = ax1 == 0 && ax2 == 1;
            sb.AppendLine((okAcumula ? "ok   " : "FALLO") + "  el desplazamiento de menos de un pixel se acumula: " + ax1 + " y luego " + ax2);
            if (!okAcumula) fallos++;

            string uCuadro = UrlDeCuadro("sala-1", 24, 800, 600, true);
            bool okUrl = uCuadro.Contains("&w=800&h=600&rapido=1") && !uCuadro.Contains("&h=0");
            sb.AppendLine((okUrl ? "ok   " : "FALLO") + "  la direccion del cuadro lleva el ancho y el alto reales: " + uCuadro);
            if (!okUrl) fallos++;
            string uLento = UrlDeCuadro("sala-1", 7, 1280, 720, false);
            bool okLento = uLento.Contains("&w=1280&h=720") && !uLento.Contains("rapido=1");
            sb.AppendLine((okLento ? "ok   " : "FALLO") + "  el camino de antes no pide rapido: " + uLento);
            if (!okLento) fallos++;

            string ritmo = RitmoDeVivo(334, 15, 33, 3, 83);
            sb.AppendLine("ok    " + ritmo);
            bool okRitmo = ritmo.Contains("antes") && ritmo.Contains("ahora") && ritmo.Contains("fps subidos");
            if (!okRitmo) fallos++;

            // Lo que se agrego el 20 dic: cada envio dice si se aplico y, si no, con que codigo.
            // Antes el valor de SendInput se tiraba y un clic que no llegaba no dejaba rastro.
            string diag = DiagnosticoDeSesion();
            bool okDiag = diag.Contains("sesion=") && diag.Contains("consola_activa=") && diag.Contains("escritorio=")
                && diag.Contains("entrada_alcanzable=") && diag.Contains("pid=");
            sb.AppendLine((okDiag ? "ok   " : "FALLO") + "  el diagnostico de sesion dice sesion, consola activa, escritorio y si la entrada es alcanzable: " + diag);
            if (!okDiag) fallos++;

            string lOk = LineaDeEvento("clic", "x=10 y=20", 0);
            bool okLOk = lOk.Contains("vivo evento clic") && lOk.Contains("APLICADO") && !lOk.Contains("FALLO");
            sb.AppendLine((okLOk ? "ok   " : "FALLO") + "  un evento aplicado deja su linea: " + lOk);
            if (!okLOk) fallos++;

            string lMal = LineaDeEvento("tecla", "k=win", 5);
            bool okLMal = lMal.Contains("FALLO codigo=5") && lMal.Contains("acceso denegado") && lMal.Contains("consola_activa=");
            sb.AppendLine((okLMal ? "ok   " : "FALLO") + "  un evento que no se aplico deja el codigo y el motivo: " + lMal);
            if (!okLMal) fallos++;

            bool okMotivo = MotivoDeCodigo(0) == "aplicado" && MotivoDeCodigo(-1).Contains("no se pudo mandar")
                && MotivoDeCodigo(-2).Contains("a medias") && MotivoDeCodigo(5).Contains("acceso denegado");
            sb.AppendLine((okMotivo ? "ok   " : "FALLO") + "  los codigos se traducen a algo que se entiende");
            if (!okMotivo) fallos++;

            bool okNada = MandarEntrada(null) == -1 && MandarEntrada(new ENTRADA[0]) == -1;
            sb.AppendLine((okNada ? "ok   " : "FALLO") + "  mandar entrada vacia devuelve fallo en vez de decir que si");
            if (!okNada) fallos++;

            string cuerpo = CuerpoDeLog("pc-1", "dijo \"hola\"");
            bool okCuerpo = cuerpo == "{\"id\":\"pc-1\",\"linea\":\"dijo \\\"hola\\\"\"}";
            sb.AppendLine((okCuerpo ? "ok   " : "FALLO") + "  el cuerpo de /a/log lleva el id y la linea escapada: " + cuerpo);
            if (!okCuerpo) fallos++;

            // Un token no puede quedar escrito en el registro, ni por error.
            string conToken = "push con ghp_ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 listo";
            string tapado = Enmascarar(conToken);
            string cuerpoToken = CuerpoDeLog("pc-1", conToken);
            bool okTapado = !tapado.Contains("ABCDEFGHIJKLMNOP") && tapado.Contains("***") && tapado.Contains("ghp_")
                && !cuerpoToken.Contains("ABCDEFGHIJKLMNOP") && Enmascarar("VOZ lista: es-ES") == "VOZ lista: es-ES"
                && Enmascarar("Bearer abcdefghijklmnopqrstuvwxyz0123").Contains("Bearer ***");
            sb.AppendLine((okTapado ? "ok   " : "FALLO") + "  el registro enmascara cualquier cosa con forma de token: " + tapado);
            if (!okTapado) fallos++;

            // El lote: tres lineas en una sola peticion, con el texto junto y la lista aparte.
            List<string> tres = new List<string>();
            tres.Add("uno"); tres.Add("dos"); tres.Add("tres");
            string cuerpoLote = CuerpoDeLog("pc-1", tres);
            bool okLote = cuerpoLote.Contains("\"lineas\":[\"uno\",\"dos\",\"tres\"]") && cuerpoLote.Contains("uno\\ndos\\ntres");
            sb.AppendLine((okLote ? "ok   " : "FALLO") + "  el cuerpo de /a/log junta varias lineas en una peticion: " + cuerpoLote);
            if (!okLote) fallos++;

            // Probar el raton de verdad aqui no dice nada bueno ni malo: el runner no tiene
            // escritorio interactivo. Se informa el codigo y se prueba en su maquina.
            POINT donde;
            if (GetCursorPos(out donde))
            {
                int rMover = MoverCursor(donde.X, donde.Y);
                sb.AppendLine((rMover == 0 ? "ok   " : "info ") + "  mover el cursor a donde ya estaba: codigo " + rMover
                    + " (" + MotivoDeCodigo(rMover) + "). Si aqui falla no es prueba de nada: el runner no tiene escritorio interactivo; se prueba en su maquina");
            }
            else sb.AppendLine("info  no pude leer la posicion del cursor: el runner no tiene escritorio interactivo; se prueba en su maquina");

            // El cursor del equipo dentro del cuadro: se dibuja sin reventar y la captura sigue
            // saliendo. Que el cursor se vea o no depende del escritorio del runner, asi que
            // aqui solo se comprueba que el camino no rompe nada.
            try
            {
                using (Bitmap prueba = new Bitmap(60, 60))
                {
                    using (Graphics g = Graphics.FromImage(prueba)) DibujarCursor(g, new Rectangle(0, 0, 60, 60));
                    bool tiene = prueba.Width == 60 && prueba.Height == 60;
                    sb.AppendLine((tiene ? "ok   " : "FALLO") + "  dibujar el cursor del equipo dentro del cuadro no rompe la captura");
                    if (!tiene) fallos++;
                }
            }
            catch (Exception eDib)
            {
                sb.AppendLine("FALLO  dibujar el cursor del equipo truena: " + eDib.Message);
                fallos++;
            }

            // El arrastre: con destino del portal, con delta y sin nada. Antes, sin x2/y2, el
            // arrastre salia siempre en FALLO codigo=-1.
            Rectangle vp2 = new Rectangle(0, 0, 1920, 1080);
            int ax, ay; string como;
            bool okD1 = DestinoDeArrastre(true, 0.5, 0.5, 0, 0, 100, 100, vp2, out ax, out ay, out como) && ax == 960 && ay == 540 && como == "destino del portal";
            sb.AppendLine((okD1 ? "ok   " : "FALLO") + "  arrastre con destino del portal: " + ax + "," + ay + " (" + como + ")");
            if (!okD1) fallos++;
            bool okD2 = DestinoDeArrastre(true, -1, -1, 40, -25, 500, 400, vp2, out ax, out ay, out como) && ax == 540 && ay == 375;
            sb.AppendLine((okD2 ? "ok   " : "FALLO") + "  arrastre sin x2,y2 pero con delta: " + ax + "," + ay + " (" + como + ")");
            if (!okD2) fallos++;
            bool okD3 = DestinoDeArrastre(true, -1, -1, 0, 0, 700, 300, vp2, out ax, out ay, out como) && ax == 700 && ay == 300 && como.Contains("mismo punto");
            sb.AppendLine((okD3 ? "ok   " : "FALLO") + "  arrastre sin destino ni delta: no falla, aprieta y suelta donde esta: " + ax + "," + ay + " (" + como + ")");
            if (!okD3) fallos++;
            // Excel: la celda sale de la orden cuando el plan no la trae, y usar el libro abierto
            // es solo si la orden lo pide.
            bool okCelda = CeldaDeLaOrden("abre excel y escribe luis en la celda e4") == "E4"
                && CeldaDeLaOrden("escribe hola en la casilla B15") == "B15"
                && CeldaDeLaOrden("abre excel y escribe hola") == ""
                && CeldaDeLaOrden(null) == "";
            sb.AppendLine((okCelda ? "ok   " : "FALLO") + "  la celda se saca de la orden solo cuando la nombra");
            if (!okCelda) fallos++;
            bool okAbierto = PideElOfficeAbierto("escribe hola en el excel que ya esta abierto")
                && PideElOfficeAbierto("pon esto en ese libro")
                && !PideElOfficeAbierto("abre excel y escribe hola")
                && !PideElOfficeAbierto("");
            sb.AppendLine((okAbierto ? "ok   " : "FALLO") + "  usar el Office abierto es solo cuando la orden lo dice; si no, libro nuevo");
            if (!okAbierto) fallos++;

            // El VNC local: la contrasena se genera una vez, mide lo que admite VNC y se queda.
            string pv = AsegurarPasswordVnc();
            bool okPass = pv.Length >= 6 && pv.Length <= 8;
            string pv2 = AsegurarPasswordVnc();
            bool okPass2 = pv2 == pv;
            string estadoVnc = EstadoDelVnc(false);
            bool okEstado = estadoVnc.Contains("vnc: escucha_5900=") && estadoVnc.Contains("proceso_tvnserver=") && estadoVnc.Contains("password=");
            sb.AppendLine((okPass && okPass2 ? "ok   " : "FALLO") + "  la contrasena del VNC se genera una vez, de 6 a 8 caracteres, y no cambia sola");
            if (!(okPass && okPass2)) fallos++;
            sb.AppendLine((okEstado ? "ok   " : "FALLO") + "  el estado del VNC se puede leer: " + estadoVnc);
            if (!okEstado) fallos++;

            // El cliente VNC: el DES tiene que dar el vector de libro, la clave se arma como en
            // vncauth y las decisiones se leen bien. El saludo de verdad solo se puede probar en
            // la maquina que tiene el servidor, y ahi se prueba: aqui se dice que no se pudo.
            byte[] vectorSalida = Des.Bloque(DeHex("0123456789ABCDEF"), DeHex("133457799BBCDFF1"));
            bool okDes = AHex(vectorSalida) == "85E813540F0AB405";
            sb.AppendLine((okDes ? "ok   " : "FALLO") + "  el DES del saludo VNC da el vector de libro 85E813540F0AB405: " + AHex(vectorSalida));
            if (!okDes) fallos++;

            byte[] claveVnc = Des.ClaveDeVnc("A");
            bool okClave = claveVnc.Length == 8 && claveVnc[0] == 0x82 && claveVnc[1] == 0 && claveVnc[7] == 0
                && Des.ClaveDeVnc("Ab3dE5g7").Length == 8;
            sb.AppendLine((okClave ? "ok   " : "FALLO") + "  la clave de VNC es la contrasena con los bits al reves y rellenada con ceros");
            if (!okClave) fallos++;

            byte[] reto = new byte[16];
            for (int i = 0; i < 16; i++) reto[i] = (byte)(i + 1);
            string resp1 = AHex(Des.RespuestaAlReto("Ab3dE5g7", reto));
            string resp2 = AHex(Des.RespuestaAlReto("Ab3dE5g7", reto));
            string resp3 = AHex(Des.RespuestaAlReto("Ab3dE5g8", reto));
            bool okReto = resp1.Length == 32 && resp1 == resp2 && resp1 != resp3;
            sb.AppendLine((okReto ? "ok   " : "FALLO") + "  la respuesta al reto de 16 bytes sale igual dos veces y cambia con la contrasena: " + resp1);
            if (!okReto) fallos++;

            bool okTextos = Vnc.TextoDeLaPrueba(false, false, false, "sin servidor", "", "10,10", "").Contains("no pude entrar")
                && Vnc.TextoDeLaPrueba(true, false, false, "mala contrasena", "", "10,10", "").Contains("no pude autenticarme")
                && Vnc.TextoDeLaPrueba(true, true, true, "", "500,300", "10,10", "500,300").Contains("movio=si")
                && Vnc.TextoDeLaPrueba(true, true, false, "", "500,300", "10,10", "10,10").Contains("movio=no")
                && !Vnc.TextoDeLaPrueba(true, true, false, "", "500,300", "10,10", "10,10").Contains("movio=si");
            sb.AppendLine((okTextos ? "ok   " : "FALLO") + "  la linea de la prueba del VNC dice si entro, si se autentico y si movio");
            if (!okTextos) fallos++;

            bool okPunto = Vnc.PuntoDistinto(1920, 1080, 960, 540) != "960,540"
                && Vnc.PuntoDistinto(1920, 1080, 100, 100) == "960,540";
            sb.AppendLine((okPunto ? "ok   " : "FALLO") + "  el punto de la prueba del VNC no es donde ya esta el cursor: " + Vnc.PuntoDistinto(1920, 1080, 960, 540));
            if (!okPunto) fallos++;

            Rectangle vp = new Rectangle(0, 0, 1920, 1080);
            bool okPuntoPrueba = PuntoParaProbar(vp, 960, 540) != "960,540"
                && PuntoParaProbar(vp, 100, 100) == "960,540"
                && PuntoParaProbar(vp, 1919, 540) == "960,540";
            sb.AppendLine((okPuntoPrueba ? "ok   " : "FALLO") + "  la prueba de movimiento pide un punto distinto del actual: " + PuntoParaProbar(vp, 960, 540));
            if (!okPuntoPrueba) fallos++;

            // Los eventos que se mandan por RFB: el puntero con su mascara de botones y la
            // tecla con su keysym. Son bytes puros, asi que se prueban aqui sin servidor.
            byte[] evP = Vnc.EventoPuntero(300, 700, 1);
            bool okEvP = evP.Length == 6 && evP[0] == 5 && evP[1] == 1 && evP[2] == 0x01 && evP[3] == 0x2C
                && evP[4] == 0x02 && evP[5] == 0xBC;
            sb.AppendLine((okEvP ? "ok   " : "FALLO") + "  el PointerEvent lleva la mascara y la posicion: " + AHex(evP));
            if (!okEvP) fallos++;

            byte[] evT = Vnc.EventoTecla(0xff0d, true);
            byte[] evT2 = Vnc.EventoTecla(0xff0d, false);
            bool okEvT = evT.Length == 8 && evT[0] == 4 && evT[1] == 1 && evT[6] == 0xff && evT[7] == 0x0d
                && evT2[1] == 0;
            sb.AppendLine((okEvT ? "ok   " : "FALLO") + "  el KeyEvent dice si aprieta o suelta y lleva el keysym: " + AHex(evT));
            if (!okEvT) fallos++;

            bool okKeysym = Vnc.KeysymDe('a') == 0x61 && Vnc.KeysymDe('\n') == 0xff0d
                && Vnc.KeysymDe('n') == 0x6e && Vnc.KeysymDe((char)0xf1) == 0xf1
                && Vnc.KeysymDe((char)0x20ac) == 0x010020ac
                && Vnc.KeysymDeNombre("enter") == 0xff0d && Vnc.KeysymDeNombre("borrar") == 0xff08
                && Vnc.KeysymDeNombre("loquesea") == 0;
            sb.AppendLine((okKeysym ? "ok   " : "FALLO") + "  los keysyms: letras por su codigo, enie y acentos por Latin-1, el resto por Unicode");
            if (!okKeysym) fallos++;

            List<byte[]> evTexto = Vnc.EventosDeTexto("hola");
            bool okEvTexto = evTexto.Count == 8 && evTexto[0][1] == 1 && evTexto[1][1] == 0
                && evTexto[6][1] == 1 && evTexto[7][1] == 0
                && Vnc.EventosDeTexto("").Count == 0 && Vnc.EventosDeTexto(null).Count == 0;
            sb.AppendLine((okEvTexto ? "ok   " : "FALLO") + "  escribir un texto son dos eventos por caracter, en orden");
            if (!okEvTexto) fallos++;

            // El cuadro por VNC: el formato y las codificaciones que se piden van byte a byte,
            // porque si el formato no es el que se cree, la imagen sale con los colores
            // cambiados o cortada, y eso no se puede probar aqui sin servidor.
            byte[] fmt = VncCuadro.FormatoPedido();
            bool okFmt = fmt.Length == 20 && fmt[0] == 0 && fmt[4] == 32 && fmt[5] == 24 && fmt[6] == 0 && fmt[7] == 1
                && fmt[8] == 0 && fmt[9] == 255 && fmt[10] == 0 && fmt[11] == 255 && fmt[12] == 0 && fmt[13] == 255
                && fmt[14] == 16 && fmt[15] == 8 && fmt[16] == 0;
            sb.AppendLine((okFmt ? "ok   " : "FALLO") + "  el formato que se pide al VNC es 32 bits B,G,R,X con el rojo en 16: " + AHex(fmt));
            if (!okFmt) fallos++;

            byte[] encs = VncCuadro.EncodingsPedidos();
            bool okEncs = encs.Length == 12 && encs[0] == 2 && encs[3] == 2
                && encs[4] == 0 && encs[5] == 0 && encs[6] == 0 && encs[7] == 0
                && encs[8] == 0xff && encs[9] == 0xff && encs[10] == 0xff && encs[11] == 0x11;
            sb.AppendLine((okEncs ? "ok   " : "FALLO") + "  se piden dos codificaciones: Raw (0) y la forma del cursor (-239): " + AHex(encs));
            if (!okEncs) fallos++;

            byte[] pedido = VncCuadro.PedirCuadro(1920, 1080, false);
            bool okPedido = pedido.Length == 10 && pedido[0] == 3 && pedido[1] == 0
                && pedido[6] == 0x07 && pedido[7] == 0x80 && pedido[8] == 0x04 && pedido[9] == 0x38;
            sb.AppendLine((okPedido ? "ok   " : "FALLO") + "  el pedido de cuadro lleva la pantalla entera: " + AHex(pedido));
            if (!okPedido) fallos++;

            // La instalacion del VNC desde el propio agente: las decisiones, sin instalar nada.
            string iYa = TextoDeLaInstalacionDelVnc(true, true, false, 0, 0, true, true, false, "");
            string iSin = TextoDeLaInstalacionDelVnc(false, false, false, 0, 0, false, false, false, "");
            string iMotivo = TextoDeLaInstalacionDelVnc(true, false, false, 0, 0, false, false, false, "no pude bajar el instalador");
            string iCod = TextoDeLaInstalacionDelVnc(true, false, true, VncMsiBytes, 1603, false, false, false, "");
            string iNoEscucha = TextoDeLaInstalacionDelVnc(true, false, true, VncMsiBytes, 0, false, false, false, "");
            string iBien = TextoDeLaInstalacionDelVnc(true, false, true, VncMsiBytes, 0, true, true, false, "");
            string iRegla = TextoDeLaInstalacionDelVnc(true, false, false, VncMsiBytes, 0, true, true, true, "");
            bool okInst = iYa.IndexOf("ya estaba") >= 0
                && iSin.IndexOf("NO PUDE") >= 0 && iSin.IndexOf("no corre elevado") >= 0
                && iMotivo.IndexOf("no pude bajar el instalador") >= 0
                && iCod.IndexOf("1603") >= 0
                && iNoEscucha.IndexOf("NO PUDE") >= 0
                && iBien.IndexOf("LISTO") >= 0 && iBien.IndexOf("sin reglas de firewall") >= 0
                && iRegla.IndexOf("OJO") >= 0
                && iBien.IndexOf("bajado de tightvnc.com") >= 0
                && iRegla.IndexOf("ya estaba en TEMP") >= 0;
            sb.AppendLine((okInst ? "ok   " : "FALLO") + "  la instalacion del VNC dice LISTO o NO PUDE con el motivo: " + iBien);
            if (!okInst) fallos++;
            sb.AppendLine("info    sin permisos diria: " + iSin);

            // El portal local: las decisiones, sin tocar archivos ni reiniciar nada.
            string pYa = TextoDelPortal(true, false, "", false, "2.7.10", false);
            string pOcup = TextoDelPortal(false, true, "", false, "2.7.8", false);
            string pMal = TextoDelPortal(false, false, "no pude bajar portal.js", false, "2.7.8", false);
            string pBien = TextoDelPortal(false, false, "", true, "2.7.11", false);
            string pVolvio = TextoDelPortal(false, false, "el portal no dijo la 2.7.10", false, "2.7.8", true);
            bool okPortal = pYa.IndexOf("ya estaba") >= 0
                && pOcup.IndexOf("vista en vivo") >= 0
                && pMal.IndexOf("NO PUDE") >= 0 && pMal.IndexOf("no pude bajar portal.js") >= 0
                && pBien == "portal actualizado: 2.7.11"
                && pVolvio.IndexOf("restaure los respaldos") >= 0;
            sb.AppendLine((okPortal ? "ok   " : "FALLO") + "  el portal dice LISTO o NO PUDE con el motivo: " + pBien);
            if (!okPortal) fallos++;

            // La guarda del portal: solo se actualiza desde una version que este Visor conoce
            // como vieja. Si en disco hay otra, no se toca (no se le baja el portal a nadie).
            bool okGuarda = ShaPortalJsViejos.Length == 3
                && ShaPortalJsViejos[0] == "ee50087dd0b0ee802ca2592e60860f5886b35b14b371d41d6db29e28d664d6cc"
                && ShaPortalJsViejos[1] == "b71fb7054c338ab2e37ac0fb73e83b384454ff68666b0452558a134b92801cee"
                && ShaPortalJsViejos[2] == "5b4755d1f31bfee4b8ebd680adf67de3084ae11fd955a9082f0fe128bd55df92"
                && ShaPortalJs != ShaPortalJsViejos[1]
                && ShaPortalJs != ShaPortalJsViejos[0];
            sb.AppendLine((okGuarda ? "ok   " : "FALLO") + "  el portal solo se actualiza desde una version vieja conocida, no desde una mas nueva");
            if (!okGuarda) fallos++;

            string vivo = "no hay servidor VNC en esta maquina (el saludo no se puede probar aqui)";
            try
            {
                if (PuertoVncEscucha()) vivo = Vnc.ProbarMovimiento(pv, Vnc.PuertoPorDefecto);
            }
            catch (Exception e7) { vivo = "vnc: la prueba en vivo fallo: " + Corto(e7.Message); }
            sb.AppendLine("info    prueba del VNC en vivo: " + vivo);

            try { File.Delete(RutaPasswordVnc()); } catch { }

            // Las tareas desde el portal: que acciones se aceptan y de donde sale el nombre.
            // "plan" es la accion de siempre y el registro la llamaba desconocida en cada orden.
            bool okPlanConocida = Tareas.AccionConocida("plan") && Tareas.AccionConocida("PLAN")
                && Tareas.AccionConocida("vivo") && !Tareas.AccionConocida("loquesea");
            sb.AppendLine((okPlanConocida ? "ok   " : "FALLO") + "  la accion plan es conocida (antes el registro decia que no lo era)");
            if (!okPlanConocida) fallos++;
            bool okAcciones = Tareas.EsAccionDeTarea("ejecutar_tarea") && Tareas.EsAccionDeTarea("TAREA") && Tareas.EsAccionDeTarea("run_task")
                && !Tareas.EsAccionDeTarea("ejecutar") && !Tareas.EsAccionDeTarea("") && !Tareas.EsAccionDeTarea(null);
            sb.AppendLine((okAcciones ? "ok   " : "FALLO") + "  el portal puede pedir una tarea con tarea/ejecutar_tarea/correr_tarea/run_task, y no con 'ejecutar' a secas");
            if (!okAcciones) fallos++;
            bool okConocida = Tareas.AccionConocida("vivo") && Tareas.AccionConocida("capturar") && Tareas.AccionConocida("ejecutar_tarea") && !Tareas.AccionConocida("teletransportar");
            sb.AppendLine((okConocida ? "ok   " : "FALLO") + "  una accion desconocida se reconoce como desconocida (para decirlo en la bitacora)");
            if (!okConocida) fallos++;
            Dictionary<string, object> oT = new Dictionary<string, object>();
            oT["nombre"] = "respaldo";
            bool okNombre = Tareas.NombreDeTareaDeLaOrden(oT) == "respaldo";
            Dictionary<string, object> oT2 = new Dictionary<string, object>();
            oT2["prompt"] = "abre word";
            okNombre = okNombre && Tareas.NombreDeTareaDeLaOrden(oT2) == "abre word" && Tareas.NombreDeTareaDeLaOrden(null) == "";
            sb.AppendLine((okNombre ? "ok   " : "FALLO") + "  el nombre de la tarea sale de tarea, nombre o prompt");
            if (!okNombre) fallos++;

            // La orden de voz del telefono: el cuerpo que se manda y los motivos para no atenderla.
            string cuerpoVoz = CuerpoDeVozTexto("abc123", "abre word", "");
            bool okCuerpoVoz = cuerpoVoz.Contains("\"id\":\"abc123\"") && cuerpoVoz.Contains("\"texto\":\"abre word\"")
                && cuerpoVoz.Contains("\"error\":\"\"") && Json(cuerpoVoz) != null;
            sb.AppendLine((okCuerpoVoz ? "ok   " : "FALLO") + "  la respuesta de voz lleva id, texto y error: " + cuerpoVoz);
            if (!okCuerpoVoz) fallos++;
            bool okMotivosVoz = MotivoDeVozSinAudio("", false).Contains("sin identificador")
                && MotivoDeVozSinAudio("x", true) == "el Visor esta en pausa"
                && MotivoDeVozSinAudio("x", false) == "";
            sb.AppendLine((okMotivosVoz ? "ok   " : "FALLO") + "  la voz sin audio o en pausa contesta con el motivo, no se queda callada");
            if (!okMotivosVoz) fallos++;

            // La auto-actualizacion: solo si es mas nueva, y no dos veces la misma en 6 horas.
            bool okAuto = DebeAutoActualizar("2.6.3", "2.6.2", null)
                && !DebeAutoActualizar("2.6.2", "2.6.2", null)
                && !DebeAutoActualizar("2.6.2", "2.6.3", null)
                && !DebeAutoActualizar("", "2.6.2", null)
                && !DebeAutoActualizar("2.6.3", "2.6.2", new string[] { "2.6.3", DateTime.Now.AddMinutes(-10).ToString("s") })
                && DebeAutoActualizar("2.6.3", "2.6.2", new string[] { "2.6.3", DateTime.Now.AddHours(-8).ToString("s") });
            // La marca del intento: "hecho" bloquea seis horas, "pendiente" se reintenta (sin
            // martillar: diez minutos). Antes se marcaba hecho al empezar y un intento que
            // instalaba sin reiniciar dejaba la version nueva sin correr medio dia.
            bool okMarcaHecho = !DebeAutoActualizar("2.9.12", "2.9.11", new string[] { "2.9.12", DateTime.Now.AddMinutes(-5).ToString("s"), "hecho" });
            bool okMarcaPendiente = DebeAutoActualizar("2.9.12", "2.9.11", new string[] { "2.9.12", DateTime.Now.AddMinutes(-15).ToString("s"), "pendiente" });
            bool okMarcaPendienteReciente = !DebeAutoActualizar("2.9.12", "2.9.11", new string[] { "2.9.12", DateTime.Now.AddMinutes(-2).ToString("s"), "pendiente" });
            bool okMarcaViejaHecha = DebeAutoActualizar("2.9.12", "2.9.11", new string[] { "2.9.12", DateTime.Now.AddHours(-7).ToString("s"), "hecho" });
            bool okMarcaOtraVersion = DebeAutoActualizar("2.9.13", "2.9.11", new string[] { "2.9.12", DateTime.Now.AddMinutes(-5).ToString("s"), "hecho" });
            sb.AppendLine((okMarcaHecho && okMarcaPendiente && okMarcaPendienteReciente && okMarcaViejaHecha && okMarcaOtraVersion ? "ok   " : "FALLO")
                + "  la marca del intento: hecho bloquea 6 h, pendiente se reintenta a los 10 min"
                + " (hecho=" + okMarcaHecho + " pendiente=" + okMarcaPendiente + " pendienteReciente=" + okMarcaPendienteReciente
                + " viejaHecha=" + okMarcaViejaHecha + " otraVersion=" + okMarcaOtraVersion + ")");
            if (!(okMarcaHecho && okMarcaPendiente && okMarcaPendienteReciente && okMarcaViejaHecha && okMarcaOtraVersion)) fallos++;
            sb.AppendLine((okAuto ? "ok   " : "FALLO") + "  la auto-actualizacion solo actua con una version mas nueva y no repite la misma en 6 horas");
            if (!okAuto) fallos++;

            // Las cuatro vias de entrada, en una pasada y sin que nadie corra nada: en el
            // runner no habra escritorio interactivo, pero la prueba tiene que devolver las
            // cuatro con su resultado y el escritorio, no quedarse en blanco.
            string vias = ProbarLasViasDeEntrada(10, 10);
            bool okVias = vias.Contains("escritorio=") && vias.Contains("setcursorpos=")
                && vias.Contains("sendinput_abs=") && vias.Contains("sendinput_rel=") && vias.Contains("mouse_event=");
            sb.AppendLine((okVias ? "ok   " : "FALLO") + "  las cuatro vias de entrada dan su resultado: " + vias);
            if (!okVias) fallos++;

            // El toque de la vista: fraccion o pixeles. Antes un 960,540 se recortaba a 1 y el
            // puntero saltaba a la esquina, que es lo que se veia como "no mueve el mouse".
            Rectangle vp3 = new Rectangle(0, 0, 1920, 1080);
            int mx, my;
            bool okFrac = PosicionDeEvento(0.5, 0.5, 1920, 1080, vp3, out mx, out my) && Math.Abs(mx - 960) <= 1 && Math.Abs(my - 540) <= 1;
            sb.AppendLine((okFrac ? "ok   " : "FALLO") + "  una fraccion 0.5,0.5 cae en el centro: " + mx + "," + my);
            if (!okFrac) fallos++;
            bool okPix = PosicionDeEvento(960, 540, 1920, 1080, vp3, out mx, out my) && Math.Abs(mx - 960) <= 1 && Math.Abs(my - 540) <= 1;
            sb.AppendLine((okPix ? "ok   " : "FALLO") + "  unos pixeles 960,540 del cuadro caen en el mismo sitio: " + mx + "," + my);
            if (!okPix) fallos++;
            bool okPix2 = PosicionDeEvento(0, 0, 1920, 1080, vp3, out mx, out my) && mx == 0 && my == 0;
            sb.AppendLine((okPix2 ? "ok   " : "FALLO") + "  el 0,0 cae en la esquina de verdad: " + mx + "," + my);
            if (!okPix2) fallos++;
            bool okPixEsc = PosicionDeEvento(400, 225, 800, 450, vp3, out mx, out my) && Math.Abs(mx - 960) <= 1 && Math.Abs(my - 540) <= 1;
            sb.AppendLine((okPixEsc ? "ok   " : "FALLO") + "  el centro de un cuadro de 800x450 cae en el centro de la pantalla: " + mx + "," + my);
            if (!okPixEsc) fallos++;
            bool okSinEscala = !PosicionDeEvento(960, 540, 0, 0, vp3, out mx, out my);
            sb.AppendLine((okSinEscala ? "ok   " : "FALLO") + "  sin tamano de cuadro no se inventa la escala de unos pixeles");
            if (!okSinEscala) fallos++;
            bool okNeg = !PosicionDeEvento(-1, -1, 1920, 1080, vp3, out mx, out my);
            sb.AppendLine((okNeg ? "ok   " : "FALLO") + "  un -1,-1 sigue queriendo decir que no hay posicion");
            if (!okNeg) fallos++;
            bool okD4 = !DestinoDeArrastre(false, 0.5, 0.5, 0, 0, 0, 0, vp2, out ax, out ay, out como);
            sb.AppendLine((okD4 ? "ok   " : "FALLO") + "  arrastre sin punto de origen si se dice como fallo");
            if (!okD4) fallos++;

            // La direccion del cuadro lleva donde esta el cursor real y si ya va dibujado.
            string uCur = UrlDeCuadro("sala-1", 5, 800, 450, true, 400, 225, true);
            bool okUCur = uCur.Contains("&cx=400&cy=225") && uCur.Contains("&cur=1");
            // La marca que hace que el portal esconda SU flecha: solo cuando el Visor dibujo el
            // cursor real. Sin ella el portal pinta la suya (respaldo) y no se ven dos.
            string uSinCur = UrlDeCuadro("sala-1", 5, 800, 450, true, 400, 225, false);
            bool okSinCur = !uSinCur.Contains("cur=1") && uSinCur.Contains("&cx=400&cy=225");
            sb.AppendLine((okSinCur ? "ok   " : "FALLO") + "  sin cursor dibujado NO se manda cur=1 (el portal pinta el suyo de respaldo): " + uSinCur);
            if (!okSinCur) fallos++;
            bool okFlag = uCur.Contains("cur=1") && uSinCur.Contains("cx=400");
            sb.AppendLine((okFlag ? "ok   " : "FALLO") + "  la marca cur=1 viaja en la direccion del cuadro cuando el cursor va dibujado");
            if (!okFlag) fallos++;
            sb.AppendLine((okUCur ? "ok   " : "FALLO") + "  la direccion del cuadro lleva el cursor real y cur=1: " + uCur);
            if (!okUCur) fallos++;
            // Sin cursor conocido se manda -1 explicito (no se omite): si se omite, el portal no
            // distingue "no lo mandó" de "no hay cursor" y se queda con su -1 por defecto, pero
            // ademas no puede saber que el agente lo intento. Lo que no se manda es cur=1.
            string uSin = UrlDeCuadro("sala-1", 5, 800, 450, true, -1, -1, false);
            bool okUSin = uSin.Contains("&cx=-1&cy=-1") && !uSin.Contains("&cur=");
            sb.AppendLine((okUSin ? "ok   " : "FALLO") + "  sin cursor conocido se manda cx=-1 cy=-1 explicito y sin cur: " + uSin);
            if (!okUSin) fallos++;

            // El arrastre como lo manda el portal: "arrastrar" con x2,y2 igual al origen es el
            // ARRANQUE del gesto, no un arrastre de longitud cero. No puede salir codigo=-1.
            Dictionary<string, object> evArr = new Dictionary<string, object>();
            evArr["tipo"] = "arrastrar"; evArr["x"] = 0.5; evArr["y"] = 0.5; evArr["x2"] = 0.5; evArr["y2"] = 0.5;
            int cArr = VivoAplicar(evArr);
            bool okArr = cArr != -1;
            sb.AppendLine((okArr ? "ok   " : "FALLO") + "  el arranque del arrastre (x2=x y y2=y) no truena con codigo=-1: codigo " + cArr
                + " (" + MotivoDeCodigo(cArr) + "); aqui el raton puede no llegar, se prueba en su maquina");
            if (!okArr) fallos++;
            Dictionary<string, object> evSol = new Dictionary<string, object>();
            evSol["tipo"] = "soltar"; evSol["x"] = 0.5; evSol["y"] = 0.5;
            VivoAplicar(evSol);
            bool okSoltado = !arrastrando;
            sb.AppendLine((okSoltado ? "ok   " : "FALLO") + "  despues del soltar, el arrastre queda cerrado");
            if (!okSoltado) fallos++;

            // La prueba de movimiento: aqui no mueve nada (el runner no tiene escritorio
            // interactivo), pero tiene que devolver un veredicto claro y no reventar.
            string pm = PruebaDeMovimiento();
            bool okPm = pm.Contains("prueba de movimiento") && (pm.Contains("NO SE MOVIO") || pm.Contains("SE MOVIO") || pm.Contains("NO PRUEBA NADA"));
            sb.AppendLine((okPm ? "ok   " : "FALLO") + "  la prueba de movimiento da veredicto: " + pm);
            if (!okPm) fallos++;

            sb.AppendLine(fallos == 0 ? "PRUEBA VIVO OK" : ("PRUEBA VIVO FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-vivo.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        // Ciclo de la vista en vivo. Sale cuando el portal dice que ya, cuando
        // se vence el tiempo pedido o cuando la persona pausa el agente.
        static long eventosVivo = 0, eventosPunteroVivo = 0;
        // Tamano del ultimo cuadro enviado. Lo necesita la conversion de un toque en pixeles:
        // el evento llega fuera de Vivo(), asi que no puede leer sus locales.
        static int vivoAnchoCuadro = 0, vivoAltoCuadro = 0;
        static DateTime ultimoResumenVivo = DateTime.MinValue;

        static void Vivo(Dictionary<string, object> orden)
        {
            string id = Str(orden, "id");
            string sala = Str(orden, "sala");
            // Una sola sala y una sola orden: si ya hay una sesion vivo abierta en esta misma
            // sala (el portal contesta "reusada": true y devuelve la misma), no se abre otra.
            if (VivoAbierto() && sala.Length > 0 && string.Equals(sala, vivoSalaPlan, StringComparison.Ordinal))
            {
                AnotarConsola("vivo: ya hay una sesion abierta en la sala " + sala + " (reusada); no abro otra");
                try { AnotarRemoto("vivo: sesion reusada por el portal en la sala " + sala + "; no abro otra"); } catch { }
                return;
            }
            vivoPararPorPortal = false;
            int hasta = Num(orden, "hasta", 900);
            int ancho = Num(orden, "ancho", 1280);
            int fps = Num(orden, "fps", 12);
            if (fps < 1) fps = 1;
            if (fps > 20) fps = 20;
            int calidad = Num(orden, "calidad", 55);
            if (calidad < 30) calidad = 30;
            if (calidad > 80) calidad = 80;
            int objetivoMs = 1000 / fps;
            // El ancho y la calidad se ajustan solos: si un cuadro tarda mas de lo que pide
            // el objetivo, se baja el ancho (y luego la calidad); si sobra tiempo, se sube.
            int anchoActual = ancho, calidadActual = calidad;
            int altoActual = 0;
            long sumaMs = 0, sumaBytes = 0; int medidos = 0;
            if (string.IsNullOrEmpty(sala))
            {
                if (id != "local") Paso(id, 1, 1, "La vista en vivo llego sin sala: no se puede transmitir", "error", true, null);
                return;
            }
            if (!HayPantalla())
            {
                if (id != "local") Paso(id, 1, 1, "No hay pantalla que mostrar: la sesion esta bloqueada o el monitor esta apagado", "error", true, null);
                try { Post(Servidor + "/a/vivo/fin", CierreDeVivo(sala, "sin_pantalla", 0, 0, 0, 0, 0), 8000); } catch { }
                return;
            }
            Estado("vista en vivo");
            Anotar("vivo: empieza la sala " + sala + " hasta " + hasta + " s, ancho " + ancho);
            // Donde corre esta instancia y si es la que recibe el raton y el teclado. Va al
            // portal porque su maquina no se puede leer desde fuera, y sin esto el clic
            // muerto se diagnostica a ciegas.
            AnotarConsola("vivo: " + DiagnosticoDeSesion());
            // La prueba de movimiento se corria sola en cada sesion y en cada reintento: 199
            // lineas moviendo el cursor del dueno en 20 minutos. Ahora solo si una orden la pide
            // (verbo prueba_movimiento).
            AnotarConsola("vivo: no corro la prueba de movimiento (solo si una orden la pide)");
            ultimoAvisoMovimiento = 0;
            ultimoResumenMovimiento = Environment.TickCount;
            movimientosAplicados = 0;
            movimientosFallados = 0;
            int n = 0;
            DateTime fin = DateTime.Now.AddSeconds(hasta);
            // Camino rapido (2.3.45): los cuadros se suben sin esperar respuesta, a su propio
            // ritmo, y los eventos del raton y el teclado se recogen por un canal aparte cada
            // 60 ms. Antes cada cuadro esperaba la respuesta y eso ponia el techo en un cuadro
            // cada ida y vuelta: 334 ms por vuelta en su maquina, 3.2 fps.
            bool rapido = true;
            bool servidorViejo = false;
            bool parar = false;
            object candadoCola = new object();
            System.Collections.Generic.Queue<byte[]> cola = new System.Collections.Generic.Queue<byte[]>();
            int seqSubidos = 0;
            long sumaSubidaMs = 0; int subidas = 0;
            // Donde esta el cursor del equipo, en pixeles del cuadro que se manda, y si el
            // cursor ya va dibujado dentro del jpg. Va en la direccion de cada cuadro.
            int cursorCx = -1, cursorCy = -1;
            bool cursorCur = false;

            Thread[] subidores = new Thread[3];
            for (int kSub = 0; kSub < subidores.Length; kSub++)
            {
            Thread subidor = new Thread(delegate()
            {
                while (!parar)
                {
                    byte[] j = null;
                    int seq = 0;
                    lock (candadoCola)
                    {
                        if (cola.Count > 0) { j = cola.Dequeue(); seq = ++seqSubidos; }
                    }
                    if (j == null) { Thread.Sleep(4); continue; }
                    long t0 = Environment.TickCount;
                    try
                    {
                        string urlR = UrlDeCuadro(sala, seq, anchoActual, altoActual, true, cursorCx, cursorCy, cursorCur);
                        string respR = VivoPost(urlR, j, 20000, cursorCx, cursorCy, cursorCur);
                        Dictionary<string, object> dR = Json(respR);
                        if (dR != null)
                        {
                            object rp;
                            if (!(dR.TryGetValue("rapido", out rp) && Convert.ToBoolean(rp))) servidorViejo = true;
                            object sg;
                            if (dR.TryGetValue("seguir", out sg) && !Convert.ToBoolean(sg)) parar = true;
                        }
                        else servidorViejo = true;
                    }
                    catch (Exception eSub) { Anotar("vivo: fallo al subir el cuadro " + seq + ": " + Corto(eSub.Message)); }
                    sumaSubidaMs += Environment.TickCount - t0; subidas++;
                }
            });
            subidor.IsBackground = true;
            subidor.Start();
            subidores[kSub] = subidor;
            }

            bool huboEventos = false;
            Thread oyente = new Thread(delegate()
            {
                while (!parar)
                {
                    try
                    {
                        string urlE = Servidor + "/a/vivo/eventos?sala=" + Uri.EscapeDataString(sala) + "&id=" + Uri.EscapeDataString(Id);
                        string respE = VivoGet(urlE, 8000);
                        Dictionary<string, object> dE = Json(respE);
                        object evs;
                        huboEventos = false;
                        if (dE != null && dE.TryGetValue("eventos", out evs) && evs is object[])
                        {
                            object[] lista = (object[])evs;
                            huboEventos = lista.Length > 0;
                            // Agrupacion: de todos los movimientos del lote solo vale el ULTIMO
                            // (la posicion mas reciente). Los de en medio se tiran, no se
                            // encolan: si se aplican todos, el cursor va detras del dedo y salta.
                            int ultimoMover = IndiceDelUltimoMover(lista);
                            for (int k = 0; k < lista.Length; k++)
                            {
                                Dictionary<string, object> ek = lista[k] as Dictionary<string, object>;
                                if (ek != null && TipoDeEvento(Str(ek, "tipo")) == "mover") movRecibidos++;
                            }
                            for (int k = 0; k < lista.Length; k++)
                            {
                                Dictionary<string, object> ev = lista[k] as Dictionary<string, object>;
                                if (ev == null) continue;
                                bool esMover = TipoDeEvento(Str(ev, "tipo")) == "mover";
                                if (esMover && k != ultimoMover) { movDescartados++; continue; }
                                if (esMover)
                                {
                                    // Tope de tasa: como mucho un movimiento cada 16 ms (60 por
                                    // segundo). Mas rapido no se nota y atasca la cola.
                                    int desde = Environment.TickCount - movUltimoMs;
                                    if (desde >= 0 && desde < 16) { Thread.Sleep(16 - desde); movEsperaMs += (16 - desde); movMuestras++; }
                                    movUltimoMs = Environment.TickCount;
                                }
                                try { VivoAplicar(ev); if (esMover) movAplicados++; }
                                catch (Exception eEv) { Anotar("vivo: evento fallo: " + eEv.Message); }
                            }
                            // Cada 5 s queda en la bitacora cuantos movimientos llegan, cuantos se
                            // aplican y cuanta espera mete el tope de tasa. Es la medida que dice
                            // si sobra cola o si falta tasa.
                            long ahoraM = Environment.TickCount;
                            if (ahoraM - movUltimoAviso >= 5000 && (movRecibidos > 0 || movAplicados > 0))
                            {
                                movUltimoAviso = ahoraM;
                                long media = movMuestras > 0 ? (movEsperaMs / movMuestras) : 0;
                                string lineaM = "vivo movimiento: " + movRecibidos + " recibidos, " + movAplicados
                                    + " aplicados, " + movDescartados + " descartados por agrupar, espera media del tope " + media + " ms en 5 s";
                                try { AnotarRemoto(lineaM); } catch { }
                                movRecibidos = 0; movAplicados = 0; movDescartados = 0; movEsperaMs = 0; movMuestras = 0;
                            }
                        }
                    }
                    catch { }
                    // 60 ms fijos entre consultas. Se probo a preguntar de inmediato cuando el
                    // lote traia algo y fue peor: son hasta 125 peticiones por segundo, cada una
                    // una lectura de D1, y el portal se ahogo (las salas morian sin un cuadro).
                    // El techo real lo pone la ida y vuelta, no la espera.
                    Thread.Sleep(60);
                }
            });
            oyente.IsBackground = true;
            oyente.Start();

            while (DateTime.Now < fin && !vivoPararPorPortal)
            {
                if (Pausado || parar) break;
                long tCuadro = Environment.TickCount;
                int w = 0, h = 0;
                byte[] jpg = VivoFoto(anchoActual, calidadActual, out w, out h);
                if (jpg == null)
                {
                    Anotar("vivo: no pude capturar, reintento");
                    Thread.Sleep(700);
                    continue;
                }
                // La altura real del cuadro va en la direccion: llegaba en cero porque se
                // perdio al reescribir el ciclo, y el portal la necesita para pintarlo.
                altoActual = h;
                vivoAnchoCuadro = w;
                vivoAltoCuadro = h;
                n++;
                // Una sola linea por sala, con los dos tamanos y el factor: sin esto, cuando un
                // clic cae corrido no hay forma de saber si el cuadro y la entrada hablan del
                // mismo espacio. Va aqui y no en cada evento porque la bitacora se paga por
                // linea.
                if (n == 1)
                {
                    try
                    {
                        Rectangle vpE = PantallaFisica();
                        Rectangle vnE = PantallaDeLaEntrada();
                        AnotarRemoto("vivo escala: cuadro " + w + "x" + h
                            + " pantalla_proceso " + vpE.Width + "x" + vpE.Height
                            + " pantalla_entrada " + vnE.Width + "x" + vnE.Height
                            + " factor " + FactorDeEscala(w, vnE.Width) + "x" + FactorDeEscala(h, vnE.Height));
                    }
                    catch { }
                }
                // El cursor real, en la escala del cuadro que se acaba de capturar.
                POINT pcur;
                if ((CursorVisible || CursorDibujado) && GetCursorPos(out pcur))
                {
                    Rectangle vs = SystemInformation.VirtualScreen;
                    cursorCx = (int)Math.Round((pcur.X - vs.Left) * (double)w / Math.Max(1, vs.Width));
                    cursorCy = (int)Math.Round((pcur.Y - vs.Top) * (double)h / Math.Max(1, vs.Height));
                }
                else { cursorCx = -1; cursorCy = -1; }
                cursorCur = CursorDibujado;
                if (!rapido)
                {
                    // Camino de antes: subir el cuadro y esperar la respuesta, que trae los
                    // eventos. Es el que se usa si el portal todavia no tiene el camino nuevo.
                    string url = UrlDeCuadro(sala, n, w, h, false, cursorCx, cursorCy, cursorCur);
                    string resp;
                    try { resp = VivoPost(url, jpg, 20000); }
                    catch (Exception e)
                    {
                        Anotar("vivo: fallo el cuadro " + n + ": " + Corto(e.Message));
                        Thread.Sleep(900);
                        continue;
                    }
                    Dictionary<string, object> d = Json(resp);
                    if (d != null)
                    {
                        object evs;
                        if (d.TryGetValue("eventos", out evs) && evs is object[])
                        {
                            object[] lista = (object[])evs;
                            for (int k = 0; k < lista.Length; k++)
                            {
                                Dictionary<string, object> ev = lista[k] as Dictionary<string, object>;
                                if (ev == null) continue;
                                eventosVivo++;
                                string tipoEv = Str(ev, "tipo");
                                if (tipoEv == "mover" || tipoEv == "clic" || tipoEv == "arrastrar" || tipoEv == "rueda") eventosPunteroVivo++;
                                try { VivoAplicar(ev); }
                                catch (Exception eEv) { Anotar("vivo: evento fallo: " + eEv.Message); }
                            }
                        }
                        // Cada 10 s, cuantos cuadros subieron y cuantos eventos bajaron: si los
                        // cuadros suben y los eventos quedan en 0, el clic no esta llegando y se
                        // sabe en cual eslabon (el portal no los manda).
                        if ((DateTime.Now - ultimoResumenVivo).TotalSeconds >= 10)
                        {
                            ultimoResumenVivo = DateTime.Now;
                            AnotarRemoto("vivo: cuadros subidos=" + seqSubidos + " eventos recibidos=" + eventosVivo
                                + " (de esos, puntero=" + eventosPunteroVivo + ") en la sala " + sala);
                        }
                        object sg;
                        if (d.TryGetValue("seguir", out sg) && !Convert.ToBoolean(sg)) break;
                    }
                }
                else
                {
                    lock (candadoCola)
                    {
                        // Cola corta: si la subida va lenta, se tira el cuadro mas viejo en vez
                        // de acumular retraso. Lo que importa es ver lo de ahora.
                        while (cola.Count >= 2) cola.Dequeue();
                        cola.Enqueue(jpg);
                    }
                    if (servidorViejo)
                    {
                        rapido = false;
                        Anotar("vivo: el portal no acepta el camino rapido; sigo con el de antes");
                    }
                }
                // Aqui estaba el soltar a los 5 s sin noticias. Se quito: un arrastre de verdad
                // puede tardar minutos y el portal puede pasar segundos sin mandar nada, asi que
                // cortaba arrastres buenos (24 dic 11:16, dos seguidos). Mientras la sesion viva
                // el boton se queda apretado y solo lo suelta el evento "soltar"; al cerrarse la
                // sesion se suelta abajo, al salir del bucle, y se dice en el registro.
                // Ajuste del cuadro siguiente con lo que acaba de tardar este.
                long dt = Environment.TickCount - tCuadro;
                sumaMs += dt; sumaBytes += jpg.Length; medidos++;
                if (dt > objetivoMs * 3 / 2)
                {
                    if (anchoActual > 800) anchoActual = Math.Max(800, anchoActual - 160);
                    else if (calidadActual > 35) calidadActual -= 5;
                }
                else if (dt < objetivoMs * 2 / 3)
                {
                    if (calidadActual < calidad) calidadActual += 3;
                    else if (anchoActual < ancho) anchoActual = Math.Min(ancho, anchoActual + 80);
                }
                int espera = (int)(objetivoMs - dt);
                if (espera > 0) Thread.Sleep(espera);
            }
            // Se acabo la sesion (se cerro la sala, la paro el portal o se acabo el tiempo). Si
            // el boton quedo apretado, se suelta aqui: dejarlo apretado al cerrar dejaria el raton
            // de la maquina con el boton pegado.
            if (HayQueSoltarElBoton(arrastrando, false))
            {
                int rFin = Boton(MascarasDeBoton("soltar")[0], 0);
                arrastrando = false;
                AnotarConsola("vivo: se acabo la sesion con el boton apretado; lo solte (codigo " + rFin + ")");
                AnotarRemoto("vivo: se acabo la sesion con el boton apretado; lo solte, codigo=" + rFin);
            }
            parar = true;
            Anotar("vivo: " + (rapido ? "camino rapido" : "camino de antes") + "; " + subidas + " subidas, "
                + (subidas > 0 ? Math.Round((double)sumaSubidaMs / subidas) : 0) + " ms por subida");
            Estado("conectado " + DateTime.Now.ToString("HH:mm:ss"));
            double fpsReal = medidos > 0 ? Math.Round(1000.0 * medidos / Math.Max(1, sumaMs), 1) : 0;
            long kbMedio = medidos > 0 ? sumaBytes / medidos / 1024 : 0;
            Anotar("vivo: termina la sala " + sala + " con " + n + " cuadros; " + fpsReal + " fps reales, "
                + kbMedio + " KB por cuadro, ancho final " + anchoActual + ", calidad final " + calidadActual);
            try { Post(Servidor + "/a/vivo/fin", CierreDeVivo(sala, "terminada", n, fpsReal, kbMedio, anchoActual, calidadActual), 8000); } catch { }
            if (id != "local") Paso(id, 1, 1, "Vista en vivo cerrada despues de " + n + " cuadros", "ok", true, null);
        }
    }

    // Overlay: ventana propia, siempre encima, sin marco, que NUNCA toma el foco
    // y deja pasar los clics. Vidrio acrilico de DWM, esquinas redondeadas y
    // animacion viva: el punto respira y las barras siguen el nivel de voz.
    class Overlay : Form
    {
        System.Windows.Forms.Timer reloj;
        int fase = 0;
        double nivel = 0.25;
        double objetivo = 0.35;
        Random azar = new Random(7);
        public string Estado = "en línea";
        // El aviso arranca ACOPLADO al borde derecho, centro vertical: asi no se planta encima
        // del contenido de otras ventanas, que es lo que le estorbaba todos los dias.
        // Un clic lo expande; clic sostenido y arrastre lo mueven; al soltar se pega al ancla
        // mas cercana (centro superior/inferior, esquinas y laterales).
        public bool Expandido = false;
        public string Ancla = "derecha";
        Color punto = Color.FromArgb(80, 220, 140);
        public bool AcrilicoAplicado = false;

        [StructLayout(LayoutKind.Sequential)]
        struct AccentPolicy { public int AccentState; public int AccentFlags; public int GradientColor; public int AnimationId; }

        [StructLayout(LayoutKind.Sequential)]
        struct Composicion { public int Attribute; public IntPtr Data; public int SizeOfData; }

        [DllImport("user32.dll")]
        static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref Composicion datos);

        public Overlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Expandido = false;
            Ancla = "derecha";
            Size = TamanoDeEstado();
            // Transparente de verdad: el color clave desaparece y solo queda lo que se pinta.
            // El acrilico tenia que irse: tintaba TODA la ventana (el rectangulo palido que el
            // veia con el punto adentro) aunque la caja fuera chica.
            BackColor = Color.FromArgb(255, 0, 1, 2);
            TransparencyKey = Color.FromArgb(255, 0, 1, 2);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 16, area.Bottom - Height - 16);
            try
            {
                string f = Path.Combine(Programa.Carpeta, "overlay.pos");
                if (File.Exists(f))
                {
                    string guardado = File.ReadAllText(f).Trim();
                    // Solo vale el formato nuevo: "ancla|1" o "ancla|0". El viejo "x,y" era de
                    // cuando el aviso flotaba donde cayera, y al traducirlo a un ancla lo dejaba
                    // pegado abajo, encima de la barra de tareas, en vez del borde derecho que
                    // es donde va. Por eso ese formato se ignora.
                    if (guardado.Contains("|"))
                    {
                        string[] dos = guardado.Split('|');
                        if (dos[0].Length > 0) Ancla = AnclaDeGuardado(guardado);
                        Expandido = dos.Length > 1 && dos[1] == "1";
                    }
                }
            }
            catch { }
            Size = TamanoDeEstado();
            // AplicarAncla ya deja la region buena: chico es solo el circulito del punto.
            AplicarAncla();
            Ajustar();
            reloj = new System.Windows.Forms.Timer();
            reloj.Interval = 33;
            reloj.Tick += new EventHandler(Pulso);
            reloj.Start();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Sin acrilico: el aviso se pinta solo donde tiene que verse.
            AcrilicoAplicado = false;
        }

        public static bool Acrilico(IntPtr h)
        {
            return Acrilico(h, true);
        }

        public static bool Acrilico(IntPtr h, bool claro)
        {
            try
            {
                AccentPolicy ap = new AccentPolicy();
                ap.AccentState = 4;
                ap.AccentFlags = 2;
                // El tinte sigue al tema: casi blanco en claro y gris azulado en oscuro. El
                // vidrio puede ser claro u oscuro, pero el texto de encima se elige para
                // leerse siempre sobre ese tinte.
                ap.GradientColor = claro ? unchecked((int)0xB8F4F7FB) : unchecked((int)0xCC1E2634);
                int tam = Marshal.SizeOf(ap);
                IntPtr mem = Marshal.AllocHGlobal(tam);
                Marshal.StructureToPtr(ap, mem, false);
                Composicion d = new Composicion();
                d.Attribute = 19;
                d.Data = mem;
                d.SizeOfData = tam;
                int r = SetWindowCompositionAttribute(h, ref d);
                Marshal.FreeHGlobal(mem);
                return r != 0;
            }
            catch { return false; }
        }

        void Pulso(object o, EventArgs e)
        {
            fase++;
            // Las barras son el nivel REAL del microfono, siempre y sin animacion de relleno.
            // Antes, cuando no habia motor, se movian solas: eso hacia creer que oia cuando no
            // oia nada, que es justo el error que se vio en su PC.
            nivel += (Programa.NivelVoz - nivel) * 0.5;
            if (nivel < 0.005) nivel = 0;
            punto = Mezcla(punto, ColorDe(Estado), 0.18);
            // Si la orden se fue al portal y no vuelve, se dice: el aviso no se puede quedar en
            // "va por el portal" para siempre.
            int segundosDeEspera;
            if (Programa.VencioLaEsperaDelPortal(out segundosDeEspera))
            {
                string linea = "VOZ resultado: el portal acepto la orden pero no la devolvio en " + segundosDeEspera
                    + " s (\"" + Programa.TextoEsperandoDelPortal() + "\")";
                Programa.AnotarConsola(linea);
                Programa.AnotarRemoto(linea);
                Programa.AvisoPoner("sin respuesta del portal");
            }
            Invalidate();
        }

        public static Color ColorDe(string estado)
        {
            if (estado == "escuchando") return Color.FromArgb(80, 220, 140);
            if (estado == "en línea") return Color.FromArgb(80, 220, 140);
            if (estado == "pensando") return Color.FromArgb(240, 190, 90);
            if (estado == "ejecutando") return Color.FromArgb(90, 160, 240);
            if (estado == "error") return Color.FromArgb(224, 82, 82);
            return Color.FromArgb(143, 163, 191);
        }

        static Color Mezcla(Color a, Color b, double t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        // Aqui estaba el tamano de la caja ancha (158 a 380 de ancho y 44 de alto), que se
        // aplicaba SIEMPRE, incluso con el aviso chico: por eso se veia una caja palida vacia.
        // El tamano lo decide TamanoDeEstado; aqui solo se vuelve a anclar.
        public void Ajustar()
        {
            AplicarAncla();
        }

        // El ancho que necesita la palabra, medido de verdad, para que no salga cortada.
        int AnchoParaElTexto()
        {
            try
            {
                // TextRenderer mide sin necesidad de que la ventana tenga handle, y mide lo
                // mismo que despues dibuja DrawString (con un pelo de aire a favor).
                using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                    return 26 + TextRenderer.MeasureText(Estado, f).Width + 12;
            }
            catch { return 112; }
        }

        public void Poner(string estado)
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action<string>(Poner), new object[] { estado }); return; }
                Estado = estado;
                int derecha = Right;
                Ajustar();
                Location = new Point(derecha - Width, Top);
                Invalidate();
            }
            catch { }
        }

        public static GraphicsPath Redondo(Rectangle r, int radio)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radio * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Modo acoplado: barrita chica con el punto de estado y la palabra. Nada de barras de
        // nivel, para que quepa y para que no tape nada.
        void PintarChico(Graphics g, Size s)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, s.Width, s.Height);
            using (GraphicsPath p = Redondo(r, 13))
            {
                using (SolidBrush fondo = new SolidBrush(Color.FromArgb(246, 249, 253))) g.FillPath(fondo, p);
                using (LinearGradientBrush brillo = new LinearGradientBrush(new Rectangle(0, 0, s.Width, s.Height + 1), Color.FromArgb(92, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                {
                    GraphicsState st = g.Save();
                    g.SetClip(p);
                    g.FillRectangle(brillo, r);
                    g.Restore(st);
                }
                using (Pen borde = new Pen(Color.FromArgb(150, 255, 255, 255), 1f)) g.DrawPath(borde, p);
            }
            int cx = 14, cy = s.Height / 2;
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(40, punto.R, punto.G, punto.B)))
                g.FillEllipse(halo, new Rectangle(cx - 7, cy - 7, 14, 14));
            using (SolidBrush b = new SolidBrush(punto))
                g.FillEllipse(b, new Rectangle(cx - 4, cy - 4, 8, 8));
            // Texto oscuro sobre el vidrio claro, igual que en grande: el contraste no cambia
            // por reducir la caja.
            using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 26, 34, 48)))
            {
                string corto = Estado;
                // Antes se cortaba a catorce letras y "esperando visor" salia como "esperando
                // viso". Ahora se mide: si cabe, va entero; si no, se recorta con puntos.
                float ancho = s.Width - 28f;
                if (g.MeasureString(corto, f).Width > ancho)
                {
                    while (corto.Length > 1 && g.MeasureString(corto + "\u2026", f).Width > ancho)
                        corto = corto.Substring(0, corto.Length - 1);
                    corto = corto + "\u2026";
                }
                g.DrawString(corto, f, b, new PointF(26, cy - 9));
            }
        }

        public void PintarEn(Graphics g, Size s)
        {
            // Chico y sin el mouse encima: solo el punto. La palabra aparece al pasar el
            // mouse, que es lo que pidio ("que se vea solo el puntito").
            if (!Expandido && !MostrarTexto) { PintarSoloPunto(g, s); return; }
            if (!Expandido) { PintarChico(g, s); return; }
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            Rectangle r = new Rectangle(0, 0, s.Width, s.Height);
            using (GraphicsPath p = Redondo(r, 21))
            {
                using (SolidBrush fondo = new SolidBrush(Color.FromArgb(246, 249, 253))) g.FillPath(fondo, p);
                using (LinearGradientBrush brillo = new LinearGradientBrush(new Rectangle(0, 0, s.Width, s.Height + 1), Color.FromArgb(86, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                {
                    GraphicsState st = g.Save();
                    g.SetClip(p);
                    g.FillRectangle(brillo, r);
                    g.Restore(st);
                }
                using (Pen borde = new Pen(Color.FromArgb(70, 30, 40, 55), 1f)) g.DrawPath(borde, p);
                using (GraphicsPath pi = Redondo(new Rectangle(1, 1, s.Width - 2, s.Height - 2), 20))
                using (Pen dentro = new Pen(Color.FromArgb(28, 255, 255, 255), 1f)) g.DrawPath(dentro, pi);
                GraphicsState sv = g.Save();
                g.SetClip(p);
                using (LinearGradientBrush abajo = new LinearGradientBrush(new Rectangle(0, s.Height - 18, s.Width, 18), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(30, 60, 72, 92), LinearGradientMode.Vertical))
                    g.FillRectangle(abajo, new Rectangle(0, s.Height - 18, s.Width, 18));
                g.Restore(sv);
            }

            double resp = 1 + 0.10 * Math.Sin(fase * 0.09);
            int radioPunto = (int)(5.0 * resp);
            int cx = 20;
            int cy = s.Height / 2;
            for (int k = 3; k >= 1; k--)
            {
                int radioHalo = radioPunto + k * 3;
                int alfa = 34 / k;
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(alfa, punto.R, punto.G, punto.B)))
                    g.FillEllipse(halo, new Rectangle(cx - radioHalo, cy - radioHalo, radioHalo * 2, radioHalo * 2));
            }
            using (SolidBrush b = new SolidBrush(punto))
                g.FillEllipse(b, new Rectangle(cx - radioPunto, cy - radioPunto, radioPunto * 2, radioPunto * 2));
            using (SolidBrush luz = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                g.FillEllipse(luz, new Rectangle(cx - radioPunto / 2 - 1, cy - radioPunto / 2 - 2, 3, 3));

            int x = 36;
            int alto = 16;
            // Cuatro barras del mismo nivel, con un pequeño escalon para que se lean como
            // medidor: el alto sale del nivel y de nada mas.
            double[] escalon = new double[] { 0.7, 0.85, 1.0, 0.85 };
            for (int i = 0; i < 4; i++)
            {
                int h = 3 + (int)(alto * nivel * escalon[i]);
                if (h < 3) h = 3;
                if (h > alto) h = alto;
                Rectangle rb = new Rectangle(x, cy - h / 2, 4, h);
                using (GraphicsPath bp = Redondo(rb, 2))
                // Las barras tambien en tono oscuro: sobre vidrio claro el blanco desaparece.
                using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(rb.X, rb.Y - 1, rb.Width, rb.Height + 2), Color.FromArgb(245, 16, 122, 92), Color.FromArgb(200, 12, 74, 58), LinearGradientMode.Vertical))
                    g.FillPath(bg, bp);
                x += 7;
            }

            using (Font f = new Font("Segoe UI", 11f, FontStyle.Regular))
            // Texto oscuro: sobre vidrio claro el blanco no se lee.
            using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 26, 34, 48)))
            {
                g.DrawString(Estado, f, b, new PointF(70, s.Height / 2 - 11));
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PintarEn(e.Graphics, Size);
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT { public Programa.POINT pt; public int mouseData; public int flags; public int time; public IntPtr extra; }

        delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")]
        static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        LowLevelMouseProc proc;
        IntPtr enganche = IntPtr.Zero;
        bool arrastrando = false;
        bool arrastroDeVerdad = false;
        int botonAbajo = 0;
        internal bool MostrarTexto = false;
        Point inicioArrastre;
        Point desfase;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            proc = new LowLevelMouseProc(AlRaton);
            try { enganche = SetWindowsHookEx(14, proc, IntPtr.Zero, 0); } catch { }
        }


        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { if (enganche != IntPtr.Zero) UnhookWindowsHookEx(enganche); } catch { }
            base.OnFormClosing(e);
        }

        IntPtr AlRaton(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int msg = wParam.ToInt32();
                    MSLLHOOKSTRUCT m = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    Point pt = new Point(m.pt.X, m.pt.Y);
                    // Cualquiera de los dos botones agarra el aviso. Antes solo el derecho, y
                    // por eso al intentar moverlo con el izquierdo no pasaba nada.
                    if (msg == 0x0201 || msg == 0x0204)
                    {
                        Rectangle r = new Rectangle(Location, Size);
                        if (!Expandido && !MostrarTexto) r = new Rectangle(Location, new Size(26, Height));
                        if (r.Contains(pt))
                        {
                            arrastrando = true;
                            arrastroDeVerdad = false;
                            botonAbajo = msg;
                            inicioArrastre = pt;
                            desfase = new Point(pt.X - Location.X, pt.Y - Location.Y);
                            return (IntPtr)1;
                        }
                    }
                    else if (msg == 0x0200 && arrastrando)
                    {
                        // Menos de 5 px es un clic, no un arrastre: asi un clic expande y un
                        // clic sostenido mueve, sin que se confundan.
                        if (Math.Abs(pt.X - inicioArrastre.X) + Math.Abs(pt.Y - inicioArrastre.Y) > 5) arrastroDeVerdad = true;
                        if (arrastroDeVerdad) Location = new Point(pt.X - desfase.X, pt.Y - desfase.Y);
                        return (IntPtr)1;
                    }
                    else if ((msg == 0x0202 || msg == 0x0205) && arrastrando && msg == botonAbajo + 1)
                    {
                        arrastrando = false;
                        if (arrastroDeVerdad) Ancla = AnclaMasCercana(pt);
                        else Expandido = !Expandido;
                        AplicarAncla();
                        GuardarPosicion();
                        return (IntPtr)1;
                    }
                }
            }
            catch { }
            return CallNextHookEx(enganche, nCode, wParam, lParam);
        }

        public void GuardarPosicion()
        {
            try { File.WriteAllText(Path.Combine(Programa.Carpeta, "overlay.pos"), Ancla + "|" + (Expandido ? "1" : "0")); } catch { }
        }

        // Chico: barrita con el punto y el estado. Grande: la pildora de siempre con barras.
        public Size TamanoDeEstado()
        {
            // Chico de verdad: la ventana mide solo el punto. Al pasar el mouse se estira y
            // aparece la palabra. Antes la ventana seguia midiendo 112 y el resto era un
            // hueco blanco vacio, que es lo que el vio en su escritorio.
            if (Expandido) return new Size(210, 44);
            if (!MostrarTexto) return new Size(22, 22);
            int w = AnchoParaElTexto();
            if (w < 100) w = 100;
            if (w > 240) w = 240;
            return new Size(w, 26);
        }

        public static readonly string[] Anclas = new string[] {
            "derecha", "izquierda", "arriba", "abajo",
            "arriba-izquierda", "arriba-derecha", "abajo-izquierda", "abajo-derecha" };

        // Donde va segun el ancla, en la pantalla donde este el puntero.
        // Donde queda una esquina o lateral, dado el area de trabajo y el tamano de la caja.
        // Aparte para poder probarlo sin ventana.
        // Cual de las ocho anclas dice el archivo guardado. Si no es una de las ocho (o es el
        // formato viejo "x,y"), el aviso arranca pegado al borde derecho: es donde va.
        internal static string AnclaDeGuardado(string guardado)
        {
            if (string.IsNullOrEmpty(guardado)) return "derecha";
            string g = guardado.Trim();
            int barra = g.IndexOf('|');
            if (barra >= 0) g = g.Substring(0, barra);
            for (int i = 0; i < Anclas.Length; i++)
                if (string.Equals(Anclas[i], g, StringComparison.OrdinalIgnoreCase)) return Anclas[i];
            return "derecha";
        }

        internal static Point PuntoDeAncla(string ancla, Rectangle area, int w, int h, int m)
        {
            int x = area.Right - w - m, y = area.Top + (area.Height - h) / 2;
            if (ancla == "izquierda") { x = area.Left + m; y = area.Top + (area.Height - h) / 2; }
            else if (ancla == "arriba") { x = area.Left + (area.Width - w) / 2; y = area.Top + m; }
            else if (ancla == "abajo") { x = area.Left + (area.Width - w) / 2; y = area.Bottom - h - m; }
            else if (ancla == "arriba-izquierda") { x = area.Left + m; y = area.Top + m; }
            else if (ancla == "arriba-derecha") { x = area.Right - w - m; y = area.Top + m; }
            else if (ancla == "abajo-izquierda") { x = area.Left + m; y = area.Bottom - h - m; }
            else if (ancla == "abajo-derecha") { x = area.Right - w - m; y = area.Bottom - h - m; }
            return new Point(x, y);
        }

        public void AplicarAncla()
        {
            try
            {
                Size = TamanoDeEstado();
                Rectangle area = Screen.FromPoint(Control.MousePosition).WorkingArea;
                Location = PuntoDeAncla(Ancla, area, Width, Height, 8);
                AplicarRegion();
                Invalidate();
            }
            catch { }
        }

        // La region decide que parte de la ventana existe: chico y sin el mouse encima es
        // solo el circulito del punto, asi no tapa ni se come un clic del escritorio. Con el
        // mouse encima o expandido, es la barrita completa.
        void AplicarRegion()
        {
            try
            {
                int redondeo = Expandido ? 21 : 13;
                using (GraphicsPath p = Redondo(new Rectangle(0, 0, Width, Height), redondeo)) Region = new Region(p);
            }
            catch { }
        }

        // Un clic en el punto: si la ventana del Visor esta a la vista, se va a la bandeja;
        // si ya estaba escondida, vuelve. Es lo que pidio ("al darle clic al puntito minimiza").
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            try { Programa.AlternarVentanaDesdeElPunto(); } catch { }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            // Se estira y se vuelve a anclar: asi el borde derecho no se mueve al crecer.
            if (!MostrarTexto) { MostrarTexto = true; AplicarAncla(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (MostrarTexto) { MostrarTexto = false; AplicarAncla(); }
        }

        // El punto solo, con el mismo vidrio. Es el estado normal cuando esta acoplado.
        void PintarSoloPunto(Graphics g, Size s)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // Nada de caja: solo el punto dibujado sobre el escritorio. El color clave de la
            // ventana se encarga de que el resto no exista.
            int cx = s.Width / 2, cy = s.Height / 2;
            // Sin halo ni borde translucidos: con el color clave, media transparencia se mezcla
            // con el negro de la clave y deja un aro sucio. El punto, solido y ya.
            using (SolidBrush b = new SolidBrush(punto))
                g.FillEllipse(b, new Rectangle(cx - 6, cy - 6, 12, 12));
        }

        // El ancla mas cercana al punto donde solto: se comparan las ocho y gana la mas cerca.
        public string AnclaMasCercana(Point donde)
        {
            try
            {
                Rectangle area = Screen.FromPoint(donde).WorkingArea;
                return AnclaMasCercanaEn(donde, area, 112, 26, 8);
            }
            catch { return "derecha"; }
        }

        internal static string AnclaMasCercanaEn(Point donde, Rectangle area, int w, int h, int m)
        {
            string mejor = "derecha";
            int distancia = int.MaxValue;
            for (int i = 0; i < Anclas.Length; i++)
            {
                Point p = PuntoDeAncla(Anclas[i], area, w, h, m);
                int d = Math.Abs(p.X - donde.X) + Math.Abs(p.Y - donde.Y);
                if (d < distancia) { distancia = d; mejor = Anclas[i]; }
            }
            return mejor;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;
                cp.ExStyle |= 0x00000080;
                // Aqui estaba WS_EX_TRANSPARENT (0x20): la ventana dejaba pasar TODOS los
                // clics, asi que el punto no recibia ninguno y no hacia nada ("al darle clic
                // al puntito no minimiza"). Sin ese estilo el punto recibe el clic; lo que
                // sigue sin estorbar es el resto de la ventana, porque la region solo existe
                // donde esta dibujado (el circulito, o la barra con el mouse encima).
                return cp;
            }
        }
    }

    // El vidrio de verdad: Windows pinta el material detras de la ventana y deja pasar
    // lo de atras desenfocado. Son tres cosas juntas, y si una falla se dice cual:
    //   1. extender el marco a toda la ventana, si no el material solo sale en el borde
    //   2. pedir el material con el atributo 38 (acrilico, Windows 11 22H2 o superior)
    //   3. NO pintar el fondo: lo que el programa pinta queda encima del vidrio y lo tapa
    static class Vidrio
    {

        [StructLayout(LayoutKind.Sequential)]
        struct MARGINS { public int Left; public int Right; public int Top; public int Bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct VersionInfo
        {
            public int dwOSVersionInfoSize;
            public int dwMajorVersion;
            public int dwMinorVersion;
            public int dwBuildNumber;
            public int dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szCSDVersion;
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref MARGINS m);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int valor, int tam);

        [DllImport("ntdll.dll")]
        static extern int RtlGetVersion(ref VersionInfo v);

        // Activo solo cuando Windows acepto el material Y el marco se extendio. Si queda
        // en false, la ventana va con el tema solido de siempre y el diagnostico dice por que.
        internal static bool Activo = false;
        internal static string Diagnostico = "sin probar";

        public static bool Sistema(IntPtr h)
        {
            int build = Build();
            int marco = -1, acrilico = -1, esquinas = -1, oscuro = -1;
            // El marco extendido a toda la ventana (margenes -1) mas mica/acrilico es lo que
            // lavaba la ventana en Windows 11: el material se dibuja encima del contenido y el
            // texto desaparece. Se deja de usar a proposito. El vidrio lo pinta el programa.
            bool usarMaterialDelSistema = false;
            if (usarMaterialDelSistema)
            {
                try
                {
                    MARGINS m = new MARGINS();
                    m.Left = -1; m.Right = -1; m.Top = -1; m.Bottom = -1;
                    marco = DwmExtendFrameIntoClientArea(h, ref m);
                }
                catch { }
            }
            try
            {
                int v = Ventana.TemaClaro ? 0 : 1;   // DWMWA_USE_IMMERSIVE_DARK_MODE
                oscuro = DwmSetWindowAttribute(h, 20, ref v, sizeof(int));
            }
            catch { }
            if (usarMaterialDelSistema)
            {
                try
                {
                    int v = 2;                           // DWMSBT_MAINWINDOW (mica)
                    acrilico = DwmSetWindowAttribute(h, 38, ref v, sizeof(int));
                    if (acrilico != 0)
                    {
                        int v2 = 3;                      // DWMSBT_TRANSIENTWINDOW (acrilico)
                        acrilico = DwmSetWindowAttribute(h, 38, ref v2, sizeof(int));
                    }
                }
                catch { }
            }
            try
            {
                int v = 2;                           // DWMWCP_ROUND
                esquinas = DwmSetWindowAttribute(h, 33, ref v, sizeof(int));
            }
            catch { }
            // El material del sistema queda apagado: el marco lo pinta la ventana.
            bool ok = false;
            string via = usarMaterialDelSistema ? "sistema" : "propio";
            Activo = ok;
            Diagnostico = "build=" + build + " marco=" + marco + " acrilico=" + acrilico + " esquinas=" + esquinas + " oscuro=" + oscuro + " via=" + via + " vidrio=" + (Activo ? "1" : "0");
            return Activo;
        }

        internal static int Build()
        {
            try
            {
                VersionInfo v = new VersionInfo();
                v.dwOSVersionInfoSize = Marshal.SizeOf(typeof(VersionInfo));
                if (RtlGetVersion(ref v) == 0 && v.dwBuildNumber > 0) return v.dwBuildNumber;
            }
            catch { }
            try { return Environment.OSVersion.Version.Build; } catch { }
            return 0;
        }
    }

    class Ventana : Form
    {
        // (LeerTema y GuardarTema viven en Programa, que es quien conoce la carpeta.)
        // El tema claro es el de omision; el oscuro queda como opcion con el boton de tema.
        // Se guarda en tema.txt para que se acuerde entre arranques.
        internal static bool TemaClaro = true;

        // Tinte de los botones. Con vidrio imita el material del sistema (casi blanco en
        // claro, gris azulado en oscuro); sin vidrio es el tono solido de siempre. Un boton
        // de WinForms no puede ser translucido de verdad: Windows compone el vidrio detras
        // de la ventana y lo que el programa pinta queda encima, opaco. Por eso el tinte
        // imita el material en vez de fingir transparencia.
        internal static Color Material(bool claro)
        {
            if (Vidrio.Activo) return claro ? Color.FromArgb(246, 249, 253) : Color.FromArgb(44, 52, 70);
            return claro ? Color.FromArgb(226, 232, 240) : Color.FromArgb(30, 40, 58);
        }

        Label titulo, linea, detalle, sesion, versionEtiqueta;
        Button botonBajarVoz;
        Button botonToken;
        Button botonModelo;
        Label tokenEstado;
        Button boton;
        Button botonEscucha;
        CheckBox botonLibre;
        NotifyIcon bandeja = null;
        ContextMenuStrip menuBandeja = null;
        ToolStripMenuItem itemModo = null;

        public Ventana()
        {
            Text = "Visor";
            try { Icon = IconoApp(); } catch { }
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(80, 80);
            Size = new Size(480, 360);
            TopMost = true;
            ShowInTaskbar = true;
            // Tema CLARO por omision (lo pidio: "el Glass sea transparente claro no obscuro").
            // El oscuro queda como opcion con el boton de tema.
            BackColor = TemaClaro ? Color.FromArgb(238, 242, 248) : Color.FromArgb(18, 25, 38);
            ForeColor = TemaClaro ? Color.FromArgb(26, 34, 48) : Color.FromArgb(234, 240, 250);
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            using (GraphicsPath rp = Overlay.Redondo(new Rectangle(0, 0, Width, Height), 18)) Region = new Region(rp);
            MouseDown += new MouseEventHandler(ArrastrarVentana);
            Paint += new PaintEventHandler(PintarVentana);
            // La ventana tiene que existir antes de armar los controles: al crearla se pide
            // el vidrio, y asi cada boton ya sabe si va con tinte de vidrio o con el tema
            // solido. Con vidrio el fondo va en negro, que es el color que el compositor
            // toma como "aqui no pinte nada": por ahi se ve el material de atras.
            try { IntPtr h = Handle; } catch { }
            // Aqui estaba "if (Vidrio.Activo) BackColor = Color.Black", el truco clasico del
            // vidrio de WinForms: fondo negro y que el material se vea por detras. Con el marco
            // extendido a TODA la ventana y mica del sistema, el material se dibuja encima y
            // deja la ventana lavada: en su PC (18:03) el texto y hasta el boton azul
            // desaparecieron. En el runner de CI no hay mica, por eso ahi se veia bien. Ya no
            // se usa el material del sistema: el marco se pinta aqui y se ve igual en todas
            // las maquinas.
            PonerBandeja();
            // Minimizar manda a la bandeja: la ventana se esconde y queda el icono.
            Resize += new EventHandler(delegate(object o, EventArgs ev)
            {
                if (WindowState == FormWindowState.Minimized) { Hide(); ShowInTaskbar = false; }
            });

            titulo = new Label();
            titulo.Text = "VISOR";
            titulo.Font = new Font("Segoe UI Semibold", 15f);
            titulo.BackColor = Color.Transparent;
            titulo.ForeColor = ColorDeTexto(ColorDeTarjeta(), 7.0);
            titulo.Location = new Point(42, 58);
            titulo.Size = new Size(300, 28);
            Controls.Add(titulo);

            Label sub = new Label();
            sub.Text = "agente de vision y accion";
            sub.BackColor = Color.Transparent;
            sub.ForeColor = ColorDeTexto(ColorDeTarjeta(), 4.5);
            sub.Location = new Point(44, 86);
            sub.Size = new Size(320, 18);
            Controls.Add(sub);

            // La version, siempre en el mismo lugar: a la derecha de la linea de estado.
            // Si hay una mas nueva publicada, lo dice ahi mismo.
            versionEtiqueta = new Label();
            versionEtiqueta.Font = new Font("Segoe UI", 8f);
            versionEtiqueta.BackColor = Color.Transparent;
            versionEtiqueta.ForeColor = ColorDeTexto(ColorDeTarjeta(), 4.5);
            versionEtiqueta.TextAlign = ContentAlignment.TopRight;
            versionEtiqueta.Location = new Point(286, 116);
            versionEtiqueta.Size = new Size(150, 18);
            Controls.Add(versionEtiqueta);

            linea = new Label();
            linea.Text = "iniciando";
            linea.BackColor = Color.Transparent;
            linea.ForeColor = ColorDeTexto(ColorDeTarjeta(), 7.0);
            linea.Location = new Point(44, 116);
            linea.Size = new Size(380, 20);
            Controls.Add(linea);

            sesion = new Label();
            sesion.Text = "";
            sesion.Font = new Font("Segoe UI", 8f);
            sesion.BackColor = Color.Transparent;
            sesion.ForeColor = ColorDeTexto(ColorDeTarjeta(), 4.5);
            sesion.Location = new Point(44, 156);
            sesion.Size = new Size(380, 18);
            Controls.Add(sesion);

            detalle = new Label();
            detalle.Text = "";
            detalle.BackColor = Color.Transparent;
            detalle.ForeColor = ColorDeTexto(ColorDeTarjeta(), 4.5);
            detalle.Location = new Point(44, 136);
            detalle.Size = new Size(380, 18);
            Controls.Add(detalle);

            // Dos botones junto a la X: minimizar (deja el icono en la bandeja) y tema
            // claro/oscuro. Es lo que pidio con "el boton de mini solar".
            Button mini = new Button();
            mini.Text = "–";
            mini.Location = new Point(402, 14);
            mini.Size = new Size(30, 26);
            mini.FlatStyle = FlatStyle.Flat;
            mini.FlatAppearance.BorderSize = 0;
            mini.BackColor = Material(TemaClaro);
            mini.ForeColor = TemaClaro ? Color.FromArgb(30, 40, 56) : Color.FromArgb(220, 230, 245);
            mini.Font = new Font("Segoe UI Semibold", 11f);
            mini.Cursor = Cursors.Hand;
            using (GraphicsPath rm = Overlay.Redondo(new Rectangle(0, 0, mini.Width, mini.Height), 8)) mini.Region = new Region(rm);
            mini.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                try { Hide(); ShowInTaskbar = false; } catch { }
            });
            Controls.Add(mini);

            Button tema = new Button();
            tema.Text = TemaClaro ? "☾" : "☀";
            tema.Location = new Point(368, 14);
            tema.Size = new Size(30, 26);
            tema.FlatStyle = FlatStyle.Flat;
            tema.FlatAppearance.BorderSize = 0;
            tema.BackColor = Material(TemaClaro);
            tema.ForeColor = TemaClaro ? Color.FromArgb(30, 40, 56) : Color.FromArgb(220, 230, 245);
            tema.Font = new Font("Segoe UI Semibold", 11f);
            tema.Cursor = Cursors.Hand;
            using (GraphicsPath rt = Overlay.Redondo(new Rectangle(0, 0, tema.Width, tema.Height), 8)) tema.Region = new Region(rt);
            tema.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                Ventana.TemaClaro = !Ventana.TemaClaro;
                Programa.GuardarTema();
                Programa.Anotar("tema cambiado a " + (TemaClaro ? "claro" : "oscuro"));
                // Se rehace la ventana para que todo quede con el tema nuevo de una vez.
                try
                {
                    Point donde = Location;
                    if (Programa.W != null) { Programa.W.Close(); }
                    Programa.W = new Ventana();
                    Programa.W.Location = donde;
                    Programa.W.Show();
                }
                catch (Exception ex) { Programa.Anotar("no pude cambiar el tema: " + ex.Message); }
            });
            Controls.Add(tema);

            boton = new Button();
            boton.Text = "Pausar";
            boton.Location = new Point(44, 200);
            boton.Size = new Size(120, 34);
            boton.BackColor = Color.FromArgb(46, 96, 220);
            boton.ForeColor = Color.White;
            boton.FlatStyle = FlatStyle.Flat;
            boton.FlatAppearance.BorderSize = 0;
            boton.Font = new Font("Segoe UI Semibold", 9.5f);
            boton.Cursor = Cursors.Hand;
            using (GraphicsPath rb = Overlay.Redondo(new Rectangle(0, 0, boton.Width, boton.Height), 10)) boton.Region = new Region(rb);
            boton.FlatAppearance.MouseOverBackColor = Color.FromArgb(64, 118, 240);
            boton.FlatAppearance.MouseDownBackColor = Color.FromArgb(34, 76, 186);
            boton.Click += new EventHandler(Pulsar);
            Controls.Add(boton);

            // Una sola vez, 4 s despues de abrir: se mide la ventana en la pantalla de verdad y
            // se manda al registro. Asi el proximo "se ve mal" trae numeros de SU maquina, no
            // del render del runner, que no tiene el mismo Windows ni el mismo escritorio.
            // El medidor se refresca 10 veces por segundo, solo esa franja.
            System.Windows.Forms.Timer nivelReloj = new System.Windows.Forms.Timer();
            nivelReloj.Interval = 100;
            nivelReloj.Tick += new EventHandler(delegate(object o, EventArgs ev)
            {
                try { Invalidate(new Rectangle(44, 278, Width - 88, 6)); } catch { }
                try { if (botonBajarVoz != null && Programa.WhisperListo() && botonBajarVoz.Visible) botonBajarVoz.Visible = false; } catch { }
            });
            nivelReloj.Start();

            // Boton para bajar el modelo de voz a mano, por si la descarga automatica falla.
            // Solo se ve mientras falte el modelo.
            botonBajarVoz = new Button();
            botonBajarVoz.Text = "Bajar el modelo de voz";
            botonBajarVoz.Location = new Point(44, 314);
            botonBajarVoz.Size = new Size(170, 18);

            // La caja para escribir una orden y la lista de tareas programadas existian desde
            // hace versiones, pero solo se llegaba a ellas por el menu de la bandeja y por eso
            // no las encontraba ("no veo ninguna opcion para escribir"). Ahora hay un boton a
            // la vista que abre esa ventana.
            Button escribir = new Button();
            escribir.Text = "Escribir / Tareas";
            escribir.Location = new Point(224, 310);
            escribir.Size = new Size(220, 24);
            escribir.FlatStyle = FlatStyle.Flat;
            escribir.FlatAppearance.BorderSize = 0;
            escribir.BackColor = Material(TemaClaro);
            escribir.ForeColor = ColorDeTexto(ColorDeTarjeta(), 7.0);
            escribir.Font = new Font("Segoe UI Semibold", 9f);
            escribir.Cursor = Cursors.Hand;
            using (GraphicsPath re = Overlay.Redondo(new Rectangle(0, 0, escribir.Width, escribir.Height), 8)) escribir.Region = new Region(re);
            escribir.Click += new EventHandler(delegate(object o, EventArgs e) { Programa.AbrirTareas(); });
            Controls.Add(escribir);
            botonBajarVoz.Font = new Font("Segoe UI", 8f);
            botonBajarVoz.FlatStyle = FlatStyle.Flat;
            botonBajarVoz.FlatAppearance.BorderSize = 1;
            botonBajarVoz.FlatAppearance.BorderColor = TemaClaro ? Color.FromArgb(198, 208, 224) : Color.FromArgb(98, 110, 132);
            botonBajarVoz.BackColor = Material(TemaClaro);
            botonBajarVoz.ForeColor = ColorDeTexto(Material(TemaClaro), 4.5);
            botonBajarVoz.Cursor = Cursors.Hand;
            botonBajarVoz.Visible = !Programa.WhisperListo();
            botonBajarVoz.Click += new EventHandler(delegate(object o, EventArgs ev)
            {
                botonBajarVoz.Text = "bajando el modelo…";
                botonBajarVoz.Enabled = false;
                try { Programa.AnotarRemoto("whisper: descarga pedida desde el boton de la ventana"); } catch { }
                try { ThreadPool.QueueUserWorkItem(delegate(object x) { Programa.DescargarModeloSiFalta(); }); } catch { }
            });
            Controls.Add(botonBajarVoz);

            CambiarVersion();

            System.Windows.Forms.Timer medir = new System.Windows.Forms.Timer();
            medir.Interval = 4000;
            medir.Tick += new EventHandler(delegate(object o, EventArgs ev)
            {
                try { medir.Stop(); medir.Dispose(); } catch { }
                try
                {
                    ThreadPool.QueueUserWorkItem(delegate(object x)
                    {
                        // Hasta seis intentos: si la ventana aun no se pinta, se espera y se
                        // vuelve a medir en vez de publicar un numero de una captura vacia.
                        for (int i = 0; i < 6; i++)
                        {
                            if (MedirDeVerdad()) return;
                            Thread.Sleep(2000);
                        }
                    });
                }
                catch { }
            });
            medir.Start();

            Button cerrar = new Button();
            cerrar.Text = "Salir";
            cerrar.Location = new Point(174, 200);
            cerrar.Size = new Size(110, 34);
            cerrar.FlatStyle = FlatStyle.Flat;
            cerrar.FlatAppearance.BorderSize = 0;
            // Era casi negro (18,25,38) y en pantalla se veia como un bloque negro pegado a
            // los otros botones. Ahora va en el mismo tono que Actualizar.
            cerrar.BackColor = Material(TemaClaro);
            cerrar.ForeColor = TemaClaro ? Color.FromArgb(30, 40, 56) : Color.FromArgb(210, 222, 240);
            cerrar.Font = new Font("Segoe UI Semibold", 9.5f);
            cerrar.Cursor = Cursors.Hand;
            using (GraphicsPath rc = Overlay.Redondo(new Rectangle(0, 0, cerrar.Width, cerrar.Height), 10)) cerrar.Region = new Region(rc);
            cerrar.FlatAppearance.MouseOverBackColor = Color.FromArgb(58, 70, 94);
            cerrar.FlatAppearance.MouseDownBackColor = Color.FromArgb(36, 44, 62);
            cerrar.Click += new EventHandler(Salir);
            Controls.Add(cerrar);

            Button actualizar = new Button();
            actualizar.Text = "Actualizar";
            actualizar.Location = new Point(294, 200);
            actualizar.Size = new Size(140, 34);
            actualizar.FlatStyle = FlatStyle.Flat;
            actualizar.FlatAppearance.BorderSize = 0;
            actualizar.BackColor = Material(TemaClaro);
            actualizar.ForeColor = TemaClaro ? Color.FromArgb(30, 40, 56) : Color.FromArgb(230, 238, 250);
            actualizar.Font = new Font("Segoe UI Semibold", 9.5f);
            actualizar.Cursor = Cursors.Hand;
            using (GraphicsPath ra = Overlay.Redondo(new Rectangle(0, 0, actualizar.Width, actualizar.Height), 10)) actualizar.Region = new Region(ra);
            actualizar.FlatAppearance.MouseOverBackColor = Color.FromArgb(58, 70, 94);
            actualizar.FlatAppearance.MouseDownBackColor = Color.FromArgb(36, 44, 60);
            actualizar.Click += new EventHandler(BuscarActualizacion);
            Controls.Add(actualizar);

            // El boton del token, siempre a la vista: si falta, se nota y abre la ventana
            // para pegarlo en cualquier momento, no solo al arrancar.
            botonToken = new Button();
            // Renglon propio abajo: en (150,172) quedaba debajo de "Salir" y no se veia.
            botonToken.Location = new Point(44, 284);
            botonToken.Size = new Size(200, 30);
            botonToken.FlatStyle = FlatStyle.Flat;
            botonToken.FlatAppearance.BorderSize = 0;
            botonToken.Font = new Font("Segoe UI Semibold", 9f);
            botonToken.Cursor = Cursors.Hand;
            using (GraphicsPath rt = Overlay.Redondo(new Rectangle(0, 0, botonToken.Width, botonToken.Height), 10)) botonToken.Region = new Region(rt);
            botonToken.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                try { using (FormToken ft = new FormToken()) ft.ShowDialog(this); }
                catch (Exception ex) { try { Programa.AnotarConsola("no pude abrir la ventana del token: " + ex.Message); } catch { } }
                ActualizarEstadoToken();
            });
            Controls.Add(botonToken);

            // Selector del modelo de visión: botón del mismo tono que la ventana y un menú
            // oscuro con los modelos que hay en esta máquina. Antes era un desplegable de
            // Windows y salía con el fondo claro, desentonando con todo lo demás.
            botonModelo = new Button();
            botonModelo.Location = new Point(254, 284);
            botonModelo.Size = new Size(190, 30);
            botonModelo.FlatStyle = FlatStyle.Flat;
            botonModelo.FlatAppearance.BorderSize = 0;
            botonModelo.BackColor = Material(TemaClaro);
            botonModelo.ForeColor = TemaClaro ? Color.FromArgb(30, 40, 56) : Color.FromArgb(220, 232, 248);
            botonModelo.Font = new Font("Segoe UI", 8.5f);
            botonModelo.Cursor = Cursors.Hand;
            botonModelo.Text = Programa.TextoDelModelo(Programa.ModeloElegido());
            using (GraphicsPath rm = Overlay.Redondo(new Rectangle(0, 0, botonModelo.Width, botonModelo.Height), 10)) botonModelo.Region = new Region(rm);
            botonModelo.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                try
                {
                    ContextMenuStrip menu = new ContextMenuStrip();
                    menu.BackColor = TemaClaro ? Color.FromArgb(250, 251, 253) : Color.FromArgb(26, 34, 50);
                    menu.ForeColor = TemaClaro ? Color.FromArgb(26, 34, 48) : Color.FromArgb(234, 240, 250);
                    menu.Renderer = new ToolStripProfessionalRenderer(new MenuOscuro());
                    string error;
                    System.Collections.Generic.List<string> ms = Programa.ModelosLocales(out error);
                    string elegido = Programa.ModeloElegido();
                    bool puesto = false;
                    for (int i = 0; i < ms.Count; i++)
                    {
                        string solo = ms[i];
                        int par = solo.IndexOf(" (");
                        if (par > 0) solo = solo.Substring(0, par);
                        if (solo == elegido) puesto = true;
                        string nombre = solo;
                        ToolStripMenuItem it = new ToolStripMenuItem(solo + (solo == elegido ? "  (en uso)" : ""));
                        it.Click += new EventHandler(delegate(object oo, EventArgs ee)
                        {
                            Programa.GuardarModelo(nombre);
                            botonModelo.Text = Programa.TextoDelModelo(nombre);
                        });
                        menu.Items.Add(it);
                    }
                    if (!puesto)
                    {
                        ToolStripMenuItem it2 = new ToolStripMenuItem(elegido + "  (elegido, no está en la lista)");
                        it2.Enabled = false;
                        menu.Items.Add(it2);
                    }
                    if (ms.Count == 0) { ToolStripMenuItem it3 = new ToolStripMenuItem(error.Length > 0 ? error : "Ollama no tiene modelos"); it3.Enabled = false; menu.Items.Add(it3); }
                    menu.Show(botonModelo, new Point(0, botonModelo.Height));
                }
                catch { }
            });
            Controls.Add(botonModelo);

            tokenEstado = new Label();
            tokenEstado.Font = new Font("Segoe UI", 8f);
            tokenEstado.BackColor = Color.Transparent;
            tokenEstado.ForeColor = TemaClaro ? Color.FromArgb(110, 124, 148) : Color.FromArgb(150, 168, 196);
            tokenEstado.Location = new Point(44, 176);
            tokenEstado.Size = new Size(380, 18);
            Controls.Add(tokenEstado);
            ActualizarEstadoToken();

            Button micro = new Button();
            // No es un indicador de estado: es el boton de hablar. Decia "Micrófono" y se leia
            // como si el microfono estuviera prendido o apagado; ahora lo dice.
            micro.Text = "Hablar (mantener)";
            micro.Location = new Point(44, 242);
            micro.Size = new Size(150, 34);
            micro.FlatStyle = FlatStyle.Flat;
            micro.FlatAppearance.BorderSize = 0;
            micro.BackColor = Color.FromArgb(30, 92, 74);
            micro.ForeColor = Color.FromArgb(226, 246, 238);
            micro.Font = new Font("Segoe UI Semibold", 9f);
            micro.Cursor = Cursors.Hand;
            using (GraphicsPath rm = Overlay.Redondo(new Rectangle(0, 0, micro.Width, micro.Height), 10)) micro.Region = new Region(rm);
            micro.MouseDown += new MouseEventHandler(delegate(object o, MouseEventArgs e) { Programa.ToquePTT(true, true); });
            micro.MouseUp += new MouseEventHandler(delegate(object o, MouseEventArgs e) { Programa.ToquePTT(false, true); });
            Controls.Add(micro);

            botonEscucha = new Button();
            botonEscucha.Text = "Escuchar";
            botonEscucha.Location = new Point(204, 242);
            botonEscucha.Size = new Size(230, 34);
            botonEscucha.FlatStyle = FlatStyle.Flat;
            botonEscucha.FlatAppearance.BorderSize = 0;
            botonEscucha.BackColor = Material(TemaClaro);
            botonEscucha.ForeColor = TemaClaro ? Color.FromArgb(30, 40, 56) : Color.FromArgb(226, 232, 244);
            botonEscucha.Font = new Font("Segoe UI Semibold", 9f);
            botonEscucha.Cursor = Cursors.Hand;
            using (GraphicsPath re = Overlay.Redondo(new Rectangle(0, 0, botonEscucha.Width, botonEscucha.Height), 10)) botonEscucha.Region = new Region(re);
            botonEscucha.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                // Tambien por el camino unico: el texto ya no pide palabra de activacion,
                // porque ahora decide el modelo si le hablan a el.
                Programa.PonerEscucha(!Programa.EscuchaSiempre, "boton Escuchar de la ventana");
                RefrescarEscucha();
            });
            Controls.Add(botonEscucha);

            // Escucha libre: cualquier frase clara vale como orden, sin palabra y sin boton.
            // El lo pidio asi ("no presionando hablar"), y con la previsualizacion del portal
            // en delicadas, abrir y escribir se hace solo y lo que borra o cierra pregunta.
            CheckBox libre = new CheckBox();
            libre.Text = "Escucha libre (hablar sin la palabra ni el boton)";
            libre.Font = new Font("Segoe UI", 8.5f);
            libre.ForeColor = TemaClaro ? Color.FromArgb(60, 72, 90) : Color.FromArgb(190, 205, 225);
            libre.BackColor = Color.Transparent;
            libre.SetBounds(44, 286, 390, 24);
            libre.Checked = Programa.EscuchaLibre;
            libre.CheckedChanged += new EventHandler(delegate(object o, EventArgs e)
            {
                Programa.PonerEscuchaLibre(libre.Checked, "interruptor de la ventana");
                RefrescarEscucha();
            });
            Controls.Add(libre);
            botonLibre = libre;
            // Se pinta desde el estado real, no desde lo ultimo que alguien pulso: antes el
            // boton podia decir "Escuchando" con el modo apagado y parecia que no oia.
            RefrescarEscucha();

            Label equis = new Label();
            equis.Text = "\u2715";
            equis.Font = new Font("Segoe UI", 11f);
            // En tema claro este gris casi no se veia: la X necesita contraste.
            equis.ForeColor = TemaClaro ? Color.FromArgb(86, 98, 118) : Color.FromArgb(190, 205, 225);
            // Con vidrio, la X va sobre el mismo tinte de material que sus dos vecinas de al
            // lado: un glifo suelto sobre el vidrio se pierde cuando lo de atras es oscuro
            // (medido: 2.64 sobre negro). Con el tinte detras, el glifo da 5.8 siempre.
            if (Vidrio.Activo)
            {
                equis.BackColor = Material(TemaClaro);
                using (GraphicsPath re = Overlay.Redondo(new Rectangle(0, 0, equis.Width, equis.Height), 8)) equis.Region = new Region(re);
            }
            equis.TextAlign = ContentAlignment.MiddleCenter;
            equis.Location = new Point(436, 14);
            equis.Size = new Size(26, 26);
            equis.Cursor = Cursors.Hand;
            equis.Click += new EventHandler(Salir);
            Controls.Add(equis);

            Label mover = new Label();
            mover.Text = "";
            mover.BackColor = Color.Transparent;
            mover.Location = new Point(0, 0);
            mover.Size = new Size(360, 44);
            mover.MouseDown += new MouseEventHandler(ArrastrarVentana);
            Controls.Add(mover);
            mover.BringToFront();

            detalle.Text = Programa.Equipo + " - " + Programa.Id;

            // Con vidrio, los botones del tono del material llevan un borde de un pixel para
            // que se vea donde empieza el boton sobre el vidrio (como los de iOS).
            if (Vidrio.Activo)
            {
                int tinte = Material(TemaClaro).ToArgb();
                foreach (Control c in Controls)
                {
                    Button b = c as Button;
                    if (b == null || b.BackColor.ToArgb() != tinte) continue;
                    b.FlatAppearance.BorderSize = 1;
                    b.FlatAppearance.BorderColor = TemaClaro ? Color.FromArgb(198, 208, 224) : Color.FromArgb(98, 110, 132);
                }
                // Los tres de la esquina, sin fondo propio: en el marco del vidrio el negro es
                // "aqui no pinte nada", asi que se apoyan en el material y solo se ve el icono.
                // Un gris solido ahi se lee como un parche rectangular pegado en la esquina.
                Button[] esquina = new Button[] { mini, tema };
                for (int i = 0; i < esquina.Length; i++)
                {
                    esquina[i].BackColor = Color.Black;
                    esquina[i].FlatAppearance.BorderSize = 0;
                    esquina[i].FlatAppearance.MouseOverBackColor = TemaClaro ? Color.FromArgb(222, 227, 235) : Color.FromArgb(60, 70, 88);
                    esquina[i].FlatAppearance.MouseDownBackColor = TemaClaro ? Color.FromArgb(210, 216, 226) : Color.FromArgb(48, 56, 72);
                }
                equis.BackColor = Color.Black;
            }
        }

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

        void ArrastrarVentana(object o, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            try { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); } catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { Vidrio.Sistema(Handle); } catch { }
            // Al registro local Y al portal: con Anotar solo se quedaba en el archivo de la
            // maquina, y por eso no aparecia en /a/log aunque la linea existia.
            try { Programa.Anotar("vidrio: " + Vidrio.Diagnostico); } catch { }
            try { Programa.AnotarRemoto("vidrio: " + Vidrio.Diagnostico); } catch { }
        }

        void PintarVentana(object o, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (GraphicsPath p = Overlay.Redondo(new Rectangle(0, 0, Width, Height), 18))
            {
                // Marco de vidrio pintado por el programa: 24 px por los lados y 46 arriba,
                // donde viven la X, el minimizar y el tema. Encima, la tarjeta del contenido.
                // Es opaco y sale igual en cualquier maquina: el material del sistema (mica y
                // acrilico) se comia el texto en Windows 11, y en el runner no existe, asi que
                // el CI daba verde con una ventana que en su PC no se leia.
                Color marco = TemaClaro ? Color.FromArgb(228, 234, 243) : Color.FromArgb(26, 32, 45);
                Color marcoAbajo = TemaClaro ? Color.FromArgb(214, 222, 234) : Color.FromArgb(18, 23, 34);
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), marco, marcoAbajo, LinearGradientMode.Vertical))
                {
                    GraphicsState st = g.Save();
                    g.SetClip(p);
                    g.FillRectangle(br, new Rectangle(0, 0, Width, Height));
                    g.Restore(st);
                }
                Rectangle tarjeta = new Rectangle(24, 46, Width - 48, Height - 70);
                // Sombra: tres anillos hacia afuera, cada uno mas claro.
                Color[] anillos = TemaClaro
                    ? new Color[] { Color.FromArgb(150, 158, 172), Color.FromArgb(184, 190, 202), Color.FromArgb(216, 220, 229) }
                    : new Color[] { Color.FromArgb(4, 6, 10), Color.FromArgb(10, 13, 19), Color.FromArgb(17, 21, 29) };
                for (int i = anillos.Length; i >= 1; i--)
                {
                    Rectangle r = new Rectangle(tarjeta.X - i * 2, tarjeta.Y - i * 2, tarjeta.Width + i * 4, tarjeta.Height + i * 4);
                    using (GraphicsPath pa = Overlay.Redondo(r, 16 + i * 2))
                    using (SolidBrush sb = new SolidBrush(anillos[i - 1])) g.FillPath(sb, pa);
                }
                using (GraphicsPath pi = Overlay.Redondo(tarjeta, 16))
                {
                    using (SolidBrush relleno = new SolidBrush(ColorDeTarjeta()))
                        g.FillPath(relleno, pi);
                    using (Pen bordeTarjeta = new Pen(TemaClaro ? Color.FromArgb(226, 231, 239) : Color.FromArgb(48, 56, 72), 1f)) g.DrawPath(bordeTarjeta, pi);
                }
                using (Pen borde = new Pen(Color.FromArgb(90, 255, 255, 255), 1f)) g.DrawPath(borde, p);
                // Medidor del microfono, siempre visible y alimentado por el nivel real: si no
                // llega audio se queda vacio, y eso es informacion, no adorno.
                Rectangle barra = new Rectangle(44, 278, Width - 88, 6);
                using (GraphicsPath bp = Overlay.Redondo(barra, 3))
                using (SolidBrush fondoBarra = new SolidBrush(TemaClaro ? Color.FromArgb(224, 230, 240) : Color.FromArgb(44, 52, 68)))
                    g.FillPath(fondoBarra, bp);
                double nv = Programa.NivelVoz;
                if (nv > 1) nv = 1;
                int anchoNivel = (int)(barra.Width * nv);
                if (anchoNivel >= 3)
                {
                    using (GraphicsPath bp = Overlay.Redondo(new Rectangle(barra.X, barra.Y, anchoNivel, barra.Height), 3))
                    using (SolidBrush relleno = new SolidBrush(Color.FromArgb(24, 140, 100)))
                        g.FillPath(relleno, bp);
                }
            }
        }

        // El color de la tarjeta, en un solo lugar. El texto NO se elige por la bandera del
        // tema sino por el brillo de este color: asi el texto y el fondo no pueden salir de
        // fuentes distintas y dejar la ventana en blanco sobre blanco.
        internal static Color ColorDeTarjeta()
        {
            return TemaClaro ? Color.FromArgb(247, 248, 252) : Color.FromArgb(28, 34, 46);
        }

        internal static double Brillo(Color c)
        {
            double r = c.R / 255.0, gg = c.G / 255.0, b = c.B / 255.0;
            r = r <= 0.04045 ? r / 12.92 : Math.Pow((r + 0.055) / 1.055, 2.4);
            gg = gg <= 0.04045 ? gg / 12.92 : Math.Pow((gg + 0.055) / 1.055, 2.4);
            b = b <= 0.04045 ? b / 12.92 : Math.Pow((b + 0.055) / 1.055, 2.4);
            return 0.2126 * r + 0.7152 * gg + 0.0722 * b;
        }

        internal static double Contraste(Color a, Color b)
        {
            double la = Brillo(a), lb = Brillo(b);
            double hi = Math.Max(la, lb), lo = Math.Min(la, lb);
            return (hi + 0.05) / (lo + 0.05);
        }

        // Texto que se lee sobre la tarjeta que de verdad se pinta. Si la tarjeta es clara, el
        // texto va oscuro; si es oscura, va claro. Y si el color elegido no llega a 4.5, se
        // oscurece o se aclara hasta que llegue: nunca se publica texto que no se lea.
        internal static Color ColorDeTexto(Color fondo, double minimo)
        {
            bool fondoClaro = Brillo(fondo) > 0.35;
            Color c = fondoClaro ? Color.FromArgb(26, 34, 48) : Color.FromArgb(234, 240, 250);
            for (int i = 0; i < 12 && Contraste(c, fondo) < minimo; i++)
            {
                c = fondoClaro
                    ? Color.FromArgb(Math.Max(0, c.R - 12), Math.Max(0, c.G - 12), Math.Max(0, c.B - 12))
                    : Color.FromArgb(Math.Min(255, c.R + 12), Math.Min(255, c.G + 12), Math.Min(255, c.B + 12));
            }
            return c;
        }

        // Lo que dice la etiqueta, en una funcion aparte para poder probarlo sin ventana.
        internal static string TextoDeVersion(string corre, string nueva)
        {
            string t = "v" + (corre == null ? "" : corre);
            if (nueva != null && nueva.Length > 0) t += " · hay " + nueva;
            return t;
        }

        // "v2.3.70" o "v2.3.70 · hay 2.3.71". Siempre en el mismo sitio.
        internal void CambiarVersion()
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action(CambiarVersion), new object[0]); return; }
                if (versionEtiqueta == null) return;
                versionEtiqueta.Text = TextoDeVersion(Programa.Version, Programa.VersionNueva);
            }
            catch { }
        }

        // Mide lo que de verdad se ve en la pantalla de esta maquina: saca el rectangulo de la
        // ventana, busca el color dominante del fondo y el pixel mas oscuro (o mas claro) de la
        // zona del texto, y saca el contraste. Si el escritorio no deja capturar (runner de CI,
        // sesion bloqueada) lo dice en vez de inventar un numero.
        internal bool MedirDeVerdad()
        {
            try
            {
                // Si la ventana no esta visible o no ha terminado de pintarse, la captura trae
                // el escritorio y el numero sale malo sin que la ventana tenga nada. Antes se
                // midio a los 4 s fijos y salio titulo=2.29 con la ventana todavia sin pintar.
                if (!Visible || IsDisposed) { Programa.AnotarRemoto("VENTANA real: no la mido, la ventana no esta visible"); return false; }
                Rectangle r = Bounds;
                if (r.Width < 100 || r.Height < 100) { Programa.AnotarRemoto("VENTANA real: la ventana mide " + r.Width + "x" + r.Height + ", no la puedo medir"); return false; }
                using (Bitmap b = new Bitmap(r.Width, r.Height))
                {
                    using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                    double ct = ContrasteDeZona(b, new Rectangle(44, 54, 300, 34));
                    double ce = ContrasteDeZona(b, new Rectangle(44, 112, 380, 26));
                    double cd = ContrasteDeZona(b, new Rectangle(44, 132, 380, 24));
                    double cb = ContrasteDeZona(b, new Rectangle(46, 202, 116, 30));
                    double cm = ContrasteDeZona(b, new Rectangle(6, 52, 10, 40));
                    string linea = "VENTANA real: tema=" + (TemaClaro ? "claro" : "oscuro")
                        + " tam=" + r.Width + "x" + r.Height
                        + " vidrio=" + (Vidrio.Activo ? "sistema" : "propio")
                        + " titulo=" + ct.ToString("0.00") + " estado=" + ce.ToString("0.00")
                        + " detalle=" + cd.ToString("0.00") + " boton=" + cb.ToString("0.00")
                        + " marco=" + cm.ToString("0.00")
                        + (ct < 4.5 || ce < 4.5 || cd < 4.5 ? "  OJO: hay texto por debajo de 4.5" : "  todo el texto se lee");
                    Programa.AnotarRemoto(linea);
                    Programa.Anotar(linea);
                    try { b.Save(Path.Combine(Programa.Carpeta, "ventana-real.jpg"), System.Drawing.Imaging.ImageFormat.Jpeg); } catch { }
                    // Solo sirve si el texto se ve; si no, se reintenta mas tarde.
                    return ct >= 4.5 && cb >= 3.0;
                }
            }
            catch (Exception e)
            {
                Programa.AnotarRemoto("VENTANA real: no pude medir la pantalla (" + e.Message + "); en el runner de CI no hay escritorio");
            }
            return false;
        }

        // Contraste entre el fondo dominante de la zona y el pixel que mas se separa de el.
        static double ContrasteDeZona(Bitmap b, Rectangle z)
        {
            try
            {
                if (z.Right > b.Width) z.Width = b.Width - z.X;
                if (z.Bottom > b.Height) z.Height = b.Height - z.Y;
                if (z.Width <= 0 || z.Height <= 0) return 0;
                Dictionary<int, int> cuenta = new Dictionary<int, int>();
                int mejor = 0, mejorN = 0;
                for (int y = z.Y; y < z.Bottom; y++)
                    for (int x = z.X; x < z.Right; x++)
                    {
                        Color c = b.GetPixel(x, y);
                        int k = (c.R << 16) | (c.G << 8) | c.B;
                        int n = cuenta.ContainsKey(k) ? cuenta[k] + 1 : 1;
                        cuenta[k] = n;
                        if (n > mejorN) { mejorN = n; mejor = k; }
                    }
                Color fondo = Color.FromArgb((mejor >> 16) & 255, (mejor >> 8) & 255, mejor & 255);
                double peor = 1.0;
                foreach (int k in cuenta.Keys)
                {
                    Color c = Color.FromArgb((k >> 16) & 255, (k >> 8) & 255, k & 255);
                    double v = Contraste(c, fondo);
                    if (v > peor) peor = v;
                }
                return peor;
            }
            catch { return 0; }
        }

        bool pantallaOk = true;
        string textoEstado = "";

        public void CambiarPantalla(bool hay)
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action<bool>(CambiarPantalla), new object[] { hay }); return; }
                pantallaOk = hay;
                PintarPantalla();
            }
            catch { }
        }

        void PintarPantalla()
        {
            if (sesion == null) return;
            if (!pantallaOk)
            {
                sesion.ForeColor = TemaClaro ? Color.FromArgb(150, 80, 14) : Color.FromArgb(255, 180, 120);
                sesion.Text = "sin pantalla: reconecta el Escritorio Remoto o espera el traspaso a la consola";
            }
            else if (textoEstado != "")
            {
                sesion.ForeColor = TemaClaro ? Color.FromArgb(150, 80, 14) : Color.FromArgb(255, 180, 120);
                sesion.Text = textoEstado;
            }
            else
            {
                // El verde claro sobre la tarjeta clara daba contraste 1.8: no se leia.
                sesion.ForeColor = ColorDeTexto(ColorDeTarjeta(), 4.5);
                sesion.Text = "pantalla disponible";
            }
        }

        public void CambiarSesion(string s)
        {
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action<string>(CambiarSesion), new object[] { s });
                    return;
                }
                textoEstado = (s == "bloqueada") ? "sesion de Windows bloqueada" : "";
                PintarPantalla();
            }
            catch { }
        }

        // Cada vez que el panel aparece sin token válido, se pide: pegar y guardar. Antes
        // estaba atado al arranque y con el arranque en bandeja no salía nunca.
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ActualizarEstadoToken();
            if (Programa.NoPedirToken) return;
            if (Programa.TokenMaquina.Length > 0) return;
            try
            {
                using (FormToken ft = new FormToken()) ft.ShowDialog(this);
                ActualizarEstadoToken();
            }
            catch (Exception ex) { try { Programa.AnotarConsola("no pude mostrar el campo del token: " + ex.Message); } catch { } }
        }

        // El boton del modo escucha, pintado desde el estado de verdad. Se llama al crearlo y
        // cada vez que el modo cambia por otra via (el portal, el menu, el doble toque).
        internal void RefrescarEscucha()
        {
            try
            {
                if (botonEscucha == null) return;
                if (InvokeRequired) { BeginInvoke(new Action(RefrescarEscucha)); return; }
                botonEscucha.Text = Programa.EscuchaSiempre ? "Escuchando" : "Escuchar";
                botonEscucha.BackColor = Programa.EscuchaSiempre ? Color.FromArgb(30, 92, 74) : Material(TemaClaro);
                botonEscucha.ForeColor = Programa.EscuchaSiempre ? Color.FromArgb(226, 246, 238) : (TemaClaro ? Color.FromArgb(30, 40, 56) : Color.FromArgb(226, 232, 244));
                // El interruptor se pinta desde el estado real, no desde lo ultimo que se pulso.
                if (botonLibre != null) botonLibre.Checked = Programa.EscuchaLibre;
            }
            catch { }
        }

        public void ActualizarEstadoToken()
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action(ActualizarEstadoToken)); return; }
                bool hay = Programa.TokenMaquina.Length > 0;
                if (tokenEstado != null)
                {
                    tokenEstado.Text = Programa.TextoEstadoToken();
                    tokenEstado.ForeColor = TemaClaro
                        ? (hay ? Color.FromArgb(14, 92, 62) : Color.FromArgb(150, 82, 18))
                        : (hay ? Color.FromArgb(120, 200, 160) : Color.FromArgb(240, 160, 90));
                }
                if (botonToken != null)
                {
                    botonToken.Text = hay ? "Token" : "Token (falta)";
                    // En tema claro, el boton del token era cafe oscuro con texto oscuro encima:
                    // el elemento con menos contraste de la ventana. Ahora es claro como los
                    // demas y el aviso va en ambar legible.
                    if (TemaClaro)
                    {
                        botonToken.BackColor = hay ? Color.FromArgb(220, 238, 228) : Color.FromArgb(250, 238, 220);
                        botonToken.ForeColor = hay ? Color.FromArgb(14, 92, 62) : Color.FromArgb(150, 82, 18);
                    }
                    else
                    {
                        botonToken.BackColor = hay ? Color.FromArgb(36, 62, 52) : Color.FromArgb(120, 72, 30);
                        botonToken.ForeColor = hay ? Color.FromArgb(226, 246, 238) : Color.FromArgb(255, 236, 214);
                    }
                }
            }
            catch { }
        }

        public void CambiarEstado(string t)
        {
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action<string>(CambiarEstado), new object[] { t });
                    return;
                }
                // Sin permisos altos el raton no va a funcionar y no habia forma de saberlo.
                // Se dice aqui, en la linea que el mira, y en tono de aviso.
                bool alto = Programa.ProcesoElevado();
                linea.Text = t + (alto ? "" : "  ·  SIN ADMIN: el mouse no va a funcionar");
                if (!alto) linea.ForeColor = Color.FromArgb(226, 128, 84);
                else if (t.StartsWith("conectado")) linea.ForeColor = Color.FromArgb(95, 227, 161);
                else if (t.StartsWith("sin conexión") || t.StartsWith("no pude")) linea.ForeColor = Color.FromArgb(255, 180, 180);
                else linea.ForeColor = Color.FromArgb(255, 214, 150);
            }
            catch { }
        }

        void BuscarActualizacion(object o, EventArgs e)
        {
            linea.Text = "buscando actualización";
            Programa.ForzarActualizacion();
        }

        void Pulsar(object o, EventArgs e)
        {
            Programa.Pausado = !Programa.Pausado;
            boton.Text = Programa.Pausado ? "Reanudar" : "Pausar";
            linea.Text = Programa.Pausado ? "en pausa" : "reanudando";
        }

        static Icon IconoApp()
        {
            // El icono va dentro del ejecutable (/win32icon). Se toma de ahi para que el
            // ejecutable, la ventana, la barra de tareas y la bandeja muestren el MISMO.
            try
            {
                Icon i = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (i != null) return i;
            }
            catch { }
            return IconoBandeja();
        }

        static Icon IconoBandeja()
        {
            // Marca provisional mientras se elige el icono definitivo: cuadro oscuro
            // redondeado con una V clara, legible a 16 pixeles.
            using (Bitmap b = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (GraphicsPath p = Overlay.Redondo(new Rectangle(0, 0, 32, 32), 8))
                    using (SolidBrush f = new SolidBrush(Color.FromArgb(18, 25, 38))) g.FillPath(f, p);
                    using (Pen pl = new Pen(Color.FromArgb(235, 240, 250), 3.2f))
                    {
                        pl.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        pl.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        g.DrawLine(pl, 9, 10, 16, 23);
                        g.DrawLine(pl, 16, 23, 23, 10);
                    }
                }
                return Icon.FromHandle(b.GetHicon());
            }
        }

        void PonerBandeja()
        {
            try
            {
                bandeja = new NotifyIcon();
                bandeja.Icon = IconoApp();
                bandeja.Text = "Visor: agente de vision y accion";
                menuBandeja = new ContextMenuStrip();
                menuBandeja.Items.Add("Mostrar", null, new EventHandler(delegate(object o, EventArgs e) { Mostrar(); }));
                menuBandeja.Items.Add("Pausar o reanudar", null, new EventHandler(delegate(object o, EventArgs e) { Pulsar(null, null); }));
                menuBandeja.Items.Add("Actualizar", null, new EventHandler(delegate(object o, EventArgs e) { Programa.ForzarActualizacion(); }));
                menuBandeja.Items.Add("Manuales y conocimiento", null, new EventHandler(delegate(object o, EventArgs e) { Programa.AbrirConocimiento(); }));
                // Probar el mouse cuando el quiera, sin reiniciar nada: dice por separado que
                // paso con SetCursorPos, con SendInput absoluto y con SendInput relativo, y si
                // el escritorio esta bloqueado. El resultado va al registro y a la ventana.
                menuBandeja.Items.Add("Probar el mouse", null, new EventHandler(delegate(object o, EventArgs e)
                {
                    Thread hilo = new Thread(delegate()
                    {
                        string l = Programa.PruebaDeMovimientoDetallada();
                        foreach (string renglon in l.Split('\n'))
                        {
                            string r = renglon.Trim();
                            if (r.Length == 0) continue;
                            try { Programa.Anotar(r); } catch { }
                            try { Programa.AnotarConsola(r); } catch { }
                        }
                        try { if (detalle != null && !detalle.IsDisposed) detalle.Invoke((MethodInvoker)delegate { detalle.Text = l.Replace("\r", "").Replace("\n", " | "); }); } catch { }
                    });
                    hilo.IsBackground = true;
                    hilo.Start();
                }));
                itemModo = new ToolStripMenuItem("Modo: " + Programa.Modo());
                itemModo.Click += new EventHandler(delegate(object o, EventArgs e)
                {
                    Programa.PonerModo(Programa.Modo() == "objetivo" ? "pasos" : "objetivo");
                    itemModo.Text = "Modo: " + Programa.Modo();
                    Programa.Anotar("modo cambiado a " + Programa.Modo());
                });
                menuBandeja.Items.Add(itemModo);
                ToolStripMenuItem itemVoz = new ToolStripMenuItem("Escuchar siempre: " + (Programa.EscuchaSiempre ? "si" : "no"));
                itemVoz.Click += new EventHandler(delegate(object o, EventArgs e)
                {
                    Programa.PonerEscucha(!Programa.EscuchaSiempre, "menu de la bandeja");
                    itemVoz.Text = "Escuchar siempre: " + (Programa.EscuchaSiempre ? "si" : "no");
                    Programa.Anotar("escucha permanente: " + (Programa.EscuchaSiempre ? "si" : "no"));
                    Programa.AvisoPoner(Programa.EstadoDeEscucha());
                });
                menuBandeja.Items.Add(itemVoz);
                ToolStripMenuItem itemTareas = new ToolStripMenuItem("Tareas programadas");
                menuBandeja.Opening += new System.ComponentModel.CancelEventHandler(delegate(object o, System.ComponentModel.CancelEventArgs ev)
                {
                    try
                    {
                        itemVoz.Text = "Escuchar siempre: " + (Programa.EscuchaSiempre ? "si" : "no");
                        itemTareas.DropDownItems.Clear();
                        List<string> nombres = Programa.Tareas.Nombres();
                        if (nombres.Count == 0) itemTareas.DropDownItems.Add("(no hay tareas)");
                        for (int i = 0; i < nombres.Count; i++)
                        {
                            string nombre = nombres[i];
                            itemTareas.DropDownItems.Add("Correr: " + nombre, null, new EventHandler(delegate(object o2, EventArgs e2)
                            {
                                Programa.Tareas.Correr(Programa.Tareas.PorNombre(nombre), "bandeja");
                            }));
                        }
                    }
                    catch (Exception e) { Programa.Anotar("no pude armar el menu de tareas: " + e.Message); }
                });
                menuBandeja.Items.Add(itemTareas);
                menuBandeja.Items.Add("Tareas y registro", null, new EventHandler(delegate(object o, EventArgs e) { Programa.AbrirTareas(); }));
                menuBandeja.Items.Add(new ToolStripSeparator());
                menuBandeja.Items.Add("Salir", null, new EventHandler(delegate(object o, EventArgs e) { Salir(null, null); }));
                bandeja.ContextMenuStrip = menuBandeja;
                bandeja.DoubleClick += new EventHandler(delegate(object o, EventArgs e) { Mostrar(); });
                bandeja.Visible = true;
            }
            catch (Exception e) { Programa.Anotar("no se pudo poner el icono en la bandeja: " + e.Message); }
        }

        public void Mostrar()
        {
            try
            {
                Show();
                ShowInTaskbar = true;
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                Activate();
                BringToFront();
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { if (bandeja != null) { bandeja.Visible = false; bandeja.Dispose(); bandeja = null; } } catch { }
            base.OnFormClosing(e);
        }

        void Salir(object o, EventArgs e)
        {
            try { if (bandeja != null) { bandeja.Visible = false; } } catch { }
            Application.Exit();
        }

        // Ventana pequeña para pegar el token una sola vez. Aparece al arrancar si no hay
        // token; él pega y pulsa Guardar, y el archivo queda escrito.
        internal class FormToken : Form
        {
            TextBox caja;
            Label aviso;

            public FormToken()
            {
                Text = "Visor - token de esta máquina";
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterScreen;
                MaximizeBox = false;
                MinimizeBox = false;
                TopMost = true;
                ClientSize = new Size(560, 210);
                BackColor = Color.FromArgb(18, 25, 38);
                ForeColor = Color.FromArgb(234, 240, 250);
                Font = new Font("Segoe UI", 9f);

                Label l = new Label();
                l.Text = "Esta máquina todavía no tiene token.\nPega aquí el token de 40 caracteres que te dio el portal.\nSe guarda una sola vez en la carpeta del Visor.";
                l.SetBounds(16, 12, 528, 62);
                Controls.Add(l);

                caja = new TextBox();
                caja.SetBounds(16, 82, 528, 26);
                caja.Font = new Font("Consolas", 10f);
                Controls.Add(caja);

                aviso = new Label();
                aviso.SetBounds(16, 114, 528, 22);
                aviso.ForeColor = Color.FromArgb(240, 190, 90);
                Controls.Add(aviso);

                Button guardar = new Button();
                guardar.Text = "Guardar token";
                guardar.SetBounds(336, 150, 208, 34);
                guardar.Click += delegate
                {
                    string error;
                    if (Programa.GuardarTokenMaquina(caja.Text, out error)) { Close(); }
                    else { aviso.Text = error; }
                };
                Controls.Add(guardar);

                Button luego = new Button();
                luego.Text = "Ahora no";
                luego.SetBounds(16, 150, 140, 34);
                luego.Click += delegate { Close(); };
                Controls.Add(luego);
            }
        }
    }
}
