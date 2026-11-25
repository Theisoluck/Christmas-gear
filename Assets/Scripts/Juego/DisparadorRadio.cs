using System;
using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Llamada por radio en una estación y frecuencia. Cada línea es "Hablante|Texto". Texto en borrador, pendiente de aprobación.
    public class DisparadorRadio : MonoBehaviour
    {
        public string Estacion;
        public float Frecuencia = 118f;
        [TextArea] public string[] Lineas;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() != null && GestorJuego.Instancia != null)
                GestorJuego.Instancia.MostrarRadio(this);
        }
    }
}
