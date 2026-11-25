namespace ChristmasGear.Nucleo
{
    /// Cuadros de la boca en la pantalla de radio.
    public static class AnimacionRadio
    {
        public const float CuadroBoca = 0.1f;
        static readonly int[] SecuenciaBoca = { 1, 2, 1, 0 };

        /// 0 cerrada, 1 entreabierta, 2 abierta. Solo se mueve mientras su línea se está escribiendo.
        public static int Boca(bool escribiendo, float tiempo)
        {
            if (!escribiendo) return 0;
            int i = (int)(tiempo / CuadroBoca) % SecuenciaBoca.Length;
            return SecuenciaBoca[i < 0 ? 0 : i];
        }
    }

    /// Algo que se activa un rato corto a intervalos al azar (parpadeo, interferencia). Siempre igual para la
    /// misma semilla. El tiempo que se consulta solo avanza.
    public class Intermitente
    {
        readonly System.Random rng;
        readonly float intervaloMin, intervaloMax, duracion;
        float inicio;

        public Intermitente(int semilla, float intervaloMin, float intervaloMax, float duracion)
        {
            rng = new System.Random(semilla);
            this.intervaloMin = intervaloMin;
            this.intervaloMax = intervaloMax;
            this.duracion = duracion;
            inicio = Siguiente();
        }

        float Siguiente() => intervaloMin + (float)rng.NextDouble() * (intervaloMax - intervaloMin);

        public bool Activo(float tiempo)
        {
            while (tiempo >= inicio + duracion) inicio += Siguiente();
            return tiempo >= inicio;
        }
    }
}
