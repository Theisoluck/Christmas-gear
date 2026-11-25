# Radio con estaciones, retratos animados y Sebastian: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pantalla de radio con retratos pixelados animados de Dorian y Sebastian, frecuencia, estación y dial, sintonización al llamar y una llamada por zona.

**Architecture:** La lógica comprobable va en `Assets/Scripts/Nucleo` (`LlamadaRadio`, `AnimacionRadio`, sonidos en `Sintetizador`). `Retratos` genera las caras por código en `Assets/Scripts/Juego`. `GestorJuego` abre, encola y cierra las llamadas, `Interfaz` las dibuja en IMGUI y `ConstructorNivel` crea las cinco.

**Tech Stack:** Unity 6000.6.0f1, URP 17.6, Input System (teclado), IMGUI, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-11-24-radio-estaciones-retratos-design.md`

## Global Constraints

- Todo el arte y el audio se generan por código. Nada de archivos externos.
- Nada de "Codec", frecuencia 140.85 ni sonidos de MGS.
- Durante la radio `Time.timeScale = 0`: toda animación y temporizador de la radio usa tiempo real (`Time.unscaledDeltaTime` / `Time.unscaledTime`).
- Recarga de dominio desactivada: todo estado estático nuevo se reinicia con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Teclas solo en `Controles.cs`. La radio usa la acción existente `Controles.Avanzar` (Espacio o E).
- Valores fijos: sintonía 0.9 s, 40 letras por segundo, dial de 118.00 a 131.00, boca cada 0.1 s, parpadeo cada 2 a 5 s durante 0.12 s, interferencia cada 3 a 6 s durante 0.1 s, retratos de 32x32.
- No tocar ni incluir en commits los cambios sin commit de Axel (`Assets/Settings/`, `Assets/TutorialInfo/`, `Packages/`, `ProjectSettings/`, `.mcp.json`, `.superpowers/`, `dev/`). Agregar archivos por ruta.
- Pruebas por Unity MCP (`run_tests`) con el editor abierto. Con el editor cerrado: `Unity.exe -batchmode -projectPath <repo> -runTests -testPlatform EditMode|PlayMode`.

## Review Focus

1. Atrapan a Dorian con una llamada pendiente: tras recargar la escena, la llamada se abre al jugar desde el punto de control. Prueba en Task 4.
2. Una llamada pendiente durante la evasión (fase distinta de Normal) sigue esperando. Prueba en Task 4.
3. Espacio durante la sintonía empieza la primera línea sin completarla. Prueba en Task 1.
4. Volver al título olvida llamadas vistas, la pendiente y la frecuencia anterior. Prueba en Task 4.
5. Una línea larga (más de 120 letras) cabe en el cuadro de texto sin salirse: revisión visual en Task 5 con la línea más larga del borrador (zona 1, cuarta línea).

---

### Task 1: Lógica de la llamada y de las animaciones

**Files:**
- Create: `Assets/Scripts/Nucleo/LlamadaRadio.cs`, `Assets/Scripts/Nucleo/AnimacionRadio.cs`
- Test: `Assets/Tests/EditMode/RadioTests.cs`

**Interfaces:**
- Produces:
  - `enum FaseLlamada { Sintonizando, Hablando, Terminada }`
  - `class LlamadaRadio { const float DuracionSintonia = 0.9f, LetrasPorSegundo = 40f, DialMin = 118f, DialMax = 131f; LlamadaRadio(string estacion, float frecuencia, float frecuenciaAnterior, string[] lineas); string Estacion; float Frecuencia; FaseLlamada Fase; int Indice; string Hablante; string Texto; int LetrasVisibles; string TextoVisible; bool LineaCompleta; bool Escribiendo; float ProgresoSintonia; float FrecuenciaDial; void Actualizar(float dt); void Avanzar(); static string Formato(float f); static float PosicionDial(float f); }`. Las líneas son "Hablante|Texto". Sin `|`, el hablante es "".
  - `static class AnimacionRadio { static int Boca(bool escribiendo, float tiempo); }`: sin escribir devuelve 0. Escribiendo recorre 1, 2, 1, 0 cambiando cada 0.1 s.
  - `class Intermitente { Intermitente(int semilla, float intervaloMin, float intervaloMax, float duracion); bool Activo(float tiempo); }`: determinista con `System.Random(semilla)`. El tiempo solo avanza. El parpadeo usa (2, 5, 0.12) y la interferencia (3, 6, 0.1).

- [ ] **Step 1: Pruebas EditMode** en `RadioTests.cs` (`ChristmasGear.Tests`):

```csharp
static readonly string[] Lineas = { "Sebastian|Hola, Dorian.", "Dorian|Te escucho." };

[Test] public void Empieza_SintonizandoDesdeLaFrecuenciaAnterior()
{
    var l = new LlamadaRadio("EST. CABAÑA", 124.85f, 118.2f, Lineas);
    Assert.AreEqual(FaseLlamada.Sintonizando, l.Fase);
    Assert.AreEqual(118.2f, l.FrecuenciaDial, 0.001f);
    l.Actualizar(0.45f);
    Assert.AreEqual((118.2f + 124.85f) / 2f, l.FrecuenciaDial, 0.01f);
}
[Test] public void TrasLaSintonia_HablaSinLetras()
{
    var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
    l.Actualizar(0.95f);
    Assert.AreEqual(FaseLlamada.Hablando, l.Fase);
    Assert.AreEqual(124.85f, l.FrecuenciaDial, 0.001f);
    Assert.AreEqual(0, l.LetrasVisibles);
    Assert.AreEqual("Sebastian", l.Hablante);
    Assert.AreEqual("Hola, Dorian.", l.Texto);
}
[Test] public void AvanzarEnLaSintonia_EmpiezaLaLineaSinCompletarla()
{
    var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
    l.Avanzar();
    Assert.AreEqual(FaseLlamada.Hablando, l.Fase);
    Assert.AreEqual(0, l.LetrasVisibles);
    Assert.IsFalse(l.LineaCompleta);
}
[Test] public void Escribe40LetrasPorSegundo()
{
    var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
    l.Avanzar();
    l.Actualizar(0.25f);
    Assert.AreEqual(10, l.LetrasVisibles);
    Assert.AreEqual("Hola, Dori", l.TextoVisible);
    Assert.IsTrue(l.Escribiendo);
}
[Test] public void PrimerAvanzarCompleta_SegundoPasa_AlFinalTermina()
{
    var l = new LlamadaRadio("E", 124.85f, 118.2f, Lineas);
    l.Avanzar();
    l.Avanzar();
    Assert.IsTrue(l.LineaCompleta);
    Assert.IsFalse(l.Escribiendo);
    Assert.AreEqual(0, l.Indice);
    l.Avanzar();
    Assert.AreEqual(1, l.Indice);
    Assert.AreEqual(0, l.LetrasVisibles);
    Assert.AreEqual("Dorian", l.Hablante);
    l.Avanzar(); l.Avanzar();
    Assert.AreEqual(FaseLlamada.Terminada, l.Fase);
}
[Test] public void LineaSinHablante() => Assert.AreEqual("", new LlamadaRadio("E", 120f, 118f, new[] { "Solo texto" }).Hablante);
[Test] public void FormatoDeFrecuencia()
{
    Assert.AreEqual("124.85", LlamadaRadio.Formato(124.85f));
    Assert.AreEqual("130.05", LlamadaRadio.Formato(130.05f));
    Assert.AreEqual("118.20", LlamadaRadio.Formato(118.2f));
}
[Test] public void PosicionDelDial()
{
    Assert.AreEqual(0f, LlamadaRadio.PosicionDial(118f), 0.001f);
    Assert.AreEqual(1f, LlamadaRadio.PosicionDial(131f), 0.001f);
    Assert.AreEqual(0.5f, LlamadaRadio.PosicionDial(124.5f), 0.001f);
}
[Test] public void Boca_SoloSeMueveAlEscribir()
{
    Assert.AreEqual(0, AnimacionRadio.Boca(false, 0.15f));
    Assert.AreEqual(1, AnimacionRadio.Boca(true, 0.05f));
    Assert.AreEqual(2, AnimacionRadio.Boca(true, 0.15f));
    Assert.AreEqual(1, AnimacionRadio.Boca(true, 0.25f));
    Assert.AreEqual(0, AnimacionRadio.Boca(true, 0.35f));
}
[Test] public void Parpadeo_EntreDosYCincoSegundos()
{
    var p = new Intermitente(1, 2f, 5f, 0.12f);
    int parpadeos = 0; bool antes = false; float ultimo = -10f;
    for (float t = 0f; t < 60f; t += 0.01f)
    {
        bool ahora = p.Activo(t);
        if (ahora && !antes) { Assert.GreaterOrEqual(t - ultimo, 2f - 0.02f); ultimo = t; parpadeos++; }
        antes = ahora;
    }
    Assert.That(parpadeos, Is.InRange(12, 30));
}
```

- [ ] **Step 2: Correr EditMode y ver fallar** (no compilan `LlamadaRadio`, `AnimacionRadio`, `Intermitente`).
- [ ] **Step 3: Implementar.** `Formato` con `CultureInfo.InvariantCulture` y `"0.00"`. `LetrasVisibles = Min(Texto.Length, FloorToInt(tiempoLinea * LetrasPorSegundo + 0.0001f))`. Al pasar de línea, `tiempoLinea = 0`. `Avanzar` en `Terminada` no hace nada.
- [ ] **Step 4: Correr EditMode.** Esperado: todo en verde.
- [ ] **Step 5: Commit** `feat(nucleo): logica de llamada de radio, dial y animaciones`.

### Task 2: Retratos pixelados

**Files:**
- Create: `Assets/Scripts/Juego/Retratos.cs`
- Test: `Assets/Tests/EditMode/RadioTests.cs` (clase nueva `RetratosTests`)

**Interfaces:**
- Produces: `enum PersonajeRadio { Dorian, Sebastian }` y `static class Retratos { const int Tam = 32; static Color32[] Pixeles(PersonajeRadio p, int boca, bool ojosCerrados); static Texture2D Obtener(PersonajeRadio p, int boca, bool ojosCerrados); }`. `boca`: 0 cerrada, 1 entreabierta, 2 abierta. `Obtener` crea la textura con `FilterMode.Point`, `TextureWrapMode.Clamp` y la guarda en un caché (recrear si es null, como `Texturas`). El caché se limpia en `SubsystemRegistration`.

- [ ] **Step 1: Pruebas EditMode**

```csharp
[Test] public void Retrato_32x32_YDeterminista()
{
    var a = Retratos.Pixeles(PersonajeRadio.Sebastian, 1, false);
    Assert.AreEqual(32 * 32, a.Length);
    CollectionAssert.AreEqual(a, Retratos.Pixeles(PersonajeRadio.Sebastian, 1, false));
}
[Test] public void CadaBocaYParpadeoCambiaElRetrato()
{
    foreach (var p in new[] { PersonajeRadio.Dorian, PersonajeRadio.Sebastian })
    {
        CollectionAssert.AreNotEqual(Retratos.Pixeles(p, 0, false), Retratos.Pixeles(p, 1, false));
        CollectionAssert.AreNotEqual(Retratos.Pixeles(p, 1, false), Retratos.Pixeles(p, 2, false));
        CollectionAssert.AreNotEqual(Retratos.Pixeles(p, 0, false), Retratos.Pixeles(p, 0, true));
    }
}
[Test] public void SebastianTieneBarbaBlanca_DorianNo()
{
    Assert.Greater(BlancosAbajo(Retratos.Pixeles(PersonajeRadio.Sebastian, 0, false)), 20);
    Assert.Less(BlancosAbajo(Retratos.Pixeles(PersonajeRadio.Dorian, 0, false)), 5);
}
[Test] public void TexturaSinSuavizado()
{
    var t = Retratos.Obtener(PersonajeRadio.Dorian, 2, false);
    Assert.AreEqual(32, t.width);
    Assert.AreEqual(FilterMode.Point, t.filterMode);
}
// Píxeles casi blancos (r, g, b > 220) en las 12 filas inferiores (y < 12, fila 0 abajo).
static int BlancosAbajo(Color32[] px) { int n = 0; for (int y = 0; y < 12; y++) for (int x = 0; x < 32; x++) { var c = px[y * 32 + x]; if (c.r > 220 && c.g > 220 && c.b > 220) n++; } return n; }
```

- [ ] **Step 2: Correr y ver fallar.**
- [ ] **Step 3: Implementar** según el diseño 5.2. Dorian: gorro verde con punta, orejas puntiagudas, piel clara, sin barba, cejas de preocupación. Sebastian: gorro rojo gastado con parche, barba blanca corta en la parte baja, cejas pobladas y audífonos. Fondo oscuro opaco. Fila 0 abajo (orden de `Texture2D.SetPixels32`). Evitar blancos (más de 220) en las 12 filas inferiores de Dorian.
- [ ] **Step 4: Correr EditMode.** Esperado: verde.
- [ ] **Step 5: Commit** `feat(juego): retratos pixelados de Dorian y Sebastian`.

### Task 3: Sonidos de la radio

**Files:**
- Modify: `Assets/Scripts/Nucleo/Sintetizador.cs`, `Assets/Scripts/Juego/DirectorAudio.cs`
- Test: `Assets/Tests/EditMode/AudioTests.cs`, `Assets/Tests/PlayMode/AudioPlayTests.cs`

**Interfaces:**
- Produces: `Sintetizador.Estatica()` (0.9 s de ruido con crujidos, pico 0.9) y `Sintetizador.Chasquido()` (0.08 s, caída muy rápida). `DirectorAudio.ClipEstatica`, `DirectorAudio.ClipChasquido` (`AudioClip`, solo lectura) y `void DetenerEfectos()` (detiene la fuente 2D de efectos).

- [ ] **Step 1: Pruebas.** En `AudioTests.TodosEnRango_YConSonido`, agregar `Sintetizador.Estatica()` y `Sintetizador.Chasquido()` al arreglo. Nueva:

```csharp
[Test] public void SonidosDeRadio_Duracion()
{
    Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.9f), Sintetizador.Estatica().Length);
    Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.08f), Sintetizador.Chasquido().Length);
}
```

En `AudioPlayTests.ClipsGenerados`: `Assert.IsNotNull(audio.ClipEstatica); Assert.IsNotNull(audio.ClipChasquido);`.
- [ ] **Step 2: Correr y ver fallar.**
- [ ] **Step 3: Implementar** con semillas fijas como el resto del sintetizador. Crear los clips en `DirectorAudio.Awake`.
- [ ] **Step 4: Correr EditMode y PlayMode.** Esperado: verde.
- [ ] **Step 5: Commit** `feat(juego): estatica y chasquido de la radio`.

### Task 4: Llamadas en el juego: estación, una sola vez y espera durante la alerta

**Files:**
- Modify: `Assets/Scripts/Juego/DisparadorRadio.cs`, `Assets/Scripts/Juego/GestorJuego.cs`
- Test: `Assets/Tests/PlayMode/RadioPlayTests.cs` (nuevo)

**Interfaces:**
- Consumes: `LlamadaRadio`, `FaseLlamada` (Task 1). `DirectorAudio.ClipEstatica`, `ClipChasquido`, `DetenerEfectos()` (Task 3).
- Produces:
  - `DisparadorRadio`: `public string Estacion; public float Frecuencia;`, además de `Lineas`.
  - `GestorJuego`: se quitan `LineasRadio` y `LineaActual`. Entran `public LlamadaRadio Llamada { get; private set; }`, `public static string RadioPendiente { get; }`, `public void Jugar()` (lo que hoy hace Confirmar en el título: registrar el punto 0 y abrir `RadioInicial` o pasar a Jugando), `public void AvanzarRadio()` y `public static void ReiniciarPartida()` (limpia el punto actual, las bolas, las llamadas vistas, la pendiente y la frecuencia anterior = `LlamadaRadio.DialMin`). La llama `ReiniciarEstatico` y también `VolverAlTitulo` antes de `Recargar`.

- [ ] **Step 1: Pruebas PlayMode** en `RadioPlayTests.cs`. SetUp: `GestorJuego.ReiniciarPartida()`, crea un `GameObject` con `GestorJuego` y espera un cuadro. TearDown: destruye `GestorJuego`, `DirectorAlerta`, `DirectorAudio`, `DisparadorRadio` y `Jugador`, llama a `ReiniciarPartida()` y pone `Time.timeScale = 1`. Helper `DisparadorRadio Radio(string nombre, float frec)` con `Estacion = "EST. " + nombre` y `Lineas = { "Sebastian|Hola.", "Dorian|Voy." }`.

```csharp
[UnityTest] public IEnumerator Llamada_AbreConSuEstacionYFrecuencia()
{
    gestor.Jugar();
    gestor.MostrarRadio(Radio("A", 121.45f));
    Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
    Assert.AreEqual("EST. A", gestor.Llamada.Estacion);
    Assert.AreEqual(121.45f, gestor.Llamada.Frecuencia, 0.001f);
    Assert.AreEqual(LlamadaRadio.DialMin, gestor.Llamada.FrecuenciaDial, 0.01f);
    yield return null;
}
[UnityTest] public IEnumerator AlTerminar_VuelveAJugar_YNoSeRepite()
{
    gestor.Jugar();
    var r = Radio("B", 124.85f);
    gestor.MostrarRadio(r);
    for (int i = 0; i < 5; i++) gestor.AvanzarRadio();
    yield return null;
    Assert.AreEqual(EstadoJuego.Jugando, gestor.Estado);
    gestor.MostrarRadio(r);
    yield return null;
    Assert.AreEqual(EstadoJuego.Jugando, gestor.Estado);
}
[UnityTest] public IEnumerator LaSiguienteLlamada_SintonizaDesdeLaAnterior()
{
    gestor.Jugar();
    gestor.MostrarRadio(Radio("C", 121.45f));
    for (int i = 0; i < 5; i++) gestor.AvanzarRadio();
    gestor.MostrarRadio(Radio("D", 124.85f));
    Assert.AreEqual(121.45f, gestor.Llamada.FrecuenciaDial, 0.01f);
    yield return null;
}
[UnityTest] public IEnumerator DuranteLaAlerta_EsperaYSeAbreAlTerminar()
{
    gestor.Jugar();
    DirectorAlerta.Instancia.Disparar(Vector3.zero);
    gestor.MostrarRadio(Radio("E", 127.3f));
    yield return null;
    Assert.AreEqual(EstadoJuego.Jugando, gestor.Estado);
    Assert.AreEqual("RadioE", GestorJuego.RadioPendiente);
    Object.Destroy(DirectorAlerta.Instancia.gameObject);
    yield return null; yield return null;
    Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
    Assert.IsNull(GestorJuego.RadioPendiente);
}
[UnityTest] public IEnumerator Pendiente_SobreviveALaReaparicion()
{
    gestor.Jugar();
    DirectorAlerta.Instancia.Disparar(Vector3.zero);
    var r = Radio("F", 130.05f);
    gestor.MostrarRadio(r);
    yield return null;
    Object.Destroy(gestor.gameObject);
    Object.Destroy(DirectorAlerta.Instancia.gameObject);
    yield return null;
    gestor = new GameObject("GestorJuego").AddComponent<GestorJuego>();   // como tras recargar la escena
    yield return null; yield return null;
    Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
    Assert.AreEqual("EST. F", gestor.Llamada.Estacion);
}
[UnityTest] public IEnumerator VolverAlTitulo_OlvidaLasLlamadas()
{
    gestor.Jugar();
    var r = Radio("G", 121.45f);
    gestor.MostrarRadio(r);
    for (int i = 0; i < 5; i++) gestor.AvanzarRadio();
    GestorJuego.ReiniciarPartida();
    Assert.IsNull(GestorJuego.RadioPendiente);
    gestor.MostrarRadio(r);
    Assert.AreEqual(EstadoJuego.Radio, gestor.Estado);
    Assert.AreEqual(LlamadaRadio.DialMin, gestor.Llamada.FrecuenciaDial, 0.01f);
    yield return null;
}
```

El helper nombra el objeto `"Radio" + nombre`. Las aserciones sobre el dial van antes de esperar un cuadro, porque la sintonía avanza en tiempo real. En `Pendiente_SobreviveALaReaparicion`, el `GestorJuego` nuevo arranca en Jugando porque el punto 0 quedó registrado por `Jugar()`.
- [ ] **Step 2: Correr y ver fallar** (no compilan `Jugar`, `Llamada`, `AvanzarRadio`, `ReiniciarPartida`, `RadioPendiente`, `Estacion`).
- [ ] **Step 3: Implementar** en `GestorJuego`:
  - Estáticos nuevos `radioPendiente` (string) y `frecuenciaAnterior` (float), reiniciados por `ReiniciarPartida`.
  - `MostrarRadio(radio)`: sin líneas o ya vista, no hace nada. Si `DirectorAlerta.Existe && Fase != FaseAlerta.Normal`, guarda `radio.name` como pendiente y sale. Si no, abre la llamada: la marca vista, limpia la pendiente si era esa, crea `Llamada` con `frecuenciaAnterior`, actualiza `frecuenciaAnterior`, pasa a `Radio` y reproduce `ClipEstatica`.
  - En `Update`, caso `Radio`: `Llamada.Actualizar(Time.unscaledDeltaTime)` y, con `Controles.Avanzar`, `AvanzarRadio()`. Caso `Jugando`: si hay pendiente y la alerta no está activa, busca el `DisparadorRadio` con ese nombre (`FindObjectsByType`) y llama a `MostrarRadio`. Si no lo encuentra, borra la pendiente.
  - `AvanzarRadio()`: si está sintonizando, `DetenerEfectos()`. Luego `Llamada.Avanzar()`. Si queda `Terminada`, pasa a `Jugando` y reproduce `ClipChasquido`.
  - El caso `Titulo` llama a `Jugar()`.
  - `Interfaz.DibujarRadio` deja de usar `LineasRadio`: por ahora dibuja `Llamada.Hablante` y `Llamada.TextoVisible` en el cuadro actual, para que compile. La pantalla nueva llega en Task 5.
- [ ] **Step 4: Correr EditMode y PlayMode.** Esperado: todo en verde.
- [ ] **Step 5: Commit** `feat(juego): llamadas de radio con estacion, una sola vez y en espera durante la alerta`.

### Task 5: Pantalla de radio

**Files:**
- Modify: `Assets/Scripts/Juego/Interfaz.cs` (`DibujarRadio`, `DibujarRetrato`)

**Interfaces:**
- Consumes: `GestorJuego.Llamada` (Task 4), `LlamadaRadio.Formato`, `PosicionDial`, `AnimacionRadio.Boca`, `Intermitente` (Task 1), `Retratos.Obtener` (Task 2).

- [ ] **Step 1: Reescribir `DibujarRadio`** según el diseño 5.1 y 5.3, con todo en `Time.unscaledTime`:
  - Arriba al centro: "RADIO", `Formato(Llamada.FrecuenciaDial)`, `Llamada.Estacion` y el dial (barra de 118 a 131 con marcas en las cinco frecuencias del nivel y una marca en `PosicionDial(FrecuenciaDial)`).
  - Retratos de 110x130 a izquierda (Dorian) y derecha (Sebastian), con el nombre debajo. Mientras se sintoniza, el recuadro muestra estática: una textura de 32x32 de grises al azar regenerada cada 0.05 s. Después, `Retratos.Obtener(p, boca, parpadeo)` con `boca = AnimacionRadio.Boca(Llamada.Escribiendo && Llamada.Hablante == nombre, tiempo)` y parpadeo de un `Intermitente(semilla, 2, 5, 0.12)` propio de cada personaje (semillas 11 y 23). Quien no habla se tiñe a 0.5. Encima, líneas de barrido (una franja negra de alfa 0.18 cada 4 px virtuales). Con un `Intermitente(37, 3, 6, 0.1)` activo, el retrato se desplaza 3 px a un lado y se aclara.
  - Cuadro de texto: `Llamada.Hablante` en mayúsculas y `Llamada.TextoVisible`. Ayuda "Espacio: continuar".
  - Si `Llamada` es null o está `Terminada`, no dibuja nada.
- [ ] **Step 2: Correr EditMode y PlayMode.** Esperado: verde, sin errores en la consola.
- [ ] **Step 3: Revisión visual.** En Play, con el editor enfocado o en el ejecutable, abrir la llamada de la zona 1: estática y dial al abrir, boca que se mueve al escribir, parpadeos y la cuarta línea completa dentro del cuadro (Review Focus 5). Captura por Unity MCP (`manage_camera` screenshot) si el editor avanza cuadros. Si no, queda para Axel en Task 6.
- [ ] **Step 4: Commit** `feat(juego): pantalla de radio con retratos animados, dial y sintonizacion`.

### Task 6: Las cinco llamadas en el nivel, documentación y compilación

**Files:**
- Modify: `Assets/Scripts/Editor/ConstructorNivel.cs` (método `Logica`), `Assets/Scenes/Bosque.unity` (reconstruida), `docs/superpowers/specs/2026-11-24-nivel-bosque-u3-design.md` (6.7 Radio y 12 Pendiente), `CLAUDE.md` (estructura)

- [ ] **Step 1: Llamadas en `ConstructorNivel`.** Helper `static DisparadorRadio Llamada(DisparadorRadio d, string estacion, float frecuencia, string[] lineas)`. Datos exactos de la tabla del diseño (sección 2) y textos de la sección 5.7, con hablante "Sebastian" o "Dorian":
  - Zona 1: `RadioInicial` (hija de GestorJuego, sin volumen), EST. CLARO NORTE, 118.20.
  - Zona 2: `Volumen("RadioSendero", (0, 1.5, 18), (15, 3, 2))`, EST. PINO VIEJO, 121.45.
  - Zona 3: `Volumen("RadioPuesto", (0, 1.5, 51.5), (15, 3, 2))`, EST. CABAÑA, 124.85.
  - Zona 4: `Volumen("RadioValla", (0, 1.5, 85), (33, 3, 2))`, EST. ALAMBRADA, 127.30.
  - Zona 5: `RadioBase` existente en (0, 1.5, 112), EST. BASE GRIS, 130.05, con sus líneas pasadas a Sebastian.
- [ ] **Step 2: Reconstruir el nivel** (menú Christmas Gear > Construir nivel del bosque) y comprobar con `execute_code` que hay 5 `DisparadorRadio` con estación y frecuencia, que ninguna línea usa "Contacto" y que la consola no tiene errores.
- [ ] **Step 3: Documentos.** Diseño U3 6.7: Sebastian, estaciones por zona, retratos animados, llamada en espera durante la alerta. En 12, quitar "Quién habla por radio" (resuelto: Sebastian) y mantener la aprobación del borrador. `CLAUDE.md`: `LlamadaRadio` y `AnimacionRadio` en Nucleo y `Retratos` en Juego.
- [ ] **Step 4: Correr EditMode y PlayMode completos.** Esperado: verde. Anotar los totales.
- [ ] **Step 5: Compilar** `Build/ChristmasGear.exe` (`manage_build`) y comprobar que la DLL `ChristmasGear.dll` contiene `LlamadaRadio`.
- [ ] **Step 6: Commit y push** `feat(nivel): cinco llamadas de radio con su estacion y documentacion`, a `feat/nivel-bosque` (no despliega).
