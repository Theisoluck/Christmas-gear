using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class ComboTests
    {
        [Test]
        public void Combo_TresGolpesEnVentana_Devuelve123()
        {
            var c = new Combo();
            Assert.AreEqual(1, c.Registrar());
            c.Actualizar(0.3f);
            Assert.AreEqual(2, c.Registrar());
            c.Actualizar(0.5f);
            Assert.AreEqual(3, c.Registrar());
        }

        [Test]
        public void Combo_PasaLaVentana_VuelveAUno()
        {
            var c = new Combo();
            c.Registrar();
            c.Actualizar(Combo.Ventana + 0.05f);
            Assert.AreEqual(0, c.Golpes);
            Assert.AreEqual(1, c.Registrar());
        }

        [Test]
        public void Combo_TrasElTercero_Reinicia()
        {
            var c = new Combo();
            c.Registrar(); c.Registrar(); c.Registrar();
            Assert.AreEqual(0, c.Golpes);
            Assert.AreEqual(1, c.Registrar());
        }
    }

    public class BloqueoTests
    {
        static readonly Vector3 G = Vector3.zero;

        [Test]
        public void Bloquea_AlertadoDeFrente()
        {
            Assert.IsTrue(ReglasCombate.Bloquea(true, false, G, Vector3.forward, new Vector3(0f, 0f, 1f)));
        }

        [Test]
        public void NoBloquea_DeCostado61Grados()
        {
            var pos = Quaternion.Euler(0f, 61f, 0f) * Vector3.forward;
            Assert.IsFalse(ReglasCombate.Bloquea(true, false, G, Vector3.forward, pos));
        }

        [Test]
        public void NoBloquea_Aturdido()
        {
            Assert.IsFalse(ReglasCombate.Bloquea(true, true, G, Vector3.forward, new Vector3(0f, 0f, 1f)));
        }

        [Test]
        public void NoBloquea_NoAlertado()
        {
            Assert.IsFalse(ReglasCombate.Bloquea(false, false, G, Vector3.forward, new Vector3(0f, 0f, 1f)));
        }
    }

    public class SujecionTests
    {
        [Test]
        public void Sujecion_UnaPulsacionLarga_NoEstrangula()
        {
            var s = new Sujecion();
            Assert.IsTrue(s.Iniciar(false, true));
            var fin = FinSujecion.Ninguno;
            for (int i = 0; i < 30 && fin == FinSujecion.Ninguno; i++) fin = s.Actualizar(0.1f, true, false);
            Assert.AreNotEqual(FinSujecion.Inconsciente, fin);
            Assert.AreEqual(0f, s.Progreso);
        }

        [Test]
        public void Sujecion_SoltarYMantener_Estrangula2_5s()
        {
            var s = new Sujecion();
            s.Iniciar(false, true);
            Assert.AreEqual(FinSujecion.Ninguno, s.Actualizar(0.1f, false, false));
            Assert.AreEqual(FinSujecion.Ninguno, s.Actualizar(2.4f, true, false));
            Assert.IsTrue(s.Estrangulando);
            Assert.AreEqual(FinSujecion.Inconsciente, s.Actualizar(0.1f, true, false));
            Assert.IsFalse(s.Activa);
        }

        [Test]
        public void Sujecion_SoltarAMitad_ConservaProgreso()
        {
            var s = new Sujecion();
            s.Iniciar(false, true);
            s.Actualizar(0.1f, false, false);
            s.Actualizar(1f, true, false);
            float p = s.Progreso;
            Assert.Greater(p, 0.3f);
            s.Actualizar(0.5f, false, false);
            Assert.AreEqual(p, s.Progreso, 0.0001f);
            Assert.AreEqual(FinSujecion.Inconsciente, s.Actualizar(1.5f, true, false));
        }

        [Test]
        public void Sujecion_SinActuar_EscapaA6s()
        {
            var s = new Sujecion();
            s.Iniciar(false, true);
            Assert.AreEqual(FinSujecion.Ninguno, s.Actualizar(5.9f, false, false));
            Assert.AreEqual(FinSujecion.Escapo, s.Actualizar(0.1f, false, false));
        }

        [Test]
        public void Sujecion_EscapeEnPausa_NoAvanza()
        {
            var s = new Sujecion();
            s.Iniciar(false, true);
            Assert.AreEqual(FinSujecion.Ninguno, s.Actualizar(10f, false, true));
            Assert.IsTrue(s.Activa);
        }

        [Test]
        public void Sujecion_Cuerpo_NoEscapaNiEstrangula()
        {
            var s = new Sujecion();
            s.Iniciar(true, true);
            s.Actualizar(0.1f, false, false);
            Assert.AreEqual(FinSujecion.Ninguno, s.Actualizar(20f, true, false));
            Assert.IsFalse(s.Estrangulando);
            Assert.IsTrue(s.ConCuerpo);
            Assert.AreEqual(FinSujecion.Soltado, s.Soltar());
        }

        [Test]
        public void Sujecion_Matar_DevuelveMuerto()
        {
            var s = new Sujecion();
            s.Iniciar(false, true);
            Assert.AreEqual(FinSujecion.Muerto, s.Matar());
            Assert.IsFalse(s.Activa);
        }
    }

    public class ArmaRecogidaTests
    {
        [Test]
        public void Arma_UnTiroYQuedaInutil()
        {
            var a = new ArmaRecogida();
            Assert.IsTrue(a.Recoger());
            Assert.AreEqual(1, a.Tiros);
            Assert.IsTrue(a.Disparar());
            Assert.AreEqual(0, a.Tiros);
            Assert.IsTrue(a.Inutilizada);
            Assert.IsFalse(a.Disparar());
        }

        [Test]
        public void Arma_AvisoDura2s()
        {
            var a = new ArmaRecogida();
            a.Recoger();
            a.Disparar();
            a.Actualizar(1.9f);
            Assert.IsTrue(a.Inutilizada);
            a.Actualizar(0.2f);
            Assert.IsFalse(a.Inutilizada);
        }

        [Test]
        public void Arma_RecogerConTiro_NoAcumula()
        {
            var a = new ArmaRecogida();
            a.Recoger();
            Assert.IsFalse(a.Recoger());
            Assert.AreEqual(1, a.Tiros);
        }
    }

    public class LineaEscritaTests
    {
        [Test]
        public void Linea_EscribeYTermina2sDespues()
        {
            var l = new LineaEscrita("Guardia", "Santa esta en la cabana del lago.");
            Assert.AreEqual(0, l.LetrasVisibles);
            float escribir = l.Texto.Length / LlamadaRadio.LetrasPorSegundo;
            l.Actualizar(escribir * 0.5f);
            Assert.IsFalse(l.Completa);
            Assert.Greater(l.LetrasVisibles, 0);
            Assert.AreEqual(l.Texto.Substring(0, l.LetrasVisibles), l.TextoVisible);
            l.Actualizar(escribir * 0.5f + 0.01f);
            Assert.IsTrue(l.Completa);
            Assert.IsFalse(l.Terminada);
            l.Actualizar(LineaEscrita.Espera);
            Assert.IsTrue(l.Terminada);
            Assert.AreEqual("Guardia", l.Hablante);
        }
    }
    public class SupervivenciaTests
    {
        [Test]
        public void Vida_EmpiezaEn100_Y_BajaConElDano()
        {
            var v = new Vida();
            Assert.AreEqual(100, v.Actual);
            Assert.IsFalse(v.Danar(10));
            Assert.AreEqual(90, v.Actual);
            Assert.IsFalse(v.Vacia);
        }

        [Test]
        public void Vida_NoBajaDeCero_YAvisaUnaVez()
        {
            var v = new Vida();
            Assert.IsFalse(v.Danar(90));
            Assert.IsTrue(v.Danar(20));
            Assert.AreEqual(0, v.Actual);
            Assert.IsTrue(v.Vacia);
            Assert.IsFalse(v.Danar(20));
        }

        [Test]
        public void Forcejeo_OchoPulsacionesAntesDe3s_Libera()
        {
            var f = new Forcejeo();
            f.Iniciar();
            for (int i = 0; i < 7; i++)
            {
                f.Pulsar();
                Assert.AreEqual(ResultadoForcejeo.EnCurso, f.Actualizar(0.3f));
            }
            f.Pulsar();
            Assert.AreEqual(ResultadoForcejeo.Libre, f.Actualizar(0f));
            Assert.AreEqual(1f, f.Progreso, 1e-4f);
        }

        [Test]
        public void Forcejeo_A3sSinCompletar_Falla()
        {
            var f = new Forcejeo();
            f.Iniciar();
            for (int i = 0; i < 7; i++) f.Pulsar();
            Assert.AreEqual(ResultadoForcejeo.EnCurso, f.Actualizar(2.99f));
            Assert.AreEqual(ResultadoForcejeo.Fallo, f.Actualizar(0.02f));
        }

        [Test]
        public void CicloPelea_GolpeAlTerminarPreparando()
        {
            var c = new CicloPelea();
            c.Reiniciar();
            Assert.IsFalse(c.Actualizar(0.69f));
            Assert.AreEqual(FasePelea.Cubierto, c.Fase);
            Assert.IsFalse(c.Actualizar(0.02f));
            Assert.AreEqual(FasePelea.Preparando, c.Fase);
            Assert.IsFalse(c.Actualizar(0.38f));
            Assert.IsTrue(c.Actualizar(0.02f));
            Assert.AreEqual(FasePelea.Abierto, c.Fase);
        }

        [Test]
        public void CicloPelea_SoloElHuecoNoBloquea()
        {
            var c = new CicloPelea();
            c.Reiniciar();
            Assert.IsTrue(c.Bloquea);
            c.Actualizar(0.71f);
            Assert.AreEqual(FasePelea.Preparando, c.Fase);
            Assert.IsTrue(c.Bloquea);
            c.Actualizar(0.4f);
            Assert.AreEqual(FasePelea.Abierto, c.Fase);
            Assert.IsFalse(c.Bloquea);
            c.Actualizar(0.5f);
            Assert.AreEqual(FasePelea.Cubierto, c.Fase);
            Assert.IsTrue(c.Bloquea);
        }
    }
}
