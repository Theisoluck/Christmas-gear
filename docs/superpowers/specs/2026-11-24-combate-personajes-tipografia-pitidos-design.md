# Diseño: combate cuerpo a cuerpo, personajes refinados, tipografías y pitidos de radio

Fecha: 2026-11-24. Complementa `2026-11-24-nivel-bosque-u3-design.md`, `2026-11-24-arbustos-cajas-taser-audio-design.md` y `2026-11-24-radio-estaciones-retratos-design.md`.

## 1. Intención

Pedido de Axel: que el juego se sienta más serio y cinematográfico, con estética militar y de infiltración, sin perder el tono navideño ni copiar contenido de otros juegos. Son cuatro trabajos independientes:

1. Pitidos de radio: un sonido electrónico corto y repetido mientras un personaje habla, como los diálogos de juegos retro con texto que avanza letra por letra.
2. Tipografías: sustituir la fuente por defecto de Unity por fuentes sobrias y consistentes en todas las pantallas.
3. Personajes y animación: personajes con más detalle y proporciones adultas, y animaciones fluidas (sobre todo el sometimiento, que hoy es un salto de un cuadro a otro).
4. Combate cuerpo a cuerpo: golpes en combo, bloqueo del guardia, sujetar y arrastrar, interrogar, estrangular o matar, y recoger el taser de un guardia caído para un solo tiro.

Orden de trabajo: 1, 2, 3 y 4. Cada parte se puede publicar por separado.

## 2. Estado actual (lo que el diseño toca)

- `Guardia.Noquear()` (`Assets/Scripts/Juego/Guardia.cs`) acuesta al guardia de golpe: `Visual.localRotation = Euler(-90,0,0)` en un cuadro. No hay animación de sometimiento.
- `Jugador.IntentarGolpe()` noquea al instante a un guardia por la espalda con E (`DistanciaGolpe` 1.4 m, `AnguloGolpe` 70°).
- `CerebroGuardia`: un inconsciente despierta a los 60 s (`TiempoInconsciente`) y un compañero que lo ve investiga (`VerCompaneroCaido`).
- Los guardias solo atacan con el taser (`CargaTaser`: alcance 4 m, carga 0.8 s, espera 1.5 s).
- Personajes de piezas rígidas en `FabricaPersonajes`, con pivotes solo en hombro y cadera, y texturas de 32 px de `Texturas.cs`. `AnimadorPiezas` balancea piernas y brazos según la velocidad.
- `Interfaz` es IMGUI sobre un lienzo virtual de 640x360 con la fuente por defecto.
- `LlamadaRadio` escribe 40 letras por segundo y `DirectorAudio` sintetiza todos los sonidos con `Sintetizador`.

## 3. Decisiones de Axel

- Defensa y combate: golpes cuerpo a cuerpo (puñetazos y patadas), un combo de tres golpes que derriba, sujetar por detrás y arrastrar, interrogar mientras sujeta, estrangular hasta dejar inconsciente o matar, y recoger el arma del guardia, que sirve para un solo tiro y luego queda inútil.
- Interrogatorio: el guardia dice dónde está Santa.
- Personajes: "piezas refinadas", todo por código, más piezas, proporciones adultas y texturas de 128 px.
- Enfoque técnico A: ampliar lo existente (reglas probadas en `Nucleo`, poses por código en `AnimadorPiezas`), sin dependencias nuevas.

## 4. Objetivos, no objetivos y antiobjetivos

**Objetivos**
- Cada acción de combate tiene animación con transición suave, sin saltos de un cuadro.
- El sigilo sigue siendo la forma más segura de avanzar: el combate abierto hace ruido y el guardia alertado bloquea de frente.
- Toda la interfaz usa dos fuentes, aplicadas en un solo lugar.
- Los pitidos suenan solo mientras aparecen letras y paran al completarse la línea.

**No objetivos**
- Sangre, gore o desmembramiento. Matar se muestra como un guardia que cae y queda inmóvil.
- Armas de fuego, munición o recarga. El único arma recogible es el taser de un solo tiro.
- Modelos con malla y esqueleto, Animator o clips de animación.
- Doblaje o voces grabadas.

**Antiobjetivos** (fallaría aunque funcione)
- Que el combate sea más fácil que esconderse: si se puede limpiar el nivel a golpes, el juego deja de ser de sigilo.
- Que los personajes imiten a un personaje existente de otro juego. El aspecto es original: Dorian es un duende con equipo de infiltración y los guardias son seguridad de la corporación.
- Que un control nuevo rompa uno existente (E sigue recogiendo nieve y tomando la caja).

## 5. Enfoques considerados

- **A. Ampliar lo existente (elegido).** Reglas puras en `Nucleo` con pruebas EditMode y poses por código con interpolación suave en `AnimadorPiezas`. No agrega dependencias y respeta que todo se construye desde `ConstructorNivel`.
- B. Animator de Unity con clips: es estándar, pero hay que crear y mantener clips como assets para piezas sueltas, se prueba peor y rompe la regla de construir todo desde código.
- C. Paquete Animation Rigging: la cinemática inversa daría agarres más naturales, pero agrega una dependencia que no hace falta con piezas rígidas.

## 6. Diseño

### 6.1 Pitidos de radio

- `Sintetizador.Pitido(float frecuencia)`: onda cuadrada suavizada de 35 ms, ataque de 2 ms y caída exponencial. Sin ruido para que no se confunda con la estática.
- Tono por hablante: Dorian 620 Hz, Sebastian 330 Hz y guardia interrogado 440 Hz. Cualquier otro hablante usa 500 Hz. Cada pitido varía ±4% al azar para no sonar mecánico.
- Regla pura `PitidoTexto` en `Nucleo`: recibe el texto y la cantidad de letras visibles antes y después del cuadro. Indica si suena un pitido: uno cada dos letras nuevas, sin contar espacios ni signos de puntuación. Si en un cuadro aparecen varias letras, suena como máximo un pitido.
- `DirectorAudio` agrega una fuente de audio propia (`vozRadio`), 2D, con volumen 0.35, separada de `efectos` y `musica`. Así cortar la estática no corta los pitidos y al revés.
- Cuando el jugador completa la línea con Espacio, cambia de línea o termina la llamada, `vozRadio.Stop()`. Con la pausa, se detiene igual que el resto del audio de la radio.
- El interrogatorio (6.4) usa el mismo mecanismo y el tono del guardia.

### 6.2 Tipografías

- Dos fuentes con licencia SIL Open Font License, descargadas del repositorio oficial de Google Fonts y guardadas en `Assets/Art/Fuentes` junto con su `OFL.txt`:
  - **Barlow Condensed SemiBold**: título, menús, instrucciones, carteles de estado (ALERTA, EVASIÓN) y acciones disponibles.
  - **Share Tech Mono**: radio (estación, frecuencia, hablante y diálogo), radar, contador de bolas y textos de interrogatorio.
- `Interfaz` recibe dos campos `Font` (`FuenteTitulos`, `FuenteMono`) que asigna `ConstructorNivel`. Si faltan, usa la fuente por defecto para no romper las pruebas. Todos los `GUIStyle` se crean en `Asegurar()` a partir de estas dos fuentes, y ningún otro lugar define tamaños de letra.
- Jerarquía: título 34, encabezados 18, texto 12, letra pequeña 10, en unidades del lienzo virtual. Los títulos van en mayúsculas con espaciado, y los colores siguen la paleta actual (blanco azulado y rojo de alerta).
- Se revisan todas las pantallas: título, juego, pausa, radio, captura y victoria.

### 6.3 Personajes refinados y sistema de poses

**Aspecto (original):**
- Dorian: traje de infiltración verde oliva oscuro con arnés, cinturón con bolsillos, guantes y botas, bufanda roja y blanca como toque navideño, orejas puntiagudas y gorro de duende en rojo apagado. Mantiene su altura de 1.4 m.
- Guardias: seguridad corporativa con casco con visera, pasamontañas, chaleco con placas y bolsillos, rodilleras, guantes, botas, funda del taser en la cadera y parche amarillo de la corporación en el hombro. Mantienen 1.85 m y su colisionador.

**Articulaciones:** hombro, codo, cadera, rodilla, cuello y torso. Cada una es un pivote vacío del que cuelgan sus piezas, como hoy. `AnimadorPiezas` gana referencias a codos, rodillas, cabeza y torso. Al caminar, las rodillas y los codos se doblan con un desfase de la fase, así el paso deja de verse como de tijera.

**Texturas:** `Texturas.cs` genera las suyas a 128 px con tejido, costuras, desgaste y un degradado de oclusión horneado. Se agregan los patrones `Chaleco` y `Cuero`. Siguen en modo de filtrado `Point` para mantener la coherencia con el nivel.

**Sistema de poses (`Nucleo/Poses.cs` y `Juego/AnimadorPiezas.cs`):**
- Una `Pose` guarda la rotación local de cada articulación y el desplazamiento del torso.
- Una `Secuencia` es una lista de poses con su tiempo. Se interpola con suavizado (`smoothstep`) entre claves, y la interpolación es pura y probada.
- `AnimadorPiezas.Reproducir(secuencia)` mezcla la secuencia sobre el ciclo de caminar con un peso que entra y sale en 0.12 s. `Mantener(pose)` conserva una pose en bucle, con una respiración leve.
- Secuencias: golpe 1 (directo), golpe 2 (cruzado), patada, bloqueo, recibir golpe (tambaleo), sujetar (Dorian y guardia), estrangular (con forcejeo), caer inconsciente (rodillas, torso y suelo con un pequeño rebote en 0.7 s), quedar en el suelo (respira si está inconsciente, inmóvil si está muerto), levantarse al despertar (1 s), arrastrar y disparar el taser.
- `Guardia.Noquear()` y `Despertar()` reproducen la secuencia de caída o de levantarse en vez de cambiar la rotación en un cuadro. El colisionador cambia al final de la caída.

### 6.4 Combate cuerpo a cuerpo

**Controles (en `Controles.cs`):**

| Tecla | Acción |
|---|---|
| X | Golpe. Tres pulsaciones seguidas forman el combo: directo, cruzado y patada |
| E (por la espalda) | Sujetar al guardia (reemplaza al noqueo instantáneo) |
| E (junto a un guardia caído con taser) | Tomar su taser |
| V | Disparar el taser recogido |
| Mientras sujeta: moverse | Arrastrarlo, a 0.9 m/s |
| Mientras sujeta: mantener E | Estrangular. A los 2.5 s queda inconsciente y Dorian lo suelta |
| Mientras sujeta: H | Interrogar |
| Mientras sujeta: X | Matar |
| Mientras sujeta: Q | Soltar |

**Combo (`Nucleo/Combo.cs`):** cada golpe abre una ventana de 0.6 s para el siguiente. Si se pasa, el combo vuelve a cero. Los golpes 1 y 2 aturden al guardia durante 0.7 s: no se mueve, no dispara y su carga de taser se cancela. El tercer golpe lo deja inconsciente con la secuencia de caída. Si el aturdimiento termina antes del siguiente golpe, el guardia pasa a Alertado.

**Bloqueo (defensa):** un guardia Alertado, no aturdido y que mira a Dorian (a menos de 60° de su frente) bloquea el golpe. Dorian retrocede 0.4 s, el combo vuelve a cero y el guardia sigue cargando su taser. Por eso el combo funciona por sorpresa o de costado, no contra un guardia que ya te enfrenta.

**Ruido:** cada golpe emite ruido de radio 4 m (`BusRuido.Emitir`), la patada final 5 m y el disparo del taser 6 m. Sujetar, arrastrar, estrangular, interrogar y matar son silenciosos.

**Sujeción (`Nucleo/Sujecion.cs`):** máquina de estados Libre, Sujetando, Estrangulando y Terminada. Solo se puede sujetar por la espalda con las mismas reglas que hoy usa el noqueo (`Vision.DesdeAtras`, 1.4 m, 70°) a un guardia que no esté Alertado, inconsciente ni muerto. Si Dorian no actúa, el guardia se suelta a los 6 s y queda Alertado. Soltar el estrangulamiento antes de los 2.5 s deja el progreso donde estaba y el contador de escape sigue corriendo. Mientras sujeta, Dorian no puede agacharse, arrastrarse, ponerse en cobertura, usar la caja ni lanzar nieve. Otros guardias que vean a Dorian lo detectan como siempre.

**Uso de E (call de Claude):** una pulsación de E sujeta. El estrangulamiento solo empieza si E se suelta después de sujetar y se vuelve a mantener, así una pulsación larga no sujeta y estrangula a la vez, y queda tiempo para interrogar o matar. Junto a un guardia caído que aún tiene su taser, la primera E toma el taser y la siguiente sujeta el cuerpo. E sigue avanzando la radio solo cuando la radio está abierta, como hoy.

**Escape (call de Claude):** si el guardia se suelta a los 6 s, empuja a Dorian (tambaleo de 0.5 s sin control) y pasa a Alertado con las reglas actuales de `CerebroGuardia`. No hay estado nuevo para esto.

**Daño a Dorian (call de Claude):** los guardias no atacan cuerpo a cuerpo. La secuencia "recibir golpe" es solo del guardia aturdido. Dorian solo pierde con el taser, como hoy.

**Reaparición:** atrapar a Dorian recarga la escena (`GestorJuego.Recargar`), así que los guardias vuelven a su estado inicial y el taser recogido se pierde. No se guarda estado de combate entre reapariciones.

**Interrogar:** el guardia dice una línea de texto sobre su cabeza con pitidos (6.1). La línea indica dónde está Santa (texto del contenido del juego, en la tabla de líneas de `GestorJuego`). Decisión de Axel: el radar deja de mostrar la meta desde el inicio. Al terminar el primer interrogatorio, la meta aparece con un pulso de 2 s y queda marcada el resto del nivel. Este estado se guarda junto al punto de control en `GestorJuego`, igual que las llamadas vistas, y se olvida con `ReiniciarPartida`. Las llamadas de Sebastian siguen dando la dirección general. Cada guardia solo se interroga una vez. La segunda vez responde "Ya te dije todo".

**Matar:** nuevo estado `EstadoGuardia.Muerto`. Reproduce la caída sin respiración y nunca despierta. Decisión de Axel: si un compañero encuentra un cuerpo muerto, salta de inmediato la alerta general (`DirectorAlerta`). Si lo encuentra inconsciente, solo investiga, como hoy (`VerCompaneroCaido`). Así matar es permanente pero arriesgado si el cuerpo no se esconde.

**Arrastrar y esconder cuerpos:** un cuerpo (inconsciente o muerto) se puede sujetar con E y arrastrar. Si queda dentro de un arbusto (`Escondite.Contiene`), los compañeros no lo descubren.

**Taser recogido (`Nucleo/ArmaRecogida.cs`):** un guardia inconsciente o muerto suelta su taser. Dorian lo toma con E y el HUD muestra "TASER 1". Con V dispara en línea recta hasta 6 m: el primer guardia que alcanza queda inconsciente. Después el HUD muestra "TASER INUTILIZADO" durante 2 s y el arma desaparece. Solo se lleva uno a la vez, y al reaparecer en un punto de control se pierde.

## 7. Pruebas

- EditMode: `PitidoTexto` (cada dos letras, sin espacios ni signos, como máximo uno por cuadro), interpolación de `Secuencia`, `Combo` (ventana, reinicio, tercer golpe), `Sujecion` (estrangular a 2.5 s, escape a 6 s, soltar), `ArmaRecogida` (un tiro y queda inútil), `CerebroGuardia` con `Muerto` (no despierta), texturas de 128 px y controles nuevos sin choques de teclas.
- PlayMode: pitidos durante una llamada y silencio al completar la línea, `Interfaz` con fuentes asignadas, sujetar y estrangular deja Inconsciente, matar deja Muerto tras 60 s, el radar oculta la meta al inicio y la muestra tras interrogar (se ajustan las pruebas de `RadarPlayTests` que esperan la meta visible), el combo derriba a un guardia que no está alertado, el bloqueo de un guardia alertado de frente, y el taser recogido derriba y queda inútil.
- Se actualizan las pruebas existentes que usan `IntentarGolpe` para el nuevo flujo de sujetar y estrangular.
- Verificación visual en el editor con capturas de los personajes y de cada secuencia.

## 8. Calls del constructor (decididas por Claude, Axel puede corregirlas)

Fuentes concretas, teclas, tiempos (combo 0.6 s, aturdimiento 0.7 s, estrangular 2.5 s, escape 6 s), radios de ruido, tonos de pitido, volumen 0.35, alcance del taser de 6 m, pulso de 2 s al revelar la meta, uso de E, escape del guardia y daño a Dorian (sección 6.4). Son valores iniciales que se ajustan al probar.

## 9. Queda al constructor

Proporciones exactas de cada pieza, ángulos de cada pose, diseño de los patrones de textura y redacción de las líneas de interrogatorio dentro del tono del juego.
