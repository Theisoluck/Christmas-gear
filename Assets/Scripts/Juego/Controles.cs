using System.Collections.Generic;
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
        /// Mantener Tab abre la ruleta del arsenal en el HUD; no cambia qué tecla usa cada objeto.
        public static InputAction Ruleta { get; private set; }
        public static InputAction Accion { get; private set; }
        public static InputAction Lanzar { get; private set; }
        public static InputAction Caja { get; private set; }
        public static InputAction Avanzar { get; private set; }
        public static InputAction Pausa { get; private set; }
        public static InputAction Confirmar { get; private set; }
        public static InputAction Reiniciar { get; private set; }
        public static InputAction Titulo { get; private set; }
        /// Combate: golpe (combo de tres), disparo del taser recogido e interrogar al guardia sujetado.
        /// Con un guardia sujetado, Q lo suelta (Cobertura) y E estrangula (Accion).
        public static InputAction Golpe { get; private set; }
        public static InputAction Disparar { get; private set; }
        public static InputAction Interrogar { get; private set; }
        /// Arsenal no letal de la fábrica: 1 a 5 seleccionan el arma recogida; V la dispara.
        public static InputAction[] Armas { get; private set; }

        static bool creados;

        static InputAction[] Todas
        {
            get
            {
                var todas = new List<InputAction> { Mover, Correr, Agacharse, Arrastrarse, Cobertura, Ruleta, Accion, Lanzar, Caja, Avanzar, Pausa, Confirmar, Reiniciar, Titulo, Golpe, Disparar, Interrogar };
                if (Armas != null) todas.AddRange(Armas);
                return todas.ToArray();
            }
        }

        /// Sin recarga de dominio, las acciones sobreviven entre sesiones de Play aunque el Input System las desactive al salir.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReiniciarEstatico() => Desechar();

        static void Desechar()
        {
            if (!creados) return;
            foreach (var a in Todas) a?.Dispose();
            creados = false;
        }

        static bool TodasActivas()
        {
            foreach (var a in Todas) if (a == null || !a.enabled) return false;
            return true;
        }

        public static void Asegurar()
        {
            if (creados && TodasActivas()) return;
            Desechar();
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
            Ruleta = Boton("Ruleta", "<Keyboard>/tab");
            Accion = Boton("Accion", "<Keyboard>/e");
            Lanzar = Boton("Lanzar", "<Keyboard>/f");
            Caja = Boton("Caja", "<Keyboard>/g");
            Avanzar = Boton("Avanzar", "<Keyboard>/space");
            Avanzar.AddBinding("<Keyboard>/e");
            Pausa = Boton("Pausa", "<Keyboard>/escape");
            Confirmar = Boton("Confirmar", "<Keyboard>/enter");
            Confirmar.AddBinding("<Keyboard>/numpadEnter");
            Reiniciar = Boton("Reiniciar", "<Keyboard>/r");
            Titulo = Boton("Titulo", "<Keyboard>/t");
            Golpe = Boton("Golpe", "<Keyboard>/x");
            Disparar = Boton("Disparar", "<Keyboard>/v");
            Interrogar = Boton("Interrogar", "<Keyboard>/h");
            Armas = new InputAction[5];
            for (int i = 0; i < Armas.Length; i++)
                Armas[i] = Boton("Arma" + (i + 1), "<Keyboard>/" + (i + 1));

            foreach (var a in Todas) a.Enable();
        }

        static InputAction Boton(string nombre, string ruta) => new InputAction(nombre, InputActionType.Button, ruta);

        public static bool Presionado(InputAction a) { Asegurar(); return a.WasPressedThisFrame(); }
        public static bool Mantenido(InputAction a) { Asegurar(); return a.IsPressed(); }
        public static Vector2 Direccion() { Asegurar(); return Mover.ReadValue<Vector2>(); }
    }
}
