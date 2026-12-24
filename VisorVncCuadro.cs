// Los cuadros de la pantalla pedidos por el protocolo VNC, en vez de CopyFromScreen.
//
// Por que: en esta maquina CopyFromScreen y DrawIconEx fallan (11:19:33 "no pude capturar la
// pantalla: CopyFromScreen Win32Exception"; 12:44 "cursor_visible=no drawiconex=no"). El
// servidor VNC si sabe como esta la pantalla y donde esta el cursor, asi que el cuadro se pide
// por RFB y el cursor se dibuja con la forma que manda el servidor (pseudo-encoding -239).
//
// Lo que se pide, y nada mas: formato de 32 bits (B,G,R,X), Raw y el cursor. Sin
// compresiones raras: el servidor local y la red son la misma maquina.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace Visor
{
    internal static class VncCuadro
    {
        const int CODIFICACION_RAW = 0;
        const int CODIFICACION_CURSOR = -239;   // RichCursor: la forma del cursor

        // Formato que se le pide al servidor: 32 bits, color de 24, B/G/R en ese orden en
        // memoria, que es justo lo que espera un Bitmap de Windows.
        internal static byte[] FormatoPedido()
        {
            byte[] f = new byte[20];
            f[0] = 0; // SetPixelFormat
            // 3 de relleno
            f[4] = 32;   // bits por pixel
            f[5] = 24;   // profundidad
            f[6] = 0;    // big endian: no
            f[7] = 1;    // color verdadero: si
            f[8] = 0; f[9] = 255;    // rojo max
            f[10] = 0; f[11] = 255;  // verde max
            f[12] = 0; f[13] = 255;  // azul max
            f[14] = 16;  // desplazamiento del rojo
            f[15] = 8;   // del verde
            f[16] = 0;   // del azul
            return f;
        }

        internal static byte[] EncodingsPedidos()
        {
            return new byte[] { 2, 0, 0, 2,
                0, 0, 0, (byte)CODIFICACION_RAW,
                (byte)0xff, (byte)0xff, (byte)0xff, (byte)(256 + CODIFICACION_CURSOR) };
        }

        internal static byte[] PedirCuadro(int ancho, int alto, bool incremental)
        {
            return new byte[] { 3, (byte)(incremental ? 1 : 0),
                0, 0, 0, 0,
                (byte)((ancho >> 8) & 0xff), (byte)(ancho & 0xff),
                (byte)((alto >> 8) & 0xff), (byte)(alto & 0xff) };
        }

        static int Entero32(byte[] b, int i)
        {
            return (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
        }

        static int Entero16(byte[] b, int i) { return (b[i] << 8) | b[i + 1]; }

        static void LeerExacto(NetworkStream s, byte[] b, int n)
        {
            int leidos = 0;
            while (leidos < n)
            {
                int r = s.Read(b, leidos, n - leidos);
                if (r <= 0) throw new IOException("el servidor cerro la conexion a media imagen");
                leidos += r;
            }
        }

        // Pide un cuadro completo y lo devuelve como Bitmap de 32 bits. El cursor se dibuja
        // con la forma que manda el servidor, en la posicion que dice el sistema.
        internal static Bitmap Pedir(string password, int puerto, int msMaximo, out string detalle)
        {
            detalle = "";
            TcpClient c = null;
            try
            {
                c = Vnc.Conectar(puerto);
                int ancho, alto;
                Vnc.Entrar(c, password, out ancho, out alto);
                if (ancho <= 0 || alto <= 0) { detalle = "el servidor no dijo el tamano de la pantalla"; return null; }
                NetworkStream s = c.GetStream();
                s.ReadTimeout = msMaximo;
                Escribir(s, FormatoPedido());
                Escribir(s, EncodingsPedidos());
                Escribir(s, PedirCuadro(ancho, alto, false));

                Bitmap bmp = new Bitmap(ancho, alto, PixelFormat.Format32bppRgb);
                BitmapData datos = bmp.LockBits(new Rectangle(0, 0, ancho, alto), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                try
                {
                    int porFila = datos.Stride;
                    byte[] fila = new byte[porFila];
                    int recibidos = 0;
                    DateTime limite = DateTime.Now.AddMilliseconds(msMaximo);
                    Bitmap cursor = null;
                    int cursorX = 0, cursorY = 0;
                    bool hayCursor = false;

                    while (recibidos < ancho * alto && DateTime.Now < limite)
                    {
                        byte[] cab = new byte[4];
                        LeerExacto(s, cab, 4);
                        if (cab[0] != 0) { detalle = "mensaje " + cab[0] + " en vez de un cuadro"; break; }
                        int rectangulos = Entero16(cab, 2);
                        for (int r = 0; r < rectangulos; r++)
                        {
                            byte[] rc = new byte[12];
                            LeerExacto(s, rc, 12);
                            int x = Entero16(rc, 0), y = Entero16(rc, 2);
                            int w = Entero16(rc, 4), h = Entero16(rc, 6);
                            int enc = Entero32(rc, 8);
                            if (enc == CODIFICACION_RAW)
                            {
                                int bytes = w * h * 4;
                                byte[] px = new byte[bytes];
                                LeerExacto(s, px, bytes);
                                for (int fy = 0; fy < h; fy++)
                                {
                                    int destinoY = y + fy;
                                    if (destinoY < 0 || destinoY >= alto) continue;
                                    int desde = fy * w * 4;
                                    int anchoBytes = w * 4;
                                    IntPtr p = new IntPtr(datos.Scan0.ToInt64() + (long)destinoY * porFila + (long)x * 4);
                                    Marshal.Copy(px, desde, p, anchoBytes);
                                }
                                recibidos += w * h;
                            }
                            else if (enc == CODIFICACION_CURSOR)
                            {
                                byte[] rc2 = new byte[4];
                                LeerExacto(s, rc2, 4);          // punto activo del cursor
                                cursorX = Entero16(rc2, 0);
                                cursorY = Entero16(rc2, 2);
                                byte[] px = new byte[w * h * 4];
                                LeerExacto(s, px, px.Length);
                                int filaMascara = (w + 7) / 8;
                                byte[] mascara = new byte[filaMascara * h];
                                LeerExacto(s, mascara, mascara.Length);
                                cursor = BitmapDelCursor(px, mascara, w, h, filaMascara);
                                hayCursor = true;
                            }
                            else
                            {
                                // No se pidio ninguna otra codificacion: si llega, no se sabe
                                // saltar sus bytes y el cuadro se corta aqui con el motivo.
                                detalle = "codificacion " + enc + " que no pedi";
                                throw new IOException(detalle);
                            }
                        }
                    }
                    // La forma del cursor suele venir en su PROPIO mensaje, despues del cuadro.
                    // Antes se salia del bucle en cuanto la pantalla estaba llena y la forma se
                    // quedaba sin leer: por eso salia "forma_cursor=no". Se espera un poco mas.
                    if (!hayCursor)
                    {
                        try
                        {
                            s.ReadTimeout = 400;
                            byte[] cab2 = new byte[4];
                            LeerExacto(s, cab2, 4);
                            if (cab2[0] == 0)
                            {
                                int rects2 = Entero16(cab2, 2);
                                for (int r2 = 0; r2 < rects2; r2++)
                                {
                                    byte[] rc3 = new byte[12];
                                    LeerExacto(s, rc3, 12);
                                    int w3 = Entero16(rc3, 4), h3 = Entero16(rc3, 6);
                                    int enc3 = Entero32(rc3, 8);
                                    if (enc3 == CODIFICACION_CURSOR)
                                    {
                                        byte[] rc4 = new byte[4];
                                        LeerExacto(s, rc4, 4);
                                        cursorX = Entero16(rc4, 0);
                                        cursorY = Entero16(rc4, 2);
                                        byte[] px3 = new byte[w3 * h3 * 4];
                                        LeerExacto(s, px3, px3.Length);
                                        int fm3 = (w3 + 7) / 8;
                                        byte[] m3 = new byte[fm3 * h3];
                                        LeerExacto(s, m3, m3.Length);
                                        cursor = BitmapDelCursor(px3, m3, w3, h3, fm3);
                                        hayCursor = true;
                                    }
                                    else
                                    {
                                        // Otro rectangulo del cuadro: se lee y se tira, no hace falta.
                                        if (enc3 == CODIFICACION_RAW)
                                        {
                                            byte[] sobra = new byte[w3 * h3 * 4];
                                            LeerExacto(s, sobra, sobra.Length);
                                        }
                                        else break;
                                    }
                                }
                            }
                        }
                        catch { }
                        finally { try { s.ReadTimeout = msMaximo; } catch { } }
                    }

                    bool dibujado = false, conPosicion = false;
                    if (hayCursor && cursor != null)
                    {
                        int cx = 0, cy = 0;
                        if (Programa.PosicionDelCursorEnPantalla(out cx, out cy))
                        {
                            using (Graphics g = Graphics.FromImage(bmp))
                            {
                                g.DrawImageUnscaled(cursor, cx - cursorX, cy - cursorY);
                            }
                            dibujado = true;
                            conPosicion = true;
                            detalle = "cuadro por vnc " + ancho + "x" + alto + " forma_cursor=si";
                        }
                        else detalle = "cuadro por vnc " + ancho + "x" + alto + " forma_cursor=si (sin posicion del cursor)";
                        cursor.Dispose();
                    }
                    else detalle = "cuadro por vnc " + ancho + "x" + alto + " forma_cursor=no";
                    // Este cuadro tambien lleva el cursor real dentro, igual que el de GDI: se
                    // avisa con la misma marca. Si no se avisara, el portal pintaria su flecha
                    // encima del cursor de verdad y se verian dos.
                    if (!dibujado) { int cx2 = 0, cy2 = 0; conPosicion = Programa.PosicionDelCursorEnPantalla(out cx2, out cy2); }
                    Programa.MarcarElCursorDelCuadro(dibujado, conPosicion);
                }
                finally { bmp.UnlockBits(datos); }
                return bmp;
            }
            catch (Exception e)
            {
                detalle = Corto(e);
                return null;
            }
            finally { try { if (c != null) c.Close(); } catch { } }
        }

        // La forma del cursor: pixeles de 32 bits y una mascara de un bit que dice que pixeles
        // se ven. Se pasa a un Bitmap con transparencia.
        static Bitmap BitmapDelCursor(byte[] px, byte[] mascara, int w, int h, int filaMascara)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte[] salida = new byte[d.Stride * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w * 4 + x * 4;
                        int o = y * d.Stride + x * 4;
                        byte bit = mascara[y * filaMascara + (x / 8)];
                        bool visible = ((bit >> (7 - (x % 8))) & 1) == 1;
                        salida[o] = px[i];
                        salida[o + 1] = px[i + 1];
                        salida[o + 2] = px[i + 2];
                        salida[o + 3] = (byte)(visible ? 255 : 0);
                    }
                }
                Marshal.Copy(salida, 0, d.Scan0, salida.Length);
            }
            finally { b.UnlockBits(d); }
            return b;
        }

        static void Escribir(NetworkStream s, byte[] b)
        {
            s.Write(b, 0, b.Length);
            s.Flush();
        }

        static string Corto(Exception e)
        {
            string m = e == null ? "" : (e.Message == null ? "" : e.Message);
            m = m.Replace("\r", " ").Replace("\n", " ").Trim();
            if (m.Length > 160) m = m.Substring(0, 160);
            return m;
        }
    }
}
