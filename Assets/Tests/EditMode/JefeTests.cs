using ChristmasGear.Nucleo;
using NUnit.Framework;

namespace ChristmasGear.Tests
{
    public class JefeTests
    {
        [Test]
        public void EmpiezaEnIntroYNoAtacaAntesDeEntrar()
        {
            var cerebro = new CerebroJefe();
            Assert.AreEqual(FaseJefe.Intro, cerebro.Fase);
            Assert.AreEqual(AccionJefe.Ninguna, cerebro.Actualizar(0.5f, 2f, true));
            Assert.AreEqual(FaseJefe.Intro, cerebro.Fase);
        }

        [Test]
        public void TrasLaIntro_AcechaYPreparaGolpes()
        {
            var cerebro = new CerebroJefe();
            cerebro.Actualizar(2f, 8f, true);
            Assert.AreEqual(FaseJefe.Acechar, cerebro.Fase);
            Assert.AreEqual(AccionJefe.Ninguna, cerebro.Actualizar(2f, 2f, true));
            Assert.AreEqual(FaseJefe.GolpePesado, cerebro.Fase);
            Assert.AreEqual(AccionJefe.GolpePesado, cerebro.Actualizar(1f, 2f, true));
            Assert.AreEqual(FaseJefe.Acechar, cerebro.Fase);
        }

        [Test]
        public void ElBarridoAbreVentanaDeContraataque()
        {
            var cerebro = new CerebroJefe();
            cerebro.Actualizar(2f, 2f, true);
            cerebro.Actualizar(2f, 2f, true);
            cerebro.Actualizar(1f, 2f, true);
            Assert.AreEqual(AccionJefe.Ninguna, cerebro.Actualizar(2f, 2f, true));
            Assert.AreEqual(FaseJefe.Barrido, cerebro.Fase);
            Assert.AreEqual(AccionJefe.Barrido, cerebro.Actualizar(1f, 2f, true));
            Assert.IsTrue(cerebro.VentanaAbierta);
            Assert.AreEqual(FaseJefe.Recuperacion, cerebro.Fase);
        }

        [Test]
        public void LaVentanaSeCierraSiDorianNoLaAprovecha()
        {
            var cerebro = new CerebroJefe();
            cerebro.RecibirImpacto(1f);
            Assert.IsTrue(cerebro.VentanaAbierta);
            cerebro.Actualizar(3f, 2f, true);
            Assert.IsFalse(cerebro.VentanaAbierta);
            Assert.AreEqual(FaseJefe.Acechar, cerebro.Fase);
        }

        [Test]
        public void TresImpactosAbrenLaVentana_YElContraataqueQuitaVida()
        {
            var cerebro = new CerebroJefe();
            int antes = cerebro.Vida.Actual;
            Assert.IsFalse(cerebro.RecibirImpacto(0.3f));
            Assert.IsFalse(cerebro.RecibirImpacto(0.3f));
            Assert.IsTrue(cerebro.RecibirImpacto(0.4f));
            Assert.IsTrue(cerebro.VentanaAbierta);
            Assert.IsTrue(cerebro.Contraatacar());
            Assert.AreEqual(antes - 1, cerebro.Vida.Actual);
            Assert.IsFalse(cerebro.VentanaAbierta);
        }

        [Test]
        public void GolpearFueraDeVentanaNoHaceDano()
        {
            var cerebro = new CerebroJefe();
            int antes = cerebro.Vida.Actual;
            Assert.IsFalse(cerebro.Contraatacar());
            Assert.AreEqual(antes, cerebro.Vida.Actual);
        }

        [Test]
        public void AlDerrotarlo_NoSigueAtacandoNiAceptaImpactos()
        {
            var cerebro = new CerebroJefe();
            while (!cerebro.Vida.Derrotada)
            {
                cerebro.RecibirImpacto(1f);
                Assert.IsTrue(cerebro.Contraatacar());
            }
            Assert.AreEqual(FaseJefe.Derrotado, cerebro.Fase);
            Assert.AreEqual(AccionJefe.Ninguna, cerebro.Actualizar(10f, 1f, true));
            Assert.IsFalse(cerebro.RecibirImpacto(1f));
        }
    }
}
