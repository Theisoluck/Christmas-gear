using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Panel de la ruta alternativa. Solo responde después de derrotar al gigante, cuando la
    /// salida principal queda bloqueada por la alarma general.
    [RequireComponent(typeof(Collider))]
    public class SalidaEmergencia : MonoBehaviour
    {
        public CompuertaEmergencia Compuerta;
        public string Mensaje = "Pulsa E: abrir salida de emergencia";

        void Start()
        {
            if (Compuerta == null) Compuerta = FindFirstObjectByType<CompuertaEmergencia>();
        }

        void OnTriggerStay(Collider otro)
        {
            if (otro.GetComponent<Jugador>() == null) return;
            if (!Controles.Presionado(Controles.Accion)) return;
            var control = ControlMisionFabrica.Instancia;
            if (control == null || !control.Mision.SalidaBloqueada) return;
            if (!control.AbrirSalida()) return;
            Compuerta?.Abrir();
            if (DirectorAudio.Existe) DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipReja, 0.9f);
        }
    }
}
