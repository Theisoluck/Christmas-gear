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
            foreach (var m in Object.FindObjectsByType<MontonRegalos>()) Object.Destroy(m.gameObject);
            foreach (var a in Object.FindObjectsByType<DirectorAudio>()) Object.Destroy(a.gameObject);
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
            FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.5f, 2));
            var j = CrearJugador(new Vector3(0, 0, 3f));
            yield return null;
            Assert.IsTrue(j.Escondido);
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
            FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 5f), new Vector3(2, 1.5f, 2));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
            j.Colocar(new Vector3(0, 0, 5f), 0);
            yield return null;
            Assert.IsTrue(j.Escondido);
            Assert.IsFalse(j.EscondidoEfectivo);
        }

        [UnityTest]
        public IEnumerator SujetarPorLaEspaldaYEstrangular_DejaInconscienteAlGuardia()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, -1f));
            yield return null;
            Assert.IsTrue(j.Sujetar());
            j.EntradaEstrangular = true;
            yield return new WaitForSeconds(Sujecion.TiempoEstrangular + 0.2f);
            Assert.AreEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        [UnityTest]
        public IEnumerator SujetarDeFrente_NoFunciona()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 180f);
            var j = CrearJugador(new Vector3(0, 0, -1f));
            yield return null;
            Assert.IsFalse(j.Sujetar());
            Assert.AreNotEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        [UnityTest]
        public IEnumerator VistazoBreveAlEsconderse_NoAnulaElEscondite()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 9f));
            FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 11f), new Vector3(2, 1.5f, 2));
            yield return null;
            yield return null;
            Assert.IsTrue(g.ViendoJugador);
            Assert.Less(g.Sospecha, CerebroGuardia.UmbralSospecha);
            j.Colocar(new Vector3(0, 0, 11f), 0);
            yield return null;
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

        [UnityTest]
        public IEnumerator EntrarAlArbusto_SeEscondeSinTecla_YSalirLoDescubre()
        {
            FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.3f, 2));
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Assert.IsFalse(j.Escondido);
            j.Colocar(new Vector3(0, 0, 3f), 0);
            yield return null;
            Assert.IsTrue(j.Escondido);
            j.Colocar(new Vector3(0, 0, 6f), 0);
            yield return null;
            Assert.IsFalse(j.Escondido);
        }

        [UnityTest]
        public IEnumerator DentroDelArbusto_PuedeMoverse()
        {
            FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.3f, 2));
            var j = CrearJugador(new Vector3(0, 0, 2.5f));
            yield return null;
            Vector3 antes = j.transform.position;
            for (int i = 0; i < 5; i++) { j.Mover(new Vector2(0, 1), false, 0.05f); yield return null; }
            Assert.IsTrue(j.Escondido);
            Assert.Greater(j.transform.position.z, antes.z + 0.1f);
        }

        [UnityTest]
        public IEnumerator JuntoAUnMonton_TomaUnaCaja()
        {
            FabricaPersonajes.CrearMontonRegalos(new Vector3(0, 0, 0.5f));
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Assert.IsTrue(j.TomarCaja());
            Assert.IsTrue(j.TieneCaja);
            Assert.IsFalse(j.TomarCaja(), "Solo lleva una");
        }

        [UnityTest]
        public IEnumerator CajaQuietaFrenteAlGuardia_NoLoDescubre()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 4f));
            j.TieneCaja = true;
            Assert.IsTrue(j.PonerseCaja());
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(g.ViendoJugador);
            Assert.AreEqual(EstadoGuardia.Patrullando, g.Estado);
        }

        [UnityTest]
        public IEnumerator PonerseLaCajaArrastrado_PasaAAgachado()
        {
            var j = CrearJugador(Vector3.zero);
            j.ForzarPostura(Postura.Arrastrado);
            j.TieneCaja = true;
            yield return null;
            Assert.IsTrue(j.PonerseCaja());
            Assert.AreEqual(Postura.Agachado, j.Postura);
        }

        [UnityTest]
        public IEnumerator GuardiaAlertadoA3m_UsaElTaser()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 3f));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
            yield return new WaitForSeconds(1.2f);
            // Si el guardia lo alcanza, el aturdimiento pasa a forcejeo: ambos estados prueban que el taser acertó.
            Assert.IsTrue(j.Aturdido || j.Agarrado);
            Assert.AreEqual(Vida.Max - ReglasCombate.DanoTaser, j.Vida.Actual);
            Assert.IsFalse(g.TieneTaser, "El guardia gastó su único cartucho");
        }

        [UnityTest]
        public IEnumerator RomperLaLineaDeVision_HaceFallarElTaser()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 3f));
            yield return new WaitUntil(() => g.TaserCargando);
            j.Colocar(new Vector3(0, 0, -12f), 0);
            yield return new WaitForSeconds(0.9f);
            Assert.IsFalse(j.Aturdido);
        }

        [UnityTest]
        public IEnumerator EscondidoDeVerdad_NoRecibeTaser()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 180f);
            FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.3f, 2));
            var j = CrearJugador(new Vector3(0, 0, 3f));
            yield return null;
            // Alertado sin haberlo visto entrar: va hacia el arbusto pero no debe cargar el taser.
            g.Cerebro.Agredido(j.transform.position);
            g.transform.rotation = Quaternion.identity;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
                Assert.IsFalse(g.TaserCargando);
                yield return null;
            }
            Assert.IsTrue(j.EscondidoEfectivo);
            Assert.IsFalse(j.Aturdido);
        }

        [UnityTest]
        public IEnumerator NoquearAMitadDeLaCarga_CancelaElTaser()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var j = CrearJugador(new Vector3(0, 0, 3f));
            yield return new WaitUntil(() => g.TaserCargando);
            g.Cerebro.FinAlerta();
            g.Noquear();
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(g.TaserCargando);
            Assert.IsFalse(j.Aturdido);
        }

        [UnityTest]
        public IEnumerator Noquear_CaeEnVariosCuadros()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            yield return null;
            var raiz = g.Animador.Hueso(Articulacion.Raiz);
            g.Noquear();
            yield return null;
            Assert.Less(Quaternion.Angle(Quaternion.identity, raiz.localRotation), 30f, "No se acuesta de golpe");
            yield return new WaitForSeconds(0.8f);
            Assert.Less(Quaternion.Angle(BibliotecaPoses.Tendido.Rot[(int)Articulacion.Raiz], raiz.localRotation), 5f);
            Assert.AreEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        [UnityTest]
        public IEnumerator Despertar_SeLevantaAnimado()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            yield return null;
            var raiz = g.Animador.Hueso(Articulacion.Raiz);
            g.Noquear();
            yield return new WaitForSeconds(0.8f);
            g.Cerebro.Actualizar(CerebroGuardia.TiempoInconsciente + 1f, false);
            yield return null;
            Assert.AreNotEqual(EstadoGuardia.Inconsciente, g.Estado);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, raiz.localRotation), 45f, "Se levanta poco a poco");
            yield return new WaitForSeconds(1.2f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, raiz.localRotation), 5f);
        }
    }
}
