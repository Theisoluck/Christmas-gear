namespace ChristmasGear.Nucleo
{
    /// Arsenal de juguete de la fábrica. Ninguna arma perfora, quema o dispara proyectil real.
    public enum TipoArma { Espuma, Nieve, Rifle, Humo, Senuelo }

    /// Datos inmutables de un arma. El daño se mide como impacto sobre la postura del jefe,
    /// nunca como vida que se quita a una persona.
    public sealed class ArmaDatos
    {
        public static readonly ArmaDatos[] Catalogo =
        {
            new ArmaDatos(TipoArma.Espuma, "PISTOLA ESPUMA", 6, 12, 0.28f, 5f, 12f, 0.45f),
            new ArmaDatos(TipoArma.Nieve, "LANZANIEVE", 4, 8, 0.20f, 7f, 10f, 0.6f),
            new ArmaDatos(TipoArma.Rifle, "RIFLE ESPUMA", 10, 20, 0.34f, 7f, 18f, 0.18f),
            new ArmaDatos(TipoArma.Humo, "GRANADA HUMO", 2, 4, 0.08f, 6f, 9f, 1.2f),
            new ArmaDatos(TipoArma.Senuelo, "REGALO DISTRACCION", 3, 6, 0.12f, 14f, 11f, 1f)
        };

        public TipoArma Id { get; }
        public string Nombre { get; }
        public int MunicionInicial { get; }
        public int MunicionMaxima { get; }
        /// Cuánto desestabiliza al guardia gigante. No es daño letal.
        public float Impacto { get; }
        /// Radio del ruido que hace al disparar o estallar.
        public float Radio { get; }
        public float Alcanza { get; }
        public float Cadencia { get; }
        public bool NoLetal => true;

        ArmaDatos(TipoArma id, string nombre, int inicial, int maxima, float impacto, float radio, float alcanza, float cadencia)
        {
            Id = id;
            Nombre = nombre;
            MunicionInicial = inicial;
            MunicionMaxima = maxima;
            Impacto = impacto;
            Radio = radio;
            Alcanza = alcanza;
            Cadencia = cadencia;
        }

        public static ArmaDatos De(TipoArma id)
        {
            foreach (var arma in Catalogo)
                if (arma.Id == id) return arma;
            return Catalogo[0];
        }
    }
}
