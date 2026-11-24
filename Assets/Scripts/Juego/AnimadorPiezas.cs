using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Animación por piezas rígidas, como en PS1: balancea piernas y brazos según la velocidad real del personaje.
    /// Sirve igual para Dorian (CharacterController) y para los guardias (NavMeshAgent) porque mide cuánto se movió.
    public class AnimadorPiezas : MonoBehaviour
    {
        public Transform PiernaIzq, PiernaDer, BrazoIzq, BrazoDer, Cuerpo;
        public float Amplitud = 35f;
        /// Metros que recorre en un paso completo (izquierda y derecha).
        public float Zancada = 1.2f;
        public float Rebote = 0.03f;

        Vector3 anterior;
        float fase, intensidad, alturaCuerpo;
        bool iniciado;

        void Start()
        {
            anterior = transform.position;
            if (Cuerpo != null) alturaCuerpo = Cuerpo.localPosition.y;
            iniciado = true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!iniciado || dt <= 0f) return;

            Vector3 delta = transform.position - anterior;
            anterior = transform.position;
            delta.y = 0f;
            float velocidad = delta.magnitude / dt;

            // Un salto grande en un cuadro (reaparecer, esconderse) no cuenta como caminar.
            if (velocidad > 12f) velocidad = 0f;

            float objetivo = Mathf.Clamp01(velocidad / 1.5f);
            intensidad = Mathf.Lerp(intensidad, objetivo, 1f - Mathf.Exp(-10f * dt));
            fase += velocidad * dt / Zancada * Mathf.PI * 2f;
            if (fase > Mathf.PI * 2f) fase -= Mathf.PI * 2f;

            float ang = Mathf.Sin(fase) * Amplitud * intensidad;
            Girar(PiernaIzq, ang);
            Girar(PiernaDer, -ang);
            Girar(BrazoIzq, -ang * 0.8f);
            Girar(BrazoDer, ang * 0.8f);
            if (Cuerpo != null)
            {
                var p = Cuerpo.localPosition;
                p.y = alturaCuerpo + Mathf.Abs(Mathf.Sin(fase)) * Rebote * intensidad;
                Cuerpo.localPosition = p;
            }
        }

        static void Girar(Transform t, float ang)
        {
            if (t != null) t.localRotation = Quaternion.Euler(ang, 0f, 0f);
        }
    }
}
