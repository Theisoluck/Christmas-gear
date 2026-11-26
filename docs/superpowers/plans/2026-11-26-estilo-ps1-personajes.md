# Plan: estilo visual PS1 unificado para personajes

1. RED: añadir pruebas de paleta, texturas, malla de cabeza, cuantización y presencia en los tres personajes. Verificar que no compilan.
2. Crear `EstiloPS1` y `MallaCabeza`; ampliar `Texturas` con los patrones PS1 y ajustar `Paleta.Crear`.
3. Conectar la cabeza common en `FabricaPersonajes`, reducir primitives decorativas y ajustar proporciones de `SegmentosDorian` y `SegmentosGuardia`.
4. Cuantizar las rotaciones que escribe `AnimadorPiezas` a 5 grados.
5. Reconstruir `Bosque.unity`, comprobar consola y capturar el elenco.
6. Pasada completa de EditMode y PlayMode; separar fallos preexistentes.
7. Actualizar ledger y documentar el resultado. No hacer push.
