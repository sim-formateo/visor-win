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
        internal const int TopeBytesPorArchivo = 25 * 1024 * 1024;
        internal const int LargoMaximoDelNombre = 160;

        // Solo para la prueba: no se sube nada de verdad.
        internal static string CarpetaSubidaForzada = "";
        internal static int TopeSubidaForzado = 0;
        internal static int PuertoSubidaForzado = 0;
        internal static string TokenSubidaForzado = null;

        internal static string CarpetaDeProveedores()
        {
            if (CarpetaSubidaForzada.Length > 0) return CarpetaSubidaForzada;
            try { return Path.Combine(CarpetaDelPortal(), "Docu", "Proveedores"); }
            catch { return ""; }
        }

        // Letras, digitos, espacio, punto, guion, guion bajo, parentesis y corchetes. Sin barras
        // ni "..": el nombre viaja en la ruta de la peticion.
        internal static bool NombreAceptable(string nombre, out string motivo)
        {
            motivo = "";
            if (string.IsNullOrEmpty(nombre)) { motivo = "sin nombre"; return false; }
            if (nombre.Length > LargoMaximoDelNombre) { motivo = "el nombre pasa de " + LargoMaximoDelNombre + " caracteres"; return false; }
            if (nombre == "." || nombre == ".." || nombre.IndexOf("..", StringComparison.Ordinal) >= 0) { motivo = "el nombre lleva \"..\""; return false; }
            for (int i = 0; i < nombre.Length; i++)
            {
                char c = nombre[i];
                bool vale = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
                    || c == ' ' || c == '.' || c == '-' || c == '_' || c == '(' || c == ')' || c == '[' || c == ']';
                if (!vale) { motivo = "el nombre lleva un caracter que no vale (\"" + c + "\")"; return false; }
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

        // Sube un archivo. Devuelve "" si subio, o el motivo por el que no.
        internal static string SubirUnArchivo(string ruta, string nombre, int puerto)
        {
            try
            {
                FileInfo fi = new FileInfo(ruta);
                if (!fi.Exists) return "ya no esta";
                int tope = TopeSubidaForzado > 0 ? TopeSubidaForzado : TopeBytesPorArchivo;
                if (fi.Length == 0) return "esta vacio (0 bytes)";
                if (fi.Length > tope) return "pasa del tope (" + fi.Length + " bytes; el tope es " + tope + ")";
                byte[] datos = File.ReadAllBytes(ruta);
                string url = "http://127.0.0.1:" + puerto + "/a/archivo/" + Uri.EscapeDataString(nombre);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/octet-stream";
                req.UserAgent = "Visor/" + Version;
                req.Timeout = 60000;
                req.ReadWriteTimeout = 60000;
                req.AllowWriteStreamBuffering = true;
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
                    if (codigo < 200 || codigo > 299) return "el portal contesto " + codigo + " " + Corto(cuerpo);
                    return "";
                }
            }
            catch (WebException e)
            {
                string detalle = "";
                try
                {
                    HttpWebResponse r = e.Response as HttpWebResponse;
                    if (r != null)
                    {
                        using (StreamReader sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) detalle = Corto(sr.ReadToEnd());
                        return "el portal contesto " + (int)r.StatusCode + (detalle.Length > 0 ? " " + detalle : "");
                    }
                }
                catch { }
                return "no pude subirlo: " + Corto(e.Message);
            }
            catch (Exception e) { return "no pude subirlo: " + Corto(e.Message); }
        }

        // Recorre la carpeta (con subcarpetas) y sube todo. Devuelve el texto de la bitacora.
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
                if (!NombreAceptable(nombre, out motivoNombre)) motivo = motivoNombre;
                else motivo = SubirUnArchivo(ruta, nombre, puerto);
                long bytes = 0;
                try { bytes = new FileInfo(ruta).Length; } catch { }
                if (motivo.Length == 0) { bien++; lineas.Add("subir archivos: " + relativa + " (" + bytes + " bytes) subio"); }
                else { mal++; lineas.Add("subir archivos: " + relativa + " (" + bytes + " bytes) NO subio: " + motivo); }
            }
            string total = "subir archivos: " + bien + " de " + (bien + mal) + " subieron, " + mal + " no (carpeta " + carpeta + ", puerto " + puerto + ")";
            if (todos.Length == 0) total = "subir archivos: no hay archivos en " + carpeta;
            lineas.Add(total);
            try { for (int i = 0; i < lineas.Count; i++) AnotarConsola(lineas[i]); } catch { }
            return string.Join("\n", lineas.ToArray());
        }

        // ---------- prueba ----------
        // Un servidor de mentira en 127.0.0.1 que apunta lo que le llega. Comprueba: se sube lo
        // que vale, se recorre la subcarpeta, el token viaja, el grande y el de nombre raro NO se
        // suben y se dice por que, y el total cuadra. Escribe el resultado y devuelve 0 o 1.
        internal static int PruebaDeSubirArchivos()
        {
            string salida = "";
            List<string> diario = new List<string>();
            TcpListener servidor = null;
            System.Threading.Thread hilo = null;
            try
            {
                int puerto = 0;
                servidor = new TcpListener(IPAddress.Loopback, 0);
                servidor.Start();
                puerto = ((IPEndPoint)servidor.LocalEndpoint).Port;
                hilo = new System.Threading.Thread(delegate ()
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
                                    lock (diario) diario.Add(peticion + " | bytes=" + leido + " | token=" + token);
                                    byte[] resp = Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
                                    ns.Write(resp, 0, resp.Length);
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
                File.WriteAllBytes(Path.Combine(raiz, "sub", "carta (2).txt"), new byte[] { 65, 66, 67, 68, 69 });
                File.WriteAllText(Path.Combine(raiz, "nombre raro;x.txt"), "no debe subir");
                File.WriteAllText(Path.Combine(raiz, "vacio.txt"), "");
                // El tope se baja para no escribir 25 MB en la prueba.
                byte[] grande = new byte[5000];
                File.WriteAllBytes(Path.Combine(raiz, "grande.bin"), grande);

                CarpetaSubidaForzada = raiz;
                PuertoSubidaForzado = puerto;
                TokenSubidaForzado = "token-de-prueba";
                TopeSubidaForzado = 4000;
                string texto = SubirLosArchivosDeProveedores();
                CarpetaSubidaForzada = "";
                PuertoSubidaForzado = 0;
                TokenSubidaForzado = null;
                TopeSubidaForzado = 0;

                System.Threading.Thread.Sleep(300);
                List<string> visto;
                lock (diario) visto = new List<string>(diario);

                List<string> fallos = new List<string>();
                if (visto.Count != 2) fallos.Add("esperaba 2 subidas y hubo " + visto.Count + ": " + string.Join(" / ", visto.ToArray()));
                string junto = string.Join("\n", visto.ToArray());
                if (junto.IndexOf("factura%20enero.pdf", StringComparison.Ordinal) < 0) fallos.Add("no subio el archivo bueno de la raiz");
                if (junto.IndexOf("carta%20(2).txt", StringComparison.Ordinal) < 0) fallos.Add("no recorrio la subcarpeta");
                if (junto.IndexOf("bytes=13", StringComparison.Ordinal) < 0) fallos.Add("los bytes del archivo bueno no cuadran");
                if (junto.IndexOf("bytes=5", StringComparison.Ordinal) < 0) fallos.Add("los bytes del archivo de la subcarpeta no cuadran");
                if (junto.IndexOf("token=token-de-prueba", StringComparison.Ordinal) < 0) fallos.Add("no mando el token x-visor-token");
                if (junto.IndexOf("raro", StringComparison.OrdinalIgnoreCase) >= 0) fallos.Add("subio un archivo con nombre que no vale");
                if (junto.IndexOf("grande", StringComparison.OrdinalIgnoreCase) >= 0) fallos.Add("subio un archivo que pasa del tope");
                if (texto.IndexOf("nombre raro;x.txt", StringComparison.Ordinal) < 0) fallos.Add("no nombro el archivo rechazado");
                if (texto.IndexOf("caracter que no vale", StringComparison.Ordinal) < 0) fallos.Add("no dijo por que rechazo el nombre");
                if (texto.IndexOf("pasa del tope", StringComparison.Ordinal) < 0) fallos.Add("no dijo por que rechazo el grande");
                if (texto.IndexOf("esta vacio", StringComparison.Ordinal) < 0) fallos.Add("no dijo que el vacio no se sube");
                if (texto.IndexOf("2 de 5 subieron, 3 no", StringComparison.Ordinal) < 0) fallos.Add("el total no cuadra");
                try { Directory.Delete(raiz, true); } catch { }

                salida = string.Join("\n", fallos.ToArray());
                if (fallos.Count > 0)
                {
                    salida = "FALLO la prueba de subir archivos:\n" + salida + "\n--- bitacora ---\n" + texto + "\n--- peticiones ---\n" + junto;
                }
                else
                {
                    salida = "subir archivos: la prueba paso\n" + texto;
                }
                Console.Write(salida);
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-subir.txt"), salida); } catch { }
                return fallos.Count == 0 ? 0 : 1;
            }
            catch (Exception e)
            {
                salida = "FALLO la prueba de subir archivos: " + Corto(e.ToString());
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "prueba-subir.txt"), salida); } catch { }
                return 1;
            }
            finally
            {
                CarpetaSubidaForzada = "";
                PuertoSubidaForzado = 0;
                TokenSubidaForzado = null;
                TopeSubidaForzado = 0;
                try { if (servidor != null) servidor.Stop(); } catch { }
            }
        }
    }
}
