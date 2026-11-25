using System.Collections;
using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    /// Llamadas de radio: estación, una sola vez, espera durante la alerta y reaparición.
    public class RadioPlayTests
    {
        GestorJuego gestor;

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            GestorJuego.ReiniciarPartida();
            gestor = new GameObject("GestorJuego").AddComponent<GestorJuego>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            foreach (var g in Object.FindObjectsByType<GestorJuego>()) Object.Destroy(g.gameObject);
            foreach (var d in Object.FindObjectsByType<DirectorAlerta>()) Object.Destroy(d.gameObject);
            foreach (var a in Object.FindObjectsByType<DirectorAudio>()) Object.Destroy(a.gameObject);
            foreach (var r in Object.FindObjectsByType<DisparadorRadio>()) Object.Destroy(r.gameObject);
            foreach (var j in Object.FindObjectsByType<Jugador>()) Object.Destroy(j.gameObject);
            yield return null;
            GestorJuego.ReiniciarPartida();
            Time.timeScale = 1f;
        }

        static DisparadorRadio Radio(string nombre, float frec)
        {
            var r = new GameObject("Radio" + nombre).AddComponent<DisparadorRadio>();
            r.Estacion = "EST. " + nombre;
            r.Frecuencia = frec;
            r.Lineas = new[] { "Sebastian|Hola.", "Dorian|Voy." };
            return r;
        }

        [UnityTest]
        public IEnumerator Llamada_AbreConSuEstacionYFrecuencia()
        {
            gestor.Jugar();
            gestor.MostrarRadio(Radio("A", 121.45f));
            Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
            Assert.AreEqual("EST. A", gestor.Llamada.Estacion);
            Assert.AreEqual(121.45f, gestor.Llamada.Frecuencia, 0.001f);
            Assert.AreEqual(LlamadaRadio.DialMin, gestor.Llamada.FrecuenciaDial, 0.01f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AlTerminar_VuelveAJugar_YNoSeRepite()
        {
            gestor.Jugar();
            var r = Radio("B", 124.85f);
            gestor.MostrarRadio(r);
            for (int i = 0; i < 5; i++) gestor.AvanzarRadio();
            yield return null;
            Assert.AreEqual(EstadoJuego.Jugando, gestor.Estado);
            gestor.MostrarRadio(r);
            yield return null;
            Assert.AreEqual(EstadoJuego.Jugando, gestor.Estado);
        }

        [UnityTest]
        public IEnumerator LaSiguienteLlamada_SintonizaDesdeLaAnterior()
        {
            gestor.Jugar();
            gestor.MostrarRadio(Radio("C", 121.45f));
            for (int i = 0; i < 5; i++) gestor.AvanzarRadio();
            gestor.MostrarRadio(Radio("D", 124.85f));
            Assert.AreEqual(121.45f, gestor.Llamada.FrecuenciaDial, 0.01f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DuranteLaAlerta_EsperaYSeAbreAlTerminar()
        {
            gestor.Jugar();
            DirectorAlerta.Instancia.Disparar(Vector3.zero);
            gestor.MostrarRadio(Radio("E", 127.3f));
            yield return null;
            Assert.AreEqual(EstadoJuego.Jugando, gestor.Estado);
            Assert.AreEqual("RadioE", GestorJuego.RadioPendiente);
            Object.Destroy(DirectorAlerta.Instancia.gameObject);
            yield return null;
            yield return null;
            Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
            Assert.IsNull(GestorJuego.RadioPendiente);
        }

        [UnityTest]
        public IEnumerator Pendiente_SobreviveALaReaparicion()
        {
            gestor.Jugar();
            DirectorAlerta.Instancia.Disparar(Vector3.zero);
            gestor.MostrarRadio(Radio("F", 130.05f));
            yield return null;
            Object.Destroy(gestor.gameObject);
            Object.Destroy(DirectorAlerta.Instancia.gameObject);
            yield return null;
            gestor = new GameObject("GestorJuego").AddComponent<GestorJuego>(); // como tras recargar la escena
            yield return null;
            yield return null;
            Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
            Assert.AreEqual("EST. F", gestor.Llamada.Estacion);
        }

        [UnityTest]
        public IEnumerator VolverAlTitulo_OlvidaLasLlamadas()
        {
            gestor.Jugar();
            var r = Radio("G", 121.45f);
            gestor.MostrarRadio(r);
            for (int i = 0; i < 5; i++) gestor.AvanzarRadio();
            GestorJuego.ReiniciarPartida();
            Assert.IsNull(GestorJuego.RadioPendiente);
            gestor.MostrarRadio(r);
            Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
            Assert.AreEqual(LlamadaRadio.DialMin, gestor.Llamada.FrecuenciaDial, 0.01f);
            yield return null;
        }
    
        static DisparadorRadio RadioLarga(string nombre)
        {
            var r = Radio(nombre, 121.45f);
            r.Lineas = new[] { "Sebastian|Dorian, escucha con mucha atencion lo que te voy a decir ahora.", "Dorian|Entendido." };
            return r;
        }

        IEnumerator EsperarReal(float segundos)
        {
            float fin = Time.realtimeSinceStartup + segundos;
            while (Time.realtimeSinceStartup < fin) yield return null;
        }

        [UnityTest]
        public IEnumerator Radio_SuenanPitidosMientrasEscribe()
        {
            gestor.Jugar();
            gestor.MostrarRadio(RadioLarga("P1"));
            gestor.AvanzarRadio();
            int antes = DirectorAudio.Instancia.PitidosEmitidos;
            float fin = Time.realtimeSinceStartup + 2f;
            while (gestor.Llamada.LetrasVisibles < 20 && Time.realtimeSinceStartup < fin) yield return null;
            Assert.GreaterOrEqual(DirectorAudio.Instancia.PitidosEmitidos - antes, 3);
        }

        [UnityTest]
        public IEnumerator Radio_CompletarLinea_CortaLaVoz()
        {
            gestor.Jugar();
            gestor.MostrarRadio(RadioLarga("P2"));
            gestor.AvanzarRadio();
            yield return EsperarReal(0.2f);
            gestor.AvanzarRadio();
            Assert.IsFalse(DirectorAudio.Instancia.VozSonando);
        }

        [UnityTest]
        public IEnumerator Radio_LineaCompleta_NoSiguePitando()
        {
            gestor.Jugar();
            gestor.MostrarRadio(RadioLarga("P3"));
            gestor.AvanzarRadio();
            gestor.AvanzarRadio();
            Assert.IsTrue(gestor.Llamada.LineaCompleta);
            yield return null;
            int n = DirectorAudio.Instancia.PitidosEmitidos;
            yield return EsperarReal(0.3f);
            Assert.AreEqual(n, DirectorAudio.Instancia.PitidosEmitidos);
        }
    }
}
