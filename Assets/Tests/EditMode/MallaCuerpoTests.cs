using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class MallaCuerpoTests
    {
        static SegmentoCuerpo[] UnSegmento(float mezcla = 0.35f)
        {
            return new[]
            {
                new SegmentoCuerpo
                {
                    Hueso = 1, Padre = 0,
                    Inicio = Vector3.zero, Fin = Vector3.up,
                    RadioInicio = new Vector2(0.2f, 0.18f), RadioFin = new Vector2(0.15f, 0.14f),
                    Mezcla = mezcla
                }
            };
        }

        [Test]
        public void Pesos_SumanUno()
        {
            var datos = MallaCuerpo.Construir(UnSegmento(), 8, 5);
            for (int i = 0; i < datos.Pesos.Length; i++)
            {
                var p = datos.Pesos[i];
                float suma = p.weight0 + p.weight1 + p.weight2 + p.weight3;
                Assert.AreEqual(1f, suma, 0.001f, $"vertice {i}");
            }
        }

        [Test]
        public void CentroDelSegmento_PesoTotalASuHueso()
        {
            var datos = MallaCuerpo.Construir(UnSegmento(), 8, 5);
            int lados = 8;
            int anilloMedio = 2; // t = 0.5
            int baseMedio = anilloMedio * lados;
            for (int l = 0; l < lados; l++)
            {
                var p = datos.Pesos[baseMedio + l];
                Assert.AreEqual(1, p.boneIndex0);
                Assert.AreEqual(1f, p.weight0, 0.001f);
            }
        }

        [Test]
        public void InicioDelSegmento_RepartePesoConElPadre()
        {
            var datos = MallaCuerpo.Construir(UnSegmento(0.35f), 8, 5);
            var p = datos.Pesos[0]; // primer vértice, t=0
            Assert.AreEqual(0, p.boneIndex0); // padre
            Assert.GreaterOrEqual(p.weight0, 0.45f);
            Assert.LessOrEqual(p.weight0, 0.5f);
            Assert.AreEqual(1, p.boneIndex1);
        }

        [Test]
        public void Triangulos_IndicesValidos_YMultiploDe3()
        {
            var datos = MallaCuerpo.Construir(UnSegmento(), 8, 5);
            Assert.AreEqual(0, datos.Triangulos.Length % 3);
            for (int i = 0; i < datos.Triangulos.Length; i++)
                Assert.That(datos.Triangulos[i], Is.InRange(0, datos.Vertices.Length - 1));
        }

        [Test]
        public void CantidadDeVertices()
        {
            int lados = 8, anillos = 5, segmentos = 1;
            var datos = MallaCuerpo.Construir(UnSegmento(), lados, anillos);
            int esperado = segmentos * (anillos * lados + 2);
            Assert.AreEqual(esperado, datos.Vertices.Length);
        }

        [Test]
        public void RadioSigueElPerfil()
        {
            var seg = UnSegmento()[0];
            var datos = MallaCuerpo.Construir(new[] { seg }, 8, 5);
            // primer anillo, vértice en la dirección u (ángulo 0)
            Vector3 v0 = datos.Vertices[0];
            // la distancia al eje Y en ese punto debe ser ~RadioInicio.x
            float dist = new Vector2(v0.x, v0.z).magnitude;
            Assert.AreEqual(seg.RadioInicio.x, dist, 0.01f);
        }
    }
}
