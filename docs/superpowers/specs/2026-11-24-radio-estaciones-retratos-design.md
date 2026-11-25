# Diseño: radio con estaciones, retratos animados y Sebastian

Fecha: 2026-11-24. Complementa `2026-11-24-nivel-bosque-u3-design.md` (secciones 6.7 Radio y 12 Pendiente de Axel).

## 1. Intención

Pedido de Axel: definir bien las caras de la radio, sus animaciones, la frecuencia por la que se habla y una estación por zona, como si Dorian sintonizara una radio al avanzar de fase. Hoy la radio son dos rectángulos de color sin animación, sin frecuencia y con solo dos llamadas (apertura y base). El objetivo es que la radio se sienta como un aparato dentro del mundo y que el jugador sepa en qué tramo del bosque está.

## 2. Decisiones de Axel

- Al cruzar a la zona siguiente, la radio sintoniza la estación de esa zona y llama el contacto (opción "Llamada al entrar").
- El contacto es un duende veterano, exjefe del taller, que escapó antes y guía a Dorian. Se llama **Sebastian**. Esto cierra el primer punto de la sección 12 del diseño de la U3.
- Animaciones, las cuatro: caras vivas (boca al hablar, parpadeo, el que no habla más oscuro), sintonizar al llamar (estática y dial que avanza, chasquido al colgar), texto letra por letra (Espacio completa y otro Espacio avanza) y ruido en las caras (líneas de barrido e interferencia leve).
- Caras: retratos pixelados de 32x32 dibujados por código y ampliados sin suavizado.
- Cinco llamadas, una por zona, cada una suena una sola vez aunque Dorian reaparezca:

| Zona | Estación | Frecuencia | Cuándo |
|---|---|---|---|
| 1 Claro | EST. CLARO NORTE | 118.20 | Al empezar (desde el título) |
| 2 Sendero | EST. PINO VIEJO | 121.45 | Al cruzar después del tronco caído |
| 3 Puesto | EST. CABAÑA | 124.85 | Al llegar al puesto de vigilancia |
| 4 Valla | EST. ALAMBRADA | 127.30 | Al acercarse a la valla |
| 5 Base | EST. BASE GRIS | 130.05 | Frente a la base (reemplaza a la llamada actual) |

## 3. Objetivos, no objetivos y antiobjetivos

**Objetivos**
- La pantalla de radio muestra los retratos de Dorian y Sebastian, la frecuencia y el nombre de la estación, y un dial.
- Cada llamada abre con la sintonización y cierra con un chasquido.
- Los textos se pueden leer bien a 640x360 virtuales y con solo teclado.

**No objetivos** (esta entrega)
- Voces grabadas o sintetizadas que digan el texto.
- Abrir la radio a voluntad o cambiar de estación con una tecla.
- Más de cinco llamadas o llamadas que cambien según lo que haga el jugador.
- Cabezas 3D o retratos de otros personajes.

**Antiobjetivos**
- Copiar la radio de Metal Gear Solid: ni el nombre "Codec", ni su frecuencia 140.85, ni su sonido de llamada, ni su distribución exacta. Se toma la idea de hablar por radio con retratos, no su contenido.
- Interferencia tan fuerte que cueste leer el texto o ver las caras.
- Que una llamada interrumpa al jugador en plena alerta (ver 5.4).

## 4. Enfoques considerados

1. **Retratos pixelados por código en la interfaz IMGUI actual** (elegido por Axel). Encaja con `Texturas.cs` y con `Interfaz.cs`, se anima cambiando cuadros de textura y no cuesta rendimiento.
2. Cabezas 3D de las piezas del juego filmadas con una cámara aparte. Descartado: las piezas simples dan poca expresión, exige otra cámara y una textura de render.
3. Migrar la interfaz a UI Toolkit o uGUI con sprites. Descartado: cambia la arquitectura de toda la interfaz para una sola pantalla.

## 5. Cómo funciona

### 5.1 Pantalla de radio

Se mantiene el fondo oscuro de hoy. Arriba al centro: "RADIO", la frecuencia (por ejemplo `124.85`) y el nombre de la estación. Debajo, un dial horizontal de 118.00 a 131.00 con una marca en la frecuencia actual. A la izquierda el retrato de Dorian, a la derecha el de Sebastian, con su nombre debajo. Abajo, el cuadro de texto con el nombre de quien habla y la línea, y la ayuda "Espacio: continuar".

```
+------------+      RADIO      +------------+
|  retrato   |     124.85      |  retrato   |
|   Dorian   |   EST. CABAÑA   | Sebastian  |
|            |  118 ==|=== 131 |            |
+------------+                 +------------+
    Dorian                         Sebastian
+---------------------------------------------+
| SEBASTIAN                                   |
| Ese es el puesto de vigilancia. Tienes dos_ |
+---------------------------------------------+
            Espacio: continuar
```

### 5.2 Retratos

- 32x32 píxeles, generados por código y siempre iguales (como `Texturas.cs`), con filtro sin suavizado y ampliados al tamaño del recuadro.
- Dorian: duende joven, gorro verde con punta, orejas puntiagudas, cara de piel clara, sin barba, cejas de preocupación.
- Sebastian: duende mayor, gorro rojo gastado con un parche, barba blanca corta, cejas pobladas, audífonos de radio sobre el gorro.
- Cuadros por personaje: boca cerrada, boca entreabierta y boca abierta, cada uno con ojos abiertos, más una variante de ojos cerrados para el parpadeo.
- Un retrato por cuadro se genera una vez y se guarda en caché. Como el juego se detiene durante la radio (`Time.timeScale = 0`), toda animación usa tiempo real.

### 5.3 Animaciones

- **Boca:** mientras el texto de quien habla se está escribiendo, su boca alterna entre los tres cuadros cada 0.08 a 0.12 s. Cuando la línea termina de escribirse, la boca se cierra.
- **Parpadeo:** cada personaje parpadea solo, a intervalos al azar entre 2 y 5 s, durante 0.12 s.
- **Quien no habla:** se dibuja más oscuro, como hoy.
- **Sintonizar al llamar:** al abrir la llamada, durante unos 0.9 s, los recuadros muestran estática (píxeles al azar en grises), se oye estática y la marca del dial avanza desde la frecuencia de la llamada anterior (o desde 118.00 en la primera) hasta la de la estación. Luego aparecen las caras y empieza la primera línea. Espacio durante la sintonización la salta.
- **Colgar:** al pasar la última línea, chasquido corto y la pantalla se cierra.
- **Texto letra por letra:** unas 40 letras por segundo. El primer Espacio completa la línea, el segundo pasa a la siguiente.
- **Ruido en las caras:** líneas de barrido horizontales tenues sobre los retratos y, de vez en cuando (cada 3 a 6 s), una interferencia de 0.1 s que desplaza unas filas o aclara el retrato. Siempre leve.

### 5.4 Cuándo suenan las llamadas

- Zona 1: como hoy, al pulsar Jugar en el título.
- Zonas 2 a 5: un volumen de activación por zona, de lado a lado del camino. El de la zona 3 coincide con el punto de control 1 y el de la zona 5 con la llamada actual frente a la base.
- Cada llamada suena una sola vez por partida (se mantiene el registro de llamadas vistas de `GestorJuego`, que sobrevive a la reaparición y se limpia al volver al título).
- **Llamada durante una alerta (decisión de quien diseña, Axel puede cambiarla):** si Dorian cruza el volumen mientras la alerta no está en Normal, la llamada queda pendiente y se abre en cuanto la alerta vuelve a Normal. Así no se pausa una persecución. Motivo: el antiobjetivo de no interrumpir en plena alerta.
- Una llamada pendiente se marca como vista al abrirse, no al quedar pendiente. Si atrapan a Dorian antes de que la alerta vuelva a Normal, la llamada sigue pendiente tras la reaparición y se abre al empezar a jugar desde el punto de control. Se olvida al volver al título. (Decisión de quien diseña.)
- El Espacio que salta la sintonización no completa la primera línea: la línea empieza a escribirse y el siguiente Espacio la completa. (Decisión de quien diseña.)

### 5.5 Sonido

Sintetizado por código como el resto del audio (`Sintetizador.cs`) y reproducido por `DirectorAudio` sin posición: estática de sintonización de unos 0.9 s, chasquido de colgar de unos 0.08 s y un tic suave opcional por letra escrita. Debe sonar aunque el juego esté detenido. No se usan sonidos de MGS.

### 5.6 Datos

Cada `DisparadorRadio` guarda, además de sus líneas, la estación y la frecuencia. Los hablantes de las líneas pasan de "Contacto" a "Sebastian". `ConstructorNivel` crea las cinco llamadas y sus volúmenes, y el nivel se reconstruye.

### 5.7 Textos (borrador para que Axel lo apruebe)

Zona 1, EST. CLARO NORTE 118.20
- Sebastian: Dorian, ¿me escuchas? Soy Sebastian. Lograste salir del taller.
- Dorian: Sí. Los demás siguen adentro. Y Santa...
- Sebastian: Se lo llevaron a una base de la corporación, al otro lado del bosque. Tienes que llegar a la entrada sin que te vean.
- Sebastian: No eres un soldado. Agáchate con C, arrástrate con Z y métete en los arbustos para esconderte.
- Sebastian: Si un guardia te da la espalda, acércate agachado y usa E para dejarlo fuera de combate. Con F lanzas bolas de nieve para distraerlos.
- Dorian: Entendido. Voy para allá.

Zona 2, EST. PINO VIEJO 121.45
- Sebastian: Te cambié de frecuencia, aquí nos oyen menos. Este sendero lo patrulla un guardia.
- Sebastian: Junto a un montón de regalos, toma una caja con E y póntela o quítatela con G. Quieto, pasas por un regalo más.
- Dorian: ¿Una caja? ¿En serio?
- Sebastian: En serio. Y recoge nieve en los montículos, te va a servir.

Zona 3, EST. CABAÑA 124.85
- Sebastian: Ese es el puesto de vigilancia. Tienes dos caminos: las cajas del oeste o el arroyo congelado del este.
- Sebastian: El puente del arroyo es bajo. Tendrás que pasarlo arrastrándote.
- Dorian: Elijo yo, entonces.

Zona 4, EST. ALAMBRADA 127.30
- Sebastian: Adelante está la valla. Hay una puerta lateral al este y un hueco abajo, al oeste.
- Sebastian: Si te descubren, los guardias alertados te pueden alcanzar con el taser. Rompe su línea de visión.
- Dorian: Entendido.

Zona 5, EST. BASE GRIS 130.05
- Sebastian: Esa es la entrada de la base. Un guardia vigila la puerta.
- Sebastian: Busca la forma de llegar a la puerta sin que te vea.
- Dorian: Voy a intentarlo.

## 6. Restricciones

- Unity 6000.6.0f1, URP, Input System con solo teclado. Interfaz IMGUI en `Interfaz.cs` con lienzo virtual de 640x360.
- Teclas solo en `Controles.cs` (se reutiliza Avanzar: Espacio o E).
- Recarga de dominio desactivada: todo estado estático nuevo se reinicia con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Todo el arte y el audio se generan por código. Nada de archivos externos.
- El nivel se cambia editando `ConstructorNivel.cs` y reconstruyendo, no a mano.

## 7. Pruebas

- EditMode: escritura letra por letra (letras visibles según el tiempo, completar y avanzar), formato de la frecuencia, movimiento del dial, retratos de 32x32 deterministas para cada cuadro, estática y chasquido en rango y con sonido.
- PlayMode: entrar al volumen de una zona abre la llamada con su estación y frecuencia, una llamada no se repite tras reaparecer, una llamada durante la alerta espera a que vuelva a Normal, el primer Avanzar completa la línea y el segundo pasa a la siguiente.

## 8. Lo que decide quien construye

- El dibujo exacto de cada retrato dentro de lo descrito en 5.2, la paleta y los tiempos finos de las animaciones dentro de los rangos de 5.3.
- La posición exacta de los volúmenes de las zonas 2 y 4 sobre el camino (zona 2 después del tronco caído, zona 4 antes de los arbustos de la valla).
- El tamaño de los recuadros de los retratos y del dial dentro de la pantalla de 640x360.
