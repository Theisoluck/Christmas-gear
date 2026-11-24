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
}
