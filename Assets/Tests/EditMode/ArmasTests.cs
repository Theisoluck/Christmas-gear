using System.Linq;
using ChristmasGear.Nucleo;
using NUnit.Framework;

namespace ChristmasGear.Tests
{
    public class ArmasTests
    {
        [Test]
        public void Catalogo_TieneCincoArmasDeJuguete()
        {
            Assert.AreEqual(5, ArmaDatos.Catalogo.Length);
            CollectionAssert.AreEquivalent(
                new[] { TipoArma.Espuma, TipoArma.Nieve, TipoArma.Rifle, TipoArma.Humo, TipoArma.Senuelo },
                ArmaDatos.Catalogo.Select(a => a.Id));
            foreach (var arma in ArmaDatos.Catalogo)
            {
                Assert.IsTrue(arma.NoLetal, arma.Nombre);
                Assert.Greater(arma.MunicionInicial, 0, arma.Nombre);
                Assert.GreaterOrEqual(arma.MunicionMaxima, arma.MunicionInicial, arma.Nombre);
                Assert.Greater(arma.Alcanza, 0f, arma.Nombre);
                Assert.Greater(arma.Radio, 0f, arma.Nombre);
                Assert.Greater(arma.Cadencia, 0f, arma.Nombre);
            }
        }

        [Test]
        public void CadaArma_TieneDatosPropios()
        {
            Assert.Greater(ArmaDatos.De(TipoArma.Rifle).Alcanza, ArmaDatos.De(TipoArma.Espuma).Alcanza);
            Assert.Greater(ArmaDatos.De(TipoArma.Senuelo).Radio, ArmaDatos.De(TipoArma.Nieve).Radio);
            Assert.Greater(ArmaDatos.De(TipoArma.Humo).Radio, 0f);
        }

        [Test]
        public void Municion_RespetaCadenciaYSeAgota()
        {
            var arma = ArmaDatos.De(TipoArma.Espuma);
            var m = new Municion(arma);
            Assert.AreEqual(arma.MunicionInicial, m.Actual);
            Assert.IsTrue(m.Disparar(0f));
            Assert.IsFalse(m.Disparar(0.05f));
            Assert.IsTrue(m.Disparar(arma.Cadencia));
            for (int i = 0; i < arma.MunicionInicial; i++) m.Disparar(10f + i);
            Assert.AreEqual(0, m.Actual);
            Assert.IsFalse(m.Disparar(50f));
        }

        [Test]
        public void RecogerMunicion_NuncaSuperaElMaximo()
        {
            var arma = ArmaDatos.De(TipoArma.Nieve);
            var m = new Municion(arma);
            Assert.AreEqual(arma.MunicionMaxima - arma.MunicionInicial, m.Recoger(100));
            Assert.AreEqual(arma.MunicionMaxima, m.Actual);
            Assert.AreEqual(0, m.Recoger(5));
        }

        [Test]
        public void Disparo_FueraDelAlcanceNoHaceRuido()
        {
            var arma = ArmaDatos.De(TipoArma.Espuma);
            Assert.IsTrue(Disparo.Alcanza(arma, arma.Alcanza - 0.1f));
            Assert.IsFalse(Disparo.Alcanza(arma, arma.Alcanza + 0.1f));
            Assert.AreEqual(0f, Disparo.Ruido(arma, arma.Alcanza + 0.1f));
            Assert.AreEqual(arma.Radio, Disparo.Ruido(arma, 0f));
        }

        [Test]
        public void Resultado_IndicaSinMunicionOEnfriamiento()
        {
            var arma = ArmaDatos.De(TipoArma.Espuma);
            var m = new Municion(arma);
            m.Disparar(0f);
            Assert.AreEqual(ResultadoDisparo.Enfriamiento, Disparo.Resolver(m, 0.1f));
            Assert.AreEqual(ResultadoDisparo.Disparado, Disparo.Resolver(m, arma.Cadencia));
            var vacia = new Municion(arma);
            for (int i = 0; i < arma.MunicionInicial; i++) vacia.Disparar(i * 10f);
            Assert.AreEqual(ResultadoDisparo.SinMunicion, Disparo.Resolver(vacia, 100f));
        }
    }
}
