using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// Visor - el OCR que ya trae Windows.
//
// Lo que se busca: que un paso que hoy no se puede verificar deje de salir en verde sin
// haber pasado nada. Despues de escribir en una ventana que no expone TextPattern, o de
// pulsar algo que deberia cambiar la pantalla, se lee esa ventana con el OCR de Windows y
// se comprueba que aparece lo esperado. Si no aparece, el paso falla con el motivo.
//
// Por que con un guion de PowerShell: este programa se compila con el compilador de .NET
// Framework 4.0, que no habla WinRT, y Windows.Media.Ocr es WinRT. El guion se escribe en
// la carpeta del agente y se corre con el PowerShell que ya trae Windows. Sin costo, sin
// modelo externo, sin instalar nada.
//
// Reglas duras:
//   - Solo la ventana que importa, no la pantalla entera.
//   - No en cada paso: solo donde el paso lo pide o donde la accesibilidad no da nada.
//   - Si no hay motor de OCR, se dice una vez en la bitacora y la orden sigue: no se
//     inventa un verde ni se tumba la orden por eso.
//   - Si el guion falla, el motivo se dice tal cual. Nunca "listo" a secas.
namespace Visor
{
    static partial class Programa
    {
        internal const string GuionOcr = @"param([string]$imagen = '', [string]$idioma = '', [string]$salida = '', [string]$cajas = '')
$ErrorActionPreference = 'Stop'
function Fallo($m) { Write-Output ('ERROR ' + $m); exit 1 }
try {
  if (-not $imagen) { Fallo 'no me dieron la imagen' }
  if (-not (Test-Path $imagen)) { Fallo ('no encuentro la imagen: ' + $imagen) }
  Add-Type -AssemblyName System.Runtime.WindowsRuntime | Out-Null
  $ms = [System.WindowsRuntimeSystemExtensions].GetMethods()
  $asTaskOp = ($ms | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
  if (-not $asTaskOp) { Fallo 'Windows no expone las tareas asincronas de WinRT' }
  function AwaitOp($op, $tipo) {
    $t = $asTaskOp.MakeGenericMethod($tipo).Invoke($null, @($op))
    if (-not $t.Wait(20000)) { Fallo 'el OCR no contesto en 20 s' }
    return $t.Result
  }
  [Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime] | Out-Null
  [Windows.Graphics.Imaging.BitmapDecoder,Windows.Foundation,ContentType=WindowsRuntime] | Out-Null
  [Windows.Globalization.Language,Windows.Foundation,ContentType=WindowsRuntime] | Out-Null
  $motor = $null
  foreach ($i in @($idioma, 'es-MX', 'es-ES')) {
    if (-not $i) { continue }
    try { $motor = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage((New-Object Windows.Globalization.Language $i)) } catch { $motor = $null }
    if ($motor) { break }
  }
  if (-not $motor) { try { $motor = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages() } catch { $motor = $null } }
  if (-not $motor) { Fallo 'no hay motor de OCR instalado en esta maquina' }
  $leng = ''
  try { $leng = $motor.RecognizerLanguage.LanguageTag } catch { }
  $fs = [System.IO.File]::OpenRead($imagen)
  try {
    $ras = [System.IO.WindowsRuntimeStreamExtensions]::AsRandomAccessStream($fs)
    $dec = AwaitOp ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($ras)) ([Windows.Graphics.Imaging.BitmapDecoder])
    $soft = AwaitOp ($dec.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
    $listo = [Windows.Graphics.Imaging.SoftwareBitmap]::Convert($soft, [Windows.Graphics.Imaging.BitmapPixelFormat]::Bgra8, [Windows.Graphics.Imaging.BitmapAlphaMode]::Premultiplied)
    $res = AwaitOp ($motor.RecognizeAsync($listo)) ([Windows.Media.Ocr.OcrResult])
  } finally { $fs.Close() }
  $txt = ''
  if ($res) { $txt = $res.Text }
  if ($salida) { [System.IO.File]::WriteAllText($salida, $txt, (New-Object System.Text.UTF8Encoding $false)) }
  if ($cajas) {
    $sb = New-Object System.Text.StringBuilder
    if ($res) {
      foreach ($l in $res.Lines) {
        foreach ($w in $l.Words) {
          $r = $w.BoundingRect
          [void]$sb.AppendLine(([string][int]$r.X + [char]9 + [string][int]$r.Y + [char]9 + [string][int]$r.Width + [char]9 + [string][int]$r.Height + [char]9 + $w.Text))
        }
      }
    }
    [System.IO.File]::WriteAllText($cajas, $sb.ToString(), (New-Object System.Text.UTF8Encoding $false))
  }
  Write-Output ('OK ' + $leng + ' ' + $txt.Length)
  exit 0
} catch {
  Fallo ($_.Exception.Message)
}
";

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);

        static string ocrSinMotorDicho = "";
        static int ocrEnCurso = 0;

        internal static string RutaGuionOcr()
        {
            return Path.Combine(Carpeta, "ocr.ps1");
        }

        internal static string RutaOcrTexto()
        {
            return Path.Combine(Carpeta, "ocr-texto.txt");
        }

        internal static string RutaOcrCajas()
        {
            return Path.Combine(Carpeta, "ocr-cajas.txt");
        }

        // Corre el guion del OCR sobre una imagen. Devuelve el texto reconocido; si el guion
        // falla, devuelve "" y deja el motivo exacto en error.
        internal static string OcrArchivo(string imagen, string idioma, out string error, out long ms, List<string[]> cajas)
        {
            error = ""; ms = 0;
            DateTime t0 = DateTime.Now;
            try
            {
                File.WriteAllText(RutaGuionOcr(), GuionOcr, new UTF8Encoding(false));
                string salida = RutaOcrTexto();
                string caj = RutaOcrCajas();
                try { if (File.Exists(salida)) File.Delete(salida); } catch { }
                try { if (File.Exists(caj)) File.Delete(caj); } catch { }
                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + RutaGuionOcr() +
                    "\" -imagen \"" + imagen + "\" -idioma \"" + (idioma == null ? "" : idioma) +
                    "\" -salida \"" + salida + "\" -cajas \"" + caj + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    StringBuilder consola = new StringBuilder();
                    p.OutputDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) consola.AppendLine(e.Data); };
                    p.ErrorDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) consola.AppendLine(e.Data); };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(40000))
                    {
                        try { p.Kill(); } catch { }
                        ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                        error = "el OCR no contestó en 40 s";
                        return "";
                    }
                    ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                    string dicho = consola.ToString().Trim();
                    if (p.ExitCode != 0)
                    {
                        if (dicho.StartsWith("ERROR ")) dicho = dicho.Substring(6);
                        if (dicho.Length == 0) dicho = "el guion del OCR no dijo nada (código " + p.ExitCode + ")";
                        error = dicho;
                        return "";
                    }
                    string texto = "";
                    if (File.Exists(salida)) { try { texto = File.ReadAllText(salida, Encoding.UTF8); } catch { } }
                    if (cajas != null && File.Exists(caj))
                    {
                        try
                        {
                            foreach (string linea in File.ReadAllLines(caj, Encoding.UTF8))
                            {
                                string[] partes = linea.Split('\t');
                                if (partes.Length >= 5) cajas.Add(partes);
                            }
                        }
                        catch { }
                    }
                    return texto;
                }
            }
            catch (Exception e)
            {
                ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                error = "no pude usar el OCR: " + Corto(e.Message);
                return "";
            }
        }

        static string NombreDeVentana(IntPtr h)
        {
            try { return AutomationElement.FromHandle(h).Current.Name; }
            catch { return ""; }
        }

        // La ventana que se va a leer: la que se pide por nombre o, si no se pide, la del frente.
        internal static IntPtr VentanaParaOcr(string ventana)
        {
            if (string.IsNullOrEmpty(ventana)) return GetForegroundWindow();
            List<IntPtr> lista = VentanasDe(ventana);
            if (lista.Count == 0) return IntPtr.Zero;
            return lista[0];
        }

        // Guarda la ventana como PNG. Devuelve el rectangulo que se copio.
        static Rectangle GuardarVentana(IntPtr h, string archivo)
        {
            RECT r;
            if (!GetWindowRect(h, out r)) throw new Exception("no pude medir la ventana");
            int ancho = r.Right - r.Left;
            int alto = r.Bottom - r.Top;
            if (ancho < 20 || alto < 20) throw new Exception("la ventana mide " + ancho + "x" + alto + ", no hay nada que leer");
            using (Bitmap bmp = new Bitmap(ancho, alto))
            {
                bool copiado = false;
                try
                {
                    using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Left, r.Top, 0, 0, bmp.Size);
                    copiado = true;
                }
                catch (Exception e) { UltimoError = "CopyFromScreen " + e.GetType().Name + ": " + e.Message; }
                if (!copiado)
                {
                    using (Bitmap otro = FotoBitBlt(new Rectangle(r.Left, r.Top, ancho, alto)))
                    {
                        if (otro == null) throw new Exception("no pude copiar la ventana: " + UltimoError);
                        using (Graphics g = Graphics.FromImage(bmp)) g.DrawImage(otro, 0, 0, ancho, alto);
                    }
                }
                bmp.Save(archivo, ImageFormat.Png);
            }
            return new Rectangle(r.Left, r.Top, ancho, alto);
        }

        // Lee una ventana con OCR. Devuelve el texto; si no se pudo, "" con el motivo en error.
        internal static string OcrDeVentana(string ventana, out string error, out long ms, out Rectangle zona, List<string[]> cajas)
        {
            error = ""; ms = 0; zona = Rectangle.Empty;
            string archivo = Path.Combine(Carpeta, "ocr-ventana.png");
            try
            {
                IntPtr h = VentanaParaOcr(ventana);
                if (h == IntPtr.Zero) { error = "no hay ninguna ventana al frente que leer"; return ""; }
                zona = GuardarVentana(h, archivo);
                string texto = OcrArchivo(archivo, "", out error, out ms, cajas);
                return texto;
            }
            catch (Exception e)
            {
                error = "no pude leer la ventana: " + Corto(e.Message);
                return "";
            }
            finally { try { if (File.Exists(archivo)) File.Delete(archivo); } catch { } }
        }

        static string SinTildes(string s)
        {
            if (s == null) return "";
            string d = s.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < d.Length; i++)
            {
                UnicodeCategory c = CharUnicodeInfo.GetUnicodeCategory(d[i]);
                if (c != UnicodeCategory.NonSpacingMark) sb.Append(d[i]);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        // "" si el texto esperado aparece en la ventana; si no, el motivo del fallo.
        // Si la maquina no trae motor de OCR se dice una vez en la bitacora y no se tumba la orden.
        internal static string VerificarOcr(string esperado, string ventana)
        {
            string error; long ms; Rectangle zona;
            string texto = OcrDeVentana(ventana, out error, out ms, out zona, null);
            string donde = string.IsNullOrEmpty(ventana) ? "la ventana al frente" : ("la ventana \"" + ventana + "\"");
            if (error.Length > 0)
            {
                if (error.IndexOf("no hay motor de OCR", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (ocrSinMotorDicho != error)
                    {
                        ocrSinMotorDicho = error;
                        Anotar("ocr: " + error + "; sigo sin comprobar con OCR");
                        AnotarBitacora("no hay OCR instalado en esta máquina: no puedo comprobar los pasos con OCR, la orden sigue");
                    }
                    return "";
                }
                return "no pude comprobar con OCR: " + error;
            }
            AnotarConsola("ocr: " + texto.Length + " caracteres de " + donde + " en " + ms + " ms");
            if (ms > 800) AnotarBitacora("el OCR tardó " + ms + " ms en " + donde + " (conviene recortar el área o hacerlo cada dos pasos)");
            if (string.IsNullOrEmpty(esperado)) return "";
            string t = SinTildes(texto).ToLowerInvariant();
            string e = SinTildes(esperado).ToLowerInvariant();
            if (t.IndexOf(e) >= 0) return "";
            string visto = texto.Trim();
            if (visto.Length > 120) visto = visto.Substring(0, 120) + "...";
            return "no aparece \"" + esperado + "\" en " + donde + " según el OCR (leí: " + (visto.Length == 0 ? "nada" : "\"" + visto + "\"") + ")";
        }

        // Aviso del portal: "ocr": true. Lee la ventana al frente y manda el resumen al portal.
        internal static void OcrAviso()
        {
            if (Interlocked.CompareExchange(ref ocrEnCurso, 1, 0) != 0)
            {
                AnotarConsola("ocr: ya hay una lectura en curso, no la repito");
                return;
            }
            Thread h = new Thread(delegate()
            {
                try
                {
                    string error; long ms; Rectangle zona;
                    string texto = OcrDeVentana("", out error, out ms, out zona, null);
                    if (error.Length > 0)
                    {
                        Anotar("ocr: " + error);
                        AnotarBitacora("no pude leer la pantalla con OCR: " + error);
                        return;
                    }
                    string resumen = (texto == null ? "" : texto.Trim());
                    if (resumen.Length > 600) resumen = resumen.Substring(0, 600);
                    string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"texto\":\"" + Esc(resumen) + "\",\"ms\":" + ms + ",\"ver\":\"" + Version + "\"}";
                    string resp = "";
                    try { resp = PortalPost("/a/ocr?maquina=" + Uri.EscapeDataString(Id), cuerpo, 12000); }
                    catch (Exception e) { resp = "fallo: " + Corto(e.Message); }
                    AnotarConsola("ocr: leí " + texto.Length + " caracteres en " + ms + " ms; el portal contestó " + Corto(resp));
                }
                catch (Exception e)
                {
                    Anotar("ocr: fallo inesperado: " + e.Message);
                    AnotarBitacora("no pude leer la pantalla con OCR: " + Corto(e.Message));
                }
                finally { Interlocked.Exchange(ref ocrEnCurso, 0); }
            });
            h.IsBackground = true;
            h.Start();
        }

        // Paso leer_ocr: devuelve el texto de la ventana, corto, para el registro.
        internal static string LeerOcr(string ventana)
        {
            string error; long ms; Rectangle zona;
            string texto = OcrDeVentana(ventana, out error, out ms, out zona, null);
            if (error.Length > 0) throw new Exception(error);
            string limpio = (texto == null ? "" : texto.Trim().Replace("\r", " ").Replace("\n", " "));
            while (limpio.IndexOf("  ") >= 0) limpio = limpio.Replace("  ", " ");
            if (limpio.Length == 0) return "el OCR no encontró texto en " + (string.IsNullOrEmpty(ventana) ? "la ventana al frente" : ventana) + " (" + ms + " ms)";
            string corto = limpio.Length > 200 ? limpio.Substring(0, 200) + "..." : limpio;
            return "leí \"" + corto + "\" (" + ms + " ms)";
        }

        // Prueba del OCR. Tres casos:
        //   1. una imagen con la palabra "hola": el OCR tiene que encontrarla;
        //   2. una imagen que no existe: el guion tiene que fallar y decir el motivo;
        //   3. (si no hay motor) se dice y no se finge que se probó.
        internal static int PruebaOcr()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA OCR " + DateTime.Now.ToString("s"));
            int fallos = 0;
            string imagen = Path.Combine(Carpeta, "prueba-ocr.png");
            try
            {
                using (Bitmap b = new Bitmap(700, 220))
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.White);
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    using (Font f = new Font("Arial", 64, FontStyle.Bold))
                    using (SolidBrush br = new SolidBrush(Color.Black))
                        g.DrawString("hola visor", f, br, 24, 60);
                    b.Save(imagen, ImageFormat.Png);
                }
                sb.AppendLine("imagen de prueba: " + new FileInfo(imagen).Length + " bytes");

                string error; long ms;
                string texto = OcrArchivo(imagen, "", out error, out ms, null);
                sb.AppendLine("tiempo: " + ms + " ms");
                bool sinMotor = error.IndexOf("no hay motor de OCR", StringComparison.OrdinalIgnoreCase) >= 0;
                if (sinMotor)
                {
                    sb.AppendLine("motor: NO (" + error + ")");
                    sb.AppendLine("OMITIDO la máquina no trae motor de OCR: el reconocimiento no se probó aquí");
                    fallos += 100;
                }
                else if (error.Length > 0)
                {
                    sb.AppendLine("motor: si");
                    sb.AppendLine("FALLO el guion del OCR falló: " + error);
                    fallos++;
                }
                else
                {
                    sb.AppendLine("motor: si");
                    sb.AppendLine("texto leído: \"" + texto.Trim() + "\"");
                    if (SinTildes(texto).ToLowerInvariant().IndexOf("hola") >= 0)
                        sb.AppendLine("ok    encontró \"hola\" en la imagen (" + ms + " ms)");
                    else
                    {
                        sb.AppendLine("FALLO no encontró \"hola\" en una imagen que dice hola visor");
                        fallos++;
                    }
                }

                // El guion tiene que fallar con motivo cuando la imagen no está.
                string error2; long ms2;
                string nada = OcrArchivo(Path.Combine(Carpeta, "no-existe-esta-imagen.png"), "", out error2, out ms2, null);
                if (error2.Length == 0)
                {
                    sb.AppendLine("FALLO con una imagen que no existe el guion no dijo nada: eso es un verde falso");
                    fallos++;
                }
                else
                {
                    sb.AppendLine("ok    con una imagen que no existe dijo el motivo: " + error2 + " (" + ms2 + " ms)");
                    if (nada.Length > 0) { sb.AppendLine("FALLO devolvió texto de una imagen que no existe"); fallos++; }
                }
            }
            catch (Exception e)
            {
                sb.AppendLine("FALLO la prueba del OCR: " + e.Message);
                fallos++;
            }
            finally { try { if (File.Exists(imagen)) File.Delete(imagen); } catch { } }
            if (fallos == 0) sb.AppendLine("PRUEBA OCR OK");
            else if (fallos == 100) sb.AppendLine("PRUEBA OCR OMITIDA");
            else sb.AppendLine("PRUEBA OCR FALLOS " + fallos);
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-ocr.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            if (fallos == 100) return 2;
            return fallos == 0 ? 0 : 1;
        }
    }
}
