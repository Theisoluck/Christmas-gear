# Plan: misión de infiltración en la fábrica navideña

Fecha: 2026-11-26. Diseño aprobado: `../specs/2026-11-26-fabrica-navidad-mision-design.md`.

Convención: tests RED antes de cada sistema; una fase no se cierra sin escena reconstruida, suites ejecutadas y evidencia guardada. Los fallos PlayMode preexistentes se reportan aparte, nunca como regresiones de esta misión.

Estado al cierre: fases 1 a 5 implementadas y publicadas en `origin/feat/nivel-bosque`. `d44f6ad` cubre 1 y 2; `0be8c67`, `d0f69a4`, `22af743`, `4020529` y `44951d9` cubren el resto; `d41acf0`, `e604377` y `bdbe0c2` añaden el rediseño del recorrido, de los encuadres y su documentación. El cierre con cámaras fijas tipo MGS1 se publica en el último commit de esta rama.

## Fase 1. Esqueleto y recorrido (cerrada)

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

Cierre de fase: escena construida en `89d9513`, cinco sectores y NavMesh verificados, consola sin errores nuevos. A petición de Axel se probaron primero cinco encuadres cenitales fijos (inclinación 65°, altura 24-30 m, FOV 65°) y después once tramos oblicuos con fundido. El 27/11 Axel pidió aplicar MGS1 sin mezclar: 27 zonas con encuadres bajos y corte seco al cruzar cada límite invisible. Axel precisó después que solo se vea un pasillo o cuarto a la vez: cada estancia tiene una capa de render propia (8-20) y la cámara limita su máscara a esa capa, más la capa 0 de proyectiles y la 31 de Dorian. Por último pidió que las cámaras de seguridad se vean, que al entrar en un cuarto se use tercera persona y que se pueda pasar pegado a la cámara sin ser detectado: las bahías y la arena pasan a `ModoCamara.Sigue`, las cinco `CamaraVigilancia` llevan cuerpo giratorio visible y cada una tiene un punto ciego de 1,2 m. Los 14 pasillos siguen con encuadre fijo y corte seco. No quedan vistas cenitales ni fundidos en la fábrica.

## Fase 2. Sigilo y vigilancia (cerrada)

- `Nucleo/Vigilancia.cs` y `Juego/CamaraVigilancia.cs`: conos giratorios, confirmación de detección, aviso a `DirectorAlerta`, desactivación por panel.
- Guardias de patrulla en los cinco sectores con rutas y ángulos propios, escondites (cajas, estanterías, conductos) y coberturas.
- `Juego/DispositivoCamaras.cs` (panel que desactiva cámaras) y documentos de narración ambiental.
- Primer puzle: `Nucleo/MisionFabrica` con `AccesoAbierto`, `Juego/SensorNieveAcceso.cs` y `Juego/PuertaAcceso.cs`. Montones de nieve y regalos en el muelle; el lector se activa con `F` y abre la compuerta.
- Pruebas EditMode de `Vigilancia` y del bloqueo de avance sin lector; PlayMode de detección, pérdida, investigación y regreso a patrulla.

## Fase 3. Arsenal no letal (cerrada)

- `Tools/Blender/` con scripts deterministas y exportación FBX a `Assets/Art/Models/`.
- `Nucleo/ArmaDatos.cs`, `Nucleo/Municion.cs`, `Nucleo/Disparo.cs`; `Juego/ArmaFabrica.cs` y `Juego/ProyectilFabrica.cs`.
- Teclas `1`-`5` para seleccionar y `V` para usar; convive con el taser existente sin cambiar `ControlesTests`.
- Animaciones con `AnimadorPiezas`, efectos y sonidos con `Sintetizador`.
- Pruebas de munición, ruido, alcanzo y no letalidad de cada proyectil.
- Cierre: cinco armas recogibles en el almacén (`Espuma`, `Nieve`, `Rifle`, `Humo`, `Senuelo`). V usa el arma seleccionada si tiene munición y cae al taser si no; las teclas son `<Keyboard>/1` a `/5` (el Input System no acepta `digit1`). `ControlesTests` sigue intacto. `Sintetizador` añade los cinco efectos propios.

## Fase 4. Guardia gigante (cerrada)

- `Nucleo/CerebroJefe.cs`, `Nucleo/VidaJefe.cs`; `Juego/JefeGigante.cs` y `Juego/AnimadorJefe.cs`.
- Modelo propio en Blender con pivotes, animaciones de locomoción, ataque, impacto y derrota.
- Arena con obstáculos, patrones de ataque y ventana de contraataque.
- Pruebas de fases, ventanas, daño y derrota; verificación de que el combate es superable.
- Cierre: `Tools/Blender/generar_jefe.py` exporta `.blend`, FBX y cinco texturas de 128 px. La arena tiene cobertura y dos guardias de patrulla. Seis contraataques con ventana; los impactos de juguete llenan la postura. `JefeGigante` avisa a `ControlMisionFabrica.DerrotarJefe()` al caer.

## Fase 5. Escape y cierre (cerrada)

- Alarma general al derrotar al jefe, bloqueo de puertas, ruta alternativa de escape y cinemática con control recuperado.
- Música de infiltración y combate con fundidos en `DirectorAudio`.
- Alarma general al derrotar al gigante: `DirectorAlerta.Disparar` entra en búsqueda, `MisionFabrica` bloquea la salida y la reja de la z=180 se cierra. El panel está en z=176, antes de la reja, para que Dorian pueda abrirla; luego la meta en z=222 dispara `CinematicaFinal`, recupera el control y entrega la pantalla de fin.
- `DirectorAudio` funde entre música de infiltración y de combate; el escape vuelve al suspenso de alerta. `Build/ChristmasGear.exe` se regeneró el 27/11 con la escena y los encuadres actuales (`BUILD_JUEGO resultado=Succeeded errores=0`).

## Verificación

- EditMode: `Unity.exe -batchmode -projectPath <repo> -runTests -testPlatform EditMode -logFile <log>` (editor cerrado).
- PlayMode: igual con `-testPlatform PlayMode`.
- Escena: menú `Christmas Gear > Construir fábrica`; revisar `Fabrica.unity` y `Fabrica_NavMesh.asset` generados, sin edición manual.
- Git: commits Conventional Commits con identidad personal, sin atribución a Claude. Push a `feat/nivel-bosque` autorizado por Axel el 27/11.

### Resultados de la verificación final

- Lógica pura (harness dotnet, `cg-fsm-tests`): `TOTAL=49 PASADOS=49 FALLIDOS=0` (misiones, vigilancia, armas, jefe y audio).
- Presupuesto: la medición del rediseño anterior fue 522 GameObjects / 1200, 376 renderers / 900 y 15 luces / 16. El cierre MGS1 añade 16 volúmenes de cámara (de 11 a 27), sin renderers ni luces nuevos: 538 GameObjects.
- EditMode completo en copia temporal: `RUN_FINISHED passed=174 failed=0 skipped=0` (incluye la tecla de la ruleta y el test de muros y obstáculos del radar).
- Escena reconstruida en copia temporal: `EXIT=0`, sin `error CS`. Verificación tras el rediseño de cámara: 5 armas, 5 cámaras de seguridad con aro en el suelo y cono en el radar (reubicadas dentro del pasillo de 6 m), 5 guardias, 27 zonas de encuadre (14 pasillos fijos a 5,2 m con FOV 45 y corte seco, 13 habitaciones en tercera persona) con 13 capas de render por estancia y máscara por cámara, 5 cámaras de seguridad visibles con punto ciego, 24 muros de pasillo en `x=±3`, 2 montones de nieve (el principal en `(0, 27)`, frente al lector de `(0, 34.5)`), lector de 2,4 x 2,6 m, ruta guía de 11 puntos por el centro, 1 jefe con 7/7 pivotes enlazados (Unity renombra la raíz del FBX y `EnlazarPivotes` la usa como respaldo de `Raiz`), reja en z=180 creada después de hornear la NavMesh y panel en z=176 enlazado. Los nueve destinos comprobados (muelle, línea, dos bahías del almacén, panel de cámaras, arena, panel de emergencia y salida) devuelven `PathComplete`. La escena y la NavMesh resultantes se copiaron al repo.
- PlayMode en el mismo harness batchmode: línea base `d44f6ad` = 106 pasados / 5 fallos; cierre del HUD y el radar = 114 pasados / 5 fallos. Los 5 fallos son idénticos y preexistentes (`Arrastrar_Cuerpo_SigueADorianA0_9`, `CincoGolpes_Encierran`, `GolpeEnElHueco_Entra`, `CuerpoSeDoblaConLaRodilla`, `Preso_TieneCuerpoContinuo_YPoseAbatido`). Pasan los cinco tests nuevos de `FabricaPlayTests`, `Camara_CortaEnSecoAlCambiarDePasillo`, `Camara_SigueEnTerceraPersonaDentroDeUnCuarto`, `PuntoCiego_SoloCubreLaZonaPegadaALaCamara`, `MurosYObstaculos_SeDistinguenConBorde` y los tests de cámara anteriores. El fallo de arrastre se debe al `Time.deltaTime` minúsculo del batchmode: `Mover` no se modificó y falla igual en la línea base.
- Build regenerado tras el cierre: `BUILD_JUEGO resultado=Succeeded errores=0 advertencias=11 bytes=111802371`. El ejecutable se copió a `Build/ChristmasGear.exe` y `Build/ChristmasGear_Data`; escena y NavMesh ya estaban sincronizadas desde la reconstrucción previa.
- El editor de Unity original sigue abierto; las verificaciones se hicieron siempre en copias temporales bajo `C:\Users\theis\AppData\Local\Temp\opencode\`, sin dos instancias sobre el mismo proyecto.

### Cierre del 29/11

- Sin cambios de código: EditMode `testcasecount=174 passed=174 failed=0`; PlayMode `testcasecount=119 passed=114 failed=5`, con las cinco fallas ya documentadas y sin regresiones nuevas.
- `CONSTRUIR_FABRICA resultado=OK` en copia temporal, sin `error CS`. La NavMesh regenerada es idéntica a la versionada. La escena no se copió de vuelta: Unity renumera los `fileID` en cada reconstrucción y el constructor no cambió.
- `BUILD_JUEGO resultado=Succeeded errores=0 advertencias=2 bytes=111802367`. `Build/ChristmasGear_Data` quedó actualizado; el ejecutable y las DLL no cambiaron de bytes.

## Decisiones de alcance ya tomadas

- Cámaras fijas tipo MGS1 solo en la fábrica; el bosque conserva la suya.
- A petición de Axel, recorrido de pasillo central de 6 m con bahías laterales y salas más pequeñas; cada cámara de seguridad tiene un punto de vista en el suelo y su cono en el radar; el puzle de la nieve se guía con flechas, señal `F` en el suelo y aviso en HUD.
- Pedido el 27/11: encuadre tipo MGS1 sin mezclar con el sistema anterior. Aprobado por Axel con pasillo de 6 m: 27 zonas bajas, fijas en los pasillos y en tercera persona en los cuartos, con corte seco al cambiar de tramo y sin vistas cenitales. Después pidió que solo se viera una estancia a la vez, que las cámaras de seguridad se vieran y giraran, y que se pudiera pasar pegado a ellas sin ser detectado; también que el radar definiera muros y obstáculos. Por último pidió siluetas en vez de texto de postura, una ruleta del arsenal al mantener Tab (aprobada por Axel) y un ojo que cambie al correr, exponerse o esconderse. Investigación: manual de Konami (modos Overhead, Corner View y First Person) y análisis de cámara fija de MGS1; no se copiaron recursos de la franquicia.
- Proyectiles exclusivamente de juguete no letal; sin armas reales.
- El jefe no reutiliza el modelo ni el animador del guardia actual.
- El trabajo local previo quedó en `e7ffcab`, `d867e41` y `f19c643`.
