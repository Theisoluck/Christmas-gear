using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class VigilanciaTests
    {
        static readonly Vector3 Origen = new Vector3(0f, 1.5f, 0f);

        [Test]
        public void PuntoCiego_SoloCubreLaZonaPegadaALaCamara()
        {
            Assert.IsTrue(Vigilancia.EnPuntoCiego(Origen, new Vector3(0f, 0f, 1f)));
            Assert.IsFalse(Vigilancia.EnPuntoCiego(Origen, new Vector3(0f, 0f, 2f)));
            Assert.IsFalse(Vigilancia.EnPuntoCiego(Origen, new Vector3(1.6f, 0f, 0.4f)));
        }

        [Test]
        public void EmpiezaActivaApuntandoAlFrente()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            Assert.IsTrue(v.Activa);
            Assert.AreEqual(0f, v.Yaw);
            Assert.AreEqual(8f, v.Alcanza(1f));
            Assert.IsFalse(v.Detectado);
        }

        [Test]
        public void GiraAVelocidadConstante()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            v.Actualizar(0.5f, Origen, new Vector3(0f, 0f, 20f), false);
            Assert.AreEqual(Vigilancia.VelocidadGiro * 0.5f, v.Yaw, 0.01f);
        }

        [Test]
        public void DetectaAlFrenteTrasConfirmar()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            var objetivo = new Vector3(0f, 0f, 4f);
            Assert.IsFalse(v.Actualizar(0.1f, Origen, objetivo, true));
            Assert.IsFalse(v.Detectado);
            Assert.IsTrue(v.Actualizar(Vigilancia.TiempoConfirmacion, Origen, objetivo, true));
            Assert.IsTrue(v.Detectado);
        }

        [Test]
        public void NoDetectaFueraDelCono()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            var objetivo = new Vector3(-4f, 0f, 4f);
            Assert.IsFalse(v.Actualizar(1f, Origen, objetivo, true));
            Assert.IsFalse(v.Detectado);
        }

        [Test]
        public void NoDetectaFueraDelAlcance()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            Assert.IsFalse(v.Actualizar(1f, Origen, new Vector3(0f, 0f, 9f), true));
            Assert.IsFalse(v.Detectado);
        }

        [Test]
        public void NoDetectaSiHayObstaculo()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            Assert.IsFalse(v.Actualizar(1f, Origen, new Vector3(0f, 0f, 4f), false));
            Assert.IsFalse(v.Detectado);
        }

        [Test]
        public void AlPerderAlJugadorSeReiniciaLaConfirmacion()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            var objetivo = new Vector3(0f, 0f, 4f);
            v.Actualizar(0.2f, Origen, objetivo, true);
            Assert.Greater(v.Confirmacion, 0f);
            v.Actualizar(0.2f, Origen, objetivo, false);
            Assert.AreEqual(0f, v.Confirmacion);
            Assert.IsFalse(v.Detectado);
        }

        [Test]
        public void LaPosturaReduceElAlcance()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            Assert.AreEqual(8f * Vision.FactorAgachado, v.Alcanza(Vision.FactorAgachado), 0.001f);
            Assert.AreEqual(8f * Vision.FactorArrastrado, v.Alcanza(Vision.FactorArrastrado), 0.001f);
            Assert.IsFalse(v.Actualizar(1f, Origen, new Vector3(0f, 0f, 6f), true, Vision.FactorArrastrado));
        }

        [Test]
        public void EscondidoNoDetecta()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            Assert.AreEqual(0f, v.Alcanza(0f));
            Assert.IsFalse(v.Actualizar(1f, Origen, new Vector3(0f, 0f, 2f), true, 0f));
        }

        [Test]
        public void DesactivadaNoGiraNiDetecta()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            v.Desactivar();
            v.Actualizar(1f, Origen, new Vector3(0f, 0f, 2f), true);
            Assert.AreEqual(0f, v.Yaw);
            Assert.IsFalse(v.Detectado);
            Assert.IsFalse(v.Viendo);
        }

        [Test]
        public void ReactivadaVuelveAGirar()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            v.Desactivar();
            v.Reactivar();
            v.Actualizar(0.5f, Origen, new Vector3(0f, 0f, 20f), false);
            Assert.Greater(v.Yaw, 0f);
        }

        [Test]
        public void EnAlarmaGiraMasRapidoYVeMasLejos()
        {
            var v = new Vigilancia(8f, 45f, 0f);
            v.PonerAlarma(true);
            Assert.Greater(v.Alcanza(1f), 8f);
            v.Actualizar(0.5f, Origen, new Vector3(0f, 0f, 20f), false);
            Assert.AreEqual(Vigilancia.VelocidadAlarma * 0.5f, v.Yaw, 0.01f);
        }
    }
}
