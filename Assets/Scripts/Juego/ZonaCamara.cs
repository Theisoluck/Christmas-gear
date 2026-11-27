using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Volumen del nivel que define el encuadre de la cámara mientras Dorian está dentro.
    [RequireComponent(typeof(BoxCollider))]
    public class ZonaCamara : MonoBehaviour
    {
        public ModoCamara Modo = ModoCamara.Sigue;
        public Vector3 Posicion;
        public Vector3 Rotacion = new Vector3(55f, 0f, 0f);
        public Vector3 Desplazamiento = new Vector3(0f, 9f, -6f);
        public float CampoVision = 50f;
        /// Duración de la fusión al entrar en esta zona. 0 mantiene el corte seco clásico.
        public float Transicion = 0.45f;
        public int Prioridad;

        public bool Contiene(Vector3 p) => GetComponent<BoxCollider>().bounds.Contains(p + Vector3.up * 0.5f);
    }
}
