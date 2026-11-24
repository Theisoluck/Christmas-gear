namespace ChristmasGear.Nucleo
{
    /// Cada cuánto suena un paso de Dorian y qué tan fuerte, según cómo se mueve.
    public static class Pasos
    {
        public static float Intervalo(Postura p, bool corriendo, bool conCaja)
        {
            if (conCaja) return 0.6f;
            if (corriendo) return 0.28f;
            return p switch
            {
                Postura.Agachado => 0.6f,
                Postura.Arrastrado => 0.8f,
                _ => 0.42f
            };
        }

        public static float Volumen(Postura p, bool corriendo, bool conCaja)
        {
            if (conCaja) return 0.08f;
            if (corriendo) return 0.9f;
            return p switch
            {
                Postura.Agachado => 0.25f,
                Postura.Arrastrado => 0.12f,
                _ => 0.55f
            };
        }
    }
}
