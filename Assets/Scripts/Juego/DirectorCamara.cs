using System.Collections.Generic;
using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Mueve la cámara principal según la zona donde está Dorian. Los cambios de zona son cortes.
    [RequireComponent(typeof(Camera))]
    public class DirectorCamara : MonoBehaviour
    {
        ZonaCamara actual;
        readonly List<ZonaCamara> zonas = new List<ZonaCamara>();
        Camera cam;

        void Start()
        {
            cam = GetComponent<Camera>();
            zonas.AddRange(FindObjectsByType<ZonaCamara>());
            zonas.Sort((a, b) => b.Prioridad.CompareTo(a.Prioridad));
        }

        void LateUpdate()
        {
            var j = Jugador.Actual;
            if (j == null) return;
            Vector3 p = j.transform.position;

            bool corte = false;
            if (actual == null || !actual.Contiene(p))
            {
                foreach (var z in zonas)
                {
                    if (!z.Contiene(p)) continue;
                    if (z != actual) { actual = z; corte = true; }
                    break;
                }
            }
            if (actual == null) return;

            cam.fieldOfView = actual.CampoVision;
            float suave = corte ? 1f : 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            switch (actual.Modo)
            {
                case ModoCamara.Fija:
                    transform.SetPositionAndRotation(actual.Posicion, Quaternion.Euler(actual.Rotacion));
                    break;
                case ModoCamara.MiraJugador:
                    transform.position = actual.Posicion;
                    var mira = Quaternion.LookRotation(j.transform.position + Vector3.up * 0.5f - actual.Posicion);
                    transform.rotation = Quaternion.Slerp(transform.rotation, mira, suave);
                    break;
                case ModoCamara.Sigue:
                    transform.rotation = Quaternion.Euler(actual.Rotacion);
                    Vector3 offset = Quaternion.Euler(0f, actual.Rotacion.y, 0f) * actual.Desplazamiento;
                    transform.position = Vector3.Lerp(transform.position, p + offset, suave);
                    break;
            }
        }
    }
}
