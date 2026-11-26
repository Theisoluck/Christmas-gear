using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Documento ambiental: al leerlo con E muestra un texto breve en el HUD y suena un pitido.
    public class DocumentoFabrica : MonoBehaviour
    {
        [TextArea(2, 5)] public string Texto = "Informe de la corporación.";
        public string Titulo = "DOCUMENTO";

        void OnTriggerStay(Collider otro)
        {
            if (otro.GetComponent<Jugador>() == null) return;
            if (!Controles.Presionado(Controles.Accion)) return;
            ControlMisionFabrica.Instancia?.Avisar(Titulo + ": " + Texto);
            if (DirectorAudio.Existe) DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipPitido, 0.5f);
        }
    }
}
