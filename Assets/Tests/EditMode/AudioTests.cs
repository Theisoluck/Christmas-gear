using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class AudioTests
    {
        [Test]
        public void Pitido_Dura35msYNoSatura()
        {
            var m = Sintetizador.Pitido(500f);
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.035f), m.Length);
            foreach (var s in m) Assert.LessOrEqual(Mathf.Abs(s), 0.9001f);
            Assert.Less(Mathf.Abs(m[m.Length - 1]), 0.05f);
        }

        [Test]
        public void Paso_DuraYDecae()
        {
            var m = Sintetizador.Paso(1);
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.12f), m.Length);
            Assert.Less(Energia(m, 0.9f, 1f), Energia(m, 0f, 0.2f));
        }

        [Test]
        public void TodosEnRango_YConSonido()
        {
            foreach (var m in new[] { Sintetizador.Paso(3), Sintetizador.Suspenso(), Sintetizador.Taser(), Sintetizador.Disparo(), Sintetizador.Estatica(), Sintetizador.Chasquido(),
                Sintetizador.Espuma(), Sintetizador.Humo(), Sintetizador.Senuelo(), Sintetizador.Combate(), Sintetizador.Alarma(),
                Sintetizador.Golpe(), Sintetizador.Reja(), Sintetizador.Pitido(500f) })
            {
                float max = 0f;
                foreach (var s in m) { Assert.LessOrEqual(Mathf.Abs(s), 1f); max = Mathf.Max(max, Mathf.Abs(s)); }
                Assert.Greater(max, 0.3f);
            }
        }

        [Test]
        public void Suspenso_Dura8s_YCierraElBucle()
        {
            var m = Sintetizador.Suspenso();
            Assert.AreEqual(Sintetizador.Frecuencia * 8, m.Length);
            Assert.Less(Mathf.Abs(m[0] - m[m.Length - 1]), 0.05f);
        }

        [Test]
        public void SonidosDeRadio_Duracion()
        {
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.9f), Sintetizador.Estatica().Length);
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.08f), Sintetizador.Chasquido().Length);
        }

        [Test]
        public void Golpe_Dura0_18s_YDecae()
        {
            var m = Sintetizador.Golpe();
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.18f), m.Length);
            Assert.Less(Energia(m, 0.8f, 1f), Energia(m, 0f, 0.2f));
            foreach (var s in m) Assert.LessOrEqual(Mathf.Abs(s), 0.9001f);
        }

        [Test]
        public void ArmasDeJuguete_DuracionPropia()
        {
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.12f), Sintetizador.Espuma().Length);
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.6f), Sintetizador.Humo().Length);
            Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.35f), Sintetizador.Senuelo().Length);
        }

        [Test]
        public void Combate_Dura4sYCierraElBucle()
        {
            var m = Sintetizador.Combate();
            Assert.AreEqual(Sintetizador.Frecuencia * 4, m.Length);
            Assert.Less(Mathf.Abs(m[0] - m[m.Length - 1]), 0.05f);
        }

        [Test]
        public void Paso_MismaSemillaMismoSonido() => CollectionAssert.AreEqual(Sintetizador.Paso(7), Sintetizador.Paso(7));

        [Test]
        public void Pasos_CorrerSuenaMasQueAgachadoYLaCajaCasiNada()
        {
            Assert.Greater(Pasos.Volumen(Postura.DePie, true, false), Pasos.Volumen(Postura.DePie, false, false));
            Assert.Greater(Pasos.Volumen(Postura.DePie, false, false), Pasos.Volumen(Postura.Agachado, false, false));
            Assert.Less(Pasos.Volumen(Postura.Agachado, false, true), Pasos.Volumen(Postura.Arrastrado, false, false));
            Assert.Less(Pasos.Intervalo(Postura.DePie, true, false), Pasos.Intervalo(Postura.DePie, false, false));
        }

        static float Energia(float[] m, float desde, float hasta)
        {
            int a = (int)(m.Length * desde), b = (int)(m.Length * hasta);
            float e = 0f;
            for (int i = a; i < b; i++) e += m[i] * m[i];
            return e / (b - a);
        }
    }
}
