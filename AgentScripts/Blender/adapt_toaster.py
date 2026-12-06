"""Adapt gltf/toaster_01.glb from Low Poly Household Goods. Pass the original GLB after --."""

from collections import defaultdict
from pathlib import Path
import sys

import bpy
from mathutils import Vector

assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
output = assets / "Content/Models/Items/Toaster"
source_path = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source_path))
scene = bpy.context.scene
source = bpy.data.objects["Cube"]
center = Vector((.00011, .00892, .09749))
scale = .90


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


enamel = material("Baked enamel", (.40, .15, .108), .73)
steel = material("Brushed steel", (.43, .43, .39), .59, .25)
plastic = material("Charcoal plastic", (.117, .109, .098), .82)
interior = material("Slot interior", (.073, .065, .054), .83, .12)
lever = material("Lever grip", (.40, .34, .24), .76)
plaque = material("Brand plate", (.082, .079, .071), .82)
dirt = material("Crumb residue", (.22, .143, .095), .94)
wear = material("Enamel wear", (.26, .155, .126), .89)


def mesh(name, points, faces, mat):
    data = bpy.data.meshes.new(name)
    data.from_pydata([(Vector(p) - center) * scale for p in points], [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    data.materials.append(mat)
    return obj


def source_part(face):
    points = [source.data.vertices[index].co for index in face.vertices]
    uv = source.data.uv_layers.active.data
    swatch = tuple(round(sum(uv[i].uv[k] for i in face.loop_indices) / len(face.loop_indices), 3)
                   for k in range(2))
    if all(abs(p.x) < .022 and p.y < -.1305 and .161 < p.z < .174 for p in points):
        return "ToasterLever"
    if all(abs(p.x) < .018 and p.y < -.1075 and .028 < p.z < .062 for p in points):
        return "ToasterDial"
    if swatch in {(.906, .029), (.405, .032)}:
        return "ToasterSlots"
    if all(p.z > .1939 for p in points):
        return "ToasterTop"
    if swatch == (.717, .029) or all(p.y < -.130 for p in points):
        return "ToasterTrim"
    return "ToasterHousing"


materials = {
    "ToasterHousing": enamel, "ToasterTop": steel, "ToasterSlots": interior,
    "ToasterTrim": plastic, "ToasterDial": plastic, "ToasterLever": lever,
}
groups = defaultdict(list)
for face in source.data.polygons:
    groups[source_part(face)].append(face)
assert set(groups) == set(materials) and len(groups["ToasterLever"]) == 12
for name, faces in groups.items():
    vertices = sorted({index for face in faces for index in face.vertices})
    remap = {index: i for i, index in enumerate(vertices)}
    mesh(name, [source.data.vertices[i].co for i in vertices],
         [tuple(remap[i] for i in face.vertices) for face in faces], materials[name])


def front_detail(name, outline, front, back, mat):
    count = len(outline)
    return mesh(name, [(x, y, z) for y in (front, back) for x, z in outline],
                [tuple(range(count)), tuple(reversed(range(count, 2 * count)))] +
                [(i, i + count, (i + 1) % count + count, (i + 1) % count) for i in range(count)], mat)


# The fractured grip exposes the lowered stem in the same original guide.
stub = front_detail("ToasterBrokenLever",
                    [(-.009, .104), (.008, .104), (.009, .111), (.002, .113), (-.003, .118), (-.008, .116)],
                    -.144, -.123, plastic)
mesh("ToasterFracture", [(-.008, -.1443, .116), (-.003, -.1443, .118),
                         (.002, -.1443, .113), (-.002, -.1443, .111)], [(0, 3, 2, 1)], wear)
# Group the chip and its cross-section under the damaged part.
bpy.data.objects["ToasterFracture"].parent = stub

front_detail("ToasterBrandPlate",
             [(-.031, .065), (.031, .065), (.034, .068), (.034, .081),
              (.031, .084), (-.031, .084), (-.034, .081), (-.034, .068)],
             -.136, -.132, plaque)


def patches(name, surfaces, mat):
    vertices = []
    faces = []
    for outline, normal in surfaces:
        start = len(vertices)
        vertices.extend(outline)
        face = tuple(range(start, len(vertices)))
        a, b, c = map(Vector, outline[:3])
        faces.append(face if (b - a).cross(c - a).dot(Vector(normal)) > 0 else face[::-1])
    return mesh(name, vertices, faces, mat)


light = patches("ToasterDirtLight", [
    ([(.051, -.134, .035), (.064, -.134, .027), (.067, -.134, .048),
      (.060, -.134, .057), (.047, -.134, .048)], (0, -1, 0)),
    ([(.031, -.102, .195), (.043, -.109, .195), (.050, -.096, .195),
      (.054, -.084, .195), (.037, -.084, .195)], (0, 0, 1)),
], dirt)
heavy = patches("ToasterDirtHeavy", [
    ([(-.067, -.134, .136), (-.052, -.134, .129), (-.042, -.134, .137),
      (-.044, -.134, .156), (-.051, -.134, .149), (-.061, -.134, .165)], (0, -1, 0)),
    ([(.0774, -.098, .021), (.0774, -.031, .019), (.0774, .009, .026),
      (.0774, -.017, .045), (.0774, -.048, .038), (.0774, -.071, .051)], (1, 0, 0)),
    ([(-.050, .147, .195), (-.031, .148, .195), (-.025, .154, .195),
      (-.037, .162, .195), (-.058, .156, .195)], (0, 0, 1)),
], dirt)
patches("ToasterWear", [
    ([(.0770, -.078, .094), (.0770, -.021, .100), (.0770, -.049, .095),
      (.0770, -.085, .091)], (1, 0, 0)),
    ([(.0770, -.067, .086), (.0770, -.041, .089), (.0770, -.072, .083)], (1, 0, 0)),
    ([(.051, -.1334, .118), (.066, -.1334, .110), (.059, -.1334, .109)], (0, -1, 0)),
], wear)

bpy.data.objects.remove(source, do_unlink=True)
export = output / "Export"
export.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(export / "Toaster.fbx"), use_selection=True,
                         object_types={"MESH"}, bake_anim=False, add_leaf_bones=False, path_mode="STRIP")
points = [v.co for obj in scene.objects for v in obj.data.vertices]
print("Toaster mesh bounds:", [[round(op(p[i] for p in points), 6) for i in range(3)] for op in (min, max)])

replacement = bpy.data.objects["ToasterLever"]
fracture = bpy.data.objects["ToasterFracture"]
for obj in (replacement, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/Toaster.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

replacement.hide_render = False
stub.hide_render = fracture.hide_render = True
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.30, -.52, .31))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .35
scene.camera = camera
for position, power in [((-.31, -.38, .45), 21), ((.26, .10, .32), 11)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .38
scene.render.filepath = str(assets / "Resources/LootIcons/toaster-a.png")
bpy.ops.render.render(write_still=True)
