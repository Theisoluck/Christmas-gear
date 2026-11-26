using System.Collections.Generic;
using UnityEngine;

namespace ChristmasGear.Juego
{
    public enum Patron { Liso, Nieve, Tela, Corteza, Madera, Roca, Metal, Hielo, Follaje, Chaleco, Cuero, RostroPS1, UniformePS1 }

    /// Texturas de 128x128 en escala de grises, sin suavizado. El color lo pone el material.
    /// Los patrones del nivel conservan su dibujo de 32 px (cada punto ocupa 4x4) y los del equipo de los personajes
    /// (tela, chaleco y cuero) usan los 128 px para costuras, tejido y desgaste.
    /// Se generan por código y siempre salen iguales. En el editor se guardan como PNG en Assets/Art/Texturas.
    public static class Texturas
    {
        public const int Tam = 128;
        /// Resolución del dibujo original de los patrones del nivel.
        const int Base = 32;
        const int Escala = Tam / Base;
        static readonly Dictionary<Patron, Texture2D> cache = new Dictionary<Patron, Texture2D>();

        public static Texture2D Obtener(Patron p)
        {
            if (p == Patron.Liso) return null;
#if UNITY_EDITOR
            if (!Application.isPlaying) return ComoAsset(p);
#endif
            if (cache.TryGetValue(p, out var t) && t != null) return t;
            t = Generar(p);
            cache[p] = t;
            return t;
        }

        public static Texture2D Generar(Patron p)
        {
            var t = new Texture2D(Tam, Tam, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                name = "T_" + p
            };
            var px = new Color[Tam * Tam];
            for (int y = 0; y < Tam; y++)
                for (int x = 0; x < Tam; x++)
                {
                    float v = Mathf.Clamp01(Valor(p, x, y));
                    px[y * Tam + x] = new Color(v, v, v, 1f);
                }
            t.SetPixels(px);
            t.Apply(false);
            return t;
        }

        static float Valor(Patron p, int x, int y)
        {
            int s = (int)p * 7919;
            switch (p)
            {
                case Patron.Tela: return Tela(x, y, s);
                case Patron.Chaleco: return Chaleco(x, y, s);
                case Patron.Cuero: return Cuero(x, y, s);
                case Patron.RostroPS1: return Rostro(x / Escala, y / Escala, s, Tam / Escala);
                case Patron.UniformePS1: return Uniforme(x, y, s);
                default: return ValorBase(p, x / Escala, y / Escala, s);
            }
        }

        /// Tejido diagonal fino, costura cada 64 px, motas de desgaste y oclusión suave hacia los bordes.
        static float Tela(int x, int y, int s)
        {
            float v = 0.8f + (((x + y) / 2) % 2) * 0.05f + Azar(x, y, s, Tam) * 0.05f;
            v += (Ruido(x, y, 16, s + 3, Tam) - 0.5f) * 0.1f;
            int cx = x % 64, cy = y % 64;
            if (cx == 0 || cy == 0) v -= 0.16f;
            else if ((cx == 2 || cy == 2) && (x + y) % 4 < 2) v -= 0.1f;
            if (Ruido(x, y, 8, s + 7, Tam) > 0.78f) v += 0.08f;
            return v * Oclusion(x, y);
        }

        /// Placas del chaleco: costura perimetral, cintas horizontales con puntadas y tela gruesa.
        static float Chaleco(int x, int y, int s)
        {
            float v = 0.74f + (((x / 2) + (y / 2)) % 2) * 0.04f + Azar(x, y, s, Tam) * 0.05f;
            int px = x % 64, py = y % 64;
            if (px < 2 || py < 2) return 0.42f;
            if (px == 4 || py == 4 || px == 61 || py == 61) v -= (x + y) % 3 == 0 ? 0.22f : 0.08f;
            int banda = y % 32;
            if (banda >= 20 && banda < 26)
            {
                v = 0.6f + Azar(x / 2, y, s + 1, Tam) * 0.05f;
                if (banda == 20 || banda == 25) v -= 0.12f;
            }
            v += (Ruido(x, y, 32, s + 5, Tam) - 0.5f) * 0.12f;
            return v * Oclusion(px * 2, py * 2);
        }

        /// Cuero: grano fino irregular y pliegues suaves que cruzan la pieza.
        static float Cuero(int x, int y, int s)
        {
            float v = 0.7f + Azar(x, y, s, Tam) * 0.1f + (Ruido(x, y, 4, s + 2, Tam) - 0.5f) * 0.16f;
            float pliegue = Mathf.Sin((x * 0.8f + y * 0.35f + Ruido(x, y, 32, s + 9, Tam) * 40f) * 0.25f);
            v += pliegue > 0.92f ? -0.12f : pliegue < -0.97f ? 0.08f : 0f;
            return v * Oclusion(x, y);
        }

        /// Rostro de 32 px ampliado: sombras pintadas en mandíbola, sienes y ojeras.
        static float Rostro(int x, int y, int s, int periodo)
        {
            float v = 0.88f;
            if (y < 7) v -= 0.14f;
            if (x < 4 || x >= periodo - 4) v -= 0.08f;
            if (y > 24 && y < 30) v += 0.06f;
            if ((x > 8 && x < 13) || (x > 18 && x < 23))
                if (y > 18 && y < 22) v -= 0.1f;
            v += (Azar(x, y, s, periodo) - 0.5f) * 0.06f;
            return v;
        }

        /// Uniforme de 128 px con bloques de 16 px, costuras gruesas y desgaste pintado.
        static float Uniforme(int x, int y, int s)
        {
            int bx = x / 16, by = y / 16;
            float v = 0.76f + ((bx + by) % 2) * 0.05f + (Azar(bx, by, s, 8) - 0.5f) * 0.08f;
            if (x % 64 < 2 || y % 64 < 2) v -= 0.16f;
            if ((x % 32 >= 14 && x % 32 < 16) || (y % 32 >= 14 && y % 32 < 16)) v -= 0.1f;
            if (y < 16) v -= 0.08f;
            return v * Oclusion(x, y);
        }

        /// Oscurece un poco hacia los bordes de la pieza para dar volumen.
        static float Oclusion(int x, int y)
        {
            float u = (x % Tam) / (float)(Tam - 1), w = (y % Tam) / (float)(Tam - 1);
            float borde = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(w, 1f - w));
            return Mathf.Lerp(0.88f, 1f, Mathf.Clamp01(borde * 6f));
        }

        static float ValorBase(Patron p, int x, int y, int s)
        {
            switch (p)
            {
                case Patron.Nieve:
                    float h = Azar(x, y, s);
                    return h > 0.94f ? 1f : h < 0.06f ? 0.86f : 0.94f + Ruido(x, y, 8, s) * 0.06f;
                case Patron.Corteza:
                    return 0.62f + Ruido(x * 4, y / 2, 8, s) * 0.3f + Azar(x, y, s) * 0.08f;
                case Patron.Madera:
                    if (y % 8 == 0) return 0.55f;
                    return 0.78f + Ruido(x / 2, y * 3, 8, s + y / 8) * 0.18f + Azar(x, y, s) * 0.05f;
                case Patron.Roca:
                    return 0.6f + Ruido(x, y, 8, s) * 0.28f + Ruido(x, y, 4, s + 1) * 0.1f + Azar(x, y, s) * 0.06f;
                case Patron.Metal:
                    if (y % 16 == 0) return 0.62f;
                    if ((x % 16 == 3 || x % 16 == 12) && y % 16 == 3) return 1f;
                    return 0.82f + Azar(x / 2, y, s) * 0.06f;
                case Patron.Hielo:
                    bool grieta = (x + y * 2) % 23 == 0 || (x * 3 - y + 64) % 29 == 0;
                    return grieta ? 1f : 0.82f + Ruido(x, y, 8, s) * 0.12f;
                case Patron.Follaje:
                    return 0.6f + Azar(x, y, s) * 0.3f + Ruido(x, y, 8, s) * 0.12f;
                default:
                    return 1f;
            }
        }

        static float Azar(int x, int y, int s) => Azar(x, y, s, Base);

        static float Azar(int x, int y, int s, int periodo)
        {
            unchecked
            {
                int h = (x & (periodo - 1)) * 374761393 + (y & (periodo - 1)) * 668265263 + s * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        static float Ruido(int x, int y, int celda, int s) => Ruido(x, y, celda, s, Base);

        /// Ruido suave que se repite cada `periodo` píxeles para que la textura empate en los bordes.
        static float Ruido(int x, int y, int celda, int s, int periodo)
        {
            int n = periodo / celda;
            int cx = ((x % periodo) + periodo) % periodo, cy = ((y % periodo) + periodo) % periodo;
            int x0 = cx / celda, y0 = cy / celda;
            float fx = (cx % celda) / (float)celda, fy = (cy % celda) / (float)celda;
            float a = Azar((x0 % n) * 97, (y0 % n) * 31, s, periodo), b = Azar(((x0 + 1) % n) * 97, (y0 % n) * 31, s, periodo);
            float c = Azar((x0 % n) * 97, ((y0 + 1) % n) * 31, s, periodo), d = Azar(((x0 + 1) % n) * 97, ((y0 + 1) % n) * 31, s, periodo);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

#if UNITY_EDITOR
        static Texture2D ComoAsset(Patron p)
        {
            const string carpeta = "Assets/Art/Texturas";
            if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Art")) UnityEditor.AssetDatabase.CreateFolder("Assets", "Art");
            if (!UnityEditor.AssetDatabase.IsValidFolder(carpeta)) UnityEditor.AssetDatabase.CreateFolder("Assets/Art", "Texturas");
            string ruta = $"{carpeta}/T_{p}.png";
            var existente = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            // Un PNG de otra resolución (de antes del cambio a 128 px) se vuelve a generar.
            if (existente != null && existente.width == Tam) return existente;

            System.IO.File.WriteAllBytes(ruta, Generar(p).EncodeToPNG());
            UnityEditor.AssetDatabase.ImportAsset(ruta);
            var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(ruta);
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }
#endif
    }
}
