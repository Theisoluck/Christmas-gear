using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Estantería del almacén: al pulsar E entrega un arma de juguete y algo de munición.
    [RequireComponent(typeof(Collider))]
    public class RecolectableArma : MonoBehaviour
    {
        public TipoArma Arma;
        public int Cantidad = 4;
        public string Mensaje = "Pulsa E: recoger arma de juguete";

        bool recogido;

        void OnTriggerStay(Collider otro)
        {
            if (recogido) return;
            var j = otro.GetComponent<Jugador>();
            if (j == null || !Controles.Presionado(Controles.Accion)) return;
            int antes = j.Armas == null ? 0 : j.Armas.Municiones[(int)Arma].Actual;
            j.RecogerArma(Arma, Cantidad);
            if (j.Armas != null && j.Armas.Municiones[(int)Arma].Actual > antes)
            {
                recogido = true;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
                GetComponent<Collider>().enabled = false;
            }
        }
    }
}
