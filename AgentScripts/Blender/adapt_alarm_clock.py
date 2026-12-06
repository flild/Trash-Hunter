"""Adapt the AC meshes in room-table-clock-kit v001. Pass the original GLB after --."""

from mathutils import Matrix, Vector
from pathlib import Path
import math
import sys

import bpy

assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
items = assets / "Content/Models/Items"
output = items / "AlarmClock"
source = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
scene = bpy.context.scene
for obj in list(scene.objects):
    if not obj.name.startswith("AC_"):
        bpy.data.objects.remove(obj, do_unlink=True)

def select(objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]

def join(objects, name):
    select(objects)
    if len(objects) > 1:
        bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    return obj

# Keep the original axis and UVs, with the origin at the full collider center.
center = Vector((-.25, .0056, .07875))
for obj in scene.objects:
    obj.data.transform(Matrix.Translation(-center) @ obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
case = bpy.data.objects["AC_Case"]
dial = bpy.data.objects["AC_Dial"]
atlas_material = case.data.materials[0]
atlas = next(node.image for node in atlas_material.node_tree.nodes
             if node.type == "TEX_IMAGE" and node.label == "BASE COLOR")
atlas.scale(512, 512)
textures = output / "Textures"
textures.mkdir(parents=True, exist_ok=True)
atlas.filepath_raw = str(textures / "AlarmAtlas.png")
atlas.save()
atlas.pack()

stem = bpy.data.objects["AC_BellStemR"]
stub = stem.copy()
stub.data = stem.data.copy()
scene.collection.objects.link(stub)
stub.name = "AlarmBrokenStem"
base = min(vertex.co.z for vertex in stub.data.vertices)
for vertex in stub.data.vertices:
    # Preserve the slanted base. The exposed stump ends below the left bell cap.
    vertex.co.z = base + (vertex.co.z - base) * .48 + (vertex.co.x - .024) * .16
repair = join([stem, bpy.data.objects["AC_BellR"], bpy.data.objects["AC_BellCapR"]],
              "AlarmReplacementBell")

# The unchanged shell, back controls and dial details share the source atlas.
join([case, *[obj for obj in scene.objects if obj.name.startswith("AC_") and
              obj not in (case, dial, bpy.data.objects["AC_BellL"])]], "AlarmHousing")

def flat_material(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    return mat

dirt = flat_material("Dry dirt", (.20, .14, .09))

def dirt_layer(name, patches):
    vertices, faces = [], []
    for patch in patches:
        start = len(vertices)
        vertices.extend((x, -.02618 - center.y, z - center.z) for x, z in patch)
        faces.append(tuple(range(start, len(vertices))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(dirt)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    return obj

light = dirt_layer("AlarmDirtLight", [
    [(-.036, .052), (-.030, .047), (-.031, .055), (-.035, .059), (-.039, .057)],
    [(.020, .034), (.027, .030), (.031, .037), (.026, .039)],
])
heavy = dirt_layer("AlarmDirtHeavy", [
    [(-.022, .035), (-.012, .032), (-.009, .039), (-.014, .044), (-.021, .042)],
    [(.026, .045), (.033, .041), (.039, .049), (.036, .054), (.029, .052)],
])

def export(name, objects, object_types):
    folder = output / "Export"
    folder.mkdir(exist_ok=True)
    select(objects)
    bpy.ops.export_scene.fbx(filepath=str(folder / name), use_selection=True,
                             bake_anim=False, object_types=object_types, add_leaf_bones=False,
                             path_mode="STRIP")

clock_meshes = list(scene.objects)
export("AlarmClock.fbx", clock_meshes, {"MESH"})

# Reuse the Cyrillic wordmark and two ticks from the I-580 mark library.
library_path = items / "ItemBrandMarks/Source~/ItemBrandMarks.blend"
with bpy.data.libraries.load(str(library_path)) as (_, loaded):
    loaded.collections = ["budil · RU"]
collection = loaded.collections[0]
ink_parts = [obj for obj in collection.objects if obj.type == "FONT" or obj.name.startswith("Motif")]
for obj in ink_parts:
    scene.collection.objects.link(obj)
select(ink_parts)
bpy.ops.object.convert(target="MESH")
ink = join(list(bpy.context.selected_objects), "Brand_budil_Ink")
ink.data.transform(ink.matrix_world)
ink.matrix_world = Matrix.Identity(4)
positions = [v.co.copy() for v in ink.data.vertices]
lo = Vector(tuple(min(v[i] for v in positions) for i in range(3)))
hi = Vector(tuple(max(v[i] for v in positions) for i in range(3)))
mark_center = (lo + hi) * .5
scale = .027 / (hi.x - lo.x)
for vertex in ink.data.vertices:
    pos = (vertex.co - mark_center) * scale
    vertex.co = (pos.x, -.02638 - center.y - pos.z, .089 - center.z + pos.y)
library = bpy.data.objects.new("AlarmClockMarks", None)
brand = bpy.data.objects.new("Brand_budil", None)
for obj in (library, brand):
    scene.collection.objects.link(obj)
brand.parent = library
ink.parent = brand
export("AlarmClockMarks.fbx", [library, brand, ink], {"EMPTY", "MESH"})

for obj in (stub, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/AlarmClock.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.17, -.37, .16))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .192
scene.camera = camera
for position, power in [((-.16, -.22, .29), 4), ((.16, .08, .15), 2)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .24
scene.render.filepath = str(assets / "Resources/LootIcons/alarm-clock-a.png")
bpy.ops.render.render(write_still=True)
