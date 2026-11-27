using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Reja de la ruta alternativa. Se cierra con la alarma general y se levanta al abrir el panel.
    [RequireComponent(typeof(Collider))]
    public class CompuertaEmergencia : MonoBehaviour
    {
        Collider bloqueo;
        Renderer visual;
        Vector3 posicionCerrada;
        bool abierta;

        void Awake()
        {
            bloqueo = GetComponent<Collider>();
            visual = GetComponent<Renderer>();
            posicionCerrada = transform.position;
        }

        void Start()
        {
            var control = ControlMisionFabrica.Instancia;
            if (control != null) control.Cambio += AlCambiar;
            AlCambiar();
        }

        void OnDestroy()
        {
            var control = ControlMisionFabrica.Instancia;
            if (control != null) control.Cambio -= AlCambiar;
        }

        public void Abrir() => AlCambiar();

        void AlCambiar()
        {
            var control = ControlMisionFabrica.Instancia;
            bool nueva = control != null && control.Mision.Etapa >= EtapaFabrica.Escape && !control.Mision.SalidaBloqueada;
            if (abierta == nueva) return;
            abierta = nueva;
            if (bloqueo != null) bloqueo.enabled = !abierta;
            if (visual != null) visual.enabled = !abierta;
            transform.position = posicionCerrada + Vector3.up * (abierta ? 4f : 0f);
        }
    }
}
