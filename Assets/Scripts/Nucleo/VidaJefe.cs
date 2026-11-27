namespace ChristmasGear.Nucleo
{
    /// Vida y postura del guardia gigante. La postura se llena con impactos no letales;
    /// solo al estar llena admite un contraataque de Dorian.
    public class VidaJefe
    {
        public const int Max = 6;
        public int Actual { get; private set; } = Max;
        public float Postura { get; private set; }
        public bool Derrotada => Actual <= 0;

        /// Devuelve true cuando la postura se llena y se abre la ventana de contraataque.
        public bool RecibirImpacto(float impacto)
        {
            if (Derrotada || impacto <= 0f) return false;
            bool estabaLlena = Postura >= 1f;
            Postura = System.Math.Min(1f, Postura + impacto);
            return !estabaLlena && Postura >= 1f;
        }

        /// Un contraataque solo cuenta si la postura está llena. Quita una vida y reinicia la postura.
        public bool Contraatacar()
        {
            if (Derrotada || Postura < 1f) return false;
            Actual--;
            Postura = 0f;
            return true;
        }

        public void Reiniciar()
        {
            Actual = Max;
            Postura = 0f;
        }
    }
}
