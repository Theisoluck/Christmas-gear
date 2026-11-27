# Modelo del guardia gigante

`generar_jefe.py` crea de forma determinista (semilla 26011) el modelo propio del jefe y sus texturas.

Desde la raíz del repo:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python Tools\Blender\generar_jefe.py
```

Salidas:

- `Tools/Blender/JefeGigante.blend`: fuente editable.
- `Assets/Art/Models/JefeGigante.fbx`: prefab que importa `ConstructorFabrica`.
- `Assets/Art/Texturas/Jefe_*.png`: cinco texturas de 128 px, filtro point en Unity.

Los pivotes `Raiz`, `Torso`, `Cabeza`, `HombroIzq`, `HombroDer`, `PiernaIzq` y `PiernaDer` son los que mueve `Juego/AnimadorJefe.cs` desde la FSM. No se usa el modelo de los guardias ni un guardia escalado.
