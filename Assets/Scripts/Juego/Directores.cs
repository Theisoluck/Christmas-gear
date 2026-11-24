using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Alerta global del nivel. Se crea sola la primera vez que se necesita.
    public class DirectorAlerta : MonoBehaviour
    {
        public const float DuracionAlerta = 10f;
        public const float DuracionEvasion = 15f;
        const float IntervaloAviso = 1f;

        static DirectorAlerta instancia;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => instancia = null;

        public static DirectorAlerta Instancia
        {
            get
            {
                if (instancia == null) instancia = new GameObject("DirectorAlerta").AddComponent<DirectorAlerta>();
                return instancia;
            }
        }

        public static bool Existe => instancia != null;

        readonly SistemaAlerta sistema = new SistemaAlerta(DuracionAlerta, DuracionEvasion);
        float tiempoAviso;

        public FaseAlerta Fase => sistema.Fase;
        public float Restante => sistema.Restante;

        void Awake() => instancia = this;
        void OnDestroy() { if (instancia == this) instancia = null; }

        public void Disparar(Vector3 posicion)
        {
            sistema.Disparar();
            Avisar(posicion);
        }

        public void Avistamiento(Vector3 posicion)
        {
            if (tiempoAviso > 0f) return;
            Avisar(posicion);
        }

        void Avisar(Vector3 posicion)
        {
            tiempoAviso = IntervaloAviso;
            foreach (var g in Guardia.Todos) g.Cerebro.AlertaGlobal(posicion);
        }

        void Update()
        {
            if (!GestorJuego.PermiteControl) return;
            tiempoAviso -= Time.deltaTime;
            bool alguienVe = false;
            foreach (var g in Guardia.Todos)
                if (g.Estado == EstadoGuardia.Alertado && g.ViendoJugador) alguienVe = true;

            if (sistema.Actualizar(Time.deltaTime, alguienVe) && sistema.Fase == FaseAlerta.Normal)
            {
                foreach (var g in Guardia.Todos) g.Cerebro.FinAlerta();
                if (Jugador.Actual != null) Jugador.Actual.OlvidarVisto();
            }
        }
    }

    public enum ModoCamara { Fija, MiraJugador, Sigue }

    /// Volumen del nivel que define el encuadre de la cámara mientras Dorian está dentro.
    [RequireComponent(typeof(BoxCollider))]
    public class ZonaCamara : MonoBehaviour
    {
        public ModoCamara Modo = ModoCamara.Sigue;
        public Vector3 Posicion;
        public Vector3 Rotacion = new Vector3(55f, 0f, 0f);
        public Vector3 Desplazamiento = new Vector3(0f, 9f, -6f);
        public float CampoVision = 50f;
        public int Prioridad;

        public bool Contiene(Vector3 p) => GetComponent<BoxCollider>().bounds.Contains(p + Vector3.up * 0.5f);
    }

    /// Mueve la cámara principal según la zona donde está Dorian. Los cambios de zona son cortes.
    [RequireComponent(typeof(Camera))]
    public class DirectorCamara : MonoBehaviour
    {
        ZonaCamara actual;
        readonly List<ZonaCamara> zonas = new List<ZonaCamara>();
        Camera cam;

        void Start()
        {
            cam = GetComponent<Camera>();
            zonas.AddRange(FindObjectsByType<ZonaCamara>());
            zonas.Sort((a, b) => b.Prioridad.CompareTo(a.Prioridad));
        }

        void LateUpdate()
        {
            var j = Jugador.Actual;
            if (j == null) return;
            Vector3 p = j.transform.position;

            bool corte = false;
            if (actual == null || !actual.Contiene(p))
            {
                foreach (var z in zonas)
                {
                    if (!z.Contiene(p)) continue;
                    if (z != actual) { actual = z; corte = true; }
                    break;
                }
            }
            if (actual == null) return;

            cam.fieldOfView = actual.CampoVision;
            float suave = corte ? 1f : 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            switch (actual.Modo)
            {
                case ModoCamara.Fija:
                    transform.SetPositionAndRotation(actual.Posicion, Quaternion.Euler(actual.Rotacion));
                    break;
                case ModoCamara.MiraJugador:
                    transform.position = actual.Posicion;
                    var mira = Quaternion.LookRotation(j.transform.position + Vector3.up * 0.5f - actual.Posicion);
                    transform.rotation = Quaternion.Slerp(transform.rotation, mira, suave);
                    break;
                case ModoCamara.Sigue:
                    transform.rotation = Quaternion.Euler(actual.Rotacion);
                    Vector3 offset = Quaternion.Euler(0f, actual.Rotacion.y, 0f) * actual.Desplazamiento;
                    transform.position = Vector3.Lerp(transform.position, p + offset, suave);
                    break;
            }
        }
    }
}
