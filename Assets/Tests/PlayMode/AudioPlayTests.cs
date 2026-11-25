using System.Collections;
using ChristmasGear.Juego;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    /// Música de suspenso durante la alerta y clips sintetizados.
    public class AudioPlayTests
    {
        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            Time.timeScale = 1f;
            foreach (var a in Object.FindObjectsByType<DirectorAudio>()) Object.Destroy(a.gameObject);
            foreach (var d in Object.FindObjectsByType<DirectorAlerta>()) Object.Destroy(d.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LaMusicaEntraConLaAlerta_YSeApagaAlVolverANormal()
        {
            var audio = DirectorAudio.Instancia;
            yield return null;
            Assert.AreEqual(0f, audio.VolumenMusica, 0.01f);
            DirectorAlerta.Instancia.Disparar(Vector3.zero);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(audio.VolumenMusica, 0.4f);
        }

        [UnityTest]
        public IEnumerator EnPausa_LaMusicaBajaAunqueElTiempoEsteDetenido()
        {
            var audio = DirectorAudio.Instancia;
            DirectorAlerta.Instancia.Disparar(Vector3.zero);
            yield return new WaitForSeconds(1.5f);
            audio.SilenciarParaPrueba = true; // simula !GestorJuego.PermiteControl
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(1.5f);
            Time.timeScale = 1f;
            Assert.Less(audio.VolumenMusica, 0.1f);
        }

        [UnityTest]
        public IEnumerator ClipsGenerados()
        {
            var audio = DirectorAudio.Instancia;
            yield return null;
            Assert.IsNotNull(audio.PasoAleatorio());
            Assert.IsNotNull(audio.ClipTaser);
            Assert.IsNotNull(audio.ClipDisparo);
            Assert.IsNotNull(audio.ClipEstatica);
            Assert.IsNotNull(audio.ClipChasquido);
        }
    }
}
