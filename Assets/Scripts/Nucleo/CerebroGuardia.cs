using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Máquina de estados del guardia, sin dependencias de escena. El componente Guardia la alimenta cada cuadro.
    public class CerebroGuardia
    {
        public const float TiempoSospecha = 1.5f;
        public const float TiempoPerderVista = 2f;
        public const float TiempoMirarAlrededor = 3f;
        public const float TiempoInconsciente = 60f;
        public const float UmbralSospecha = 0.5f;

        public EstadoGuardia Estado { get; private set; } = EstadoGuardia.Patrullando;
        public Vector3 PuntoInteres { get; private set; }
        public bool PuedeSerNoqueado => Estado != EstadoGuardia.Alertado && !Caido;
        /// Inconsciente o muerto: en el suelo.
        public bool Caido => Estado == EstadoGuardia.Inconsciente || Estado == EstadoGuardia.Muerto;
        public bool PuedeSerSujetado => Estado != EstadoGuardia.Alertado && !Caido;

        float temporizador;
        bool llegoAlPunto;

        void Cambiar(EstadoGuardia nuevo)
        {
            Estado = nuevo;
            temporizador = 0f;
            llegoAlPunto = false;
        }

        public void Percibir(bool viendo, float sospecha, Vector3 posJugador)
        {
            if (Caido) return;

            if (Estado == EstadoGuardia.Alertado)
            {
                if (viendo)
                {
                    PuntoInteres = posJugador;
                    temporizador = 0f;
                }
                return;
            }

            if (!viendo) return;

            if (sospecha >= 1f || (Estado == EstadoGuardia.Buscando && sospecha >= UmbralSospecha))
            {
                PuntoInteres = posJugador;
                Cambiar(EstadoGuardia.Alertado);
            }
            else if (sospecha >= UmbralSospecha)
            {
                PuntoInteres = posJugador;
                if (Estado != EstadoGuardia.Sospechando) Cambiar(EstadoGuardia.Sospechando);
            }
        }

        public void OirRuido(Vector3 posicion)
        {
            switch (Estado)
            {
                case EstadoGuardia.Patrullando:
                case EstadoGuardia.Regresando:
                case EstadoGuardia.Sospechando:
                    PuntoInteres = posicion;
                    Cambiar(EstadoGuardia.Sospechando);
                    break;
                case EstadoGuardia.Investigando:
                case EstadoGuardia.Buscando:
                    PuntoInteres = posicion;
                    llegoAlPunto = false;
                    temporizador = 0f;
                    break;
            }
        }

        /// Encontró a un compañero en el suelo: va a revisar. La alerta general por un cadáver la dispara la escena.
        public void VerCompaneroCaido(Vector3 posicion)
        {
            if (Caido || Estado == EstadoGuardia.Alertado) return;
            PuntoInteres = posicion;
            Cambiar(EstadoGuardia.Investigando);
        }

        public void AlertaGlobal(Vector3 ultimaPosicion)
        {
            if (Caido || Estado == EstadoGuardia.Alertado) return;
            PuntoInteres = ultimaPosicion;
            Cambiar(EstadoGuardia.Buscando);
        }

        public void FinAlerta()
        {
            if (Estado == EstadoGuardia.Buscando || Estado == EstadoGuardia.Alertado)
                Cambiar(EstadoGuardia.Regresando);
        }

        public bool Noquear()
        {
            if (!PuedeSerNoqueado) return false;
            Cambiar(EstadoGuardia.Inconsciente);
            return true;
        }

        /// Derribo por combate: a diferencia del noqueo sigiloso, también vale contra un guardia alertado.
        public bool Derribar()
        {
            if (Caido) return false;
            Cambiar(EstadoGuardia.Inconsciente);
            return true;
        }

        /// Muerte definitiva: ningún método saca al guardia de este estado.
        public bool Matar()
        {
            if (Estado == EstadoGuardia.Muerto) return false;
            Cambiar(EstadoGuardia.Muerto);
            return true;
        }

        /// Recibió un golpe: se alerta contra quien lo atacó.
        public void Agredido(Vector3 pos)
        {
            if (Caido) return;
            PuntoInteres = pos;
            if (Estado == EstadoGuardia.Alertado) temporizador = 0f;
            else Cambiar(EstadoGuardia.Alertado);
        }

        public void Actualizar(float dt, bool llegoADestino)
        {
            temporizador += dt;
            switch (Estado)
            {
                case EstadoGuardia.Sospechando:
                    if (temporizador >= TiempoSospecha) Cambiar(EstadoGuardia.Investigando);
                    break;
                case EstadoGuardia.Investigando:
                    if (!llegoAlPunto)
                    {
                        if (llegoADestino) { llegoAlPunto = true; temporizador = 0f; }
                    }
                    else if (temporizador >= TiempoMirarAlrededor)
                    {
                        Cambiar(EstadoGuardia.Regresando);
                    }
                    break;
                case EstadoGuardia.Alertado:
                    if (temporizador >= TiempoPerderVista) Cambiar(EstadoGuardia.Buscando);
                    break;
                case EstadoGuardia.Regresando:
                    if (llegoADestino) Cambiar(EstadoGuardia.Patrullando);
                    break;
                case EstadoGuardia.Inconsciente:
                    if (temporizador >= TiempoInconsciente) Cambiar(EstadoGuardia.Sospechando);
                    break;
            }
        }
    }
}
