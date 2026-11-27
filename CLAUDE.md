# Christmas Gear

Juego 3D corto de sigilo navideño (Unidad 3, Desarrollo de Videojuegos, UTEZ). Dorian, un duende sin entrenamiento, se infiltra en una corporación que secuestró a Santa. Inspirado en la forma de jugar de MGS1, sin copiar su contenido.

## Stack
- Unity 6000.6.0f1, URP 17.6, Input System (solo teclado), AI Navigation, Test Framework.
- Repo personal: `Axel-Solano-Castillo/Christmas-gear`.

## Documentos
- Concepto: `../concepto_juego_navideno_claude.md` (fuera del repo).
- Diseño de la entrega U3: `docs/superpowers/specs/2026-11-24-nivel-bosque-u3-design.md`.
- Plan: `docs/superpowers/plans/2026-11-24-nivel-bosque-jugable.md`.
- Arbustos automáticos, caja de regalo, taser y audio: diseño `docs/superpowers/specs/2026-11-24-arbustos-cajas-taser-audio-design.md` y plan `docs/superpowers/plans/2026-11-24-arbustos-cajas-taser-audio.md`.
- Radio con estaciones y retratos animados: diseño `docs/superpowers/specs/2026-11-24-radio-estaciones-retratos-design.md` y plan `docs/superpowers/plans/2026-11-24-radio-estaciones-retratos.md`.
- Combate cuerpo a cuerpo, personajes articulados, tipografías y pitidos de radio: diseño `docs/superpowers/specs/2026-11-24-combate-personajes-tipografia-pitidos-design.md` y plan `docs/superpowers/plans/2026-11-24-combate-personajes-tipografia-pitidos.md`.
- Misión de la fábrica (cinco etapas, cámaras tipo MGS1 y arsenal no letal): diseño `docs/superpowers/specs/2026-11-26-fabrica-navidad-mision-design.md` y plan `docs/superpowers/plans/2026-11-26-fabrica-navidad-mision.md`.

## Estructura
- `Assets/Scripts/Nucleo`: lógica pura y probada (visión, ruido, sospecha, estados del guardia, alerta global, movimiento relativo a la cámara, camuflaje de la caja de regalo en `Camuflaje.cs`, giro y detección de cámaras en `Vigilancia.cs`, carga del taser en `CargaTaser.cs`, audio sintetizado en `Sintetizador.cs`, tabla de pasos en `Pasos.cs`, llamada de radio con su dial en `LlamadaRadio.cs`, boca y parpadeo en `AnimacionRadio.cs`, pitidos del texto en `PitidoTexto.cs`, articulaciones, poses y secuencias en `Poses.cs`, y combo, bloqueo, sujeción, taser recogido y línea del interrogatorio en `Combate.cs`). La fábrica añade el arsenal no letal (`ArmaDatos.cs`, `Municion.cs`, `Disparo.cs`) y la FSM del gigante (`VidaJefe.cs`, `CerebroJefe.cs`).
- `Assets/Scripts/Juego`: componentes de escena (Jugador, Guardia, directores de alerta, cámara y audio, GestorJuego, Interfaz IMGUI, FabricaPersonajes, MontonRegalos, retratos pixelados de la radio en `Retratos.cs`). En la fábrica, `CamaraVigilancia.cs` dibuja el cono y avisa a `DirectorAlerta`, `DispositivoCamaras.cs` corta la señal con E, `DocumentoFabrica.cs` muestra notas ambientales y `SensorNieveAcceso.cs` + `PuertaAcceso.cs` forman el primer puzle del muelle. `DirectorAudio` vive en el objeto GestorJuego y se crea solo si falta. Las teclas están en `Controles.cs`. El combate vive en `Jugador.cs` (golpear, sujetar, arrastrar, estrangular, matar, interrogar y taser recogido) y `Guardia.cs` (recibir golpes, bloquear, caer, morir y descubrir cuerpos). `GestorJuego.MetaRevelada` decide si el radar muestra la meta. El arsenal se reparte en `RecolectableArma.cs`, `ArmaFabrica.cs`, `ProyectilFabrica.cs` y `CortinaHumo.cs`. El gigante es `JefeGigante.cs` con `AnimadorJefe.cs` y su propio modelo; `CompuertaEmergencia.cs`, `SalidaEmergencia.cs` y `CinematicaFinal.cs` cierran la misión con alarma general, panel y pantalla de fin.
- `Assets/Scripts/Nucleo/EtapasFabrica.cs` y `MisionFabrica.cs`: FSM pura de la misión de la fábrica (acceso, infiltración, almacén, jefe, escape y fin), con lector de acceso, alarma general y salida bloqueada. `ControlMisionFabrica.cs`, `DisparadorEtapaFabrica.cs` y `MetaFabrica.cs` son sus adaptadores en `Juego`.
- `Assets/Scripts/Editor/ConstructorNivel.cs`: arma `Assets/Scenes/Bosque.unity` desde código (menú Christmas Gear > Construir nivel del bosque). Para cambiar el nivel, edita este script y vuelve a construir: no edites la escena a mano.
- `Assets/Scripts/Editor/ConstructorFabrica.cs`: arma `Assets/Scenes/Fabrica.unity` y su NavMesh (menú Christmas Gear > Construir fábrica). Cinco sectores con pasillo central de 6 m y bahías laterales, once encuadres `ZonaCamara` por tramo (oblicuo cerrado de 55°, 11-12 m y FOV 50-52; cenital de 90° solo en el puzle de la nieve y en la pelea del gigante, con fusión de 0,4-0,5 s), patrullas, cinco `CamaraVigilancia` con punto de vista en el suelo y marca en el radar, un panel que las corta con E, documentos, montones de nieve y regalos, el lector del primer puzle con flechas y señal en el suelo, cinco armas recogibles, la arena del gigante y la reja con su panel de emergencia antes de ella; se edita aquí, nunca en la escena. Ambas escenas están en build settings y `GestorJuego.SiguienteEscena` enlaza bosque con fábrica.
- `Tools/Blender/generar_jefe.py`: genera de forma determinista el modelo propio del gigante (semilla 26011), sus cinco texturas de 128 px, el `.blend` editable y el FBX que importa el constructor. No es un guardia escalado: tiene silueta, materiales y pivotes propios (`Raiz`, `Torso`, `Cabeza`, hombros y piernas). Unity renombra la raíz importada con el nombre del asset, así que `JefeGigante.EnlazarPivotes` la usa como respaldo del pivote `Raiz`.
- Materiales generados en `Assets/Art/Materiales` y texturas pixeladas de 128 px en `Assets/Art/Texturas` (`Texturas.cs` las genera por código). Fuentes OFL en `Assets/Art/Fuentes` (Barlow Condensed para títulos, Share Tech Mono para HUD y radio).
- Personajes de piezas articuladas (cadera, rodilla, hombro, codo, torso, cabeza y raíz) armados en `FabricaPersonajes.cs` y animados por código con `AnimadorPiezas.cs`: ciclo de caminar más una capa de poses que se mezcla en 0.12 s. Cámara: `DirectorCamara.cs` (oblicuo alto que sigue a Dorian de cerca, funde entre encuadres y transparenta lo que tapa). Radar: `Radar.cs`, que marca como meta el último punto de `RutaGuia.cs`.

## Controles
WASD mover, Shift correr, C agacharse, Z arrastrarse, Q cobertura (o soltar al guardia sujeto), E acción y sujetar (mantener, tras soltarla una vez: estrangular), X golpe (sujetando: matar; cerca del gigante en su ventana: contraatacar), H interrogar, V disparar el arma seleccionada (o el taser si no hay munición), 1-5 elegir arma de juguete, F lanzar nieve, G caja, Esc pausa.

## Validar
- Pruebas: Test Runner (EditMode `ChristmasGear.Tests.EditMode`, PlayMode `ChristmasGear.Tests.PlayMode`), o por Unity MCP si está encendido.
- Con el editor cerrado: `Unity.exe -batchmode -projectPath <repo> -runTests -testPlatform EditMode`.
- El proyecto tiene la recarga de dominio desactivada al entrar en Play: todo estado estático se reinicia con `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`.
- Escena de la fábrica: menú `Christmas Gear > Construir fábrica`; reconstruye también `Fabrica_NavMesh.asset` y los materiales generados, e importa el FBX del gigante con texturas point.
- Modelo del gigante: desde la raíz, `& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python Tools\Blender\generar_jefe.py`. Regenera `.blend`, FBX y texturas sin intervención manual.
- Ejecutable: `Build/ChristmasGear.exe` (ignorado por git).
