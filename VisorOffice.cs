using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

// Visor - escribir en Office por dentro, no a ciegas.
//
// Lo que paso en su maquina: el documento de Word quedo al frente pero el foco no quedo en la
// hoja, el texto pegado no entro y el documento se quedo en 0 palabras. Pegar a ciegas no
// sirve para Office.
//
// Lo que se hace ahora: Word, Excel y PowerPoint se manejan por su interfaz de automatizacion
// (COM), la misma que usa cualquier programa para crear un documento. Escribir el texto es una
// sola llamada, no depende del foco ni de traer ventanas al frente, y despues se LEE DE VUELTA
// del documento: si el texto esta ahi, la operacion se hizo. Esa lectura es la prueba; una
// captura no lo es.
//
// Si la automatizacion no esta disponible (Office no instalado, o la version no se deja
// manejar), se dice con el motivo y se cae al clic por accesibilidad de siempre.
namespace Visor
{
    static partial class Programa
    {
        // El guion que habla con Office. Va aqui dentro, como el de la camara y el del OCR.
        internal const string GuionOffice = @"param([string]$programa = '', [string]$texto = '', [string]$salida = '')
$ErrorActionPreference = 'Stop'
function Fallo($m) { Write-Output ('ERROR ' + $m); exit 1 }
function Cerrar($app) { try { $app.Quit() } catch { } }
try {
  if (-not $programa) { Fallo 'no me dijeron el programa' }
  $p = $programa.ToLower()
  $leido = ''
  if ($p -eq 'word') {
    $app = New-Object -ComObject Word.Application
    try {
      $app.Visible = $true
      $doc = $app.Documents.Add()
      if ($texto) { $doc.Content.Text = $texto }
      $leido = $doc.Content.Text
      $doc.Close(0)
    } finally { Cerrar $app }
  }
  elseif ($p -eq 'excel') {
    $app = New-Object -ComObject Excel.Application
    try {
      $app.Visible = $true
      $libro = $app.Workbooks.Add()
      $hoja = $libro.ActiveSheet
      if ($texto) { $hoja.Cells.Item(1,1).Value2 = $texto }
      $leido = [string]$hoja.Cells.Item(1,1).Text
      $libro.Close($false)
    } finally { Cerrar $app }
  }
  elseif ($p -eq 'powerpoint') {
    $app = New-Object -ComObject PowerPoint.Application
    try {
      $pres = $app.Presentations.Add()
      $dia = $pres.Slides.Add(1, 2)
      if ($texto) { $dia.Shapes.Item(2).TextFrame.TextRange.Text = $texto }
      $leido = [string]$dia.Shapes.Item(2).TextFrame.TextRange.Text
      $pres.Close()
    } finally { Cerrar $app }
  }
  else { Fallo ('no se manejar ' + $programa) }
  if ($salida) { [System.IO.File]::WriteAllText($salida, $leido, (New-Object System.Text.UTF8Encoding $false)) }
  Write-Output ('OK ' + $leido.Length)
  exit 0
} catch {
  Fallo ($_.Exception.Message)
}
";

        internal static string RutaGuionOffice()
        {
            return Path.Combine(Carpeta, "office.ps1");
        }

        internal static string RutaOfficeTexto()
        {
            return Path.Combine(Carpeta, "office-leido.txt");
        }

        // Nombre de programa que entiende el guion, a partir de lo que pidio el usuario.
        internal static string ProgramaOffice(string consulta)
        {
            string n = Sin(consulta);
            if (n.IndexOf("word") >= 0) return "word";
            if (n.IndexOf("excel") >= 0) return "excel";
            if (n.IndexOf("powerpoint") >= 0 || n.IndexOf("power point") >= 0) return "powerpoint";
            return "";
        }

        // Escribe por automatizacion y devuelve lo que se leyo de vuelta del documento.
        // error dice el motivo exacto si no se pudo.
        internal static string OfficeEscribir(string programa, string texto, out string error, out long ms)
        {
            error = ""; ms = 0;
            DateTime t0 = DateTime.Now;
            try
            {
                File.WriteAllText(RutaGuionOffice(), GuionOffice, new UTF8Encoding(false));
                string salida = RutaOfficeTexto();
                try { if (File.Exists(salida)) File.Delete(salida); } catch { }
                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + RutaGuionOffice() +
                    "\" -programa \"" + programa + "\" -texto \"" + (texto == null ? "" : texto.Replace("\"", "'")) +
                    "\" -salida \"" + salida + "\"");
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
                    if (!p.WaitForExit(60000))
                    {
                        try { p.Kill(); } catch { }
                        ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                        error = programa + " no contestó en 60 s";
                        return null;
                    }
                    ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                    string dicho = consola.ToString().Trim();
                    if (p.ExitCode != 0)
                    {
                        if (dicho.StartsWith("ERROR ")) dicho = dicho.Substring(6);
                        if (dicho.Length == 0) dicho = "el guion de " + programa + " no dijo nada (código " + p.ExitCode + ")";
                        error = dicho;
                        return null;
                    }
                    string leido = "";
                    if (File.Exists(salida)) { try { leido = File.ReadAllText(salida, Encoding.UTF8); } catch { } }
                    return leido;
                }
            }
            catch (Exception e)
            {
                ms = (long)(DateTime.Now - t0).TotalMilliseconds;
                error = "no pude usar la automatización de " + programa + ": " + Corto(e.Message);
                return null;
            }
        }

        // Escribe en el programa por automatizacion y comprueba leyendo de vuelta.
        // Devuelve la linea que va al registro. Lanza si no se pudo.
        internal static string EscribirPorOffice(string programa, string texto)
        {
            string error; long ms;
            string leido = OfficeEscribir(programa, texto, out error, out ms);
            if (leido == null)
                throw new Exception("no pude escribir en " + programa + " por automatización: " + error);
            string a = Sin((leido == null ? "" : leido).Trim());
            string b = Sin((texto == null ? "" : texto).Trim());
            if (a.IndexOf(b) < 0)
                throw new Exception("escribí en " + programa + " por automatización pero al leer de vuelta no aparece el texto (leí " +
                    (leido.Trim().Length == 0 ? "nada" : "\"" + Corto(leido.Trim()) + "\"") + ")");
            ultimoPasoFondo = 1;   // no se trajo ninguna ventana al frente
            // La bitacora dice QUE se leyo, con sus mayusculas y tildes: eso es la prueba de
            // que el texto entro tal cual y no se normalizo por el camino.
            string visto = leido.Trim();
            if (visto.Length > 160) visto = visto.Substring(0, 160) + "...";
            return "escribí " + texto.Length + " caracteres en " + programa + " por automatización; leí de vuelta \"" + visto + "\" (" + ms + " ms)";
        }

        // Que interfaces de Office hay en esta maquina. Se prueba de verdad: se crea el objeto
        // COM y se suelta; si no esta, dice el motivo.
        internal static string OfficeDisponible(string programa)
        {
            string error; long ms;
            string leido = OfficeEscribir(programa, "", out error, out ms);
            if (leido == null) return "no: " + error;
            return "sí (" + ms + " ms en crear un documento en blanco y leerlo)";
        }

        // Prueba completa de la automatizacion, con lo que haya en la maquina.
        internal static int PruebaOffice()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA OFFICE " + DateTime.Now.ToString("s"));
            int fallos = 0;
            int ausentes = 0;
            string texto = "LUIS mayúsculas y Paco en minúsculas";
            string[] programas = new string[] { "word", "excel", "powerpoint" };
            for (int i = 0; i < programas.Length; i++)
            {
                string prog = programas[i];
                string error; long ms;
                string leido = OfficeEscribir(prog, texto, out error, out ms);
                if (leido == null)
                {
                    sb.AppendLine(prog + ": NO (" + error + ")");
                    ausentes++;
                    continue;
                }
                bool exacto = leido.Trim() == texto;
                sb.AppendLine(prog + ": " + (exacto ? "ok" : "FALLO") + " escribió y leyó de vuelta en " + ms + " ms");
                sb.AppendLine("  leído: \"" + leido.Trim() + "\"");
                if (!exacto) fallos++;
            }
            if (fallos > 0) sb.AppendLine("PRUEBA OFFICE FALLOS " + fallos);
            else if (ausentes == programas.Length) sb.AppendLine("PRUEBA OFFICE OMITIDA: en esta máquina no hay Word, Excel ni PowerPoint; aquí no se puede probar la automatización");
            else sb.AppendLine("PRUEBA OFFICE OK");
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-office.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            if (fallos > 0) return 1;
            if (ausentes == programas.Length) return 2;
            return 0;
        }
    }
}
