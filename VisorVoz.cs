using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Visor - la voz del programa de Windows.
//
// Que hace, en palabras del usuario: dictar la orden y que la maquina la ejecute,
// sin escribir; que solo atienda cuando se le habla a el y no la platica de
// alrededor; y que el microfono muestre barras de nivel de verdad mientras habla,
// con push-to-talk que corta al soltar.
//
// Como se cumple cada cosa:
//   - Las barras salen del nivel real del microfono (evento AudioLevel del motor de
//     reconocimiento). No hay animacion inventada cuando la voz esta activa.
//   - Push-to-talk: se mantiene Ctrl+Alt+V y se habla; al soltar se ejecuta lo dictado.
//     Ese camino no necesita palabra de activacion: si el esta apretando, es para el.
//   - Escucha permanente: dos toques cortos seguidos la prenden y la apagan. En ese
//     modo SOLO se ejecuta lo que empieza con la palabra de activacion ("Visor ...");
//     lo demas se registra como "no me hablaron" y no se toca nada.
//   - Todo lo que decide se escribe en voz.txt, con la confianza y el motivo, para
//     poder revisarlo despues sin adivinar.
//
// Costo: cero. Usa el motor de reconocimiento que ya trae Windows (System.Speech) y
// el microfono del equipo. No manda audio a ningun servicio.
namespace Visor
{
    static partial class Programa
    {
        // ---------- estado que leen la ventana y el aviso ----------
        internal static double NivelVoz = 0.0;      // 0.0 a 1.0, nivel real del microfono
        // Debajo de este pico, la frase no es una orden: es la tele o la platica de fondo.
        internal static double NivelMinimoFrase = 0.04;
        internal static bool VozActiva = false;     // hay motor y microfono utilizables
        internal static string VozMotivo = "";      // por que no hay voz, en claro
        // El modo escucha arranca PRENDIDO: el dice "en la pc no escucha, solo dice en linea".
        // De fabrica queda esperando la palabra con el microfono oyendo; se puede apagar.
        internal static bool EscuchaSiempre = true;
        // Escucha libre: cualquier frase clara se trata como orden, sin palabra y sin boton.
        // El se lo pidio hablando sin apretar nada: "no presionando hablar".
        internal static bool EscuchaLibre = false;
        static string ultimaFraseLibre = "";

        // Palabra de activacion y ventana de escucha activa. La palabra se puede cambiar en
        // palabra.txt (en la carpeta del Visor). La ventana se abre al oir la palabra y se
        // renueva con cada accion ejecutada, para poder dar varias ordenes seguidas sin
        // repetirla. Fuera de la ventana, lo que no empieza con la palabra es ambiente.
        internal static string PalabraClave = "visor";
        internal static int SegundosDeVentana = 45;
        static DateTime ventanaHasta = DateTime.MinValue;
        // Cuantas frases lleva la ventana abierta. Tope de tres: la television ya le mando
        // quince frases al modelo una vez y por eso la ventana se cerro; con tope vuelve,
        // pero sin abrirle la puerta al ambiente de la casa.
        internal static int FrasesEnVentana = 0;

        static SpeechRecognitionEngine motorVoz = null;
        static bool pttApretado = false;
        // El motor tarda de uno a tres segundos en transcribir, y para entonces el boton ya se
        // solto. Por eso se guarda cuando se solto y una frase cuenta como del boton si llego
        // poco despues de apretarlo o soltarlo. Antes se miraba el estado en el instante de la
        // transcripcion, y por eso sus frases salian con ptt=no y se tiraban.
        static DateTime pttSolto = DateTime.MinValue;
        static DateTime pttAprieta = DateTime.MinValue;
        static bool pttPendiente = false;
        static DateTime pttDesde = DateTime.MinValue;
        // Cuando se capturo el audio de la ultima frase (no cuando termino la transcripcion):
        // whisper tarda de 1 a 13 s y la ventana de 8 s se quedaba corta, asi que una frase
        // dicha con el boton apretado salia como ptt=no y no se ejecutaba.
        internal static DateTime capturaInicio = DateTime.MinValue;
        internal static DateTime capturaFin = DateTime.MinValue;
        // Orden que el portal acepto y todavia no devolvio para ejecutar. Sin esto el aviso se
        // quedaba en "va por el portal" para siempre y desde fuera parecia que no hacia nada.
        internal static DateTime esperandoDelPortal = DateTime.MinValue;
        internal static string esperandoTexto = "";
        internal static int SegundosDeEsperaDelPortal = 20;
        static DateTime ultimoToque = DateTime.MinValue;
        static DateTime ultimoNivel = DateTime.MinValue;
        static DateTime ultimoAmbiente = DateTime.MinValue;
        // La primera frase que se oye despues de prender la escucha se marca: es la que dice
        // si el camino quedo vivo, y va al portal aunque el portal no conteste.
        internal static bool PrimeraFraseEscucha = false;
        static GanchoTeclado gancho = null;
        static readonly object candadoVoz = new object();

        // ---------- arranque ----------

        internal static void IniciarVoz()
        {
            // Toda la puesta en marcha de la voz va blindada: si algo falla aqui (rutas, modelo,
            // proceso, hilos), la voz se apaga, se dice por que y el programa SIGUE VIVO. La voz
            // no puede ser la que mate al Visor.
            try
            {
                IniciarVozDeVerdad();
            }
            catch (Exception e)
            {
                VozActiva = false;
                string linea = "VOZ deshabilitada: " + LineaDeCaida(e, "arranque de la voz");
                try { AnotarConsola(linea); } catch { }
                try { AnotarRemoto(linea); } catch { }
                try { EscribirVoz(linea); } catch { }
            }
        }

        static void IniciarVozDeVerdad()
        {
            LeerPalabraClave();
            // PRIMERO el motor local: si el modelo esta, las ordenes van por whisper. SAPI queda
            // de respaldo cuando falta el modelo o no se puede abrir el microfono.
            if (WhisperListo())
            {
                if (ActivarWhisper()) return;
            }
            // Si falta el modelo, se baja solo en segundo plano; mientras, sapi da el servicio.
            try { ThreadPool.QueueUserWorkItem(delegate(object o) { DescargarModeloSiFalta(); }); } catch { }
            try
            {
                if (motorVoz != null) return;
                string motivo = "";
                RecognizerInfo elegido = ElegirReconocedor(out motivo);
                if (elegido == null)
                {
                    VozActiva = false;
                    VozMotivo = motivo;
                    AnotarConsola("VOZ sin motor: " + motivo);
                    EscribirVoz("sin motor: " + motivo);
                    return;
                }
                SpeechRecognitionEngine m = new SpeechRecognitionEngine(elegido);
                m.SetInputToDefaultAudioDevice();
                // Solo dictado libre. La gramatica estricta ("Visor" + dictado) se probo en su
                // maquina y el motor no devolvio NI UNA frase en 14 minutos: ni reconocidas ni
                // rechazadas. Con dictado libre el motor entrega el texto y la palabra se busca
                // aqui, que ademas se puede parecer a "vison" y sigue contando.
                m.LoadGrammar(new DictationGrammar());
                AnotarConsola("VOZ gramatica: dictado libre (la estricta de la palabra se quito: no devolvia nada)");
                m.SpeechRecognized += new EventHandler<SpeechRecognizedEventArgs>(VozReconocio);
                m.AudioLevelUpdated += new EventHandler<AudioLevelUpdatedEventArgs>(VozNivelAudio);
                // Lo que el motor OYE y no dispara tambien se registra: sin esto, "no hace nada"
                // es indistinguible de "oye otra cosa". Antes solo se anotaba cuando ya habia
                // decision, y por eso no sabiamos si oia "visor", "vison" o nada.
                m.SpeechHypothesized += new EventHandler<SpeechHypothesizedEventArgs>(VozHipo);
                m.SpeechRecognitionRejected += new EventHandler<SpeechRecognitionRejectedEventArgs>(VozRechazo);
                // El motor rechaza por su cuenta lo que le suena por debajo del umbral (20 por
                // defecto) y entonces no llega ni el evento. Se baja a 0: que entregue todo y
                // que la puerta la decida el programa, que ademas lo deja escrito.
                try { m.UpdateRecognizerSetting("CFGConfidenceRejectionThreshold", 0); }
                catch (Exception eU) { Anotar("voz: no pude bajar el umbral de rechazo del motor: " + eU.Message); }
                m.RecognizeAsync(RecognizeMode.Multiple);
                motorVoz = m;
                VozActiva = true;
                VozMotivo = "";
                AnotarConsola("VOZ lista: " + elegido.Culture.Name + " / " + elegido.Name);
                AnotarDiagnosticoDeEntrada();
                string instalados = "";
                try { instalados = NombresCulturas(SpeechRecognitionEngine.InstalledRecognizers()); } catch { }
                AnotarRemoto("VOZ lista: motor=" + elegido.Culture.Name + " / " + elegido.Name + " culturas=[" + instalados + "] palabra=" + PalabraClave + " escucha=" + (EscuchaSiempre ? "prendida" : "apagada") + " umbral=0 ver=" + Version);
                EscribirVoz("motor listo: " + elegido.Culture.Name + " / " + elegido.Name);
                Thread nivel = new Thread(VigilarNivel);
                nivel.IsBackground = true;
                nivel.Start();
                Thread sonda = new Thread(SondaDeMicrofono);
                sonda.IsBackground = true;
                sonda.Start();
                try
                {
                    gancho = new GanchoTeclado();
                    gancho.Instalar();
                    AnotarConsola("VOZ push-to-talk: Ctrl+Alt+V (mantener y soltar)");
                // Que el registro diga SIN AMBIGUEDAD que motor reconoce las ordenes.
                string lineaMotor = "MOTOR: " + MotorEnUso() + " (" + elegido.Culture.Name + " / " + elegido.Name + ")"
                    + " ; whisper: " + (WhisperListo()
                        ? ("listo en " + ModeloWhisper() + " pero SIN usar para ordenes todavia")
                        : "sin modelo en " + CarpetaModelos());
                AnotarConsola(lineaMotor);
                AnotarRemoto(lineaMotor);
                EscribirVoz(lineaMotor);
                }
                catch (Exception e) { Anotar("voz: no pude enganchar el teclado: " + e.Message); }
                Thread vigia = new Thread(VigiaNivel);
                vigia.IsBackground = true;
                vigia.Start();
            }
            catch (Exception e)
            {
                VozActiva = false;
                VozMotivo = "no pude abrir el microfono o el motor de voz: " + Corto(e.Message);
                try { AnotarRemoto("VOZ sin motor: " + VozMotivo + " ver=" + Version); } catch { }
                try { AvisoPoner(EstadoDeEscucha()); } catch { }
                AnotarConsola("VOZ no arranco: " + e.Message);
                EscribirVoz("no arranco: " + e.Message);
                // Al arrancar la sesion, Windows a veces todavia no tiene el microfono listo
                // (winmm 2) y SAPI se queja de un valor que no encuentra. Antes se quedaba asi
                // para siempre. Ahora se reintenta solo, y cada intento queda escrito.
                ReintentarVoz("al arrancar: " + Corto(e.Message));
            }
        }

        // Reintentos del arranque de la voz. Antes eran 5 cada 20 s (80 s en total) y despues se
        // rendia: si el microfono no estaba listo en ese minuto (sesion remota, auricular que se
        // conecta despues, Windows que tarda en montar el dispositivo), el Visor se quedaba sin
        // microfono TODA la sesion. Ahora se reintenta de verdad: cada 15 s el primer minuto,
        // luego cada minuto, luego cada 5, y despues cada 15 minutos sin limite dentro de la
        // sesion. La primera vez queda escrito; los intentos siguientes solo cuando cambian algo.
        static int reintentosVozActivo = 0;

        static void ReintentarVoz(string motivo)
        {
            // Un solo hilo de reintentos: si ya hay uno corriendo, este no hace nada.
            if (Interlocked.CompareExchange(ref reintentosVozActivo, 1, 0) != 0) return;
            Thread h = new Thread(delegate()
            {
                try
                {
                    string ultimoFallo = motivo;
                    int intento = 0;
                    while (true)
                    {
                        int espera = EsperaDeReintentoVoz(intento);
                        Thread.Sleep(espera * 1000);
                        intento++;
                        try
                        {
                            if (intento <= 10 || intento % 8 == 0)
                                AnotarConsola("VOZ reintento " + intento + " (espera " + espera + " s; el anterior: " + ultimoFallo + ")");
                            IniciarVoz();
                            if (VozActiva)
                            {
                                AnotarConsola("VOZ arranco en el reintento " + intento);
                                try { AnotarRemoto("VOZ arranco en el reintento " + intento + " (antes: " + ultimoFallo + ")"); } catch { }
                                return;
                            }
                            ultimoFallo = VozMotivo.Length > 0 ? VozMotivo : "no arranco";
                        }
                        catch (Exception e)
                        {
                            ultimoFallo = Corto(e.Message);
                            if (intento <= 10 || intento % 8 == 0) AnotarConsola("VOZ reintento " + intento + " fallo: " + ultimoFallo);
                        }
                        // Ya no se rinde: si el microfono aparece una hora despues, la voz entra.
                        if (intento == 10)
                        {
                            try { AnotarRemoto("VOZ: sigue sin microfono tras 10 intentos (" + ultimoFallo + "); sigo reintentando cada 15 min"); } catch { }
                        }
                    }
                }
                finally { reintentosVozActivo = 0; }
            });
            h.IsBackground = true;
            h.Start();
        }

        // Cuanto esperar antes del reintento numero "intento" (0 = el primero). Puro y con
        // prueba: 15 s tres veces, luego 30, 60 tres veces, 300 dos y de ahi 900 (15 minutos)
        // para siempre. Antes eran 5 x 20 s y se rendia.
        internal static int EsperaDeReintentoVoz(int intento)
        {
            int[] esperas = new int[] { 15, 15, 15, 30, 60, 60, 60, 300, 300, 900 };
            if (intento < 0) intento = 0;
            return esperas[Math.Min(intento, esperas.Length - 1)];
        }

        // Elige el motor de voz: primero uno en espanol; si solo hay de otro idioma se
        // dice claro, porque reconocer espanol con un motor en ingles da basura.
        static RecognizerInfo ElegirReconocedor(out string motivo)
        {
            motivo = "";
            ReadOnlyCollection<RecognizerInfo> lista = null;
            try { lista = SpeechRecognitionEngine.InstalledRecognizers(); }
            catch (Exception e) { motivo = "Windows no tiene el componente de reconocimiento de voz (" + Corto(e.Message) + ")"; return null; }
            if (lista == null || lista.Count == 0)
            {
                motivo = "Windows no tiene ningun motor de reconocimiento de voz instalado";
                return null;
            }
            // El de Mexico primero: el es-ES de Espana le cuesta con el acento mexicano, y si
            // hay uno de su pais no tiene sentido usar el de alla.
            string[] orden = new string[] { "es-mx", "es-419", "es-us", "es" };
            RecognizerInfo es = null;
            for (int k = 0; k < orden.Length && es == null; k++)
            {
                foreach (RecognizerInfo ri in lista)
                {
                    string c = ri.Culture == null ? "" : ri.Culture.Name.ToLower();
                    if (c.StartsWith(orden[k])) { es = ri; break; }
                }
            }
            if (es != null) return es;
            motivo = "hay motor de voz, pero no en espanol (instalados: " + NombresCulturas(lista) + "). Con un motor en otro idioma no se entiende el espanol";
            return null;
        }

        static string NombresCulturas(ReadOnlyCollection<RecognizerInfo> lista)
        {
            StringBuilder sb = new StringBuilder();
            foreach (RecognizerInfo ri in lista)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(ri.Culture == null ? "?" : ri.Culture.Name);
            }
            return sb.ToString();
        }

        // "Visor ..." es la unica forma de que atienda sin push-to-talk.
        static Grammar GramaticaDespierto(System.Globalization.CultureInfo cultura)
        {
            try
            {
                GrammarBuilder gb = new GrammarBuilder();
                if (cultura != null) gb.Culture = cultura;
                // La palabra configurada, con las formas de llamarla que la gente usa.
                string pal = PalabraClave;
                string mayus = pal.Length > 0 ? (char.ToUpper(pal[0]).ToString() + (pal.Length > 1 ? pal.Substring(1) : "")) : pal;
                Choices arranque = new Choices(new string[] { mayus, "Oye " + mayus, "Hey " + mayus, "Oiga " + mayus });
                gb.Append(arranque);
                gb.AppendDictation();
                Grammar g = new Grammar(gb);
                g.Name = "despierto";
                return g;
            }
            catch (Exception e)
            {
                Anotar("voz: no pude armar la gramatica de activacion: " + e.Message);
                return null;
            }
        }

        // ---------- eventos del motor ----------

        static void VozNivelAudio(object o, AudioLevelUpdatedEventArgs e)
        {
            double n = e.AudioLevel / 100.0;
            if (n < 0) n = 0;
            if (n > 1) n = 1;
            NivelVoz = n;
            ultimoNivel = DateTime.Now;
            // Guarda el pico de los ultimos segundos: con la tele de fondo el motor inventa
            // frases, y sin nivel no deben llegar al modelo ni como ambiente.
            lock (candadoPico)
            {
                picoHora[picoSiguiente] = DateTime.Now;
                picoValor[picoSiguiente] = n;
                picoSiguiente = (picoSiguiente + 1) % picoHora.Length;
            }
        }

        static readonly object candadoPico = new object();
        static readonly DateTime[] picoHora = new DateTime[120];
        static readonly double[] picoValor = new double[120];
        static int picoSiguiente = 0;

        // La compuerta, en una funcion aparte para poder probarla sin microfono.
        internal static bool PasaNivel(double pico)
        {
            return pico >= NivelMinimoFrase;
        }

        // Nivel mas alto visto en los ultimos milisegundos. 0 si no hay muestras.
        internal static double PicoUltimos(int ms)
        {
            double max = 0;
            DateTime desde = DateTime.Now.AddMilliseconds(-ms);
            lock (candadoPico)
            {
                for (int i = 0; i < picoHora.Length; i++)
                    if (picoHora[i] >= desde && picoValor[i] > max) max = picoValor[i];
            }
            return max;
        }

        // Si deja de llegar audio, la barra baja sola: no se queda pegada arriba.
        static void VigiaNivel()
        {
            while (true)
            {
                try
                {
                    if ((DateTime.Now - ultimoNivel).TotalMilliseconds > 250) NivelVoz = NivelVoz * 0.75;
                    if (NivelVoz < 0.01) NivelVoz = 0;
                    // Si el boton se quedo "apretado" (se solto fuera de la ventana, o el
                    // gancho no vio el soltar), se suelta solo a los 20 segundos: no se
                    // queda escuchando la platica para siempre.
                    if (pttApretado && (DateTime.Now - pttDesde).TotalSeconds > 20)
                    {
                        pttApretado = false;
                        Anotar("voz: el push-to-talk llevaba mas de 20 s apretado; lo suelto solo");
                    }
                }
                catch { }
                Thread.Sleep(120);
            }
        }

        // Tres segundos midiendo el nivel. Es el numero que separa "no hay microfono" de "hay
        // microfono y el motor no reconoce": si el maximo es 0.00 no llega nada (permiso de
        // Windows, dispositivo mudo o equivocado) y si llega, el problema es la gramatica.
        static void SondaDeMicrofono()
        {
            try
            {
                // Tres intentos de 3 s. Con uno solo, si en esos tres segundos no hablaba, salia
                // 0.00 y parecia que el microfono no entregaba nada: eso paso a las 18:23 y
                // mando el diagnostico por el camino equivocado.
                double max = 0;
                for (int intento = 0; intento < 3; intento++)
                {
                    DateTime fin = DateTime.Now.AddSeconds(3);
                    while (DateTime.Now < fin)
                    {
                        if (NivelVoz > max) max = NivelVoz;
                        Thread.Sleep(100);
                    }
                    if (max >= 0.01) break;
                    Thread.Sleep(1000);
                }
                string linea = "VOZ microfono: nivel maximo en 3 s (tres intentos) = " + max.ToString("0.00")
                    + (max < 0.01
                        ? " (silencio total: o no habia nadie hablando, o no llega audio al motor)"
                        : " (llega audio: si la palabra no entra, el problema es el reconocimiento)");
                AnotarConsola(linea);
                AnotarRemoto(linea);
                EscribirVoz(linea);
                // Si no llego nada, el siguiente dato es QUE dispositivos hay y como estan.
                if (max < 0.01) MedirDispositivosSiNoLlegaAudio();
            }
            catch { }
        }


        // ---------- dispositivos de entrada ----------
        // Enumerar y medir el nivel de cada microfono. Hace falta porque en escritorio remoto
        // el microfono del telefono solo existe en la PC si el cliente lo redirige, y entonces
        // "no llega audio" no es un permiso de Windows sino que no hay dispositivo.

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct WAVEINCAPS
        {
            public short wMid;
            public short wPid;
            public int vDriverVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
            public int dwFormats;
            public short wChannels;
            public short wReserved1;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WAVEFORMATEX
        {
            public short wFormatTag;
            public short nChannels;
            public int nSamplesPerSec;
            public int nAvgBytesPerSec;
            public short nBlockAlign;
            public short wBitsPerSample;
            public short cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WAVEHDR
        {
            public IntPtr lpData;
            public int dwBufferLength;
            public int dwBytesRecorded;
            public IntPtr dwUser;
            public int dwFlags;
            public int dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        delegate void WaveInProc(IntPtr hwi, int uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);

        [DllImport("winmm.dll")] static extern int waveInGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int waveInGetDevCaps(IntPtr uDeviceID, ref WAVEINCAPS pwic, int cbwic);
        [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr hwi, int uDeviceID, ref WAVEFORMATEX pwfx, WaveInProc dwCallback, IntPtr dwInstance, int fdwOpen);
        [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr hwi, IntPtr pwh, int cbwh);
        [DllImport("winmm.dll")] static extern int waveInStart(IntPtr hwi);
        [DllImport("winmm.dll")] static extern int waveInStop(IntPtr hwi);
        [DllImport("winmm.dll")] static extern int waveInReset(IntPtr hwi);
        [DllImport("winmm.dll")] static extern int waveInClose(IntPtr hwi);

        // ---------- por que no entra audio ----------
        // "El motor arranca y el pico esta en 0.00" no dice nada por si solo. Esto si: con que
        // usuario y en que sesion corre, que dispositivos hay, cual abre Windows por defecto, si
        // el permiso de microfono esta concedido (el general y el de esta aplicacion) y si el
        // flujo devuelve muestras de verdad.

        internal static string PermisoDeMicrofono(string valor)
        {
            string v = (valor ?? "").Trim().ToLowerInvariant();
            if (v == "allow") return "concedido";
            if (v == "deny") return "denegado";
            if (v == "prompt") return "pregunta";
            return "no dice";
        }

        const string ClaveConsent = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";

        static string ValorDeRegistro(Microsoft.Win32.RegistryKey baseKey, string ruta, string nombre)
        {
            try
            {
                using (Microsoft.Win32.RegistryKey k = baseKey.OpenSubKey(ruta))
                {
                    if (k == null) return null;
                    object v = k.GetValue(nombre);
                    return v == null ? null : v.ToString();
                }
            }
            catch { return null; }
        }

        // El permiso general: "Permitir que las aplicaciones usen mi microfono".
        internal static string PermisoGlobal()
        {
            return PermisoDeMicrofono(ValorDeRegistro(Microsoft.Win32.Registry.CurrentUser, ClaveConsent, "Value"));
        }

        // El permiso de esta aplicacion en concreto, que es el que Windows pregunta la primera
        // vez que el programa abre el microfono. Si no esta en la lista, no se ha preguntado.
        internal static string PermisoDeLaApp()
        {
            try
            {
                string[] donde = new string[] { ClaveConsent, ClaveConsent + @"\NonPackaged" };
                for (int d = 0; d < donde.Length; d++)
                {
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(donde[d]))
                    {
                        if (k == null) continue;
                        string[] subs = k.GetSubKeyNames();
                        for (int i = 0; i < subs.Length; i++)
                        {
                            if (subs[i].ToLowerInvariant().IndexOf("visoragente") < 0) continue;
                            using (Microsoft.Win32.RegistryKey app = k.OpenSubKey(subs[i]))
                            {
                                if (app == null) continue;
                                object v = app.GetValue("Value");
                                return PermisoDeMicrofono(v == null ? null : v.ToString());
                            }
                        }
                    }
                }
            }
            catch { }
            return "no esta en la lista";
        }

        // El dispositivo de entrada que Windows usa por defecto, por su nombre.
        internal static string DispositivoPorDefecto()
        {
            string n = ValorDeRegistro(Microsoft.Win32.Registry.CurrentUser, @"Software\Microsoft\Multimedia\Sound Mapper", "Record");
            return string.IsNullOrEmpty(n) ? "no dice" : n.Trim();
        }

        // medir=true abre el dispositivo por defecto (WAVE_MAPPER) y dice si devuelve muestras;
        // eso tarda menos de un segundo. medir=false solo informa, para poder preguntarlo desde
        // el portal sin colgar la respuesta.
        internal static string DiagnosticoDeEntrada(bool medir)
        {
            StringBuilder sb = new StringBuilder();
            string usuario = "?";
            try { usuario = Environment.UserName; } catch { }
            int sesion = -1;
            try { sesion = System.Diagnostics.Process.GetCurrentProcess().SessionId; } catch { }
            sb.Append("usuario=").Append(usuario);
            sb.Append(" sesion=").Append(sesion);
            sb.Append(" escritorio=").Append(Environment.UserInteractive ? "interactivo" : "sin escritorio");
            string error = "";
            List<string> disp = DispositivosDeEntrada(out error);
            sb.Append(" dispositivos=").Append(disp.Count);
            if (disp.Count > 0)
            {
                sb.Append(" [");
                for (int i = 0; i < disp.Count && i < 4; i++) { if (i > 0) sb.Append("; "); sb.Append(disp[i]); }
                sb.Append("]");
            }
            if (error.Length > 0) sb.Append(" (").Append(error).Append(")");
            sb.Append(" predeterminado=").Append(DispositivoPorDefecto());
            sb.Append(" permiso_windows=").Append(PermisoGlobal());
            sb.Append(" permiso_app=").Append(PermisoDeLaApp());
            sb.Append(" pico_motor=").Append(PicoUltimos(1500).ToString("0.00"));
            if (medir)
            {
                string errDis = "";
                double pico = NivelDeDispositivo(-1, 900, out errDis);
                // WAVE_MAPPER es -1: en la bitacora se lee "el predeterminado", no "-1".
                if (errDis != null) errDis = errDis.Replace("dispositivo -1", "el dispositivo predeterminado");
                sb.Append(" pico_dispositivo=").Append(pico.ToString("0.00"));
                if (errDis.Length > 0) sb.Append(" (").Append(errDis).Append(")");
                sb.Append(pico > 0.0 ? " muestras=si" : " muestras=no");
            }
            return sb.ToString();
        }

        // Al arrancar el motor se deja escrito el diagnostico completo, sin que haya que pedirlo.
        static void AnotarDiagnosticoDeEntrada()
        {
            try
            {
                Thread h = new Thread(delegate()
                {
                    try
                    {
                        string linea = "VOZ entrada: " + DiagnosticoDeEntrada(true);
                        AnotarConsola(linea);
                        AnotarRemoto(linea);
                        EscribirVoz(linea);
                    }
                    catch (Exception e)
                    {
                        // Si el diagnostico falla, se dice: tragarselo dejaba la linea sin salir y
                        // sin decir por que, que es peor que no tenerla.
                        try { AnotarRemoto("VOZ entrada: no pude leerla: " + e.GetType().Name + ": " + Corto(e.Message)); } catch { }
                    }
                });
                h.IsBackground = true;
                h.Start();
            }
            catch { }
        }

        internal static List<string> DispositivosDeEntrada(out string error)
        {
            error = "";
            List<string> nombres = new List<string>();
            try
            {
                int n = waveInGetNumDevs();
                for (int i = 0; i < n; i++)
                {
                    WAVEINCAPS c = new WAVEINCAPS();
                    int r = waveInGetDevCaps((IntPtr)i, ref c, Marshal.SizeOf(typeof(WAVEINCAPS)));
                    string nombre = (r == 0 && c.szPname != null) ? c.szPname.Trim() : "";
                    nombres.Add(nombre.Length > 0 ? nombre : "dispositivo " + i);
                }
                if (n == 0) error = "no hay ningun dispositivo de entrada";
            }
            catch (Exception e) { error = "no pude listar los dispositivos: " + Corto(e.Message); }
            return nombres;
        }

        // Abre el dispositivo, graba unos milisegundos y devuelve el pico mas alto (0 a 1).
        // Si no se puede abrir lo dice con el codigo de winmm en vez de devolver un cero mudo.
        internal static double NivelDeDispositivo(int indice, int ms, out string error)
        {
            error = "";
            IntPtr hwi = IntPtr.Zero;
            List<IntPtr> cabeceras = new List<IntPtr>();
            List<IntPtr> memorias = new List<IntPtr>();
            double maximo = 0;
            object candado = new object();
            try
            {
                WAVEFORMATEX wf = new WAVEFORMATEX();
                wf.wFormatTag = 1;
                wf.nChannels = 1;
                wf.nSamplesPerSec = 16000;
                wf.wBitsPerSample = 16;
                wf.nBlockAlign = (short)(wf.nChannels * wf.wBitsPerSample / 8);
                wf.nAvgBytesPerSec = wf.nSamplesPerSec * wf.nBlockAlign;
                wf.cbSize = 0;
                WaveInProc proc = delegate(IntPtr h, int msg, IntPtr inst, IntPtr p1, IntPtr p2)
                {
                    try
                    {
                        if (msg != 0x3C0) return;   // WIM_DATA
                        WAVEHDR hdr = (WAVEHDR)Marshal.PtrToStructure(p1, typeof(WAVEHDR));
                        int n = hdr.dwBytesRecorded;
                        if (n > 1 && hdr.lpData != IntPtr.Zero)
                        {
                            byte[] buf = new byte[n];
                            Marshal.Copy(hdr.lpData, buf, 0, n);
                            double m = 0;
                            for (int i = 0; i + 1 < n; i += 2)
                            {
                                short sm = (short)(buf[i] | (buf[i + 1] << 8));
                                double a = Math.Abs((double)sm) / 32768.0;
                                if (a > m) m = a;
                            }
                            lock (candado) { if (m > maximo) maximo = m; }
                        }
                        waveInAddBuffer(h, p1, Marshal.SizeOf(typeof(WAVEHDR)));
                    }
                    catch { }
                };
                int r = waveInOpen(out hwi, indice, ref wf, proc, IntPtr.Zero, 0x30000);
                if (r != 0)
                {
                    error = "no pude abrir el dispositivo " + indice + " (winmm " + r + ")";
                    hwi = IntPtr.Zero;
                    return 0;
                }
                int tam = 3200;   // 100 ms a 16 kHz mono 16 bits
                for (int i = 0; i < 4; i++)
                {
                    IntPtr mem = Marshal.AllocHGlobal(tam);
                    memorias.Add(mem);
                    WAVEHDR hdr = new WAVEHDR();
                    hdr.lpData = mem;
                    hdr.dwBufferLength = tam;
                    IntPtr ph = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WAVEHDR)));
                    Marshal.StructureToPtr(hdr, ph, false);
                    cabeceras.Add(ph);
                    waveInPrepareHeader(hwi, ph, Marshal.SizeOf(typeof(WAVEHDR)));
                    waveInAddBuffer(hwi, ph, Marshal.SizeOf(typeof(WAVEHDR)));
                }
                waveInStart(hwi);
                Thread.Sleep(ms);
                waveInStop(hwi);
                waveInReset(hwi);
                lock (candado) { return maximo; }
            }
            catch (Exception e)
            {
                error = "no pude medir el dispositivo " + indice + ": " + Corto(e.Message);
                return 0;
            }
            finally
            {
                if (hwi != IntPtr.Zero)
                {
                    for (int i = 0; i < cabeceras.Count; i++) { try { waveInUnprepareHeader(hwi, cabeceras[i], Marshal.SizeOf(typeof(WAVEHDR))); } catch { } }
                    try { waveInClose(hwi); } catch { }
                }
                for (int i = 0; i < cabeceras.Count; i++) { try { Marshal.FreeHGlobal(cabeceras[i]); } catch { } }
                for (int i = 0; i < memorias.Count; i++) { try { Marshal.FreeHGlobal(memorias[i]); } catch { } }
            }
        }

        // Una linea por dispositivo, con su nivel. Se manda al registro y se guarda en
        // microfonos.txt: con eso se responde "que microfonos ve la maquina" sin adivinar.
        internal static string RetratoDeMicrofonos(int ms)
        {
            StringBuilder sb = new StringBuilder();
            string error;
            List<string> ds = DispositivosDeEntrada(out error);
            sb.AppendLine("MICROFONOS " + DateTime.Now.ToString("HH:mm:ss") + " (" + ds.Count + " dispositivo(s))");
            if (ds.Count == 0) sb.AppendLine("  no hay ningun dispositivo de entrada" + (error.Length > 0 ? ": " + error : ""));
            for (int i = 0; i < ds.Count; i++)
            {
                string e2;
                double nv = NivelDeDispositivo(i, ms, out e2);
                sb.AppendLine("  [" + i + "] " + ds[i] + " -> nivel maximo en " + (ms / 1000) + " s = " + nv.ToString("0.00") + (e2.Length > 0 ? " (" + e2 + ")" : ""));
            }
            return sb.ToString();
        }

        internal static int ProbarMicrofonos()
        {
            string txt = RetratoDeMicrofonos(2000);
            try { Console.WriteLine(txt); } catch { }
            try { File.WriteAllText(Path.Combine(Carpeta, "microfonos.txt"), txt); } catch { }
            string[] lineas = txt.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lineas.Length; i++) { try { AnotarRemoto(lineas[i].Trim()); } catch { } }
            return 0;
        }

        // Al arrancar, si el motor abrio pero no llego ni un decibelio, se miden los
        // dispositivos uno por uno: asi el registro dice si hay microfono y cual.
        static void MedirDispositivosSiNoLlegaAudio()
        {
            try
            {
                string txt = RetratoDeMicrofonos(2000);
                string[] lineas = txt.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < lineas.Length; i++)
                {
                    AnotarRemoto(lineas[i].Trim());
                    EscribirVoz(lineas[i].Trim());
                }
            }
            catch (Exception e) { try { AnotarRemoto("MICROFONOS: no pude medirlos: " + Corto(e.Message)); } catch { } }
        }

        // Lo que el motor alcanzo a oir, aunque no haya disparado. Tope de 12 por minuto para no
        // gastar la cuota del portal con la platica de fondo.
        static DateTime minutoHipo = DateTime.MinValue;
        static int hiposEnMinuto = 0;

        static bool PuedoAnotarHipo()
        {
            if ((DateTime.Now - minutoHipo).TotalMinutes >= 1) { minutoHipo = DateTime.Now; hiposEnMinuto = 0; }
            if (hiposEnMinuto >= 12) return false;
            hiposEnMinuto++;
            return true;
        }

        static void VozHipo(object o, SpeechHypothesizedEventArgs e)
        {
            try
            {
                if (e == null || e.Result == null) return;
                if (!PuedoAnotarHipo()) return;
                string g = e.Result.Grammar == null ? "?" : e.Result.Grammar.Name;
                string linea = "VOZ " + MarcaDeAhora() + " hipo \"" + e.Result.Text + "\" conf=" + e.Result.Confidence.ToString("0.00") + " gram=" + g;
                EscribirVoz(linea);
                AnotarRemoto(linea);
            }
            catch { }
        }

        static void VozRechazo(object o, SpeechRecognitionRejectedEventArgs e)
        {
            try
            {
                if (e == null || e.Result == null) return;
                if (!PuedoAnotarHipo()) return;
                string g = e.Result.Grammar == null ? "?" : e.Result.Grammar.Name;
                string linea = "VOZ " + MarcaDeAhora() + " no \"" + e.Result.Text + "\" conf=" + e.Result.Confidence.ToString("0.00") + " gram=" + g;
                EscribirVoz(linea);
                AnotarRemoto(linea);
            }
            catch { }
        }

        // El nivel del microfono, anotado con cuentagotas: una linea la primera vez que el
        // dispositivo capta algo y luego cada cinco minutos como mucho. Sin esto no se puede
        // saber desde fuera si el microfono oye o si el que falla es el motor.
        static void VigilarNivel()
        {
            DateTime ultimaLinea = DateTime.MinValue;
            while (true)
            {
                try
                {
                    if (VozActiva && EscuchaSiempre)
                    {
                        double pico = PicoUltimos(2500);
                        if (pico >= 0.05 && (DateTime.Now - ultimaLinea).TotalMinutes >= 5)
                        {
                            ultimaLinea = DateTime.Now;
                            AnotarRemoto("VOZ nivel: pico=" + pico.ToString("0.00") + " el microfono capta");
                        }
                    }
                }
                catch { }
                Thread.Sleep(2000);
            }
        }

        static void VozReconocio(object o, SpeechRecognizedEventArgs e)
        {
            try
            {
                if (e == null || e.Result == null) return;
                AtenderFrase(e.Result.Text, e.Result.Confidence, PicoUltimos(2500));
            }
            catch (Exception ex) { Anotar("voz: fallo al atender lo reconocido: " + ex.Message); }
        }

        // Toda la decision y la ejecucion de una frase, en una sola funcion: la llama el evento
        // del motor y la llama la prueba con el boton apretado. Asi lo que se prueba es el mismo
        // camino que usa el, no una copia.
        internal static bool SinEjecutar = false;   // la prueba no ejecuta acciones de verdad

        internal static string AtenderFrase(string texto, double conf, double pico)
        {
            string motivo = "";
            bool ambiente = false;
            // Compuerta de ruido: si mientras se dijo la frase no hubo nivel, no es una orden.
            // Queda en el registro y NO se manda al modelo.
            if (!PasaNivel(pico))
            {
                string sinNivel = "VOZ " + MarcaDeAhora() + " sin nivel \"" + texto + "\" pico=" + pico.ToString("0.00") + " conf=" + conf.ToString("0.00") + " -> no se manda";
                EscribirVoz(sinNivel);
                AnotarRemoto(sinNivel);
                return "";
            }
            // La tecla fisica manda: si en este instante Ctrl+Alt+V esta apretado, es una orden
            // para el, aunque la bandera del gancho se haya quedado atras por cualquier motivo.
            bool empujando = pttApretado || TeclasDelAtajoApretadas();
            // La frase que llega despues de soltar el boton sigue siendo del boton, pero se marca
            // por CUANDO SE CAPTURO EL AUDIO, no por cuando termino la transcripcion: whisper
            // tarda entre 1 y 13 segundos y la ventana de 8 s se quedaba corta justo cuando mas
            // tardaba, asi que la frase salia con ptt=no y no se ejecutaba. Si no hay marca de
            // captura (motor viejo), queda el respaldo de 20 s.
            string comoSeMarco = "";
            if (!empujando && pttPendiente && pttSolto != DateTime.MinValue)
            {
                bool porCaptura = capturaFin != DateTime.MinValue
                    && capturaFin >= pttAprieta
                    && capturaInicio <= pttSolto.AddSeconds(2);
                bool porVentana = (DateTime.Now - pttSolto).TotalSeconds <= 20
                    && (pttSolto - pttAprieta).TotalMilliseconds >= 250;
                if (porCaptura || porVentana)
                {
                    empujando = true;
                    pttPendiente = false;
                    comoSeMarco = porCaptura ? " captura=si" : " captura=no(ventana)";
                }
            }
            string orden = DecidirVoz(texto, conf, empujando, EscuchaSiempre, false, out motivo, out ambiente);
            string linea = (PrimeraFraseEscucha ? "PRIMERA TRAS PRENDER LA ESCUCHA " : "")
                + "oi \"" + texto + "\" conf=" + conf.ToString("0.00") + " ptt=" + (empujando ? "si" : "no") + comoSeMarco + " permanente=" + (EscuchaSiempre ? "si" : "no") + " -> " + (orden.Length > 0 ? ((ambiente ? "AL MODELO \"" : "EJECUTO \"") + orden + "\"") : ("no (" + motivo + ")"));
            PrimeraFraseEscucha = false;
            EscribirVoz(linea);
            AnotarRemoto("VOZ " + MarcaDeAhora() + " " + linea);
            if (orden.Length == 0) return "";
            if (!SinEjecutar) EjecutarOrdenVoz(orden, ambiente, conf);
            return orden;
        }

        // La misma funcion que usa el gancho, declarada aqui para poder leerla desde el camino
        // de la decision (la del gancho vive dentro de su clase y no se ve desde fuera).
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int vKey);

        // Las tres teclas del atajo, leidas del sistema en este momento.
        internal static bool TeclasDelAtajoApretadas()
        {
            try
            {
                bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
                bool v = (GetAsyncKeyState(0x56) & 0x8000) != 0;
                return ctrl && alt && v;
            }
            catch { return false; }
        }

        // El atajo vale si lo dice la bandera del gancho O si las teclas estan apretadas ahora.
        internal static bool Empujando(bool bandera, bool fisicas)
        {
            return bandera || fisicas;
        }

        // Que motor reconoce de verdad. Se dice al arrancar y lo comprueba la prueba: asi no
        // puede pasar un "lleva whisper" cuando las ordenes siguen yendo por sapi.
        internal static string motorActual = "sapi";

        internal static string MotorEnUso()
        {
            return motorActual;
        }

        // Solo para la prueba: mueve la misma bandera que mueve el gancho del teclado.
        internal static void PttParaPrueba(bool abajo)
        {
            pttApretado = abajo;
            if (abajo) pttDesde = DateTime.Now;
        }

        internal static void LeerPalabraClave()
        {
            try
            {
                string f = Path.Combine(Carpeta, "palabra.txt");
                if (!File.Exists(f)) return;
                string p = LimpiarDictado(File.ReadAllText(f));
                if (p.Length > 0) PalabraClave = p;
            }
            catch { }
        }

        // Una sola palabra, sin espacios y sin signos: se valida antes de guardarla, porque una
        // palabra con espacios rompe la gramatica del motor y la activacion deja de oirse.
        internal static bool PalabraValida(string p, out string motivo)
        {
            motivo = "";
            if (p == null || p.Length == 0) { motivo = "vacia"; return false; }
            if (p.Length < 3) { motivo = "muy corta (minimo 3 letras)"; return false; }
            if (p.Length > 20) { motivo = "muy larga (maximo 20 letras)"; return false; }
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] == ' ') { motivo = "tiene espacios"; return false; }
                bool vale = (p[i] >= 'a' && p[i] <= 'z') || (p[i] >= '0' && p[i] <= '9');
                if (!vale) { motivo = "tiene signos o acentos"; return false; }
            }
            return true;
        }

        // La gramatica se recarga en caliente: sin reiniciar el programa, la palabra nueva
        // empieza a oirse en la siguiente frase.
        internal static void RecargarGramaticas()
        {
            try
            {
                if (motorVoz == null) return;
                System.Globalization.CultureInfo cultura = motorVoz.RecognizerInfo == null ? null : motorVoz.RecognizerInfo.Culture;
                motorVoz.UnloadAllGrammars();
                Grammar g = GramaticaDespierto(cultura);
                if (g != null) motorVoz.LoadGrammar(g);
                motorVoz.LoadGrammar(new DictationGrammar());
                AnotarConsola("VOZ gramatica recargada con la palabra: " + PalabraClave);
            }
            catch (Exception e) { Anotar("voz: no pude recargar la gramatica: " + e.Message); }
        }

        // Orden del portal: cambiar la palabra de activacion, o contestarla si no trae ninguna.
        // En los dos casos el ULTIMO paso dice exactamente "palabra: <la que quedo>", porque es
        // lo que el portal busca para pintar el boton; si se escribe de otra forma, muestra el
        // texto crudo y el boton se queda con la palabra anterior.
        internal static void Palabra(Dictionary<string, object> orden)
        {
            string id = Str(orden, "id");
            string nueva = "";
            object v;
            if (orden != null && orden.TryGetValue("palabra", out v) && v != null) nueva = v.ToString();
            if (nueva == null) nueva = "";
            if (nueva.Trim().Length == 0)
            {
                AnotarRemoto("VOZ palabra de activacion: " + PalabraClave);
                AnotarConsola("VOZ palabra de activacion: " + PalabraClave);
                Paso(id, 1, 1, "palabra: " + PalabraClave, "ok", true, null);
                return;
            }
            string limpia = LimpiarDictado(nueva);
            string motivo = "";
            if (!PalabraValida(limpia, out motivo))
            {
                AnotarRemoto("VOZ palabra rechazada (" + motivo + "): " + nueva + " ; sigue siendo " + PalabraClave);
                AnotarConsola("VOZ palabra rechazada (" + motivo + "): " + nueva);
                Paso(id, 1, 2, "No cambie la palabra: " + motivo + ". Sigue siendo " + PalabraClave + ".", "error", false, null);
                Paso(id, 2, 2, "palabra: " + PalabraClave, "ok", true, null);
                return;
            }
            PalabraClave = limpia;
            try { File.WriteAllText(Path.Combine(Carpeta, "palabra.txt"), limpia); } catch { }
            RecargarGramaticas();
            AnotarRemoto("VOZ palabra de activacion cambiada a: " + limpia);
            AnotarConsola("VOZ palabra de activacion cambiada a: " + limpia);
            EscribirVoz("palabra de activacion: " + limpia);
            try { AvisoPoner(EstadoDeEscucha()); } catch { }
            Paso(id, 1, 1, "palabra: " + PalabraClave, "ok", true, null);
        }

        internal static bool VentanaAbierta()
        {
            return DateTime.Now < ventanaHasta;
        }

        internal static void AbrirVentana()
        {
            ventanaHasta = DateTime.Now.AddSeconds(SegundosDeVentana);
            FrasesEnVentana = 0;
        }

        // Palabras de una frase, para la guarda de "dos palabras o mas".
        internal static int ContarPalabras(string t)
        {
            if (string.IsNullOrEmpty(t)) return 0;
            int n = 0;
            bool dentro = false;
            for (int i = 0; i < t.Length; i++)
            {
                bool letra = char.IsLetterOrDigit(t[i]);
                if (letra && !dentro) { n++; dentro = true; }
                else if (!letra) dentro = false;
            }
            return n;
        }

        internal static void CerrarVentana()
        {
            ventanaHasta = DateTime.MinValue;
        }

        internal static int SegundosQueQuedan()
        {
            double s = (ventanaHasta - DateTime.Now).TotalSeconds;
            return s > 0 ? (int)Math.Ceiling(s) : 0;
        }

        // Se llama al ejecutar una orden: cada accion renovada la ventana, para poder seguir
        // hablandole sin repetir la palabra.
        internal static void VentanaTrasEjecutar()
        {
            if (EscuchaSiempre) AbrirVentana();
        }

        // Lo que dice el aviso flotante y la ventana. Sin ambiguedad: si el motor esta oyendo
        // pero no espera ordenes, lo dice. Ese fue el engano que vio: "en linea" con las
        // barras moviendose.
        internal static string EstadoDeEscucha()
        {
            // Si no hay motor o no abrio el microfono, el aviso NO puede decir "esperando":
            // eso es mentir y es peor que antes, porque parece que escucha y no oye nada.
            if (!VozActiva) return "sin microfono";
            if (pttApretado) return "escuchando (boton)";
            if (!EscuchaSiempre) return "en linea";
            if (EscuchaLibre) return "escuchando";
            // Con la ventana abierta el aviso lo dice: asi se ve que esta oyendo ordenes
            // sin la palabra, y no parece que se quedo sordo.
            if (VentanaAbierta()) return "escuchando, quedan " + SegundosQueQuedan() + " s";
            return "esperando " + PalabraClave;
        }

        // La frase empieza con la palabra de activacion (o con "oye/hey/oiga" delante).
        // Una palabra suelta es la palabra de activacion (con sus variantes del motor).
        internal static bool EsLaPalabra(string palabra)
        {
            if (string.IsNullOrEmpty(palabra)) return false;
            string p = palabra.Trim();
            if (p.Length == 0) return false;
            if (p == PalabraClave) return true;
            // "visor" SIEMPRE vale, aunque alguien haya cambiado la palabra desde el portal: el
            // la usa como el boton y no puede dejar de disparar porque otro cambio la palabra.
            if (p == "visor") return true;
            // Variantes que el motor devuelve seguido al oir "visor" en espanol. Se aceptan tal
            // cual: exigir una sola letra de diferencia dejaba fuera "viso" y "vison", que es
            // lo que mas sale.
            if (true)
            {
                string[] variantes = new string[] { "visor", "viso", "bisor", "biso", "vison", "bison", "vizo", "visar", "vision", "bision", "visol", "visr", "bisol", "virsor" };
                for (int i = 0; i < variantes.Length; i++)
                    if (p == variantes[i]) return true;
            }
            return Parecida(PalabraClave, p) || Parecida("visor", p);
        }

        // Donde esta la palabra dentro de las TRES primeras palabras, o -1. Antes se exigia la
        // primera: "hola visor abre excel" no entraba, y el dice la palabra donde cae.
        internal static int IndiceDeLaPalabra(string limpio)
        {
            if (string.IsNullOrEmpty(limpio)) return -1;
            string[] partes = limpio.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int tope = Math.Min(3, partes.Length);
            for (int i = 0; i < tope; i++)
                if (EsLaPalabra(partes[i])) return i;
            return -1;
        }

        internal static bool EmpiezaConPalabra(string limpio)
        {
            return IndiceDeLaPalabra(limpio) >= 0;
        }

        // Distancia de una letra como maximo, y solo para palabras de 5 letras o mas: con menos,
        // "uno" y "dos" quedarian a una letra y dispararia cualquier cosa.
        internal static bool Parecida(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            if (a == b) return true;
            if (a.Length < 5) return false;
            int la = a.Length, lb = b.Length;
            if (Math.Abs(la - lb) > 1) return false;
            int i = 0, j = 0, fallos = 0;
            while (i < la && j < lb)
            {
                if (a[i] == b[j]) { i++; j++; continue; }
                fallos++;
                if (fallos > 1) return false;
                if (la > lb) i++;
                else if (lb > la) j++;
                else { i++; j++; }
            }
            if (i < la || j < lb) fallos++;
            return fallos <= 1;
        }

        // La frase sin la palabra de activacion delante.
        // Todo lo que va DESPUES de la palabra. Antes solo se quitaba si era la primera y
        // exacta, asi que "viso abre excel" llegaba al modelo con "viso" delante.
        internal static string SinPalabra(string limpio)
        {
            string r = limpio == null ? "" : limpio.Trim();
            if (r.Length == 0) return "";
            int i = IndiceDeLaPalabra(r);
            if (i < 0) return r;
            string[] partes = r.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (i + 1 >= partes.Length) return "";
            return string.Join(" ", partes, i + 1, partes.Length - i - 1).Trim();
        }

        // La decision, en una sola funcion pura para poder probarla sin microfono.
        // Devuelve la orden a ejecutar, o "" con el motivo.
        internal static string DecidirVoz(string texto, double confianza, bool empujando, bool permanente, bool esDespierto, out string motivo)
        {
            bool ambiente;
            return DecidirVoz(texto, confianza, empujando, permanente, esDespierto, out motivo, out ambiente);
        }

        // ambiente = la frase NO viene del push-to-talk: va al modelo para que el decida si se
        // le esta hablando a el y que accion es. Sin listas de palabras: es lo que pidio.
        internal static string DecidirVoz(string texto, double confianza, bool empujando, bool permanente, bool esDespierto, out string motivo, out bool ambiente)
        {
            motivo = "";
            ambiente = false;
            string limpio = LimpiarDictado(texto);
            if (limpio.Length == 0) { motivo = "vacio"; return ""; }
            if (empujando)
            {
                // El esta apretando el boton: es para el. Va directo, sin preguntarle al modelo.
                if (confianza < 0.30) { motivo = "poca confianza (" + confianza.ToString("0.00") + ")"; return ""; }
                return SinDespertador(limpio);
            }
            if (!permanente) { motivo = "no estaba escuchando"; return ""; }
            // Con el modo escucha prendido hay dos puertas: la palabra de activacion y la
            // ventana que deja abierta. Dentro de la ventana no hace falta repetirla. Fuera de
            // la ventana y sin la palabra, la frase es ambiente: se tira y se anota por que.
            if (EmpiezaConPalabra(limpio))
            {
                if (confianza < 0.20) { motivo = "poca confianza (" + confianza.ToString("0.00") + ")"; return ""; }
                string sin = SinPalabra(limpio);
                if (sin.Length == 0)
                {
                    AbrirVentana();
                    motivo = "solo la palabra: ventana abierta " + SegundosDeVentana + " s";
                    return "";
                }
                ambiente = true;
                return sin;
            }
            // Escucha libre: la frase vale sin palabra y sin boton, con tres guardas para que no
            // dispare con cualquier ruido: dos palabras o mas, confianza arriba de 0.35 y que no
            // sea la misma frase que la anterior (la tele repite, el no).
            if (EscuchaLibre)
            {
                int palabrasLibre = ContarPalabras(limpio);
                if (palabrasLibre < 2) { motivo = "libre pero una sola palabra"; return ""; }
                if (confianza <= 0.35) { motivo = "libre pero poca confianza (" + confianza.ToString("0.00") + ")"; return ""; }
                if (limpio == ultimaFraseLibre) { motivo = "libre pero es la misma frase que la anterior"; return ""; }
                ultimaFraseLibre = limpio;
                ambiente = true;
                return limpio;
            }
            // La ventana de 45 s ya NO manda nada al portal. En su equipo se colaron ocho de
            // nueve ordenes que eran la television: con la ventana abierta cualquier frase de dos
            // palabras iba al modelo. Ahora solo entra lo que empieza con la palabra; lo de la
            // ventana se queda aqui, anotado, sin salir de la maquina.
            if (permanente && VentanaAbierta())
            {
                motivo = "en la ventana pero sin la palabra: se queda local, no va al portal";
                return "";
            }
            motivo = "sin la palabra y sin push-to-talk (ventana cerrada)";
            return "";
        }

        // Quita puntuacion sobrante y espacios repetidos, y pasa a minusculas sin acentos.
        internal static string LimpiarDictado(string t)
        {
            if (t == null) return "";
            string r = Plano(t);
            StringBuilder sb = new StringBuilder();
            bool espacio = false;
            for (int i = 0; i < r.Length; i++)
            {
                char c = r[i];
                bool vale = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == ' ' || c == ':' || c == '.' || c == ',';
                if (!vale) continue;
                if (c == '.' || c == ',')
                {
                    // el punto y la coma solo valen dentro de horas tipo 8:30; fuera se tiran
                    bool hora = (i + 1 < r.Length && r[i + 1] >= '0' && r[i + 1] <= '9' && i > 0 && r[i - 1] >= '0' && r[i - 1] <= '9');
                    if (!hora) continue;
                }
                if (c == ' ')
                {
                    if (espacio || sb.Length == 0) continue;
                    espacio = true;
                    sb.Append(' ');
                    continue;
                }
                espacio = false;
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        internal static bool EmpiezaDespierto(string limpio)
        {
            return EmpiezaConPalabra(limpio);
        }

        internal static string SinDespertador(string limpio)
        {
            return SinPalabra(limpio);
        }

        // ---------- push-to-talk y doble toque ----------

        internal static void ToquePTT(bool abajo)
        {
            ToquePTT(abajo, false);
        }

        // boton=true: viene del boton "Hablar" de la ventana. Ese boton NO es el atajo: un clic
        // corto ahi es "quiero hablar", no un doble toque para prender la escucha. Antes
        // compartia el camino del atajo, asi que doce clics seguidos solo prendian y apagaban la
        // escucha y no se dictaba nada: parecia que no accionaba.
        internal static void ToquePTT(bool abajo, bool boton)
        {
            try
            {
                if (abajo)
                {
                    if (pttApretado) return;
                    pttApretado = true;
                    pttDesde = DateTime.Now;
                    pttAprieta = DateTime.Now;
                    pttPendiente = true;
                    AvisoPoner("te escucho");
                    // Lo que hubiera en el bote es de antes de apretar: se tira, para que la orden
                    // sea lo que dice ahora y no minutos de television.
                    VaciarBoteDeAudio = true;
                    // Que quede en el registro: si aprieta el atajo y no aparece esta linea, el
                    // problema es el gancho del teclado y no el motor.
                    AnotarConsola("VOZ ptt: apretado" + (boton ? " (boton de la ventana)" : ""));
                    AnotarRemoto("VOZ ptt: apretado" + (boton ? " (boton de la ventana)" : " (habla y suelta)"));
                }
                else
                {
                    if (!pttApretado) return;
                    pttApretado = false;
                    pttSolto = DateTime.Now;
                    pttPendiente = true;
                    double ms = (DateTime.Now - pttDesde).TotalMilliseconds;
                    AnotarRemoto("VOZ ptt: soltado a los " + ((int)(ms / 1000)) + " s");
                    if (boton && ms < 250)
                    {
                        // Clic corto en el boton: la persona quiere hablar, no mantener apretado.
                        // Se le dejan 3 s de ventana (el motor transcribe con retraso) y se dice.
                        pttAprieta = DateTime.Now.AddSeconds(-3);
                        AnotarConsola("VOZ ptt: clic corto en el boton, escucho 3 s");
                        AnotarRemoto("VOZ ptt: clic corto en el boton -> escucho 3 s");
                        AvisoPoner("te escucho");
                        return;
                    }
                    bool doble = !boton && ms < 350 && ultimoToque != DateTime.MinValue && (DateTime.Now - ultimoToque).TotalMilliseconds < 800;
                    if (doble)
                    {
                        PonerEscucha(!EscuchaSiempre, "doble toque de Ctrl+Alt+V");
                        ultimoToque = DateTime.MinValue;
                        AnotarConsola("VOZ escucha permanente: " + (EscuchaSiempre ? "prendida" : "apagada"));
                        EscribirVoz("escucha permanente " + (EscuchaSiempre ? "prendida" : "apagada"));
                        AvisoPoner(EstadoDeEscucha());
                    }
                    else
                    {
                        ultimoToque = DateTime.Now;
                        if (ms >= 350) AvisoPoner(EstadoDeEscucha());
                    }
                }
            }
            catch (Exception e) { Anotar("voz: fallo el push-to-talk: " + e.Message); }
        }

        // ---------- ejecutar lo dictado ----------

        internal static void EjecutarOrdenVoz(string orden)
        {
            EjecutarOrdenVoz(orden, false, 1.0);
        }

        // ambiente=true: la frase salio del modo escucha, no del push-to-talk. En ese caso la
        // decide el modelo del portal (el le manda el texto y su confianza) y NUNCA se cae al
        // plan local: ejecutar a ciegas lo que se oyo en la habitacion seria peor que no hacer nada.
        internal static void EjecutarOrdenVoz(string orden, bool ambiente, double confianza)
        {
            if (string.IsNullOrEmpty(orden)) return;
            if (Pausado) { AvisoPoner("en pausa"); AnotarConsola("VOZ orden ignorada, el agente esta en pausa: " + orden); return; }
            if (ambiente)
            {
                // Guardia de ritmo, no de significado: una frase cada 1.5 s como mucho. El
                // motor de voz parte una frase larga en pedazos y no queremos una llamada al
                // modelo por pedazo. Lo que se descarta se dice, no se tira en silencio.
                lock (candadoVoz)
                {
                    if ((DateTime.Now - ultimoAmbiente).TotalSeconds < 1.5)
                    {
                        EscribirVoz("VOZ frase ambiente descartada por ritmo: " + orden);
                        AnotarRemoto("VOZ frase ambiente descartada por ritmo (menos de 1.5 s): " + orden);
                        return;
                    }
                    ultimoAmbiente = DateTime.Now;
                }
            }
            VentanaTrasEjecutar();
            AvisoPoner("te oi");
            AnotarConsola("VOZ orden" + (ambiente ? " (ambiente, decide el modelo)" : "") + ": " + orden);
            // Al portal tambien: sin esta linea, entre "oi ... EJECUTO" y "VOZ resultado" no hay
            // nada escrito, y cuando no hace nada no se puede saber por donde se quedo.
            AnotarRemoto("VOZ orden" + (ambiente ? " (ambiente)" : "") + ": " + orden);
            // La decision va en su propio hilo. La llamada al portal puede tardar hasta 15 s
            // (es su tope), y si se hiciera en el hilo del motor de voz, una frase lenta dejaria
            // sorda la maquina justo cuando la persona esta hablando.
            Thread hiloOrden = new Thread(delegate() { ResolverOrdenVoz(orden, ambiente, confianza); });
            hiloOrden.IsBackground = true;
            hiloOrden.Start();
        }

        static void ResolverOrdenVoz(string orden, bool ambiente, double confianza)
        {
            string respuesta = "";
            if (!ambiente && Tareas.IntentarOrden(orden, out respuesta))
            {
                AnotarConsola("VOZ tareas: " + respuesta);
                AnotarRemoto("VOZ resultado: tarea programada: " + respuesta);
                EscribirVoz("tareas: " + respuesta);
                AvisoPoner("listo");
                return;
            }
            // Lo que se ejecute tiene que pasar por el mismo cerebro que el telefono: la
            // orden va al portal y la decide la neurona. Solo si el portal NO contesta se
            // cae al plan local, y el registro lo dice con todas sus letras.
            string estado = "", pregunta = "", error = "";
            bool detenida = false, sinPortal = false, vista = false;
            string resumen = "", idOrden = "";
            bool ok = OrdenPorPortal(orden, ambiente, confianza, out estado, out detenida, out pregunta, out error, out sinPortal,
                out vista, out resumen, out idOrden);
            if (ok && detenida)
            {
                EscribirVoz("VOZ detenida por el portal: " + pregunta);
                AnotarRemoto("VOZ resultado: detenida por el portal, pregunta: " + pregunta);
                AnotarConsola("VOZ detenida por el portal: " + pregunta);
                AvisoPoner("me detuve");
                return;
            }
            if (ok && vista)
            {
                // El portal la dejo en vista: se le enseña el resumen y la orden, y se le pide
                // el si con dos botones. Antes solo decia "va por el portal" y se quedaba mudo.
                EscribirVoz("VOZ vista: esperando el si del usuario (" + (resumen.Length > 0 ? resumen : "sin resumen") + ")");
                AnotarRemoto("VOZ resultado: el portal la dejo en vista, preguntando antes de hacer nada");
                PedirConfirmacion(idOrden, resumen, orden, pregunta);
                return;
            }
            if (ok)
            {
                MarcarOrdenEnElPortal(orden);
                EscribirVoz("VOZ va por el portal (" + (estado.Length > 0 ? estado : "en cola") + ")");
                AnotarRemoto("VOZ resultado: va por el portal (" + (estado.Length > 0 ? estado : "en cola") + ")");
                AvisoPoner("va por el portal");
                return;
            }
            if (!sinPortal)
            {
                EscribirVoz("VOZ no se ejecuto: " + error);
                AnotarRemoto("VOZ resultado: no se ejecuto: " + error);
                AnotarConsola("VOZ no se ejecuto: " + error);
                AvisoPoner("no se pudo");
                return;
            }
            if (ambiente)
            {
                // Sin portal no hay quien decida si le hablaban a el: la frase se queda sin
                // ejecutar y se dice, en vez de adivinar con el plan local.
                EscribirVoz("VOZ sin portal: frase ambiente descartada, no se ejecuta a ciegas");
                AnotarRemoto("VOZ resultado: sin portal, frase ambiente descartada");
                AnotarConsola("VOZ sin portal: frase ambiente descartada, no se ejecuta a ciegas");
                AvisoPoner(EstadoDeEscucha());
                return;
            }
            EscribirVoz("VOZ sin portal: lo decide el Visor solo");
            AnotarRemoto("VOZ resultado: sin portal, decide el Visor solo (plan local)");
            AnotarConsola("VOZ sin portal: lo decide el Visor solo");
            Thread h = new Thread(delegate()
            {
                try
                {
                    Dictionary<string, object> o = new Dictionary<string, object>();
                    o["id"] = "local";
                    o["prompt"] = orden;
                    Plan(o);
                    AnotarRemoto("VOZ resultado: plan local termino");
                }
                catch (Exception e)
                {
                    Anotar("voz: la orden fallo: " + e.Message);
                    AnotarRemoto("VOZ resultado: el plan local fallo: " + e.Message);
                }
                finally { AvisoPoner(EstadoDeEscucha()); }
            });
            h.IsBackground = true;
            h.Start();
        }

        // ---------- la orden que se fue al portal y no volvio ----------

        internal static void MarcarOrdenEnElPortal(string orden)
        {
            esperandoDelPortal = DateTime.Now;
            esperandoTexto = orden == null ? "" : orden;
        }

        // El portal ya devolvio la orden y se esta ejecutando: se deja de esperar.
        internal static void LlegoLaOrdenDelPortal()
        {
            esperandoDelPortal = DateTime.MinValue;
        }

        internal static string TextoEsperandoDelPortal()
        {
            return esperandoTexto;
        }

        // true una sola vez, cuando ya pasaron los segundos de espera. La cuenta va aparte para
        // poder probarla sin relojes.
        internal static bool VencioLaEsperaDelPortal(DateTime ahora, out int segundos)
        {
            segundos = 0;
            if (esperandoDelPortal == DateTime.MinValue) return false;
            segundos = (int)(ahora - esperandoDelPortal).TotalSeconds;
            if (segundos < SegundosDeEsperaDelPortal) return false;
            esperandoDelPortal = DateTime.MinValue;
            return true;
        }

        internal static bool VencioLaEsperaDelPortal(out int segundos)
        {
            return VencioLaEsperaDelPortal(DateTime.Now, out segundos);
        }

        // UN solo camino para el modo escucha: el boton de la ventana, el menu de la bandeja,
        // el doble toque y la orden del portal pasan todos por aqui. Asi no hay dos caminos
        // que digan cosas distintas (era el caso: el portal cambiaba el estado y el boton de
        // la ventana seguia diciendo lo de antes).
        internal static void PonerEscucha(bool on, string origen)
        {
            bool cambio = EscuchaSiempre != on;
            EscuchaSiempre = on;
            if (on) PrimeraFraseEscucha = true;
            else CerrarVentana();
            AvisoPoner(EstadoDeEscucha());
            RefrescarMicro();
            try { if (Programa.W != null) Programa.W.RefrescarEscucha(); } catch { }
            if (cambio)
            {
                string linea = "escucha permanente: " + (on ? "prendida" : "apagada") + " (" + origen + ")";
                AnotarConsola("VOZ " + linea);
                AnotarRemoto("VOZ " + linea);
                EscribirVoz(linea);
            }
        }

        // Prender o apagar la escucha libre. Se recuerda en un archivo, para que despues de
        // actualizar o reiniciar siga como el lo dejo.
        internal static void PonerEscuchaLibre(bool on, string origen)
        {
            EscuchaLibre = on;
            try { File.WriteAllText(Path.Combine(Carpeta, "escucha-libre.txt"), on ? "si" : "no"); } catch { }
            string linea = "escucha libre: " + (on ? "prendida" : "apagada") + " (" + origen + ")";
            AnotarConsola("VOZ " + linea);
            AnotarRemoto("VOZ " + linea);
            EscribirVoz(linea);
            AvisoPoner(EstadoDeEscucha());
        }

        internal static void LeerEscuchaLibre()
        {
            try
            {
                string f = Path.Combine(Carpeta, "escucha-libre.txt");
                if (File.Exists(f)) EscuchaLibre = File.ReadAllText(f).Trim() == "si";
            }
            catch { }
        }

        // Interruptor del modo escucha desde el portal, para que lo pueda prender desde el
        // telefono y no tenga que buscar el boton en la ventana del escritorio. Con "on" lo
        // pone; sin "on" solo contesta como esta, para preguntar sin adivinar.
        internal static void Escucha(Dictionary<string, object> orden)
        {
            bool hayOn = false, on = false;
            object v;
            if (orden != null && orden.TryGetValue("on", out v) && v != null)
            {
                try { on = Convert.ToBoolean(v); hayOn = true; }
                catch { hayOn = false; }
            }
            if (hayOn) PonerEscucha(on, "lo pidio el portal");
            // El portal tambien puede prender o apagar la escucha libre con "libre": true/false.
            object vLibre;
            if (orden != null && orden.TryGetValue("libre", out vLibre) && vLibre != null)
            {
                bool libre = false;
                bool hayLibre = true;
                try { libre = Convert.ToBoolean(vLibre); } catch { hayLibre = false; }
                if (hayLibre) PonerEscuchaLibre(libre, "lo pidio el portal");
            }
            double pico = PicoUltimos(1500);
            string linea = "escucha permanente: " + (EscuchaSiempre ? "prendida" : "apagada")
                + " libre=" + (EscuchaLibre ? "si" : "no")
                + " motor=" + (VozActiva ? "abierto" : "cerrado")
                + " pico=" + pico.ToString("0.00")
                + (hayOn ? " (lo pidio el portal)" : " (consulta del portal)");
            // Motor abierto y ni una muestra: se dice de donde viene la entrada, que permiso hay
            // y si el dispositivo entrega algo. Sin esto, "pico=0.00" manda a adivinar.
            // Sin abrir el microfono aqui: mientras whisper lo tiene abierto, abrirlo otra vez para
            // medirlo es una llamada nativa de mas en el camino caliente, y ya no hace falta. Los
            // trozos de la ventana de 30 s dicen mejor si el dispositivo entrega.
            if (VozActiva && pico <= 0.0) linea = linea + " | " + DiagnosticoDeEntrada(false);
            AnotarConsola("VOZ " + linea);
            AnotarRemoto("VOZ " + linea);
            EscribirVoz(linea);
        }

        // ---------- registro ----------

        internal static string MarcaDeAhora()
        {
            return DateTime.Now.ToString("HH:mm:ss.fff");
        }

        internal static void EscribirVoz(string linea)
        {
            try
            {
                string f = Path.Combine(Carpeta, "voz.txt");
                FileInfo fi = new FileInfo(f);
                if (fi.Exists && fi.Length > 200000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("HH:mm:ss") + "  " + Programa.Enmascarar(linea) + Environment.NewLine);
            }
            catch { }
        }

        // ---------- prueba sin microfono ----------

        internal static int PruebaVoz()
        {
            StringBuilder sb = new StringBuilder();
            int fallos = 0;
            sb.AppendLine("PRUEBA VOZ " + DateTime.Now.ToString("s"));
            // La cadencia de reintentos del microfono: antes se rendia a los 80 s y la sesion
            // entera se quedaba sin voz. Ahora empieza rapido y sigue espaciandose, sin rendirse.
            bool okEsperas = EsperaDeReintentoVoz(0) == 15 && EsperaDeReintentoVoz(2) == 15
                && EsperaDeReintentoVoz(4) == 60 && EsperaDeReintentoVoz(9) == 900
                && EsperaDeReintentoVoz(50) == 900 && EsperaDeReintentoVoz(-3) == 15;
            sb.AppendLine((okEsperas ? "ok   " : "FALLO") + "  el microfono se reintenta sin rendirse: 15 s al principio y luego cada 15 min ("
                + EsperaDeReintentoVoz(0) + ", " + EsperaDeReintentoVoz(4) + ", " + EsperaDeReintentoVoz(9) + ", " + EsperaDeReintentoVoz(50) + " s)");
            if (!okEsperas) fallos++;
            // Como venia el modo escucha de fabrica, antes de que la prueba lo toque.
            bool escuchaDeFabrica = EscuchaSiempre;
            try
            {
                ReadOnlyCollection<RecognizerInfo> lista = SpeechRecognitionEngine.InstalledRecognizers();
                sb.AppendLine("reconocedores instalados: " + lista.Count);
                foreach (RecognizerInfo ri in lista) sb.AppendLine("  " + (ri.Culture == null ? "?" : ri.Culture.Name) + " / " + ri.Name);
                string motivo = "";
                RecognizerInfo elegido = ElegirReconocedor(out motivo);
                sb.AppendLine(elegido != null ? ("elegido: " + elegido.Culture.Name) : ("sin motor util: " + motivo));
            }
            catch (Exception e) { sb.AppendLine("no pude listar reconocedores: " + e.Message); }

            // La tabla de decision: es lo que decide si se ejecuta o no.
            // El push-to-talk va directo: si el esta apretando, es para el y no se le pregunta
            // al modelo si le hablaron.
            CerrarVentana();
            fallos += Caso(sb, "ptt ejecuta sin palabra de activacion y sin preguntar al modelo", "abre word", 0.90, true, false, false, "abre word", false);
            fallos += Caso(sb, "sin ptt y sin escucha no ejecuta", "abre word", 0.90, false, false, false, "", false);
            // La puerta: la palabra de activacion y la ventana que deja abierta.
            fallos += Caso(sb, "sin la palabra se descarta, aunque sea platica", "hoy hace mucho calor", 0.90, false, true, false, "", false);
            fallos += Caso(sb, "con la palabra delante entra y se le quita", "visor abre word", 0.90, false, true, true, "abre word", true);
            fallos += Caso(sb, "oye visor se quita igual", "oye visor abre word", 0.90, false, true, true, "abre word", true);
            // La palabra no siempre cae en el primer lugar, y el motor casi nunca la oye exacta.
            fallos += Caso(sb, "la palabra en medio de las tres primeras entra: 'hola visor abre word'", "hola visor abre word", 0.90, false, true, true, "abre word", true);
            fallos += Caso(sb, "y con la variante que devuelve el motor: 'viso abre excel'", "viso abre excel", 0.90, false, true, true, "abre excel", true);
            fallos += Caso(sb, "y 'vison abre paint'", "vison abre paint", 0.90, false, true, true, "abre paint", true);
            fallos += Caso(sb, "sin la palabra no entra, aunque sea clara", "abre word", 0.90, false, true, true, "", false);
            fallos += Caso(sb, "poca confianza con ptt no ejecuta", "abre word", 0.20, true, false, false, "", false);
            fallos += Caso(sb, "confianza ridicula en escucha no se manda", "abre word", 0.10, false, true, false, "", false);
            fallos += Caso(sb, "puntuacion y mayusculas se limpian", "Visor, abre Word.", 0.90, true, false, false, "abre word", false);
            fallos += Caso(sb, "hora con dos puntos se respeta", "visor programa a las 8:30 abre word", 0.90, false, true, true, "programa a las 8:30 abre word", true);
            // El defecto que se vio con la tele: sin la palabra NO se manda nada al modelo,
            // ni aunque se acabe de decir la palabra en la frase anterior.
            CerrarVentana();
            fallos += Caso(sb, "solo la palabra no manda nada al modelo", "visor", 0.90, false, true, true, "", false);
            // Estas dos son con la ventana CERRADA: asi se comprueba que la puerta sigue siendo
            // la palabra. Con la ventana abierta lo que manda son las guardas, y eso se prueba
            // mas abajo, en su propio bloque.
            CerrarVentana();
            fallos += Caso(sb, "con la ventana cerrada, despues de la palabra, la tele NO entra", "abre excel", 0.90, false, true, false, "", false);
            fallos += Caso(sb, "ni con la tele hablando en voz alta entra sin la palabra", "el partido empieza a las ocho", 0.95, false, true, false, "", false);
            // El atajo de punta a punta: la bandera que pone el gancho del teclado y la misma
            // funcion que atiende lo que oye el motor. Antes se probaba solo la tabla de
            // decision, y el defecto ("cambia el boton pero no lo hace") cabia entre las dos.
            CerrarVentana();
            bool sinEjecutarAntes = SinEjecutar;
            bool pttAntes = pttApretado;
            SinEjecutar = true;
            PttParaPrueba(true);
            string conAtajo = AtenderFrase("abre word", 0.90, 0.50);
            PttParaPrueba(false);
            string sinAtajo = AtenderFrase("abre word", 0.90, 0.50);
            string sinNivelFrase = AtenderFrase("visor abre word", 0.90, 0.00);
            SinEjecutar = sinEjecutarAntes;
            pttApretado = pttAntes;
            // El boton ya soltado: la frase que llega despues (la transcripcion tarda) tiene
            // que seguir contando como del boton. Era el defecto que el vio con el dedo.
            bool pendienteAntes = pttPendiente;
            DateTime soltoAntes = pttSolto, aprietaAntes = pttAprieta;
            SinEjecutar = true;
            pttApretado = false;
            pttAprieta = DateTime.Now.AddSeconds(-2);
            pttSolto = DateTime.Now;
            pttPendiente = true;
            string trasSoltar = AtenderFrase("abre paint", 0.90, 0.50);
            pttPendiente = pendienteAntes; pttSolto = soltoAntes; pttAprieta = aprietaAntes;
            pttApretado = pttAntes;
            SinEjecutar = sinEjecutarAntes;
            bool okSoltar = trasSoltar == "abre paint";
            sb.AppendLine((okSoltar ? "ok   " : "FALLO") + "  la frase que llega despues de soltar el boton sigue siendo del boton: \"" + trasSoltar + "\"");
            if (!okSoltar) fallos++;
            // El boton "Hablar" de la ventana: un clic corto tiene que dejar la ventana de
            // dictado abierta. Antes compartia el camino del atajo, asi que doce clics seguidos
            // solo prendian y apagaban la escucha y no se dictaba nada: parecia que no accionaba.
            bool escuchaAntesBoton = EscuchaSiempre;
            bool pendAntesBoton = pttPendiente;
            DateTime soltoAntesBoton = pttSolto, aprietaAntesBoton = pttAprieta;
            pttPendiente = false; pttSolto = DateTime.MinValue; pttAprieta = DateTime.MinValue;
            ToquePTT(true, true);
            ToquePTT(false, true);
            bool boteVaciado = VaciarBoteDeAudio;
            VaciarBoteDeAudio = false;
            bool abrioVentana = pttPendiente && pttSolto != DateTime.MinValue
                && (pttSolto - pttAprieta).TotalMilliseconds >= 250
                && (DateTime.Now - pttSolto).TotalSeconds < 8;
            // Lo que no puede pasar es que un clic en el boton prenda o apague la escucha. Que
            // ultimoToque se mueva es normal (solo sirve para el doble toque del atajo).
            bool botonNoEsAtajo = EscuchaSiempre == escuchaAntesBoton;
            sb.AppendLine((abrioVentana ? "ok   " : "FALLO") + "  un clic corto en el boton Hablar deja abierta la ventana de dictado (3 s)");
            if (!abrioVentana) fallos++;
            sb.AppendLine((botonNoEsAtajo ? "ok   " : "FALLO") + "  y no prende ni apaga la escucha: el doble toque es del atajo, no del boton");
            if (!botonNoEsAtajo) fallos++;
            // Al apretar se tira el audio viejo: su apretón capturo 1.3 MB de television y eso
            // fue lo que se mando como orden.
            sb.AppendLine((boteVaciado ? "ok   " : "FALLO") + "  al apretar el boton se vacia el bote de audio viejo");
            if (!boteVaciado) fallos++;
            pttPendiente = pendAntesBoton; pttSolto = soltoAntesBoton; pttAprieta = aprietaAntesBoton;
            pttApretado = pttAntes;
            // La marca por captura: whisper tarda de 1 a 13 s en transcribir, asi que la frase
            // capturada con el boton apretado tiene que ejecutarse aunque llegue mucho despues.
            // Con la ventana de 8 s se tiraba justo cuando mas tardaba (cero ptt=si en su equipo).
            DateTime capIniAntes = capturaInicio, capFinAntes = capturaFin;
            bool pendAntesCaptura = pttPendiente;
            bool escuchaAntesCaptura = EscuchaSiempre;
            EscuchaSiempre = false;
            SinEjecutar = true;
            pttApretado = false;
            pttAprieta = DateTime.Now.AddSeconds(-15);
            pttSolto = DateTime.Now.AddSeconds(-12);
            pttPendiente = true;
            capturaInicio = DateTime.Now.AddSeconds(-14);
            capturaFin = DateTime.Now.AddSeconds(-13);
            string tarde = AtenderFrase("abre paint", 0.90, 0.50);
            bool okCaptura = tarde == "abre paint";
            sb.AppendLine((okCaptura ? "ok   " : "FALLO") + "  una frase capturada con el boton se ejecuta aunque la transcripcion llegue 12 s despues (antes se tiraba por la ventana de 8 s): \"" + tarde + "\"");
            if (!okCaptura) fallos++;
            // Y una frase capturada cuando NO estaba apretado no se cuela como del boton.
            pttPendiente = true;
            pttAprieta = DateTime.Now.AddSeconds(-40);
            pttSolto = DateTime.Now.AddSeconds(-30);
            // El audio se capturo diez segundos despues de soltar: ni por captura ni por la
            // ventana de 20 s puede contar como del boton.
            capturaInicio = DateTime.Now.AddSeconds(-20);
            capturaFin = DateTime.Now.AddSeconds(-19);
            string ajeno = AtenderFrase("abre paint", 0.90, 0.50);
            bool okAjeno = ajeno == "";
            sb.AppendLine((okAjeno ? "ok   " : "FALLO") + "  una frase capturada fuera del boton no se marca como del boton: \"" + ajeno + "\"");
            if (!okAjeno) fallos++;
            capturaInicio = capIniAntes; capturaFin = capFinAntes;
            pttPendiente = pendAntesCaptura; EscuchaSiempre = escuchaAntesCaptura;
            SinEjecutar = sinEjecutarAntes;
            pttApretado = pttAntes;
            bool okAtajo = conAtajo == "abre word" && sinAtajo == "" && sinNivelFrase == "";
            sb.AppendLine((okAtajo ? "ok   " : "FALLO") + "  con el atajo apretado la frase se manda sin la palabra (" + conAtajo + "), sin atajo no (" + sinAtajo + "), y sin nivel tampoco (" + sinNivelFrase + ")");
            if (!okAtajo) fallos++;

            // Compuerta de ruido: sin nivel no es una orden.
            bool okNivel = !PasaNivel(0.00) && !PasaNivel(0.02) && PasaNivel(0.30);
            sb.AppendLine((okNivel ? "ok   " : "FALLO") + "  la compuerta de ruido descarta lo que no trae nivel (pico minimo " + NivelMinimoFrase.ToString("0.00") + ")");
            if (!okNivel) fallos++;
            // El aviso tiene que decir sin ambiguedad en cual de los tres estados esta.
            // El aviso solo dice "esperando"/"escuchando" si hay motor; sin motor dice la verdad.
            bool vozAntes = VozActiva;
            VozActiva = true;
            bool e0, e1, e2;
            EscuchaSiempre = false;
            e0 = EstadoDeEscucha() == "en linea";
            EscuchaSiempre = true;
            CerrarVentana();
            e1 = EstadoDeEscucha().StartsWith("esperando");
            // Ya no hay ventana de ambiente: con el modo prendido y sin el boton, el aviso se
            // queda en "esperando visor" y no promete que esta escuchando ordenes.
            e2 = EstadoDeEscucha().StartsWith("esperando");
            EscuchaSiempre = false;
            sb.AppendLine(((e0 && e1 && e2) ? "ok   " : "FALLO") + "  el aviso distingue apagado / esperando la palabra (y no promete escucha sin la palabra)");
            if (!(e0 && e1 && e2)) fallos++;
            VozActiva = false;
            bool e3 = EstadoDeEscucha() == "sin microfono";
            sb.AppendLine((e3 ? "ok   " : "FALLO") + "  sin motor el aviso dice 'sin microfono', no 'esperando': " + EstadoDeEscucha());
            if (!e3) fallos++;
            VozActiva = vozAntes;

            // El cuerpo de /a/orden: la frase ambiente lleva su marca y su confianza; la del
            // push-to-talk no, para que el portal la trate como orden directa.
            string cAmb = CuerpoDeOrden("pc-1", "abre word", true, 0.62);
            bool okAmb = cAmb.Contains("\"modo\":\"ambiente\"") && cAmb.Contains("\"confianza\":0.62") && cAmb.Contains("\"prompt\":\"abre word\"");
            sb.AppendLine((okAmb ? "ok   " : "FALLO") + "  la frase ambiente va al portal marcada y con su confianza: " + cAmb);
            if (!okAmb) fallos++;
            string cDir = CuerpoDeOrden("pc-1", "abre word", false, 0.9);
            bool okDir = !cDir.Contains("ambiente") && !cDir.Contains("confianza") && cDir == "{\"id\":\"pc-1\",\"prompt\":\"abre word\"}";
            sb.AppendLine((okDir ? "ok   " : "FALLO") + "  la orden del push-to-talk va sin marcas: " + cDir);
            if (!okDir) fallos++;

            double n0 = NivelDeAudio(0), n50 = NivelDeAudio(50), n100 = NivelDeAudio(100);
            sb.AppendLine("nivel 0/50/100 -> " + n0.ToString("0.00") + " / " + n50.ToString("0.00") + " / " + n100.ToString("0.00"));
            if (n0 != 0.0 || n50 <= 0.3 || n50 >= 0.75 || n100 != 1.0) { sb.AppendLine("FALLO nivel: la escala no va de 0 a 1 como debe"); fallos++; }

            // El interruptor del modo escucha que va a usar el portal. Con on lo cambia; sin
            // on solo contesta el estado, para que el portal pueda preguntar sin adivinar.
            bool antesEscucha = EscuchaSiempre;
            Dictionary<string, object> oOn = new Dictionary<string, object>();
            oOn["on"] = true;
            Escucha(oOn);
            bool okOn = EscuchaSiempre;
            sb.AppendLine((okOn ? "ok   " : "FALLO") + "  la orden del portal con on=true prende el modo escucha");
            if (!okOn) fallos++;
            Dictionary<string, object> oPreg = new Dictionary<string, object>();
            Escucha(oPreg);
            bool okPreg = EscuchaSiempre;
            sb.AppendLine((okPreg ? "ok   " : "FALLO") + "  sin on no lo cambia, solo contesta el estado (sigue prendido)");
            if (!okPreg) fallos++;
            Dictionary<string, object> oOff = new Dictionary<string, object>();
            oOff["on"] = false;
            Escucha(oOff);
            bool okOff = !EscuchaSiempre;
            sb.AppendLine((okOff ? "ok   " : "FALLO") + "  la orden del portal con on=false lo apaga");
            if (!okOff) fallos++;
            EscuchaSiempre = antesEscucha;

            // La palabra configurable: lo que se acepta y lo que se rechaza, con su motivo.
            string m1, m2, m3, m4, m5;
            bool v1 = PalabraValida("computadora", out m1);
            bool v2 = PalabraValida("te", out m2);
            bool v3 = PalabraValida("dos palabras", out m3);
            bool v4 = PalabraValida("visór", out m4);
            bool v5 = PalabraValida("", out m5);
            sb.AppendLine(((v1 && !v2 && !v3 && !v4 && !v5) ? "ok   " : "FALLO") + "  la palabra nueva se valida: larga bien (" + m1 + "), corta " + m2 + ", con espacios " + m3 + ", con signos " + m4 + ", vacia " + m5);
            if (!(v1 && !v2 && !v3 && !v4 && !v5)) fallos++;
            // Y que la puerta use la palabra nueva: cambiandola, "computadora abre word" entra y
            // "visor abre word" deja de entrar.
            // El motor que se declara es el que se usa, y el atajo vale por bandera o por tecla.
            // Lo que se declara tiene que ser lo que corre: si hay modelo, whisper; si no, sapi.
            bool okMotor = MotorEnUso() == (WhisperListo() ? "whisper" : "sapi");
            bool okVad = EsVoz(0.10) && !EsVoz(0.01) && CortarPorNivel(500, 800) && !CortarPorNivel(100, 800) && !CortarPorNivel(500, 100);
            bool okEmpujando = Empujando(true, false) && Empujando(false, true) && !Empujando(false, false);
            bool okMarca = MarcaDeAhora().Length == 12;
            sb.AppendLine((okMotor ? "ok   " : "FALLO") + "  el motor que se declara es el que reconoce: " + MotorEnUso() + (WhisperListo() ? " (con modelo)" : " (sin modelo)"));
            if (!okMotor) fallos++;
            sb.AppendLine((okVad ? "ok   " : "FALLO") + "  el detector de voz corta por nivel y por silencio, no por tiempo fijo");
            if (!okVad) fallos++;
            // Tope duro: un micro que no calla nunca (pico 1.00) junto 265 s de audio en un solo
            // pedazo y whisper tardaba 30 s. A partir del tope se corta aunque no haya silencio.
            // Escucha libre: cualquier frase clara vale como orden, con sus tres guardas.
            bool libreAntes = EscuchaLibre;
            bool escuchaAntesLibre = EscuchaSiempre;
            bool vozAntesLibre = VozActiva;
            CerrarVentana();
            PonerEscuchaLibre(true, "prueba");
            EscuchaSiempre = true;
            VozActiva = true;
            string motivoLibre = "";
            bool ambLibre = false;
            string libreOk = DecidirVoz("abre word", 0.90, false, true, false, out motivoLibre, out ambLibre);
            bool libreOkAmbiente = ambLibre;   // las llamadas siguientes lo pisan
            string libreUna = DecidirVoz("word", 0.90, false, true, false, out motivoLibre, out ambLibre);
            string libreBaja = DecidirVoz("abre paint", 0.20, false, true, false, out motivoLibre, out ambLibre);
            string libreOtra = DecidirVoz("abre excel", 0.90, false, true, false, out motivoLibre, out ambLibre);
            string libreRepite = DecidirVoz("abre excel", 0.90, false, true, false, out motivoLibre, out ambLibre);
            string avisoLibre = EstadoDeEscucha();
            PonerEscuchaLibre(false, "prueba");
            string avisoCerrado = EstadoDeEscucha();
            bool okLibre = libreOk == "abre word" && libreOkAmbiente
                && libreUna == "" && libreBaja == "" && libreOtra == "abre excel" && libreRepite == ""
                && avisoLibre == "escuchando" && avisoCerrado.StartsWith("esperando");
            sb.AppendLine((okLibre ? "ok   " : "FALLO") + "  escucha libre: entra la frase clara sin palabra ni boton (" + libreOk + "), no entra la de una palabra (" + libreUna
                + "), ni la de poca confianza (" + libreBaja + "), ni la repetida (" + libreRepite + "), y el aviso dice " + avisoLibre + " / " + avisoCerrado);
            if (!okLibre) fallos++;
            EscuchaLibre = libreAntes; EscuchaSiempre = escuchaAntesLibre; VozActiva = vozAntesLibre;

            // La vista previa del portal: el cuerpo que se manda al confirmar, y el estado que
            // no es error aunque el portal lo marque asi.
            string cuerpoVa = CuerpoDeConfirmacion("omxwxjk4m2cx");
            bool okVista = cuerpoVa == "{\"id\":\"omxwxjk4m2cx\"}"
                && EstadoParaLaPersona("error", "no comprobé que la orden completa quedara hecha") == "hecho, sin comprobar"
                && EstadoParaLaPersona("error", "no pude abrir el programa") == "error"
                && EstadoParaLaPersona("ok", "abrí Notepad") == "ok";
            sb.AppendLine((okVista ? "ok   " : "FALLO") + "  la confirmacion lleva el id de la orden y 'no comprobe' se cuenta como hecho, sin comprobar: " + cuerpoVa);
            if (!okVista) fallos++;

            // El aviso no se puede quedar en "va por el portal" para siempre: si la orden no
            // vuelve en 20 s se dice, y se dice una sola vez.
            DateTime baseEspera = DateTime.Now;
            MarcarOrdenEnElPortal("abre word");
            int segEspera;
            bool esperaCorta = !VencioLaEsperaDelPortal(baseEspera.AddSeconds(5), out segEspera);
            bool esperaVencida = VencioLaEsperaDelPortal(baseEspera.AddSeconds(25), out segEspera) && segEspera >= 20;
            bool esperaUnaVez = !VencioLaEsperaDelPortal(baseEspera.AddSeconds(60), out segEspera);
            bool esperaSeLimpia = TextoEsperandoDelPortal() == "abre word";
            LlegoLaOrdenDelPortal();
            bool esperaLlego = !VencioLaEsperaDelPortal(baseEspera.AddSeconds(90), out segEspera);
            sb.AppendLine(((esperaCorta && esperaVencida && esperaUnaVez && esperaSeLimpia && esperaLlego) ? "ok   " : "FALLO")
                + "  si el portal acepta la orden y no la devuelve en 20 s se avisa una sola vez, y al llegar se deja de esperar");
            if (!(esperaCorta && esperaVencida && esperaUnaVez && esperaSeLimpia && esperaLlego)) fallos++;
            bool okTope = CortarPorNivel(MsMaximoDeFrase + 1000, 0) && !CortarPorNivel(MsMaximoDeFrase - 1000, 0);
            sb.AppendLine((okTope ? "ok   " : "FALLO") + "  una frase que no se calla se corta al tope de " + (MsMaximoDeFrase / 1000) + " s, no al minuto y medio");
            if (!okTope) fallos++;
            sb.AppendLine((okEmpujando ? "ok   " : "FALLO") + "  el atajo vale por la bandera del gancho o por la tecla apretada");
            if (!okEmpujando) fallos++;
            sb.AppendLine((okMarca ? "ok   " : "FALLO") + "  las lineas de voz llevan hora con milisegundos: " + MarcaDeAhora());
            if (!okMarca) fallos++;

            // La descarga del modelo de voz: se intenta y se dice por que fallo, sin red.
            string destinoPrueba = Path.Combine(Carpeta, "no-se-baja.bin");
            UltimoMotivoDescarga = "";
            bool bajaMal = BajarParaPrueba("http://127.0.0.1:1/nada.bin", destinoPrueba, "prueba");
            bool okMotivo = !bajaMal && UltimoMotivoDescarga.Length > 0;
            sb.AppendLine((okMotivo ? "ok   " : "FALLO") + "  una descarga que falla deja el motivo: " + UltimoMotivoDescarga);
            if (!okMotivo) fallos++;

            // La version en la ventana: siempre igual, y con aviso cuando hay una mas nueva.
            bool okVersion = Ventana.TextoDeVersion("2.3.71", "") == "v2.3.71"
                && Ventana.TextoDeVersion("2.3.71", "2.3.72") == "v2.3.71 · hay 2.3.72";
            sb.AppendLine((okVersion ? "ok   " : "FALLO") + "  la etiqueta de version dice cual corre y si hay una mas nueva");
            if (!okVersion) fallos++;

            // La orden del portal y su resumen, sin microfono ni red.
            bool okAccion = AccionDeVoz("prueba_voz") && AccionDeVoz("prueba_whisper") && !AccionDeVoz("palabra");
            string resumenPrueba = ResumenDePruebaVoz("WHISPER prueba\ntranscripcion: 1234 ms para 5 s de audio\ntexto: \"abre word\"");
            bool okResumen = resumenPrueba.Contains("1234 ms") && resumenPrueba.Contains("abre word")
                && ResumenDePruebaVoz("nada").Contains("no se pudo transcribir");
            sb.AppendLine((okAccion ? "ok   " : "FALLO") + "  la orden del portal prueba_voz se reconoce (y prueba_whisper tambien)");
            if (!okAccion) fallos++;
            sb.AppendLine((okResumen ? "ok   " : "FALLO") + "  el resumen de la prueba de voz lleva el tiempo y el texto: " + resumenPrueba);
            if (!okResumen) fallos++;

            // El motor local (whisper): aqui no hay modelo ni microfono, y lo que se prueba es
            // que lo diga con motivo y que no intente bajar nada sin que se lo pidan.
            bool okWhisperVacio = ExeWhisper() == "" && ModeloWhisper() == "" && !WhisperListo();
            int msW; string errW;
            string txtW = Transcribir(Path.Combine(Carpeta, "no-existe.wav"), out msW, out errW);
            bool okWhisperError = txtW == "" && errW.Length > 0;
            string wavPrueba = Path.Combine(Carpeta, "prueba-wav.wav");
            try { EscribirWav(wavPrueba, new byte[] { 1, 2, 3, 4 }, 16000, 1, 16); } catch { }
            bool okWav = false;
            try
            {
                if (File.Exists(wavPrueba))
                {
                    byte[] cab = File.ReadAllBytes(wavPrueba);
                    okWav = cab.Length == 48 && cab[0] == (byte)'R' && cab[1] == (byte)'I' && cab[8] == (byte)'W';
                }
            }
            catch { }
            sb.AppendLine((okWhisperVacio ? "ok   " : "FALLO") + "  sin modelo local, whisper no se da por listo");
            if (!okWhisperVacio) fallos++;
            sb.AppendLine((okWhisperError ? "ok   " : "FALLO") + "  transcribir sin binario ni modelo devuelve el motivo: " + errW);
            if (!okWhisperError) fallos++;
            sb.AppendLine((okWav ? "ok   " : "FALLO") + "  el wav que se le pasa a whisper lleva su cabecera");
            if (!okWav) fallos++;

            // La palabra tambien entra si el motor oye algo a una letra ("vison", "bisor").
            // La palabra ya se acepta en cualquiera de las tres primeras (el la dice donde cae).
            // Si cae al final no queda orden: solo abre la ventana, y eso se comprueba aqui.
            bool okParecida = Parecida("visor", "vison") && Parecida("visor", "bisor")
                && !Parecida("visor", "gato") && !Parecida("uno", "dos")
                && EmpiezaConPalabra("vison abre word") && EmpiezaConPalabra("visor abre word")
                && EmpiezaConPalabra("abre word visor") && SinPalabra("abre word visor") == ""
                && !EmpiezaConPalabra("abre word excel");
            sb.AppendLine((okParecida ? "ok   " : "FALLO") + "  la palabra cuenta aunque el motor oiga una letra distinta");
            if (!okParecida) fallos++;

            // Los dispositivos de entrada: en el runner puede no haber ninguno, y eso tiene
            // que decirlo con motivo, no reventar.
            string errorDisp;
            List<string> disp = DispositivosDeEntrada(out errorDisp);
            bool okDisp = disp != null && (disp.Count > 0 || errorDisp.Length > 0);
            string retrato = RetratoDeMicrofonos(100);
            bool okRetrato = retrato.Contains("MICROFONOS") && retrato.Contains("dispositivo");
            sb.AppendLine((okDisp ? "ok   " : "FALLO") + "  los dispositivos de entrada se pueden listar: " + (disp == null ? 0 : disp.Count) + " (" + (errorDisp.Length > 0 ? errorDisp : "sin error") + ")");
            if (!okDisp) fallos++;
            sb.AppendLine((okRetrato ? "ok   " : "FALLO") + "  el retrato de microfonos dice cuantos hay y como estan");
            if (!okRetrato) fallos++;

            string antesPalabra = PalabraClave;
            PalabraClave = "computadora";
            CerrarVentana();
            fallos += Caso(sb, "con la palabra nueva, la frase con ella entra", "computadora abre word", 0.90, false, true, true, "abre word", true);
            CerrarVentana();
            // "visor" sigue valiendo aunque la palabra configurada sea otra: es la que el usa y
            // no puede quedarse sin trigger porque el portal cambie la palabra.
            fallos += Caso(sb, "y 'visor' sigue disparando aunque la palabra configurada sea otra", "visor abre word", 0.90, false, true, true, "abre word", true);
            PalabraClave = antesPalabra;
            // El modo escucha arranca prendido: el aviso tiene que decir "esperando", no "en linea".
            CerrarVentana();
            EscuchaSiempre = true;
            // El runner no tiene microfono, y ahora el aviso dice la verdad cuando no hay motor:
            // para probar el arranque del modo escucha se hace de cuenta que el motor si abrio.
            bool vozAntesArranque = VozActiva;
            VozActiva = true;
            bool arrancaEscuchando = escuchaDeFabrica && EstadoDeEscucha().StartsWith("esperando");
            sb.AppendLine((arrancaEscuchando ? "ok   " : "FALLO") + "  el modo escucha arranca prendido y el aviso dice " + EstadoDeEscucha());
            if (!arrancaEscuchando) fallos++;
            VozActiva = vozAntesArranque;

            // La ventana de 45 s ya no manda nada al portal: en su equipo ocho de nueve ordenes
            // eran la television. Con la ventana abierta, nada entra sin la palabra.
            CerrarVentana();
            AbrirVentana();
            fallos += Caso(sb, "en la ventana, una frase de dos palabras ya NO entra sin la palabra", "abre word", 0.60, false, true, false, "", false);
            fallos += Caso(sb, "en la ventana, una sola palabra tampoco", "word", 0.60, false, true, false, "", false);
            fallos += Caso(sb, "en la ventana, la poca confianza tampoco", "abre paint", 0.30, false, true, false, "", false);
            fallos += Caso(sb, "en la ventana, la segunda frase tampoco", "abre paint", 0.60, false, true, false, "", false);
            fallos += Caso(sb, "en la ventana, la tercera tampoco", "abre excel", 0.60, false, true, false, "", false);
            fallos += Caso(sb, "en la ventana, la cuarta tampoco", "abre notepad", 0.60, false, true, false, "", false);
            CerrarVentana();
            fallos += Caso(sb, "con la ventana cerrada, sin la palabra no entra", "abre word", 0.60, false, true, false, "", false);
            fallos += Caso(sb, "la palabra sola abre la ventana y no ejecuta nada", "visor", 0.90, false, true, false, "", false);
            CerrarVentana();

            // La orden del portal deja la palabra vigente y la cambia, y en los dos casos la
            // ultima linea del paso dice "palabra: <la que quedo>".
            string antesOrden = PalabraClave;
            Dictionary<string, object> oPedir = new Dictionary<string, object>();
            oPedir["id"] = "pc-1";
            Palabra(oPedir);
            bool pidio = (PalabraClave == antesOrden);
            sb.AppendLine((pidio ? "ok   " : "FALLO") + "  sin palabra en la orden solo contesta la vigente: " + PalabraClave);
            if (!pidio) fallos++;
            Dictionary<string, object> oPoner = new Dictionary<string, object>();
            oPoner["id"] = "pc-1";
            oPoner["palabra"] = "Computadora";
            Palabra(oPoner);
            bool puso = (PalabraClave == "computadora");
            sb.AppendLine((puso ? "ok   " : "FALLO") + "  la orden con palabra la cambia (y se limpia): " + PalabraClave);
            if (!puso) fallos++;
            Dictionary<string, object> oMala = new Dictionary<string, object>();
            oMala["id"] = "pc-1";
            oMala["palabra"] = "dos palabras";
            Palabra(oMala);
            bool rechazo = (PalabraClave == "computadora");
            sb.AppendLine((rechazo ? "ok   " : "FALLO") + "  una palabra con espacios se rechaza y no cambia nada: " + PalabraClave);
            if (!rechazo) fallos++;
            PalabraClave = antesOrden;
            try { File.WriteAllText(Path.Combine(Carpeta, "palabra.txt"), antesOrden); } catch { }

            sb.AppendLine(fallos == 0 ? "PRUEBA VOZ OK" : ("PRUEBA VOZ FALLOS " + fallos));
            try { File.WriteAllText(Path.Combine(Carpeta, "prueba-voz.txt"), sb.ToString()); } catch { }
            Console.Write(sb.ToString());
            return fallos == 0 ? 0 : 1;
        }

        static int Caso(StringBuilder sb, string nombre, string texto, double conf, bool ptt, bool permanente, bool gramatica, string esperado)
        {
            return Caso(sb, nombre, texto, conf, ptt, permanente, gramatica, esperado, false);
        }

        static int Caso(StringBuilder sb, string nombre, string texto, double conf, bool ptt, bool permanente, bool gramatica, string esperado, bool esperaAmbiente)
        {
            string motivo = "";
            bool ambiente = false;
            string r = DecidirVoz(texto, conf, ptt, permanente, gramatica, out motivo, out ambiente);
            bool ok = (r == esperado) && (ambiente == esperaAmbiente);
            sb.AppendLine((ok ? "ok   " : "FALLO") + "  " + nombre + ": \"" + texto + "\" -> \"" + r + "\" ambiente=" + (ambiente ? "si" : "no")
                + (ok ? "" : (" (esperaba \"" + esperado + "\" ambiente=" + (esperaAmbiente ? "si" : "no") + ")")) + (motivo.Length > 0 ? (" [" + motivo + "]") : ""));
            return ok ? 0 : 1;
        }

        internal static double NivelDeAudio(int nivel)
        {
            if (nivel <= 0) return 0.0;
            if (nivel >= 100) return 1.0;
            double x = nivel / 100.0;
            return Math.Pow(x, 0.6);
        }

        // ---------- gancho de teclado (push-to-talk) ----------

        class GanchoTeclado
        {
            const int WH_KEYBOARD_LL = 13;
            const int WM_KEYDOWN = 0x0100;
            const int WM_SYSKEYDOWN = 0x0104;
            const int WM_KEYUP = 0x0101;
            const int WM_SYSKEYUP = 0x0105;
            const int VK_V = 0x56;

            delegate IntPtr ProcTeclado(int nCode, IntPtr wParam, IntPtr lParam);

            [StructLayout(LayoutKind.Sequential)]
            struct KBDLLHOOKSTRUCT { public int vkCode; public int scanCode; public int flags; public int time; public IntPtr dwExtraInfo; }

            [DllImport("user32.dll", SetLastError = true)]
            static extern IntPtr SetWindowsHookEx(int idHook, ProcTeclado lpfn, IntPtr hMod, uint dwThreadId);
            [DllImport("user32.dll")]
            static extern bool UnhookWindowsHookEx(IntPtr hhk);
            [DllImport("user32.dll")]
            static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
            [DllImport("user32.dll")]
            static extern short GetAsyncKeyState(int vKey);
            [DllImport("kernel32.dll")]
            static extern IntPtr GetModuleHandle(string nombre);

            ProcTeclado proc = null;
            IntPtr gancho = IntPtr.Zero;

            public void Instalar()
            {
                if (gancho != IntPtr.Zero) return;
                proc = new ProcTeclado(Atender);
                gancho = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
                if (gancho == IntPtr.Zero) throw new Exception("SetWindowsHookEx devolvio 0");
            }

            public void Quitar()
            {
                try { if (gancho != IntPtr.Zero) UnhookWindowsHookEx(gancho); } catch { }
                gancho = IntPtr.Zero;
            }

            bool CtrlAlt()
            {
                bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
                return ctrl && alt;
            }

            IntPtr Atender(int nCode, IntPtr wParam, IntPtr lParam)
            {
                try
                {
                    if (nCode >= 0)
                    {
                        KBDLLHOOKSTRUCT k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                        int w = wParam.ToInt32();
                        if (k.vkCode == VK_V)
                        {
                            if ((w == WM_KEYDOWN || w == WM_SYSKEYDOWN) && CtrlAlt()) ToquePTT(true);
                            else if (w == WM_KEYUP || w == WM_SYSKEYUP) ToquePTT(false);
                        }
                    }
                }
                catch { }
                return CallNextHookEx(gancho, nCode, wParam, lParam);
            }
        }
    }
}
