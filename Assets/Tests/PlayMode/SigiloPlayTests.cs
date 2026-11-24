using System.Collections;
using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    public class SigiloPlayTests
    {
        GameObject raiz;

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            raiz = new GameObject("RaizPrueba");
            var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.transform.SetParent(raiz.transform);
            suelo.transform.localScale = new Vector3(4, 1, 4);
            var superficie = raiz.AddComponent<NavMeshSurface>();
            superficie.BuildNavMesh();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            foreach (var j in Object.FindObjectsByType<Jugador>()) Object.Destroy(j.gameObject);
            foreach (var g in Object.FindObjectsByType<Guardia>()) Object.Destroy(g.gameObject);
            foreach (var e in Object.FindObjectsByType<Escondite>()) Object.Destroy(e.gameObject);
            foreach (var d in Object.FindObjectsByType<DirectorAlerta>()) Object.Destroy(d.gameObject);
            Object.Destroy(raiz);
            yield return null;
        }

        static Jugador CrearJugador(Vector3 pos)
        {
            var j = FabricaPersonajes.CrearJugador(pos);
            j.LeerTeclado = false;
            return j;
        }

        [UnityTest]
        public IEnumerator JugadorVisibleEnfrente_ElGuardiaSeAlerta()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            CrearJugador(new Vector3(0, 0, 3f));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
        }

        [UnityTest]
        public IEnumerator JugadorEscondidoSinSerVisto_ElGuardiaNoLoVe()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 180f);
            var j = CrearJugador(new Vector3(0, 0, 3f));
            var e = FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.5f, 2));
            yield return null;
            Assert.IsTrue(j.Esconderse(e));
            g.transform.rotation = Quaternion.identity;
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(j.EscondidoEfectivo);
            Assert.AreNotEqual(EstadoGuardia.Alertado, g.Estado);
            Assert.AreNotEqual(EstadoGuardia.Sospechando, g.Estado);
        }

        [UnityTest]
        public IEnumerator EsconderseFrenteAUnGuardiaAlertado_NoSirve()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 3f));
            var e = FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.5f, 2));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
            j.Esconderse(e);
            Assert.IsFalse(j.EscondidoEfectivo);
        }

        [UnityTest]
        public IEnumerator GolpePorLaEspalda_DejaInconscienteAlGuardia()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, -1f));
            yield return null;
            Assert.IsTrue(j.IntentarGolpe());
            Assert.AreEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        [UnityTest]
        public IEnumerator GolpeDeFrente_NoFunciona()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 180f);
            var j = CrearJugador(new Vector3(0, 0, -1f));
            yield return null;
            Assert.IsFalse(j.IntentarGolpe());
            Assert.AreNotEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        [UnityTest]
        public IEnumerator VistazoBreveAlEsconderse_NoAnulaElEscondite()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 9f));
            var e = FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 9f), new Vector3(2, 1.5f, 2));
            yield return null;
            yield return null;
            Assert.IsTrue(g.ViendoJugador);
            Assert.Less(g.Sospecha, CerebroGuardia.UmbralSospecha);
            j.Esconderse(e);
            Assert.IsTrue(j.EscondidoEfectivo);
        }

        [UnityTest]
        public IEnumerator AgachadoDetrasDeUnArbusto_ElGuardiaNoLoVe()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.3f, 2));
            var j = CrearJugador(new Vector3(0, 0, 4.6f));
            j.ForzarPostura(Postura.Agachado);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(g.ViendoJugador);
            Assert.AreEqual(EstadoGuardia.Patrullando, g.Estado);
        }

        [UnityTest]
        public IEnumerator JugadorArrastradoLejos_NoLoDetecta()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 6f));
            j.ForzarPostura(Postura.Arrastrado);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(EstadoGuardia.Patrullando, g.Estado);
        }
    }
}
