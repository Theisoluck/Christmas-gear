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
    /// Genera la fábrica navideña. Menú: Christmas Gear > Construir fábrica.
    /// Como el bosque, la escena es un artefacto: se edita este script y se reconstruye.
    public static class ConstructorFabrica
    {
        public const string RutaEscena = "Assets/Scenes/Fabrica.unity";
        const string RutaNavMesh = "Assets/Scenes/Fabrica_NavMesh.asset";
        public const string RutaTitulos = "Assets/Art/Fuentes/BarlowCondensed-SemiBold.ttf";
        public const string RutaMono = "Assets/Art/Fuentes/ShareTechMono-Regular.ttf";

        static readonly Color SueloColor = new Color(0.26f, 0.28f, 0.32f);
        static readonly Color Concreto = new Color(0.36f, 0.38f, 0.42f);
        static readonly Color Acero = new Color(0.34f, 0.37f, 0.42f);
        static readonly Color Oxido = new Color(0.45f, 0.24f, 0.16f);
        static readonly Color Amarillo = new Color(0.85f, 0.62f, 0.12f);
        static readonly Color Rojo = new Color(0.7f, 0.14f, 0.12f);
        static readonly Color Verde = new Color(0.12f, 0.42f, 0.26f);
        static readonly Color Nieve = new Color(0.86f, 0.89f, 0.94f);
        static readonly Color Madera = new Color(0.45f, 0.3f, 0.18f);
        static readonly Color Cristal = new Color(0.18f, 0.38f, 0.46f);
        static readonly Color Negro = new Color(0.1f, 0.11f, 0.13f);

        static Transform nivel;
        static readonly List<CamaraVigilancia> camaras = new List<CamaraVigilancia>();
        static CompuertaEmergencia compuertaEmergencia;
        static SalidaEmergencia panelEmergencia;

        [MenuItem("Christmas Gear/Construir fábrica")]
        public static void Construir()
        {
            PrepararModeloJefe();
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            camaras.Clear();
            nivel = new GameObject("Nivel").transform;

            Ambiente();
            Terreno();
            Muelle();
            Linea();
            Almacen();
            Arena();
            Salida();
            Decoracion();

            var superficie = nivel.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.BuildNavMesh();
            GuardarNavMesh(superficie);
            AccesoPuzzle();
            CrearCompuerta();

            Personajes();
            Logica();
            CrearJefe();
            Camaras();
            AsignarCapas();

            EditorSceneManager.SaveScene(escena, RutaEscena);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ConstructorNivel.RutaEscena, true),
                new EditorBuildSettingsScene(RutaEscena, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[ChristmasGear] Fábrica construida en " + RutaEscena);
        }

        /// Texturas pixeladas y FBX sin luces ni cámaras: el modelo de Blender entra con el mismo
        /// aspecto PS1 que el resto de la fábrica.
        static void PrepararModeloJefe()
        {
            foreach (var guid in AssetDatabase.FindAssets("Jefe_ t:Texture2D"))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(ruta) is TextureImporter textura)
                {
                    textura.filterMode = FilterMode.Point;
                    textura.mipmapEnabled = false;
                    textura.textureCompression = TextureImporterCompression.Uncompressed;
                    textura.SaveAndReimport();
                }
            }
            if (AssetImporter.GetAtPath("Assets/Art/Models/JefeGigante.fbx") is ModelImporter modelo)
            {
                modelo.importCameras = false;
                modelo.importLights = false;
                modelo.meshCompression = ModelImporterMeshCompression.Off;
                modelo.SaveAndReimport();
            }
        }

        static void GuardarNavMesh(NavMeshSurface superficie)
        {
            if (superficie.navMeshData == null) return;
            AssetDatabase.DeleteAsset(RutaNavMesh);
            AssetDatabase.CreateAsset(superficie.navMeshData, RutaNavMesh);
        }

        // ---------- utilidades ----------

        static Patron PatronDe(Color c)
        {
            if (c == Nieve) return Patron.Nieve;
            if (c == SueloColor || c == Concreto) return Patron.Roca;
            if (c == Madera) return Patron.Madera;
            if (c == Acero || c == Oxido || c == Cristal || c == Negro) return Patron.Metal;
            return Patron.Liso;
        }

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

        /// Bloque apoyado en el suelo: pos es el centro de la base.
        static GameObject Suelo(string nombre, Vector3 pos, Vector3 tam, Color color, bool cobertura = false, float yaw = 0f)
            => Bloque(nombre, pos + Vector3.up * (tam.y * 0.5f), tam, color, cobertura, yaw);

        /// Muro transversal (parado en z) con hueco entre x0 y x1.
        static void MuroZ(float z, float x0, float x1, float alto = 4f)
            => Suelo("Muro", new Vector3((x0 + x1) * 0.5f, 0f, z), new Vector3(x1 - x0, alto, 0.6f), Concreto);

        /// Muro longitudinal (parado en x).
        static void MuroX(float x, float z0, float z1, float alto = 4f)
            => Suelo("Muro", new Vector3(x, 0f, (z0 + z1) * 0.5f), new Vector3(0.6f, alto, z1 - z0), Concreto);

        /// Pasillo central de 6 m con bahías a los lados. `huecos` son pares [entrada, salida] de z.
        static void Pasillo(float z0, float z1, params float[] huecos)
        {
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = 3f * lado;
                float inicio = z0;
                for (int i = 0; i + 1 < huecos.Length; i += 2)
                {
                    if (huecos[i] > inicio) MuroX(x, inicio, huecos[i], 3.2f);
                    inicio = huecos[i + 1];
                }
                if (inicio < z1) MuroX(x, inicio, z1, 3.2f);
            }
        }

        /// Flechas en el suelo que guían la mirada hacia el lector del primer puzle.
        static void Flecha(float z, float ancho)
        {
            Suelo("GuiaNieve", new Vector3(-ancho * 0.5f, 0f, z - 0.35f), new Vector3(0.16f, 0.06f, 0.9f), Amarillo, yaw: 42f);
            Suelo("GuiaNieve", new Vector3(ancho * 0.5f, 0f, z - 0.35f), new Vector3(0.16f, 0.06f, 0.9f), Amarillo, yaw: -42f);
        }

        /// Letra F dibujada con bloques en el suelo, legible desde el encuadre cenital.
        static void LetraF(float x, float z)
        {
            Suelo("SenalF", new Vector3(x - 0.35f, 0f, z), new Vector3(0.14f, 0.06f, 1f), Nieve);
            Suelo("SenalF", new Vector3(x, 0f, z + 0.43f), new Vector3(0.72f, 0.06f, 0.14f), Nieve);
            Suelo("SenalF", new Vector3(x, 0f, z + 0.08f), new Vector3(0.55f, 0.06f, 0.14f), Nieve);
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

        /// Una capa de render por estancia física. El suelo continuo se deja en la capa 0.
        static int CapaDe(Vector3 p)
        {
            // La arena es una sala de 16 m: todo lo que hay en ella comparte capa, aunque esté lejos del eje.
            if (p.z >= 130f && p.z < 180f) return p.z < 155f ? 11 : 12;
            if (p.x < -3.5f)
            {
                if (p.z < 38f) return 13;
                if (p.z < 90f) return 14;
                if (p.z < 130f) return 15;
                return 16;
            }
            if (p.x > 3.5f)
            {
                if (p.z < 38f) return 17;
                if (p.z < 90f) return 18;
                if (p.z < 130f) return 19;
                return 20;
            }
            if (p.z < 38f) return 8;
            if (p.z < 90f) return 9;
            if (p.z < 130f) return 10;
            if (p.z < 180f) return 11;
            return 12;
        }

        static void AsignarCapas()
        {
            foreach (var r in nivel.GetComponentsInChildren<Renderer>(true))
            {
                var go = r.gameObject;
                if (go.name == "SueloFabrica") continue;
                go.layer = go.GetComponentInParent<Jugador>() != null ? 31 : CapaDe(go.transform.position);
            }
            foreach (var z in nivel.GetComponentsInChildren<ZonaCamara>(true))
                z.Capa = CapaDe(z.transform.position);

            // Dorian y los guardias se crean fuera de Nivel, así que se asignan aparte.
            foreach (var j in Object.FindObjectsByType<Jugador>(FindObjectsSortMode.None))
                foreach (var r in j.GetComponentsInChildren<Renderer>(true))
                    r.gameObject.layer = 31;
            foreach (var g in Object.FindObjectsByType<Guardia>(FindObjectsSortMode.None))
                foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                    r.gameObject.layer = CapaDe(g.transform.position);
        }

        static CamaraVigilancia CrearCamara(string id, float x, float z, float yaw, float alcance = 9f)
        {
            var go = new GameObject("CamaraVigilancia_" + id);
            go.transform.SetParent(nivel, false);
            go.transform.position = new Vector3(x, 0f, z);
            // Cuerpo amarillo y lente roja, visibles y giratorios junto al cono en el suelo.
            var modelo = new GameObject("ModeloCamara").transform;
            modelo.SetParent(go.transform, false);
            modelo.localPosition = new Vector3(0f, 3.2f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, modelo, Vector3.zero, new Vector3(0.8f, 0.55f, 1.1f), Amarillo);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, modelo, new Vector3(0f, 0f, 0.6f), new Vector3(0.35f, 0.3f, 0.15f), Rojo);
            // Aro en el suelo: cambia de color con el estado de la cámara.
            var aro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            aro.name = "PuntoVista_" + id;
            aro.transform.SetParent(go.transform, false);
            aro.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            aro.transform.localScale = new Vector3(1.7f, 0.02f, 1.7f);
            UnityEngine.Object.DestroyImmediate(aro.GetComponent<Collider>());
            aro.isStatic = false;
            var camara = go.AddComponent<CamaraVigilancia>();
            camara.Id = id;
            camara.YawInicial = yaw;
            camara.Alcance = alcance;
            camara.Modelo = modelo;
            camara.Marcador = aro.GetComponent<Renderer>();
            camara.MaterialMarcadorNormal = Paleta.Mat(Amarillo);
            camara.MaterialMarcadorAlarma = Paleta.Mat(Rojo);
            camara.MaterialMarcadorApagado = Paleta.Mat(new Color(0.3f, 0.32f, 0.36f));
            camaras.Add(camara);
            return camara;
        }

        static void PanelCamaras(float x, float z)
        {
            var panel = Volumen("PanelCamaras", new Vector3(x, 1f, z), new Vector3(2f, 2f, 2f))
                .AddComponent<DispositivoCamaras>();
            panel.Camaras = camaras.ToArray();
            Bloque("CajaPanel", new Vector3(x, 1.2f, z - 0.5f), new Vector3(1f, 1.4f, 0.4f), Amarillo);
            Bloque("PantallaPanel", new Vector3(x, 1.4f, z - 0.72f), new Vector3(0.6f, 0.5f, 0.05f), Verde);
        }

        static void Documento(string nombre, float x, float z, string titulo, string texto)
        {
            var documento = Volumen(nombre, new Vector3(x, 1f, z), new Vector3(2f, 2f, 2f))
                .AddComponent<DocumentoFabrica>();
            documento.Titulo = titulo;
            documento.Texto = texto;
            Bloque("Papel", new Vector3(x, 0.06f, z), new Vector3(0.6f, 0.06f, 0.4f), Nieve);
        }

        static void Arma(TipoArma id, float x, float z, int cantidad)
        {
            var zona = Volumen("Arma" + id, new Vector3(x, 1f, z), new Vector3(1.8f, 2f, 1.8f))
                .AddComponent<RecolectableArma>();
            zona.Arma = id;
            zona.Cantidad = cantidad;
            Bloque("CajaArma", new Vector3(x, 0.45f, z), new Vector3(1f, 0.9f, 0.7f), Amarillo);
        }

        static void Monticulo(float x, float z)
        {
            var go = new GameObject("MonticuloNieve");
            go.transform.SetParent(nivel, false);
            go.transform.position = new Vector3(x, 0f, z);
            var zona = go.AddComponent<BoxCollider>();
            zona.isTrigger = true;
            zona.size = new Vector3(1.4f, 1f, 1.4f);
            zona.center = new Vector3(0f, 0.5f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.15f, 0f),
                new Vector3(1.2f, 0.4f, 1.1f), Nieve, patron: Patron.Nieve);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, go.transform, new Vector3(0.25f, 0.3f, 0.1f),
                new Vector3(0.5f, 0.35f, 0.5f), Color.white, patron: Patron.Nieve);
            go.AddComponent<MonticuloNieve>();
        }

        static void MontonRegalos(float x, float z)
        {
            var m = FabricaPersonajes.CrearMontonRegalos(new Vector3(x, 0f, z));
            m.transform.SetParent(nivel, true);
        }

        /// Lector y compuerta del muelle. Se crean después de hornear la NavMesh para que la puerta
        /// no cierre el paso en la navegación de los guardias cuando el jugador aún no la abre.
        static void AccesoPuzzle()
        {
            var lectorGo = Bloque("LectorNieve", new Vector3(0f, 1.5f, 34.5f), new Vector3(2.4f, 2.6f, 0.4f), Amarillo);
            lectorGo.isStatic = false;
            var lector = lectorGo.AddComponent<SensorNieveAcceso>();
            var luz = Bloque("LuzLector", new Vector3(0f, 2.9f, 34.2f), new Vector3(0.7f, 0.3f, 0.1f), Rojo);
            // Sin colisionador: la bola debe golpear el lector, no la bombilla que tiene delante.
            UnityEngine.Object.DestroyImmediate(luz.GetComponent<Collider>());
            luz.isStatic = false;
            lector.Luz = luz.GetComponent<Renderer>();
            lector.MaterialCerrado = Paleta.Mat(Rojo);
            lector.MaterialAbierto = Paleta.Mat(Verde);

            var puertaGo = Bloque("PuertaAcceso", new Vector3(0f, 1.75f, 38f), new Vector3(6f, 3.5f, 0.4f), Acero);
            puertaGo.isStatic = false;
            lector.Puerta = puertaGo.AddComponent<PuertaAcceso>();

            LetraF(1.6f, 26.5f);
            Flecha(29f, 0.9f);
            Flecha(31f, 0.9f);
            Flecha(33f, 0.9f);
        }

        static void Lampara(float x, float y, float z, Color color, float intensidad = 1.4f, float rango = 9f)
        {
            var go = new GameObject("Lampara");
            go.transform.SetParent(nivel, false);
            go.transform.position = new Vector3(x, y, z);
            var luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = color;
            luz.intensity = intensidad;
            luz.range = rango;
            luz.shadows = LightShadows.None;
            FabricaPersonajes.Pieza(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.15f, 0f),
                new Vector3(0.7f, 0.2f, 0.7f), Amarillo);
        }

        static void Cinta(float x, float z0, float z1)
        {
            Suelo("Cinta", new Vector3(x, 0f, (z0 + z1) * 0.5f), new Vector3(2.2f, 0.9f, z1 - z0), Negro, true);
            for (float z = z0 + 2f; z < z1; z += 4f)
                Bloque("Bulto", new Vector3(x, 1.05f, z), new Vector3(1.1f, 0.5f, 1.1f), Madera, yaw: 12f);
        }

        static void Estanteria(float x, float z, float yaw = 0f)
        {
            Suelo("Estanteria", new Vector3(x, 0f, z), new Vector3(1.4f, 2.6f, 5f), Acero, true, yaw);
            for (int i = -1; i <= 1; i++)
                Bloque("CajaAlmacen", new Vector3(x, 1f + (i + 1) * 0.7f, z), new Vector3(1.1f, 0.5f, 0.9f), Madera, yaw: yaw);
        }

        static void Regalo(float x, float z, Color color)
        {
            Suelo("Regalo", new Vector3(x, 0f, z), new Vector3(0.9f, 0.8f, 0.9f), color, true, 15f);
            Bloque("Lazo", new Vector3(x, 0.85f, z), new Vector3(0.16f, 0.12f, 0.95f), Nieve, yaw: 15f);
        }

        static void Pino(float x, float z)
        {
            var raiz = new GameObject("PinoFabrica").transform;
            raiz.SetParent(nivel, false);
            raiz.position = new Vector3(x, 0f, z);
            raiz.gameObject.isStatic = true;
            FabricaPersonajes.Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0f, 0.6f, 0f),
                new Vector3(0.25f, 0.6f, 0.25f), Madera, patron: Patron.Corteza);
            for (int i = 0; i < 2; i++)
                FabricaPersonajes.Pieza(PrimitiveType.Cube, raiz, new Vector3(0f, 1.3f + i * 0.8f, 0f),
                    new Vector3(1.5f - i * 0.5f, 0.9f, 1.5f - i * 0.5f), i == 1 ? Nieve : Verde,
                    new Vector3(0f, i * 25f, 0f), i == 1 ? Patron.Nieve : Patron.Follaje);
        }

        static DisparadorRadio Llamada(DisparadorRadio d, string estacion, float frecuencia, string[] lineas)
        {
            d.Estacion = estacion;
            d.Frecuencia = frecuencia;
            d.Lineas = lineas;
            return d;
        }

        static void ZonaFija(string nombre, Vector3 centro, Vector3 tam, Vector3 posicion,
            Vector3 objetivo, float fov, int prioridad = 0)
        {
            var z = Volumen(nombre, centro, tam).AddComponent<ZonaCamara>();
            z.Modo = ModoCamara.Fija;
            z.Posicion = posicion;
            z.Rotacion = Quaternion.LookRotation(objetivo - posicion).eulerAngles;
            z.CampoVision = fov;
            z.Prioridad = prioridad;
        }

        /// Habitaciones y zonas amplias: cámara en tercera persona que sigue a Dorian dentro de la estancia.
        static void ZonaSigue(string nombre, Vector3 centro, Vector3 tam, float altura, float distancia, float fov)
        {
            var z = Volumen(nombre, centro, tam).AddComponent<ZonaCamara>();
            z.Modo = ModoCamara.Sigue;
            z.Desplazamiento = new Vector3(0f, altura, -distancia);
            z.Rotacion = new Vector3(24f, 0f, 0f);
            z.CampoVision = fov;
            z.Prioridad = 1;
        }

        // ---------- escenario ----------

        static void Ambiente()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.31f, 0.38f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.24f, 0.27f, 0.33f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 60f;
            RenderSettings.skybox = null;

            var sol = new GameObject("LuzFabrica").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 0.55f;
            sol.color = new Color(0.8f, 0.86f, 1f);
            sol.shadows = LightShadows.Hard;
            sol.transform.rotation = Quaternion.Euler(48f, -25f, 0f);
        }

        static void Terreno()
        {
            Suelo("SueloFabrica", new Vector3(0f, -0.5f, 110f), new Vector3(30f, 1f, 235f), SueloColor);
            MuroX(-15f, -7f, 227f);
            MuroX(15f, -7f, 227f);
            MuroZ(-7f, -15f, 15f);
            MuroZ(227f, -15f, 15f);
        }

        static void Muelle()
        {
            // Exterior nevado: pasillo central de 6 m, camiones y contenedores en bahías laterales.
            Suelo("Muelle", new Vector3(0f, 0f, 6f), new Vector3(26f, 0.35f, 16f), Nieve);
            Pasillo(-7f, 38f, 14f, 22f, 26f, 34f);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -10f : 10f;
                Suelo("Camion", new Vector3(x, 0f, 10f + i * 9f), new Vector3(4f, 2.2f, 7f), Oxido, true);
                Bloque("Cabina", new Vector3(x, 2.5f, 7f + i * 9f), new Vector3(3.6f, 1.4f, 2f), Cristal);
                Suelo("Contenedor", new Vector3(x, 0f, 28f + i * 3f), new Vector3(3.5f, 2.6f, 7f), i == 0 ? Verde : Rojo, true);
            }
            Suelo("CasetaVigilancia", new Vector3(12f, 0f, 30f), new Vector3(4f, 2.8f, 4f), Acero, true);
            Bloque("VentanaCaseta", new Vector3(9.9f, 1.8f, 30f), new Vector3(0.2f, 1f, 2.4f), Cristal);
            MuroZ(38f, -15f, -3f);
            MuroZ(38f, 3f, 15f);
            Bloque("DintelMuelle", new Vector3(0f, 3.6f, 38f), new Vector3(6f, 0.8f, 0.6f), Acero);
            Suelo("CajaMuelle", new Vector3(-6f, 0f, 18f), new Vector3(2f, 1.2f, 2f), Madera, true);
            Suelo("CajaMuelle", new Vector3(6f, 0f, 30f), new Vector3(2f, 1.4f, 2f), Madera, true);
            Pino(-12f, 4f);
            Pino(12f, 2f);
            Monticulo(-2f, 8f);
            // Este montón queda a la vista del lector: recoger y lanzar sin cambiar de sitio.
            Monticulo(0f, 27f);
            MontonRegalos(3f, 18f);
            Documento("InstruccionLector", 0f, 30f, "LECTOR NIEVE",
                "Recoge nieve en el montón con E. Quédate mirando al lector amarillo y lanza con F desde cerca: el impacto abre la compuerta.");
            Volumen("EtapaAcceso", new Vector3(0f, 1.5f, 40f), new Vector3(6f, 3f, 3f))
                .AddComponent<DisparadorEtapaFabrica>().Desde = EtapaFabrica.Acceso;
            Lampara(-2f, 3.4f, 32f, new Color(1f, 0.78f, 0.5f));
            Lampara(3f, 3.4f, 20f, new Color(1f, 0.78f, 0.5f));
            CrearCamara("MuelleOeste", -1.8f, 30f, 180f);
            CrearCamara("MuelleEste", 1.8f, 14f, 0f);
            Documento("NotaMuelle", -13f, 18f, "ALBARÁN", "Solicitud 47: una carga navideña llega sin precinto. Firma: J. Arce.");
        }

        static void Linea()
        {
            // Cintas y maquinaria en bahías; el pasillo central queda despejado para patrullar.
            Cinta(-6f, 44f, 86f);
            Cinta(6f, 48f, 88f);
            Pasillo(38f, 90f, 46f, 54f, 70f, 78f);
            for (float z = 46f; z <= 84f; z += 12f)
            {
                Suelo("Maquina", new Vector3(-12f, 0f, z), new Vector3(3.5f, 2.4f, 4f), Acero, true);
                Suelo("Maquina", new Vector3(12f, 0f, z + 4f), new Vector3(3.5f, 2.4f, 4f), Acero, true);
            }
            Suelo("Armario", new Vector3(-10f, 0f, 74f), new Vector3(2f, 2.2f, 3f), Oxido, true);
            Suelo("CajaLinea", new Vector3(1.6f, 0f, 58f), new Vector3(1.8f, 1.2f, 1.8f), Madera, true);
            Suelo("CajaLinea", new Vector3(-1.6f, 0f, 80f), new Vector3(1.8f, 1.2f, 1.8f), Madera, true);
            MuroZ(90f, -15f, -3f);
            MuroZ(90f, 3f, 15f);
            Bloque("DintelLinea", new Vector3(0f, 3.6f, 90f), new Vector3(6f, 0.8f, 0.6f), Amarillo);
            var disparador = Volumen("EtapaInfiltracion", new Vector3(0f, 1.5f, 90f), new Vector3(6f, 3f, 3f))
                .AddComponent<DisparadorEtapaFabrica>();
            disparador.Desde = EtapaFabrica.Infiltracion;
            disparador.Mensaje = "Zona de armamento al norte";
            Lampara(0f, 4.2f, 52f, new Color(0.7f, 0.85f, 1f));
            Lampara(0f, 4.2f, 78f, new Color(0.7f, 0.85f, 1f));
            CrearCamara("LineaCentro", -1.8f, 66f, 0f);
            Documento("TurnoLinea", -2f, 66f, "TURNO NOCHE", "Nadie abre la cinta 2 sin autorización. Los bultos salen hacia el norte.");
        }

        static void Almacen()
        {
            for (int i = 0; i < 4; i++)
            {
                Estanteria(-11f, 96f + i * 8f);
                Estanteria(11f, 96f + i * 8f);
            }
            Pasillo(90f, 130f, 98f, 106f, 114f, 122f);
            Suelo("Terminal", new Vector3(-6f, 0f, 120f), new Vector3(2f, 1.4f, 1.2f), Cristal, true);
            Bloque("PantallaTerminal", new Vector3(-6f, 1.9f, 120f), new Vector3(1.6f, 1f, 0.15f), Verde);
            Suelo("MesaAlmacen", new Vector3(6f, 0f, 122f), new Vector3(3f, 1f, 1.6f), Madera, true);
            for (int i = 0; i < 3; i++) Regalo(2f + i * 1.6f, 104f, i == 1 ? Rojo : Verde);
            MuroZ(130f, -15f, -3f);
            MuroZ(130f, 3f, 15f);
            Bloque("DintelAlmacen", new Vector3(0f, 3.6f, 130f), new Vector3(6f, 0.8f, 0.6f), Rojo);
            var disparador = Volumen("EtapaAlmacen", new Vector3(0f, 1.5f, 130f), new Vector3(6f, 3f, 3f))
                .AddComponent<DisparadorEtapaFabrica>();
            disparador.Desde = EtapaFabrica.Almacen;
            disparador.Mensaje = "Zona de producción. Algo grande se mueve ahí";
            Lampara(0f, 4.2f, 102f, new Color(1f, 0.6f, 0.45f));
            Lampara(0f, 4.2f, 118f, new Color(1f, 0.6f, 0.45f));
            CrearCamara("AlmacenSur", 1.8f, 112f, 180f, 10f);
            PanelCamaras(-13f, 120f);
            Documento("Inventario", 7f, 116f, "INVENTARIO", "Espuma, nieve y humo. Todo de juguete. Ningún proyectil perfora chalecos.");
            Arma(TipoArma.Espuma, -9f, 100f, 4);
            Arma(TipoArma.Nieve, 9f, 100f, 3);
            Arma(TipoArma.Rifle, -9f, 118f, 5);
            Arma(TipoArma.Humo, 9f, 118f, 2);
            Arma(TipoArma.Senuelo, 6f, 120f, 3);
        }

        static void CrearJefe()
        {
            var go = new GameObject("JefeGigante");
            go.transform.SetParent(nivel, false);
            go.transform.position = new Vector3(0f, 0f, 166f);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var capsula = go.AddComponent<CapsuleCollider>();
            capsula.center = new Vector3(0f, 2.1f, 0f);
            capsula.height = 4.2f;
            capsula.radius = 0.9f;
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = 0.85f;
            agente.height = 4.2f;
            agente.speed = 2.3f;
            agente.acceleration = 6f;
            agente.angularSpeed = 180f;
            agente.stoppingDistance = 2.6f;
            agente.autoBraking = true;

            var jefe = go.AddComponent<JefeGigante>();
            // Modelo propio exportado desde Blender. Si no está importado, JefeGigante arma uno
            // con piezas propias para que la escena siga siendo jugable.
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/JefeGigante.fbx");
            if (modelo != null)
            {
                var instancia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
                // Unity renombra la raíz del FBX con el nombre del asset; EnlazarPivotes la usa como Raiz.
                instancia.transform.SetParent(go.transform, false);
                foreach (var renderer in instancia.GetComponentsInChildren<Renderer>())
                    if (renderer.sharedMaterial == null || renderer.sharedMaterial.mainTexture == null)
                        renderer.sharedMaterial = Paleta.Mat(Acero, Patron.Metal);
                jefe.AsignarVisual(instancia.transform);
            }
        }

        static void Arena()
        {
            // Recinto de 16 m para la pelea: más pequeño que la nave, con pilares para esquivar.
            MuroX(-8f, 134f, 178f, 3.6f);
            MuroX(8f, 134f, 178f, 3.6f);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -6f : 6f;
                float z = 145f + (i / 2) * 22f;
                Suelo("Pilar", new Vector3(x, 0f, z), new Vector3(1.8f, 4.2f, 1.8f), Acero, true);
            }
            Suelo("MaquinaArena", new Vector3(0f, 0f, 148f), new Vector3(3f, 1.6f, 2.4f), Oxido, true);
            Suelo("MaquinaArena", new Vector3(-4f, 0f, 172f), new Vector3(2.4f, 2f, 2.4f), Acero, true);
            Suelo("CajaArena", new Vector3(4f, 0f, 158f), new Vector3(1.8f, 1.4f, 1.8f), Madera, true);
            MuroZ(180f, -15f, -3f);
            MuroZ(180f, 3f, 15f);
            Bloque("DintelArena", new Vector3(0f, 3.6f, 180f), new Vector3(6f, 0.8f, 0.6f), Amarillo);
            Lampara(0f, 5.5f, 155f, new Color(1f, 0.5f, 0.35f), 2f, 12f);
            Lampara(0f, 5.5f, 172f, new Color(1f, 0.5f, 0.35f), 2f, 12f);

        }

        /// Se crea después de hornear la NavMesh: la reja cerrada no debe bloquear la navegación.
        static void CrearCompuerta()
        {
            var puertaGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            puertaGo.name = "CompuertaEmergencia";
            puertaGo.transform.SetParent(nivel, false);
            puertaGo.transform.position = new Vector3(0f, 1.6f, 180f);
            puertaGo.transform.localScale = new Vector3(6f, 3.2f, 0.5f);
            puertaGo.GetComponent<Renderer>().sharedMaterial = Paleta.Mat(Oxido, Patron.Metal);
            compuertaEmergencia = puertaGo.AddComponent<CompuertaEmergencia>();
            if (panelEmergencia != null) panelEmergencia.Compuerta = compuertaEmergencia;
        }

        static void Salida()
        {
            Pasillo(180f, 227f, 188f, 196f, 206f, 214f);
            for (int i = 0; i < 3; i++)
            {
                Suelo("Escritorio", new Vector3(-11f, 0f, 192f + i * 9f), new Vector3(2.6f, 1f, 1.4f), Madera, true);
                Bloque("Conducto", new Vector3(0f, 4.2f, 190f + i * 10f), new Vector3(4f, 0.6f, 0.6f), Acero);
            }
            // El panel queda antes de la reja: si estuviera al otro lado, Dorian no podría abrirla.
            Suelo("PanelSalida", new Vector3(3f, 0f, 176f), new Vector3(1f, 1.8f, 1.2f), Negro, true);
            panelEmergencia = Volumen("PanelEmergencia", new Vector3(3f, 1f, 176f), new Vector3(2f, 2f, 2f))
                .AddComponent<SalidaEmergencia>();
            Bloque("LuzPanel", new Vector3(2.4f, 1.4f, 176f), new Vector3(0.12f, 0.4f, 0.5f), Rojo);
            Bloque("SenalSalida", new Vector3(0f, 3f, 224f), new Vector3(3f, 0.8f, 0.2f), Verde);
            Volumen("MetaFabrica", new Vector3(0f, 1f, 222f), new Vector3(4f, 2f, 2f)).AddComponent<MetaFabrica>();
            Lampara(0f, 4f, 205f, new Color(0.6f, 1f, 0.7f));
            CrearCamara("Salida", -1.8f, 206f, 0f);
        }

        static void Decoracion()
        {
            // Guirnaldas y letreros: la navidad es decoración industrial, no un tono alegre.
            for (float z = 12f; z < 220f; z += 16f)
            {
                Color c = Mathf.FloorToInt(z / 16f) % 2 == 0 ? Rojo : Verde;
                Bloque("Guirnalda", new Vector3(-14.4f, 3.2f, z), new Vector3(0.2f, 0.2f, 3f), c);
                Bloque("Guirnalda", new Vector3(14.4f, 3.2f, z + 8f), new Vector3(0.2f, 0.2f, 3f), c);
            }
            Bloque("LetreroMuelle", new Vector3(0f, 3.15f, 37.6f), new Vector3(5f, 0.6f, 0.12f), Amarillo);
            Bloque("LetreroAlmacen", new Vector3(0f, 3.15f, 129.6f), new Vector3(4f, 0.6f, 0.12f), Rojo);
            Regalo(-13f, 24f, Rojo);
            Regalo(13f, 116f, Verde);
        }

        // ---------- actores y lógica ----------

        static void Personajes()
        {
            FabricaPersonajes.CrearJugador(new Vector3(0f, 0f, 2f));

            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 16f), 180f,
                new[] { new Vector3(0f, 0f, 16f), new Vector3(0f, 0f, 30f), new Vector3(2f, 0f, 32f) });
            FabricaPersonajes.CrearGuardia(new Vector3(-2f, 0f, 64f), 90f,
                new[] { new Vector3(-2f, 0f, 64f), new Vector3(-2f, 0f, 82f), new Vector3(2f, 0f, 82f) });
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 96f), 180f,
                new[] { new Vector3(0f, 0f, 96f), new Vector3(0f, 0f, 126f), new Vector3(2f, 0f, 126f) });
            FabricaPersonajes.CrearGuardia(new Vector3(-6f, 0f, 146f), 90f,
                new[] { new Vector3(-6f, 0f, 146f), new Vector3(-6f, 0f, 170f), new Vector3(6f, 0f, 170f) });
            FabricaPersonajes.CrearGuardia(new Vector3(0f, 0f, 190f), 180f,
                new[] { new Vector3(0f, 0f, 190f), new Vector3(0f, 0f, 214f), new Vector3(2f, 0f, 214f) });
        }

        static void Punto(int indice, float x, float z)
        {
            var go = new GameObject("PuntoControl" + indice);
            go.transform.SetParent(nivel, false);
            go.transform.position = new Vector3(x, 0f, z);
            var caja = go.AddComponent<BoxCollider>();
            caja.isTrigger = true;
            caja.size = new Vector3(6f, 3f, 2f);
            caja.center = new Vector3(0f, 1.5f, 0f);
            go.AddComponent<PuntoControl>().Indice = indice;
        }

        static void Logica()
        {
            var gestorGo = new GameObject("GestorJuego");
            var gestor = gestorGo.AddComponent<GestorJuego>();
            var interfaz = gestorGo.AddComponent<Interfaz>();
            interfaz.FuenteTitulos = AssetDatabase.LoadAssetAtPath<Font>(RutaTitulos);
            interfaz.FuenteMono = AssetDatabase.LoadAssetAtPath<Font>(RutaMono);
            interfaz.Nivel = "NIVEL 2: LA FÁBRICA";
            gestorGo.AddComponent<Radar>();
            gestorGo.AddComponent<DirectorAudio>();
            gestorGo.AddComponent<ControlMisionFabrica>();

            var guia = new GameObject("RutaGuia").AddComponent<RutaGuia>();
            guia.transform.SetParent(nivel, false);
            guia.Puntos = new[]
            {
                new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, 20f), new Vector3(0f, 0f, 38f),
                new Vector3(0f, 0f, 60f), new Vector3(0f, 0f, 90f), new Vector3(0f, 0f, 105f),
                new Vector3(0f, 0f, 130f), new Vector3(0f, 0f, 155f), new Vector3(0f, 0f, 180f),
                new Vector3(0f, 0f, 205f), new Vector3(0f, 0f, 222f)
            };

            var radioInicial = new GameObject("RadioFabrica").AddComponent<DisparadorRadio>();
            radioInicial.transform.SetParent(gestorGo.transform, false);
            Llamada(radioInicial, "INT. FÁBRICA 102.5", 102.5f, new[]
            {
                "Sebastian|Dorian, la corporación trae a Santa a esta fábrica. La entrada del bosque ya no sirve.",
                "Sebastian|Sigue las flechas amarillas hasta el montón junto al lector. Recoge con E, mira el lector rojo y lanza con F desde cerca.",
                "Dorian|¿Y después?",
                "Sebastian|La salida de emergencia se bloquea en cuanto salte la alarma. Busca el panel cuando todo acabe.",
                "Sebastian|Las cámaras giran por los pasillos. En el almacén hay un panel que corta su señal. Los guardias también te ven."
            });
            gestor.RadioInicial = radioInicial;

            Punto(0, 0f, 2f);
            Punto(1, 0f, 84f);
            Punto(2, 0f, 155f);
        }

        static void Camaras()
        {
            // MGS1: encuadre fijo por tramo, corte seco al cruzar el límite invisible y plano cerrado.
            // Cámaras a 5,2 m del suelo mirando en diagonal: el pasillo de 6 m llena la pantalla.
            // Las bahías tienen su propio encuadre para que Dorian no salga de plano al entrar en ellas.
            void Pasillo(string nombre, float z0, float z1, int lado, float fov = 45f, float ancho = 7f)
            {
                float zc = (z0 + z1) * 0.5f;
                ZonaFija(nombre, new Vector3(0f, 2f, zc), new Vector3(ancho, 6f, z1 - z0),
                    new Vector3(lado * 4.5f, 5.2f, zc - 6f), new Vector3(0f, 1f, zc + 2f), fov);
            }

            // Los cuartos laterales se juegan en tercera persona: la cámara va detrás de Dorian.
            void Bahia(string nombre, float z0, float z1, int lado, float fov = 55f)
            {
                float zc = (z0 + z1) * 0.5f;
                ZonaSigue(nombre, new Vector3(lado * 8.5f, 2f, zc), new Vector3(11f, 6f, z1 - z0),
                    2.6f, 3.4f, fov);
            }

            Pasillo("CamaraMuelle", -7f, 8f, 1);
            Pasillo("CamaraMuelleSur", 8f, 20f, -1);
            Pasillo("CamaraNieve", 20f, 32f, 1);
            Pasillo("CamaraLector", 32f, 40f, -1);
            Pasillo("CamaraLineaInicio", 40f, 54f, 1);
            Pasillo("CamaraLineaCentro", 54f, 68f, -1);
            Pasillo("CamaraLineaFin", 68f, 82f, 1);
            Pasillo("CamaraLineaSalida", 82f, 92f, -1);
            Pasillo("CamaraAlmacenSur", 92f, 106f, 1);
            Pasillo("CamaraAlmacenNorte", 106f, 120f, -1);
            Pasillo("CamaraAlmacenFin", 120f, 132f, 1);
            // La arena es un cuarto: tercera persona con la cámara más alta para ver al gigante.
            ZonaSigue("CamaraArenaAcceso", new Vector3(0f, 2f, 139f), new Vector3(16f, 6f, 14f), 3.2f, 4.5f, 55f);
            ZonaSigue("CamaraArenaCentro", new Vector3(0f, 2f, 153f), new Vector3(16f, 6f, 14f), 3.2f, 4.5f, 58f);
            ZonaSigue("CamaraArenaJefe", new Vector3(0f, 2f, 167f), new Vector3(16f, 6f, 14f), 3.6f, 5.2f, 60f);
            ZonaSigue("CamaraArenaSalida", new Vector3(0f, 2f, 178f), new Vector3(16f, 6f, 8f), 3.2f, 4.5f, 55f);
            Pasillo("CamaraSalida", 182f, 198f, -1);
            Pasillo("CamaraSalidaFin", 198f, 216f, 1);
            Pasillo("CamaraMeta", 216f, 229f, -1);

            Bahia("CamaraMuelleOeste", 13f, 23f, -1);
            Bahia("CamaraMuelleEste", 25f, 35f, 1);
            Bahia("CamaraLineaOeste", 45f, 55f, -1);
            Bahia("CamaraLineaEste", 69f, 79f, 1);
            Bahia("CamaraAlmacenOeste", 97f, 107f, -1);
            Bahia("CamaraAlmacenEste", 113f, 123f, 1);
            Bahia("CamaraPanelCamaras", 114f, 124f, -1, 50f);
            Bahia("CamaraSalidaOeste", 187f, 197f, -1);
            Bahia("CamaraSalidaEste", 205f, 215f, 1);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.farClipPlane = 80f;
            cam.nearClipPlane = 0.2f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            var director = camGo.AddComponent<DirectorCamara>();

            var opacos = new List<Material>();
            foreach (var r in nivel.GetComponentsInChildren<MeshRenderer>())
                foreach (var m in r.sharedMaterials)
                    if (m != null && !opacos.Contains(m)) opacos.Add(m);
            director.Opacos = opacos.ToArray();
            director.Transparentes = opacos.ConvertAll(Paleta.Transparente).ToArray();
            cam.fieldOfView = 45f;
            Vector3 inicio = new Vector3(4.5f, 5.2f, -5.5f);
            camGo.transform.SetPositionAndRotation(inicio,
                Quaternion.LookRotation(new Vector3(0f, 1f, 2.5f) - inicio));
        }
    }
}
