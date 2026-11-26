using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Salida de la fábrica. Solo termina la partida si la misión ya fue completada.
    public class MetaFabrica : MonoBehaviour
    {
        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() == null) return;
            var control = ControlMisionFabrica.Instancia;
            if (control == null || !control.Completar()) return;
            if (GestorJuego.Instancia != null) GestorJuego.Instancia.Terminar();
        }
    }
}
