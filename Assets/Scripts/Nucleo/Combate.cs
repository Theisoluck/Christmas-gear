using UnityEngine;

namespace ChristmasGear.Nucleo
{
    /// Cuenta los golpes encadenados de Dorian. El tercero dentro de la ventana derriba.
    public class Combo
    {
        public const float Ventana = 0.6f;
        public int Golpes { get; private set; }
        float reloj;

        /// Devuelve el número de golpe (1, 2 o 3). Tras el tercero vuelve a empezar.
        public int Registrar()
        {
            Golpes++;
            reloj = 0f;
            int n = Golpes;
            if (Golpes >= 3) Golpes = 0;
            return n;
        }

        public void Actualizar(float dt)
        {
            if (Golpes == 0) return;
            reloj += dt;
            if (reloj > Ventana) Golpes = 0;
        }

        public void Reiniciar()
        {
            Golpes = 0;
            reloj = 0f;
        }
    }

    public static class ReglasCombate
    {
        public const float Aturdimiento = 0.7f;
        public const float AnguloBloqueo = 60f;
        public const float AlcanceGolpe = 1.2f;
        public const float AnguloGolpe = 60f;
        public const float RuidoGolpe = 4f;
        public const float RuidoPatada = 5f;
        public const float RuidoTaser = 6f;
        public const float Retroceso = 0.4f;
        public const float TambaleoEscape = 0.5f;
        /// Tras soltarse, escapar o recuperarse de un golpe, el guardia tarda esto en poder atrapar por contacto.
        public const float GraciaCaptura = 1f;
        public const int DanoTaser = 10;
        public const int DanoGolpeGuardia = 20;
        public const float AturdimientoTaser = 2.5f;
        public const float VelArrastre = 0.9f;
        public const float AlcanceTaser = 6f;

        /// Un guardia alertado y no aturdido bloquea los golpes que le llegan de frente.
        public static bool Bloquea(bool alertado, bool aturdido, Vector3 posGuardia, Vector3 frenteGuardia, Vector3 posDorian)
        {
            if (!alertado || aturdido) return false;
            Vector3 hacia = posDorian - posGuardia;
            hacia.y = 0f;
            frenteGuardia.y = 0f;
            if (hacia.sqrMagnitude < 0.0001f || frenteGuardia.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(frenteGuardia, hacia) <= AnguloBloqueo;
        }
    }

    public enum ResultadoGolpe { Nada, Aturdio, Derribo, Bloqueado }

    public enum FinSujecion { Ninguno, Inconsciente, Escapo, Soltado, Muerto }

    /// Dorian sujeta a un guardia por detrás (o arrastra un cuerpo). Mantener E estrangula,
    /// pero solo después de haberla soltado una vez: la pulsación que inició la sujeción no cuenta.
    public class Sujecion
    {
        public const float TiempoEstrangular = 2.5f;
        public const float TiempoEscape = 6f;

        public bool Activa { get; private set; }
        public bool ConCuerpo { get; private set; }
        public bool Estrangulando { get; private set; }
        /// Avance del estrangulamiento (0 a 1). Se conserva si se suelta E.
        public float Progreso { get; private set; }

        bool armada;
        float escape;

        public bool Iniciar(bool cuerpo, bool eSostenida)
        {
            if (Activa) return false;
            Activa = true;
            ConCuerpo = cuerpo;
            Estrangulando = false;
            Progreso = 0f;
            escape = 0f;
            armada = !eSostenida;
            return true;
        }

        public FinSujecion Actualizar(float dt, bool eSostenida, bool pausarEscape)
        {
            if (!Activa || ConCuerpo) return FinSujecion.Ninguno;
            if (!eSostenida) armada = true;
            Estrangulando = armada && eSostenida;

            if (Estrangulando)
            {
                Progreso = Mathf.Min(1f, Progreso + dt / TiempoEstrangular);
                if (Progreso >= 1f - 0.0001f) return Terminar(FinSujecion.Inconsciente);
                return FinSujecion.Ninguno;
            }

            if (!pausarEscape)
            {
                escape += dt;
                if (escape >= TiempoEscape - 0.0001f) return Terminar(FinSujecion.Escapo);
            }
            return FinSujecion.Ninguno;
        }

        public FinSujecion Matar()
        {
            if (!Activa || ConCuerpo) return FinSujecion.Ninguno;
            return Terminar(FinSujecion.Muerto);
        }

        public FinSujecion Soltar()
        {
            if (!Activa) return FinSujecion.Ninguno;
            return Terminar(FinSujecion.Soltado);
        }

        FinSujecion Terminar(FinSujecion fin)
        {
            Activa = false;
            ConCuerpo = false;
            Estrangulando = false;
            return fin;
        }
    }

    /// Taser quitado a un guardia: un solo disparo y después queda inútil.
    public class ArmaRecogida
    {
        public const float DuracionAviso = 2f;
        public int Tiros { get; private set; }
        /// Verdadero durante el aviso que sigue al disparo.
        public bool Inutilizada { get; private set; }
        float aviso;

        public bool Recoger()
        {
            if (Tiros > 0) return false;
            Tiros = 1;
            Inutilizada = false;
            aviso = 0f;
            return true;
        }

        public bool Disparar()
        {
            if (Tiros == 0) return false;
            Tiros = 0;
            Inutilizada = true;
            aviso = DuracionAviso;
            return true;
        }

        public void Actualizar(float dt)
        {
            if (!Inutilizada) return;
            aviso -= dt;
            if (aviso <= 0f) Inutilizada = false;
        }

        public void Perder()
        {
            Tiros = 0;
            Inutilizada = false;
            aviso = 0f;
        }
    }

    /// Una línea que se escribe letra a letra (respuesta del interrogatorio) y desaparece 2 s después de completarse.
    public class LineaEscrita
    {
        public const float Espera = 2f;
        public string Hablante { get; }
        public string Texto { get; }
        public int LetrasVisibles { get; private set; }
        public string TextoVisible => Texto.Substring(0, LetrasVisibles);
        public bool Completa => LetrasVisibles >= Texto.Length;
        public bool Terminada => tiempo >= Texto.Length / LlamadaRadio.LetrasPorSegundo + Espera;
        float tiempo;

        public LineaEscrita(string hablante, string texto)
        {
            Hablante = hablante;
            Texto = texto ?? "";
        }

        public void Actualizar(float dt)
        {
            tiempo += dt;
            LetrasVisibles = Mathf.Min(Texto.Length, Mathf.FloorToInt(tiempo * LlamadaRadio.LetrasPorSegundo + 0.0001f));
        }
    }
    /// Vida de Dorian. Al llegar a cero termina en la celda.
    public class Vida
    {
        public const int Max = 100;
        public int Actual { get; private set; } = Max;
        public bool Vacia => Actual <= 0;

        /// Resta vida sin bajar de cero. Devuelve true solo en la llamada que la deja en cero.
        public bool Danar(int cantidad)
        {
            if (Vacia || cantidad <= 0) return false;
            Actual = Mathf.Max(0, Actual - cantidad);
            return Vacia;
        }
    }

    public enum ResultadoForcejeo { EnCurso, Libre, Fallo }

    /// Dorian agarrado pulsa E rápido: 8 veces antes de 3 s lo sueltan, si no, va a la celda.
    public class Forcejeo
    {
        public const int Pulsaciones = 8;
        public const float Limite = 3f;
        public int Cuenta { get; private set; }
        public float Progreso => Mathf.Clamp01((float)Cuenta / Pulsaciones);
        float tiempo;

        public void Iniciar()
        {
            Cuenta = 0;
            tiempo = 0f;
        }

        public void Pulsar()
        {
            if (Cuenta < Pulsaciones) Cuenta++;
        }

        public ResultadoForcejeo Actualizar(float dt)
        {
            if (Cuenta >= Pulsaciones) return ResultadoForcejeo.Libre;
            tiempo += dt;
            return tiempo >= Limite ? ResultadoForcejeo.Fallo : ResultadoForcejeo.EnCurso;
        }
    }

    public enum FasePelea { Cubierto, Preparando, Abierto }

    /// Guardia sin cartucho peleando: se cubre, prepara el golpe, golpea y queda abierto un instante.
    public class CicloPelea
    {
        public const float Cubierto = 0.7f;
        public const float Preparando = 0.4f;
        public const float Abierto = 0.5f;
        const float Margen = 0.0001f;

        public FasePelea Fase { get; private set; }
        public bool Bloquea => Fase != FasePelea.Abierto;
        float tiempo;

        public void Reiniciar()
        {
            Fase = FasePelea.Cubierto;
            tiempo = 0f;
        }

        /// Devuelve true en el cuadro en que termina la preparación: es el momento del golpe.
        public bool Actualizar(float dt)
        {
            tiempo += dt;
            switch (Fase)
            {
                case FasePelea.Cubierto:
                    if (tiempo + Margen < Cubierto) return false;
                    Fase = FasePelea.Preparando;
                    tiempo = 0f;
                    return false;
                case FasePelea.Preparando:
                    if (tiempo + Margen < Preparando) return false;
                    Fase = FasePelea.Abierto;
                    tiempo = 0f;
                    return true;
                default:
                    if (tiempo + Margen < Abierto) return false;
                    Reiniciar();
                    return false;
            }
        }
    }
}
