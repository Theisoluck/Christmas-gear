using System;
using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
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
}
