using ChristmasGear.Nucleo;
using UnityEngine;

namespace ChristmasGear.Juego
{
    /// Animación por piezas rígidas. Dos capas: el ciclo de caminar (según la velocidad real del personaje)
    /// y una capa de poses (golpes, sujetar, caer) que se mezcla encima con transiciones suaves.
    /// Sirve igual para Dorian (CharacterController) y para los guardias (NavMeshAgent) porque mide cuánto se movió.
    public class AnimadorPiezas : MonoBehaviour
    {
        /// Segundos que tarda la capa de poses en entrar, salir o pasar de una secuencia a otra.
        public const float Mezcla = 0.12f;

        /// Cadera y hombro (los nombres se conservan de la primera versión).
        public Transform PiernaIzq, PiernaDer, BrazoIzq, BrazoDer;
        /// Pivote del torso a la altura de la cadera: rebota al caminar y se inclina en las poses.
        public Transform Cuerpo;
        /// Pivote de todo el modelo, debajo de Visual: caer y acostarse lo giran sin tocar la postura del jugador.
        public Transform Raiz;
        public Transform Cabeza, CodoIzq, CodoDer, RodillaIzq, RodillaDer;

        public float Amplitud = 35f;
        /// Metros que recorre en un paso completo (izquierda y derecha).
        public float Zancada = 1.2f;
        /// Metros por ciclo de brazos cuando Dorian va boca abajo.
        public const float ZancadaArrastre = 0.55f;
        /// Velocidad de arrastre que completa la amplitud del ciclo.
        public const float VelArrastreAnim = 0.7f;
        public float Rebote = 0.03f;
        /// Oscilación leve del torso, como respiración (guardia inconsciente).
        public bool Respira;
        /// Arrastrarse usa el ciclo boca abajo en lugar del ciclo de caminar.
        public bool Arrastrando { get; set; }

        public bool Reproduciendo => secuencia != null || mantenida;
        /// Peso de la capa de poses sobre el ciclo de caminar (0 a 1).
        public float Peso { get; private set; }

        Vector3 anterior;
        float fase, intensidad, alturaCuerpo;
        Vector3 posRaiz;
        bool iniciado;

        Secuencia secuencia;
        float tiempoSecuencia;
        bool mantenerFinal;
        bool mantenida;
        PoseCuerpo poseMantenida;
        PoseCuerpo capa = PoseCuerpo.Neutra();
        // Transición dentro de la capa: de la pose que se veía a la nueva secuencia.
        PoseCuerpo desde = PoseCuerpo.Neutra();
        float tiempoCruce = Mezcla;
        bool liberando;

        public Transform Hueso(Articulacion a)
        {
            switch (a)
            {
                case Articulacion.Raiz: return Raiz;
                case Articulacion.Torso: return Cuerpo;
                case Articulacion.Cabeza: return Cabeza;
                case Articulacion.HombroIzq: return BrazoIzq;
                case Articulacion.HombroDer: return BrazoDer;
                case Articulacion.CodoIzq: return CodoIzq;
                case Articulacion.CodoDer: return CodoDer;
                case Articulacion.CaderaIzq: return PiernaIzq;
                case Articulacion.CaderaDer: return PiernaDer;
                case Articulacion.RodillaIzq: return RodillaIzq;
                case Articulacion.RodillaDer: return RodillaDer;
                default: return null;
            }
        }

        /// Reproduce una secuencia. Con mantenerFinal se queda en su última pose hasta Liberar o la siguiente.
        public void Reproducir(Secuencia s, bool mantenerFinal = false)
        {
            if (s == null) return;
            EmpezarCruce();
            secuencia = s;
            tiempoSecuencia = 0f;
            this.mantenerFinal = mantenerFinal;
            mantenida = false;
        }

        /// Conserva una pose fija (con respiración si Respira está activo).
        public void Mantener(PoseCuerpo p)
        {
            EmpezarCruce();
            secuencia = null;
            mantenida = true;
            poseMantenida = p;
        }

        /// Vuelve al ciclo de caminar con una transición suave.
        public void Liberar()
        {
            secuencia = null;
            mantenida = false;
            liberando = true;
        }

        void EmpezarCruce()
        {
            if (Peso <= 0.001f)
            {
                // Desde el caminar: la capa entra con el peso, no hace falta cruzar.
                tiempoCruce = Mezcla;
            }
            else
            {
                desde = capa;
                tiempoCruce = 0f;
            }
            liberando = false;
        }

        void Start()
        {
            anterior = transform.position;
            if (Cuerpo != null) alturaCuerpo = Cuerpo.localPosition.y;
            if (Raiz != null) posRaiz = Raiz.localPosition;
            iniciado = true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!iniciado || dt <= 0f) return;

            var caminar = Caminar(dt);
            ActualizarCapa(dt);
            Aplicar(caminar);
        }

        PoseCuerpo Caminar(float dt)
        {
            Vector3 delta = transform.position - anterior;
            anterior = transform.position;
            delta.y = 0f;
            float velocidad = delta.magnitude / dt;

            // Un salto grande en un cuadro (reaparecer, esconderse) no cuenta como caminar.
            if (velocidad > 12f) velocidad = 0f;

            float referencia = Arrastrando ? VelArrastreAnim : 1.5f;
            float objetivo = Mathf.Clamp01(velocidad / referencia);
            intensidad = Mathf.Lerp(intensidad, objetivo, 1f - Mathf.Exp(-10f * dt));
            float zancada = Arrastrando ? ZancadaArrastre : Zancada;
            fase += velocidad * dt / zancada * Mathf.PI * 2f;
            if (fase > Mathf.PI * 2f) fase -= Mathf.PI * 2f;

            if (Arrastrando) return BibliotecaPoses.CicloArrastre(fase, intensidad);

            float ang = Mathf.Sin(fase) * Amplitud * intensidad;
            // La rodilla se dobla cuando la pierna va hacia delante, con un desfase respecto a la cadera.
            float rodIzq = Mathf.Max(0f, Mathf.Sin(fase + 1.2f)) * Amplitud * 1.1f * intensidad;
            float rodDer = Mathf.Max(0f, Mathf.Sin(fase + 1.2f + Mathf.PI)) * Amplitud * 1.1f * intensidad;
            float codo = -(8f + Mathf.Abs(Mathf.Sin(fase)) * 18f) * intensidad;

            return PoseCuerpo.Neutra()
                .Con(Articulacion.CaderaIzq, ang)
                .Con(Articulacion.CaderaDer, -ang)
                .Con(Articulacion.HombroIzq, -ang * 0.8f)
                .Con(Articulacion.HombroDer, ang * 0.8f)
                .Con(Articulacion.RodillaIzq, rodIzq)
                .Con(Articulacion.RodillaDer, rodDer)
                .Con(Articulacion.CodoIzq, codo)
                .Con(Articulacion.CodoDer, codo)
                .Con(Articulacion.Torso, 3f * intensidad);
        }

        void ActualizarCapa(float dt)
        {
            PoseCuerpo objetivo = capa;
            if (secuencia != null)
            {
                tiempoSecuencia += dt;
                objetivo = secuencia.Evaluar(tiempoSecuencia);
                if (tiempoSecuencia >= secuencia.Duracion)
                {
                    if (mantenerFinal)
                    {
                        mantenida = true;
                        poseMantenida = secuencia.Evaluar(secuencia.Duracion);
                    }
                    else
                    {
                        liberando = true;
                    }
                    secuencia = null;
                }
            }
            else if (mantenida)
            {
                objetivo = poseMantenida;
            }

            if (Respira && (mantenida || secuencia != null))
            {
                float r = Mathf.Sin(Time.time * Mathf.PI * 2f * 0.3f) * 2.5f;
                objetivo.Rot = (Quaternion[])objetivo.Rot.Clone();
                objetivo.Rot[(int)Articulacion.Torso] *= Quaternion.Euler(r, 0f, 0f);
            }

            if (tiempoCruce < Mezcla)
            {
                tiempoCruce += dt;
                objetivo = PoseCuerpo.Mezclar(desde, objetivo, Suavizado.Suave(tiempoCruce / Mezcla));
            }
            capa = objetivo;

            float pesoObjetivo = Reproduciendo && !liberando ? 1f : 0f;
            Peso = Mathf.MoveTowards(Peso, pesoObjetivo, dt / Mezcla);
            if (Peso <= 0f) liberando = false;
        }

        void Aplicar(PoseCuerpo caminar)
        {
            float w = Suavizado.Suave(Peso);
            for (int i = 0; i < PoseCuerpo.Cantidad; i++)
            {
                var t = Hueso((Articulacion)i);
                if (t == null) continue;
                // La rigidez se aplica a cada capa antes de mezclarlas: la transición sigue siendo continua.
                t.localRotation = Quaternion.Slerp(EstiloPS1.Cuantizar(caminar.Rot[i]), EstiloPS1.Cuantizar(capa.Rot[i]), w);
            }
            if (Raiz != null) Raiz.localPosition = posRaiz + capa.Desplazamiento * w;
            if (Cuerpo != null)
            {
                var p = Cuerpo.localPosition;
                p.y = alturaCuerpo + Mathf.Abs(Mathf.Sin(fase)) * Rebote * intensidad * (1f - w);
                Cuerpo.localPosition = p;
            }
        }
    }
}
