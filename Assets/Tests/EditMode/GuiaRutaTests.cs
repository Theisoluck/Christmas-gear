using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    /// Avance de Dorian sobre la ruta sugerida, medido en metros desde el inicio.
    public class GuiaRutaTests
    {
        static readonly Vector2[] Ruta = { new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(10f, 10f) };

        [Test]
        public void Longitud_SumaLosTramos() => Assert.AreEqual(20f, GuiaRuta.Longitud(Ruta), 0.001f);

        [Test]
        public void AlInicio_ElAvanceEsCero() => Assert.AreEqual(0f, GuiaRuta.Avance(Ruta, new Vector2(0f, -2f)), 0.001f);

        [Test]
        public void ProyectaSobreElTramoMasCercano()
        {
            Assert.AreEqual(5f, GuiaRuta.Avance(Ruta, new Vector2(1f, 5f)), 0.001f);
            Assert.AreEqual(15f, GuiaRuta.Avance(Ruta, new Vector2(5f, 11f)), 0.001f);
        }

        [Test]
        public void MasAllaDelFinal_ElAvanceEsLaLongitudTotal() => Assert.AreEqual(20f, GuiaRuta.Avance(Ruta, new Vector2(20f, 10f)), 0.001f);

        [Test]
        public void RutaVacia_NoFalla() => Assert.AreEqual(0f, GuiaRuta.Avance(new Vector2[0], Vector2.one), 0.001f);
    }
}
