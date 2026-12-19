#!/usr/bin/env python3
# Engancha la voz y las tareas al programa que ya existe, con cambios chicos y
# localizados: nada de reescribir VisorAgente.cs. Cada enganche verifica que el
# punto donde va siga existiendo; si no, se detiene en vez de dejar el archivo a
# medias.
import io, sys

p = 'VisorAgente.cs'
s = io.open(p, encoding='utf-8').read()
original = s
hechos = []

def cambio(nombre, viejo, nuevo, obligatorio=True):
    global s
    if viejo not in s:
        if obligatorio:
            print("FALLO: no encontre el punto de '%s'" % nombre)
            sys.exit(1)
        print("ya estaba: %s" % nombre)
        return
    s = s.replace(viejo, nuevo, 1)
    hechos.append(nombre)

# 1. la clase pasa a partial para que la voz y las tareas vivan en sus archivos
cambio("clase partial",
       "    static class Programa\n    {",
       "    static partial class Programa\n    {")

# 2. interruptores de prueba en Main
cambio("argumentos de prueba",
       '                    if (args[i] == "--prueba-ventana") ventana = true;',
       '                    if (args[i] == "--prueba-ventana") ventana = true;\n'
       '                    if (args[i] == "--prueba-voz") { pruebaVoz = true; }\n'
       '                    if (args[i] == "--prueba-tareas") { pruebaTareas = true; }')

cambio("declaracion de los interruptores",
       '            bool overlayPrueba = false;',
       '            bool overlayPrueba = false;\n            bool pruebaVoz = false;\n            bool pruebaTareas = false;')

cambio("despacho de las pruebas",
       '                if (overlayPrueba) { Environment.Exit(PruebaOverlay()); return; }',
       '                if (overlayPrueba) { Environment.Exit(PruebaOverlay()); return; }\n'
       '                if (pruebaVoz) { Environment.Exit(PruebaVoz()); return; }\n'
       '                if (pruebaTareas) { Environment.Exit(PruebaTareas()); return; }')

# 3. arrancar voz y tareas despues de que existe la ventana y el aviso
cambio("arranque de voz y tareas",
       '                if (ArrancaEnBandeja()) Application.Run();',
       '                try { IniciarVoz(); } catch (Exception e) { Anotar("voz no arranco: " + e.Message); }\n'
       '                try { Tareas.Iniciar(); } catch (Exception e) { Anotar("tareas no arrancaron: " + e.Message); }\n'
       '                if (ArrancaEnBandeja()) Application.Run();')

# 4. las barras del aviso: nivel real del microfono cuando la voz esta activa
cambio("barras reales en el aviso",
       '            if (Estado == "en línea" || Estado == "escuchando")\n'
       '            {\n'
       '                if (fase % 4 == 0) objetivo = 0.18 + azar.NextDouble() * 0.82;\n'
       '                nivel += (objetivo - nivel) * 0.35;\n'
       '            }\n'
       '            else nivel += (0.08 - nivel) * 0.2;',
       '            if (Programa.VozActiva)\n'
       '            {\n'
       '                // Barras de verdad: el nivel sale del microfono, no de una animacion.\n'
       '                nivel += (Programa.NivelVoz - nivel) * 0.5;\n'
       '            }\n'
       '            else if (Estado == "en línea" || Estado == "escuchando")\n'
       '            {\n'
       '                if (fase % 4 == 0) objetivo = 0.18 + azar.NextDouble() * 0.82;\n'
       '                nivel += (objetivo - nivel) * 0.35;\n'
       '            }\n'
       '            else nivel += (0.08 - nivel) * 0.2;')

# 5. bandeja: escuchar siempre y las tareas guardadas, para dispararlas con un toque
cambio("menu de la bandeja",
       '                menuBandeja.Items.Add(itemModo);',
       '                menuBandeja.Items.Add(itemModo);\n'
       '                ToolStripMenuItem itemVoz = new ToolStripMenuItem("Escuchar siempre: " + (Programa.EscuchaSiempre ? "si" : "no"));\n'
       '                itemVoz.Click += new EventHandler(delegate(object o, EventArgs e)\n'
       '                {\n'
       '                    Programa.EscuchaSiempre = !Programa.EscuchaSiempre;\n'
       '                    itemVoz.Text = "Escuchar siempre: " + (Programa.EscuchaSiempre ? "si" : "no");\n'
       '                    Programa.Anotar("escucha permanente: " + (Programa.EscuchaSiempre ? "si" : "no"));\n'
       '                });\n'
       '                menuBandeja.Items.Add(itemVoz);\n'
       '                ToolStripMenuItem itemTareas = new ToolStripMenuItem("Tareas programadas");\n'
       '                menuBandeja.Opening += new System.ComponentModel.CancelEventHandler(delegate(object o, System.ComponentModel.CancelEventArgs ev)\n'
       '                {\n'
       '                    try\n'
       '                    {\n'
       '                        itemVoz.Text = "Escuchar siempre: " + (Programa.EscuchaSiempre ? "si" : "no");\n'
       '                        itemTareas.DropDownItems.Clear();\n'
       '                        List<string> nombres = Programa.Tareas.Nombres();\n'
       '                        if (nombres.Count == 0) itemTareas.DropDownItems.Add("(no hay tareas)");\n'
       '                        for (int i = 0; i < nombres.Count; i++)\n'
       '                        {\n'
       '                            string nombre = nombres[i];\n'
       '                            itemTareas.DropDownItems.Add("Correr: " + nombre, null, new EventHandler(delegate(object o2, EventArgs e2)\n'
       '                            {\n'
       '                                Programa.Tareas.Correr(Programa.Tareas.PorNombre(nombre), "bandeja");\n'
       '                            }));\n'
       '                        }\n'
       '                    }\n'
       '                    catch (Exception e) { Programa.Anotar("no pude armar el menu de tareas: " + e.Message); }\n'
       '                });\n'
       '                menuBandeja.Items.Add(itemTareas);')

# 6. ventana: boton de microfono (mantener para hablar) y de escucha permanente
cambio("botones de la ventana",
       '            Label equis = new Label();',
       '            Button micro = new Button();\n'
       '            micro.Text = "Micrófono";\n'
       '            micro.Location = new Point(20, 212);\n'
       '            micro.Size = new Size(150, 30);\n'
       '            micro.FlatStyle = FlatStyle.Flat;\n'
       '            micro.FlatAppearance.BorderSize = 0;\n'
       '            micro.BackColor = Color.FromArgb(30, 92, 74);\n'
       '            micro.ForeColor = Color.FromArgb(226, 246, 238);\n'
       '            micro.Font = new Font("Segoe UI Semibold", 9f);\n'
       '            micro.Cursor = Cursors.Hand;\n'
       '            using (GraphicsPath rm = Overlay.Redondo(new Rectangle(0, 0, micro.Width, micro.Height), 10)) micro.Region = new Region(rm);\n'
       '            micro.MouseDown += new MouseEventHandler(delegate(object o, MouseEventArgs e) { Programa.ToquePTT(true); });\n'
       '            micro.MouseUp += new MouseEventHandler(delegate(object o, MouseEventArgs e) { Programa.ToquePTT(false); });\n'
       '            Controls.Add(micro);\n'
       '\n'
       '            Button escuchar = new Button();\n'
       '            escuchar.Text = "Escuchar";\n'
       '            escuchar.Location = new Point(180, 212);\n'
       '            escuchar.Size = new Size(220, 30);\n'
       '            escuchar.FlatStyle = FlatStyle.Flat;\n'
       '            escuchar.FlatAppearance.BorderSize = 0;\n'
       '            escuchar.BackColor = Color.FromArgb(36, 44, 62);\n'
       '            escuchar.ForeColor = Color.FromArgb(226, 232, 244);\n'
       '            escuchar.Font = new Font("Segoe UI Semibold", 9f);\n'
       '            escuchar.Cursor = Cursors.Hand;\n'
       '            using (GraphicsPath re = Overlay.Redondo(new Rectangle(0, 0, escuchar.Width, escuchar.Height), 10)) escuchar.Region = new Region(re);\n'
       '            escuchar.Click += new EventHandler(delegate(object o, EventArgs e)\n'
       '            {\n'
       '                Programa.EscuchaSiempre = !Programa.EscuchaSiempre;\n'
       '                escuchar.Text = Programa.EscuchaSiempre ? "Escuchando (di Visor...)" : "Escuchar";\n'
       '            });\n'
       '            Controls.Add(escuchar);\n'
       '\n'
       '            Label equis = new Label();')

cambio("alto de la ventana",
       '            Size = new Size(420, 250);',
       '            Size = new Size(420, 252);')

if s != original:
    io.open(p, 'w', encoding='utf-8').write(s)
print("enganches puestos: " + ", ".join(hechos))
