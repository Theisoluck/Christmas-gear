using ChristmasGear.Nucleo;
using NUnit.Framework;

namespace ChristmasGear.Tests
{
    public class LlamadaRadioTests
    {
        static readonly string[] Lineas = { "Sebastian|Hola, Dorian.", "Dorian|Te escucho." };

        [Test]
        public void Empieza_SintonizandoDesdeLaFrecuenciaAnterior()
        {
            var l = new LlamadaRadio("EST. CABAÑA", 124.85f, 118.2f, Lineas);
            Assert.AreEqual(FaseLlamada.Sintonizando, l.Fase);
            Assert.AreEqual(118.2f, l.FrecuenciaDial, 0.001f);
            l.Actualizar(0.45f);
            Assert.AreEqual((118.2f + 124.85f) / 2f, l.FrecuenciaDial, 0.01f);
        }

        [Test]
        public void TrasLaSintonia_HablaSinLetras()
        {
            var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
            l.Actualizar(0.95f);
            Assert.AreEqual(FaseLlamada.Hablando, l.Fase);
            Assert.AreEqual(124.85f, l.FrecuenciaDial, 0.001f);
            Assert.AreEqual(0, l.LetrasVisibles);
            Assert.AreEqual("Sebastian", l.Hablante);
            Assert.AreEqual("Hola, Dorian.", l.Texto);
        }

        [Test]
        public void AvanzarEnLaSintonia_EmpiezaLaLineaSinCompletarla()
        {
            var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
            l.Avanzar();
            Assert.AreEqual(FaseLlamada.Hablando, l.Fase);
            Assert.AreEqual(0, l.LetrasVisibles);
            Assert.IsFalse(l.LineaCompleta);
        }

        [Test]
        public void Escribe40LetrasPorSegundo()
        {
            var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
            l.Avanzar();
            l.Actualizar(0.25f);
            Assert.AreEqual(10, l.LetrasVisibles);
            Assert.AreEqual("Hola, Dori", l.TextoVisible);
            Assert.IsTrue(l.Escribiendo);
        }

        [Test]
        public void PrimerAvanzarCompleta_SegundoPasa_AlFinalTermina()
        {
            var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
            l.Avanzar();
            l.Avanzar();
            Assert.IsTrue(l.LineaCompleta);
            Assert.IsFalse(l.Escribiendo);
            Assert.AreEqual(0, l.Indice);
            l.Avanzar();
            Assert.AreEqual(1, l.Indice);
            Assert.AreEqual(0, l.LetrasVisibles);
            Assert.AreEqual("Dorian", l.Hablante);
            l.Avanzar();
            l.Avanzar();
            Assert.AreEqual(FaseLlamada.Terminada, l.Fase);
        }

        [Test]
        public void LineaSinHablante() => Assert.AreEqual("", new LlamadaRadio("E", 120f, 118f, new[] { "Solo texto" }).Hablante);

        [Test]
        public void FormatoDeFrecuencia()
        {
            Assert.AreEqual("124.85", LlamadaRadio.Formato(124.85f));
            Assert.AreEqual("130.05", LlamadaRadio.Formato(130.05f));
            Assert.AreEqual("118.20", LlamadaRadio.Formato(118.2f));
        }

        [Test]
        public void PosicionDelDial()
        {
            Assert.AreEqual(0f, LlamadaRadio.PosicionDial(118f), 0.001f);
            Assert.AreEqual(1f, LlamadaRadio.PosicionDial(131f), 0.001f);
            Assert.AreEqual(0.5f, LlamadaRadio.PosicionDial(124.5f), 0.001f);
        }

        [Test]
        public void Boca_SoloSeMueveAlEscribir()
        {
            Assert.AreEqual(0, AnimacionRadio.Boca(false, 0.15f));
            Assert.AreEqual(1, AnimacionRadio.Boca(true, 0.05f));
            Assert.AreEqual(2, AnimacionRadio.Boca(true, 0.15f));
            Assert.AreEqual(1, AnimacionRadio.Boca(true, 0.25f));
            Assert.AreEqual(0, AnimacionRadio.Boca(true, 0.35f));
        }

        [Test]
        public void Parpadeo_EntreDosYCincoSegundos()
        {
            var p = new Intermitente(1, 2f, 5f, 0.12f);
            int parpadeos = 0;
            bool antes = false;
            float ultimo = -10f;
            for (float t = 0f; t < 60f; t += 0.01f)
            {
                bool ahora = p.Activo(t);
                if (ahora && !antes)
                {
                    Assert.GreaterOrEqual(t - ultimo, 2f - 0.02f);
                    ultimo = t;
                    parpadeos++;
                }
                antes = ahora;
            }
            Assert.That(parpadeos, Is.InRange(12, 30));
        }
    }
}
