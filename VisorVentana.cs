using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// Visor - la ventana del escritorio con el programador de tareas y el registro.
//
// Lo que pidio el usuario, en sus palabras: poder programar tareas desde el escritorio,
// no solo desde el telefono; ver cuando le toca a cada una, pausarla y borrarla ahi
// mismo; el microfono encendido y apagado; un campo para escribir la orden; y el
// registro de acciones detras de un boton discreto, para que el escritorio se vea limpio.
//
// Lo que hace falta del portal ya esta publicado: /a/agenda (listar, crear, pausar,
// borrar, ahora) y /a/bitacora (las ultimas lineas de esta maquina). La proxima corrida
// la manda el portal ya escrita en su hora ("hoy 14:30", "manana 08:00"), asi que la
// ventana no calcula fechas ni zonas.
//
// Si el portal no contesta, la ventana lo dice y no se cierra: el agente sigue vivo.
namespace Visor
{
    // Una tarea programada, tal como la cuenta el portal.
    class Cita
    {
        public string id = "";
        public string prompt = "";
        public string etiqueta = "";
        public string tipo = "";
        public string hora = "";
        public bool activa = true;
        public long proxima = 0;
        public long ultima = 0;
        public string ultimaTexto = "";
    }

    static partial class Programa
    {
        internal static string PortalPost(string ruta, string json, int ms)
        {
            try { return Post(Servidor + ruta, json, ms); }
            catch (Exception e) { Anotar("portal " + ruta + " fallo: " + e.Message); return ""; }
        }

        internal static Dictionary<string, object> PortalJson(string ruta, string cuerpo, int ms, out string error)
        {
            error = "";
            string resp = PortalPost(ruta, cuerpo, ms);
            if (string.IsNullOrEmpty(resp)) { error = "sin conexión con el portal"; return null; }
            Dictionary<string, object> d = Json(resp);
            if (d == null) { error = "el portal contestó algo que no entendí"; return null; }
            object ok;
            if (d.TryGetValue("ok", out ok))
            {
                bool bien = true;
                try { bien = Convert.ToBoolean(ok); } catch { }
                if (!bien)
                {
                    object m;
                    error = d.TryGetValue("error", out m) && m != null ? Convert.ToString(m) : "el portal dijo que no";
                    return null;
                }
            }
            return d;
        }

        internal static List<Cita> Agenda(out string error)
        {
            List<Cita> lista = new List<Cita>();
            string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"accion\":\"listar\"}";
            Dictionary<string, object> d = PortalJson("/a/agenda", cuerpo, 9000, out error);
            if (d == null) return lista;
            List<Dictionary<string, object>> filas = ListaDe(d, "agenda");
            if (filas == null) return lista;
            for (int i = 0; i < filas.Count; i++)
            {
                Dictionary<string, object> f = filas[i];
                if (f == null) continue;
                Cita c = new Cita();
                c.id = Str(f, "id");
                c.prompt = Str(f, "prompt");
                c.etiqueta = Str(f, "etiqueta");
                c.tipo = Str(f, "tipo");
                c.hora = Str(f, "hora");
                c.ultimaTexto = Str(f, "ultimaTexto");
                object v;
                if (f.TryGetValue("activa", out v) && v != null) { try { c.activa = Convert.ToBoolean(v); } catch { } }
                if (f.TryGetValue("proxima", out v) && v != null) { try { c.proxima = Convert.ToInt64(v); } catch { } }
                if (f.TryGetValue("ultima", out v) && v != null) { try { c.ultima = Convert.ToInt64(v); } catch { } }
                lista.Add(c);
            }
            return lista;
        }

        // Crea una tarea. tipo: diaria | laboral | semanal | cada | una
        internal static bool CrearTarea(string prompt, string tipo, string hora, string minutos, string dias, string cuando, out string error, out string etiqueta)
        {
            error = ""; etiqueta = "";
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"id\":\"").Append(Esc(Id)).Append("\",\"accion\":\"crear\",\"prompt\":\"").Append(Esc(prompt)).Append("\",\"tipo\":\"").Append(Esc(tipo)).Append("\"");
            if (!string.IsNullOrEmpty(hora)) sb.Append(",\"hora\":\"").Append(Esc(hora)).Append("\"");
            if (!string.IsNullOrEmpty(minutos)) sb.Append(",\"minutos\":").Append(minutos);
            if (!string.IsNullOrEmpty(dias)) sb.Append(",\"dias\":[").Append(dias).Append("]");
            if (!string.IsNullOrEmpty(cuando)) sb.Append(",\"cuando\":").Append(cuando);
            sb.Append("}");
            Dictionary<string, object> d = PortalJson("/a/agenda", sb.ToString(), 9000, out error);
            if (d == null) return false;
            etiqueta = Str(d, "etiqueta");
            return true;
        }

        internal static bool AgendaAccion(string accion, string idTarea, out string error, out string extra)
        {
            error = ""; extra = "";
            string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"accion\":\"" + Esc(accion) + "\",\"agenda\":\"" + Esc(idTarea) + "\"}";
            Dictionary<string, object> d = PortalJson("/a/agenda", cuerpo, 9000, out error);
            if (d == null) return false;
            extra = Str(d, "etiqueta");
            if (extra.Length == 0) extra = Str(d, "estado");
            return true;
        }

        internal static List<string> Bitacora(int n, out string error)
        {
            List<string> lineas = new List<string>();
            string cuerpo = "{\"id\":\"" + Esc(Id) + "\",\"n\":" + n + "}";
            Dictionary<string, object> d = PortalJson("/a/bitacora", cuerpo, 12000, out error);
            if (d == null) return lineas;
            List<Dictionary<string, object>> filas = ListaDe(d, "lineas");
            if (filas == null) return lineas;
            for (int i = 0; i < filas.Count; i++)
            {
                if (filas[i] == null) continue;
                string t = "";
                object v;
                if (filas[i].TryGetValue("t", out v) && v != null)
                {
                    try
                    {
                        long ms = Convert.ToInt64(v);
                        t = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(ms).ToLocalTime().ToString("HH:mm:ss");
                    }
                    catch { }
                }
                string l = Str(filas[i], "linea");
                if (l.Length > 140) l = l.Substring(0, 140);
                lineas.Add((t.Length > 0 ? t + "  " : "") + l);
            }
            return lineas;
        }

        // La orden escrita en la ventana va PRIMERO al portal, igual que la del telefono,
        // para que pase por la neurona y quede en su registro. El portal la encola y esta
        // misma maquina la recibe por el sondeo.
        // Devuelve false con sinPortal=true solo cuando el portal no contesto: ahi se cae
        // al plan local, y el registro lo dice con todas sus letras.
        internal static bool OrdenPorPortal(string texto, out string estado, out bool detenida, out string pregunta, out string error, out bool sinPortal)
        {
            return OrdenPorPortal(texto, false, 0, out estado, out detenida, out pregunta, out error, out sinPortal);
        }

        // El cuerpo de /a/orden. Cuando la frase viene del modo escucha (no del push-to-talk)
        // se marca como ambiente y se manda su confianza: el que decide si se le esta hablando
        // a el es el modelo del portal, no una lista de palabras aqui.
        internal static string CuerpoDeOrden(string id, string texto, bool ambiente, double confianza)
        {
            string c = confianza.ToString("0.00").Replace(",", ".");
            return "{\"id\":\"" + Esc(id) + "\",\"prompt\":\"" + Esc(texto) + "\""
                + (ambiente ? (",\"modo\":\"ambiente\",\"confianza\":" + c) : "") + "}";
        }

        internal static bool OrdenPorPortal(string texto, bool ambiente, double confianza, out string estado, out bool detenida, out string pregunta, out string error, out bool sinPortal)
        {
            string resumen, idOrden;
            bool vista;
            return OrdenPorPortal(texto, ambiente, confianza, out estado, out detenida, out pregunta, out error, out sinPortal, out vista, out resumen, out idOrden);
        }

        // La respuesta completa, con lo que hace falta para la vista previa: "vista" (el portal
        // dejo la orden esperando el si), "resumen" (una frase en llano) y el id con el que se
        // confirma.
        // El portal marca "error" cuando la maquina ejecuto pero no pudo comprobar el resultado
        // ("no comprobé que la orden completa quedara hecha"). Eso no es un fallo: a la persona
        // se le dice "hecho, sin comprobar".
        internal static string EstadoParaLaPersona(string estado, string detalle)
        {
            if (estado == "error" && detalle != null && detalle.IndexOf("no comprob", StringComparison.OrdinalIgnoreCase) >= 0)
                return "hecho, sin comprobar";
            return estado;
        }

        // Confirmar o rechazar una orden que el portal dejo en vista. Va por /a/ porque la
        // maquina trae su token, no una sesion de navegador.
        internal static string CuerpoDeConfirmacion(string idOrden)
        {
            return "{\"id\":\"" + Esc(idOrden) + "\"}";
        }

        internal static bool OrdenPorPortal(string texto, bool ambiente, double confianza, out string estado, out bool detenida, out string pregunta, out string error, out bool sinPortal,
            out bool vista, out string resumen, out string idOrden)
        {
            vista = false; resumen = ""; idOrden = "";
            estado = ""; pregunta = ""; error = ""; detenida = false; sinPortal = false;
            string cuerpo = CuerpoDeOrden(Id, texto, ambiente, confianza);
            string resp = PortalPost("/a/orden", cuerpo, 15000);
            if (string.IsNullOrEmpty(resp)) { sinPortal = true; error = "sin conexión con el portal"; return false; }
            // La respuesta cruda del portal, en el registro: es lo unico que dice que contesto
            // cuando la orden queda en vista y la ventana no tiene nada que enseñar.
            AnotarRemoto("VOZ portal /a/orden contesto: " + (resp.Length > 180 ? resp.Substring(0, 180) : resp));
            Dictionary<string, object> d = Json(resp);
            if (d == null) { sinPortal = true; error = "el portal contestó algo que no entendí"; return false; }
            object v;
            if (d.TryGetValue("ok", out v) && v != null)
            {
                bool bien = true;
                try { bien = Convert.ToBoolean(v); } catch { }
                if (!bien)
                {
                    error = Str(d, "error");
                    if (error.Length == 0) error = "el portal no aceptó la orden";
                    return false;
                }
            }
            estado = Str(d, "estado");
            if (d.TryGetValue("detenida", out v) && v != null) { try { detenida = Convert.ToBoolean(v); } catch { } }
            if (d.TryGetValue("vista", out v) && v != null) { try { vista = Convert.ToBoolean(v); } catch { } }
            pregunta = Str(d, "pregunta");
            resumen = Str(d, "resumen");
            idOrden = Str(d, "orden");
            if (idOrden.Length == 0) idOrden = Str(d, "id");
            return true;
        }

        // Confirmar o rechazar la orden que el portal dejo en vista, desde la maquina.
        internal static string ConfirmarOrden(string idOrden, bool hacer)
        {
            string ruta = hacer ? "/a/orden/va" : "/a/orden/no";
            string resp = PortalPost(ruta, CuerpoDeConfirmacion(idOrden), 15000);
            string linea = "VOZ confirmacion: " + (hacer ? "hacer" : "no hacer") + " (" + ruta + ") -> "
                + (string.IsNullOrEmpty(resp) ? "sin respuesta del portal" : (resp.Length > 160 ? resp.Substring(0, 160) : resp));
            AnotarConsola(linea);
            AnotarRemoto(linea);
            return resp;
        }

        // El cuadro de la vista previa: lo que el portal resumio, la orden tal cual, y dos
        // botones. Se cierra solo cuando el portal contesta.
        internal static void PedirConfirmacion(string idOrden, string resumen, string prompt)
        {
            PedirConfirmacion(idOrden, resumen, prompt, "");
        }

        // Con la pregunta de la neurona: cuando el planificador pregunta algo ("Que quieres que
        // haga en Excel?"), el cuadro la muestra y el contesta ahi mismo en vez de esperar.
        internal static void PedirConfirmacion(string idOrden, string resumen, string prompt, string pregunta)
        {
            AnotarRemoto("VOZ vista: el portal dejo la orden esperando el si. resumen=\"" + resumen + "\" orden=\"" + prompt + "\" id=" + idOrden);
            AvisoPoner("confirmar");
            Thread h = new Thread(delegate()
            {
                try
                {
                    Form f = new Form();
                    f.Text = "Visor - confirmar";
                    f.FormBorderStyle = FormBorderStyle.FixedDialog;
                    f.StartPosition = FormStartPosition.CenterScreen;
                    f.TopMost = true;
                    f.MinimizeBox = false;
                    f.MaximizeBox = false;
                    f.ClientSize = new Size(460, 190);
                    f.BackColor = Color.FromArgb(246, 249, 253);
                    if (pregunta.Length > 0)
                    {
                        // La pregunta de la neurona, tal cual: es la que el tiene que contestar.
                        Label q = new Label();
                        q.Text = pregunta;
                        q.Font = new Font("Segoe UI Semibold", 10f);
                        q.ForeColor = Color.FromArgb(176, 96, 24);
                        q.SetBounds(18, 62, 424, 44);
                        f.Controls.Add(q);
                        f.ClientSize = new Size(460, 232);
                    }
                    Label r = new Label();
                    r.Text = resumen.Length > 0 ? resumen : "El portal dejo esta orden esperando tu si.";
                    r.Font = new Font("Segoe UI Semibold", 11f);
                    r.ForeColor = Color.FromArgb(26, 34, 48);
                    r.SetBounds(18, 16, 424, 46);
                    f.Controls.Add(r);
                    Label p = new Label();
                    p.Text = "\"" + prompt + "\"";
                    p.Font = new Font("Segoe UI", 9.5f);
                    p.ForeColor = Color.FromArgb(70, 82, 100);
                    p.SetBounds(18, pregunta.Length > 0 ? 108 : 62, 424, 44);
                    f.Controls.Add(p);
                    Button si = new Button();
                    si.Text = "Hacer";
                    si.SetBounds(18, pregunta.Length > 0 ? 162 : 122, 200, 40);
                    si.BackColor = Color.FromArgb(30, 92, 74);
                    si.ForeColor = Color.White;
                    si.FlatStyle = FlatStyle.Flat;
                    f.Controls.Add(si);
                    Button no = new Button();
                    no.Text = "No hacer";
                    no.SetBounds(238, pregunta.Length > 0 ? 162 : 122, 200, 40);
                    no.FlatStyle = FlatStyle.Flat;
                    f.Controls.Add(no);
                    si.Click += new EventHandler(delegate(object o1, EventArgs e1) { f.Close(); ConfirmarOrden(idOrden, true); AvisoPoner("ejecutando"); });
                    no.Click += new EventHandler(delegate(object o1, EventArgs e1) { f.Close(); ConfirmarOrden(idOrden, false); AvisoPoner("cancelada"); });
                    Application.Run(f);
                }
                catch (Exception e) { AnotarRemoto("VOZ vista: no pude abrir el cuadro de confirmacion: " + e.Message); }
            });
            h.IsBackground = true;
            h.SetApartmentState(ApartmentState.STA);
            h.Start();
        }

        // Respaldo cuando el portal no contesta: el plan local del agente, con sus recetas
        // y sus reglas. Queda marcado como local en el registro, para que nunca se lea
        // como si hubiera pasado por el portal.
        internal static void OrdenDesdeVentana(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return;
            Anotar("ventana: orden escrita SIN PORTAL (lo decidió el Visor solo) \"" + texto + "\"");
            AnotarConsola("LOCAL sin portal: " + texto);
            if (Pausado) { AvisoPoner("en pausa"); return; }
            Thread h = new Thread(delegate()
            {
                try
                {
                    Dictionary<string, object> o = new Dictionary<string, object>();
                    o["id"] = "local";
                    o["prompt"] = texto;
                    Plan(o);
                }
                catch (Exception e) { Anotar("ventana: la orden fallo: " + e.Message); }
            });
            h.IsBackground = true;
            h.Start();
        }
    }

    static partial class Programa
    {
        internal static VentanaTareas TareasUI = null;

        internal static void AbrirTareas()
        {
            try
            {
                if (TareasUI == null || TareasUI.IsDisposed) TareasUI = new VentanaTareas();
                TareasUI.Show();
                if (TareasUI.WindowState == FormWindowState.Minimized) TareasUI.WindowState = FormWindowState.Normal;
                TareasUI.BringToFront();
                TareasUI.Activate();
                TareasUI.Refrescar();
            }
            catch (Exception e) { Anotar("no pude abrir la ventana de tareas: " + e.Message); }
        }
    }

    // La ventana: microfono y orden arriba, las proximas tareas en medio, estado y
    // registro abajo. Sin adornos.
    class VentanaTareas : Form
    {
        Button mic;
        TextBox orden;
        FlowLayoutPanel lista;
        Label estado;
        VentanaRegistro registro = null;
        string ultimoError = "";

        public VentanaTareas()
        {
            Text = "Visor - tareas";
            StartPosition = FormStartPosition.Manual;
            Size = new Size(540, 460);
            MinimumSize = new Size(440, 340);
            // Un tono mas claro: el marco se veia negro contra el escritorio.
            BackColor = Color.FromArgb(30, 38, 54);
            ForeColor = Color.FromArgb(232, 238, 248);
            Font = new Font("Segoe UI", 9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            LeerPosicion();

            mic = new Button();
            mic.FlatStyle = FlatStyle.Flat;
            mic.FlatAppearance.BorderSize = 0;
            mic.BackColor = Color.FromArgb(30, 92, 74);
            mic.ForeColor = Color.FromArgb(226, 246, 238);
            mic.Font = new Font("Segoe UI Semibold", 9f);
            mic.Cursor = Cursors.Hand;
            mic.Text = "Micrófono";
            mic.SetBounds(14, 14, 132, 34);
            mic.Click += new EventHandler(delegate(object o, EventArgs e) { AlternarMicro(); });
            mic.MouseDown += new MouseEventHandler(delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Right) Programa.ToquePTT(true, true); });
            mic.MouseUp += new MouseEventHandler(delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Right) Programa.ToquePTT(false, true); });
            Controls.Add(mic);

            orden = new TextBox();
            orden.BorderStyle = BorderStyle.FixedSingle;
            orden.BackColor = Color.FromArgb(32, 40, 56);
            orden.ForeColor = Color.FromArgb(236, 242, 250);
            orden.Font = new Font("Segoe UI", 10f);
            orden.SetBounds(156, 14, 370, 32);
            orden.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            orden.KeyDown += new KeyEventHandler(delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                string t = orden.Text.Trim();
                if (t.Length == 0) return;
                orden.Text = "";
                EnviarOrden(t);
            });
            Controls.Add(orden);

            Label titulo = new Label();
            titulo.Text = "PRÓXIMAS";
            titulo.ForeColor = Color.FromArgb(126, 144, 172);
            titulo.Font = new Font("Segoe UI Semibold", 8f);
            titulo.SetBounds(16, 58, 200, 18);
            Controls.Add(titulo);

            lista = new FlowLayoutPanel();
            lista.FlowDirection = FlowDirection.TopDown;
            lista.WrapContents = false;
            lista.AutoScroll = true;
            lista.BackColor = Color.FromArgb(18, 24, 34);
            lista.SetBounds(14, 78, 512, 300);
            lista.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(lista);

            Button nueva = new Button();
            nueva.Text = "+ Nueva tarea";
            nueva.FlatStyle = FlatStyle.Flat;
            nueva.FlatAppearance.BorderSize = 0;
            nueva.BackColor = Color.FromArgb(46, 96, 220);
            nueva.ForeColor = Color.White;
            nueva.Font = new Font("Segoe UI Semibold", 9f);
            nueva.Cursor = Cursors.Hand;
            nueva.SetBounds(14, 386, 140, 32);
            nueva.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            nueva.Click += new EventHandler(delegate(object o, EventArgs e) { NuevaTarea(); });
            Controls.Add(nueva);

            estado = new Label();
            estado.Text = "listo";
            estado.ForeColor = Color.FromArgb(140, 156, 180);
            estado.AutoEllipsis = true;
            estado.SetBounds(166, 392, 300, 22);
            estado.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(estado);

            Button verRegistro = new Button();
            verRegistro.Text = "registro";
            verRegistro.FlatStyle = FlatStyle.Flat;
            verRegistro.FlatAppearance.BorderSize = 0;
            verRegistro.BackColor = Color.FromArgb(34, 42, 58);
            verRegistro.ForeColor = Color.FromArgb(150, 165, 190);
            verRegistro.Font = new Font("Segoe UI", 8f);
            verRegistro.Cursor = Cursors.Hand;
            verRegistro.SetBounds(466, 386, 60, 30);
            verRegistro.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            verRegistro.Click += new EventHandler(delegate(object o, EventArgs e) { AbrirRegistro(); });
            Controls.Add(verRegistro);

            FormClosing += new FormClosingEventHandler(delegate(object o, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    GuardarPosicion();
                    Hide();
                }
            });

            Refrescar();
        }

        void EnviarOrden(string texto)
        {
            string estado = "", pregunta = "", error = "";
            bool detenida = false, sinPortal = false;
            bool ok = Programa.OrdenPorPortal(texto, out estado, out detenida, out pregunta, out error, out sinPortal);
            if (ok && detenida)
            {
                // El portal se detuvo (nivel 2): no se ejecuta nada. Se muestra la pregunta.
                Estado("el portal se detuvo y pregunta: " + (pregunta.Length > 0 ? pregunta : "necesita tu confirmación"));
                MessageBox.Show(this, pregunta.Length > 0 ? pregunta : "El portal detuvo la orden y necesita tu confirmación.", "Visor", MessageBoxButtons.OK, MessageBoxIcon.Question);
                return;
            }
            if (ok)
            {
                Estado("va por el portal (" + (estado.Length > 0 ? estado : "en cola") + "): " + texto);
                return;
            }
            if (sinPortal)
            {
                Estado("no pasó por el portal: lo decidió el Visor solo");
                Programa.OrdenDesdeVentana(texto);
                return;
            }
            Estado("no se ejecutó: " + error);
        }

        void AlternarMicro()
        {
            Programa.PonerEscucha(!Programa.EscuchaSiempre, "boton de la ventana");
            RefrescarMicro();
            Estado(Programa.VozActiva
                ? (Programa.EscuchaSiempre ? "escuchando: di \"Visor ...\"" : "micrófono apagado")
                : "sin voz: " + (Programa.VozMotivo.Length > 0 ? Programa.VozMotivo : "no hay motor de voz en español"));
        }

        // Pinta el boton con el estado real. Se llama desde fuera cuando el modo cambia por
        // otra via (el portal, el menu o el doble toque), para que la ventana nunca diga otra cosa.
        internal void RefrescarMicro()
        {
            try
            {
                if (mic == null) return;
                if (InvokeRequired) { BeginInvoke(new Action(RefrescarMicro)); return; }
                mic.Text = Programa.EscuchaSiempre ? "Escuchando" : "Micrófono";
                mic.BackColor = Programa.EscuchaSiempre ? Color.FromArgb(150, 60, 60) : Color.FromArgb(30, 92, 74);
                estado.Text = Programa.VozActiva
                    ? (Programa.EscuchaSiempre ? "escuchando: di \"Visor ...\"" : "micrófono apagado (botón Micrófono o menú de la bandeja)")
                    : "sin voz: " + (Programa.VozMotivo.Length > 0 ? Programa.VozMotivo : "no hay motor de voz en español");
            }
            catch { }
        }

        public void Estado(string t)
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action<string>(Estado), new object[] { t }); return; }
                estado.Text = t;
                estado.ForeColor = Color.FromArgb(160, 176, 200);
            }
            catch { }
        }

        public void Refrescar()
        {
            try
            {
                if (InvokeRequired) { BeginInvoke(new Action(Refrescar)); return; }
                string error = "";
                List<Cita> citas = Programa.Agenda(out error);
                ultimoError = error;
                lista.Controls.Clear();
                if (error.Length > 0)
                {
                    Estado(error);
                    return;
                }
                if (citas.Count == 0)
                {
                    Label vacio = new Label();
                    vacio.Text = "no hay tareas programadas";
                    vacio.ForeColor = Color.FromArgb(120, 136, 160);
                    vacio.SetBounds(6, 6, 460, 20);
                    lista.Controls.Add(vacio);
                    Estado("sin tareas");
                    return;
                }
                for (int i = 0; i < citas.Count; i++) lista.Controls.Add(Fila(citas[i]));
                Estado(citas.Count + (citas.Count == 1 ? " tarea" : " tareas"));
            }
            catch (Exception e) { Estado("no pude leer las tareas: " + e.Message); }
        }

        Panel Fila(Cita c)
        {
            Panel p = new Panel();
            p.Width = Math.Max(360, lista.ClientSize.Width - 24);
            p.Height = 58;
            p.Margin = new Padding(0, 0, 0, 6);
            p.BackColor = Color.FromArgb(28, 36, 50);

            Label cuando = new Label();
            cuando.Text = (c.activa ? (c.etiqueta.Length > 0 ? c.etiqueta : "sin próxima") : "en pausa");
            cuando.ForeColor = c.activa ? Color.FromArgb(120, 200, 240) : Color.FromArgb(200, 170, 120);
            cuando.Font = new Font("Segoe UI Semibold", 8.5f);
            cuando.SetBounds(10, 8, 150, 18);
            p.Controls.Add(cuando);

            Label que = new Label();
            string texto = c.prompt;
            if (texto.Length > 70) texto = texto.Substring(0, 70) + "...";
            que.Text = texto;
            que.ForeColor = Color.FromArgb(226, 234, 246);
            que.AutoEllipsis = true;
            que.SetBounds(10, 26, p.Width - 250, 20);
            que.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            p.Controls.Add(que);

            string id = c.id;
            bool activa = c.activa;
            Button ahora = BotonChico("Ahora", 10);
            ahora.Click += new EventHandler(delegate(object o, EventArgs e) { Accion("ahora", id, "corriendo ahora"); });
            p.Controls.Add(ahora);

            Button pausar = BotonChico(activa ? "Pausar" : "Activar", 76);
            pausar.Click += new EventHandler(delegate(object o, EventArgs e) { Accion("pausar", id, activa ? "pausada" : "activada"); });
            p.Controls.Add(pausar);

            Button borrar = BotonChico("Borrar", 142);
            borrar.Click += new EventHandler(delegate(object o, EventArgs e)
            {
                DialogResult r = MessageBox.Show(this, "¿Borrar la tarea \"" + texto + "\"?", "Visor", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes) Accion("borrar", id, "borrada");
            });
            p.Controls.Add(borrar);

            p.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            return p;
        }

        Button BotonChico(string texto, int x)
        {
            Button b = new Button();
            b.Text = texto;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Color.FromArgb(44, 54, 74);
            b.ForeColor = Color.FromArgb(214, 224, 240);
            b.Font = new Font("Segoe UI", 8f);
            b.Cursor = Cursors.Hand;
            b.SetBounds(x, 26, 62, 22);
            return b;
        }

        void Accion(string accion, string idTarea, string despues)
        {
            string error = "", extra = "";
            bool bien = Programa.AgendaAccion(accion, idTarea, out error, out extra);
            if (!bien) { Estado(error); return; }
            Estado(despues + (extra.Length > 0 ? ": " + extra : ""));
            Refrescar();
        }

        void NuevaTarea()
        {
            using (DialogoTarea d = new DialogoTarea())
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string error = "", etiqueta = "";
                bool bien = Programa.CrearTarea(d.Prompt, d.Tipo, d.Hora, d.Minutos, d.Dias, d.Cuando, out error, out etiqueta);
                if (!bien) { Estado(error); return; }
                Estado("tarea creada" + (etiqueta.Length > 0 ? ": " + etiqueta : ""));
                Refrescar();
            }
        }

        void AbrirRegistro()
        {
            if (registro == null || registro.IsDisposed)
            {
                registro = new VentanaRegistro();
                registro.Show();
            }
            else
            {
                registro.Show();
                registro.BringToFront();
            }
            registro.Cargar();
        }

        void LeerPosicion()
        {
            try
            {
                string f = Path.Combine(Programa.Carpeta, "ventana.txt");
                if (!File.Exists(f)) { Location = new Point(120, 120); return; }
                string[] p = File.ReadAllText(f).Split(',');
                int x = 120, y = 120, w = 540, h = 460;
                if (p.Length > 0) int.TryParse(p[0], out x);
                if (p.Length > 1) int.TryParse(p[1], out y);
                if (p.Length > 2) int.TryParse(p[2], out w);
                if (p.Length > 3) int.TryParse(p[3], out h);
                if (w < 440) w = 440;
                if (h < 340) h = 340;
                Size = new Size(w, h);
                Rectangle prueba = new Rectangle(x, y, w, h);
                bool visible = false;
                foreach (Screen s in Screen.AllScreens) if (s.WorkingArea.IntersectsWith(prueba)) visible = true;
                Location = visible ? new Point(x, y) : new Point(120, 120);
            }
            catch { Location = new Point(120, 120); }
        }

        public void GuardarPosicion()
        {
            try
            {
                string f = Path.Combine(Programa.Carpeta, "ventana.txt");
                File.WriteAllText(f, Location.X + "," + Location.Y + "," + Width + "," + Height);
            }
            catch { }
        }
    }

    // El registro detras del boton discreto: las ultimas lineas de esta maquina.
    class VentanaRegistro : Form
    {
        TextBox caja;
        Label pie;

        public VentanaRegistro()
        {
            Text = "Visor - registro";
            Size = new Size(680, 460);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(20, 26, 36);
            ForeColor = Color.FromArgb(226, 234, 246);
            Font = new Font("Consolas", 9f);

            caja = new TextBox();
            caja.Multiline = true;
            caja.ScrollBars = ScrollBars.Vertical;
            caja.ReadOnly = true;
            caja.BackColor = Color.FromArgb(16, 20, 28);
            caja.ForeColor = Color.FromArgb(200, 214, 232);
            caja.BorderStyle = BorderStyle.None;
            caja.SetBounds(10, 10, 646, 370);
            caja.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(caja);

            Button refrescar = new Button();
            refrescar.Text = "Actualizar";
            refrescar.FlatStyle = FlatStyle.Flat;
            refrescar.FlatAppearance.BorderSize = 0;
            refrescar.BackColor = Color.FromArgb(40, 50, 70);
            refrescar.ForeColor = Color.FromArgb(214, 224, 240);
            refrescar.SetBounds(10, 388, 110, 28);
            refrescar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            refrescar.Click += new EventHandler(delegate(object o, EventArgs e) { Cargar(); });
            Controls.Add(refrescar);

            pie = new Label();
            pie.Text = "";
            pie.ForeColor = Color.FromArgb(140, 156, 180);
            pie.SetBounds(130, 392, 520, 20);
            pie.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(pie);
        }

        public void Cargar()
        {
            try
            {
                string error = "";
                List<string> lineas = Programa.Bitacora(120, out error);
                if (error.Length > 0) { pie.Text = error; return; }
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < lineas.Count; i++) sb.AppendLine(lineas[i]);
                caja.Text = sb.ToString();
                caja.SelectionStart = caja.Text.Length;
                caja.ScrollToCaret();
                pie.Text = lineas.Count + " líneas · " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception e) { pie.Text = "no pude leer el registro: " + e.Message; }
        }
    }

    // El cuadro de "+ Nueva tarea": la orden, cada cuanto, y a que hora.
    class DialogoTarea : Form
    {
        TextBox orden;
        ComboBox tipo;
        TextBox hora, minutos, dias, cuando;
        Label lHora, lMin, lDias, lCuando;
        public string Prompt = "", Tipo = "", Hora = "", Minutos = "", Dias = "", Cuando = "";

        public DialogoTarea()
        {
            Text = "Nueva tarea";
            Size = new Size(460, 330);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(24, 30, 42);
            ForeColor = Color.FromArgb(230, 238, 248);
            Font = new Font("Segoe UI", 9f);

            Etiqueta("Orden (como se la dirías)", 14, 12);
            orden = Campo(14, 32, 416);
            Controls.Add(orden);

            Etiqueta("Cuándo", 14, 72);
            tipo = new ComboBox();
            tipo.DropDownStyle = ComboBoxStyle.DropDownList;
            tipo.Items.AddRange(new object[] { "diaria", "laboral", "semanal", "cada", "una sola vez" });
            tipo.SelectedIndex = 0;
            tipo.SetBounds(14, 92, 160, 26);
            tipo.SelectedIndexChanged += new EventHandler(delegate(object o, EventArgs e) { Ajustar(); });
            Controls.Add(tipo);

            lHora = Etiqueta("Hora (HH:MM)", 190, 72);
            hora = Campo(190, 92, 90);
            hora.Text = "08:00";
            Controls.Add(hora);

            lMin = Etiqueta("Cada N minutos", 190, 72);
            minutos = Campo(190, 92, 90);
            minutos.Text = "60";
            Controls.Add(minutos);

            lDias = Etiqueta("Días (1=lun … 7=dom, separados por coma)", 14, 132);
            dias = Campo(14, 152, 200);
            dias.Text = "1";
            Controls.Add(dias);

            lCuando = Etiqueta("Fecha y hora (AAAA-MM-DD HH:MM)", 14, 132);
            cuando = Campo(14, 152, 200);
            cuando.Text = DateTime.Now.AddHours(1).ToString("yyyy-MM-dd HH:mm");
            Controls.Add(cuando);

            Button ok = new Button();
            ok.Text = "Crear";
            ok.FlatStyle = FlatStyle.Flat;
            ok.FlatAppearance.BorderSize = 0;
            ok.BackColor = Color.FromArgb(46, 96, 220);
            ok.ForeColor = Color.White;
            ok.SetBounds(240, 240, 90, 32);
            ok.Click += new EventHandler(delegate(object o, EventArgs e) { Aceptar(); });
            Controls.Add(ok);

            Button cancelar = new Button();
            cancelar.Text = "Cancelar";
            cancelar.FlatStyle = FlatStyle.Flat;
            cancelar.FlatAppearance.BorderSize = 0;
            cancelar.BackColor = Color.FromArgb(40, 48, 66);
            cancelar.ForeColor = Color.FromArgb(210, 220, 236);
            cancelar.SetBounds(340, 240, 90, 32);
            cancelar.Click += new EventHandler(delegate(object o, EventArgs e) { DialogResult = DialogResult.Cancel; Close(); });
            Controls.Add(cancelar);

            Ajustar();
        }

        Label Etiqueta(string texto, int x, int y)
        {
            Label l = new Label();
            l.Text = texto;
            l.ForeColor = Color.FromArgb(150, 166, 190);
            l.SetBounds(x, y, 400, 18);
            Controls.Add(l);
            return l;
        }

        TextBox Campo(int x, int y, int ancho)
        {
            TextBox t = new TextBox();
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Color.FromArgb(34, 42, 58);
            t.ForeColor = Color.FromArgb(236, 242, 250);
            t.SetBounds(x, y, ancho, 24);
            return t;
        }

        void Ajustar()
        {
            string t = tipo.SelectedItem == null ? "diaria" : tipo.SelectedItem.ToString();
            bool conHora = (t == "diaria" || t == "laboral" || t == "semanal");
            bool conMin = (t == "cada");
            bool conDias = (t == "semanal");
            bool conCuando = (t == "una sola vez");
            lHora.Visible = conHora; hora.Visible = conHora;
            lMin.Visible = conMin; minutos.Visible = conMin;
            lDias.Visible = conDias; dias.Visible = conDias;
            lCuando.Visible = conCuando; cuando.Visible = conCuando;
        }

        void Aceptar()
        {
            string o = orden.Text.Trim();
            if (o.Length == 0) { MessageBox.Show(this, "Falta la orden.", "Visor"); return; }
            string t = tipo.SelectedItem.ToString();
            Prompt = o;
            if (t == "una sola vez") Tipo = "una";
            else Tipo = t;
            if (Tipo == "diaria" || Tipo == "laboral" || Tipo == "semanal") Hora = hora.Text.Trim();
            if (Tipo == "cada") Minutos = minutos.Text.Trim();
            if (Tipo == "semanal") Dias = dias.Text.Trim();
            if (Tipo == "una")
            {
                DateTime d;
                if (!DateTime.TryParse(cuando.Text.Trim(), out d)) { MessageBox.Show(this, "La fecha no se entiende. Usa AAAA-MM-DD HH:MM.", "Visor"); return; }
                long ms = (long)(d.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
                Cuando = ms.ToString();
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
