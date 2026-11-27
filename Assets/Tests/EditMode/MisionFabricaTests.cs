using ChristmasGear.Nucleo;
using NUnit.Framework;

namespace ChristmasGear.Tests
{
    public class MisionFabricaTests
    {
        [Test]
        public void EmpiezaEnAccesoConTodoCerrado()
        {
            var m = new MisionFabrica();
            Assert.AreEqual(EtapaFabrica.Acceso, m.Etapa);
            Assert.IsFalse(m.AccesoAbierto);
            Assert.IsFalse(m.AlmacenAbierto);
            Assert.IsFalse(m.JefeDerrotado);
            Assert.IsFalse(m.AlarmaGeneral);
            Assert.IsFalse(m.SalidaBloqueada);
        }

        [Test]
        public void AvanzarDesdeAcceso_EntraEnInfiltracion()
        {
            var m = new MisionFabrica();
            Assert.IsTrue(m.AbrirAcceso());
            Assert.IsTrue(m.Avanzar(EtapaFabrica.Acceso));
            Assert.AreEqual(EtapaFabrica.Infiltracion, m.Etapa);
        }

        [Test]
        public void SinAbrirElLector_NoSePuedeSalirDelMuelle()
        {
            var m = new MisionFabrica();
            Assert.IsFalse(m.Avanzar(EtapaFabrica.Acceso));
            Assert.AreEqual(EtapaFabrica.Acceso, m.Etapa);
            Assert.IsFalse(m.AccesoAbierto);
        }

        [Test]
        public void AbrirLectorFueraDelAcceso_SeRechaza()
        {
            var m = new MisionFabrica();
            m.AbrirAcceso();
            m.Avanzar(EtapaFabrica.Acceso);
            Assert.IsFalse(m.AbrirAcceso());
            Assert.IsTrue(m.AccesoAbierto);
        }

        [Test]
        public void AvanzarConEtapaEquivocada_NoCambiaNada()
        {
            var m = new MisionFabrica();
            Assert.IsFalse(m.Avanzar(EtapaFabrica.Almacen));
            Assert.AreEqual(EtapaFabrica.Acceso, m.Etapa);
        }

        [Test]
        public void AvanzarDesdeJefe_SeRechaza()
        {
            var m = new MisionFabrica();
            LlegarAlJefe(m);
            Assert.IsFalse(m.Avanzar(EtapaFabrica.Jefe));
            Assert.AreEqual(EtapaFabrica.Jefe, m.Etapa);
        }

        [Test]
        public void AlEntrarEnAlmacen_SeAbreLaPuerta()
        {
            var m = new MisionFabrica();
            m.AbrirAcceso();
            m.Avanzar(EtapaFabrica.Acceso);
            Assert.IsFalse(m.AlmacenAbierto);
            m.Avanzar(EtapaFabrica.Infiltracion);
            Assert.AreEqual(EtapaFabrica.Almacen, m.Etapa);
            Assert.IsTrue(m.AlmacenAbierto);
        }

        [Test]
        public void DerrotarJefeFueraDeSuEtapa_SeRechaza()
        {
            var m = new MisionFabrica();
            Assert.IsFalse(m.DerrotarJefe());
            Assert.IsFalse(m.JefeDerrotado);
        }

        [Test]
        public void DerrotarJefe_ActivaAlarmaYBloqueaLaSalida()
        {
            var m = new MisionFabrica();
            LlegarAlJefe(m);
            Assert.IsTrue(m.DerrotarJefe());
            Assert.AreEqual(EtapaFabrica.Escape, m.Etapa);
            Assert.IsTrue(m.JefeDerrotado);
            Assert.IsTrue(m.AlarmaGeneral);
            Assert.IsTrue(m.SalidaBloqueada);
        }

        [Test]
        public void SinDerrotarJefe_NoSePuedeAbrirLaSalida()
        {
            var m = new MisionFabrica();
            Assert.IsFalse(m.AbrirSalida());
            Assert.IsFalse(m.SalidaBloqueada);
        }

        [Test]
        public void CompletarConLaSalidaBloqueada_SeRechaza()
        {
            var m = new MisionFabrica();
            LlegarAlEscape(m);
            Assert.IsFalse(m.Completar());
            Assert.AreEqual(EtapaFabrica.Escape, m.Etapa);
        }

        [Test]
        public void SecuenciaCompleta_LlegaACompletada()
        {
            var m = new MisionFabrica();
            m.AbrirAcceso();
            m.Avanzar(EtapaFabrica.Acceso);
            m.Avanzar(EtapaFabrica.Infiltracion);
            m.Avanzar(EtapaFabrica.Almacen);
            m.DerrotarJefe();
            Assert.IsTrue(m.AbrirSalida());
            Assert.IsTrue(m.Completar());
            Assert.AreEqual(EtapaFabrica.Completada, m.Etapa);
            Assert.IsFalse(m.Avanzar(EtapaFabrica.Escape));
        }

        [Test]
        public void Reiniciar_DevuelveElEstadoInicial()
        {
            var m = new MisionFabrica();
            LlegarAlEscape(m);
            m.AbrirSalida();
            m.Completar();
            m.Reiniciar();
            Assert.AreEqual(EtapaFabrica.Acceso, m.Etapa);
            Assert.IsFalse(m.AccesoAbierto);
            Assert.IsFalse(m.AlmacenAbierto);
            Assert.IsFalse(m.JefeDerrotado);
            Assert.IsFalse(m.AlarmaGeneral);
            Assert.IsFalse(m.SalidaBloqueada);
        }

        [Test]
        public void Objetivo_ExplicaLaEtapaActual()
        {
            var m = new MisionFabrica();
            Assert.That(m.Objetivo, Does.Contain("lector"));
            Assert.That(m.Objetivo, Does.Contain("con E"));
            Assert.That(m.Objetivo, Does.Contain("con F"));
            m.AbrirAcceso();
            Assert.That(m.Objetivo, Does.Contain("compuerta"));
            LlegarAlEscape(m);
            Assert.That(m.Objetivo, Does.Contain("salida"));
        }

        static void LlegarAlJefe(MisionFabrica m)
        {
            m.AbrirAcceso();
            m.Avanzar(EtapaFabrica.Acceso);
            m.Avanzar(EtapaFabrica.Infiltracion);
            m.Avanzar(EtapaFabrica.Almacen);
        }

        static void LlegarAlEscape(MisionFabrica m)
        {
            LlegarAlJefe(m);
            m.DerrotarJefe();
        }
    }
}
