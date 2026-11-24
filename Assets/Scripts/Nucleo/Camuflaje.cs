namespace ChristmasGear.Nucleo
{
    /// Qué tan lejos ve un guardia a Dorian según dónde esté escondido o si lleva la caja de regalo puesta.
    public static class Camuflaje
    {
        public const float FactorSospechaCaja = 0.5f;

        /// Caja efectiva y quieto: no se ve. Moviéndose con ella: alcance de agachado. Sin caja: según la postura.
        public static float Alcance(float alcance, Postura postura, bool escondido, bool cajaEfectiva, bool moviendose)
        {
            if (escondido) return 0f;
            if (cajaEfectiva) return moviendose ? alcance * Vision.FactorAgachado : 0f;
            return Vision.AlcanceEfectivo(alcance, postura, false);
        }

        /// Con la caja puesta la sospecha sube más despacio: parece un regalo más.
        public static float FactorSospecha(bool cajaEfectiva) => cajaEfectiva ? FactorSospechaCaja : 1f;
    }
}
