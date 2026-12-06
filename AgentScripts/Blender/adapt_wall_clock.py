"""Adapt WALLCLOCK.glb from Ghinem's PSX - FREE PACK. Pass the original GLB after --."""

from math import cos, sin, tau
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
items = assets / "Content/Models/Items"
output = items / "WallClock"
source = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
scene = bpy.context.scene
housing = bpy.data.objects["WALLCLOCK"]
housing.name = "WallClockHousing"
hands = [bpy.data.objects[f"WALLCLOCK_HAND_{name}"] for name in ("HOUR", "MINUTE", "SECOND")]
center = Vector((0, -.0225, .153))
world_matrices = {obj: obj.matrix_world.copy() for obj in [housing, *hands]}
for obj, matrix in world_matrices.items():
    obj.parent = None
    obj.matrix_world = Matrix.Translation(-center) @ matrix

surface = housing.data.materials[0]
atlas = next(node.image for node in surface.node_tree.nodes if node.type == "TEX_IMAGE")
textures = output / "Textures"
textures.mkdir(parents=True, exist_ok=True)
(textures / "WallClockAtlas.png").write_bytes(atlas.packed_file.data)

def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color[:3], 1)
    shader.inputs["Alpha"].default_value = color[3]
    return mat

glass = material("Clock glass", (.73, .85, .86, .12))
crack_ink = material("Glass fracture", (.30, .34, .33, 1))
dirt = material("Dry dirt", (.31, .23, .15, 1))

def patches(name, polygons, depth, mat):
    vertices, faces = [], []
    for polygon in polygons:
        # A counter-clockwise perimeter in X and Z faces the front (-Y).
        edges = zip(polygon, polygon[1:] + polygon[:1], strict=True)
        if sum(x1 * z2 - x2 * z1 for (x1, z1), (x2, z2) in edges) < 0:
            polygon = polygon[::-1]
        start = len(vertices)
        vertices.extend((x, -depth - center.y, z) for x, z in polygon)
        faces.append(tuple(range(start, len(vertices))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    return obj

# Leave the bezel in front of the pane. The break leaves a chip at the outer edge.
rim = [(.134 * cos(tau * i / 32), .134 * sin(tau * i / 32)) for i in range(32)]
chip_rim = rim[:3] + [(0.113, .056), (.105, .078), (.092, .077)] + rim[5:]
broken = patches("ClockBrokenGlass", [chip_rim], .043, glass)
repaired = patches("ClockReplacementGlass", [rim], .043, glass)

def fracture(points, widths):
    left, right = [], []
    for i, ((x, z), width) in enumerate(zip(points, widths, strict=True)):
        start = points[max(0, i - 1)]
        end = points[min(len(points) - 1, i + 1)]
        side = Vector((start[1] - end[1], end[0] - start[0])).normalized() * (width * .5)
        left.append((x + side.x, z + side.y))
        right.append((x - side.x, z - side.y))
    return left + right[::-1]

cracks = patches("ClockFractures", [
    fracture([(.108, .074), (.080, .057), (.067, .031), (.029, .016), (.021, -.008)],
             [.0046, .0036, .003, .0021, .0005]),
    fracture([(.067, .031), (.091, .009), (.098, -.017), (.121, -.032)],
             [.0034, .0025, .0017, .0005]),
    fracture([(.080, .057), (.080, .078), (.070, .096)], [.0033, .002, .0005]),
], .0435, crack_ink)
cracks.parent = broken
light = patches("ClockDirtLight", [
    [(-.100, -.074), (-.087, -.091), (-.082, -.083), (-.092, -.071)],
    [(-.076, -.088), (-.072, -.099), (-.067, -.095), (-.071, -.086)],
], .044, dirt)
heavy = patches("ClockDirtHeavy", [
    [(.059, -.098), (.070, -.108), (.088, -.092), (.076, -.088)],
    [(-.115, .052), (-.113, .036), (-.107, .033), (-.104, .045), (-.108, .059)],
], .044, dirt)

def select(objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]

def export(name, objects, object_types):
    folder = output / "Export"
    folder.mkdir(exist_ok=True)
    select(objects)
    bpy.ops.export_scene.fbx(filepath=str(folder / name), use_selection=True,
                             bake_anim=False, object_types=object_types, add_leaf_bones=False,
                             path_mode="STRIP")

clock_meshes = list(scene.objects)
export("WallClock.fbx", clock_meshes, {"MESH"})

# Use the game's Budil wordmark and dial motif on the face beneath the glass.
library_path = items / "ItemBrandMarks/Source~/ItemBrandMarks.blend"
with bpy.data.libraries.load(str(library_path)) as (_, loaded):
    loaded.collections = ["budil · RU"]
collection = loaded.collections[0]
ink_parts = [obj for obj in collection.objects if obj.type == "FONT" or obj.name.startswith("Motif")]
for obj in ink_parts:
    scene.collection.objects.link(obj)
select(ink_parts)
bpy.ops.object.convert(target="MESH")
bpy.ops.object.join()
ink = bpy.context.object
ink.name = "Brand_budil_Ink"
ink.data.transform(ink.matrix_world)
ink.matrix_world = Matrix.Identity(4)
positions = [v.co.copy() for v in ink.data.vertices]
lo = Vector(tuple(min(v[i] for v in positions) for i in range(3)))
hi = Vector(tuple(max(v[i] for v in positions) for i in range(3)))
mark_center = (lo + hi) * .5
scale = .069 / (hi.x - lo.x)
for vertex in ink.data.vertices:
    pos = (vertex.co - mark_center) * scale
    vertex.co = (pos.x, -.031 - center.y - pos.z, .071 + pos.y)
library = bpy.data.objects.new("WallClockMarks", None)
brand = bpy.data.objects.new("Brand_budil", None)
for obj in (library, brand):
    scene.collection.objects.link(obj)
brand.parent = library
ink.parent = brand
export("WallClockMarks.fbx", [library, brand, ink], {"EMPTY", "MESH"})

for obj in (repaired, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/WallClock.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

# The inventory sprite uses the complete dial and an oblique view of the thin case.
for obj in (broken, cracks):
    obj.hide_render = True
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.17, -.52, .12))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .36
scene.camera = camera
for position, power in [((-.16, -.26, .31), 10), ((.20, .04, .16), 5)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .26
scene.render.filepath = str(assets / "Resources/LootIcons/wall-clock-a.png")
bpy.ops.render.render(write_still=True)
