using UnityEngine;

namespace ChristmasGear.Nucleo
{
    public static class Vision
    {
        public const float FactorAgachado = 0.6f;
        public const float FactorArrastrado = 0.35f;

        static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// Cono de visión en el plano horizontal. No comprueba obstáculos: eso lo hace quien llama con un raycast.
        public static bool Ve(Vector3 origen, Vector3 frente, Vector3 objetivo, float alcance, float anguloMedio)
        {
            Vector3 hacia = Plano(objetivo - origen);
            if (hacia.magnitude > alcance) return false;
            if (hacia.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(Plano(frente), hacia) <= anguloMedio;
        }

        public static float AlcanceEfectivo(float alcance, Postura postura, bool escondido)
        {
            if (escondido) return 0f;
            switch (postura)
            {
                case Postura.Agachado: return alcance * FactorAgachado;
                case Postura.Arrastrado: return alcance * FactorArrastrado;
                default: return alcance;
            }
        }

        /// El jugador está detrás del guardia, dentro de la distancia y del ángulo dados respecto a su espalda.
        public static bool DesdeAtras(Vector3 guardia, Vector3 frenteGuardia, Vector3 jugador, float distanciaMax, float anguloMax)
        {
            Vector3 hacia = Plano(jugador - guardia);
            if (hacia.magnitude > distanciaMax) return false;
            return Vector3.Angle(-Plano(frenteGuardia), hacia) <= anguloMax;
        }
    }

    public static class Ruido
    {
        public const float RadioCaminar = 2.5f;
        public const float RadioCorrer = 8f;
        public const float RadioBolaNieve = 7f;

        public static float Radio(Postura postura, bool corriendo, bool moviendose)
        {
            if (!moviendose || postura != Postura.DePie) return 0f;
            return corriendo ? RadioCorrer : RadioCaminar;
        }

        public static bool Oye(Vector3 oyente, Vector3 fuente, float radio) => Vector3.Distance(oyente, fuente) <= radio;
    }

    /// Valor de 0 a 1. Sube mientras el guardia ve al jugador (más rápido de cerca) y baja cuando deja de verlo.
    public class MedidorSospecha
    {
        public const float VelocidadCerca = 4f;
        public const float VelocidadLejos = 0.7f;
        public const float VelocidadBajada = 0.25f;

        public float Valor { get; private set; }

        public float Actualizar(float dt, bool viendo, float distancia, float alcance)
        {
            if (viendo && alcance > 0f)
            {
                float t = Mathf.Clamp01(distancia / alcance);
                Valor += Mathf.Lerp(VelocidadCerca, VelocidadLejos, t) * dt;
            }
            else
            {
                Valor -= VelocidadBajada * dt;
            }
            Valor = Mathf.Clamp01(Valor);
            return Valor;
        }

        public void Reiniciar() => Valor = 0f;
    }
}
