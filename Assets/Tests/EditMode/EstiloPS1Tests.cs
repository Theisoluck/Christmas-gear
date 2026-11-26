using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class EstiloPS1Tests
    {
        [Test]
        public void PaletaPS1_UsaColoresYMaterialSinPBR()
        {
            Assert.AreEqual("111111", ColorUtility.ToHtmlStringRGB(EstiloPS1.Negro));
            Assert.AreEqual("292929", ColorUtility.ToHtmlStringRGB(EstiloPS1.GrisOscuro));
            Assert.AreEqual("17243D", ColorUtility.ToHtmlStringRGB(EstiloPS1.AzulMarino));

            var m = EstiloPS1.Mat(EstiloPS1.GrisOscuro, Patron.UniformePS1);
            Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
            Assert.AreEqual(0f, m.GetFloat("_Smoothness"), 0.0001f);
            Assert.AreEqual(0f, m.GetFloat("_Metallic"), 0.0001f);
            Assert.IsNull(m.GetTexture("_BumpMap"));
            Assert.IsTrue(EstiloPS1.EsValido(m), "El material cumple el perfil PS1");
        }

        [Test]
        public void PatronesPS1_SonPixeladosDeterministasConSombrasPintadas()
        {
            foreach (var p in new[] { Patron.RostroPS1, Patron.UniformePS1 })
            {
                var t = Texturas.Generar(p);
                Assert.AreEqual(FilterMode.Point, t.filterMode, p.ToString());
                Assert.AreEqual(128, t.width, p.ToString());

                var px = t.GetPixels();
                float min = 1f, max = 0f;
                foreach (var c in px) { min = Mathf.Min(min, c.r); max = Mathf.Max(max, c.r); }
                Assert.Greater(max - min, 0.12f, p + " tiene sombras pintadas");
                CollectionAssert.AreEqual(px, Texturas.Generar(p).GetPixels(), p + " es determinista");
            }
        }

        [Test]
        public void MallaCabeza_EsLowPolyConNormalesPlanas()
        {
            foreach (TipoCabeza tipo in System.Enum.GetValues(typeof(TipoCabeza)))
            {
                var mesh = MallaCabeza.Obtener(tipo);
                Assert.Less(mesh.triangles.Length / 3, 200, tipo.ToString());
                Assert.GreaterOrEqual(mesh.subMeshCount, 3, tipo.ToString());
                foreach (var n in mesh.normals)
                {
                    int dominantes = 0;
                    if (Mathf.Abs(n.x) > 0.99f) dominantes++;
                    if (Mathf.Abs(n.y) > 0.99f) dominantes++;
                    if (Mathf.Abs(n.z) > 0.99f) dominantes++;
                    Assert.AreEqual(1, dominantes, "Normal plana por cara");
                }
            }
        }

        [Test]
        public void Cuantizacion_RedondeaARotacionesDeCincoGrados()
        {
            Assert.That(Quaternion.Angle(EstiloPS1.Cuantizar(Quaternion.Euler(7f, 0f, 0f)), Quaternion.Euler(5f, 0f, 0f)), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(EstiloPS1.Cuantizar(Quaternion.Euler(8f, 0f, 0f)), Quaternion.Euler(10f, 0f, 0f)), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(EstiloPS1.Cuantizar(Quaternion.Euler(91f, -42f, 13f)), Quaternion.Euler(90f, -40f, 15f)), Is.LessThan(0.01f));
        }
    }
}
