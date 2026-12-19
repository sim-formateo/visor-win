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
using System.Globalization;

[assembly: System.Reflection.AssemblyVersion("2.1.19")]
[assembly: System.Reflection.AssemblyFileVersion("2.1.19")]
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
    static class Programa
    {
        public static string Servidor = "https://portal.14saa1.workers.dev";
        public static string Carpeta;
        public static string Id;
        public static string Equipo;
        public static volatile bool Pausado = false;
        // Solo para pruebas: simula que no hay pantalla, para ejercitar el camino de
        // escritura por mensajes en una maquina que si tiene escritorio.
        public static volatile bool ForzarSinPantalla = false;
        public static Ventana W;
        public static Overlay Aviso = null;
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

        static void Main(string[] args)
        {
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
            bool overlayPrueba = false;
            bool pruebaAct = false;
            bool pruebaAplicar = false;
            string tagPrueba = null;
            string tagAplicar = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--selftest") selftest = true;
                    if (args[i] == "--sin-pantalla") ForzarSinPantalla = true;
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
                    if (args[i] == "--prueba-overlay") overlayPrueba = true;
                    if (args[i] == "--recetas") { recetas = true; if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) idReceta = args[i + 1]; }
                    if (args[i] == "--prueba-actualizar") { pruebaAct = true; if (i + 1 < args.Length && !args[i + 1].StartsWith("--") && !args[i + 1].StartsWith("http")) tagPrueba = args[i + 1]; }
                    if (args[i] == "--prueba-aplicar") { pruebaAplicar = true; if (i + 1 < args.Length && !args[i + 1].StartsWith("--") && !args[i + 1].StartsWith("http")) tagAplicar = args[i + 1]; }
                    if (args[i].StartsWith("http")) Servidor = args[i].TrimEnd('/');
                }
            }

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                Carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Visor");
                Directory.CreateDirectory(Carpeta);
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
                if (overlayPrueba) { Environment.Exit(PruebaOverlay()); return; }
                if (recetas) { Environment.Exit(PruebaRecetas(idReceta)); return; }
                if (pruebaAct) { Environment.Exit(PruebaActualizar(tagPrueba)); return; }
                if (pruebaAplicar) { Environment.Exit(PruebaAplicar(tagAplicar)); return; }
                if (probarObjetivo) { Environment.Exit(ProbarObjetivo(textoObjetivo)); return; }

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
                    AnotarConsola("arranque v" + Version + " (binario " + verArchivo + ") " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " sesion " + sidArranque + " usuario " + Environment.UserName + " " + NombreWindows() + " exe=" + rutaExe);
                }
                catch { }
                try { RevisarMarca(); } catch { }
                Thread vigiaAct = new Thread(Vigilante);
                vigiaAct.IsBackground = true;
                vigiaAct.Start();
                Thread hilo = new Thread(Bucle);
                hilo.IsBackground = true;
                hilo.Start();
                Thread revisaTareas = new Thread(delegate()
                {
                    try { AnotarConsola("tareas del sistema: " + EstadoTareasConsola()); }
                    catch { }
                });
                revisaTareas.IsBackground = true;
                revisaTareas.Start();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // Si la ventana fallara al construirse, el agente tiene que seguir vivo:
                // primero es el trabajo, la ventana es la cara.
                try { W = new Ventana(); }
                catch (Exception eW) { Anotar("la ventana no se pudo crear: " + eW.Message); W = null; }
                try
                {
                    // Punto 1: el aviso de escucha se muestra siempre, compacto y pegado a la
                    // esquina inferior derecha, sin tapar el trabajo y sin robar el foco.
                    Aviso = new Overlay();
                    Aviso.Estado = "escuchando";
                    Aviso.Show();
                }
                catch (Exception e) { Anotar("no se pudo mostrar el aviso de escucha: " + e.Message); }
                if (ArrancaEnBandeja() || W == null) Application.Run();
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
                int c2 = Correr("schtasks.exe", "/Create /TN \"Visor agente\" /TR " + tr + " /SC ONLOGON /RL LIMITED /F");
                Escribir("INSTALAR crear tarea codigo " + c2);
                int c3 = Correr("schtasks.exe", "/Query /TN \"Visor agente\"");
                Escribir("INSTALAR consultar tarea codigo " + c3);
                string tr2 = "\"" + "\\\"" + exe + "\\\" --consola" + "\"";
                int d1 = Correr("schtasks.exe", "/Delete /TN \"Visor consola\" /F");
                int d2 = Correr("schtasks.exe", "/Create /TN \"Visor consola\" /TR " + tr2 + " /SC ONEVENT /EC Microsoft-Windows-TerminalServices-LocalSessionManager/Operational /MO *[System[(EventID=24)]] /RU SYSTEM /RL HIGHEST /F");
                Escribir("INSTALAR crear tarea consola codigo " + d2 + " (borrar previa " + d1 + ")");
                int d3 = Correr("schtasks.exe", "/Query /TN \"Visor consola\"");
                Escribir("INSTALAR consultar tarea consola codigo " + d3);
                if (c2 == 0 && c3 == 0)
                {
                    File.WriteAllText(res, "tarea de inicio registrada " + DateTime.Now.ToString("s"));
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
            string r = ConsolaAhora();
            AnotarConsola(r);
        }

        // Devuelve a la consola las sesiones desconectadas y cuenta que hizo.
        // Se usa desde --consola (la tarea del sistema) y desde el boton de la ventana.
        static string ConsolaAhora()
        {
            StringBuilder sb = new StringBuilder();
            IntPtr info;
            int cuenta;
            if (!WTSEnumerateSessions(IntPtr.Zero, 0, 1, out info, out cuenta))
                return "no pude listar las sesiones de Windows";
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
                    sb.Append("sesion ").Append(si.SessionId).Append(" (").Append(usuario).Append(") -> tscon codigo ").Append(r).Append("; ");
                }
            }
            WTSFreeMemory(info);
            if (desconectadas == 0) return "no hay sesiones desconectadas que devolver a la consola";
            return "devueltas a la consola: " + sb.ToString();
        }

        static bool SoyAdmin()
        {
            try
            {
                System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent();
                System.Security.Principal.WindowsPrincipal pr = new System.Security.Principal.WindowsPrincipal(id);
                return pr.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        // Boton "Consola" de la ventana: devuelve la sesion a la consola para que la
        // captura vuelva a funcionar. Si hace falta permiso de administrador, lo pide
        // con la ventana normal de Windows (un boton: Si).
        public static void TraerAConsola()
        {
            if (!SoyAdmin())
            {
                try
                {
                    System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, "--consola");
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    System.Diagnostics.Process.Start(psi);
                    Estado("pidiendo permiso para devolver la sesion a la consola");
                    AnotarBitacora("consola: pedi permiso de administrador (acepta la ventana de Windows)");
                }
                catch (Exception e)
                {
                    AnotarBitacora("consola: no se dio el permiso (" + Corto(e.Message) + ")");
                    Estado("no pude: no se dio el permiso de administrador");
                }
                return;
            }
            Thread t = new Thread(delegate()
            {
                try
                {
                    Estado("devolviendo la sesion a la consola");
                    string r = ConsolaAhora();
                    AnotarConsola("consola: " + r);
                    AnotarBitacora("consola: " + r);
                    Estado("conectado " + DateTime.Now.ToString("HH:mm:ss"));
                }
                catch (Exception e) { AnotarBitacora("consola fallo: " + Corto(e.Message)); }
            });
            t.IsBackground = true;
            t.Start();
        }

        // Dice si las tareas que devuelven la sesion a la consola estan puestas.
        public static string EstadoTareasConsola()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                string[] nombres = new string[] { "Visor agente", "Visor consola", "Visor consola 2min" };
                for (int i = 0; i < nombres.Length; i++)
                {
                    int r = Correr("schtasks.exe", "/Query /TN \"" + nombres[i] + "\"");
                    sb.Append(nombres[i]).Append(r == 0 ? ": puesta. " : ": NO esta. ");
                }
                return sb.ToString().Trim();
            }
            catch (Exception e) { return "no pude consultar las tareas: " + Corto(e.Message); }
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
            linea = Instancia + " " + linea;
            AnotarBitacora(linea);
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
            try
            {
                string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"linea\":\"" + Esc(linea) + "\"}";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(Servidor + "/a/log");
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

        // Bitacora corta para la ventana: lo mismo que se escribe en consola.log,
        // pero en memoria y sin crecer sin freno.
        static readonly List<string> bitacora = new List<string>();

        public static void AnotarBitacora(string t)
        {
            try
            {
                lock (bitacora)
                {
                    bitacora.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + (t ?? ""));
                    while (bitacora.Count > 200) bitacora.RemoveAt(0);
                }
                if (W != null) W.ActualizarRegistro();
            }
            catch { }
        }

        public static string[] UltimasBitacora(int n)
        {
            lock (bitacora)
            {
                int desde = Math.Max(0, bitacora.Count - n);
                return bitacora.GetRange(desde, bitacora.Count - desde).ToArray();
            }
        }

        // Manda una orden escrita o dictada desde la ventana del escritorio.
        // Primero intenta el portal; si el portal no la acepta, la ejecuta aqui mismo,
        // para que la ventana sirva tambien sin nube.
        public static bool EnviarOrden(string texto, out string detalle)
        {
            detalle = "";
            texto = (texto ?? "").Trim();
            if (texto.Length == 0) { detalle = "orden vacia"; return false; }
            AnotarBitacora("orden: " + texto);
            try
            {
                string cuerpo = "{\"agent\":\"" + Esc(Id) + "\",\"action\":\"objetivo\",\"prompt\":\"" + Esc(texto) + "\"}";
                string resp = Post(Servidor + "/api/order", cuerpo, 15000);
                if (resp != null && resp.IndexOf("\"ok\":true") >= 0)
                {
                    detalle = "entregada al portal";
                    return true;
                }
                detalle = "el portal no la acepto";
            }
            catch (Exception e) { detalle = "sin portal (" + Corto(e.Message) + ")"; }
            Dictionary<string, object> o = new Dictionary<string, object>();
            o["id"] = "local";
            o["action"] = "objetivo";
            o["prompt"] = texto;
            Thread t = new Thread(delegate()
            {
                try { Ocupado = true; Plan(o); }
                catch (Exception e) { AnotarBitacora("la orden local fallo: " + Corto(e.Message)); }
                finally { Ocupado = false; }
            });
            t.IsBackground = true;
            t.Start();
            detalle = detalle + "; ejecutando en este equipo";
            return false;
        }

        public static void Estado(string t)
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "estado.txt"), t); } catch { }
            if (W != null) W.CambiarEstado(t);
            AvisoPoner(t != null && t.StartsWith("conectado") ? "escuchando" : t);
        }

        public static void AvisoPoner(string estado)
        {
            try { if (Aviso != null) Aviso.Poner(estado); } catch { }
        }

        static int fallos = 0;
        public static bool Actualizando = false;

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
                    string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"name\":\"" + Esc(Equipo) + "\",\"os\":\"" + Esc(os) + "\",\"ver\":\"" + Version + "\",\"sesion\":\"" + sesionActual + "\",\"pantalla\":\"" + (hayPantalla ? "si" : "no") + "\",\"paused\":" + (Pausado ? "true" : "false") + "}";
                    string resp = Post(Servidor + "/a/poll", cuerpo, 40000);
                    if (!Actualizando) Estado("conectado " + DateTime.Now.ToString("HH:mm:ss"));
                    Dictionary<string, object> d = Json(resp);
                    object o;
                    if (d != null && d.TryGetValue("order", out o) && o is Dictionary<string, object>)
                    {
                        Dictionary<string, object> orden = (Dictionary<string, object>)o;
                        if (Pausado) Paso(Str(orden, "id"), 0, 1, "El agente esta en pausa", "error", true, null);
                        else
                        {
                            Ocupado = true;
                            try
                            {
                                if (Str(orden, "action") == "capturar") Capturar(orden);
                                else if (Str(orden, "action") == "actualizar") Actualizar(orden);
                                else if (Str(orden, "action") == "prueba") Peticion(orden);
                                else Plan(orden);   // toda orden real entra por aqui: con pasos se ejecutan, sin pasos se resuelve el objetivo
                            }
                            finally { Ocupado = false; }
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
                Thread.Sleep(5000);
            }
        }

        internal static string Corto(string s)
        {
            if (s == null) return "";
            if (s.Length > 120) return s.Substring(0, 120);
            return s;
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

        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")]
        static extern bool ScreenToClient(IntPtr h, ref POINT p);
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }
        [DllImport("user32.dll")]
        static extern void mouse_event(uint f, int dx, int dy, uint d, IntPtr e);

        const uint TECLA_ARRIBA = 2;
        const uint TECLA_UNICODE = 4;

        static void TeclaVirtual(ushort vk, bool arriba)
        {
            ENTRADA[] a = new ENTRADA[1];
            a[0].type = 1;
            a[0].ki.wVk = vk;
            a[0].ki.dwFlags = arriba ? TECLA_ARRIBA : 0;
            SendInput(1, a, Marshal.SizeOf(typeof(ENTRADA)));
        }

        internal static void TeclearTexto(string texto)
        {
            if (texto == null) return;
            for (int i = 0; i < texto.Length; i++)
            {
                ENTRADA[] a = new ENTRADA[2];
                a[0].type = 1; a[0].ki.wScan = texto[i]; a[0].ki.dwFlags = TECLA_UNICODE;
                a[1].type = 1; a[1].ki.wScan = texto[i]; a[1].ki.dwFlags = TECLA_UNICODE | TECLA_ARRIBA;
                SendInput(2, a, Marshal.SizeOf(typeof(ENTRADA)));
                Thread.Sleep(8);
            }
        }

        static ushort Vk(string k)
        {
            k = k.Trim().ToLower();
            if (k == "ctrl" || k == "control") return 0x11;
            if (k == "shift") return 0x10;
            if (k == "alt") return 0x12;
            if (k == "enter" || k == "intro") return 0x0D;
            if (k == "tab") return 0x09;
            if (k == "esc") return 0x1B;
            if (k == "supr" || k == "del") return 0x2E;
            if (k == "espacio" || k == "space") return 0x20;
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
            string[] partes = combo.Split('+');
            List<ushort> vks = new List<ushort>();
            for (int i = 0; i < partes.Length; i++)
            {
                ushort v = Vk(partes[i]);
                if (v != 0) vks.Add(v);
            }
            for (int i = 0; i < vks.Count; i++) TeclaVirtual(vks[i], false);
            for (int i = vks.Count - 1; i >= 0; i--) TeclaVirtual(vks[i], true);
            return "teclas " + combo;
        }

        static void Clic(int x, int y)
        {
            SetCursorPos(x, y);
            Thread.Sleep(60);
            mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
            Thread.Sleep(60);
            mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
        }

        static void Raton(uint banderas, int x, int y)
        {
            Rectangle v = SystemInformation.VirtualScreen;
            ENTRADA e = new ENTRADA();
            e.type = 0;
            e.mi.dx = (int)((x - v.Left) * 65535L / Math.Max(1, v.Width));
            e.mi.dy = (int)((y - v.Top) * 65535L / Math.Max(1, v.Height));
            e.mi.dwFlags = banderas;
            ENTRADA[] a = new ENTRADA[] { e };
            SendInput(1, a, Marshal.SizeOf(typeof(ENTRADA)));
        }

        static void Mover(int x, int y)
        {
            Raton(0x0001 | 0x8000, x, y);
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

        static List<string> TitulosVentanas()
        {
            List<string> l = new List<string>();
            try
            {
                AutomationElementCollection todas = AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window));
                for (int i = 0; i < todas.Count; i++)
                {
                    try
                    {
                        string n = todas[i].Current.Name;
                        if (!string.IsNullOrEmpty(n)) l.Add(n);
                    }
                    catch { }
                }
            }
            catch { }
            return l;
        }

        // Cualquier ventana que no estaba antes de lanzar la aplicacion. Sirve para las
        // aplicaciones modernas (Bloc de notas, Paint de la tienda) cuyo titulo no se
        // parece al nombre con el que se abren.
        static AutomationElement VentanaNueva(List<string> antes, int ms)
        {
            int fin = Environment.TickCount + ms;
            while (Environment.TickCount < fin)
            {
                try
                {
                    AutomationElementCollection todas = AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window));
                    for (int i = 0; i < todas.Count; i++)
                    {
                        AutomationElement e = todas[i];
                        string n = "";
                        try { n = e.Current.Name; } catch { continue; }
                        if (string.IsNullOrEmpty(n)) continue;
                        if (!antes.Contains(n)) return e;
                    }
                }
                catch { }
                Thread.Sleep(700);
            }
            return null;
        }

        // Una ventana que solo dice "Abriendo", "Cargando" o parecido es el splash:
        // no es donde se escribe. Se descarta y se sigue esperando la de verdad.
        static bool EsSplash(string titulo)
        {
            string t = Plano(titulo);
            string[] malas = new string[] { "abriendo", "opening", "iniciando", "starting", "cargando", "loading", "un momento", "please wait" };
            for (int i = 0; i < malas.Length; i++) if (t.IndexOf(malas[i]) >= 0) return true;
            return false;
        }

        // Espera la ventana real de la aplicacion: la del proceso que acabamos de lanzar
        // o la que lleva su nombre en el titulo, y nunca un splash.
        static AutomationElement EsperarVentanaReal(string nombre, int pid, List<string> antes, int ms)
        {
            int fin = Environment.TickCount + ms;
            AutomationElement candidata = null;
            while (Environment.TickCount < fin)
            {
                try
                {
                    AutomationElementCollection todas = AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window));
                    for (int i = 0; i < todas.Count; i++)
                    {
                        AutomationElement e = todas[i];
                        string n = "";
                        int id = 0;
                        try { n = e.Current.Name; id = e.Current.ProcessId; } catch { continue; }
                        if (string.IsNullOrEmpty(n)) continue;
                        if (EsSplash(n)) continue;
                        bool mismo = (pid != 0 && id == pid);
                        int puntaje = Puntaje(n, nombre);
                        if (mismo && puntaje >= 45) return e;
                        if (puntaje >= 45) { if (candidata == null) candidata = e; }
                        else if (mismo && candidata == null) candidata = e;
                        else if (!antes.Contains(n) && puntaje >= 20 && candidata == null) candidata = e;
                    }
                }
                catch { }
                if (candidata != null)
                {
                    // Se le da un respiro por si el titulo cambia (Word: "Abriendo" -> documento).
                    Thread.Sleep(1200);
                    try
                    {
                        string t2 = candidata.Current.Name;
                        if (!string.IsNullOrEmpty(t2) && !EsSplash(t2)) return candidata;
                    }
                    catch { return candidata; }
                }
                Thread.Sleep(600);
            }
            return candidata;
        }

        internal static string AbrirApp(string app)
        {
            App a = Resolver(app);
            if (a == null) throw new Exception("no encuentro " + app + " en esta maquina");
            List<string> antes = TitulosVentanas();
            System.Diagnostics.Process p = null;
            if (a.aumid) p = System.Diagnostics.Process.Start("explorer.exe", "shell:AppsFolder\\" + a.ruta);
            else p = System.Diagnostics.Process.Start(a.ruta);
            int pid = 0;
            try { if (p != null) pid = p.Id; } catch { }
            AutomationElement w = EsperarVentanaReal(a.nombre, pid, antes, 45000);
            if (w == null) throw new Exception("lance " + a.nombre + " y espere 45 s su ventana, y solo aparecio un aviso de que estaba abriendo");
            ultimaVentana = w;
            IntPtr h = new IntPtr(0);
            try { h = new IntPtr(w.Current.NativeWindowHandle); } catch { }
            bool alFrente = TraerAlFrente(h);
            string titulo = "";
            try { titulo = w.Current.Name; } catch { }
            if (!alFrente && HayPantalla())
                throw new Exception("abri " + a.nombre + " (" + titulo + ") pero no logre ponerla al frente, no escribo para no equivocarme de ventana");
            return "abri " + a.nombre + " (" + titulo + ")";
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
        static extern IntPtr GetForegroundWindow();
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
                if (e == null) throw new Exception("no encontre un control llamado " + nombre);
                object pat;
                if (e.TryGetCurrentPattern(InvokePattern.Pattern, out pat)) { ((InvokePattern)pat).Invoke(); return "pulse " + nombre; }
                if (e.TryGetCurrentPattern(TogglePattern.Pattern, out pat)) { ((TogglePattern)pat).Toggle(); return "marque " + nombre; }
                if (e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pat)) { ((SelectionItemPattern)pat).Select(); return "seleccione " + nombre; }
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
                        string b64o;
                        byte[] jf = Foto(out b64o);
                        if (jf != null) Subir(id, 2, jf);
                        Paso(id, 1, 2, res, cumplido ? "ok" : "error", false, jf != null ? id + ":2" : null);
                        Paso(id, 2, 2, cumplido ? "Listo" : "Me detuve", cumplido ? "ok" : "error", true, jf != null ? id + ":2" : null);
                    }
                    else AnotarConsola("OBJETIVO " + res);
                    return;
                }
                Paso(id, 1, 1, "La orden no trae pasos ni objetivo", "error", true, null);
                return;
            }
            int total = pasos.Length;
            for (int i = 0; i < pasos.Length; i++)
            {
                Dictionary<string, object> p = pasos[i] as Dictionary<string, object>;
                string tipo = p == null ? "" : Str(p, "tipo");
                string r = "";
                bool ok = true;
                try
                {
                    int nivelPlan = NivelDe(tipo, Str(p, "nombre") + " " + Str(p, "teclas") + " " + Str(p, "texto"), Num(p, "nivel", 0));
                    if (nivelPlan == 2)
                        throw new RequierePermiso("me detuve en el paso " + (i + 1) + ": eso es del nivel 2 y necesito que me lo confirmes antes de hacerlo");
                    if (nivelPlan == 3)
                        throw new RequierePermiso("me detuve en el paso " + (i + 1) + ": eso es trabajo abierto del usuario y no lo toco sin que me lo diga");
                    if (tipo == "abrir") r = AbrirApp(Str(p, "app"));
                    else if (tipo == "receta") r = Recetario.Correr(Str(p, "id"), Str(p, "texto"));
                    else if (tipo == "uia_pulsar") r = UiaPulsar(Str(p, "nombre"), Str(p, "ventana"));
                    else if (tipo == "uia_escribir") r = UiaEscribir(Str(p, "texto"), Str(p, "campo"), Str(p, "ventana"));
                    else if (tipo == "teclas") r = Teclas(Str(p, "teclas"));
                    else if (tipo == "leer_uia") r = LeerUia(Str(p, "ventana"), id);
                    else if (tipo == "arrastrar_en") r = ArrastrarEn(Str(p, "elemento"), Num(p, "x1", 25), Num(p, "y1", 25), Num(p, "x2", 75), Num(p, "y2", 75), Str(p, "ventana"), Str(p, "modo"));
                    else if (tipo == "esperar") { int ms = Num(p, "ms", 800); Thread.Sleep(ms); r = "espere " + ms + " ms"; }
                    else { ok = false; r = "paso desconocido: " + tipo; }
                }
                catch (Exception e) { ok = false; r = Corto(e.Message); }
                try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), (i + 1) + " " + tipo + " -> " + (ok ? "ok: " : "FALLO: ") + r + Environment.NewLine); } catch { }
                if (id == "local") AnotarConsola("PLAN " + (i + 1) + " " + tipo + " -> " + (ok ? "ok: " : "FALLO: ") + r);
                if (id != "local") Paso(id, i + 1, total + 1, ok ? r : "Fallo: " + r, ok ? "ok" : "error", false, null);
                if (!ok)
                {
                    if (id != "local")
                    {
                        string b64f;
                        byte[] jf = Foto(out b64f);
                        if (jf != null) Subir(id, i + 2, jf);
                        Paso(id, i + 2, total + 1, "Se detuvo aqui", "error", true, jf != null ? id + ":" + (i + 2) : null);
                    }
                    return;
                }
            }
            if (id != "local")
            {
                string b64;
                byte[] jpg = Foto(out b64);
                if (jpg != null) Subir(id, total + 1, jpg);
                Paso(id, total + 1, total + 1, "Listo: " + total + " pasos ejecutados", "ok", true, jpg != null ? id + ":" + (total + 1) : null);
            }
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

        static Release BuscarRelease(string tag)
        {
            string u = string.IsNullOrEmpty(tag)
                ? "https://api.github.com/repos/sim-formateo/visor-win/releases/latest"
                : "https://api.github.com/repos/sim-formateo/visor-win/releases/tags/" + Uri.EscapeDataString(tag);
            string txt = GetTexto(u, 20000);
            Dictionary<string, object> d = Json(txt);
            if (d == null) throw new Exception("respuesta ilegible de GitHub");
            Release r = new Release();
            r.version = Str(d, "tag_name");
            if (r.version.Length > 0 && (r.version[0] == 'v' || r.version[0] == 'V')) r.version = r.version.Substring(1);
            foreach (Dictionary<string, object> a in ListaDe(d, "assets"))
            {
                string nombre = Str(a, "name");
                string nombreLow = (nombre ?? "").ToLower();
                // GitHub renombra un archivo si se sube dos veces con el mismo nombre
                // (VisorAgente.3.exe). El asset se reconoce por forma, no por nombre exacto.
                if (nombreLow.StartsWith("visoragente") && nombreLow.EndsWith(".exe") && nombreLow.IndexOf("setup") < 0)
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
            // Un release puede traer solo el exe suelto: el instalador es el camino de
            // respaldo, no un requisito. Antes se exigia y un release sin instalador
            // se veia como si no hubiera actualizacion.
            if (r.url.Length == 0 && r.urlExe.Length == 0) throw new Exception("el release no trae instalador ni exe");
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

        // Devuelve: al_dia | verificado | listo | hash_malo | error
        static string ActualizarAhora(bool aplicar, string tag, out string detalle, out string instalador)
        {
            detalle = "";
            instalador = null;
            try
            {
                Release r = BuscarRelease(tag);
                if (string.IsNullOrEmpty(tag) && Comparar(r.version, Version) <= 0)
                {
                    detalle = "ya estas en la ultima (" + Version + "); la ultima publicada es " + r.version;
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
                    string nuevo = Path.Combine(dirE, "VisorAgente-" + r.version + ".exe");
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
                    string guion = Path.Combine(dirE, "reemplazar.cmd");
                    File.WriteAllText(guion,
                        "@echo off\r\n" +
                        "timeout /t 3 /nobreak >nul\r\n" +
                        "move /y \"" + exeAct + "\" \"" + exeAct + ".viejo\" >nul 2>&1\r\n" +
                        "move /y \"" + lado + "\" \"" + exeAct + "\" >nul 2>&1\r\n" +
                        "if exist \"" + exeAct + "\" (del \"" + exeAct + ".viejo\" >nul 2>&1) else (move /y \"" + exeAct + ".viejo\" \"" + exeAct + "\" >nul 2>&1)\r\n" +
                        "start \"\" \"" + exeAct + "\"\r\n");
                    try
                    {
                        System.Diagnostics.ProcessStartInfo psiE = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c \"" + guion + "\"");
                        psiE.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                        psiE.CreateNoWindow = true;
                        psiE.UseShellExecute = false;
                        System.Diagnostics.Process.Start(psiE);
                    }
                    catch (Exception e) { detalle = "no pude arrancar el reemplazo: " + e.Message; return "error"; }
                    detalle = "v" + r.version + " descargada, verificada y dejada al lado (" + hE.Substring(0, 16) + "..., " + r.bytesExe + " bytes)";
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
                File.WriteAllText(volver,
                    "@echo off\r\n" +
                    "timeout /t 25 /nobreak >nul\r\n" +
                    "tasklist /fi \"imagename eq VisorAgente.exe\" | find /i \"VisorAgente.exe\" >nul\r\n" +
                    "if errorlevel 1 start \"\" \"" + exe + "\"\r\n" +
                    "timeout /t 95 /nobreak >nul\r\n" +
                    "tasklist /fi \"imagename eq VisorAgente.exe\" | find /i \"VisorAgente.exe\" >nul\r\n" +
                    "if not errorlevel 1 exit /b 0\r\n" +
                    "copy /y \"" + respaldo + "\" \"" + exe + "\" >nul\r\n" +
                    "start \"\" \"" + exe + "\"\r\n");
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

        static void LanzarInstalador(string instalador, string detalle)
        {
            // El instalador pide permisos de administrador (los necesita para las tareas
            // del sistema). Se lanza pidiendo ese permiso a proposito: si Windows no lo
            // concede, el agente se queda vivo en su version y lo dice, en vez de cerrarse
            // y volver a abrir la misma version como si nada.
            try
            {
                AnotarConsola("actualizacion: " + detalle + ". Pido permiso de administrador para instalar.");
                Estado("pidiendo permiso de administrador para instalar");
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(instalador, "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /FORCECLOSEAPPLICATIONS");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                System.Diagnostics.Process.Start(psi);
                Thread.Sleep(1500);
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
                    AnotarBitacora("actualizar: buscando la ultima version publicada");
                    string res = ActualizarAhora(true, null, out detalle, out instalador);
                    if (res != "listo" && res != "listo_exe") Actualizando = false;
                    if (res == "listo_exe")
                    {
                        AnotarBitacora("actualizar: " + detalle + ". Reemplazando y reiniciando.");
                        AnotarConsola("actualizacion: " + detalle + ". Reemplazo el exe y reinicio.");
                        Environment.Exit(0);
                    }
                    else if (res == "listo") { AnotarBitacora("actualizar: " + detalle + ". Instalando."); Estado("instalando " + detalle); LanzarInstalador(instalador, detalle); }
                    else if (res == "al_dia") { AnotarBitacora("actualizar: " + detalle); Estado("ya estás al día"); }
                    else { AnotarBitacora("actualizar: no pude. " + detalle); Estado("no pude actualizar: " + detalle); }
                }
                catch (Exception e) { Estado("no pude actualizar: " + e.Message); }
                finally { Interlocked.Exchange(ref forzando, 0); }
            });
            t.IsBackground = true;
            t.Start();
        }

        static void Vigilante()
        {
            Thread.Sleep(45000);
            while (true)
            {
                try
                {
                    if (!Ocupado && !Pausado)
                    {
                        string detalle, instalador;
                        Actualizando = true;
                        string res = ActualizarAhora(true, null, out detalle, out instalador);
                        if (res != "listo" && res != "listo_exe") Actualizando = false;
                        if (res == "listo") { AnotarBitacora("actualizar (automatico): " + detalle); LanzarInstalador(instalador, detalle); }
                        else if (res == "listo_exe") { AnotarBitacora("actualizar (automatico): " + detalle + ". Reemplazando y reiniciando."); AnotarConsola("actualizacion: " + detalle + ". Reemplazo el exe y reinicio."); Environment.Exit(0); }
                        else if (res != "al_dia") AnotarBitacora("actualizar (automatico): no pude. " + detalle);
                        else AnotarConsola("actualizacion: " + detalle);
                    }
                    else
                    {
                        // Hay trabajo en curso: solo se avisa, no se instala nada.
                        try
                        {
                            string detAviso, instAviso;
                            string resAviso = ActualizarAhora(false, null, out detAviso, out instAviso);
                            if (resAviso == "verificado" || resAviso == "listo_exe")
                                AnotarBitacora("hay una version nueva lista (" + detAviso + "); la pongo cuando termine lo que estoy haciendo");
                            if (!string.IsNullOrEmpty(instAviso)) { try { File.Delete(instAviso); } catch { } }
                        }
                        catch { }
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

        // Prueba de punta a punta del reemplazo: baja el release indicado, lo verifica,
        // se reemplaza a si mismo y se reinicia. El runner la corre sobre una copia
        // aparte del exe para no tocar la instalacion.
        static int PruebaAplicar(string tag)
        {
            AttachConsole(-1);
            Escribir("APLICAR inicio " + DateTime.Now.ToString("s") + " tag=" + (string.IsNullOrEmpty(tag) ? "(la ultima)" : tag) + " version=" + Version + " exe=" + Application.ExecutablePath);
            string detalle, instalador;
            string res = ActualizarAhora(true, tag, out detalle, out instalador);
            Escribir("APLICAR resultado=" + res + " detalle=" + detalle);
            if (res == "listo_exe") return 0;
            return res == "al_dia" ? 0 : 1;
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

        static int PruebaOverlay()
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "overlay.txt"), ""); } catch { }
            AttachConsole(-1);
            Escribir("OVERLAY inicio " + DateTime.Now.ToString("s"));
            Overlay ov = new Overlay();
            ov.Show();
            for (int i = 0; i < 40; i++) { Application.DoEvents(); Thread.Sleep(20); }
            IntPtr mio = ov.Handle;
            IntPtr frente = GetForegroundWindow();
            int estilo = 0;
            try { estilo = GetWindowLong(ov.Handle, -20); } catch { }
            bool noActiva = (estilo & 0x08000000) != 0;
            bool clicsPasan = (estilo & 0x00000020) != 0;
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
            bool bien = (mio != frente) && noActiva && clicsPasan;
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
        static int PruebaVentana()
        {
            try
            {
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
                }
                try { Subir("ventana", 1, File.ReadAllBytes(archivo)); } catch { }
                AnotarConsola("ventana: retrato guardado en " + archivo);
                return 0;
            }
            catch (Exception e)
            {
                Anotar("retrato de la ventana fallo: " + e.Message);
                return 1;
            }
        }

        static int PruebaPlanReal()
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "plan.txt"), ""); } catch { }
            AttachConsole(-1);
            Escribir("PLAN inicio " + DateTime.Now.ToString("s"));
            Dictionary<string, object> orden = new Dictionary<string, object>();
            orden["id"] = "local";
            List<object> pasos = new List<object>();
            Dictionary<string, object> p1 = new Dictionary<string, object>(); p1["tipo"] = "abrir"; p1["app"] = "notepad"; pasos.Add(p1);
            Dictionary<string, object> p2 = new Dictionary<string, object>(); p2["tipo"] = "uia_escribir"; p2["texto"] = "hola"; pasos.Add(p2);
            Dictionary<string, object> p3 = new Dictionary<string, object>(); p3["tipo"] = "leer_uia"; p3["ventana"] = ""; pasos.Add(p3);
            orden["pasos"] = pasos.ToArray();
            int antes = 0;
            try { antes = File.ReadAllText(Path.Combine(Carpeta, "plan.txt")).Length; } catch { }
            try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "escenario 1: bloc de notas\n"); } catch { }
            Plan(orden);
            GuardarFoto("prueba-notepad.jpg");
            GuardarFotoPortal("prueba", 1);
            try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "escenario 1 terminado\n"); } catch { }
            Dictionary<string, object> orden2 = new Dictionary<string, object>();
            orden2["id"] = "local";
            List<object> pasos2 = new List<object>();
            Dictionary<string, object> q1 = new Dictionary<string, object>(); q1["tipo"] = "abrir"; q1["app"] = "paint"; pasos2.Add(q1);
            Dictionary<string, object> q2 = new Dictionary<string, object>(); q2["tipo"] = "uia_pulsar"; q2["nombre"] = "Elipse"; pasos2.Add(q2);
            Dictionary<string, object> q3 = new Dictionary<string, object>(); q3["tipo"] = "arrastrar_en"; q3["elemento"] = ""; q3["x1"] = 30; q3["y1"] = 30; q3["x2"] = 70; q3["y2"] = 70; q3["modo"] = "mensajes"; pasos2.Add(q3);
            orden2["pasos"] = pasos2.ToArray();
            try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), "escenario 2: paint\n"); } catch { }
            Plan(orden2);
            GuardarFoto("prueba-paint.jpg");
            GuardarFotoPortal("prueba", 2);
            string todo = "";
            try { todo = File.ReadAllText(Path.Combine(Carpeta, "plan.txt")); } catch { }
            string uia = "";
            try { uia = File.ReadAllText(Path.Combine(Carpeta, "uia.txt")); } catch { }
            bool fallo = todo.IndexOf("FALLO") >= 0 || uia.Length < 20;
            Escribir("PLAN volcado de controles " + uia.Split('\n').Length + " lineas");
            try { File.AppendAllText(Path.Combine(Carpeta, "plan.txt"), fallo ? "PLAN FALLO\n" : "PLAN OK\n"); } catch { }
            try { File.WriteAllText(Path.Combine(Carpeta, "selftest.txt"), (fallo ? "PLAN FALLO" : "PLAN OK") + "\n" + todo + "\n--- controles ---\n" + uia); } catch { }
            return fallo ? 1 : 0;
        }

        static void Subir(string orden, int n, byte[] jpg)
        {
            try
            {
                string url = Servidor + "/a/cap/" + Uri.EscapeDataString(orden) + ":" + n;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "image/jpeg";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 40000;
                req.ReadWriteTimeout = 40000;
                req.ContentLength = jpg.Length;
                using (Stream s = req.GetRequestStream()) s.Write(jpg, 0, jpg.Length);
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse()) { r.Close(); }
            }
            catch (Exception e) { Anotar("subida de captura fallo: " + e.Message); }
        }

        static void Paso(string orden, int n, int total, string texto, string estado, bool fin, string cap)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("{\"order\":\"").Append(Esc(orden)).Append("\",\"n\":").Append(n);
                sb.Append(",\"text\":\"").Append(Esc(texto)).Append("\",\"status\":\"").Append(Esc(estado)).Append("\"");
                sb.Append(",\"done\":").Append(fin ? "true" : "false");
                if (!string.IsNullOrEmpty(cap)) sb.Append(",\"cap\":\"").Append(Esc(cap)).Append("\"");
                sb.Append("}");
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

        static byte[] FotoDirecto(out string b64)
        {
            b64 = "";
            UltimoError = "";
            try
            {
                Rectangle r = SystemInformation.VirtualScreen;
                using (Bitmap bmp = new Bitmap(r.Width, r.Height))
                {
                    using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Left, r.Top, 0, 0, bmp.Size);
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
            if (ForzarSinPantalla) return false;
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
            return imagen;
        }

        static ImageCodecInfo Codificador()
        {
            ImageCodecInfo[] cs = ImageCodecInfo.GetImageEncoders();
            for (int i = 0; i < cs.Length; i++) if (cs[i].MimeType == "image/jpeg") return cs[i];
            return cs[0];
        }

        static string Post(string url, string json, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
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

        internal static string Plano(string t)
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

        // ---------- objetivo sin pasos ----------
        // La orden lleva un OBJETIVO en texto, no una lista de pasos. El agente mira la
        // pantalla, decide UNA accion, la ejecuta, vuelve a mirar y compara. Tope duro de
        // acciones y de tiempo; si no sabe como seguir, se detiene y dice que vio.
        //
        // Regla que manda sobre todas: se hace lo que se pidio, o no se hace nada.
        // Nunca se sustituye una aplicacion por otra ni se cae en el bloc de notas
        // como ejemplo: si no se encuentra lo pedido, se dice y se para.
        static readonly string[] VerbosAbrir = new string[] {
            "abre el programa", "abre la aplicacion", "abre la aplicación", "abre la app",
            "abrir el programa", "abrir la aplicacion", "abrir la aplicación", "abrir la app",
            "abreme", "abrirme", "abre", "abrir", "lanza", "lanzar", "inicia", "iniciar",
            "ejecuta", "ejecutar", "entra a", "entrar a" };

        static readonly string[] VerbosEscribir = new string[] {
            "escribeme", "escribir", "escribe", "teclea", "teclear", "redacta", "redactar", "pon", "poner" };

        static readonly string[] Cortesia = new string[] {
            "por favor", "oye visor", "visor", "oye", "hola", "ok", "va" };

        // Devuelve el texto que sigue al verbo, conservando MAYUSCULAS Y ACENTOS del
        // original (el texto que se va a escribir no se puede destrozar). Compara en
        // minusculas y solo por palabra completa: "abreme" no es "abre" + "me".
        static string TrasVerbo(string original, string[] verbos)
        {
            if (original == null) return null;
            string bajo = original.ToLowerInvariant();
            for (int i = 0; i < verbos.Length; i++)
            {
                string v = verbos[i];
                if (bajo == v) return "";
                if (bajo.StartsWith(v + " ")) return original.Substring(v.Length + 1).Trim();
                if (bajo.StartsWith(v + ":")) return original.Substring(v.Length + 1).Trim();
            }
            return null;
        }

        // Quita formulas de cortesia del principio, conservando el resto tal cual.
        static string SinCortesiaTexto(string original)
        {
            string t = (original ?? "").Trim();
            bool quitar = true;
            while (quitar && t.Length > 0)
            {
                quitar = false;
                string bajo = t.ToLowerInvariant();
                for (int i = 0; i < Cortesia.Length; i++)
                {
                    string c = Cortesia[i];
                    if (bajo == c) return "";
                    if (bajo.StartsWith(c + " ") || bajo.StartsWith(c + ","))
                    {
                        t = t.Substring(c.Length).TrimStart(',', ' ');
                        quitar = true;
                        break;
                    }
                }
            }
            return t.Trim();
        }

        // Quita articulos y adornos del nombre de una aplicacion.
        static string LimpiarApp(string s)
        {
            s = (s ?? "").Trim().Trim('.', ',', ';', ':', '!', '?', '"');
            string[] basura = new string[] {
                "el programa ", "la aplicacion ", "la aplicación ", "la app ",
                "el ", "la ", "los ", "las ", "un ", "una " };
            bool cambia = true;
            while (cambia && s.Length > 0)
            {
                cambia = false;
                string bajo = s.ToLowerInvariant();
                for (int i = 0; i < basura.Length; i++)
                {
                    if (bajo.StartsWith(basura[i]))
                    {
                        s = s.Substring(basura[i].Length).Trim();
                        cambia = true;
                        break;
                    }
                }
            }
            return s.Trim();
        }

        // Lee el texto visible de una ventana por su patron de documento.
        // Devuelve null cuando la ventana no expone el contenido (no se puede comprobar).
        internal static string LeerDocumento(AutomationElement w)
        {
            if (w == null) return null;
            try
            {
                AutomationElement doc = null;
                try { doc = BuscarPorTipo(w, ControlType.Document); } catch { }
                if (doc == null) doc = w;
                object tp;
                if (doc.TryGetCurrentPattern(TextPattern.Pattern, out tp))
                    return ((TextPattern)tp).DocumentRange.GetText(4000);
            }
            catch { }
            return null;
        }

        // Ejecuta una instruccion de escribir, conservando el texto exacto que se pidio.
        // Devuelve el resultado y deja hecho=true cuando la instruccion era de escribir.
        static string IntentarEscribir(string frase, out bool hecho)
        {
            hecho = false;
            string original = SinCortesiaTexto(frase);
            string t = TrasVerbo(original, VerbosEscribir);
            if (t == null) return null;
            string[] adornos = new string[] { "el texto", "un texto", "que diga", "lo siguiente", "esto:" };
            bool cambia = true;
            while (cambia && t.Length > 0)
            {
                cambia = false;
                string bajo = t.ToLowerInvariant();
                for (int i = 0; i < adornos.Length; i++)
                {
                    if (bajo == adornos[i]) { t = ""; cambia = true; break; }
                    if (bajo.StartsWith(adornos[i] + " "))
                    {
                        t = t.Substring(adornos[i].Length).Trim();
                        cambia = true;
                        break;
                    }
                }
            }
            t = t.Trim().Trim('"');
            if (t.Length == 0) return "Me pediste escribir, pero no dijiste que texto.";

            // Con pantalla manda la ventana al frente. Sin pantalla (Escritorio Remoto
            // desconectado) no hay "al frente" que valga: se usa la ultima ventana que
            // abrimos, que es donde el usuario quiere escribir.
            bool hayPantalla = HayPantalla();
            AutomationElement w = null;
            string titulo = "";
            if (!hayPantalla && ultimaVentana != null) w = ultimaVentana;
            if (w == null) { try { w = AutomationElement.FromHandle(GetForegroundWindow()); } catch { } }
            try { if (w != null) titulo = w.Current.Name; } catch { }
            if (w == null || string.IsNullOrEmpty(titulo) || EsSplash(titulo))
            {
                // La de al frente no sirve (sin nombre o es el splash): la ultima que abrimos.
                if (ultimaVentana != null)
                {
                    w = ultimaVentana;
                    try { titulo = w.Current.Name; } catch { titulo = ""; }
                }
            }
            if (w == null || string.IsNullOrEmpty(titulo))
                return "No encontre una ventana con nombre donde escribir. Abre el documento primero y dime el titulo.";
            // Si es la pantalla de inicio de Word, no hay documento: se crea uno.
            try
            {
                AutomationElement inicio = ControlQueDice(w, "documento en blanco", null);
                if (inicio != null)
                {
                    IntPtr hi = new IntPtr(w.Current.NativeWindowHandle);
                    TraerAlFrente(hi);
                    Thread.Sleep(300);
                    Teclas("ctrl+n");
                    AutomationElement doc = EsperarVentanaReal("Documento", 0, TitulosVentanas(), 20000);
                    if (doc != null) { w = doc; titulo = doc.Current.Name; ultimaVentana = doc; }
                }
            }
            catch { }

            string detalle = "";
            if (!EscribirEnVentana(w, t, out detalle))
                return "No escribi nada en \"" + titulo + "\": " + detalle + ".";
            hecho = true;
            Thread.Sleep(900);
            string visto = LeerDocumento(w);
            string donde = "\"" + titulo + "\"";
            if (!string.IsNullOrEmpty(visto) && visto.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0)
                return "escribi " + t.Length + " caracteres en " + donde + " y comprobe que llegaron (" + detalle + ")";
            if (string.IsNullOrEmpty(visto))
                return "escribi " + t.Length + " caracteres en " + donde + " por " + detalle + ", pero esa ventana no deja leer su contenido y no puedo comprobar que llegaran";
            return "escribi en " + donde + " por " + detalle + " pero el texto no aparece en el documento; revisa la ventana";
        }

        // Escribe en una ventana sin depender de la captura de pantalla:
        // con pantalla, por teclado; sin pantalla, mandando los caracteres como mensajes
        // a la ventana del texto, que no necesita un escritorio dibujado para llegar.
        static bool EscribirEnVentana(AutomationElement w, string texto, out string detalle)
        {
            detalle = "";
            if (w == null || string.IsNullOrEmpty(texto)) { detalle = "no hay ventana o no hay texto"; return false; }
            if (HayPantalla())
            {
                try
                {
                    IntPtr h = IntPtr.Zero;
                    try { h = new IntPtr(w.Current.NativeWindowHandle); } catch { }
                    if (h != IntPtr.Zero) { TraerAlFrente(h); Thread.Sleep(300); }
                    TeclearTexto(texto);
                    detalle = "teclado, con pantalla disponible";
                    return true;
                }
                catch (Exception e) { detalle = "el teclado fallo (" + Corto(e.Message) + ")"; }
            }
            AutomationElement ctl = null;
            try { ctl = BuscarPorTipo(w, ControlType.Document); } catch { }
            if (ctl == null) { try { ctl = BuscarPorTipo(w, ControlType.Edit); } catch { } }
            if (ctl == null) ctl = w;
            IntPtr hc = IntPtr.Zero;
            try { hc = new IntPtr(ctl.Current.NativeWindowHandle); } catch { }
            if (hc == IntPtr.Zero) { detalle = "la ventana no expone un control de texto con ventana propia"; return false; }
            try
            {
                for (int i = 0; i < texto.Length; i++)
                {
                    PostMessage(hc, 0x0102, (IntPtr)texto[i], (IntPtr)1);   // WM_CHAR
                    if (i % 8 == 7) Thread.Sleep(15);
                }
                detalle = "mensajes a la ventana, sin pantalla";
                return true;
            }
            catch (Exception e) { detalle = "los mensajes fallaron (" + Corto(e.Message) + ")"; return false; }
        }

        static string Objetivo(string texto, string ordenId)
        {
            string original = SinCortesiaTexto(texto);
            string plano = Plano(original);
            int tope = 12;
            int acciones = 0;
            List<string> diario = new List<string>();

            // 1) Caminos documentados de Windows. Van primero porque son los que ya
            //    estan probados y porque "entra a cuentas de usuario" no es un programa.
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

            // 2) Abrir una aplicacion por su nombre: "abre paint", "abre word y escribe hola".
            string tras = TrasVerbo(original, VerbosAbrir);
            if (tras != null && tras.Length > 0)
            {
                string resto = "";
                int corte = tras.IndexOf(" y ", StringComparison.OrdinalIgnoreCase);
                if (corte > 0)
                {
                    resto = tras.Substring(corte + 3).Trim();
                    tras = tras.Substring(0, corte).Trim();
                }
                string app = LimpiarApp(tras);
                if (app.Length > 0 && acciones < tope)
                {
                    string abierto;
                    try
                    {
                        abierto = AbrirApp(app);
                        acciones++;
                        diario.Add(abierto);
                    }
                    catch (Exception e)
                    {
                        // No se sustituye por otra cosa: se dice y se para.
                        return "No abri nada: " + Corto(e.Message) + ". No hice otra cosa en su lugar. "
                             + "Dime el nombre exacto del programa como aparece en el menu de inicio y lo intento otra vez.";
                    }
                    if (resto.Length > 0)
                    {
                        bool hecho;
                        string r = IntentarEscribir(resto, out hecho);
                        if (r != null)
                        {
                            if (hecho) acciones++;
                            diario.Add(r);
                            return "objetivo cumplido en " + acciones + " acciones: " + string.Join("; ", diario.ToArray());
                        }
                        return "objetivo cumplido en " + acciones + " acciones: " + string.Join("; ", diario.ToArray())
                             + ". Lo que venia despues del \"y\" no lo entendi: \"" + Corto(resto) + "\".";
                    }
                    return "objetivo cumplido en " + acciones + " acciones: " + string.Join("; ", diario.ToArray());
                }
            }

            // 3) Escribir en la ventana que esta al frente.
            bool escribio;
            string resEsc = IntentarEscribir(original, out escribio);
            if (resEsc != null)
            {
                if (escribio) acciones++;
                return "objetivo cumplido en " + acciones + " acciones: " + resEsc;
            }

            // 4) Cerrar el aviso que estorba.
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

            // 5) Sin camino documentado y sin boton claro: no se adivina.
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
            return "Estaba en \"" + titulo + "\". No encontre como hacer \"" + texto + "\" sin adivinar, asi que no toque nada. "
                 + "Lo que si se hacer: abrir un programa por su nombre (\"abre paint\"), escribir en la ventana al frente "
                 + "(\"abre word y escribe ...\"), los caminos de cuentas de usuario, opciones de energia, panel de control, "
                 + "administrador de tareas, configuracion y explorador, y cerrar avisos."
                 + (vi.Length > 0 ? " Lo que veo al frente: " + vi + ". " : "")
                 + "Dime como se hace y lo aprendo.";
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
                    try { hecho = Ejecutar(pa, texto); }
                    catch (Exception e)
                    {
                        if (pa.opcional)
                        {
                            Programa.AnotarConsola("RECETA " + r.id + " paso " + pa.n + " opcional no se pudo: " + Programa.Corto(e.Message));
                            continue;
                        }
                        string causa = Programa.Corto(e.Message);
                        AnotarFallo(r.id, pa.n, pa.que, causa);
                        throw new Exception("la receta " + r.id + " fallo en el paso " + pa.n + " (" + pa.que + "): " + causa);
                    }
                    string mal = Verificar(pa);
                    if (!string.IsNullOrEmpty(mal))
                    {
                        if (pa.opcional)
                        {
                            Programa.AnotarConsola("RECETA " + r.id + " paso " + pa.n + " opcional sin el estado esperado: " + mal);
                            continue;
                        }
                        AnotarFallo(r.id, pa.n, pa.que, mal);
                        throw new Exception("la receta " + r.id + " fallo en el paso " + pa.n + " (" + pa.que + "): " + mal);
                    }
                    Programa.AnotarConsola("RECETA " + r.id + " paso " + pa.n + " ok: " + hecho);
                }
                return "receta " + r.id + " (" + (r.probada ? "probada" : "sin probar en esta maquina") + "): " +
                    r.pasos.Count + " pasos, cada uno con el estado esperado";
            }

            static string Ejecutar(PasoReceta pa, string texto)
            {
                string t = pa.texto == null ? "" : pa.texto;
                if (t.IndexOf("{texto}") >= 0) t = t.Replace("{texto}", texto == null ? "" : texto);
                if (pa.tipo == "abrir") return Programa.AbrirApp(pa.app);
                if (pa.tipo == "pulsar") return Programa.UiaPulsar(pa.control, pa.ventana);
                if (pa.tipo == "teclas") return Programa.Teclas(pa.teclas);
                if (pa.tipo == "teclear")
                {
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
                    Thread.Sleep(500);
                    Programa.TeclearTexto(t);
                    Thread.Sleep(800);
                    string visto = "";
                    try
                    {
                        AutomationElement doc = null;
                        try { doc = Programa.BuscarPorTipo(w, ControlType.Document); } catch { }
                        if (doc == null) doc = w;
                        object tp;
                        if (doc.TryGetCurrentPattern(TextPattern.Pattern, out tp))
                            visto = ((TextPattern)tp).DocumentRange.GetText(4000);
                    }
                    catch { }
                    if (visto != null && visto.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0)
                        return "teclee y verifique " + t.Length + " caracteres en la ventana";
                    if (string.IsNullOrEmpty(visto))
                        throw new Exception("teclee " + t.Length + " caracteres pero no pude leer la hoja para comprobar que llegaron; no lo doy por bueno");
                    throw new Exception("teclee pero el texto no aparece en la ventana");
                }
                if (pa.tipo == "enfocar")
                {
                    string nombre = string.IsNullOrEmpty(pa.ventana) ? pa.titulo : pa.ventana;
                    AutomationElement w = Programa.EsperarVentana(nombre, Math.Max(3, pa.segundos) * 1000);
                    if (w == null) throw new Exception("no aparecio la ventana " + nombre);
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
                int fin = Environment.TickCount + Math.Max(3, pa.segundos) * 1000;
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
            Size = new Size(210, 44);
            BackColor = Color.FromArgb(18, 24, 36);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 16, area.Bottom - Height - 16);
            try
            {
                string f = Path.Combine(Programa.Carpeta, "overlay.pos");
                if (File.Exists(f))
                {
                    string[] xy = File.ReadAllText(f).Split(',');
                    int x = 0, y = 0;
                    if (xy.Length == 2 && int.TryParse(xy[0], out x) && int.TryParse(xy[1], out y))
                    {
                        Point p2 = new Point(x, y);
                        Rectangle prueba = new Rectangle(p2, Size);
                        if (Screen.FromRectangle(prueba).WorkingArea.IntersectsWith(prueba)) Location = p2;
                    }
                }
            }
            catch { }
            using (GraphicsPath p = Redondo(new Rectangle(0, 0, Width, Height), 21)) Region = new Region(p);
            Ajustar();
            reloj = new System.Windows.Forms.Timer();
            reloj.Interval = 33;
            reloj.Tick += new EventHandler(Pulso);
            reloj.Start();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            AcrilicoAplicado = Acrilico(Handle);
        }

        public static bool Acrilico(IntPtr h)
        {
            try
            {
                AccentPolicy ap = new AccentPolicy();
                ap.AccentState = 4;
                ap.AccentFlags = 2;
                ap.GradientColor = unchecked((int)0xD81A2230);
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
            if (Estado == "en línea" || Estado == "escuchando")
            {
                if (fase % 4 == 0) objetivo = 0.18 + azar.NextDouble() * 0.82;
                nivel += (objetivo - nivel) * 0.35;
            }
            else nivel += (0.08 - nivel) * 0.2;
            punto = Mezcla(punto, ColorDe(Estado), 0.18);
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

        public void Ajustar()
        {
            try
            {
                int anchoTexto;
                using (Graphics g = CreateGraphics())
                using (Font f = new Font("Segoe UI", 11f, FontStyle.Regular))
                    anchoTexto = (int)g.MeasureString(Estado, f).Width;
                int w = 78 + anchoTexto + 16;
                if (w < 158) w = 158;
                if (w > 380) w = 380;
                Size = new Size(w, 44);
                using (GraphicsPath p = Redondo(new Rectangle(0, 0, Width, Height), 21)) Region = new Region(p);
            }
            catch { }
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

        public void PintarEn(Graphics g, Size s)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            Rectangle r = new Rectangle(0, 0, s.Width, s.Height);
            using (GraphicsPath p = Redondo(r, 21))
            {
                using (SolidBrush fondo = new SolidBrush(Color.FromArgb(54, 22, 28, 40))) g.FillPath(fondo, p);
                using (LinearGradientBrush brillo = new LinearGradientBrush(new Rectangle(0, 0, s.Width, s.Height + 1), Color.FromArgb(86, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                {
                    GraphicsState st = g.Save();
                    g.SetClip(p);
                    g.FillRectangle(brillo, r);
                    g.Restore(st);
                }
                using (Pen borde = new Pen(Color.FromArgb(120, 255, 255, 255), 1f)) g.DrawPath(borde, p);
                using (GraphicsPath pi = Redondo(new Rectangle(1, 1, s.Width - 2, s.Height - 2), 20))
                using (Pen dentro = new Pen(Color.FromArgb(28, 255, 255, 255), 1f)) g.DrawPath(dentro, pi);
                GraphicsState sv = g.Save();
                g.SetClip(p);
                using (LinearGradientBrush abajo = new LinearGradientBrush(new Rectangle(0, s.Height - 18, s.Width, 18), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(52, 0, 0, 0), LinearGradientMode.Vertical))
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
            for (int i = 0; i < 4; i++)
            {
                double f = 0.55 + 0.45 * Math.Sin(fase * 0.16 + i * 1.05);
                int h = 3 + (int)(alto * nivel * f);
                if (h < 3) h = 3;
                if (h > alto) h = alto;
                Rectangle rb = new Rectangle(x, cy - h / 2, 4, h);
                using (GraphicsPath bp = Redondo(rb, 2))
                using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(rb.X, rb.Y - 1, rb.Width, rb.Height + 2), Color.FromArgb(250, 255, 255, 255), Color.FromArgb(190, punto.R, punto.G, punto.B), LinearGradientMode.Vertical))
                    g.FillPath(bg, bp);
                x += 7;
            }

            using (Font f = new Font("Segoe UI", 11f, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(245, 255, 255, 255)))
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
                    if (msg == 0x0204)
                    {
                        Rectangle r = new Rectangle(Location, Size);
                        if (r.Contains(pt))
                        {
                            arrastrando = true;
                            desfase = new Point(pt.X - Location.X, pt.Y - Location.Y);
                            return (IntPtr)1;
                        }
                    }
                    else if (msg == 0x0200 && arrastrando)
                    {
                        Location = new Point(pt.X - desfase.X, pt.Y - desfase.Y);
                        return (IntPtr)1;
                    }
                    else if (msg == 0x0205 && arrastrando)
                    {
                        arrastrando = false;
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
            try { File.WriteAllText(Path.Combine(Programa.Carpeta, "overlay.pos"), Location.X + "," + Location.Y); } catch { }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;
                cp.ExStyle |= 0x00000080;
                cp.ExStyle |= 0x00000020;
                return cp;
            }
        }
    }

    // Vidrio real de Windows 11: pide al compositor el fondo translucido con desenfoque
    // (backdrop acrilico). En Windows 10 el acrilico clasico ya se pide en Overlay.Acrilico.
    static class Vidrio
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MARGINS { public int Left; public int Right; public int Top; public int Bottom; }

        [DllImport("dwmapi.dll")]
        static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref MARGINS m);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int valor, int tam);

        public static bool Sistema(IntPtr h)
        {
            try
            {
                // Sin extender el marco: al extenderlo Windows pinta negro donde el
                // compositor no dibuja material, y eso son los bordes negros que se veian.
                // En Windows 11 el acrilico se aplica a la ventana entera sin extender nada.
                int oscuro = 1;                       // DWMWA_USE_IMMERSIVE_DARK_MODE
                DwmSetWindowAttribute(h, 20, ref oscuro, sizeof(int));
                int acrilico = 3;                     // DWMSBT_TRANSIENTWINDOW (acrilico)
                int r = DwmSetWindowAttribute(h, 38, ref acrilico, sizeof(int));
                return r == 0;
            }
            catch { return false; }
        }
    }

    // Microfono del escritorio: graba mientras se mantiene pulsado, mide el nivel para
    // las barras y pasa lo grabado al reconocimiento de voz de Windows.
    // Si el equipo no tiene microfono o no tiene reconocimiento en espanol, lo dice:
    // no inventa texto ni manda una orden vacia.
    class Microfono : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct WAVEFORMATEX
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [DllImport("winmm.dll")] static extern int waveInGetNumDevs();
        [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr hwi, int uDeviceID, ref WAVEFORMATEX pwfx, IntPtr dwCallback, IntPtr dwInstance, int fdwOpen);
        [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] static extern int waveInStart(IntPtr hwi);
        [DllImport("winmm.dll")] static extern int waveInStop(IntPtr hwi);
        [DllImport("winmm.dll")] static extern int waveInReset(IntPtr hwi);
        [DllImport("winmm.dll")] static extern int waveInClose(IntPtr hwi);

        public const int FRECUENCIA = 16000;
        const int SEGUNDOS_MAX = 20;
        const int BYTES_MAX = FRECUENCIA * 2 * SEGUNDOS_MAX;

        IntPtr hwi = IntPtr.Zero;
        IntPtr datos = IntPtr.Zero;
        IntPtr cabecera = IntPtr.Zero;
        bool abierto = false;
        bool grabando = false;
        Thread medidor = null;
        volatile bool medir = false;
        volatile int nivel = 0;
        MemoryStream wav = null;

        public int Nivel { get { return nivel; } }
        public bool Grabando { get { return grabando; } }
        public bool HayDispositivo { get { try { return waveInGetNumDevs() > 0; } catch { return false; } } }

        public bool Abrir()
        {
            if (abierto) return true;
            try
            {
                if (!HayDispositivo) return false;
                WAVEFORMATEX f = new WAVEFORMATEX();
                f.wFormatTag = 1;              // PCM
                f.nChannels = 1;
                f.nSamplesPerSec = FRECUENCIA;
                f.wBitsPerSample = 16;
                f.nBlockAlign = (ushort)(f.nChannels * f.wBitsPerSample / 8);
                f.nAvgBytesPerSec = f.nSamplesPerSec * f.nBlockAlign;
                f.cbSize = 0;
                int r = waveInOpen(out hwi, 0, ref f, IntPtr.Zero, IntPtr.Zero, 0);
                if (r != 0) { hwi = IntPtr.Zero; return false; }
                abierto = true;
                return true;
            }
            catch { return false; }
        }

        public bool Empezar()
        {
            try
            {
                if (!abierto && !Abrir()) return false;
                if (grabando) return true;
                datos = Marshal.AllocHGlobal(BYTES_MAX);
                cabecera = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WAVEHDR)));
                WAVEHDR h = new WAVEHDR();
                h.lpData = datos;
                h.dwBufferLength = (uint)BYTES_MAX;
                h.dwBytesRecorded = 0;
                h.dwFlags = 0;
                Marshal.StructureToPtr(h, cabecera, false);
                int tamH = Marshal.SizeOf(typeof(WAVEHDR));
                if (waveInPrepareHeader(hwi, cabecera, tamH) != 0) { Liberar(); return false; }
                if (waveInAddBuffer(hwi, cabecera, tamH) != 0) { Liberar(); return false; }
                if (waveInStart(hwi) != 0) { Liberar(); return false; }
                grabando = true;
                nivel = 0;
                medir = true;
                medidor = new Thread(Medir);
                medidor.IsBackground = true;
                medidor.Start();
                return true;
            }
            catch { return false; }
        }

        void Medir()
        {
            while (medir)
            {
                try
                {
                    int grabados = Grabados();
                    if (grabados > 320)
                    {
                        int desde = grabados - 320;
                        int suma = 0;
                        for (int i = 0; i < 320; i += 2)
                        {
                            short m = Marshal.ReadInt16(datos, desde + i);
                            suma += (m * m) / 1000;
                        }
                        double rms = Math.Sqrt(suma / 160.0);
                        int v = (int)(rms * 4);
                        if (v > 100) v = 100;
                        // Suavizado para que la barra no brinque.
                        nivel = (nivel * 2 + v) / 3;
                    }
                }
                catch { }
                Thread.Sleep(45);
            }
        }

        int Grabados()
        {
            try
            {
                WAVEHDR h = (WAVEHDR)Marshal.PtrToStructure(cabecera, typeof(WAVEHDR));
                int n = (int)h.dwBytesRecorded;
                if (n < 0) n = 0;
                if (n > BYTES_MAX) n = BYTES_MAX;
                return n;
            }
            catch { return 0; }
        }

        // Detiene la grabacion y deja el audio en memoria como WAV listo para reconocer.
        public bool Parar()
        {
            try
            {
                if (!grabando) return false;
                medir = false;
                int grabados = Grabados();
                try { waveInStop(hwi); } catch { }
                try { waveInReset(hwi); } catch { }
                grabando = false;
                nivel = 0;
                if (grabados < 3200) { Liberar(); return false; }   // menos de 0.1 s: fue un roce
                byte[] pcm = new byte[grabados];
                Marshal.Copy(datos, pcm, 0, grabados);
                wav = new MemoryStream();
                EscribirWav(wav, pcm);
                Liberar();
                return true;
            }
            catch { return false; }
        }

        void Liberar()
        {
            try { if (hwi != IntPtr.Zero && cabecera != IntPtr.Zero) waveInUnprepareHeader(hwi, cabecera, Marshal.SizeOf(typeof(WAVEHDR))); } catch { }
            try { if (cabecera != IntPtr.Zero) Marshal.FreeHGlobal(cabecera); } catch { }
            try { if (datos != IntPtr.Zero) Marshal.FreeHGlobal(datos); } catch { }
            cabecera = IntPtr.Zero;
            datos = IntPtr.Zero;
        }

        static void EscribirWav(Stream s, byte[] pcm)
        {
            BinaryWriter w = new BinaryWriter(s);
            w.Write(new char[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + pcm.Length);
            w.Write(new char[] { 'W', 'A', 'V', 'E' });
            w.Write(new char[] { 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(FRECUENCIA);
            w.Write(FRECUENCIA * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new char[] { 'd', 'a', 't', 'a' });
            w.Write(pcm.Length);
            w.Write(pcm);
            w.Flush();
            s.Position = 0;
        }

        // El reconocimiento de voz de Windows se usa por reflexion: asi el agente se
        // compila sin arrastrar la referencia a System.Speech y, si el equipo no la
        // tiene, sigue funcionando (graba y avisa) en vez de no arrancar.
        static Type TipoVoz(string nombre)
        {
            try { return Type.GetType(nombre + ", System.Speech", false); } catch { return null; }
        }

        public static CultureInfo CulturaEspanol()
        {
            try
            {
                Type t = TipoVoz("System.Speech.Recognition.SpeechRecognitionEngine");
                if (t == null) return null;
                object lista = t.GetMethod("InstalledRecognizers", Type.EmptyTypes).Invoke(null, null);
                System.Collections.IEnumerable it = lista as System.Collections.IEnumerable;
                if (it == null) return null;
                CultureInfo exacta = null;
                List<CultureInfo> otros = new List<CultureInfo>();
                foreach (object ri in it)
                {
                    object c = ri.GetType().GetProperty("Culture").GetValue(ri, null);
                    CultureInfo ci = c as CultureInfo;
                    if (ci == null) continue;
                    string n = ci.Name.ToLower();
                    if (n == "es-mx") exacta = ci;
                    else if (n.StartsWith("es")) otros.Add(ci);
                }
                if (exacta != null) return exacta;
                if (otros.Count > 0) return otros[0];
            }
            catch { }
            return null;
        }

        public static string QueReconoce()
        {
            try
            {
                Type t = TipoVoz("System.Speech.Recognition.SpeechRecognitionEngine");
                if (t == null) return "sin System.Speech";
                object lista = t.GetMethod("InstalledRecognizers", Type.EmptyTypes).Invoke(null, null);
                System.Collections.IEnumerable it = lista as System.Collections.IEnumerable;
                if (it == null) return "";
                StringBuilder sb = new StringBuilder();
                foreach (object ri in it)
                {
                    object c = ri.GetType().GetProperty("Culture").GetValue(ri, null);
                    CultureInfo ci = c as CultureInfo;
                    if (ci != null) sb.Append(ci.Name).Append(" ");
                }
                return sb.ToString().Trim();
            }
            catch { return ""; }
        }

        static string TextoDeError(Exception e)
        {
            Exception x = e;
            while (x.InnerException != null) x = x.InnerException;
            return x.Message;
        }

        // Pasa lo grabado a texto. Devuelve null y explica el motivo en error si no puede.
        public string Reconocer(out string error)
        {
            error = "";
            if (wav == null || wav.Length < 4000) { error = "no se grabo voz"; return null; }
            CultureInfo ci = CulturaEspanol();
            if (ci == null)
            {
                error = "este equipo no tiene reconocimiento de voz en espanol instalado";
                return null;
            }
            object motor = null;
            try
            {
                Type tRec = TipoVoz("System.Speech.Recognition.SpeechRecognitionEngine");
                Type tGra = TipoVoz("System.Speech.Recognition.DictationGrammar");
                if (tRec == null || tGra == null) { error = "no esta el reconocimiento de voz de Windows"; return null; }
                motor = Activator.CreateInstance(tRec, new object[] { ci });
                object gram = Activator.CreateInstance(tGra);
                tRec.GetMethod("LoadGrammar").Invoke(motor, new object[] { gram });
                wav.Position = 0;
                tRec.GetMethod("SetInputToWaveStream").Invoke(motor, new object[] { wav });
                object res = tRec.GetMethod("Recognize", new Type[] { typeof(TimeSpan) }).Invoke(motor, new object[] { TimeSpan.FromSeconds(15) });
                if (res == null) { error = "no te entendi, intentalo otra vez"; return null; }
                object txt = res.GetType().GetProperty("Text").GetValue(res, null);
                string s = ((txt as string) ?? "").Trim();
                if (s.Length == 0) { error = "no te entendi, intentalo otra vez"; return null; }
                return s;
            }
            catch (Exception e)
            {
                error = "el reconocimiento fallo: " + TextoDeError(e);
                return null;
            }
            finally
            {
                try { if (motor != null) motor.GetType().GetMethod("Dispose").Invoke(motor, null); } catch { }
            }
        }

        // Guarda el ultimo audio en la carpeta del agente, para poder revisarlo.
        public string Guardar(string nombre)
        {
            try
            {
                if (wav == null) return "";
                string p = Path.Combine(Programa.Carpeta, nombre + ".wav");
                wav.Position = 0;
                using (FileStream f = File.Create(p)) wav.CopyTo(f);
                return p;
            }
            catch { return ""; }
        }

        public void Dispose()
        {
            try
            {
                medir = false;
                if (grabando) { try { waveInStop(hwi); } catch { } try { waveInReset(hwi); } catch { } grabando = false; }
                Liberar();
                if (hwi != IntPtr.Zero) { try { waveInClose(hwi); } catch { } hwi = IntPtr.Zero; }
                abierto = false;
            }
            catch { }
        }
    }

    class Ventana : Form
    {
        Label titulo, sub, linea, sesion, aviso, equis;
        TextBox orden;
        Label marca;
        Button mic, enviar, bitacora, pausar, actualizar, salir, consola;
        Panel nivel;
        TextBox registro;
        NotifyIcon bandeja = null;
        ContextMenuStrip menuBandeja = null;
        ToolStripMenuItem itemModo = null;

        Microfono micro = new Microfono();
        Thread escucha = null;
        volatile bool continuo = false;
        DateTime ultimoToque = DateTime.MinValue;
        bool logAbierto = false;

        const int ANCHO = 440;
        const int ALTO_CERRADO = 286;
        const int ALTO_ABIERTO = 452;

        public Ventana()
        {
            Text = "Visor";
            try { Icon = IconoApp(); } catch { }
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(80, 80);
            Size = new Size(ANCHO, ALTO_CERRADO);
            TopMost = true;
            ShowInTaskbar = true;
            BackColor = Color.FromArgb(18, 25, 38);
            ForeColor = Color.FromArgb(234, 240, 250);
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            using (GraphicsPath rp = Overlay.Redondo(new Rectangle(0, 0, Width, Height), 18)) Region = new Region(rp);
            MouseDown += new MouseEventHandler(ArrastrarVentana);
            Paint += new PaintEventHandler(PintarVentana);
            PonerBandeja();
            Resize += new EventHandler(delegate(object o, EventArgs ev)
            {
                if (WindowState == FormWindowState.Minimized) { Hide(); ShowInTaskbar = false; }
            });

            titulo = Etiqueta("VISOR", 18, 12, 200, 26);
            titulo.Font = new Font("Segoe UI Semibold", 15f);
            sub = Etiqueta("agente de vision y accion", 20, 38, 300, 18);
            sub.ForeColor = Color.FromArgb(126, 144, 172);
            linea = Etiqueta("iniciando", 20, 60, 404, 18);
            sesion = Etiqueta("", 20, 80, 404, 16);
            sesion.Font = new Font("Segoe UI", 8f);
            sesion.ForeColor = Color.FromArgb(255, 180, 120);

            equis = Etiqueta("\u2715", 400, 10, 26, 26);
            equis.Font = new Font("Segoe UI", 11f);
            equis.TextAlign = ContentAlignment.MiddleCenter;
            equis.Cursor = Cursors.Hand;
            equis.Click += new EventHandler(Salir);

            // Campo de la orden: se escribe o se dicta. El marcador desaparece al escribir.
            orden = new TextBox();
            orden.Location = new Point(18, 104);
            orden.Size = new Size(404, 46);
            orden.Multiline = true;
            orden.BorderStyle = BorderStyle.None;
            orden.BackColor = Color.FromArgb(30, 40, 58);
            orden.ForeColor = Color.FromArgb(236, 242, 252);
            orden.Font = new Font("Segoe UI", 10.5f);
            orden.ScrollBars = ScrollBars.None;
            orden.TextChanged += new EventHandler(delegate(object o, EventArgs e) { Marca(); });
            orden.KeyDown += new KeyEventHandler(delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && !e.Shift) { e.SuppressKeyPress = true; Mandar(); }
            });
            Controls.Add(orden);

            marca = new Label();
            marca.Text = "escribe o dicta lo que quieres que haga";
            marca.Location = new Point(24, 114);
            marca.Size = new Size(380, 20);
            marca.BackColor = Color.FromArgb(30, 40, 58);
            marca.ForeColor = Color.FromArgb(120, 136, 160);
            marca.Font = new Font("Segoe UI", 9.5f);
            marca.Click += new EventHandler(delegate(object o, EventArgs e) { orden.Focus(); });
            Controls.Add(marca);
            marca.BringToFront();

            mic = Boton("\u25CF", 18, 160, 60, 46, Color.FromArgb(44, 52, 70), Color.FromArgb(230, 238, 250));
            mic.Font = new Font("Segoe UI", 13f);
            mic.MouseDown += new MouseEventHandler(MicAbajo);
            mic.MouseUp += new MouseEventHandler(MicArriba);

            enviar = Boton("Enviar", 86, 160, 170, 46, Color.FromArgb(46, 96, 220), Color.White);
            enviar.Click += new EventHandler(delegate(object o, EventArgs e) { Mandar(); });

            bitacora = Boton("Bitacora", 264, 160, 100, 46, Color.FromArgb(44, 52, 70), Color.FromArgb(230, 238, 250));
            bitacora.Click += new EventHandler(delegate(object o, EventArgs e) { VerBitacora(); });

            nivel = new Panel();
            nivel.Location = new Point(18, 214);
            nivel.Size = new Size(300, 14);
            nivel.BackColor = Color.Transparent;
            nivel.Paint += new PaintEventHandler(PintarNivel);
            Controls.Add(nivel);

            aviso = Etiqueta("listo", 324, 210, 98, 20);
            aviso.Font = new Font("Segoe UI", 8f);
            aviso.ForeColor = Color.FromArgb(126, 144, 172);
            aviso.TextAlign = ContentAlignment.MiddleRight;

            pausar = Boton("Pausar", 18, 236, 92, 34, Color.FromArgb(44, 52, 70), Color.FromArgb(230, 238, 250));
            pausar.Click += new EventHandler(Pulsar);
            actualizar = Boton("Actualizar", 118, 236, 104, 34, Color.FromArgb(44, 52, 70), Color.FromArgb(230, 238, 250));
            actualizar.Click += new EventHandler(BuscarActualizacion);
            consola = Boton("Consola", 230, 236, 96, 34, Color.FromArgb(44, 52, 70), Color.FromArgb(230, 238, 250));
            consola.Click += new EventHandler(delegate(object o, EventArgs e) { Programa.TraerAConsola(); });
            salir = Boton("Salir", 334, 236, 76, 34, Color.FromArgb(18, 25, 38), Color.FromArgb(150, 165, 190));
            salir.Click += new EventHandler(Salir);

            registro = new TextBox();
            registro.Location = new Point(18, 296);
            registro.Size = new Size(404, 140);
            registro.Multiline = true;
            registro.ReadOnly = true;
            registro.ScrollBars = ScrollBars.Vertical;
            registro.BorderStyle = BorderStyle.None;
            registro.BackColor = Color.FromArgb(24, 32, 46);
            registro.ForeColor = Color.FromArgb(178, 194, 216);
            registro.Font = new Font("Consolas", 8.25f);
            registro.Visible = false;
            Controls.Add(registro);

            Label mover = new Label();
            mover.Text = "";
            mover.BackColor = Color.Transparent;
            mover.Location = new Point(0, 0);
            mover.Size = new Size(392, 40);
            mover.MouseDown += new MouseEventHandler(ArrastrarVentana);
            Controls.Add(mover);
            mover.BringToFront();

            sub.Text = Programa.Equipo + " - " + Programa.Id;
            Programa.Anotar("ventana lista: " + ANCHO + "x" + ALTO_CERRADO);
        }

        Label Etiqueta(string texto, int x, int y, int ancho, int alto)
        {
            Label l = new Label();
            l.Text = texto;
            l.BackColor = Color.Transparent;
            l.ForeColor = Color.FromArgb(234, 240, 250);
            l.Location = new Point(x, y);
            l.Size = new Size(ancho, alto);
            Controls.Add(l);
            return l;
        }

        Button Boton(string texto, int x, int y, int ancho, int alto, Color fondo, Color letra)
        {
            Button b = new Button();
            b.Text = texto;
            b.Location = new Point(x, y);
            b.Size = new Size(ancho, alto);
            b.BackColor = fondo;
            b.ForeColor = letra;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = new Font("Segoe UI Semibold", 9.5f);
            b.Cursor = Cursors.Hand;
            using (GraphicsPath rb = Overlay.Redondo(new Rectangle(0, 0, ancho, alto), 10)) b.Region = new Region(rb);
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(fondo, 0.25f);
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(fondo, 0.1f);
            Controls.Add(b);
            return b;
        }

        void Marca()
        {
            bool vacio = string.IsNullOrEmpty(orden.Text);
            marca.Visible = vacio;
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
            try { Overlay.Acrilico(Handle); } catch { }
            try { Vidrio.Sistema(Handle); } catch { }
        }

        void PintarVentana(object o, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (GraphicsPath p = Overlay.Redondo(new Rectangle(0, 0, Width, Height), 18))
            {
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Color.FromArgb(34, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                {
                    GraphicsState st = g.Save();
                    g.SetClip(p);
                    g.FillRectangle(br, new Rectangle(0, 0, Width, Height));
                    g.Restore(st);
                }
                using (Pen borde = new Pen(Color.FromArgb(70, 255, 255, 255), 1f)) g.DrawPath(borde, p);
            }
        }

        void PintarNivel(object o, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int barras = 20;
            int ancho = nivel.Width / barras;
            int valor = continuo ? 55 : micro.Nivel;
            for (int i = 0; i < barras; i++)
            {
                int alto = 3 + (i * valor * 11) / (100 * barras) + (valor > (i * 100 / barras) ? 2 : 0);
                if (alto > nivel.Height) alto = nivel.Height;
                Color c = Color.FromArgb(60, 78, 104);
                if (micro.Grabando || continuo)
                    c = valor > (i * 100 / barras) ? Color.FromArgb(95, 227, 161) : Color.FromArgb(52, 70, 96);
                using (SolidBrush b = new SolidBrush(c))
                    g.FillRectangle(b, i * ancho + 1, nivel.Height - alto, Math.Max(2, ancho - 3), alto);
            }
        }

        // --- microfono ---

        void MicAbajo(object o, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (continuo) return;
            if (!micro.HayDispositivo)
            {
                aviso.Text = "sin microfono";
                Programa.Anotar("no hay microfono en este equipo");
                return;
            }
            if (!micro.Empezar())
            {
                aviso.Text = "no pude abrir el microfono";
                return;
            }
            mic.BackColor = Color.FromArgb(192, 57, 43);
            aviso.Text = "habla...";
            if (reloj != null) reloj.Enabled = true;
        }

        void MicArriba(object o, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            DateTime ahora = DateTime.Now;
            bool doble = (ahora - ultimoToque).TotalMilliseconds < 420;
            ultimoToque = ahora;
            if (continuo) { if (doble) DejarContinuo(false); return; }
            if (!micro.Grabando) return;
            bool hay = micro.Parar();
            mic.BackColor = Color.FromArgb(44, 52, 70);
            if (!hay) { aviso.Text = "muy corto"; return; }
            aviso.Text = "oyendo...";
            Thread t = new Thread(delegate()
            {
                string error;
                string texto = micro.Reconocer(out error);
                if (texto == null)
                {
                    PonerAviso(error);
                    Programa.AnotarBitacora("micro: " + error);
                    return;
                }
                PonerTexto(texto);
            });
            t.IsBackground = true;
            t.Start();
            if (doble) DejarContinuo(true);
        }

        void DejarContinuo(bool activar)
        {
            continuo = activar;
            if (activar)
            {
                if (!micro.HayDispositivo) { continuo = false; PonerAviso("sin microfono"); return; }
                if (Microfono.CulturaEspanol() == null) { continuo = false; PonerAviso("sin reconocimiento en espanol"); return; }
                mic.BackColor = Color.FromArgb(46, 160, 96);
                PonerAviso("escuchando (di \"visor\" y la orden)");
                Programa.Anotar("micro: escucha continua encendida");
                escucha = new Thread(BucleEscucha);
                escucha.IsBackground = true;
                escucha.Start();
            }
            else
            {
                mic.BackColor = Color.FromArgb(44, 52, 70);
                PonerAviso("escucha continua apagada");
                Programa.Anotar("micro: escucha continua apagada");
            }
        }

        // Escucha continua: graba tramos de cuatro segundos y solo hace caso a lo que
        // empieza por la palabra "visor". Lo demas se anota y se descarta.
        void BucleEscucha()
        {
            while (continuo)
            {
                try
                {
                    if (!micro.Empezar()) { Thread.Sleep(500); continue; }
                    int esperado = 0;
                    while (continuo && esperado < 40) { Thread.Sleep(100); esperado++; }
                    bool hay = micro.Parar();
                    if (!continuo) break;
                    if (!hay) continue;
                    string error;
                    string texto = micro.Reconocer(out error);
                    if (texto == null) continue;
                    string plano = Programa.Plano(texto);
                    int i = plano.IndexOf("visor");
                    if (i < 0)
                    {
                        Programa.AnotarBitacora("oido, no dirigido: " + texto);
                        continue;
                    }
                    string ordenTexto = texto.Substring(Math.Min(texto.Length, i + 5)).Trim();
                    ordenTexto = ordenTexto.TrimStart(',', '.', ':', ' ');
                    if (ordenTexto.Length < 3) { Programa.AnotarBitacora("oido solo el nombre: " + texto); continue; }
                    Programa.AnotarBitacora("orden dictada: " + ordenTexto);
                    PonerTexto(ordenTexto);
                }
                catch (Exception e) { Programa.Anotar("escucha continua fallo: " + e.Message); Thread.Sleep(800); }
            }
        }

        void PonerTexto(string texto)
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action<string>(PonerTexto), new object[] { texto }); return; }
                orden.Text = texto;
                aviso.Text = "dicho";
                orden.Focus();
                orden.SelectionStart = orden.Text.Length;
            }
            catch { }
        }

        void PonerAviso(string texto)
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action<string>(PonerAviso), new object[] { texto }); return; }
                aviso.Text = texto;
            }
            catch { }
        }

        System.Windows.Forms.Timer reloj;
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            reloj = new System.Windows.Forms.Timer();
            reloj.Interval = 60;
            reloj.Tick += new EventHandler(delegate(object o, EventArgs ev) { nivel.Invalidate(); });
            reloj.Start();
        }

        // --- ordenes ---

        void Mandar()
        {
            string texto = (orden.Text ?? "").Trim();
            if (texto.Length == 0) { aviso.Text = "escribe la orden"; return; }
            aviso.Text = "enviando...";
            string detalle;
            bool alPortal = Programa.EnviarOrden(texto, out detalle);
            aviso.Text = alPortal ? "enviada" : "aqui mismo";
            Programa.AnotarBitacora((alPortal ? "orden al portal: " : "orden local: ") + texto + " (" + detalle + ")");
            if (alPortal) orden.Text = "";
            ActualizarRegistro();
        }

        void VerBitacora()
        {
            logAbierto = !logAbierto;
            registro.Visible = logAbierto;
            Height = logAbierto ? ALTO_ABIERTO : ALTO_CERRADO;
            using (GraphicsPath rp = Overlay.Redondo(new Rectangle(0, 0, Width, Height), 18)) Region = new Region(rp);
            bitacora.BackColor = logAbierto ? Color.FromArgb(46, 96, 220) : Color.FromArgb(44, 52, 70);
            ActualizarRegistro();
        }

        public void ActualizarRegistro()
        {
            try
            {
                if (!logAbierto || registro == null) return;
                string[] lineas = Programa.UltimasBitacora(60);
                string t = string.Join(Environment.NewLine, lineas);
                if (registro.Text != t)
                {
                    registro.Text = t;
                    registro.SelectionStart = registro.Text.Length;
                    registro.ScrollToCaret();
                }
            }
            catch { }
        }

        // --- estado ---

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
                sesion.ForeColor = Color.FromArgb(255, 180, 120);
                sesion.Text = "sin pantalla (Escritorio Remoto desconectado): puedo escribir, no capturar. Pulsa Consola.";
            }
            else if (textoEstado != "")
            {
                sesion.ForeColor = Color.FromArgb(255, 180, 120);
                sesion.Text = textoEstado;
            }
            else
            {
                sesion.ForeColor = Color.FromArgb(120, 200, 150);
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

        public void CambiarEstado(string t)
        {
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action<string>(CambiarEstado), new object[] { t });
                    return;
                }
                linea.Text = t;
                if (t.StartsWith("conectado")) linea.ForeColor = Color.FromArgb(95, 227, 161);
                else if (t.StartsWith("sin conexión") || t.StartsWith("no pude")) linea.ForeColor = Color.FromArgb(255, 180, 180);
                else linea.ForeColor = Color.FromArgb(255, 214, 150);
                ActualizarRegistro();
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
            pausar.Text = Programa.Pausado ? "Reanudar" : "Pausar";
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
                menuBandeja.Items.Add("Traer la sesion a consola", null, new EventHandler(delegate(object o, EventArgs e) { Programa.TraerAConsola(); }));
                itemModo = new ToolStripMenuItem("Modo: " + Programa.Modo());
                itemModo.Click += new EventHandler(delegate(object o, EventArgs e)
                {
                    Programa.PonerModo(Programa.Modo() == "objetivo" ? "pasos" : "objetivo");
                    itemModo.Text = "Modo: " + Programa.Modo();
                    Programa.Anotar("modo cambiado a " + Programa.Modo());
                });
                menuBandeja.Items.Add(itemModo);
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
            try { continuo = false; micro.Dispose(); } catch { }
            try { if (bandeja != null) { bandeja.Visible = false; bandeja.Dispose(); bandeja = null; } } catch { }
            base.OnFormClosing(e);
        }

        void Salir(object o, EventArgs e)
        {
            try { continuo = false; } catch { }
            try { if (bandeja != null) { bandeja.Visible = false; } } catch { }
            Application.Exit();
        }
    }
}
