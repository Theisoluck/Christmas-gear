using System.Collections;
using ChristmasGear.Juego;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    /// Radar de la esquina: obstáculos, guardias con su cono, Dorian y la meta.
    public class RadarPlayTests
    {
        GameObject suelo, muro, pared, rutaGo, radarGo;
        Jugador j;
        Radar radar;

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            GestorJuego.ReiniciarPartida();
            suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.transform.localScale = new Vector3(6, 1, 6);
            muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.transform.position = new Vector3(4f, 1f, 6f);
            muro.transform.localScale = new Vector3(4f, 2f, 1f);
            pared = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pared.name = "MuroRadar";
            pared.transform.position = new Vector3(2f, 1f, 8f);
            pared.transform.localScale = new Vector3(2f, 2f, 1f);
            Physics.SyncTransforms();

            j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            var ruta = (rutaGo = new GameObject("Ruta")).AddComponent<RutaGuia>();
            ruta.Puntos = new[] { new Vector3(-3f, 0f, -4f), new Vector3(-3f, 0f, 12f) };
            yield return null;
            radar = (radarGo = new GameObject("Radar")).AddComponent<Radar>();
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            foreach (var g in Object.FindObjectsByType<Guardia>()) Object.Destroy(g.gameObject);
            Object.Destroy(j.gameObject);
            Object.Destroy(suelo);
            Object.Destroy(muro);
            Object.Destroy(pared);
            Object.Destroy(rutaGo);
            Object.Destroy(radarGo);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MuestraObstaculosYFondo()
        {
            Assert.IsNotNull(radar.Textura);
            Assert.AreEqual(Radar.ColorObstaculo, radar.PixelEn(new Vector3(4f, 0f, 6f)), "El muro aparece");
            Assert.AreEqual(Radar.ColorFondo, radar.PixelEn(new Vector3(8f, 0f, -4f)), "El suelo libre es fondo");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MurosYObstaculos_SeDistinguenConBorde()
        {
            Assert.AreEqual(Radar.ColorMuro, radar.PixelEn(new Vector3(2f, 0f, 8f)), "El muro tiene color propio");
            Assert.AreEqual(Radar.BordeMuro, radar.PixelEn(new Vector3(2f, 0f, 7.51f)), "El muro queda perfilado");
            Assert.AreEqual(Radar.ColorObstaculo, radar.PixelEn(new Vector3(4f, 0f, 6f)), "El obstáculo conserva su color");
            Assert.AreEqual(Radar.BordeObstaculo, radar.PixelEn(new Vector3(4f, 0f, 5.51f)), "El obstáculo también queda perfilado");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MuestraADorian()
        {
            Assert.AreEqual(Radar.ColorJugador, radar.PixelEn(j.transform.position));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NoPintaLaRuta_SoloLaMeta()
        {
            Assert.AreEqual(Radar.ColorFondo, radar.PixelEn(new Vector3(-3f, 0f, 6f)), "Sin línea de ruta");
            Assert.AreEqual(Radar.ColorFondo, radar.PixelEn(new Vector3(-3f, 0f, -3f)), "Sin tramo recorrido");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Radar_SinInterrogar_NoMuestraMeta()
        {
            Assert.IsFalse(GestorJuego.MetaRevelada);
            Assert.AreEqual(Radar.ColorFondo, radar.PixelEn(new Vector3(-3f, 0f, 12f)), "La meta está oculta");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Interrogar_RevelaMeta_YQuedaMarcada()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            yield return null;
            Assert.IsTrue(j.Sujetar());
            Assert.IsTrue(j.Interrogar());
            Assert.AreEqual(Guardia.LineaSanta, j.Interrogatorio.Texto);
            Assert.IsFalse(GestorJuego.MetaRevelada, "Revela al terminar la línea");
            yield return new WaitUntil(() => j.Interrogatorio == null || j.Interrogatorio.Completa);
            yield return null;
            Assert.IsTrue(GestorJuego.MetaRevelada);
            Assert.IsTrue(g.Interrogado);
            j.Soltar();
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(Radar.ColorMeta, radar.PixelEn(new Vector3(-3f, 0f, 12f)), "La meta queda en el radar");
        }

        [UnityTest]
        public IEnumerator MuestraGuardiaConSuConoDeVision()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(-8f, 0f, 2f), 90f);
            yield return null;
            yield return null;
            Assert.AreEqual(Radar.ColorGuardia, radar.PixelEn(g.transform.position), "El guardia aparece");
            Assert.AreNotEqual(Radar.ColorFondo, radar.PixelEn(g.transform.position + g.transform.forward * 4f), "Su cono hacia el frente");
            Assert.AreEqual(Radar.ColorFondo, radar.PixelEn(g.transform.position - g.transform.forward * 4f), "Nada a su espalda");
        }

        [UnityTest]
        public IEnumerator SigueADorian()
        {
            j.Colocar(new Vector3(-1f, 0f, 9f), 0);
            yield return null;
            yield return null;
            Assert.AreEqual(Radar.ColorJugador, radar.PixelEn(j.transform.position));
            Assert.AreEqual(Radar.ColorObstaculo, radar.PixelEn(new Vector3(4f, 0f, 6f)), "El muro sigue en su lugar del mundo");
        }
    }
}
