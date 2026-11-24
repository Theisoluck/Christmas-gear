using System;
using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    public class PuntoControl : MonoBehaviour
    {
        public int Indice;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.GetComponent<Jugador>() != null && GestorJuego.Instancia != null)
                GestorJuego.Instancia.RegistrarPunto(Indice);
        }
    }
}
