using System.Collections;
using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    public class CombatePlayTests
    {
        GameObject raiz;
        const float EntreGolpes = 0.3f;

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            Time.timeScale = 1f;
            GestorJuego.ReiniciarPartida();
            raiz = new GameObject("RaizPrueba");
            var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.transform.SetParent(raiz.transform);
            suelo.transform.localScale = new Vector3(4, 1, 4);
            raiz.AddComponent<NavMeshSurface>().BuildNavMesh();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            Time.timeScale = 1f;
            foreach (var j in Object.FindObjectsByType<Jugador>()) Object.Destroy(j.gameObject);
            foreach (var g in Object.FindObjectsByType<Guardia>()) Object.Destroy(g.gameObject);
            foreach (var e in Object.FindObjectsByType<Escondite>()) Object.Destroy(e.gameObject);
            foreach (var d in Object.FindObjectsByType<DirectorAlerta>()) Object.Destroy(d.gameObject);
            foreach (var a in Object.FindObjectsByType<DirectorAudio>()) Object.Destroy(a.gameObject);
            foreach (var b in Object.FindObjectsByType<BolaNieve>()) Object.Destroy(b.gameObject);
            foreach (var gj in Object.FindObjectsByType<GestorJuego>()) Object.Destroy(gj.gameObject);
            Object.Destroy(raiz);
            yield return null;
            GestorJuego.ReiniciarPartida();
            Time.timeScale = 1f;
        }

        /// Un gestor en Jugando para que la captura por contacto cuente de verdad.
        static GestorJuego CrearGestor() => new GameObject("GestorJuego").AddComponent<GestorJuego>();

        static Jugador CrearJugador(Vector3 pos)
        {
            var j = FabricaPersonajes.CrearJugador(pos);
            j.LeerTeclado = false;
            return j;
        }

        static bool AlertaGeneral => DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase == FaseAlerta.Alerta;

        // Combo

        [UnityTest]
        public IEnumerator Combo_DerribaGuardiaNoAlertado()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Assert.AreEqual(ResultadoGolpe.Aturdio, j.Golpear());
            yield return new WaitForSeconds(EntreGolpes);
            Assert.AreEqual(ResultadoGolpe.Aturdio, j.Golpear());
            yield return new WaitForSeconds(EntreGolpes);
            Assert.AreEqual(ResultadoGolpe.Derribo, j.Golpear());
            Assert.AreEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        [UnityTest]
        public IEnumerator Combo_Golpe_EmiteRuido4m()
        {
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var oyente = FabricaPersonajes.CrearGuardia(new Vector3(3.5f, 0f, 0f), 90f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Assert.AreEqual(EstadoGuardia.Patrullando, oyente.Estado);
            j.Golpear();
            yield return null;
            Assert.AreNotEqual(EstadoGuardia.Patrullando, oyente.Estado);
        }

        [UnityTest]
        public IEnumerator Combo_Golpe_CancelaCargaDelTaser()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1.1f), 180f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            g.Cerebro.Agredido(j.transform.position);
            yield return new WaitUntil(() => g.TaserCargando);
            // Le da la espalda en ese instante: el golpe entra y corta la carga.
            g.transform.rotation = Quaternion.identity;
            Assert.AreEqual(ResultadoGolpe.Aturdio, j.Golpear());
            Assert.IsFalse(g.TaserCargando);
            Assert.IsTrue(g.Aturdido);
            yield return null;
            Assert.IsFalse(g.TaserCargando);
        }

        [UnityTest]
        public IEnumerator Combo_SinSeguir_GuardiaQuedaAlertado()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Golpear();
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
            Assert.IsFalse(g.Aturdido);
        }

        // Bloqueo

        [UnityTest]
        public IEnumerator Bloqueo_GuardiaAlertadoDeFrente()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1.1f), 180f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            g.Cerebro.Agredido(j.transform.position);
            yield return new WaitUntil(() => g.TaserCargando);
            Assert.AreEqual(ResultadoGolpe.Bloqueado, j.Golpear());
            Assert.IsTrue(j.SinControl);
            Assert.IsTrue(g.TaserCargando, "El bloqueo no interrumpe la carga");
            Assert.AreEqual(ResultadoGolpe.Nada, j.Golpear(), "Sin control no puede volver a golpear");
            yield return new WaitForSeconds(ReglasCombate.Retroceso + 0.05f);
            Assert.IsFalse(j.SinControl);
        }

        // Sujeción

        [UnityTest]
        public IEnumerator Sujetar_PorLaEspalda_Funciona_DeFrente_No()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 180f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Assert.IsFalse(j.Sujetar());
            Assert.IsNull(j.Sujeto);
            g.transform.rotation = Quaternion.identity;
            yield return null;
            Assert.IsTrue(j.Sujetar());
            Assert.AreSame(g, j.Sujeto);
            Assert.IsTrue(j.Sujecion.Activa);
        }

        [UnityTest]
        public IEnumerator Sujetar_SoltarEYMantener_DejaInconscienteA2_5s()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Assert.IsTrue(j.Sujetar());
            yield return null;
            j.EntradaEstrangular = true;
            yield return new WaitForSeconds(2.2f);
            Assert.AreSame(g, j.Sujeto, "Todavía no");
            Assert.AreNotEqual(EstadoGuardia.Inconsciente, g.Estado);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(EstadoGuardia.Inconsciente, g.Estado);
            Assert.IsNull(j.Sujeto, "Lo suelta al quedar inconsciente");
        }

        [UnityTest]
        public IEnumerator Sujetar_SinActuar_EscapaA6s_YEmpuja()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Sujetar();
            yield return new WaitUntil(() => j.Sujeto == null);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
            Assert.IsTrue(j.SinControl);
            yield return new WaitForSeconds(ReglasCombate.TambaleoEscape + 0.05f);
            Assert.IsFalse(j.SinControl);
        }

        [UnityTest]
        public IEnumerator Sujetar_Matar_DejaMuertoQueNoDespiertaA70s()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Sujetar();
            Assert.IsTrue(j.Matar());
            Assert.IsNull(j.Sujeto);
            Assert.AreEqual(EstadoGuardia.Muerto, g.Estado);
            g.Cerebro.Actualizar(70f, false);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(EstadoGuardia.Muerto, g.Estado);
            var raizG = g.Animador.Hueso(Articulacion.Raiz);
            Assert.Less(Quaternion.Angle(BibliotecaPoses.Tendido.Rot[(int)Articulacion.Raiz], raizG.localRotation), 5f);
        }

        [UnityTest]
        public IEnumerator Sujetar_RadioOPausa_NoAvanza()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Sujetar();
            yield return null;
            j.EntradaEstrangular = true;
            yield return new WaitForSeconds(0.5f);
            float progreso = j.Sujecion.Progreso;
            Assert.Greater(progreso, 0f);
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(progreso, j.Sujecion.Progreso, 0.0001f);
            Assert.AreSame(g, j.Sujeto);
            Time.timeScale = 1f;
        }

        /// El guardia cae de espaldas: mirando a Dorian, el cuerpo queda lejos de él y no encima.
        static void AssertCaeLejos(Guardia g, Jugador j)
        {
            Vector3 aDorian = j.transform.position - g.transform.position;
            aDorian.y = 0f;
            Assert.Greater(Vector3.Dot(g.transform.forward, aDorian.normalized), 0.7f, "Cae de espaldas, alejándose de Dorian");
        }

        [UnityTest]
        public IEnumerator Matar_DesdeLaEspalda_CaeLejosDeDorian()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Sujetar();
            j.Matar();
            yield return null;
            AssertCaeLejos(g, j);
        }

        [UnityTest]
        public IEnumerator Combo_DesdeLaEspalda_CaeLejosDeDorian()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Golpear();
            yield return new WaitForSeconds(EntreGolpes);
            j.Golpear();
            yield return new WaitForSeconds(EntreGolpes);
            Assert.AreEqual(ResultadoGolpe.Derribo, j.Golpear());
            yield return null;
            AssertCaeLejos(g, j);
        }

        // Arrastre

        [UnityTest]
        public IEnumerator Arrastrar_Cuerpo_SigueADorianA0_9()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            g.Noquear();
            yield return null;
            Assert.IsTrue(j.Sujetar());
            Assert.IsTrue(j.Sujecion.ConCuerpo);
            Vector3 inicio = j.transform.position;
            float t = 0f;
            while (t < 1f)
            {
                j.Mover(new Vector2(0f, -1f), true, Time.deltaTime);
                t += Time.deltaTime;
                yield return null;
            }
            float recorrido = Vector3.Distance(inicio, j.transform.position);
            Assert.AreEqual(ReglasCombate.VelArrastre, recorrido, 0.2f);
            Assert.Less(Vector3.Distance(g.transform.position, j.transform.position), 1.2f, "El cuerpo lo sigue");
            Assert.AreEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        // Cuerpos y alerta

        [UnityTest]
        public IEnumerator CuerpoEnArbusto_NoSeDescubre()
        {
            var observador = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var dormido = FabricaPersonajes.CrearGuardia(new Vector3(-0.6f, 0f, 4f), 0f);
            var muerto = FabricaPersonajes.CrearGuardia(new Vector3(0.6f, 0f, 4f), 0f);
            FabricaPersonajes.CrearEscondite(new Vector3(0f, 0f, 4f), new Vector3(3f, 1.3f, 2f));
            yield return null;
            dormido.Noquear();
            muerto.Matar();
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(EstadoGuardia.Patrullando, observador.Estado);
            Assert.IsFalse(AlertaGeneral);
        }

        [UnityTest]
        public IEnumerator CadaverVisto_DisparaAlertaGeneral()
        {
            FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var muerto = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 4f), 0f);
            yield return null;
            muerto.Matar();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(AlertaGeneral);
        }

        [UnityTest]
        public IEnumerator InconscienteVisto_SoloInvestiga()
        {
            var observador = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var dormido = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 4f), 0f);
            yield return null;
            dormido.Noquear();
            yield return new WaitForSeconds(0.5f);
            Assert.AreNotEqual(EstadoGuardia.Patrullando, observador.Estado);
            Assert.AreNotEqual(EstadoGuardia.Alertado, observador.Estado);
            Assert.IsFalse(AlertaGeneral);
        }

        // Interrogatorio

        [UnityTest]
        public IEnumerator Interrogar_SegundaVez_YaDijo()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            g.Interrogado = true;
            yield return null;
            j.Sujetar();
            Assert.IsTrue(j.Interrogar());
            Assert.AreEqual(Guardia.LineaYaDijo, j.Interrogatorio.Texto);
            yield return new WaitUntil(() => j.Interrogatorio == null || j.Interrogatorio.Completa);
            yield return null;
            Assert.IsFalse(GestorJuego.MetaRevelada);
        }

        [UnityTest]
        public IEnumerator Interrogar_SuenaPitidos()
        {
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Sujetar();
            int antes = DirectorAudio.Instancia.PitidosEmitidos;
            j.Interrogar();
            yield return new WaitForSeconds(1f);
            Assert.GreaterOrEqual(DirectorAudio.Instancia.PitidosEmitidos - antes, 3);
        }

        [UnityTest]
        public IEnumerator Interrogar_PausaElEscape()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            j.Sujetar();
            yield return new WaitForSeconds(5f);
            Assert.IsTrue(j.Interrogar());
            yield return new WaitForSeconds(3f);
            Assert.AreSame(g, j.Sujeto, "Mientras habla no se escapa");
        }

        [UnityTest]
        public IEnumerator MetaRevelada_SeOlvidaAlVolverAlTitulo()
        {
            GestorJuego.RevelarMeta();
            Assert.IsTrue(GestorJuego.MetaRevelada);
            yield return null;
            GestorJuego.ReiniciarPartida();
            Assert.IsFalse(GestorJuego.MetaRevelada);
        }

        // Taser recogido

        [UnityTest]
        public IEnumerator TomarTaser_DeGuardiaCaido_UnaVez()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            g.Noquear();
            yield return null;
            j.Accion();
            Assert.IsFalse(g.TieneTaser);
            Assert.AreEqual(1, j.Taser.Tiros);
            Assert.IsNull(j.Sujeto, "La primera E solo toma el taser");
            j.Accion();
            Assert.AreSame(g, j.Sujeto, "La segunda E sujeta el cuerpo");
            Assert.IsTrue(j.Sujecion.ConCuerpo);
        }

        [UnityTest]
        public IEnumerator Disparar_DerribaAlPrimerGuardiaA6m_YQuedaInutil()
        {
            var caido = FabricaPersonajes.CrearGuardia(new Vector3(1f, 0f, 0f), 0f);
            var primero = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 3f), 0f);
            var segundo = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 5f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            caido.Noquear();
            Assert.IsTrue(j.TomarTaser());
            Assert.IsTrue(j.DispararTaser());
            Assert.AreEqual(EstadoGuardia.Inconsciente, primero.Estado);
            Assert.AreNotEqual(EstadoGuardia.Inconsciente, segundo.Estado, "Solo el primero que alcanza");
            Assert.AreEqual(0, j.Taser.Tiros);
            Assert.IsTrue(j.Taser.Inutilizada);
            Assert.IsFalse(j.DispararTaser());
            yield return new WaitForSeconds(ArmaRecogida.DuracionAviso + 0.1f);
            Assert.IsFalse(j.Taser.Inutilizada);
        }

        [UnityTest]
        public IEnumerator Disparar_FueraDeAlcance_GastaElTiroIgual()
        {
            var caido = FabricaPersonajes.CrearGuardia(new Vector3(1f, 0f, 0f), 0f);
            var lejos = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, ReglasCombate.AlcanceTaser + 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            caido.Noquear();
            j.TomarTaser();
            Assert.IsTrue(j.DispararTaser());
            Assert.AreNotEqual(EstadoGuardia.Inconsciente, lejos.Estado);
            Assert.AreEqual(0, j.Taser.Tiros);
            Assert.IsTrue(j.Taser.Inutilizada);
        }

        [UnityTest]
        public IEnumerator Disparar_EmiteRuido6m()
        {
            var caido = FabricaPersonajes.CrearGuardia(new Vector3(-1f, 0f, 0f), 0f);
            var oyente = FabricaPersonajes.CrearGuardia(new Vector3(5.5f, 0f, 0f), 90f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            caido.Noquear();
            j.TomarTaser();
            Assert.AreEqual(EstadoGuardia.Patrullando, oyente.Estado);
            j.DispararTaser();
            yield return null;
            Assert.AreNotEqual(EstadoGuardia.Patrullando, oyente.Estado);
        }

        [UnityTest]
        public IEnumerator SinTaser_VNoHaceNada()
        {
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 3f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Assert.IsFalse(j.DispararTaser());
            Assert.IsFalse(j.Taser.Inutilizada);
            yield return null;
            Assert.AreNotEqual(EstadoGuardia.Inconsciente, g.Estado);
        }

        [UnityTest]
        public IEnumerator TomarTaser_NoAcumula()
        {
            var a = FabricaPersonajes.CrearGuardia(new Vector3(1f, 0f, 0f), 0f);
            var b = FabricaPersonajes.CrearGuardia(new Vector3(-1f, 0f, 0f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            a.Noquear();
            b.Matar();
            Assert.IsTrue(j.TomarTaser());
            Assert.IsFalse(j.TomarTaser(), "Solo lleva uno");
            Assert.AreEqual(1, j.Taser.Tiros);
            Assert.IsTrue(a.TieneTaser != b.TieneTaser, "Solo se quitó uno");
        }

        // Taser de un cartucho, aturdimiento y vida

        /// Guardia alertado mirando a Dorian. El contacto se desactiva: estas pruebas son solo del taser.
        static Guardia CrearTirador(Vector3 pos, Vector3 objetivo)
        {
            var g = FabricaPersonajes.CrearGuardia(pos, 0f);
            g.DistCaptura = 0f;
            g.Cerebro.Agredido(objetivo);
            Vector3 hacia = objetivo - pos;
            hacia.y = 0f;
            g.transform.rotation = Quaternion.LookRotation(hacia);
            return g;
        }

        [UnityTest]
        public IEnumerator Taser_AturdeDosSegundosYMedio_YNoTerminaLaPartida()
        {
            var gj = CrearGestor();
            CrearTirador(new Vector3(0f, 0f, 3f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            yield return new WaitUntil(() => j.Aturdido);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
            Assert.AreEqual(Vida.Max - ReglasCombate.DanoTaser, j.Vida.Actual);
            float disparo = Time.time;
            while (Time.time - disparo < 2.3f)
            {
                Assert.IsTrue(j.Aturdido);
                yield return null;
            }
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(j.Aturdido);
            Assert.AreEqual(Vida.Max - ReglasCombate.DanoTaser, j.Vida.Actual);
        }

        [UnityTest]
        public IEnumerator Taser_UnSoloCartucho_NoVuelveADisparar()
        {
            var gj = CrearGestor();
            var g = CrearTirador(new Vector3(0f, 0f, 3f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            yield return new WaitUntil(() => j.Aturdido);
            Assert.IsFalse(g.TieneTaser);
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(Vida.Max - ReglasCombate.DanoTaser, j.Vida.Actual);
            Assert.IsFalse(g.TaserCargando);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
        }

        [UnityTest]
        public IEnumerator OtroGuardia_NoDisparaADorianAturdido()
        {
            var gj = CrearGestor();
            CrearTirador(new Vector3(0f, 0f, 3f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            yield return new WaitUntil(() => j.Aturdido);

            // Segundo guardia, con cartucho y en alcance: no puede cargar mientras Dorian tiembla.
            var otro = CrearTirador(new Vector3(3f, 0f, 0f), Vector3.zero);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(Vida.Max - ReglasCombate.DanoTaser, j.Vida.Actual);
            Assert.IsTrue(otro.TieneTaser);
            Assert.IsFalse(otro.TaserCargando);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
        }

        [UnityTest]
        public IEnumerator Taser_ConCaja_SaleDeLaCajaYQuedaAturdido()
        {
            var gj = CrearGestor();
            CrearTirador(new Vector3(0f, 0f, 3f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            j.TieneCaja = true;
            yield return null;
            gj.Jugar();
            Assert.IsTrue(j.PonerseCaja());
            yield return new WaitUntil(() => j.Aturdido);
            Assert.IsFalse(j.ConCaja);
            Assert.IsTrue(j.Visual.gameObject.activeSelf);
            Assert.IsFalse(j.CajaVisual.gameObject.activeSelf);
            Assert.AreEqual(Vida.Max - ReglasCombate.DanoTaser, j.Vida.Actual);
        }

        [UnityTest]
        public IEnumerator Taser_MientrasInterroga_CortaLaLineaYSueltaAlGuardia()
        {
            var gj = CrearGestor();
            var interrogado = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 0.8f), 0f);
            interrogado.DistCaptura = 0f;
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            Assert.IsTrue(j.Sujetar());
            Assert.IsTrue(j.Interrogar());
            CrearTirador(new Vector3(0f, 0f, 3f), Vector3.zero);
            yield return new WaitUntil(() => j.Aturdido);
            Assert.IsNull(j.Interrogatorio);
            Assert.IsNull(j.Sujeto);
            Assert.IsNull(j.GuardiaInterrogado);
        }

        [UnityTest]
        public IEnumerator Vida_EnCero_Encierra()
        {
            var gj = CrearGestor();
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            j.RecibirDano(Vida.Max);
            Assert.AreEqual(0, j.Vida.Actual);
            Assert.IsTrue(j.Vida.Vacia);
            Assert.AreEqual(EstadoJuego.Celda, gj.Estado);
            Assert.Greater(j.TiempoDano, 0f);
        }

        [UnityTest]
        public IEnumerator Aturdido_NoSeMueveNiActua()
        {
            // Uno detrás para poder sujetar, otro delante para poder golpear.
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 0.8f), 0f);
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, -1f), 180f);
            var j = CrearJugador(Vector3.zero);
            j.BolasNieve = Jugador.MaxBolas;
            yield return null;
            j.Aturdir(2.5f);
            Vector3 antes = j.transform.position;
            j.Mover(new Vector2(1f, 0f), true, 0.5f);
            Assert.AreEqual(antes, j.transform.position);
            Assert.IsFalse(j.Lanzar());
            Assert.IsFalse(j.Sujetar());
            Assert.AreEqual(ResultadoGolpe.Nada, j.Golpear());
            Assert.AreEqual(Jugador.MaxBolas, j.BolasNieve);
        }

        // Agarre y forcejeo

        static Guardia CrearAgresor(Vector3 pos, Vector3 objetivo)
        {
            var g = FabricaPersonajes.CrearGuardia(pos, 0f);
            g.Cerebro.Agredido(objetivo);
            Vector3 hacia = objetivo - pos;
            hacia.y = 0f;
            g.transform.rotation = Quaternion.LookRotation(hacia);
            return g;
        }

        [UnityTest]
        public IEnumerator GuardiaAlcanzaADorianAturdido_LoAgarra()
        {
            var gj = CrearGestor();
            var g = CrearAgresor(new Vector3(0f, 0f, 0.8f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            j.Aturdir(2.5f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreSame(g, j.AgarradoPor);
            Assert.IsTrue(j.Agarrado);
            Assert.IsTrue(g.Agarrando);
            Assert.IsFalse(j.Aturdido, "El forcejeo sustituye al temblor");
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
        }

        [UnityTest]
        public IEnumerator Forcejear8Veces_Suelta_YNoLoReagarraEnElActo()
        {
            var gj = CrearGestor();
            var g = CrearAgresor(new Vector3(0f, 0f, 0.8f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            j.Aturdir(2.5f);
            yield return new WaitUntil(() => j.Agarrado);
            for (int i = 0; i < Forcejeo.Pulsaciones; i++)
            {
                j.Forcejear();
                yield return null;
            }
            yield return null;
            Assert.IsFalse(j.Agarrado);
            Assert.IsFalse(j.Aturdido);
            Assert.IsFalse(g.Agarrando);
            Assert.IsTrue(g.Aturdido);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
            Assert.IsFalse(j.Agarrado);
        }

        [UnityTest]
        public IEnumerator ForcejeoFallido_VaALaCelda()
        {
            var gj = CrearGestor();
            CrearAgresor(new Vector3(0f, 0f, 0.8f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            j.Aturdir(2.5f);
            yield return new WaitUntil(() => j.Agarrado);
            // Encerrar congela Time.timeScale: esperar en tiempo real para que la prueba termine.
            yield return new WaitForSecondsRealtime(Forcejeo.Limite + 0.1f);
            Assert.AreEqual(EstadoJuego.Celda, gj.Estado);
        }

        [UnityTest]
        public IEnumerator DosGuardias_SoloUnoAgarra()
        {
            var gj = CrearGestor();
            var a = CrearAgresor(new Vector3(0.8f, 0f, 0f), Vector3.zero);
            var b = CrearAgresor(new Vector3(-0.8f, 0f, 0f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            j.Aturdir(2.5f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(a.Agarrando || b.Agarrando);
            Assert.IsFalse(a.Agarrando && b.Agarrando, "Solo un guardia agarra a la vez");
            Assert.IsNotNull(j.AgarradoPor);
        }

        [UnityTest]
        public IEnumerator TocarSinAturdir_NoTerminaLaPartida()
        {
            var gj = CrearGestor();
            CrearAgresor(new Vector3(0f, 0f, 0.5f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
            Assert.IsFalse(j.Agarrado);
            Assert.AreEqual(Vida.Max, j.Vida.Actual);
        }

        [UnityTest]
        public IEnumerator PausaDuranteElForcejeo_LoCongela()
        {
            var gj = CrearGestor();
            CrearAgresor(new Vector3(0f, 0f, 0.8f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            j.Aturdir(2.5f);
            yield return new WaitUntil(() => j.Agarrado);
            // El gestor reescribe timeScale cada frame: se apaga para simular la pausa sin cambiar su estado.
            gj.enabled = false;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(4f);
            Assert.IsTrue(j.Agarrado);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
            Time.timeScale = 1f;
            gj.enabled = true;
        }

        // Captura tras soltar: dejar ir a un guardia no es una derrota instantánea

        [UnityTest]
        public IEnumerator SoltarConQ_NoAtrapaADorianAlInstante()
        {
            var gj = CrearGestor();
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            Assert.IsTrue(j.Sujetar());
            j.Soltar();
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
        }

        [UnityTest]
        public IEnumerator Escape_NoAtrapaADorianAlInstante()
        {
            var gj = CrearGestor();
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            Assert.IsTrue(j.Sujetar());
            yield return new WaitUntil(() => j.Sujeto == null);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
        }

        [UnityTest]
        public IEnumerator ComboAbandonado_NoAtrapaADorianAlInstante()
        {
            var gj = CrearGestor();
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 0.7f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            Assert.AreEqual(ResultadoGolpe.Aturdio, j.Golpear());
            yield return new WaitForSeconds(ReglasCombate.Aturdimiento + 0.2f);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
        }

        [UnityTest]
        public IEnumerator CuerpoArrastradoQueDespierta_NoAtrapaADorianAlInstante()
        {
            var gj = CrearGestor();
            var g = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            g.Noquear(true);
            yield return null;
            Assert.IsTrue(j.Sujetar());
            g.Cerebro.Actualizar(70f, false);
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(j.Sujeto);
            Assert.AreEqual(EstadoJuego.Jugando, gj.Estado);
        }

        [UnityTest]
        public IEnumerator GuardiaDesarmado_NoUsaElTaserAlDespertar()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            g.TieneTaser = false;
            var j = CrearJugador(new Vector3(0, 0, 3f));
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(EstadoGuardia.Alertado, g.Estado, "Con taser ya estaría cargando");
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                Assert.IsFalse(g.TaserCargando, "Sin taser no carga");
                yield return null;
            }
            Assert.IsFalse(j.Aturdido);
        }

        [UnityTest]
        public IEnumerator E_ConGuardiaDeEspaldasYCuerpoConTaser_HaceLoQueDiceElAviso()
        {
            var vivo = FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 0.8f), 0f);
            var caido = FabricaPersonajes.CrearGuardia(new Vector3(1.1f, 0f, -0.3f), 0f);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            caido.Noquear(true);
            yield return null;
            Assert.AreEqual("E: Sujetar", j.AccionDisponible);
            j.Accion();
            Assert.AreSame(vivo, j.Sujeto);
            Assert.AreEqual(0, j.Taser.Tiros);
            Assert.IsTrue(caido.TieneTaser);
        }

        // Restricciones

        [UnityTest]
        public IEnumerator Sujetando_NoPuedeAgacharseNiCajaNiLanzar()
        {
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 1f), 0f);
            var j = CrearJugador(Vector3.zero);
            j.TieneCaja = true;
            j.BolasNieve = 3;
            yield return null;
            Assert.IsTrue(j.Sujetar());
            Assert.IsFalse(j.CambiarPostura(Postura.Agachado));
            Assert.IsFalse(j.CambiarPostura(Postura.Arrastrado));
            Assert.IsFalse(j.PonerseCaja());
            Assert.IsFalse(j.Lanzar());
            Assert.AreEqual(3, j.BolasNieve);
            Assert.AreEqual(Postura.DePie, j.Postura);
        }

        // Pelea del guardia sin cartucho

        static Guardia CrearPeleador(Vector3 pos, Vector3 objetivo)
        {
            var g = FabricaPersonajes.CrearGuardia(pos, 0f);
            g.TieneTaser = false;
            g.Cerebro.Agredido(objetivo);
            Vector3 hacia = objetivo - pos;
            hacia.y = 0f;
            g.transform.rotation = Quaternion.LookRotation(hacia);
            return g;
        }

        [UnityTest]
        public IEnumerator GuardiaSinCartucho_GolpeaYQuita20()
        {
            var gj = CrearGestor();
            CrearPeleador(new Vector3(0f, 0f, 1f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(Vida.Max - ReglasCombate.DanoGolpeGuardia, j.Vida.Actual);
        }

        [UnityTest]
        public IEnumerator GolpeEnElHueco_Entra()
        {
            CrearPeleador(new Vector3(0f, 0f, 1f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Guardia g = Guardia.Todos[0];
            yield return new WaitUntil(() => g.Pelea.Fase == FasePelea.Abierto);
            Assert.AreEqual(ResultadoGolpe.Aturdio, j.Golpear());
        }

        [UnityTest]
        public IEnumerator GolpeFueraDelHueco_Rebota()
        {
            CrearPeleador(new Vector3(0f, 0f, 1f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            Guardia g = Guardia.Todos[0];
            yield return new WaitUntil(() => g.Pelea.Fase == FasePelea.Cubierto);
            Assert.AreEqual(ResultadoGolpe.Bloqueado, j.Golpear());
        }

        [UnityTest]
        public IEnumerator GuardiaArmadoCerca_NoUsaLaPelea()
        {
            var gj = CrearGestor();
            var g = CrearAgresor(new Vector3(0f, 0f, 1f), Vector3.zero);
            g.DistCaptura = 0f;
            g.Alcance = 0f; // evita el taser: esta prueba solo comprueba que no usa la pelea cuerpo a cuerpo
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(Vida.Max, j.Vida.Actual);
        }

        [UnityTest]
        public IEnumerator CincoGolpes_Encierran()
        {
            var gj = CrearGestor();
            CrearPeleador(new Vector3(0f, 0f, 1f), Vector3.zero);
            var j = CrearJugador(Vector3.zero);
            yield return null;
            gj.Jugar();
            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForSeconds(1.2f);
                if (gj.Estado == EstadoJuego.Celda) break;
            }
            Assert.AreEqual(EstadoJuego.Celda, gj.Estado);
        }
    }
}
