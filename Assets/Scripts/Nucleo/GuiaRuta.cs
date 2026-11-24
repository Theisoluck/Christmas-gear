using System.Collections.Generic;
using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Ruta sugerida como una línea quebrada en el plano (x, z del mundo).
    /// El avance es la distancia sobre la ruta hasta el punto más cercano a Dorian.
    public static class GuiaRuta
    {
        public static float Longitud(IList<Vector2> puntos)
        {
            float total = 0f;
            for (int i = 1; i < puntos.Count; i++) total += Vector2.Distance(puntos[i - 1], puntos[i]);
            return total;
        }

        public static float Avance(IList<Vector2> puntos, Vector2 pos)
        {
            if (puntos.Count == 0) return 0f;
            float mejorDist = (pos - puntos[0]).sqrMagnitude, mejorAvance = 0f, recorrido = 0f;
            for (int i = 1; i < puntos.Count; i++)
            {
                Vector2 a = puntos[i - 1], b = puntos[i];
                Vector2 ab = b - a;
                float largo = ab.magnitude;
                if (largo < 0.0001f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(pos - a, ab) / (largo * largo));
                float d = (pos - (a + ab * t)).sqrMagnitude;
                if (d < mejorDist) { mejorDist = d; mejorAvance = recorrido + t * largo; }
                recorrido += largo;
            }
            return mejorAvance;
        }
    }
}
