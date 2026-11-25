using System.Collections.Generic;
using UnityEngine;

namespace ChristmasGear.Juego
{
    public enum PersonajeRadio { Dorian, Sebastian }

    /// Retratos de 32x32 para la pantalla de radio, dibujados por código y siempre iguales.
    /// boca: 0 cerrada, 1 entreabierta, 2 abierta. Se amplían sin suavizado.
    public static class Retratos
    {
        public const int Tam = 32;
        static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => cache.Clear();

        static readonly Color32 Fondo = new Color32(20, 26, 34, 255);
        static readonly Color32 Oscuro = new Color32(30, 22, 26, 255);
        static readonly Color32 Lengua = new Color32(190, 60, 60, 255);
        static readonly Color32 BlancoOjo = new Color32(235, 235, 240, 255);

        public static Texture2D Obtener(PersonajeRadio p, int boca, bool ojosCerrados)
        {
            int clave = ((int)p * 3 + Mathf.Clamp(boca, 0, 2)) * 2 + (ojosCerrados ? 1 : 0);
            if (cache.TryGetValue(clave, out var t) && t != null) return t;
            t = new Texture2D(Tam, Tam, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = $"Retrato_{p}_{boca}_{(ojosCerrados ? 1 : 0)}"
            };
            t.SetPixels32(Pixeles(p, boca, ojosCerrados));
            t.Apply(false, false);
            cache[clave] = t;
            return t;
        }

        public static Color32[] Pixeles(PersonajeRadio p, int boca, bool ojosCerrados)
        {
            var px = new Color32[Tam * Tam];
            for (int i = 0; i < px.Length; i++) px[i] = Fondo;
            boca = Mathf.Clamp(boca, 0, 2);
            if (p == PersonajeRadio.Dorian) Dorian(px, boca, ojosCerrados);
            else Sebastian(px, boca, ojosCerrados);
            return px;
        }

        // Coordenadas desde arriba (y = 0 es la fila superior). La textura guarda la fila 0 abajo.
        static void Pon(Color32[] px, int x, int y, Color32 c)
        {
            if (x < 0 || x >= Tam || y < 0 || y >= Tam) return;
            px[(Tam - 1 - y) * Tam + x] = c;
        }

        static void Rect(Color32[] px, int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Pon(px, x, y, c);
        }

        static void Cara(Color32[] px, Color32 piel, int arriba, int abajo)
        {
            Rect(px, 11, arriba, 20, arriba, piel);
            Rect(px, 10, arriba + 1, 21, abajo - 1, piel);
            Rect(px, 11, abajo, 20, abajo, piel);
        }

        static void Ojos(Color32[] px, bool cerrados, Color32 piel, bool conBlanco)
        {
            foreach (int x in new[] { 13, 17 })
            {
                if (cerrados)
                {
                    Rect(px, x, 17, x + 1, 17, piel);
                    Rect(px, x, 18, x + 1, 18, Oscuro);
                }
                else
                {
                    Pon(px, x, 17, conBlanco ? BlancoOjo : Oscuro);
                    Pon(px, x + 1, 17, Oscuro);
                    Rect(px, x, 18, x + 1, 18, Oscuro);
                }
            }
        }

        static void Boca(Color32[] px, int boca, int fila)
        {
            switch (boca)
            {
                case 0:
                    Rect(px, 14, fila, 17, fila, Oscuro);
                    break;
                case 1:
                    Rect(px, 14, fila, 17, fila, Oscuro);
                    Rect(px, 15, fila + 1, 16, fila + 1, Oscuro);
                    break;
                default:
                    Rect(px, 14, fila - 1, 17, fila + 1, Oscuro);
                    Rect(px, 15, fila + 1, 16, fila + 1, Lengua);
                    break;
            }
        }

        /// Duende joven: gorro verde con punta, orejas puntiagudas, sin barba, cejas de preocupación.
        static void Dorian(Color32[] px, int boca, bool ojosCerrados)
        {
            var piel = new Color32(240, 200, 165, 255);
            var sombra = new Color32(215, 165, 135, 255);
            var gorro = new Color32(45, 115, 60, 255);
            var gorroOscuro = new Color32(30, 80, 42, 255);
            var borde = new Color32(225, 225, 215, 255);
            var ceja = new Color32(95, 62, 38, 255);

            // Ropa y cuello.
            Rect(px, 6, 28, 25, 31, gorro);
            Rect(px, 9, 27, 22, 27, gorroOscuro);
            Rect(px, 13, 26, 18, 27, piel);

            // Orejas puntiagudas.
            int[,] oreja = { { 6, 14 }, { 7, 14 }, { 7, 15 }, { 8, 15 }, { 9, 15 }, { 8, 16 }, { 9, 16 }, { 9, 17 }, { 9, 18 } };
            for (int i = 0; i < oreja.GetLength(0); i++)
            {
                Pon(px, oreja[i, 0], oreja[i, 1], piel);
                Pon(px, Tam - 1 - oreja[i, 0], oreja[i, 1], piel);
            }

            Cara(px, piel, 11, 25);
            Rect(px, 15, 20, 16, 21, sombra);
            Ojos(px, ojosCerrados, piel, true);
            // Cejas de preocupación: más altas hacia el centro.
            Pon(px, 12, 16, ceja); Pon(px, 13, 15, ceja); Pon(px, 14, 15, ceja);
            Pon(px, 17, 15, ceja); Pon(px, 18, 15, ceja); Pon(px, 19, 16, ceja);
            Boca(px, boca, 23);

            // Gorro con la punta inclinada a la derecha y pompón.
            Rect(px, 21, 1, 22, 1, gorro);
            Rect(px, 19, 2, 23, 2, gorro);
            Rect(px, 17, 3, 23, 3, gorro);
            Rect(px, 14, 4, 22, 4, gorro);
            Rect(px, 12, 5, 21, 5, gorro);
            Rect(px, 10, 6, 21, 6, gorro);
            Rect(px, 9, 7, 22, 8, gorro);
            Rect(px, 10, 7, 12, 8, gorroOscuro);
            Rect(px, 8, 9, 23, 10, borde);
            Rect(px, 23, 0, 25, 1, borde);
        }

        /// Duende mayor: gorro rojo gastado con parche, audífonos, cejas pobladas y barba blanca corta.
        static void Sebastian(Color32[] px, int boca, bool ojosCerrados)
        {
            var piel = new Color32(228, 186, 155, 255);
            var sombra = new Color32(205, 150, 122, 255);
            var gorro = new Color32(150, 32, 32, 255);
            var gorroOscuro = new Color32(105, 22, 24, 255);
            var parche = new Color32(125, 92, 52, 255);
            var borde = new Color32(210, 208, 200, 255);
            var barba = new Color32(242, 242, 236, 255);
            var cana = new Color32(205, 205, 205, 255);
            var abrigo = new Color32(110, 40, 35, 255);
            var audifono = new Color32(58, 60, 70, 255);

            // Abrigo.
            Rect(px, 5, 28, 26, 31, abrigo);

            Cara(px, piel, 11, 24);
            Rect(px, 15, 19, 16, 20, sombra);
            Rect(px, 14, 21, 17, 21, sombra);
            Ojos(px, ojosCerrados, piel, false);
            // Cejas pobladas.
            Rect(px, 12, 15, 14, 16, cana);
            Rect(px, 17, 15, 19, 16, cana);

            // Barba corta y bigote, con la boca encima.
            Rect(px, 10, 22, 21, 27, barba);
            Rect(px, 9, 23, 22, 26, barba);
            Rect(px, 11, 28, 20, 29, barba);
            Rect(px, 12, 21, 19, 21, barba);
            Boca(px, boca, 23);

            // Audífonos: copas a los lados y arco sobre el gorro.
            Rect(px, 7, 14, 9, 19, audifono);
            Rect(px, 22, 14, 24, 19, audifono);
            Rect(px, 8, 4, 8, 13, audifono);
            Rect(px, 23, 4, 23, 13, audifono);

            // Gorro gastado con la punta caída a la izquierda.
            Rect(px, 8, 2, 10, 2, gorro);
            Rect(px, 9, 3, 15, 3, gorro);
            Rect(px, 10, 4, 21, 4, gorro);
            Rect(px, 9, 5, 22, 8, gorro);
            Rect(px, 18, 5, 21, 6, gorroOscuro);
            Rect(px, 12, 4, 14, 6, parche);
            Rect(px, 8, 9, 23, 10, borde);
            Rect(px, 6, 3, 7, 4, borde);
            Rect(px, 9, 1, 22, 1, audifono);
            Rect(px, 8, 2, 8, 3, audifono);
            Rect(px, 23, 2, 23, 3, audifono);
        }
    }
}
