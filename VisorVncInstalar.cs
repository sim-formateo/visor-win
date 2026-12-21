// El Visor instala el servidor VNC local el mismo, con los permisos que ya tiene.
//
// Por que: el .bat de doble clic depende del UAC, y por conexion remota el aviso de UAC a
// veces ni se ve (a el se le abre y se cierra sin decir nada). El agente ya corre elevado
// ("elevado=si" en su bitacora), y un proceso elevado puede lanzar msiexec en silencio sin
// que salte ningun aviso. Asi el no toca nada.
//
// Lo que hace, en orden, y solo si el puerto 5900 no escucha:
//   1. Si el Visor no corre elevado, no lo intenta y lo dice.
//   2. Saca la contrasena que ya guarda el Visor (8 caracteres).
//   3. Consigue el MSI de TightVNC 2.8.91 en %TEMP%: si no esta, lo baja y comprueba que
//      pese exactamente lo que tiene que pesar. Si no coincide, no lo usa.
//   4. Lo instala con msiexec en silencio: como servicio, con esa contrasena, sin excepcion
//      de firewall y solo loopback.
//   5. Comprueba lo que de verdad quedo (proceso tvnserver y puerto 5900) y lo devuelve como
//      una linea para la bitacora: "vnc instalacion: LISTO ..." o "vnc instalacion: NO PUDE ...".
//
// Es idempotente: si el 5900 ya escucha, no hace nada. Y no reintenta mas de una vez cada
// 6 horas, para no bajarse 2,4 MB en cada arranque si el equipo no tiene internet.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;

namespace Visor
{
    static partial class Programa
    {
        const string VncMsi = "tightvnc-2.8.91-gpl-setup-64bit.msi";
        const long VncMsiBytes = 2465792;
        const string VncMsiUrl = "https://www.tightvnc.com/download/2.8.91/tightvnc-2.8.91-gpl-setup-64bit.msi";

        static string RutaIntentoVnc()
        {
            try { return Path.Combine(Carpeta, "vnc-instalo.txt"); } catch { return "vnc-instalo.txt"; }
        }

        // La linea que va a la bitacora. Se separa para poder probarla sin instalar nada.
        internal static string TextoDeLaInstalacionDelVnc(bool elevado, bool yaEscuchaba, bool bajo, long peso,
            int codigoMsiexec, bool escucha, bool proceso, bool reglaFirewall, string motivo)
        {
            if (yaEscuchaba) return "vnc instalacion: ya estaba (el puerto 5900 escucha); no toque nada";
            if (!elevado) return "vnc instalacion: NO PUDE (el Visor no corre elevado; sin permisos de administrador no instalo nada)";
            if (motivo != null && motivo.Length > 0) return "vnc instalacion: NO PUDE (" + motivo + ")";
            if (codigoMsiexec != 0 && codigoMsiexec != 3010)
                return "vnc instalacion: NO PUDE (msiexec termino con codigo " + codigoMsiexec + ")";
            if (!escucha || !proceso)
                return "vnc instalacion: NO PUDE (se instalo pero el puerto 5900 " + (escucha ? "escucha" : "NO escucha")
                    + " y el proceso tvnserver " + (proceso ? "esta" : "NO esta") + ")";
            return "vnc instalacion: LISTO (servicio tvnserver corriendo, puerto 5900 escuchando, "
                + (reglaFirewall ? "OJO: hay una regla de firewall de TightVNC" : "sin reglas de firewall")
                + (bajo ? ", instalador bajado de tightvnc.com" : ", instalador que ya estaba en TEMP") + ")";
        }

        static bool HayProcesoTvnserver()
        {
            try { return Process.GetProcessesByName("tvnserver").Length > 0; }
            catch { return false; }
        }

        static bool HayReglaDeFirewallDeTightVnc()
        {
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("netsh.exe", "advfirewall firewall show rule name=all");
                si.UseShellExecute = false;
                si.RedirectStandardOutput = true;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si))
                {
                    string todo = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(20000);
                    string t = todo.ToLower();
                    return t.IndexOf("tightvnc") >= 0 || t.IndexOf("tvnserver") >= 0;
                }
            }
            catch { return false; }
        }

        // El MSI en %TEMP%, bajandolo si hace falta. Devuelve "" si esta listo, o el motivo.
        static string AsegurarElMsi(out bool bajo)
        {
            bajo = false;
            string msi = "";
            try { msi = Path.Combine(Path.GetTempPath(), VncMsi); }
            catch { return "no se donde poner el instalador"; }
            try
            {
                if (File.Exists(msi))
                {
                    long peso = new FileInfo(msi).Length;
                    if (peso == VncMsiBytes) return "";
                    try { File.Delete(msi); } catch { }
                }
            }
            catch { }
            try
            {
                try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
                using (WebClient w = new WebClient())
                {
                    w.Headers.Add("User-Agent", "Visor");
                    w.DownloadFile(VncMsiUrl, msi);
                }
                bajo = true;
            }
            catch (Exception e)
            {
                return "no pude bajar el instalador de TightVNC (" + Corto(e.Message) + ")";
            }
            try
            {
                long peso = new FileInfo(msi).Length;
                if (peso != VncMsiBytes)
                {
                    try { File.Delete(msi); } catch { }
                    return "el instalador no pesa lo que tiene que pesar (" + peso + " en vez de " + VncMsiBytes + ")";
                }
            }
            catch (Exception e2) { return "no pude comprobar el instalador (" + Corto(e2.Message) + ")"; }
            return "";
        }

        // Instala el VNC local si hace falta. Devuelve la linea para la bitacora. Nunca lanza.
        internal static string InstalarElVnc(bool soloSiFalta)
        {
            bool escuchaba = false;
            try { escuchaba = PuertoVncEscucha(); } catch { }
            if (escuchaba && soloSiFalta)
                return TextoDeLaInstalacionDelVnc(true, true, false, 0, 0, true, true, false, "");

            bool elevado = false;
            try { elevado = ProcesoElevado(); } catch { }
            if (!elevado) return TextoDeLaInstalacionDelVnc(false, false, false, 0, 0, false, false, false, "");

            // No reintentar en cada arranque si la ultima vez fallo: una vez cada 6 horas.
            string intento = RutaIntentoVnc();
            try
            {
                if (File.Exists(intento))
                {
                    DateTime ultimo = File.GetLastWriteTime(intento);
                    string que = File.ReadAllText(intento).Trim();
                    if (que.StartsWith("NO PUDE") && (DateTime.Now - ultimo).TotalHours < 6)
                        return "vnc instalacion: no reintento (" + que + " hace " + (int)(DateTime.Now - ultimo).TotalMinutes + " min; lo vuelvo a intentar en 6 horas)";
                }
            }
            catch { }

            string pw = "";
            try { pw = AsegurarPasswordVnc(); } catch { }
            if (pw.Length == 0) { AnotarIntentoVnc("NO PUDE: sin contrasena del Visor"); return "vnc instalacion: NO PUDE (no hay contrasena del Visor guardada)"; }

            bool bajo = false;
            string problema = AsegurarElMsi(out bajo);
            if (problema.Length > 0) { AnotarIntentoVnc("NO PUDE: " + problema); return TextoDeLaInstalacionDelVnc(true, false, bajo, 0, 0, false, false, false, problema); }

            string msi = "";
            try { msi = Path.Combine(Path.GetTempPath(), VncMsi); } catch { }
            string log = "";
            try { log = Path.Combine(Path.GetTempPath(), "instalar-vnc-msiexec.log"); } catch { }

            int codigo = -1;
            try
            {
                string args = "/i \"" + msi + "\" /qn /norestart"
                    + " ADDLOCAL=Server SERVER_REGISTER_AS_SERVICE=1"
                    + " SERVER_ADD_FIREWALL_EXCEPTION=0 VIEWER_ADD_FIREWALL_EXCEPTION=0"
                    + " SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1"
                    + " SET_PASSWORD=1 VALUE_OF_PASSWORD=" + pw
                    + " SET_ALLOWLOOPBACK=1 VALUE_OF_ALLOWLOOPBACK=1 SET_RUNCONTROLINTERFACE=0"
                    + " /l*v \"" + log + "\"";
                ProcessStartInfo si = new ProcessStartInfo("msiexec.exe", args);
                si.UseShellExecute = false;
                si.CreateNoWindow = true;
                using (Process p = Process.Start(si))
                {
                    p.WaitForExit(240000);
                    codigo = p.HasExited ? p.ExitCode : -2;
                }
            }
            catch (Exception e)
            {
                string m = "no pude lanzar msiexec (" + Corto(e.Message) + ")";
                AnotarIntentoVnc("NO PUDE: " + m);
                return TextoDeLaInstalacionDelVnc(true, false, bajo, 0, -1, false, false, false, m);
            }

            // El servicio tarda un momento en abrir el puerto.
            bool escucha = false;
            for (int i = 0; i < 20; i++)
            {
                try { escucha = PuertoVncEscucha(); } catch { }
                if (escucha) break;
                System.Threading.Thread.Sleep(1000);
            }
            bool proceso = HayProcesoTvnserver();
            bool regla = HayReglaDeFirewallDeTightVnc();
            string linea = TextoDeLaInstalacionDelVnc(true, false, bajo, 0, codigo, escucha, proceso, regla, "");
            AnotarIntentoVnc(linea.StartsWith("vnc instalacion: LISTO") ? "LISTO" : linea);
            return linea;
        }

        static void AnotarIntentoVnc(string que)
        {
            try { File.WriteAllText(RutaIntentoVnc(), que + Environment.NewLine); } catch { }
        }
    }
}
