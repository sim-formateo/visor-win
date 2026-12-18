using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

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
        public static Ventana W;
        public static string Version = "2.1.2";

        [STAThread]
        static void Main(string[] args)
        {
            bool selftest = false;
            bool limpiar = false;
            bool instalar = false;
            bool consola = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--selftest") selftest = true;
                    if (args[i] == "--limpiar") limpiar = true;
                    if (args[i] == "--instalar") instalar = true;
                    if (args[i] == "--consola") consola = true;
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

                if (limpiar) { Limpiar(); return; }
                if (instalar) { Instalar(); return; }
                if (consola) { Consola(); return; }
                if (selftest) { Environment.Exit(SelfTest()); return; }

                bool nuevo = false;
                System.Threading.Mutex unico = new System.Threading.Mutex(true, "VisorAgenteUnico", out nuevo);
                if (!nuevo)
                {
                    Anotar("ya hay otra instancia corriendo");
                    return;
                }

                Anotar("inicio " + Id + " en " + Equipo);
                Thread hilo = new Thread(Bucle);
                hilo.IsBackground = true;
                hilo.Start();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                W = new Ventana();
                Application.Run(W);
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
                    AnotarConsola(sello + " sesion " + si.SessionId + " estado " + NombreEstado(si.State) + " usuario " + usuario + " sin accion");
                }
            }
            WTSFreeMemory(info);
            if (desconectadas == 0) AnotarConsola(sello + " ninguna sesion desconectada");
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

        static void AnotarConsola(string linea)
        {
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

        public static void Estado(string t)
        {
            try { File.WriteAllText(Path.Combine(Carpeta, "estado.txt"), t); } catch { }
            if (W != null) W.CambiarEstado(t);
        }

        static void Bucle()
        {
            string os = Environment.OSVersion.VersionString;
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
                    Estado("conectado " + DateTime.Now.ToString("HH:mm:ss"));
                    Dictionary<string, object> d = Json(resp);
                    object o;
                    if (d != null && d.TryGetValue("order", out o) && o is Dictionary<string, object>)
                    {
                        Dictionary<string, object> orden = (Dictionary<string, object>)o;
                        if (Pausado) Paso(Str(orden, "id"), 0, 1, "El agente esta en pausa", "error", true, null);
                        else if (Str(orden, "action") == "capturar") Capturar(orden);
                        else Peticion(orden);
                    }
                }
                catch (Exception e)
                {
                    Estado("sin conexion: " + Corto(e.Message));
                    Anotar("poll fallo: " + e.Message);
                }
                Thread.Sleep(5000);
            }
        }

        static string Corto(string s)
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

        static byte[] AJPEG(Bitmap bmp, out string b64)
        {
            b64 = "";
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

        static bool HayPantalla()
        {
            IntPtr dc = GetDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return false;
            ReleaseDC(IntPtr.Zero, dc);
            return true;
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

        static Dictionary<string, object> Json(string s)
        {
            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = 40000000;
                return (Dictionary<string, object>)js.DeserializeObject(s);
            }
            catch { return null; }
        }

        static string Str(Dictionary<string, object> d, string k)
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
    }

    class Ventana : Form
    {
        Label titulo, linea, detalle, sesion;
        Button boton;

        public Ventana()
        {
            Text = "Visor";
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(80, 80);
            Size = new Size(400, 215);
            TopMost = true;
            ShowInTaskbar = true;
            BackColor = Color.FromArgb(15, 23, 36);
            ForeColor = Color.FromArgb(234, 240, 250);
            Font = new Font("Segoe UI", 9f);

            titulo = new Label();
            titulo.Text = "VISOR";
            titulo.Font = new Font("Segoe UI Semibold", 15f);
            titulo.ForeColor = Color.FromArgb(234, 240, 250);
            titulo.Location = new Point(18, 12);
            titulo.Size = new Size(200, 28);
            Controls.Add(titulo);

            Label sub = new Label();
            sub.Text = "agente de vision y accion";
            sub.ForeColor = Color.FromArgb(126, 144, 172);
            sub.Location = new Point(20, 40);
            sub.Size = new Size(240, 18);
            Controls.Add(sub);

            linea = new Label();
            linea.Text = "iniciando";
            linea.ForeColor = Color.FromArgb(220, 230, 245);
            linea.Location = new Point(20, 72);
            linea.Size = new Size(350, 20);
            Controls.Add(linea);

            sesion = new Label();
            sesion.Text = "";
            sesion.Font = new Font("Segoe UI", 8f);
            sesion.ForeColor = Color.FromArgb(255, 180, 120);
            sesion.Location = new Point(20, 110);
            sesion.Size = new Size(360, 28);
            Controls.Add(sesion);

            detalle = new Label();
            detalle.Text = "";
            detalle.ForeColor = Color.FromArgb(126, 144, 172);
            detalle.Location = new Point(20, 94);
            detalle.Size = new Size(360, 34);
            Controls.Add(detalle);

            boton = new Button();
            boton.Text = "Pausar";
            boton.Location = new Point(20, 138);
            boton.Size = new Size(110, 30);
            boton.BackColor = Color.FromArgb(29, 78, 216);
            boton.ForeColor = Color.White;
            boton.FlatStyle = FlatStyle.Flat;
            boton.Click += new EventHandler(Pulsar);
            Controls.Add(boton);

            Button cerrar = new Button();
            cerrar.Text = "Salir";
            cerrar.Location = new Point(140, 138);
            cerrar.Size = new Size(90, 30);
            cerrar.FlatStyle = FlatStyle.Flat;
            cerrar.Click += new EventHandler(Salir);
            Controls.Add(cerrar);

            detalle.Text = Programa.Equipo + " - " + Programa.Id;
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
                sesion.ForeColor = Color.FromArgb(255, 180, 120);
                sesion.Text = "sin pantalla: reconecta el Escritorio Remoto o espera el traspaso a la consola";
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
                else linea.ForeColor = Color.FromArgb(255, 180, 180);
            }
            catch { }
        }

        void Pulsar(object o, EventArgs e)
        {
            Programa.Pausado = !Programa.Pausado;
            boton.Text = Programa.Pausado ? "Reanudar" : "Pausar";
            linea.Text = Programa.Pausado ? "en pausa" : "reanudando";
        }

        void Salir(object o, EventArgs e)
        {
            Close();
        }
    }
}
