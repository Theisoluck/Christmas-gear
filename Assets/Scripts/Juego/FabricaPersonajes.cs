using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ChristmasGear.Juego
{
    /// Materiales de color plano. En el editor (fuera de juego) se guardan como assets para que la escena los conserve.
    public static class Paleta
    {
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        public static Material Mat(Color c)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                const string carpeta = "Assets/Art/Materiales";
                if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Art")) UnityEditor.AssetDatabase.CreateFolder("Assets", "Art");
                if (!UnityEditor.AssetDatabase.IsValidFolder(carpeta)) UnityEditor.AssetDatabase.CreateFolder("Assets/Art", "Materiales");
                string ruta = $"{carpeta}/M_{ColorUtility.ToHtmlStringRGB(c)}.mat";
                var existente = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(ruta);
                if (existente != null) return existente;
                var nuevo = Crear(c);
                UnityEditor.AssetDatabase.CreateAsset(nuevo, ruta);
                return nuevo;
            }
#endif
            if (cache.TryGetValue(c, out var m) && m != null) return m;
            m = Crear(c);
            cache[c] = m;
            return m;
        }

        static Material Crear(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0f);
            m.color = c;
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

        public static GameObject Pieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Color color, Vector3 rot = default)
        {
            var go = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(color);
            return go;
        }

        public static Jugador CrearJugador(Vector3 pos)
        {
            var go = new GameObject("Dorian");
            go.transform.position = pos;
            go.AddComponent<CharacterController>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);

            Pieza(PrimitiveType.Cube, visual, new Vector3(-0.09f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.14f), Cafe);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0.09f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.14f), Cafe);
            Pieza(PrimitiveType.Capsule, visual, new Vector3(0f, 0.42f, 0f), new Vector3(0.36f, 0.22f, 0.3f), Verde);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 0.36f, 0f), new Vector3(0.37f, 0.05f, 0.31f), Negro);
            Pieza(PrimitiveType.Sphere, visual, new Vector3(0f, 0.75f, 0f), new Vector3(0.28f, 0.28f, 0.28f), Piel);
            Pieza(PrimitiveType.Cube, visual, new Vector3(-0.16f, 0.77f, -0.02f), new Vector3(0.14f, 0.04f, 0.05f), Piel, new Vector3(0f, 0f, 25f));
            Pieza(PrimitiveType.Cube, visual, new Vector3(0.16f, 0.77f, -0.02f), new Vector3(0.14f, 0.04f, 0.05f), Piel, new Vector3(0f, 0f, -25f));
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 0.9f, -0.02f), new Vector3(0.27f, 0.12f, 0.27f), Rojo);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 0.97f, -0.12f), new Vector3(0.14f, 0.12f, 0.24f), Rojo, new Vector3(35f, 0f, 0f));
            Pieza(PrimitiveType.Sphere, visual, new Vector3(0f, 1.0f, -0.27f), new Vector3(0.09f, 0.09f, 0.09f), Blanco);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 0.76f, 0.14f), new Vector3(0.06f, 0.05f, 0.03f), Rojo);

            var j = go.AddComponent<Jugador>();
            j.Visual = visual;
            return j;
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
            Pieza(PrimitiveType.Cube, visual, new Vector3(-0.16f, 0.4f, 0f), new Vector3(0.22f, 0.8f, 0.26f), Negro);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0.16f, 0.4f, 0f), new Vector3(0.22f, 0.8f, 0.26f), Negro);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 1.12f, 0f), new Vector3(0.62f, 0.7f, 0.38f), Uniforme);
            Pieza(PrimitiveType.Cube, visual, new Vector3(-0.4f, 1.1f, 0f), new Vector3(0.16f, 0.66f, 0.18f), Uniforme);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0.4f, 1.1f, 0f), new Vector3(0.16f, 0.66f, 0.18f), Uniforme);
            Pieza(PrimitiveType.Sphere, visual, new Vector3(0f, 1.62f, 0f), new Vector3(0.32f, 0.34f, 0.32f), Negro);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 1.78f, 0f), new Vector3(0.38f, 0.14f, 0.4f), Uniforme);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 1.64f, 0.15f), new Vector3(0.26f, 0.07f, 0.05f), Amarillo);
            Pieza(PrimitiveType.Cube, visual, new Vector3(0f, 1.25f, 0.2f), new Vector3(0.14f, 0.14f, 0.02f), Rojo);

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
                Pieza(PrimitiveType.Sphere, go.transform, p, new Vector3(tam.x * 0.6f, tam.y * 0.8f, tam.z * 0.6f), Arbusto);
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
