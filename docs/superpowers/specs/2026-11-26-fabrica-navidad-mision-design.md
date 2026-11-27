# Diseño: misión de infiltración en la fábrica navideña

Fecha: 2026-11-26. Estado: aprobado por Axel. Arranque de la fase 1 autorizado.

Fuentes:
- `../concepto_juego_navideno_claude.md` (fuera del repo), actualizado el 2026-11-26 para permitir armas de juguete no letales.
- `2026-11-24-nivel-bosque-u3-design.md`: establece el estilo MGS1, el sigilo y los sistemas ya construidos.
- Informes de análisis del repositorio de 2026-11-26 (arquitectura, escena/recursos y pruebas).

Este documento gobern la nueva sección jugable. No reemplaza al bosque ni borra sus sistemas.

## 1. Intención

Añadir una misión completa de infiltración en una fábrica industrial navideña, jugable de principio a fin, con cinco etapas: acceso, infiltración, almacén de armamento, combate contra un guardia gigante y escape. La misión se integra con Dorian, los controles, la animación, el combate, la IA, el radar, la radio y el audio existentes.

La inspiración es la forma de jugar y la puesta en escena de Metal Gear Solid (1998): cámaras fijas por sala, sigilo Observable, alerta y cinematografía. No se copian nombres, modelos, música, diálogos ni recursos de esa franquicia.

## 2. Decisiones cerradas

1. La fábrica usa encuadres fijos en los pasillos y tercera persona en los cuartos, tipo MGS1. El bosque conserva su cámara actual de seguimiento.
2. El arsenal es de juguete y no letal: pistola de espuma, lanzador de bolas de nieve, rifle de espuma, granadas de humo y regalos explosivos ficticios de distracción. No hay armas de fuego reales.
3. El guardia gigante tiene modelo propio en Blender, animador y comportamiento independientes. No es un guardia normal escalado.
4. Se crea un pipeline Blender nuevo bajo `Tools/Blender/`; los archivos fuente `.blend`,UV, texturas y exportaciones FBX se organizan en `Assets/Art/Models/`. Los personajes actuales no se reemplazan.
5. El trabajo previo sin commitear se registró en tres commits baseline antes de esta misión (`e7ffcab`, `d867e41`, `f19c643`). Los cuatro fallos PlayMode preexistentes quedan documentados y no se atribuyen a esta misión.
6. La misión se implementa por fases; cada fase se verifica antes de continuar.

## 3. Alcance

**Dentro:** nueva escena `Fabrica.unity`, transición desde el bosque, cinco etapas jugables, cámaras de vigilancia, guardias con patrulla y reacción, obstáculos y escondites, puertas y paneles, documentos, arsenal no letal, jefe con patrones propios, alarma general, ruta alternativa de escape, cinemática final, audio ambiental y de combate, pruebas y build.

**Fuera:** cambios al sistema de movimiento del bosque, camera fija global, guardado en disco, gamepad, coleccionables, contenido de MGS, armas letales, reemplazo de Dorian o de los guardias actuales.

**Restricciones técnicas:** Unity 6000.6.0f1, URP 17.6, Input System solo teclado, AI Navigation, Test Framework, renderScale 0.4 con upscaling Point y MSAA 1. La escena se genera desde código; no se edita a mano.

## 4. Arquitectura

La misión se reparte en componentes pequeños. `Nucleo` contiene reglas puras y `Juego` los adaptadores de escena.

### 4.1 Estado y eventos de misión
- `Nucleo/EtapasFabrica.cs`: `EtapaFabrica` (Acceso, Infiltracion, Almacen, Jefe, Escape, Completada), condiciones de avance y estado de puertas/alarma.
- `Nucleo/MisionFabrica.cs`: FSM pura con `Avanzar`, `EtapaActual`, `PuertaBloqueada`, `AlarmaGeneral` y registradores de evento.
- `Juego/ControlMisionFabrica.cs`: singleton de escena que suscribe disparadores de volumen, checkpoints y interacciones; actualiza HUD y pide cortes de cámara.
- `Juego/EnlaceFabrica.cs`: componente opcional en la meta del bosque que carga `Fabrica` al terminar. `GestorJuego.SiguienteEscena` queda vacío por defecto para no romper pruebas actuales.

### 4.2 Cámara tipo MGS1
- Reutilizar `DirectorCamara`, `ZonaCamara` y `ModoCamara`. `ConstructorFabrica` crea volúmenes `Fija` y `MiraJugador` con prioridad por sala.
- `Movimiento.RetencionDireccion` ya evita girar al cortar; no se modifica.
- Las cinemáticas usan `CinematicaFabrica` con una `Camera` dedicada y devuelven el control al terminar, siguiendo el patrón de `Celda`.

### 4.3 Sigilo y vigilancia
- Reutilizar `Percepcion.Vision`, `Ruido`, `MedidorSospecha`, `CerebroGuardia`, `SistemaAlerta` y `DirectorAlerta`.
- `Juego/CamaraVigilancia.cs`: giro configurable, cono visible, detección con línea de visión,aviso a `DirectorAlerta`, desactivación por interacción y comportamiento distinto en alarma general.
- `Nucleo/Vigilancia.cs`: reglas puras de ángulo, alcance y tiempo de confirmación.
- `Juego/Cobertura` y `Juego/Escondite` se usan para cajas y maquinaria; se añaden volúmenes nuevos sin cambiar su contrato.

### 4.4 Interacción y exploración
- `Juego/Interactuable` como interfaz/base abstracta con `Mensaje`, `PuedeInteractuar` y `Ejecutar`.
- Implementaciones: `PuertaFabrica`, `PanelControl`, `InterruptorCamara`, `DocumentoFabrica`, `TerminalAlmacen`, `Recogible Munición`.
- Cada interacción responde con animación breve, sonido de `Sintetizador` y texto en HUD o radio.

### 4.5 Arsenal no letal
- `Nucleo/ArmaDatos.cs`: identificador, munición inicial y máxima, daño, ruido, alcance, tiempo de recarga y tipo (Espuma, Nieve, Humo, Señuelo).
- `Nucleo/Municion.cs` y `Nucleo/Disparo.cs`: estado y resultados puros.
- `Juego/ArmaFabrica.cs`: equipamiento, selección, animación de sacar/guardar, disparo y efectos.
- `Juego/ProyectilFabrica.cs`: trayectoria, impacto y reacción del guardia.
- `Controles.cs` añade selección con `1`-`5` y uso con `V`; `F` sigue siendo bola de nieve suelta y `X` el golpe cuerpo a cuerpo. Se conserva la prueba de teclas sin choque.
- Diferencia letal/no letal: todos los proyectiles son no letales; el combate cuerpo a cuerpo existente mantiene sus consecuencias actuales.

### 4.6 Jefe
- `Nucleo/CerebroJefe.cs`: fases Intro, Acechar, GolpePesado, Barrido, Recuperacion, Derrotado; patrones y ventanas de contraataque.
- `Nucleo/VidaJefe.cs`: puntos de vida y cambios de fase.
- `Juego/JefeGigante.cs` y `Juego/AnimadorJefe.cs`: adaptadores con pivotes propios, no dependen de `AnimadorPiezas`.
- La arena incluye pilares, cintas y contenedores para esquivar y romper líneas de ataque.

### 4.7 Audio
- Extender `Sintetizador` con zumbido industrial, cinta, servo de cámara, alarma, disparos de espuma, impacto de nieve, humo, radio militar y dos bucles musicales (infiltración y combate).
- `DirectorAudio` mantiene un solo punto de reproducción y hace fundidos entre música de infiltración y combate.

## 5. Escenario

`ConstructorFabrica.cs` generará `Assets/Scenes/Fabrica.unity` y `Fabrica_NavMesh.asset` con el mismo patrón que `ConstructorNivel`: raíz `Nivel`, sólidos estáticos, triggers, NavMeshSurface y cámara principal. La fábrica tendrá cinco sectores:

1. **Muelle exterior:** camiones, contenedores, muelles, guardias patrullando, puerta principal vigilada, acceso de mantenimiento y puntos ciegos de cámara.
2. **Línea de ensamblaje:** cintas, brazos mecánicos, cajas, pasillos estrechos y dos rutas (cinta y mantenimiento).
3. **Almacén de armamento:** estanterías, armas experimentales, munición, terminal de investigación y documentos narrativos.
4. **Zona central de producción:** arena del guardia gigante con maquinaria y obstáculos.
5. **Salida de emergencia:** oficinas, conductos, puertas que se bloquean durante la alarma y ruta alternativa de escape.

Decoración integrada: árboles, guirnaldas, luces, cajas de regalo y carteles industriales navideños, con tono militar serio.

Ajustes aprobados el 27/11: el recorrido no es una nave continua de 30 m, sino un pasillo central de 6 m con bahías laterales comunicadas por huecos y salas más pequeñas (arena de 16 m). Cada cámara de seguridad lleva un punto de vista en el suelo que cambia de color con su estado y un cono en el radar, para que se pueda planear la ruta desde los encuadres oblicuos. El primer puzle se hace evidente: montón de nieve junto al lector, flechas y señal `F` en el suelo, blanco más grande, aviso en HUD y radio con los pasos exactos.

Encuadres tipo MGS1, ajustados el 27/11 a petición de Axel: el recorrido se divide en 27 zonas. Los 14 tramos de pasillo usan encuadre fijo a 5,2 m del suelo, en diagonal y con FOV 45°, para que Dorian y los guardias se vean grandes; al cruzar el límite invisible el plano cambia en seco, sin fundidos ni seguimiento. Las 13 habitaciones (9 bahías laterales y 4 zonas de la arena) usan cámara en tercera persona que sigue a Dorian desde detrás, más alta en la arena para que quepa el gigante. No hay vistas cenitales de 90°. Cada estancia física tiene su propia capa de render y la cámara solo dibuja la capa donde está Dorian: no se puede ver otro pasillo ni otra bahía aunque esté geométricamente detrás de un hueco. Las cinco cámaras de seguridad se ven: cuerpo amarillo con lente roja que gira con el cono, aro en el suelo y haz que cambia de color. Bajo cada una hay un punto ciego de 1,2 m: al pasar pegado a la cámara, Dorian no es detectado. Fuera de las zonas (el bosque) la cámara sigue a Dorian con el oblicuo alto de siempre. El constructor, no la escena, es la única fuente de estas posiciones.

HUD y radar del 27/11: el recuadro de postura sustituye las palabras por una silueta de Dorian de pie, agachado, arrastrándose, en cobertura o con la caja; un ojo muestra si está expuesto (abierto), oculto (cerrado) o corriendo (exaltado, con rayos). Mantener Tab abre una ruleta con ocho segmentos (nieve, cinco armas, taser y caja); 1-5 resaltan el arma y V/F/G siguen siendo las teclas para usar cada objeto. El radar dibuja los muros en azul claro, los obstáculos en verde y unos bordes más vivos para diferenciarlos, además de guardias, cámaras y conos.

Presupuesto inicial: hasta 1200 GameObjects, 900 renderers y 16 luces. Sin postprocesado nuevo.

## 6. Fases y verificación

1. **Esqueleto y recorrido:** `ConstructorFabrica`, cinco sectores, NavMesh, cámaras fijas, FSM de misión, transición desde el bosque y HUD de objetivo. Verificar que Dorian recorre toda la fábrica y que los cortes de cámara no cambian su rumbo.
2. **Sigilo y vigilancia:** guardias en patrulla, cámaras giratorias, detección, investigación, alerta, cobertura y rutas alternas. Verificar detección, pérdida y regreso a patrulla.
3. **Arsenal:** modelos Blender, armas, munición, animaciones, efectos, sonidos y reacción enemiga. Verificar cada arma y que no haya armas letales nuevas.
4. **Jefe:** modelo Blender, animador propio, patrones, ventana de contraataque y derrota. Verificar que el combate es superable y que la arena permite esquivar.
5. **Escape y cierre:** alarma general, puertas bloqueadas, ruta alternativa, cinemática con control recuperado, audio final, tests, capturas y build.

Cada fase termina con tests focales, reconstrucción de escena, captura y revisión del consola antes de seguir.

### Primer puzle: lector de nieve

El acceso no se resuelve cruzando un pasillo. En el muelle hay un lector cerrado y una compuerta: Dorian debe recoger nieve de un montón con `E`, acercarse esquivando al guardia y a las cámaras, y lanzar una bola con `F`. El impacto abre la compuerta y permite avanzar a infiltración; el ruido del lanzamiento puede hacer que el guardia investigue. Hay un segundo montón de nieve para reintentar y una pila de regalos para ponerse una caja con `G`. La FSM guarda `AccesoAbierto` y no avanza desde `Acceso` sin el lector activado.

## 7. Riesgos

- El árbolbaseline ya no está limpio del todo: quedan fuera `Captures/`, `dev/`, `Assets/_Recovery/`, `.mcp.json`, `.superpowers/` y un icono de tutorial modificado. Ninguno es necesario para la misión.
- `AspectoPS1()` muta el asset URP compartido; `ConstructorFabrica` no debe duplicar esa mutación.
- Los cuatro fallos PlayMode preexistentes siguen en rojo; se reportan aparte en cada verificación.
- Los `.meta` de nuevos modelos FBX y `.blend` deben generarse antes de commitear la escena para no romper referencias.
- Blender no tenía pipeline previo en el repo; los scripts nuevos deben ser deterministas y reproduciblemente exportables.
