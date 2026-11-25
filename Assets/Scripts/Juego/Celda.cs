using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Celda donde terminan los duendes atrapados. GestorJuego la anima mientras dura el estado Celda.
    public class Celda : MonoBehaviour
    {
        public static Celda Instancia { get; private set; }

        void Awake() => Instancia = this;
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        /// Lleva a Dorian dentro de la celda y cambia a su cámara.
        public void Iniciar(Jugador j)
        {
        }

        /// Avanza la secuencia: t son los segundos reales desde que empezó.
        public void Animar(float t)
        {
        }
    }
}
