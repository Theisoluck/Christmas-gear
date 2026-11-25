using System.Globalization;
using UnityEngine;

namespace ChristmasGear.Nucleo
{
    public enum FaseLlamada { Sintonizando, Hablando, Terminada }

    /// Una llamada por radio: primero sintoniza la estación (el dial va de la frecuencia anterior a la nueva),
    /// después escribe cada línea letra por letra. Cada línea es "Hablante|Texto".
    public class LlamadaRadio
    {
        public const float DuracionSintonia = 0.9f;
        public const float LetrasPorSegundo = 40f;
        public const float DialMin = 118f;
        public const float DialMax = 131f;

        public string Estacion { get; }
        public float Frecuencia { get; }
        public FaseLlamada Fase { get; private set; } = FaseLlamada.Sintonizando;
        public int Indice { get; private set; }

        readonly float frecuenciaAnterior;
        readonly string[] hablantes;
        readonly string[] textos;
        float tiempoSintonia;
        float tiempoLinea;
        bool completada;

        public LlamadaRadio(string estacion, float frecuencia, float frecuenciaAnterior, string[] lineas)
        {
            Estacion = estacion ?? "";
            Frecuencia = frecuencia;
            this.frecuenciaAnterior = frecuenciaAnterior;
            lineas ??= new string[0];
            hablantes = new string[lineas.Length];
            textos = new string[lineas.Length];
            for (int i = 0; i < lineas.Length; i++)
            {
                string l = lineas[i] ?? "";
                int sep = l.IndexOf('|');
                hablantes[i] = sep >= 0 ? l.Substring(0, sep) : "";
                textos[i] = sep >= 0 ? l.Substring(sep + 1) : l;
            }
        }

        public string Hablante => Indice < hablantes.Length ? hablantes[Indice] : "";
        public string Texto => Indice < textos.Length ? textos[Indice] : "";

        public int LetrasVisibles
        {
            get
            {
                if (Fase != FaseLlamada.Hablando) return 0;
                if (completada) return Texto.Length;
                return Mathf.Min(Texto.Length, Mathf.FloorToInt(tiempoLinea * LetrasPorSegundo + 0.0001f));
            }
        }

        public string TextoVisible => Texto.Substring(0, LetrasVisibles);
        public bool LineaCompleta => Fase == FaseLlamada.Hablando && LetrasVisibles >= Texto.Length;
        public bool Escribiendo => Fase == FaseLlamada.Hablando && !LineaCompleta;
        public float ProgresoSintonia => Fase == FaseLlamada.Sintonizando ? Mathf.Clamp01(tiempoSintonia / DuracionSintonia) : 1f;
        public float FrecuenciaDial => Mathf.Lerp(frecuenciaAnterior, Frecuencia, ProgresoSintonia);

        public void Actualizar(float dt)
        {
            if (Fase == FaseLlamada.Sintonizando)
            {
                tiempoSintonia += dt;
                if (tiempoSintonia >= DuracionSintonia) EmpezarLinea();
            }
            else if (Fase == FaseLlamada.Hablando)
            {
                tiempoLinea += dt;
            }
        }

        /// Durante la sintonía la salta. Con la línea a medias la completa. Con la línea completa pasa a la siguiente.
        public void Avanzar()
        {
            switch (Fase)
            {
                case FaseLlamada.Sintonizando:
                    EmpezarLinea();
                    break;
                case FaseLlamada.Hablando:
                    if (!LineaCompleta) { completada = true; break; }
                    Indice++;
                    if (Indice >= textos.Length) Fase = FaseLlamada.Terminada;
                    else { tiempoLinea = 0f; completada = false; }
                    break;
            }
        }

        void EmpezarLinea()
        {
            Fase = textos.Length > 0 ? FaseLlamada.Hablando : FaseLlamada.Terminada;
            tiempoLinea = 0f;
            completada = false;
        }

        public static string Formato(float f) => f.ToString("0.00", CultureInfo.InvariantCulture);

        public static float PosicionDial(float f) => Mathf.Clamp01((f - DialMin) / (DialMax - DialMin));
    }
}
