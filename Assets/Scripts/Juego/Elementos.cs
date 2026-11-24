using System;
using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Canal de ruido: el jugador y los objetos emiten, los guardias escuchan.
    public static class BusRuido
    {
        public static event Action<Vector3, float> AlEmitir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => AlEmitir = null;

        public static void Emitir(Vector3 posicion, float radio)
        {
            if (radio > 0f) AlEmitir?.Invoke(posicion, radio);
        }
    }

    /// Arbusto denso: dentro, Dorian es invisible si nadie lo vio entrar. Un cuerpo dentro tampoco se ve.
    [RequireComponent(typeof(BoxCollider))]
    public class Escondite : MonoBehaviour
    {
        static readonly List<Escondite> todos = new List<Escondite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => todos.Clear();

        void OnEnable() => todos.Add(this);
        void OnDisable() => todos.Remove(this);

        public Bounds Limites => GetComponent<BoxCollider>().bounds;

        /// Un arbusto tapa la vista de lo que está detrás. Si el objetivo está dentro del arbusto,
        /// esa regla la decide Jugador.EscondidoEfectivo, así que aquí no bloquea.
        public static bool BloqueaLinea(Vector3 desde, Vector3 hasta)
        {
            Vector3 d = hasta - desde;
            float largo = d.magnitude;
            if (largo < 0.001f) return false;
            var rayo = new Ray(desde, d / largo);
            foreach (var e in todos)
            {
                var b = e.Limites;
                if (b.Contains(hasta) || b.Contains(desde)) continue;
                if (b.IntersectRay(rayo, out float dist) && dist <= largo) return true;
            }
            return false;
        }

        public static bool Contiene(Vector3 p)
        {
            foreach (var e in todos)
            {
                var b = e.Limites;
                b.Expand(new Vector3(0f, 1f, 0f));
                if (b.Contains(p)) return true;
            }
            return false;
        }
    }

    /// Superficie a la que Dorian se puede pegar con Q.
    public class Cobertura : MonoBehaviour { }

    /// Montón de nieve donde Dorian recarga bolas de nieve con E.
    public class MonticuloNieve : MonoBehaviour { }

    public class BolaNieve : MonoBehaviour
    {
        public Vector3 Origen;
        bool impacto;

        void Start() => Destroy(gameObject, 6f);

        void OnCollisionEnter(Collision c)
        {
            if (impacto) return;
            if (c.collider.GetComponentInParent<Jugador>() != null) return;
            impacto = true;
            var g = c.collider.GetComponentInParent<Guardia>();
            if (g != null) g.Golpeado(Origen);
            else BusRuido.Emitir(transform.position, Ruido.RadioBolaNieve);
            Destroy(gameObject);
        }
    }

    public class PuntoControl : MonoBehaviour
    {
        public int Indice;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() != null && GestorJuego.Instancia != null)
                GestorJuego.Instancia.RegistrarPunto(Indice);
        }
    }

    public class Meta : MonoBehaviour
    {
        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() != null && GestorJuego.Instancia != null)
                GestorJuego.Instancia.Terminar();
        }
    }

    /// Conversación por radio. Cada línea es "Hablante|Texto". Texto en borrador, pendiente de aprobación.
    public class DisparadorRadio : MonoBehaviour
    {
        [TextArea] public string[] Lineas;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() != null && GestorJuego.Instancia != null)
                GestorJuego.Instancia.MostrarRadio(this);
        }
    }
}
