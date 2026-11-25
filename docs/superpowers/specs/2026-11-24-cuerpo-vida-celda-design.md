# Cuerpo continuo, taser de un cartucho, vida, forcejeo y celda

Fecha: 2026-11-24. Complementa `2026-11-24-combate-personajes-tipografia-pitidos-design.md`. Donde choquen, manda este documento.

## 1. Intención

Axel quiere dos cosas:

- Que Dorian se vea como un cuerpo humano y no como cubos que se mueven.
- Que ser descubierto no termine la partida de golpe. Debe haber una pelea que se pueda ganar o perder, y una derrota con peso: Dorian encerrado en una celda con otros duendes y la pantalla "Misión fallida".

Hoy se pierde al recibir el taser o cuando un guardia alertado toca a Dorian, y la escena se recarga sola en el último punto de control.

## 2. Objetivos

1. Dorian y los guardias tienen un solo cuerpo continuo, generado por código, que se dobla en cadera, rodillas, cintura, hombros, codos y cuello, con manos y cara.
2. Cada guardia tiene un solo cartucho de taser. El disparo aturde a Dorian y le quita vida, pero no termina la partida.
3. Un guardia que alcanza a Dorian aturdido lo agarra. Dorian forcejea para soltarse. Si falla, va a la celda.
4. Un guardia sin cartucho pelea cuerpo a cuerpo. Se cubre, pero queda abierto después de cada golpe suyo.
5. Dorian tiene vida. Si llega a cero, va a la celda.
6. La celda es una secuencia con animación y sonido, seguida de "Misión fallida" con Reintentar y Salir.

## 3. No objetivos y antiobjetivos

- No hay modelos ni animaciones descargados. Todo se genera por código, como hoy.
- No hay armas de fuego ni munición para Dorian, más allá del taser recogido que ya existe.
- La vida no se recupera durante el juego. Se recupera solo al reintentar.
- Antiobjetivo: pelear no debe ser más fácil que esconderse. Un guardia alertado de frente sigue bloqueando, salvo en su hueco.
- Antiobjetivo: el nuevo cuerpo no debe romper las poses ni las secuencias de combate que ya existen (sujetar, estrangular, caer, levantarse, arrastrar).

## 4. Enfoques considerados

| Enfoque | Qué cambia | Por qué sí o no |
|---|---|---|
| **Cuerpo continuo por código (elegido)** | Una malla con piel (`SkinnedMeshRenderer`) generada por código, cuyos huesos son los pivotes articulados que ya existen. | Es original y no descarga nada. Reutiliza `AnimadorPiezas` y todas las poses. Se ve estilizado, no fotorrealista. |
| Modelo libre descargado (CC0) | Importar un humano con esqueleto propio. | Es el más realista, pero obliga a rehacer las poses sobre otro esqueleto y depende de un archivo de terceros. |
| Piezas redondeadas | Cambiar cubos por cápsulas y esferas. | Es el más rápido, pero se siguen viendo las uniones. |

Axel eligió el cuerpo continuo para Dorian y para los guardias. Para la derrota eligió "Reintentar o salir", para el forcejeo fallido "celda inmediata" y para la pelea "abre hueco al atacar".

## 5. Cuerpo continuo

### 5.1 Esqueleto

Los huesos son los pivotes que hoy arma `FabricaPersonajes` y anima `AnimadorPiezas`: raíz (`Modelo`), torso (`Cuerpo`), cabeza, y a cada lado cadera, rodilla, hombro y codo. No se agregan huesos de manos ni de pies: muñecas y tobillos son rígidos. El ciclo de caminar, la capa de poses y la mezcla de 0.12 s no cambian.

### 5.2 Malla

- **Construcción:** se genera por código una malla única por personaje, hecha de anillos a lo largo de cada segmento (muslo, pierna, torso, cuello, brazo, antebrazo). El radio de cada anillo sigue un perfil: muslo más ancho arriba, cintura más estrecha que el pecho, antebrazo que se afina hacia la muñeca.
- **Pesos de piel:** cada vértice pertenece a su hueso. Cerca de una articulación se reparte entre los dos huesos vecinos, para que codo, rodilla y cintura se doblen sin abrir huecos.
- **Cabeza, manos y pies:** son volúmenes redondeados pegados a su hueso. La cabeza tiene nariz y, en Dorian, orejas puntiagudas.
- **Proporciones:** Dorian conserva su altura actual y los guardias sus 1.85 m. Los colisionadores no cambian.
- **Ropa:** el traje se dibuja con las texturas de 128 px que ya existen (oliva y tela en Dorian, chaleco y tela en el guardia), aplicadas a la malla.

### 5.3 Equipo

El equipo son piezas rígidas redondeadas, pegadas al hueso que corresponde:

- **Dorian:** gorro de duende, bufanda, arnés y `TaserMano`.
- **Guardia:** casco con visera, chaleco con placas, rodilleras, guantes, botas y una funda vacía en la cadera. El taser sigue en la mano derecha, en el hueso del codo derecho, como hoy, y el rayo sale de su `Chispa`. Decisión de Claude: así no hace falta una pose de desenfundar.

Se conservan los nombres de objeto que usan el código y las pruebas: `Taser`, `TaserMano` y `Chispa`.

### 5.4 Duendes presos

Para la celda, `FabricaPersonajes` arma duendes con el mismo cuerpo que Dorian, sin equipo táctico y con colores distintos. Están quietos y con una pose de abatidos.

## 6. Vida

- Dorian tiene 100 de vida.
- Un impacto de taser quita 10. Un golpe del guardia quita 20.
- Al llegar a 0, Dorian va a la celda.
- La vida no se recupera. Al reintentar, la escena se recarga y Dorian vuelve con 100.
- **HUD:** una barra "VIDA" con la tipografía mono, encima del recuadro de postura, que parpadea 0.3 s al recibir daño.

## 7. Taser de los guardias

- Cada guardia tiene un cartucho. Carga y alcance no cambian (`CargaTaser`: alcance 4 m, carga 0.8 s).
- Si el disparo da, el cartucho se gasta: el guardia no vuelve a cargar y la chispa no aparece más.
- El impacto aturde a Dorian 2.5 s: no se mueve ni actúa, tiembla como hoy (`Electrocutar`) y pierde 10 de vida.
- Si el disparo falla, no gasta el cartucho, como hoy.
- Un guardia desarmado por Dorian (`TieneTaser = false`) también se considera sin cartucho.
- **Cartucho gastado (decisión de Claude):** el taser queda inservible. `TieneTaser` pasa a falso, el aviso "E: Tomar taser" no aparece y Dorian no consigue un tiro de él. Así un guardia que acertó no se convierte en munición gratis.
- **Varios guardias (decisión de Axel):** mientras Dorian está aturdido o agarrado, ningún guardia carga ni dispara. Guardan el cartucho para después. Un solo impacto no se convierte en derrota segura.
- **Guardia armado cerca (decisión de Claude):** un guardia que aún tiene cartucho sigue intentando disparar aunque Dorian esté a menos de 1.2 m. Solo usa la pelea de la sección 9 cuando ya no tiene cartucho. De frente bloquea los golpes, como hoy.

## 8. Agarre y forcejeo

- Un guardia alertado que llega a 0.9 m de Dorian aturdido lo agarra. Solo puede agarrar un guardia a la vez.
- Mientras lo agarra, el aturdimiento se detiene y empieza el forcejeo: Dorian pulsa E rápido.
- Con 8 pulsaciones en menos de 3 s, Dorian se suelta. Su aturdimiento se cancela y recupera el control al momento (decisión de Claude). El guardia queda tambaleándose 0.5 s (`TambaleoEscape`) y no puede volver a agarrar durante 1 s (`GraciaCaptura`).
- Si pasan 3 s sin llegar a 8, Dorian va a la celda, aunque le quede vida.
- El HUD muestra "E: FORCEJEAR" y una barra de progreso del forcejeo.
- Tocar a Dorian sin que esté aturdido ya no termina la partida. Se elimina la captura por contacto de `Guardia.RevisarCaptura`.

## 9. Pelea con un guardia sin cartucho

Un guardia alertado y sin cartucho persigue a Dorian. Cuando lo tiene a 1.2 m o menos, de frente, repite este ciclo:

1. **Cubierto, 0.7 s:** bloquea los golpes de Dorian, como el bloqueo actual.
2. **Preparando, 0.4 s:** levanta el brazo. Sigue bloqueando. Es el aviso para el jugador.
3. **Golpe:** al final de la preparación, si Dorian sigue a 1.2 m o menos y dentro de 60 grados de su frente, Dorian pierde 20 de vida y retrocede 0.4 s (`Retroceso`).
4. **Abierto, 0.5 s:** no bloquea. Un golpe de Dorian en este hueco entra y empieza el combo normal: aturde 0.7 s, y el tercer golpe lo derriba.

Reglas del ciclo:

- **Aturdido:** el guardia interrumpe el ciclo y lo reinicia en Cubierto al recuperarse.
- **Esquiva:** Dorian esquiva alejándose durante la preparación.
- **Golpes por la espalda o de costado:** el combo entra en cualquier momento, como hoy.
- **Golpe y agarre:** un guardia sin cartucho no golpea a un Dorian aturdido. Lo agarra (sección 8).

## 10. Celda y "Misión fallida"

### 10.1 Escenario

`ConstructorNivel` construye una celda aparte, lejos del nivel y fuera de la vista: un cuarto de piedra con reja, un banco, una luz cálida tenue y tres duendes presos.

### 10.2 Secuencia

La secuencia dura 3 s y corre en tiempo real:

1. Se funde a negro en 0.3 s.
2. Dorian aparece dentro de la celda, con la cámara fija mirando a través de la reja.
3. Vuelve la imagen en 0.3 s.
4. A los 1.2 s, la reja baja en 0.4 s y suena un golpe metálico sintetizado, seguido de un cerrojo.
5. Los duendes giran la cabeza hacia Dorian.
6. Al final, la imagen se funde a negro.

### 10.3 Pantalla final

- Aparece "MISIÓN FALLIDA" con la tipografía de títulos y debajo "ENTER: REINTENTAR   ESC: SALIR".
- Reintentar recarga la escena en el último punto de control, como hoy hace `Recargar`.
- Salir vuelve al título.

### 10.4 Estados del juego

El estado `Atrapado` se sustituye por dos estados:

- `Celda`: dura lo que la secuencia y no acepta teclas.
- `MisionFallida`: espera Enter o Esc.

La recarga automática de hoy desaparece. `GestorJuego.Atrapar()` pasa a llamarse `Encerrar()` y lo usan la vida en 0 y el forcejeo fallido.

## 11. Pruebas

**EditMode:**

- **Vida:** baja con el daño y no pasa de cero.
- **Forcejeo:** 8 pulsaciones en menos de 3 s sueltan a Dorian. Al llegar a 3 s sin completarlas, falla.
- **Ciclo de pelea:** duración de cada fase, golpe al final de la preparación y bloqueo en todas las fases menos Abierto.
- **Cartucho:** después de un disparo, no vuelve a cargar.
- **Perfil y pesos de la malla:** los pesos de cada vértice suman 1, y cada vértice pertenece a su segmento o a los dos vecinos de su articulación.

**PlayMode:**

- **Disparo:** aturde, quita 10 y no termina la partida. El guardia no vuelve a disparar.
- **Agarre:** un guardia que llega a Dorian aturdido lo agarra. Forcejear con éxito lo suelta y fallar lleva a `Celda` y después a `MisionFallida`.
- **Sin aturdir:** tocar a Dorian sin que esté aturdido no termina la partida.
- **Pelea:** el guardia sin cartucho golpea y quita 20. El golpe de Dorian en el hueco entra y fuera del hueco rebota.
- **Vida:** al llegar a 0, Dorian pasa a `Celda`.
- **Reintentar:** vuelve con 100 de vida.
- **Cuerpo continuo:** cada personaje tiene un `SkinnedMeshRenderer` cuyos huesos son sus pivotes. Siguen existiendo `Taser`, `TaserMano` y `Chispa`.
- **Pruebas que cambian:** las que hoy esperan `Atrapado` por taser o por contacto se ajustan al nuevo flujo.

**Verificación visual:** capturas en el editor de Dorian, del guardia, de las poses de combate con el cuerpo nuevo, del aturdimiento, del forcejeo, de la pelea y de la celda.

## 12. Lo que queda al constructor

- Número de anillos y lados de la malla.
- Curvas exactas de los perfiles.
- Forma de la cara.
- Sonidos sintetizados: golpe recibido, gruñido al forcejear, golpe metálico de la reja y cerrojo.
- Colores de los duendes presos.
- Ubicación exacta de la celda fuera del nivel.
- Diseño de la barra de vida y de la barra de forcejeo.
- Cómo se ajustan las pruebas existentes de captura.

Los números de las secciones 6 a 10 son valores iniciales y se ajustan al probar.
