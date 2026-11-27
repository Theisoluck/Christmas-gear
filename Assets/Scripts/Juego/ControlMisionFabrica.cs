using System;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Adaptador de escena de la misión de la fábrica. Expone la FSM pura a disparadores y al HUD.
    public class ControlMisionFabrica : MonoBehaviour
    {
        public static ControlMisionFabrica Instancia { get; private set; }

        public MisionFabrica Mision { get; } = new MisionFabrica();
        public string Aviso { get; private set; }
        public float AvisoHasta { get; private set; }

        public event Action Cambio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => Instancia = null;

        void Awake() => Instancia = this;

        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            Cambio = null;
        }

        void Update()
        {
            if (Mision.Etapa == EtapaFabrica.Completada && !CinematicaFinal.EnCurso && GestorJuego.Instancia != null)
                GestorJuego.Instancia.Terminar();
        }

        public bool Avanzar(EtapaFabrica desde)
        {
            bool cambio = Mision.Avanzar(desde);
            if (cambio)
            {
                Avisar(Mision.Objetivo);
                Cambio?.Invoke();
            }
            return cambio;
        }

        public bool AbrirAcceso() => Notificar(Mision.AbrirAcceso(), "Lector activado. Compuerta abierta");

        public bool AbrirAlmacen() => Notificar(Mision.AbrirAlmacen(), "Almacén abierto");

        public bool DerrotarJefe()
        {
            if (!Notificar(Mision.DerrotarJefe(), "Alarma general. Salida bloqueada")) return false;
            if (DirectorAlerta.Existe) DirectorAlerta.Instancia.Disparar(transform.position);
            return true;
        }

        public bool AbrirSalida() => Notificar(Mision.AbrirSalida(), "Salida de emergencia abierta");

        public bool Completar() => Notificar(Mision.Completar(), "Misión completada");

        public void Avisar(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return;
            Aviso = texto;
            AvisoHasta = Time.unscaledTime + 3.5f;
        }

        bool Notificar(bool cambio, string texto)
        {
            if (!cambio) return false;
            Avisar(texto);
            Cambio?.Invoke();
            return true;
        }
    }
}
