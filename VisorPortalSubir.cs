using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Visor
{
    // Subir archivos al portal local (POST /a/archivo/<nombre> con x-visor-token).
    // Recorre la carpeta de proveedores, manda un archivo por peticion y deja una linea de
    // bitacora por archivo con el nombre, los bytes y si subio o por que no. Al final, el total.
    // Los originales solo se leen: no se mueven, no se renombran, no se borran.
    internal static partial class Programa
    {
        internal const int TopeBytesPorArchivo = 300 * 1024 * 1024;   // el tope del portal
        internal const int UmbralDePartes = 8 * 1024 * 1024;            // de aqui para arriba, por partes
        internal const int LargoMaximoDelNombre = 160;

        // Solo para la prueba: no se sube nada de verdad.
        internal static string CarpetaSubidaForzada = "";
        internal static int TopeSubidaForzado = 0;
        internal static int UmbralPartesForzado = 0;
        internal static int RespuestaRegistroForzada = 0;   // 0 = normal
        internal static int PuertoSubidaForzado = 0;
        internal static string TokenSubidaForzado = null;

        internal static string CarpetaDeProveedores()
        {
            if (CarpetaSubidaForzada.Length > 0) return CarpetaSubidaForzada;
            try { return Path.Combine(CarpetaDelPortal(), "Docu", "Proveedores"); }
            catch { return ""; }
        }

        // Las MISMAS reglas que el portal (nombreArchivoOk en portal.js): lo unico que no se
        // acepta es lo que puede salirse de la carpeta. Los acentos y todo lo demas si: son
        // archivos del usuario y se llaman como se llaman.
        internal static bool NombreAceptable(string nombre, out string motivo)
        {
            motivo = "";
            string n = (nombre == null ? "" : nombre.Trim());
            if (n.Length == 0) { motivo = "sin nombre"; return false; }
            if (n.Length > LargoMaximoDelNombre) { motivo = "el nombre pasa de " + LargoMaximoDelNombre + " caracteres"; return false; }
            if (n == "." || n == "..") { motivo = "el nombre es \"" + n + "\""; return false; }
            for (int i = 0; i < n.Length; i++)
            {
                char c = n[i];
                if (c == '/' || c == '\\') { motivo = "el nombre lleva una diagonal"; return false; }
                if (c < ' ') { motivo = "el nombre lleva un caracter de control"; return false; }
            }
            return true;
        }

        static string TokenParaSubir()
        {
            if (TokenSubidaForzado != null) return TokenSubidaForzado;
            try { return TokenMaquina; } catch { return ""; }
        }

        static int PuertoParaSubir(string carpeta)
        {
            if (PuertoSubidaForzado > 0) return PuertoSubidaForzado;
            return PuertoDelPortal(carpeta);
        }

        // El portal exige que la maquina registre su token una vez (POST /a/registrar con
        // x-visor-token y {"id":"<maquina>"}). Sin eso todo /a/archivo contesta 401.
        internal static string RegistrarLaMaquina(int puerto)
        {
            if (RespuestaRegistroForzada == 401) return "el portal contesto 401 {\"error\":\"token_distinto\"}";
            if (RespuestaRegistroForzada == 200) return "";
            try
            {
                string url = "http://127.0.0.1:" + puerto + "/a/registrar";
                byte[] datos = Encoding.UTF8.GetBytes("{\"id\":\"" + Esc(Id) + "\"}");
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 15000;
                req.ReadWriteTimeout = 15000;
                try { req.Proxy = null; } catch { }
                string token = TokenParaSubir();
                if (token.Length > 0) { try { req.Headers["x-visor-token"] = token; } catch { } }
                req.ContentLength = datos.Length;
                using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string cuerpo = sr.ReadToEnd();
                    int codigo = (int)r.StatusCode;
                    if (codigo >= 200 && codigo <= 299) return "";
                    return "el portal contesto " + codigo + " " + Corto(cuerpo);
                }
            }
            catch (WebException e)
            {
                try
                {
                    HttpWebResponse r = e.Response as HttpWebResponse;
                    if (r != null)
                    {
                        string detalle = "";
                        using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) detalle = Corto(sr.ReadToEnd());
                        return "el portal contesto " + (int)r.StatusCode + (detalle.Length > 0 ? " " + detalle : "");
                    }
                }
                catch { }
                return "no pude registrarme: " + Corto(e.Message);
            }
            catch (Exception e) { return "no pude registrarme: " + Corto(e.Message); }
        }

        // Sube un archivo. Devuelve "" si subio, o el motivo por el que no.
        // Arriba de 8 MB va por partes, leyendo el archivo a trozos y escribiendo al flujo de la
        // peticion: asi un video de 200 MB no se carga en memoria. El portal guarda el cuerpo
        // tal cual llega, sin juntarlo tampoco.
        internal static string SubirUnArchivo(string ruta, string nombre, int puerto, out bool porPartes)
        {
            porPartes = false;
            try
            {
                FileInfo fi = new FileInfo(ruta);
                if (!fi.Exists) return "ya no esta";
                int tope = TopeSubidaForzado > 0 ? TopeSubidaForzado : TopeBytesPorArchivo;
                int umbral = UmbralPartesForzado > 0 ? UmbralPartesForzado : UmbralDePartes;
                if (fi.Length == 0) return "esta vacio (0 bytes)";
                if (fi.Length > tope) return "pasa del tope (" + fi.Length + " bytes; el tope es " + tope + ")";
                porPartes = fi.Length > umbral;
                string url = "http://127.0.0.1:" + puerto + "/a/archivo/" + Uri.EscapeDataString(nombre);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/octet-stream";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 600000;
                req.ReadWriteTimeout = 600000;
                try { req.Proxy = null; } catch { }
                string token = TokenParaSubir();
                if (token.Length > 0) { try { req.Headers["x-visor-token"] = token; } catch { } }
                req.ContentLength = fi.Length;
                if (porPartes)
                {
                    req.AllowWriteStreamBuffering = false;
                    req.SendChunked = false;
                    using (Stream destino = req.GetRequestStream())
                    using (FileStream origen = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024))
                    {
                        byte[] trozo = new byte[64 * 1024];
                        int n;
                        while ((n = origen.Read(trozo, 0, trozo.Length)) > 0) destino.Write(trozo, 0, n);
                    }
                }
                else
                {
                    byte[] datos = File.ReadAllBytes(ruta);
                    using (Stream s = req.GetRequestStream()) s.Write(datos, 0, datos.Length);
                }
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                {
                    string cuerpo = sr.ReadToEnd();
                    int codigo = (int)r.StatusCode;
                    if (codigo < 200 || codigo > 299) return "el portal contesto " + codigo + " " + Corto(cuerpo);
                    return "";
                }
            }
            catch (WebException e)
            {
                try
                {
                    HttpWebResponse r = e.Response as HttpWebResponse;
                    if (r != null)
                    {
                        string detalle = "";
                        using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) detalle = Corto(sr.ReadToEnd());
                        return "el portal contesto " + (int)r.StatusCode + (detalle.Length > 0 ? " " + detalle : "");
                    }
                }
                catch { }
                return "no pude subirlo: " + Corto(e.Message);
            }
            catch (Exception e) { return "no pude subirlo: " + Corto(e.Message); }
        }

        // Recorre la carpeta (con subcarpetas), registra el token y sube todo. Devuelve el texto
        // de la bitacora: una linea por archivo y el total al final.
        internal static string SubirLosArchivosDeProveedores()
        {
            List<string> lineas = new List<string>();
            string carpeta = CarpetaDeProveedores();
            if (carpeta.Length == 0 || !Directory.Exists(carpeta))
            {
                string falta = "subir archivos: NO PUDE (no existe la carpeta " + (carpeta.Length > 0 ? carpeta : "de proveedores") + ")";
                try { AnotarConsola(falta); } catch { }
                return falta;
            }
            int puerto = PuertoParaSubir(carpeta);
            // Primero el registro: sin el, el portal contesta 401 a cada archivo. Si no se
            // registra, NO se insiste: se dice y se para.
            string registro = RegistrarLaMaquina(puerto);
            if (registro.Length > 0)
            {
                string noReg = "subir archivos: NO PUDE (no registre el token de esta maquina en el portal: " + registro + "); no subi nada";
                try { AnotarConsola(noReg); } catch { }
                return noReg;
            }
            lineas.Add("subir archivos: token de la maquina registrado en el portal");
            string[] todos;
            try { todos = Directory.GetFiles(carpeta, "*", SearchOption.AllDirectories); }
            catch (Exception e)
            {
                string fallo = "subir archivos: NO PUDE (no pude leer la carpeta " + carpeta + ": " + Corto(e.Message) + ")";
                try { AnotarConsola(fallo); } catch { }
                return fallo;
            }
            Array.Sort(todos, StringComparer.OrdinalIgnoreCase);
            int bien = 0;
            int mal = 0;
            for (int i = 0; i < todos.Length; i++)
            {
                string ruta = todos[i];
                string nombre = Path.GetFileName(ruta);
                string relativa = ruta;
                try { relativa = ruta.Substring(carpeta.Length).TrimStart('\\', '/'); } catch { }
                string motivoNombre;
                string motivo;
                bool porPartes = false;
                if (!NombreAceptable(nombre, out motivoNombre)) motivo = motivoNombre;
                else motivo = SubirUnArchivo(ruta, nombre, puerto, out porPartes);
                long bytes = 0;
                try { bytes = new FileInfo(ruta).Length; } catch { }
                string comoVa = porPartes ? " (por partes)" : "";
                if (motivo.Length == 0) { bien++; lineas.Add("subir archivos: " + relativa + " (" + bytes + " bytes" + comoVa + ") subio 200"); }
                else { mal++; lineas.Add("subir archivos: " + relativa + " (" + bytes + " bytes" + comoVa + ") NO subio: " + motivo); }
            }
            string total = "subir archivos: " + bien + " de " + (bien + mal) + " subieron, " + mal + " no (carpeta " + carpeta + ", puerto " + puerto + ")";
            if (todos.Length == 0) total = "subir archivos: no hay archivos en " + carpeta;
            lineas.Add(total);
            try { for (int i = 0; i < lineas.Count; i++) AnotarConsola(lineas[i]); } catch { }
            return string.Join("\n", lineas.ToArray());
        }

        // ---------- prueba ----------
        // Un servidor de mentira en 127.0.0.1 que apunta lo que le llega. Comprueba el registro
        // previo, que sube lo que vale (acentos y ".." incluidos), que recorre la subcarpeta,
        // que el token viaja, que el grande va por partes y llega entero, que el vacio y el de
        // nombre larguisimo no se suben y se dice por que, y que con 401 en el registro no se
        // sube nada. Escribe el resultado y devuelve 0 o 1.
        internal static int PruebaDeSubirArchivos()
        {
            List<string> diario = new List<string>();
            TcpListener servidor = null;
            try
            {
                servidor = new TcpListener(IPAddress.Loopback, 0);
                servidor.Start();
                int puerto = ((IPEndPoint)servidor.LocalEndpoint).Port;
                int[] modo = new int[] { 200 };   // lo que contesta /a/registrar
                System.Threading.Thread hilo = new System.Threading.Thread(delegate ()
                {
                    try
                    {
                        while (true)
                        {
                            TcpClient c = servidor.AcceptTcpClient();
                            try
                            {
                                using (c)
                                using (NetworkStream ns = c.GetStream())
                                {
                                    ns.ReadTimeout = 5000;
                                    StringBuilder cabecera = new StringBuilder();
                                    byte[] uno = new byte[1];
                                    while (true)
                                    {
                                        int n = ns.Read(uno, 0, 1);
                                        if (n <= 0) break;
                                        cabecera.Append((char)uno[0]);
                                        string t = cabecera.ToString();
                                        if (t.EndsWith("\r\n\r\n", StringComparison.Ordinal)) break;
                                        if (t.Length > 65536) break;
                                    }
                                    string cab = cabecera.ToString();
                                    string[] partes = cab.Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
                                    string peticion = partes.Length > 0 ? partes[0] : "";
                                    int largo = 0;
                                    string token = "";
                                    for (int i = 1; i < partes.Length; i++)
                                    {
                                        if (partes[i].StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) int.TryParse(partes[i].Substring(15).Trim(), out largo);
                                        if (partes[i].StartsWith("x-visor-token:", StringComparison.OrdinalIgnoreCase)) token = partes[i].Substring(14).Trim();
                                    }
                                    byte[] cuerpo = new byte[largo];
                                    int leido = 0;
                                    while (leido < largo)
                                    {
                                        int n = ns.Read(cuerpo, leido, largo - leido);
                                        if (n <= 0) break;
                                        leido += n;
                                    }
                                    string cuerpoTexto = "";
                                    try { cuerpoTexto = Encoding.UTF8.GetString(cuerpo); } catch { }
                                    bool esRegistro = peticion.IndexOf("/a/registrar", StringComparison.Ordinal) >= 0;
                                    int codigo = 200;
                                    string respuesta = "{}";
                                    if (esRegistro)
                                    {
                                        codigo = modo[0];
                                        respuesta = codigo == 200 ? "{\"ok\":true,\"registrada\":true}" : "{\"ok\":false,\"error\":\"token_distinto\"}";
                                    }
                                    lock (diario) diario.Add(peticion + " | bytes=" + leido + " | token=" + token + " | cuerpo=" + Corto(cuerpoTexto) + " | -> " + codigo);
                                    byte[] rb = Encoding.UTF8.GetBytes(respuesta);
                                    string cabeceraResp = "HTTP/1.1 " + codigo + " X\r\nContent-Type: application/json\r\nContent-Length: " + rb.Length + "\r\nConnection: close\r\n\r\n";
                                    byte[] rc = Encoding.UTF8.GetBytes(cabeceraResp);
                                    ns.Write(rc, 0, rc.Length);
                                    ns.Write(rb, 0, rb.Length);
                                    ns.Flush();
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                });
                hilo.IsBackground = true;
                hilo.Start();

                string raiz = Path.Combine(Path.GetTempPath(), "prueba-subir-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path.Combine(raiz, "sub"));
                File.WriteAllText(Path.Combine(raiz, "factura enero.pdf"), "contenido-uno");
                File.WriteAllText(Path.Combine(raiz, "sub", "Instructivo GIS (Conversión de Planos).pdf"), "ABCDE");
                File.WriteAllText(Path.Combine(raiz, "Rentas v2.0..pdf"), "XYZ");
                File.WriteAllText(Path.Combine(raiz, "vacio.txt"), "");
                File.WriteAllBytes(Path.Combine(raiz, "grande.bin"), new byte[5000]);
                File.WriteAllText(Path.Combine(raiz, new string('x', 170) + ".txt"), "no debe subir");

                CarpetaSubidaForzada = raiz;
                PuertoSubidaForzado = puerto;
                TokenSubidaForzado = "token-de-prueba";
                TopeSubidaForzado = 0;
                UmbralPartesForzado = 1000;
                RespuestaRegistroForzada = 0;
                string texto = SubirLosArchivosDeProveedores();
                System.Threading.Thread.Sleep(400);
                List<string> visto;
                lock (diario) visto = new List<string>(diario);
                string junto = string.Join("\n", visto.ToArray());
                int subidas = 0;
                for (int i = 0; i < visto.Count; i++) if (visto[i].IndexOf("/a/archivo/", StringComparison.Ordinal) >= 0) subidas++;

                // Ahora el caso 401: el portal no acepta el token y no se sube NADA.
                lock (diario) diario.Clear();
                modo[0] = 401;
                string texto401 = SubirLosArchivosDeProveedores();
                System.Threading.Thread.Sleep(300);
                List<string> visto401;
                lock (diario) visto401 = new List<string>(diario);
                int subidas401 = 0;
                for (int i = 0; i < visto401.Count; i++) if (visto401[i].IndexOf("/a/archivo/", StringComparison.Ordinal) >= 0) subidas401++;

                CarpetaSubidaForzada = "";
                PuertoSubidaForzado = 0;
                TokenSubidaForzado = null;
                TopeSubidaForzado = 0;
                UmbralPartesForzado = 0;
                RespuestaRegistroForzada = 0;

                List<string> fallos = new List<string>();
                if (junto.IndexOf("/a/registrar", StringComparison.Ordinal) < 0) fallos.Add("no registro el token antes de subir");
                if (junto.IndexOf("token=token-de-prueba", StringComparison.Ordinal) < 0) fallos.Add("no mando el token x-visor-token");
                if (junto.IndexOf("\"id\":\"", StringComparison.Ordinal) < 0) fallos.Add("el registro no lleva el id de la maquina");
                if (subidas != 4) fallos.Add("esperaba 4 subidas y hubo " + subidas + ": " + junto);
                if (junto.IndexOf("factura%20enero.pdf", StringComparison.Ordinal) < 0) fallos.Add("no subio el archivo bueno de la raiz");
                // Uri.EscapeDataString escapa los parentesis (%28 %29) y los acentos (%C3%B3):
                // se comprueba el nombre tal como viaja, sin depender de cual de las dos formas use.
                bool subioAcento = junto.IndexOf("Instructivo", StringComparison.Ordinal) >= 0
                    && (junto.IndexOf("%C3%B3", StringComparison.OrdinalIgnoreCase) >= 0 || junto.IndexOf("Conversión", StringComparison.Ordinal) >= 0);
                if (!subioAcento) fallos.Add("no subio el nombre con acento y parentesis");
                if (junto.IndexOf("Rentas%20v2.0..pdf", StringComparison.Ordinal) < 0) fallos.Add("no subio el nombre con dos puntos");
                if (junto.IndexOf("bytes=5000", StringComparison.Ordinal) < 0) fallos.Add("el archivo grande no llego entero por partes");
                if (junto.IndexOf("bytes=13", StringComparison.Ordinal) < 0) fallos.Add("los bytes del archivo bueno no cuadran");
                if (texto.IndexOf("grande.bin (5000 bytes (por partes)) subio 200", StringComparison.Ordinal) < 0) fallos.Add("no dijo que el grande fue por partes");
                if (texto.IndexOf("pasa de 160 caracteres", StringComparison.Ordinal) < 0) fallos.Add("no dijo por que rechazo el nombre larguisimo");
                if (texto.IndexOf("esta vacio", StringComparison.Ordinal) < 0) fallos.Add("no dijo que el vacio no se sube");
                if (texto.IndexOf("4 de 6 subieron, 2 no", StringComparison.Ordinal) < 0) fallos.Add("el total no cuadra");
                if (subidas401 != 0) fallos.Add("con 401 en el registro subio " + subidas401 + " archivos; no tenia que subir ninguno");
                if (texto401.IndexOf("no registre el token de esta maquina", StringComparison.Ordinal) < 0) fallos.Add("con 401 no lo dijo con esas palabras");
                string[] nombres = new string[] { "Instructivo GIS (Conversión de Planos).pdf", "Rentas v2.0..pdf", "a/b.pdf", "..", "." };
                bool[] esperado = new bool[] { true, true, false, false, false };
                for (int i = 0; i < nombres.Length; i++)
                {
                    string m;
                    bool vale = NombreAceptable(nombres[i], out m);
                    if (vale != esperado[i]) fallos.Add("las reglas de nombre fallan con \"" + nombres[i] + "\" (dijo " + vale + ")");
                }
                try { Directory.Delete(raiz, true); } catch { }

                string salida;
                if (fallos.Count > 0) salida = "FALLO la prueba de subir archivos:\n" + string.Join("\n", fallos.ToArray()) + "\n--- bitacora ---\n" + texto + "\n--- con 401 ---\n" + texto401 + "\n--- peticiones ---\n" + junto;
                else salida = "subir archivos: la prueba paso\n" + texto;
                Console.Write(salida);
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-subir.txt"), salida); } catch { }
                return fallos.Count == 0 ? 0 : 1;
            }
            catch (Exception e)
            {
                string salida = "FALLO la prueba de subir archivos: " + Corto(e.ToString());
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-subir.txt"), salida); } catch { }
                return 1;
            }
            finally
            {
                CarpetaSubidaForzada = "";
                PuertoSubidaForzado = 0;
                TokenSubidaForzado = null;
                TopeSubidaForzado = 0;
                UmbralPartesForzado = 0;
                RespuestaRegistroForzada = 0;
                try { if (servidor != null) servidor.Stop(); } catch { }
            }
        }
    }
}
