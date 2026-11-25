using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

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

    public class RetratosTests
    {
        [Test]
        public void Retrato_32x32_YDeterminista()
        {
            var a = Retratos.Pixeles(PersonajeRadio.Sebastian, 1, false);
            Assert.AreEqual(32 * 32, a.Length);
            CollectionAssert.AreEqual(a, Retratos.Pixeles(PersonajeRadio.Sebastian, 1, false));
        }

        [Test]
        public void CadaBocaYParpadeoCambiaElRetrato()
        {
            foreach (var p in new[] { PersonajeRadio.Dorian, PersonajeRadio.Sebastian })
            {
                CollectionAssert.AreNotEqual(Retratos.Pixeles(p, 0, false), Retratos.Pixeles(p, 1, false));
                CollectionAssert.AreNotEqual(Retratos.Pixeles(p, 1, false), Retratos.Pixeles(p, 2, false));
                CollectionAssert.AreNotEqual(Retratos.Pixeles(p, 0, false), Retratos.Pixeles(p, 0, true));
            }
        }

        [Test]
        public void SebastianTieneBarbaBlanca_DorianNo()
        {
            Assert.Greater(BlancosAbajo(Retratos.Pixeles(PersonajeRadio.Sebastian, 0, false)), 20);
            Assert.Less(BlancosAbajo(Retratos.Pixeles(PersonajeRadio.Dorian, 0, false)), 5);
        }

        [Test]
        public void TexturaSinSuavizado()
        {
            var t = Retratos.Obtener(PersonajeRadio.Dorian, 2, false);
            Assert.AreEqual(32, t.width);
            Assert.AreEqual(FilterMode.Point, t.filterMode);
        }

        /// Píxeles casi blancos (r, g, b > 220) en las 12 filas inferiores (fila 0 abajo).
        static int BlancosAbajo(Color32[] px)
        {
            int n = 0;
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 32; x++)
                {
                    var c = px[y * 32 + x];
                    if (c.r > 220 && c.g > 220 && c.b > 220) n++;
                }
            return n;
        }
    }

    public class PitidoTextoTests
    {
        [Test] public void Pitido_PrimeraLetra_Suena() => Assert.IsTrue(PitidoTexto.Debe("Hola", 0, 1));
        [Test] public void Pitido_SegundaLetra_NoSuena() => Assert.IsFalse(PitidoTexto.Debe("Hola", 1, 2));
        [Test] public void Pitido_TerceraLetra_Suena() => Assert.IsTrue(PitidoTexto.Debe("Hola", 2, 3));

        [Test]
        public void Pitido_EspaciosYSignos_NoCuentan()
        {
            Assert.IsFalse(PitidoTexto.Debe("a, b", 1, 3));
            Assert.IsFalse(PitidoTexto.Debe("a, b", 3, 4));
            Assert.IsTrue(PitidoTexto.Debe("a, bc", 4, 5));
        }

        [Test]
        public void Pitido_SinLetrasNuevas_NoSuena()
        {
            Assert.IsFalse(PitidoTexto.Debe("Hola", 2, 2));
            Assert.IsFalse(PitidoTexto.Debe("Hola", 3, 1));
        }

        [Test] public void Pitido_VariasLetrasEnUnCuadro_Suena() => Assert.IsTrue(PitidoTexto.Debe("Hola mundo", 0, 6));

        [Test]
        public void Tono_PorHablante()
        {
            Assert.AreEqual(620f, PitidoTexto.Tono("Dorian"));
            Assert.AreEqual(330f, PitidoTexto.Tono("Sebastian"));
            Assert.AreEqual(440f, PitidoTexto.Tono("Guardia"));
            Assert.AreEqual(500f, PitidoTexto.Tono("Otro"));
            Assert.AreEqual(500f, PitidoTexto.Tono(null));
        }
    }
}
