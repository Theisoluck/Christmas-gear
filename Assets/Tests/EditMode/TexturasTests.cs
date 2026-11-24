using ChristmasGear.Juego;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class TexturasTests
    {
        [Test]
        public void TexturaGenerada_EsPixeladaYConDetalle()
        {
            var t = Texturas.Generar(Patron.Roca);
            Assert.AreEqual(FilterMode.Point, t.filterMode);
            Assert.LessOrEqual(t.width, 64, "Baja resolución, como en PS1");
            var px = t.GetPixels();
            float min = 1f, max = 0f;
            foreach (var c in px) { min = Mathf.Min(min, c.r); max = Mathf.Max(max, c.r); }
            Assert.Greater(max - min, 0.1f, "La textura tiene variación");
        }

        [Test]
        public void MismoPatron_GeneraLaMismaTextura()
        {
            var a = Texturas.Generar(Patron.Madera).GetPixels();
            var b = Texturas.Generar(Patron.Madera).GetPixels();
            Assert.AreEqual(a, b);
        }

        [Test]
        public void MaterialConPatron_LlevaTexturaYRepeticion()
        {
            var m = Paleta.Crear(Color.red, Patron.Tela, 3f);
            Assert.IsNotNull(m.GetTexture("_BaseMap"));
            Assert.AreEqual(new Vector2(3f, 3f), m.GetTextureScale("_BaseMap"));
        }

        [Test]
        public void MaterialLiso_NoLlevaTextura()
        {
            var m = Paleta.Crear(Color.red, Patron.Liso, 1f);
            Assert.IsNull(m.GetTexture("_BaseMap"));
        }
    }
}
