# Nivel del bosque: primer jugable. Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Un nivel jugable de principio a fin con figuras simples (etapas 1 y 2 del diseño) y una primera pasada del aspecto PS1.

**Architecture:** La lógica que se puede probar (entrada relativa a la cámara, visión, ruido, sospecha, estados del guardia, alerta global) es C# puro en `Assets/Scripts/Nucleo`. Los MonoBehaviour en `Assets/Scripts/Juego` la conectan con Unity. Un script de editor (`Assets/Scripts/Editor/ConstructorNivel.cs`) arma la escena `Assets/Scenes/Bosque.unity` con primitivas, hornea el NavMesh y configura la compilación, para no depender de Unity MCP. Interfaz con IMGUI, manejada solo con teclado.

**Tech Stack:** Unity 6000.6.0f1, URP 17.6, Input System 1.20 (manejo de entrada: solo Input System), AI Navigation 2.0.14, Test Framework 1.8.

**Spec:** `docs/superpowers/specs/2026-11-24-nivel-bosque-u3-design.md`

## Global Constraints

- Solo teclado: WASD, Shift izquierdo correr, C agacharse, Z arrastrarse, Q cobertura, E acción, F lanzar, Espacio avanzar diálogo, Esc pausa.
- Sin armas de fuego, sin nombres, sonidos ni contenido de MGS.
- Textos de radio marcados como borrador.
- Commits con Conventional Commits, sin atribución. No incluir los cambios previos de Axel en `Packages/` ni en `ProjectSettings/QualitySettings.asset`.

## Review Focus

- Dorian dentro de un escondite mientras el guardia lo persigue: si el guardia lo vio entrar, lo sigue viendo. Si no, deja de verlo.
- Corte de cámara con tecla sostenida: Dorian no cambia de rumbo de golpe.
- Golpe por la espalda a un guardia alertado: no debe funcionar.
- Reinicio tras ser atrapado: guardias y alerta vuelven a normal, Dorian aparece en el último punto de control con las bolas de nieve que tenía en ese punto.
- Ruido de bola de nieve fuera del radio de oído: el guardia no reacciona.

---

### Task 1: Núcleo lógico con pruebas EditMode
**Files:** `Assets/Scripts/Nucleo/*.cs` (asmdef `ChristmasGear`), `Assets/Tests/EditMode/*.cs` (asmdef `ChristmasGear.Tests.EditMode`).
**Produces:** `Postura {DePie, Agachado, Arrastrado}`. `EntradaCamara.AMundo(Vector2, float yawCamara) -> Vector3`. `RetencionDireccion.Actualizar(Vector2 entrada, float yawCamara) -> Vector3`. `Vision.Ve(origen, frente, objetivo, alcance, anguloMedio) -> bool`. `Vision.AlcanceEfectivo(alcance, Postura, escondido) -> float`. `Ruido.Radio(Postura, corriendo, moviendose) -> float`. `MedidorSospecha.Actualizar(dt, viendo, distancia, alcance) -> float`. `CerebroGuardia` (estados del diseño 6.4 más `Inconsciente`). `SistemaAlerta` (fases Normal, Alerta, Evasion).
- [ ] Pruebas que fallan, implementación, pruebas en verde con `Unity.exe -batchmode -runTests -testPlatform EditMode`. Commit.

### Task 2: Jugador, cámara por zonas y entrada
**Files:** `Assets/Scripts/Juego/{Jugador,DirectorCamara,ZonaCamara,Escondite,Cobertura}.cs`, `Assets/Resources/Controles.inputactions`.
- [ ] Posturas, correr, escondite, cobertura y ruido emitido por `BusRuido`. Commit.

### Task 3: Guardias, alerta, derrota y puntos de control
**Files:** `Assets/Scripts/Juego/{Guardia,DirectorAlerta,BusRuido,PuntoControl,GestorJuego}.cs`.
- [ ] Guardia con NavMeshAgent y `CerebroGuardia`, iconos ? y !, captura, reinicio por recarga de escena con estado estático del punto de control. Commit.

### Task 4: Golpe por la espalda, bolas de nieve, HUD, menús y radio
**Files:** `Assets/Scripts/Juego/{BolaNieve,MonticuloNieve,Interfaz,Radio,Meta}.cs`.
- [ ] Commit.

### Task 5: Constructor del nivel, aspecto PS1, capturas y compilación
**Files:** `Assets/Scripts/Editor/{ConstructorNivel,Capturas,Compilacion}.cs`.
- [ ] Escena de 5 zonas, 4 guardias, NavMesh, escala de render baja con filtro de punto y niebla. Capturas de cada cámara a `Tools/Capturas/`. Ejecutable en `Build/`. Verificar capturas y que el ejecutable arranca. Commit.
