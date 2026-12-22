using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Windows.Automation;

// Visor - cerrar sin quedarse atorado, y no dejar la maquina ciega.
//
// Lo que paso en su maquina: la orden "cierra Word" se quedo mas de dos minutos en running.
// Word tenia delante el cuadro de "guardar cambios" y el agente se quedo esperando esa
// respuesta. Como la orden corria en el mismo hilo que el sondeo, la maquina dejo de mandar
// cuadros de la vista en vivo: la orden atorada la dejo ciega.
//
// Lo que se hace ahora:
//   - Cerrar reconoce el cuadro de guardar y contesta "No guardar". Si no puede, lo dice.
//   - Toda orden corre en su propio hilo, con tope duro. Si se pasa, se suelta, se reporta el
//     motivo y la maquina sigue viendo: el sondeo no espera a nadie.
//   - Lo que el agente crea, lo deja marcado como guardado para que al cerrar no pregunte.
namespace Visor
{
    static partial class Programa
    {
        // Nombres con los que Word, Excel y PowerPoint piden guardar. En espanol y en ingles.
        static readonly string[] BotonesNoGuardar = new string[] {
            "no guardar", "don't save", "dont save", "no guardar cambios", "salir sin guardar"
        };

        // Contesta "No guardar" al cuadro que tenga delante la ventana de ese programa.
        // Devuelve true si encontro el cuadro y lo contesto.
        internal static bool ContestarGuardar(string app, out string cual)
        {
            cual = "";
            List<IntPtr> ventanas = VentanasDe(app);
            for (int i = 0; i < ventanas.Count; i++)
            {
                AutomationElement w = null;
                try { w = AutomationElement.FromHandle(ventanas[i]); } catch { continue; }
                if (w == null) continue;
                try
                {
                    Condition cond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
                    AutomationElementCollection botones = w.FindAll(TreeScope.Descendants, cond);
                    for (int k = 0; k < botones.Count; k++)
                    {
                        string nombre = "";
                        try { nombre = Sin(botones[k].Current.Name); } catch { continue; }
                        if (nombre.Length == 0) continue;
                        for (int b = 0; b < BotonesNoGuardar.Length; b++)
                        {
                            if (nombre.IndexOf(BotonesNoGuardar[b]) < 0) continue;
                            object pat;
                            if (botones[k].TryGetCurrentPattern(InvokePattern.Pattern, out pat))
                            {
                                ((InvokePattern)pat).Invoke();
                                cual = botones[k].Current.Name;
                                return true;
                            }
                        }
                    }
                }
                catch { }
            }
            return false;
        }

        // Cerrar todas las ventanas de un programa, contestando el cuadro de guardar.
        // Nunca espera para siempre: tope de 20 s y dice lo que paso.
        internal static string CerrarAppConDialogo(string app)
        {
            if (string.IsNullOrEmpty(app)) throw new Exception("me falta el programa que hay que cerrar");
            List<IntPtr> ventanas = VentanasDe(app);
            if (ventanas.Count == 0) return "no había ninguna ventana de " + app + " abierta";
            int n = ventanas.Count;
            int contestados = 0;
            DateTime tope = DateTime.Now.AddSeconds(20);
            for (int i = 0; i < ventanas.Count; i++)
            {
                try { SendMessage(ventanas[i], 0x0010, IntPtr.Zero, IntPtr.Zero); } catch { }
            }
            while (DateTime.Now < tope)
            {
                if (VentanasDe(app).Count == 0) break;
                Thread.Sleep(300);
                string cual;
                try { if (ContestarGuardar(app, out cual)) { contestados++; AnotarConsola("cierre: contesté \"" + cual + "\" en el cuadro de " + app); } }
                catch { }
                // Si el cuadro reaparece, se vuelve a contestar; el tope corta igual.
            }
            int quedan = VentanasDe(app).Count;
            if (quedan == 0)
                return "cerré " + n + (n == 1 ? " ventana de " : " ventanas de ") + app +
                    (contestados > 0 ? " (contesté " + contestados + " vez/veces \"No guardar\")" : " sin que preguntara nada");
            return "cerré " + (n - quedan) + " de " + n + " ventanas de " + app + "; " + quedan +
                " no se cerraron en 20 s" + (contestados > 0 ? " (contesté " + contestados + " cuadro/s de guardar)" : " y no apareció ningún cuadro que contestar") +
                ". No las fuerzo: dime si las cierro igual";
        }

        // Ejecuta una orden del portal. Se llama desde su propio hilo, nunca desde el sondeo.
        internal static void EjecutarOrden(Dictionary<string, object> orden)
        {
            if (Str(orden, "action") == "capturar") Capturar(orden);
            else if (Str(orden, "action") == "actualizar") Actualizar(orden);
            else if (Str(orden, "action") == "prueba") Peticion(orden);
            else if (Str(orden, "action") == "vivo") Vivo(orden);
            // Dictado del telefono: baja el WAV, lo transcribe y devuelve el texto. No pasa
            // por el planificador: es solo transcribir y contestar.
            else if (Str(orden, "action") == "voz") VozDelTelefono(orden);
            else if (Str(orden, "action") == "escucha") Escucha(orden);
            // Prueba del mouse que pide el portal desde la vista en vivo. Solo mide: mueve el
            // puntero por las tres vias y lo deja donde estaba. Antes esta orden caia en Plan
            // y el Visor hacia cosas en la pantalla en vez de medir.
            else if (Str(orden, "action") == "prueba_movimiento") PruebaMovimiento(orden);
            // Cambiar la palabra de activacion desde el portal, o preguntarla si no trae ninguna.
            else if (Str(orden, "action") == "palabra") Programa.Palabra(orden);
            // Medir el motor local (whisper) desde el portal: graba 5 s y deja el tiempo y el
            // texto en el registro, sin que el tenga que abrir una terminal.
            else if (Programa.AccionDeVoz(Str(orden, "action"))) Programa.PruebaVozPorPortal(orden);
            // Ejecutar una tarea programada desde el portal. Antes esto caia en Plan y, como la
            // orden no trae pasos ni objetivo, contestaba "La orden no trae pasos ni objetivo":
            // el boton Ejecutar del portal no hacia nada y el no sabia por que.
            else if (Programa.Tareas.EsAccionDeTarea(Str(orden, "action"))) Programa.Tareas.CorrerTareaDelPortal(orden);
            // Actualizar el portal que corre en esta misma maquina desde el release del Visor.
            // Reiniciar el portal ya: para cuando los archivos son los buenos pero el proceso
            // sigue sirviendo la version vieja desde memoria.
            else if (Str(orden, "action") == "reiniciar_portal")
            {
                string lineaReinicio = Programa.ReiniciarElPortalLocal();
                try { Programa.AnotarConsola(lineaReinicio); } catch { }
                try { Programa.AnotarRemoto(lineaReinicio); } catch { }
            }
            // Subir al portal los archivos de la carpeta de proveedores. Una linea por archivo
            // en la bitacora, con sus bytes y si subio o por que no, y el total al final.
            else if (Str(orden, "action") == "subir_archivos")
            {
                string lineaSubida = Programa.SubirLosArchivosDeProveedores();
                try { Programa.AnotarRemoto(lineaSubida); } catch { }
            }
            else if (Str(orden, "action") == "actualizar_portal")
            {
                string lineaPortal = Programa.ActualizarPortalLocal(false);
                try { Programa.AnotarConsola(lineaPortal); } catch { }
                try { Programa.AnotarRemoto(lineaPortal); } catch { }
            }
            else
            {
                // Si la accion no es ninguna de las conocidas, se dice en la bitacora en vez de
                // caer en el planificador y contestar algo que no tiene que ver.
                string acc = Str(orden, "action");
                if (acc.Length > 0 && !Programa.Tareas.AccionConocida(acc))
                {
                    // Ojo con esta linea: la orden SI se ejecuta, la pasa el planificador aqui
                    // debajo. Antes decia "accion desconocida" a secas y parecia que el Visor
                    // habia rechazado la orden (paso con "plan", que es la accion de siempre).
                    string aviso = "ORDEN accion no listada: " + acc + " (id " + Str(orden, "id") + "); la paso al planificador, no es un rechazo";
                    try { Programa.AnotarConsola(aviso); } catch { }
                    try { Programa.AnotarRemoto("ORDEN accion no listada: " + acc + "; la paso al planificador, no es un rechazo"); } catch { }
                }
                Plan(orden);
            }
        }

        internal static void PruebaMovimiento(Dictionary<string, object> orden)
        {
            string linea = Programa.PruebaDeMovimientoDetallada();
            foreach (string renglon in linea.Split('\n'))
            {
                string r = renglon.Trim();
                if (r.Length == 0) continue;
                try { Programa.Anotar(r); } catch { }
                try { Programa.AnotarConsola(r); } catch { }
            }
        }

        // Lanza la orden en su hilo, con vigilante. El sondeo sigue su camino: una orden
        // atorada no puede dejar la maquina sin vista en vivo.
        // El presupuesto de una orden depende de lo que pide. Instalar no cabe en 180 s: el
        // instalador de Ollama son casi 2 GB y puede tardar. Cada verbo trae el suyo.
        internal static int TopeDeOrden(Dictionary<string, object> orden)
        {
            int tope = 180;
            // Aprender de un video: bajar el archivo, sacar hasta 16 cuadros y pasar cada uno
            // por el modelo local. 180 s no alcanzan; 900 dejan aire de sobra y siguen
            // cortando una orden que se atasque.
            if (orden != null)
            {
                string video = Str(orden, "video");
                string texto = Str(orden, "prompt");
                if (texto.Length == 0) texto = Str(orden, "objetivo");
                string v2, n2;
                if (video.Length > 0 || QuiereAprender(texto, out v2, out n2)) return 900;
            }
            object o;
            if (orden != null && orden.TryGetValue("pasos", out o) && o is System.Collections.IEnumerable)
            {
                foreach (object p in (System.Collections.IEnumerable)o)
                {
                    Dictionary<string, object> pd = p as Dictionary<string, object>;
                    if (pd == null) continue;
                    string t = Str(pd, "tipo");
                    if (t == "instalar") return 900;   // 15 minutos: descarga, huella, instalación y comprobación
                    // El modelo de visión son 3.2 GB. En su máquina el instalador de Ollama
                    // bajó 2 GB en 65 s (~32 MB/s), así que 3.2 GB son ~100 s. 1800 s cubre
                    // hasta 2 MB/s sostenidos, dieciséis veces menos de lo medido, y deja
                    // margen para la primera carga del modelo y la prueba de que responde.
                    if (t == "traer_modelo") return 1800;
                    // Medir carga el modelo y hace una decision con imagen. La peticion a Ollama
                    // ya se corta sola a los 180 s; 600 s dejan aire para la lista y la espera.
                    if (t == "medir_modelo") return 600;
                    // El diagnostico es de solo mirar: nvidia-smi, una peticion corta, leer un
                    // registro y dos tamaños de archivo. 300 s es de sobra y no deja colgado.
                    if (t == "diagnostico_gpu") return 300;
                    if (t == "office_escribir") { if (tope < 300) tope = 300; }
                }
            }
            return tope;
        }

        // Prueba del tope, sin instalar nada: cada verbo trae el suyo y el de instalar
        // manda aunque venga despues de otros pasos. Si esto se rompe, instalar se muere
        // a los 180 s y la orden se reporta como atorada cuando solo iba a la mitad.
        internal static int PruebaTope()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA TOPE " + DateTime.Now.ToString("s"));

            fallos += CasoTope(sb, "orden normal", 180, "abrir");
            fallos += CasoTope(sb, "orden con instalar", 900, "instalar");
            fallos += CasoTope(sb, "orden con office_escribir", 300, "office_escribir");
            fallos += CasoTope(sb, "orden de solo leer", 180, "leer_ocr");

            int t2 = TopeDeOrden(OrdenDePrueba("esperar", "instalar"));
            bool ok2 = (t2 == 900);
            sb.AppendLine((ok2 ? "ok   " : "FALLO") + "  instalar al final manda: " + t2);
            if (!ok2) fallos++;

            // La orden tal como llega del portal, con su JSON de verdad.
            try
            {
                string json = "{\"id\":\"tope-json\",\"pasos\":[{\"tipo\":\"instalar\",\"app\":\"ollama\"}]}";
                Dictionary<string, object> oj = new System.Web.Script.Serialization.JavaScriptSerializer()
                    .Deserialize<Dictionary<string, object>>(json);
                int tj = TopeDeOrden(oj);
                bool okj = (tj == 900);
                sb.AppendLine((okj ? "ok   " : "FALLO") + "  orden del portal con instalar -> " + tj);
                if (!okj) fallos++;
            }
            catch (Exception e) { sb.AppendLine("FALLO  no pude leer la orden de prueba: " + e.Message); fallos++; }

            bool okv = (TopeDeOrden(null) == 180) && (TopeDeOrden(new Dictionary<string, object>()) == 180);
            sb.AppendLine((okv ? "ok   " : "FALLO") + "  orden nula o sin pasos -> 180");
            if (!okv) fallos++;

            sb.AppendLine(fallos == 0 ? "PRUEBA TOPE OK" : ("PRUEBA TOPE FALLOS " + fallos));
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(Carpeta, "prueba-tope.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        static Dictionary<string, object> OrdenDePrueba(params string[] tipos)
        {
            Dictionary<string, object> o = new Dictionary<string, object>();
            o["id"] = "tope-prueba";
            object[] pasos = new object[tipos.Length];
            for (int i = 0; i < tipos.Length; i++)
            {
                Dictionary<string, object> p = new Dictionary<string, object>();
                p["tipo"] = tipos[i];
                pasos[i] = p;
            }
            o["pasos"] = pasos;
            return o;
        }

        static int CasoTope(StringBuilder sb, string nombre, int esperado, params string[] tipos)
        {
            int t = TopeDeOrden(OrdenDePrueba(tipos));
            bool ok = (t == esperado);
            sb.AppendLine((ok ? "ok   " : "FALLO") + "  " + nombre + " -> " + t + (ok ? "" : (" (esperaba " + esperado + ")")));
            return ok ? 0 : 1;
        }

        internal static void LanzarOrden(Dictionary<string, object> orden, int topeSegundos)
        {
            string idOrden = Str(orden, "id");
            Ocupado = true;
            OrdenSoltada = false;
            if (llegadaOrdenMs != 0) AnotarConsola("tiempos: la orden " + idOrden + " arranca su hilo a los " + (Environment.TickCount - llegadaOrdenMs) + " ms");
            Thread hilo = new Thread(delegate()
            {
                try { EjecutarOrden(orden); }
                catch (Exception e) { Anotar("orden " + idOrden + " falló: " + Corto(e.Message)); }
                finally { Ocupado = false; }
            });
            hilo.IsBackground = true;
            hilo.Start();

            Thread vigilante = new Thread(delegate()
            {
                if (hilo.Join(topeSegundos * 1000)) return;
                Anotar("orden " + idOrden + ": se pasó de " + topeSegundos + " s, la suelto");
                OrdenSoltada = true;
                // Si el proceso que estaba trabajando sigue vivo, se dice con su nombre. "Se atoró"
                // no sirve: puede ser una descarga larga que iba bien.
                string vivos = "";
                string[] nombres = new string[] { "ollama", "OllamaSetup", "msiexec", "setup" };
                for (int i = 0; i < nombres.Length; i++)
                {
                    try
                    {
                        System.Diagnostics.Process[] ps = System.Diagnostics.Process.GetProcessesByName(nombres[i]);
                        for (int k = 0; k < ps.Length; k++) vivos += (vivos.Length > 0 ? ", " : "") + ps[k].ProcessName;
                    }
                    catch { }
                }
                try
                {
                    Paso(idOrden, 0, 1, "Me pasé de " + topeSegundos + " s y la suelto para que la máquina siga viendo. " +
                        (vivos.Length > 0 ? "El proceso " + vivos + " seguía corriendo cuando la solté." : "No encontré ningún proceso de instalación o descarga corriendo."), "error", true, null);
                }
                catch { }
                Ocupado = false;
                try { hilo.Abort(); } catch { }
            });
            vigilante.IsBackground = true;
            vigilante.Start();
        }
    }
}
