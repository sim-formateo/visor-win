using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// Visor - aprender de un video.
//
// Lo que pidio el usuario: compartirle un video y que de ahi saque las acciones que debe
// tomar, las documente como conocimiento, y las pueda aplicar despues en una solicitud
// rapida o en una tarea programada, este o no vinculado a un programa conocido.
//
// Como se cumple:
//   - Entra por dos puertas: una orden del portal con un video, o la caja de siempre con
//     "aprende de este video <url|archivo>". Tambien con --aprender <url|archivo>.
//   - El video se queda en la maquina: se baja a %LOCALAPPDATA%\Visor\videos y los cuadros
//     se le pasan al modelo local (127.0.0.1). Nada de esto sale del equipo.
//   - De cada cuadro el modelo dice UNA accion de las que el Visor ya sabe ejecutar, con su
//     motivo. Los cuadros donde no pasa nada se descartan y las acciones repetidas se funden.
//   - El resultado es una receta (mismo formato que recetas.json), marcada aprendida y sin
//     probar, con de que video salio, que modelo la leyó y cuantas dudas quedaron.
//   - Se guarda en recetas.json y se manda al portal (/a/aprender). Se aplica nombrandola
//     en una solicitud ("usa la receta aprendida <id>") o como paso de una tarea programada.
namespace Visor
{
    static partial class Programa
    {
        internal const int AprenderMaxCuadros = 16;
        const long AprenderMaxBytes = 300L * 1024 * 1024;

        // Lo que el modelo dijo de un cuadro.
        internal class CuadroAprendido
        {
            public double t = 0;
            public string accion = "";
            public string que = "";
            public string motivo = "";
            public string pantalla = "";
            public Dictionary<string, object> campos = null;
            public string error = "";
        }

        // ---------- 1. La orden: ¿pide aprender de un video? ----------
        // Devuelve true solo si de verdad lo pide. "abre word" no es aprender de un video.
        internal static bool QuiereAprender(string texto, out string video, out string nombre)
        {
            video = ""; nombre = "";
            string t = (texto == null) ? "" : texto.Trim();
            if (t.Length == 0) return false;
            string bajo = t.ToLowerInvariant();
            bool pide = bajo.IndexOf("aprende") >= 0 || bajo.IndexOf("aprender") >= 0 || bajo.IndexOf("aprenda") >= 0;
            if (!pide) return false;
            bool esVideo = bajo.IndexOf("video") >= 0 || bajo.IndexOf("vídeo") >= 0;
            if (!esVideo) return false;
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(t, @"(https?://[^\s""']+)");
            if (m.Success)
            {
                video = m.Groups[1].Value;
                nombre = t.Replace(video, " ");
            }
            else
            {
                System.Text.RegularExpressions.Match f = System.Text.RegularExpressions.Regex.Match(t,
                    @"([A-Za-z]:\\[^""]*?\.(?:mp4|mov|webm|mkv|avi|m4v))", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (!f.Success) return false;
                video = f.Groups[1].Value;
                nombre = t.Replace(video, " ");
            }
            nombre = LimpiarNombre(nombre);
            return true;
        }

        static string LimpiarNombre(string t)
        {
            string s = (t == null) ? "" : t;
            string[] ruido = new string[] { "aprende", "aprender", "aprenda", "de", "del", "este", "esta", "video", "vídeo", "el", "la", "los", "las", "que", "y", "por", "favor", "visor", "quiero" };
            StringBuilder sb = new StringBuilder();
            string[] partes = s.Split(new char[] { ' ', ',', '.', ';', ':', '\n', '\r', '\t', '"', '¿', '?', '¡', '!' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < partes.Length; i++)
            {
                bool esRuido = false;
                string p = partes[i].ToLowerInvariant();
                for (int k = 0; k < ruido.Length; k++) if (p == ruido[k]) { esRuido = true; break; }
                if (esRuido) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(partes[i]);
            }
            string fin = sb.ToString().Trim();
            if (fin.Length > 90) fin = fin.Substring(0, 90).Trim();
            return fin;
        }

        internal static string SlugAprendida(string t)
        {
            string s = (t == null) ? "" : t.ToLowerInvariant();
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            string fin = sb.ToString().Trim('-');
            if (fin.Length > 40) fin = fin.Substring(0, 40).Trim('-');
            if (fin.Length == 0) fin = "video";
            return fin;
        }

        // ---------- 2. El camino completo ----------
        // orden: el id de la orden del portal, o "local" cuando corre desde la consola.
        internal static string AprenderDeVideo(string video, string nombre, string orden, int maxCuadros)
        {
            if (maxCuadros <= 0 || maxCuadros > 40) maxCuadros = AprenderMaxCuadros;
            bool bitacora = orden != null && orden != "local";
            if (string.IsNullOrEmpty(video)) return "no me dijeron de que video aprender";
            AnotarConsola("APRENDER inicio " + video);
            if (bitacora) Paso(orden, 0, 1, "aprender de video: " + Corto(video), "ok", false, null);

            string ruta = "";
            string error = "";
            if (!PrepararVideo(video, out ruta, out error))
            {
                if (bitacora) Paso(orden, 1, 1, "no pude tener el video: " + error, "error", true, null);
                return "no pude tener el video: " + error;
            }

            double segundos = 0;
            string comoFps = "";
            List<byte[]> cuadros = SacarCuadros(ruta, maxCuadros, out segundos, out comoFps, out error);
            if (cuadros == null || cuadros.Count == 0)
            {
                string mal = "no pude sacar cuadros del video: " + (error.Length > 0 ? error : "sin cuadros");
                if (bitacora) Paso(orden, 1, 1, mal, "error", true, null);
                AnotarConsola("APRENDER " + mal);
                return mal;
            }
            AnotarConsola("APRENDER " + cuadros.Count + " cuadros (" + comoFps + ")");
            if (bitacora) Paso(orden, 1, cuadros.Count + 2, "saqué " + cuadros.Count + " cuadros de " + (int)Math.Round(segundos) + " s (" + comoFps + ")", "ok", false, null);

            string modelo = ModeloElegido();
            List<CuadroAprendido> leidos = new List<CuadroAprendido>();
            int tokEntrada = 0, tokSalida = 0;
            long msTotal = 0;
            for (int i = 0; i < cuadros.Count; i++)
            {
                double t = segundos * (i + 0.5) / cuadros.Count;
                CuadroAprendido c = LeerCuadro(modelo, nombre, cuadros[i], i + 1, cuadros.Count, t, out msTotal, out tokEntrada, out tokSalida);
                c.t = t;
                leidos.Add(c);
                if (bitacora)
                {
                    string cap = null;
                    try { Subir(orden, i + 1, cuadros[i]); cap = orden + ":" + (i + 1); } catch { }
                    string texto = (c.error.Length > 0)
                        ? "cuadro " + (i + 1) + "/" + cuadros.Count + ": no lo pude leer (" + c.error + ")"
                        : "cuadro " + (i + 1) + "/" + cuadros.Count + ": " + (c.que.Length > 0 ? c.que : "(sin descripción)");
                    PasoBucle(orden, i + 1, cuadros.Count + 2, texto, c.error.Length > 0 ? "error" : "ok", false, cap,
                        modelo, 0, 0, 0, c.accion, c.motivo);
                }
                AnotarConsola("APRENDER cuadro " + (i + 1) + ": " + c.accion + " · " + Corto(c.que));
            }

            List<string> dudas = new List<string>();
            Receta r = ArmarRecetaAprendida(leidos, nombre, video, modelo, cuadros.Count, segundos, dudas);
            if (r == null || r.pasos.Count == 0)
            {
                string mal = "el video no dejó ni un paso usable: el modelo no reconoció acciones de las que el Visor sabe hacer"
                    + (dudas.Count > 0 ? " (" + string.Join("; ", dudas.ToArray()) + ")" : "");
                if (bitacora) Paso(orden, cuadros.Count + 2, cuadros.Count + 2, mal, "error", true, null);
                AnotarConsola("APRENDER " + mal);
                return mal;
            }

            // Retencion: el video que bajamos y los cuadros no se quedan en la maquina.
            // Se queda la receta, que es lo que sirve. Si el video era un archivo suyo, no se toca.
            bool eraDescarga = false;
            try { eraDescarga = ruta.StartsWith(Path.Combine(Carpeta, "videos")); } catch { }
            if (eraDescarga) { try { File.Delete(ruta); } catch { } }
            try { Directory.Delete(Path.Combine(Carpeta, "cuadros"), true); } catch { }
            string guardado = Recetario.Agregar(r);
            if (guardado.Length > 0) dudas.Add(guardado);
            string alPortal = PublicarAprendida(orden, r);

            StringBuilder resumen = new StringBuilder();
            resumen.Append("aprendí ").Append(r.pasos.Count).Append(r.pasos.Count == 1 ? " paso" : " pasos");
            resumen.Append(" del video. Receta: ").Append(r.id);
            if (dudas.Count > 0) resumen.Append(". Dudas: ").Append(string.Join("; ", dudas.ToArray()));
            resumen.Append(". Es un borrador: no la ejecuto hasta que la apruebes. Se aplica pidiéndomela por su nombre o como paso de una tarea aprobada.");
            if (eraDescarga) resumen.Append(" Borré el video de la máquina.");
            if (bitacora) Paso(orden, cuadros.Count + 2, cuadros.Count + 2, resumen.ToString(), "ok", true, null);
            Anotar("APRENDER " + r.id + " con " + r.pasos.Count + " pasos" + (alPortal.Length > 0 ? " · " + alPortal : ""));
            return resumen.ToString();
        }

        // ---------- 3. Tener el video en la maquina ----------
        static bool PrepararVideo(string video, out string ruta, out string error)
        {
            ruta = ""; error = "";
            string v = (video == null) ? "" : video.Trim();
            if (v.Length == 0) { error = "sin dirección"; return false; }
            if (v.StartsWith("http://") || v.StartsWith("https://"))
            {
                string carpeta = Path.Combine(Carpeta, "videos");
                try { Directory.CreateDirectory(carpeta); } catch { }
                string ext = ".mp4";
                try
                {
                    string sinQuery = v;
                    int q = sinQuery.IndexOf('?');
                    if (q > 0) sinQuery = sinQuery.Substring(0, q);
                    string e = Path.GetExtension(sinQuery).ToLowerInvariant();
                    if (e == ".mov" || e == ".webm" || e == ".mkv" || e == ".avi" || e == ".m4v") ext = e;
                }
                catch { }
                string destino = Path.Combine(carpeta, "video-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ext);
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(v);
                    req.Method = "GET";
                    req.UserAgent = "Visor/" + Version;
                    req.Timeout = 60000;
                    req.ReadWriteTimeout = 120000;
                    req.AllowAutoRedirect = true;
                    PonerToken(req);
                    using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                    using (Stream s = r.GetResponseStream())
                    using (FileStream f = new FileStream(destino, FileMode.Create, FileAccess.Write))
                    {
                        byte[] buf = new byte[65536];
                        long total = 0;
                        int leido;
                        while ((leido = s.Read(buf, 0, buf.Length)) > 0)
                        {
                            total += leido;
                            if (total > AprenderMaxBytes) { f.Close(); try { File.Delete(destino); } catch { } error = "el video pasa de 300 MB"; return false; }
                            f.Write(buf, 0, leido);
                        }
                        if (total < 1024) { f.Close(); try { File.Delete(destino); } catch { } error = "lo que bajé no es un video (pesa " + total + " bytes); puede que el enlace pida iniciar sesión"; return false; }
                    }
                }
                catch (Exception e) { try { File.Delete(destino); } catch { } error = "no pude bajar el video: " + Corto(e.Message); return false; }
                ruta = destino;
                return true;
            }
            if (!File.Exists(v)) { error = "no encuentro el archivo " + v; return false; }
            ruta = v;
            return true;
        }

        // ---------- 4. Los cuadros ----------
        // Primero ffmpeg si esta en la maquina; si no, el lector de video que ya trae
        // Windows (Media Foundation), que no hay que instalar. Si ninguno de los dos puede,
        // se dice por que y no se inventa una receta.
        internal static List<byte[]> SacarCuadros(string ruta, int max, out double segundos, out string como, out string error)
        {
            segundos = 0; como = ""; error = "";
            // VISOR_CUADROS=media obliga a usar el lector de Windows, que es el camino de
            // una maquina sin ffmpeg. Se usa en la prueba para no dejar ese camino sin probar.
            string forzado = Environment.GetEnvironmentVariable("VISOR_CUADROS");
            string ff = (forzado == "media") ? "" : BuscarFfmpeg();
            if (ff.Length > 0)
            {
                List<byte[]> l = CuadrosFfmpeg(ff, ruta, max, out segundos, out error);
                if (l != null && l.Count > 0) { como = "ffmpeg"; return l; }
                string antes = error;
                List<byte[]> m = CuadrosMedia(ruta, max, out segundos, out error);
                if (m != null && m.Count > 0) { como = "lector de Windows"; return m; }
                error = "ffmpeg: " + antes + " · Windows: " + error;
                return null;
            }
            List<byte[]> w = CuadrosMedia(ruta, max, out segundos, out error);
            if (w != null && w.Count > 0) { como = "lector de Windows"; return w; }
            return null;
        }

        internal static string BuscarFfmpeg()
        {
            try
            {
                string junto = Path.Combine(Carpeta, "ffmpeg", "ffmpeg.exe");
                if (File.Exists(junto)) return junto;
                string alLado = Path.Combine(Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath), "ffmpeg.exe");
                if (File.Exists(alLado)) return alLado;
                string path = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(path))
                {
                    string[] partes = path.Split(';');
                    for (int i = 0; i < partes.Length; i++)
                    {
                        if (partes[i].Trim().Length == 0) continue;
                        string f = Path.Combine(partes[i].Trim(), "ffmpeg.exe");
                        if (File.Exists(f)) return f;
                    }
                }
            }
            catch { }
            return "";
        }

        static string CorrerPrograma(string exe, string argumentos, int topeMs, out int codigo)
        {
            codigo = -1;
            try
            {
                System.Diagnostics.ProcessStartInfo si = new System.Diagnostics.ProcessStartInfo(exe, argumentos);
                si.UseShellExecute = false;
                si.CreateNoWindow = true;
                si.RedirectStandardOutput = true;
                si.RedirectStandardError = true;
                using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(si))
                {
                    StringBuilder salida = new StringBuilder();
                    p.OutputDataReceived += delegate(object s, System.Diagnostics.DataReceivedEventArgs e) { if (e.Data != null) salida.AppendLine(e.Data); };
                    p.ErrorDataReceived += delegate(object s, System.Diagnostics.DataReceivedEventArgs e) { if (e.Data != null) salida.AppendLine(e.Data); };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(topeMs)) { try { p.Kill(); } catch { } return salida.ToString(); }
                    codigo = p.ExitCode;
                    return salida.ToString();
                }
            }
            catch (Exception e) { return "no pude correr " + exe + ": " + Corto(e.Message); }
        }

        static double SegundosDeVideo(string ffmpeg, string ruta)
        {
            int codigo = 0;
            string salida = CorrerPrograma(ffmpeg, "-hide_banner -i \"" + ruta + "\"", 20000, out codigo);
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(salida, @"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)");
            if (!m.Success) return 0;
            int h = int.Parse(m.Groups[1].Value);
            int mi = int.Parse(m.Groups[2].Value);
            double s = double.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
            return h * 3600 + mi * 60 + s;
        }

        static List<byte[]> CuadrosFfmpeg(string ffmpeg, string ruta, int max, out double segundos, out string error)
        {
            segundos = SegundosDeVideo(ffmpeg, ruta);
            error = "";
            if (segundos <= 0) { error = "no pude leer la duración del video"; return null; }
            int n = (int)Math.Ceiling(segundos);
            if (n > max) n = max;
            if (n < 1) n = 1;
            string carpeta = Path.Combine(Carpeta, "cuadros");
            try { Directory.CreateDirectory(carpeta); } catch { }
            List<byte[]> salida = new List<byte[]>();
            for (int i = 0; i < n; i++)
            {
                double t = segundos * (i + 0.5) / n;
                string destino = Path.Combine(carpeta, "c" + (i + 1).ToString("00") + ".jpg");
                try { if (File.Exists(destino)) File.Delete(destino); } catch { }
                int codigo = 0;
                CorrerPrograma(ffmpeg, "-hide_banner -loglevel error -y -ss " + t.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                    + " -i \"" + ruta + "\" -frames:v 1 -vf \"scale='min(1024,iw)':-2\" -q:v 4 \"" + destino + "\"", 60000, out codigo);
                if (File.Exists(destino))
                {
                    try { salida.Add(File.ReadAllBytes(destino)); } catch { }
                }
            }
            if (salida.Count == 0) { error = "ffmpeg no dejó ni un cuadro"; return null; }
            return salida;
        }

        // El lector de video que ya trae Windows: se abre el archivo, se salta a cada
        // momento y se dibuja el cuadro. No hay que instalar nada.
        static List<byte[]> CuadrosMedia(string ruta, int max, out double segundos, out string error)
        {
            List<byte[]> salida = new List<byte[]>();
            string err = "";
            double dur = 0;
            Thread hilo = new Thread(delegate()
            {
                System.Windows.Threading.Dispatcher disp = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                System.Windows.Media.MediaPlayer mp = null;
                bool listo = false;
                try
                {
                    mp = new System.Windows.Media.MediaPlayer();
                    mp.ScrubbingEnabled = true;
                    mp.Volume = 0;
                    mp.MediaOpened += delegate
                    {
                        try
                        {
                            if (mp.NaturalDuration.HasTimeSpan) dur = mp.NaturalDuration.TimeSpan.TotalSeconds;
                            if (dur <= 0) dur = 1;
                            int n = (int)Math.Ceiling(dur);
                            if (n > max) n = max;
                            if (n < 1) n = 1;
                            for (int i = 0; i < n; i++)
                            {
                                double t = dur * (i + 0.5) / n;
                                mp.Position = TimeSpan.FromSeconds(t);
                                mp.Play();
                                Thread.Sleep(350);
                                mp.Pause();
                                Thread.Sleep(200);
                                int w = mp.NaturalVideoWidth;
                                int h = mp.NaturalVideoHeight;
                                if (w <= 0 || h <= 0) continue;
                                System.Windows.Media.DrawingVisual dv = new System.Windows.Media.DrawingVisual();
                                using (System.Windows.Media.DrawingContext dc = dv.RenderOpen())
                                    dc.DrawVideo(mp, new System.Windows.Rect(0, 0, w, h));
                                System.Windows.Media.Imaging.RenderTargetBitmap rtb =
                                    new System.Windows.Media.Imaging.RenderTargetBitmap(w, h, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                                rtb.Render(dv);
                                System.Windows.Media.Imaging.JpegBitmapEncoder enc = new System.Windows.Media.Imaging.JpegBitmapEncoder();
                                enc.QualityLevel = 70;
                                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
                                using (MemoryStream ms = new MemoryStream()) { enc.Save(ms); salida.Add(Reducir(ms.ToArray(), 1024)); }
                            }
                            listo = true;
                        }
                        catch (Exception e) { err = "no pude sacar los cuadros: " + Corto(e.Message); }
                        finally { try { mp.Close(); } catch { } try { disp.InvokeShutdown(); } catch { } }
                    };
                    // Sin parámetros a propósito: así no depende del tipo de evento de WPF,
                    // que cambia de ensamblado según la versión.
                    mp.MediaFailed += delegate
                    {
                        err = "no pude abrir el video (a esta máquina le falta el códec, o el archivo no es un video)";
                        try { disp.InvokeShutdown(); } catch { }
                    };
                    mp.Open(new Uri(ruta));
                    System.Windows.Threading.DispatcherTimer tope = new System.Windows.Threading.DispatcherTimer();
                    tope.Interval = TimeSpan.FromSeconds(90);
                    tope.Tick += delegate { tope.Stop(); if (!listo && err.Length == 0) err = "el video no abrió en 90 s"; try { disp.InvokeShutdown(); } catch { } };
                    tope.Start();
                    System.Windows.Threading.Dispatcher.Run();
                }
                catch (Exception e) { err = "no pude preparar el lector de video: " + Corto(e.Message); try { disp.InvokeShutdown(); } catch { } }
            });
            hilo.SetApartmentState(ApartmentState.STA);
            hilo.IsBackground = true;
            hilo.Start();
            // segundos se asigna antes del Join: si el hilo se cuelga, la salida tambien
            // tiene que llevar un valor.
            segundos = dur;
            if (!hilo.Join(180000)) { error = "sacar los cuadros se colgó"; return salida; }
            segundos = dur;
            error = err;
            if (salida.Count == 0 && error.Length == 0) error = "el video no dejó cuadros";
            return salida;
        }

        static byte[] Reducir(byte[] jpg, int maxAncho)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(jpg))
                using (Image img = Image.FromStream(ms))
                {
                    if (img.Width <= maxAncho) return jpg;
                    int w = maxAncho;
                    int h = (int)Math.Round(img.Height * (double)maxAncho / img.Width);
                    using (Bitmap chico = new Bitmap(w, h))
                    {
                        using (Graphics g = Graphics.FromImage(chico))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                            g.DrawImage(img, new Rectangle(0, 0, w, h));
                        }
                        using (MemoryStream salida = new MemoryStream())
                        {
                            chico.Save(salida, ImageFormat.Jpeg);
                            return salida.ToArray();
                        }
                    }
                }
            }
            catch { return jpg; }
        }

        // ---------- 5. Lo que se le pregunta al modelo por cada cuadro ----------
        internal static string InstruccionDeCuadro(string nombre, int i, int total, double t)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Miras un cuadro de un video donde una persona hace una tarea en Windows.");
            if (!string.IsNullOrEmpty(nombre)) sb.AppendLine("La tarea se llama: " + nombre);
            sb.AppendLine("Es el cuadro " + i + " de " + total + ", en el segundo " + ((int)Math.Round(t)) + ".");
            sb.AppendLine("Contesta SOLO un objeto JSON, sin nada fuera del JSON:");
            sb.AppendLine("{\"pantalla\":\"qué programa y qué ventana se ven\",\"accion\":\"abrir|uia_pulsar|uia_escribir|office_escribir|teclas|esperar|maximizar|cerrar_ventana|nada\",\"campos\":{},\"que\":\"qué está haciendo la persona, en una línea\",\"motivo\":\"por qué esa acción\"}");
            sb.AppendLine("Campos por acción: abrir {app}; uia_pulsar {nombre, ventana}; uia_escribir {texto, campo, ventana}; office_escribir {app, texto}; teclas {teclas}; esperar {ms}.");
            sb.AppendLine("Si en este cuadro no pasa nada nuevo (la misma pantalla que el cuadro anterior, o no se ve una acción), contesta accion \"nada\".");
            sb.AppendLine("No inventes programas ni textos que no se vean en el cuadro.");
            return sb.ToString();
        }

        internal static CuadroAprendido LeerCuadro(string modelo, string nombre, byte[] jpg, int i, int total, double t,
            out long msTotal, out int tokEntrada, out int tokSalida)
        {
            tokEntrada = 0; tokSalida = 0;
            CuadroAprendido c = new CuadroAprendido();
            string instruccion = InstruccionDeCuadro(nombre, i, total, t);
            long ms = 0; int te = 0; int ts = 0; string error = "";
            Dictionary<string, object> d = CuadroDelModelo(modelo, instruccion, jpg, out ms, out te, out ts, out error);
            msTotal = ms;
            tokEntrada = te; tokSalida = ts;
            if (d == null) { c.error = error; return c; }
            c.accion = Str(d, "accion").Trim().ToLowerInvariant();
            c.que = Str(d, "que").Trim();
            c.motivo = Str(d, "motivo").Trim();
            c.pantalla = Str(d, "pantalla").Trim();
            object oc;
            if (d.TryGetValue("campos", out oc)) c.campos = oc as Dictionary<string, object>;
            if (c.campos == null) c.campos = new Dictionary<string, object>();
            if (c.accion.Length == 0) c.accion = "nada";
            return c;
        }

        // Igual que DecisionDelModelo pero sin exigir una sola acción: aquí se está leyendo
        // un video, no operando la máquina. Todo va al Ollama de esta máquina.
        internal static Dictionary<string, object> CuadroDelModelo(string modelo, string instruccion, byte[] jpg,
            out long ms, out int tokEntrada, out int tokSalida, out string error)
        {
            ms = 0; tokEntrada = 0; tokSalida = 0; error = "";
            string falso = Environment.GetEnvironmentVariable("VISOR_APRENDER_FALSO");
            if (!string.IsNullOrEmpty(falso) && File.Exists(falso))
            {
                try
                {
                    string todo = File.ReadAllText(falso, Encoding.UTF8);
                    Dictionary<string, object> f = Json(todo);
                    List<Dictionary<string, object>> respuestas = ListaDe(f, "respuestas");
                    int usadas = 0;
                    try { usadas = int.Parse(Str(f, "usadas")); } catch { usadas = 0; }
                    if (respuestas.Count == 0) { error = "el falso no trae respuestas"; return null; }
                    Dictionary<string, object> r = respuestas[Math.Min(usadas, respuestas.Count - 1)];
                    f["usadas"] = (usadas + 1).ToString();
                    try { File.WriteAllText(falso, new JavaScriptSerializer().Serialize(f), new UTF8Encoding(false)); } catch { }
                    string cuerpo = Str(r, "json");
                    Dictionary<string, object> dd = Json(cuerpo);
                    if (dd == null) { error = "el falso trae un JSON ilegible"; return null; }
                    ms = 5;
                    return dd;
                }
                catch (Exception e) { error = "el falso falló: " + Corto(e.Message); return null; }
            }
            string url = OllamaUrl + "/api/generate";
            if (!EsSoloLocal(url)) { error = "la dirección del modelo no es local (" + url + "): no mando los cuadros del video"; return null; }
            System.Diagnostics.Stopwatch cron = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                Dictionary<string, object> cuerpo = new Dictionary<string, object>();
                cuerpo["model"] = modelo;
                cuerpo["prompt"] = instruccion;
                cuerpo["images"] = new object[] { Convert.ToBase64String(jpg) };
                cuerpo["stream"] = false;
                cuerpo["format"] = "json";
                cuerpo["keep_alive"] = "5m";
                Dictionary<string, object> opciones = new Dictionary<string, object>();
                opciones["num_predict"] = 220;
                opciones["num_ctx"] = 4096;
                cuerpo["options"] = opciones;
                string json = new JavaScriptSerializer().Serialize(cuerpo);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 180000;
                byte[] datos = Encoding.UTF8.GetBytes(json);
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                string crudo = "";
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    crudo = sr.ReadToEnd();
                cron.Stop();
                ms = cron.ElapsedMilliseconds;
                Dictionary<string, object> d = Json(crudo);
                if (d == null) { error = "Ollama contestó algo que no entiendo: " + Corto(crudo); return null; }
                tokEntrada = Num(d, "prompt_eval_count", 0);
                tokSalida = Num(d, "eval_count", 0);
                string dicho = Str(d, "response");
                int a = dicho.IndexOf('{');
                int b = dicho.LastIndexOf('}');
                if (a < 0 || b <= a) { error = "el modelo no contestó un JSON: " + Corto(dicho); return null; }
                Dictionary<string, object> sal = Json(dicho.Substring(a, b - a + 1));
                if (sal == null) { error = "el modelo contestó un JSON ilegible: " + Corto(dicho); return null; }
                return sal;
            }
            catch (Exception e)
            {
                cron.Stop();
                ms = cron.ElapsedMilliseconds;
                error = "no pude hablar con el modelo local: " + Corto(e.Message);
                return null;
            }
        }

        // ---------- 6. De cuadros a receta ----------
        static bool VerboAprendible(string accion)
        {
            string[] verbos = new string[] { "abrir", "uia_pulsar", "uia_escribir", "office_escribir", "teclas", "esperar", "maximizar", "cerrar_ventana", "leer_uia", "enfocar" };
            for (int i = 0; i < verbos.Length; i++) if (verbos[i] == accion) return true;
            return false;
        }

        static string FirmaDeCuadro(CuadroAprendido c)
        {
            string a = c.accion;
            string b = "";
            if (c.campos != null)
            {
                b = Str(c.campos, "app") + "|" + Str(c.campos, "nombre") + "|" + Str(c.campos, "texto") + "|" + Str(c.campos, "teclas");
            }
            return a + "·" + b.ToLowerInvariant();
        }

        static Receta ArmarRecetaAprendida(List<CuadroAprendido> cuadros, string nombre, string video,
            string modelo, int total, double segundos, List<string> dudas)
        {
            if (cuadros == null || cuadros.Count == 0) return null;
            Receta r = new Receta();
            string titulo = string.IsNullOrEmpty(nombre) ? "tarea aprendida de un video" : nombre;
            r.titulo = titulo;
            r.id = "aprendida-" + SlugAprendida(titulo) + "-" + DateTime.Now.ToString("MMdd-HHmm");
            r.fuente = video;
            r.probada = false;
            r.aprendida = true;
            r.aprobada = false;
            r.aprobadaTareas = false;
            r.origen = video + " · " + total + " cuadros · " + modelo + " · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            string firmaAntes = "";
            Dictionary<string, int> cuentaApp = new Dictionary<string, int>();
            for (int i = 0; i < cuadros.Count; i++)
            {
                CuadroAprendido c = cuadros[i];
                if (c.error.Length > 0) { dudas.Add("cuadro " + (i + 1) + " sin leer: " + c.error); continue; }
                if (c.accion.Length == 0 || c.accion == "nada" || c.accion == "terminado") continue;
                if (!VerboAprendible(c.accion)) { dudas.Add("el modelo propuso \"" + c.accion + "\", que el Visor no sabe hacer; no se guardó"); continue; }
                string firma = FirmaDeCuadro(c);
                if (firma == firmaAntes) continue;   // la misma acción repetida no es otro paso
                firmaAntes = firma;
                PasoReceta p = new PasoReceta();
                p.n = r.pasos.Count + 1;
                p.tipo = c.accion;
                p.que = c.que.Length > 0 ? c.que : (c.accion + " " + Str(c.campos, "app"));
                if (p.que.Length > 140) p.que = p.que.Substring(0, 140);
                p.segundos = 15;
                if (c.accion == "abrir") p.app = Str(c.campos, "app");
                else if (c.accion == "uia_pulsar") { p.control = Str(c.campos, "nombre"); p.ventana = Str(c.campos, "ventana"); }
                else if (c.accion == "uia_escribir") { p.texto = Str(c.campos, "texto"); p.control = Str(c.campos, "campo"); p.ventana = Str(c.campos, "ventana"); }
                else if (c.accion == "office_escribir") { p.app = Str(c.campos, "app"); p.texto = Str(c.campos, "texto"); }
                else if (c.accion == "teclas") p.teclas = Str(c.campos, "teclas");
                else if (c.accion == "esperar") p.segundos = Math.Max(1, Num(c.campos, "ms", 2000) / 1000);
                if (!string.IsNullOrEmpty(p.app))
                {
                    string k = p.app.ToLowerInvariant();
                    cuentaApp[k] = (cuentaApp.ContainsKey(k) ? cuentaApp[k] : 0) + 1;
                }
                r.pasos.Add(p);
            }
            if (r.pasos.Count == 0) return r;
            string appMas = "";
            int mejor = 0;
            foreach (KeyValuePair<string, int> par in cuentaApp) if (par.Value > mejor) { mejor = par.Value; appMas = par.Key; }
            r.app = appMas;
            if (appMas.Length == 0) dudas.Add("no supe con qué programa es: el video no lo dejó claro");
            // Disparadores: las palabras del nombre y el programa, para poder nombrarla en una solicitud.
            List<string> disp = new List<string>();
            string[] partes = titulo.ToLowerInvariant().Split(new char[] { ' ', ',', '.', ';', ':', '-', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < partes.Length && disp.Count < 8; i++)
                if (partes[i].Length >= 4 && !disp.Contains(partes[i])) disp.Add(partes[i]);
            if (appMas.Length >= 3 && !disp.Contains(appMas)) disp.Add(appMas);
            r.disparadores = disp;
            if (segundos > 0) r.origen = r.origen + " · " + ((int)Math.Round(segundos)) + " s de video";
            if (r.pasos.Count < 2) dudas.Add("salió un solo paso: puede que el video sea muy corto o que la tarea tenga más partes que el modelo no vio");
            return r;
        }

        // ---------- 7. Que el portal lo sepa ----------
        static string PublicarAprendida(string orden, Receta r)
        {
            if (r == null) return "";
            if (string.IsNullOrEmpty(Servidor)) return "";
            // Una corrida desde la consola de la maquina no publica nada: el portal solo
            // guarda lo que salio de una orden suya.
            if (string.IsNullOrEmpty(orden) || orden == "local") return "";
            try
            {
                Dictionary<string, object> cuerpo = new Dictionary<string, object>();
                cuerpo["order"] = orden == null ? "" : orden;
                cuerpo["receta"] = RecetaComoJson(r);
                string resp = Post(Servidor + "/a/aprender", new JavaScriptSerializer().Serialize(cuerpo), 30000);
                if (resp != null && resp.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "el portal no guardó la receta: " + Corto(resp);
                return "";
            }
            catch (Exception e)
            {
                return "el portal no tiene todavía la ruta /a/aprender (" + Corto(e.Message) + "); la receta quedó guardada en esta máquina";
            }
        }

        static Dictionary<string, object> RecetaComoJson(Receta r)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = r.id;
            d["app"] = r.app;
            d["titulo"] = r.titulo;
            d["fuente"] = r.fuente;
            d["probada"] = r.probada;
            d["aprendida"] = true;
            d["borrador"] = !r.aprobada;
            d["aprobada"] = r.aprobada;
            d["aprobada_tareas"] = r.aprobadaTareas;
            d["origen"] = r.origen;
            d["disparadores"] = r.disparadores.ToArray();
            List<object> pasos = new List<object>();
            for (int i = 0; i < r.pasos.Count; i++)
            {
                PasoReceta p = r.pasos[i];
                Dictionary<string, object> q = new Dictionary<string, object>();
                q["n"] = p.n;
                q["que"] = p.que;
                q["tipo"] = p.tipo;
                if (!string.IsNullOrEmpty(p.app)) q["app"] = p.app;
                if (!string.IsNullOrEmpty(p.texto)) q["texto"] = p.texto;
                if (!string.IsNullOrEmpty(p.teclas)) q["teclas"] = p.teclas;
                if (!string.IsNullOrEmpty(p.control)) q["control"] = p.control;
                if (!string.IsNullOrEmpty(p.ventana)) q["ventana"] = p.ventana;
                q["segundos"] = p.segundos;
                pasos.Add(q);
            }
            d["pasos"] = pasos.ToArray();
            return d;
        }

        // ---------- 8. El gancho de la orden ----------
        // Se llama al principio de Plan(). Devuelve true si la orden era de aprender (o de
        // usar algo aprendido) y ya se atendió; false si es una orden normal y sigue su camino.
        internal static bool AtenderAprendizaje(Dictionary<string, object> orden)
        {
            if (orden == null) return false;
            string id = Str(orden, "id");
            string video = Str(orden, "video");
            string nombre = Str(orden, "videoNombre");
            string prompt = Str(orden, "prompt");
            if (prompt.Length == 0) prompt = Str(orden, "objetivo");
            // Una tarea programada corre sin nadie mirando: si la receta salio de un video,
            // necesita su propia aprobacion, aparte de la de una ejecucion suelta.
            bool esTarea = Str(orden, "tarea").Length > 0;
            if (video.Length == 0)
            {
                string v2, n2;
                if (!QuiereAprender(prompt, out v2, out n2)) { video = ""; }
                else { video = v2; nombre = n2; }
            }
            if (video.Length > 0)
            {
                int cuadros = Num(orden, "cuadros", AprenderMaxCuadros);
                string res = AprenderDeVideo(video, nombre, id, cuadros);
                Anotar("APRENDER orden " + id + ": " + res);
                AnotarConsola("APRENDER " + res);
                return true;
            }
            if (AprobarSiLoPide(prompt, id, esTarea)) return true;
            return UsarAprendida(prompt, id, esTarea);
        }

        // Lo ultimo que se le dijo a la persona cuando una receta aprendida no se ejecuto.
        internal static string UltimoAvisoAprender = "";

        // Aprobar es de la persona, no del agente: la frase sale de su boca y queda escrita.
        // "aprueba la receta <id>" aprueba una ejecucion; "... para tareas" aprueba ademas que
        // corra sola en una tarea programada, que es otra decision.
        internal static bool AprobarSiLoPide(string prompt, string ordenId, bool esTarea)
        {
            string t = (prompt == null) ? "" : prompt.ToLowerInvariant().Trim();
            if (t.Length < 8) return false;
            bool pide = t.IndexOf("aprueba") >= 0 || t.IndexOf("aprobar") >= 0 || t.IndexOf("apruebo") >= 0;
            if (!pide) return false;
            bool paraTareas = t.IndexOf("tarea") >= 0 || t.IndexOf("programada") >= 0;
            List<Receta> todas = Recetario.Todas();
            for (int i = 0; i < todas.Count; i++)
            {
                Receta r = todas[i];
                if (r == null || !r.aprendida || string.IsNullOrEmpty(r.id)) continue;
                if (t.IndexOf(r.id.ToLowerInvariant()) < 0) continue;
                string mal = Recetario.Aprobar(r.id, paraTareas);
                string aviso = mal.Length > 0
                    ? "no pude aprobar " + r.id + ": " + mal
                    : "aprobada " + r.id + (paraTareas ? " para una ejecucion y para tareas programadas" : " para una ejecucion");
                UltimoAvisoAprender = aviso;
                Anotar("APRENDER " + aviso);
                AnotarConsola("APRENDER " + aviso);
                if (ordenId != null && ordenId != "local") Paso(ordenId, 1, 1, aviso, mal.Length > 0 ? "error" : "ok", true, null);
                return true;
            }
            return false;
        }

        // "usa la receta aprendida <id>", "haz lo que aprendiste del video", o el nombre de la
        // receta tal cual. Solo mira las recetas aprendidas: las escritas a mano siguen su camino.
        // Una receta aprendida es un borrador hasta que la persona la aprueba; y para correr
        // dentro de una tarea programada necesita otra aprobacion aparte.
        internal static bool UsarAprendida(string prompt, string ordenId, bool esTarea)
        {
            string t = (prompt == null) ? "" : prompt.ToLowerInvariant().Trim();
            if (t.Length < 4) return false;
            List<Receta> todas = Recetario.Todas();
            for (int i = 0; i < todas.Count; i++)
            {
                Receta r = todas[i];
                if (r == null || !r.aprendida || string.IsNullOrEmpty(r.id)) continue;
                bool laNombra = t.IndexOf(r.id.ToLowerInvariant()) >= 0;
                if (!laNombra && t.IndexOf("aprendi") >= 0)
                {
                    // por el nombre del video o por el título
                    string tit = (r.titulo == null) ? "" : r.titulo.ToLowerInvariant();
                    if (tit.Length >= 6 && t.IndexOf(tit) >= 0) laNombra = true;
                }
                if (!laNombra) continue;
                string no = "";
                if (!r.aprobada)
                    no = "la receta " + r.id + " salió de un video y es un borrador: no la ejecuto hasta que la revises y me digas \"aprueba la receta " + r.id + "\".";
                else if (esTarea && !r.aprobadaTareas)
                    no = "la receta " + r.id + " está aprobada para una ejecución, no para una tarea programada. Si quieres que corra sola, dime \"aprueba la receta " + r.id + " para tareas\".";
                if (no.Length > 0)
                {
                    UltimoAvisoAprender = no;
                    Anotar("APRENDER " + no);
                    AnotarConsola("APRENDER " + no);
                    if (ordenId != null && ordenId != "local") Paso(ordenId, 1, 1, no, "error", true, null);
                    return true;
                }
                string hecho = Recetario.Correr(r.id, prompt, ordenId);
                Recetario.MarcarProbada(r.id, hecho);
                Anotar("APRENDER usar " + r.id + ": " + Corto(hecho));
                return true;
            }
            return false;
        }

        // ---------- 9. La prueba (CI, sin Ollama y sin su maquina) ----------
        internal static int PruebaAprender()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            int avisos = 0;
            string archivo = Path.Combine(Carpeta, "prueba-aprender.txt");
            string recetas = Path.Combine(Carpeta, "recetas.json");
            string respaldo = null;
            try { if (File.Exists(recetas)) respaldo = File.ReadAllText(recetas); } catch { }
            try
            {
                sb.AppendLine("PRUEBA APRENDER " + DateTime.Now.ToString("s"));

                // 1. ¿La orden pide aprender? "abre word" no puede confundirse con un video.
                string v, n;
                bool a1 = QuiereAprender("aprende de este video https://x.test/a.mp4", out v, out n);
                sb.AppendLine("1.1 pide aprender con enlace: " + a1 + " · video=" + v + " · nombre=" + n);
                if (!a1 || v.IndexOf("https://x.test/a.mp4") != 0) { fallos++; sb.AppendLine("   FALLO: no reconoció el enlace"); }
                bool a2 = QuiereAprender("aprende de este video C:\\videos\\tarea.mp4", out v, out n);
                sb.AppendLine("1.2 pide aprender con archivo: " + a2 + " · video=" + v);
                if (!a2 || v.IndexOf("tarea.mp4") < 0) { fallos++; sb.AppendLine("   FALLO: no reconoció el archivo"); }
                bool a3 = QuiereAprender("abre word y escribe hola", out v, out n);
                sb.AppendLine("1.3 una orden normal no es aprender: " + (!a3));
                if (a3) { fallos++; sb.AppendLine("   FALLO: confundió una orden normal con un video"); }
                bool a4 = QuiereAprender("aprende a usar word", out v, out n);
                sb.AppendLine("1.4 sin video no es aprender de un video: " + (!a4));
                if (a4) { fallos++; sb.AppendLine("   FALLO: aceptó aprender sin video"); }

                // 2. De cuadros a receta: lo que no es acción se tira y lo repetido no es otro paso.
                List<CuadroAprendido> cs = new List<CuadroAprendido>();
                cs.Add(Cuadro("abrir", "Word", "Abre Word", "para escribir"));
                cs.Add(Cuadro("nada", "", "la misma pantalla", "sin cambio"));
                cs.Add(Cuadro("uia_escribir", "hola", "Escribe hola", "escribir el texto"));
                cs.Add(Cuadro("uia_escribir", "hola", "Escribe hola", "repetido"));
                cs.Add(Cuadro("volar", "", "Sale volando", "inventado"));
                List<string> dudas = new List<string>();
                Receta r = ArmarRecetaAprendida(cs, "abrir word y escribir hola", "C:\\v.mp4", "qwen2.5vl:3b", 5, 12, dudas);
                sb.AppendLine("2.1 pasos: " + r.pasos.Count + " (esperados 2) · dudas: " + dudas.Count);
                if (r.pasos.Count != 2) { fallos++; sb.AppendLine("   FALLO: el ensamblado no funde lo repetido o no tira lo que no es acción"); }
                if (r.pasos.Count > 0 && r.pasos[0].tipo != "abrir") { fallos++; sb.AppendLine("   FALLO: el primer paso no es abrir"); }
                if (r.pasos.Count > 1 && r.pasos[1].tipo != "uia_escribir") { fallos++; sb.AppendLine("   FALLO: el segundo paso no es escribir"); }
                bool dijoDuda = false;
                for (int i = 0; i < dudas.Count; i++) if (dudas[i].IndexOf("volar") >= 0) dijoDuda = true;
                sb.AppendLine("2.2 el verbo inventado se anota como duda y no se guarda: " + dijoDuda);
                if (!dijoDuda) { fallos++; sb.AppendLine("   FALLO: se guardó un verbo que el Visor no sabe hacer"); }
                if (!r.aprendida || r.probada) { fallos++; sb.AppendLine("   FALLO: la receta aprendida no se marca como aprendida y sin probar"); }
                if (r.origen.Length == 0) { fallos++; sb.AppendLine("   FALLO: no quedó de qué video salió"); }

                // 3. Se guarda en el recetario y se encuentra por su id.
                string mal = Recetario.Agregar(r);
                Receta leida = Recetario.PorId(r.id);
                sb.AppendLine("3.1 guardada: " + (mal.Length == 0 ? "si" : mal) + " · se encuentra por id: " + (leida != null));
                if (mal.Length > 0 || leida == null) { fallos++; sb.AppendLine("   FALLO: no se guardó o no se puede volver a leer"); }
                else if (leida.pasos.Count != 2) { fallos++; sb.AppendLine("   FALLO: al releerla se perdieron pasos"); }

                // 4. Cuadros de un video de verdad (con ffmpeg; en el runner no hay lector de video garantizado).
                string ff = BuscarFfmpeg();
                string videoPrueba = "";
                if (ff.Length == 0)
                {
                    avisos++;
                    sb.AppendLine("4.0 sin ffmpeg en esta máquina: la extracción de cuadros NO se probó aquí");
                }
                else
                {
                    string dir = Path.Combine(Carpeta, "prueba-aprender");
                    try { Directory.CreateDirectory(dir); } catch { }
                    for (int i = 1; i <= 4; i++) PintarCuadro(Path.Combine(dir, "f" + i.ToString("00") + ".png"), "cuadro " + i);
                    int codigo = 0;
                    CorrerPrograma(ff, "-hide_banner -loglevel error -y -framerate 1 -i \"" + Path.Combine(dir, "f%02d.png")
                        + "\" -c:v libx264 -pix_fmt yuv420p -r 4 \"" + Path.Combine(dir, "video.mp4") + "\"", 60000, out codigo);
                    videoPrueba = Path.Combine(dir, "video.mp4");
                    if (!File.Exists(videoPrueba)) { fallos++; sb.AppendLine("4.1 FALLO: no pude fabricar el video de prueba"); }
                    else
                    {
                        double seg; string como, error;
                        List<byte[]> cuadros = SacarCuadros(videoPrueba, 4, out seg, out como, out error);
                        int distintos = 0;
                        if (cuadros != null)
                        {
                            for (int i = 1; i < cuadros.Count; i++) if (cuadros[i].Length != cuadros[i - 1].Length) distintos++;
                        }
                        sb.AppendLine("4.2 cuadros: " + (cuadros == null ? 0 : cuadros.Count) + " · distintos: " + distintos
                            + " · segundos: " + Math.Round(seg, 1) + " · por: " + como + (error.Length > 0 ? " · " + error : ""));
                        if (cuadros == null || cuadros.Count < 2) { fallos++; sb.AppendLine("   FALLO: no saqué cuadros del video"); }
                        else if (distintos == 0) { fallos++; sb.AppendLine("   FALLO: todos los cuadros salieron iguales: no está leyendo el video de verdad"); }
                    }
                }

                // 4.3 El otro camino: el lector de video que ya trae Windows, que es el que
                // usa una maquina sin ffmpeg. Si aqui no hay codecs, se avisa y no se bloquea.
                if (videoPrueba.Length > 0 && File.Exists(videoPrueba))
                {
                    Environment.SetEnvironmentVariable("VISOR_CUADROS", "media");
                    double seg2; string como2, err2;
                    List<byte[]> m = SacarCuadros(videoPrueba, 3, out seg2, out como2, out err2);
                    Environment.SetEnvironmentVariable("VISOR_CUADROS", "");
                    sb.AppendLine("4.3 lector de Windows: " + (m == null ? 0 : m.Count) + " cuadros" + (err2.Length > 0 ? " · " + err2 : ""));
                    if (m == null || m.Count == 0)
                    {
                        avisos++;
                        sb.AppendLine("   aviso: en esta máquina el lector de Windows no dio cuadros; en la suya es el camino normal");
                    }
                }

                // 5. Punta a punta con el modelo falso: video -> cuadros -> pasos -> receta guardada.
                if (videoPrueba.Length > 0 && File.Exists(videoPrueba))
                {
                    string falso = Path.Combine(Carpeta, "prueba-aprender", "falso.json");
                    File.WriteAllText(falso, "{\"usadas\":\"0\",\"respuestas\":[" +
                        "{\"json\":\"{\\\"pantalla\\\":\\\"Escritorio\\\",\\\"accion\\\":\\\"abrir\\\",\\\"campos\\\":{\\\"app\\\":\\\"Word\\\"},\\\"que\\\":\\\"Abre Word\\\",\\\"motivo\\\":\\\"para escribir el documento\\\"}\"}," +
                        "{\"json\":\"{\\\"pantalla\\\":\\\"Word\\\",\\\"accion\\\":\\\"nada\\\",\\\"que\\\":\\\"la misma pantalla\\\",\\\"motivo\\\":\\\"sin cambio\\\"}\"}," +
                        "{\"json\":\"{\\\"pantalla\\\":\\\"Word\\\",\\\"accion\\\":\\\"uia_escribir\\\",\\\"campos\\\":{\\\"texto\\\":\\\"hola\\\",\\\"campo\\\":\\\"hoja\\\"},\\\"que\\\":\\\"Escribe hola\\\",\\\"motivo\\\":\\\"escribir el texto\\\"}\"}," +
                        "{\"json\":\"{\\\"pantalla\\\":\\\"Word\\\",\\\"accion\\\":\\\"uia_escribir\\\",\\\"campos\\\":{\\\"texto\\\":\\\"hola\\\",\\\"campo\\\":\\\"hoja\\\"},\\\"que\\\":\\\"Escribe hola\\\",\\\"motivo\\\":\\\"repetido\\\"}\"}]}", new UTF8Encoding(false));
                    Environment.SetEnvironmentVariable("VISOR_APRENDER_FALSO", falso);
                    string res = AprenderDeVideo(videoPrueba, "abrir word y escribir hola", "local", 4);
                    Environment.SetEnvironmentVariable("VISOR_APRENDER_FALSO", "");
                    sb.AppendLine("5.1 resultado: " + res);
                    Receta nueva = null;
                    List<Receta> todas = Recetario.Todas();
                    for (int i = 0; i < todas.Count; i++) if (todas[i].aprendida && todas[i].pasos.Count == 2) nueva = todas[i];
                    if (nueva == null) { fallos++; sb.AppendLine("   FALLO: el camino completo no dejó una receta de dos pasos"); }
                    else sb.AppendLine("5.2 receta " + nueva.id + " con " + nueva.pasos.Count + " pasos · app=" + nueva.app + " · origen=" + nueva.origen);
                }
                else { avisos++; sb.AppendLine("5.0 sin video de prueba: el camino completo NO se probó aquí"); }

                // 5.3 Una receta aprendida nace como borrador y no corre hasta que la persona
                // la apruebe; en una tarea programada necesita otra aprobacion aparte.
                Receta rb = new Receta();
                rb.id = "aprendida-prueba-borrador";
                rb.titulo = "prueba borrador";
                rb.aprendida = true;
                rb.aprobada = false;
                rb.aprobadaTareas = false;
                PasoReceta pe = new PasoReceta();
                pe.n = 1; pe.tipo = "esperar"; pe.segundos = 1; pe.que = "espera corta";
                rb.pasos.Add(pe);
                string gm = Recetario.Agregar(rb);
                UltimoAvisoAprender = "";
                bool u1 = UsarAprendida("usa la receta aprendida " + rb.id, "local", false);
                sb.AppendLine("5.3 sin aprobar no corre: " + u1 + " · aviso: " + UltimoAvisoAprender);
                if (gm.Length > 0 || !u1 || UltimoAvisoAprender.IndexOf("borrador") < 0) { fallos++; sb.AppendLine("   FALLO: una receta sin aprobar se ejecutó o no avisó"); }
                bool ap1 = AprobarSiLoPide("aprueba la receta " + rb.id, "local", false);
                Receta r1 = Recetario.PorId(rb.id);
                sb.AppendLine("5.4 aprobada para una ejecucion: " + (ap1 && r1 != null && r1.aprobada && !r1.aprobadaTareas));
                if (!(ap1 && r1 != null && r1.aprobada && !r1.aprobadaTareas)) { fallos++; sb.AppendLine("   FALLO: aprobar no dejó la receta aprobada solo para una ejecución"); }
                UltimoAvisoAprender = "";
                bool u2 = UsarAprendida("usa la receta aprendida " + rb.id, "local", true);
                sb.AppendLine("5.5 en una tarea programada, sin aprobacion aparte no corre: " + u2 + " · aviso: " + UltimoAvisoAprender);
                if (!u2 || UltimoAvisoAprender.IndexOf("tarea programada") < 0) { fallos++; sb.AppendLine("   FALLO: corrió en una tarea sin su aprobación"); }
                bool ap2 = AprobarSiLoPide("aprueba la receta " + rb.id + " para tareas", "local", false);
                Receta r2 = Recetario.PorId(rb.id);
                sb.AppendLine("5.6 aprobada tambien para tareas: " + (ap2 && r2 != null && r2.aprobadaTareas));
                if (!(ap2 && r2 != null && r2.aprobadaTareas)) { fallos++; sb.AppendLine("   FALLO: la aprobación para tareas no quedó guardada aparte"); }

                // 6. Honestidad: un archivo que no es un video no puede terminar en receta.
                string basura = Path.Combine(Carpeta, "prueba-aprender", "basura.mp4");
                try { Directory.CreateDirectory(Path.GetDirectoryName(basura)); } catch { }
                File.WriteAllText(basura, "esto no es un video", new UTF8Encoding(false));
                int antes = Recetario.Todas().Count;
                string resBasura = AprenderDeVideo(basura, "basura", "local", 4);
                int despues = Recetario.Todas().Count;
                sb.AppendLine("6.1 con un archivo que no es video: " + resBasura);
                sb.AppendLine("6.2 recetas antes/después: " + antes + "/" + despues);
                if (despues != antes) { fallos++; sb.AppendLine("   FALLO: guardó una receta de un archivo que no es un video"); }
                if (resBasura.IndexOf("cuadros") < 0 && resBasura.IndexOf("video") < 0) { fallos++; sb.AppendLine("   FALLO: no dijo que no pudo con el video"); }
            }
            catch (Exception e)
            {
                fallos++;
                sb.AppendLine("EXCEPCION: " + e.ToString());
            }
            finally
            {
                try
                {
                    if (respaldo != null) File.WriteAllText(recetas, respaldo, new UTF8Encoding(false));
                    else if (File.Exists(recetas)) File.Delete(recetas);
                }
                catch { }
            }
            sb.AppendLine(fallos == 0 ? (avisos == 0 ? "APRENDER OK" : "APRENDER OK con avisos") : "APRENDER FALLO");
            try { File.WriteAllText(archivo, sb.ToString(), new UTF8Encoding(false)); } catch { }
            try { Escribir(sb.ToString()); } catch { }
            return fallos > 0 ? 1 : (avisos > 0 ? 2 : 0);
        }

        static CuadroAprendido Cuadro(string accion, string dato, string que, string motivo)
        {
            CuadroAprendido c = new CuadroAprendido();
            c.accion = accion;
            c.que = que;
            c.motivo = motivo;
            c.campos = new Dictionary<string, object>();
            if (accion == "abrir") c.campos["app"] = dato;
            else if (accion == "uia_escribir") c.campos["texto"] = dato;
            else if (accion == "uia_pulsar") c.campos["nombre"] = dato;
            return c;
        }

        static void PintarCuadro(string destino, string texto)
        {
            using (Bitmap b = new Bitmap(640, 400))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.White);
                    using (Font f = new Font("Arial", 28))
                        g.DrawString(texto, f, Brushes.Black, new PointF(40, 180));
                }
                b.Save(destino, ImageFormat.Png);
            }
        }
    }
}
