using System.Collections.Generic;
using UnityEngine;

namespace ChristmasGear.Juego
{
    public enum Patron { Liso, Nieve, Tela, Corteza, Madera, Roca, Metal, Hielo, Follaje }

    /// Texturas de 32x32 en escala de grises, sin suavizado, como en PS1. El color lo pone el material.
    /// Se generan por código y siempre salen iguales. En el editor se guardan como PNG en Assets/Art/Texturas.
    public static class Texturas
    {
        public const int Tam = 32;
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
                case Patron.Nieve:
                    float h = Azar(x, y, s);
                    return h > 0.94f ? 1f : h < 0.06f ? 0.86f : 0.94f + Ruido(x, y, 8, s) * 0.06f;
                case Patron.Tela:
                    return 0.84f + ((x + y) % 2) * 0.06f + Azar(x, y, s) * 0.08f;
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

        static float Azar(int x, int y, int s)
        {
            unchecked
            {
                int h = (x & (Tam - 1)) * 374761393 + (y & (Tam - 1)) * 668265263 + s * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        /// Ruido suave que se repite cada Tam píxeles para que la textura empate en los bordes.
        static float Ruido(int x, int y, int celda, int s)
        {
            int n = Tam / celda;
            int cx = ((x % Tam) + Tam) % Tam, cy = ((y % Tam) + Tam) % Tam;
            int x0 = cx / celda, y0 = cy / celda;
            float fx = (cx % celda) / (float)celda, fy = (cy % celda) / (float)celda;
            float a = Azar((x0 % n) * 97, (y0 % n) * 31, s), b = Azar(((x0 + 1) % n) * 97, (y0 % n) * 31, s);
            float c = Azar((x0 % n) * 97, ((y0 + 1) % n) * 31, s), d = Azar(((x0 + 1) % n) * 97, ((y0 + 1) % n) * 31, s);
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
            if (existente != null) return existente;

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
