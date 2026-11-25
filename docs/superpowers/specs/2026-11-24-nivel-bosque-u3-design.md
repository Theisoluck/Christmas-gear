# Diseño: nivel del bosque nevado (entrega U3)

Fecha: 2026-11-24. Estado: borrador para aprobación de Axel.

Fuente del concepto: `../concepto_juego_navideno_claude.md` (fuera del repo, en la carpeta `U3`). Este documento no lo reemplaza: define solo la primera entrega.

## 1. Intención

Juego 3D corto de sigilo navideño inspirado en la forma de jugar de Metal Gear Solid 1. Dorian, un duende común, se infiltra en las instalaciones de una corporación que secuestró a Santa Claus.

La primera entrega es para la Unidad 3 de Desarrollo de Videojuegos (UTEZ). No hay rúbrica ni requisitos fijos del profesor. Debe ser un nivel corto que se pueda jugar de principio a fin y que demuestre el núcleo del juego: moverse con sigilo bajo cámaras fijas, evitar o neutralizar guardias y recuperarse de una alerta.

## 2. Objetivos, no objetivos y antiobjetivos

**Objetivos**
- Un nivel de 10 a 15 minutos en un bosque nevado que termina en la entrada de una base de la corporación.
- Se puede terminar sin ser visto y por al menos dos rutas distintas.
- Si descubren a Dorian, el jugador puede escapar, esconderse y recuperar el sigilo.
- Si un guardia atrapa a Dorian, se reinicia desde el último punto de control.
- Apariencia 3D de la época de PlayStation 1 con modelos originales.
- Se juega solo con teclado en una laptop común, a 60 cuadros por segundo.

**No objetivos de esta entrega** (quedan para después, no se descartan del juego): jefes, disfraces, inventario completo, otros objetos (cuerda, dulces, llaves, petardos, bastón, dispositivo contra cámaras), cámaras de seguridad, refuerzos y bloqueos de ruta, cinemáticas largas, música original (salvo la pista de suspenso de la alerta, sección 10), bosque con cambios permanentes, coleccionables, guardado en disco, escenarios de base y fábrica, gamepad.

**Antiobjetivos** (fallaría aunque funcione):
- Que se sienta como un shooter o que Dorian parezca un soldado experto o con poderes.
- Que los guardias detecten de forma injusta (a través de paredes, sin línea de visión o sin aviso previo).
- Que la cámara o los diálogos quiten el control a cada rato.
- Copiar nombres, música, sonidos, modelos o niveles de Metal Gear Solid (por ejemplo "Codec", "Soliton" o su sonido de alerta). Se toma la forma de jugar y el estilo general de la época, no su contenido.

## 3. Restricciones

- Motor: Unity 6 (6000.6.0f1), URP. Paquetes ya instalados que se usan: Input System, AI Navigation (NavMesh), Timeline, Test Framework. Esto cierra la decisión pendiente 8 del concepto (motor y plataforma: Unity, PC Windows).
- Control: solo teclado. Sin mouse para apuntar.
- Modelos: generados por script en Blender 5.2 (instalado en `C:\Program Files\Blender Foundation\Blender 5.2`) y exportados a Unity.
- Unity MCP está instalado como paquete pero su servidor no responde en esta sesión. Nada del flujo puede depender de él.
- Repo personal (`Axel-Solano-Castillo/Christmas-gear`). Los cambios sin commit de Axel en `Packages/` y `ProjectSettings/QualitySettings.asset` no se tocan ni se incluyen en commits ajenos.

## 4. Enfoques considerados

1. **Modelos en Blender por script y animación por piezas en Unity (elegido por Axel).** Scripts de Python construyen en Blender a los personajes y la escenografía con pocos polígonos y los exportan a FBX. Los personajes son piezas rígidas (cabeza, torso, brazos, piernas), como muchos juegos de PS1, y Unity las anima por código. Blender puede renderizar capturas de cada modelo sin abrir la interfaz, así que se revisan antes de pasarlos al juego. Costo: un paso de exportación extra.
2. **Todo construido por código dentro de Unity.** Una sola herramienta, pero formas más toscas y sin forma de revisar el resultado visual sin Unity MCP.
3. **Animación con esqueleto hecha en Blender.** Descartado: difícil de ajustar por script y no aporta a este estilo.

El aspecto de PS1 lo da en ambos casos un tratamiento visual en Unity (sección 9).

## 5. Controles (decisión pendiente 2, propuesta)

Movimiento relativo a la cámara: "adelante" lleva a Dorian hacia el fondo de la pantalla. Al cortar la cámara, Dorian conserva la dirección del mundo que llevaba mientras la tecla siga presionada. Al soltarla o cambiar de tecla, se recalcula con la cámara nueva.

| Acción | Tecla |
|---|---|
| Moverse | W A S D |
| Correr (mantener) | Shift izquierdo |
| Agacharse / levantarse | C |
| Arrastrarse / volver a agacharse | Z (desde agachado) |
| Pegarse a una cobertura / soltarse | Q (junto a una superficie marcada como cobertura) |
| Golpe por la espalda, recoger nieve, tomar una caja de regalo | E (contextual) |
| Lanzar bola de nieve | F |
| Ponerse o quitarse la caja de regalo | G |
| Avanzar diálogo de radio | Espacio o E |
| Pausa | Esc |

Las teclas se definen en un asset de Input System para poder cambiarlas sin tocar código. Rodar no se incluye. Entrar o salir de un arbusto no usa tecla (sección 6.1).

## 6. Sistemas de juego

### 6.1 Posturas y movimiento de Dorian
- Caminar (velocidad base), correr (más rápido y más ruidoso), agachado (lento, silencioso, más difícil de ver), arrastrado (muy lento, silencioso, casi invisible a distancia, cabe bajo huecos marcados).
- Pegado a cobertura: se desliza a lo largo de la superficie y queda fuera de la vista de quien está del otro lado.
- Escondite (arbustos densos): Dorian queda escondido al entrar caminando, sin tecla, y puede moverse dentro. Se ve más oscuro. Es invisible mientras un guardia no lo haya visto entrar. Al salir vuelve a ser visible.
- Caja de regalo: Dorian toma una (solo una) con E junto a un montón de regalos y se la pone o se la quita con G. Con la caja va agachado, no corre, no lanza nieve ni golpea. Quieto no lo ven. Moviéndose lo ven como si estuviera agachado y la sospecha sube a la mitad de velocidad. No sirve si un guardia lo vio ponérsela o durante la fase de Alerta. Hay montones en el sendero, el puesto de vigilancia y pasando la valla.
- Física con CharacterController. Sin salto.

### 6.2 Cámara
- Cambio pedido por Axel el 2026-11-24: la cámara por defecto es en tercera persona desde arriba, con ángulo fijo (unos 57 grados hacia abajo, sin girar con Dorian), que lo sigue con suavidad y adelanta el encuadre hacia donde camina. Lo grande que se interpone entre la cámara y Dorian, o que queda encima de él (techos, copas de los pinos), se vuelve semitransparente para indicar que está debajo y conserva su sombra.
- Las zonas con volumen de activación siguen disponibles para encuadres especiales (fija, fija que mira a Dorian o que sigue con otro ángulo), pero el nivel actual no usa ninguna.

### 6.2.1 Radar
- Pedido por Axel el 2026-11-24: radar pixelado en la esquina superior derecha, con el norte arriba y centrado un poco por delante de Dorian.
- Muestra obstáculos, pasos que se cruzan agachado o arrastrándose, escondites, a Dorian, a los guardias con su cono de visión (rojo en patrulla, amarillo con sospecha o búsqueda, rojo intenso en alerta, gris si están inconscientes) y la meta (la puerta de la base). No dibuja una ruta sugerida.
- Cortes instantáneos entre zonas, con margen para que no parpadee si Dorian se queda en el borde.

### 6.3 Guardias: percepción
- Vista: cono con distancia y ángulo, más comprobación de línea de visión. La distancia efectiva baja si Dorian está agachado, más si está arrastrado, y es cero dentro de un escondite.
- La vista no es instantánea: un medidor de sospecha sube mientras ven a Dorian, más rápido cuanto más cerca está. Lleno a la mitad pasa a Sospechando y lleno por completo a Alertado.
- Oído: correr emite ruido en un radio. Caminar emite un radio pequeño. Agachado y arrastrado no emiten ruido. El impacto de una bola de nieve emite ruido donde cae.
- Encontrar a un compañero inconsciente alerta al guardia.

### 6.4 Guardias: estados (del concepto)
1. **Patrullando:** recorre una ruta de puntos con pausas. Algunos guardias son fijos y solo miran en varias direcciones.
2. **Sospechando:** se detiene, voltea hacia el estímulo y muestra un signo de interrogación sobre la cabeza.
3. **Investigando:** camina al punto del estímulo, mira alrededor y, si no encuentra nada, pasa a Regresando.
4. **Alertado:** vio a Dorian. Muestra un signo de exclamación, avisa a los demás y lo persigue. Si lo alcanza, Dorian es atrapado.
5. **Buscando:** perdió de vista a Dorian. Revisa puntos cercanos a la última posición conocida durante un tiempo.
6. **Regresando:** vuelve a su ruta o a su puesto y retoma Patrullando.

Alerta global: cuando un guardia pasa a Alertado, el nivel entra en fase de alerta y los demás guardias pasan a Buscando hacia esa posición. Si nadie ve a Dorian durante un tiempo, pasa a fase de evasión (siguen buscando) y después vuelve a normal (todos regresan). El HUD muestra la fase y un temporizador.

Movimiento de los guardias con NavMesh.

### 6.5 Neutralización
- Golpe por la espalda: con E, si Dorian está detrás del guardia dentro de un ángulo y una distancia, y el guardia no está en Alertado. Hay una animación corta que hace poco ruido. El guardia queda inconsciente unos 60 segundos y luego despierta en Sospechando.
- Cuerpos: un guardia inconsciente que cae dentro o detrás de un escondite no lo ve nadie. Arrastrar cuerpos queda fuera de esta entrega (sección 13).
- Bolas de nieve: Dorian lleva hasta 3 y las recoge en montículos de nieve con E. F las lanza en arco hacia donde mira. Si caen, hacen ruido y atraen guardias (distracción). Si golpean a un guardia, lo ponen en Sospechando hacia el origen. No noquean.

### 6.6 Derrota y puntos de control
- Taser: un guardia en Alertado que ve a Dorian a 4 m o menos se detiene y carga el taser 0.8 s (chispa azul que parpadea en la mano y zumbido). Si sigue viéndolo a 5 m o menos, dispara un rayo y lo atrapa. Si Dorian rompe la línea de visión, se aleja más de 5 m o se esconde de verdad, falla y el guardia espera 1.5 s antes de intentarlo otra vez. Noquearlo cancela la carga.
- Ser atrapado por un guardia en Alertado (por contacto o por el taser) provoca una pantalla breve de derrota y el reinicio desde el último punto de control.
- De 2 a 3 puntos de control invisibles por volumen, al entrar a ciertas zonas. Al reiniciar se restablecen guardias y bolas de nieve al estado de ese punto.
- Sin guardado en disco en esta entrega. Esto cierra la decisión pendiente 7 solo para la U3.

### 6.7 Radio
- Dorian habla con Sebastian, un duende veterano que fue jefe del taller. Hay cinco llamadas, una por zona, y cada zona tiene su estación y frecuencia: CLARO NORTE 118.20, PINO VIEJO 121.45, CABAÑA 124.85, ALAMBRADA 127.30 y BASE GRIS 130.05. Detalle: `docs/superpowers/specs/2026-11-24-radio-estaciones-retratos-design.md`.
- La llamada de la zona 1 se abre al empezar. Las demás, al cruzar el volumen de su zona. Cada una suena una sola vez por partida, también tras reaparecer. Si el jugador cruza durante una alerta, la llamada espera a que la alerta vuelva a Normal.
- Pantalla de radio: estática y dial que se mueve de la frecuencia anterior a la nueva, retratos pixelados de 32x32 que parpadean, mueven la boca al hablar y tienen interferencias, y texto que se escribe letra por letra. Espacio o E completa la línea o pasa a la siguiente. Al colgar suena un chasquido. El juego se pausa durante la radio.
- Los diálogos viven en los componentes `DisparadorRadio` de la escena, que escribe `ConstructorNivel`. El texto es un borrador para que Axel lo apruebe (sección 12).

### 6.8 Interfaz
- Pantalla de título: Jugar y Salir. Pausa: Continuar, Reiniciar desde punto de control y Salir al título.
- HUD mínimo: postura (incluye "Escondido" y "Con caja"), número de bolas de nieve, "Caja: G" si lleva una caja sin ponérsela, aviso de acción contextual ("E: Golpear") y fase de alerta con temporizador. El radar va aparte (sección 6.2.1).
- Pantalla final: "Fin de la demo" al llegar a la puerta de la base.

## 7. Nivel: bosque nevado

Cinco zonas en secuencia, con una ruta alternativa en las dos del medio:

1. **Claro inicial:** radio de apertura. Se aprende a caminar, agacharse y arrastrarse bajo un tronco caído. Sin guardias.
2. **Sendero:** un guardia patrulla. Hay arbustos para esconderse y montículos de nieve. Es el tutorial del sigilo y de las bolas de nieve. Punto de control al salir.
3. **Puesto de vigilancia:** una cabaña con dos guardias, uno que patrulla y otro fijo. Ruta A: pasar detrás de la cabaña con cobertura. Ruta B: rodear por un arroyo congelado bajo un puente arrastrándose.
4. **Valla de la base:** un guardia patrulla a lo largo de la valla. Ruta A: un hueco bajo la valla para pasar arrastrado. Ruta B: distraerlo y pasar por la puerta lateral. Punto de control al entrar.
5. **Entrada de la base:** un guardia fijo frente a la puerta y radio corta. Llegar a la puerta termina el nivel.

Total: 4 guardias. La distribución exacta se ajusta al probarlo.

## 8. Arte

- Estilo PS1 general con diseños originales: pocos polígonos (personajes de unos 300 a 800 triángulos), texturas de 32 a 128 px con filtro sin suavizado, colores planos o con colores por vértice.
- **Dorian:** duende pequeño, gorro largo, orejas puntiagudas, uniforme de trabajo de taller. Más bajo que los guardias, lo que refuerza el sigilo.
- **Guardias:** más grandes, uniforme oscuro de la corporación, casco y linterna en el pecho. El logotipo es genérico y original.
- **Escenografía:** pinos, rocas, tronco caído, arbustos, montículos de nieve, cabaña, puente, valla con puerta, fachada de la base, cajas.
- Pipeline: scripts de Python en `Tools/Blender/` generan cada modelo, lo exportan a FBX en `Assets/Art/Models/` y renderizan una captura en `Tools/Blender/previews/` para revisión. Los personajes se exportan por piezas jerárquicas con el pivote en cada articulación.

## 9. Tratamiento visual PS1 en Unity

- Render a baja resolución (unos 320 a 480 px de alto) escalado sin suavizado a pantalla completa.
- Shader propio para los materiales del juego con vértices ajustados a una cuadrícula de pantalla (el temblor típico de PS1) e iluminación simple.
- Niebla de distancia blanca o azulada que también oculta el borde del nivel.

## 10. Audio

Todo el audio se sintetiza por código (`Sintetizador.cs`), sin archivos externos ni sonidos de MGS. `DirectorAudio` lo reproduce.

- Hecho: pasos de Dorian según postura (correr suena más fuerte y seguido, con la caja casi no suena), pasos de los guardias en 3D, zumbido de carga y disparo del taser.
- Hecho: música de suspenso en bucle de 8 s que entra durante la alerta y la evasión, y baja al volver a Normal, en pausa o con la radio.
- Pendiente: viento ambiental, avisos de sospecha y alerta, golpe, impacto de bola de nieve y sonido de radio.

## 11. Construcción y verificación

- Las escenas se arman con scripts de editor (menús de Unity que construyen el nivel desde datos y prefabs), para no depender de Unity MCP y poder regenerarlas.
- Pruebas con Unity Test Framework:
  - EditMode: transiciones de estados del guardia, cálculo de visión (cono, distancia, posturas), ruido, alerta global, movimiento relativo a la cámara y retención de dirección.
  - PlayMode: Dorian entra en un escondite y el guardia no lo ve, un golpe por la espalda deja inconsciente, ser atrapado reinicia en el punto de control.
- Se ejecutan en modo batch (`Unity.exe -batchmode -runTests`), lo que exige que el editor esté cerrado. Si Axel tiene Unity abierto, se le pide correrlas desde el Test Runner.
- Criterios de aceptación: el nivel se completa sin ser visto por ambas rutas. Una alerta se puede evadir hasta volver a normal. Ser atrapado reinicia bien. Funciona a 60 cuadros por segundo con solo teclado.

## 12. Pendiente de Axel

- Si el título del juego aparece en la pantalla de título (decisión pendiente 1) y cuál es.
- Aprobar el borrador de los diálogos de radio.

## 13. Plazo, etapas y recortes

La entrega es en menos de una semana (respuesta de Axel del 2026-11-24). Por eso quedan fuera desde ya: asomarse con cambio de cámara (sí se mantiene pegarse a la cobertura), arrastrar cuerpos (un cuerpo se oculta solo si cae dentro o detrás de un escondite) y el tramado o reducción de colores.

Orden de construcción. Cada etapa deja el juego jugable:

1. **Núcleo con figuras simples:** movimiento y posturas, cámaras por zona, guardias con percepción, estados y alerta global, derrota y puntos de control, y el nivel armado con bloques.
2. **Sigilo completo:** escondites, cobertura, golpe por la espalda, bolas de nieve, HUD, título, pausa y pantalla final.
3. **Arte:** modelos de Blender y tratamiento visual PS1.
4. **Cierre:** radio, audio, compilación de Windows y revisión final.

Si el tiempo no alcanza, se recorta en este orden: cobertura, audio salvo los avisos de sospecha y alerta, radio salvo la de apertura, y detalle de animación.

Decisiones de quien diseña (Axel puede corregirlas):
- **Qué se entrega:** el proyecto en el repo y un ejecutable de Windows en `Build/` (ignorado por git). El criterio de 60 cuadros por segundo se mide en la computadora de Axel. El render a baja resolución deja margen para gráficos integrados.
- **Duración:** manda el número de guardias (4) y la estructura de 5 zonas. Los 10 a 15 minutos son una estimación para alguien que juega por primera vez, no un requisito.
- **Revisión de Axel:** dos puntos. Al terminar la etapa 1 juega el núcleo. En la etapa 3 revisa las capturas de los modelos antes de integrarlos. El texto de la radio se le presenta junto con la etapa 4. Nada más bloquea el avance.
- **Pruebas sin Axel:** se priorizan pruebas automáticas en PlayMode y capturas de la escena generadas por script (cámara de cada zona) para verificar encuadres sin Unity MCP.

## 14. Lo que decide quien construye

Valores exactos (velocidades, distancias, tiempos), estructura de scripts y carpetas dentro de `Assets/`, cómo se implementa el render a baja resolución en URP, formato de los datos del nivel, colores y texturas concretas dentro del estilo descrito, y la disposición exacta de los elementos del nivel.
