// La orden "voz" del telefono: baja el WAV, lo transcribe con el whisper de la maquina y
// devuelve el texto al portal. No pasa por el planificador: es solo transcribir.
//
// Contrato cerrado con el portal:
//   orden: { "id": "<orden>", "action": "voz", "audio": "<id del audio>" }
//   bajada: GET /api/voz/audio?id=<id>            (WAV RIFF, PCM 16 bits, mono, 16 kHz)
//   subida: POST /a/voztexto  { "id", "texto", "error" }
// El temporal se borra siempre, salga bien o mal.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

namespace Visor
{
    static partial class Programa
    {
        // Cuerpo del POST. Aparte para poder probarlo sin red.
        internal static string CuerpoDeVozTexto(string id, string texto, string error)
        {
            return "{\"id\":" + JsonTexto(id == null ? "" : id)
                + ",\"texto\":" + JsonTexto(texto == null ? "" : texto)
                + ",\"error\":" + JsonTexto(error == null ? "" : error) + "}";
        }

        // Que decir cuando no se puede transcribir. Se separa para poder probarlo.
        internal static string MotivoDeVozSinAudio(string id, bool pausado)
        {
            if (pausado) return "el Visor esta en pausa";
            if (id == null || id.Trim().Length == 0) return "la orden de voz llego sin identificador de audio";
            return "";
        }

        static void VozContestar(string id, string texto, string error)
        {
            string cuerpo = CuerpoDeVozTexto(id, texto, error);
            try
            {
                Post(Servidor + "/a/voztexto", cuerpo, 8000);
                AnotarConsola("voz: contestado id=" + (id == null ? "" : id)
                    + " texto=" + (texto != null && texto.Length > 0 ? texto : "(vacio)")
                    + (error != null && error.Length > 0 ? " error=" + error : ""));
            }
            catch (Exception e) { Anotar("voz: no pude contestar al portal: " + Corto(e.Message)); }
        }

        // Baja el audio a un archivo temporal. Devuelve false y el motivo si no se pudo.
        internal static bool BajarAudioDeVoz(string id, string destino, out string error)
        {
            error = "";
            try
            {
                string url = Servidor + "/api/voz/audio?id=" + Uri.EscapeDataString(id == null ? "" : id);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                PonerToken(req);
                req.Method = "GET";
                req.Timeout = 30000;
                req.ReadWriteTimeout = 30000;
                using (HttpWebResponse r = (HttpWebResponse)req.GetResponse())
                using (Stream s = r.GetResponseStream())
                using (FileStream f = File.Create(destino))
                    s.CopyTo(f);
                return true;
            }
            catch (Exception e)
            {
                error = "no pude bajar el audio del portal: " + Corto(e.Message);
                return false;
            }
        }

        internal static void VozDelTelefono(Dictionary<string, object> orden)
        {
            string idAudio = Str(orden, "audio");
            string temporal = "";
            try
            {
                string motivo = MotivoDeVozSinAudio(idAudio, Pausado);
                if (motivo.Length > 0)
                {
                    AnotarConsola("voz: no la atiendo: " + motivo);
                    VozContestar(idAudio, "", motivo);
                    return;
                }
                try { Directory.CreateDirectory(Carpeta); } catch { }
                temporal = Path.Combine(Carpeta, "voz-" + Guid.NewGuid().ToString("n") + ".wav");
                string errorBajada;
                if (!BajarAudioDeVoz(idAudio, temporal, out errorBajada))
                {
                    VozContestar(idAudio, "", errorBajada);
                    return;
                }
                long tam = 0;
                try { tam = new FileInfo(temporal).Length; } catch { }
                if (tam < 1024)
                {
                    VozContestar(idAudio, "", "el audio llego vacio o casi (" + tam + " bytes)");
                    return;
                }
                int ms = 0;
                string errorTrans;
                string texto = VisorWhisper.Transcribir(temporal, out ms, out errorTrans);
                texto = texto == null ? "" : texto.Trim();
                if (texto.Length == 0)
                {
                    string motivo2 = (errorTrans != null && errorTrans.Length > 0) ? errorTrans : "no se entendio nada en el audio";
                    AnotarConsola("voz: no transcribi el audio " + idAudio + ": " + motivo2);
                    VozContestar(idAudio, "", motivo2);
                    return;
                }
                AnotarConsola("voz: audio " + idAudio + " transcrito en " + ms + " ms (" + tam + " bytes): " + texto);
                VozContestar(idAudio, texto, "");
            }
            catch (Exception e)
            {
                Anotar("voz: fallo la orden de voz: " + Corto(e.Message));
                VozContestar(idAudio, "", "el Visor fallo al transcribir: " + Corto(e.Message));
            }
            finally
            {
                // El temporal no se queda tirado, ni cuando falla.
                try { if (temporal.Length > 0 && File.Exists(temporal)) File.Delete(temporal); } catch { }
            }
        }
    }
}
