using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Cámara de seguridad giratoria. Conecta las reglas puras de Vigilancia con la alerta del nivel.
    /// El cono se dibuja en el suelo y cambia de color cuando descubre a Dorian.
    public class CamaraVigilancia : MonoBehaviour
    {
        public float Alcance = 9f;
        public float AnguloMedio = 45f;
        public float YawInicial;
        public float Altura = 3.2f;
        public string Id = "CÁMARA";
        /// Distancia horizontal a la que Dorian pasa desapercibido junto al punto ciego de la cámara.
        public float RadioPuntoCiego = Vigilancia.RadioPuntoCiego;
        /// Pieza visible que gira con el cono para que se vea hacia dónde mira.
        public Transform Modelo;
        /// Aro en el suelo que señala la posición de la cámara.
        public Renderer Marcador;
        public Material MaterialMarcadorNormal;
        public Material MaterialMarcadorAlarma;
        public Material MaterialMarcadorApagado;

        public Vigilancia Cerebro { get; private set; }
        public bool Activa => Cerebro != null && Cerebro.Activa;
        public bool Detectando => Cerebro != null && Cerebro.Detectado;

        static readonly Color ColorNormal = new Color(1f, 0.78f, 0.25f);
        static readonly Color ColorAlarma = new Color(1f, 0.2f, 0.15f);
        static readonly Color ColorApagada = new Color(0.35f, 0.37f, 0.4f);

        Transform cono;
        MeshRenderer rendererCono;
        Material materialNormal;
        Material materialAlarma;
        Material materialApagada;

        void Awake()
        {
            Cerebro = new Vigilancia(Alcance, AnguloMedio, YawInicial);
            CrearCono();
        }

        void CrearCono()
        {
            materialNormal = Paleta.Transparente(Paleta.Mat(ColorNormal));
            materialAlarma = Paleta.Transparente(Paleta.Mat(ColorAlarma));
            materialApagada = Paleta.Transparente(Paleta.Mat(ColorApagada));
            if (MaterialMarcadorNormal == null) MaterialMarcadorNormal = Paleta.Mat(ColorNormal);
            if (MaterialMarcadorAlarma == null) MaterialMarcadorAlarma = Paleta.Mat(ColorAlarma);
            if (MaterialMarcadorApagado == null) MaterialMarcadorApagado = Paleta.Mat(ColorApagada);

            var go = new GameObject("ConoCamara");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.06f - Altura, 0f);
            var filtro = go.AddComponent<MeshFilter>();
            filtro.sharedMesh = MallaCono();
            rendererCono = go.AddComponent<MeshRenderer>();
            rendererCono.sharedMaterial = materialNormal;
            rendererCono.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cono = go.transform;
        }

        Mesh MallaCono()
        {
            const int segmentos = 24;
            var vertices = new Vector3[segmentos + 2];
            var triangulos = new int[segmentos * 3];
            for (int i = 0; i <= segmentos; i++)
            {
                float angulo = (-AnguloMedio + 2f * AnguloMedio * i / segmentos) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(angulo) * Alcance, 0f, Mathf.Cos(angulo) * Alcance);
            }
            for (int i = 0; i < segmentos; i++)
            {
                triangulos[i * 3] = 0;
                triangulos[i * 3 + 1] = i + 1;
                triangulos[i * 3 + 2] = i + 2;
            }
            var malla = new Mesh { name = "Cono" + Id, vertices = vertices, triangles = triangulos };
            malla.RecalculateNormals();
            return malla;
        }

        void Update()
        {
            if (Cerebro == null || !GestorJuego.PermiteControl) return;

            bool enAlarma = DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase != FaseAlerta.Normal;
            if (Cerebro.EnAlarma != enAlarma) Cerebro.PonerAlarma(enAlarma);

            Vector3 origen = transform.position + Vector3.up * Altura;
            var j = Jugador.Actual;
            bool detectado = false;
            if (j != null)
            {
                float factor = Camuflaje.Alcance(Alcance, j.Postura, j.EscondidoEfectivo, j.CajaEfectiva, j.Moviendose)
                    / Mathf.Max(Alcance, 0.01f);
                bool puntoCiego = Vigilancia.EnPuntoCiego(origen, j.Centro, RadioPuntoCiego);
                bool libre = !puntoCiego && !Escondite.BloqueaLinea(origen, j.Centro)
                    && LineaLibre(origen, j.Centro, j.transform);
                detectado = Cerebro.Actualizar(Time.deltaTime, origen, j.Centro, libre, factor);
                if (detectado)
                {
                    DirectorAlerta.Instancia.Disparar(j.transform.position);
                    ControlMisionFabrica.Instancia?.Avisar(Id + ": te han visto");
                    if (DirectorAudio.Existe) DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipChasquido);
                }
            }
            else
            {
                Cerebro.Actualizar(Time.deltaTime, origen, origen + Vector3.forward * 100f, false);
            }

            if (cono != null) cono.localRotation = Quaternion.Euler(0f, Cerebro.Yaw, 0f);
            if (Modelo != null) Modelo.localRotation = Quaternion.Euler(0f, Cerebro.Yaw, 0f);
            if (rendererCono != null)
                rendererCono.sharedMaterial = !Cerebro.Activa ? materialApagada
                    : Cerebro.EnAlarma || detectado ? materialAlarma : materialNormal;
            if (Marcador != null)
                Marcador.sharedMaterial = !Cerebro.Activa ? MaterialMarcadorApagado
                    : Cerebro.EnAlarma || detectado ? MaterialMarcadorAlarma : MaterialMarcadorNormal;
        }

        static bool LineaLibre(Vector3 desde, Vector3 hasta, Transform objetivo)
        {
            if (!Physics.Linecast(desde, hasta, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return true;
            return hit.transform == objetivo || hit.transform.IsChildOf(objetivo);
        }

        public void Desactivar()
        {
            Cerebro.Desactivar();
            if (cono != null) cono.gameObject.SetActive(false);
        }

        public void Reactivar()
        {
            Cerebro.Reactivar();
            if (cono != null) cono.gameObject.SetActive(true);
        }

        public void Reiniciar()
        {
            Cerebro.Reiniciar();
            if (cono != null) cono.gameObject.SetActive(true);
        }
    }
}
