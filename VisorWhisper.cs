// Motor de reconocimiento LOCAL (whisper.cpp) para no depender del motor de Windows.
//
// Por que: el unico motor instalado en su maquina es el es-ES de Espana (culturas=[es-ES]),
// y con su acento mexicano y la tele de fondo el motor no devolvia ni una frase. Whisper
// corre en su CPU, no manda audio a ningun lado y entiende mejor el acento.
//
// Esta version solo baja los archivos y MIDE: cuanto tarda por frase y que texto devuelve con
// su voz. No se usa todavia para dar ordenes: primero el numero, despues la decision.
//
// Tamano: binario de Windows 8.7 MB + modelo base cuantizado 59.7 MB (unos 68 MB en total).
// Todo queda en %LOCALAPPDATA%\Visor\modelos\. El audio no sale de la maquina.

using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Threading;

namespace Visor
{
    static partial class Programa
    {
        // OJO: /releases/latest NO sirve. El release "latest" de whisper.cpp (v1.9.6) no trae
        // archivos: los binarios van en los releases de compilacion, marcados como pre-release.
        // Por eso la direccion se resuelve en vivo y esta de aqui es solo el respaldo fijo.
        internal const string WhisperBinFijo = "https://github.com/ggml-org/whisper.cpp/releases/download/b5907/whisper-bin-x64.zip";
        internal const string WhisperBinUrl = WhisperBinFijo;
        internal const string WhisperModeloUrl = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin";
        internal const string WhisperModeloNombre = "ggml-base-q5_1.bin";

        internal static string CarpetaModelos()
        {
            string c = Path.Combine(Carpeta, "modelos");
            try { Directory.CreateDirectory(c); } catch { }
            return c;
        }

        // El ejecutable que trae el zip: las versiones nuevas lo llaman whisper-cli.exe y las
        // viejas main.exe. Se buscan los dos, en la carpeta y en sus subcarpetas.
        internal static string ExeWhisper()
        {
            try
            {
                string c = CarpetaModelos();
                string[] nombres = new string[] { "whisper-cli.exe", "main.exe" };
                for (int i = 0; i < nombres.Length; i++)
                {
                    string directo = Path.Combine(c, nombres[i]);
                    if (File.Exists(directo)) return directo;
                    string[] encontrados = Directory.GetFiles(c, nombres[i], SearchOption.AllDirectories);
                    if (encontrados.Length > 0) return encontrados[0];
                }
            }
            catch { }
            return "";
        }

        internal static string ModeloWhisper()
        {
            try
            {
                string f = Path.Combine(CarpetaModelos(), WhisperModeloNombre);
                return File.Exists(f) ? f : "";
            }
            catch { return ""; }
        }

        internal static bool WhisperListo()
        {
            return ExeWhisper().Length > 0 && ModeloWhisper().Length > 0;
        }

        // Para la prueba: baja de verdad, con una direccion que no existe, y deja el motivo.
        internal static bool BajarParaPrueba(string url, string destino, string etiqueta)
        {
            return Bajar(url, destino, etiqueta);
        }

        // Por que fallo la descarga, en claro: sin esto no se sabe si ni siquiera lo intento.
        internal static string MotivoDeDescarga(Exception e)
        {
            try
            {
                System.Net.WebException w = e as System.Net.WebException;
                if (w != null)
                {
                    System.Net.HttpWebResponse r = w.Response as System.Net.HttpWebResponse;
                    if (r != null) return "HTTP " + (int)r.StatusCode + " " + r.StatusDescription;
                    if (w.Status == System.Net.WebExceptionStatus.NameResolutionFailure) return "no resolvio el nombre (sin internet o DNS)";
                    if (w.Status == System.Net.WebExceptionStatus.TrustFailure) return "fallo el certificado (TLS)";
                    if (w.Status == System.Net.WebExceptionStatus.ConnectFailure) return "no pudo conectar (proxy, firewall o sin red)";
                    if (w.Status == System.Net.WebExceptionStatus.Timeout) return "se acabo el tiempo de espera";
                    return "red: " + w.Status + " (" + Corto(w.Message) + ")";
                }
                if (e is UnauthorizedAccessException) return "sin permisos en la carpeta de modelos";
                if (e is IOException) return "disco: " + Corto(e.Message);
                return Corto(e.Message);
            }
            catch { return "error desconocido"; }
        }

        // La direccion del binario que de verdad existe: la del release mas nuevo que traiga
        // whisper-bin-x64.zip. Si no se puede preguntar, la fija.
        internal static string UrlDelBinario()
        {
            try
            {
                string lista = GetTexto("https://api.github.com/repos/ggml-org/whisper.cpp/releases?per_page=20", 60000);
                object[] todos = new JavaScriptSerializer().DeserializeObject(lista) as object[];
                if (todos != null)
                {
                    foreach (object o in todos)
                    {
                        Dictionary<string, object> rel = o as Dictionary<string, object>;
                        if (rel == null) continue;
                        object listaAssets;
                        if (!rel.TryGetValue("assets", out listaAssets)) continue;
                        object[] assets = listaAssets as object[];
                        if (assets == null) continue;
                        foreach (object a2 in assets)
                        {
                            Dictionary<string, object> asset = a2 as Dictionary<string, object>;
                            if (asset == null) continue;
                            if (Str(asset, "name") != "whisper-bin-x64.zip") continue;
                            string url = Str(asset, "browser_download_url");
                            if (url.Length > 0) return url;
                        }
                    }
                }
            }
            catch { }
            return WhisperBinFijo;
        }

        // Pregunta si una direccion contesta, sin bajar nada. Deja el codigo para el registro.
        internal static bool ExisteUrl(string url, out int codigo, out string motivo)
        {
            codigo = 0;
            motivo = "";
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "HEAD";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 20000;
                req.AllowAutoRedirect = true;
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                {
                    codigo = (int)r.StatusCode;
                    return codigo >= 200 && codigo < 300;
                }
            }
            catch (WebException w)
            {
                HttpWebResponse r = w.Response as HttpWebResponse;
                if (r != null) { codigo = (int)r.StatusCode; motivo = "HTTP " + codigo + " " + r.StatusDescription; }
                else motivo = MotivoDeDescarga(w);
                return false;
            }
            catch (Exception e) { motivo = MotivoDeDescarga(e); return false; }
        }

        // Baja un archivo con reintentos y lo deja en la carpeta de modelos. No pisa lo que ya
        // esta completo: la descarga se hace una sola vez.
        internal static bool SinDescargas = false;      // en modo prueba no se baja nada

        // Hay una vista en vivo abierta? Entonces la descarga no le quita el ancho de banda.
        internal static bool VivoAbierto()
        {
            try { return !string.IsNullOrEmpty(vivoSalaPlan); } catch { return false; }
        }
        internal static string UltimoMotivoDescarga = "";

        static bool Bajar(string url, string destino, string etiqueta)
        {
            try
            {
                if (File.Exists(destino) && new FileInfo(destino).Length > 1024) return true;
                string temporal = destino + ".parcial";
                for (int intento = 1; intento <= 3; intento++)
                {
                    try
                    {
                        AnotarConsola("whisper: bajando " + etiqueta + " (intento " + intento + ")");
                        AnotarRemoto("whisper: bajando " + etiqueta);
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                        req.UserAgent = "Visor/" + Version;
                        req.Timeout = 60000;
                        req.ReadWriteTimeout = 60000;
                        req.AllowAutoRedirect = true;
                        using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                        using (Stream entrada = r.GetResponseStream())
                        using (FileStream salida = new FileStream(temporal, FileMode.Create, FileAccess.Write))
                        {
                            byte[] buf = new byte[81920];
                            int leidos;
                            long total = 0;
                            long esperado = r.ContentLength;
                            long ultimoAviso = -1;
                            DateTime relojBanda = DateTime.Now;
                            while ((leidos = entrada.Read(buf, 0, buf.Length)) > 0)
                            {
                                // La vista en vivo usa la misma red: mientras hay una sesion
                                // abierta, la descarga espera. Y en general va a 2 MB/s como
                                // mucho, para no dejar sin ancho a los cuadros.
                                while (VivoAbierto())
                                {
                                    Thread.Sleep(1000);
                                    relojBanda = DateTime.Now;
                                }
                                salida.Write(buf, 0, leidos);
                                total += leidos;
                                double msUsados = (DateTime.Now - relojBanda).TotalMilliseconds;
                                double msQueTocaban = leidos / 2048.0;   // 2 MB/s
                                if (msQueTocaban > msUsados) Thread.Sleep((int)(msQueTocaban - msUsados));
                                relojBanda = DateTime.Now;
                                // Que se vea que avanza: cada 5 MB, en el registro y en la ventana.
                                long bloque = total / (5L * 1024 * 1024);
                                if (bloque != ultimoAviso)
                                {
                                    ultimoAviso = bloque;
                                    string avance = "bajando " + etiqueta + " " + (total / (1024 * 1024)) + " de "
                                        + (esperado > 0 ? (esperado / (1024 * 1024)).ToString() : "?") + " MB";
                                    AnotarConsola("whisper: " + avance);
                                    AnotarRemoto("whisper: " + avance);
                                    try { Estado(avance); } catch { }
                                }
                            }
                            salida.Flush();
                            if (total < 1024) throw new Exception("bajaron solo " + total + " bytes");
                        }
                        if (File.Exists(destino)) File.Delete(destino);
                        File.Move(temporal, destino);
                        AnotarConsola("whisper: listo " + etiqueta + " (" + new FileInfo(destino).Length + " bytes)");
                        return true;
                    }
                    catch (Exception e)
                    {
                        UltimoMotivoDescarga = MotivoDeDescarga(e);
                        AnotarConsola("whisper: fallo la descarga de " + etiqueta + ": " + UltimoMotivoDescarga);
                        try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
                        Thread.Sleep(2000 * intento);
                    }
                }
            }
            catch (Exception e) { AnotarConsola("whisper: no pude bajar " + etiqueta + ": " + Corto(e.Message)); }
            return false;
        }

        // Se llama al arrancar, en segundo plano: si falta el modelo, lo baja solo. Es el caso
        // normal, no la excepcion. Deja en el registro el intento y el motivo si falla.
        internal static void DescargarModeloSiFalta()
        {
            try
            {
                if (WhisperListo()) return;
                if (SinDescargas)
                {
                    AnotarConsola("whisper: modo prueba; no bajo el modelo");
                    AnotarRemoto("whisper: modo prueba; no bajo el modelo");
                    return;
                }
                string c = CarpetaModelos();
                AnotarConsola("whisper: falta el modelo; lo bajo solo en " + c);
                AnotarRemoto("whisper: falta el modelo; lo bajo solo en " + c);
                for (int vuelta = 1; vuelta <= 3; vuelta++)
                {
                    bool ok = AsegurarWhisper();
                    if (ok)
                    {
                        AnotarConsola("whisper: descarga completa; paso a usarlo");
                        AnotarRemoto("whisper: descarga completa; paso a usarlo");
                        try { ActivarWhisper(); } catch (Exception e) { Anotar("whisper: no pude activarlo: " + e.Message); }
                        return;
                    }
                    AnotarConsola("whisper: intento " + vuelta + " de 3 fallo; espero " + (30 * vuelta) + " s");
                    AnotarRemoto("whisper: intento " + vuelta + " de 3 fallo; espero " + (30 * vuelta) + " s");
                    Thread.Sleep(30000 * vuelta);
                }
                AnotarConsola("whisper: no se pudo bajar el modelo; sigo con sapi");
                AnotarRemoto("whisper: no se pudo bajar el modelo; sigo con sapi");
            }
            catch (Exception e)
            {
                try { AnotarRemoto("whisper: no pude intentar la descarga: " + MotivoDeDescarga(e)); } catch { }
            }
        }

        // Deja el binario y el modelo en su sitio. Devuelve true si quedaron los dos.
        internal static bool AsegurarWhisper()
        {
            try
            {
                string c = CarpetaModelos();
                if (ExeWhisper().Length == 0)
                {
                    string zip = Path.Combine(c, "whisper-bin-x64.zip");
                    string urlBin = UrlDelBinario();
                    int codigo;
                    string motivoHead;
                    if (!ExisteUrl(urlBin, out codigo, out motivoHead))
                    {
                        string linea = "whisper: la direccion del binario no contesta (" + (motivoHead.Length > 0 ? motivoHead : "sin codigo") + "): " + urlBin;
                        AnotarConsola(linea);
                        AnotarRemoto(linea);
                        // Si la resuelta falla, se prueba la fija antes de rendirse.
                        if (urlBin != WhisperBinFijo)
                        {
                            urlBin = WhisperBinFijo;
                            if (!ExisteUrl(urlBin, out codigo, out motivoHead))
                            {
                                linea = "whisper: tampoco la fija (" + motivoHead + "): " + urlBin;
                                AnotarConsola(linea);
                                AnotarRemoto(linea);
                                return false;
                            }
                        }
                        else return false;
                    }
                    AnotarConsola("whisper: binario desde " + urlBin);
                    if (!Bajar(urlBin, zip, "el binario (8.7 MB)")) return false;
                    string ps = "-NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -LiteralPath '" + zip + "' -DestinationPath '" + c + "' -Force\"";
                    try
                    {
                        ProcessStartInfo pi = new ProcessStartInfo("powershell.exe", ps);
                        pi.UseShellExecute = false;
                        pi.CreateNoWindow = true;
                        pi.RedirectStandardOutput = true;
                        pi.RedirectStandardError = true;
                        using (Process p = Process.Start(pi))
                        {
                            p.StandardOutput.ReadToEnd();
                            p.StandardError.ReadToEnd();
                            p.WaitForExit(120000);
                        }
                    }
                    catch (Exception e) { AnotarConsola("whisper: no pude descomprimir el binario: " + Corto(e.Message)); }
                    if (ExeWhisper().Length > 0) { try { File.Delete(zip); } catch { } }
                }
                if (ModeloWhisper().Length == 0)
                {
                    int codM;
                    string motM;
                    if (!ExisteUrl(WhisperModeloUrl, out codM, out motM))
                    {
                        string linea = "whisper: la direccion del modelo no contesta (" + (motM.Length > 0 ? motM : "sin codigo") + "): " + WhisperModeloUrl;
                        AnotarConsola(linea);
                        AnotarRemoto(linea);
                        return false;
                    }
                    if (!Bajar(WhisperModeloUrl, Path.Combine(c, WhisperModeloNombre), "el modelo (59.7 MB)")) return false;
                }
                return WhisperListo();
            }
            catch (Exception e)
            {
                AnotarConsola("whisper: no pude dejarlo listo: " + Corto(e.Message));
                return false;
            }
        }

        // Transcribe un wav con el binario local y devuelve el texto y los milisegundos.
        internal static string Transcribir(string wav, out int ms, out string error)
        {
            ms = 0;
            error = "";
            string exe = ExeWhisper();
            string modelo = ModeloWhisper();
            if (exe.Length == 0 || modelo.Length == 0) { error = "falta el binario o el modelo"; return ""; }
            try
            {
                Stopwatch reloj = Stopwatch.StartNew();
                ProcessStartInfo pi = new ProcessStartInfo(exe,
                    "-m \"" + modelo + "\" -f \"" + wav + "\" -l es -nt -otxt -of \"" + Path.Combine(Carpeta, "whisper-salida") + "\"");
                pi.UseShellExecute = false;
                pi.CreateNoWindow = true;
                pi.RedirectStandardOutput = true;
                pi.RedirectStandardError = true;
                string salida = "";
                using (Process p = Process.Start(pi))
                {
                    salida = p.StandardOutput.ReadToEnd();
                    p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(120000)) { try { p.Kill(); } catch { } error = "whisper se colgo"; return ""; }
                }
                reloj.Stop();
                ms = (int)reloj.ElapsedMilliseconds;
                string txt = Path.Combine(Carpeta, "whisper-salida.txt");
                string texto = File.Exists(txt) ? File.ReadAllText(txt).Trim() : "";
                if (texto.Length == 0) texto = LimpiarDictado(salida);
                return texto;
            }
            catch (Exception e)
            {
                error = Corto(e.Message);
                return "";
            }
        }

        // Graba unos segundos del microfono a un wav de 16 kHz mono 16 bits.
        internal static bool GrabarWav(string ruta, int ms, out double pico, out string error)
        {
            pico = 0;
            error = "";
            IntPtr hwi = IntPtr.Zero;
            System.Collections.Generic.List<IntPtr> cabeceras = new System.Collections.Generic.List<IntPtr>();
            System.Collections.Generic.List<IntPtr> memorias = new System.Collections.Generic.List<IntPtr>();
            MemoryStream pcm = new MemoryStream();
            object candado = new object();
            double picoLocal = 0;   // no se puede tocar un parametro out dentro del delegado
            try
            {
                WAVEFORMATEX wf = new WAVEFORMATEX();
                wf.wFormatTag = 1;
                wf.nChannels = 1;
                wf.nSamplesPerSec = 16000;
                wf.wBitsPerSample = 16;
                wf.nBlockAlign = (short)(wf.nChannels * wf.wBitsPerSample / 8);
                wf.nAvgBytesPerSec = wf.nSamplesPerSec * wf.nBlockAlign;
                wf.cbSize = 0;
                WaveInProc proc = delegate(IntPtr h, int msg, IntPtr inst, IntPtr p1, IntPtr p2)
                {
                    try
                    {
                        if (msg != 0x3C0) return;
                        WAVEHDR hdr = (WAVEHDR)Marshal.PtrToStructure(p1, typeof(WAVEHDR));
                        int n = hdr.dwBytesRecorded;
                        if (n > 1 && hdr.lpData != IntPtr.Zero)
                        {
                            byte[] buf = new byte[n];
                            Marshal.Copy(hdr.lpData, buf, 0, n);
                            double m = 0;
                            for (int i = 0; i + 1 < n; i += 2)
                            {
                                short sm = (short)(buf[i] | (buf[i + 1] << 8));
                                double a = Math.Abs((double)sm) / 32768.0;
                                if (a > m) m = a;
                            }
                            lock (candado) { pcm.Write(buf, 0, n); if (m > picoLocal) picoLocal = m; }
                        }
                        waveInAddBuffer(h, p1, Marshal.SizeOf(typeof(WAVEHDR)));
                    }
                    catch { }
                };
                int r = waveInOpen(out hwi, -1, ref wf, proc, IntPtr.Zero, 0x30000);   // -1 = el de omision
                if (r != 0) { error = "no pude abrir el microfono (winmm " + r + ")"; hwi = IntPtr.Zero; return false; }
                int tam = 3200;
                for (int i = 0; i < 6; i++)
                {
                    IntPtr mem = Marshal.AllocHGlobal(tam);
                    memorias.Add(mem);
                    WAVEHDR hdr = new WAVEHDR();
                    hdr.lpData = mem;
                    hdr.dwBufferLength = tam;
                    IntPtr ph = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WAVEHDR)));
                    Marshal.StructureToPtr(hdr, ph, false);
                    cabeceras.Add(ph);
                    waveInPrepareHeader(hwi, ph, Marshal.SizeOf(typeof(WAVEHDR)));
                    waveInAddBuffer(hwi, ph, Marshal.SizeOf(typeof(WAVEHDR)));
                }
                waveInStart(hwi);
                Thread.Sleep(ms);
                waveInStop(hwi);
                waveInReset(hwi);
                byte[] datos;
                lock (candado) { datos = pcm.ToArray(); pico = picoLocal; }
                EscribirWav(ruta, datos, 16000, 1, 16);
                return datos.Length > 0;
            }
            catch (Exception e)
            {
                error = Corto(e.Message);
                return false;
            }
            finally
            {
                if (hwi != IntPtr.Zero)
                {
                    for (int i = 0; i < cabeceras.Count; i++) { try { waveInUnprepareHeader(hwi, cabeceras[i], Marshal.SizeOf(typeof(WAVEHDR))); } catch { } }
                    try { waveInClose(hwi); } catch { }
                }
                for (int i = 0; i < cabeceras.Count; i++) { try { Marshal.FreeHGlobal(cabeceras[i]); } catch { } }
                for (int i = 0; i < memorias.Count; i++) { try { Marshal.FreeHGlobal(memorias[i]); } catch { } }
            }
        }

        static void EscribirWav(string ruta, byte[] pcm, int hz, int canales, int bits)
        {
            using (FileStream f = new FileStream(ruta, FileMode.Create, FileAccess.Write))
            using (BinaryWriter w = new BinaryWriter(f))
            {
                int bloque = canales * bits / 8;
                w.Write(new char[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + pcm.Length);
                w.Write(new char[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)canales);
                w.Write(hz);
                w.Write(hz * bloque);
                w.Write((short)bloque);
                w.Write((short)bits);
                w.Write(new char[] { 'd', 'a', 't', 'a' });
                w.Write(pcm.Length);
                w.Write(pcm);
            }
        }

        // La orden que se corre para medir: baja lo que falte, graba unos segundos y transcribe.
        // Deja el numero en el registro, que es lo que decide si esto sirve o no.
        internal static string PruebaWhisperTexto()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("WHISPER prueba " + DateTime.Now.ToString("s"));
            if (!WhisperListo())
            {
                sb.AppendLine("falta el binario o el modelo: bajando (unos 68 MB, una sola vez)");
                Escribir(sb.ToString());
                bool ok = AsegurarWhisper();
                sb.AppendLine("descarga: " + (ok ? "lista" : "NO se pudo completar"));
                if (!ok) { Escribir(sb.ToString()); return sb.ToString(); }
            }
            sb.AppendLine("binario: " + ExeWhisper());
            sb.AppendLine("modelo: " + ModeloWhisper() + " (" + new FileInfo(ModeloWhisper()).Length + " bytes)");
            int segundos = 5;
            string wav = Path.Combine(Carpeta, "whisper-prueba.wav");
            double pico;
            string errorG;
            bool grabo = GrabarWav(wav, segundos * 1000, out pico, out errorG);
            sb.AppendLine("grabacion: " + (grabo ? (segundos + " s, pico " + pico.ToString("0.00")) : ("fallo: " + errorG)));
            if (grabo)
            {
                int ms;
                string errorT;
                string texto = Transcribir(wav, out ms, out errorT);
                sb.AppendLine("transcripcion: " + ms + " ms para " + segundos + " s de audio");
                sb.AppendLine("texto: \"" + texto + "\"" + (errorT.Length > 0 ? (" (error: " + errorT + ")") : ""));
            }
            string todo = sb.ToString();
            Escribir(todo);
            string[] lineas = todo.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lineas.Length; i++) { try { AnotarRemoto(lineas[i].Trim()); } catch { } }
            return todo;
        }

        internal static int PruebaWhisper()
        {
            string todo = PruebaWhisperTexto();
            return todo.Contains("grabacion: fallo") || todo.Contains("descarga: NO") ? 1 : 0;
        }

        // El resumen que se manda como paso, aparte para poder probarlo sin microfono ni red.
        internal static string ResumenDePruebaVoz(string todo)
        {
            string ms = "", texto = "";
            if (todo != null)
            {
                foreach (string renglon in todo.Split('\n'))
                {
                    string r = renglon.Trim();
                    if (r.StartsWith("transcripcion:")) ms = r;
                    if (r.StartsWith("texto:")) texto = r;
                }
            }
            return "prueba de voz local: " + (ms.Length > 0 ? ms : "no se pudo transcribir") + (texto.Length > 0 ? " · " + texto : "");
        }

        internal static bool AccionDeVoz(string accion)
        {
            return accion == "prueba_voz" || accion == "prueba_whisper";
        }

        // Orden del portal: medir el motor local sin que el tenga que abrir una terminal. Deja
        // en el registro las mismas lineas y cierra con un paso que el portal puede pintar.
        internal static void PruebaVozPorPortal(Dictionary<string, object> orden)
        {
            string id = Str(orden, "id");
            try
            {
                AnotarConsola("VOZ prueba local pedida desde el portal");
                AnotarRemoto("VOZ prueba local pedida desde el portal (habla 5 segundos)");
                try { AvisoPoner("grabando 5 s para la prueba"); } catch { }
                string todo = PruebaWhisperTexto();
                try { AvisoPoner(EstadoDeEscucha()); } catch { }
                string resumen = ResumenDePruebaVoz(todo);
                bool salio = todo != null && todo.Contains("transcripcion:");
                try { Paso(id, 1, 1, resumen, salio ? "ok" : "error", true, null); } catch { }
            }
            catch (Exception e)
            {
                try { AnotarRemoto("VOZ prueba local: fallo: " + Corto(e.Message)); } catch { }
                try { Paso(id, 1, 1, "prueba de voz local: fallo (" + Corto(e.Message) + ")", "error", true, null); } catch { }
            }
        }
    }
}

namespace Visor
{
    // Escucha local con whisper: toma el audio del microfono, corta las frases por nivel y las
    // transcribe en la maquina. SAPI queda solo como respaldo si el modelo no esta.
    static partial class Programa
    {
        internal static double PisoDeVoz = 0.05;        // por encima de esto se considera que habla
        internal static int MsMinimosDeVoz = 400;       // una frase dura al menos esto
        internal static int MsDeSilencioParaCortar = 700;

        internal static bool EsVoz(double pico)
        {
            return pico >= PisoDeVoz;
        }

        // Cortar por silencio: la frase ya duro lo minimo y lleva un rato callado. Aparte para
        // poder probarlo sin microfono.
        // Tope duro de una frase. Sin esto, un microfono que entrega ruido a nivel alto sin
        // callarse nunca (pico 1.00) no deja que llegue el silencio y el bucle junta minutos de
        // audio en un solo pedazo: whisper tarda 30 s y el push-to-talk no puede emparejar nada.
        internal static int MsMaximoDeFrase = 12000;

        // Al apretar el boton se tira lo que hubiera en el bote: si arrastraba minutos de la tele,
        // lo que se mandaba como orden no era lo que el acaba de decir.
        internal static volatile bool VaciarBoteDeAudio = false;

        internal static void VaciarColaDeAudio()
        {
            try { lock (candadoAudio) colaAudio.Clear(); } catch { }
        }

        internal static bool CortarPorNivel(double durMs, double silencioMs)
        {
            return durMs >= MsMinimosDeVoz && (silencioMs >= MsDeSilencioParaCortar || durMs >= MsMaximoDeFrase);
        }

        // ---------- captura continua ----------
        static readonly object candadoAudio = new object();
        static System.Collections.Generic.Queue<byte[]> colaAudio = new System.Collections.Generic.Queue<byte[]>();
        static IntPtr hMicro = IntPtr.Zero;
        static WaveInProc procMicro = null;
        static System.Collections.Generic.List<IntPtr> cabMicro = new System.Collections.Generic.List<IntPtr>();
        static System.Collections.Generic.List<IntPtr> memMicro = new System.Collections.Generic.List<IntPtr>();

        internal static bool AbrirMicroContinuo(out string error)
        {
            error = "";
            try
            {
                if (hMicro != IntPtr.Zero) return true;
                WAVEFORMATEX wf = new WAVEFORMATEX();
                wf.wFormatTag = 1;
                wf.nChannels = 1;
                wf.nSamplesPerSec = 16000;
                wf.wBitsPerSample = 16;
                wf.nBlockAlign = (short)(wf.nChannels * wf.wBitsPerSample / 8);
                wf.nAvgBytesPerSec = wf.nSamplesPerSec * wf.nBlockAlign;
                procMicro = delegate(IntPtr h, int msg, IntPtr inst, IntPtr p1, IntPtr p2)
                {
                    try
                    {
                        if (msg != 0x3C0) return;
                        WAVEHDR hdr = (WAVEHDR)Marshal.PtrToStructure(p1, typeof(WAVEHDR));
                        int n = hdr.dwBytesRecorded;
                        if (n > 1 && hdr.lpData != IntPtr.Zero)
                        {
                            byte[] buf = new byte[n];
                            Marshal.Copy(hdr.lpData, buf, 0, n);
                            lock (candadoAudio)
                            {
                                colaAudio.Enqueue(buf);
                                while (colaAudio.Count > 100) colaAudio.Dequeue();
                            }
                        }
                        waveInAddBuffer(h, p1, Marshal.SizeOf(typeof(WAVEHDR)));
                    }
                    catch { }
                };
                int r = waveInOpen(out hMicro, -1, ref wf, procMicro, IntPtr.Zero, 0x30000);
                if (r != 0) { hMicro = IntPtr.Zero; error = "no pude abrir el microfono (winmm " + r + ")"; return false; }
                int tam = 3200;
                for (int i = 0; i < 8; i++)
                {
                    IntPtr mem = Marshal.AllocHGlobal(tam);
                    memMicro.Add(mem);
                    WAVEHDR hdr = new WAVEHDR();
                    hdr.lpData = mem;
                    hdr.dwBufferLength = tam;
                    IntPtr ph = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WAVEHDR)));
                    Marshal.StructureToPtr(hdr, ph, false);
                    cabMicro.Add(ph);
                    waveInPrepareHeader(hMicro, ph, Marshal.SizeOf(typeof(WAVEHDR)));
                    waveInAddBuffer(hMicro, ph, Marshal.SizeOf(typeof(WAVEHDR)));
                }
                waveInStart(hMicro);
                return true;
            }
            catch (Exception e)
            {
                error = Corto(e.Message);
                return false;
            }
        }

        internal static void CerrarMicroContinuo()
        {
            try
            {
                if (hMicro == IntPtr.Zero) return;
                try { waveInStop(hMicro); } catch { }
                try { waveInReset(hMicro); } catch { }
                for (int i = 0; i < cabMicro.Count; i++) { try { waveInUnprepareHeader(hMicro, cabMicro[i], Marshal.SizeOf(typeof(WAVEHDR))); } catch { } }
                try { waveInClose(hMicro); } catch { }
                hMicro = IntPtr.Zero;
                for (int i = 0; i < cabMicro.Count; i++) { try { Marshal.FreeHGlobal(cabMicro[i]); } catch { } }
                for (int i = 0; i < memMicro.Count; i++) { try { Marshal.FreeHGlobal(memMicro[i]); } catch { } }
                cabMicro.Clear();
                memMicro.Clear();
            }
            catch { }
        }

        internal static int ColaDeAudio()
        {
            try { lock (candadoAudio) return colaAudio.Count; } catch { return -1; }
        }

        // Cerrar y volver a abrir el microfono. Un dispositivo que se cayo (o que otro proceso
        // tomo) no se recupera solo, y sin esto el bucle se queda sordo para siempre.
        internal static bool ReabrirMicro(out string error)
        {
            error = "";
            try
            {
                if (hMicro != IntPtr.Zero)
                {
                    try { waveInStop(hMicro); } catch { }
                    try { waveInReset(hMicro); } catch { }
                    try { waveInClose(hMicro); } catch { }
                    hMicro = IntPtr.Zero;
                }
                try { lock (candadoAudio) colaAudio.Clear(); } catch { }
                motorActual = "";
                return AbrirMicroContinuo(out error);
            }
            catch (Exception e) { error = Corto(e.Message); return false; }
        }

        static byte[] SacarAudio(int esperaMs)
        {
            DateTime fin = DateTime.Now.AddMilliseconds(esperaMs);
            while (DateTime.Now < fin)
            {
                lock (candadoAudio) { if (colaAudio.Count > 0) return colaAudio.Dequeue(); }
                Thread.Sleep(20);
            }
            return null;
        }

        internal static double PicoDe(byte[] pcm)
        {
            double m = 0;
            if (pcm == null) return 0;
            for (int i = 0; i + 1 < pcm.Length; i += 2)
            {
                short sm = (short)(pcm[i] | (pcm[i + 1] << 8));
                double a = Math.Abs((double)sm) / 32768.0;
                if (a > m) m = a;
            }
            return m;
        }

        // Si el microfono no se pudo abrir para whisper, se prueba otra vez cada 2 minutos
        // durante media hora: el dispositivo puede aparecer despues (auricular conectado
        // luego, sesion remota que monta el audio tarde). Antes se quedaba en SAPI para
        // siempre con un solo aviso.
        static int reintentoWhisperActivo = 0;

        internal static void ReintentarWhisperMasTarde()
        {
            if (System.Threading.Interlocked.CompareExchange(ref reintentoWhisperActivo, 1, 0) != 0) return;
            Thread h = new Thread(delegate()
            {
                try
                {
                    for (int i = 1; i <= 15; i++)
                    {
                        Thread.Sleep(120000);
                        try
                        {
                            if (motorActual == "whisper" && hMicro != IntPtr.Zero) return;
                            if (!WhisperListo()) return;
                            string err;
                            if (AbrirMicroContinuo(out err))
                            {
                                motorActual = "whisper";
                                VozActiva = true;
                                VozMotivo = "";
                                AnotarConsola("whisper: el microfono abrio en el reintento " + i);
                                try { AnotarRemoto("whisper: el microfono abrio en el reintento " + i + "; la voz pasa a whisper"); } catch { }
                                try { Thread nivel = new Thread(VigilarNivel); nivel.IsBackground = true; nivel.Start(); } catch { }
                                Thread hilo = new Thread(BucleEscuchaLocal);
                                hilo.IsBackground = true;
                                hilo.Start();
                                return;
                            }
                        }
                        catch (Exception e) { AnotarConsola("whisper: reintento " + i + " fallo: " + Corto(e.Message)); }
                    }
                }
                finally { reintentoWhisperActivo = 0; }
            });
            h.IsBackground = true;
            h.Start();
        }

        // Enciende whisper sin reiniciar el programa: lo usa la descarga cuando termina.
        internal static bool ActivarWhisper()
        {
            try
            {
                if (!WhisperListo()) return false;
                if (motorActual == "whisper" && hMicro != IntPtr.Zero) return true;
                string errorMicro;
                if (!AbrirMicroContinuo(out errorMicro))
                {
                    AnotarConsola("whisper: no pude abrir el microfono (" + errorMicro + "); sigo con sapi y lo reintento despues");
                    AnotarRemoto("whisper: no pude abrir el microfono (" + errorMicro + "); sigo con sapi y lo reintento despues");
                    ReintentarWhisperMasTarde();
                    return false;
                }
                motorActual = "whisper";
                VozActiva = true;
                VozMotivo = "";
                try
                {
                    Thread nivel = new Thread(VigilarNivel);
                    nivel.IsBackground = true;
                    nivel.Start();
                }
                catch { }
                Thread hilo = new Thread(BucleEscuchaLocal);
                hilo.IsBackground = true;
                hilo.Start();
                string linea = "MOTOR: whisper local modelo=" + ModeloWhisper() + " binario=" + ExeWhisper()
                    + " palabra=" + PalabraClave + " escucha=" + (EscuchaSiempre ? "prendida" : "apagada") + " ver=" + Version;
                AnotarConsola(linea);
                AnotarRemoto(linea);
                EscribirVoz(linea);
                // El diagnostico de la entrada se decia solo en el arranque de SAPI, y en su
                // maquina el motor que arranca es whisper: por eso no salia la linea.
                AnotarDiagnosticoDeEntrada();
                try { AvisoPoner(EstadoDeEscucha()); } catch { }
                return true;
            }
            catch (Exception e)
            {
                VozActiva = false;
                string linea = "VOZ deshabilitada: " + LineaDeCaida(e, "arranque de whisper");
                try { AnotarConsola(linea); } catch { }
                try { AnotarRemoto(linea); } catch { }
                try { EscribirVoz(linea); } catch { }
                return false;
            }
        }

        // El bucle que reemplaza a SAPI cuando whisper esta listo: corta frases por nivel (o por
        // el atajo) y las manda a transcribir.
        internal static void BucleEscuchaLocal()
        {
            // Todo el cuerpo va dentro de un try: si algo revienta (aqui o al preparar la frase),
            // una excepcion sin atrapar en este hilo mata el PROCESO entero. La voz se apaga y el
            // programa sigue vivo, que es lo que hace falta cuando la voz es lo que esta fallando.
            try
            {
            BucleEscuchaLocalDeVerdad();
            }
            catch (Exception e)
            {
                VozActiva = false;
                string linea = "VOZ deshabilitada: " + LineaDeCaida(e, "bucle de whisper");
                try { AnotarConsola(linea); } catch { }
                try { AnotarRemoto(linea); } catch { }
                try { EscribirVoz(linea); } catch { }
            }
        }

        static void BucleEscuchaLocalDeVerdad()
        {
            MemoryStream frase = new MemoryStream();
            bool hablando = false;
            bool eraAtajo = false;
            DateTime inicio = DateTime.MinValue, ultimaVoz = DateTime.MinValue;
            // Salud del microfono: si no llega audio, se dice. Antes el bucle se quedaba
            // callado y desde fuera era imposible saber si el microfono no entrega, si el
            // motor no reconoce o si el que falla es el corte de la frase.
            DateTime ultimoAudio = DateTime.Now, ultimoAvisoAudio = DateTime.MinValue;
            DateTime ultimoResumen = DateTime.Now;
            while (true)
            {
                try
                {
                    if (VaciarBoteDeAudio)
                    {
                        VaciarBoteDeAudio = false;
                        frase.SetLength(0);
                        hablando = false;
                        VaciarColaDeAudio();
                        ultimoAudio = DateTime.Now;
                        AnotarRemoto("whisper: bote de audio vaciado al apretar el boton (empieza de cero)");
                    }
                    // Un solo renglon cada 30 s con el resumen: cada linea cuesta cuota en el
                    // portal, y una por frase son decenas de miles al dia.
                    if ((DateTime.Now - ultimoResumen).TotalSeconds >= 30)
                    {
                        ultimoResumen = DateTime.Now;
                        AnotarRemoto(ResumenDeVoz());
                        AnotarRemoto(ResumenDeAudio());
                        AnotarRemoto(ResumenDeLaUltimaTirada());
                        ReiniciarLaVentanaDeVoz();
                    }
                    byte[] trozo = SacarAudio(250);
                    if (trozo == null || trozo.Length == 0)
                    {
                        double sinAudio = (DateTime.Now - ultimoAudio).TotalSeconds;
                        if (sinAudio >= 10 && (DateTime.Now - ultimoAvisoAudio).TotalSeconds >= 60)
                        {
                            ultimoAvisoAudio = DateTime.Now;
                            string aviso = "whisper: el microfono no entrega audio hace " + (int)sinAudio + " s (micro abierto="
                                + (hMicro != IntPtr.Zero ? "si" : "no") + ", cola=" + ColaDeAudio() + ")";
                            AnotarConsola(aviso);
                            AnotarRemoto(aviso);
                            // Si lleva mucho sin entregar, se vuelve a abrir: un dispositivo que
                            // se cayo no se recupera solo.
                            if (sinAudio >= 30)
                            {
                                string err;
                                bool reabierto = ReabrirMicro(out err);
                                string l2 = "whisper: reintento de microfono " + (reabierto ? "abierto" : "fallo (" + err + ")");
                                AnotarConsola(l2);
                                AnotarRemoto(l2);
                                ultimoAudio = DateTime.Now;
                            }
                        }
                        Thread.Sleep(20);
                        continue;
                    }
                    ultimoAudio = DateTime.Now;
                    double pico = PicoDe(trozo);
                    NivelVoz = pico;
                    ultimoNivel = DateTime.Now;
                    trozosVentana++;
                    bytesVentana += trozo.Length;
                    if (pico > picoVentana) picoVentana = pico;
                    ultimoTrozo = DateTime.Now;
                    bool atajo = Empujando(pttApretado, TeclasDelAtajoApretadas());
                    bool fuerte = EsVoz(pico) || atajo;
                    if (fuerte)
                    {
                        if (!hablando) { hablando = true; frase.SetLength(0); inicio = DateTime.Now; }
                        ultimaVoz = DateTime.Now;
                    }
                    if (hablando) frase.Write(trozo, 0, trozo.Length);
                    bool cortar = false;
                    if (hablando)
                    {
                        double dur = (DateTime.Now - inicio).TotalMilliseconds;
                        double silencio = (DateTime.Now - ultimaVoz).TotalMilliseconds;
                        // Con el atajo la frase dura lo que la tecla: al soltar, se corta ya.
                        if (eraAtajo && !atajo) cortar = dur >= 300;
                        else if (atajo) cortar = dur >= MsMaximoDeFrase;
                        else cortar = CortarPorNivel(dur, silencio);
                    }
                    eraAtajo = atajo;
                    if (cortar)
                    {
                        hablando = false;
                        byte[] datos = frase.ToArray();
                        frase.SetLength(0);
                        if (datos.Length <= 3200)
                        {
                            // Se corto una frase pero no llega ni a 200 ms de audio: no se manda y
                            // se cuenta, que antes desaparecia sin dejar rastro.
                            frasesTiradas++;
                            ultimaTirada = "muy corta para mandarla (" + datos.Length + " bytes, "
                                + (int)((DateTime.Now - inicio).TotalMilliseconds) + " ms)";
                            ultimaTiradaCuando = DateTime.Now;
                        }
                        if (datos.Length > 3200)
                        {
                            DateTime finFrase = DateTime.Now;
                            double duro = (finFrase - inicio).TotalMilliseconds;
                            double picoFrase = PicoDe(datos);
                            CuentaFrase(picoFrase, duro);
                            // El audio ambiente NO va a whisper: solo pasa si el boton esta
                            // apretado, o si la frase "suena a voz" (silabas) y ademas no es la
                            // tele de fondo. Antes se transcribia todo y la maquina se ahogaba.
                            bool conBoton = eraAtajo || pttApretado;
                            string porQue = "";
                            if (ValeTranscribirLaFrase(conBoton, picoFrase, duro, SilabasDe(datos), out porQue))
                            {
                                // La transcripcion NO se hace en el hilo del micro: whisper tarda
                                // de 1 a 13 s y mientras tanto el bucle se quedaba sordo. Va en su
                                // propio hilo, con prioridad baja, y una sola a la vez.
                                LanzarTranscripcion(datos, inicio, finFrase);
                            }
                            else
                            {
                                frasesTiradas++;
                                ultimaTirada = "pico " + picoFrase.ToString("0.00") + ", " + (int)duro + " ms, " + porQue;
                                ultimaTiradaCuando = DateTime.Now;
                                // La primera de cada ventana se dice al momento: es justo el dato que
                                // faltaba para saber por que una frase CON audio no se transcribio.
                                if (!tiradaAnotada)
                                {
                                    tiradaAnotada = true;
                                    string l = "VOZ frase tirada sin transcribir: " + ultimaTirada;
                                    AnotarConsola(l);
                                    AnotarRemoto(l);
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    try { Anotar("voz local: fallo el bucle: " + e.Message); } catch { }
                    try { AnotarRemoto("whisper: fallo el bucle de escucha: " + Corto(e.Message)); } catch { }
                    Thread.Sleep(200);
                }
            }
        }

        // Corta la frase cuando se suelta el atajo: se llama desde ToquePTT(false).
        internal static void CortarFraseDelAtajo()
        {
            // El bucle lo detecta solo al ver la tecla suelta; aqui no hay nada que forzar.
        }

        // Contadores de la ventana de 30 s, para el resumen.
        static long frasesCortadas = 0, frasesTiradas = 0, frasesTranscritas = 0;
        // Salud del audio de la ventana. Sin esto, "pico=-" se lee como "no hay nivel" cuando en
        // realidad solo dice que no se corto ninguna frase: el microfono puede estar entregando
        // audio bajito, o no estar entregando nada, y las dos cosas se veian igual.
        static long trozosVentana = 0, bytesVentana = 0;
        static double picoVentana = 0;
        static DateTime ultimoTrozo = DateTime.Now;
        static string ultimaTirada = "";
        static DateTime ultimaTiradaCuando = DateTime.MinValue;
        static bool tiradaAnotada = false;
        static DateTime transcripcionDesde = DateTime.MinValue;
        static double picoMin = 9, picoMax = 0, picoSuma = 0;

        internal static void CuentaFrase(double pico, double durMs)
        {
            frasesCortadas++;
            if (pico < picoMin) picoMin = pico;
            if (pico > picoMax) picoMax = pico;
            picoSuma += pico;
        }

        internal static void CuentaTranscrita()
        {
            frasesTranscritas++;
        }

        internal static string ResumenDeVoz()
        {
            double prom = frasesCortadas > 0 ? picoSuma / frasesCortadas : 0;
            return "VOZ resumen 30 s: frases=" + frasesCortadas + " transcritas=" + frasesTranscritas
                + " tiradas=" + frasesTiradas + " pico min/prom/max="
                + (frasesCortadas > 0 ? picoMin.ToString("0.00") + "/" + prom.ToString("0.00") + "/" + picoMax.ToString("0.00") : "-")
                + " escucha=" + (EscuchaLibre ? "libre" : (EscuchaSiempre ? "palabra" : "apagada"))
                + " transcripcionEnCurso=" + (transcripcionEnCurso != 0
                    ? ("si, hace " + (int)Math.Max(0, (DateTime.Now - transcripcionDesde).TotalSeconds) + " s") : "no");
        }

        // El audio de la ventana, aparte y corto: el portal corta cada linea a 200 caracteres y
        // en un solo renglon se perdia justo la cola (micro y cola de audio), que es lo que
        // decide entre "el micro se cerro" y "llega casi silencio".
        internal static string ResumenDeAudio()
        {
            return "VOZ audio 30 s: trozos=" + trozosVentana + " (" + (bytesVentana / 1024) + " KB)"
                + " pico=" + picoVentana.ToString("0.00")
                + " ultimo hace " + (int)Math.Max(0, (DateTime.Now - ultimoTrozo).TotalSeconds) + " s"
                + " micro=" + (hMicro != IntPtr.Zero ? "abierto" : "cerrado")
                + " cola=" + ColaDeAudio();
        }

        internal static string ResumenDeLaUltimaTirada()
        {
            return "VOZ ultima tirada: " + (ultimaTirada.Length > 0
                ? (ultimaTirada + " (hace " + (int)Math.Max(0, (DateTime.Now - ultimaTiradaCuando).TotalSeconds) + " s)")
                : "ninguna");
        }

        // Se reinicia la ventana una vez, despues de armar los tres renglones. La ultima tirada
        // NO se borra: dice cuanto hace de la ultima, y eso sirve entre ventanas.
        internal static void ReiniciarLaVentanaDeVoz()
        {
            frasesCortadas = 0; frasesTiradas = 0; frasesTranscritas = 0;
            picoMin = 9; picoMax = 0; picoSuma = 0;
            trozosVentana = 0; bytesVentana = 0; picoVentana = 0;
            tiradaAnotada = false;
        }

        // Cuantas subidas y bajadas de nivel tiene el audio: la voz tiene silabas (varios
        // golpes por segundo), la musica sostenida y el ruido de fondo no. Es barato y sirve
        // para no mandarle la tele a whisper.
        internal static int SilabasDe(byte[] pcm16)
        {
            try
            {
                int n = pcm16.Length / 2;
                if (n < 1600) return 0;
                int ventana = 800;                    // 50 ms a 16 kHz
                int trozos = n / ventana;
                if (trozos < 4) return 0;
                double[] rms = new double[trozos];
                double maximo = 0;
                for (int t = 0; t < trozos; t++)
                {
                    double suma = 0;
                    for (int i = 0; i < ventana; i++)
                    {
                        int pos = (t * ventana + i) * 2;
                        short m = (short)(pcm16[pos] | (pcm16[pos + 1] << 8));
                        suma += (double)m * m;
                    }
                    rms[t] = Math.Sqrt(suma / ventana);
                    if (rms[t] > maximo) maximo = rms[t];
                }
                if (maximo <= 1) return 0;
                double umbral = maximo * 0.35;
                int subidas = 0;
                bool arriba = false;
                for (int t = 0; t < trozos; t++)
                {
                    bool ahora = rms[t] >= umbral;
                    if (ahora && !arriba) subidas++;
                    arriba = ahora;
                }
                return subidas;
            }
            catch { return 0; }
        }

        // Si vale gastar whisper en esta frase. Con el boton apretado siempre vale; lo que no
        // viene del boton tiene que traer voz de verdad (pico >= 0.15) y no puede ser una frase
        // cada menos de 4 s. Antes se transcribia la tele: 87 veces en 13 minutos.
        internal static bool ValeTranscribir(double pico, bool conBoton, double segundosDesdeLaUltima, out string motivo)
        {
            motivo = "";
            if (conBoton) return true;
            if (pico < 0.15)
            {
                motivo = "pico " + pico.ToString("0.00") + " sin el boton: suena a ruido de fondo";
                return false;
            }
            if (segundosDesdeLaUltima < 8)
            {
                motivo = "ya se transcribio una frase hace " + ((int)segundosDesdeLaUltima) + " s y esta no viene del boton";
                return false;
            }
            return true;
        }

        // La regla completa para una frase ya cortada: con el boton siempre; sin el boton, tiene
        // que sonar a voz (silabas), durar entre medio segundo y cuatro, pasar el pico y no ser
        // una frase cada menos de 8 s. Es lo que evita transcribir la casa entera.
        // Un pico alto es voz aunque dure poco y tenga una sola silaba. Una orden corta como
        // "visor" o "abre" llega fuerte y con una silaba, y con el filtro de silabas se estaba
        // tirando (24 dic 12:39: pico 0.07, 787 ms, "sin silabas (1)"). Por encima de este pico
        // no se piden silabas ni medio segundo: solo que no sea una frase larguisima (esa es la
        // tele) y que no venga otra pegada.
        internal static double PicoFuerteDeFrase = 0.25;

        internal static bool ValeTranscribirLaFrase(bool conBoton, double pico, double durMs, int silabas, out string motivo)
        {
            motivo = "";
            if (conBoton) return true;
            bool fuerte = pico >= PicoFuerteDeFrase;
            double minimo = fuerte ? 250 : 500;
            if (durMs < minimo)
            {
                motivo = "muy corta (" + (int)durMs + " ms, el minimo es " + (int)minimo + (fuerte ? " con pico fuerte" : "") + ")";
                return false;
            }
            if (durMs > 4000) { motivo = "muy larga (" + (int)(durMs / 1000) + " s): suena a musica o tele"; return false; }
            if (!fuerte && silabas < 3)
            {
                motivo = "sin silabas (" + silabas + ") y pico " + pico.ToString("0.00") + " por debajo de "
                    + PicoFuerteDeFrase.ToString("0.00") + ": ruido o musica sostenida";
                return false;
            }
            double desde = (DateTime.Now - ultimaTranscripcionAmbiente).TotalSeconds;
            if (fuerte)
            {
                // Fuerte: no se le piden las 8 s de espera (eso es contra la tele de fondo, y la
                // tele no llega a 0.25), pero tampoco dos frases encima una de otra.
                if (desde < 2)
                {
                    motivo = "ya se transcribio una frase hace " + (int)desde + " s";
                    return false;
                }
                ultimaTranscripcionAmbiente = DateTime.Now;
                return true;
            }
            if (!ValeTranscribir(pico, false, desde, out motivo)) return false;
            ultimaTranscripcionAmbiente = DateTime.Now;
            return true;
        }

        // Una sola transcripcion a la vez, y en un hilo de prioridad baja.
        static int transcripcionEnCurso = 0;
        static DateTime ultimaTranscripcionAmbiente = DateTime.MinValue;

        internal static void LanzarTranscripcion(byte[] pcm, DateTime capturaIni, DateTime capturaFin)
        {
            if (System.Threading.Interlocked.CompareExchange(ref transcripcionEnCurso, 1, 0) != 0)
            {
                AnotarRemoto("whisper: ya hay una transcripcion en curso, esta frase se tira (" + pcm.Length + " bytes)");
                return;
            }
            transcripcionDesde = DateTime.Now;
            Thread h = new Thread(delegate()
            {
                try { TranscribirFraseLocal(pcm, capturaIni, capturaFin); }
                catch (Exception e) { try { AnotarRemoto("whisper: fallo la transcripcion en su hilo: " + Corto(e.Message)); } catch { } }
                finally { System.Threading.Interlocked.Exchange(ref transcripcionEnCurso, 0); }
            });
            h.IsBackground = true;
            try { h.Priority = ThreadPriority.BelowNormal; } catch { }
            h.Start();
        }

        // capturaIni/capturaFin: cuando se capturo el audio, no cuando se transcribio. La
        // decision de si la frase era del boton se toma con esos tiempos (whisper tarda de 1 a
        // 13 s y antes la frase se le escapaba de la ventana).
        static void TranscribirFraseLocal(byte[] pcm, DateTime capturaIni, DateTime capturaFin)
        {
            try
            {
                capturaInicio = capturaIni;
                capturaFin = capturaFin;
                double pico = PicoDe(pcm);
                if (!PasaNivel(pico))
                {
                    string linea = "VOZ " + MarcaDeAhora() + " sin nivel pico=" + pico.ToString("0.00") + " -> no se manda";
                    EscribirVoz(linea);
                    AnotarRemoto(linea);
                    return;
                }
                // Lo que no viene del boton (musica, tele, ruido de la habitacion) tiene que traer
                // voz de verdad para gastar whisper, y como mucho una frase cada pocos segundos.
                // Sin esto la maquina pasaba el dia transcribiendo la tele: 87 transcripciones en
                // 13 minutos, y el clic y la voz se sentian muertos.
                // La decision de gastar whisper ya se tomo al cortar la frase
                // (ValeTranscribirLaFrase). Aqui solo queda transcribir y contar.
                CuentaTranscrita();
                string wav = Path.Combine(Carpeta, "frase.wav");
                EscribirWav(wav, pcm, 16000, 1, 16);
                int ms;
                string error;
                string texto = Transcribir(wav, out ms, out error);
                string cabeza = "VOZ " + MarcaDeAhora() + " whisper " + ms + " ms pico=" + pico.ToString("0.00")
                    + " espera=" + ((DateTime.Now - capturaFin).TotalSeconds).ToString("0.0") + "s"
                    + " audio=" + ((capturaFin - capturaIni).TotalSeconds).ToString("0.0") + "s"
                    + (error.Length > 0 ? (" error=" + error) : "") + " -> \"" + (texto == null ? "" : texto) + "\"";
                EscribirVoz(cabeza);
                AnotarRemoto(cabeza);
                if (texto == null || texto.Trim().Length == 0) return;
                // El texto pasa por la misma puerta que todo lo demas: palabra o atajo.
                AtenderFrase(texto, 0.90, pico);
            }
            catch (Exception e) { try { AnotarRemoto("VOZ whisper: fallo al transcribir: " + Corto(e.Message)); } catch { } }
        }
    }
}
