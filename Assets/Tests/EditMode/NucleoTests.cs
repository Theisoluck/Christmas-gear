using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class EntradaCamaraTests
    {
        [Test]
        public void AdelanteConCamaraMirandoAlNorte_MueveAlNorte()
        {
            Vector3 dir = EntradaCamara.AMundo(new Vector2(0, 1), 0f);
            Assert.That(Vector3.Distance(dir, Vector3.forward), Is.LessThan(0.001f));
        }

        [Test]
        public void AdelanteConCamaraGirada90_MueveAlEste()
        {
            Vector3 dir = EntradaCamara.AMundo(new Vector2(0, 1), 90f);
            Assert.That(Vector3.Distance(dir, Vector3.right), Is.LessThan(0.001f));
        }

        [Test]
        public void TeclaSostenidaDuranteCorte_ConservaDireccion()
        {
            var r = new RetencionDireccion();
            r.Actualizar(new Vector2(0, 1), 0f);
            Vector3 dir = r.Actualizar(new Vector2(0, 1), 90f);
            Assert.That(Vector3.Distance(dir, Vector3.forward), Is.LessThan(0.001f));
        }

        [Test]
        public void SoltarYVolverAPresionar_UsaLaCamaraNueva()
        {
            var r = new RetencionDireccion();
            r.Actualizar(new Vector2(0, 1), 0f);
            r.Actualizar(Vector2.zero, 90f);
            Vector3 dir = r.Actualizar(new Vector2(0, 1), 90f);
            Assert.That(Vector3.Distance(dir, Vector3.right), Is.LessThan(0.001f));
        }

        [Test]
        public void CambiarDeTecla_UsaLaCamaraNueva()
        {
            var r = new RetencionDireccion();
            r.Actualizar(new Vector2(0, 1), 0f);
            Vector3 dir = r.Actualizar(new Vector2(1, 0), 90f);
            Assert.That(Vector3.Distance(dir, Vector3.back), Is.LessThan(0.001f));
        }
    }

    public class VisionTests
    {
        [Test]
        public void ObjetivoEnfrenteYDentroDelAlcance_SeVe()
        {
            Assert.IsTrue(Vision.Ve(Vector3.zero, Vector3.forward, new Vector3(0, 0, 5), 10f, 45f));
        }

        [Test]
        public void ObjetivoDetras_NoSeVe()
        {
            Assert.IsFalse(Vision.Ve(Vector3.zero, Vector3.forward, new Vector3(0, 0, -3), 10f, 45f));
        }

        [Test]
        public void ObjetivoFueraDeAlcance_NoSeVe()
        {
            Assert.IsFalse(Vision.Ve(Vector3.zero, Vector3.forward, new Vector3(0, 0, 11), 10f, 45f));
        }

        [Test]
        public void DiferenciaDeAltura_NoImpideVer()
        {
            Assert.IsTrue(Vision.Ve(new Vector3(0, 1.6f, 0), Vector3.forward, new Vector3(0, 0.2f, 4), 10f, 45f));
        }

        [Test]
        public void AlcanceSeReducePorPosturaYEsCeroEscondido()
        {
            float pie = Vision.AlcanceEfectivo(10f, Postura.DePie, false);
            float agachado = Vision.AlcanceEfectivo(10f, Postura.Agachado, false);
            float arrastrado = Vision.AlcanceEfectivo(10f, Postura.Arrastrado, false);
            Assert.AreEqual(10f, pie, 0.001f);
            Assert.Less(agachado, pie);
            Assert.Less(arrastrado, agachado);
            Assert.AreEqual(0f, Vision.AlcanceEfectivo(10f, Postura.DePie, true), 0.001f);
        }

        [Test]
        public void GolpeSoloDesdeAtrasYCerca()
        {
            Vector3 g = Vector3.zero, f = Vector3.forward;
            Assert.IsTrue(Vision.DesdeAtras(g, f, new Vector3(0, 0, -1f), 1.5f, 60f));
            Assert.IsFalse(Vision.DesdeAtras(g, f, new Vector3(0, 0, 1f), 1.5f, 60f));
            Assert.IsFalse(Vision.DesdeAtras(g, f, new Vector3(0, 0, -3f), 1.5f, 60f));
        }
    }

    public class RuidoTests
    {
        [Test]
        public void CorrerHaceMasRuidoQueCaminar_YAgachadoNoHaceRuido()
        {
            Assert.Greater(Ruido.Radio(Postura.DePie, true, true), Ruido.Radio(Postura.DePie, false, true));
            Assert.Greater(Ruido.Radio(Postura.DePie, false, true), 0f);
            Assert.AreEqual(0f, Ruido.Radio(Postura.Agachado, false, true));
            Assert.AreEqual(0f, Ruido.Radio(Postura.Arrastrado, false, true));
            Assert.AreEqual(0f, Ruido.Radio(Postura.DePie, true, false));
        }

        [Test]
        public void RuidoFueraDelRadio_NoSeOye()
        {
            Assert.IsTrue(Ruido.Oye(Vector3.zero, new Vector3(3, 0, 0), 4f));
            Assert.IsFalse(Ruido.Oye(Vector3.zero, new Vector3(5, 0, 0), 4f));
        }
    }

    public class MedidorSospechaTests
    {
        [Test]
        public void SubeMasRapidoDeCerca()
        {
            var cerca = new MedidorSospecha();
            var lejos = new MedidorSospecha();
            cerca.Actualizar(0.2f, true, 1f, 10f);
            lejos.Actualizar(0.2f, true, 9f, 10f);
            Assert.Greater(cerca.Valor, lejos.Valor);
        }

        [Test]
        public void BajaSinVerYSeQuedaEntreCeroYUno()
        {
            var m = new MedidorSospecha();
            for (int i = 0; i < 100; i++) m.Actualizar(0.1f, true, 1f, 10f);
            Assert.AreEqual(1f, m.Valor, 0.001f);
            for (int i = 0; i < 100; i++) m.Actualizar(0.1f, false, 1f, 10f);
            Assert.AreEqual(0f, m.Valor, 0.001f);
        }
    }

    public class CerebroGuardiaTests
    {
        static readonly Vector3 P = new Vector3(5, 0, 5);

        [Test]
        public void SospechaMedia_PasaASospechandoYLuegoInvestigando()
        {
            var c = new CerebroGuardia();
            c.Percibir(true, 0.6f, P);
            Assert.AreEqual(EstadoGuardia.Sospechando, c.Estado);
            Assert.AreEqual(P, c.PuntoInteres);
            c.Percibir(false, 0.4f, P);
            c.Actualizar(CerebroGuardia.TiempoSospecha + 0.1f, false);
            Assert.AreEqual(EstadoGuardia.Investigando, c.Estado);
        }

        [Test]
        public void SospechaLlena_PasaAAlertado()
        {
            var c = new CerebroGuardia();
            c.Percibir(true, 1f, P);
            Assert.AreEqual(EstadoGuardia.Alertado, c.Estado);
        }

        [Test]
        public void AlertadoSinVerAlJugador_PasaABuscando()
        {
            var c = new CerebroGuardia();
            c.Percibir(true, 1f, P);
            c.Percibir(false, 1f, P);
            c.Actualizar(CerebroGuardia.TiempoPerderVista + 0.1f, false);
            Assert.AreEqual(EstadoGuardia.Buscando, c.Estado);
        }

        [Test]
        public void InvestigarSinEncontrarNada_RegresaYLuegoPatrulla()
        {
            var c = new CerebroGuardia();
            c.OirRuido(P);
            c.Actualizar(CerebroGuardia.TiempoSospecha + 0.1f, false);
            Assert.AreEqual(EstadoGuardia.Investigando, c.Estado);
            c.Actualizar(0.1f, true);
            c.Actualizar(CerebroGuardia.TiempoMirarAlrededor + 0.1f, true);
            Assert.AreEqual(EstadoGuardia.Regresando, c.Estado);
            c.Actualizar(0.1f, true);
            Assert.AreEqual(EstadoGuardia.Patrullando, c.Estado);
        }

        [Test]
        public void FinDeAlerta_BuscandoRegresa()
        {
            var c = new CerebroGuardia();
            c.AlertaGlobal(P);
            Assert.AreEqual(EstadoGuardia.Buscando, c.Estado);
            c.FinAlerta();
            Assert.AreEqual(EstadoGuardia.Regresando, c.Estado);
        }

        [Test]
        public void GuardiaAlertado_NoPuedeSerNoqueado()
        {
            var c = new CerebroGuardia();
            c.Percibir(true, 1f, P);
            Assert.IsFalse(c.PuedeSerNoqueado);
            Assert.IsFalse(c.Noquear());
            Assert.AreEqual(EstadoGuardia.Alertado, c.Estado);
        }

        [Test]
        public void Noqueado_IgnoraEstimulosYDespiertaSospechando()
        {
            var c = new CerebroGuardia();
            Assert.IsTrue(c.Noquear());
            c.OirRuido(P);
            c.AlertaGlobal(P);
            c.Percibir(true, 1f, P);
            Assert.AreEqual(EstadoGuardia.Inconsciente, c.Estado);
            c.Actualizar(CerebroGuardia.TiempoInconsciente + 0.1f, false);
            Assert.AreEqual(EstadoGuardia.Sospechando, c.Estado);
        }

        [Test]
        public void VerCompaneroCaido_Investiga()
        {
            var c = new CerebroGuardia();
            c.VerCompaneroCaido(P);
            Assert.AreEqual(EstadoGuardia.Investigando, c.Estado);
            Assert.AreEqual(P, c.PuntoInteres);
        }

        [Test]
        public void Derribar_DesdeAlertado_QuedaInconsciente()
        {
            var c = new CerebroGuardia();
            c.Agredido(P);
            Assert.IsFalse(c.Noquear(), "El noqueo sigiloso no sirve contra un alertado");
            Assert.IsTrue(c.Derribar());
            Assert.AreEqual(EstadoGuardia.Inconsciente, c.Estado);
            Assert.IsFalse(c.Derribar());
        }

        [Test]
        public void Muerto_NoDespiertaNiReacciona()
        {
            var c = new CerebroGuardia();
            Assert.IsTrue(c.Matar());
            for (int i = 0; i < 120; i++) c.Actualizar(1f, true);
            c.OirRuido(P);
            c.AlertaGlobal(P);
            c.FinAlerta();
            c.VerCompaneroCaido(P);
            c.Percibir(true, 1f, P);
            c.Agredido(P);
            Assert.IsFalse(c.Noquear());
            Assert.IsFalse(c.Matar());
            Assert.AreEqual(EstadoGuardia.Muerto, c.Estado);
            Assert.IsTrue(c.Caido);
        }

        [Test]
        public void Agredido_PasaAAlertado()
        {
            var c = new CerebroGuardia();
            c.Agredido(P);
            Assert.AreEqual(EstadoGuardia.Alertado, c.Estado);
            Assert.AreEqual(P, c.PuntoInteres);
        }

        [Test]
        public void PuedeSerSujetado_FalsoSiCaidoOAlertado()
        {
            var c = new CerebroGuardia();
            Assert.IsTrue(c.PuedeSerSujetado);
            c.Agredido(P);
            Assert.IsFalse(c.PuedeSerSujetado);
            c.FinAlerta();
            Assert.IsTrue(c.PuedeSerSujetado);
            c.Noquear();
            Assert.IsTrue(c.Caido);
            Assert.IsFalse(c.PuedeSerSujetado);
        }
    }

    public class SistemaAlertaTests
    {
        [Test]
        public void AlertaPasaAEvasionYLuegoANormal()
        {
            var s = new SistemaAlerta(10f, 15f);
            s.Disparar();
            Assert.AreEqual(FaseAlerta.Alerta, s.Fase);
            s.Actualizar(10.1f, false);
            Assert.AreEqual(FaseAlerta.Evasion, s.Fase);
            s.Actualizar(15.1f, false);
            Assert.AreEqual(FaseAlerta.Normal, s.Fase);
        }

        [Test]
        public void SiLoVuelvenAVerEnEvasion_RegresaAAlertaCompleta()
        {
            var s = new SistemaAlerta(10f, 15f);
            s.Disparar();
            s.Actualizar(10.1f, false);
            s.Actualizar(1f, true);
            Assert.AreEqual(FaseAlerta.Alerta, s.Fase);
            Assert.AreEqual(10f, s.Restante, 0.001f);
        }

        [Test]
        public void EnNormal_VerAlJugadorNoDisparaSolo()
        {
            var s = new SistemaAlerta(10f, 15f);
            s.Actualizar(1f, true);
            Assert.AreEqual(FaseAlerta.Normal, s.Fase);
        }
    }

    public class CamuflajeTests
    {
        [Test] public void CajaQuieta_NoSeVe() => Assert.AreEqual(0f, Camuflaje.Alcance(10f, Postura.Agachado, false, true, false));
        [Test] public void CajaEnMovimiento_AlcanceDeAgachado() => Assert.AreEqual(10f * Vision.FactorAgachado, Camuflaje.Alcance(10f, Postura.Agachado, false, true, true), 0.001f);
        [Test] public void SinCaja_UsaLaPostura() => Assert.AreEqual(10f, Camuflaje.Alcance(10f, Postura.DePie, false, false, true));
        [Test] public void Escondido_NoSeVeAunqueSeMueva() => Assert.AreEqual(0f, Camuflaje.Alcance(10f, Postura.DePie, true, false, true));
        [Test] public void ConCaja_LaSospechaSubeALaMitad()
        {
            Assert.AreEqual(0.5f, Camuflaje.FactorSospecha(true));
            Assert.AreEqual(1f, Camuflaje.FactorSospecha(false));
        }
    }

    public class CargaTaserTests
    {
        [Test]
        public void Taser_DisparaTrasLaCarga()
        {
            var t = new CargaTaser();
            Assert.AreEqual(ResultadoTaser.Cargando, t.Actualizar(0.1f, true, true, 3f));
            for (int i = 0; i < 7; i++) t.Actualizar(0.1f, true, true, 3f);
            Assert.AreEqual(ResultadoTaser.Disparo, t.Actualizar(0.1f, true, true, 4.5f));
        }

        [Test]
        public void Taser_NoEmpiezaLejosNiSinAlerta()
        {
            var t = new CargaTaser();
            Assert.AreEqual(ResultadoTaser.Nada, t.Actualizar(0.1f, true, true, 4.5f));
            Assert.AreEqual(ResultadoTaser.Nada, t.Actualizar(0.1f, false, true, 2f));
        }

        [Test]
        public void Taser_FallaAlPerderLaVista_YEspera()
        {
            var t = new CargaTaser();
            t.Actualizar(0.1f, true, true, 3f);
            Assert.AreEqual(ResultadoTaser.Fallo, t.Actualizar(0.1f, true, false, 3f));
            Assert.AreEqual(ResultadoTaser.Nada, t.Actualizar(1.4f, true, true, 3f));
            Assert.AreEqual(ResultadoTaser.Cargando, t.Actualizar(0.2f, true, true, 3f));
        }

        [Test]
        public void Taser_FallaSiSeAlejaMasDe5m()
        {
            var t = new CargaTaser();
            t.Actualizar(0.1f, true, true, 3f);
            Assert.AreEqual(ResultadoTaser.Fallo, t.Actualizar(0.1f, true, true, 5.5f));
        }
    }
}
