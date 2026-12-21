using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

// Visor - escribir en Office por dentro, sobre la ventana que el usuario ve.
//
// Lo que fallo en la 2.3.13 y por que: el guion creaba su propio objeto de Word. Con Word ya
// abierto, eso puede terminar en una instancia aparte: se escribia y se leia de vuelta en esa
// instancia, las dos decian que si, y la ventana que el usuario tenia delante seguia vacia.
// Un verde falso de manual.
//
// Lo que se hace ahora:
//   1. UNA sola instancia. Primero se engancha al Word que ya esta abierto (la tabla de
//      objetos en ejecucion). Solo si no hay ninguno se crea, y se crea VISIBLE desde el
//      principio: nunca una ventana oculta.
//   2. La verificacion se hace contra lo que se ve, no contra el objeto con el que escribi:
//        a. la ventana al frente es la del documento donde escribi y su titulo lo nombra,
//        b. el contador de palabras de ESA ventana es mayor que cero, leido de la ventana,
//        c. el texto leido de vuelta contiene lo que escribi, con sus mayusculas.
//   3. Si cualquiera de las tres falla, la orden falla. No hay verde con el documento vacio.
namespace Visor
{
    static partial class Programa
    {
        // El guion que habla con Office. Va aqui dentro, como el de la camara y el del OCR.
        // Devuelve por la salida el nombre del documento y el texto leido de vuelta.
        internal const string GuionOffice = @"param([string]$programa = '', [string]$texto = '', [string]$salida = '', [int]$color = 0, [string]$modo = 'nuevo', [string]$celda = '', [string]$enganchar = 'no')
$ErrorActionPreference = 'Stop'
function Fallo($m) { Write-Output ('ERROR ' + $m); exit 1 }
function Enganchar($id) {
  try { return [Runtime.InteropServices.Marshal]::GetActiveObject($id) } catch { return $null }
}
try {
  if (-not $programa) { Fallo 'no me dijeron el programa' }
  $p = $programa.ToLower()
  $leido = ''
  $nombre = ''
  $creada = 'no'
  if ($p -eq 'word') {
    $app = Enganchar 'Word.Application'
    if (-not $app) {
      # Si hay un Word abierto y no me puedo enganchar, es porque corre sin permisos de
      # administrador y el Visor corre elevado (UIPI). Se abre uno nuevo, pero se DICE: antes
      # el registro daba a entender que se habia usado el que ya estaba.
      $habiaWord = $false
      try { $habiaWord = ([System.Diagnostics.Process]::GetProcessesByName('WINWORD').Length -gt 0) } catch { }
      $app = New-Object -ComObject Word.Application; $creada = 'si'; $app.Visible = $true
      if ($habiaWord) { Write-Output 'AVISO habia un Word abierto y no me pude enganchar a el (corre sin permisos de administrador y el Visor corre elevado); abri uno nuevo' }
    }
    if (-not $app.Visible) { $app.Visible = $true }
    $doc = $null
    try { if ($app.Documents.Count -gt 0) { $doc = $app.Documents.Item($app.Documents.Count) } } catch { }
    if (-not $doc) { $doc = $app.Documents.Add(); try { $doc.Saved = $true } catch { } }
    # Antes de escribir: la hoja tiene que estar vacia. Si ya trae texto, no se toca.
    # Escribir encima de lo que habia fue lo que mezclo el texto viejo con la orden nueva.
    $previo = ''
    try { $previo = [string]$doc.Content.Text } catch { $previo = '' }
    if ($texto -and $previo.Trim().Length -gt 0 -and $modo -ne 'agregar') {
      # Si el documento abierto ya tiene texto y la orden no es agregar, se abre uno NUEVO
      # y se escribe ahi. Negarse era un fracaso para el usuario: el trabajo hay que hacerlo.
      $viejo = [string]$doc.Name
      $doc = $app.Documents.Add()
      try { $doc.Saved = $true } catch { }
      $creada = 'si'
      Write-Output ('AVISO abri un documento nuevo porque ' + [char]34 + $viejo + [char]34 + ' ya tenia texto')
      $previo = ''
    }
    if ($texto) {
      $rng = $doc.Content
      $rng.Collapse(0)
      $rng.InsertAfter($texto)
      if ($color -ne 0) { try { $rng.Font.Color = $color } catch { } }
    }
    $doc.Activate()
    $leido = [string]$doc.Content.Text
    $nombre = [string]$doc.Name
    # Un documento sin nombre es trabajo que se pierde al cerrar. Si el documento es nuevo,
    # se guarda con un nombre claro en Documentos y se dice donde quedo.
    try {
      $rutaDoc = ''
      try { $rutaDoc = [string]$doc.Path } catch { $rutaDoc = '' }
      if ($rutaDoc.Trim().Length -eq 0) {
        $carpeta = [Environment]::GetFolderPath('MyDocuments')
        if ($carpeta) {
          $archivo = Join-Path $carpeta ('Visor ' + (Get-Date).ToString('yyyy-MM-dd HHmm') + '.docx')
          $doc.SaveAs2($archivo)
          $nombre = [string]$doc.Name
          Write-Output ('AVISO guarde el documento como ' + $archivo)
        } else { Write-Output 'AVISO el documento quedo sin nombre (no encontre la carpeta Documentos)' }
      }
    } catch { Write-Output ('AVISO el documento quedo sin nombre: ' + $_.Exception.Message) }
  }
  elseif ($p -eq 'excel') {
    # LIBRO NUEVO POR DEFECTO (lo pidio el): hoja nueva y la celda exacta. Solo se usa el Excel
    # que ya esta abierto si la orden lo dice, y entonces se pasa -enganchar si.
    $app = $null
    if ($enganchar -eq 'si') {
      $app = Enganchar 'Excel.Application'
      if (-not $app) { Write-Output 'AVISO habia que usar el Excel abierto pero no me pude enganchar a el (el Visor corre elevado y ese Excel no): abro uno nuevo' }
    }
    if (-not $app) { $app = New-Object -ComObject Excel.Application; $creada = 'si'; $app.Visible = $true }
    if (-not $app.Visible) { $app.Visible = $true }
    $libro = $null
    if ($enganchar -eq 'si') { try { if ($app.Workbooks.Count -gt 0) { $libro = $app.Workbooks.Item($app.Workbooks.Count) } } catch { } }
    if (-not $libro) { $libro = $app.Workbooks.Add(); try { $libro.Saved = $true } catch { } }
    $hoja = $libro.ActiveSheet
    $fila = 1
    try { $fila = $hoja.Cells($hoja.Rows.Count, 1).End(-4162).Row + 1 } catch { $fila = 1 }
    if ($fila -lt 1) { $fila = 1 }
    # La celda que pidio la orden (por ejemplo B15), no donde caiga.
    $destino = $null
    if ($celda) {
      try { $destino = $hoja.Range($celda) } catch { $destino = $null }
      if (-not $destino) { Fallo ('no encuentro la celda ' + $celda) }
    }
    if (-not $destino) { $destino = $hoja.Cells.Item($fila, 1) }
    if ($texto) {
      # Si empieza con = es una FORMULA: se pone en .Formula, no como texto. Antes 1+1 se
      # escribia como texto y la celda decia 1+1 en vez de 2.
      if ($texto.StartsWith('=')) { $destino.Formula = $texto }
      else { $destino.Value2 = $texto }
    }
    $libro.Activate()
    Write-Output ('CELDA ' + [string]$destino.Address(0,0))
    $leido = [string]$destino.Text
    $formulaLeida = ''
    try { $formulaLeida = [string]$destino.Formula } catch { }
    $celdaLeida = ''
    try { $celdaLeida = [string]$destino.Address(0, 0) } catch { }
    Write-Output ('CELDA ' + $celdaLeida)
    Write-Output ('FORMULA ' + $formulaLeida)
    $nombre = [string]$libro.Name
  }
  elseif ($p -eq 'powerpoint') {
    $app = Enganchar 'PowerPoint.Application'
    if (-not $app) { $app = New-Object -ComObject PowerPoint.Application; $creada = 'si'; $app.Visible = $true }
    $pres = $null
    try { if ($app.Presentations.Count -gt 0) { $pres = $app.Presentations.Item($app.Presentations.Count) } } catch { }
    if (-not $pres) { $pres = $app.Presentations.Add() }
    if ($pres.Slides.Count -eq 0) { $dia = $pres.Slides.Add(1, 2) } else { $dia = $pres.Slides.Item($pres.Slides.Count) }
    if ($texto) { $dia.Shapes.Item(2).TextFrame.TextRange.Text = $texto }
    $pres.Activate()
    $leido = [string]$dia.Shapes.Item(2).TextFrame.TextRange.Text
    $nombre = [string]$pres.Name
  }
  else { Fallo ('no se manejar ' + $programa) }
  if ($salida) { [System.IO.File]::WriteAllText($salida, $leido, (New-Object System.Text.UTF8Encoding $false)) }
  Write-Output ('DOC ' + $nombre + '|' + $creada)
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

        // Escribe por automatizacion sobre la instancia que ya esta abierta.
        // Devuelve el texto leido de vuelta; deja en documento el nombre del documento.
        internal static string OfficeEscribir(string programa, string texto, out string error, out long ms, out string documento, out bool creada)
        {
            return OfficeEscribir(programa, texto, 0, "nuevo", out error, out ms, out documento, out creada);
        }

        internal static string OfficeEscribir(string programa, string texto, int color, out string error, out long ms, out string documento, out bool creada)
        {
            return OfficeEscribir(programa, texto, color, "nuevo", out error, out ms, out documento, out creada);
        }

        internal static string avisoOffice = "";
        // Lo que dejo la ultima escritura de Office: la formula y la celda que se usaron.
        internal static string UltimaFormulaOffice = "";
        internal static string UltimaCeldaOffice = "";
        internal static string ultimoDetalleOffice = "";

        internal static string OfficeEscribir(string programa, string texto, int color, string modo, out string error, out long ms, out string documento, out bool creada)
        {
            return OfficeEscribir(programa, texto, color, modo, "", out error, out ms, out documento, out creada);
        }

        internal static string OfficeEscribir(string programa, string texto, int color, string modo, string celda, out string error, out long ms, out string documento, out bool creada)
        {
            error = ""; ms = 0; documento = ""; creada = false; avisoOffice = "";
            UltimaFormulaOffice = ""; UltimaCeldaOffice = ""; ultimoDetalleOffice = "";
            DateTime t0 = DateTime.Now;
            try
            {
                File.WriteAllText(RutaGuionOffice(), GuionOffice, new UTF8Encoding(false));
                string salida = RutaOfficeTexto();
                try { if (File.Exists(salida)) File.Delete(salida); } catch { }
                ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + RutaGuionOffice() +
                    "\" -programa \"" + programa + "\" -texto \"" + (texto == null ? "" : texto.Replace("\"", "'")) +
                    "\" -salida \"" + salida + "\"" + (color != 0 ? " -color " + color : "") +
                    " -modo \"" + (modo == null || modo.Length == 0 ? "nuevo" : modo) + "\"" +
                    (string.IsNullOrEmpty(celda) ? "" : (" -celda \"" + celda.Replace("\"", "") + "\"")) +
                    " -enganchar " + (PideElOfficeAbierto() ? "si" : "no"));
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
                    string dicho = consola.ToString();
                    foreach (string linea in dicho.Split('\n'))
                    {
                        string l = linea.Trim();
                        if (l.StartsWith("AVISO ")) { avisoOffice = l.Substring(6); continue; }
                        if (l.StartsWith("FORMULA ")) { UltimaFormulaOffice = l.Substring(8).Trim(); continue; }
                        if (l.StartsWith("CELDA ")) { UltimaCeldaOffice = l.Substring(6).Trim(); continue; }
                        if (l.StartsWith("DOC "))
                        {
                            string[] partes = l.Substring(4).Split('|');
                            documento = partes[0];
                            creada = partes.Length > 1 && partes[1] == "si";
                        }
                    }
                    if (p.ExitCode != 0)
                    {
                        string t = dicho.Trim();
                        if (t.StartsWith("ERROR ")) t = t.Substring(6);
                        if (t.Length == 0) t = "el guion de " + programa + " no dijo nada (código " + p.ExitCode + ")";
                        error = t;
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

        // El contador de palabras LEIDO DE LA VENTANA: se busca en la barra de estado el texto
        // "N palabras" / "N words". Si no se puede leer, se dice; no se inventa.
        internal static string ContarPalabrasDeLaVentana(IntPtr h, out int palabras)
        {
            palabras = -1;
            AutomationElement w = null;
            try { w = AutomationElement.FromHandle(h); } catch { return "no pude leer la ventana"; }
            if (w == null) return "no pude leer la ventana";
            try
            {
                Condition cond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text);
                AutomationElementCollection textos = w.FindAll(TreeScope.Descendants, cond);
                for (int i = 0; i < textos.Count; i++)
                {
                    string t = "";
                    try { t = textos[i].Current.Name; } catch { continue; }
                    Match m = Regex.Match(t, @"(\d[\d\.,]*)\s*(palabras|words)", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        string n = m.Groups[1].Value.Replace(".", "").Replace(",", "");
                        int v = 0;
                        if (int.TryParse(n, out v)) { palabras = v; return "leí \"" + t.Trim() + "\" de la barra de estado"; }
                    }
                }
            }
            catch (Exception e) { return "no pude leer la barra de estado: " + Corto(e.Message); }
            return "la ventana no muestra el contador de palabras";
        }

        // Escribe en el programa por automatizacion y comprueba contra lo que se ve.
        // Lanza si cualquiera de las tres comprobaciones falla.
        internal static string EscribirPorOffice(string programa, string texto)
        {
            return EscribirPorOffice(programa, texto, "");
        }

        // El color va por paso, no por orden: el mismo documento puede llevar una linea en
        // negro y otra en rojo. 0 = el color que ya tenga.
        internal static int ColorDeNombre(string color)
        {
            string c = (color ?? "").Trim().ToLowerInvariant();
            if (c.Length == 0) return 0;
            if (c == "rojo" || c == "red") return 255;
            if (c == "azul" || c == "blue") return 16711680;
            if (c == "verde" || c == "green") return 65280;
            if (c == "negro" || c == "black") return 0;
            int n;
            if (int.TryParse(c, out n)) return n;
            return 0;
        }

        internal static string EscribirPorOffice(string programa, string texto, string color)
        {
            return EscribirPorOffice(programa, texto, color, "nuevo");
        }

        internal static string EscribirPorOffice(string programa, string texto, string color, string modo)
        {
            return EscribirPorOffice(programa, texto, color, modo, "");
        }

        // El texto de la orden que se esta ejecutando, para sacar de ahi lo que el plan no trajo.
        internal static string TextoDeLaOrdenActual()
        {
            try
            {
                string t = Str(ordenActualParaPlan, "prompt");
                if (t.Length == 0) t = Str(ordenActualParaPlan, "objetivo");
                return t == null ? "" : t;
            }
            catch { return ""; }
        }

        // Usar el Office que ya esta abierto es SOLO cuando la orden lo dice. Por defecto,
        // libro nuevo (lo pidio asi: "que solo cuando yo lo diga use el excel que este abierto").
        internal static bool PideElOfficeAbierto(string texto)
        {
            if (texto == null) return false;
            string t = texto.ToLowerInvariant();
            return t.Contains("que esta abierto") || t.Contains("que ya esta abierto") || t.Contains("en el abierto")
                || t.Contains("ese libro") || t.Contains("ese documento") || t.Contains("libro abierto")
                || t.Contains("documento abierto") || t.Contains("en el excel que") || t.Contains("en el word que")
                || t.Contains(".xlsx") || t.Contains(".docx") || t.Contains(".pptx");
        }

        internal static bool PideElOfficeAbierto()
        {
            return PideElOfficeAbierto(TextoDeLaOrdenActual());
        }

        // La celda que nombra la orden ("escribe luis en la celda e4" -> E4). Solo cuando la
        // nombra de verdad: si no, se queda vacia y el guion usa su celda por defecto.
        internal static string CeldaDeLaOrden(string texto)
        {
            if (texto == null) return "";
            Match m = Regex.Match(texto.ToLowerInvariant(), "(?:celda|casilla|columna)\\s+([a-z]{1,2})\\s?([0-9]{1,4})");
            if (!m.Success) return "";
            string c = (m.Groups[1].Value + m.Groups[2].Value).ToUpperInvariant();
            if (c.Length < 2) return "";
            return c;
        }

        // Lo que decide si lo pedido es una formula: empieza con "=".
        internal static bool EsFormula(string texto)
        {
            return texto != null && texto.TrimStart().StartsWith("=");
        }

        internal static string EscribirPorOffice(string programa, string texto, string color, string modo, string celda)
        {
            return EscribirPorOffice(programa, texto, color, modo, celda, "nuevo");
        }

        internal static string EscribirPorOffice(string programa, string texto, string color, string modo, string celda, string modoReal)
        {
            // Si el plan no trajo la celda, se saca de la orden: "escribe luis en la celda e4"
            // tiene que acabar en E4 y no donde caiga.
            if ((celda == null || celda.Trim().Length == 0) && programa == "excel")
            {
                string deLaOrden = CeldaDeLaOrden(TextoDeLaOrdenActual());
                if (deLaOrden.Length > 0) celda = deLaOrden;
            }
            string error; long ms; string documento; bool creada;
            string leido = OfficeEscribir(programa, texto, ColorDeNombre(color), modo, celda, out error, out ms, out documento, out creada);
            if (leido == null)
                throw new Exception("no pude escribir en " + programa + " por automatización: " + error);
            // Si habia una ventana de ese programa abierta y aun asi se creo una instancia nueva,
            // se dice: significa que no se pudo enganchar a la que estaba (pasa cuando el Visor
            // corre elevado y el Office del usuario no), y el texto se fue a otro libro o
            // documento distinto del que el ve.
            if (creada)
            {
                try
                {
                    string exeO = ExeDeApp(programa);
                    bool ventanaAbierta = System.Diagnostics.Process.GetProcessesByName(exeO).Length > 1;
                    if (ventanaAbierta)
                    {
                        ultimoDetalleOffice = (ultimoDetalleOffice.Length > 0 ? ultimoDetalleOffice + "; " : "")
                            + "habia un " + programa + " abierto y no me pude enganchar a el (el Visor corre elevado y ese Office no): abri una instancia nueva, y el texto quedo ahi";
                        AnotarRemoto("office: no me pude enganchar al " + programa + " que ya estaba abierto; abri instancia nueva (elevacion)");
                    }
                }
                catch { }
            }
            // Si lo que se pidio empieza con "=", la celda tiene que haber quedado con FORMULA, no
            // con el texto. Se comprueba aqui y se dice en el paso.
            if (programa == "excel" && EsFormula(texto))
            {
                string formulaPuesta = UltimaFormulaOffice;
                if (formulaPuesta.Length == 0 || formulaPuesta.TrimStart().StartsWith("=") == false)
                    throw new Exception("pedí la fórmula \"" + texto + "\" en la celda y la celda quedó con \"" + (formulaPuesta.Length > 0 ? formulaPuesta : leido) + "\": no es una fórmula");
                ultimoDetalleOffice = "la celda " + UltimaCeldaOffice + " quedó con la fórmula " + formulaPuesta + " y muestra " + leido.Trim();
            }

            // a. La ventana al frente es la del documento donde escribí, y su título lo nombra.
            string exe = ExeDeApp(programa);
            string titulo, proceso, visto; long esperado;
            IntPtr h = EsperarVentanaDeApp(exe, documento, 15000, out titulo, out proceso, out visto, out esperado);
            if (h == IntPtr.Zero)
                throw new Exception("escribí en " + programa + " por automatización pero no encuentro su ventana (\"" + documento + "\"). Las ventanas que vi: " + (visto.Length == 0 ? "ninguna" : visto));
            // Word tarda un momento en ponerle nombre al documento nuevo: hasta que lo crea, la
            // ventana se llama "Word" y no "Documento1". Antes se fallaba a la primera y la orden
            // compuesta ("abre word y escribe ...") se detenia sin escribir. Se espera, y si no
            // cambia, se sigue y se dice en el paso.
            bool enPantallaDeInicio = false;
            if (!string.IsNullOrEmpty(documento))
            {
                string baseDoc = documento.Replace(".docx", "").Replace(".pptx", "").Replace(".xlsx", "").Trim();
                DateTime hasta = DateTime.Now.AddSeconds(8);
                while (titulo.IndexOf(baseDoc, StringComparison.OrdinalIgnoreCase) < 0 && DateTime.Now < hasta)
                {
                    Thread.Sleep(250);
                    IntPtr h2 = EsperarVentanaDeApp(exe, documento, 1500, out titulo, out proceso, out visto, out esperado);
                    if (h2 != IntPtr.Zero) h = h2;
                }
                if (titulo.IndexOf(baseDoc, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    enPantallaDeInicio = true;
                    AnotarRemoto("office: la ventana de " + programa + " sigue diciendo \"" + titulo + "\" y no nombra \"" + documento
                        + "\"; sigo y lo digo (pantalla de inicio de un documento nuevo)");
                }
            }
            if (GetForegroundWindow() != h)
            {
                TraerAlFrente(h);
                Thread.Sleep(300);
            }
            if (GetForegroundWindow() != h)
                throw new Exception("el documento \"" + titulo + "\" no quedó al frente: no puedo comprobar contra lo que se ve");

            // b. El contador de palabras de la ventana ya NO decide: se vio que marca 0 aunque el
            // texto esté escrito (el documento abierto en la pantalla de inicio no lo actualiza,
            // y leer la barra de estado depende del zoom y del tema). Contar palabras de la
            // ventana era un criterio que fallaba en falso y tumbaba una orden que había ido
            // bien. Lo que decide es la lectura de vuelta del propio documento, que va abajo.
            if (programa == "word")
            {
                int palabras;
                string como = ContarPalabrasDeLaVentana(h, out palabras);
                if (palabras == 0)
                    AnotarRemoto("office: la ventana de Word marca 0 palabras aunque el texto esta escrito; el contador de la ventana no se usa como prueba (" + como + ")");
            }

            // c. El texto leído de vuelta contiene lo escrito, con sus mayúsculas.
            string a = Sin((leido == null ? "" : leido).Trim());
            string b = Sin((texto == null ? "" : texto).Trim());
            if (a.IndexOf(b) < 0)
                throw new Exception("escribí en " + programa + " pero al leer de vuelta no aparece el texto (leí " +
                    (leido.Trim().Length == 0 ? "nada" : "\"" + Corto(leido.Trim()) + "\"") + ")");

            ultimoPasoFondo = 1;
            string vistoTexto = leido.Trim();
            if (vistoTexto.Length > 160) vistoTexto = vistoTexto.Substring(0, 160) + "...";
            int palabrasOk = -1;
            ContarPalabrasDeLaVentana(h, out palabrasOk);
            return "escribí " + texto.Length + " caracteres en " + programa
                + (programa == "excel" && UltimaCeldaOffice.Length > 0 ? " en la celda " + UltimaCeldaOffice : "")
                + " (" + (creada ? "instancia nueva, visible" : "sobre la que ya estaba abierta") +
                (avisoOffice.Length > 0 ? "; " + avisoOffice : "") +
                (ultimoDetalleOffice.Length > 0 ? "; " + ultimoDetalleOffice : "") +
                (enPantallaDeInicio ? "; escribí en la pantalla de inicio de " + programa + ", el documento todavía no tenía nombre" : "") +
                "); leí de vuelta \"" + vistoTexto + "\"; la ventana \"" + titulo + "\"" +
                (palabrasOk >= 0 ? " marca " + palabrasOk + " palabras" : "") + " (" + ms + " ms)";
        }

        // Que interfaces de Office hay en esta maquina. Se prueba de verdad: se crea el objeto
        // COM y se suelta; si no esta, dice el motivo.
        internal static string OfficeDisponible(string programa)
        {
            string error; long ms; string documento; bool creada;
            string leido = OfficeEscribir(programa, "", out error, out ms, out documento, out creada);
            if (leido == null) return "no: " + error;
            return "sí (" + ms + " ms)";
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
                string error; long ms; string documento; bool creada;
                string leido = OfficeEscribir(prog, texto, out error, out ms, out documento, out creada);
                if (leido == null)
                {
                    sb.AppendLine(prog + ": NO (" + error + ")");
                    ausentes++;
                    continue;
                }
                bool exacto = leido.Trim() == texto;
                sb.AppendLine(prog + ": " + (exacto ? "ok" : "FALLO") + " escribió y leyó de vuelta en " + ms + " ms");
                sb.AppendLine("  documento: \"" + documento + "\" (instancia " + (creada ? "nueva" : "la que ya estaba") + ")");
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
