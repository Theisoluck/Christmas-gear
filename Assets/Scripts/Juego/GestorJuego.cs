using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChristmasGear.Juego
{
    public enum EstadoJuego { Titulo, Radio, Jugando, Pausa, Celda, MisionFallida, Fin }

    /// Flujo del juego: título, radio, juego, pausa, derrota, fin y puntos de control.
    public class GestorJuego : MonoBehaviour
    {
        /// Lo que dura la secuencia de la celda antes de "Misión fallida".
        public const float DuracionCelda = 3f;

        public static GestorJuego Instancia { get; private set; }
        public static bool PermiteControl => Instancia == null || Instancia.Estado == EstadoJuego.Jugando;

        static int puntoActual = -1;
        static int bolasGuardadas;
        static readonly HashSet<string> radiosVistos = new HashSet<string>();
        static string radioPendiente;
        static float frecuenciaAnterior = LlamadaRadio.DialMin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico()
        {
            Instancia = null;
            ReiniciarPartida();
        }

        /// Olvida el progreso de la partida: punto de control, bolas, llamadas vistas, la pendiente y la última frecuencia.
        public static void ReiniciarPartida()
        {
            puntoActual = -1;
            bolasGuardadas = 0;
            radiosVistos.Clear();
            radioPendiente = null;
            frecuenciaAnterior = LlamadaRadio.DialMin;
            MetaRevelada = false;
            TiempoRevelada = 0f;
        }

        /// Un guardia interrogado ya dijo dónde está Santa: el radar marca la meta. Sobrevive a la reaparición.
        public static bool MetaRevelada { get; private set; }
        public static float TiempoRevelada { get; private set; }

        public static void RevelarMeta()
        {
            if (MetaRevelada) return;
            MetaRevelada = true;
            TiempoRevelada = Time.time;
        }

        /// Llamada que espera a que termine la alerta. Sobrevive a la reaparición.
        public static string RadioPendiente => radioPendiente;

        public DisparadorRadio RadioInicial;

        /// Escena que sigue al final de esta. Vacía por defecto: el constructor del bosque la apunta a la fábrica.
        public string SiguienteEscena = "";

        public EstadoJuego Estado { get; private set; } = EstadoJuego.Titulo;
        public LlamadaRadio Llamada { get; private set; }

        /// Segundos reales desde que Dorian fue encerrado.
        public float TiempoCelda { get; private set; }

        void Awake() => Instancia = this;
        void OnDestroy() { if (Instancia == this) { Instancia = null; Time.timeScale = 1f; } }

        void Start()
        {
            Controles.Asegurar();
            if (puntoActual >= 0)
            {
                var punto = BuscarPunto(puntoActual);
                if (punto != null && Jugador.Actual != null)
                    Jugador.Actual.Colocar(punto.transform.position, bolasGuardadas);
                Estado = EstadoJuego.Jugando;
            }
            else
            {
                Estado = EstadoJuego.Titulo;
            }
        }

        static PuntoControl BuscarPunto(int indice)
        {
            foreach (var p in FindObjectsByType<PuntoControl>())
                if (p.Indice == indice) return p;
            return null;
        }

        void Update()
        {
            Time.timeScale = Estado == EstadoJuego.Jugando ? 1f : 0f;

            switch (Estado)
            {
                case EstadoJuego.Titulo:
                    if (Controles.Presionado(Controles.Confirmar)) Jugar();
                    else if (Controles.Presionado(Controles.Pausa)) Salir();
                    break;
                case EstadoJuego.Radio:
                    // El juego está detenido durante la radio: la llamada avanza en tiempo real.
                    ActualizarLlamada(Time.unscaledDeltaTime);
                    if (Controles.Presionado(Controles.Avanzar)) AvanzarRadio();
                    break;
                case EstadoJuego.Jugando:
                    if (Controles.Presionado(Controles.Pausa)) Estado = EstadoJuego.Pausa;
                    else if (radioPendiente != null && !AlertaActiva) AbrirPendiente();
                    break;
                case EstadoJuego.Pausa:
                    if (Controles.Presionado(Controles.Pausa)) Estado = EstadoJuego.Jugando;
                    else if (Controles.Presionado(Controles.Reiniciar)) Recargar();
                    else if (Controles.Presionado(Controles.Titulo)) VolverAlTitulo();
                    break;
                case EstadoJuego.Celda:
                    // El juego está detenido: la secuencia corre en tiempo real.
                    TiempoCelda += Time.unscaledDeltaTime;
                    if (Celda.Instancia != null) Celda.Instancia.Animar(TiempoCelda);
                    if (TiempoCelda >= DuracionCelda) Estado = EstadoJuego.MisionFallida;
                    break;
                case EstadoJuego.MisionFallida:
                    if (Controles.Presionado(Controles.Confirmar)) Recargar();
                    else if (Controles.Presionado(Controles.Pausa)) VolverAlTitulo();
                    break;
                case EstadoJuego.Fin:
                    if (Controles.Presionado(Controles.Confirmar)) ContinuarDesdeFin();
                    break;
            }
        }

        public void RegistrarPunto(int indice)
        {
            if (indice <= puntoActual) return;
            puntoActual = indice;
            bolasGuardadas = Jugador.Actual != null ? Jugador.Actual.BolasNieve : 0;
        }

        /// Empieza la partida desde el título: registra el primer punto de control y abre la llamada inicial.
        public void Jugar()
        {
            RegistrarPunto(0);
            Estado = EstadoJuego.Jugando;
            if (RadioInicial != null) MostrarRadio(RadioInicial);
        }

        static bool AlertaActiva => DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase != FaseAlerta.Normal;

        void AbrirPendiente()
        {
            foreach (var r in FindObjectsByType<DisparadorRadio>())
            {
                if (r.name != radioPendiente) continue;
                MostrarRadio(r);
                return;
            }
            radioPendiente = null;
        }

        /// Avanza la escritura y suena un pitido con el tono de quien habla mientras aparecen letras.
        void ActualizarLlamada(float dt)
        {
            int indice = Llamada.Indice;
            int antes = Llamada.LetrasVisibles;
            bool hablaba = Llamada.Fase == FaseLlamada.Hablando;
            Llamada.Actualizar(dt);
            if (hablaba && Llamada.Fase == FaseLlamada.Hablando && Llamada.Indice == indice
                && PitidoTexto.Debe(Llamada.Texto, antes, Llamada.LetrasVisibles))
                DirectorAudio.Instancia.Pitido(Llamada.Hablante);
        }

        /// Espacio en la radio: salta la sintonía, completa la línea o pasa a la siguiente. Al final cuelga.
        public void AvanzarRadio()
        {
            if (Estado != EstadoJuego.Radio || Llamada == null) return;
            DirectorAudio.Instancia.DetenerVoz();
            if (Llamada.Fase == FaseLlamada.Sintonizando) DirectorAudio.Instancia.DetenerEfectos();
            Llamada.Avanzar();
            if (Llamada.Fase != FaseLlamada.Terminada) return;
            Estado = EstadoJuego.Jugando;
            DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipChasquido);
        }

        public void MostrarRadio(DisparadorRadio radio)
        {
            if (radio == null || radio.Lineas == null || radio.Lineas.Length == 0) return;
            if (radiosVistos.Contains(radio.name)) return;
            // En plena alerta no se interrumpe al jugador: la llamada espera a que la alerta vuelva a Normal.
            if (AlertaActiva)
            {
                radioPendiente = radio.name;
                return;
            }
            radiosVistos.Add(radio.name);
            if (radioPendiente == radio.name) radioPendiente = null;
            Llamada = new LlamadaRadio(radio.Estacion, radio.Frecuencia, frecuenciaAnterior, radio.Lineas);
            frecuenciaAnterior = radio.Frecuencia;
            Estado = EstadoJuego.Radio;
            DirectorAudio.Instancia.Reproducir(DirectorAudio.Instancia.ClipEstatica);
        }

        /// Dorian se quedó sin vida o perdió el forcejeo: va a la celda. Solo actúa mientras se juega.
        public static void Encerrar()
        {
            if (Instancia == null || Instancia.Estado != EstadoJuego.Jugando) return;
            Instancia.TiempoCelda = 0f;
            Instancia.Estado = EstadoJuego.Celda;
            if (Celda.Instancia != null) Celda.Instancia.Iniciar(Jugador.Actual);
        }

        public void Terminar()
        {
            if (Estado == EstadoJuego.Jugando) Estado = EstadoJuego.Fin;
        }

        /// Al terminar el bosque se entra en la fábrica con la partida reiniciada; sin escena siguiente se vuelve al título.
        static void ContinuarDesdeFin()
        {
            if (Instancia == null || string.IsNullOrEmpty(Instancia.SiguienteEscena))
            {
                VolverAlTitulo();
                return;
            }
            string escena = Instancia.SiguienteEscena;
            Time.timeScale = 1f;
            ReiniciarPartida();
            SceneManager.LoadScene(escena);
        }

        static void Recargar()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        static void VolverAlTitulo()
        {
            ReiniciarPartida();
            Recargar();
        }

        static void Salir()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
