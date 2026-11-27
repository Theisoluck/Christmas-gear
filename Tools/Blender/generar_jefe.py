"""Genera el guardia gigante de Christmas Gear de forma determinista.

Uso (desde la raíz del repo):
  "C:\\Program Files\\Blender Foundation\\Blender 5.2\\blender.exe" -b --python Tools/Blender/generar_jefe.py

Escribe:
  Tools/Blender/JefeGigante.blend
  Assets/Art/Textures/Jefe_Traje.png, Jefe_Pelo.png, Jefe_Metal.png
  Assets/Art/Models/JefeGigante.fbx

Los pivotos tienen los nombres que espera Juego/AnimadorJefe.cs. La malla es original:
un autómata navideño con pinzas, lazo y hombreras, no un guardia escalado.
"""

import math
import random
from pathlib import Path

import bpy

RAIZ = Path(__file__).resolve().parents[2]
BLEND = RAIZ / "Tools" / "Blender" / "JefeGigante.blend"
TEXTURAS = RAIZ / "Assets" / "Art" / "Texturas"
MODELOS = RAIZ / "Assets" / "Art" / "Models"
FBX = MODELOS / "JefeGigante.fbx"
SEMILLA = 26011


def limpiar():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for bloque in list(bpy.data.materials):
        bpy.data.materials.remove(bloque)
    for bloque in list(bpy.data.images):
        bpy.data.images.remove(bloque)


def textura(nombre, base, detalle):
    """Textura pixelada de 128 px, generada por código (sin archivos externos)."""
    dim = 128
    imagen = bpy.data.images.new(nombre, width=dim, height=dim, alpha=True)
    rng = random.Random(SEMILLA + len(nombre))
    pixeles = []
    for y in range(dim):
        for x in range(dim):
            rejilla = (x // 16 + y // 16) % 2
            ruido = rng.uniform(-0.06, 0.06)
            brillo = 1.0 + (rejilla - 0.5) * detalle + ruido
            pixeles.extend([
                max(0.0, min(1.0, base[0] * brillo)),
                max(0.0, min(1.0, base[1] * brillo)),
                max(0.0, min(1.0, base[2] * brillo)),
                1.0,
            ])
    imagen.pixels[:] = pixeles
    imagen.filepath_raw = str(TEXTURAS / (nombre + ".png"))
    imagen.file_format = "PNG"
    imagen.save()
    return imagen


def material(nombre, imagen):
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    nodos = mat.node_tree.nodes
    nodos.clear()
    salida = nodos.new("ShaderNodeOutputMaterial")
    bsdf = nodos.new("ShaderNodeBsdfPrincipled")
    tex = nodos.new("ShaderNodeTexImage")
    tex.image = imagen
    tex.interpolation = "Closest"
    tex.extension = "REPEAT"
    mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    mat.node_tree.links.new(bsdf.outputs["BSDF"], salida.inputs["Surface"])
    bsdf.inputs["Roughness"].default_value = 0.85
    bsdf.inputs["Metallic"].default_value = 0.1
    return mat


def pivote(nombre, padre, posicion):
    obj = bpy.data.objects.new(nombre, None)
    bpy.context.collection.objects.link(obj)
    if padre:
        obj.parent = padre
    obj.location = posicion
    return obj


def pieza(nombre, tipo, padre, posicion, escala, mat, rotacion=(0.0, 0.0, 0.0)):
    if tipo == "cubo":
        bpy.ops.mesh.primitive_cube_add(size=1)
    elif tipo == "esfera":
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8)
    else:
        bpy.ops.mesh.primitive_cylinder_add(vertices=12)
    obj = bpy.context.object
    obj.name = nombre
    obj.parent = padre
    obj.location = posicion
    obj.scale = escala
    obj.rotation_euler = tuple(math.radians(a) for a in rotacion)
    obj.data.materials.append(mat)
    return obj


def construir():
    limpiar()
    TEXTURAS.mkdir(parents=True, exist_ok=True)
    MODELOS.mkdir(parents=True, exist_ok=True)

    mat_traje = material("Jefe_Traje", textura("Jefe_Traje", (0.19, 0.28, 0.24), 0.16))
    mat_pelo = material("Jefe_Pelo", textura("Jefe_Pelo", (0.92, 0.93, 0.95), 0.08))
    mat_metal = material("Jefe_Metal", textura("Jefe_Metal", (0.42, 0.46, 0.5), 0.24))
    mat_rojo = material("Jefe_Rojo", textura("Jefe_Rojo", (0.72, 0.12, 0.14), 0.12))
    mat_oro = material("Jefe_Oro", textura("Jefe_Oro", (0.95, 0.72, 0.2), 0.14))

    raiz = pivote("Raiz", None, (0.0, 0.0, 0.0))
    torso = pivote("Torso", raiz, (0.0, 2.1, 0.0))
    pieza("Coraza", "cubo", torso, (0.0, 0.0, 0.0), (1.9, 1.9, 1.2), mat_traje)
    pieza("PeloCintura", "cubo", torso, (0.0, 0.85, 0.0), (2.1, 0.28, 1.35), mat_pelo)
    pieza("CorazonRegalo", "esfera", torso, (0.0, 0.1, 0.68), (0.55, 0.55, 0.25), mat_rojo)
    pieza("Hebilla", "cubo", torso, (0.0, -0.75, 0.64), (0.5, 0.35, 0.1), mat_oro)

    cabeza = pivote("Cabeza", torso, (0.0, 1.35, 0.0))
    pieza("Craneo", "esfera", cabeza, (0.0, 0.0, 0.0), (1.05, 1.05, 1.05), mat_pelo)
    pieza("Casco", "cylinder", cabeza, (0.0, 0.62, 0.0), (1.15, 1.15, 0.4), mat_rojo)
    pieza("OjoIzq", "esfera", cabeza, (-0.25, 0.1, 0.5), (0.16, 0.16, 0.16), mat_metal)
    pieza("OjoDer", "esfera", cabeza, (0.25, 0.1, 0.5), (0.16, 0.16, 0.16), mat_metal)
    pieza("LazoIzq", "cubo", cabeza, (-0.35, 0.78, 0.0), (0.5, 0.12, 0.16), mat_oro, (0, 0, 35))
    pieza("LazoDer", "cubo", cabeza, (0.35, 0.78, 0.0), (0.5, 0.12, 0.16), mat_oro, (0, 0, -35))

    for nombre, x in (("HombroIzq", -1.25), ("HombroDer", 1.25)):
        hombro = pivote(nombre, torso, (x, 0.65, 0.0))
        pieza("Brazo" + nombre, "cubo", hombro, (0.0, -0.65, 0.0), (0.55, 1.5, 0.55), mat_metal)
        pieza("Pinza" + nombre, "cubo", hombro, (0.0, -1.45, 0.1), (0.7, 0.4, 0.8), mat_rojo)
        pieza("Punta" + nombre, "cubo", hombro, (0.0, -1.72, 0.28), (0.42, 0.18, 0.5), mat_oro)

    for nombre, x in (("PiernaIzq", -0.5), ("PiernaDer", 0.5)):
        pierna = pivote(nombre, raiz, (x, 1.25, 0.0))
        pieza("Bota" + nombre, "cubo", pierna, (0.0, -0.6, 0.0), (0.65, 1.4, 0.7), mat_traje)
        pieza("PeloBota" + nombre, "cubo", pierna, (0.0, -1.3, 0.0), (0.72, 0.2, 0.78), mat_pelo)

    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND))
    if "io_scene_fbx" not in bpy.context.preferences.addons:
        bpy.ops.preferences.addon_enable(module="io_scene_fbx")
    bpy.ops.export_scene.fbx(
        filepath=str(FBX),
        use_selection=False,
        apply_unit_scale=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
    )
    print("OK jefe:", BLEND)
    print("OK fbx:", FBX)


if __name__ == "__main__":
    construir()
