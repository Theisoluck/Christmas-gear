using System.Collections.Generic;
using ChristmasGear.Juego;
using ChristmasGear.Nucleo;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ChristmasGear.EditorTools
{
    /// Arma la escena del bosque con figuras simples. Menú: Christmas Gear > Construir nivel del bosque.
    public static class ConstructorNivel
    {
        public const string RutaEscena = "Assets/Scenes/Bosque.unity";

        static readonly Color Nieve = new Color(0.86f, 0.89f, 0.94f);
        static readonly Color Banco = new Color(0.93f, 0.95f, 0.98f);
        static readonly Color Roca = new Color(0.42f, 0.44f, 0.48f);
        static readonly Color Tronco = new Color(0.33f, 0.22f, 0.14f);
        static readonly Color Pino = new Color(0.1f, 0.26f, 0.2f);
        static readonly Color PinoNevado = new Color(0.75f, 0.82f, 0.85f);
        static readonly Color Madera = new Color(0.45f, 0.3f, 0.18f);
        static readonly Color Caja = new Color(0.55f, 0.4f, 0.22f);
        static readonly Color Hielo = new Color(0.65f, 0.8f, 0.9f);
        static readonly Color Metal = new Color(0.3f, 0.32f, 0.35f);
        static readonly Color Concreto = new Color(0.5f, 0.52f, 0.55f);
        static readonly Color Puerta = new Color(0.15f, 0.16f, 0.18f);
        static readonly Color Senal = new Color(0.8f, 0.15f, 0.12f);

        static Transform nivel;

        [MenuItem("Christmas Gear/Construir nivel del bosque")]
        public static void Construir()
        {
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            nivel = new GameObject("Nivel").transform;

            Ambiente();
            Terreno();
            Zona1();
            Zona2();
            Zona3();
            Zona4();
            Zona5();
            Decoracion();

            var superficie = nivel.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.BuildNavMesh();
            GuardarNavMesh(superficie);

            Personajes();
            Logica();
            Camaras();
            AspectoPS1();

            EditorSceneManager.SaveScene(escena, RutaEscena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ChristmasGear] Nivel del bosque construido en " + RutaEscena);
        }

        static void GuardarNavMesh(NavMeshSurface superficie)
        {
            if (superficie.navMeshData == null) return;
            const string ruta = "Assets/Scenes/Bosque_NavMesh.asset";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(superficie.navMeshData, ruta);
        }

        // ---------- utilidades ----------

        static GameObject Bloque(string nombre, Vector3 centro, Vector3 tam, Color color, bool cobertura = false, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(nivel, false);
            go.transform.position = centro;
            go.transform.localScale = tam;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(color, PatronDe(color), Mathf.Max(tam.x, tam.z) / 2.5f);
            go.isStatic = true;
            if (cobertura) go.AddComponent<Cobertura>();
            return go;
        }

        /// Textura según el material: así cada bloque del nivel recibe la suya sin repetirlo en cada llamada.
        static Patron PatronDe(Color c)
        {
            if (c == Nieve || c == Banco || c == PinoNevado) return Patron.Nieve;
            if (c == Roca || c == Concreto) return Patron.Roca;
            if (c == Tronco) return Patron.Corteza;
            if (c == Pino) return Patron.Follaje;
            if (c == Madera || c == Caja) return Patron.Madera;
            if (c == Hielo) return Patron.Hielo;
            if (c == Metal || c == Puerta) return Patron.Metal;
            return Patron.Liso;
        }

        /// Bloque apoyado en el suelo: pos es el centro de la base.
        static GameObject Suelo(string nombre, Vector3 pos, Vector3 tam, Color color, bool cobertura = false, float yaw = 0f)
            => Bloque(nombre, pos + Vector3.up * (tam.y * 0.5f), tam, color, cobertura, yaw);

        static void Muro(float x0, float z0, float x1, float z1, float alto = 3f)
        {
            Vector3 a = new Vector3(x0, 0f, z0), b = new Vector3(x1, 0f, z1);
            Vector3 centro = (a + b) * 0.5f;
            float largo = Vector3.Distance(a, b);
            float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            Suelo("BancoNieve", centro, new Vector3(1f, alto, largo + 1f), Banco, false, yaw);
        }

        static void Arbol(float x, float z, float escala = 1f)
        {
            var raiz = new GameObject("Pino").transform;
            raiz.SetParent(nivel, false);
            raiz.position = new Vector3(x, 0f, z);
            raiz.gameObject.isStatic = true;
            var tronco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tronco.transform.SetParent(raiz, false);
            tronco.transform.localPosition = new Vector3(0f, 1f * escala, 0f);
            tronco.transform.localScale = new Vector3(0.35f, 1f, 0.35f) * escala;
            tronco.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(Tronco, Patron.Corteza);
            tronco.isStatic = true;
            for (int i = 0; i < 3; i++)
            {
                float t = 1.6f - i * 0.45f;
                FabricaPersonajes.Pieza(PrimitiveType.Cube, raiz, new Vector3(0f, (1.6f + i * 1.1f) * escala, 0f),
                    new Vector3(t, 1.1f, t) * escala, i == 2 ? PinoNevado : Pino, new Vector3(0f, 45f + i * 20f, 0f), i == 2 ? Patron.Nieve : Patron.Follaje);
            }
        }

        static void FilaArboles(float x, float z0, float z1, float paso)
        {
            for (float z = z0; z <= z1; z += paso)
                Arbol(x + Mathf.Sin(z * 1.7f) * 0.6f, z, 1f + Mathf.Abs(Mathf.Sin(z)) * 0.4f);
        }

        static void Arbusto(float x, float z, float tam = 2f)
        {
            var e = FabricaPersonajes.CrearEscondite(new Vector3(x, 0f, z), new Vector3(tam, 1.3f, tam));
            e.transform.SetParent(nivel, true);
        }

        static void Monticulo(float x, float z)
        {
            var go = new GameObject("MonticuloNieve");
            go.transform.SetParent(nivel, false);
            go.transform.position = new Vector3(x, 0f, z);
            var caja = go.AddComponent<BoxCollider>();
            caja.isTrigger = true;
            caja.size = new Vector3(1.4f, 1f, 1.4f);
            caja.center = new Vector3(0f, 0.5f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.2f, 0.4f, 1.1f), Banco, patron: Patron.Nieve);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, go.transform, new Vector3(0.25f, 0.3f, 0.1f), new Vector3(0.5f, 0.35f, 0.5f), Color.white);
            go.AddComponent<MonticuloNieve>();
        }

        /// Montón de regalos donde Dorian toma la caja de regalo.
        static void Regalos(float x, float z)
        {
            var m = FabricaPersonajes.CrearMontonRegalos(new Vector3(x, 0f, z));
            m.transform.SetParent(nivel, true);
        }

        static DisparadorRadio Llamada(DisparadorRadio d, string estacion, float frecuencia, string[] lineas)
        {
            d.Estacion = estacion;
            d.Frecuencia = frecuencia;
            d.Lineas = lineas;
            return d;
        }

        static GameObject Volumen(string nombre, Vector3 centro, Vector3 tam)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(nivel, false);
            go.transform.position = centro;
            var caja = go.AddComponent<BoxCollider>();
            caja.isTrigger = true;
            caja.size = tam;
            return go;
        }

        // ---------- escenario ----------

        static void Ambiente()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.56f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.6f, 0.66f, 0.76f);
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 55f;
            RenderSettings.skybox = null;

            var sol = new GameObject("Luna").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 0.75f;
            sol.color = new Color(0.75f, 0.82f, 1f);
            sol.shadows = LightShadows.Hard;
            sol.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void Terreno()
        {
            Bloque("Suelo", new Vector3(0f, -0.5f, 60f), new Vector3(60f, 1f, 150f), Nieve);
            Muro(-7.5f, -3f, 7.5f, -3f);
        }

        static void Zona1()
        {
            Muro(-7.5f, -3f, -7.5f, 50f);
            Muro(7.5f, -3f, 7.5f, 50f);
            FilaArboles(-6f, 0f, 48f, 5f);
            FilaArboles(6f, 8f, 48f, 6f);
            Arbol(-4f, 8f); Arbol(3.5f, 10f);

            // Tronco caído: solo se pasa arrastrándose.
            var tronco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tronco.name = "TroncoCaido";
            tronco.transform.SetParent(nivel, false);
            tronco.transform.position = new Vector3(0f, 0.74f, 14f);
            tronco.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            tronco.transform.localScale = new Vector3(0.5f, 7.6f, 0.5f);
            tronco.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(Tronco, Patron.Corteza, 3f);
            tronco.isStatic = true;
            Suelo("RocaApoyo", new Vector3(-5.5f, 0f, 14f), new Vector3(1.2f, 0.6f, 1.2f), Roca);
            Suelo("RocaApoyo", new Vector3(5.5f, 0f, 14f), new Vector3(1.2f, 0.6f, 1.2f), Roca);
        }

        static void Zona2()
        {
            Arbusto(-5.3f, 30f);
            Arbusto(5.3f, 37f);
            Arbusto(-5f, 45f);
            Monticulo(3.5f, 23f);
            Monticulo(-5.5f, 39f);
            Regalos(-2.5f, 26f);
            Suelo("RocaCobertura", new Vector3(0f, 0f, 34f), new Vector3(2.6f, 1.5f, 1.2f), Roca, true);
            Suelo("Roca", new Vector3(2.5f, 0f, 42f), new Vector3(1.6f, 1.7f, 1.6f), Roca, false, 30f);
        }

        static void Zona3()
        {
            Muro(7.5f, 50f, 16.5f, 50f);
            Muro(-7.5f, 50f, -16.5f, 50f);
            Muro(-16.5f, 50f, -16.5f, 110f);
            Muro(16.5f, 50f, 16.5f, 110f);
            FilaArboles(-15f, 54f, 106f, 7f);

            // Cabaña de vigilancia.
            Suelo("Cabana", new Vector3(0f, 0f, 68f), new Vector3(8f, 3.2f, 6f), Madera, true);
            Bloque("Techo", new Vector3(0f, 3.6f, 68f), new Vector3(9f, 0.8f, 7f), new Color(0.25f, 0.18f, 0.12f));
            Bloque("TechoNieve", new Vector3(0f, 4.05f, 68f), new Vector3(9.2f, 0.15f, 7.2f), Banco);
            Bloque("Letrero", new Vector3(0f, 2.4f, 64.95f), new Vector3(2f, 0.6f, 0.1f), Senal);

            // Ruta oeste: cajas y arbusto.
            Suelo("Caja", new Vector3(-9f, 0f, 63f), new Vector3(1.4f, 1.5f, 1.4f), Caja, true);
            Suelo("Caja", new Vector3(-10f, 0f, 72f), new Vector3(1.4f, 1.5f, 1.4f), Caja, true, 15f);
            Suelo("Caja", new Vector3(-6f, 0f, 77f), new Vector3(1.2f, 1.5f, 1.2f), Caja, true);
            Arbusto(-12f, 80f, 2.2f);
            Monticulo(-12.5f, 56f);
            Regalos(-12f, 60f);

            // Ruta este: arroyo congelado protegido por un banco de nieve, con un puente que obliga a arrastrarse.
            Bloque("Arroyo", new Vector3(14f, 0.01f, 69f), new Vector3(4f, 0.02f, 36f), Hielo);
            Suelo("BancoArroyo", new Vector3(11.5f, 0f, 69f), new Vector3(0.8f, 1.5f, 30f), Banco);
            Bloque("Puente", new Vector3(14f, 0.62f, 70f), new Vector3(5f, 0.2f, 3f), Madera);
            Bloque("Baranda", new Vector3(14f, 1.2f, 68.6f), new Vector3(5f, 0.1f, 0.1f), Madera);
            Bloque("Baranda", new Vector3(14f, 1.2f, 71.4f), new Vector3(5f, 0.1f, 0.1f), Madera);
            Suelo("Apoyo", new Vector3(16f, 0f, 70f), new Vector3(0.4f, 0.55f, 3f), Madera);
        }

        static void Zona4()
        {
            // Valla con puerta lateral (x 9 a 11.5) y hueco inferior (x -11 a -9).
            Suelo("Valla", new Vector3(-13.75f, 0f, 100f), new Vector3(5.5f, 2.6f, 0.2f), Metal);
            Bloque("VallaHueco", new Vector3(-10f, 1.6f, 100f), new Vector3(2f, 2f, 0.2f), Metal);
            Suelo("Valla", new Vector3(-0.25f, 0f, 100f), new Vector3(18.5f, 2.6f, 0.2f), Metal);
            Suelo("Valla", new Vector3(14f, 0f, 100f), new Vector3(5f, 2.6f, 0.2f), Metal);
            Suelo("PosteReja", new Vector3(9f, 0f, 100f), new Vector3(0.3f, 2.9f, 0.3f), Senal);
            Suelo("PosteReja", new Vector3(11.5f, 0f, 100f), new Vector3(0.3f, 2.9f, 0.3f), Senal);

            Arbusto(-6f, 92f);
            Arbusto(5f, 90f);
            Arbusto(13.5f, 95f, 1.8f);
            Monticulo(0f, 88f);
            Suelo("RocaCobertura", new Vector3(-2f, 0f, 93f), new Vector3(2.2f, 1.5f, 1f), Roca, true);
            Suelo("Caja", new Vector3(-13f, 0f, 104f), new Vector3(1.4f, 1.5f, 1.4f), Caja, true);
        }

        static void Zona5()
        {
            Muro(12.5f, 110f, 16.5f, 110f);
            Muro(-12.5f, 110f, -16.5f, 110f);
            Muro(-12.5f, 110f, -12.5f, 129f);
            Muro(12.5f, 110f, 12.5f, 129f);

            Suelo("Base", new Vector3(0f, 0f, 130f), new Vector3(26f, 7f, 3f), Concreto);
            Suelo("PuertaBase", new Vector3(0f, 0f, 128.45f), new Vector3(2.6f, 3.2f, 0.15f), Puerta);
            Bloque("LogoCorporacion", new Vector3(0f, 5f, 128.4f), new Vector3(3f, 1f, 0.1f), Senal);

            Suelo("Caja", new Vector3(-6f, 0f, 118f), new Vector3(1.4f, 1.5f, 1.4f), Caja, true);
            Suelo("Caja", new Vector3(6f, 0f, 116f), new Vector3(1.4f, 1.5f, 1.4f), Caja, true, 20f);
            Suelo("Contenedor", new Vector3(-8.5f, 0f, 125f), new Vector3(2.5f, 1.6f, 4f), Metal, true);
            Arbusto(9f, 122f);
            Arbusto(4.5f, 126.5f, 1.6f);
            Monticulo(-10f, 114f);
            Regalos(-8f, 108f);
        }

        // ---------- decoración ----------

        static readonly Color NieveSucia = new Color(0.74f, 0.77f, 0.82f);
        static readonly Color Foco = new Color(1f, 0.85f, 0.45f);
        static readonly Color BarrilRojo = new Color(0.55f, 0.12f, 0.1f);
        static readonly Color[] ColoresLuces =
        {
            new Color(1f, 0.15f, 0.15f), new Color(0.2f, 1f, 0.3f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.5f, 1f)
        };

        static Transform Grupo(string nombre, Vector3 pos, float yaw = 0f)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(nivel, false);
            t.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            t.gameObject.isStatic = true;
            return t;
        }

        static void Decoracion()
        {
            // Bosque más denso detrás de los bancos de nieve.
            FilaArboles(-10.5f, 2f, 48f, 6f);
            FilaArboles(10.5f, 4f, 48f, 6.5f);
            FilaArboles(-19.5f, 52f, 108f, 7f);
            FilaArboles(19.5f, 55f, 108f, 7.5f);

            // Claro y sendero.
            Letrero(-2.5f, 1.2f);
            Tocon(2.5f, 4.5f); Tocon(-3f, 20.5f); Tocon(5.2f, 41f);
            Piedras(4.8f, 2f); Piedras(-5f, 24f); Piedras(6.2f, 27f); Piedras(-6.3f, 35f);
            Mancha(1.5f, 18f, 2.5f, 3.5f, Hielo, Patron.Hielo);
            Mancha(-1f, 36f, 3f, 2f, NieveSucia, Patron.Nieve);

            // Puesto de vigilancia.
            Bloque("Chimenea", new Vector3(2.5f, 4.4f, 69.5f), new Vector3(0.6f, 1.4f, 0.6f), Roca);
            Humo(new Vector3(2.5f, 5.2f, 69.5f));
            Luces(new Vector3(-4.4f, 3.05f, 64.4f), new Vector3(4.4f, 3.05f, 64.4f), 14);
            Farol(4.8f, 64.3f);
            Suelo("Lena", new Vector3(-4.6f, 0f, 70f), new Vector3(0.8f, 0.9f, 2.2f), Madera);
            Barril(4.8f, 72.6f);
            Tocon(-13.5f, 66f); Piedras(-14f, 90f);
            Mancha(-4f, 86f, 3f, 2.5f, Hielo, Patron.Hielo);

            // Valla.
            Farol(8f, 98.6f);
            Farol(-8.2f, 101.6f);
            Bloque("Aviso", new Vector3(3f, 1.6f, 99.85f), new Vector3(1.2f, 0.8f, 0.05f), Senal);

            // Entrada de la base.
            Farol(-3.2f, 127.4f);
            Farol(3.2f, 127.4f);
            Barril(10.5f, 127.5f); Barril(11.1f, 126.3f); Barril(-11f, 121f);
            Trineo(-2.8f, 119.5f);
            Luces(new Vector3(-12f, 6.6f, 128.4f), new Vector3(12f, 6.6f, 128.4f), 30);
            Bloque("Antena", new Vector3(8f, 8.5f, 130f), new Vector3(0.15f, 3f, 0.15f), Metal);
        }

        static void Tocon(float x, float z)
        {
            var t = Grupo("Tocon", new Vector3(x, 0f, z));
            FabricaPersonajes.Pieza(PrimitiveType.Cylinder, t, new Vector3(0f, 0.2f, 0f), new Vector3(0.6f, 0.2f, 0.6f), Tronco, patron: Patron.Corteza);
            FabricaPersonajes.Pieza(PrimitiveType.Cylinder, t, new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.03f, 0.62f), Banco, patron: Patron.Nieve);
        }

        static void Piedras(float x, float z)
        {
            var t = Grupo("Piedras", new Vector3(x, 0f, z), x * 37f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0f, 0.15f, 0f), new Vector3(0.5f, 0.3f, 0.45f), Roca, new Vector3(0f, 20f, 8f), Patron.Roca);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0.45f, 0.1f, 0.2f), new Vector3(0.3f, 0.2f, 0.3f), Roca, new Vector3(0f, 50f, 0f), Patron.Roca);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(-0.3f, 0.08f, 0.35f), new Vector3(0.25f, 0.16f, 0.2f), Roca, new Vector3(10f, 70f, 0f), Patron.Roca);
        }

        static void Mancha(float x, float z, float ancho, float largo, Color color, Patron patron)
        {
            var t = Grupo("Mancha", new Vector3(x, 0f, z), x * 23f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0f, 0.012f, 0f), new Vector3(ancho, 0.02f, largo), color, patron: patron);
        }

        static void Letrero(float x, float z)
        {
            var t = Grupo("Letrero", new Vector3(x, 0f, z), -15f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0f, 0.7f, 0f), new Vector3(0.12f, 1.4f, 0.12f), Madera, patron: Patron.Madera);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0.25f, 1.25f, 0f), new Vector3(0.8f, 0.3f, 0.06f), Madera, new Vector3(0f, 0f, -6f), Patron.Madera);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0.62f, 1.2f, 0f), new Vector3(0.12f, 0.2f, 0.07f), Senal);
        }

        static void Farol(float x, float z)
        {
            Suelo("Farol", new Vector3(x, 0f, z), new Vector3(0.15f, 2.6f, 0.15f), Metal);
            var t = Grupo("Lampara", new Vector3(x, 2.6f, z));
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0f, 0.15f, 0f), new Vector3(0.35f, 0.3f, 0.35f), Foco);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.08f, 0.45f), Metal, patron: Patron.Metal);
            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.transform.SetParent(t, false);
            luz.type = LightType.Point;
            luz.range = 7f;
            luz.intensity = 2.5f;
            luz.color = new Color(1f, 0.8f, 0.5f);
            luz.shadows = LightShadows.None;
        }

        static void Barril(float x, float z)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Barril";
            go.transform.SetParent(nivel, false);
            go.transform.position = new Vector3(x, 0.5f, z);
            go.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(BarrilRojo, Patron.Metal);
            go.isStatic = true;
            FabricaPersonajes.Pieza(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 1.02f, 0f), new Vector3(1.02f, 0.04f, 1.02f), Banco, patron: Patron.Nieve);
        }

        static void Trineo(float x, float z)
        {
            var t = Grupo("Trineo", new Vector3(x, 0f, z), 25f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.12f, 1.8f), Madera, patron: Patron.Madera);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(-0.4f, 0.12f, 0f), new Vector3(0.06f, 0.06f, 2f), Metal);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0.4f, 0.12f, 0f), new Vector3(0.06f, 0.06f, 2f), Metal);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, t, new Vector3(0f, 0.28f, 0.9f), new Vector3(0.9f, 0.4f, 0.08f), Madera, new Vector3(-20f, 0f, 0f), Patron.Madera);
            Color[] papel = { ColoresLuces[0], ColoresLuces[1], ColoresLuces[3] };
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-0.18f + i * 0.2f, 0.6f + (i == 1 ? 0.12f : 0f), -0.35f + i * 0.35f);
                float tam = 0.38f - i * 0.05f;
                FabricaPersonajes.Pieza(PrimitiveType.Cube, t, p, Vector3.one * tam, papel[i], new Vector3(0f, i * 25f, 0f));
                FabricaPersonajes.Pieza(PrimitiveType.Cube, t, p, new Vector3(tam * 1.02f, tam * 1.02f, 0.06f), Foco, new Vector3(0f, i * 25f, 0f));
            }
        }

        static void Luces(Vector3 a, Vector3 b, int n)
        {
            var t = Grupo("Luces", Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)(n - 1)) + Vector3.down * (Mathf.Abs(Mathf.Sin(i * 0.9f)) * 0.08f);
                FabricaPersonajes.Pieza(PrimitiveType.Cube, t, p, Vector3.one * 0.1f, ColoresLuces[i % ColoresLuces.Length]);
            }
        }

        // ---------- partículas ----------

        static Material MatParticula(Color c)
        {
            string ruta = $"Assets/Art/Materiales/M_Particula_{ColorUtility.ToHtmlStringRGB(c)}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetColor("_BaseColor", c);
            m.color = c;
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }

        static ParticleSystem Particulas(string nombre, Transform padre, Vector3 pos, Color color)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatParticula(color);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            main.loop = true;
            return ps;
        }

        /// Nieve que cae alrededor de Dorian. Vive como hija suya para cubrir siempre lo que muestra la cámara.
        static void Nevada(Transform dorian)
        {
            var ps = Particulas("Nevada", dorian, new Vector3(0f, 8f, 2f), Color.white);
            var main = ps.main;
            main.startLifetime = 7f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.maxParticles = 1500;
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = 180f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(26f, 0.5f, 24f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -1f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
        }

        static void Humo(Vector3 pos)
        {
            var ps = Particulas("Humo", nivel, Vector3.zero, new Color(0.55f, 0.56f, 0.6f));
            ps.transform.position = pos;
            ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var main = ps.main;
            main.startLifetime = 4f;
            main.startSpeed = 0.7f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = 6f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12f;
            sh.radius = 0.15f;
            var tam = ps.sizeOverLifetime;
            tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        }

        // ---------- personajes y lógica ----------

        static void Personajes()
        {
            var j = FabricaPersonajes.CrearJugador(new Vector3(0f, 0f, 2f));
            j.BolasNieve = 0;
            Nevada(j.transform);

            FabricaPersonajes.CrearGuardia(new Vector3(-4f, 0f, 26f), 0f,
                new[] { new Vector3(-4f, 0f, 26f), new Vector3(4f, 0f, 31f), new Vector3(-3f, 0f, 40f), new Vector3(3f, 0f, 46f) });
            FabricaPersonajes.CrearGuardia(new Vector3(-7f, 0f, 60f), 90f,
                new[] { new Vector3(-7f, 0f, 60f), new Vector3(7f, 0f, 60f) });
            FabricaPersonajes.CrearGuardia(new Vector3(8f, 0f, 76f), 180f, null, new[] { 180f, 90f, 0f, 90f });
            FabricaPersonajes.CrearGuardia(new Vector3(-13f, 0f, 96f), 90f,
                new[] { new Vector3(-13f, 0f, 96f), new Vector3(13f, 0f, 96f) });
            FabricaPersonajes.CrearGuardia(new Vector3(2f, 0f, 124.5f), 180f, null, new[] { 150f, 210f });
        }

        public const string RutaTitulos = "Assets/Art/Fuentes/BarlowCondensed-SemiBold.ttf";
        public const string RutaMono = "Assets/Art/Fuentes/ShareTechMono-Regular.ttf";

        static void Logica()
        {
            var gestorGo = new GameObject("GestorJuego");
            var gestor = gestorGo.AddComponent<GestorJuego>();
            var interfaz = gestorGo.AddComponent<Interfaz>();
            interfaz.FuenteTitulos = AssetDatabase.LoadAssetAtPath<Font>(RutaTitulos);
            interfaz.FuenteMono = AssetDatabase.LoadAssetAtPath<Font>(RutaMono);
            gestorGo.AddComponent<Radar>();
            gestorGo.AddComponent<DirectorAudio>();
            gestor.SiguienteEscena = "Fabrica";
            CrearCelda();

            // Recorrido de referencia hasta la puerta de la base. El radar no lo dibuja: solo marca su último punto como meta
            // y lo usa para saber qué parte del nivel abarcar.
            var guia = new GameObject("RutaGuia").AddComponent<RutaGuia>();
            guia.transform.SetParent(nivel, false);
            guia.Puntos = new[]
            {
                new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, 20f), new Vector3(-3.5f, 0f, 30f), new Vector3(-2.5f, 0f, 40f),
                new Vector3(0f, 0f, 50f), new Vector3(-6f, 0f, 56f), new Vector3(-8.5f, 0f, 66f), new Vector3(-8f, 0f, 75f),
                new Vector3(-11f, 0f, 84f), new Vector3(-10f, 0f, 96f), new Vector3(-10f, 0f, 101f), new Vector3(-8f, 0f, 108f),
                new Vector3(-4f, 0f, 116f), new Vector3(-3f, 0f, 122f), new Vector3(0f, 0f, 126.5f)
            };

            // Llamadas de Sebastian: una por zona, cada una en su estación y frecuencia.
            var radioInicial = new GameObject("RadioInicial").AddComponent<DisparadorRadio>();
            radioInicial.transform.SetParent(gestorGo.transform, false);
            Llamada(radioInicial, "EST. CLARO NORTE", 118.2f, new[]
            {
                "Sebastian|Dorian, ¿me escuchas? Soy Sebastian. Lograste salir del taller.",
                "Dorian|Sí. Los demás siguen adentro. Y Santa...",
                "Sebastian|Se lo llevaron a una base de la corporación, al otro lado del bosque. Tienes que llegar a la entrada sin que te vean.",
                "Sebastian|No eres un soldado. Agáchate con C, arrástrate con Z y métete en los arbustos para esconderte.",
                "Sebastian|Si un guardia te da la espalda, acércate agachado y sujétalo con E. Suelta E y vuelve a mantenerla para dormirlo, o pulsa H para que hable.",
                "Sebastian|Con X golpeas, pero hace ruido y un guardia que te ve de frente te bloquea. Con F lanzas bolas de nieve para distraerlos.",
                "Dorian|Entendido. Voy para allá."
            });
            gestor.RadioInicial = radioInicial;

            Llamada(Volumen("RadioSendero", new Vector3(0f, 1.5f, 18f), new Vector3(15f, 3f, 2f)).AddComponent<DisparadorRadio>(),
                "EST. PINO VIEJO", 121.45f, new[]
                {
                    "Sebastian|Te cambié de frecuencia, aquí nos oyen menos. Este sendero lo patrulla un guardia.",
                    "Sebastian|Junto a un montón de regalos, toma una caja con E y póntela o quítatela con G. Quieto, pasas por un regalo más.",
                    "Dorian|¿Una caja? ¿En serio?",
                    "Sebastian|En serio. Y recoge nieve en los montículos, te va a servir."
                });

            Llamada(Volumen("RadioPuesto", new Vector3(0f, 1.5f, 51.5f), new Vector3(15f, 3f, 2f)).AddComponent<DisparadorRadio>(),
                "EST. CABAÑA", 124.85f, new[]
                {
                    "Sebastian|Ese es el puesto de vigilancia. Tienes dos caminos: las cajas del oeste o el arroyo congelado del este.",
                    "Sebastian|El puente del arroyo es bajo. Tendrás que pasarlo arrastrándote.",
                    "Dorian|Elijo yo, entonces."
                });

            Llamada(Volumen("RadioValla", new Vector3(0f, 1.5f, 85f), new Vector3(33f, 3f, 2f)).AddComponent<DisparadorRadio>(),
                "EST. ALAMBRADA", 127.3f, new[]
                {
                    "Sebastian|Adelante está la valla. Hay una puerta lateral al este y un hueco abajo, al oeste.",
                    "Sebastian|Si te descubren, los guardias alertados te pueden alcanzar con el taser. Rompe su línea de visión.",
                    "Dorian|Entendido."
                });

            Llamada(Volumen("RadioBase", new Vector3(0f, 1.5f, 112f), new Vector3(25f, 3f, 2f)).AddComponent<DisparadorRadio>(),
                "EST. BASE GRIS", 130.05f, new[]
                {
                    "Sebastian|Esa es la entrada de la base. Un guardia vigila la puerta.",
                    "Sebastian|Busca la forma de llegar a la puerta sin que te vea.",
                    "Dorian|Voy a intentarlo."
                });

            var p0 = new GameObject("PuntoControl0").AddComponent<PuntoControl>();
            p0.transform.SetParent(nivel, false);
            p0.transform.position = new Vector3(0f, 0f, 2f);
            p0.Indice = 0;

            var p1 = Volumen("PuntoControl1", new Vector3(0f, 1.5f, 51.5f), new Vector3(15f, 3f, 2f)).AddComponent<PuntoControl>();
            p1.Indice = 1;
            var p2 = Volumen("PuntoControl2", new Vector3(0f, 1.5f, 103f), new Vector3(33f, 3f, 2f)).AddComponent<PuntoControl>();
            p2.Indice = 2;
            // El punto de reaparición es el centro del volumen, al nivel del suelo.
            p1.transform.position = new Vector3(0f, 0f, 51.5f);
            p1.GetComponent<BoxCollider>().center = new Vector3(0f, 1.5f, 0f);
            p2.transform.position = new Vector3(0f, 0f, 103f);
            p2.GetComponent<BoxCollider>().center = new Vector3(0f, 1.5f, 0f);

            Volumen("Meta", new Vector3(0f, 1f, 127f), new Vector3(3f, 2f, 2f)).AddComponent<Meta>();
        }

        static void Zona(string nombre, Vector3 centro, Vector3 tam, ModoCamara modo, Vector3 rot, Vector3 desplazamiento, Vector3 posicion, float fov, int prioridad = 0)
        {
            var z = Volumen(nombre, centro, tam).AddComponent<ZonaCamara>();
            z.Modo = modo;
            z.Rotacion = rot;
            z.Desplazamiento = desplazamiento;
            z.Posicion = posicion;
            z.CampoVision = fov;
            z.Prioridad = prioridad;
        }

        static void Camaras()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.farClipPlane = 80f;
            cam.nearClipPlane = 0.2f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            // Tercera persona desde arriba que sigue a Dorian en todo el nivel (valores en DirectorCamara).
            // Para un encuadre especial en un tramo, se agrega una ZonaCamara con Zona(...).
            var director = camGo.AddComponent<DirectorCamara>();
            // Versión transparente de cada material del nivel, guardada como asset para que el ejecutable la incluya.
            var opacos = new List<Material>();
            foreach (var r in nivel.GetComponentsInChildren<MeshRenderer>())
                foreach (var m in r.sharedMaterials)
                    if (m != null && !opacos.Contains(m)) opacos.Add(m);
            director.Opacos = opacos.ToArray();
            director.Transparentes = opacos.ConvertAll(Paleta.Transparente).ToArray();
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 9.5f, -4f), Quaternion.Euler(57f, 0f, 0f));
        }

        static void CrearCelda()
        {
            var raiz = new GameObject("Celda").transform;
            raiz.position = new Vector3(0f, -20f, 0f);

            // Cuarto de piedra.
            SueloCelda(raiz, "Suelo", new Vector3(0f, -0.1f, 0f), new Vector3(4f, 0.2f, 4f), Concreto);
            SueloCelda(raiz, "ParedFondo", new Vector3(0f, 1.2f, 2f), new Vector3(4f, 2.6f, 0.2f), Concreto);
            SueloCelda(raiz, "ParedIzq", new Vector3(-2f, 1.2f, 0f), new Vector3(0.2f, 2.6f, 4f), Concreto);
            SueloCelda(raiz, "ParedDer", new Vector3(2f, 1.2f, 0f), new Vector3(0.2f, 2.6f, 4f), Concreto);
            SueloCelda(raiz, "Techo", new Vector3(0f, 2.5f, 0f), new Vector3(4f, 0.2f, 4f), Concreto);
            SueloCelda(raiz, "Banco", new Vector3(0f, 0.25f, 1.2f), new Vector3(2.6f, 0.5f, 0.7f), Madera);

            var reja = new GameObject("Reja").transform;
            reja.SetParent(raiz, false);
            reja.localPosition = new Vector3(0f, 1.1f, -1.9f);
            for (int i = -4; i <= 4; i++)
            {
                var barra = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barra.name = "Barra";
                barra.transform.SetParent(reja, false);
                barra.transform.localPosition = new Vector3(i * 0.22f, 0f, 0f);
                barra.transform.localScale = new Vector3(0.08f, 1.2f, 0.08f);
                barra.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(Metal, Patron.Metal);
                barra.isStatic = false;
                Object.DestroyImmediate(barra.GetComponent<Collider>());
            }

            var interior = new GameObject("Interior").transform;
            interior.SetParent(raiz, false);
            interior.localPosition = new Vector3(0f, 0f, 0.2f);

            var camGo = new GameObject("CamaraCelda");
            camGo.transform.SetParent(raiz, false);
            camGo.transform.localPosition = new Vector3(0f, 1.3f, -1.2f);
            camGo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.depth = 10;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.04f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.SetActive(false);

            var luzGo = new GameObject("LuzCelda");
            luzGo.transform.SetParent(raiz, false);
            luzGo.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            var luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = 6f;
            luz.intensity = 1.4f;
            luz.color = new Color(1f, 0.85f, 0.65f);
            luz.shadows = LightShadows.None;

            Color[] trajes = { new Color(0.45f, 0.55f, 0.4f), new Color(0.5f, 0.45f, 0.35f), new Color(0.35f, 0.4f, 0.5f) };
            var cabezas = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                var preso = FabricaPersonajes.CrearPreso(raiz.position + new Vector3(-0.9f + i * 0.9f, 0f, 1.1f), 180f, trajes[i]);
                preso.transform.SetParent(raiz, true);
                var anim = preso.GetComponent<AnimadorPiezas>();
                if (anim != null) cabezas.Add(anim.Hueso(Articulacion.Cabeza));
            }

            var celda = raiz.gameObject.AddComponent<Celda>();
            celda.Interior = interior;
            celda.Camara = cam;
            celda.Reja = reja;
            celda.CabezasPresos = cabezas.ToArray();
        }

        static void SueloCelda(Transform padre, string nombre, Vector3 localPos, Vector3 tam, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = tam;
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(color, PatronDe(color), Mathf.Max(tam.x, tam.z) / 2.5f);
            go.isStatic = true;
        }

        /// Imagen de baja resolución sin suavizado, como en la época de PS1.
        static void AspectoPS1()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = 0.4f;
                urp.upscalingFilter = UpscalingFilterSelection.Point;
                urp.msaaSampleCount = 1;
                EditorUtility.SetDirty(urp);
            }
        }
    }
}
