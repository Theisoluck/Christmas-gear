# Diseño: arbustos automáticos, radar sin ruta, cajas de regalo, taser y audio

Fecha: 2026-11-24. Estado: aprobado por Axel el 2026-11-24.

Amplía `2026-11-24-nivel-bosque-u3-design.md`. Lo que aquí cambia de ese documento se anota en él al implementar.

## 1. Intención

Pedido de Axel: que esconderse en un arbusto sea automático, que el radar deje de mostrar el camino amarillo, que haya sonido de pasos y música de suspenso cuando descubren a Dorian, que existan cajas de regalo para pasar desapercibido y que los guardias atrapen con un taser. El objetivo es que el nivel de la U3 se sienta más completo como juego de sigilo sin volverlo un shooter.

## 2. Objetivos, no objetivos y antiobjetivos

**Objetivos**
- Entrar caminando a un arbusto esconde a Dorian sin tecla. Salir caminando lo descubre.
- El radar no muestra la ruta sugerida.
- Pasos audibles de Dorian y de los guardias, y una pista de suspenso mientras dura la alerta.
- Una caja de regalo que Dorian se pone encima para no llamar la atención.
- Los guardias alertados atrapan a distancia corta con un taser que avisa antes de disparar.

**No objetivos:** armas para Dorian, música fuera de la alerta, menú de volumen, viento, golpe y demás efectos de la sección 10 del diseño original, cajas que se rompen o se gastan.

**Antiobjetivos**
- Que el taser atrape sin aviso, a través de paredes o sin línea de visión.
- Que la caja vuelva a Dorian invisible aunque corra frente a un guardia.
- Usar sonidos o música de Metal Gear Solid, o cualquier audio que no sea propio.

## 3. Restricciones

- Unity 6000.6.0f1, URP, Input System solo teclado. El nivel se arma con `ConstructorNivel.cs`, no a mano.
- Recarga de dominio desactivada: todo estado estático nuevo se reinicia con `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`.
- Lógica pura y probada en `Assets/Scripts/Nucleo`, componentes de escena en `Assets/Scripts/Juego`.
- Los cambios sin commit de Axel en `Assets/Settings`, `Packages/` y `ProjectSettings/` no se tocan ni entran en commits.

## 4. Enfoques considerados

**Caja de regalo** (elegido por Axel: ponérsela encima)
1. Dorian toma una caja y se la pone con una tecla. Quieto, los guardias la ignoran. Moviéndose a la vista, sospechan más despacio. Elegido: es una mecánica nueva y distinta de los arbustos.
2. Cajas fijas donde meterse. Descartado: repite lo que ya hacen los arbustos.
3. Caja que se rompe o se gasta. Descartado por ahora: más reglas para el plazo de la entrega.

**Audio** (elegido por Axel: sintetizado por código)
1. Sonidos generados por código, como las texturas. Elegido: original, sin archivos ni cuentas, y encaja con el estilo PS1.
2. Archivos libres de internet. Descartado: revisión de licencias y el diseño pide audio propio.
3. Audio generado con IA desde Unity. Descartado: puede pedir cuenta o costo y no se repite igual.

## 5. Diseño

### 5.1 Arbustos automáticos
- No hay ninguna tecla para entrar ni para salir (confirmado por Axel). Cada cuadro, si la posición de Dorian queda dentro de un `Escondite`, se camufla y pasa a Escondido. Si sale, deja de estarlo. Ya no se centra en el arbusto.
- Se conserva la regla actual: si un guardia lo estaba viendo en serio al entrar (`Guardia.AlgunoVeAlJugador`), el escondite no sirve hasta que termine la alerta.
- Dorian puede moverse dentro del arbusto en cualquier postura. Correr dentro sigue haciendo ruido.
- Dorian sigue visible para el jugador, con un tono más oscuro, para que sepa dónde está. Antes se ocultaba su modelo.
- El aviso "E: Esconderse" y "E: Salir del escondite" desaparece. El HUD sigue mostrando "Escondido".

### 5.2 Radar sin ruta
- Se quita la línea de la ruta (pendiente y recorrida). Se conserva la marca de la meta en la puerta de la base.
- `RutaGuia` sigue existiendo solo para ubicar la meta. Se actualiza la sección 6.2.1 del diseño original.

### 5.3 Caja de regalo
- En el nivel hay 3 montones de regalos (uno en el sendero, uno en el puesto de vigilancia y uno cerca de la valla, posición exacta al construir). Junto a uno, E toma una caja. Dorian lleva como máximo una.
- G se pone o se quita la caja. Con ella puesta: velocidad de agachado, no corre, no se arrastra, no lanza, no golpea ni se pega a cobertura. Sus pasos casi no hacen ruido.
- Vista de los guardias:
  - Quieto: no lo ven, igual que en un arbusto.
  - Moviéndose: lo ven con el alcance de agachado y la sospecha sube a la mitad de velocidad.
  - Si un guardia lo vio ponérsela o la alerta ya está activa, la caja no protege hasta que la alerta termine.
- Al ser atrapado o reiniciar desde un punto de control, Dorian no tiene caja.
- Modelo: un cubo con textura pixelada de papel de regalo y un moño, generado como las demás piezas.

### 5.4 Taser de los guardias
- Solo en estado Alertado. Si el guardia ve a Dorian a 4 m o menos, se detiene y carga el taser 0.8 s: chispas azules en la mano y un zumbido eléctrico.
- Si al terminar la carga lo sigue viendo y está a 5 m o menos, dispara: un rayo corto de guardia a Dorian, Dorian tiembla y queda atrapado (pantalla de derrota actual).
- Si pierde la vista o Dorian se aleja más de 5 m durante la carga, falla y espera 1.5 s antes de volver a intentarlo. Mientras tanto sigue persiguiendo.
- Se mantiene la captura por contacto a 0.9 m. Un Dorian escondido de forma efectiva no puede ser atacado.
- Modelo: una pieza pequeña en la mano del guardia.

### 5.5 Audio
- Un sintetizador en `Nucleo` genera las muestras y un director de audio en `Juego` crea los clips al iniciar y los reproduce.
- Pasos de Dorian en nieve: un crujido por paso, más fuerte al correr, normal al caminar, bajo agachado, un roce muy bajo arrastrado y casi nada con la caja.
- Pasos de los guardias en 3D, para ubicarlos por oído.
- Música de suspenso: bucle con bajo grave, pulso y notas tensas. Entra al empezar la alerta, sigue en evasión y se apaga con un desvanecido al volver a la normalidad. Pausa y radio la silencian.
- Zumbido de carga y disparo del taser.
- El audio es solo para el jugador. El ruido que oyen los guardias sigue saliendo de `BusRuido`.

### 5.6 Controles nuevos
| Acción | Tecla |
|---|---|
| Tomar caja de regalo | E (contextual, junto a un montón) |
| Ponerse o quitarse la caja | G |

## 6. Verificación

- EditMode: sintetizador (duración, amplitud en rango, bucle sin salto), carga del taser (dispara, falla al perder la vista, espera), alcance y sospecha con caja quieta y en movimiento.
- PlayMode: entrar caminando a un arbusto esconde y salir descubre, el radar no pinta la ruta y sí la meta, con la caja quieta el guardia no ve a Dorian, el taser atrapa a 3 m y falla si se rompe la línea de visión.
- Se reconstruye el nivel, se compila el ejecutable y Axel lo juega.

## 7. Lo que decide quien construye

Valores finos de volumen, tono y duración de cada sonido, posición exacta de los montones de regalos, aspecto de las chispas y el rayo, y estructura interna de los scripts.
