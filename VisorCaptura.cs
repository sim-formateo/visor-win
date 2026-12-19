using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;

// Visor - captura con la sesion bloqueada.
//
// ESTO NO ESTA PUBLICADO. Vive en la rama sesion-bloqueada y se prueba en CI hasta donde
// CI llega. Los cuatro criterios de aceptacion del documento (bloquear con Win+L y que la
// imagen siga llegando, cerrar la vista y que deje de capturar, desbloquear sin cortar, y
// que el pipe rechace a otra cuenta) necesitan una maquina con sesion que se pueda
// bloquear. Un andamio que pasa no es la funcion.
//
// Por que un servicio: un proceso normal no puede leer el escritorio de inicio de sesion.
// Windows lo impide por diseno. Hace falta un proceso como SYSTEM en la sesion de consola
// que abra el escritorio Winlogon y capture desde ahi. Es lo que hace AnyDesk.
//
// Reglas duras:
//   - Solo captura cuando el agente le dice, por el pipe, que hay una sala abierta, y
//     mientras el latido tenga menos de 25 s. Sin sala, duerme.
//   - Solo atiende al usuario de la sesion de consola: compara el SID del que se conecta
//     con el SID del usuario de la consola. A otro, lo rechaza.
//   - No escribe archivos: el JPEG va por el pipe, en memoria, y lo sube el agente.
//   - No abre red por su cuenta. No acepta mas comandos que estado, sala, captura y cierra.
namespace Visor
{
    static class ProgramaCaptura
    {
        const string NombrePipe = "visor-captura";
        const string NombreServicio = "VisorCaptura";

        static readonly object candado = new object();
        static DateTime ultimoLatido = DateTime.MinValue;
        // Solo para la prueba de CI: en el servicio real siempre es null y manda el SID de la
        // consola. En un runner no hay sesion de consola, asi que sin esto no se podria probar
        // el protocolo del pipe. El servicio nunca lo usa.
        static string sidPermitidoPrueba = null;
        static bool pedidoCierre = false;

        // ===== arranque =====
        static int Main(string[] args)
        {
            string a = args.Length > 0 ? args[0].ToLower() : "";
            try
            {
                if (a == "--instalar") return Instalar();
                if (a == "--quitar") return Quitar();
                if (a == "--consola")
                {
                    for (int i = 1; i + 1 < args.Length; i++)
                        if (args[i] == "--sid-permitido") sidPermitidoPrueba = args[i + 1];
                    return Consola();
                }
                if (a == "--prueba-sid") return PruebaSid();
                if (a == "--cliente") return Cliente(args.Length > 1 ? args[1] : "estado");
                ServiceBase.Run(new ServicioCaptura());
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("ERROR " + e.Message);
                return 1;
            }
        }

        // ===== servicio =====
        class ServicioCaptura : ServiceBase
        {
            Thread hilo;
            public ServicioCaptura() { ServiceName = NombreServicio; CanStop = true; }
            protected override void OnStart(string[] args)
            {
                pedidoCierre = false;
                hilo = new Thread(Bucle);
                hilo.IsBackground = true;
                hilo.Start();
            }
            protected override void OnStop()
            {
                pedidoCierre = true;
                try { if (hilo != null) hilo.Join(3000); } catch { }
            }
        }

        // ===== consola: el mismo bucle sin el administrador de servicios, para poder
        // probarlo en CI. No captura nada por su cuenta.
        static int Consola()
        {
            Console.WriteLine("CONSOLA " + DateTime.Now.ToString("s"));
            Console.WriteLine("sid consola: " + SidConsola());
            if (sidPermitidoPrueba != null) Console.WriteLine("MODO PRUEBA: acepto el sid " + sidPermitidoPrueba + "; en el servicio real solo vale el de la consola");
            pedidoCierre = false;
            Bucle();
            return 0;
        }

        static void Bucle()
        {
            while (!pedidoCierre)
            {
                NamedPipeServerStream pipe = null;
                try
                {
                    pipe = CrearPipe();
                    pipe.WaitForConnection();
                    Atender(pipe);
                }
                catch (Exception e)
                {
                    if (!pedidoCierre) Console.Error.WriteLine("pipe: " + e.Message);
                    Thread.Sleep(300);
                }
                finally
                {
                    try { if (pipe != null) pipe.Dispose(); } catch { }
                }
            }
        }

        static NamedPipeServerStream CrearPipe()
        {
            // Solo el usuario de la consola, SYSTEM y administradores pueden conectarse.
            PipeSecurity ps = new PipeSecurity();
            string sid = SidConsola();
            if (!string.IsNullOrEmpty(sid))
            {
                try
                {
                    ps.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(sid), PipeAccessRights.ReadWrite, AccessControlType.Allow));
                }
                catch { }
            }
            try { ps.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.FullControl, AccessControlType.Allow)); } catch { }
            try { ps.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.FullControl, AccessControlType.Allow)); } catch { }
            return new NamedPipeServerStream(NombrePipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 4096, 4096, ps);
        }

        static void Atender(NamedPipeServerStream pipe)
        {
            // Primero se lee el comando: Windows no deja suplantar al que se conecta hasta que
            // hay datos leidos del pipe.
            string comando = Leer(pipe);

            // Quien se conecta: si no es el usuario de la consola, no se atiende.
            string sidCliente = "";
            try { pipe.RunAsClient(delegate() { sidCliente = WindowsIdentity.GetCurrent().User.Value; }); }
            catch (Exception e) { Escribir(pipe, "NO no pude ver quien se conecta: " + e.Message); return; }
            string sidConsola = sidPermitidoPrueba != null ? sidPermitidoPrueba : SidConsola();
            if (!SidPermitido(sidCliente, sidConsola))
            {
                Escribir(pipe, "NO el que se conecta no es el usuario de la consola (" + sidCliente + ")");
                return;
            }
            string c = (comando == null ? "" : comando.Trim().ToLower());
            if (c == "estado")
            {
                Escribir(pipe, SalaViva() ? "SALA VIVA" : "SIN SALA");
                return;
            }
            if (c == "sala")
            {
                lock (candado) { ultimoLatido = DateTime.Now; }
                Escribir(pipe, "SALA VIVA");
                return;
            }
            if (c == "cierra")
            {
                pedidoCierre = true;
                Escribir(pipe, "OK cerrando");
                return;
            }
            if (c == "captura")
            {
                if (!SalaViva()) { Escribir(pipe, "SIN SALA no capturo: no hay sala abierta"); return; }
                byte[] jpg;
                string error;
                if (!CapturarEscritorioDeSesion(out jpg, out error)) { Escribir(pipe, "NO " + error); return; }
                Escribir(pipe, "OK " + jpg.Length);
                try { pipe.Write(jpg, 0, jpg.Length); pipe.Flush(); } catch { }
                return;
            }
            Escribir(pipe, "NO no conozco ese comando: " + (comando == null ? "" : comando.Trim()));
        }

        static bool SalaViva()
        {
            lock (candado)
            {
                return ultimoLatido != DateTime.MinValue && (DateTime.Now - ultimoLatido).TotalSeconds < 25;
            }
        }

        static void Escribir(Stream s, string linea)
        {
            byte[] b = Encoding.UTF8.GetBytes(linea + "\n");
            s.Write(b, 0, b.Length);
            s.Flush();
        }

        static string Leer(Stream s)
        {
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                int x = s.ReadByte();
                if (x < 0 || x == 10) break;
                if (x != 13) sb.Append((char)x);
                if (sb.Length > 200) break;
            }
            return sb.ToString();
        }

        // ===== SID =====
        // El que se conecta solo vale si es el usuario de la consola. Se compara el SID, no
        // el nombre: dos cuentas pueden llamarse parecido.
        internal static bool SidPermitido(string sidCliente, string sidConsola)
        {
            if (string.IsNullOrEmpty(sidCliente)) return false;
            if (string.IsNullOrEmpty(sidConsola)) return false;
            if (sidCliente.StartsWith("S-1-5-18")) return false;          // SYSTEM no es el usuario
            if (sidCliente.StartsWith("S-1-5-19") || sidCliente.StartsWith("S-1-5-20")) return false;
            return string.Equals(sidCliente, sidConsola, StringComparison.OrdinalIgnoreCase);
        }

        static string SidConsola()
        {
            try
            {
                uint sesion = WTSGetActiveConsoleSessionId();
                if (sesion == 0xFFFFFFFF) return "";
                IntPtr tok;
                if (!WTSQueryUserToken(sesion, out tok)) return "";
                try
                {
                    int largo = 0;
                    GetTokenInformation(tok, 1, IntPtr.Zero, 0, out largo);
                    IntPtr buf = Marshal.AllocHGlobal(largo);
                    try
                    {
                        if (!GetTokenInformation(tok, 1, buf, largo, out largo)) return "";
                        IntPtr sid = Marshal.ReadIntPtr(buf);
                        IntPtr texto;
                        if (!ConvertSidToStringSid(sid, out texto)) return "";
                        try { return Marshal.PtrToStringUni(texto); }
                        finally { LocalFree(texto); }
                    }
                    finally { Marshal.FreeHGlobal(buf); }
                }
                finally { CloseHandle(tok); }
            }
            catch { return ""; }
        }

        // ===== captura del escritorio de inicio de sesion =====
        static bool CapturarEscritorioDeSesion(out byte[] jpg, out string error)
        {
            jpg = null;
            error = "";
            IntPtr escritorio = IntPtr.Zero;
            IntPtr escritorioAnterior = IntPtr.Zero;
            try
            {
                escritorio = OpenInputDesktop(0, false, DESKTOP_READOBJECTS | DESKTOP_SWITCHDESKTOP);
                if (escritorio == IntPtr.Zero)
                {
                    error = "no pude abrir el escritorio de inicio de sesión (código " + Marshal.GetLastWin32Error() + ")";
                    return false;
                }
                escritorioAnterior = GetThreadDesktop(GetCurrentThreadId());
                if (!SetThreadDesktop(escritorio))
                {
                    error = "no pude cambiarme al escritorio de inicio de sesión (código " + Marshal.GetLastWin32Error() + ")";
                    return false;
                }
                Rectangle r = System.Windows.Forms.SystemInformation.VirtualScreen;
                using (Bitmap bmp = new Bitmap(r.Width, r.Height))
                {
                    using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Left, r.Top, 0, 0, bmp.Size);
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Jpeg);
                        jpg = ms.ToArray();
                    }
                }
                if (jpg == null || jpg.Length < 1000) { error = "la captura salió vacía"; return false; }
                return true;
            }
            catch (Exception e) { error = "no pude capturar: " + e.Message; return false; }
            finally
            {
                try { if (escritorioAnterior != IntPtr.Zero) SetThreadDesktop(escritorioAnterior); } catch { }
                try { if (escritorio != IntPtr.Zero) CloseDesktop(escritorio); } catch { }
            }
        }

        // ===== prueba del SID, sin necesidad de otra cuenta =====
        static int PruebaSid()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA SID " + DateTime.Now.ToString("s"));
            string yo = "";
            try { yo = WindowsIdentity.GetCurrent().User.Value; } catch { }
            sb.AppendLine("mi sid: " + yo);
            sb.AppendLine("sid de la consola: " + SidConsola());

            Caso(sb, ref fallos, "el usuario de la consola entra", SidPermitido(yo, yo), true);
            Caso(sb, ref fallos, "SYSTEM no entra", SidPermitido("S-1-5-18", "S-1-5-21-1-2-3-1001"), false);
            Caso(sb, ref fallos, "otro usuario no entra", SidPermitido("S-1-5-21-9-9-9-1002", "S-1-5-21-1-2-3-1001"), false);
            Caso(sb, ref fallos, "sin sid de consola no entra nadie", SidPermitido(yo, ""), false);
            Caso(sb, ref fallos, "sin sid del cliente no entra nadie", SidPermitido("", "S-1-5-21-1-2-3-1001"), false);
            Caso(sb, ref fallos, "SERVICIO LOCAL no entra", SidPermitido("S-1-5-19", "S-1-5-19"), false);

            sb.AppendLine(fallos == 0 ? "PRUEBA SID OK" : ("PRUEBA SID FALLOS " + fallos));
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        static void Caso(StringBuilder sb, ref int fallos, string que, bool salio, bool esperado)
        {
            bool bien = salio == esperado;
            if (!bien) fallos++;
            sb.AppendLine((bien ? "ok    " : "FALLO ") + que + " -> " + (salio ? "entra" : "no entra"));
        }

        // ===== cliente del pipe, para probar sin el agente =====
        static int Cliente(string comando)
        {
            try
            {
                using (NamedPipeClientStream c = new NamedPipeClientStream(".", NombrePipe, PipeDirection.InOut))
                {
                    c.Connect(5000);
                    Escribir(c, comando);
                    string resp = Leer(c);
                    Console.WriteLine("RESPUESTA " + resp);
                    if (resp != null && resp.StartsWith("OK ") && comando.ToLower() == "captura")
                    {
                        string[] p = resp.Split(' ');
                        int n = 0;
                        int.TryParse(p[1], out n);
                        byte[] buf = new byte[n];
                        int leido = 0;
                        while (leido < n)
                        {
                            int x = c.Read(buf, leido, n - leido);
                            if (x <= 0) break;
                            leido += x;
                        }
                        Console.WriteLine("CUADRO " + leido + " bytes");
                    }
                }
                return 0;
            }
            catch (Exception e)
            {
                Console.WriteLine("ERROR " + e.Message);
                return 1;
            }
        }

        // ===== instalacion =====
        static int Instalar()
        {
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            int r1 = Correr("sc.exe", "create " + NombreServicio + " binPath= \"" + exe + "\" start= auto obj= LocalSystem DisplayName= \"Visor captura\"");
            if (r1 != 0) return r1;
            Correr("sc.exe", "description " + NombreServicio + " \"Captura la pantalla cuando la sesion esta bloqueada, solo si el usuario tiene la vista abierta.\"");
            return Correr("sc.exe", "start " + NombreServicio);
        }

        static int Quitar()
        {
            Correr("sc.exe", "stop " + NombreServicio);
            return Correr("sc.exe", "delete " + NombreServicio);
        }

        static int Correr(string exe, string args)
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(exe, args);
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                {
                    string salida = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(20000);
                    Console.Write(salida);
                    return p.ExitCode;
                }
            }
            catch (Exception e) { Console.Error.WriteLine("ERROR " + e.Message); return 1; }
        }

        // ===== Win32 =====
        const int DESKTOP_READOBJECTS = 0x0001;
        const int DESKTOP_SWITCHDESKTOP = 0x0100;

        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, int access);
        [DllImport("user32.dll", SetLastError = true)] static extern bool CloseDesktop(IntPtr h);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr GetThreadDesktop(uint idHilo);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SetThreadDesktop(IntPtr h);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll")] static extern uint WTSGetActiveConsoleSessionId();
        [DllImport("wtsapi32.dll", SetLastError = true)] static extern bool WTSQueryUserToken(uint sesion, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool GetTokenInformation(IntPtr token, int clase, IntPtr info, int largo, out int devuelto);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool ConvertSidToStringSid(IntPtr sid, out IntPtr texto);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
    }
}
