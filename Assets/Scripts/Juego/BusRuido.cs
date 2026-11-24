using System;
using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Canal de ruido: el jugador y los objetos emiten, los guardias escuchan.
    public static class BusRuido
    {
        public static event Action<Vector3, float> AlEmitir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => AlEmitir = null;

        public static void Emitir(Vector3 posicion, float radio)
        {
            if (radio > 0f) AlEmitir?.Invoke(posicion, radio);
        }
    }
}
