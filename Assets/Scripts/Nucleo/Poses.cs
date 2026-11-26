using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Articulaciones de los personajes de piezas. Raiz gira y desplaza todo el cuerpo (caer, acostarse).
    public enum Articulacion { Raiz, Torso, Cabeza, HombroIzq, HombroDer, CodoIzq, CodoDer, CaderaIzq, CaderaDer, RodillaIzq, RodillaDer }

    public static class Suavizado
    {
        /// Smoothstep recortado a [0, 1]: arranca y frena sin saltos.
        public static float Suave(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }

    /// Rotación local de cada articulación y desplazamiento de la raíz.
    /// Convención: X negativo lleva brazos y piernas hacia delante, X positivo inclina el torso hacia delante
    /// y dobla la rodilla hacia atrás. Se llama PoseCuerpo para no chocar con UnityEngine.Pose.
    public struct PoseCuerpo
    {
        public static readonly int Cantidad = System.Enum.GetValues(typeof(Articulacion)).Length;

        public Quaternion[] Rot;
        public Vector3 Desplazamiento;

        public static PoseCuerpo Neutra()
        {
            var p = new PoseCuerpo { Rot = new Quaternion[Cantidad] };
            for (int i = 0; i < Cantidad; i++) p.Rot[i] = Quaternion.identity;
            return p;
        }

        /// Copia con una articulación cambiada (ángulos de Euler en grados).
        public PoseCuerpo Con(Articulacion a, Vector3 euler)
        {
            var copia = new PoseCuerpo { Rot = (Quaternion[])Rot.Clone(), Desplazamiento = Desplazamiento };
            copia.Rot[(int)a] = Quaternion.Euler(euler);
            return copia;
        }

        public PoseCuerpo Con(Articulacion a, float x, float y = 0f, float z = 0f) => Con(a, new Vector3(x, y, z));

        public PoseCuerpo Desplazada(Vector3 d)
        {
            var copia = new PoseCuerpo { Rot = (Quaternion[])Rot.Clone(), Desplazamiento = d };
            return copia;
        }

        public static PoseCuerpo Mezclar(PoseCuerpo a, PoseCuerpo b, float t)
        {
            var r = new PoseCuerpo { Rot = new Quaternion[Cantidad] };
            for (int i = 0; i < Cantidad; i++) r.Rot[i] = Quaternion.Slerp(a.Rot[i], b.Rot[i], t);
            r.Desplazamiento = Vector3.Lerp(a.Desplazamiento, b.Desplazamiento, t);
            return r;
        }
    }

    /// Lista de poses con su tiempo. Entre dos claves interpola con suavizado.
    public class Secuencia
    {
        readonly float[] tiempos;
        readonly PoseCuerpo[] poses;

        public float Duracion => tiempos[tiempos.Length - 1];

        public Secuencia(params (float tiempo, PoseCuerpo pose)[] claves)
        {
            tiempos = new float[claves.Length];
            poses = new PoseCuerpo[claves.Length];
            for (int i = 0; i < claves.Length; i++)
            {
                tiempos[i] = claves[i].tiempo;
                poses[i] = claves[i].pose;
            }
        }

        public PoseCuerpo Evaluar(float t)
        {
            if (t <= tiempos[0]) return poses[0];
            for (int i = 1; i < tiempos.Length; i++)
            {
                if (t > tiempos[i]) continue;
                float tramo = tiempos[i] - tiempos[i - 1];
                float local = tramo > 0f ? (t - tiempos[i - 1]) / tramo : 1f;
                return PoseCuerpo.Mezclar(poses[i - 1], poses[i], Suavizado.Suave(local));
            }
            return poses[poses.Length - 1];
        }
    }

    /// Movimientos del combate y del sometimiento. Cada golpe tiene anticipación, impacto y recuperación.
    public static class BibliotecaPoses
    {
        static PoseCuerpo N => PoseCuerpo.Neutra();

        /// Guardia en el suelo boca arriba, brazos y piernas relajados.
        public static readonly PoseCuerpo Tendido = N
            .Con(Articulacion.Raiz, -90f)
            .Con(Articulacion.Cabeza, 10f, 25f)
            .Con(Articulacion.HombroIzq, -10f, 0f, -35f)
            .Con(Articulacion.HombroDer, -5f, 0f, 30f)
            .Con(Articulacion.CodoIzq, -25f)
            .Con(Articulacion.CodoDer, -15f)
            .Con(Articulacion.CaderaIzq, -8f, 0f, -6f)
            .Con(Articulacion.CaderaDer, 4f, 0f, 8f)
            .Con(Articulacion.RodillaDer, 18f)
            .Desplazada(new Vector3(0f, 0.18f, 0f));

        /// Ciclo de arrastre boca abajo. La raíz acuesta el modelo, la cabeza mira al frente y
        /// brazos y piernas se alternan. Con intensidad cero queda la pose tendida de reposo.
        /// Fase 0: brazo izquierdo adelantado y derecho recogido; media vuelta los intercambia.
        public static PoseCuerpo CicloArrastre(float fase, float intensidad)
        {
            float i = Mathf.Clamp01(intensidad);
            float s = Mathf.Sin(fase);
            float c = Mathf.Cos(fase);
            return N
                .Con(Articulacion.Raiz, 90f)
                .Con(Articulacion.Torso, 4f + Mathf.Sin(fase * 2f) * 2f * i)
                .Con(Articulacion.Cabeza, -70f + c * 4f * i)
                .Con(Articulacion.HombroIzq, -100f + s * 40f * i)
                .Con(Articulacion.HombroDer, -100f - s * 40f * i)
                .Con(Articulacion.CodoIzq, -35f - Mathf.Max(0f, s) * 15f * i)
                .Con(Articulacion.CodoDer, -35f - Mathf.Max(0f, -s) * 15f * i)
                .Con(Articulacion.CaderaIzq, -30f - s * 18f * i)
                .Con(Articulacion.CaderaDer, -30f + s * 18f * i)
                .Con(Articulacion.RodillaIzq, 65f + Mathf.Max(0f, s) * 15f * i)
                .Con(Articulacion.RodillaDer, 65f + Mathf.Max(0f, -s) * 15f * i);
        }

        /// Dorian arrastrando: inclinado hacia atrás, brazos al frente y rodillas flexionadas.
        public static readonly PoseCuerpo ArrastrarDorian = N
            .Con(Articulacion.Torso, -12f)
            .Con(Articulacion.HombroIzq, -70f, 0f, 10f)
            .Con(Articulacion.HombroDer, -70f, 0f, -10f)
            .Con(Articulacion.CodoIzq, -40f)
            .Con(Articulacion.CodoDer, -40f)
            .Con(Articulacion.RodillaIzq, 20f)
            .Con(Articulacion.RodillaDer, 20f);

        /// Preso sentado y abatido en la celda.
        public static readonly PoseCuerpo Abatido = N
            .Con(Articulacion.Torso, 18f)
            .Con(Articulacion.Cabeza, 28f)
            .Con(Articulacion.HombroIzq, -20f, 0f, 15f)
            .Con(Articulacion.HombroDer, -20f, 0f, -15f)
            .Con(Articulacion.CodoIzq, -35f)
            .Con(Articulacion.CodoDer, -35f)
            .Con(Articulacion.CaderaIzq, -80f)
            .Con(Articulacion.CaderaDer, -80f)
            .Con(Articulacion.RodillaIzq, 85f)
            .Con(Articulacion.RodillaDer, 85f)
            .Desplazada(new Vector3(0f, -0.45f, 0f));

        static readonly PoseCuerpo Sujetando = N
            .Con(Articulacion.Torso, 8f)
            .Con(Articulacion.HombroIzq, -105f, 0f, 25f)
            .Con(Articulacion.HombroDer, -105f, 0f, -25f)
            .Con(Articulacion.CodoIzq, -70f)
            .Con(Articulacion.CodoDer, -70f)
            .Con(Articulacion.RodillaIzq, 15f)
            .Con(Articulacion.RodillaDer, 15f);

        static readonly PoseCuerpo Sujetado = N
            .Con(Articulacion.Torso, -14f)
            .Con(Articulacion.Cabeza, -20f)
            .Con(Articulacion.HombroIzq, -50f, 0f, -20f)
            .Con(Articulacion.HombroDer, -50f, 0f, 20f)
            .Con(Articulacion.CodoIzq, -80f)
            .Con(Articulacion.CodoDer, -80f);

        public static readonly Secuencia Directo = new Secuencia(
            (0f, N),
            (0.08f, N.Con(Articulacion.Torso, 0f, 12f).Con(Articulacion.HombroDer, -30f).Con(Articulacion.CodoDer, -100f)),
            (0.15f, N.Con(Articulacion.Torso, 10f, -18f).Con(Articulacion.HombroDer, -90f).Con(Articulacion.CodoDer, -5f)
                .Con(Articulacion.HombroIzq, -40f).Con(Articulacion.CodoIzq, -90f).Con(Articulacion.RodillaIzq, 15f)),
            (0.22f, N.Con(Articulacion.Torso, 8f, -14f).Con(Articulacion.HombroDer, -85f).Con(Articulacion.CodoDer, -10f)
                .Con(Articulacion.HombroIzq, -40f).Con(Articulacion.CodoIzq, -90f)),
            (0.35f, N));

        public static readonly Secuencia Cruzado = new Secuencia(
            (0f, N),
            (0.08f, N.Con(Articulacion.Torso, 0f, -14f).Con(Articulacion.HombroIzq, -30f).Con(Articulacion.CodoIzq, -100f)),
            (0.16f, N.Con(Articulacion.Torso, 12f, 22f).Con(Articulacion.HombroIzq, -95f, 0f, -15f).Con(Articulacion.CodoIzq, -10f)
                .Con(Articulacion.HombroDer, -45f).Con(Articulacion.CodoDer, -90f).Con(Articulacion.RodillaDer, 18f)),
            (0.24f, N.Con(Articulacion.Torso, 9f, 18f).Con(Articulacion.HombroIzq, -88f, 0f, -12f).Con(Articulacion.CodoIzq, -15f)),
            (0.38f, N));

        public static readonly Secuencia Patada = new Secuencia(
            (0f, N),
            (0.12f, N.Con(Articulacion.Torso, -8f).Con(Articulacion.CaderaDer, -70f).Con(Articulacion.RodillaDer, 85f)
                .Con(Articulacion.HombroIzq, -30f, 0f, 20f).Con(Articulacion.HombroDer, -20f, 0f, -20f).Con(Articulacion.RodillaIzq, 12f)),
            (0.24f, N.Con(Articulacion.Torso, -18f).Con(Articulacion.CaderaDer, -88f).Con(Articulacion.RodillaDer, 4f)
                .Con(Articulacion.HombroIzq, -20f, 0f, 35f).Con(Articulacion.HombroDer, 10f, 0f, -30f).Con(Articulacion.RodillaIzq, 10f)),
            (0.34f, N.Con(Articulacion.Torso, -10f).Con(Articulacion.CaderaDer, -60f).Con(Articulacion.RodillaDer, 70f)),
            (0.5f, N));

        public static readonly Secuencia Bloqueo = new Secuencia(
            (0f, N),
            (0.1f, N.Con(Articulacion.Torso, 6f).Con(Articulacion.Cabeza, 12f)
                .Con(Articulacion.HombroIzq, -115f, 0f, 30f).Con(Articulacion.CodoIzq, -75f)
                .Con(Articulacion.HombroDer, -110f, 0f, -30f).Con(Articulacion.CodoDer, -80f)
                .Con(Articulacion.RodillaIzq, 15f).Con(Articulacion.RodillaDer, 15f)),
            (0.28f, N.Con(Articulacion.Torso, 2f).Con(Articulacion.Cabeza, 8f)
                .Con(Articulacion.HombroIzq, -110f, 0f, 28f).Con(Articulacion.CodoIzq, -75f)
                .Con(Articulacion.HombroDer, -105f, 0f, -28f).Con(Articulacion.CodoDer, -80f)),
            (0.4f, N));

        public static readonly Secuencia Tambaleo = new Secuencia(
            (0f, N),
            (0.1f, N.Con(Articulacion.Torso, -22f, 10f).Con(Articulacion.Cabeza, -25f)
                .Con(Articulacion.HombroIzq, 15f, 0f, -25f).Con(Articulacion.HombroDer, 10f, 0f, 30f)
                .Con(Articulacion.CaderaIzq, 12f).Con(Articulacion.RodillaDer, 25f)),
            (0.35f, N.Con(Articulacion.Torso, -8f, 4f).Con(Articulacion.Cabeza, -10f)
                .Con(Articulacion.RodillaIzq, 20f).Con(Articulacion.RodillaDer, 15f)),
            (0.7f, N));

        public static readonly Secuencia SujetarDorian = new Secuencia((0f, N), (0.12f, Sujetando.Con(Articulacion.Torso, 14f)), (0.3f, Sujetando));

        public static readonly Secuencia SujetarGuardia = new Secuencia((0f, N), (0.1f, Sujetado.Con(Articulacion.Torso, -22f)), (0.3f, Sujetado));

        /// Forcejeo mientras estrangula: Dorian aprieta y se balancea. Se repite en bucle.
        public static readonly Secuencia Estrangular = new Secuencia(
            (0f, Sujetando),
            (0.25f, Sujetando.Con(Articulacion.Torso, 14f, 6f).Con(Articulacion.CodoIzq, -85f).Con(Articulacion.CodoDer, -85f)),
            (0.5f, Sujetando.Con(Articulacion.Torso, 10f, -6f)),
            (0.75f, Sujetando.Con(Articulacion.Torso, 14f, 4f).Con(Articulacion.CodoIzq, -85f).Con(Articulacion.CodoDer, -85f)),
            (1f, Sujetando));

        public static readonly Secuencia EstrangularGuardia = new Secuencia(
            (0f, Sujetado),
            (0.2f, Sujetado.Con(Articulacion.Torso, -20f, 8f).Con(Articulacion.HombroIzq, -70f, 0f, -30f).Con(Articulacion.CaderaIzq, -25f)),
            (0.45f, Sujetado.Con(Articulacion.Torso, -12f, -8f).Con(Articulacion.HombroDer, -75f, 0f, 30f).Con(Articulacion.CaderaDer, -20f)),
            (0.7f, Sujetado.Con(Articulacion.Torso, -18f, 5f).Con(Articulacion.CodoIzq, -95f).Con(Articulacion.RodillaIzq, 25f)),
            (1f, Sujetado));

        /// Rodillas primero, luego el torso, golpe contra el suelo con un pequeño rebote.
        public static readonly Secuencia Caer = new Secuencia(
            (0f, N),
            (0.22f, N.Con(Articulacion.Raiz, -6f).Con(Articulacion.Torso, 14f).Con(Articulacion.Cabeza, 20f)
                .Con(Articulacion.CaderaIzq, -40f).Con(Articulacion.CaderaDer, -35f)
                .Con(Articulacion.RodillaIzq, 70f).Con(Articulacion.RodillaDer, 65f)
                .Con(Articulacion.HombroIzq, -15f, 0f, -15f).Con(Articulacion.HombroDer, -10f, 0f, 15f)
                .Desplazada(new Vector3(0f, -0.28f, 0f))),
            (0.5f, N.Con(Articulacion.Raiz, -70f).Con(Articulacion.Torso, 6f).Con(Articulacion.Cabeza, 25f)
                .Con(Articulacion.CaderaIzq, -25f).Con(Articulacion.CaderaDer, -20f)
                .Con(Articulacion.RodillaIzq, 40f).Con(Articulacion.RodillaDer, 35f)
                .Con(Articulacion.HombroIzq, -40f, 0f, -30f).Con(Articulacion.HombroDer, -35f, 0f, 30f)
                .Desplazada(new Vector3(0f, 0.05f, 0f))),
            (0.6f, Tendido.Con(Articulacion.Raiz, -94f).Desplazada(new Vector3(0f, 0.14f, 0f))),
            (0.7f, Tendido));

        public static readonly Secuencia Levantarse = new Secuencia(
            (0f, Tendido),
            (0.35f, N.Con(Articulacion.Raiz, -45f).Con(Articulacion.Torso, 20f)
                .Con(Articulacion.CaderaIzq, -60f).Con(Articulacion.CaderaDer, -55f)
                .Con(Articulacion.RodillaIzq, 90f).Con(Articulacion.RodillaDer, 85f)
                .Con(Articulacion.HombroIzq, 20f).Con(Articulacion.HombroDer, 25f)
                .Desplazada(new Vector3(0f, -0.1f, 0f))),
            (0.7f, N.Con(Articulacion.Torso, 25f)
                .Con(Articulacion.CaderaIzq, -45f).Con(Articulacion.CaderaDer, -45f)
                .Con(Articulacion.RodillaIzq, 70f).Con(Articulacion.RodillaDer, 70f)
                .Desplazada(new Vector3(0f, -0.3f, 0f))),
            (1f, N));

        public static readonly Secuencia DispararTaser = new Secuencia(
            (0f, N),
            (0.1f, N.Con(Articulacion.Torso, 4f).Con(Articulacion.HombroDer, -90f).Con(Articulacion.CodoDer, -5f)
                .Con(Articulacion.HombroIzq, -60f, 0f, -20f).Con(Articulacion.CodoIzq, -60f)),
            (0.16f, N.Con(Articulacion.Torso, -3f).Con(Articulacion.HombroDer, -100f).Con(Articulacion.CodoDer, -15f)
                .Con(Articulacion.HombroIzq, -60f, 0f, -20f).Con(Articulacion.CodoIzq, -60f)),
            (0.3f, N.Con(Articulacion.HombroDer, -88f).Con(Articulacion.CodoDer, -5f)),
            (0.45f, N));

        /// Guardia sin cartucho levanta el brazo para golpear.
        public static readonly Secuencia PrepararGolpe = new Secuencia(
            (0f, N),
            (0.12f, N.Con(Articulacion.Torso, -8f, -18f).Con(Articulacion.HombroDer, -120f, 0f, -35f)
                .Con(Articulacion.CodoDer, -95f).Con(Articulacion.HombroIzq, -60f, 0f, 25f)
                .Con(Articulacion.CodoIzq, -70f).Con(Articulacion.RodillaDer, 12f)),
            (0.4f, N.Con(Articulacion.Torso, -10f, -22f).Con(Articulacion.HombroDer, -130f, 0f, -40f)
                .Con(Articulacion.CodoDer, -105f).Con(Articulacion.HombroIzq, -65f, 0f, 30f)
                .Con(Articulacion.CodoIzq, -75f).Con(Articulacion.RodillaDer, 15f)));

        /// Golpe directo del guardia: el brazo sale hacia delante.
        public static readonly Secuencia GolpeGuardia = new Secuencia(
            (0f, N.Con(Articulacion.Torso, -8f, -18f).Con(Articulacion.HombroDer, -120f, 0f, -35f).Con(Articulacion.CodoDer, -95f)),
            (0.08f, N.Con(Articulacion.Torso, 10f, 14f).Con(Articulacion.HombroDer, -85f, 0f, -10f)
                .Con(Articulacion.CodoDer, -10f).Con(Articulacion.HombroIzq, -45f, 0f, 20f)
                .Con(Articulacion.CodoIzq, -85f).Con(Articulacion.RodillaIzq, 14f)),
            (0.2f, N.Con(Articulacion.Torso, 6f, 8f).Con(Articulacion.HombroDer, -70f).Con(Articulacion.CodoDer, -20f)));
    }
}
