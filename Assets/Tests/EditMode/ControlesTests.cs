using System.Linq;
using ChristmasGear.Juego;
using NUnit.Framework;
using UnityEngine.InputSystem;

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

        [Test]
        public void Combate_TeclasExisten()
        {
            Controles.Asegurar();
            foreach (var a in new[] { Controles.Golpe, Controles.Disparar, Controles.Interrogar })
            {
                Assert.IsNotNull(a);
                Assert.IsTrue(a.enabled, a.name);
            }
        }

        [Test]
        public void Ruleta_SeAbreConTabYSinChoques()
        {
            Controles.Asegurar();
            Assert.IsNotNull(Controles.Ruleta);
            Assert.IsTrue(Controles.Ruleta.enabled);
            Assert.AreEqual("<Keyboard>/tab", Controles.Ruleta.bindings[0].path);
            var otras = new[] { Controles.Mover, Controles.Correr, Controles.Agacharse, Controles.Arrastrarse, Controles.Cobertura,
                Controles.Accion, Controles.Lanzar, Controles.Caja, Controles.Avanzar, Controles.Pausa, Controles.Confirmar,
                Controles.Reiniciar, Controles.Titulo, Controles.Golpe, Controles.Disparar, Controles.Interrogar };
            Assert.IsFalse(otras.SelectMany(a => a.bindings).Any(b => b.path == Controles.Ruleta.bindings[0].path));
        }

        [Test]
        public void Teclas_SinChoques()
        {
            Controles.Asegurar();
            var combate = new[] { Controles.Golpe, Controles.Disparar, Controles.Interrogar };
            var otras = new[] { Controles.Mover, Controles.Correr, Controles.Agacharse, Controles.Arrastrarse, Controles.Cobertura,
                Controles.Ruleta, Controles.Accion, Controles.Lanzar, Controles.Caja, Controles.Avanzar, Controles.Pausa, Controles.Confirmar,
                Controles.Reiniciar, Controles.Titulo };
            var usadas = otras.SelectMany(a => a.bindings).Where(b => !b.isComposite).Select(b => b.path).ToList();
            foreach (var a in combate)
                foreach (var b in a.bindings)
                    Assert.IsFalse(usadas.Contains(b.path), a.name + " choca con " + b.path);
            Assert.AreEqual(3, combate.SelectMany(a => a.bindings).Select(b => b.path).Distinct().Count());
        }
    }
}
