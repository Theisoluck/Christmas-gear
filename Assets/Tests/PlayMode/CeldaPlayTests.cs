using System.Collections;
using ChristmasGear.Juego;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    public class CeldaPlayTests
    {
        GestorJuego gestor;

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            Time.timeScale = 1f;
            GestorJuego.ReiniciarPartida();
            gestor = new GameObject("GestorJuego").AddComponent<GestorJuego>();
            yield return null;
            gestor.Jugar();
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            foreach (var g in Object.FindObjectsByType<GestorJuego>()) Object.Destroy(g.gameObject);
            foreach (var c in Object.FindObjectsByType<Celda>()) Object.Destroy(c.gameObject);
            foreach (var j in Object.FindObjectsByType<Jugador>()) Object.Destroy(j.gameObject);
            foreach (var d in Object.FindObjectsByType<DirectorAlerta>()) Object.Destroy(d.gameObject);
            foreach (var a in Object.FindObjectsByType<DirectorAudio>()) Object.Destroy(a.gameObject);
            yield return null;
            GestorJuego.ReiniciarPartida();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Encerrar_PasaACelda_YA3sAMisionFallida()
        {
            GestorJuego.Encerrar();
            Assert.AreEqual(EstadoJuego.Celda, gestor.Estado);
            yield return new WaitForSecondsRealtime(GestorJuego.DuracionCelda + 0.1f);
            Assert.AreEqual(EstadoJuego.MisionFallida, gestor.Estado);
        }

        [UnityTest]
        public IEnumerator Encerrar_DosVeces_NoReiniciaLaSecuencia()
        {
            GestorJuego.Encerrar();
            yield return new WaitForSecondsRealtime(1f);
            GestorJuego.Encerrar();
            yield return new WaitForSecondsRealtime(GestorJuego.DuracionCelda - 1f + 0.1f);
            Assert.AreEqual(EstadoJuego.MisionFallida, gestor.Estado);
        }

        [UnityTest]
        public IEnumerator Celda_CongelaElJuego()
        {
            Assert.IsTrue(GestorJuego.PermiteControl);
            GestorJuego.Encerrar();
            yield return null;
            Assert.IsFalse(GestorJuego.PermiteControl);
        }
    }
}
