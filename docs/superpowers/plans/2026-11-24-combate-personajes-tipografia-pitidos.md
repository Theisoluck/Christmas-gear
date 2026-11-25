# Combate, personajes refinados, tipografías y pitidos: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pitidos de radio, dos fuentes en toda la interfaz, personajes articulados con poses suaves y combate cuerpo a cuerpo (combo, bloqueo, sujetar, arrastrar, interrogar, estrangular, matar y taser de un tiro).

**Architecture:** Reglas puras en `Assets/Scripts/Nucleo` con pruebas EditMode. Componentes de escena en `Assets/Scripts/Juego`. Poses por código mezcladas sobre el ciclo de caminar en `AnimadorPiezas`. La escena se reconstruye con `ConstructorNivel`, sin editarla a mano.

**Tech Stack:** Unity 6000.6.0f1, URP 17.6, Input System (solo teclado), IMGUI, Unity Test Framework (NUnit).

**Spec:** `docs/superpowers/specs/2026-11-24-combate-personajes-tipografia-pitidos-design.md`

## Global Constraints

- Sin dependencias nuevas en `Packages/manifest.json`. Las fuentes son assets con licencia OFL en `Assets/Art/Fuentes` junto con su `OFL.txt`.
- Aspecto original: no imitar a ningún personaje de otro juego. Sin sangre ni gore.
- Todo estado estático se reinicia con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` (la recarga de dominio está desactivada).
- Las teclas se definen solo en `Controles.cs`. El texto en pantalla y los comentarios van en español, sin emojis.
- `EstadoGuardia.Muerto` se agrega al final del enum para no cambiar los valores existentes.
- Pruebas: `bash .superpowers/run-tests.sh EditMode` y `bash .superpowers/run-tests.sh PlayMode`, con el editor de Unity cerrado. Si Unity MCP está encendido, se puede usar el Test Runner.
- Commits en la rama `feat/nivel-bosque`, solo con los archivos propios. Hay cambios previos de Axel sin commit en `Assets/Settings`, `Packages` y `ProjectSettings` que no se tocan.
- Valores iniciales del spec: pitido de 35 ms, tonos Dorian 620, Sebastian 330, Guardia 440 y otros 500 Hz, variación ±4% y volumen de voz 0.35. Combo con ventana de 0.6 s, aturdimiento de 0.7 s, bloqueo a menos de 60°, ruido de golpe 4 m, patada 5 m y taser 6 m. Estrangular 2.5 s, escape a 6 s, arrastre a 0.9 m/s, tambaleo por escape 0.5 s, retroceso por bloqueo 0.4 s y alcance del taser recogido 6 m. Pulso de la meta de 2 s, mezcla de poses de 0.12 s, caída de 0.7 s y levantarse en 1 s. Texturas de 128 px.

## Review Focus

- Pulsar E una sola vez con un guardia sujeto no debe estrangular. Solo una segunda pulsación sostenida lo hace (prueba en Task 8).
- Si llega una llamada de radio o una pausa mientras Dorian sujeta, el tiempo se detiene y nada avanza. Al volver, la sujeción sigue igual (prueba en Task 10).
- Un guardia muerto no despierta nunca, aunque `CerebroGuardia` reciba `OirRuido`, `AlertaGlobal` o `FinAlerta` (prueba en Task 8).
- Si se cambia de línea con Espacio en medio de un pitido, el pitido se corta (prueba en Task 2).
- Un cuerpo arrastrado dentro de un arbusto no se descubre, sea inconsciente o muerto (prueba en Task 10).

---

## Parte 1: pitidos de radio

### Task 1: Regla del pitido y su síntesis

**Files:**
- Create: `Assets/Scripts/Nucleo/PitidoTexto.cs`
- Modify: `Assets/Scripts/Nucleo/Sintetizador.cs` (nuevo método)
- Test: `Assets/Tests/EditMode/AudioTests.cs`, `Assets/Tests/EditMode/RadioTests.cs`

**Interfaces:**
- Produces: `public static class PitidoTexto { public static bool Debe(string texto, int letrasAntes, int letrasDespues); public static float Tono(string hablante); }` y `public static float[] Sintetizador.Pitido(float frecuencia)`.

- [ ] **Step 1: Pruebas que fallan**

```csharp
// RadioTests.cs
[Test] public void Pitido_PrimeraLetra_Suena() => Assert.IsTrue(PitidoTexto.Debe("Hola", 0, 1));
[Test] public void Pitido_SegundaLetra_NoSuena() => Assert.IsFalse(PitidoTexto.Debe("Hola", 1, 2));
[Test] public void Pitido_TerceraLetra_Suena() => Assert.IsTrue(PitidoTexto.Debe("Hola", 2, 3));
[Test] public void Pitido_EspaciosYSignos_NoCuentan() { Assert.IsFalse(PitidoTexto.Debe("a, b", 1, 3)); Assert.IsFalse(PitidoTexto.Debe("a, b", 3, 4)); Assert.IsTrue(PitidoTexto.Debe("a, bc", 4, 5)); }
[Test] public void Pitido_SinLetrasNuevas_NoSuena() { Assert.IsFalse(PitidoTexto.Debe("Hola", 2, 2)); Assert.IsFalse(PitidoTexto.Debe("Hola", 3, 1)); }
[Test] public void Pitido_VariasLetrasEnUnCuadro_Suena() => Assert.IsTrue(PitidoTexto.Debe("Hola mundo", 0, 6));
[Test] public void Tono_PorHablante() { Assert.AreEqual(620f, PitidoTexto.Tono("Dorian")); Assert.AreEqual(330f, PitidoTexto.Tono("Sebastian")); Assert.AreEqual(440f, PitidoTexto.Tono("Guardia")); Assert.AreEqual(500f, PitidoTexto.Tono("Otro")); Assert.AreEqual(500f, PitidoTexto.Tono(null)); }
// AudioTests.cs
[Test] public void Pitido_Dura35msYNoSatura() { var m = Sintetizador.Pitido(500f); Assert.AreEqual((int)(Sintetizador.Frecuencia * 0.035f), m.Length); foreach (var s in m) Assert.LessOrEqual(Mathf.Abs(s), 0.9001f); Assert.Less(Mathf.Abs(m[m.Length - 1]), 0.05f); }
```

Regla de `Debe`: cuenta las letras (`char.IsLetterOrDigit`) en `texto[0..letrasAntes)` (`a`) y en `texto[0..letrasDespues)` (`d`), con los límites recortados al largo del texto. Suena si `(d + 1) / 2 > (a + 1) / 2` en división entera, es decir, en la 1.ª, 3.ª, 5.ª letra, y así.

- [ ] **Step 2:** Ejecuta `bash .superpowers/run-tests.sh EditMode`. Esperado: error de compilación porque `PitidoTexto` no existe.
- [ ] **Step 3:** Implementa `PitidoTexto` y `Sintetizador.Pitido`: onda cuadrada suavizada (por ejemplo, `tanh(4·sin)`), ataque de 2 ms, caída exponencial que llega a casi 0 al final y `Normalizar`.
- [ ] **Step 4:** Ejecuta las pruebas EditMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(audio): regla y sintesis del pitido de dialogo`.

### Task 2: Pitidos durante la radio

**Files:**
- Modify: `Assets/Scripts/Juego/DirectorAudio.cs`, `Assets/Scripts/Juego/GestorJuego.cs:88-91,140-148`
- Test: `Assets/Tests/PlayMode/RadioPlayTests.cs`

**Interfaces:**
- Consumes: `PitidoTexto`, `Sintetizador.Pitido`.
- Produces: `DirectorAudio.ClipPitido` (generado a 500 Hz), `public const float VolumenVoz = 0.35f`, `public void Pitido(string hablante)` (fuente `vozRadio` 2D propia, `pitch = Tono/500 * Random.Range(0.96f, 1.04f)`), `public void DetenerVoz()`, `public bool VozSonando`, `public int PitidosEmitidos` (contador para pruebas).

- [ ] **Step 1: Pruebas que fallan**, en el estilo de las existentes en `RadioPlayTests`: `Radio_SuenanPitidosMientrasEscribe` (abre una llamada, avanza en tiempo real hasta que `Llamada.LetrasVisibles >= 6` y comprueba `PitidosEmitidos >= 3`). `Radio_CompletarLinea_CortaLaVoz` (en medio de la escritura llama a `AvanzarRadio()` y luego comprueba `!VozSonando`). `Radio_LineaCompleta_NoSiguePitando` (espera `LineaCompleta`, guarda el contador, espera 0.3 s reales y comprueba que no cambió).
- [ ] **Step 2:** Ejecuta `bash .superpowers/run-tests.sh PlayMode`. Esperado: falla la compilación por miembros inexistentes.
- [ ] **Step 3:** Implementa. En `GestorJuego`, caso `Radio`: guarda las letras visibles y el índice de línea antes de `Llamada.Actualizar`. Si la fase es `Hablando`, el índice no cambió y `PitidoTexto.Debe(...)`, llama a `DirectorAudio.Instancia.Pitido(Llamada.Hablante)`. En `AvanzarRadio()`, llama primero a `DetenerVoz()`. `DetenerEfectos()` no toca `vozRadio`.
- [ ] **Step 4:** Ejecuta PlayMode. Esperado: todas pasan, también las de radio que ya existían.
- [ ] **Step 5:** Commit `feat(radio): pitidos sincronizados con el texto de la radio`.

## Parte 2: tipografías

### Task 3: Fuentes en toda la interfaz

**Files:**
- Create: `Assets/Art/Fuentes/BarlowCondensed-SemiBold.ttf`, `Assets/Art/Fuentes/ShareTechMono-Regular.ttf`, `Assets/Art/Fuentes/OFL-BarlowCondensed.txt`, `Assets/Art/Fuentes/OFL-ShareTechMono.txt`
- Modify: `Assets/Scripts/Juego/Interfaz.cs`, `Assets/Scripts/Editor/ConstructorNivel.cs:553`
- Test: `Assets/Tests/EditMode/ScriptsTests.cs` (o un archivo nuevo `FuentesTests.cs` en EditMode)

**Interfaces:**
- Produces: `public Font FuenteTitulos, FuenteMono` en `Interfaz`, y `public const string RutaTitulos = "Assets/Art/Fuentes/BarlowCondensed-SemiBold.ttf", RutaMono = "Assets/Art/Fuentes/ShareTechMono-Regular.ttf"` en `ConstructorNivel`.

- [ ] **Step 1:** Descarga desde el repositorio oficial `github.com/google/fonts`, rama `main`: `ofl/barlowcondensed/BarlowCondensed-SemiBold.ttf`, `ofl/barlowcondensed/OFL.txt`, `ofl/sharetechmono/ShareTechMono-Regular.ttf` y `ofl/sharetechmono/OFL.txt`. Usa URLs `raw.githubusercontent.com` y verifica que los TTF empiecen con la firma `00 01 00 00`.
- [ ] **Step 2: Pruebas que fallan** (EditMode, con `UnityEditor.AssetDatabase` y `EditorSceneManager.OpenScene("Assets/Scenes/Bosque.unity")`): `Fuentes_ExistenComoFont` (las dos rutas cargan un `Font` distinto de null) y `Bosque_InterfazTieneLasDosFuentes` (la `Interfaz` de la escena tiene ambos campos asignados con esas fuentes).
- [ ] **Step 3:** Ejecuta EditMode. Esperado: FAIL.
- [ ] **Step 4:** Implementa. `Interfaz.Asegurar()` crea todos los estilos desde dos bases: títulos (`FuenteTitulos`) y mono (`FuenteMono`). Si una es null, usa la de `GUI.skin`. Tamaños: título 34, encabezado 18, texto 12 y pequeño 10. Usan Barlow el título, los menús, las instrucciones, ALERTA, EVASIÓN y la acción disponible. Usan Share Tech Mono la radio, el radar, el contador de bolas, el taser y el interrogatorio. Ningún otro método fija `fontSize`. Los títulos van en mayúsculas. `ConstructorNivel` asigna las fuentes con `AssetDatabase.LoadAssetAtPath<Font>` al crear la `Interfaz`.
- [ ] **Step 5:** Reconstruye la escena (menú Christmas Gear > Construir nivel del bosque, o el método del constructor desde Unity MCP o batchmode). Ejecuta EditMode y PlayMode. Esperado: todas pasan.
- [ ] **Step 6:** Verifica a ojo las pantallas de título, juego, pausa, radio, captura y victoria con una captura de pantalla. Revisa que nada se corte a 640x360.
- [ ] **Step 7:** Commit `feat(interfaz): tipografias Barlow Condensed y Share Tech Mono`.

## Parte 3: personajes y poses

### Task 4: Texturas de 128 px

**Files:**
- Modify: `Assets/Scripts/Juego/Texturas.cs`
- Test: `Assets/Tests/EditMode/TexturasTests.cs`

**Interfaces:**
- Produces: `Texturas.Tam = 128` y `Patron.Chaleco`, `Patron.Cuero` (agregados al final del enum).

- [ ] **Step 1:** Ajusta y agrega pruebas: cada `Patron` distinto de `Liso` genera una textura de 128x128 con `FilterMode.Point`. `Chaleco` y `Cuero` no son uniformes (la desviación de su gris es mayor que 0.02). `Generar` es determinista (dos llamadas dan los mismos píxeles).
- [ ] **Step 2:** Ejecuta EditMode. Esperado: FAIL por el tamaño y los patrones nuevos.
- [ ] **Step 3:** Implementa. `Valor(p, x, y)` escala los patrones actuales al nuevo tamaño y añade en `Tela` el tejido, las costuras y el desgaste. `Chaleco` lleva placas con costura perimetral y cintas horizontales. `Cuero` lleva grano fino y pliegues. Todo lleva un degradado de oclusión suave. `ComoAsset` regenera el PNG si su ancho no es `Tam`.
- [ ] **Step 4:** Ejecuta EditMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(arte): texturas de 128 px con tela, chaleco y cuero`.

### Task 5: Poses y secuencias

**Files:**
- Create: `Assets/Scripts/Nucleo/Poses.cs`
- Test: `Assets/Tests/EditMode/PosesTests.cs`

**Interfaces:**
- Produces:
  - `public enum Articulacion { Raiz, Torso, Cabeza, HombroIzq, HombroDer, CodoIzq, CodoDer, CaderaIzq, CaderaDer, RodillaIzq, RodillaDer }` (`Raiz` es la rotación de todo el cuerpo).
  - `public struct Pose { public Quaternion[] Rot; public Vector3 Desplazamiento; public static Pose Neutra(); public Pose Con(Articulacion a, Vector3 euler); public static Pose Mezclar(Pose a, Pose b, float t); }` (`Rot.Length == 11`, `Mezclar` usa `Quaternion.Slerp` y `Vector3.Lerp`).
  - `public static class Suavizado { public static float Suave(float t); }` (smoothstep recortado a [0,1]).
  - `public class Secuencia { public Secuencia(params (float tiempo, Pose pose)[] claves); public float Duracion { get; } public Pose Evaluar(float t); }`
  - `public static class BibliotecaPoses` con `Secuencia Directo, Cruzado, Patada, Bloqueo, Tambaleo, SujetarDorian, SujetarGuardia, Estrangular, EstrangularGuardia, Caer, Levantarse, DispararTaser` y `Pose Tendido, ArrastrarDorian`. `Caer` dura 0.7 s y termina en `Tendido`. `Levantarse` dura 1.0 s.

- [ ] **Step 1: Pruebas que fallan:** `Suave(0)=0`, `Suave(1)=1` y `Suave(0.5)=0.5`. `Evaluar` antes de la primera clave da la primera pose y después de la última da la última. A mitad de dos claves, la rotación del torso queda entre ambas (`Quaternion.Angle` a cada una es menor que el total). `Duracion` es el tiempo de la última clave. `BibliotecaPoses.Caer.Duracion == 0.7f` y `Levantarse.Duracion == 1f`. `Caer.Evaluar(0.7f)` es igual a `Tendido` en todas las articulaciones (ángulo < 0.5°). Todas las secuencias de la biblioteca tienen `Duracion > 0` y `Rot.Length == 11` en cada clave.
- [ ] **Step 2:** Ejecuta EditMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa. Entre claves, `Evaluar` usa `Mezclar(a, b, Suave(tLocal))`. Los ángulos de cada pose de la biblioteca los decide quien implementa, buscando un movimiento creíble: anticipación, impacto y recuperación en los golpes, y rodillas primero, torso y suelo con un pequeño rebote en `Caer`.
- [ ] **Step 4:** Ejecuta EditMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(nucleo): poses y secuencias con suavizado`.

### Task 6: Personajes articulados y animador con poses

**Files:**
- Modify: `Assets/Scripts/Juego/AnimadorPiezas.cs`, `Assets/Scripts/Juego/FabricaPersonajes.cs:146-307`
- Test: `Assets/Tests/PlayMode/PresentacionPlayTests.cs`

**Interfaces:**
- Consumes: `Pose`, `Secuencia`, `Articulacion` y `BibliotecaPoses` (Task 5), y `Patron.Chaleco` y `Patron.Cuero` (Task 4).
- Produces en `AnimadorPiezas`:
  - Campos `Transform Raiz, Torso, Cabeza, CodoIzq, CodoDer, RodillaIzq, RodillaDer`, además de los actuales.
  - `public Transform Hueso(Articulacion a)`
  - `public void Reproducir(Secuencia s, bool mantenerFinal = false)`
  - `public void Mantener(Pose p)`
  - `public void Liberar()`
  - `public bool Reproduciendo { get; }`
  - `public float Peso { get; }`
  - `public bool Respira`
  - `public const float Mezcla = 0.12f`
- Las piernas y brazos siguen siendo `PiernaIzq/Der` y `BrazoIzq/Der` (cadera y hombro).

- [ ] **Step 1: Pruebas que fallan** (PlayMode):
  - `Guardia_TieneTodasLasArticulaciones` y `Dorian_TieneTodasLasArticulaciones`: `Hueso(a) != null` para cada `Articulacion`.
  - `Reproducir_EntraConMezclaYTermina`: tras `Reproducir(Directo)`, `Peso` sube hasta 1 en unos 0.12 s, y al terminar la secuencia `Reproduciendo == false` y `Peso` vuelve a 0.
  - `Mantener_ConservaLaPose`: tras `Mantener(Tendido)` y 1 s, la rotación de `Raiz` está a menos de 2° de la de `Tendido`.
  - `Guardia_MideLoMismo`: el `CapsuleCollider` sigue con altura 1.9.
  - `Dorian_MideLoMismo`: la altura del modelo sigue en unos 1.4 m.
- [ ] **Step 2:** Ejecuta PlayMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa.
  - `FabricaPersonajes` crea pivotes para hombro, codo, cadera, rodilla, cuello y torso, y cuelga las piezas de cada segmento.
  - Dorian (aspecto original): traje oliva oscuro (`Tela`), arnés y cinturón con bolsillos (`Cuero`), guantes, botas, bufanda roja y blanca, orejas puntiagudas y gorro rojo apagado.
  - Guardia: casco con visera (`Metal`), pasamontañas, chaleco con placas (`Chaleco`), rodilleras, guantes, botas, funda del taser en la cadera y parche amarillo en el hombro. El taser y la `Chispa` siguen en la mano derecha, ahora colgando del codo.
  - `AnimadorPiezas.LateUpdate` calcula el ciclo de caminar, con rodillas y codos doblándose desfasados, y lo mezcla con la pose activa según `Peso`. `Respira` aplica una oscilación leve al torso.
- [ ] **Step 4:** Ejecuta PlayMode y EditMode. Esperado: todas pasan, también las de sigilo y radar que ya existían.
- [ ] **Step 5:** Reconstruye la escena y verifica a ojo los personajes y el paso con capturas de pantalla.
- [ ] **Step 6:** Commit `feat(personajes): piezas articuladas, equipo tactico original y poses`.

### Task 7: Caída y despertar animados

**Files:**
- Modify: `Assets/Scripts/Juego/Guardia.cs:247-283`
- Test: `Assets/Tests/PlayMode/SigiloPlayTests.cs`

**Interfaces:**
- Consumes: `AnimadorPiezas.Reproducir/Mantener/Liberar`, `BibliotecaPoses.Caer/Levantarse/Tendido`.
- Produces: `Guardia.Animador` (`AnimadorPiezas`). `Noquear()` reproduce `Caer` con `mantenerFinal` y `Respira = true`, y cambia el colisionador al terminar la caída. `Despertar()` reproduce `Levantarse` y luego llama a `Liberar()`.

- [ ] **Step 1: Pruebas que fallan:**
  - `Noquear_CaeEnVariosCuadros`: justo después de `Noquear()`, la rotación de `Raiz` está a menos de 30° de la vertical. A los 0.8 s está a menos de 5° de `Tendido`.
  - `Despertar_SeLevantaAnimado`: con `TiempoInconsciente` forzado o simulado, a los 1.1 s de despertar la `Raiz` está a menos de 5° de la neutra.
  - La prueba existente `NoquearAMitadDeLaCarga_CancelaElTaser` sigue pasando.
- [ ] **Step 2:** Ejecuta PlayMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa. Quita la asignación directa de `Visual.localRotation` y `localPosition`.
- [ ] **Step 4:** Ejecuta PlayMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(guardia): caida y despertar animados`.

## Parte 4: combate cuerpo a cuerpo

### Task 8: Reglas de combate y estado Muerto

**Files:**
- Create: `Assets/Scripts/Nucleo/Combate.cs` (`Combo`, `ReglasCombate`, `Sujecion`, `ArmaRecogida`, `LineaEscrita`)
- Modify: `Assets/Scripts/Nucleo/Tipos.cs`, `Assets/Scripts/Nucleo/CerebroGuardia.cs`
- Test: `Assets/Tests/EditMode/CombateTests.cs`, `Assets/Tests/EditMode/NucleoTests.cs`

**Interfaces:**
- Produces:
  - `EstadoGuardia.Muerto` (al final del enum).
  - En `CerebroGuardia`:
    - `public bool Caido`: Inconsciente o Muerto.
    - `public bool PuedeSerSujetado`: no Alertado ni Caido.
    - `public bool Matar()`: desde cualquier estado salvo Muerto. Devuelve si cambió.
    - `public void Agredido(Vector3 pos)`: pasa a Alertado si no está Caido.
    - `PuedeSerNoqueado` excluye Muerto.
    - Ningún método saca a un guardia de Muerto.
  - `public class Combo { public const float Ventana = 0.6f; public int Golpes { get; } public int Registrar(); public void Actualizar(float dt); public void Reiniciar(); }`. `Registrar` devuelve 1, 2 o 3. Tras el 3 vuelve a 0. Si pasa la `Ventana` sin golpe, vuelve a 0.
  - En `public static class ReglasCombate`:
    - Constantes: `Aturdimiento = 0.7f`, `AnguloBloqueo = 60f`, `AlcanceGolpe = 1.2f`, `AnguloGolpe = 60f`, `RuidoGolpe = 4f`, `RuidoPatada = 5f`, `RuidoTaser = 6f`, `Retroceso = 0.4f`, `TambaleoEscape = 0.5f`, `VelArrastre = 0.9f`, `AlcanceTaser = 6f`.
    - `public static bool Bloquea(bool alertado, bool aturdido, Vector3 posGuardia, Vector3 frenteGuardia, Vector3 posDorian)`
  - `public enum FinSujecion { Ninguno, Inconsciente, Escapo, Soltado, Muerto }`
  - `public class Sujecion { public const float TiempoEstrangular = 2.5f, TiempoEscape = 6f; public bool Activa { get; } public bool ConCuerpo { get; } public bool Estrangulando { get; } public float Progreso { get; } public bool Iniciar(bool cuerpo, bool eSostenida); public FinSujecion Actualizar(float dt, bool eSostenida, bool pausarEscape); public FinSujecion Matar(); public FinSujecion Soltar(); }`
    - El estrangulamiento requiere que E se haya soltado al menos una vez después de `Iniciar`.
    - Soltar E conserva el `Progreso`.
    - Con `ConCuerpo` no hay estrangulamiento ni escape.
  - `public class ArmaRecogida { public const float DuracionAviso = 2f; public int Tiros { get; } public bool Inutilizada { get; } public bool Recoger(); public bool Disparar(); public void Actualizar(float dt); public void Perder(); }`
    - `Recoger` da 1 tiro si no tenía.
    - `Disparar` gasta el tiro y deja `Inutilizada` durante 2 s.
  - `public class LineaEscrita { public const float Espera = 2f; public LineaEscrita(string hablante, string texto); public string Hablante; public int LetrasVisibles; public string TextoVisible; public bool Completa; public bool Terminada; public void Actualizar(float dt); }`. Escribe a `LlamadaRadio.LetrasPorSegundo` y termina 2 s después de completarse.

- [ ] **Step 1: Pruebas que fallan** (una por regla):
  - Combo:
    - `Combo_TresGolpesEnVentana_Devuelve123`
    - `Combo_PasaLaVentana_VuelveAUno`
    - `Combo_TrasElTercero_Reinicia`
  - Bloqueo:
    - `Bloquea_AlertadoDeFrente`
    - `NoBloquea_DeCostado61Grados`
    - `NoBloquea_Aturdido`
    - `NoBloquea_NoAlertado`
  - Sujeción:
    - `Sujecion_UnaPulsacionLarga_NoEstrangula`: `Iniciar(false, true)` seguido de 3 s de `Actualizar` con E sostenida termina en `Escapo` o sin `Inconsciente`, y `Progreso == 0`.
    - `Sujecion_SoltarYMantener_Estrangula2_5s`: a 2.4 s da `Ninguno` y a 2.5 s da `Inconsciente`.
    - `Sujecion_SoltarAMitad_ConservaProgreso`
    - `Sujecion_SinActuar_EscapaA6s`
    - `Sujecion_EscapeEnPausa_NoAvanza`
    - `Sujecion_Cuerpo_NoEscapaNiEstrangula`
    - `Sujecion_Matar_DevuelveMuerto`
  - Arma recogida:
    - `Arma_UnTiroYQuedaInutil`
    - `Arma_AvisoDura2s`
    - `Arma_RecogerConTiro_NoAcumula`
  - Línea escrita:
    - `Linea_EscribeYTermina2sDespues`
  - Cerebro del guardia, en `NucleoTests`:
    - `Muerto_NoDespiertaNiReacciona`: tras `Matar()` y 120 s de `Actualizar`, más `OirRuido`, `AlertaGlobal`, `FinAlerta`, `VerCompaneroCaido` y `Percibir(true, 1, ...)`, sigue `Muerto`.
    - `Agredido_PasaAAlertado`
    - `PuedeSerSujetado_FalsoSiCaidoOAlertado`
- [ ] **Step 2:** Ejecuta EditMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa. En `CerebroGuardia`, cada método que hoy ignora a `Inconsciente` ignora también a `Muerto`, y `Actualizar` no hace nada con `Muerto`.
- [ ] **Step 4:** Ejecuta EditMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(nucleo): reglas de combo, bloqueo, sujecion, taser recogido y estado muerto`.

### Task 9: Teclas de combate

**Files:**
- Modify: `Assets/Scripts/Juego/Controles.cs`
- Test: `Assets/Tests/EditMode/ControlesTests.cs`

**Interfaces:**
- Produces: `Controles.Golpe` (`<Keyboard>/x`), `Controles.Disparar` (`<Keyboard>/v`) y `Controles.Interrogar` (`<Keyboard>/h`), agregados a `Todas`. Soltar usa `Controles.Cobertura` (Q) y estrangular usa `Controles.Accion` (E) cuando Dorian sujeta.

- [ ] **Step 1: Pruebas que fallan:**
  - `Combate_TeclasExisten`: las tres acciones no son null tras `Asegurar()` y están activas.
  - `Teclas_SinChoques`: ningún binding de `Golpe`, `Disparar` ni `Interrogar` coincide con otra acción de `Todas`.
- [ ] **Step 2:** Ejecuta EditMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** Ejecuta EditMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(controles): teclas de golpe, disparo e interrogatorio`.

### Task 10: Combo, bloqueo, sujeción, arrastre, estrangulamiento y muerte en escena

**Files:**
- Modify: `Assets/Scripts/Juego/Jugador.cs` (reemplaza `IntentarGolpe`, `GuardiaGolpeable` y `Accion`), `Assets/Scripts/Juego/Guardia.cs` (`Percibir`, `Actuar`, `ActualizarTaser`, nuevos métodos)
- Test: `Assets/Tests/PlayMode/SigiloPlayTests.cs` (se ajustan las pruebas que usan `IntentarGolpe` en las líneas 91 y 101) y `Assets/Tests/PlayMode/CombatePlayTests.cs` (nuevo)

**Interfaces:**
- Consumes: Task 8 (`Combo`, `ReglasCombate`, `Sujecion`, `CerebroGuardia.Matar/Agredido`), Task 9 (teclas) y Task 6/7 (`Animador`, `BibliotecaPoses`).
- Produces en `Jugador`:
  - `public ResultadoGolpe Golpear()`, con `public enum ResultadoGolpe { Nada, Aturdio, Derribo, Bloqueado }` en `Combate.cs`.
  - `public bool Sujetar()`, `public bool Matar()`, `public void Soltar()`.
  - `public Guardia Sujeto { get; }` y `public Sujecion Sujecion { get; }`.
  - `public bool SinControl { get; }`, verdadero durante el retroceso o el tambaleo.
  - `AccionDisponible` muestra `"X: Golpear"`, `"E: Sujetar"` y, al sujetar, `"E (mantener): Estrangular   H: Interrogar   X: Matar   Q: Soltar"`.
- Produces en `Guardia`:
  - `public ResultadoGolpe RecibirGolpe(Vector3 posDorian, int numero)`
  - `public bool Aturdido { get; }`
  - `public void SerSujetado()`
  - `public void Liberar(FinSujecion fin)`
  - `public void Matar()`
  - `public bool TieneTaser = true`
  - `public bool Interrogado`

- [ ] **Step 1: Pruebas que fallan** (PlayMode, en `CombatePlayTests`):
  - Combo:
    - `Combo_DerribaGuardiaNoAlertado`: tres `Golpear()` dentro de la ventana dan `Aturdio`, `Aturdio` y `Derribo`, y el guardia queda `Inconsciente`.
    - `Combo_Golpe_EmiteRuido4m`: un guardia a 3.5 m que no ve a Dorian oye el golpe y deja `Patrullando`.
    - `Combo_Golpe_CancelaCargaDelTaser`
    - `Combo_SinSeguir_GuardiaQuedaAlertado`: tras un golpe y 0.8 s, el guardia está `Alertado`.
  - Bloqueo:
    - `Bloqueo_GuardiaAlertadoDeFrente`: da `Bloqueado`, `SinControl` durante 0.4 s y el taser sigue cargando.
  - Sujeción:
    - `Sujetar_PorLaEspalda_Funciona_DeFrente_No`
    - `Sujetar_SoltarEYMantener_DejaInconscienteA2_5s`
    - `Sujetar_SinActuar_EscapaA6s_YEmpuja`: el guardia queda `Alertado` y `SinControl` dura 0.5 s.
    - `Sujetar_Matar_DejaMuertoQueNoDespiertaA70s`
    - `Sujetar_RadioOPausa_NoAvanza`: con `Time.timeScale = 0` durante 3 s reales, el progreso y el escape no cambian.
  - Arrastre:
    - `Arrastrar_Cuerpo_SigueADorianA0_9`
  - Cuerpos y alerta:
    - `CuerpoEnArbusto_NoSeDescubre` (inconsciente y muerto)
    - `CadaverVisto_DisparaAlertaGeneral`: `DirectorAlerta.Instancia.Fase == FaseAlerta.Alerta`.
    - `InconscienteVisto_SoloInvestiga`: no hay alerta general.
  - Restricciones al sujetar:
    - `Sujetando_NoPuedeAgacharseNiCajaNiLanzar`
- [ ] **Step 2:** Ejecuta PlayMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa.
  - **Golpe:** apunta al guardia más cercano delante de Dorian, dentro de `AlcanceGolpe` y `AnguloGolpe`, que no esté `Caido`. Reproduce `Directo`, `Cruzado` o `Patada` en Dorian, y `Tambaleo` o `Bloqueo` en el guardia. El ruido usa `BusRuido.Emitir`. El aturdimiento detiene el agente y reinicia el taser. Al acabar sin derribo, llama a `Cerebro.Agredido`.
  - **E:** junto a un guardia `Caido` con taser, toma el taser (Task 12). Con un guardia `Caido`, sujeta el cuerpo. Por la espalda (`Vision.DesdeAtras`, 1.4 m, 70°) a un guardia `PuedeSerSujetado`, lo sujeta. Si no, hace las acciones de siempre.
  - **Mientras sujeta:**
    - El guardia se coloca delante de Dorian y lo sigue.
    - Dorian se mueve a 0.9 m/s y sin postura.
    - Q suelta.
    - X mata, con la pose `Caer` sin respiración.
  - **Al terminar:** `Inconsciente` llama a `Guardia.Noquear()`.
  - **Descubrir cuerpos:** en `Guardia.Percibir`, el bucle de compañeros incluye `Muerto`. Con un muerto, llama a `DirectorAlerta.Instancia.Avistamiento(pos)` y a `VerCompaneroCaido`. Con un inconsciente, solo a `VerCompaneroCaido`. Un cuerpo dentro de un `Escondite` se ignora, como hoy.
  - **Pruebas existentes:** se reescriben `SigiloPlayTests` 91 y 101 con `Sujetar()` y el estrangulamiento.
- [ ] **Step 4:** Ejecuta PlayMode y EditMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(combate): combo, bloqueo, sujetar, arrastrar, estrangular y matar`.

### Task 11: Interrogatorio y meta oculta en el radar

**Files:**
- Modify: `Assets/Scripts/Juego/GestorJuego.cs` (`ReiniciarPartida`), `Assets/Scripts/Juego/Radar.cs:151-165`, `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Juego/Interfaz.cs`
- Test: `Assets/Tests/PlayMode/RadarPlayTests.cs:65-70` (se ajusta) y `Assets/Tests/PlayMode/CombatePlayTests.cs`

**Interfaces:**
- Consumes: `LineaEscrita`, `PitidoTexto` (pitidos con el hablante `"Guardia"`), `DirectorAudio.Pitido` y `Jugador.Sujeto`.
- Produces:
  - En `GestorJuego`: `public static bool MetaRevelada { get; }`, `public static float TiempoRevelada` (`Time.time` de la revelación) y `public static void RevelarMeta()`. Se olvida en `ReiniciarPartida`, pero sobrevive a `Recargar`.
  - En `Jugador`: `public bool Interrogar()` y `public LineaEscrita Interrogatorio { get; }`.
  - En `Guardia`: `public const string LineaSanta` (texto de la pista, en el tono del juego, por ejemplo hacia la base gris del norte pasando la valla) y `public const string LineaYaDijo = "Ya te dije todo."`.

- [ ] **Step 1: Pruebas que fallan:**
  - `Radar_SinInterrogar_NoMuestraMeta`: reemplaza la aserción de `NoPintaLaRuta_SoloLaMeta`.
  - `Interrogar_RevelaMeta_YQuedaMarcada`: tras terminar la línea, `MetaRevelada` es verdadero y el pixel de la meta tiene `Radar.ColorMeta`.
  - `Interrogar_SegundaVez_YaDijo`: no revela de nuevo.
  - `Interrogar_SuenaPitidos`.
  - `Interrogar_PausaElEscape`.
  - `MetaRevelada_SeOlvidaAlVolverAlTitulo`.
- [ ] **Step 2:** Ejecuta PlayMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa.
  - H con un sujeto consciente y no `Interrogado` inicia una `LineaEscrita("Guardia", LineaSanta)`. Mientras dura, `pausarEscape = true`. Al completarse, llama a `RevelarMeta()`. Con un sujeto ya interrogado, la línea es `LineaYaDijo`.
  - `Interfaz` dibuja la línea en mono sobre la cabeza del guardia (con `Camera.main.WorldToScreenPoint` convertido al lienzo virtual).
  - `Radar` dibuja la meta solo si `MetaRevelada`, con un pulso de 2 s desde `TiempoRevelada`.
- [ ] **Step 4:** Ejecuta PlayMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(combate): interrogatorio que revela a Santa en el radar`.

### Task 12: Taser recogido

**Files:**
- Modify: `Assets/Scripts/Juego/Jugador.cs`, `Assets/Scripts/Juego/Guardia.cs` (reusa `CrearRayo` para el rayo de Dorian si conviene), `Assets/Scripts/Juego/Interfaz.cs` (`DibujarHud`), `Assets/Scripts/Juego/FabricaPersonajes.cs` (taser visible en la mano de Dorian)
- Test: `Assets/Tests/PlayMode/CombatePlayTests.cs`

**Interfaces:**
- Consumes: `ArmaRecogida`, `ReglasCombate.AlcanceTaser/RuidoTaser`, `Controles.Disparar`, `Guardia.TieneTaser` y `DirectorAudio.ClipDisparo`.
- Produces: `Jugador.Taser` (`ArmaRecogida`), `public bool TomarTaser()` y `public bool DispararTaser()`. El HUD muestra `"TASER 1"` con tiro y `"TASER INUTILIZADO"` mientras dura el aviso.

- [ ] **Step 1: Pruebas que fallan:**
  - `TomarTaser_DeGuardiaCaido_UnaVez`: deja `TieneTaser` en falso y la segunda E sujeta el cuerpo.
  - `Disparar_DerribaAlPrimerGuardiaA6m_YQuedaInutil`.
  - `Disparar_FueraDeAlcance_GastaElTiroIgual`.
  - `Disparar_EmiteRuido6m`.
  - `SinTaser_VNoHaceNada`.
  - `TomarTaser_NoAcumula`: solo un tiro aunque haya otro guardia caído.
- [ ] **Step 2:** Ejecuta PlayMode. Esperado: FAIL.
- [ ] **Step 3:** Implementa el disparo con un `Physics.Raycast` desde el pecho de Dorian hacia su frente, con alcance de 6 m. El primer `Guardia` alcanzado llama a `Noquear()`. Usa el sonido `ClipDisparo` y un rayo visible de 0.1 s. El taser se pierde con la recarga de escena, porque es estado de instancia.
- [ ] **Step 4:** Ejecuta PlayMode. Esperado: todas pasan.
- [ ] **Step 5:** Commit `feat(combate): taser recogido de un solo tiro`.

### Task 13: Escena, documentación y verificación final

**Files:**
- Modify: `CLAUDE.md` (sección Estructura y la lista de documentos), `Assets/Scenes/Bosque.unity` (regenerada por `ConstructorNivel`), `Assets/Scripts/Juego/Interfaz.cs` (lista de controles en la pantalla de título o pausa, si existe)

- [ ] **Step 1:** Reconstruye la escena con `ConstructorNivel`. Comprueba que el `git diff` de la escena solo trae los cambios esperados.
- [ ] **Step 2:** Ejecuta `bash .superpowers/run-tests.sh EditMode` y `bash .superpowers/run-tests.sh PlayMode`. Esperado: `failed="0"` en ambos.
- [ ] **Step 3:** Recorrido manual en el editor, con capturas:
  - Radio con pitidos.
  - Fuentes en todas las pantallas.
  - Combo, bloqueo, sujetar, estrangular, matar, arrastrar a un arbusto, interrogar, ver la meta en el radar y disparar el taser.
  - Caída y despertar.
- [ ] **Step 4:** Actualiza `CLAUDE.md`:
  - Archivos nuevos: `PitidoTexto.cs`, `Poses.cs`, `Combate.cs` y `Assets/Art/Fuentes`.
  - Teclas de combate.
  - Enlaces al diseño y a este plan.
  - Actualiza también la lista de controles que muestre la interfaz.
- [ ] **Step 5:** Commit `docs: combate, poses, fuentes y pitidos en la guia del proyecto` y `git push`.
