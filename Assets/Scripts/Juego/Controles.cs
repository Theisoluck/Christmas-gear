using UnityEngine;
using UnityEngine.InputSystem;

namespace ChristmasGear.Juego
{
    /// Único lugar donde se definen las teclas del juego (solo teclado).
    public static class Controles
    {
        public static InputAction Mover { get; private set; }
        public static InputAction Correr { get; private set; }
        public static InputAction Agacharse { get; private set; }
        public static InputAction Arrastrarse { get; private set; }
        public static InputAction Cobertura { get; private set; }
        public static InputAction Accion { get; private set; }
        public static InputAction Lanzar { get; private set; }
        public static InputAction Avanzar { get; private set; }
        public static InputAction Pausa { get; private set; }
        public static InputAction Confirmar { get; private set; }
        public static InputAction Reiniciar { get; private set; }
        public static InputAction Titulo { get; private set; }

        static bool creados;

        public static void Asegurar()
        {
            if (creados) return;
            creados = true;

            Mover = new InputAction("Mover", InputActionType.Value);
            Mover.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Mover.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

            Correr = Boton("Correr", "<Keyboard>/leftShift");
            Agacharse = Boton("Agacharse", "<Keyboard>/c");
            Arrastrarse = Boton("Arrastrarse", "<Keyboard>/z");
            Cobertura = Boton("Cobertura", "<Keyboard>/q");
            Accion = Boton("Accion", "<Keyboard>/e");
            Lanzar = Boton("Lanzar", "<Keyboard>/f");
            Avanzar = Boton("Avanzar", "<Keyboard>/space");
            Avanzar.AddBinding("<Keyboard>/e");
            Pausa = Boton("Pausa", "<Keyboard>/escape");
            Confirmar = Boton("Confirmar", "<Keyboard>/enter");
            Confirmar.AddBinding("<Keyboard>/numpadEnter");
            Reiniciar = Boton("Reiniciar", "<Keyboard>/r");
            Titulo = Boton("Titulo", "<Keyboard>/t");

            foreach (var a in new[] { Mover, Correr, Agacharse, Arrastrarse, Cobertura, Accion, Lanzar, Avanzar, Pausa, Confirmar, Reiniciar, Titulo })
                a.Enable();
        }

        static InputAction Boton(string nombre, string ruta) => new InputAction(nombre, InputActionType.Button, ruta);

        public static bool Presionado(InputAction a) { Asegurar(); return a.WasPressedThisFrame(); }
        public static bool Mantenido(InputAction a) { Asegurar(); return a.IsPressed(); }
        public static Vector2 Direccion() { Asegurar(); return Mover.ReadValue<Vector2>(); }
    }
}
