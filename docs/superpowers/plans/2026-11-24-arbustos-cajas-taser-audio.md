# Arbustos automáticos, radar sin ruta, caja de regalo, taser y audio: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Esconderse en arbustos sin tecla, quitar la ruta del radar, sumar la caja de regalo, el taser de los guardias y el audio sintetizado (pasos y música de suspenso).

**Architecture:** La lógica nueva y comprobable va en `Assets/Scripts/Nucleo` (camuflaje, carga del taser, pasos, sintetizador). Los componentes de escena en `Assets/Scripts/Juego` la conectan. El nivel se regenera con `ConstructorNivel.cs`.

**Tech Stack:** Unity 6000.6.0f1, URP 17.6, Input System (teclado), AI Navigation, Unity Test Framework.

**Spec:** `docs/superpowers/specs/2026-11-24-arbustos-cajas-taser-audio-design.md`

## Global Constraints

- No hay tecla para entrar ni salir de un arbusto.
- Recarga de dominio desactivada: todo estado estático nuevo se reinicia con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Teclas solo en `Controles.cs`. Caja: G. Tomar caja: E contextual.
- Audio 100 % sintetizado por código. Nada de archivos externos ni sonidos de MGS.
- No tocar ni incluir en commits los cambios sin commit de Axel (`Assets/Settings/`, `Assets/TutorialInfo/`, `Packages/`, `ProjectSettings/`, `.mcp.json`, `.superpowers/`, `dev/`). Agregar archivos por ruta.
- Commits en Conventional Commits, sin atribución a Claude.
- Pruebas: EditMode `ChristmasGear.Tests.EditMode`, PlayMode `ChristmasGear.Tests.PlayMode`. Con Unity abierto, por Unity MCP (`run_tests`). Con Unity cerrado: `Unity.exe -batchmode -projectPath <repo> -runTests -testPlatform EditMode|PlayMode -testResults <archivo>`.

## Review Focus

1. Dorian dentro de un arbusto cuando lo atrapan o recarga el punto de control: al reaparecer fuera, no debe quedar marcado como Escondido. Prueba en Task 1.
2. Ponerse la caja estando arrastrado: debe pasar a agachado y caber. Prueba en Task 3.
3. Taser contra Dorian escondido de forma efectiva dentro de un arbusto: no debe cargar. Prueba en Task 5.
4. Pausa o radio durante la alerta: la música baja aunque `Time.timeScale` sea 0 (usar `Time.unscaledDeltaTime`). Prueba en Task 7.
5. Guardia noqueado a mitad de la carga: la carga se cancela y no atrapa. Prueba en Task 5.

---

### Task 1: Arbustos automáticos

**Files:**
- Modify: `Assets/Scripts/Juego/Jugador.cs`
- Test: `Assets/Tests/PlayMode/SigiloPlayTests.cs`

**Interfaces:**
- Produces: `Jugador.Escondido`, `Jugador.EscondidoEfectivo` (sin cambio de firma). Se elimina `public bool Esconderse(Escondite)` y `public void SalirDelEscondite()`.

- [ ] **Step 1: Reescribir las pruebas de escondite** en `SigiloPlayTests.cs`. Sustituir los usos de `j.Esconderse(e)` por colocar a Dorian dentro del arbusto (`j.Colocar(pos, 0)`) y esperar un cuadro. Agregar:

```csharp
[UnityTest]
public IEnumerator EntrarAlArbusto_SeEscondeSinTecla_YSalirLoDescubre()
{
    FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.3f, 2));
    var j = CrearJugador(Vector3.zero);
    yield return null;
    Assert.IsFalse(j.Escondido);
    j.Colocar(new Vector3(0, 0, 3f), 0);
    yield return null;
    Assert.IsTrue(j.Escondido);
    j.Colocar(new Vector3(0, 0, 6f), 0);
    yield return null;
    Assert.IsFalse(j.Escondido);
}

[UnityTest]
public IEnumerator DentroDelArbusto_PuedeMoverse()
{
    FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.3f, 2));
    var j = CrearJugador(new Vector3(0, 0, 2.5f));
    yield return null;
    Vector3 antes = j.transform.position;
    for (int i = 0; i < 5; i++) { j.Mover(new Vector2(0, 1), false, 0.05f); yield return null; }
    Assert.IsTrue(j.Escondido);
    Assert.Greater(j.transform.position.z, antes.z + 0.1f);
}
```

`EsconderseFrenteAUnGuardiaAlertado_NoSirve`: tras la alerta, `j.Colocar(new Vector3(0,0,3f),0)` (arbusto ya en (0,0,3)), `yield return null`, `Assert.IsTrue(j.Escondido)` y `Assert.IsFalse(j.EscondidoEfectivo)`. En `JugadorEscondidoSinSerVisto_ElGuardiaNoLoVe` y `VistazoBreveAlEsconderse_NoAnulaElEscondite` el jugador ya nace dentro del arbusto: crear el arbusto antes que al jugador y quitar la llamada.

- [ ] **Step 2: Correr PlayMode y ver fallar** `EntrarAlArbusto_SeEscondeSinTecla_YSalirLoDescubre` (Escondido sigue en false) y las de compilación por `Esconderse`.

- [ ] **Step 3: Implementar en `Jugador.cs`**
  - `void ActualizarEscondite()` llamado en `Update` justo después de `BuscarCercanos()` y antes del `if (!LeerTeclado) return;`. Dentro = `Escondite.Contiene(transform.position + Vector3.up * 0.1f)`. Al entrar: `vistoAlEsconderse = Guardia.AlgunoVeAlJugador()`, `Escondido = true`, `EnCobertura = false`, oscurecer. Al salir: `Escondido = false`, `vistoAlEsconderse = false`, quitar oscurecido.
  - `Colocar` también llama a `ActualizarEscondite()` después de `SyncTransforms` (Review Focus 1).
  - Oscurecido: `MaterialPropertyBlock` en cada `Renderer` de `Visual` con `_BaseColor` = color de su `sharedMaterial` × 0.55 (alfa intacta). Quitarlo con `SetPropertyBlock(null)`. El modelo ya no se desactiva.
  - Quitar el bloque `if (Escondido) { ... return; }` de `Update`, `esconditeCerca`, los avisos "E: Esconderse" y "E: Salir del escondite", y la rama de escondite en `Accion()`.

- [ ] **Step 4: Correr PlayMode** completo. Esperado: todo en verde.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Juego/Jugador.cs Assets/Tests/PlayMode/SigiloPlayTests.cs
git commit -m "feat(juego): esconderse en los arbustos al entrar, sin tecla"
```

### Task 2: Radar sin ruta

**Files:**
- Modify: `Assets/Scripts/Juego/Radar.cs`, `Assets/Scripts/Editor/ConstructorNivel.cs` (comentario de la ruta)
- Delete: `Assets/Scripts/Nucleo/GuiaRuta.cs`, `Assets/Tests/EditMode/GuiaRutaTests.cs` (y sus `.meta`): solo servían a la línea
- Test: `Assets/Tests/PlayMode/RadarPlayTests.cs`

**Interfaces:**
- Produces: `Radar.ColorMeta` se mantiene. Se eliminan `Radar.ColorRuta` y `Radar.ColorRutaHecha`.

- [ ] **Step 1: Reemplazar `MarcaLaRutaPendienteYLaRecorrida`** por:

```csharp
[UnityTest]
public IEnumerator NoPintaLaRuta_SoloLaMeta()
{
    Assert.AreEqual(Radar.ColorFondo, radar.PixelEn(new Vector3(-3f, 0f, 6f)), "Sin línea de ruta");
    Assert.AreEqual(Radar.ColorFondo, radar.PixelEn(new Vector3(-3f, 0f, -3f)), "Sin tramo recorrido");
    Assert.AreEqual(Radar.ColorMeta, radar.PixelEn(new Vector3(-3f, 0f, 12f)), "La meta sigue");
    yield return null;
}
```

- [ ] **Step 2: Correr y ver fallar** (el pixel en (-3,0,6) es `ColorRuta`).
- [ ] **Step 3: Implementar.** `DibujarRuta` pasa a `DibujarMeta()`: solo `Marca(ruta[^1], 2, ColorMeta)` si hay puntos. Borrar las constantes de ruta, `GuiaRuta` y su prueba. Comentario de `ConstructorNivel` (línea ~538): la `RutaGuia` solo ubica la meta del radar.
- [ ] **Step 4: Correr EditMode y PlayMode.** Esperado: verde.
- [ ] **Step 5: Commit** `feat(juego): quitar la ruta sugerida del radar y dejar solo la meta` (agregar también los borrados con `git add -A <rutas>` de esos archivos concretos).

### Task 3: Caja de regalo (lógica, jugador, controles y HUD)

**Files:**
- Create: `Assets/Scripts/Nucleo/Camuflaje.cs`, `Assets/Scripts/Juego/MontonRegalos.cs`
- Modify: `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Juego/Guardia.cs` (`Percibir`), `Assets/Scripts/Juego/Controles.cs`, `Assets/Scripts/Juego/Interfaz.cs`, `Assets/Scripts/Juego/FabricaPersonajes.cs`
- Test: `Assets/Tests/EditMode/NucleoTests.cs`, `Assets/Tests/PlayMode/SigiloPlayTests.cs`

**Interfaces:**
- Produces:
  - `static class Camuflaje { const float FactorSospechaCaja = 0.5f; static float Alcance(float alcance, Postura postura, bool escondido, bool cajaEfectiva, bool moviendose); static float FactorSospecha(bool cajaEfectiva); }`. Con caja efectiva: quieto → 0, moviéndose → `alcance * Vision.FactorAgachado`. Sin caja: `Vision.AlcanceEfectivo(alcance, postura, escondido)`.
  - `Jugador`: `bool TieneCaja`, `bool ConCaja`, `bool CajaEfectiva` (= `ConCaja && !vistoConCaja && !(DirectorAlerta.Existe && DirectorAlerta.Instancia.Fase == FaseAlerta.Alerta)`), `bool TomarCaja()`, `bool PonerseCaja()`, `void QuitarseCaja()`, `Transform CajaVisual`.
  - `Controles.Caja` (`<Keyboard>/g`, incluida en `Todas`).
  - `FabricaPersonajes.CrearMontonRegalos(Vector3 pos) -> MontonRegalos`.

- [ ] **Step 1: Pruebas EditMode** en `NucleoTests.cs`:

```csharp
[Test] public void CajaQuieta_NoSeVe() => Assert.AreEqual(0f, Camuflaje.Alcance(10f, Postura.Agachado, false, true, false));
[Test] public void CajaEnMovimiento_AlcanceDeAgachado() => Assert.AreEqual(10f * Vision.FactorAgachado, Camuflaje.Alcance(10f, Postura.Agachado, false, true, true), 0.001f);
[Test] public void SinCaja_UsaLaPostura() => Assert.AreEqual(10f, Camuflaje.Alcance(10f, Postura.DePie, false, false, true));
[Test] public void Escondido_NoSeVeAunqueSeMueva() => Assert.AreEqual(0f, Camuflaje.Alcance(10f, Postura.DePie, true, false, true));
[Test] public void ConCaja_LaSospechaSubeALaMitad() { Assert.AreEqual(0.5f, Camuflaje.FactorSospecha(true)); Assert.AreEqual(1f, Camuflaje.FactorSospecha(false)); }
```

- [ ] **Step 2: Pruebas PlayMode** en `SigiloPlayTests.cs` (agregar `MontonRegalos` a la limpieza):

```csharp
[UnityTest]
public IEnumerator JuntoAUnMonton_TomaUnaCaja()
{
    FabricaPersonajes.CrearMontonRegalos(new Vector3(0, 0, 0.5f));
    var j = CrearJugador(Vector3.zero);
    yield return null;
    Assert.IsTrue(j.TomarCaja());
    Assert.IsTrue(j.TieneCaja);
    Assert.IsFalse(j.TomarCaja(), "Solo lleva una");
}

[UnityTest]
public IEnumerator CajaQuietaFrenteAlGuardia_NoLoDescubre()
{
    var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
    var j = CrearJugador(new Vector3(0, 0, 4f));
    j.TieneCaja = true;
    Assert.IsTrue(j.PonerseCaja());
    yield return new WaitForSeconds(1.5f);
    Assert.IsFalse(g.ViendoJugador);
    Assert.AreEqual(EstadoGuardia.Patrullando, g.Estado);
}

[UnityTest]
public IEnumerator PonerseLaCajaArrastrado_PasaAAgachado()
{
    var j = CrearJugador(Vector3.zero);
    j.ForzarPostura(Postura.Arrastrado);
    j.TieneCaja = true;
    yield return null;
    Assert.IsTrue(j.PonerseCaja());
    Assert.AreEqual(Postura.Agachado, j.Postura);
}
```

- [ ] **Step 3: Correr y ver fallar** (no compilan `Camuflaje`, `TomarCaja`, etc.).
- [ ] **Step 4: Implementar**
  - `Camuflaje.cs` en `ChristmasGear.Nucleo` con la firma de arriba.
  - `MontonRegalos.cs`: componente vacío como `MonticuloNieve`. `CrearMontonRegalos`: GameObject "MontonRegalos" con `BoxCollider` trigger 1.4×1×1.4 (centro y 0.5) y 3 cubos de regalo (rojo, verde, dorado con cinta blanca) sin colisionador.
  - `CrearJugador`: hijo "CajaRegalo" del objeto raíz (no de `Visual`), inactivo: cubo rojo 0.75×0.95×0.75 con dos cintas blancas cruzadas y un moño de dos esferas. Asignar `j.CajaVisual`.
  - `Jugador`: `BuscarCercanos` detecta `MontonRegalos` y muestra "E: Tomar caja de regalo" si `!TieneCaja`. Prioridad de `Accion()`: golpe, nieve, caja. `PonerseCaja()`: falla sin `TieneCaja` o si ya `ConCaja`. Pone `vistoConCaja = Guardia.AlgunoVeAlJugador()`, `EnCobertura = false`, `ForzarPostura(Postura.Agachado)`, oculta `Visual`, muestra `CajaVisual`. `QuitarseCaja()` lo revierte. G alterna. Con `ConCaja`: ignora C, Z, Q, F y el golpe, no corre. `OlvidarVisto()` también limpia `vistoConCaja`.
  - `Guardia.Percibir`: `alcance = Camuflaje.Alcance(Alcance, j.Postura, j.EscondidoEfectivo, j.CajaEfectiva, j.Moviendose)` y `medidor.Actualizar(dt * (ve ? Camuflaje.FactorSospecha(j.CajaEfectiva) : 1f), ...)`.
  - `Interfaz`: postura "Con caja" cuando `ConCaja`. Debajo de la nieve: "Caja: G" si `TieneCaja && !ConCaja`.
- [ ] **Step 5: Correr EditMode y PlayMode.** Esperado: verde, incluida `ControlesTests`.
- [ ] **Step 6: Commit** `feat(juego): caja de regalo para pasar desapercibido`.

### Task 4: Montones de regalos en el nivel

**Files:**
- Modify: `Assets/Scripts/Editor/ConstructorNivel.cs`

- [ ] **Step 1: Agregar** `static void Regalos(float x, float z)` que use `FabricaPersonajes.CrearMontonRegalos` y lo cuelgue de `nivel`. Tres llamadas: sendero cerca de (-3, 26), puesto de vigilancia cerca de (-12, 60) y valla cerca de (-8, 108). Ajustar si chocan con otra pieza (comprobar con `Physics.OverlapBox` mental o en escena: no deben solaparse con cajas, arbustos ni muros).
- [ ] **Step 2: Reconstruir el nivel** (menú Christmas Gear > Construir nivel del bosque, por Unity MCP `execute_menu_item` o pidiendo a Axel). Verificar en la escena que existen 3 `MontonRegalos` y que la consola no tiene errores.
- [ ] **Step 3: Commit** `feat(nivel): montones de regalos en el sendero, el puesto y la valla` (incluye `Assets/Scenes/Bosque.unity`).

### Task 5: Taser de los guardias

**Files:**
- Create: `Assets/Scripts/Nucleo/CargaTaser.cs`
- Modify: `Assets/Scripts/Juego/Guardia.cs`, `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Juego/FabricaPersonajes.cs`
- Test: `Assets/Tests/EditMode/NucleoTests.cs`, `Assets/Tests/PlayMode/SigiloPlayTests.cs`

**Interfaces:**
- Produces:
  - `enum ResultadoTaser { Nada, Cargando, Disparo, Fallo }` y `class CargaTaser { const float Alcance = 4f, AlcanceMax = 5f, TiempoCarga = 0.8f, Espera = 1.5f; bool Cargando { get; } float Progreso { get; } ResultadoTaser Actualizar(float dt, bool alertado, bool viendo, float distancia); void Reiniciar(); }`
  - `Guardia.TaserCargando` (bool). `Jugador.Electrocutado` (bool) y `Jugador.Electrocutar()`.

- [ ] **Step 1: Pruebas EditMode**

```csharp
[Test] public void Taser_DisparaTrasLaCarga()
{
    var t = new CargaTaser();
    Assert.AreEqual(ResultadoTaser.Cargando, t.Actualizar(0.1f, true, true, 3f));
    for (int i = 0; i < 7; i++) t.Actualizar(0.1f, true, true, 3f);
    Assert.AreEqual(ResultadoTaser.Disparo, t.Actualizar(0.1f, true, true, 4.5f));
}
[Test] public void Taser_NoEmpiezaLejosNiSinAlerta()
{
    var t = new CargaTaser();
    Assert.AreEqual(ResultadoTaser.Nada, t.Actualizar(0.1f, true, true, 4.5f));
    Assert.AreEqual(ResultadoTaser.Nada, t.Actualizar(0.1f, false, true, 2f));
}
[Test] public void Taser_FallaAlPerderLaVista_YEspera()
{
    var t = new CargaTaser();
    t.Actualizar(0.1f, true, true, 3f);
    Assert.AreEqual(ResultadoTaser.Fallo, t.Actualizar(0.1f, true, false, 3f));
    Assert.AreEqual(ResultadoTaser.Nada, t.Actualizar(1.4f, true, true, 3f));
    Assert.AreEqual(ResultadoTaser.Cargando, t.Actualizar(0.2f, true, true, 3f));
}
[Test] public void Taser_FallaSiSeAlejaMasDe5m()
{
    var t = new CargaTaser();
    t.Actualizar(0.1f, true, true, 3f);
    Assert.AreEqual(ResultadoTaser.Fallo, t.Actualizar(0.1f, true, true, 5.5f));
}
```

- [ ] **Step 2: Pruebas PlayMode**

```csharp
[UnityTest]
public IEnumerator GuardiaAlertadoA3m_UsaElTaser()
{
    var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
    var j = CrearJugador(new Vector3(0, 0, 3f));
    yield return new WaitForSeconds(1f);
    Assert.AreEqual(EstadoGuardia.Alertado, g.Estado);
    yield return new WaitForSeconds(1.2f);
    Assert.IsTrue(j.Electrocutado);
}

[UnityTest]
public IEnumerator RomperLaLineaDeVision_HaceFallarElTaser()
{
    var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
    var j = CrearJugador(new Vector3(0, 0, 3f));
    yield return new WaitUntil(() => g.TaserCargando);
    j.Colocar(new Vector3(0, 0, -12f), 0);
    yield return new WaitForSeconds(0.9f);
    Assert.IsFalse(j.Electrocutado);
}

[UnityTest]
public IEnumerator EscondidoDeVerdad_NoRecibeTaser()
{
    var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 180f);
    FabricaPersonajes.CrearEscondite(new Vector3(0, 0, 3f), new Vector3(2, 1.3f, 2));
    var j = CrearJugador(new Vector3(0, 0, 3f));
    yield return null;
    g.Cerebro.AlertaGlobal(j.transform.position);
    g.transform.rotation = Quaternion.identity;
    yield return new WaitForSeconds(1.5f);
    Assert.IsFalse(g.TaserCargando);
    Assert.IsFalse(j.Electrocutado);
}

[UnityTest]
public IEnumerator NoquearAMitadDeLaCarga_CancelaElTaser()
{
    var g = FabricaPersonajes.CrearGuardia(Vector3.zero, 0f);
    var j = CrearJugador(new Vector3(0, 0, 3f));
    yield return new WaitUntil(() => g.TaserCargando);
    g.Cerebro.FinAlerta();
    g.Noquear();
    yield return new WaitForSeconds(1f);
    Assert.IsFalse(g.TaserCargando);
    Assert.IsFalse(j.Electrocutado);
}
```

- [ ] **Step 3: Correr y ver fallar.**
- [ ] **Step 4: Implementar**
  - `CargaTaser` con la máquina: en espera descuenta y devuelve `Nada`. Sin carga: empieza si `alertado && viendo && distancia <= Alcance`. Cargando: si `!alertado || !viendo || distancia > AlcanceMax` → `Fallo` y `Espera`. Al llegar a `TiempoCarga` → `Disparo`.
  - `Guardia.Update`, tras `Actuar`: `taser.Actualizar(dt, Estado == Alertado, ViendoJugador && !j.EscondidoEfectivo, distancia)`. Mientras `Cargando`, en el caso Alertado de `Actuar`: `Detener()` y `MirarA(jugador)`. En `Disparo`: rayo y `j.Electrocutar()` + `GestorJuego.Atrapar()`. `Noquear()` llama a `taser.Reiniciar()`.
  - Pieza del taser: en `CrearGuardia`, cubo negro 0.06×0.06×0.22 en la mano derecha (hijo del hombro derecho, y -0.7, z 0.1) con un hijo "Chispa" (esfera 0.08, celeste `(0.5, 0.85, 1)`, inactiva). `Guardia` la busca por nombre en `Awake`. Mientras carga, la chispa parpadea cada 0.05 s.
  - Rayo: `LineRenderer` de 2 puntos, ancho 0.04, color celeste, material `Paleta.Mat`, de la chispa al `Centro` de Dorian, visible 0.25 s de tiempo real (`Time.unscaledDeltaTime`, porque `Atrapar` pone el tiempo en 0).
  - `Jugador.Electrocutar()`: `Electrocutado = true`. En `LateUpdate` (que corre aunque no haya control), si `Electrocutado`, desplaza `Visual.localPosition` con un temblor de ±0.03 m usando `Time.unscaledTime`.
- [ ] **Step 5: Correr EditMode y PlayMode.** Esperado: verde. Si `GuardiaAlertadoA3m_UsaElTaser` atrapa por contacto antes, revisar que el guardia se detiene al empezar a cargar.
- [ ] **Step 6: Commit** `feat(juego): taser de los guardias con carga visible`.

### Task 6: Sintetizador y tabla de pasos

**Files:**
- Create: `Assets/Scripts/Nucleo/Sintetizador.cs`, `Assets/Scripts/Nucleo/Pasos.cs`
- Test: `Assets/Tests/EditMode/AudioTests.cs`

**Interfaces:**
- Produces:
  - `static class Sintetizador { const int Frecuencia = 22050; static float[] Paso(int semilla); static float[] Suspenso(); static float[] Taser(); static float[] Disparo(); }`. `Paso`: 0.12 s de ruido filtrado (pasa bajos de un polo) con envolvente de ataque 5 ms y caída exponencial. `Suspenso`: 8 s exactos, 10 pulsos de 0.8 s (75 bpm): bajo de seno en 55 Hz, pulso de ruido corto en cada tiempo y notas tensas (Re menor con novena bemol, senos a 293.7, 311.1, 440 Hz) que entran y salen con envolventes suaves que valen 0 en el inicio y el final del bucle. `Taser`: 0.8 s de onda cuadrada a 120 Hz modulada con ruido. `Disparo`: 0.25 s de ruido brillante con caída rápida. Todo normalizado a pico 0.9.
  - `static class Pasos { static float Intervalo(Postura p, bool corriendo, bool conCaja); static float Volumen(Postura p, bool corriendo, bool conCaja); }` con: correr 0.28 s / 0.9, caminar 0.42 / 0.55, agachado 0.6 / 0.25, arrastrado 0.8 / 0.12, con caja 0.6 / 0.08.

- [ ] **Step 1: Pruebas EditMode** en `AudioTests.cs`:

```csharp
[Test] public void Paso_DuraYDecae()
{
    var m = Sintetizador.Paso(1);
    Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.12f), m.Length);
    Assert.Less(Energia(m, 0.9f, 1f), Energia(m, 0f, 0.2f));
}
[Test] public void TodosEnRango_YConSonido()
{
    foreach (var m in new[] { Sintetizador.Paso(3), Sintetizador.Suspenso(), Sintetizador.Taser(), Sintetizador.Disparo() })
    {
        float max = 0f;
        foreach (var s in m) { Assert.LessOrEqual(Mathf.Abs(s), 1f); max = Mathf.Max(max, Mathf.Abs(s)); }
        Assert.Greater(max, 0.3f);
    }
}
[Test] public void Suspenso_Dura8s_YCierraElBucle()
{
    var m = Sintetizador.Suspenso();
    Assert.AreEqual(Sintetizador.Frecuencia * 8, m.Length);
    Assert.Less(Mathf.Abs(m[0] - m[m.Length - 1]), 0.05f);
}
[Test] public void Paso_MismaSemillaMismoSonido() => CollectionAssert.AreEqual(Sintetizador.Paso(7), Sintetizador.Paso(7));
[Test] public void Pasos_CorrerSuenaMasQueAgachadoYLaCajaCasiNada()
{
    Assert.Greater(Pasos.Volumen(Postura.DePie, true, false), Pasos.Volumen(Postura.DePie, false, false));
    Assert.Greater(Pasos.Volumen(Postura.DePie, false, false), Pasos.Volumen(Postura.Agachado, false, false));
    Assert.Less(Pasos.Volumen(Postura.Agachado, false, true), Pasos.Volumen(Postura.Arrastrado, false, false));
    Assert.Less(Pasos.Intervalo(Postura.DePie, true, false), Pasos.Intervalo(Postura.DePie, false, false));
}
static float Energia(float[] m, float desde, float hasta)
{
    int a = (int)(m.Length * desde), b = (int)(m.Length * hasta);
    float e = 0f; for (int i = a; i < b; i++) e += m[i] * m[i];
    return e / (b - a);
}
```

- [ ] **Step 2: Correr y ver fallar.**
- [ ] **Step 3: Implementar** con `System.Random(semilla)` para el ruido (determinista).
- [ ] **Step 4: Correr EditMode.** Esperado: verde.
- [ ] **Step 5: Commit** `feat(nucleo): sintetizador de pasos, suspenso y taser`.

### Task 7: Director de audio y conexión con el juego

**Files:**
- Create: `Assets/Scripts/Juego/DirectorAudio.cs`
- Modify: `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Juego/Guardia.cs`, `Assets/Scripts/Editor/ConstructorNivel.cs`
- Test: `Assets/Tests/PlayMode/AudioPlayTests.cs`

**Interfaces:**
- Consumes: `Sintetizador`, `Pasos` (Task 6), `Guardia.TaserCargando` (Task 5), `DirectorAlerta.Fase`.
- Produces: `class DirectorAudio : MonoBehaviour { static DirectorAudio Instancia { get; } (se crea sola, como DirectorAlerta) static bool Existe; float VolumenMusica { get; } const float VolumenMusicaAlerta = 0.6f; void PasoJugador(float volumen); AudioClip PasoAleatorio(); AudioClip ClipTaser; AudioClip ClipDisparo; }`.

- [ ] **Step 1: Pruebas PlayMode** en `AudioPlayTests.cs` (limpiar `DirectorAudio` y `DirectorAlerta` en el TearDown):

```csharp
[UnityTest]
public IEnumerator LaMusicaEntraConLaAlerta_YSeApagaAlVolverANormal()
{
    var audio = DirectorAudio.Instancia;
    yield return null;
    Assert.AreEqual(0f, audio.VolumenMusica, 0.01f);
    DirectorAlerta.Instancia.Disparar(Vector3.zero);
    yield return new WaitForSeconds(1.5f);
    Assert.Greater(audio.VolumenMusica, 0.4f);
}

[UnityTest]
public IEnumerator EnPausa_LaMusicaBajaAunqueElTiempoEsteDetenido()
{
    var audio = DirectorAudio.Instancia;
    DirectorAlerta.Instancia.Disparar(Vector3.zero);
    yield return new WaitForSeconds(1.5f);
    audio.SilenciarParaPrueba = true; // simula !GestorJuego.PermiteControl
    Time.timeScale = 0f;
    yield return new WaitForSecondsRealtime(1.5f);
    Time.timeScale = 1f;
    Assert.Less(audio.VolumenMusica, 0.1f);
}

[UnityTest]
public IEnumerator ClipsGenerados()
{
    var audio = DirectorAudio.Instancia;
    yield return null;
    Assert.IsNotNull(audio.PasoAleatorio());
    Assert.IsNotNull(audio.ClipTaser);
    Assert.IsNotNull(audio.ClipDisparo);
}
```

`SilenciarParaPrueba` es un `bool` público solo para pruebas que se suma a `!GestorJuego.PermiteControl` como condición de silencio.

- [ ] **Step 2: Correr y ver fallar.**
- [ ] **Step 3: Implementar**
  - `DirectorAudio.Awake`: crea 4 clips de paso (semillas 1 a 4), suspenso, taser y disparo con `AudioClip.Create(nombre, n, 1, Sintetizador.Frecuencia, false)` + `SetData`. Dos `AudioSource` 2D: efectos (`PlayOneShot`) y música (`loop`, `Play()` al inicio con volumen 0). `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` limpia la instancia.
  - `Update`: objetivo = `VolumenMusicaAlerta` si `DirectorAlerta.Existe && Fase != Normal && GestorJuego.PermiteControl && !SilenciarParaPrueba`, si no 0. `MoveTowards` a 0.5 por segundo de `Time.unscaledDeltaTime`.
  - `Jugador.Mover`: temporizador propio con `Pasos.Intervalo(...)` mientras `Moviendose`. Llama `DirectorAudio.Instancia.PasoJugador(Pasos.Volumen(...))`. El temporizador de ruido de `BusRuido` no cambia.
  - `Guardia`: en `Awake` agrega `AudioSource` 3D (`spatialBlend = 1`, `rolloffMode = Linear`, `minDistance = 2`, `maxDistance = 18`, `playOnAwake = false`). Paso cada 0.5 s si `agente.velocity.magnitude > 0.3f`, volumen 0.7. Al empezar la carga, `PlayOneShot(ClipTaser)`. Al disparar, `PlayOneShot(ClipDisparo)` en el `AudioSource` de efectos 2D del director (el tiempo queda en 0 tras `Atrapar`, el audio sigue).
  - `ConstructorNivel`: agregar `DirectorAudio` al objeto `GestorJuego`. La cámara ya tiene `AudioListener` (línea ~610).
- [ ] **Step 4: Correr EditMode y PlayMode.** Esperado: verde.
- [ ] **Step 5: Reconstruir el nivel** y comprobar en la escena que `GestorJuego` tiene `DirectorAudio` y la consola no tiene errores.
- [ ] **Step 6: Commit** `feat(juego): pasos, musica de suspenso en la alerta y sonidos del taser`.

### Task 8: Documentación, compilación y prueba en juego

**Files:**
- Modify: `docs/superpowers/specs/2026-11-24-nivel-bosque-u3-design.md` (5 Controles: E ya no esconde, G caja. 6.1 escondite automático y caja. 6.2.1 radar sin ruta. 6.6 taser. 10 audio hecho y música de alerta. 2 no objetivos: quitar "música original" de lo excluido solo para la pista de alerta), `CLAUDE.md` (estructura: `DirectorAudio`, `Sintetizador`, `CargaTaser`, `Camuflaje`)

- [ ] **Step 1: Actualizar los documentos** con lo que existe en el código.
- [ ] **Step 2: Correr EditMode y PlayMode completos.** Esperado: todo verde. Anotar el número de pruebas.
- [ ] **Step 3: Compilar** el ejecutable a `Build/ChristmasGear.exe` (Unity MCP `manage_build` o batch) y comprobar que existe.
- [ ] **Step 4: Prueba en juego** (Unity MCP en Play o pedir a Axel): entrar a un arbusto sin tecla, radar sin línea amarilla, tomar y ponerse una caja, provocar alerta y oír la música, dejar que un guardia cargue el taser y escapar rompiendo la línea de visión.
- [ ] **Step 5: Commit y push** `docs(proyecto): documentar arbustos automaticos, caja, taser y audio` y `git push` a `feat/nivel-bosque` (no despliega).
