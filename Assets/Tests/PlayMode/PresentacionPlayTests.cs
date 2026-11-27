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
            foreach (var z in Object.FindObjectsByType<ZonaCamara>()) Object.Destroy(z.gameObject);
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
        public IEnumerator Guardia_TieneTodasLasArticulaciones()
        {
            var anim = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f).GetComponent<AnimadorPiezas>();
            yield return null;
            foreach (Articulacion a in System.Enum.GetValues(typeof(Articulacion)))
                Assert.IsNotNull(anim.Hueso(a), a.ToString());
        }

        [UnityTest]
        public IEnumerator Dorian_TieneTodasLasArticulaciones()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            var anim = j.GetComponent<AnimadorPiezas>();
            yield return null;
            foreach (Articulacion a in System.Enum.GetValues(typeof(Articulacion)))
                Assert.IsNotNull(anim.Hueso(a), a.ToString());
            Assert.AreNotSame(j.Visual, anim.Hueso(Articulacion.Raiz), "La raíz de las poses no es el Visual que usa la postura");
        }

        [UnityTest]
        public IEnumerator Reproducir_EntraConMezclaYTermina()
        {
            var anim = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f).GetComponent<AnimadorPiezas>();
            yield return null;
            anim.Reproducir(BibliotecaPoses.Directo);
            Assert.IsTrue(anim.Reproduciendo);
            yield return new WaitForSeconds(AnimadorPiezas.Mezcla * 0.4f);
            Assert.Less(anim.Peso, 0.95f, "No entra de golpe");
            yield return new WaitForSeconds(AnimadorPiezas.Mezcla);
            Assert.Greater(anim.Peso, 0.95f);
            yield return new WaitForSeconds(BibliotecaPoses.Directo.Duracion + AnimadorPiezas.Mezcla + 0.1f);
            Assert.IsFalse(anim.Reproduciendo);
            Assert.Less(anim.Peso, 0.01f);
        }

        [UnityTest]
        public IEnumerator Mantener_ConservaLaPose()
        {
            var anim = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f).GetComponent<AnimadorPiezas>();
            yield return null;
            anim.Mantener(BibliotecaPoses.Tendido);
            yield return new WaitForSeconds(1f);
            var raiz = anim.Hueso(Articulacion.Raiz);
            Assert.Less(Quaternion.Angle(BibliotecaPoses.Tendido.Rot[(int)Articulacion.Raiz], raiz.localRotation), 2f);
        }

        [UnityTest]
        public IEnumerator Guardia_MideLoMismo()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            yield return null;
            Assert.AreEqual(1.9f, g.GetComponent<CapsuleCollider>().height, 0.001f);
            float alto = AlturaVisual(g.gameObject);
            Assert.That(alto, Is.InRange(1.75f, 2.0f));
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

        static ZonaCamara ZonaDePrueba(string nombre, float z, Vector3 posicion, Vector3 rotacion, float fov,
            int capa, ModoCamara modo = ModoCamara.Fija, Vector3 desplazamiento = default)
        {
            var go = new GameObject(nombre);
            go.transform.position = new Vector3(0f, 2f, z);
            var caja = go.AddComponent<BoxCollider>();
            caja.isTrigger = true;
            caja.size = new Vector3(20f, 6f, 10f);
            var zona = go.AddComponent<ZonaCamara>();
            zona.Modo = modo;
            zona.Posicion = posicion;
            zona.Rotacion = rotacion;
            zona.Desplazamiento = desplazamiento;
            zona.CampoVision = fov;
            zona.Capa = capa;
            return zona;
        }

        [UnityTest]
        public IEnumerator Camara_CortaEnSecoAlCambiarDePasillo()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            var primero = ZonaDePrueba("PasilloUno", 0f,
                new Vector3(4.5f, 5.2f, -5.5f), new Vector3(25f, 330f, 0f), 45f, 8);
            var segundo = ZonaDePrueba("PasilloDos", 15f,
                new Vector3(-4.5f, 5.2f, 8f), new Vector3(25f, 30f, 0f), 45f, 9);
            Assert.IsNotNull(primero);
            Assert.IsNotNull(segundo);
            var cam = new GameObject("Camara").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<DirectorCamara>();
            yield return null;
            yield return null;

            Assert.AreEqual(4.5f, cam.transform.position.x, 0.05f, "Empieza en el primer encuadre");
            Assert.Less(cam.transform.position.y, 6f, "Cámara baja y cercana");
            Assert.AreEqual((1 << 8) | 1 | (1 << 31), cam.cullingMask, "Solo se dibuja la capa del primer pasillo");

            j.Colocar(new Vector3(0f, 0f, 15f), 0);
            yield return null;
            Assert.AreEqual(-4.5f, cam.transform.position.x, 0.05f, "Corte seco en un cuadro");
            Assert.AreEqual(5.2f, cam.transform.position.y, 0.05f, "No hay fundido");
            Assert.AreEqual((1 << 9) | 1 | (1 << 31), cam.cullingMask, "La capa visible cambia con el pasillo");

            j.Colocar(Vector3.zero, 0);
            yield return null;
            Assert.AreEqual(4.5f, cam.transform.position.x, 0.05f, "Vuelve al primer encuadre de inmediato");
            Assert.AreEqual((1 << 8) | 1 | (1 << 31), cam.cullingMask, "Vuelve su capa");
        }

        [UnityTest]
        public IEnumerator Camara_SigueEnTerceraPersonaDentroDeUnCuarto()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            ZonaDePrueba("CuartoTerceraPersona", 0f, Vector3.zero, new Vector3(24f, 0f, 0f), 55f, 10,
                ModoCamara.Sigue, new Vector3(0f, 2.6f, -3.4f));
            var cam = new GameObject("CamaraCuarto").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<DirectorCamara>();
            yield return new WaitForSecondsRealtime(0.8f);

            Vector3 rel = cam.transform.position - j.transform.position;
            Assert.AreEqual(2.6f, rel.y, 0.15f, "Cámara a la altura de tercera persona");
            Assert.AreEqual(-3.4f, rel.z, 0.15f, "Cámara detrás de Dorian");

            j.Colocar(new Vector3(0f, 0f, 3f), 0);
            yield return new WaitForSecondsRealtime(0.8f);
            Vector3 rel2 = cam.transform.position - j.transform.position;
            Assert.AreEqual(rel.z, rel2.z, 0.15f, "La cámara acompaña a Dorian dentro del cuarto");
            Assert.AreEqual((1 << 10) | 1 | (1 << 31), cam.cullingMask, "Solo se ve la capa del cuarto");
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

        [UnityTest]
        public IEnumerator Dorian_TieneCuerpoContinuo()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            yield return null;
            var smrs = j.GetComponentsInChildren<SkinnedMeshRenderer>();
            Assert.AreEqual(1, smrs.Length);
            var smr = smrs[0];
            Assert.AreEqual(PoseCuerpo.Cantidad, smr.bones.Length);
            Assert.Greater(smr.sharedMesh.vertexCount, 0);
        }

        [UnityTest]
        public IEnumerator Guardia_TieneCuerpoContinuo()
        {
            var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
            yield return null;
            var smrs = g.GetComponentsInChildren<SkinnedMeshRenderer>();
            Assert.AreEqual(1, smrs.Length);
            Assert.AreEqual(PoseCuerpo.Cantidad, smrs[0].bones.Length);
            Assert.Greater(smrs[0].sharedMesh.vertexCount, 0);
            Assert.IsNotNull(g.transform.Find("Visual/Modelo/Cuerpo/BrazoDer/CodoDer/Taser"));
            Assert.IsNotNull(g.transform.Find("Visual/Modelo/Cuerpo/BrazoDer/CodoDer/Chispa"));
        }

        [UnityTest]
        public IEnumerator Dorian_ConservaTaserMano()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            yield return null;
            Assert.IsNotNull(j.transform.Find("Visual/Modelo/Cuerpo/BrazoDer/CodoDer/TaserMano"));
        }

        [UnityTest]
        public IEnumerator CuerpoSeDoblaConLaRodilla()
        {
            var j = FabricaPersonajes.CrearJugador(Vector3.zero);
            j.LeerTeclado = false;
            yield return null;
            var smr = j.GetComponentInChildren<SkinnedMeshRenderer>();
            Bounds antes = smr.bounds;
            var rodilla = j.GetComponent<AnimadorPiezas>().Hueso(Articulacion.RodillaIzq);
            rodilla.localRotation = Quaternion.Euler(60f, 0f, 0f);
            yield return null;
            Bounds despues = smr.bounds;
            Assert.That(Mathf.Abs(antes.min.y - despues.min.y), Is.GreaterThan(0.001f));
        }

        [UnityTest]
        public IEnumerator Preso_TieneCuerpoContinuo_YPoseAbatido()
        {
            var preso = FabricaPersonajes.CrearPreso(Vector3.zero, 0f, Color.gray);
            yield return null;
            var smr = preso.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsNotNull(smr);
            Assert.AreEqual(PoseCuerpo.Cantidad, smr.bones.Length);
            Assert.Greater(smr.sharedMesh.vertexCount, 0);
            var anim = preso.GetComponent<AnimadorPiezas>();
            var cabeza = anim.Hueso(Articulacion.Cabeza);
            float x = cabeza.localEulerAngles.x;
            if (x > 180f) x -= 360f;
            Assert.Greater(x, 10f);
            Object.Destroy(preso);
        }
    }
}
