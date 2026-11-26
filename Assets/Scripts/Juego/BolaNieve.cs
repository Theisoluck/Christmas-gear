using System;
using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    public class BolaNieve : MonoBehaviour
    {
        public Vector3 Origen;
        bool impacto;

        void Start() => Destroy(gameObject, 6f);

        void OnCollisionEnter(Collision c)
        {
            if (impacto) return;
            if (c.collider.GetComponentInParent<Jugador>() != null) return;
            impacto = true;
            var g = c.collider.GetComponentInParent<Guardia>();
            if (g != null) g.Golpeado(Origen);
            else
            {
                var sensor = c.collider.GetComponentInParent<SensorNieveAcceso>();
                if (sensor != null) sensor.AlImpactar(Origen);
                BusRuido.Emitir(transform.position, Ruido.RadioBolaNieve);
            }
            Destroy(gameObject);
        }
    }
}
