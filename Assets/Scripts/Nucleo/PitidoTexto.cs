namespace ChristmasGear.Nucleo
{
    /// Cuándo suena el pitido de un diálogo que se escribe letra por letra y con qué tono según quién habla.
    /// Suena en la 1.ª, 3.ª, 5.ª letra..., sin contar espacios ni signos, y como máximo una vez por cuadro.
    public static class PitidoTexto
    {
        public static bool Debe(string texto, int letrasAntes, int letrasDespues)
        {
            if (string.IsNullOrEmpty(texto) || letrasDespues <= letrasAntes) return false;
            int a = Contar(texto, letrasAntes);
            int d = Contar(texto, letrasDespues);
            return (d + 1) / 2 > (a + 1) / 2;
        }

        public static float Tono(string hablante)
        {
            switch (hablante)
            {
                case "Dorian": return 620f;
                case "Sebastian": return 330f;
                case "Guardia": return 440f;
                default: return 500f;
            }
        }

        static int Contar(string texto, int hasta)
        {
            if (hasta > texto.Length) hasta = texto.Length;
            int n = 0;
            for (int i = 0; i < hasta; i++)
                if (char.IsLetterOrDigit(texto[i])) n++;
            return n;
        }
    }
}
