using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChristmasGear.Juego
{
    public enum EstadoJuego { Titulo, Radio, Jugando, Pausa, Atrapado, Fin }

    /// Flujo del juego: título, radio, juego, pausa, derrota, fin y puntos de control.
    public class GestorJuego : MonoBehaviour
    {
        const float DuracionAtrapado = 2.5f;

        public static GestorJuego Instancia { get; private set; }
        public static bool PermiteControl => Instancia == null || Instancia.Estado == EstadoJuego.Jugando;

        static int puntoActual = -1;
        static int bolasGuardadas;
        static readonly HashSet<string> radiosVistos = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico()
        {
            Instancia = null;
            puntoActual = -1;
            bolasGuardadas = 0;
            radiosVistos.Clear();
        }

        public DisparadorRadio RadioInicial;

        public EstadoJuego Estado { get; private set; } = EstadoJuego.Titulo;
        public string[] LineasRadio { get; private set; }
        public int LineaActual { get; private set; }

        float tiempoAtrapado;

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
                    if (Controles.Presionado(Controles.Confirmar))
                    {
                        RegistrarPunto(0);
                        if (RadioInicial != null) MostrarRadio(RadioInicial);
                        else Estado = EstadoJuego.Jugando;
                    }
                    else if (Controles.Presionado(Controles.Pausa)) Salir();
                    break;
                case EstadoJuego.Radio:
                    if (Controles.Presionado(Controles.Avanzar))
                    {
                        LineaActual++;
                        if (LineaActual >= LineasRadio.Length) Estado = EstadoJuego.Jugando;
                    }
                    break;
                case EstadoJuego.Jugando:
                    if (Controles.Presionado(Controles.Pausa)) Estado = EstadoJuego.Pausa;
                    break;
                case EstadoJuego.Pausa:
                    if (Controles.Presionado(Controles.Pausa)) Estado = EstadoJuego.Jugando;
                    else if (Controles.Presionado(Controles.Reiniciar)) Recargar();
                    else if (Controles.Presionado(Controles.Titulo)) VolverAlTitulo();
                    break;
                case EstadoJuego.Atrapado:
                    tiempoAtrapado += Time.unscaledDeltaTime;
                    if (tiempoAtrapado >= DuracionAtrapado) Recargar();
                    break;
                case EstadoJuego.Fin:
                    if (Controles.Presionado(Controles.Confirmar)) VolverAlTitulo();
                    break;
            }
        }

        public void RegistrarPunto(int indice)
        {
            if (indice <= puntoActual) return;
            puntoActual = indice;
            bolasGuardadas = Jugador.Actual != null ? Jugador.Actual.BolasNieve : 0;
        }

        public void MostrarRadio(DisparadorRadio radio)
        {
            if (radio == null || radio.Lineas == null || radio.Lineas.Length == 0) return;
            if (!radiosVistos.Add(radio.name)) return;
            LineasRadio = radio.Lineas;
            LineaActual = 0;
            Estado = EstadoJuego.Radio;
        }

        public static void Atrapar()
        {
            if (Instancia == null || Instancia.Estado != EstadoJuego.Jugando) return;
            Instancia.tiempoAtrapado = 0f;
            Instancia.Estado = EstadoJuego.Atrapado;
        }

        public void Terminar()
        {
            if (Estado == EstadoJuego.Jugando) Estado = EstadoJuego.Fin;
        }

        static void Recargar()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        static void VolverAlTitulo()
        {
            puntoActual = -1;
            bolasGuardadas = 0;
            radiosVistos.Clear();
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
