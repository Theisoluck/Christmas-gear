using System;
using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Conversación por radio. Cada línea es "Hablante|Texto". Texto en borrador, pendiente de aprobación.
    public class DisparadorRadio : MonoBehaviour
    {
        [TextArea] public string[] Lineas;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() != null && GestorJuego.Instancia != null)
                GestorJuego.Instancia.MostrarRadio(this);
        }
    }
}
