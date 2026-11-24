using UnityEngine;

namespace ChristmasGear.Nucleo
{
    public enum ResultadoTaser { Nada, Cargando, Disparo, Fallo }

    /// Taser de un guardia: carga visible antes de disparar. Si Dorian rompe la línea de visión o se aleja, falla
    /// y el guardia espera antes de volver a intentarlo.
    public class CargaTaser
    {
        public const float Alcance = 4f;
        public const float AlcanceMax = 5f;
        public const float TiempoCarga = 0.8f;
        public const float Espera = 1.5f;
        const float Margen = 0.0001f;

        public bool Cargando { get; private set; }
        public float Progreso => Cargando ? Mathf.Clamp01(tiempo / TiempoCarga) : 0f;

        float tiempo;
        float espera;

        public ResultadoTaser Actualizar(float dt, bool alertado, bool viendo, float distancia)
        {
            if (espera > 0f)
            {
                espera -= dt;
                if (espera > 0f) return ResultadoTaser.Nada;
                espera = 0f;
            }

            if (!Cargando)
            {
                if (!alertado || !viendo || distancia > Alcance) return ResultadoTaser.Nada;
                Cargando = true;
                tiempo = 0f;
                return ResultadoTaser.Cargando;
            }

            if (!alertado || !viendo || distancia > AlcanceMax)
            {
                Terminar();
                return ResultadoTaser.Fallo;
            }

            tiempo += dt;
            if (tiempo < TiempoCarga - Margen) return ResultadoTaser.Cargando;
            Terminar();
            return ResultadoTaser.Disparo;
        }

        public void Reiniciar()
        {
            Cargando = false;
            tiempo = 0f;
            espera = 0f;
        }

        void Terminar()
        {
            Cargando = false;
            tiempo = 0f;
            espera = Espera;
        }
    }
}
