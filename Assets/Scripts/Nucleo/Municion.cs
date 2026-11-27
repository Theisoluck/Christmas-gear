namespace ChristmasGear.Nucleo
{
    /// Estado de munición de un arma de juguete. Sin dependencias de Unity.
    public class Municion
    {
        public int Actual { get; private set; }
        public int Maxima => Datos.MunicionMaxima;
        public ArmaDatos Datos { get; }

        float ultimoDisparo = -1000f;

        public Municion(ArmaDatos datos)
        {
            Datos = datos;
            Actual = datos.MunicionInicial;
        }

        public bool Disparar(float ahora)
        {
            if (Actual <= 0 || ahora - ultimoDisparo < Datos.Cadencia) return false;
            Actual--;
            ultimoDisparo = ahora;
            return true;
        }

        /// Devuelve cuántas unidades se guardaron realmente.
        public int Recoger(int cantidad)
        {
            if (cantidad <= 0) return 0;
            int antes = Actual;
            Actual = System.Math.Min(Maxima, Actual + cantidad);
            return Actual - antes;
        }
    }
}
