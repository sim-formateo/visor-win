using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

// Visor - las caracteristicas de la maquina, para elegir que modelo local aguanta.
//
// Lo que se reporta: nombre y nucleos de CPU, RAM total y libre, tarjeta grafica, memoria de
// video y disco libre. Va en el sondeo, en un bloque "hw".
//
// Reglas:
//   - Nada de permisos de administrador: todo sale del registro y de la API de Windows.
//   - La memoria de video NO puede mentir. WMI la corta en 4 GB en muchas tarjetas, asi que
//     aqui se lee del registro del controlador, que es de 64 bits. Si no se puede leer, se
//     manda "no disponible" antes que un numero falso: un dato falso elige el modelo
//     equivocado.
//   - Se arma una vez y se guarda. No se vuelve a leer en cada sondeo.
namespace Visor
{
    static partial class Programa
    {
        static string bloqueEquipo = null;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        static string EscJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "/").Replace("\"", "'").Trim();
        }

        // Nombre del procesador, del registro: es instantaneo y no pide permisos.
        static string NombreCpu()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("ProcessorNameString");
                        if (v != null) return EscJson(v.ToString());
                    }
                }
            }
            catch { }
            return "";
        }

        // Memoria de video de cada tarjeta, del registro del controlador. qwMemorySize es un
        // valor de 64 bits, asi que no se corta en 4 GB como el de WMI.
        static void Tarjetas(out string nombre, out long vramMb, out int cuantas)
        {
            nombre = ""; vramMb = -1; cuantas = 0;
            try
            {
                using (RegistryKey clase = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (clase == null) return;
                    List<string> nombres = new List<string>();
                    long mejor = -1;
                    foreach (string sub in clase.GetSubKeyNames())
                    {
                        if (sub.Length != 4) continue;
                        int n;
                        if (!int.TryParse(sub, out n)) continue;
                        try
                        {
                            using (RegistryKey k = clase.OpenSubKey(sub))
                            {
                                if (k == null) continue;
                                object desc = k.GetValue("DriverDesc");
                                string d = desc == null ? "" : EscJson(desc.ToString());
                                if (d.Length == 0) continue;
                                cuantas++;
                                if (nombres.Count < 3) nombres.Add(d);
                                object q = k.GetValue("HardwareInformation.qwMemorySize");
                                byte[] bytes = q as byte[];
                                if (bytes != null && bytes.Length >= 8)
                                {
                                    long v = BitConverter.ToInt64(bytes, 0);
                                    if (v > mejor) mejor = v;
                                }
                            }
                        }
                        catch { }
                    }
                    nombre = string.Join(" + ", nombres.ToArray());
                    if (mejor > 0) vramMb = mejor / (1024 * 1024);
                }
            }
            catch { }
        }

        // El bloque de hardware, armado una vez y guardado.
        internal static string BloqueEquipoJson()
        {
            if (bloqueEquipo != null) return bloqueEquipo;
            StringBuilder sb = new StringBuilder();
            string cpu = NombreCpu();
            int nucleos = Environment.ProcessorCount;
            long ramTotal = -1, ramLibre = -1;
            try
            {
                MEMORYSTATUSEX m = new MEMORYSTATUSEX();
                m.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref m))
                {
                    ramTotal = (long)(m.ullTotalPhys / (1024 * 1024));
                    ramLibre = (long)(m.ullAvailPhys / (1024 * 1024));
                }
            }
            catch { }
            string gpu; long vram; int cuantas;
            Tarjetas(out gpu, out vram, out cuantas);
            long discoLibre = -1, discoTotal = -1;
            try
            {
                string raiz = Path.GetPathRoot(Environment.SystemDirectory);
                DriveInfo d = new DriveInfo(raiz);
                discoLibre = d.AvailableFreeSpace / (1024 * 1024 * 1024);
                discoTotal = d.TotalSize / (1024 * 1024 * 1024);
            }
            catch { }

            sb.Append("{");
            sb.Append("\"cpu\":\"").Append(cpu).Append("\"");
            sb.Append(",\"nucleos\":").Append(nucleos);
            sb.Append(",\"ram_total_mb\":").Append(ramTotal);
            sb.Append(",\"ram_libre_mb\":").Append(ramLibre);
            sb.Append(",\"gpu\":\"").Append(gpu).Append("\"");
            sb.Append(",\"vram_mb\":").Append(vram >= 0 ? vram.ToString() : "\"no disponible\"");
            sb.Append(",\"discos\":").Append(cuantas);
            sb.Append(",\"disco_libre_gb\":").Append(discoLibre);
            sb.Append(",\"disco_total_gb\":").Append(discoTotal);
            sb.Append("}");
            bloqueEquipo = sb.ToString();
            return bloqueEquipo;
        }

        // Para ver el bloque tal cual, sin mandarlo a ningun lado.
        internal static int VerEquipo()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("EQUIPO " + DateTime.Now.ToString("s"));
            sb.AppendLine(BloqueEquipoJson());
            sb.AppendLine("hw " + BloqueEquipoJson());
            string ruta = Path.Combine(Carpeta == null ? "." : Carpeta, "equipo.txt");
            try { File.WriteAllText(ruta, sb.ToString()); }
            catch (Exception e) { sb.AppendLine("aviso: no pude escribir " + ruta + ": " + e.Message); }
            sb.AppendLine("archivo: " + ruta);
            Console.Write(sb.ToString());
            return 0;
        }
    }
}
