using System.Collections;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Cierre corto: al cruzar la salida Dorian pierde el control, se oye el pitido final
    /// y se entrega la pantalla de fin. El control se recupera al terminar la cinemática.
    public class CinematicaFinal : MonoBehaviour
    {
        static CinematicaFinal instancia;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => instancia = null;

        public static bool EnCurso => instancia != null && instancia.ejecutando;

        bool ejecutando;

        public static void Iniciar()
        {
            if (instancia != null && instancia.ejecutando) return;
            if (instancia == null) instancia = new GameObject("CinematicaFinal").AddComponent<CinematicaFinal>();
            instancia.StartCoroutine(instancia.Reproducir());
        }

        IEnumerator Reproducir()
        {
            ejecutando = true;
            var j = Jugador.Actual;
            if (j != null) j.LeerTeclado = false;
            ControlMisionFabrica.Instancia?.Avisar("Santa está a salvo. Misión completada");
            if (DirectorAudio.Existe)
            {
                DirectorAudio.Instancia.ModoCombate = false;
                DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipPitido, 0.8f);
            }
            yield return new WaitForSecondsRealtime(2.5f);
            if (j != null) j.LeerTeclado = true;
            ejecutando = false;
            if (GestorJuego.Instancia != null) GestorJuego.Instancia.Terminar();
        }

        void OnDestroy() { if (instancia == this) instancia = null; }
    }
}
