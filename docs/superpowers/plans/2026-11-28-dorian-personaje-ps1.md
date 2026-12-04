# Plan de implementación: Dorian con uniforme táctico, personaje PS1 con esqueleto Humanoid

> **Para el agente que ejecuta (OpenCode u otro):** este documento es autocontenido. Ejecuta las tareas en orden, una por una, marcando cada casilla (`- [ ]` a `- [x]`) al terminarla. Cada tarea cierra con sus pruebas pasando y un commit. No avances si las pruebas de la tarea fallan. Las tareas marcadas **[PUERTA AXEL]** se detienen hasta que Axel apruebe los renders. Lo que no decide este plan lo decides tú con criterio, dentro de las restricciones globales.

**Objetivo:** producir el asset jugable de Dorian (modelo low-poly PS1, esqueleto Humanoid, texturas, materiales URP y 31 clips de animación en el sitio) generado por scripts de Blender, e importado y validado dentro de Christmas Gear.

**Arquitectura:** un paquete de scripts Python en `Tools/Blender/dorian/` construye todo de forma determinista en Blender 5.2 en modo segundo plano, etapa por etapa, con checkpoints `.blend`. Un script de pruebas headless valida cada etapa. La exportación genera un FBX de modelo y un FBX por clip en `Assets/Character/`. En Unity, un `AssetPostprocessor` aplica Humanoid, bucles, filtro Point y materiales URP, y pruebas EditMode lo validan.

**Stack:** Blender 5.2.2 LTS (Python 3.13, bmesh, numpy incluido), exportador FBX incluido, Unity 6000.6.0f1, URP 17.6, NUnit (Unity Test Framework).

**Spec:** `docs/superpowers/specs/2026-11-28-dorian-personaje-ps1-design.md`. Léela completa antes de la Tarea 1. Si este plan y la spec chocan, manda la spec y se avisa a Axel.

---

## 0. Contexto que necesitas

### 0.1 El proyecto

- Repo: `C:\Users\theis\Desktop\UTEZ\Desarrollo de videojuegos\U3\Christmas gear` (remoto `Axel-Solano-Castillo/Christmas-gear`, rama de trabajo `feat/nivel-bosque`). Todas las rutas de este plan son relativas a esa raíz salvo que digan otra cosa.
- Lee `CLAUDE.md` de la raíz: describe el juego, la estructura y cómo validar.
- Christmas Gear es un juego de sigilo navideño inspirado en la forma de jugar de MGS1. Dorian es el protagonista, un duende. Hoy es un conjunto de primitivas animadas por código (`Assets/Scripts/Juego/FabricaPersonajes.cs`, `AnimadorPiezas.cs`). **No toques esos archivos ni `Jugador.cs`**: conectar el nuevo modelo al juego es otra tarea.
- Precedente a imitar: `Tools/Blender/generar_jefe.py` genera el modelo del jefe por script, con texturas de 128 px y exportación FBX. Revisa su estilo (nombres en español, `RAIZ = Path(__file__).resolve().parents[2]`).

### 0.2 Rutas y comandos

```powershell
$BLENDER = "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
$UNITY   = "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe"
```

- Generar hasta una etapa: `& $BLENDER -b --python Tools\Blender\dorian\generar_dorian.py -- --hasta <etapa>`
- Probar una etapa: `& $BLENDER -b Tools\Blender\Dorian.blend --python-exit-code 1 --python Tools\Blender\dorian\pruebas.py -- --etapa <etapa>` (código de salida 0 = todo pasa).
- Etapas, en orden: `proporciones`, `modelo`, `texturas`, `rig`, `basicas`, `sigilo`, `arrastre`, `cobertura`, `adicionales`, `exportar`. `--etapa X` ejecuta las pruebas de X y de todas las anteriores.
- Unity con el editor cerrado: `& $UNITY -batchmode -projectPath . -executeMethod ChristmasGear.Editor.ImportadorDorian.ReimportarTodo -quit -logFile Logs\dorian_import.log`
- Pruebas EditMode de Unity: `& $UNITY -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs\editmode.xml -logFile Logs\editmode.log` (sin `-quit`). Pasa si el XML reporta `failed="0"`.
- Si el editor de Unity está abierto, el batchmode falla por el bloqueo del proyecto. Pide a Axel que lo cierre o usa el Unity MCP del proyecto (`com.coplaydev.unity-mcp`) si tu herramienta lo tiene conectado.

### 0.3 Reglas de trabajo (obligatorias)

- Todo en español: código (nombres propios), comentarios, documentos y mensajes. Sin emojis en ningún lado. En documentos, sin guiones largos (—) ni punto y coma.
- Git: identidad la que ya tenga el repo (no la cambies). Ningún commit, comentario ni archivo menciona a una IA como autora o coautora (nada de `Co-Authored-By`, "Generated with", etc.).
- Mensajes de commit en el formato que ya usa el repo: `tipo(scope): descripción` (por ejemplo `feat(dorian): modelo low-poly final`). Tipos: feat, fix, refactor, docs, test, chore, build.
- `git add` solo con las rutas de cada tarea. **Nunca `git add -A` ni `git add .`**: Axel tiene `.mat` modificados sin commit en `Assets/Art/Materiales` que no deben entrar.
- Push al final de cada tarea a `feat/nivel-bosque` (`git push`). Nunca force push, nunca reescribir historial publicado, nunca borrar ramas.
- No sobrescribas archivos que no crea este plan. `C:\Users\theis\Desktop\UTEZ\Desarrollo de videojuegos\Modelado\elfo_snape.blend` queda intacto.
- Nada de descargas de modelos, generadores 3D por IA (Tripo, TripoSR, Hunyuan3D, Stable Fast 3D, TRELLIS, Rodin) ni assets de terceros. Todo se construye por código.
- No ejecutes scripts descargados sin leer su código antes.
- Instalar software o MCP de terceros requiere autorización explícita de Axel (Tarea 1).
- Si una prueba falla, busca la causa. No relajes umbrales ni desactives pruebas para que pase. Si un umbral de este plan resulta imposible, detente y explícale a Axel por qué, con datos.

### 0.4 Notas de API de Blender 5.2 que suelen romper scripts

- Acciones con slots (desde 4.4): en 5.x no existe `action.fcurves`. Para leer o editar curvas usa `bpy_extras.anim_utils.action_get_channelbag_for_slot(action, slot).fcurves`. `pose_bone.keyframe_insert(...)` sigue funcionando y crea acción y slot si faltan.
- Para asignar una acción: `arm.animation_data.action = accion` y, si la acción tiene un solo slot, Blender lo asigna solo. Comprueba `arm.animation_data.action_slot` tras asignar.
- Antes de usar cualquier operador o parámetro del que no estés seguro, compruébalo en el propio Blender con `blender -b --python-expr "import bpy; help(bpy.ops.nla.bake)"`. No confíes en documentación de versiones 2.x o 3.x.
- `bpy.ops.*` en modo segundo plano necesita contexto: usa `bpy.context.temp_override(...)` o APIs de datos (bmesh, `obj.data`) siempre que puedas.
- Guardar: `bpy.context.preferences.filepaths.save_version = 0` antes de `save_as_mainfile` para no crear `.blend1`.

---

## Restricciones globales

Todas las tareas las cumplen aunque no las repitan.

- Altura de Dorian: **1,40 m** del suelo a la parte superior del cabello, sin contar las orejas (tolerancia ±0,02 m). Las puntas de las orejas pueden sobresalir hasta 1,46 m.
- Presupuesto: **800 a 1300 triángulos** en total, objetivo 1000. Reparto orientativo: `Dorian_Cabeza` 300, `Dorian_Cuerpo` 450, `Dorian_Equipo` 150, `Dorian_Botas` 100.
- Sombreado plano en todas las caras (`use_smooth = False`), facetas visibles. Sin modificadores de subdivisión ni suavizado.
- Orientación en Blender: Dorian mira hacia **-Y**, arriba +Z, origen en el suelo bajo la cadera.
- Pose de reposo: **T-pose** (brazos horizontales, palmas hacia abajo, piernas rectas y paralelas), para que Unity Humanoid cree el avatar sin forzar la pose.
- Unidades: métrico, escala 1,0. Escena a **30 fps** (`fps = 30`, `fps_base = 1.0`).
- Texturas: 128x128 para cuerpo, cabeza y equipo, 64x64 para botas. PNG RGB. Interpolación "Closest" en Blender, filtro Point sin mipmaps ni compresión en Unity.
- Materiales: un material por malla. En Blender, Principled BSDF con solo Base Color conectado a la textura, Roughness 1, Metallic 0, Specular 0. En Unity, `Universal Render Pipeline/Simple Lit`.
- Sin mapas normales, rugosidad, metal ni PBR.
- Animaciones en el sitio: el hueso `Root` nunca se anima.
- Nombres: objetos `Dorian_*`, acciones `Dorian_<Clip>`, materiales `M_Dorian_<Parte>`, texturas `T_Dorian_<Parte>.png`, FBX `Dorian.fbx` y `Dorian@<Clip>.fbx`.
- Contenido: original. Nada que recuerde la cara, el traje azul, la bandana larga o el equipo de Solid Snake. Sin armas de fuego ni hojas.

## Review Focus

Fallos que la spec implica y que una revisión debe vigilar. Cada uno tiene su prueba en la tarea indicada.

1. **Orden de importación en Unity:** si un `Dorian@X.fbx` se importa antes que `Dorian.fbx`, el clip queda sin avatar o como Generic. Se espera que `ReimportarTodo` importe primero el modelo y que cada clip copie su avatar. Prueba `ClipsCopianElAvatarDelModelo` (Tarea 12).
2. **Espejo en Unity:** `CrawlSideways` y `CoverSidestep` se reflejan con Mirror. Si el esqueleto en reposo no es simétrico, el reflejo se tuerce. Prueba `test_esqueleto_simetrico` (Tarea 5).
3. **Saltos en el bucle:** un ciclo cuyo primer y último fotograma no coinciden hace un tirón en cada vuelta. Prueba `test_bucles_cierran` (Tarea 6, aplicada a todos los grupos).
4. **Escala frente a los guardias:** un error de escala FBX (x100 o x0,01) solo se ve en Unity. Prueba `ModeloMide140` (Tarea 12).
5. **Colapso en articulaciones extremas:** codos, rodillas y hombros que se aplastan al doblarse mucho, sobre todo en el arrastre. Prueba `test_deformacion_conserva_volumen` (Tarea 5).

---

## Valores compartidos

Todo vive en `Tools/Blender/dorian/comun.py`. Las demás piezas los importan desde ahí y no los duplican.

### Paleta (RGB 0-255, base y sombra)

| Zona | Base | Sombra | Uso |
|---|---|---|---|
| `TRAJE` | (62, 74, 44) | (44, 53, 31) | traje verde oliva oscuro |
| `PANEL` | (76, 89, 55) | (55, 65, 40) | paneles y refuerzos del traje |
| `CUERO` | (92, 62, 38) | (66, 44, 27) | arnés, cinturón, bolsas, funda, guantes |
| `LATON` | (176, 141, 66) | (128, 100, 44) | hebillas, broches, antena de la radio |
| `PIEL` | (226, 186, 152) | (188, 148, 118) | cara, orejas, dedos |
| `PELO` | (196, 200, 206) | (146, 150, 158) | cabello plateado |
| `BANDA` | (122, 30, 34) | (88, 20, 24) | banda de la frente y sus colas |
| `SUELA` | (40, 36, 34) | (26, 24, 22) | suela de las botas |
| `OJO` | (30, 34, 40) | (30, 34, 40) | pupila y cejas (detalle de cara) |
| `RADIO` | (58, 60, 58) | (40, 42, 40) | carcasa de la radio |

### Esqueleto en reposo (T-pose, metros, X izquierda positiva del personaje = +X)

Cabeza y cola de cada hueso de deformación. Los de la izquierda (`Left*`) van en +X, los `Right*` son el espejo en -X. Ajustes de hasta ±0,02 m están permitidos si el modelo lo pide, siempre que se mantenga la simetría.

| Hueso | Padre | Cabeza (x, y, z) | Cola (x, y, z) |
|---|---|---|---|
| `Root` | ninguno | (0, 0, 0) | (0, 0, 0,15) |
| `Hips` | `Root` | (0, 0, 0,74) | (0, 0, 0,82) |
| `Spine` | `Hips` | (0, 0, 0,82) | (0, 0, 0,92) |
| `Chest` | `Spine` | (0, 0, 0,92) | (0, 0, 1,02) |
| `UpperChest` | `Chest` | (0, 0, 1,02) | (0, 0, 1,10) |
| `Neck` | `UpperChest` | (0, 0, 1,12) | (0, 0, 1,17) |
| `Head` | `Neck` | (0, 0, 1,17) | (0, 0, 1,40) |
| `LeftShoulder` | `UpperChest` | (0,04, 0, 1,09) | (0,16, 0, 1,10) |
| `LeftUpperArm` | `LeftShoulder` | (0,16, 0, 1,10) | (0,40, 0, 1,10) |
| `LeftLowerArm` | `LeftUpperArm` | (0,40, 0, 1,10) | (0,62, 0, 1,10) |
| `LeftHand` | `LeftLowerArm` | (0,62, 0, 1,10) | (0,70, 0, 1,10) |
| `LeftThumbProximal` | `LeftHand` | (0,64, -0,03, 1,09) | (0,67, -0,05, 1,09) |
| `LeftThumbIntermediate` | `LeftThumbProximal` | (0,67, -0,05, 1,09) | (0,69, -0,06, 1,09) |
| `LeftThumbDistal` | `LeftThumbIntermediate` | (0,69, -0,06, 1,09) | (0,71, -0,07, 1,09) |
| `LeftIndexProximal` | `LeftHand` | (0,70, -0,02, 1,10) | (0,73, -0,02, 1,10) |
| `LeftIndexIntermediate` | `LeftIndexProximal` | (0,73, -0,02, 1,10) | (0,75, -0,02, 1,10) |
| `LeftIndexDistal` | `LeftIndexIntermediate` | (0,75, -0,02, 1,10) | (0,77, -0,02, 1,10) |
| `LeftMiddleProximal` | `LeftHand` | (0,70, 0,01, 1,10) | (0,73, 0,01, 1,10) |
| `LeftMiddleIntermediate` | `LeftMiddleProximal` | (0,73, 0,01, 1,10) | (0,75, 0,01, 1,10) |
| `LeftMiddleDistal` | `LeftMiddleIntermediate` | (0,75, 0,01, 1,10) | (0,77, 0,01, 1,10) |
| `LeftUpperLeg` | `Hips` | (0,09, 0, 0,72) | (0,09, 0, 0,40) |
| `LeftLowerLeg` | `LeftUpperLeg` | (0,09, 0, 0,40) | (0,09, 0,01, 0,08) |
| `LeftFoot` | `LeftLowerLeg` | (0,09, 0,01, 0,08) | (0,09, -0,10, 0,03) |
| `LeftToes` | `LeftFoot` | (0,09, -0,10, 0,03) | (0,09, -0,15, 0,03) |
| `LeftEar` | `Head` | (0,08, 0,01, 1,30) | (0,17, 0,06, 1,38) |
| `BandTail` | `Head` | (0, 0,10, 1,32) | (0, 0,20, 1,26) |

- `LeftMiddle*` mueve el bloque de medio, anular y meñique.
- `LeftEar`, `RightEar` y `BandTail` deforman, pero Unity no los mapea. Es correcto.
- La rodilla lleva una ligera flexión hacia adelante en reposo (la cola de `LeftLowerLeg` está en y = 0,01) para que el IK sepa hacia dónde doblar. El codo igual: en reposo la cabeza de `LeftLowerArm` se retrasa 0,005 m en +Y para que el IK del brazo doble hacia atrás. Documéntalo en el código.
- Roll de huesos: el eje X local de todos los huesos de brazos y piernas apunta en la misma dirección global en ambos lados, calculado con `bone.align_roll`, para que el espejo funcione. Lo verifica `test_esqueleto_simetrico`.

### Controles solo de Blender (no deforman, no se exportan)

| Control | Padre | Posición inicial | Uso |
|---|---|---|---|
| `IK_LeftFoot` | `Root` | bajo el tobillo, en (0,09, 0,01, 0,08) | objetivo IK de la pierna y rotación del pie |
| `IK_LeftHand` | `Root` | en la muñeca, (0,62, 0, 1,10) | objetivo IK del brazo y rotación de la mano |
| `Pole_LeftKnee` | `Root` | (0,09, -0,50, 0,40) | polo de la rodilla, adelante |
| `Pole_LeftElbow` | `Root` | (0,40, 0,50, 1,10) | polo del codo, atrás |
| `Ctrl_Hips` | `Root` | (0, 0, 0,74) | mueve la cadera (todo el cuerpo superior la sigue) |

Y sus espejos `Right*`. Restricciones:
- `LeftLowerLeg`: IK con `chain_count = 2`, target `IK_LeftFoot`, pole `Pole_LeftKnee`. `LeftFoot`: Copy Rotation de `IK_LeftFoot` en espacio mundo. Influencia de piernas siempre 1.
- `LeftLowerArm`: IK con `chain_count = 2`, target `IK_LeftHand`, pole `Pole_LeftElbow`. `LeftHand`: Copy Rotation de `IK_LeftHand`. Influencia controlada por la propiedad personalizada `ik_brazos` del armature (0 = brazos en FK, 1 = brazos en IK), con drivers en ambas restricciones. Se anima por clip.
- `Hips`: Copy Location y Copy Rotation de `Ctrl_Hips`.
- Todos los controles: `use_deform = False`, en una colección de huesos `Controles`. Los de deformación en `Deformacion`.

### Clips

`avance` es lo que recorrería el personaje en un ciclo si se moviera. Las pruebas de patinaje simulan ese desplazamiento: durante cada contacto, la posición del pie o la mano, sumada al avance acumulado, debe quedarse quieta. `frames` incluye el primero y el último (en bucles, el último repite al primero). Fórmula de los ciclos: `frames = round(FPS * avance / velocidad) + 1`.

| # | Clip | Frames | Bucle | Velocidad (m/s) | Avance por ciclo (m) | Eje | Contactos |
|---|---|---|---|---|---|---|---|
| 1 | Idle | 61 | Sí | | | | pies |
| 2 | Walk | 21 | Sí | 2,4 | 1,60 (2 pasos de 0,80) | -Y | pies |
| 3 | Run | 16 | Sí | 4,8 | 2,40 (2 zancadas de 1,20) | -Y | pies |
| 4 | WalkBackward | 26 | Sí | 1,2 | 1,00 (2 pasos de 0,50) | +Y | pies |
| 5 | TurnLeft | 25 | Sí | | | | pies |
| 6 | TurnRight | 25 | Sí | | | | pies |
| 7 | StartMove | 12 | No | | | | |
| 8 | StopMove | 14 | No | | | | |
| 9 | CrouchIdle | 61 | Sí | | | | pies |
| 10 | CrouchWalk | 22 | Sí | 1,3 | 0,90 (2 pasos de 0,45) | -Y | pies |
| 11 | CrouchTurn | 25 | Sí | | | | pies |
| 12 | StandToCrouch | 10 | No | | | | pies |
| 13 | CrouchToStand | 12 | No | | | | pies |
| 14 | CrouchToProne | 20 | No | | | | |
| 15 | ProneIdle | 61 | Sí | | | | manos y pies |
| 16 | CrawlForward | 48 | Sí | 0,7 | 1,10 (2 tirones de 0,55) | -Y | manos y pies |
| 17 | CrawlBackward | 40 | Sí | 0,7 | 0,90 (2 empujes de 0,45) | +Y | manos y pies |
| 18 | CrawlSideways | 27 | Sí | 0,7 | 0,60 (2 desplazamientos de 0,30) | +X (izquierda) | manos y pies |
| 19 | ProneTurn | 31 | Sí | | | | |
| 20 | ProneToCrouch | 20 | No | | | | |
| 21 | Jump | 10 | No | | | | |
| 22 | Land | 10 | No | | | | |
| 23 | Fall | 21 | Sí | | | | |
| 24 | Dodge | 16 | No | | | | |
| 25 | TakeDamage | 12 | No | | | | |
| 26 | Death | 36 | No | | | | |
| 27 | GetUp | 30 | No | | | | |
| 28 | CoverEnter | 10 | No | | | | |
| 29 | CoverIdle | 61 | Sí | | | | pies |
| 30 | CoverSidestep | 25 | Sí | 1,0 | 0,80 (2 pasos de 0,40) | +X (izquierda) | pies |
| 31 | CoverPeek | 24 | No | | | | |

Se aceptan cambios en los frames de los clips sin velocidad si mejoran la animación, entre 0,5 y 2 veces el valor de la tabla. Los ciclos con velocidad no cambian: su duración sale de la fórmula.

Estados de inicio y fin (para que los clips encadenen):
- Pose de pie neutra `POSE_PIE`: la del primer fotograma de `Idle`. La usan como inicio o fin `StartMove`, `StopMove`, `StandToCrouch` (inicio), `CrouchToStand` (fin), `Land` (fin), `Dodge` (fin), `TakeDamage` (inicio y fin), `Death` (inicio), `GetUp` (fin) y `CoverEnter` (inicio).
- Pose agachada `POSE_AGACHADO`: primer fotograma de `CrouchIdle`. La usan `StandToCrouch` (fin), `CrouchToStand` (inicio), `CrouchToProne` (inicio) y `ProneToCrouch` (fin).
- Pose tumbada `POSE_TUMBADO`: primer fotograma de `ProneIdle`, boca abajo, cadera sobre `Root`, cabeza unos 0,6 m hacia -Y, codos apoyados. La usan `CrouchToProne` (fin) y `ProneToCrouch` (inicio).
- Pose de cobertura `POSE_PARED`: primer fotograma de `CoverIdle`, de espaldas a una pared imaginaria en y = +0,18 (detrás del personaje), con la espalda y la nuca casi tocándola, brazos abiertos con las palmas contra la pared. La usan `CoverEnter` (fin) y `CoverPeek` (inicio y fin).
- `Jump` empieza en `POSE_PIE` y termina en el primer fotograma de `Fall`. `Land` empieza en el último fotograma de `Fall`.
- `GetUp` empieza exactamente en el último fotograma de `Death`.

Dirección del cuerpo en cada estado: los clips en el sitio no giran a `Root`. Los giros (`TurnLeft`, `TurnRight`, `CrouchTurn`, `ProneTurn`) son ciclos de pasos o reacomodos en el sitio con torsión de cadera y hombros de 15 a 25 grados hacia el lado del giro, y vuelven a la pose inicial al cerrar el ciclo.

Detalles de actuación (estilo MGS1, sin copiar):
- `Idle`: respiración en el pecho, peso que cambia de pierna, miradas cortas a los lados. Postura alerta, rodillas algo flexionadas.
- `Walk` y `Run`: brazos en oposición a las piernas, torso inclinado 5 grados (caminar) y 12 grados (correr) hacia adelante. Correr con brazos doblados a 90 grados.
- `CrouchWalk`: cadera a 0,45 m, torso inclinado 25 a 35 grados, pasos cortos y cuidadosos, brazos recogidos.
- `CrawlForward`: pecho a menos de 0,15 m del suelo, avance alternado codo izquierdo con rodilla derecha y viceversa, cabeza levantada mirando al frente. Brazos en IK (`ik_brazos = 1`), manos plantadas durante el tirón.
- `Dodge`: rodada hacia adelante sobre un hombro, el cuerpo gira 360 grados sobre el eje X alrededor de la cadera y termina de pie.
- `TakeDamage`: retroceso del torso y la cabeza, un paso de compensación, vuelta a `POSE_PIE`.
- `Death`: rodillas que ceden, caída boca abajo. La cadera puede desplazarse hasta 0,5 m.
- `CoverPeek`: desliza la cabeza y el hombro izquierdo hacia +X, mira, y vuelve.

---

## Estructura de archivos

Se crean:

```
Tools/Blender/dorian/
  comun.py              rutas, constantes, tabla de clips, esqueleto, checkpoints
  proporciones.py       blockout de proporciones (cajas)
  modelo.py             mallas low-poly finales con atributo de zona por cara
  texturas.py           UV, pintado de texturas y materiales de Blender
  rig.py                armature, controles IK, skinning y corrección de pesos
  pose.py               clase Animador para poner claves y cerrar acciones
  anim_basicas.py       clips 1 a 8
  anim_sigilo.py        clips 9 a 13
  anim_arrastre.py      clips 14 a 20
  anim_cobertura.py     clips 28 a 31
  anim_adicionales.py   clips 21 a 27
  exportar.py           horneado y exportación FBX
  previews.py           renders de vistas y hojas de fotogramas
  generar_dorian.py     orquestador por etapas
  pruebas.py            pruebas headless por etapa
  leeme.md              cómo regenerar
  checkpoints/          un .blend por etapa (ignorado por git)
Tools/Blender/Dorian.blend          fuente editable final
Assets/Character/
  Models/Dorian.fbx
  Animations/Dorian@<Clip>.fbx      31 archivos
  Textures/T_Dorian_Cuerpo.png, T_Dorian_Cabeza.png, T_Dorian_Equipo.png, T_Dorian_Botas.png
  Materials/M_Dorian_Cuerpo.mat, ...Cabeza, ...Equipo, ...Botas
  Exports/Dorian.unitypackage
  Previews/<etapa>_<vista>.png y anim_<Clip>.png
  LEEME.md
Assets/Scripts/Editor/ImportadorDorian.cs
Assets/Tests/EditMode/DorianImportTests.cs
```

Se modifican: `.gitignore` (checkpoints), `CLAUDE.md` (documentos, estructura, validar) y `Tools/Blender/leeme.md` (enlace al nuevo generador).

---

## Interfaces entre tareas

Las tareas usan exactamente estos nombres. Si necesitas una función auxiliar más, créala privada (prefijo `_`) en su módulo.

`comun.py`
- `RAIZ: Path`, `BLEND: Path` (`Tools/Blender/Dorian.blend`), `CHECKPOINTS: Path`, `PERSONAJE: Path` (`Assets/Character`), y `MODELOS`, `ANIMACIONES`, `TEXTURAS`, `MATERIALES`, `EXPORTS`, `PREVIEWS` dentro de ella.
- `FPS = 30`, `ALTURA = 1.40`, `TRIS_MIN = 800`, `TRIS_MAX = 1300`.
- `PALETA: dict[str, tuple[tuple[int,int,int], tuple[int,int,int]]]` con las zonas de la tabla.
- `ZONAS: list[str]`, el orden de las claves de `PALETA`. El índice de cada zona es el valor del atributo de cara `zona`.
- `@dataclass(frozen=True) class Clip: nombre: str, frames: int, bucle: bool, velocidad: float | None, avance: float | None, eje: str | None, contactos: tuple[str, ...]` (`eje` en `"-Y"`, `"+Y"`, `"+X"`. `contactos` con nombres de huesos, por ejemplo `("LeftFoot", "RightFoot")` o `("LeftFoot", "RightFoot", "LeftHand", "RightHand")`).
- `CLIPS: list[Clip]`, en el orden de la tabla. `clip(nombre: str) -> Clip`.
- `HUESOS: list[tuple[str, str | None, tuple[float,float,float], tuple[float,float,float]]]` con (nombre, padre, cabeza, cola), los izquierdos y los derechos ya espejados.
- `CONTROLES: list[tuple[str, str, tuple[float,float,float]]]` con (nombre, padre, posición).
- `MALLAS = ("Dorian_Cuerpo", "Dorian_Cabeza", "Dorian_Equipo", "Dorian_Botas")`.
- `guardar_checkpoint(etapa: str) -> Path` guarda `checkpoints/NN_<etapa>.blend` y también `BLEND`.
- `abrir_checkpoint(etapa: str) -> None` abre el checkpoint de esa etapa.

`proporciones.py`: `construir_proporciones() -> list[bpy.types.Object]`.

`modelo.py`: `construir_modelo() -> dict[str, bpy.types.Object]` con claves `"Cuerpo"`, `"Cabeza"`, `"Equipo"`, `"Botas"`. Cada malla tiene un atributo entero de cara `zona` (`mesh.attributes.new("zona", "INT", "FACE")`).

`texturas.py`: `crear_uv_y_materiales(mallas: dict[str, Object]) -> dict[str, bpy.types.Image]`.

`rig.py`: `crear_armature() -> Object` (nombre `Dorian_Armature`), `crear_controles(arm: Object) -> None`, `enlazar_mallas(arm: Object, mallas: dict[str, Object]) -> None`, `corregir_pesos(mallas: dict[str, Object]) -> None`.

`pose.py`:
- `class Animador`
  - `__init__(self, arm: Object, clip: Clip)`: crea la acción `Dorian_<nombre>` y la asigna.
  - `clave(self, frame: int, rot: dict[str, tuple[float,float,float]] | None = None, ik: dict[str, tuple[float,float,float]] | None = None, ik_rot: dict[str, tuple[float,float,float]] | None = None, cadera: tuple[float,float,float] | None = None, ik_brazos: float | None = None) -> None`. `rot` en grados Euler XYZ locales por hueso de deformación (solo los que no gobierna el IK). `ik` en metros, posición de los controles respecto a `Root`. `cadera` es la posición de `Ctrl_Hips`. Todo lo no dado conserva su valor anterior.
  - `pose(self, frame: int, pose: dict) -> None`: aplica un diccionario con las mismas claves que `clave`.
  - `terminar(self) -> bpy.types.Action`: en bucles copia la clave del primer fotograma al último. Fija `frame_range` a (1, frames), `use_frame_range = True`, interpolación `LINEAR` en todas las curvas (aspecto PS1), `use_fake_user = True` y añade la acción como tira en su propia pista NLA silenciada con el nombre del clip.
- Poses compartidas como diccionarios: `POSE_PIE`, `POSE_AGACHADO`, `POSE_TUMBADO`, `POSE_PARED`.

`anim_*.py`: cada uno expone `crear(arm: Object) -> list[bpy.types.Action]` con sus clips.

`exportar.py`: `hornear(arm: Object, accion: Action) -> Action` (devuelve una acción `Dorian_<Clip>_Horneada` solo con huesos de deformación), `exportar_modelo() -> Path`, `exportar_clips() -> list[Path]`.

`previews.py`: `render_vistas(etapa: str) -> list[Path]` (vistas `frente`, `lado`, `espalda`, `tres_cuartos`, `completo`), `hoja_clip(accion: Action) -> Path` (8 fotogramas repartidos, cuadrícula 4x2, en `Previews/anim_<Clip>.png`).

`generar_dorian.py`: lee `--hasta <etapa>`, abre el checkpoint anterior si existe, ejecuta las etapas pendientes en orden, guarda checkpoint tras cada una y renderiza previews cuando la tarea lo pide.

`pruebas.py`: cada prueba es una función `test_*` registrada en una etapa con un decorador `@etapa("modelo")`. Lee `--etapa`, ejecuta las pruebas de esa etapa y de las anteriores, imprime `OK nombre` o `FALLA nombre: motivo`, y termina con `sys.exit(1)` si alguna falla.

---

## Tareas

### Tarea 1: MCP de Blender Lab (opcional, necesita autorización de Axel)

El resto del plan funciona sin MCP, en segundo plano. Esta tarea solo añade control en vivo para revisar y retocar.

**Archivos:** ninguno del repo.

- [ ] **Paso 1:** pregunta a Axel si autoriza instalar el MCP oficial de Blender Lab (repo `https://projects.blender.org/lab/blender_mcp`, add-on "MCP" 1.0.3, requiere Blender 5.1 o superior, escucha en `localhost:9876`). Explícale que ejecuta Python dentro de Blender sin restricciones y que se descartó el comunitario `ahujasid/blender-mcp` por su telemetría y sus integraciones con Rodin y Hunyuan3D. Si dice que no, marca la tarea como omitida y pasa a la 2.
- [ ] **Paso 2:** `git clone https://projects.blender.org/lab/blender_mcp.git C:\Users\theis\blender_mcp`. Lee el código del add-on y del servidor: confirma que solo abre sockets en `localhost` o `127.0.0.1` y que no envía datos a terceros. Si encuentras otra cosa, detente y avisa a Axel.
- [ ] **Paso 3:** `cd C:\Users\theis\blender_mcp\mcp; uv sync`. Esperado: termina sin errores.
- [ ] **Paso 4:** instala el add-on desde el ZIP de su release (Preferencias > Get Extensions > Install from Disk) y activa "Allow Online Access" en Preferencias > System. Axel lo hace en la interfaz si tu herramienta no puede.
- [ ] **Paso 5:** registra el servidor en tu herramienta. Para Claude Code: `claude mcp add -s user blender-lab -- uv --directory C:\Users\theis\blender_mcp\mcp run blender-mcp`. Para OpenCode, añade un servidor MCP local con el comando `uv --directory C:\Users\theis\blender_mcp\mcp run blender-mcp` en su configuración.
- [ ] **Paso 6:** con Blender abierto y el servidor del add-on iniciado, verifica: leer la escena, crear un cubo, crear un material, mover un vértice, crear un armature, poner una clave, renderizar una miniatura y leer la imagen. Después deshaz todo (archivo nuevo, sin guardar). Esperado: las ocho operaciones responden sin error.

Sin commit.

### Tarea 2: base común, proporciones y previews

**Archivos:** crear `comun.py`, `proporciones.py`, `previews.py`, `generar_dorian.py`, `pruebas.py`, `leeme.md` en `Tools/Blender/dorian/`. Modificar `.gitignore` (añadir `Tools/Blender/dorian/checkpoints/`).

**Interfaces:** produce todo `comun.py`, `construir_proporciones`, `render_vistas`, y el sistema de etapas de `generar_dorian.py` y `pruebas.py`.

- [ ] **Paso 1: pruebas de la etapa `proporciones`** en `pruebas.py`:
  - `test_escena_30fps`: `scene.render.fps == 30` y `fps_base == 1.0`.
  - `test_clips_completos`: `len(CLIPS) == 31`, nombres únicos, en el orden de la tabla. Para cada ciclo con velocidad, `frames == round(30 * avance / velocidad) + 1`.
  - `test_esqueleto_definido`: `HUESOS` tiene exactamente 44 huesos de deformación: 8 centrales (`Root`, `Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, `BandTail`) y 18 por lado (hombro, brazo, antebrazo, mano, 9 de dedos, muslo, pierna, pie, dedos del pie y oreja). Cada padre aparece antes que su hijo.
  - `test_proporciones_altura`: la caja combinada de los objetos del blockout mide 1,40 ±0,02 en Z, con su mínimo en z = 0 ±0,005.
  - `test_proporciones_brazos`: la envergadura en X está entre 1,38 y 1,50.
- [ ] **Paso 2:** ejecuta `generar_dorian.py -- --hasta proporciones` antes de implementar: debe fallar al no existir el módulo.
- [ ] **Paso 3:** implementa `comun.py` con los valores compartidos de este plan, `construir_proporciones()` con cajas por segmento del esqueleto (cabeza, cuello, torso en 3 cajas, brazos, antebrazos, manos, muslos, piernas, pies y orejas) y `render_vistas(etapa)`: motor Workbench, iluminación `FLAT`, color por textura si existe y si no por material, fondo gris (0,35), cámaras ortográficas a 512x768 px encuadrando 1,6 m de alto; `tres_cuartos` a 45 grados y 20 grados de elevación; `completo` en perspectiva desde arriba a 55 grados, como la cámara del juego.
- [ ] **Paso 4:** ejecuta `generar_dorian.py -- --hasta proporciones` y `pruebas.py -- --etapa proporciones`. Esperado: `Previews/proporciones_*.png` (5 archivos) y salida 0.
- [ ] **Paso 5:** commit `feat(dorian): base comun, blockout de proporciones y previews` con `Tools/Blender/dorian/*.py`, `leeme.md`, `.gitignore`, `Assets/Character/Previews/proporciones_*.png` y `Tools/Blender/Dorian.blend`. Push.
- [ ] **Paso 6: [PUERTA AXEL]** muestra a Axel los 5 renders y pregunta si aprueba proporciones y silueta. Aplica sus cambios en `comun.py` y repite los pasos 4 y 5 hasta que apruebe.

### Tarea 3: modelo low-poly final

**Archivos:** crear `modelo.py`. Modificar `generar_dorian.py` y `pruebas.py`.

**Interfaces:** consume `comun`. Produce `construir_modelo()`.

Técnica recomendada: cada extremidad y el torso como un loft de anillos (secciones transversales) colocados en las articulaciones del esqueleto en reposo, con bmesh. Lados por anillo: torso 8, cuello 6, brazo 6, antebrazo 6, muslo 6, pierna 6. Al menos un anillo extra a cada lado de codo, rodilla, hombro, cadera y tobillo para que deformen. La cabeza es un loft de 8 lados con mandíbula y pómulos angulosos, nariz de 1 o 2 caras, y orejas como prismas de 3 lados largos inclinados hacia atrás y arriba. Manos: caja de palma, pulgar y dos bloques de dedos (índice y el resto). Equipo como piezas pegadas a la superficie (arnés con radio en el pecho izquierdo, cinturón con 3 bolsas, funda de taser en el muslo derecho, rodilleras y coderas). Botas con suela gruesa. Asigna `zona` a cada cara al crearla.

- [ ] **Paso 1: pruebas de la etapa `modelo`:**
  - `test_mallas_existen`: existen los 4 objetos de `MALLAS`, de tipo `MESH`.
  - `test_presupuesto_triangulos`: la suma de triángulos (`sum(len(p.vertices) - 2 for p in polígonos)`) está entre 800 y 1300.
  - `test_altura_modelo`: el punto más alto, excluyendo vértices con `zona` de orejas o de la mitad superior de las orejas, está en 1,40 ±0,02. Para esto marca las orejas con un grupo de vértices `Orejas`. Máximo total ≤ 1,46. Mínimo en z = 0 ±0,005.
  - `test_transformaciones_aplicadas`: cada malla tiene `location == (0,0,0)`, `rotation_euler == (0,0,0)` y `scale == (1,1,1)`.
  - `test_sombreado_plano`: ninguna cara con `use_smooth`.
  - `test_zonas_validas`: todas las caras tienen `zona` en `range(len(ZONAS))`, y se usan al menos `TRAJE`, `CUERO`, `LATON`, `PIEL`, `PELO`, `BANDA`, `SUELA`.
  - `test_simetria`: para cada vértice de `Dorian_Cuerpo`, `Dorian_Cabeza` y `Dorian_Botas` existe otro a menos de 1 mm de su espejo en X. `Dorian_Equipo` queda fuera porque la radio y la funda son asimétricas.
  - `test_sin_geometria_rota`: sin vértices sueltos, sin aristas sin cara, sin caras de área menor a 1e-6.
  - `test_mira_hacia_menos_y`: la punta de las botas (vértices `SUELA` más adelantados) tiene y < -0,10.
- [ ] **Paso 2:** ejecuta las pruebas sin implementar. Esperado: fallan.
- [ ] **Paso 3:** implementa `construir_modelo()` y añade la etapa `modelo` al orquestador (borra el blockout y construye el modelo).
- [ ] **Paso 4:** genera hasta `modelo` y ejecuta las pruebas. Esperado: salida 0 y `Previews/modelo_*.png`.
- [ ] **Paso 5:** commit `feat(dorian): modelo low-poly final` con los scripts, el `.blend` y los renders. Push.
- [ ] **Paso 6: [PUERTA AXEL]** muestra los renders de frente, lado, espalda, tres cuartos y cámara del juego. Revisa antes tú: silueta, orejas legibles desde arriba, manos, pies, equipo, que no recuerde a Solid Snake. Corrige lo que veas mal y después pregunta a Axel.

### Tarea 4: UV, texturas y materiales

**Archivos:** crear `texturas.py`. Modificar `generar_dorian.py` y `pruebas.py`.

**Interfaces:** consume `construir_modelo()`. Produce `crear_uv_y_materiales()`.

Técnica: Smart UV Project por malla (margen de isla 0,02), salvo la cara frontal de la cabeza, que se proyecta en vista frontal sobre una región de 32x32 px reservada para los ojos y cejas. Pinta cada cara rasterizando su polígono UV sobre un arreglo numpy con el color base de su zona, un tramado de 2 tonos (base y sombra, patrón de Bayer 2x2 en las caras que miran hacia abajo) y un borde de 1 px en el tono de sombra para marcar costuras. Detalles a nivel de píxel: hebillas de latón en cinturón y arnés, ojos (pupila `OJO` de 2x2 px sobre blanco de 3x2 px), cejas de 4x1 px, boca de 3x1 px en sombra de piel. Guarda los PNG en `Assets/Character/Textures/`.

- [ ] **Paso 1: pruebas de la etapa `texturas`:**
  - `test_uv_en_todas_las_mallas`: cada malla tiene exactamente una capa UV y todas sus coordenadas en [0, 1].
  - `test_texturas_en_disco`: existen los 4 PNG, con tamaños 128x128 (Cuerpo, Cabeza, Equipo) y 64x64 (Botas).
  - `test_paleta_limitada`: cada PNG tiene como máximo 24 colores distintos y cada color está a menos de 12 unidades RGB de algún color de `PALETA` (base o sombra) o de los blancos de los ojos.
  - `test_materiales`: cada malla tiene un solo material `M_Dorian_<Parte>`, con un nodo Image Texture que apunta a su PNG con interpolación `Closest`, Roughness 1, Metallic 0.
- [ ] **Paso 2:** ejecuta las pruebas sin implementar. Esperado: fallan.
- [ ] **Paso 3:** implementa `crear_uv_y_materiales()` y la etapa `texturas` en el orquestador.
- [ ] **Paso 4:** genera hasta `texturas` y prueba. Esperado: salida 0 y `Previews/texturas_*.png`. Revisa tú los renders: la cara debe leerse a 64 px de alto.
- [ ] **Paso 5:** commit `feat(dorian): uv, texturas pixeladas y materiales` con scripts, PNG, `.blend` y renders. Push.

### Tarea 5: esqueleto, controles y pesos

**Archivos:** crear `rig.py`. Modificar `generar_dorian.py` y `pruebas.py`.

**Interfaces:** consume `HUESOS`, `CONTROLES` y las mallas. Produce `crear_armature()`, `crear_controles()`, `enlazar_mallas()`, `corregir_pesos()`.

Técnica: crea el armature en modo edición desde `HUESOS`, calcula el roll con `align_roll` contra un vector común por extremidad, añade controles y restricciones como dice "Controles solo de Blender", enlaza las mallas con pesos automáticos (Armature Deform with Automatic Weights) y después corrige por script: pesos limitados a 4 influencias por vértice, normalizados, sin pesos cruzados entre lados, y transiciones suaves (50/50 en el anillo de cada articulación, 100 % en los anillos vecinos). El equipo rígido (radio, hebillas, bolsas) va al 100 % a un solo hueso.

- [ ] **Paso 1: pruebas de la etapa `rig`:**
  - `test_huesos_humanoid`: `Dorian_Armature` tiene todos los nombres de deformación de la tabla con su padre exacto y `use_deform = True`.
  - `test_controles_no_deforman`: todos los controles existen, tienen `use_deform = False` y están en la colección `Controles`.
  - `test_esqueleto_simetrico`: para cada par `Left*`/`Right*`, cabeza y cola coinciden con el espejo en X a menos de 1 mm, y el eje X local de uno es el espejo del otro (producto escalar con el espejo > 0,999).
  - `test_pesos_completos`: cada vértice de cada malla tiene suma de pesos de deformación 1,0 ±0,001 y como máximo 4 influencias.
  - `test_pesos_sin_cruce`: ningún vértice con x > 0,02 tiene peso en huesos `Right*`, y viceversa.
  - `test_deformacion_conserva_volumen`: para cada articulación de la lista, toma los vértices de `Dorian_Cuerpo` a menos de 0,06 m de la cabeza del hueso en reposo, aplica la pose de prueba, y compara la distancia media de esos vértices a la articulación en pose contra reposo. Debe ser ≥ 0,6. Poses: `LeftLowerArm` flexión de 120 grados, `LeftLowerLeg` flexión de 120 grados, `LeftUpperArm` bajado 80 grados y adelantado 90 grados, `LeftUpperLeg` adelantado 90 grados, `LeftFoot` 30 grados arriba y abajo.
  - `test_ik_funciona`: mover `IK_LeftFoot` 0,2 m hacia arriba deja la cabeza de `LeftFoot` a menos de 1 cm del control, y la rodilla se adelanta (y < 0) en lugar de doblarse hacia atrás.
- [ ] **Paso 2:** ejecuta las pruebas sin implementar. Esperado: fallan.
- [ ] **Paso 3:** implementa `rig.py` y la etapa `rig`.
- [ ] **Paso 4:** genera hasta `rig` y prueba. Esperado: salida 0. Renderiza además una hoja de poses extremas (`Previews/rig_poses.png`): brazos arriba, sentadilla profunda, rodilla al pecho, torso girado 45 grados y la pose de arrastre.
- [ ] **Paso 5:** commit `feat(dorian): esqueleto humanoid, controles ik y pesos`. Push.
- [ ] **Paso 6: [PUERTA AXEL]** muestra `rig_poses.png` a Axel y pregunta si aprueba la deformación.

### Tarea 6: herramienta de animación y clips básicos (1 a 8)

**Archivos:** crear `pose.py` y `anim_basicas.py`. Modificar `generar_dorian.py` y `pruebas.py`.

**Interfaces:** consume el armature y `CLIPS`. Produce `Animador`, `POSE_PIE`, y `crear()` de básicas.

Estilo: claves cada 3 a 5 fotogramas, interpolación lineal, poses que se lean en silueta. Piernas siempre en IK. Los pies plantados se mueven en el espacio de `Root` a la velocidad del clip en sentido contrario al avance (cinta de correr), y se levantan durante el balanceo.

Las pruebas de animación son genéricas: cada grupo de clips las hereda pasando su etapa. Escríbelas una vez como funciones que reciben un `Clip` y regístralas por grupo.

- [ ] **Paso 1: pruebas de la etapa `basicas`** (aplicadas a los clips 1 a 8):
  - `test_acciones_existen`: existe `Dorian_<Clip>` para cada clip del grupo, con `frame_range == (1, frames)` y una pista NLA con su nombre.
  - `test_root_quieto`: `Root` sin curvas, o con todas sus curvas constantes en 0.
  - `test_no_es_pose_estatica`: al menos 4 huesos de deformación de extremidades o columna cambian su rotación mundial más de 10 grados a lo largo del clip. En `Idle`, `CrouchIdle`, `ProneIdle` y `CoverIdle` basta con 2 huesos y 3 grados (respiración y cambio de peso), más un desplazamiento de `Hips` de al menos 1 cm.
  - `test_bucles_cierran`: en clips con `bucle`, la pose evaluada del primer y del último fotograma coincide: rotaciones de todos los huesos de deformación a menos de 0,5 grados y posición de `Hips` a menos de 2 mm.
  - `test_sin_patinaje`: para clips con `velocidad`, para cada hueso de `contactos`, detecta los fotogramas de contacto (la cabeza del hueso a menos de 0,03 m sobre su altura mínima del clip). En cada tramo de contacto, la posición en el eje de avance sumada a `velocidad * (f - f0) / 30` (con el signo del eje) varía como máximo 0,04 m.
  - `test_pies_en_el_suelo`: en clips de pie con contacto de pies, ningún fotograma deja ambos pies a más de 0,05 m del suelo, salvo en `Run` (fase de vuelo permitida hasta 0,15 m) y en los clips sin contacto.
  - `test_cadera_sobre_root`: la proyección horizontal de `Hips` se mantiene a menos de 0,08 m de `Root` en todos los clips del grupo.
- [ ] **Paso 2:** ejecuta las pruebas sin implementar. Esperado: fallan.
- [ ] **Paso 3:** implementa `Animador` y los 8 clips básicos. Añade la etapa `basicas`, que genera también `Previews/anim_<Clip>.png` para cada clip.
- [ ] **Paso 4:** genera hasta `basicas` y prueba. Esperado: salida 0. Revisa cada hoja de fotogramas: silueta, oposición de brazos, peso, que se vea estilo PS1 y no robótico.
- [ ] **Paso 5:** commit `feat(dorian): animador y clips basicos`. Push.

### Tarea 7: sigilo agachado (9 a 13)

**Archivos:** crear `anim_sigilo.py`. Modificar `generar_dorian.py` y `pruebas.py`.

- [ ] **Paso 1: pruebas de la etapa `sigilo`:** las 7 genéricas aplicadas a los clips 9 a 13, más:
  - `test_agachado_bajo`: en `CrouchIdle` y `CrouchWalk`, la cabeza de `Hips` está entre 0,38 y 0,52 m en todos los fotogramas, y la cabeza de `Head` por debajo de 1,05 m.
  - `test_transiciones_encadenan`: el primer fotograma de `StandToCrouch` coincide con `POSE_PIE` y el último con `POSE_AGACHADO`, y al revés en `CrouchToStand` (misma tolerancia que `test_bucles_cierran`).
- [ ] **Paso 2:** ejecuta las pruebas. Esperado: fallan.
- [ ] **Paso 3:** implementa los 5 clips y la etapa con sus hojas de fotogramas.
- [ ] **Paso 4:** genera y prueba. Esperado: salida 0. Revisa las hojas.
- [ ] **Paso 5:** commit `feat(dorian): clips de sigilo agachado`. Push.

### Tarea 8: tumbado y arrastre (14 a 20)

Es la prioridad de Axel. Dedícale el mayor cuidado.

**Archivos:** crear `anim_arrastre.py`. Modificar `generar_dorian.py` y `pruebas.py`.

- [ ] **Paso 1: pruebas de la etapa `arrastre`:** las 7 genéricas aplicadas a los clips 14 a 20 (en `test_pies_en_el_suelo`, la condición de suelo para tumbado es pecho, codos y rodillas), más:
  - `test_tumbado_pegado_al_suelo`: en `ProneIdle`, `CrawlForward`, `CrawlBackward`, `CrawlSideways` y `ProneTurn`, la cabeza de `Hips` está por debajo de 0,22 m, la de `Chest` por debajo de 0,25 m y la de `Head` por debajo de 0,40 m en todos los fotogramas. Ningún vértice de las mallas queda por debajo de z = -0,01 (que no atraviese el suelo).
  - `test_arrastre_alterna`: en `CrawlForward`, el codo izquierdo avanza mientras avanza la rodilla derecha y viceversa: la correlación entre la velocidad en Y de `LeftLowerArm` y la de `RightLowerLeg` es mayor que 0,5.
  - `test_cuerpo_hacia_adelante`: en `ProneIdle`, la cabeza de `Head` está entre 0,45 y 0,75 m hacia -Y respecto a `Root`.
  - `test_transiciones_encadenan`: `CrouchToProne` va de `POSE_AGACHADO` a `POSE_TUMBADO` y `ProneToCrouch` al revés.
- [ ] **Paso 2:** ejecuta las pruebas. Esperado: fallan.
- [ ] **Paso 3:** implementa los 7 clips con brazos en IK (`ik_brazos = 1`) en los de tumbado. `CrouchToProne`: las manos van al suelo, el cuerpo se tiende hacia adelante pivotando en la cadera. `ProneTurn`: el cuerpo reacomoda manos y piernas en el sitio con torsión.
- [ ] **Paso 4:** genera y prueba. Esperado: salida 0. Revisa las hojas desde un lado y desde la cámara del juego: debe verse que avanza con brazos y piernas pegado al suelo.
- [ ] **Paso 5:** commit `feat(dorian): clips de tumbado y arrastre`. Push.

### Tarea 9: cobertura (28 a 31)

**Archivos:** crear `anim_cobertura.py`. Modificar `generar_dorian.py` y `pruebas.py`.

- [ ] **Paso 1: pruebas de la etapa `cobertura`:** las 7 genéricas aplicadas a los clips 28 a 31, más:
  - `test_espalda_en_la_pared`: en `CoverIdle` y `CoverSidestep`, ningún vértice pasa de y = +0,18 (la pared) y la parte de atrás de `UpperChest` está a menos de 0,04 m de ella.
  - `test_asomarse`: en `CoverPeek`, la cabeza de `Head` alcanza al menos 0,15 m hacia +X respecto a su posición en `POSE_PARED` y vuelve a ella en el último fotograma.
  - `test_transiciones_encadenan`: `CoverEnter` va de `POSE_PIE` a `POSE_PARED`.
- [ ] **Paso 2 a 5:** como en la Tarea 7. Commit `feat(dorian): clips de cobertura`. Push.

### Tarea 10: salto, esquiva, daño, muerte y levantarse (21 a 27)

**Archivos:** crear `anim_adicionales.py`. Modificar `generar_dorian.py` y `pruebas.py`.

- [ ] **Paso 1: pruebas de la etapa `adicionales`:** las genéricas aplicadas a los clips 21 a 27, con estas excepciones: `test_cadera_sobre_root` admite hasta 0,5 m en `Death` y en el inicio de `GetUp`, y `test_pies_en_el_suelo` no aplica a `Jump`, `Fall` ni `Dodge`. Más:
  - `test_salto_encadena`: el último fotograma de `Jump` coincide con el primero de `Fall`, y el último de `Fall` con el primero de `Land`.
  - `test_rodada_completa`: en `Dodge`, la rotación acumulada de `Hips` sobre el eje X mundial suma entre 330 y 390 grados, y el último fotograma coincide con `POSE_PIE`.
  - `test_muerte_boca_abajo`: en el último fotograma de `Death`, la cabeza de `Head` está por debajo de 0,30 m y el eje Z local de `Chest` apunta hacia abajo (componente Z mundial < -0,5).
  - `test_levantarse_desde_muerte`: el primer fotograma de `GetUp` coincide con el último de `Death`, y el último con `POSE_PIE`.
- [ ] **Paso 2 a 5:** como en la Tarea 7. Commit `feat(dorian): clips de salto, esquiva, dano, muerte y levantarse`. Push.

### Tarea 11: horneado y exportación FBX

**Archivos:** crear `exportar.py`. Modificar `generar_dorian.py` y `pruebas.py`.

**Interfaces:** produce `Assets/Character/Models/Dorian.fbx` y `Assets/Character/Animations/Dorian@<Clip>.fbx` (31).

Técnica: por cada acción, hornea la pose visual a los huesos de deformación (claves en todos los fotogramas, sin restricciones), en una acción `_Horneada` que se exporta y luego se descarta del archivo final para no ensuciar el `.blend`. Ajustes de `bpy.ops.export_scene.fbx`, comunes: `use_selection=True`, `apply_unit_scale=True`, `apply_scale_options='FBX_SCALE_ALL'`, `axis_forward='-Z'`, `axis_up='Y'`, `use_armature_deform_only=True`, `add_leaf_bones=False`, `primary_bone_axis='Y'`, `secondary_bone_axis='X'`, `mesh_smooth_type='FACE'`, `path_mode='STRIP'` (las texturas ya están en `Textures/`). Modelo: objetos armature y 4 mallas, `bake_anim=False`. Clips: solo el armature, `bake_anim=True`, `bake_anim_use_all_actions=False`, `bake_anim_use_nla_strips=False`, `bake_anim_force_startend_keying=True`, `bake_anim_simplify_factor=0.0`, rango de la acción.

- [ ] **Paso 1: pruebas de la etapa `exportar`**, que abren cada FBX en una escena vacía de Blender (`bpy.ops.wm.read_factory_settings(use_empty=True)` y `import_scene.fbx`):
  - `test_fbx_modelo`: tiene un armature con exactamente los huesos de deformación (ninguno `IK_`, `Pole_` ni `Ctrl_`, ninguno terminado en `_end`) y 4 mallas `Dorian_*`. La altura del conjunto es 1,40 ±0,02 sin orejas, ±0,06 con ellas.
  - `test_fbx_materiales`: cada malla importada tiene su material `M_Dorian_<Parte>`.
  - `test_fbx_clips`: existen los 31 `Dorian@<Clip>.fbx`, cada uno con una sola acción cuya duración es `frames` (±1).
  - `test_fbx_clip_en_el_sitio`: en cada clip importado, la raíz del armature no se traslada en el plano horizontal más de 1 mm.
- [ ] **Paso 2:** ejecuta las pruebas. Esperado: fallan.
- [ ] **Paso 3:** implementa `exportar.py` y la etapa `exportar`.
- [ ] **Paso 4:** genera todo desde cero (borra `checkpoints/`, `generar_dorian.py -- --hasta exportar`) y ejecuta `pruebas.py -- --etapa exportar`. Esperado: salida 0 y regeneración completa sin intervención manual.
- [ ] **Paso 5:** commit `feat(dorian): exportacion fbx de modelo y clips` con `exportar.py`, los FBX y el `.blend`. No incluyas los `.meta` que Unity aún no ha creado. Push.

### Tarea 12: importación en Unity y pruebas EditMode

**Archivos:** crear `Assets/Scripts/Editor/ImportadorDorian.cs` y `Assets/Tests/EditMode/DorianImportTests.cs`. Unity creará los `.meta` y los `.mat`.

**Interfaces:** `namespace ChristmasGear.Editor`, `public class ImportadorDorian : AssetPostprocessor` con:
- `const string Carpeta = "Assets/Character";`
- `void OnPreprocessModel()`: para `Models/Dorian.fbx`, `animationType = Human`, `avatarSetup = CreateFromThisModel`, `importAnimation = false`, escala 1, `materialImportMode = ImportStandard` con remapeo de `M_Dorian_*` a los `.mat` de `Materials/`. Para `Animations/Dorian@*.fbx`, `animationType = Human`, `avatarSetup = CopyFromOther`, `sourceAvatar` = avatar de `Dorian.fbx`, `importMaterials` desactivado.
- `void OnPreprocessAnimation()`: renombra el clip a la parte tras `@` y fija `loopTime` según la tabla de clips. `lockRootRotation`, `lockRootHeightY` y `lockRootPositionXZ` en verdadero con `keepOriginal*` (todo en el sitio).
- `void OnPreprocessTexture()`: en `Textures/`, `filterMode = Point`, `mipmapEnabled = false`, `textureCompression = Uncompressed`, `sRGBTexture = true`.
- `[MenuItem("Christmas Gear/Dorian/Reimportar todo")] public static void ReimportarTodo()`: crea o actualiza los 4 materiales URP Simple Lit (`_BaseMap` con su textura, `_BaseColor` blanco), reimporta primero `Dorian.fbx`, después los 31 clips, y finalmente exporta `Exports/Dorian.unitypackage` con todo `Assets/Character` salvo `Exports/` y `Previews/`, más `ImportadorDorian.cs`.

- [ ] **Paso 1: pruebas EditMode** en `DorianImportTests.cs` (`namespace ChristmasGear.Tests`). Las listas de clips y bucles se copian de la tabla de este plan, no se leen del importador:
  - `AvatarEsHumanoidValido`: el `Avatar` de `Dorian.fbx` existe, `isHuman` y `isValid`.
  - `ModeloMide140`: instanciado, los `Renderer.bounds` combinados miden entre 1,38 y 1,46 de alto, con el mínimo en y = 0 ±0,01.
  - `ModeloMiraHaciaZ`: en el modelo instanciado, el transform `LeftToes` tiene z mayor que `LeftFoot` (mira a +Z en Unity).
  - `TreintaYUnClipsHumanoid`: hay 31 `Dorian@*.fbx` en `Animations/`, cada uno con `ModelImporter.animationType == Human` y un `AnimationClip` con el nombre del clip.
  - `ClipsCopianElAvatarDelModelo`: cada importador de clip tiene `sourceAvatar` igual al avatar de `Dorian.fbx`.
  - `BuclesSegunTabla`: `AnimationClip.isLooping` coincide con la columna Bucle para los 31.
  - `MaterialesUrpConTextura`: los 4 `.mat` usan el shader `Universal Render Pipeline/Simple Lit` y tienen `_BaseMap` no nulo. Las 4 mallas de `Dorian.fbx` usan esos materiales.
  - `TexturasPoint`: los 4 PNG tienen `filterMode == Point` y sin mipmaps.
  - `PaqueteExportado`: existe `Exports/Dorian.unitypackage` con más de 100 KB.
- [ ] **Paso 2:** ejecuta las pruebas EditMode. Esperado: las nuevas fallan y las existentes del proyecto siguen pasando.
- [ ] **Paso 3:** implementa `ImportadorDorian` y ejecuta `ReimportarTodo` en batchmode (sección 0.2).
- [ ] **Paso 4:** ejecuta toda la suite EditMode. Esperado: `failed="0"`. Si un clip no funciona como Humanoid, no lo cambies a Generic: detente y explícale a Axel la causa.
- [ ] **Paso 5:** commit `feat(dorian): importador unity con avatar humanoid, materiales urp y pruebas` con el script, las pruebas, los `.meta` de `Assets/Character`, los `.mat` de `Assets/Character/Materials` y el paquete. Confirma con `git status` que no entraron los `.mat` de `Assets/Art/Materiales`. Push.

### Tarea 13: revisión visual final y documentación

**Archivos:** crear `Assets/Character/LEEME.md`. Modificar `CLAUDE.md`, `Tools/Blender/leeme.md`, `Tools/Blender/dorian/leeme.md`.

- [ ] **Paso 1:** renderiza las vistas finales (`render_vistas("final")`) y regenera las 31 hojas de fotogramas. Revisa una por una: silueta, cara, orejas, manos, pies, ropa, deformación en hombros, codos, cadera, rodillas y tobillos. Corrige lo que se vea mal en la tarea que corresponda y vuelve a pasar sus pruebas.
- [ ] **Paso 2:** en Unity, coloca a Dorian junto a un guardia en una escena temporal sin guardarla (o con Unity MCP) y comprueba la escala. Reproduce `Idle`, `Walk`, `CrawlForward` y `CoverSidestep` con Mirror en una vista previa del clip. Si no puedes abrir el editor, deja esta verificación como pendiente en el informe.
- [ ] **Paso 3:** escribe `Assets/Character/LEEME.md`: qué hay en cada carpeta, cómo regenerar (Blender y `ReimportarTodo`), la tabla de 31 clips con frames, duración en segundos, bucle, velocidad del juego a la que corresponde y si se usa con Mirror, y las notas de integración para la tarea futura (en el sitio, pivote bajo la cadera, `Jump`/`Fall`/`Land`, rodada a 4,8 m/s, `GetUp` desde `Death`).
- [ ] **Paso 4:** actualiza `CLAUDE.md` del repo sin reescribir lo demás: en "Documentos" añade el diseño y este plan, en "Estructura" una línea para `Tools/Blender/dorian/`, `Assets/Character/` e `ImportadorDorian.cs`, y en "Validar" los comandos de generación, pruebas de Blender y `ReimportarTodo`. En `Tools/Blender/leeme.md` añade una sección corta que enlace a `Tools/Blender/dorian/leeme.md`.
- [ ] **Paso 5:** marca la spec como `Estado: implementado` y este plan con las casillas al día. Commit `docs(dorian): leeme del personaje e indice del proyecto` y push.
- [ ] **Paso 6:** informe final a Axel: qué se hizo, pruebas ejecutadas y su resultado, qué quedó pendiente (por ejemplo, la verificación en el editor si no se pudo) y las rutas para abrir `Tools/Blender/Dorian.blend` y revisar las 31 acciones en el NLA.

---

## Criterios de terminado

- `pruebas.py -- --etapa exportar` termina con 0 tras una regeneración desde cero.
- La suite EditMode completa de Unity termina con `failed="0"`.
- 31 FBX de clips, 1 FBX de modelo, 4 PNG, 4 materiales y el `.unitypackage` en `Assets/Character/`.
- Axel aprobó proporciones (Tarea 2), modelo (Tarea 3) y deformación (Tarea 5).
- `Tools/Blender/Dorian.blend` abre en Blender 5.2 con las 31 acciones en pistas NLA y los controles IK para retocar.
- Ningún commit contiene archivos ajenos a este plan ni atribución a una IA.
