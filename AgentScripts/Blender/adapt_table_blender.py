"""Adapt gltf/blender_01.glb from Low Poly Household Goods. Pass the original GLB after --."""

from collections import defaultdict
from math import atan2, cos, pi, sin
from pathlib import Path
import sys

import bpy
from mathutils import Vector


assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
output = assets / "Content/Models/Items/TableBlender"
source_path = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source_path))
scene = bpy.context.scene
source = bpy.data.objects["Cube"]
center = Vector((.02429, .001245, .20055))
scale = .88


def material(name, color, roughness, metallic=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    return mat


base = material("Ocher enamel", (.36, .23, .108), .69)
jar = material("Smoky green plastic", (.24, .35, .32), .57)
dark = material("Dark rubber", (.072, .078, .067), .82)
liner = material("Jar liner", (.125, .24, .21), .66)
steel = material("Blade steel", (.42, .43, .39), .53, .30)
dirt = material("Dried residue", (.185, .121, .071), .94)
wear = material("Plastic wear", (.32, .40, .35), .86)


def mesh(name, points, faces, mat):
    data = bpy.data.meshes.new(name)
    data.from_pydata([(Vector(p) - center) * scale for p in points], [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    data.materials.append(mat)
    return obj


def group(face):
    points = [source.data.vertices[i].co for i in face.vertices]
    if all(p.z > .36299 for p in points):
        return "BlenderLid"
    if all(p.z < .13288 for p in points):
        return "BlenderBase" if min(p.z for p in points) < .12762 else "BlenderSocket"
    if any(p.x > .073 for p in points):
        return "BlenderHandle"
    return "BlenderJar"


parts = defaultdict(list)
for face in source.data.polygons:
    parts[group(face)].append(face)
materials = {"BlenderLid": dark, "BlenderBase": base, "BlenderSocket": dark,
             "BlenderHandle": jar, "BlenderJar": jar}
assert set(parts) == set(materials)
for name, faces in parts.items():
    indices = sorted({i for face in faces for i in face.vertices})
    remap = {index: i for i, index in enumerate(indices)}
    mesh(name, [source.data.vertices[i].co for i in indices],
         [tuple(remap[i] for i in face.vertices) for face in faces], materials[name])


# Match the source rim exactly. The lid's underside closes its mesh, and the
# inner wall and rim remain readable when the lid is missing.
axis = Vector((.0008, .001245, 0))
rim = sorted({tuple(v.co) for v in source.data.vertices if abs(v.co.z - .36304) < .00004},
             key=lambda v: atan2(v[1] - axis.y, v[0] - axis.x))
assert len(rim) == 12
count = len(rim)
lid = bpy.data.objects["BlenderLid"]
mesh("BlenderLidUnderside", rim, [tuple(reversed(range(count)))], dark).parent = lid


def ring(factor, height):
    return [(axis.x + (x - axis.x) * factor, axis.y + (y - axis.y) * factor, height) for x, y, _ in rim]


def band(start):
    return [(start + i, start + (i + 1) % count, start + (i + 1) % count + count, start + i + count)
            for i in range(count)]


mesh("BlenderRim", rim + ring(.91, .3628), band(0), jar)
inner = mesh("BlenderOpenJar", ring(.91, .3628) + ring(.84, .198) + ring(.54, .177),
             band(0) + band(count) + [tuple(range(2 * count, 3 * count))], liner)
mesh("BlenderBlade", [(-.035, -.006, .195), (-.008, -.011, .187), (.032, -.012, .190),
                      (.039, .003, .196), (.008, .009, .187), (-.032, .010, .191)],
     [(0, 1, 4, 5), (1, 2, 3, 4)], steel).parent = inner


# Keep details flush to the faceted body by casting them onto the source shell.
def front(x, z, offset):
    hit, point, _, _ = source.ray_cast(Vector((x, -.13, z)), Vector((0, 1, 0)))
    if not hit:
        raise ValueError(f"Detail misses source shell at {x}, {z}")
    return point.x, point.y - offset, point.z


def front_patches(name, outlines, mat, offset):
    points = []
    faces = []
    for outline in outlines:
        start = len(points)
        points.extend(front(x, z, offset) for x, z in outline)
        faces.append(tuple(range(start, len(points))))
    return mesh(name, points, faces, mat)


def plaque(name, outline, y_front, y_back, mat):
    n = len(outline)
    return mesh(name, [(x, y, z) for y in (y_front, y_back) for x, z in outline],
                [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] +
                [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)], mat)


plaque("BlenderBrandPlate", [(-.030, .078), (.030, .078), (.030, .101), (-.030, .101)], -.069, -.054, dark)
dial = [(cos(i * pi / 6) * .015, .046 + sin(i * pi / 6) * .015) for i in range(12)]
plaque("BlenderDial", dial, -.080, -.063, dark)
plaque("BlenderDialTip", [(-.0013, .049), (.0013, .049), (.0013, .058), (-.0013, .058)], -.0805, -.079, wear)

for height, width in ((.232, .007), (.257, .012), (.282, .007), (.307, .012)):
    front_patches(f"BlenderMeasure{int(height * 1000)}", [
        [(-.011, height), (-.011 + width, height), (-.011 + width, height + .0017), (-.011, height + .0017)]
    ], wear, .00045)

light = front_patches("BlenderDirtLight", [
    [(.005, .167), (.016, .173), (.015, .192), (.005, .201), (.007, .185), (.001, .177)],
    [(-.026, .013), (-.009, .010), (-.011, .020), (-.023, .027)],
], dirt, .0014)
heavy = front_patches("BlenderDirtHeavy", [
    [(-.047, .280), (-.036, .273), (-.032, .284), (-.039, .291), (-.043, .311), (-.051, .302)],
    [(.031, .021), (.055, .025), (.048, .038), (.039, .035), (.029, .044)],
], dirt, .0014)
front_patches("BlenderWear", [
    [(.028, .335), (.046, .326), (.036, .328)],
    [(-.038, .066), (-.026, .060), (-.040, .062)],
], wear, .0007)

bpy.data.objects.remove(source, do_unlink=True)
export = output / "Export"
export.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(export / "TableBlender.fbx"), use_selection=True,
                         object_types={"MESH"}, bake_anim=False, add_leaf_bones=False, path_mode="STRIP")
for obj in (lid, *lid.children, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/TableBlender.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

for obj in (lid, *lid.children):
    obj.hide_render = False
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.26, -.58, .22))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .40
scene.camera = camera
for position, power in [((-.30, -.38, .45), 23), ((.28, .10, .31), 12)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .37
scene.render.filepath = str(assets / "Resources/LootIcons/table-blender-a.png")
bpy.ops.render.render(write_still=True)
