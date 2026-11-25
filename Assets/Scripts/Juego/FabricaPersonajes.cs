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
        static readonly Color Uniforme = new Color(0.17f, 0.19f, 0.24f);
        static readonly Color Negro = new Color(0.06f, 0.06f, 0.07f);
        static readonly Color Amarillo = new Color(0.95f, 0.8f, 0.2f);
        static readonly Color Arbusto = new Color(0.12f, 0.3f, 0.18f);
        // Equipo de infiltración de Dorian y de la seguridad de la corporación.
        static readonly Color Oliva = new Color(0.26f, 0.29f, 0.18f);
        static readonly Color OlivaOscuro = new Color(0.18f, 0.2f, 0.13f);
        static readonly Color CueroOscuro = new Color(0.2f, 0.14f, 0.09f);
        static readonly Color RojoApagado = new Color(0.55f, 0.13f, 0.12f);
        static readonly Color Chaleco = new Color(0.14f, 0.16f, 0.19f);
        static readonly Color Visor = new Color(0.08f, 0.12f, 0.18f);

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
            anim.Raiz = modelo;
            ArmarDorian(modelo, anim);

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

        /// Dorian (medidas del modelo antes de la escala de 1.35): traje de infiltración oliva con arnés y cinturón,
        /// guantes y botas, bufanda roja y blanca, orejas puntiagudas y gorro de duende rojo apagado.
        static void ArmarDorian(Transform modelo, AnimadorPiezas anim)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.075f : 0.075f;
                var cadera = Pivote(i == 0 ? "PiernaIzq" : "PiernaDer", modelo, new Vector3(x, 0.3f, 0f));
                Pieza(PrimitiveType.Cube, cadera, new Vector3(0f, -0.08f, 0f), new Vector3(0.11f, 0.17f, 0.12f), Oliva, patron: Patron.Tela);
                var rodilla = Pivote(i == 0 ? "RodillaIzq" : "RodillaDer", cadera, new Vector3(0f, -0.16f, 0f));
                Pieza(PrimitiveType.Cube, rodilla, new Vector3(0f, -0.06f, 0f), new Vector3(0.1f, 0.12f, 0.11f), Oliva, patron: Patron.Tela);
                Pieza(PrimitiveType.Cube, rodilla, new Vector3(0f, -0.115f, 0.02f), new Vector3(0.12f, 0.06f, 0.17f), CueroOscuro, patron: Patron.Cuero);
                if (i == 0) { anim.PiernaIzq = cadera; anim.RodillaIzq = rodilla; }
                else { anim.PiernaDer = cadera; anim.RodillaDer = rodilla; }
            }

            var torso = Pivote("Cuerpo", modelo, new Vector3(0f, 0.3f, 0f));
            anim.Cuerpo = torso;
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.05f, 0.22f), CueroOscuro, patron: Patron.Cuero);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.02f, 0.112f), new Vector3(0.05f, 0.035f, 0.01f), Amarillo);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0.11f, 0.02f, 0.09f), new Vector3(0.06f, 0.05f, 0.05f), CueroOscuro, patron: Patron.Cuero);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.17f, 0f), new Vector3(0.29f, 0.26f, 0.21f), Oliva, patron: Patron.Tela);
            // Arnés cruzado, bolsillo del pecho y mochila pequeña.
            Pieza(PrimitiveType.Cube, torso, new Vector3(-0.05f, 0.17f, 0.106f), new Vector3(0.035f, 0.29f, 0.01f), CueroOscuro, new Vector3(0f, 0f, -22f), Patron.Cuero);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0.05f, 0.17f, 0.106f), new Vector3(0.035f, 0.29f, 0.01f), CueroOscuro, new Vector3(0f, 0f, 22f), Patron.Cuero);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0.075f, 0.22f, 0.115f), new Vector3(0.07f, 0.06f, 0.03f), OlivaOscuro, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.17f, -0.12f), new Vector3(0.18f, 0.16f, 0.05f), OlivaOscuro, patron: Patron.Tela);
            // Bufanda roja con franja blanca y una punta suelta.
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.31f, 0f), new Vector3(0.22f, 0.06f, 0.19f), Rojo, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.31f, 0f), new Vector3(0.225f, 0.018f, 0.195f), Blanco);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0.07f, 0.23f, -0.1f), new Vector3(0.06f, 0.14f, 0.02f), Rojo, new Vector3(-10f, 0f, 8f), Patron.Tela);

            var cabeza = Pivote("Cabeza", torso, new Vector3(0f, 0.34f, 0f));
            anim.Cabeza = cabeza;
            Pieza(PrimitiveType.Sphere, cabeza, new Vector3(0f, 0.12f, 0f), new Vector3(0.23f, 0.25f, 0.22f), Piel);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(-0.135f, 0.13f, -0.01f), new Vector3(0.12f, 0.035f, 0.045f), Piel, new Vector3(0f, 0f, 22f));
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0.135f, 0.13f, -0.01f), new Vector3(0.12f, 0.035f, 0.045f), Piel, new Vector3(0f, 0f, -22f));
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(-0.045f, 0.135f, 0.108f), new Vector3(0.03f, 0.03f, 0.01f), Negro);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0.045f, 0.135f, 0.108f), new Vector3(0.03f, 0.03f, 0.01f), Negro);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.105f, 0.115f), new Vector3(0.03f, 0.035f, 0.03f), new Color(0.9f, 0.7f, 0.58f));
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.215f, 0f), new Vector3(0.245f, 0.045f, 0.235f), Blanco, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.27f, -0.01f), new Vector3(0.21f, 0.09f, 0.21f), RojoApagado, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.325f, -0.07f), new Vector3(0.12f, 0.09f, 0.17f), RojoApagado, new Vector3(35f, 0f, 0f), Patron.Tela);
            Pieza(PrimitiveType.Sphere, cabeza, new Vector3(0f, 0.35f, -0.17f), Vector3.one * 0.07f, Blanco);

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.18f : 0.18f;
                var hombro = Pivote(i == 0 ? "BrazoIzq" : "BrazoDer", torso, new Vector3(x, 0.28f, 0f));
                Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.065f, 0f), new Vector3(0.075f, 0.14f, 0.085f), Oliva, patron: Patron.Tela);
                var codo = Pivote(i == 0 ? "CodoIzq" : "CodoDer", hombro, new Vector3(0f, -0.13f, 0f));
                Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.055f, 0f), new Vector3(0.068f, 0.11f, 0.078f), Oliva, patron: Patron.Tela);
                Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.125f, 0f), new Vector3(0.072f, 0.05f, 0.082f), CueroOscuro, patron: Patron.Cuero);
                if (i == 0) { anim.BrazoIzq = hombro; anim.CodoIzq = codo; }
                else
                {
                    anim.BrazoDer = hombro;
                    anim.CodoDer = codo;
                    // Taser recogido de un guardia: solo se ve mientras le queda el tiro.
                    var taser = Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.15f, 0.05f), new Vector3(0.035f, 0.035f, 0.12f), Negro);
                    taser.name = "TaserMano";
                    taser.SetActive(false);
                }
            }
        }

        /// Guardia de seguridad de la corporación (1.85 m): casco con visera, pasamontañas, chaleco con placas y bolsillos,
        /// rodilleras, guantes, botas, funda del taser en la cadera y parche amarillo en el hombro.
        static void ArmarGuardia(Transform modelo, AnimadorPiezas anim)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.12f : 0.12f;
                float lado = i == 0 ? -1f : 1f;
                var cadera = Pivote(i == 0 ? "PiernaIzq" : "PiernaDer", modelo, new Vector3(x, 0.88f, 0f));
                Pieza(PrimitiveType.Cube, cadera, new Vector3(0f, -0.21f, 0f), new Vector3(0.2f, 0.44f, 0.22f), Uniforme, patron: Patron.Tela);
                Pieza(PrimitiveType.Cube, cadera, new Vector3(0.105f * lado, -0.2f, 0f), new Vector3(0.04f, 0.12f, 0.12f), Chaleco, patron: Patron.Chaleco);
                var rodilla = Pivote(i == 0 ? "RodillaIzq" : "RodillaDer", cadera, new Vector3(0f, -0.42f, 0f));
                Pieza(PrimitiveType.Cube, rodilla, new Vector3(0f, 0f, 0.1f), new Vector3(0.17f, 0.12f, 0.06f), Negro, patron: Patron.Cuero);
                Pieza(PrimitiveType.Cube, rodilla, new Vector3(0f, -0.18f, 0f), new Vector3(0.18f, 0.36f, 0.2f), Uniforme, patron: Patron.Tela);
                Pieza(PrimitiveType.Cube, rodilla, new Vector3(0f, -0.4f, 0.04f), new Vector3(0.2f, 0.12f, 0.32f), Negro, patron: Patron.Cuero);
                if (i == 0) { anim.PiernaIzq = cadera; anim.RodillaIzq = rodilla; }
                else { anim.PiernaDer = cadera; anim.RodillaDer = rodilla; }
            }

            var torso = Pivote("Cuerpo", modelo, new Vector3(0f, 0.88f, 0f));
            anim.Cuerpo = torso;
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.04f, 0f), new Vector3(0.46f, 0.12f, 0.28f), Negro, patron: Patron.Cuero);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0.26f, -0.02f, 0.03f), new Vector3(0.08f, 0.17f, 0.1f), Negro, patron: Patron.Cuero);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.22f, 0f), new Vector3(0.44f, 0.26f, 0.26f), Uniforme, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.46f, 0f), new Vector3(0.54f, 0.36f, 0.34f), Chaleco, patron: Patron.Chaleco);
            for (int k = -1; k <= 1; k++)
                Pieza(PrimitiveType.Cube, torso, new Vector3(k * 0.15f, 0.36f, 0.19f), new Vector3(0.11f, 0.11f, 0.06f), Chaleco, patron: Patron.Chaleco);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.53f, 0.175f), new Vector3(0.14f, 0.07f, 0.02f), Amarillo);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.46f, -0.22f), new Vector3(0.32f, 0.32f, 0.12f), Negro, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0.1f, 0.66f, -0.22f), new Vector3(0.02f, 0.18f, 0.02f), Negro);

            var cabeza = Pivote("Cabeza", torso, new Vector3(0f, 0.62f, 0f));
            anim.Cabeza = cabeza;
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.03f, 0f), new Vector3(0.13f, 0.08f, 0.13f), Negro, patron: Patron.Tela);
            Pieza(PrimitiveType.Sphere, cabeza, new Vector3(0f, 0.15f, 0f), new Vector3(0.25f, 0.29f, 0.27f), Negro, patron: Patron.Tela);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.17f, 0.12f), new Vector3(0.17f, 0.05f, 0.03f), Piel);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(-0.04f, 0.17f, 0.135f), new Vector3(0.03f, 0.025f, 0.01f), Negro);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0.04f, 0.17f, 0.135f), new Vector3(0.03f, 0.025f, 0.01f), Negro);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.26f, -0.01f), new Vector3(0.31f, 0.11f, 0.33f), Uniforme, patron: Patron.Metal);
            Pieza(PrimitiveType.Cube, cabeza, new Vector3(0f, 0.22f, 0.165f), new Vector3(0.27f, 0.06f, 0.04f), Visor, patron: Patron.Metal);

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.33f : 0.33f;
                var hombro = Pivote(i == 0 ? "BrazoIzq" : "BrazoDer", torso, new Vector3(x, 0.56f, 0f));
                Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.02f, 0f), new Vector3(0.18f, 0.1f, 0.18f), Chaleco, patron: Patron.Chaleco);
                Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.15f, 0f), new Vector3(0.14f, 0.3f, 0.15f), Uniforme, patron: Patron.Tela);
                if (i == 0) Pieza(PrimitiveType.Cube, hombro, new Vector3(-0.072f, -0.1f, 0f), new Vector3(0.01f, 0.07f, 0.08f), Amarillo);
                var codo = Pivote(i == 0 ? "CodoIzq" : "CodoDer", hombro, new Vector3(0f, -0.3f, 0f));
                Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.13f, 0f), new Vector3(0.12f, 0.26f, 0.13f), Uniforme, patron: Patron.Tela);
                Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.3f, 0f), new Vector3(0.12f, 0.1f, 0.13f), Negro, patron: Patron.Cuero);
                if (i == 0) { anim.BrazoIzq = hombro; anim.CodoIzq = codo; }
                else
                {
                    anim.BrazoDer = hombro;
                    anim.CodoDer = codo;
                    // Taser en la mano derecha, con la chispa que parpadea mientras carga.
                    Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.33f, 0.1f), new Vector3(0.06f, 0.06f, 0.22f), Negro).name = "Taser";
                    var chispa = Pieza(PrimitiveType.Sphere, codo, new Vector3(0f, -0.33f, 0.23f), Vector3.one * 0.08f, new Color(0.5f, 0.85f, 1f));
                    chispa.name = "Chispa";
                    chispa.SetActive(false);
                }
            }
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
            var modelo = Pivote("Modelo", visual, Vector3.zero);
            var anim = go.AddComponent<AnimadorPiezas>();
            anim.Amplitud = 30f;
            anim.Zancada = 1.5f;
            anim.Raiz = modelo;
            ArmarGuardia(modelo, anim);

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
