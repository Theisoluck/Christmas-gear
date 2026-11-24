using ChristmasGear.Juego;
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
            go.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(color);
            go.isStatic = true;
            if (cobertura) go.AddComponent<Cobertura>();
            return go;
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
            tronco.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(Tronco);
            tronco.isStatic = true;
            for (int i = 0; i < 3; i++)
            {
                float t = 1.6f - i * 0.45f;
                FabricaPersonajes.Pieza(PrimitiveType.Cube, raiz, new Vector3(0f, (1.6f + i * 1.1f) * escala, 0f),
                    new Vector3(t, 1.1f, t) * escala, i == 2 ? PinoNevado : Pino, new Vector3(0f, 45f + i * 20f, 0f));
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
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.2f, 0.4f, 1.1f), Banco);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, go.transform, new Vector3(0.25f, 0.3f, 0.1f), new Vector3(0.5f, 0.35f, 0.5f), Color.white);
            go.AddComponent<MonticuloNieve>();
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
            tronco.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(Tronco);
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
            Suelo("RocaCobertura", new Vector3(0f, 0f, 34f), new Vector3(2.6f, 1.2f, 1.2f), Roca, true);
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
            Suelo("Caja", new Vector3(-9f, 0f, 63f), new Vector3(1.4f, 1.1f, 1.4f), Caja, true);
            Suelo("Caja", new Vector3(-10f, 0f, 72f), new Vector3(1.4f, 1.1f, 1.4f), Caja, true, 15f);
            Suelo("Caja", new Vector3(-6f, 0f, 77f), new Vector3(1.2f, 1.1f, 1.2f), Caja, true);
            Arbusto(-12f, 80f, 2.2f);
            Monticulo(-12.5f, 56f);

            // Ruta este: arroyo congelado protegido por un banco de nieve, con un puente que obliga a arrastrarse.
            Bloque("Arroyo", new Vector3(14f, 0.01f, 69f), new Vector3(4f, 0.02f, 36f), Hielo);
            Suelo("BancoArroyo", new Vector3(11.5f, 0f, 69f), new Vector3(0.8f, 1.25f, 30f), Banco);
            Bloque("Puente", new Vector3(14f, 0.62f, 70f), new Vector3(5f, 0.2f, 3f), Madera);
            Bloque("Baranda", new Vector3(14f, 1.2f, 68.6f), new Vector3(5f, 0.1f, 0.1f), Madera);
            Bloque("Baranda", new Vector3(14f, 1.2f, 71.4f), new Vector3(5f, 0.1f, 0.1f), Madera);
            Suelo("Apoyo", new Vector3(16f, 0f, 70f), new Vector3(0.4f, 0.55f, 3f), Madera);
        }

        static void Zona4()
        {
            // Valla con puerta lateral (x 9 a 11.5) y hueco inferior (x -11 a -9).
            Suelo("Valla", new Vector3(-13.75f, 0f, 100f), new Vector3(5.5f, 2.6f, 0.2f), Metal);
            Bloque("VallaHueco", new Vector3(-10f, 1.75f, 100f), new Vector3(2f, 1.7f, 0.2f), Metal);
            Suelo("Valla", new Vector3(-0.25f, 0f, 100f), new Vector3(18.5f, 2.6f, 0.2f), Metal);
            Suelo("Valla", new Vector3(14f, 0f, 100f), new Vector3(5f, 2.6f, 0.2f), Metal);
            Suelo("PosteReja", new Vector3(9f, 0f, 100f), new Vector3(0.3f, 2.9f, 0.3f), Senal);
            Suelo("PosteReja", new Vector3(11.5f, 0f, 100f), new Vector3(0.3f, 2.9f, 0.3f), Senal);

            Arbusto(-6f, 92f);
            Arbusto(5f, 90f);
            Arbusto(13.5f, 95f, 1.8f);
            Monticulo(0f, 88f);
            Suelo("RocaCobertura", new Vector3(-2f, 0f, 93f), new Vector3(2.2f, 1.2f, 1f), Roca, true);
            Suelo("Caja", new Vector3(-13f, 0f, 104f), new Vector3(1.4f, 1.1f, 1.4f), Caja, true);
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

            Suelo("Caja", new Vector3(-6f, 0f, 118f), new Vector3(1.4f, 1.1f, 1.4f), Caja, true);
            Suelo("Caja", new Vector3(6f, 0f, 116f), new Vector3(1.4f, 1.1f, 1.4f), Caja, true, 20f);
            Suelo("Contenedor", new Vector3(-8.5f, 0f, 125f), new Vector3(2.5f, 1.6f, 4f), Metal, true);
            Arbusto(9f, 122f);
            Arbusto(4.5f, 126.5f, 1.6f);
            Monticulo(-10f, 114f);
        }

        // ---------- personajes y lógica ----------

        static void Personajes()
        {
            var j = FabricaPersonajes.CrearJugador(new Vector3(0f, 0f, 2f));
            j.BolasNieve = 0;

            FabricaPersonajes.CrearGuardia(new Vector3(-4f, 0f, 26f), 0f,
                new[] { new Vector3(-4f, 0f, 26f), new Vector3(4f, 0f, 31f), new Vector3(-3f, 0f, 40f), new Vector3(3f, 0f, 46f) });
            FabricaPersonajes.CrearGuardia(new Vector3(-7f, 0f, 60f), 90f,
                new[] { new Vector3(-7f, 0f, 60f), new Vector3(7f, 0f, 60f) });
            FabricaPersonajes.CrearGuardia(new Vector3(8f, 0f, 76f), 180f, null, new[] { 180f, 90f, 0f, 90f });
            FabricaPersonajes.CrearGuardia(new Vector3(-13f, 0f, 96f), 90f,
                new[] { new Vector3(-13f, 0f, 96f), new Vector3(13f, 0f, 96f) });
            FabricaPersonajes.CrearGuardia(new Vector3(2f, 0f, 124.5f), 180f, null, new[] { 150f, 210f });
        }

        static void Logica()
        {
            var gestorGo = new GameObject("GestorJuego");
            var gestor = gestorGo.AddComponent<GestorJuego>();
            gestorGo.AddComponent<Interfaz>();

            var radioInicial = new GameObject("RadioInicial").AddComponent<DisparadorRadio>();
            radioInicial.transform.SetParent(gestorGo.transform, false);
            radioInicial.Lineas = new[]
            {
                "Contacto|Dorian, ¿me escuchas? Habla tu contacto. Lograste salir del taller.",
                "Dorian|Sí. Los demás siguen adentro. Y Santa...",
                "Contacto|Se lo llevaron a una base de la corporación, al otro lado del bosque. Tienes que llegar a la entrada sin que te vean.",
                "Contacto|No eres un soldado. Agáchate con C, arrástrate con Z y escóndete en los arbustos con E.",
                "Contacto|Si un guardia te da la espalda, acércate agachado y usa E para dejarlo fuera de combate. Con F lanzas bolas de nieve para distraerlos.",
                "Dorian|Entendido. Voy para allá."
            };
            gestor.RadioInicial = radioInicial;

            var radioBase = Volumen("RadioBase", new Vector3(0f, 1.5f, 112f), new Vector3(25f, 3f, 2f)).AddComponent<DisparadorRadio>();
            radioBase.Lineas = new[]
            {
                "Contacto|Esa es la entrada de la base. Un guardia vigila la puerta.",
                "Contacto|Busca la forma de llegar a la puerta sin que te vea.",
                "Dorian|Voy a intentarlo."
            };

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
            camGo.AddComponent<DirectorCamara>();
            camGo.transform.SetPositionAndRotation(new Vector3(5f, 5f, -4f), Quaternion.Euler(25f, -20f, 0f));

            Zona("CamClaro", new Vector3(0f, 5f, 9f), new Vector3(16f, 12f, 24f), ModoCamara.MiraJugador,
                Vector3.zero, Vector3.zero, new Vector3(0f, 5.5f, -2.5f), 55f);
            Zona("CamSendero", new Vector3(0f, 5f, 35.5f), new Vector3(16f, 12f, 31f), ModoCamara.Sigue,
                new Vector3(55f, 20f, 0f), new Vector3(0f, 9f, -6.5f), Vector3.zero, 50f);
            Zona("CamPuesto", new Vector3(0f, 5f, 68f), new Vector3(34f, 12f, 36f), ModoCamara.Sigue,
                new Vector3(60f, 0f, 0f), new Vector3(0f, 12f, -7f), Vector3.zero, 50f, 1);
            Zona("CamArroyo", new Vector3(14.25f, 5f, 69f), new Vector3(5.5f, 12f, 32f), ModoCamara.Sigue,
                new Vector3(55f, -20f, 0f), new Vector3(0f, 7f, -5f), Vector3.zero, 55f, 2);
            Zona("CamValla", new Vector3(0f, 5f, 98f), new Vector3(34f, 12f, 24f), ModoCamara.Sigue,
                new Vector3(60f, 0f, 0f), new Vector3(0f, 12f, -7f), Vector3.zero, 50f);
            Zona("CamEntrada", new Vector3(0f, 5f, 120f), new Vector3(26f, 12f, 20f), ModoCamara.MiraJugador,
                Vector3.zero, Vector3.zero, new Vector3(0f, 8f, 107f), 50f);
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
