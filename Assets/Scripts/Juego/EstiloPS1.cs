using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Perfil visual compartido: paleta, materiales sin PBR y rigidez de animación de quinta generación.
    public static class EstiloPS1
    {
        public const float Paso = 5f;

        public static readonly Color Negro = Hex("111111");
        public static readonly Color GrisOscuro = Hex("292929");
        public static readonly Color AzulMarino = Hex("17243D");
        public static readonly Color Piel = Hex("C79A76");
        public static readonly Color Cabello = Hex("15120F");
        public static readonly Color Rojo = Hex("8C211F");
        public static readonly Color Amarillo = Hex("F2CC33");

        static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString("#" + html, out var c);
            return c;
        }

        public static Material Mat(Color c, Patron patron = Patron.UniformePS1, float repeticion = 1f)
        {
            return Paleta.Mat(c, patron, repeticion);
        }

        public static bool EsValido(Material m)
        {
            if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/Lit")) return false;
            if (m.GetFloat("_Smoothness") > 0.001f || m.GetFloat("_Metallic") > 0.001f) return false;
            if (m.GetTexture("_BumpMap") != null) return false;
            var tex = m.GetTexture("_BaseMap");
            return tex == null || tex.filterMode == FilterMode.Point;
        }

        public static Quaternion Cuantizar(Quaternion q)
        {
            var e = q.eulerAngles;
            return Quaternion.Euler(
                Mathf.Round(e.x / Paso) * Paso,
                Mathf.Round(e.y / Paso) * Paso,
                Mathf.Round(e.z / Paso) * Paso);
        }

        /// Cabeza común bajo el pivote Cabeza. El cuarto material conserva el acento de cada personaje.
        public static GameObject AgregarCabeza(Transform padre, TipoCabeza tipo, Material acento)
        {
            var go = new GameObject("RostroPS1");
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = MallaCabeza.Obtener(tipo);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[]
            {
                Mat(Piel, Patron.RostroPS1),
                Mat(Negro, Patron.Liso),
                Mat(tipo == TipoCabeza.Guardia ? AzulMarino : Cabello, Patron.UniformePS1),
                acento != null ? acento : Mat(GrisOscuro, Patron.UniformePS1)
            };
            return go;
        }
    }
}
