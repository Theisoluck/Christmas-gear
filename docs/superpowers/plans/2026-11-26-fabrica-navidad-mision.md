# Plan: misión de infiltración en la fábrica navideña

Fecha: 2026-11-26. Diseño aprobado: `../specs/2026-11-26-fabrica-navidad-mision-design.md`.

Convención: tests RED antes de cada sistema; una fase no se cierra sin escena reconstruida, suites ejecutadas y evidencia guardada. Los cuatro fallos PlayMode preexistentes se reportan aparte, nunca como regresiones de esta misión.

## Fase 1. Esqueleto y recorrido (en curso)

Archivos nuevos:
- `Assets/Scripts/Nucleo/EtapasFabrica.cs`: enum de las seis etapas.
- `Assets/Scripts/Nucleo/MisionFabrica.cs`: FSM pura de etapas, almacén, jefe, alarma y salida.
- `Assets/Scripts/Juego/ControlMisionFabrica.cs`: adaptador de escena y evento de cambio.
- `Assets/Scripts/Juego/DisparadorEtapaFabrica.cs`: volumen que avanza la etapa al entrar Dorian.
- `Assets/Scripts/Editor/ConstructorFabrica.cs`: genera `Assets/Scenes/Fabrica.unity`, `Fabrica_NavMesh.asset` y registra ambas escenas en build settings.

Archivos modificados:
- `Assets/Scripts/Juego/GestorJuego.cs`: campo `SiguienteEscena` (vacío por defecto) y carga de escena desde `Fin` con reinicio de progreso.
- `Assets/Scripts/Juego/Interfaz.cs`: subtítulo de nivel configurable y línea de objetivo cuando hay misión de fábrica.
- `Assets/Scripts/Editor/ConstructorNivel.cs`: asigna `SiguienteEscena = "Fabrica"` para enlazar el bosque con la fábrica.

Pruebas:
- EditMode `MisionFabricaTests`: estado inicial, avance válido, avance con etapa incorrecta, apertura de almacén, derrota del jefe, alarma y bloqueo de salida, secuencia completa y reinicio.
- Verificación de recorrido: reconstruir escena, revisar que la NavMesh cubre los cinco sectores y que los cinco disparadores de etapa encadenan hasta `Completada`.

Cierre de fase: 131 tests EditMode previos + nuevos en verde, captura de los cinco sectores, consola sin errores nuevos.

## Fase 2. Sigilo y vigilancia

- `Nucleo/Vigilancia.cs` y `Juego/CamaraVigilancia.cs`: conos giratorios, confirmación de detección, aviso a `DirectorAlerta`, desactivación por panel.
- Guardias de patrulla en los cinco sectores con rutas y ángulos propios, escondites (cajas, estanterías, conductos) y coberturas.
- `Juego/DispositivoCamaras.cs` (panel que desactiva cámaras) y documentos de narración ambiental.
- Primer puzle: `Nucleo/MisionFabrica` con `AccesoAbierto`, `Juego/SensorNieveAcceso.cs` y `Juego/PuertaAcceso.cs`. Montones de nieve y regalos en el muelle; el lector se activa con `F` y abre la compuerta.
- Pruebas EditMode de `Vigilancia` y del bloqueo de avance sin lector; PlayMode de detección, pérdida, investigación y regreso a patrulla.

## Fase 3. Arsenal no letal

- `Tools/Blender/` con scripts deterministas y exportación FBX a `Assets/Art/Models/`.
- `Nucleo/ArmaDatos.cs`, `Nucleo/Municion.cs`, `Nucleo/Disparo.cs`; `Juego/ArmaFabrica.cs` y `Juego/ProyectilFabrica.cs`.
- Teclas `1`-`5` para seleccionar y `V` para usar; convive con el taser existente sin cambiar `ControlesTests`.
- Animaciones con `AnimadorPiezas`, efectos y sonidos con `Sintetizador`.
- Pruebas de munición, ruido, alcanzo y no letalidad de cada proyectil.

## Fase 4. Guardia gigante

- `Nucleo/CerebroJefe.cs`, `Nucleo/VidaJefe.cs`; `Juego/JefeGigante.cs` y `Juego/AnimadorJefe.cs`.
- Modelo propio en Blender con pivotes, animaciones de locomoción, ataque, impacto y derrota.
- Arena con obstáculos, patrones de ataque y ventana de contraataque.
- Pruebas de fases, ventanas, daño y derrota; verificación de que el combate es superable.

## Fase 5. Escape y cierre

- Alarma general al derrotar al jefe, bloqueo de puertas, ruta alternativa de escape y cinemática con control recuperado.
- Música de infiltración y combate con fundidos en `DirectorAudio`.
- Suite completa, capturas de los cinco sectores, build `Build/ChristmasGear.exe` y commit selectivo sin push.

## Verificación

- EditMode: `Unity.exe -batchmode -projectPath <repo> -runTests -testPlatform EditMode -logFile <log>` (editor cerrado).
- PlayMode: igual con `-testPlatform PlayMode`.
- Escena: menú `Christmas Gear > Construir fábrica`; revisar `Fabrica.unity` y `Fabrica_NavMesh.asset` generados, sin edición manual.
- Git: commits Conventional Commits con identidad personal, sin atribución a Claude, sin push sin autorización.

## Decisiones de alcance ya tomadas

- Cámaras fijas tipo MGS1 solo en la fábrica; el bosque conserva la suya.
- Proyectiles exclusivamente de juguete no letal; sin armas reales.
- El jefe no reutiliza el modelo ni el animador del guardia actual.
- El trabajo local previo quedó en `e7ffcab`, `d867e41` y `f19c643`.
