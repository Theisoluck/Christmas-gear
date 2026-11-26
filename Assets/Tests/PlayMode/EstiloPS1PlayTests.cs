using System.Collections;
using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    public class EstiloPS1PlayTests
    {
        [UnityTest]
        public IEnumerator TodoElElenco_UsaLaMismaCabezaYMaterialesPS1()
        {
            var j = FabricaPersonajes.CrearJugador(new Vector3(0f, 0f, 0f));
            j.LeerTeclado = false;
            var g = FabricaPersonajes.CrearGuardia(new Vector3(3f, 0f, 0f), 0f);
            var p = FabricaPersonajes.CrearPreso(new Vector3(6f, 0f, 0f), 0f, Color.gray);
            yield return null;

            foreach (var actor in new GameObject[] { j.gameObject, g.gameObject, p })
            {
                var rostro = actor.transform.Find("Visual/Modelo/Cuerpo/Cabeza/RostroPS1");
                Assert.IsNotNull(rostro, actor.name + " lleva la cabeza PS1");
                var mf = rostro.GetComponent<MeshFilter>();
                var mr = rostro.GetComponent<MeshRenderer>();
                Assert.IsNotNull(mf);
                Assert.IsNotNull(mr);
                Assert.Less(mf.sharedMesh.triangles.Length / 3, 200, actor.name);
                Assert.GreaterOrEqual(mr.sharedMaterials.Length, 3, actor.name);
                foreach (var m in mr.sharedMaterials)
                    Assert.IsTrue(EstiloPS1.EsValido(m), actor.name + " usa materiales del perfil PS1");
            }

            Object.Destroy(j.gameObject);
            Object.Destroy(g.gameObject);
            Object.Destroy(p);
        }

        [UnityTest]
        public IEnumerator Animador_CuantizaTodasLasArticulaciones()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            yield return null;
            for (int i = 0; i < 12; i++)
            {
                g.transform.position += Vector3.forward * 1.5f * Time.deltaTime;
                yield return null;
            }

            var anim = g.GetComponent<AnimadorPiezas>();
            foreach (Articulacion a in System.Enum.GetValues(typeof(Articulacion)))
            {
                var e = anim.Hueso(a).localEulerAngles;
                MultiploDeCinco(e.x, a + " X");
                MultiploDeCinco(e.y, a + " Y");
                MultiploDeCinco(e.z, a + " Z");
            }
            Object.Destroy(g.gameObject);
        }

        static void MultiploDeCinco(float angulo, string mensaje)
        {
            float objetivo = Mathf.Repeat(Mathf.Round(angulo / 5f) * 5f, 360f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(angulo, objetivo)), Is.LessThan(0.05f), mensaje);
        }
    }
}
