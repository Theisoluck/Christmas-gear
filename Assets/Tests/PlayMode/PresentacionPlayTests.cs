using System.Collections;
using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChristmasGear.Tests
{
    /// Altura de Dorian, animación por piezas y cámara que lo sigue desde arriba.
    public class PresentacionPlayTests
    {
        GameObject suelo;

        [UnitySetUp]
        public IEnumerator Preparar()
        {
            suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.transform.localScale = new Vector3(6, 1, 6);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Limpiar()
        {
            foreach (var j in Object.FindObjectsByType<Jugador>()) Object.Destroy(j.gameObject);
            foreach (var g in Object.FindObjectsByType<Guardia>()) Object.Destroy(g.gameObject);
            foreach (var c in Object.FindObjectsByType<DirectorCamara>()) Object.Destroy(c.gameObject);
            Object.Destroy(suelo);
            yield return null;
        }

        static float AlturaVisual(GameObject go)
        {
            float max = float.MinValue;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) max = Mathf.Max(max, r.bounds.max.y);
            return max - go.transform.position.y;
        }

        static float Giro(Transform t)
        {
            float x = t.localEulerAngles.x;
            return Mathf.Abs(x > 180f ? x - 360f : x);
        }

        [UnityTest]
        public IEnumerator Dorian_EsMasAlto()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            yield return null;
            Assert.GreaterOrEqual(j.GetComponent<CharacterController>().height, 1.3f);
            Assert.GreaterOrEqual(AlturaVisual(j.gameObject), 1.3f);
            Assert.Less(AlturaVisual(j.gameObject), 1.6f, "Sigue siendo más bajo que un guardia");
        }

        [UnityTest]
        public IEnumerator DorianCaminando_MueveLasPiernas()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            var anim = j.GetComponent<AnimadorPiezas>();
            Assert.IsNotNull(anim);
            yield return null;
            float maxGiro = 0f;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                j.Mover(new Vector2(0f, 1f), false, Time.deltaTime);
                yield return null;
                maxGiro = Mathf.Max(maxGiro, Giro(anim.PiernaIzq), Giro(anim.BrazoDer));
            }
            Assert.Greater(maxGiro, 10f);
        }

        [UnityTest]
        public IEnumerator DorianQuieto_VuelveAPosturaNeutra()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            var anim = j.GetComponent<AnimadorPiezas>();
            yield return null;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { j.Mover(new Vector2(0f, 1f), false, Time.deltaTime); yield return null; }
            yield return new WaitForSeconds(0.8f);
            Assert.Less(Giro(anim.PiernaIzq), 3f);
        }

        [UnityTest]
        public IEnumerator GuardiaCaminando_MueveLasPiernas()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            var anim = g.GetComponent<AnimadorPiezas>();
            Assert.IsNotNull(anim);
            yield return null;
            float maxGiro = 0f;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                g.transform.position += Vector3.forward * 1.6f * Time.deltaTime;
                yield return null;
                maxGiro = Mathf.Max(maxGiro, Giro(anim.PiernaDer));
            }
            Assert.Greater(maxGiro, 10f);
        }

        [UnityTest]
        public IEnumerator Camara_SigueADorianDesdeArriba()
        {
            var j = FabricaPersonajes.CrearJugador(new Vector3(3f, 0f, 4f));
            j.LeerTeclado = false;
            var cam = new GameObject("Camara").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<DirectorCamara>();
            yield return null;
            yield return null;

            Vector3 rel = cam.transform.position - j.transform.position;
            Assert.Greater(rel.y, 6f, "La cámara está por encima");
            Assert.Less(rel.z, 0f, "La cámara está detrás de Dorian");
            float pitch = cam.transform.eulerAngles.x;
            Assert.That(pitch, Is.InRange(45f, 75f), "Mira hacia abajo");
            Assert.AreEqual(0f, Mathf.DeltaAngle(cam.transform.eulerAngles.y, 0f), 1f, "Ángulo fijo, no gira con Dorian");

            j.Colocar(new Vector3(3f, 0f, 20f), 0);
            yield return new WaitForSeconds(1.5f);
            Vector3 rel2 = cam.transform.position - j.transform.position;
            Assert.AreEqual(rel.z, rel2.z, 1.5f, "La cámara siguió a Dorian");
        }

        static bool Transparente(Renderer r) => r.sharedMaterial.renderQueue >= 3000 && r.sharedMaterial.color.a < 0.9f;

        [UnityTest]
        public IEnumerator Camara_TransparentaLaParedQueTapaADorian()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            var muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.transform.position = new Vector3(0f, 3f, -1f);
            muro.transform.localScale = new Vector3(6f, 6f, 0.4f);
            var r = muro.GetComponent<Renderer>();
            var original = r.sharedMaterial;
            var cam = new GameObject("Camara").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<DirectorCamara>();
            yield return null;
            yield return null;
            Assert.IsTrue(Transparente(r), "El muro que tapa se ve semitransparente");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, r.shadowCastingMode, "Conserva su sombra");

            j.Colocar(new Vector3(20f, 0f, 0f), 0);
            yield return new WaitForSeconds(1.5f);
            Assert.AreSame(original, r.sharedMaterial, "Vuelve a su material cuando ya no tapa");
            Object.Destroy(muro);
        }

        [UnityTest]
        public IEnumerator Camara_TransparentaElTechoSobreDorian()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            // Techo alto y angosto en profundidad: la línea de la cámara pasa por delante, solo cubre a Dorian desde arriba.
            var techo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            techo.transform.position = new Vector3(0f, 4f, 0.5f);
            techo.transform.localScale = new Vector3(4f, 0.4f, 2f);
            var r = techo.GetComponent<Renderer>();
            var cam = new GameObject("Camara").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<DirectorCamara>();
            yield return null;
            yield return null;
            Assert.IsTrue(Transparente(r), "Lo que está encima de Dorian se transparenta");

            var poste = GameObject.CreatePrimitive(PrimitiveType.Cube);
            poste.transform.position = new Vector3(3f, 0.3f, 3f);
            poste.transform.localScale = new Vector3(0.3f, 0.6f, 0.3f);
            yield return null;
            Assert.IsFalse(Transparente(poste.GetComponent<Renderer>()), "Lo bajo y que no tapa se queda opaco");
            Object.Destroy(techo);
            Object.Destroy(poste);
        }
    }
}
