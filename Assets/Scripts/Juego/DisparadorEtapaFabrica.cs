using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Volumen que avanza la misión cuando Dorian entra. Solo actúa desde la etapa declarada.
    [RequireComponent(typeof(BoxCollider))]
    public class DisparadorEtapaFabrica : MonoBehaviour
    {
        public EtapaFabrica Desde;
        public string Mensaje;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() == null) return;
            var control = ControlMisionFabrica.Instancia;
            if (control == null) return;
            if (Desde == EtapaFabrica.Acceso && !control.Mision.AccesoAbierto)
            {
                control.Avisar("El lector del muelle sigue cerrado: lanza una bola de nieve con F");
                return;
            }
            if (!control.Avanzar(Desde)) return;
            if (!string.IsNullOrEmpty(Mensaje)) control.Avisar(Mensaje);
        }
    }
}
