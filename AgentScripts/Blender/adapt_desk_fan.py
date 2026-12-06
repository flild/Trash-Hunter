"""Adapt the compact CR_* meshes from Room Electric Fan Kit v001. Pass its GLB after --."""

from math import radians
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
items = assets / "Content/Models/Items"
output = items / "DeskFan"
source = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
scene = bpy.context.scene
center = Vector((.30, -.003, .174))
for obj in list(scene.objects):
    if not obj.name.startswith("CR_"):
        bpy.data.objects.remove(obj, do_unlink=True)
        continue
    obj.data.transform(Matrix.Translation(-center) @ obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
bpy.context.view_layer.update()

base = bpy.data.objects["CR_Base"]
atlas = next(node.image for node in base.active_material.node_tree.nodes
             if node.type == "TEX_IMAGE" and "BaseColor" in node.image.name)
(output / "Textures").mkdir(parents=True, exist_ok=True)
(output / "Textures/DeskFanBaseColor.png").write_bytes(atlas.packed_file.data)


def material(name, color, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.roughness = roughness
    return mat


clip = material("Guard latch", (.18, .19, .17), .58)
scar = material("Fresh break", (.58, .57, .51), .75)
plate = material("Base badge", (.24, .26, .21), .52)
ink_mat = material("Badge ink", (.84, .83, .68), .52)
dirt = material("Dry dirt", (.28, .21, .14), .89)


def mesh(name, vertices, faces, mat):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    part = bpy.data.objects.new(name, data)
    scene.collection.objects.link(part)
    part.data.materials.append(mat)
    return part


def select(objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def join(objects, name):
    select(objects)
    bpy.ops.object.join()
    part = bpy.context.object
    part.name = name
    return part


def box(name, location, size, mat, bevel):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    part = bpy.context.object
    part.name = name
    part.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    part.data.materials.append(mat)
    modifier = part.modifiers.new("Edge bevel", "BEVEL")
    modifier.width = bevel
    modifier.segments = 2
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    return part


# The lower edge still catches; the broken upper catch lets the grille lean out.
grille = join([bpy.data.objects["CR_Grille"], bpy.data.objects["CR_Badge"]], "FanGrilleIntact")
damaged_grille = grille.copy()
damaged_grille.data = grille.data.copy()
scene.collection.objects.link(damaged_grille)
damaged_grille.name = "FanGrilleLoose"
pivot = Vector((0, -.070, .150)) - Vector((0, center.y, center.z))
damaged_grille.data.transform(Matrix.Translation(pivot) @ Matrix.Rotation(radians(12), 4, "X")
                              @ Matrix.Translation(-pivot))
latch = box("FanLatch", (0, -.040-center.y, .338-center.z), (.025, .071, .012), clip, .003)
latch.parent = grille
stub = box("FanLatchStub", (0, -.038-center.y, .337-center.z), (.025, .050, .010), clip, .002)
stub.parent = damaged_grille
break_face = [(x, -.064 + offset - center.y, z-center.z) for x, offset, z in
              [(-.011, 0, .334), (.010, -.001, .334), (.009, .002, .341),
               (.001, -.003, .339), (-.004, .001, .341), (-.009, -.002, .339)]]
fracture = mesh("FanLatchFracture", break_face, [tuple(range(len(break_face)))], scar)
fracture.parent = damaged_grille


def on_base(x, y, lift):
    hit, point, _, _ = base.ray_cast(Vector((x, y, -.07)), Vector((0, 0, -1)))
    if not hit:
        raise ValueError(f"Point outside fan base: {(x, y)}")
    return point + Vector((0, 0, lift))


# Badge and mud follow the top of the original base.
badge_x, badge_y = .036, -.055
plate_points = [on_base(badge_x + x, badge_y + y, .0016)
                for x, y in [(-.031, -.013), (.031, -.013), (.031, .013), (-.031, .013)]]
mesh("FanBrandPlate", plate_points, [(0, 1, 2, 3)], plate)


def dirt_patches(name, outlines):
    patches = []
    for outline in outlines:
        mid_x = sum(x for x, _ in outline) / len(outline)
        mid_y = sum(y for _, y in outline) / len(outline)
        points = [on_base(mid_x, mid_y, .0010)] + [on_base(x, y, .0010) for x, y in outline]
        faces = [(0, i, 1 + i % len(outline)) for i in range(1, len(points))]
        patches.append(mesh(name, points, faces, dirt))
    return join(patches, name)


light = dirt_patches("FanDirtLight", [
    [(-.071, .010), (-.058, .009), (-.047, .020), (-.063, .025), (-.076, .024)],
    [(-.079, .032), (-.071, .030), (-.067, .036), (-.076, .040)],
])
heavy = dirt_patches("FanDirtHeavy", [
    [(-.068, -.043), (-.060, -.050), (-.046, -.039), (-.025, -.035), (-.032, -.021), (-.052, -.020), (-.071, -.028)],
    [(.080, -.009), (.088, -.002), (.084, .013), (.072, .023), (.066, .018), (.068, .003)],
    [(-.061, .041), (-.048, .037), (-.033, .045), (-.048, .056)],
])


def export(name, objects, object_types):
    folder = output / "Export"
    folder.mkdir(exist_ok=True)
    select(objects)
    bpy.ops.export_scene.fbx(filepath=str(folder / name), use_selection=True,
                             bake_anim=False, object_types=object_types, add_leaf_bones=False,
                             path_mode="STRIP")


fan_meshes = list(scene.objects)
points = [obj.matrix_world @ vertex.co for obj in fan_meshes for vertex in obj.data.vertices]
print("Fan Blender min/max:", [tuple(round(limit(p[i] for p in points), 6) for i in range(3))
                               for limit in (min, max)])
export("DeskFan.fbx", fan_meshes, {"MESH"})

library_path = items / "ItemBrandMarks/Source~/ItemBrandMarks.blend"
with bpy.data.libraries.load(str(library_path)) as (_, loaded):
    loaded.collections = ["shurup · RU"]
collection = loaded.collections[0]
ink_parts = [obj for obj in collection.objects if obj.type == "FONT" or obj.name.startswith("Motif")]
for obj in ink_parts:
    scene.collection.objects.link(obj)
select(ink_parts)
bpy.ops.object.convert(target="MESH")
wordmark = join(list(bpy.context.selected_objects), "Brand_shurup_Ink")
wordmark.data.transform(wordmark.matrix_world)
wordmark.matrix_world = Matrix.Identity(4)
verts = [vertex.co.copy() for vertex in wordmark.data.vertices]
lo = Vector(tuple(min(v[i] for v in verts) for i in range(3)))
hi = Vector(tuple(max(v[i] for v in verts) for i in range(3)))
mark_center = (lo + hi) / 2
scale = min(.052 / (hi.x - lo.x), .020 / (hi.y - lo.y))
for vertex in wordmark.data.vertices:
    pos = (vertex.co - mark_center) * scale
    vertex.co = on_base(badge_x + pos.x, badge_y + pos.y, .0023 + pos.z)
wordmark.data.materials.clear()
wordmark.data.materials.append(ink_mat)
for poly in wordmark.data.polygons:
    poly.material_index = 0

library = bpy.data.objects.new("DeskFanMarks", None)
brand = bpy.data.objects.new("Brand_shurup", None)
for obj in (library, brand):
    scene.collection.objects.link(obj)
brand.parent = library
wordmark.parent = brand
export("DeskFanMarks.fbx", [library, brand, wordmark], {"EMPTY", "MESH"})

for obj in (grille, latch, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/DeskFan.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

# The bag sprite shows the complete silhouette.
for obj in (damaged_grille, stub, fracture):
    obj.hide_render = True
for obj in (grille, latch):
    obj.hide_render = False
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.29, -.62, .31))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .42
scene.camera = camera
for position, power in [((-.31, -.38, .45), 21), ((.26, .10, .32), 11)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .38
scene.render.filepath = str(assets / "Resources/LootIcons/desk-fan-a.png")
bpy.ops.render.render(write_still=True)
