"""Adapt gltf/kettle_01.glb from Low Poly Household Goods. Pass the GLB after --."""

from math import atan2
from pathlib import Path
import sys

import bpy
from mathutils import Vector

assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
output = assets / "Content/Models/Items/ElectricKettle"
source_path = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source_path))
scene = bpy.context.scene
source = bpy.data.objects["Cylinder"]
uv = source.data.uv_layers.active.data
center = Vector((.01415, 0, .16116))
scale = .76


def material(name, color, roughness, metallic=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.roughness = roughness
    mat.metallic = metallic
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    return mat


shell = material("Warm plastic", (.58, .54, .42), .78)
trim = material("Green plastic", (.105, .215, .196), .72)
base = material("Dark plastic", (.085, .103, .096), .78)
lid = material("Replacement plastic", (.17, .30, .27), .62)
inner = material("Liner", (.26, .29, .27), .60, .28)
plaque = material("Badge plate", (.08, .11, .10), .73)
dirt = material("Dry dirt", (.27, .19, .13), .92)
wear = material("Scuffed plastic", (.38, .36, .29), .85)


def mesh(name, points, faces, mat):
    data = bpy.data.meshes.new(name)
    data.from_pydata([(Vector(p) - center) * scale for p in points], [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    data.materials.append(mat)
    return obj


def palette_key(face):
    return tuple(round(sum(uv[i].uv[k] for i in face.loop_indices) / len(face.loop_indices), 3)
                 for k in range(2))


def extract(name, keys, mat):
    faces = [face for face in source.data.polygons if palette_key(face) in keys]
    if not faces:
        raise ValueError(f"No source faces for {name}")
    vertices = sorted({i for face in faces for i in face.vertices})
    remap = {i: j for j, i in enumerate(vertices)}
    return mesh(name, [source.data.vertices[i].co for i in vertices],
                [tuple(remap[i] for i in face.vertices) for face in faces], mat)


extract("KettleHousing", {(.094, .028)}, shell)
extract("KettleShoulder", {(.962, .028)}, trim)
extract("KettleBase", {(.962, .025), (.966, .031)}, base)
replacement = extract("KettleLid", {(.953, .025)}, lid)

# Match the exposed inner liner to the 32-sided rim of the original lid.
rim_z = .29828
rim = {tuple(round(c, 5) for c in vertex.co)
       for vertex in source.data.vertices
       if abs(vertex.co.z - rim_z) < .00002 and abs(Vector((vertex.co.x - .000085, vertex.co.y)).length - .07811) < .0001}
rim = sorted(rim, key=lambda p: atan2(p[1], p[0] - .000085))
assert len(rim) == 32
liner_points = rim + [(x * .91, y * .91, .285) for x, y, _ in rim]
liner_points += [(x * 1.13, y * 1.13, .060) for x, y, _ in rim]
liner_faces = [(offset + i, offset + (i + 1) % 32, offset + (i + 1) % 32 + 32, offset + i + 32)
               for offset in (0, 32) for i in range(32)]
liner_faces.append(tuple(range(64, 96)))
open_liner = mesh("KettleOpenLiner", liner_points, liner_faces, inner)


def on_shell(x, z, offset, side=-1):
    hit, position, normal, _ = source.ray_cast(Vector((x, side * .4, z)), Vector((0, -side, 0)))
    if not hit:
        raise ValueError(f"Point outside kettle shell: {(x, z)}")
    return position + normal * offset


# The flat badge is inset into the curved wall and has a perimeter that follows the shell.
outline = [(-.042, .156), (-.037, .151), (.028, .151), (.033, .156),
           (.033, .178), (.028, .183), (-.037, .183), (-.042, .178)]
plate_front = [(x, -.1035, z) for x, z in outline]
plate_back = [on_shell(x, z, -.0009) for x, z in outline]
mesh("KettleBrandPlate", plate_front + plate_back,
     [tuple(range(8))] + [(i, i + 8, (i + 1) % 8 + 8, (i + 1) % 8) for i in range(8)], plaque)


def patches(name, outlines, mat, offset):
    points = []
    faces = []
    for side, outline in outlines:
        start = len(points)
        midpoint = [sum(p[k] for p in outline) / len(outline) for k in range(2)]
        points.extend(on_shell(x, z, offset, side) for x, z in [midpoint] + outline)
        for i in range(len(outline)):
            triangle = (start, start + 1 + i, start + 1 + (i + 1) % len(outline))
            a, b, c = (points[k] for k in triangle)
            faces.append(triangle if (b-a).cross(c-a).y * side > 0 else triangle[::-1])
    return mesh(name, points, faces, mat)


light = patches("KettleDirtLight", [
    (-1, [(-.057, .065), (-.043, .048), (-.025, .049), (-.031, .060), (-.041, .063), (-.045, .081)]),
    (1, [(.018, .059), (.041, .050), (.056, .054), (.047, .072), (.030, .068)]),
], dirt, .0011)
heavy = patches("KettleDirtHeavy", [
    (-1, [(.025, .052), (.053, .051), (.062, .069), (.053, .085), (.049, .106), (.037, .092), (.025, .094), (.017, .072)]),
    (-1, [(-.065, .221), (-.049, .212), (-.038, .223), (-.042, .236), (-.059, .231)]),
    (1, [(-.056, .090), (-.021, .112), (-.012, .139), (-.025, .144), (-.043, .127), (-.051, .112)]),
], dirt, .0014)
patches("KettleWear", [
    (-1, [(-.041, .110), (-.015, .116), (-.019, .113), (-.040, .108)]),
    (-1, [(-.035, .104), (-.019, .108), (-.024, .105), (-.034, .102)]),
], wear, .0008)

bpy.data.objects.remove(source, do_unlink=True)
export = output / "Export"
export.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(export / "ElectricKettle.fbx"), use_selection=True,
                         object_types={"MESH"}, bake_anim=False, add_leaf_bones=False, path_mode="STRIP")
points = [v.co for obj in scene.objects for v in obj.data.vertices]
print("Kettle mesh bounds:", [[round(op(p[i] for p in points), 6) for i in range(3)] for op in (min, max)])

for obj in (replacement, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/ElectricKettle.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

replacement.hide_render = False
open_liner.hide_render = True
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.19, -.58, .31))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .34
scene.camera = camera
for position, power in [((-.31, -.38, .45), 21), ((.26, .10, .32), 11)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .38
scene.render.filepath = str(assets / "Resources/LootIcons/electric-kettle-a.png")
bpy.ops.render.render(write_still=True)
