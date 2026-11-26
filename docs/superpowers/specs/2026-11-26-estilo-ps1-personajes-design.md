# Estilo visual PS1 unificado para personajes

## Objetivo

Aplicar a todo el elenco (Dorian, guardias y presos) una identidad visual de quinta generación inspirada en Metal Gear Solid (1998), sin reinterpretaciones modernas, conservando combate, movimiento, colisiones, navegación y animación existente.

## Referencia

Descripción obligatoria recibida del usuario: anatomía masculina estilizada, hombros anchos, torso robusto, cuello grueso, rostro low poly serio, cabello oscuro corto, ropa militar negra y gris oscuro, chaleco táctico, hombreras, paleta `#111111`, `#292929`, `#17243D`, piel natural, geometría visible, texturas pixeladas con filtrado Point, materiales sin PBR y animación con rigidez de la generación.

## Diseño

- `EstiloPS1` centraliza paleta, validación de material y cuantización de rotaciones a pasos de 5 grados.
- `MallaCabeza` genera una cabeza low poly con submeshes de piel, sombras, cabello/casco y acento. Usa normales planos y triángulos visibles.
- `Patron.RostroPS1` y `Patron.UniformePS1` añaden texturas generadas por código, con sombras pintadas y filtrado Point, sin sobrescribir materiales existentes.
- `Paleta.Crear` mantiene URP Lit pero fuerza `Metallic=0`, `Smoothness=0` y sin mapas normales.
- `FabricaPersonajes` sustituye las cabezas de primitives por la malla común, reduce las piezas decorativas y ensancha hombros, torso y cuello de los segmentos con piel.
- `AnimadorPiezas` aplica la cuantización compartida al escribir las rotaciones de los pivotes. No cambia `Poses`, transitions ni combo.

## Límites

- No tocar jerarquía de pivotes, nombres `Taser`, `Chispa`, `TaserMano`, coliders ni cotas de altura.
- No mezclar los cambios sin commitear de las tareas T5/T6.
- No cambiar `renderScale`, SSAO ni postprocesado del nivel.

## Verificación

- RED: pruebas nuevas fallan por tipos o API inexistente.
- EditMode y PlayMode completos por Unity MCP; se registran aparte los fallos preexistentes de combate y celda.
- Escena reconstruida desde `ConstructorNivel` y captura de los tres personajes para comprobación visual.
