# Cuerpo continuo, vida, forcejeo y celda: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Que Dorian y los guardias tengan un cuerpo continuo y que ser descubierto lleve a aturdimiento, agarre, pelea y vida en lugar de una derrota instantánea, con la celda y "Misión fallida" como final.

**Architecture:**
- **Reglas nuevas:** viven en `Nucleo` como clases puras con pruebas EditMode (`Vida`, `Forcejeo`, `CicloPelea`, `MallaCuerpo`).
- **Comportamiento en escena:** se amplían `Jugador`, `Guardia`, `GestorJuego` e `Interfaz`, sin máquinas nuevas fuera de ellas.
- **Cuerpo:** es una malla con piel generada en `Awake` por el componente `CuerpoPiel`. Sus huesos son los pivotes que ya arma `FabricaPersonajes`, así que `AnimadorPiezas` y todas las poses siguen igual.
- **Celda:** es un escenario aparte que arma `ConstructorNivel`.

**Tech Stack:** Unity 6000.6.0f1, URP 17.6, Input System (solo teclado), IMGUI, NUnit (EditMode y PlayMode) por Unity MCP.

**Spec:** `docs/superpowers/specs/2026-11-24-cuerpo-vida-celda-design.md`

## Global Constraints

- Nada descargado: malla, equipo, sonidos y celda se generan por código.
- La escena `Assets/Scenes/Bosque.unity` se arma solo con `ConstructorNivel` (menú Christmas Gear > Construir nivel del bosque). Antes de construir, `manage_scene get_active` debe decir `isDirty:false`.
- Recarga de dominio desactivada: todo estado estático nuevo se reinicia con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Valores iniciales: vida 100, taser quita 10 y aturde 2.5 s, golpe del guardia quita 20, forcejeo de 8 pulsaciones en 3 s, pelea con Cubierto 0.7 s, Preparando 0.4 s y Abierto 0.5 s, alcance 1.2 m a 60 grados, secuencia de celda de 3 s.
- Se conservan los nombres de objeto `Taser`, `TaserMano` y `Chispa`. El taser del guardia sigue en `CodoDer`.
- Textos en español, sin emojis. Tipografías: Barlow Condensed para títulos y Share Tech Mono para HUD (`Interfaz.titulo`, `mono`).
- Commits en Conventional Commits, con la identidad del repo y sin atribución.

## Review Focus

- Pausa o radio durante el aturdimiento, el agarre o el forcejeo: todo se congela y al volver sigue igual. Se prueba en la tarea 4.
- Dorian dentro de la caja de regalo o sujetando a un guardia cuando le dispara el taser: sale de la caja, suelta al guardia y queda aturdido. Se prueba en la tarea 3.
- Dos guardias que llegan a la vez a Dorian aturdido: solo uno lo agarra. Se prueba en la tarea 4.
- Un golpe o un forcejeo fallido mientras ya está en la celda no vuelve a iniciar la secuencia (`Encerrar` es idempotente). Se prueba en la tarea 2.
- Dorian interrogando cuando lo alcanza el taser: la línea se corta y el guardia queda libre. Se prueba en la tarea 3.

---

### Task 1: Reglas puras de vida, forcejeo y pelea

**Files:**
- Modify: `Assets/Scripts/Nucleo/Combate.cs`
- Test: `Assets/Tests/EditMode/CombateTests.cs`

**Interfaces:**
- Produces:
  - `ReglasCombate.DanoTaser = 10`, `DanoGolpeGuardia = 20`, `AturdimientoTaser = 2.5f`.
  - `class Vida { const int Max = 100; int Actual; bool Vacia; bool Danar(int cantidad) /* true si llegó a 0 en esta llamada */ }`.
  - `enum ResultadoForcejeo { EnCurso, Libre, Fallo }`.
  - `class Forcejeo { const int Pulsaciones = 8; const float Limite = 3f; int Cuenta; float Progreso /* Cuenta / Pulsaciones */; void Iniciar(); void Pulsar(); ResultadoForcejeo Actualizar(float dt); }`.
  - `enum FasePelea { Cubierto, Preparando, Abierto }`.
  - `class CicloPelea { const float Cubierto = 0.7f, Preparando = 0.4f, Abierto = 0.5f; FasePelea Fase; bool Bloquea /* Fase != Abierto */; void Reiniciar() /* a Cubierto */; bool Actualizar(float dt) /* true en el cuadro en que termina Preparando (el golpe) */ }`.

- [ ] **Step 1: Write the failing tests** in `CombateTests.cs`:
  - `Vida_EmpiezaEn100_Y_BajaConElDano`: `new Vida()`, `Actual == 100`. Tras `Danar(10)`, `Actual == 90` y `Vacia` es falso.
  - `Vida_NoBajaDeCero_YAvisaUnaVez`: `Danar(90)` es falso. `Danar(20)` es verdadero y deja `Actual == 0`. Un nuevo `Danar(20)` es falso.
  - `Forcejeo_OchoPulsacionesAntesDe3s_Libera`: `Iniciar()`, 7 `Pulsar()` con `Actualizar(0.3f)` entre ellas devuelven `EnCurso`. La 8ª `Pulsar()` seguida de `Actualizar(0f)` devuelve `Libre`.
  - `Forcejeo_A3sSinCompletar_Falla`: `Iniciar()`, 7 pulsaciones, `Actualizar(2.99f)` devuelve `EnCurso` y `Actualizar(0.02f)` devuelve `Fallo`.
  - `CicloPelea_GolpeAlTerminarPreparando`: tras `Reiniciar()`, `Actualizar(0.69f)` es falso y la fase es Cubierto. `Actualizar(0.02f)` deja la fase en Preparando. `Actualizar(0.38f)` es falso. `Actualizar(0.02f)` es verdadero y deja la fase en Abierto.
  - `CicloPelea_SoloElHuecoNoBloquea`: `Bloquea` es verdadero en Cubierto y en Preparando, falso en Abierto. Tras `Actualizar(0.5f)` en Abierto, vuelve a Cubierto.
- [ ] **Step 2: Run EditMode, filtered to the 6 tests.** Expected: compile error, which counts as RED.
- [ ] **Step 3: Implement the interfaces above** in `Combate.cs`, next to `Sujecion`.
- [ ] **Step 4: Run the whole EditMode suite.** Expected: all pass.
- [ ] **Step 5: Commit** `feat(nucleo): vida, forcejeo y ciclo de pelea del guardia`.

### Task 2: Celda y Misión fallida como estados del juego

**Files:**
- Modify: `Assets/Scripts/Juego/GestorJuego.cs`, `Assets/Scripts/Juego/Interfaz.cs`, `Assets/Scripts/Juego/Guardia.cs` (llamadas a `Atrapar`)
- Create: `Assets/Scripts/Juego/Celda.cs` (componente vacío por ahora: lo llena la tarea 8)
- Test: `Assets/Tests/PlayMode/CeldaPlayTests.cs`

**Interfaces:**
- Produces:
  - `EstadoJuego { Titulo, Radio, Jugando, Pausa, Celda, MisionFallida, Fin }`. `Atrapado` desaparece.
  - `GestorJuego.Encerrar()` (static): solo actúa en Jugando. Pone `Celda` y `TiempoCelda = 0`, y llama `Celda.Instancia?.Iniciar(Jugador.Actual)`.
  - `GestorJuego.DuracionCelda = 3f` y `float TiempoCelda`, que avanza con `Time.unscaledDeltaTime` y llama `Celda.Instancia?.Animar(TiempoCelda)`. Al llegar a 3 s pasa a `MisionFallida`.
  - En `MisionFallida`, `Controles.Confirmar` llama `Recargar()` y `Controles.Pausa` (Esc) llama `VolverAlTitulo()`.
  - `Celda`: `MonoBehaviour` con `static Celda Instancia`, `void Iniciar(Jugador j)` y `void Animar(float t)`, ambos vacíos en esta tarea.
  - Las dos llamadas actuales a `GestorJuego.Atrapar()` en `Guardia.cs` pasan a `Encerrar()`. Las tareas 3 y 4 las sustituyen.

- [ ] **Step 1: Write the failing tests.** Cada prueba crea un `GestorJuego` y espera un cuadro antes de `Jugar()`, como `CombatePlayTests.CrearGestor`. El teardown destruye el gestor y llama `ReiniciarPartida()`.
  - `Encerrar_PasaACelda_YA3sAMisionFallida`: tras `Encerrar()`, el estado es `Celda`. Tras `WaitForSecondsRealtime(3.1f)`, es `MisionFallida`.
  - `Encerrar_DosVeces_NoReiniciaLaSecuencia`: `Encerrar()`, espera 1 s, otro `Encerrar()`. A los 2.1 s más, el estado es `MisionFallida`.
  - `Celda_CongelaElJuego`: durante `Celda`, `GestorJuego.PermiteControl` es falso.
- [ ] **Step 2: Run the new tests.** Expected: compile error (`Encerrar`, `Celda`).
- [ ] **Step 3: Implement the interfaces.**
  - En `Interfaz`, `Celda` dibuja el fundido: negro que entra en 0 a 0.3 s, sale en 0.3 a 0.6 s y vuelve en 2.7 a 3 s.
  - `MisionFallida` dibuja un fondo negro al 85 %, "MISIÓN FALLIDA" con `titulo` en rojo apagado y "ENTER: REINTENTAR   ESC: SALIR" con `centro`.
  - Se borra la pantalla "TE ATRAPARON".
- [ ] **Step 4: Run both suites.** Expected: everything passes. Ninguna prueba existente espera `Atrapado`.
- [ ] **Step 5: Commit** `feat(juego): estados de celda y mision fallida con reintentar o salir`.

### Task 3: Taser de un cartucho que aturde y quita vida

**Files:**
- Modify: `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Juego/Guardia.cs`, `Assets/Scripts/Juego/Interfaz.cs`
- Test: `Assets/Tests/PlayMode/SigiloPlayTests.cs`, `Assets/Tests/PlayMode/CombatePlayTests.cs`

**Interfaces:**
- Consumes: `Vida`, `ReglasCombate.DanoTaser`, `AturdimientoTaser` y `GestorJuego.Encerrar()`.
- Produces:
  - `Jugador.Vida` (`Vida`).
  - `bool Jugador.Aturdido`, que sustituye a `Electrocutado`.
  - `void Jugador.Electrocutar()`: suelta al guardia sujeto, corta el interrogatorio, sale de la caja, `Aturdir(2.5f)` y `RecibirDano(10)`.
  - `void Jugador.Aturdir(float s)` y `void Jugador.RecibirDano(int)`. Esta última llama `GestorJuego.Encerrar()` cuando la vida llega a 0.
  - Mientras está `Aturdido`, Dorian no se mueve ni actúa y tiembla como hoy, con `temblando`.
  - `Guardia.TieneTaser` pasa a falso al acertar (cartucho gastado). La malla `Taser` sigue visible.
  - `ActualizarTaser` reinicia la carga y no dispara si `Jugador.Actual.Aturdido` o `Agarrado` (tarea 4: en esta tarea basta con `Aturdido`).
  - El disparo ya no llama `Encerrar`.

- [ ] **Step 1: Update and write the failing tests.**
  - `SigiloPlayTests.GuardiaAlertadoA3m_UsaElTaser`: espera `j.Aturdido`, `j.Vida.Actual == 90` y `g.TieneTaser == false`.
  - Las demás comprobaciones de `Electrocutado` pasan a `Aturdido`.
  - `CombatePlayTests.Taser_AturdeDosSegundosYMedio_YNoTerminaLaPartida`: con gestor en Jugando, tras el disparo el estado sigue en Jugando. A los 2.4 s Dorian sigue `Aturdido`, a los 2.6 s ya no.
  - `Taser_UnSoloCartucho_NoVuelveADisparar`: tras el primer impacto, espera 4 s y la vida sigue en 90.
  - `OtroGuardia_NoDisparaADorianAturdido`: con dos guardias alertados a 3 m, tras el primer impacto la vida es 90 y sigue en 90 durante 2 s.
  - `Taser_ConCaja_SaleDeLaCajaYQuedaAturdido`.
  - `Taser_MientrasInterroga_CortaLaLineaYSueltaAlGuardia`: `j.Interrogatorio` queda en `null` y `j.Sujeto` también.
  - `Vida_EnCero_Encierra`: `j.RecibirDano(100)` deja el estado en `Celda`.
- [ ] **Step 2: Run them.** Expected: compile error (`Aturdido`, `Vida`).
- [ ] **Step 3: Implement.**
  - **Barra de vida:** en `Interfaz.DibujarHud`, encima del recuadro de postura, "VIDA" con `mono` y una barra de 80 x 6 px. Parpadea 0.3 s tras el daño, con un `Jugador.TiempoDano` público.
  - **Sonido del impacto:** `Sintetizador.Golpe()` y `DirectorAudio.ClipGolpe`, para el impacto recibido.
- [ ] **Step 4: Run both suites.** Expected: everything passes.
- [ ] **Step 5: Commit** `feat(combate): taser de un cartucho que aturde y quita vida`.

### Task 4: Agarre y forcejeo

**Files:**
- Modify: `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Juego/Guardia.cs`, `Assets/Scripts/Juego/Interfaz.cs`
- Test: `Assets/Tests/PlayMode/CombatePlayTests.cs`

**Interfaces:**
- Consumes: `Forcejeo`, `ReglasCombate.TambaleoEscape`, `GraciaCaptura` y `GestorJuego.Encerrar()`.
- Produces:
  - `Guardia Jugador.AgarradoPor` (null si está libre) y `bool Jugador.Agarrado`.
  - `Jugador.Forcejeo`.
  - `bool Jugador.SerAgarrado(Guardia g)`: falso si ya está agarrado o no está aturdido. Cancela el aturdimiento.
  - `void Jugador.Forcejear()`: la E, que también se lee del teclado mientras está `Agarrado`.
  - Resultado del forcejeo:
    - `Libre`: el guardia recibe `SoltarAgarre()`, que le da `aturdido = TambaleoEscape` y `graciaCaptura = GraciaCaptura`. Dorian queda libre y sin aturdimiento.
    - `Fallo`: `GestorJuego.Encerrar()`.
  - `Guardia.RevisarCaptura` se sustituye por `RevisarAgarre`. Un guardia alertado, sin gracia, a 0.9 m o menos de Dorian aturdido y no agarrado llama `j.SerAgarrado(this)`.
  - Mientras agarra, el guardia se detiene y reproduce `BibliotecaPoses.SujetarDorian` (el papel del que sujeta). Dorian queda 0.5 m delante con `SujetarGuardia`.
  - Se elimina la captura por contacto.
  - HUD: "E: FORCEJEAR" y una barra con `Forcejeo.Progreso`.

- [ ] **Step 1: Write the failing tests.** Todas usan gestor en Jugando y `j.Aturdir(2.5f)`.
  - `GuardiaAlcanzaADorianAturdido_LoAgarra`: guardia alertado a 0.8 m. En 0.2 s, `j.AgarradoPor == g`.
  - `Forcejear8Veces_Suelta_YNoLoReagarraEnElActo`: tras agarrarlo, 8 `Forcejear()` separados por un cuadro. `j.Agarrado` es falso, `j.Aturdido` es falso, el guardia está aturdido y a los 0.3 s el estado sigue en Jugando.
  - `ForcejeoFallido_VaALaCelda`: tras agarrarlo, sin forcejear, a los 3.1 s el estado es `Celda`.
  - `DosGuardias_SoloUnoAgarra`: dos guardias alertados a 0.8 m. `j.AgarradoPor` es uno de ellos y el otro no está agarrando (`g.Agarrando == false`).
  - `TocarSinAturdir_NoTerminaLaPartida`: guardia alertado con cartucho a 0.5 m de Dorian no aturdido. Antes de que cargue, a los 0.5 s el estado sigue en Jugando.
  - `PausaDuranteElForcejeo_LoCongela`: tras agarrarlo, `Time.timeScale = 0` durante 4 s reales. Sigue agarrado y el estado sigue en Jugando.
- [ ] **Step 2: Run them.** Expected: compile error (`SerAgarrado`, `Agarrado`).
- [ ] **Step 3: Implement.** `Guardia.Agarrando` es público para la prueba.
- [ ] **Step 4: Run both suites.** Expected: everything passes.
- [ ] **Step 5: Commit** `feat(combate): agarre del guardia y forcejeo para soltarse`.

### Task 5: Pelea con el guardia sin cartucho

**Files:**
- Modify: `Assets/Scripts/Juego/Guardia.cs`, `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Nucleo/Poses.cs`
- Test: `Assets/Tests/PlayMode/CombatePlayTests.cs`

**Interfaces:**
- Consumes: `CicloPelea`, `ReglasCombate.DanoGolpeGuardia`, `AlcanceGolpe`, `AnguloGolpe` y `Retroceso`.
- Produces:
  - `Guardia.Pelea` (`CicloPelea`).
  - En `Update`, un guardia alertado, sin `TieneTaser`, no aturdido y sin agarrar, con Dorian no aturdido a 1.2 m o menos, se detiene, gira hacia Dorian y avanza el ciclo.
  - En el golpe, si Dorian sigue a 1.2 m y dentro de 60 grados, llama `j.RecibirGolpe(transform.position)`: quita 20, aplica `sinControl = Retroceso` y empuja hacia atrás.
  - Fuera de alcance, el ciclo se reinicia.
  - `RecibirGolpe` del guardia solo bloquea si `ReglasCombate.Bloquea(...) && (TieneTaser || Pelea.Bloquea)`.
  - Al quedar aturdido, `Pelea.Reiniciar()`.
  - Poses nuevas en `BibliotecaPoses`: `PrepararGolpe` (brazo derecho atrás, 0.4 s) y `GolpeGuardia` (directo de 0.2 s). Se reproducen con `Animador.Reproducir`.

- [ ] **Step 1: Write the failing tests.** Guardia alertado sin cartucho (`TieneTaser = false`) frente a Dorian a 1 m.
  - `GuardiaSinCartucho_GolpeaYQuita20`: tras 1.2 s, `j.Vida.Actual == 80`.
  - `GolpeEnElHueco_Entra`: espera hasta `g.Pelea.Fase == FasePelea.Abierto` y entonces `j.Golpear()` devuelve `Aturdio`.
  - `GolpeFueraDelHueco_Rebota`: en `Cubierto`, `j.Golpear()` devuelve `Bloqueado`.
  - `GuardiaArmadoCerca_NoUsaLaPelea`: con `TieneTaser = true` a 1 m, durante 0.7 s la vida sigue en 100.
  - `CincoGolpes_Encierran`: con gestor en Jugando, tras recibir 5 golpes el estado es `Celda`.
- [ ] **Step 2: Run them.** Expected: compile error (`Pelea`, `FasePelea`).
- [ ] **Step 3: Implement the interfaces.**
- [ ] **Step 4: Run both suites.** Expected: everything passes.
- [ ] **Step 5: Commit** `feat(combate): pelea con el guardia sin cartucho y su hueco tras golpear`.

### Task 6: Malla del cuerpo continuo (núcleo)

**Files:**
- Create: `Assets/Scripts/Nucleo/MallaCuerpo.cs`
- Test: `Assets/Tests/EditMode/MallaCuerpoTests.cs`

**Interfaces:**
- Produces:
  - `struct SegmentoCuerpo { int Hueso; int Padre; Vector3 Inicio; Vector3 Fin; Vector2 RadioInicio; Vector2 RadioFin; float Mezcla; }`.
    - `Inicio` y `Fin` van en el espacio del modelo en la pose de reposo.
    - Los radios son elípticos: x de ancho, y de fondo.
    - `Mezcla` es la fracción del segmento, desde el inicio, que reparte peso con `Padre`. Se usa -1 si no tiene padre.
  - `class DatosMalla { Vector3[] Vertices; Vector3[] Normales; Vector2[] Uv; int[] Triangulos; BoneWeight[] Pesos; }`.
  - `static DatosMalla MallaCuerpo.Construir(SegmentoCuerpo[] segmentos, int lados, int anillos)`.
    - Cada segmento es un tubo de `anillos` anillos de `lados` vértices, con tapas redondeadas en los dos extremos.
    - El radio interpola de `RadioInicio` a `RadioFin` con suavizado.
    - El peso de un vértice a distancia relativa `t` del inicio es: si `t < Mezcla`, padre `0.5 * (1 - t/Mezcla)` y hueso el resto. Si no, 1 al hueso.

- [ ] **Step 1: Write the failing tests.**
  - `Pesos_SumanUno`.
  - `CentroDelSegmento_PesoTotalASuHueso`.
  - `InicioDelSegmento_RepartePesoConElPadre`: el peso del padre está entre 0.45 y 0.5.
  - `Triangulos_IndicesValidos_YMultiploDe3`.
  - `CantidadDeVertices`: `segmentos * (anillos * lados + 2 tapas)`. La fórmula exacta queda en la implementación y la prueba usa la misma.
  - `RadioSigueElPerfil`: la distancia al eje en el primer anillo es aproximadamente `RadioInicio.x`.
- [ ] **Step 2: Run the new tests.** Expected: compile error.
- [ ] **Step 3: Implement the interfaces.**
- [ ] **Step 4: Run EditMode.** Expected: everything passes.
- [ ] **Step 5: Commit** `feat(nucleo): malla de cuerpo continuo con pesos de piel por segmento`.

### Task 7: Cuerpo continuo de Dorian y de los guardias

**Files:**
- Create: `Assets/Scripts/Juego/CuerpoPiel.cs`
- Modify: `Assets/Scripts/Juego/FabricaPersonajes.cs`, `Assets/Scripts/Juego/Jugador.cs` (`Oscurecer`, que recorre todos los materiales del renderer)
- Test: `Assets/Tests/PlayMode/PresentacionPlayTests.cs`

**Interfaces:**
- Consumes: `MallaCuerpo.Construir`, `SegmentoCuerpo` y los pivotes de `AnimadorPiezas` (`Hueso(Articulacion)`).
- Produces:
  - `CuerpoPiel : MonoBehaviour` con:
    - `SegmentoCuerpo[] Segmentos`.
    - `Transform[] Huesos`, en el orden del enum `Articulacion`.
    - `Material Material`.
    - `void Construir()`, que se llama en `Awake` y no corre dos veces. Crea un hijo "Piel" con `SkinnedMeshRenderer`, cuyos `bones` son `Huesos`, con `bindposes = hueso.worldToLocalMatrix * raiz.localToWorldMatrix`, `rootBone = Huesos[Raiz]` y `updateWhenOffscreen = true`.
  - La malla se genera en ejecución y no se guarda como asset.
  - En `FabricaPersonajes.ArmarDorian` y `ArmarGuardia`, los cubos de piernas, brazos y torso se sustituyen por segmentos de `CuerpoPiel`:
    - **Proporciones:** las que hoy dan los pivotes. Dorian: muslo de 0.16, pierna de 0.13, brazo de 0.13 y antebrazo de 0.12. Guardia: muslo de 0.42, pierna de 0.4, brazo de 0.3 y antebrazo de 0.28.
    - **Perfiles:** el muslo es más ancho arriba y la cintura más estrecha que el pecho.
  - Cabeza, manos y pies pasan a esferas y cápsulas escaladas.
  - El equipo de la sección 5.3 del diseño queda en piezas rígidas redondeadas.
  - Dorian lleva orejas puntiagudas de cápsula fina inclinada y nariz.
  - `FabricaPersonajes.CrearPreso(Vector3 pos, float yaw, Color traje)` devuelve un duende sin equipo táctico con la pose nueva `BibliotecaPoses.Abatido` (cabeza baja, hombros adelante), que se mantiene con `Mantener`.

- [ ] **Step 1: Write the failing tests** in `PresentacionPlayTests`:
  - `Dorian_TieneCuerpoContinuo`: un solo `SkinnedMeshRenderer` en `Visual`, con `bones.Length == Articulacion` y `sharedMesh.vertexCount > 0`.
  - `Guardia_TieneCuerpoContinuo`: lo mismo para el guardia. Además existen `Taser` y `Chispa` bajo `CodoDer`.
  - `Dorian_ConservaTaserMano`.
  - `CuerpoSeDoblaConLaRodilla`: rotar `RodillaIzq` 60 grados en X, esperar un cuadro y comprobar que el `bounds` del renderer cambia respecto al de reposo.
  - `Preso_TieneCuerpoContinuo_YPoseAbatido`.
  - Se ajustan las pruebas existentes de `PresentacionPlayTests` que cuentan cubos o piezas concretas.
- [ ] **Step 2: Run the new tests.** Expected: compile error (`CuerpoPiel`, `CrearPreso`).
- [ ] **Step 3: Implement the interfaces.**
- [ ] **Step 4: Run both suites.** Expected: everything passes, también todas las pruebas de combate y poses.
- [ ] **Step 5: Visual check.** En Play, por MCP, toma capturas de Dorian y de un guardia: de pie, caminando y en las poses Sujetar, Estrangular y Caer. Corrige el perfil si se ven huecos en codos o rodillas.
- [ ] **Step 6: Commit** `feat(personajes): cuerpo continuo con piel para Dorian, guardias y presos`.

### Task 8: Escenario de la celda con presos, reja y sonido

**Files:**
- Modify: `Assets/Scripts/Juego/Celda.cs`, `Assets/Scripts/Editor/ConstructorNivel.cs`, `Assets/Scripts/Nucleo/Sintetizador.cs`, `Assets/Scripts/Juego/DirectorAudio.cs`
- Rebuild: `Assets/Scenes/Bosque.unity`
- Test: `Assets/Tests/PlayMode/CeldaPlayTests.cs`

**Interfaces:**
- Consumes: `FabricaPersonajes.CrearPreso` y `GestorJuego.TiempoCelda`.
- Produces:
  - `Celda` con:
    - `Transform Interior`, `Camera Camara` (desactivada y con `depth` mayor que la principal), `Transform Reja` y `Transform[] CabezasPresos`.
    - `Iniciar(j)`: coloca a Dorian en `Interior`, cancela su aturdimiento y agarre y activa la cámara.
    - `Animar(t)`: la reja baja entre 1.2 y 1.6 s. A 1.6 s suena una vez `DirectorAudio.ClipReja`. Desde 1.8 s las cabezas giran hacia Dorian.
  - `Sintetizador.Reja()`: golpe metálico de 0.25 s más un cerrojo a 0.35 s.
  - `ConstructorNivel` arma la celda fuera de la vista del nivel: cuarto de piedra, banco, luz puntual cálida tenue, reja de barras y tres presos.

- [ ] **Step 1: Write the failing tests.**
  - `Celda_Encerrar_ColocaADorianDentro_YActivaSuCamara`.
  - `Celda_RejaBaja_ALos1_6s`: la Y de la reja es menor que al inicio.
  - `Celda_SuenaLaRejaUnaVez`: un contador de prueba en `Celda.SonidosReja` vale 1.
  - Las pruebas crean una `Celda` mínima con objetos vacíos.
- [ ] **Step 2: Run the new tests.** Expected: they fail. `Iniciar` y `Animar` están vacíos.
- [ ] **Step 3: Implement.** Luego reconstruye la escena con el menú y verifica con `manage_scene` que contiene "Celda" y tres presos.
- [ ] **Step 4: Run both suites.** Expected: everything passes.
- [ ] **Step 5: Commit** `feat(nivel): celda con presos, reja y sonido al encerrar a Dorian`.

### Task 9: Verificación en el editor y documentación

**Files:**
- Modify: `CLAUDE.md` y el diálogo de radio de `ConstructorNivel` (una línea: "Si un guardia te agarra, pulsa E muchas veces para soltarte.")

- [ ] **Step 1: Recorrido en Play por MCP, con capturas.**
  - Disparo del taser y aturdimiento.
  - Barra de vida.
  - Agarre con la barra de forcejeo.
  - Pelea con su hueco.
  - Celda y "Misión fallida".
  - Reintentar con la vida en 100.
- [ ] **Step 2: Update `CLAUDE.md`.**
  - Agregar el diseño y el plan nuevos a la lista de documentos.
  - Agregar `MallaCuerpo.cs`, `CuerpoPiel.cs` y `Celda.cs` a la estructura.
  - Agregar la regla de derrota: vida, forcejeo y celda.
- [ ] **Step 3: Rebuild the scene and run both suites.** Expected: everything passes.
- [ ] **Step 4: Commit and push.** Commit `docs: cuerpo continuo, vida, forcejeo y celda en la guia del proyecto` y luego `git push`.
