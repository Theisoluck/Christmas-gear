using ChristmasGear.Nucleo;
using UnityEngine;
using UnityEngine.AI;

namespace ChristmasGear.Juego
{
    /// Guardia gigante de la fábrica: modelo propio, dos patrones de ataque y ventana de contraataque.
    /// No comparte malla ni animador con los guardias normales.
    [RequireComponent(typeof(NavMeshAgent))]
    public class JefeGigante : MonoBehaviour
    {
        public Transform Visual;
        public float VelPersecucion = 2.3f;
        public float DistanciaAtaque = 3.2f;
        public float AlcanceVista = 12f;

        public CerebroJefe Cerebro { get; } = new CerebroJefe();
        AnimadorJefe animador;
        /// Se crea de forma diferida porque el constructor de escena trabaja fuera de Play.
        public AnimadorJefe Animador => animador != null ? animador : animador = GetComponent<AnimadorJefe>() ?? gameObject.AddComponent<AnimadorJefe>();
        public bool Derrotado => Cerebro.Vida.Derrotada;
        public FaseJefe Fase => Cerebro.Fase;
        public bool VentanaAbierta => Cerebro.VentanaAbierta;

        static readonly Color Traje = new Color(0.19f, 0.28f, 0.24f);
        static readonly Color Pelo = new Color(0.92f, 0.93f, 0.95f);
        static readonly Color Rojo = new Color(0.72f, 0.12f, 0.14f);
        static readonly Color Oro = new Color(0.95f, 0.72f, 0.2f);
        static readonly Color Acero = new Color(0.42f, 0.46f, 0.5f);

        NavMeshAgent agente;
        bool notificado;
        bool ventanaAnterior;
        bool enCombate;

        void Awake()
        {
            agente = GetComponent<NavMeshAgent>();
            animador = GetComponent<AnimadorJefe>();
            if (animador == null) animador = gameObject.AddComponent<AnimadorJefe>();
            if (Visual == null) ConstruirVisual();
            EnlazarPivotes();
        }

        void OnEnable()
        {
            Cerebro.Reiniciar();
            notificado = false;
            enCombate = false;
            if (DirectorAudio.Existe) DirectorAudio.Instancia.ModoCombate = false;
        }

        /// El constructor de escena asigna el modelo importado de Blender antes de entrar en Play.
        public void AsignarVisual(Transform modelo)
        {
            Visual = modelo;
            EnlazarPivotes();
        }

        void EnlazarPivotes()
        {
            if (Visual == null) return;
            bool raizEncontrada = false;
            foreach (var t in Visual.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Raiz": Animador.Raiz = t; raizEncontrada = true; break;
                    case "Torso": Animador.Torso = t; break;
                    case "Cabeza": Animador.Cabeza = t; break;
                    case "HombroIzq": Animador.HombroIzq = t; break;
                    case "HombroDer": Animador.HombroDer = t; break;
                    case "PiernaIzq": Animador.PiernaIzq = t; break;
                    case "PiernaDer": Animador.PiernaDer = t; break;
                }
            }
            // Unity llama "JefeGigante" a la raíz del FBX en lugar de conservar "Raiz".
            if (!raizEncontrada) Animador.Raiz = Visual;
        }

        /// Modelo de respaldo si no se importó el FBX: un autómata de nieve con pinzas y lazo navideño.
        /// No es un guardia escalado: tiene otra silueta, otros materiales y otros pivotes.
        void ConstruirVisual()
        {
            Visual = new GameObject("Visual").transform;
            Visual.SetParent(transform, false);
            var raiz = Hijo("Raiz", Visual);
            var torso = Hijo("Torso", raiz);
            torso.localPosition = new Vector3(0f, 2.1f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, torso, Vector3.zero, new Vector3(1.9f, 1.9f, 1.2f), Traje);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, torso, new Vector3(0f, 0.85f, 0f), new Vector3(2.1f, 0.28f, 1.35f), Pelo);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, torso, new Vector3(0f, 0.1f, 0.68f), new Vector3(0.55f, 0.55f, 0.25f), Rojo);

            var cabeza = Hijo("Cabeza", torso);
            cabeza.localPosition = new Vector3(0f, 1.35f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, cabeza, Vector3.zero, Vector3.one * 1.05f, Pelo);
            FabricaPersonajes.Pieza(PrimitiveType.Cylinder, cabeza, new Vector3(0f, 0.62f, 0f), new Vector3(1.15f, 0.2f, 1.15f), Rojo);
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, cabeza, new Vector3(-0.25f, 0.1f, 0.5f), Vector3.one * 0.16f, new Color(0.1f, 0.1f, 0.12f));
            FabricaPersonajes.Pieza(PrimitiveType.Sphere, cabeza, new Vector3(0.25f, 0.1f, 0.5f), Vector3.one * 0.16f, new Color(0.1f, 0.1f, 0.12f));
            FabricaPersonajes.Pieza(PrimitiveType.Cube, cabeza, new Vector3(-0.35f, 0.78f, 0f), new Vector3(0.5f, 0.12f, 0.16f), Oro, new Vector3(0f, 0f, 35f));
            FabricaPersonajes.Pieza(PrimitiveType.Cube, cabeza, new Vector3(0.35f, 0.78f, 0f), new Vector3(0.5f, 0.12f, 0.16f), Oro, new Vector3(0f, 0f, -35f));

            var izq = Hijo("HombroIzq", torso);
            izq.localPosition = new Vector3(-1.25f, 0.65f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, izq, new Vector3(0f, -0.65f, 0f), new Vector3(0.55f, 1.5f, 0.55f), Acero);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, izq, new Vector3(0f, -1.45f, 0.1f), new Vector3(0.7f, 0.4f, 0.8f), Rojo);
            var der = Hijo("HombroDer", torso);
            der.localPosition = new Vector3(1.25f, 0.65f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, der, new Vector3(0f, -0.65f, 0f), new Vector3(0.55f, 1.5f, 0.55f), Acero);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, der, new Vector3(0f, -1.45f, 0.1f), new Vector3(0.7f, 0.4f, 0.8f), Rojo);

            var piernaIzq = Hijo("PiernaIzq", raiz);
            piernaIzq.localPosition = new Vector3(-0.5f, 1.25f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, piernaIzq, new Vector3(0f, -0.6f, 0f), new Vector3(0.65f, 1.4f, 0.7f), Traje);
            var piernaDer = Hijo("PiernaDer", raiz);
            piernaDer.localPosition = new Vector3(0.5f, 1.25f, 0f);
            FabricaPersonajes.Pieza(PrimitiveType.Cube, piernaDer, new Vector3(0f, -0.6f, 0f), new Vector3(0.65f, 1.4f, 0.7f), Traje);
        }

        static Transform Hijo(string nombre, Transform padre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            return go.transform;
        }

        void Update()
        {
            if (!GestorJuego.PermiteControl) return;
            float dt = Time.deltaTime;
            var j = Jugador.Actual;
            float distancia = j == null ? 999f : Vector3.Distance(transform.position, j.transform.position);
            var accion = Cerebro.Actualizar(dt, distancia, Viendo(j));

            if (ventanaAnterior != Cerebro.VentanaAbierta)
            {
                ventanaAnterior = Cerebro.VentanaAbierta;
                if (ventanaAnterior) ControlMisionFabrica.Instancia?.Avisar("¡Gigante descubierto! Pulsa X cerca de él");
            }

            if (Cerebro.Fase == FaseJefe.Intro)
            {
                if (j != null) MirarA(j.transform.position, dt);
            }
            else if (!Derrotado && j != null)
            {
                if (!enCombate)
                {
                    enCombate = true;
                    if (DirectorAudio.Existe) DirectorAudio.Instancia.ModoCombate = true;
                    ControlMisionFabrica.Instancia?.Avisar("El guardia gigante se pone en marcha");
                }
                MirarA(j.transform.position, dt);
                if (Cerebro.Fase == FaseJefe.Acechar && distancia > DistanciaAtaque - 0.4f && agente.isOnNavMesh)
                {
                    agente.isStopped = false;
                    agente.speed = VelPersecucion;
                    agente.SetDestination(j.transform.position);
                }
                else if (agente.isOnNavMesh) agente.isStopped = true;
            }

            if (accion == AccionJefe.GolpePesado)
            {
                if (j != null && distancia <= 3.6f)
                {
                    j.RecibirGolpe(transform.position);
                    j.RecibirDano(9);
                }
                if (DirectorAudio.Existe) DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipGolpe, 1f);
            }
            else if (accion == AccionJefe.Barrido)
            {
                if (j != null && distancia <= 4.6f)
                {
                    j.RecibirGolpe(transform.position);
                    j.RecibirDano(7);
                }
                if (DirectorAudio.Existe) DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipGolpe, 0.8f);
            }

            Animador.SetFase(Cerebro.Fase);
            if (Derrotado && !notificado) Derrotar();
        }

        bool Viendo(Jugador j)
        {
            if (j == null || j.EscondidoEfectivo || j.ConCaja) return false;
            Vector3 desde = transform.position + Vector3.up * 3.2f;
            Vector3 hasta = j.Centro;
            if (!Vision.Ve(desde, transform.forward, hasta, AlcanceVista, 60f)) return false;
            return !Physics.Linecast(desde, hasta, out _, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        void MirarA(Vector3 destino, float dt)
        {
            Vector3 hacia = destino - transform.position;
            hacia.y = 0f;
            if (hacia.sqrMagnitude < 0.0001f) return;
            Quaternion objetivo = Quaternion.LookRotation(hacia);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, objetivo, 90f * dt);
        }

        /// Impactos de juguete: llenan la postura y pueden abrir la ventana antes del barrido.
        public bool RecibirImpacto(float impacto)
        {
            if (Derrotado) return false;
            bool abre = Cerebro.RecibirImpacto(impacto);
            Animador.Golpeado();
            if (abre) ControlMisionFabrica.Instancia?.Avisar("¡Gigante desestabilizado! Pulsa X");
            return abre;
        }

        /// Contraataque de Dorian con X: solo funciona durante la ventana.
        public bool Contraatacar()
        {
            bool exito = Cerebro.Contraatacar();
            if (exito) Animador.Contraatacado();
            if (exito && Derrotado) Derrotar();
            return exito;
        }

        void Derrotar()
        {
            notificado = true;
            if (agente.isOnNavMesh) agente.ResetPath();
            if (DirectorAudio.Existe)
            {
                DirectorAudio.Instancia.ModoCombate = false;
                DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipAlarma, 1f);
            }
            ControlMisionFabrica.Instancia?.DerrotarJefe();
            ControlMisionFabrica.Instancia?.Avisar("Alarma general: abre la salida de emergencia");
        }
    }
}
