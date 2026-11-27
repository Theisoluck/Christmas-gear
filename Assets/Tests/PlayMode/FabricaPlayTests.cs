using System.Collections;
using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    /// Integración de la fábrica sin depender de que la escena esté cargada en el Test Runner.
    public class FabricaPlayTests
    {
        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            foreach (var a in Object.FindObjectsByType<DirectorAudio>()) Object.Destroy(a.gameObject);
            foreach (var c in Object.FindObjectsByType<ControlMisionFabrica>()) Object.Destroy(c.gameObject);
            foreach (var j in Object.FindObjectsByType<Jugador>()) Object.Destroy(j.gameObject);
            foreach (var j in Object.FindObjectsByType<JefeGigante>()) Object.Destroy(j.gameObject);
            foreach (var p in Object.FindObjectsByType<ProyectilFabrica>()) Object.Destroy(p.gameObject);
            foreach (var s in Object.FindObjectsByType<SensorNieveAcceso>()) Object.Destroy(s.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Puzle_AvisaLaTeclaFAlMirarAlLector()
        {
            var jugador = FabricaPersonajes.CrearJugador(new Vector3(0f, 0f, 27f));
            var lector = new GameObject("LectorPrueba");
            lector.transform.position = new Vector3(0f, 1.5f, 34.5f);
            lector.AddComponent<BoxCollider>();
            lector.AddComponent<SensorNieveAcceso>();
            jugador.Colocar(new Vector3(0f, 0f, 27f), 3);
            yield return null;

            Assert.That(jugador.AccionDisponible, Does.Contain("LANZAR"));
        }

        [UnityTest]
        public IEnumerator Arsenal_RecogeSeleccionaYDispara()
        {
            var jugador = FabricaPersonajes.CrearJugador(Vector3.zero);
            yield return null;

            jugador.RecogerArma(TipoArma.Espuma, 4);
            jugador.RecogerArma(TipoArma.Rifle, 5);
            Assert.IsTrue(jugador.Armas.Seleccionar(TipoArma.Rifle));
            int antes = jugador.Armas.Municiones[(int)TipoArma.Rifle].Actual;
            Assert.IsTrue(jugador.Armas.Disparar(jugador.Centro, Vector3.forward, null));
            Assert.AreEqual(antes - 1, jugador.Armas.Municiones[(int)TipoArma.Rifle].Actual);
            Assert.Greater(Object.FindObjectsByType<ProyectilFabrica>().Length, 0);
        }

        [UnityTest]
        public IEnumerator Jefe_SeDesestabilizaYRecibeContraataque()
        {
            var go = new GameObject("JefePrueba");
            var jefe = go.AddComponent<JefeGigante>();
            yield return null;

            int vida = jefe.Cerebro.Vida.Actual;
            Assert.IsFalse(jefe.RecibirImpacto(ArmaDatos.De(TipoArma.Rifle).Impacto));
            Assert.IsFalse(jefe.RecibirImpacto(ArmaDatos.De(TipoArma.Rifle).Impacto));
            Assert.IsTrue(jefe.RecibirImpacto(ArmaDatos.De(TipoArma.Rifle).Impacto));
            Assert.IsTrue(jefe.VentanaAbierta);
            Assert.IsTrue(jefe.Contraatacar());
            Assert.AreEqual(vida - 1, jefe.Cerebro.Vida.Actual);
            Assert.IsFalse(jefe.VentanaAbierta);
        }

        [UnityTest]
        public IEnumerator Jefe_EnlazaLaRaizAunqueElFBXLaRenombre()
        {
            var go = new GameObject("JefePivotes");
            var visual = new GameObject("JefeGigante").transform;
            visual.SetParent(go.transform, false);
            foreach (var nombre in new[] { "Torso", "Cabeza", "HombroIzq", "HombroDer", "PiernaIzq", "PiernaDer" })
            {
                var hijo = new GameObject(nombre).transform;
                hijo.SetParent(visual, false);
            }
            var jefe = go.AddComponent<JefeGigante>();
            jefe.AsignarVisual(visual);
            yield return null;

            Assert.AreSame(visual, jefe.Animador.Raiz);
            Assert.IsNotNull(jefe.Animador.Torso);
            Assert.IsNotNull(jefe.Animador.Cabeza);
            Assert.IsNotNull(jefe.Animador.HombroIzq);
            Assert.IsNotNull(jefe.Animador.HombroDer);
            Assert.IsNotNull(jefe.Animador.PiernaIzq);
            Assert.IsNotNull(jefe.Animador.PiernaDer);
        }

        [UnityTest]
        public IEnumerator Escape_AlarmaBloqueaYPanelAbreLaCompuerta()
        {
            var controlGo = new GameObject("ControlPrueba");
            var control = controlGo.AddComponent<ControlMisionFabrica>();
            yield return null;

            control.AbrirAcceso();
            control.Avanzar(EtapaFabrica.Acceso);
            control.Avanzar(EtapaFabrica.Infiltracion);
            control.Avanzar(EtapaFabrica.Almacen);
            Assert.IsTrue(control.DerrotarJefe());
            Assert.IsTrue(control.Mision.SalidaBloqueada);

            var puertaGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var puerta = puertaGo.AddComponent<CompuertaEmergencia>();
            yield return null;
            Assert.IsTrue(puerta.GetComponent<Collider>().enabled);

            Assert.IsTrue(control.AbrirSalida());
            puerta.Abrir();
            Assert.IsFalse(puerta.GetComponent<Collider>().enabled);
            Assert.IsTrue(control.Completar());
        }
    }
}
