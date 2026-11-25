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
            var px = t.GetPixels();
            float min = 1f, max = 0f;
            foreach (var c in px) { min = Mathf.Min(min, c.r); max = Mathf.Max(max, c.r); }
            Assert.Greater(max - min, 0.1f, "La textura tiene variación");
        }

        [Test]
        public void TodosLosPatrones_Miden128YSinSuavizado()
        {
            Assert.AreEqual(128, Texturas.Tam);
            foreach (Patron p in System.Enum.GetValues(typeof(Patron)))
            {
                if (p == Patron.Liso) continue;
                var t = Texturas.Generar(p);
                Assert.AreEqual(128, t.width, p.ToString());
                Assert.AreEqual(128, t.height, p.ToString());
                Assert.AreEqual(FilterMode.Point, t.filterMode, p.ToString());
            }
        }

        [TestCase(Patron.Chaleco)]
        [TestCase(Patron.Cuero)]
        [TestCase(Patron.Tela)]
        public void PatronesDeEquipo_NoSonUniformes(Patron p)
        {
            var px = Texturas.Generar(p).GetPixels();
            float media = 0f;
            foreach (var c in px) media += c.r;
            media /= px.Length;
            float var = 0f;
            foreach (var c in px) var += (c.r - media) * (c.r - media);
            Assert.Greater(Mathf.Sqrt(var / px.Length), 0.02f);
        }

        [Test]
        public void Chaleco_EsDeterminista()
        {
            Assert.AreEqual(Texturas.Generar(Patron.Chaleco).GetPixels(), Texturas.Generar(Patron.Chaleco).GetPixels());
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
