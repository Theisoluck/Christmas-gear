using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Primer puzle de la fábrica: un lector que se abre al recibir una bola de nieve.
    /// El ruido del impacto lo emite BolaNieve, así que fallar también puede atraer al guardia.
    [RequireComponent(typeof(Collider))]
    public class SensorNieveAcceso : MonoBehaviour
    {
        public PuertaAcceso Puerta;
        public Renderer Luz;
        public Material MaterialCerrado;
        public Material MaterialAbierto;

        public bool Activado { get; private set; }

        void Start()
        {
            if (Luz != null && MaterialCerrado != null) Luz.sharedMaterial = MaterialCerrado;
            if (Puerta == null) Puerta = FindFirstObjectByType<PuertaAcceso>();
        }

        public void AlImpactar(Vector3 origen)
        {
            if (Activado) return;
            var control = ControlMisionFabrica.Instancia;
            if (control == null || !control.AbrirAcceso()) return;

            Activado = true;
            if (Luz != null && MaterialAbierto != null) Luz.sharedMaterial = MaterialAbierto;
            if (Puerta != null) Puerta.Abrir();
            if (DirectorAudio.Existe)
                DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipChasquido);
        }
    }
}
