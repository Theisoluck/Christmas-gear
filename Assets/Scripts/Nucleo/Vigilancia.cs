using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Cámara giratoria de la fábrica: giro, cono y confirmación, sin dependencias de escena.
    /// El adaptador de escena decide qué hace cuando `Actualizar` devuelve true.
    public class Vigilancia
    {
        public const float VelocidadGiro = 55f;
        public const float VelocidadAlarma = 95f;
        public const float TiempoConfirmacion = 0.4f;
        public const float RadioPuntoCiego = 1.2f;
        const float FactorAlarma = 1.25f;

        readonly float alcance;
        readonly float anguloMedio;
        readonly float yawInicial;

        public Vigilancia(float alcance, float anguloMedio, float yawInicial = 0f)
        {
            this.alcance = alcance;
            this.anguloMedio = anguloMedio;
            this.yawInicial = yawInicial;
            Reiniciar();
        }

        public bool Activa { get; private set; }
        public bool EnAlarma { get; private set; }
        public float Yaw { get; private set; }
        public bool Viendo { get; private set; }
        public bool Detectado { get; private set; }
        public float Confirmacion { get; private set; }

        /// factorAlcance: 1 de pie, menor agachado o arrastrando, 0 si está escondido o dentro de una caja.
        public float Alcanza(float factorAlcance)
            => alcance * (EnAlarma ? FactorAlarma : 1f) * Mathf.Clamp01(factorAlcance);

        /// Bajo la cámara hay un punto ciego: al pasar pegado a ella no se es detectado.
        public static bool EnPuntoCiego(Vector3 origen, Vector3 objetivo, float radio = RadioPuntoCiego)
        {
            float dx = origen.x - objetivo.x;
            float dz = origen.z - objetivo.z;
            return dx * dx + dz * dz <= radio * radio;
        }

        /// Devuelve true solo en el cuadro en que la confirmación alcanza el umbral.
        public bool Actualizar(float dt, Vector3 origen, Vector3 objetivo, bool lineaLibre, float factorAlcance = 1f)
        {
            if (!Activa)
            {
                Viendo = false;
                Detectado = false;
                Confirmacion = 0f;
                return false;
            }

            float velocidad = EnAlarma ? VelocidadAlarma : VelocidadGiro;
            Yaw = Mathf.Repeat(Yaw + velocidad * dt, 360f);
            float rad = Yaw * Mathf.Deg2Rad;
            var frente = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));

            bool ve = Vision.Ve(origen, frente, objetivo, Alcanza(factorAlcance), anguloMedio) && lineaLibre;
            Viendo = ve;
            if (!ve)
            {
                Confirmacion = Mathf.Max(0f, Confirmacion - dt);
                Detectado = false;
                return false;
            }

            Confirmacion = Mathf.Min(TiempoConfirmacion, Confirmacion + dt);
            bool antes = Detectado;
            Detectado = Confirmacion >= TiempoConfirmacion;
            return Detectado && !antes;
        }

        public void Desactivar()
        {
            Activa = false;
            Viendo = false;
            Detectado = false;
            Confirmacion = 0f;
        }

        public void Reactivar()
        {
            Activa = true;
            Viendo = false;
            Detectado = false;
            Confirmacion = 0f;
        }

        /// Con la alarma general giran más rápido y ven más lejos.
        public void PonerAlarma(bool valor)
        {
            EnAlarma = valor;
            Viendo = false;
            Detectado = false;
            Confirmacion = 0f;
        }

        public void Reiniciar()
        {
            Yaw = Mathf.Repeat(yawInicial, 360f);
            Activa = true;
            EnAlarma = false;
            Viendo = false;
            Detectado = false;
            Confirmacion = 0f;
        }
    }
}
