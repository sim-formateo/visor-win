using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

// Visor - la camara de la maquina.
//
// Lo que pidio el usuario: poder pedir una foto de la camara de su PC desde el portal.
// Una sola foto por aviso, la camara encendida lo minimo, y nunca sin que el la pida.
//
// Como se hace: el portal manda "camara": true en el sondeo. El agente escribe un guion
// de PowerShell que usa la camara de Windows (Windows.Media.Capture, que es WinRT) y lo
// corre con el PowerShell que ya trae Windows. Se hace asi, y no dentro del ejecutable,
// porque este programa se compila con el compilador de .NET Framework 4.0, que no habla
// WinRT; el guion es el ejecutable auxiliar del que hablamos, sin instalar nada.
//
// Reglas duras:
//   - Solo cuando el aviso viene del portal. Nunca al arrancar, nunca por temporizador.
//   - Un intento por aviso: si Windows niega el permiso o la camara esta ocupada, se
//     reporta una vez y no se reintenta en bucle.
//   - La camara se apaga en cuanto se toma la foto.
namespace Visor
{
    static partial class Programa
    {
        static int fotoEnCurso = 0;

        // El guion que habla con la camara. Va aqui dentro para no tener que instalar
        // ningun archivo aparte; se escribe en la carpeta del agente al usarlo.
        internal const string GuionCamara = @"param([string]$salida = """")
$ErrorActionPreference = ""Stop""
function Fallo($m) { Write-Output (""ERROR "" + $m); exit 1 }
try {
  Add-Type -AssemblyName System.Runtime.WindowsRuntime | Out-Null
  $ms = [System.WindowsRuntimeSystemExtensions].GetMethods()
  $asTaskOp = ($ms | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
  $asTaskAct = ($ms | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction' })[0]
  if (-not $asTaskOp -or -not $asTaskAct) { Fallo 'Windows no expone las tareas asincronas de WinRT' }
  function AwaitOp($op, $tipo) {
    $t = $asTaskOp.MakeGenericMethod($tipo).Invoke($null, @($op))
    if (-not $t.Wait(15000)) { Fallo 'la camara no contesto en 15 s' }
    return $t.Result
  }
  function AwaitAct($act) {
    $t = $asTaskAct.Invoke($null, @($act))
    if (-not $t.Wait(15000)) { Fallo 'la camara no contesto en 15 s' }
  }
  [Windows.Media.Capture.MediaCapture,Windows.Media,ContentType=WindowsRuntime] | Out-Null
  [Windows.Media.Capture.MediaCaptureInitializationSettings,Windows.Media,ContentType=WindowsRuntime] | Out-Null
  [Windows.Media.MediaProperties.ImageEncodingProperties,Windows.Media,ContentType=WindowsRuntime] | Out-Null
  [Windows.Storage.Streams.InMemoryRandomAccessStream,Windows.Storage.Streams,ContentType=WindowsRuntime] | Out-Null

  $cam = New-Object Windows.Media.Capture.MediaCapture
  $cfg = New-Object Windows.Media.Capture.MediaCaptureInitializationSettings
  $cfg.StreamingCaptureMode = [Windows.Media.Capture.StreamingCaptureMode]::Photo
  try { AwaitAct ($cam.InitializeAsync($cfg)) }
  catch { Fallo (""no pude abrir la camara: "" + $_.Exception.Message) }

  $props = [Windows.Media.MediaProperties.ImageEncodingProperties]::CreateJpeg()
  try { $props.Width = 1280; $props.Height = 720 } catch { }
  $flujo = New-Object Windows.Storage.Streams.InMemoryRandomAccessStream
  try { AwaitAct ($cam.CapturePhotoToStreamAsync($props, $flujo)) }
  catch {
    try { $cam.Dispose() } catch { }
    Fallo (""no pude tomar la foto: "" + $_.Exception.Message)
  }
  try { $cam.Dispose() } catch { }
  $flujo.Seek(0)
  $net = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($flujo)
  $fs = [System.IO.File]::Create($salida)
  $net.CopyTo($fs)
  $fs.Close()
  $net.Close()
  $flujo.Dispose()
  $tam = (Get-Item $salida).Length
  if ($tam -lt 1000) { Fallo (""la foto salio vacia ("" + $tam + "" bytes)"") }
  Write-Output (""OK "" + $tam)
  exit 0
} catch {
  Fallo ($_.Exception.Message)
}
";

        internal static string RutaGuionCamara()
        {
            return Path.Combine(Carpeta, "camara.ps1");
        }

        // Toma una foto y la deja en el archivo indicado. Devuelve "" o el motivo del fallo.
        internal static string TomarFoto(string destino)
        {
            try
            {
                File.WriteAllText(RutaGuionCamara(), GuionCamara, new UTF8Encoding(false));
                try { if (File.Exists(destino)) File.Delete(destino); } catch { }
                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + RutaGuionCamara() + "\" -salida \"" + destino + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    StringBuilder salida = new StringBuilder();
                    p.OutputDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) salida.AppendLine(e.Data); };
                    p.ErrorDataReceived += delegate(object o, DataReceivedEventArgs e) { if (e.Data != null) salida.AppendLine(e.Data); };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(25000))
                    {
                        try { p.Kill(); } catch { }
                        return "la cámara no contestó en 25 s";
                    }
                    string texto = salida.ToString().Trim();
                    if (File.Exists(destino) && new FileInfo(destino).Length > 1000) return "";
                    if (texto.Length == 0) texto = "el guion de la cámara no dijo nada";
                    if (texto.StartsWith("ERROR ")) texto = texto.Substring(6);
                    return texto;
                }
            }
            catch (Exception e) { return "no pude usar la cámara: " + Corto(e.Message); }
        }

        // Sube la foto al portal.
        internal static bool SubirFoto(string archivo, out string error)
        {
            error = "";
            try
            {
                byte[] datos = File.ReadAllBytes(archivo);
                if (datos.Length == 0) { error = "la foto quedó vacía"; return false; }
                if (datos.Length > 3 * 1024 * 1024) { error = "la foto pasa de 3 MB (" + datos.Length + " bytes)"; return false; }
                string url = Servidor + "/a/camara?maquina=" + Uri.EscapeDataString(Id);
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                PonerToken(req);
                req.Method = "POST";
                req.ContentType = "image/jpeg";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 40000;
                req.ReadWriteTimeout = 40000;
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                using (System.Net.HttpWebResponse r = (System.Net.HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string cuerpo = sr.ReadToEnd();
                    AnotarConsola("camara: el portal contesto " + Corto(cuerpo));
                }
                return true;
            }
            catch (Exception e) { error = "no pude subir la foto: " + Corto(e.Message); return false; }
        }

        internal static void AnotarBitacora(string linea)
        {
            try
            {
                string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"linea\":\"" + Esc(linea) + "\"}";
                PortalPost("/a/log", cuerpo, 8000);
            }
            catch { }
        }

        // Un aviso del portal: una foto, un intento, y se apaga la camara.
        internal static void PedirFoto()
        {
            if (Interlocked.CompareExchange(ref fotoEnCurso, 1, 0) != 0)
            {
                AnotarConsola("camara: ya hay una foto en curso, no la repito");
                return;
            }
            Thread h = new Thread(delegate()
            {
                try
                {
                    if (!HayPantalla()) { /* la camara no depende de la pantalla; se intenta igual */ }
                    string destino = Path.Combine(Carpeta, "camara-" + DateTime.Now.ToString("HHmmss") + ".jpg");
                    AnotarConsola("camara: el portal pidió una foto; la tomo");
                    string fallo = TomarFoto(destino);
                    if (fallo.Length > 0)
                    {
                        Anotar("camara: " + fallo);
                        AnotarBitacora("no pude usar la cámara: " + fallo);
                        try { if (File.Exists(destino)) File.Delete(destino); } catch { }
                        return;
                    }
                    string error = "";
                    if (!SubirFoto(destino, out error))
                    {
                        Anotar("camara: " + error);
                        AnotarBitacora("tomé la foto pero " + error);
                        return;
                    }
                    AnotarConsola("camara: foto enviada al portal");
                }
                catch (Exception e)
                {
                    Anotar("camara: fallo inesperado: " + e.Message);
                    AnotarBitacora("no pude usar la cámara: " + Corto(e.Message));
                }
                finally { Interlocked.Exchange(ref fotoEnCurso, 0); }
            });
            h.IsBackground = true;
            h.Start();
        }

        // Prueba sin cámara: comprueba el camino completo (guion escrito, PowerShell corre,
        // sale una foto o un motivo claro) y no se queda colgada si no hay cámara.
        internal static int PruebaCamara()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA CAMARA " + DateTime.Now.ToString("s"));
            int fallos = 0;
            try
            {
                string destino = Path.Combine(Carpeta, "prueba-camara.jpg");
                DateTime t0 = DateTime.Now;
                string fallo = TomarFoto(destino);
                long ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                bool hay = File.Exists(destino) && new FileInfo(destino).Length > 1000;
                sb.AppendLine("guion escrito: " + (File.Exists(RutaGuionCamara()) ? "si" : "NO"));
                sb.AppendLine("tiempo: " + ms + " ms");
                if (fallo.Length == 0 && hay)
                {
                    sb.AppendLine("foto: si, " + new FileInfo(destino).Length + " bytes");
                    sb.AppendLine("ok    hay cámara y la foto se tomó");
                }
                else
                {
                    sb.AppendLine("foto: no (" + fallo + ")");
                    if (fallo.Length == 0) { sb.AppendLine("FALLO dijo que si pero no hay archivo"); fallos++; }
                    else if (ms > 26000) { sb.AppendLine("FALLO el intento se pasó de 26 s: se tiene que cortar solo"); fallos++; }
                    else sb.AppendLine("ok    sin cámara se detuvo solo y dijo el motivo, en " + ms + " ms");
                }
                try { if (File.Exists(destino)) File.Delete(destino); } catch { }
            }
            catch (Exception e) { sb.AppendLine("FALLO la prueba de cámara: " + e.Message); fallos++; }
            sb.AppendLine(fallos == 0 ? "PRUEBA CAMARA OK" : ("PRUEBA CAMARA FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-camara.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }
    }
}
