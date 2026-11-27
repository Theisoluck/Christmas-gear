using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Genera por código las muestras de audio del juego (mono, 22050 Hz). No usa archivos externos.
    public static class Sintetizador
    {
        public const int Frecuencia = 22050;
        const float Pico = 0.9f;
        const float DosPi = Mathf.PI * 2f;

        /// Paso sobre nieve: 0.12 s de ruido filtrado con ataque de 5 ms y caída exponencial.
        public static float[] Paso(int semilla)
        {
            var rng = new System.Random(semilla);
            int n = (int)(Frecuencia * 0.12f);
            var m = new float[n];
            float filtrado = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtrado += 0.25f * (ruido - filtrado);
                float env = t < 0.005f ? t / 0.005f : Mathf.Exp(-(t - 0.005f) / 0.025f);
                m[i] = filtrado * env;
            }
            return Normalizar(m);
        }

        /// Pista de suspenso de 8 s que se repite sin corte: 10 pulsos de 0.8 s (75 bpm) con bajo en 55 Hz,
        /// un golpe de ruido en cada tiempo y notas tensas que entran y salen. Empieza y termina en silencio.
        public static float[] Suspenso()
        {
            const float duracion = 8f;
            const float pulso = 0.8f;
            var rng = new System.Random(75);
            int n = Frecuencia * 8;
            var m = new float[n];
            float filtrado = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float tb = t % pulso;

                float bajo = Mathf.Sin(DosPi * 55f * t) * Mathf.Exp(-tb / 0.35f) * 0.5f;

                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtrado += 0.3f * (ruido - filtrado);
                float envGolpe = tb < 0.003f ? tb / 0.003f : Mathf.Exp(-(tb - 0.003f) / 0.03f);
                float golpe = filtrado * envGolpe * 0.35f;

                // Re menor con novena bemol: cada nota tiene una envolvente que vale 0 al inicio y al final del bucle.
                float fase = t / duracion;
                float re = Mathf.Sin(DosPi * 293.7f * t) * Cuadrado(Mathf.Sin(Mathf.PI * fase)) * 0.16f;
                float mib = Mathf.Sin(DosPi * 311.1f * t) * Cuadrado(Mathf.Sin(Mathf.PI * fase * 2f)) * 0.1f;
                float la = Mathf.Sin(DosPi * 440f * t) * Cuadrado(Mathf.Sin(Mathf.PI * fase * 4f)) * 0.06f;

                m[i] = bajo + golpe + re + mib + la;
            }
            return Normalizar(m);
        }

        /// Carga del taser: 0.8 s de onda cuadrada a 120 Hz con ruido eléctrico.
        public static float[] Taser()
        {
            var rng = new System.Random(120);
            int n = (int)(Frecuencia * 0.8f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float cuadrada = Mathf.Sin(DosPi * 120f * t) >= 0f ? 1f : -1f;
                float ruido = (float)rng.NextDouble();
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Min(1f, (0.8f - t) / 0.05f) * (0.6f + 0.4f * t / 0.8f);
                m[i] = cuadrada * (0.6f + 0.4f * ruido) * env;
            }
            return Normalizar(m);
        }

        /// Disparo del taser: 0.25 s de ruido brillante con caída rápida.
        public static float[] Disparo()
        {
            var rng = new System.Random(250);
            int n = (int)(Frecuencia * 0.25f);
            var m = new float[n];
            float anterior = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                float brillante = ruido - anterior;
                anterior = ruido;
                m[i] = brillante * Mathf.Exp(-t / 0.05f);
            }
            return Normalizar(m);
        }

        /// Estática de sintonización: 0.9 s de ruido que sube y baja, con crujidos sueltos.
        public static float[] Estatica()
        {
            var rng = new System.Random(900);
            int n = (int)(Frecuencia * 0.9f);
            var m = new float[n];
            float filtrado = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtrado += 0.55f * (ruido - filtrado);
                float crujido = rng.NextDouble() < 0.004 ? (float)(rng.NextDouble() * 2.0 - 1.0) * 2f : 0f;
                float env = Mathf.Min(1f, t / 0.03f) * Mathf.Min(1f, (0.9f - t) / 0.08f) * (0.7f + 0.3f * Mathf.Sin(DosPi * 7f * t));
                m[i] = (filtrado + crujido) * env;
            }
            return Normalizar(m);
        }

        /// Golpe recibido: 0.18 s de cuerpo grave y ruido apagado, con ataque breve y caída rápida.
        public static float[] Golpe()
        {
            var rng = new System.Random(180);
            int n = (int)(Frecuencia * 0.18f);
            var m = new float[n];
            float filtrado = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtrado += 0.2f * (ruido - filtrado);
                float grave = Mathf.Sin(DosPi * (95f - 35f * t / 0.18f) * t);
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t / 0.045f);
                m[i] = (grave * 0.75f + filtrado * 0.5f) * env;
            }
            return Normalizar(m);
        }

        /// Chasquido al colgar: 0.08 s, golpe seco con caída muy rápida.
        public static float[] Chasquido()
        {
            var rng = new System.Random(80);
            int n = (int)(Frecuencia * 0.08f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                m[i] = (ruido * 0.6f + Mathf.Sin(DosPi * 1800f * t) * 0.4f) * Mathf.Exp(-t / 0.008f);
            }
            return Normalizar(m);
        }

        /// Pitido de diálogo: 35 ms de onda cuadrada suavizada, ataque de 2 ms y caída que termina casi en silencio.
        public static float[] Pitido(float frecuencia)
        {
            int n = (int)(Frecuencia * 0.035f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float onda = (float)System.Math.Tanh(4f * Mathf.Sin(DosPi * frecuencia * t));
                float ataque = Mathf.Min(1f, t / 0.002f);
                float caida = Mathf.Exp(-t / 0.009f);
                m[i] = onda * ataque * caida;
            }
            return Normalizar(m);
        }

        /// Reja que cae y se cierra con cerrojo.
        public static float[] Reja()
        {
            var rng = new System.Random(71);
            int n = (int)(Frecuencia * 0.55f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                float golpe = Mathf.Sin(DosPi * 90f * t) * Mathf.Exp(-t * 14f)
                    + Mathf.Sin(DosPi * 180f * t) * Mathf.Exp(-t * 22f) * 0.4f;
                float env = t < 0.005f ? t / 0.005f : Mathf.Exp(-(t - 0.005f) / 0.08f);
                float cerrojo = 0f;
                if (t > 0.35f)
                {
                    float tc = t - 0.35f;
                    cerrojo = (Mathf.Sin(DosPi * 140f * tc) + ruido * 0.25f) * Mathf.Exp(-tc * 28f) * 0.8f;
                }
                m[i] = golpe * env * 0.8f + cerrojo;
            }
            return Normalizar(m, 0.85f);
        }

        /// Disparo de pistola de espuma: 0.12 s de chasquido neumático con tono descendente.
        public static float[] Espuma()
        {
            var rng = new System.Random(312);
            int n = (int)(Frecuencia * 0.12f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                float tono = Mathf.Sin(DosPi * (620f - 3000f * t) * t);
                m[i] = (tono * 0.7f + ruido * 0.3f) * Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t / 0.022f);
            }
            return Normalizar(m);
        }

        /// Granada de humo: 0.6 s de siseo con ataque y caída suaves.
        public static float[] Humo()
        {
            var rng = new System.Random(606);
            int n = (int)(Frecuencia * 0.6f);
            var m = new float[n];
            float filtrado = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtrado += 0.4f * (ruido - filtrado);
                float env = Mathf.Min(1f, t / 0.05f) * Mathf.Min(1f, (0.6f - t) / 0.15f);
                m[i] = filtrado * env;
            }
            return Normalizar(m);
        }

        /// Regalo señuelo: 0.35 s de campana con un segundo tono más agudo.
        public static float[] Senuelo()
        {
            int n = (int)(Frecuencia * 0.35f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float campana = Mathf.Sin(DosPi * 880f * t) * 0.7f + Mathf.Sin(DosPi * 1320f * t) * 0.3f;
                m[i] = campana * Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t / 0.09f);
            }
            return Normalizar(m);
        }

        /// Alarma general de la fábrica: 0.8 s de sirena de dos tonos con envolvente suave.
        public static float[] Alarma()
        {
            int n = (int)(Frecuencia * 0.8f);
            var m = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float tono = t < 0.4f ? 620f : 820f;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Min(1f, (0.8f - t) / 0.08f);
                m[i] = Mathf.Sin(DosPi * tono * t) * env * 0.8f;
            }
            return Normalizar(m);
        }

        /// Música de combate contra el jefe: 4 s a 150 bpm, bucle sin corte y más densa que el suspenso.
        public static float[] Combate()
        {
            const float duracion = 4f;
            const float pulso = 0.4f;
            var rng = new System.Random(150);
            int n = Frecuencia * 4;
            var m = new float[n];
            float filtrado = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Frecuencia;
                float tb = t % pulso;
                float bajo = Mathf.Sin(DosPi * 73.5f * t) * Mathf.Exp(-tb / 0.16f) * 0.55f;
                float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
                filtrado += 0.35f * (ruido - filtrado);
                float ataque = Mathf.Min(1f, t / 0.01f);
                float golpe = filtrado * Mathf.Exp(-tb / 0.02f) * 0.3f * ataque;
                float fase = t / duracion;
                float nota = Mathf.Sin(DosPi * 349.2f * t) * Cuadrado(Mathf.Sin(Mathf.PI * fase * 4f)) * 0.18f;
                float agudo = Mathf.Sin(DosPi * 523.3f * t) * Cuadrado(Mathf.Sin(Mathf.PI * fase * 8f)) * 0.08f;
                m[i] = bajo + golpe + nota + agudo;
            }
            return Normalizar(m);
        }

        static float Cuadrado(float x) => x * x;

        static float[] Normalizar(float[] m, float pico = Pico)
        {
            float max = 0f;
            foreach (var s in m) max = Mathf.Max(max, Mathf.Abs(s));
            if (max <= 0f) return m;
            float k = pico / max;
            for (int i = 0; i < m.Length; i++) m[i] *= k;
            return m;
        }
    }
}
