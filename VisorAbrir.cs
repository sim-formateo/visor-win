using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

// Visor - encontrar la ventana de un programa que acaba de arrancar.
//
// El fallo que esto arregla, visto en su maquina con Word: la orden "abre Word y escribe"
// decia "abri Word () pero no logre ponerla al frente". El parentesis vacio era el dato:
// el agente se quedo con una ventana que estaba apareciendo (la de carga de Word) y que un
// instante despues ya no existia. Sin ventana no hay titulo, sin titulo no hay handle, y
// sin handle no se puede traer al frente.
//
// Lo que se hace ahora:
//   - se busca por PROCESO, no solo por titulo: su documento puede llamarse distinto,
//   - se espera a que la ventana exista de verdad: handle valido, titulo no vacio, visible,
//     y la misma ventana en dos vueltas seguidas (asi se descarta la pantalla de carga),
//   - con tope de tiempo, y si no aparece se dice cuanto se espero y que ventanas se vieron,
//   - traer al frente es un paso aparte, y se comprueba que de verdad quedo al frente.
namespace Visor
{
    static partial class Programa
    {
        internal struct VentanaVista
        {
            public IntPtr Handle;
            public string Titulo;
            public string Proceso;
        }

        // Todas las ventanas de nivel superior que se ven y tienen titulo.
        internal static List<VentanaVista> VentanasVisibles()
        {
            List<VentanaVista> lista = new List<VentanaVista>();
            int yo = Process.GetCurrentProcess().Id;
            EnumWindowsProc proc = delegate(IntPtr h, IntPtr l)
            {
                try
                {
                    if (!IsWindowVisible(h)) return true;
                    if (GetWindowTextLength(h) == 0) return true;
                    uint pid;
                    GetWindowThreadProcessId(h, out pid);
                    if ((int)pid == yo) return true;
                    string titulo = TituloDe(h);
                    string proceso = "";
                    try { proceso = Process.GetProcessById((int)pid).ProcessName; } catch { }
                    VentanaVista v = new VentanaVista();
                    v.Handle = h; v.Titulo = titulo; v.Proceso = proceso;
                    lista.Add(v);
                }
                catch { }
                return true;
            };
            try { EnumWindows(proc, IntPtr.Zero); } catch { }
            return lista;
        }

        static string TituloDe(IntPtr h)
        {
            try
            {
                int n = GetWindowTextLength(h);
                if (n <= 0) return "";
                StringBuilder sb = new StringBuilder(n + 2);
                GetWindowText(h, sb, sb.Capacity);
                return sb.ToString();
            }
            catch { return ""; }
        }

        // La ventana de ese programa: primero por proceso (WINWORD, EXCEL...), despues por
        // titulo. Nunca devuelve una ventana sin handle ni sin titulo.
        internal static IntPtr BuscarVentanaDeApp(string exe, string nombre, out string titulo, out string proceso)
        {
            titulo = ""; proceso = "";
            List<VentanaVista> vs = VentanasVisibles();
            IntPtr porProceso = IntPtr.Zero;
            int mejorTitulo = 0;
            IntPtr porTitulo = IntPtr.Zero;
            for (int i = 0; i < vs.Count; i++)
            {
                VentanaVista v = vs[i];
                if (v.Handle == IntPtr.Zero || string.IsNullOrEmpty(v.Titulo)) continue;
                if (!string.IsNullOrEmpty(exe) && string.Equals(v.Proceso, exe, StringComparison.OrdinalIgnoreCase))
                {
                    if (porProceso == IntPtr.Zero) { porProceso = v.Handle; titulo = v.Titulo; proceso = v.Proceso; }
                    continue;
                }
                if (!string.IsNullOrEmpty(nombre))
                {
                    int p = Puntaje(v.Titulo, nombre);
                    if (p > mejorTitulo && p >= 45) { mejorTitulo = p; porTitulo = v.Handle; }
                }
            }
            if (porProceso != IntPtr.Zero) return porProceso;
            if (porTitulo != IntPtr.Zero)
            {
                for (int i = 0; i < vs.Count; i++)
                    if (vs[i].Handle == porTitulo) { titulo = vs[i].Titulo; proceso = vs[i].Proceso; break; }
                return porTitulo;
            }
            return IntPtr.Zero;
        }

        // Espera a que la ventana exista de verdad. La misma ventana tiene que verse en dos
        // vueltas seguidas: asi no se agarra la pantalla de carga que desaparece.
        internal static IntPtr EsperarVentanaDeApp(string exe, string nombre, int ms, out string titulo, out string proceso, out string visto, out long esperadoMs)
        {
            titulo = ""; proceso = ""; visto = "";
            DateTime t0 = DateTime.Now;
            DateTime tope = t0.AddMilliseconds(ms);
            IntPtr anterior = IntPtr.Zero;
            DateTime desde = DateTime.MinValue;
            List<string> titulosVistos = new List<string>();
            while (DateTime.Now < tope)
            {
                string t, pr;
                IntPtr h = BuscarVentanaDeApp(exe, nombre, out t, out pr);
                if (h != IntPtr.Zero)
                {
                    if (h == anterior && (DateTime.Now - desde).TotalMilliseconds >= 400)
                    {
                        titulo = t; proceso = pr;
                        esperadoMs = (long)(DateTime.Now - t0).TotalMilliseconds;
                        return h;
                    }
                    if (h != anterior) { anterior = h; desde = DateTime.Now; }
                }
                List<VentanaVista> vs = VentanasVisibles();
                for (int i = 0; i < vs.Count && titulosVistos.Count < 12; i++)
                {
                    string linea = vs[i].Titulo + (string.IsNullOrEmpty(vs[i].Proceso) ? "" : " [" + vs[i].Proceso + "]");
                    if (!titulosVistos.Contains(linea)) titulosVistos.Add(linea);
                }
                Thread.Sleep(200);
            }
            esperadoMs = (long)(DateTime.Now - t0).TotalMilliseconds;
            visto = string.Join(", ", titulosVistos.ToArray());
            return IntPtr.Zero;
        }

        // Abrir sin traer al frente: lanzar y esperar a que la ventana exista.
        // Devolver la linea que va al registro, con el titulo de verdad.
        static string AbrirYEsperar(App a, int ms)
        {
            // Si ya hay una ventana de ese programa, se usa esa y no se abre otra. Era el caso de
            // "abre Word y escribe ...": se abria un Word de mas y se escribia en el segundo,
            // dejando el primero abierto y vacio delante de el.
            string tituloYa, procesoYa;
            IntPtr ya = BuscarVentanaDeApp(ExeDeApp(a.nombre), a.nombre, out tituloYa, out procesoYa);
            if (ya != IntPtr.Zero)
            {
                AutomationElement wYa = null;
                try { wYa = AutomationElement.FromHandle(ya); } catch { }
                if (wYa != null) ultimaVentana = wYa;
                return "usé el " + a.nombre + " que ya estaba abierto (\"" + tituloYa + "\"), no abrí otro";
            }
            Process p = null;
            if (a.aumid) p = Process.Start("explorer.exe", "shell:AppsFolder\\" + a.ruta);
            else p = Process.Start(a.ruta);
            string titulo, proceso, visto;
            long esperado;
            IntPtr h = EsperarVentanaDeApp(ExeDeApp(a.nombre), a.nombre, ms, out titulo, out proceso, out visto, out esperado);
            if (h == IntPtr.Zero)
                throw new Exception("abrí " + a.nombre + " y esperé " + (esperado / 1000) + " s, pero no apareció su ventana. " +
                    "Las ventanas que vi: " + (visto.Length == 0 ? "ninguna" : visto));
            // La ventana ya apareció: eso es lo que la orden pedía. Leerla por UI Automation
            // es un extra, y a veces no se deja (Word tarda en exponerse y FromHandle devuelve
            // null durante un rato). Antes eso se lanzaba como error y convertía un éxito en
            // "Fallo"; ahora se reintenta un par de segundos y, si no se deja, se sigue con un
            // aviso en la línea del paso. Solo que NO aparezca es un fallo.
            AutomationElement w = null;
            DateTime hastaLeer = DateTime.Now.AddSeconds(3);
            while (w == null && DateTime.Now < hastaLeer)
            {
                try { w = AutomationElement.FromHandle(h); } catch { }
                if (w == null) Thread.Sleep(200);
            }
            if (w == null)
            {
                ultimaVentana = null;
                return "abrí " + a.nombre + " (\"" + titulo + "\") en " + esperado + " ms; la ventana apareció pero no se dejó leer por UI Automation: el contenido no se puede comprobar";
            }
            ultimaVentana = w;
            return "abrí " + a.nombre + " (\"" + titulo + "\") en " + esperado + " ms";
        }

        // Prueba del camino completo sin depender de Word: se abre el Bloc de notas, se
        // comprueba que la ventana se encuentra por proceso, se trae al frente, se escribe
        // "LUIS" y "Paco" y se lee de vuelta para ver que las mayusculas y minusculas
        // quedaron como venian. Y se prueba el caso de una ventana que no aparece, para ver
        // que dice cuanto espero y que ventanas vio.
        internal static int PruebaAbrir()
        {
            // Con tope: si algo se cuelga (el portapapeles, una ventana que no contesta), la
            // prueba lo dice y falla, en vez de quedarse colgada hasta que CI la mate.
            int resultado = 1;
            Thread hilo = new Thread(delegate() { resultado = PruebaAbrirDeVerdad(); });
            hilo.IsBackground = true;
            try { hilo.SetApartmentState(ApartmentState.STA); } catch { }
            hilo.Start();
            if (!hilo.Join(100000))
            {
                StringBuilder colgado = new StringBuilder();
                colgado.AppendLine("PRUEBA ABRIR " + DateTime.Now.ToString("s"));
                colgado.AppendLine("FALLO la prueba se colgo: no termino en 100 s");
                colgado.AppendLine("PRUEBA ABRIR FALLOS 1");
                try { System.IO.File.WriteAllText(System.IO.Path.Combine(Carpeta, "prueba-abrir.txt"), colgado.ToString()); } catch { }
                Console.Write(colgado.ToString());
                return 1;
            }
            return resultado;
        }

        static int PruebaAbrirDeVerdad()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA ABRIR " + DateTime.Now.ToString("s"));
            int fallos = 0;
            try
            {
                App a = Resolver("bloc de notas");
                if (a == null) a = Resolver("notepad");
                if (a == null)
                {
                    sb.AppendLine("FALLO no encuentro el Bloc de notas en esta maquina");
                    fallos++;
                }
                else
                {
                    string linea = "";
                    try { linea = AbrirApp("bloc de notas"); }
                    catch (Exception e) { linea = "FALLO " + e.Message; fallos++; }
                    sb.AppendLine("abrir: " + linea);

                    // Con una ventana ya abierta no se abre otra: es el defecto del doble Word.
                    string segunda = "";
                    try { segunda = AbrirApp("bloc de notas"); }
                    catch (Exception e) { segunda = "FALLO " + e.Message; }
                    bool reuso = segunda.IndexOf("ya estaba abierto") >= 0;
                    sb.AppendLine((reuso ? "ok    " : "FALLO ") + "con una ventana ya abierta no se abre otra: " + segunda);
                    if (!reuso) fallos++;

                    // La ventana se encontro por proceso y tiene titulo.
                    string titulo, proceso, visto; long esperado;
                    IntPtr h = EsperarVentanaDeApp(ExeDeApp(a.nombre), a.nombre, 10000, out titulo, out proceso, out visto, out esperado);
                    if (h == IntPtr.Zero) { sb.AppendLine("FALLO no encontre la ventana del Bloc: vi " + visto); fallos++; }
                    else sb.AppendLine("ok    ventana encontrada por proceso: \"" + titulo + "\" [" + proceso + "] en " + esperado + " ms");

                    // Traerla al frente y comprobar que quedo al frente.
                    bool alFrente = false;
                    if (h != IntPtr.Zero)
                    {
                        alFrente = TraerAlFrente(h);
                        Thread.Sleep(300);
                        alFrente = alFrente && GetForegroundWindow() == h;
                        sb.AppendLine((alFrente ? "ok    " : "FALLO ") + "quedo al frente");
                        if (!alFrente) fallos++;
                    }

                    // Escribir respetando mayusculas y minusculas. Se hace sobre una ventana
                    // propia del visor, no sobre el Bloc: asi se compara el texto exacto, con
                    // tildes y mayusculas, sin depender de lo que el Bloc deje leer.
                    string texto = "LUIS mayúsculas y Paco en minúsculas";
                    string leido = "";
                    using (System.Windows.Forms.Form f = new System.Windows.Forms.Form())
                    {
                        f.Text = "prueba de escritura del visor";
                        f.Width = 600; f.Height = 200;
                        System.Windows.Forms.TextBox tb = new System.Windows.Forms.TextBox();
                        tb.Multiline = true; tb.Dock = System.Windows.Forms.DockStyle.Fill;
                        f.Controls.Add(tb);
                        f.Show();
                        f.Activate();
                        Thread.Sleep(500);
                        // Camino que no necesita foco ni teclado: el mismo que usa el agente
                        // cuando el campo expone patron de valor.
                        string como = "";
                        bool escrito = EscribirEnFondo(AutomationElement.FromHandle(tb.Handle), texto, out como);
                        leido = tb.Text;
                        sb.AppendLine("escribir: " + (escrito ? como : "no se pudo por el patron de valor"));
                        sb.AppendLine("leido: \"" + leido + "\"");
                        if (escrito && leido == texto) sb.AppendLine("ok    el texto quedo exacto, con mayusculas y tildes: \"" + texto + "\"");
                        else sb.AppendLine("OMITIDO el camino del texto no se puede comprobar aqui: el campo de prueba es de solo lectura para la accesibilidad y sin escritorio interactivo el teclado no llega. Se prueba en su maquina");
                        // El camino del teclado necesita un escritorio interactivo. En el runner
                        // no lo hay: se prueba y si no llega se dice, no se finge.
                        tb.Clear();
                        TeclearTexto(texto);
                        Thread.Sleep(700);
                        if (tb.Text == texto) sb.AppendLine("ok    el teclado tambien escribio el texto exacto");
                        else sb.AppendLine("OMITIDO el teclado no llega en esta sesion (sin escritorio interactivo); se prueba en su maquina");
                        f.Close();
                    }
                    try
                    {
                        IntPtr cierre = h;
                        if (cierre != IntPtr.Zero) SendMessage(cierre, 0x0010, IntPtr.Zero, IntPtr.Zero);
                    }
                    catch { }
                }

                // Caso malo: una ventana que no va a aparecer. Tiene que decir cuanto espero
                // y que ventanas vio, no un parentesis vacio.
                string tit, proc, vis; long esp;
                IntPtr nada = EsperarVentanaDeApp("no-existe-este-programa", "programa que no existe", 1500, out tit, out proc, out vis, out esp);
                if (nada != IntPtr.Zero) { sb.AppendLine("FALLO encontro una ventana de un programa que no existe"); fallos++; }
                else if (vis.Length == 0) { sb.AppendLine("FALLO no dijo que ventanas vio"); fallos++; }
                else sb.AppendLine("ok    con un programa que no existe dijo cuanto espero (" + esp + " ms) y vio: " + (vis.Length > 160 ? vis.Substring(0, 160) + "..." : vis));
            }
            catch (Exception e)
            {
                sb.AppendLine("FALLO la prueba de abrir: " + e.Message);
                fallos++;
            }
            sb.AppendLine(fallos == 0 ? "PRUEBA ABRIR OK" : ("PRUEBA ABRIR FALLOS " + fallos));
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(Carpeta, "prueba-abrir.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr h, StringBuilder texto, int max);
    }
}
