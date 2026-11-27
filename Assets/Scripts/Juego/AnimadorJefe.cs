using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Animación del modelo propio del gigante. Mueve los pivotes por código, con las fases
    /// de la FSM: respirar, caminar, preparar golpe, barrer, recibir el contraataque y caer.
    public class AnimadorJefe : MonoBehaviour
    {
        public Transform Raiz;
        public Transform Torso;
        public Transform Cabeza;
        public Transform HombroIzq;
        public Transform HombroDer;
        public Transform PiernaIzq;
        public Transform PiernaDer;

        FaseJefe fase = FaseJefe.Intro;
        float tiempoFase;
        float golpeado;
        float contraataque;

        public void SetFase(FaseJefe nueva)
        {
            if (fase == nueva) return;
            fase = nueva;
            tiempoFase = 0f;
        }

        public void Golpeado() => golpeado = 0.35f;
        public void Contraatacado() => contraataque = 0.45f;

        void LateUpdate()
        {
            if (Raiz == null) return;
            float dt = Time.deltaTime;
            tiempoFase += dt;
            golpeado = Mathf.Max(0f, golpeado - dt);
            contraataque = Mathf.Max(0f, contraataque - dt);

            float Marcha = Mathf.Sin(tiempoFase * 4f);
            float balanceo = 0f;
            float inclinacion = 0f;
            float brazoIzq = 0f, brazoDer = 0f;

            if (fase == FaseJefe.Acechar)
            {
                balanceo = Marcha * 6f;
                brazoIzq = Marcha * 32f;
                brazoDer = -Marcha * 32f;
                Rotar(PiernaIzq, new Vector3(Marcha * 18f, 0f, 0f));
                Rotar(PiernaDer, new Vector3(-Marcha * 18f, 0f, 0f));
            }
            else
            {
                Rotar(PiernaIzq, Vector3.zero);
                Rotar(PiernaDer, Vector3.zero);
            }

            if (fase == FaseJefe.GolpePesado)
            {
                brazoDer = Mathf.Lerp(-20f, -150f, Mathf.Clamp01(tiempoFase / 0.9f));
                inclinacion = 12f;
            }
            else if (fase == FaseJefe.Barrido)
            {
                brazoIzq = Mathf.Lerp(-160f, 70f, Mathf.Clamp01(tiempoFase / 0.6f));
                balanceo = Mathf.Lerp(-25f, 25f, Mathf.Clamp01(tiempoFase / 0.6f));
            }
            else if (fase == FaseJefe.Recuperacion)
            {
                inclinacion = 24f * Mathf.Clamp01(1f - tiempoFase / 2.5f);
                brazoIzq = brazoDer = 45f;
            }
            else if (fase == FaseJefe.Derrotado)
            {
                inclinacion = 82f * Mathf.Clamp01(tiempoFase / 1.2f);
                Raiz.localPosition = Vector3.Lerp(Raiz.localPosition, Vector3.zero, dt * 2f);
            }

            if (golpeado > 0f) balanceo += Mathf.Sin(golpeado * 90f) * 8f * golpeado / 0.35f;
            if (contraataque > 0f) inclinacion += Mathf.Sin(contraataque * 60f) * 18f * contraataque / 0.45f;

            Rotar(Torso, new Vector3(inclinacion, balanceo, 0f));
            Rotar(Cabeza, new Vector3(-inclinacion * 0.4f, -balanceo * 0.5f, 0f));
            Rotar(HombroIzq, new Vector3(brazoIzq, 0f, -12f));
            Rotar(HombroDer, new Vector3(brazoDer, 0f, 12f));
        }

        static void Rotar(Transform t, Vector3 euler)
        {
            if (t != null) t.localEulerAngles = euler;
        }
    }
}
