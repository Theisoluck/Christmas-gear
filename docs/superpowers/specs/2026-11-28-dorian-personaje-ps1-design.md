# Diseño: Dorian con uniforme táctico, personaje PS1 con esqueleto Humanoid

Fecha: 2026-11-28. Estado: borrador para aprobación de Axel.

## 1. Intención

Christmas Gear necesita a Dorian, su protagonista, como personaje jugable real: un modelo low-poly con estética genuina de PS1, esqueleto compatible con Unity Humanoid y animaciones de sigilo con el lenguaje de Metal Gear Solid 1, sin copiar su contenido. Hoy Dorian es un conjunto de piezas primitivas animadas por código (`FabricaPersonajes.cs` y `AnimadorPiezas.cs`). Este trabajo produce el asset: modelo, esqueleto, texturas, materiales URP y 31 clips. Axel quiere abrir el `.blend` y revisar el modelo y las animaciones reales, no solo imágenes.

Conectar el asset al juego (sustituir las piezas por el modelo y el Animator en `Jugador.cs`) es una tarea aparte, con su propio diseño.

## 2. Objetivos, no objetivos y antiobjetivos

Objetivos:
- Dorian low-poly original, legible desde la cámara cenital alta del juego.
- Esqueleto que Unity mapea como Humanoid sin reconstrucción manual.
- 31 animaciones con movimiento real de extremidades y cuerpo, con prioridad en agachado, arrastre y cobertura.
- Conexión de Claude Code con Blender mediante MCP local.
- Importación validada dentro de Christmas Gear (Humanoid, clips, bucles, materiales URP, texturas point).
- Generación reproducible por script, como `Tools/Blender/generar_jefe.py`.

No objetivos:
- Generadores 3D por IA (Tripo, TripoSR, Hunyuan3D, Stable Fast 3D, TRELLIS, Rodin u otros).
- Escultura o retopología: el modelo se construye low-poly desde el inicio.
- Integración en `Jugador.cs`, Animator Controller del juego y shaders PS1 en Unity.
- Animaciones de combate (golpes, sujetar, arrastrar guardias, estrangular, lanzar, taser). Quedan para otra tanda.

Antiobjetivos (fracaso aunque técnicamente funcione):
- Que se parezca a Solid Snake: cara, traje azul de infiltración, bandana larga, equipo reconocible o cualquier asset de Konami.
- Armas de fuego visibles, contrarias al concepto del juego.
- Aspecto moderno: superficies suavizadas, PBR, mapas normales, alta densidad.
- Poses estáticas etiquetadas como animaciones.
- Manos o pies que patinan visiblemente en agachado, arrastre y cobertura.
- Un FBX que Unity no reconozca como Humanoid o que llegue sin texturas.
- Tocar trabajo de Axel sin commit en el repo (hoy hay `.mat` modificados en `Assets/Art/Materiales`).

## 3. Restricciones

- Equipo: Windows 11 Pro, i7-1255U, 32 GB RAM, GPU Intel UHD integrada, 644 GB libres. Previsualizaciones en Workbench o EEVEE.
- Blender 5.2.2 LTS (Python 3.13), en `C:\Program Files\Blender Foundation\Blender 5.2`. Rigify, FBX y glTF incluidos. Sin extensiones de usuario.
- Unity 6000.6.0f1, URP 17.6. El proyecto ya trae Unity MCP (`com.coplaydev.unity-mcp` v10.3.0).
- Todo gratuito y local. Sin compras, cuentas ni suscripciones.
- El MCP de Blender escucha solo en localhost. Ningún script descargado se ejecuta sin revisar su código.
- Instalar el MCP de Blender (tercero) requiere autorización explícita de Axel antes de ejecutarlo.
- No se sobrescriben archivos existentes. `Modelado/elfo_snape.blend` (escena por defecto) queda intacto.
- Escala del juego: Dorian mide 1,4 m (`FabricaPersonajes.EscalaDorian`), los guardias 1,85 m.
- Velocidades del juego (`Jugador.cs`): caminar 2,4 m/s, correr 4,8, agachado 1,3, arrastrado 0,7. El giro hacia la dirección de movimiento es casi instantáneo (Slerp con factor 15).

## 4. Decisiones de Axel

- Propósito: su juego, Christmas Gear.
- Cámara: cenital alta, tipo MGS1.
- Personaje: Dorian, hombre atlético con torso en V, con una variante de uniforme claramente táctica.
- Paleta: bosque nocturno.
- Movimiento: animaciones en el sitio. El código desplaza y gira al personaje.
- Esqueleto: enfoque C, híbrido Humanoid con IK (sección 5).
- Alcance: las 27 animaciones pedidas más 4 de cobertura.

## 5. Enfoques evaluados para el esqueleto

| Enfoque | Ventaja | Desventaja |
|---|---|---|
| A. Humanoid propio solo FK | Exportación más limpia y simple | Manos y pies patinan en agachado y arrastre |
| B. Rigify completo | Rig de control cómodo para animar a mano | Jerarquía DEF poco apta para Unity, requiere limpieza o convertidor de terceros |
| C. Híbrido Humanoid + IK (elegido) | Esqueleto limpio para Unity, apoyos plantados, retoque manual sencillo | Paso extra de horneado antes de exportar |

Axel eligió C porque el agachado y el arrastre, su prioridad, dependen de que manos y pies se queden fijos, y es el de menor riesgo en Unity.

## 6. Diseño

### 6.1 Integración Claude Code y Blender

Decisión mía: MCP oficial de Blender Lab (add-on "MCP", v1.0.3, requiere Blender 5.1 o superior, repo `https://projects.blender.org/lab/blender_mcp`). Se descarta el comunitario `ahujasid/blender-mcp` (MIT) porque trae telemetría activada por defecto e integra Hyper3D Rodin y Hunyuan3D, excluidos por Axel.

- Clonar el repo en `C:\Users\theis\blender_mcp`, revisar el código del add-on y del servidor, y ejecutar `uv sync` (uv ya está instalado).
- Instalar el add-on desde el ZIP de la release (Install from Disk) y activar "Allow Online Access" en Preferencias, que el add-on exige aunque solo use localhost.
- Registrar en Claude Code con alcance de usuario para usarlo desde `Modelado` y desde el repo: `claude mcp add -s user blender-lab -- uv --directory C:\Users\theis\blender_mcp\mcp run blender-mcp`. Puerto 9876 en localhost.
- Verificar: inspeccionar la escena, crear y modificar objetos, crear un material, editar una malla, crear un armature, poner keyframes, renderizar una miniatura y leer el resultado.
- Respaldo si el MCP falla: Blender en segundo plano (`blender.exe -b --python script.py`), que ya funciona hoy y es como se genera el gigante.

Riesgo conocido: el servidor ejecuta Python dentro de Blender sin restricciones. Mitigación: solo localhost, checkpoints frecuentes del `.blend`.

Reparto: el MCP sirve para inspeccionar, revisar y retocar en vivo. Lo que produce el asset final vive en scripts versionados, para que se pueda regenerar entero.

### 6.2 Concepto visual

- Dorian, duende hombre atlético de 1,4 m sin contar las orejas. Proporciones de finales de los 90: cabeza algo grande, manos y pies ligeramente grandes, hombros anchos, cintura estrecha.
- Cara seria con rasgos exagerados: pómulos y mandíbula angulosos, cejas marcadas, ojos pintados en la textura. Orejas largas y puntiagudas inclinadas hacia atrás, visibles desde arriba.
- Cabello plateado corto y en bloques.
- Uniforme táctico: traje ajustado verde oliva oscuro con paneles, arnés al pecho con la radio, cinturón con bolsas, guantes sin dedos, rodilleras y coderas, botas de suela gruesa, banda roja oscura en la frente con colas cortas, funda de taser en el muslo. Sin armas de fuego ni hojas.
- Paleta (6 colores base con 2 tonos cada uno): verde oliva oscuro, cuero café, latón, piel clara, plata del cabello, rojo oscuro de la banda.

### 6.3 Modelado

- Presupuesto: unos 1000 triángulos en total (tope 1300). Sombreado plano, facetas visibles.
- Mallas separadas que comparten el armature: `Dorian_Cuerpo` (cuerpo, manos, traje), `Dorian_Cabeza` (cabeza, orejas, cabello, banda), `Dorian_Equipo` (arnés, radio, cinturón, bolsas, funda) y `Dorian_Botas`.
- Manos estilo PS1: pulgar independiente e índice separado del bloque de los otros tres dedos.
- Bucles de arista en hombros, codos, muñecas, cadera, rodillas y tobillos para que deformen.
- Transformaciones aplicadas, origen en el suelo bajo la cadera, mirando a -Y en Blender (adelante en Unity tras la exportación).
- Vistas de control: frente, lado y espalda ortográficas, tres cuartos y cuerpo completo.

### 6.4 UV y texturas

- Texturas pintadas por script, de baja resolución: 128x128 para cuerpo, cabeza y equipo, 64x64 para botas. PNG, como las del gigante.
- Detalle mínimo: costuras, hebillas, ojos y cejas a nivel de píxel. Sin mapas normales, rugosidad ni metal.
- En Blender, Principled BSDF con solo color base e interpolación "Closest". En Unity, materiales URP Simple Lit con la textura y filtro Point.

### 6.5 Rigging

- Armature `Dorian_Armature` con hueso raíz `Root` en el origen. Huesos de deformación con nombres que Unity mapea solo: `Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, `LeftShoulder`, `LeftUpperArm`, `LeftLowerArm`, `LeftHand`, `LeftUpperLeg`, `LeftLowerLeg`, `LeftFoot`, `LeftToes`, equivalentes `Right...`, y dedos (`LeftThumbProximal/Intermediate/Distal`, `LeftIndexProximal/Intermediate/Distal` y un bloque `LeftMiddle...` que mueve los otros tres dedos). Huesos extra sin mapear para orejas y colas de la banda.
- Controles solo de Blender, sin deformación y excluidos del FBX: IK de pies y manos, polos de rodillas y codos.
- Pesos automáticos y corrección por script en hombros, codos, cadera, rodillas y tobillos. Prueba de deformación con poses extremas renderizadas.

### 6.6 Animación

- 30 fps. Cada clip es una Action independiente `Dorian_<Clip>` con rango propio, guardada en pistas NLA para revisarla en Blender.
- Estilo PS1: poses claras y siluetas fuertes, pocas claves (cada 3 a 5 fotogramas), transiciones simples. Funcional y legible en el juego.
- En el sitio: `Root` sin traslación horizontal ni giro.
- Pivote (decisión mía): `Root` es siempre la proyección de la cadera en el suelo, que coincide con el centro del collider del jugador. Tumbado, la cadera queda sobre `Root`, la cabeza unos 0,6 m adelante y los pies atrás. Las transiciones de pie, agachado y tumbado pivotan alrededor de la cadera, así el código no tiene que desplazar al personaje durante ellas.
- Zancadas ajustadas a las velocidades del juego para que los pies no patinen: caminar 2,4 m/s, correr 4,8, caminar atrás 1,2, agachado 1,3, arrastre 0,7 y deslizarse en cobertura 1,0. La duración de cada ciclo sale de su velocidad y su zancada, y queda anotada en el `LEEME.md`.
- Giros (decisión mía): ciclos de pasos en el sitio con torsión del cuerpo. El juego gira casi al instante, así que sirven para giros sobre el sitio sin desplazamiento.
- Salto (decisión mía): `Jump` cubre impulso y subida, `Fall` es el bucle en el aire y `Land` el aterrizaje. La cadera no sube en el clip: la altura la da la física del juego.
- Esquiva (decisión mía): rodada hacia adelante en el sitio, al estilo de MGS1. El código mueve al personaje durante la rodada (4,8 m/s sugerido).
- Daño, muerte y levantarse (decisión mía): `Death` cae boca abajo y la cadera puede desplazarse hasta 0,5 m porque después no hay movimiento. `GetUp` arranca de la pose final de `Death` (derribo) y termina de pie.
- Manos y pies plantados con IK en agachado, arrastre, cobertura y transiciones al suelo. Se hornea a los huesos de deformación antes de exportar.

| # | Clip | Bucle |
|---|---|---|
| 1 | Idle | Sí |
| 2 | Walk | Sí |
| 3 | Run | Sí |
| 4 | WalkBackward | Sí |
| 5 | TurnLeft | Sí |
| 6 | TurnRight | Sí |
| 7 | StartMove | No |
| 8 | StopMove | No |
| 9 | CrouchIdle | Sí |
| 10 | CrouchWalk | Sí |
| 11 | CrouchTurn | Sí |
| 12 | StandToCrouch | No |
| 13 | CrouchToStand | No |
| 14 | CrouchToProne | No |
| 15 | ProneIdle | Sí |
| 16 | CrawlForward | Sí |
| 17 | CrawlBackward | Sí |
| 18 | CrawlSideways | Sí |
| 19 | ProneTurn | Sí |
| 20 | ProneToCrouch | No |
| 21 | Jump | No |
| 22 | Land | No |
| 23 | Fall | Sí |
| 24 | Dodge | No |
| 25 | TakeDamage | No |
| 26 | Death | No |
| 27 | GetUp | No |
| 28 | CoverEnter | No |
| 29 | CoverIdle | Sí |
| 30 | CoverSidestep | Sí |
| 31 | CoverPeek | No |

El arrastre se ve pegado al suelo, avanzando con brazos y piernas alternados. `CrawlSideways` y `CoverSidestep` se hacen hacia la izquierda y se reflejan en Unity con Mirror. En cobertura, Dorian queda de espaldas a la pared, y `CoverPeek` asoma la cabeza y el hombro por el borde izquierdo.

### 6.7 Archivos y exportación

En el repo de Christmas Gear:

```
Tools/Blender/dorian/       scripts de generación por etapa y leeme
Tools/Blender/Dorian.blend  fuente editable (fuera de Assets para que Unity no lo importe)
Assets/Character/
  Models/       Dorian.fbx (mallas + armature, sin animaciones)
  Animations/   Dorian@Idle.fbx ... un FBX por clip (armature + animación)
  Textures/     PNG
  Materials/    materiales URP Simple Lit
  Exports/      paquete Dorian.unitypackage para copiar a otro proyecto
  Previews/     renders y hojas de fotogramas de cada animación
  LEEME.md      importación, velocidades y duraciones de cada clip
```

- Checkpoints numerados del `.blend` en `Tools/Blender/dorian/checkpoints/`, ignorados por git.
- Ajustes FBX: 1 unidad = 1 m, "Apply Scalings: FBX All", adelante -Z, arriba Y, sin "Add Leaf Bones", solo huesos de deformación, "Apply Transform" activado.
- Unity: un `AssetPostprocessor` en `Assets/Scripts/Editor` aplica la configuración al importar desde `Assets/Character`: rig Humanoid creado desde `Dorian.fbx`, clips que copian ese Avatar, bucles según la tabla, filtro Point en las texturas y materiales URP. Así la configuración es reproducible, como el resto del proyecto.
- Si algún clip no funciona como Humanoid, se explica a Axel antes de pasarlo a Generic.
- Commits solo con archivos propios de este trabajo, sin incluir los `.mat` que Axel tiene modificados.

### 6.8 Control de calidad

- Revisión por renders desde varios ángulos en cada etapa: silueta, proporciones, cara, orejas, manos, pies, ropa, topología.
- Cada animación se renderiza a una hoja de fotogramas y se revisa individualmente.
- Validación en Unity con el proyecto real (batchmode o Unity MCP): avatar Humanoid válido, 31 clips con su bucle, materiales y texturas sin referencias rotas, escala junto a un guardia de 1,85 m.
- Las pruebas EditMode existentes siguen pasando.
- Problemas visibles se corrigen antes de exportar.

### 6.9 Etapas y checkpoints

1. Auditoría del entorno (hecha, sección 3).
2. MCP instalado y verificado (requiere autorización).
3. Blockout: proporciones y silueta. Axel revisa los renders.
4. Modelo low-poly final. Axel revisa los renders ortográficos.
5. UV y texturas.
6. Rig y pesos. Axel revisa las poses extremas.
7. Animaciones en grupos: básicas, sigilo, arrastre, cobertura, adicionales. Checkpoint por grupo.
8. Exportación y validación en Unity.

Las revisiones de las etapas 3, 4 y 6 existen porque corregir proporciones después del rig cuesta mucho más.

## 7. Lo que queda al constructor

- Topología exacta, distribución de triángulos y forma de cada pieza dentro del presupuesto.
- Diseño de cada pose clave, timings y número de fotogramas de cada clip.
- Pintado de texturas y disposición de UV.
- Cómo se dividen los scripts de generación por etapa.
- Corrección de pesos y cualquier ajuste necesario para que la deformación funcione.
