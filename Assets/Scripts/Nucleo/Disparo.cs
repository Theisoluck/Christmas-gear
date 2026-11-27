namespace ChristmasGear.Nucleo
{
    public enum ResultadoDisparo { Disparado, SinMunicion, Enfriamiento }

    /// Reglas puras compartidas por el arma y el proyectil.
    public static class Disparo
    {
        public static bool Alcanza(ArmaDatos arma, float distancia) => distancia <= arma.Alcanza;

        /// Fuera del alcance no hay impacto y, por tanto, no se oye nada.
        public static float Ruido(ArmaDatos arma, float distancia) => Alcanza(arma, distancia) ? arma.Radio : 0f;

        public static ResultadoDisparo Resolver(Municion municion, float ahora)
        {
            if (municion.Actual <= 0) return ResultadoDisparo.SinMunicion;
            return municion.Disparar(ahora) ? ResultadoDisparo.Disparado : ResultadoDisparo.Enfriamiento;
        }
    }
}
