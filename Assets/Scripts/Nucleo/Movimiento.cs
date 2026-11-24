using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Convierte la entrada del teclado (x derecha, y adelante) en una dirección del mundo según el giro de la cámara.
    public static class EntradaCamara
    {
        public static Vector3 AMundo(Vector2 entrada, float yawCamara)
        {
            if (entrada.sqrMagnitude < 0.0001f) return Vector3.zero;
            Vector3 local = new Vector3(entrada.x, 0f, entrada.y);
            if (local.sqrMagnitude > 1f) local.Normalize();
            return Quaternion.Euler(0f, yawCamara, 0f) * local;
        }
    }

    /// Conserva el giro de cámara de referencia mientras se mantiene la misma tecla,
    /// para que un corte de cámara no cambie el rumbo.
    public class RetencionDireccion
    {
        const float UmbralMismaEntrada = 0.95f;
        Vector2 ultimaEntrada;
        float yawReferencia;

        public Vector3 Actualizar(Vector2 entrada, float yawCamara)
        {
            if (entrada.sqrMagnitude < 0.01f)
            {
                ultimaEntrada = Vector2.zero;
                return Vector3.zero;
            }
            bool nueva = ultimaEntrada == Vector2.zero
                || Vector2.Dot(entrada.normalized, ultimaEntrada.normalized) < UmbralMismaEntrada;
            if (nueva) yawReferencia = yawCamara;
            ultimaEntrada = entrada;
            return EntradaCamara.AMundo(entrada, yawReferencia);
        }
    }
}
