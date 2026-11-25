using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;

namespace ChristmasGear.Tests
{
    public class PosesTests
    {
        static readonly int NumArticulaciones = System.Enum.GetValues(typeof(Articulacion)).Length;

        [Test]
        public void Suave_LimitesYMitad()
        {
            Assert.AreEqual(0f, Suavizado.Suave(0f), 1e-5f);
            Assert.AreEqual(1f, Suavizado.Suave(1f), 1e-5f);
            Assert.AreEqual(0.5f, Suavizado.Suave(0.5f), 1e-5f);
            Assert.AreEqual(0f, Suavizado.Suave(-1f), 1e-5f);
            Assert.AreEqual(1f, Suavizado.Suave(2f), 1e-5f);
        }

        [Test]
        public void Pose_TieneUnaRotacionPorArticulacion()
        {
            Assert.AreEqual(11, NumArticulaciones);
            Assert.AreEqual(NumArticulaciones, PoseCuerpo.Neutra().Rot.Length);
        }

        [Test]
        public void Con_NoModificaLaPoseOriginal()
        {
            var a = PoseCuerpo.Neutra();
            var b = a.Con(Articulacion.Torso, new Vector3(30f, 0f, 0f));
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, a.Rot[(int)Articulacion.Torso]), 1e-3f);
            Assert.AreEqual(30f, Quaternion.Angle(Quaternion.identity, b.Rot[(int)Articulacion.Torso]), 1e-2f);
        }

        [Test]
        public void Evaluar_FueraDeRango_DaLosExtremos()
        {
            var a = PoseCuerpo.Neutra();
            var b = a.Con(Articulacion.Torso, new Vector3(40f, 0f, 0f));
            var s = new Secuencia((0.2f, a), (1f, b));
            Assert.AreEqual(0f, Quaternion.Angle(a.Rot[1], s.Evaluar(0f).Rot[1]), 1e-3f);
            Assert.AreEqual(0f, Quaternion.Angle(b.Rot[1], s.Evaluar(5f).Rot[1]), 1e-3f);
            Assert.AreEqual(1f, s.Duracion, 1e-5f);
        }

        [Test]
        public void Evaluar_AMitad_QuedaEntreAmbas()
        {
            var a = PoseCuerpo.Neutra();
            var b = a.Con(Articulacion.Torso, new Vector3(40f, 0f, 0f));
            var s = new Secuencia((0f, a), (1f, b));
            var m = s.Evaluar(0.5f).Rot[(int)Articulacion.Torso];
            Assert.AreEqual(20f, Quaternion.Angle(a.Rot[1], m), 0.5f);
            Assert.AreEqual(20f, Quaternion.Angle(b.Rot[1], m), 0.5f);
        }

        [Test]
        public void Evaluar_UsaSuavizado()
        {
            var a = PoseCuerpo.Neutra();
            var b = a.Con(Articulacion.Torso, new Vector3(40f, 0f, 0f));
            var s = new Secuencia((0f, a), (1f, b));
            float angulo = Quaternion.Angle(a.Rot[1], s.Evaluar(0.25f).Rot[1]);
            Assert.AreEqual(40f * Suavizado.Suave(0.25f), angulo, 0.5f);
        }

        [Test]
        public void Mezclar_InterpolaElDesplazamiento()
        {
            var a = PoseCuerpo.Neutra();
            var b = PoseCuerpo.Neutra();
            b.Desplazamiento = new Vector3(0f, 1f, 0f);
            Assert.AreEqual(0.25f, PoseCuerpo.Mezclar(a, b, 0.25f).Desplazamiento.y, 1e-5f);
        }

        [Test]
        public void Caer_Dura07YTerminaTendido()
        {
            Assert.AreEqual(0.7f, BibliotecaPoses.Caer.Duracion, 1e-5f);
            var fin = BibliotecaPoses.Caer.Evaluar(0.7f);
            for (int i = 0; i < NumArticulaciones; i++)
                Assert.Less(Quaternion.Angle(BibliotecaPoses.Tendido.Rot[i], fin.Rot[i]), 0.5f, ((Articulacion)i).ToString());
            Assert.Less(Vector3.Distance(BibliotecaPoses.Tendido.Desplazamiento, fin.Desplazamiento), 0.001f);
        }

        [Test]
        public void Levantarse_Dura1YTerminaNeutra()
        {
            Assert.AreEqual(1f, BibliotecaPoses.Levantarse.Duracion, 1e-5f);
            var fin = BibliotecaPoses.Levantarse.Evaluar(1f);
            for (int i = 0; i < NumArticulaciones; i++)
                Assert.Less(Quaternion.Angle(Quaternion.identity, fin.Rot[i]), 0.5f, ((Articulacion)i).ToString());
        }

        [Test]
        public void Tendido_EstaAcostado()
        {
            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, BibliotecaPoses.Tendido.Rot[(int)Articulacion.Raiz]), 1f);
        }

        [Test]
        public void CicloArrastre_AcuestaElCuerpoYLevantaLaCabeza()
        {
            var p = BibliotecaPoses.CicloArrastre(0f, 1f);
            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, p.Rot[(int)Articulacion.Raiz]), 1f);
            Assert.AreEqual(70f, Quaternion.Angle(Quaternion.identity, p.Rot[(int)Articulacion.Cabeza]), 6f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, p.Rot[(int)Articulacion.RodillaIzq]), 45f);
        }

        [Test]
        public void CicloArrastre_BrazosYPiernasSeAlternan()
        {
            var a = BibliotecaPoses.CicloArrastre(Mathf.PI * 0.5f, 1f);
            var b = BibliotecaPoses.CicloArrastre(Mathf.PI * 1.5f, 1f);
            Assert.Greater(Quaternion.Angle(a.Rot[(int)Articulacion.HombroIzq], a.Rot[(int)Articulacion.HombroDer]), 60f);
            Assert.Greater(Quaternion.Angle(a.Rot[(int)Articulacion.HombroIzq], b.Rot[(int)Articulacion.HombroIzq]), 60f);
            Assert.Greater(Quaternion.Angle(a.Rot[(int)Articulacion.CaderaIzq], b.Rot[(int)Articulacion.CaderaIzq]), 20f);
        }

        [Test]
        public void CicloArrastre_QuietoSigueBocaAbajo()
        {
            var quieto = BibliotecaPoses.CicloArrastre(Mathf.PI * 0.5f, 0f);
            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, quieto.Rot[(int)Articulacion.Raiz]), 1f);
            Assert.Less(Quaternion.Angle(quieto.Rot[(int)Articulacion.HombroIzq], quieto.Rot[(int)Articulacion.HombroDer]), 1f);
        }

        [Test]
        public void Biblioteca_SecuenciasValidas()
        {
            var todas = new[]
            {
                BibliotecaPoses.Directo, BibliotecaPoses.Cruzado, BibliotecaPoses.Patada, BibliotecaPoses.Bloqueo,
                BibliotecaPoses.Tambaleo, BibliotecaPoses.SujetarDorian, BibliotecaPoses.SujetarGuardia,
                BibliotecaPoses.Estrangular, BibliotecaPoses.EstrangularGuardia, BibliotecaPoses.Caer,
                BibliotecaPoses.Levantarse, BibliotecaPoses.DispararTaser
            };
            foreach (var s in todas)
            {
                Assert.IsNotNull(s);
                Assert.Greater(s.Duracion, 0f);
                for (float t = 0f; t <= s.Duracion; t += 0.05f)
                    Assert.AreEqual(NumArticulaciones, s.Evaluar(t).Rot.Length);
            }
            Assert.AreEqual(NumArticulaciones, BibliotecaPoses.ArrastrarDorian.Rot.Length);
        }
    }
}
