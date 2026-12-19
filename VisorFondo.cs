using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Automation;

// Visor - trabajar sin traer la ventana al frente.
//
// Lo que se busca: que el Visor deje de secuestrar la maquina. Si el puede seguir escribiendo
// en otra cosa mientras el Visor trabaja, el Visor sirve; si no, es un estorbo.
//
// Orden de intentos, siempre el mismo:
//   1. sin foco: ValuePattern (escribir), Invoke/Toggle/SelectionItem/ExpandCollapse (pulsar).
//   2. sin foco: LegacyIAccessible.DoDefaultAction, para controles viejos.
//   3. solo si no hay manera: traer al frente y usar teclado o raton, como antes.
//
// Reglas duras:
//   - Nunca se mandan teclas ni clics a una ventana que no esta al frente: el texto acabaria
//     en el programa equivocado.
//   - Con el modo "no me muevas la ventana" prendido, un paso que necesita el frente se
//     detiene y lo dice. No lo hace por su cuenta.
//   - Cada paso dice como se hizo: fondo = 1 si no se movio nada, 0 si hubo que traerla.
namespace Visor
{
    static partial class Programa
    {
        // -1 = el paso no toca ventanas; 0 = hubo que traerla al frente; 1 = se hizo de fondo.
        internal static int ultimoPasoFondo = -1;

        // El sondeo puede pedir "fondo": true para esa orden: no mover ventanas.
        internal static bool fondoOrden = false;

        static string RutaAjusteFondo()
        {
            return Path.Combine(Carpeta, "fondo.txt");
        }

        // Ajuste por maquina: "si" o "no". Si no hay archivo, no: se comporta como siempre.
        internal static bool ModoFondo()
        {
            try
            {
                if (!File.Exists(RutaAjusteFondo())) return false;
                string t = File.ReadAllText(RutaAjusteFondo()).Trim().ToLower();
                return t == "si" || t == "sí" || t == "true" || t == "1";
            }
            catch { return false; }
        }

        internal static void PonerModoFondo(bool si)
        {
            try { File.WriteAllText(RutaAjusteFondo(), si ? "si" : "no"); } catch { }
        }

        internal static bool NoMoverVentanas()
        {
            return fondoOrden || ModoFondo();
        }

        static string NombreDeLaVentana(string ventana)
        {
            if (!string.IsNullOrEmpty(ventana)) return ventana;
            try
            {
                if (ultimaVentana != null) return ultimaVentana.Current.Name;
            }
            catch { }
            return "la ventana";
        }

        // Escribe sin foco. Devuelve true solo si el valor se leyo de vuelta igual.
        internal static bool EscribirEnFondo(AutomationElement destino, string texto, out string como)
        {
            como = "";
            if (destino == null) return false;
            object pat;
            try
            {
                if (!destino.TryGetCurrentPattern(ValuePattern.Pattern, out pat)) return false;
                ValuePattern vp = (ValuePattern)pat;
                if (vp.Current.IsReadOnly) return false;
                vp.SetValue(texto);
                string leido = "";
                try { leido = vp.Current.Value; } catch { }
                if (leido != null && leido.IndexOf(texto) >= 0)
                {
                    como = "escribí " + texto.Length + " caracteres con el patrón de valor, sin traer la ventana al frente";
                    return true;
                }
                return false;
            }
            catch { return false; }
        }

        // Pulsa sin foco, con el primer patrón que sirva.
        internal static bool PulsarEnFondo(AutomationElement el, out string como)
        {
            como = "";
            if (el == null) return false;
            object pat;
            try
            {
                if (el.TryGetCurrentPattern(InvokePattern.Pattern, out pat))
                {
                    ((InvokePattern)pat).Invoke();
                    como = "pulsé con el patrón de invocación, sin traer la ventana al frente";
                    return true;
                }
                if (el.TryGetCurrentPattern(TogglePattern.Pattern, out pat))
                {
                    ((TogglePattern)pat).Toggle();
                    como = "marqué con el patrón de casilla, sin traer la ventana al frente";
                    return true;
                }
                if (el.TryGetCurrentPattern(SelectionItemPattern.Pattern, out pat))
                {
                    ((SelectionItemPattern)pat).Select();
                    como = "seleccioné con el patrón de selección, sin traer la ventana al frente";
                    return true;
                }
                if (el.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pat))
                {
                    ((ExpandCollapsePattern)pat).Expand();
                    como = "desplegué con el patrón de despliegue, sin traer la ventana al frente";
                    return true;
                }
            }
            catch { }
            try
            {
                // La accion por defecto del control viejo. Se busca por numero de patron y se
                // llama por reflexion porque el tipo LegacyIAccessiblePattern no esta en el
                // ensamblado de accesibilidad que trae el compilador de .NET 4.0.
                AutomationPattern viejo = AutomationPattern.LookupById(10020);
                object pat2;
                if (viejo != null && el.TryGetCurrentPattern(viejo, out pat2) && pat2 != null)
                {
                    System.Reflection.MethodInfo m = pat2.GetType().GetMethod("DoDefaultAction", Type.EmptyTypes);
                    if (m != null)
                    {
                        m.Invoke(pat2, null);
                        como = "pulsé con la acción por defecto del control viejo, sin traer la ventana al frente";
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        // Para los pasos que no se pueden hacer de fondo: o se trae al frente, o se para.
        internal static void ExigirFrente(string ventana, string que)
        {
            if (!NoMoverVentanas()) return;
            throw new Exception("este paso necesita traer " + NombreDeLaVentana(ventana) + " al frente para " + que +
                "; no lo hago porque me pediste no mover ventanas");
        }

        // Tabla medida de que programas aceptan trabajar de fondo. Se mide, no se promete:
        // por cada programa se dice si su ventana principal expone escritura sin foco y si
        // expone algún control que se pueda pulsar sin foco.
        internal static int PruebaFondo()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PRUEBA FONDO " + DateTime.Now.ToString("s"));
            int fallos = 0;
            try
            {
                // 1. El ajuste por maquina se lee y se escribe.
                bool antes = ModoFondo();
                PonerModoFondo(true);
                bool puesto = ModoFondo();
                PonerModoFondo(false);
                bool quitado = ModoFondo();
                PonerModoFondo(antes);
                sb.AppendLine("ajuste por maquina: " + (puesto && !quitado ? "ok (si y no se respetan)" : "FALLO"));
                if (!(puesto && !quitado)) fallos++;

                // 2. Con el modo prendido, un paso que necesita el frente se para y lo dice.
                PonerModoFondo(true);
                try
                {
                    ExigirFrente("Notepad", "escribir");
                    sb.AppendLine("FALLO con el modo prendido el paso no se detuvo");
                    fallos++;
                }
                catch (Exception e)
                {
                    bool dice = e.Message.IndexOf("no mover ventanas") >= 0;
                    sb.AppendLine((dice ? "ok    " : "FALLO ") + "con el modo prendido se detuvo y dijo: " + e.Message);
                    if (!dice) fallos++;
                }
                PonerModoFondo(false);

                // 3. La tabla por programa, con lo que haya en esta maquina.
                string[] candidatos = new string[] { "notepad", "wordpad", "explorer", "chrome", "winword", "excel", "mspaint" };
                sb.AppendLine("tabla medida en esta maquina:");
                sb.AppendLine("programa | ventana | escribe sin foco | pulsa sin foco");
                foreach (string app in candidatos)
                {
                    List<IntPtr> ventanas = null;
                    try { ventanas = VentanasDe(app); } catch { }
                    if (ventanas == null || ventanas.Count == 0)
                    {
                        sb.AppendLine(app + " | no está abierto | - | -");
                        continue;
                    }
                    string titulo = "";
                    bool escribe = false;
                    bool pulsa = false;
                    try
                    {
                        AutomationElement w = AutomationElement.FromHandle(ventanas[0]);
                        titulo = w.Current.Name;
                        AutomationElement campo = null;
                        try { campo = BuscarPorTipo(w, ControlType.Edit); } catch { }
                        if (campo == null) { try { campo = BuscarPorTipo(w, ControlType.Document); } catch { } }
                        object pat;
                        if (campo != null && campo.TryGetCurrentPattern(ValuePattern.Pattern, out pat))
                        {
                            try { escribe = !((ValuePattern)pat).Current.IsReadOnly; } catch { escribe = false; }
                        }
                        pulsa = HayPulsableEnFondo(w);
                    }
                    catch (Exception e) { titulo = "no pude leerla: " + Corto(e.Message); }
                    if (titulo.Length > 30) titulo = titulo.Substring(0, 30);
                    sb.AppendLine(app + " | " + titulo + " | " + (escribe ? "si" : "no") + " | " + (pulsa ? "si" : "no"));
                }
                sb.AppendLine("nota: los programas que no estan abiertos no se miden; abrirlos es de el, no mio");
            }
            catch (Exception e)
            {
                sb.AppendLine("FALLO la prueba de fondo: " + e.Message);
                fallos++;
            }
            sb.AppendLine(fallos == 0 ? "PRUEBA FONDO OK" : ("PRUEBA FONDO FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-fondo.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        static bool HayPulsableEnFondo(AutomationElement raiz)
        {
            try
            {
                Condition cond = new OrCondition(
                    new PropertyCondition(AutomationElement.IsInvokePatternAvailableProperty, true),
                    new PropertyCondition(AutomationElement.IsTogglePatternAvailableProperty, true),
                    new PropertyCondition(AutomationElement.IsSelectionItemPatternAvailableProperty, true));
                AutomationElement e = raiz.FindFirst(TreeScope.Descendants, cond);
                return e != null;
            }
            catch { return false; }
        }
    }
}
