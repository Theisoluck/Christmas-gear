using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ChristmasGear.Juego
{
    /// Materiales de color, liso o con una textura de Texturas que se repite `repeticion` veces.
    /// En el editor (fuera de juego) se guardan como assets para que la escena los conserve.
    public static class Paleta
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static Material Mat(Color c) => Mat(c, Patron.Liso);

        public static Material Mat(Color c, Patron p, float repeticion = 1f)
        {
            repeticion = Mathf.Max(1f, Mathf.Round(repeticion));
            string clave = ColorUtility.ToHtmlStringRGB(c) + (p == Patron.Liso ? "" : $"_{p}_{repeticion:0}");
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                const string carpeta = "Assets/Art/Materiales";
                if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Art")) UnityEditor.AssetDatabase.CreateFolder("Assets", "Art");
                if (!UnityEditor.AssetDatabase.IsValidFolder(carpeta)) UnityEditor.AssetDatabase.CreateFolder("Assets/Art", "Materiales");
                string ruta = $"{carpeta}/M_{clave}.mat";
                var existente = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (existente != null) return existente;
                var nuevo = Crear(c, p, repeticion);
                UnityEditor.AssetDatabase.CreateAsset(nuevo, ruta);
                return nuevo;
            }
#endif
            if (cache.TryGetValue(clave, out var m) && m != null) return m;
            m = Crear(c, p, repeticion);
            cache[clave] = m;
            return m;
        }

        /// Opacidad de lo que se vuelve transparente cuando tapa a Dorian.
        public const float Alfa = 0.2f;
        static readonly Dictionary<Material, Material> transparentes = new Dictionary<Material, Material>();

        /// Versión semitransparente de un material. En el editor (fuera de juego) se guarda junto a los demás
        /// para que la escena la referencie y el ejecutable incluya la variante transparente del shader.
        public static Material Transparente(Material opaco)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                string ruta = $"Assets/Art/Materiales/{opaco.name}_T.mat";
                var existente = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (existente != null)
                {
                    HacerTransparente(existente);
                    UnityEditor.EditorUtility.SetDirty(existente);
                    return existente;
                }
                var nuevo = new Material(opaco);
                HacerTransparente(nuevo);
                UnityEditor.AssetDatabase.CreateAsset(nuevo, ruta);
                return nuevo;
            }
#endif
            if (transparentes.TryGetValue(opaco, out var t) && t != null) return t;
            t = new Material(opaco) { name = opaco.name + "_T" };
            HacerTransparente(t);
            transparentes[opaco] = t;
            return t;
        }

        static void HacerTransparente(Material t)
        {
            t.SetFloat("_Surface", 1f);
            t.SetFloat("_Blend", 0f);
            t.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            t.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            t.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            t.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            t.SetFloat("_ZWrite", 0f);
            t.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            t.SetOverrideTag("RenderType", "Transparent");
            t.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Color c = t.HasProperty("_BaseColor") ? t.GetColor("_BaseColor") : t.color;
            c.a = Alfa;
            if (t.HasProperty("_BaseColor")) t.SetColor("_BaseColor", c);
            t.color = c;
        }

        public static Material Crear(Color c, Patron p, float repeticion)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0f);
            m.color = c;
            var tex = Texturas.Obtener(p);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", new Vector2(repeticion, repeticion));
            }
            return m;
        }
    }

    /// Construye personajes y objetos con figuras simples. Lo usan el constructor del nivel y las pruebas.
    public static class FabricaPersonajes
    {
        static readonly Color Verde = new Color(0.22f, 0.45f, 0.25f);
        static readonly Color Piel = new Color(0.95f, 0.8f, 0.65f);
        static readonly Color Rojo = new Color(0.75f, 0.1f, 0.1f);
        static readonly Color Blanco = new Color(0.95f, 0.95f, 0.95f);
        static readonly Color Cafe = new Color(0.3f, 0.2f, 0.12f);
        static readonly Color Uniforme = new Color(0.17f, 0.19f, 0.24f);
        static readonly Color Negro = new Color(0.06f, 0.06f, 0.07f);
        static readonly Color Amarillo = new Color(0.95f, 0.8f, 0.2f);
        static readonly Color Arbusto = new Color(0.12f, 0.3f, 0.18f);

        public static GameObject Pieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Color color, Vector3 rot = default, Patron patron = Patron.Liso)
        {
            var go = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(color, patron);
            return go;
        }

        /// Punto de giro vacío (cadera u hombro) del que cuelga una pieza animada.
        static Transform Pivote(string nombre, Transform padre, Vector3 pos)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(padre, false);
            t.localPosition = pos;
            return t;
        }

        /// Escala del modelo de Dorian: mide unos 1.4 m, más bajo que un guardia (1.85 m).
        public const float EscalaDorian = 1.35f;

        public static Jugador CrearJugador(Vector3 pos)
        {
            var go = new GameObject("Dorian");
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var modelo = Pivote("Modelo", visual, Vector3.zero);
            modelo.localScale = Vector3.one * EscalaDorian;

            var anim = go.AddComponent<AnimadorPiezas>();
            anim.Zancada = 0.9f;
            anim.Rebote = 0.02f;
            anim.PiernaIzq = Pierna(modelo, -0.09f);
            anim.PiernaDer = Pierna(modelo, 0.09f);
            var cuerpo = Pivote("Cuerpo", modelo, Vector3.zero);
            anim.Cuerpo = cuerpo;

            Pieza(PrimitiveType.Capsule, cuerpo, new Vector3(0f, 0.42f, 0f), new Vector3(0.36f, 0.22f, 0.3f), Verde, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 0.36f, 0f), new Vector3(0.37f, 0.05f, 0.31f), Negro);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 0.36f, 0.155f), new Vector3(0.07f, 0.05f, 0.02f), Amarillo);
            Pieza(PrimitiveType.Sphere, cuerpo, new Vector3(0f, 0.75f, 0f), new Vector3(0.28f, 0.28f, 0.28f), Piel);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(-0.16f, 0.77f, -0.02f), new Vector3(0.14f, 0.04f, 0.05f), Piel, new Vector3(0f, 0f, 25f));
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0.16f, 0.77f, -0.02f), new Vector3(0.14f, 0.04f, 0.05f), Piel, new Vector3(0f, 0f, -25f));
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(-0.055f, 0.78f, 0.13f), new Vector3(0.035f, 0.035f, 0.02f), Negro);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0.055f, 0.78f, 0.13f), new Vector3(0.035f, 0.035f, 0.02f), Negro);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 0.62f, 0f), new Vector3(0.3f, 0.06f, 0.27f), Rojo, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 0.9f, -0.02f), new Vector3(0.27f, 0.12f, 0.27f), Rojo, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 0.97f, -0.12f), new Vector3(0.14f, 0.12f, 0.24f), Rojo, new Vector3(35f, 0f, 0f), Patron.Tela);
            Pieza(PrimitiveType.Sphere, cuerpo, new Vector3(0f, 1.0f, -0.27f), new Vector3(0.09f, 0.09f, 0.09f), Blanco);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 0.85f, -0.02f), new Vector3(0.29f, 0.03f, 0.29f), Blanco);
            anim.BrazoIzq = Brazo(cuerpo, -0.2f);
            anim.BrazoDer = Brazo(cuerpo, 0.2f);

            // Caja de regalo que Dorian se pone encima. Cuelga de la raíz para no heredar la escala de la postura.
            var caja = new GameObject("CajaRegalo").transform;
            caja.SetParent(go.transform, false);
            Regalo(caja, Vector3.zero, new Vector3(0.75f, 0.95f, 0.75f), Rojo);
            caja.gameObject.SetActive(false);

            var j = go.AddComponent<Jugador>();
            j.Visual = visual;
            j.CajaVisual = caja;
            return j;
        }

        /// Caja de regalo con base en pos: cuerpo de color, dos cintas cruzadas y un moño.
        static void Regalo(Transform padre, Vector3 pos, Vector3 tam, Color color)
        {
            Pieza(PrimitiveType.Cube, padre, pos + new Vector3(0f, tam.y * 0.5f, 0f), tam, color);
            Pieza(PrimitiveType.Cube, padre, pos + new Vector3(0f, tam.y * 0.5f, 0f), new Vector3(tam.x * 0.18f, tam.y + 0.01f, tam.z + 0.01f), Blanco);
            Pieza(PrimitiveType.Cube, padre, pos + new Vector3(0f, tam.y * 0.5f, 0f), new Vector3(tam.x + 0.01f, tam.y + 0.01f, tam.z * 0.18f), Blanco);
            float lazo = tam.x * 0.22f;
            Pieza(PrimitiveType.Sphere, padre, pos + new Vector3(-lazo * 0.5f, tam.y + lazo * 0.3f, 0f), new Vector3(lazo, lazo * 0.6f, lazo * 0.6f), Blanco);
            Pieza(PrimitiveType.Sphere, padre, pos + new Vector3(lazo * 0.5f, tam.y + lazo * 0.3f, 0f), new Vector3(lazo, lazo * 0.6f, lazo * 0.6f), Blanco);
        }

        /// Montón de regalos donde Dorian toma una caja con E. Solo tiene un volumen de activación, no bloquea el paso.
        public static MontonRegalos CrearMontonRegalos(Vector3 pos)
        {
            var go = new GameObject("MontonRegalos");
            go.transform.position = pos;
            var zona = go.AddComponent<BoxCollider>();
            zona.isTrigger = true;
            zona.size = new Vector3(1.4f, 1f, 1.4f);
            zona.center = new Vector3(0f, 0.5f, 0f);
            Regalo(go.transform, new Vector3(-0.25f, 0f, 0.1f), new Vector3(0.5f, 0.45f, 0.5f), Rojo);
            Regalo(go.transform, new Vector3(0.3f, 0f, -0.15f), new Vector3(0.4f, 0.35f, 0.4f), Verde);
            Regalo(go.transform, new Vector3(-0.2f, 0.45f, 0.05f), new Vector3(0.32f, 0.3f, 0.32f), Amarillo);
            return go.AddComponent<MontonRegalos>();
        }

        static Transform Pierna(Transform padre, float x)
        {
            var cadera = Pivote(x < 0 ? "PiernaIzq" : "PiernaDer", padre, new Vector3(x, 0.24f, 0f));
            Pieza(PrimitiveType.Cube, cadera, new Vector3(0f, -0.11f, 0f), new Vector3(0.12f, 0.22f, 0.14f), Cafe, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cadera, new Vector3(0f, -0.215f, 0.03f), new Vector3(0.13f, 0.05f, 0.2f), Negro);
            return cadera;
        }

        static Transform Brazo(Transform padre, float x)
        {
            var hombro = Pivote(x < 0 ? "BrazoIzq" : "BrazoDer", padre, new Vector3(x, 0.52f, 0f));
            Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.12f, 0f), new Vector3(0.08f, 0.24f, 0.09f), Verde, patron: Patron.Tela);
            Pieza(PrimitiveType.Sphere, hombro, new Vector3(0f, -0.27f, 0f), new Vector3(0.08f, 0.08f, 0.08f), Piel);
            return hombro;
        }

        public static Guardia CrearGuardia(Vector3 pos, float yaw, Vector3[] ruta = null, float[] angulos = null)
        {
            var go = new GameObject("Guardia");
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = 0.35f;
            cap.height = 1.9f;
            cap.center = new Vector3(0f, 0.95f, 0f);
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = 0.35f;
            agente.height = 1.9f;
            agente.angularSpeed = 400f;
            agente.acceleration = 12f;
            agente.stoppingDistance = 0.2f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var anim = go.AddComponent<AnimadorPiezas>();
            anim.Amplitud = 30f;
            anim.Zancada = 1.5f;
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.16f : 0.16f;
                var cadera = Pivote(i == 0 ? "PiernaIzq" : "PiernaDer", visual, new Vector3(x, 0.8f, 0f));
                Pieza(PrimitiveType.Cube, cadera, new Vector3(0f, -0.36f, 0f), new Vector3(0.22f, 0.72f, 0.26f), Negro, patron: Patron.Tela);
                Pieza(PrimitiveType.Cube, cadera, new Vector3(0f, -0.74f, 0.04f), new Vector3(0.24f, 0.12f, 0.34f), Cafe);
                if (i == 0) anim.PiernaIzq = cadera; else anim.PiernaDer = cadera;
            }
            var cuerpo = Pivote("Cuerpo", visual, Vector3.zero);
            anim.Cuerpo = cuerpo;
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 1.12f, 0f), new Vector3(0.62f, 0.7f, 0.38f), Uniforme, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 0.82f, 0f), new Vector3(0.64f, 0.08f, 0.4f), Negro);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.4f : 0.4f;
                var hombro = Pivote(i == 0 ? "BrazoIzq" : "BrazoDer", cuerpo, new Vector3(x, 1.43f, 0f));
                Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.31f, 0f), new Vector3(0.16f, 0.62f, 0.18f), Uniforme, patron: Patron.Tela);
                Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.66f, 0f), new Vector3(0.14f, 0.1f, 0.14f), Negro);
                if (i == 0) anim.BrazoIzq = hombro;
                else
                {
                    anim.BrazoDer = hombro;
                    // Taser en la mano derecha, con la chispa que parpadea mientras carga.
                    Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.7f, 0.1f), new Vector3(0.06f, 0.06f, 0.22f), Negro);
                    var chispa = Pieza(PrimitiveType.Sphere, hombro, new Vector3(0f, -0.7f, 0.23f), Vector3.one * 0.08f, new Color(0.5f, 0.85f, 1f));
                    chispa.name = "Chispa";
                    chispa.SetActive(false);
                }
            }
            Pieza(PrimitiveType.Sphere, cuerpo, new Vector3(0f, 1.62f, 0f), new Vector3(0.32f, 0.34f, 0.32f), Negro, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 1.78f, 0f), new Vector3(0.38f, 0.14f, 0.4f), Uniforme, patron: Patron.Metal);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 1.64f, 0.15f), new Vector3(0.26f, 0.07f, 0.05f), Amarillo);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 1.25f, 0.2f), new Vector3(0.14f, 0.14f, 0.02f), Rojo);
            Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0f, 1.1f, -0.25f), new Vector3(0.4f, 0.4f, 0.14f), Negro, patron: Patron.Tela);

            var luz = new GameObject("Linterna").AddComponent<Light>();
            luz.transform.SetParent(visual, false);
            luz.transform.localPosition = new Vector3(0f, 1.3f, 0.25f);
            luz.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            luz.type = LightType.Spot;
            luz.range = 9f;
            luz.spotAngle = 70f;
            luz.intensity = 4f;
            luz.color = new Color(1f, 0.93f, 0.75f);
            luz.shadows = LightShadows.None;

            var g = go.AddComponent<Guardia>();
            g.Visual = visual;
            g.Ruta = ruta ?? new Vector3[0];
            g.AngulosVigilancia = angulos ?? new float[0];
            return g;
        }

        public static Escondite CrearEscondite(Vector3 pos, Vector3 tam)
        {
            var go = new GameObject("Arbusto");
            go.transform.position = pos;
            var caja = go.AddComponent<BoxCollider>();
            caja.isTrigger = true;
            caja.size = tam;
            caja.center = new Vector3(0f, tam.y * 0.5f, 0f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * tam.x * 0.25f, tam.y * 0.45f, Mathf.Sin(a) * tam.z * 0.25f);
                Pieza(PrimitiveType.Sphere, go.transform, p, new Vector3(tam.x * 0.6f, tam.y * 0.8f, tam.z * 0.6f), Arbusto, patron: Patron.Follaje);
            }
            return go.AddComponent<Escondite>();
        }

        public static BolaNieve CrearBolaNieve(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BolaNieve";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.18f;
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(Blanco);
            var rb = go.AddComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return go.AddComponent<BolaNieve>();
        }
    }
}
