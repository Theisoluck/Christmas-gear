using ChristmasGear.Juego;
using NUnit.Framework;

namespace ChristmasGear.Tests
{
    public class ControlesTests
    {
        /// Al salir de Play el Input System desactiva todas las acciones. La siguiente sesión debe recrearlas.
        [Test]
        public void AccionesDesactivadas_SeRecreanAlAsegurar()
        {
            Controles.Asegurar();
            Controles.Mover.Disable();
            Controles.Confirmar.Disable();
            Controles.Asegurar();
            Assert.IsTrue(Controles.Mover.enabled);
            Assert.IsTrue(Controles.Confirmar.enabled);
        }
    }
}
