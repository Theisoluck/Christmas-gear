using System.Collections.Generic;
using ChristmasGear.Nucleo;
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
            m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0f);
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
        static readonly Color Piel = EstiloPS1.Piel;
        static readonly Color Rojo = EstiloPS1.Rojo;
        static readonly Color Blanco = new Color(0.95f, 0.95f, 0.95f);
        static readonly Color Uniforme = EstiloPS1.AzulMarino;
        static readonly Color Negro = EstiloPS1.Negro;
        static readonly Color Amarillo = EstiloPS1.Amarillo;
        static readonly Color Arbusto = new Color(0.12f, 0.3f, 0.18f);
        // Equipo de infiltración de Dorian y de la seguridad de la corporación.
        static readonly Color Oliva = new Color(0.26f, 0.29f, 0.18f);
        static readonly Color OlivaOscuro = EstiloPS1.GrisOscuro;
        static readonly Color CueroOscuro = EstiloPS1.Cabello;
        static readonly Color RojoApagado = EstiloPS1.Rojo;
        static readonly Color Chaleco = EstiloPS1.GrisOscuro;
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

        /// Dorian (medidas del modelo antes de la escala de 1.35): cuerpo continuo con equipo táctico.
        static void ArmarDorian(Transform modelo, AnimadorPiezas anim)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.075f : 0.075f;
                var cadera = Pivote(i == 0 ? "PiernaIzq" : "PiernaDer", modelo, new Vector3(x, 0.3f, 0f));
                var rodilla = Pivote(i == 0 ? "RodillaIzq" : "RodillaDer", cadera, new Vector3(0f, -0.16f, 0f));
                Pieza(PrimitiveType.Capsule, rodilla, new Vector3(0f, -0.115f, 0.02f), new Vector3(0.12f, 0.045f, 0.17f), CueroOscuro, patron: Patron.Cuero);
                if (i == 0) { anim.PiernaIzq = cadera; anim.RodillaIzq = rodilla; }
                else { anim.PiernaDer = cadera; anim.RodillaDer = rodilla; }
            }

            var torso = Pivote("Cuerpo", modelo, new Vector3(0f, 0.3f, 0f));
            anim.Cuerpo = torso;
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.05f, 0.26f), Chaleco, patron: Patron.UniformePS1);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.02f, 0.135f), new Vector3(0.05f, 0.035f, 0.012f), Amarillo);
            Pieza(PrimitiveType.Cube, torso, new Vector3(-0.04f, 0.18f, 0.11f), new Vector3(0.045f, 0.29f, 0.018f), RojoApagado, new Vector3(0f, 0f, -14f), Patron.UniformePS1);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.15f, -0.13f), new Vector3(0.2f, 0.18f, 0.06f), OlivaOscuro, patron: Patron.UniformePS1);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.31f, 0f), new Vector3(0.29f, 0.06f, 0.25f), Rojo, patron: Patron.UniformePS1);

            var cabeza = Pivote("Cabeza", torso, new Vector3(0f, 0.34f, 0f));
            anim.Cabeza = cabeza;
            EstiloPS1.AgregarCabeza(cabeza, TipoCabeza.Dorian, Paleta.Mat(RojoApagado, Patron.UniformePS1));

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.18f : 0.18f;
                var hombro = Pivote(i == 0 ? "BrazoIzq" : "BrazoDer", torso, new Vector3(x, 0.28f, 0f));
                var codo = Pivote(i == 0 ? "CodoIzq" : "CodoDer", hombro, new Vector3(0f, -0.13f, 0f));
                Pieza(PrimitiveType.Sphere, codo, new Vector3(0f, -0.13f, 0f), Vector3.one * 0.085f, CueroOscuro, patron: Patron.Cuero);
                if (i == 0) { anim.BrazoIzq = hombro; anim.CodoIzq = codo; }
                else
                {
                    anim.BrazoDer = hombro;
                    anim.CodoDer = codo;
                    var taser = Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.15f, 0.05f), new Vector3(0.035f, 0.035f, 0.12f), Negro);
                    taser.name = "TaserMano";
                    taser.SetActive(false);
                }
            }

            AgregarCuerpoContinuo(modelo, anim, Paleta.Mat(Oliva, Patron.UniformePS1), true);
        }

        /// Guardia de seguridad de la corporación (1.85 m): cuerpo continuo con equipo táctico.
        static void ArmarGuardia(Transform modelo, AnimadorPiezas anim)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.12f : 0.12f;
                float lado = i == 0 ? -1f : 1f;
                var cadera = Pivote(i == 0 ? "PiernaIzq" : "PiernaDer", modelo, new Vector3(x, 0.88f, 0f));
                Pieza(PrimitiveType.Cube, cadera, new Vector3(0.105f * lado, -0.2f, 0f), new Vector3(0.05f, 0.14f, 0.13f), Chaleco, patron: Patron.UniformePS1);
                var rodilla = Pivote(i == 0 ? "RodillaIzq" : "RodillaDer", cadera, new Vector3(0f, -0.42f, 0f));
                Pieza(PrimitiveType.Cube, rodilla, new Vector3(0f, -0.4f, 0.04f), new Vector3(0.2f, 0.12f, 0.34f), Negro, patron: Patron.UniformePS1);
                if (i == 0) { anim.PiernaIzq = cadera; anim.RodillaIzq = rodilla; }
                else { anim.PiernaDer = cadera; anim.RodillaDer = rodilla; }
            }

            var torso = Pivote("Cuerpo", modelo, new Vector3(0f, 0.88f, 0f));
            anim.Cuerpo = torso;
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.04f, 0f), new Vector3(0.5f, 0.06f, 0.32f), Negro, patron: Patron.UniformePS1);
            Pieza(PrimitiveType.Capsule, torso, new Vector3(0f, 0.46f, 0f), new Vector3(0.58f, 0.2f, 0.38f), Chaleco, patron: Patron.Chaleco);
            for (int k = -1; k <= 1; k += 2)
                Pieza(PrimitiveType.Cube, torso, new Vector3(k * 0.16f, 0.36f, 0.2f), new Vector3(0.13f, 0.12f, 0.06f), Chaleco, patron: Patron.Chaleco);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.53f, 0.2f), new Vector3(0.14f, 0.07f, 0.02f), Amarillo);
            Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.46f, -0.24f), new Vector3(0.34f, 0.34f, 0.12f), Negro, patron: Patron.UniformePS1);

            var cabeza = Pivote("Cabeza", torso, new Vector3(0f, 0.62f, 0f));
            anim.Cabeza = cabeza;
            EstiloPS1.AgregarCabeza(cabeza, TipoCabeza.Guardia, Paleta.Mat(Amarillo, Patron.UniformePS1));

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.33f : 0.33f;
                var hombro = Pivote(i == 0 ? "BrazoIzq" : "BrazoDer", torso, new Vector3(x, 0.56f, 0f));
                Pieza(PrimitiveType.Cube, hombro, new Vector3(0f, -0.02f, 0f), new Vector3(0.2f, 0.11f, 0.2f), Chaleco, patron: Patron.UniformePS1);
                if (i == 0) Pieza(PrimitiveType.Cube, hombro, new Vector3(-0.102f, -0.1f, 0f), new Vector3(0.012f, 0.07f, 0.08f), Amarillo);
                var codo = Pivote(i == 0 ? "CodoIzq" : "CodoDer", hombro, new Vector3(0f, -0.3f, 0f));
                Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.3f, 0f), Vector3.one * 0.16f, Negro, patron: Patron.UniformePS1);
                if (i == 0) { anim.BrazoIzq = hombro; anim.CodoIzq = codo; }
                else
                {
                    anim.BrazoDer = hombro;
                    anim.CodoDer = codo;
                    Pieza(PrimitiveType.Cube, codo, new Vector3(0f, -0.33f, 0.1f), new Vector3(0.06f, 0.06f, 0.22f), Negro).name = "Taser";
                    var chispa = Pieza(PrimitiveType.Sphere, codo, new Vector3(0f, -0.33f, 0.23f), Vector3.one * 0.08f, new Color(0.5f, 0.85f, 1f));
                    chispa.name = "Chispa";
                    chispa.SetActive(false);
                }
            }

            AgregarCuerpoContinuo(modelo, anim, Paleta.Mat(Uniforme, Patron.UniformePS1), false);
        }

        static void AgregarCuerpoContinuo(Transform modelo, AnimadorPiezas anim, Material material, bool esDorian)
        {
            var huesos = new Transform[PoseCuerpo.Cantidad];
            for (int i = 0; i < huesos.Length; i++) huesos[i] = anim.Hueso((Articulacion)i);
            if (huesos[(int)Articulacion.Raiz] == null) huesos[(int)Articulacion.Raiz] = modelo;

            var piel = modelo.gameObject.AddComponent<CuerpoPiel>();
            piel.Segmentos = esDorian ? SegmentosDorian() : SegmentosGuardia();
            piel.Huesos = huesos;
            piel.Material = material != null ? material : Paleta.Mat(EstiloPS1.AzulMarino, Patron.UniformePS1);
            piel.Construir();
        }

        static SegmentoCuerpo[] SegmentosDorian()
        {
            Vector2 musloA = new Vector2(0.065f, 0.06f), musloB = new Vector2(0.055f, 0.052f);
            Vector2 piernaA = new Vector2(0.055f, 0.052f), piernaB = new Vector2(0.048f, 0.045f);
            Vector2 torsoA = new Vector2(0.17f, 0.12f), torsoB = new Vector2(0.185f, 0.135f);
            Vector2 cuelloA = new Vector2(0.11f, 0.1f), cuelloB = new Vector2(0.095f, 0.085f);
            Vector2 brazoA = new Vector2(0.05f, 0.046f), brazoB = new Vector2(0.043f, 0.04f);
            Vector2 anteA = new Vector2(0.038f, 0.036f), anteB = new Vector2(0.034f, 0.032f);
            int raiz = (int)Articulacion.Raiz, torso = (int)Articulacion.Torso, cabeza = (int)Articulacion.Cabeza;
            return new[]
            {
                Seg((int)Articulacion.CaderaIzq, raiz, new Vector3(-0.075f, 0.3f, 0f), new Vector3(-0.075f, 0.14f, 0f), musloA, musloB, 0.3f),
                Seg((int)Articulacion.RodillaIzq, (int)Articulacion.CaderaIzq, new Vector3(-0.075f, 0.14f, 0f), new Vector3(-0.075f, 0.01f, 0f), piernaA, piernaB, 0.35f),
                Seg((int)Articulacion.CaderaDer, raiz, new Vector3(0.075f, 0.3f, 0f), new Vector3(0.075f, 0.14f, 0f), musloA, musloB, 0.3f),
                Seg((int)Articulacion.RodillaDer, (int)Articulacion.CaderaDer, new Vector3(0.075f, 0.14f, 0f), new Vector3(0.075f, 0.01f, 0f), piernaA, piernaB, 0.35f),
                Seg(torso, raiz, new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0.62f, 0f), torsoA, torsoB, 0.25f),
                Seg(cabeza, torso, new Vector3(0f, 0.62f, 0f), new Vector3(0f, 0.68f, 0f), cuelloA, cuelloB, 0.4f),
                Seg((int)Articulacion.HombroIzq, torso, new Vector3(-0.18f, 0.58f, 0f), new Vector3(-0.18f, 0.45f, 0f), brazoA, brazoB, 0.3f),
                Seg((int)Articulacion.CodoIzq, (int)Articulacion.HombroIzq, new Vector3(-0.18f, 0.45f, 0f), new Vector3(-0.18f, 0.33f, 0f), anteA, anteB, 0.35f),
                Seg((int)Articulacion.HombroDer, torso, new Vector3(0.18f, 0.58f, 0f), new Vector3(0.18f, 0.45f, 0f), brazoA, brazoB, 0.3f),
                Seg((int)Articulacion.CodoDer, (int)Articulacion.HombroDer, new Vector3(0.18f, 0.45f, 0f), new Vector3(0.18f, 0.33f, 0f), anteA, anteB, 0.35f),
            };
        }

        static SegmentoCuerpo[] SegmentosGuardia()
        {
            Vector2 musloA = new Vector2(0.11f, 0.1f), musloB = new Vector2(0.095f, 0.09f);
            Vector2 piernaA = new Vector2(0.095f, 0.09f), piernaB = new Vector2(0.085f, 0.08f);
            Vector2 torsoA = new Vector2(0.25f, 0.18f), torsoB = new Vector2(0.27f, 0.19f);
            Vector2 cuelloA = new Vector2(0.12f, 0.11f), cuelloB = new Vector2(0.105f, 0.095f);
            Vector2 brazoA = new Vector2(0.08f, 0.075f), brazoB = new Vector2(0.07f, 0.065f);
            Vector2 anteA = new Vector2(0.065f, 0.06f), anteB = new Vector2(0.058f, 0.055f);
            int raiz = (int)Articulacion.Raiz, torso = (int)Articulacion.Torso, cabeza = (int)Articulacion.Cabeza;
            return new[]
            {
                Seg((int)Articulacion.CaderaIzq, raiz, new Vector3(-0.12f, 0.88f, 0f), new Vector3(-0.12f, 0.46f, 0f), musloA, musloB, 0.25f),
                Seg((int)Articulacion.RodillaIzq, (int)Articulacion.CaderaIzq, new Vector3(-0.12f, 0.46f, 0f), new Vector3(-0.12f, 0.06f, 0f), piernaA, piernaB, 0.3f),
                Seg((int)Articulacion.CaderaDer, raiz, new Vector3(0.12f, 0.88f, 0f), new Vector3(0.12f, 0.46f, 0f), musloA, musloB, 0.25f),
                Seg((int)Articulacion.RodillaDer, (int)Articulacion.CaderaDer, new Vector3(0.12f, 0.46f, 0f), new Vector3(0.12f, 0.06f, 0f), piernaA, piernaB, 0.3f),
                Seg(torso, raiz, new Vector3(0f, 0.88f, 0f), new Vector3(0f, 1.46f, 0f), torsoA, torsoB, 0.22f),
                Seg(cabeza, torso, new Vector3(0f, 1.46f, 0f), new Vector3(0f, 1.54f, 0f), cuelloA, cuelloB, 0.4f),
                Seg((int)Articulacion.HombroIzq, torso, new Vector3(-0.33f, 1.44f, 0f), new Vector3(-0.33f, 1.14f, 0f), brazoA, brazoB, 0.28f),
                Seg((int)Articulacion.CodoIzq, (int)Articulacion.HombroIzq, new Vector3(-0.33f, 1.14f, 0f), new Vector3(-0.33f, 0.86f, 0f), anteA, anteB, 0.3f),
                Seg((int)Articulacion.HombroDer, torso, new Vector3(0.33f, 1.44f, 0f), new Vector3(0.33f, 1.14f, 0f), brazoA, brazoB, 0.28f),
                Seg((int)Articulacion.CodoDer, (int)Articulacion.HombroDer, new Vector3(0.33f, 1.14f, 0f), new Vector3(0.33f, 0.86f, 0f), anteA, anteB, 0.3f),
            };
        }

        static SegmentoCuerpo Seg(int hueso, int padre, Vector3 ini, Vector3 fin, Vector2 rIni, Vector2 rFin, float mezcla)
        {
            return new SegmentoCuerpo { Hueso = hueso, Padre = padre, Inicio = ini, Fin = fin, RadioInicio = rIni, RadioFin = rFin, Mezcla = mezcla };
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

        /// Preso abatido en la celda: cuerpo continuo sin equipo táctico.
        public static GameObject CrearPreso(Vector3 pos, float yaw, Color traje)
        {
            var go = new GameObject("Preso");
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var modelo = Pivote("Modelo", visual, Vector3.zero);
            var anim = go.AddComponent<AnimadorPiezas>();
            anim.Raiz = modelo;
            anim.Zancada = 0.9f;

            var torso = Pivote("Cuerpo", modelo, new Vector3(0f, 0.3f, 0f));
            anim.Cuerpo = torso;
            var cabeza = Pivote("Cabeza", torso, new Vector3(0f, 0.34f, 0f));
            anim.Cabeza = cabeza;
            EstiloPS1.AgregarCabeza(cabeza, TipoCabeza.Preso, Paleta.Mat(traje, Patron.UniformePS1));

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.075f : 0.075f;
                var cadera = Pivote(i == 0 ? "PiernaIzq" : "PiernaDer", modelo, new Vector3(x, 0.3f, 0f));
                var rodilla = Pivote(i == 0 ? "RodillaIzq" : "RodillaDer", cadera, new Vector3(0f, -0.16f, 0f));
                if (i == 0) { anim.PiernaIzq = cadera; anim.RodillaIzq = rodilla; }
                else { anim.PiernaDer = cadera; anim.RodillaDer = rodilla; }
            }
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.18f : 0.18f;
                var hombro = Pivote(i == 0 ? "BrazoIzq" : "BrazoDer", torso, new Vector3(x, 0.28f, 0f));
                var codo = Pivote(i == 0 ? "CodoIzq" : "CodoDer", hombro, new Vector3(0f, -0.13f, 0f));
                Pieza(PrimitiveType.Sphere, codo, new Vector3(0f, -0.13f, 0f), Vector3.one * 0.08f, Piel);
                if (i == 0) { anim.BrazoIzq = hombro; anim.CodoIzq = codo; }
                else { anim.BrazoDer = hombro; anim.CodoDer = codo; }
            }

            AgregarCuerpoContinuo(modelo, anim, Paleta.Mat(traje, Patron.UniformePS1), true);
            anim.Mantener(BibliotecaPoses.Abatido);
            return go;
        }
    }
}
