// Cliente RFB (VNC) minimo, del lado del agente, para hablar con el servidor VNC que corre
// como servicio en la misma maquina (127.0.0.1:5900).
//
// Por que existe: en esta maquina SendInput, SetCursorPos, mouse_event y CopyFromScreen
// fallan en silencio (codigo=0, win32=183). Un servicio VNC si inyecta en la sesion de la
// consola, asi que el agente manda los eventos por el protocolo VNC en vez de por Win32.
//
// Lo que implementa, y nada mas:
//   - saludo RFB 3.8 (y 3.3/3.7, que es lo que mande el servidor)
//   - autenticacion VNC (tipo 2): reto de 16 bytes cifrado con DES de clave fija
//   - ClientInit / ServerInit (para saber el tamano de la pantalla)
//   - PointerEvent (boton, x, y) y KeyEvent
// El DES va aqui escrito entero: .NET rechaza las claves debiles y VNC usa claves de 8
// bytes que pueden serlo, asi que no se puede usar el de la plataforma.
using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Visor
{
    // DES de libro (FIPS 46-3), ECB, un bloque de 8 bytes. Es lo unico que necesita el
    // saludo de VNC. Sin tablas magicas de 64 bits: bits en arreglos, que se lee.
    internal static class Des
    {
        static readonly int[] IP = new int[] {
            58,50,42,34,26,18,10,2, 60,52,44,36,28,20,12,4,
            62,54,46,38,30,22,14,6, 64,56,48,40,32,24,16,8,
            57,49,41,33,25,17,9,1, 59,51,43,35,27,19,11,3,
            61,53,45,37,29,21,13,5, 63,55,47,39,31,23,15,7 };

        static readonly int[] FP = new int[] {
            40,8,48,16,56,24,64,32, 39,7,47,15,55,23,63,31,
            38,6,46,14,54,22,62,30, 37,5,45,13,53,21,61,29,
            36,4,44,12,52,20,60,28, 35,3,43,11,51,19,59,27,
            34,2,42,10,50,18,58,26, 33,1,41,9,49,17,57,25 };

        static readonly int[] E = new int[] {
            32,1,2,3,4,5, 4,5,6,7,8,9, 8,9,10,11,12,13, 12,13,14,15,16,17,
            16,17,18,19,20,21, 20,21,22,23,24,25, 24,25,26,27,28,29, 28,29,30,31,32,1 };

        static readonly int[] P = new int[] {
            16,7,20,21,29,12,28,17, 1,15,23,26,5,18,31,10,
            2,8,24,14,32,27,3,9, 19,13,30,6,22,11,4,25 };

        static readonly int[] PC1 = new int[] {
            57,49,41,33,25,17,9, 1,58,50,42,34,26,18, 10,2,59,51,43,35,27,
            19,11,3,60,52,44,36, 63,55,47,39,31,23,15, 7,62,54,46,38,30,22,
            14,6,61,53,45,37,29, 21,13,5,28,20,12,4 };

        static readonly int[] PC2 = new int[] {
            14,17,11,24,1,5, 3,28,15,6,21,10, 23,19,12,4,26,8, 16,7,27,20,13,2,
            41,52,31,37,47,55, 30,40,51,45,33,48, 44,49,39,56,34,53, 46,42,50,36,29,32 };

        static readonly int[] GIROS = new int[] { 1,1,2,2,2,2,2,2,1,2,2,2,2,2,2,1 };

        static readonly int[,] S = new int[8,64] {
        { 14,4,13,1,2,15,11,8,3,10,6,12,5,9,0,7, 0,15,7,4,14,2,13,1,10,6,12,11,9,5,3,8,
          4,1,14,8,13,6,2,11,15,12,9,7,3,10,5,0, 15,12,8,2,4,9,1,7,5,11,3,14,10,0,6,13 },
        { 15,1,8,14,6,11,3,4,9,7,2,13,12,0,5,10, 3,13,4,7,15,2,8,14,12,0,1,10,6,9,11,5,
          0,14,7,11,10,4,13,1,5,8,12,6,9,3,2,15, 13,8,10,1,3,15,4,2,11,6,7,12,0,5,14,9 },
        { 10,0,9,14,6,3,15,5,1,13,12,7,11,4,2,8, 13,7,0,9,3,4,6,10,2,8,5,14,12,11,15,1,
          13,6,4,9,8,15,3,0,11,1,2,12,5,10,14,7, 1,10,13,0,6,9,8,7,4,15,14,3,11,5,2,12 },
        { 7,13,14,3,0,6,9,10,1,2,8,5,11,12,4,15, 13,8,11,5,6,15,0,3,4,7,2,12,1,10,14,9,
          10,6,9,0,12,11,7,13,15,1,3,14,5,2,8,4, 3,15,0,6,10,1,13,8,9,4,5,11,12,7,2,14 },
        { 2,12,4,1,7,10,11,6,8,5,3,15,13,0,14,9, 14,11,2,12,4,7,13,1,5,0,15,10,3,9,8,6,
          4,2,1,11,10,13,7,8,15,9,12,5,6,3,0,14, 11,8,12,7,1,14,2,13,6,15,0,9,10,4,5,3 },
        { 12,1,10,15,9,2,6,8,0,13,3,4,14,7,5,11, 10,15,4,2,7,12,9,5,6,1,13,14,0,11,3,8,
          9,14,15,5,2,8,12,3,7,0,4,10,1,13,11,6, 4,3,2,12,9,5,15,10,11,14,1,7,6,0,8,13 },
        { 4,11,2,14,15,0,8,13,3,12,9,7,5,10,6,1, 13,0,11,7,4,9,1,10,14,3,5,12,2,15,8,6,
          1,4,11,13,12,3,7,14,10,15,6,8,0,5,9,2, 6,11,13,8,1,4,10,7,9,5,0,15,14,2,3,12 },
        { 13,2,8,4,6,15,11,1,10,9,3,14,5,0,12,7, 1,15,13,8,10,3,7,4,12,5,6,11,0,14,9,2,
          7,11,4,1,9,12,14,2,0,6,10,13,15,3,5,8, 2,1,14,7,4,10,8,13,15,12,9,0,3,5,6,11 }
        };

        static int[] Bits(byte[] b, int desde)
        {
            int[] r = new int[64];
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 8; j++)
                    r[i * 8 + j] = (b[desde + i] >> (7 - j)) & 1;
            return r;
        }

        static byte[] Bytes(int[] bits)
        {
            byte[] r = new byte[bits.Length / 8];
            for (int i = 0; i < r.Length; i++)
            {
                int v = 0;
                for (int j = 0; j < 8; j++) v = (v << 1) | bits[i * 8 + j];
                r[i] = (byte)v;
            }
            return r;
        }

        // Las tablas de DES cuentan los bits desde 1 y desde el mas significativo.
        static int[] Permutar(int[] bits, int[] tabla)
        {
            int[] r = new int[tabla.Length];
            for (int i = 0; i < tabla.Length; i++) r[i] = bits[tabla[i] - 1];
            return r;
        }

        static int[] Girar(int[] c, int n)
        {
            int[] r = new int[c.Length];
            for (int i = 0; i < c.Length; i++) r[i] = c[(i + n) % c.Length];
            return r;
        }

        static List<int[]> Subclaves(byte[] clave8)
        {
            int[] k = Permutar(Bits(clave8, 0), PC1);
            int[] c = new int[28], d = new int[28];
            Array.Copy(k, 0, c, 0, 28);
            Array.Copy(k, 28, d, 0, 28);
            List<int[]> sub = new List<int[]>();
            for (int r = 0; r < 16; r++)
            {
                c = Girar(c, GIROS[r]);
                d = Girar(d, GIROS[r]);
                int[] cd = new int[56];
                Array.Copy(c, 0, cd, 0, 28);
                Array.Copy(d, 0, cd, 28, 28);
                sub.Add(Permutar(cd, PC2));
            }
            return sub;
        }

        static int[] F(int[] r32, int[] k48)
        {
            int[] x = Permutar(r32, E);
            for (int i = 0; i < 48; i++) x[i] ^= k48[i];
            int[] salida = new int[32];
            for (int caja = 0; caja < 8; caja++)
            {
                int fila = (x[caja * 6] << 1) | x[caja * 6 + 5];
                int col = (x[caja * 6 + 1] << 3) | (x[caja * 6 + 2] << 2) | (x[caja * 6 + 3] << 1) | x[caja * 6 + 4];
                int v = S[caja, fila * 16 + col];
                for (int b = 0; b < 4; b++) salida[caja * 4 + b] = (v >> (3 - b)) & 1;
            }
            return Permutar(salida, P);
        }

        // Cifra un bloque de 8 bytes con DES/ECB. Es todo lo que hace falta para VNC.
        internal static byte[] Bloque(byte[] bloque8, byte[] clave8)
        {
            List<int[]> sub = Subclaves(clave8);
            int[] b = Permutar(Bits(bloque8, 0), IP);
            int[] l = new int[32], r = new int[32];
            Array.Copy(b, 0, l, 0, 32);
            Array.Copy(b, 32, r, 0, 32);
            for (int i = 0; i < 16; i++)
            {
                int[] nuevoR = new int[32];
                int[] f = F(r, sub[i]);
                for (int j = 0; j < 32; j++) nuevoR[j] = l[j] ^ f[j];
                l = r;
                r = nuevoR;
            }
            int[] juntos = new int[64];
            Array.Copy(r, 0, juntos, 0, 32);
            Array.Copy(l, 0, juntos, 32, 32);
            return Bytes(Permutar(juntos, FP));
        }

        static byte Reversa(byte b)
        {
            int v = 0;
            for (int i = 0; i < 8; i++) { v = (v << 1) | (b & 1); b = (byte)(b >> 1); }
            return (byte)v;
        }

        // La clave de VNC: los 8 caracteres de la contrasena, cada byte con los bits al
        // reves, rellenada con ceros si la contrasena es mas corta. Asi lo hace vncauth.
        internal static byte[] ClaveDeVnc(string password)
        {
            byte[] clave = new byte[8];
            if (password == null) password = "";
            for (int i = 0; i < 8; i++)
            {
                byte c = i < password.Length ? (byte)(password[i] & 0xff) : (byte)0;
                clave[i] = Reversa(c);
            }
            return clave;
        }

        // La respuesta al reto de 16 bytes: dos bloques cifrados con la clave de la
        // contrasena. Esto es el "DES de clave fija" del saludo clasico de VNC.
        internal static byte[] RespuestaAlReto(string password, byte[] reto16)
        {
            if (reto16 == null || reto16.Length != 16) throw new ArgumentException("el reto tiene que ser de 16 bytes");
            byte[] clave = ClaveDeVnc(password);
            byte[] r = new byte[16];
            byte[] b1 = new byte[8], b2 = new byte[8];
            Array.Copy(reto16, 0, b1, 0, 8);
            Array.Copy(reto16, 8, b2, 0, 8);
            Array.Copy(Bloque(b1, clave), 0, r, 0, 8);
            Array.Copy(Bloque(b2, clave), 0, r, 8, 8);
            return r;
        }
    }

    // El cliente. Una conexion por evento: entrar, autenticarse, mandar y cerrar. El
    // servidor VNC de la maquina es local, asi que el costo es un par de milisegundos.
    internal static class Vnc
    {
        internal const int PuertoPorDefecto = 5900;
        internal const int TiempoMaximo = 4000;

        static void Escribir(NetworkStream s, byte[] datos)
        {
            s.Write(datos, 0, datos.Length);
            s.Flush();
        }

        static void EscribirByte(NetworkStream s, int b) { Escribir(s, new byte[] { (byte)b }); }

        static int LeerByte(NetworkStream s)
        {
            int b = s.ReadByte();
            if (b < 0) throw new System.IO.IOException("el servidor cerro la conexion");
            return b;
        }

        static byte[] LeerBytes(NetworkStream s, int n)
        {
            byte[] b = new byte[n];
            int leidos = 0;
            while (leidos < n)
            {
                int r = s.Read(b, leidos, n - leidos);
                if (r <= 0) throw new System.IO.IOException("el servidor cerro la conexion a media respuesta");
                leidos += r;
            }
            return b;
        }

        static string LeerLinea(NetworkStream s, int max)
        {
            StringBuilder sb = new StringBuilder();
            while (sb.Length < max)
            {
                int b = LeerByte(s);
                if (b == 10) break;
                if (b != 13) sb.Append((char)b);
            }
            return sb.ToString();
        }

        static int Entero(byte[] b, int desde)
        {
            return (b[desde] << 8) | b[desde + 1];
        }

        static string MotivoDeSeguridad(NetworkStream s)
        {
            // Cuando el servidor rechaza, manda el largo del motivo y el motivo.
            try
            {
                byte[] l = LeerBytes(s, 4);
                int n = (l[0] << 24) | (l[1] << 16) | (l[2] << 8) | l[3];
                if (n <= 0 || n > 4096) return "";
                return Encoding.ASCII.GetString(LeerBytes(s, n)).Trim();
            }
            catch { return ""; }
        }

        // Entra y se autentica. Devuelve el tamano de la pantalla del servidor.
        internal static void Entrar(TcpClient c, string password, out int ancho, out int alto)
        {
            NetworkStream s = c.GetStream();
            string version = LeerLinea(s, 12);
            if (version.Length < 11 || !version.StartsWith("RFB "))
                throw new System.IO.IOException("no parece un servidor VNC (saludo: " + (version.Length > 0 ? version : "vacio") + ")");

            int menor = 3, mayor = 8;
            try
            {
                string[] p = version.Substring(4).Trim().Split('.');
                menor = int.Parse(p[0]);
                mayor = int.Parse(p[1]);
            }
            catch { }

            // Se responde con la version mas alta que los dos entendamos, y nunca mas de 3.8.
            if (menor > 3 || (menor == 3 && mayor >= 8)) { Escribir(s, Encoding.ASCII.GetBytes("RFB 003.008\n")); menor = 3; mayor = 8; }
            else if (menor == 3 && mayor == 7) { Escribir(s, Encoding.ASCII.GetBytes("RFB 003.007\n")); menor = 3; mayor = 7; }
            else { Escribir(s, Encoding.ASCII.GetBytes("RFB 003.003\n")); menor = 3; mayor = 3; }

            if (menor == 3 && mayor == 3)
            {
                byte[] t = LeerBytes(s, 4);
                int tipo = (t[0] << 24) | (t[1] << 16) | (t[2] << 8) | t[3];
                if (tipo == 0) throw new System.IO.IOException("el servidor rechazo la conexion: " + MotivoDeSeguridad(s));
                if (tipo != 2) throw new System.IO.IOException("el servidor pide un tipo de seguridad que no se (" + tipo + "); hace falta la autenticacion VNC");
            }
            else
            {
                int cuantos = LeerByte(s);
                if (cuantos == 0) throw new System.IO.IOException("el servidor rechazo la conexion: " + MotivoDeSeguridad(s));
                byte[] tipos = LeerBytes(s, cuantos);
                bool hayVnc = false;
                StringBuilder lista = new StringBuilder();
                for (int i = 0; i < tipos.Length; i++)
                {
                    if (tipos[i] == 2) hayVnc = true;
                    if (i > 0) lista.Append(",");
                    lista.Append(tipos[i]);
                }
                if (!hayVnc)
                    throw new System.IO.IOException("el servidor no ofrece autenticacion VNC (tipos: " + lista + "); hay que instalarlo con contrasena");
                EscribirByte(s, 2);
            }

            byte[] reto = LeerBytes(s, 16);
            Escribir(s, Des.RespuestaAlReto(password, reto));

            if (!(menor == 3 && mayor == 3))
            {
                byte[] r = LeerBytes(s, 4);
                int resultado = (r[0] << 24) | (r[1] << 16) | (r[2] << 8) | r[3];
                if (resultado != 0)
                {
                    string motivo = MotivoDeSeguridad(s);
                    throw new System.IO.IOException("la contrasena no es la del servidor VNC"
                        + (motivo.Length > 0 ? " (" + motivo + ")" : ""));
                }
            }

            EscribirByte(s, 1); // ClientInit: sesion compartida
            byte[] cab = LeerBytes(s, 24); // ServerInit: ancho, alto, formato (16), largo del nombre
            ancho = Entero(cab, 0);
            alto = Entero(cab, 2);
            int largo = (cab[20] << 24) | (cab[21] << 16) | (cab[22] << 8) | cab[23];
            if (largo > 0 && largo <= 4096) LeerBytes(s, largo);
        }

        internal static TcpClient Conectar(int puerto)
        {
            TcpClient c = new TcpClient();
            c.NoDelay = true;
            IAsyncResult ar = c.BeginConnect("127.0.0.1", puerto, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(TiempoMaximo))
            {
                try { c.Close(); } catch { }
                throw new System.IO.IOException("el puerto " + puerto + " no contesta en 127.0.0.1 (el servidor VNC no esta corriendo)");
            }
            c.EndConnect(ar);
            c.ReceiveTimeout = TiempoMaximo;
            c.SendTimeout = TiempoMaximo;
            return c;
        }

        // Manda un PointerEvent. Sin botones: es solo mover la flecha.
        internal static void PedirPuntero(NetworkStream s, int x, int y)
        {
            Escribir(s, new byte[] { 5, 0, (byte)((x >> 8) & 0xff), (byte)(x & 0xff), (byte)((y >> 8) & 0xff), (byte)(y & 0xff) });
        }

        // Mueve el cursor de la maquina por el protocolo VNC. Devuelve "" si lo mando, o
        // el motivo por el que no pudo. Nunca lanza: el que llama decide que hacer.
        internal static string MoverConVnc(int x, int y, string password, int puerto, out int ancho, out int alto)
        {
            ancho = 0; alto = 0;
            if (string.IsNullOrEmpty(password)) return "no hay contrasena del VNC guardada";
            List<byte[]> ev = new List<byte[]>();
            ev.Add(EventoPuntero(x, y, 0));
            return Sesion.Mandar(password, puerto, ev);
        }

        static string Corto(Exception e)
        {
            string m = e == null ? "" : (e.Message == null ? "" : e.Message);
            m = m.Replace("\r", " ").Replace("\n", " ").Trim();
            if (m.Length > 160) m = m.Substring(0, 160);
            return m;
        }

        // El texto de la prueba, aparte, para poder probarlo sin servidor.
        internal static string TextoDeLaPrueba(bool contesta, bool entro, bool movio, string motivo, string pedido, string estaba, string quedo)
        {
            if (!contesta) return "vnc: no pude entrar al servidor local (" + motivo + ")";
            if (!entro) return "vnc: entre al servidor local pero no pude autenticarme (" + motivo + ")";
            if (movio) return "vnc: pedi " + pedido + " (estaba en " + estaba + ") y el cursor quedo en " + quedo + " movio=si";
            return "vnc: pedi " + pedido + " (estaba en " + estaba + ") y el cursor quedo en " + (quedo.Length > 0 ? quedo : "?") + " movio=no";
        }

        // Elige un punto que NO sea donde ya esta el cursor, para que la prueba diga algo.
        internal static string PuntoDistinto(int ancho, int alto, int cx, int cy)
        {
            int x = ancho / 2, y = alto / 2;
            if (Math.Abs(x - cx) <= 20 && Math.Abs(y - cy) <= 20)
            {
                x = ancho / 2 + Math.Min(200, Math.Max(40, ancho / 4));
                if (x > ancho - 10) x = Math.Max(10, ancho / 4);
            }
            return x + "," + y;
        }

        // La prueba completa: mira donde esta el cursor, pide otro punto por VNC y dice
        // donde quedo. No lanza nunca; devuelve la linea para la bitacora.
        internal static string ProbarMovimiento(string password, int puerto)
        {
            string estaba = "";
            try { estaba = Programa.PosicionDelCursor(); } catch { }
            int cx = 0, cy = 0;
            if (estaba.Length > 0)
            {
                string[] p = estaba.Split(',');
                if (p.Length == 2) { int.TryParse(p[0], out cx); int.TryParse(p[1], out cy); }
            }

            // Primero se entra para saber el tamano de la pantalla del servidor.
            int ancho = 0, alto = 0;
            TcpClient c = null;
            bool contesta = false, entro = false;
            string motivo = "";
            try
            {
                c = Conectar(puerto);
                contesta = true;
                Entrar(c, password, out ancho, out alto);
                entro = true;
            }
            catch (Exception e)
            {
                motivo = Corto(e);
                if (c != null && !entro) { try { c.Close(); } catch { } c = null; }
            }

            if (!entro)
            {
                try { if (c != null) c.Close(); } catch { }
                return TextoDeLaPrueba(contesta, false, false, motivo, "", estaba, "");
            }

            string punto = PuntoDistinto(ancho, alto, cx, cy);
            int x = 0, y = 0;
            string[] xy = punto.Split(',');
            int.TryParse(xy[0], out x);
            int.TryParse(xy[1], out y);
            try
            {
                PedirPuntero(c.GetStream(), x, y);
            }
            catch (Exception e)
            {
                motivo = Corto(e);
                try { c.Close(); } catch { }
                return TextoDeLaPrueba(true, false, false, motivo, "", estaba, "");
            }
            finally { try { if (c != null) c.Close(); } catch { } }

            // El servidor aplica el evento en la sesion de la consola; se le da un momento.
            string quedo = "";
            bool movio = false;
            for (int i = 0; i < 12; i++)
            {
                Thread.Sleep(100);
                try { quedo = Programa.PosicionDelCursor(); } catch { }
                if (quedo.Length == 0) continue;
                string[] q = quedo.Split(',');
                int qx = 0, qy = 0;
                if (q.Length == 2) { int.TryParse(q[0], out qx); int.TryParse(q[1], out qy); }
                if (Math.Abs(qx - x) <= 2 && Math.Abs(qy - y) <= 2) { movio = true; break; }
            }
            return TextoDeLaPrueba(true, true, movio, "", x + "," + y, estaba, quedo);
        }

        // ---- eventos: lo que hay que mandar para que el toque y la tecla entren de verdad ----

        // PointerEvent: tipo 5, mascara de botones, x, y. La mascara dice que botones quedan
        // apretados DESPUES del evento: 1 izquierdo, 2 medio, 4 derecho, 8 y 16 la rueda.
        internal static byte[] EventoPuntero(int x, int y, int mascara)
        {
            return new byte[] { 5, (byte)(mascara & 0xff),
                (byte)((x >> 8) & 0xff), (byte)(x & 0xff),
                (byte)((y >> 8) & 0xff), (byte)(y & 0xff) };
        }

        // KeyEvent: tipo 4, abajo/arriba, dos bytes de relleno y el keysym X11.
        internal static byte[] EventoTecla(int keysym, bool abajo)
        {
            return new byte[] { 4, (byte)(abajo ? 1 : 0), 0, 0,
                (byte)((keysym >> 24) & 0xff), (byte)((keysym >> 16) & 0xff),
                (byte)((keysym >> 8) & 0xff), (byte)(keysym & 0xff) };
        }

        // El keysym de un caracter: los de Latin-1 valen su codigo y el resto va como Unicode
        // (0x01000000 + codigo), que es lo que entiende TightVNC. Asi la enie y los acentos
        // entran sin depender de la distribucion del teclado.
        internal static int KeysymDe(char c)
        {
            int v = (int)c;
            if (v >= 0x20 && v <= 0x7e) return v;
            if (v >= 0xa0 && v <= 0xff) return v;
            if (c == '\n' || c == '\r') return 0xff0d;
            if (c == '\t') return 0xff09;
            if (c == '\b') return 0xff08;
            return 0x01000000 | v;
        }

        // Las teclas que no son texto, por nombre. 0 = no la conozco.
        internal static int KeysymDeNombre(string nombre)
        {
            switch ((nombre == null ? "" : nombre).Trim().ToLower())
            {
                case "enter": case "intro": case "return": return 0xff0d;
                case "tab": return 0xff09;
                case "esc": case "escape": return 0xff1b;
                case "borrar": case "backspace": return 0xff08;
                case "supr": case "delete": return 0xffff;
                case "arriba": case "up": return 0xff52;
                case "abajo": case "down": return 0xff54;
                case "izquierda": case "left": return 0xff51;
                case "derecha": case "right": return 0xff53;
                case "inicio": case "home": return 0xff50;
                case "fin": case "end": return 0xff57;
                case "win": return 0xffeb;
                default: return 0;
            }
        }

        // Los eventos de escribir un texto entero, en orden. Aparte de la red para poder
        // probarlo sin servidor.
        internal static List<byte[]> EventosDeTexto(string texto)
        {
            List<byte[]> ev = new List<byte[]>();
            if (texto == null) return ev;
            for (int i = 0; i < texto.Length; i++)
            {
                int k = KeysymDe(texto[i]);
                ev.Add(EventoTecla(k, true));
                ev.Add(EventoTecla(k, false));
            }
            return ev;
        }

        // Manda una lista de eventos en UNA sola conexion: entrar y autenticarse por cada
        // tecla costaria mas que la tecla. Devuelve "" si fueron, o el motivo.
        internal static string MandarEventos(string password, int puerto, List<byte[]> eventos)
        {
            if (eventos == null || eventos.Count == 0) return "";
            if (string.IsNullOrEmpty(password)) return "no hay contrasena del VNC guardada";
            TcpClient c = null;
            try
            {
                c = Conectar(puerto);
                int ancho, alto;
                Entrar(c, password, out ancho, out alto);
                NetworkStream s = c.GetStream();
                for (int i = 0; i < eventos.Count; i++) Escribir(s, eventos[i]);
                return "";
            }
            catch (Exception e) { return Corto(e); }
            finally { try { if (c != null) c.Close(); } catch { } }
        }

        // La conexion de ENTRADA se queda abierta y se reutiliza.
        //
        // Esto era el problema del raton lento: cada movimiento abria una conexion nueva,
        // hacia el saludo VNC (con su DES) y la cerraba. El saludo tarda mucho mas que el
        // evento, asi que el cursor iba detras del dedo. Con una sola conexion reutilizada,
        // un movimiento son 6 bytes y ya.
        internal static class Sesion
        {
            static TcpClient cliente = null;
            static NetworkStream flujo = null;
            static string claveUsada = "";
            static int puertoUsado = 0;
            static DateTime abierta = DateTime.MinValue;
            static readonly object candado = new object();

            static void CerrarSinCandado()
            {
                try { if (cliente != null) cliente.Close(); } catch { }
                cliente = null;
                flujo = null;
                claveUsada = "";
                puertoUsado = 0;
            }

            internal static void Cerrar()
            {
                lock (candado) { CerrarSinCandado(); }
            }

            internal static string Asegurar(string password, int puerto, out NetworkStream salida)
            {
                salida = null;
                lock (candado)
                {
                    // Se reabre cada 10 minutos: un servidor VNC puede cerrar una conexion
                    // ociosa sin avisar, y asi no se descubre a mitad de un arrastre.
                    if (flujo != null && cliente != null && cliente.Connected
                        && claveUsada == password && puertoUsado == puerto
                        && (DateTime.Now - abierta).TotalMinutes < 10)
                    {
                        salida = flujo;
                        return "";
                    }
                    CerrarSinCandado();
                    try
                    {
                        cliente = Conectar(puerto);
                        int ancho, alto;
                        Entrar(cliente, password, out ancho, out alto);
                        flujo = cliente.GetStream();
                        claveUsada = password;
                        puertoUsado = puerto;
                        abierta = DateTime.Now;
                        salida = flujo;
                        return "";
                    }
                    catch (Exception e)
                    {
                        CerrarSinCandado();
                        return Corto(e);
                    }
                }
            }

            // Manda los eventos por la conexion de siempre. Si la conexion se rompio, la
            // reabre y reintenta UNA vez: un arrastre no puede quedarse a medias.
            internal static string Mandar(string password, int puerto, List<byte[]> eventos)
            {
                if (eventos == null || eventos.Count == 0) return "";
                if (string.IsNullOrEmpty(password)) return "no hay contrasena del VNC guardada";
                NetworkStream f;
                string error = Asegurar(password, puerto, out f);
                if (error.Length > 0) return error;
                try
                {
                    for (int i = 0; i < eventos.Count; i++) Escribir(f, eventos[i]);
                    return "";
                }
                catch
                {
                    lock (candado) { CerrarSinCandado(); }
                    error = Asegurar(password, puerto, out f);
                    if (error.Length > 0) return error;
                    try
                    {
                        for (int i = 0; i < eventos.Count; i++) Escribir(f, eventos[i]);
                        return "";
                    }
                    catch (Exception e2)
                    {
                        lock (candado) { CerrarSinCandado(); }
                        return Corto(e2);
                    }
                }
            }
        }

        // El tamano de pantalla que reporta el servidor VNC: es el de la sesion por la que el
        // usuario entra de verdad (su iPhone, por ejemplo), no el que ve el proceso del Visor.
        internal static bool TamanoDelServidor(string password, int puerto, out int ancho, out int alto)
        {
            ancho = 0; alto = 0;
            if (string.IsNullOrEmpty(password)) return false;
            TcpClient c = null;
            try
            {
                c = Conectar(puerto);
                Entrar(c, password, out ancho, out alto);
                return ancho > 0 && alto > 0;
            }
            catch { return false; }
            finally { try { if (c != null) c.Close(); } catch { } }
        }
    }
}
