"""Adapt Kitchen espresso-machine.glb by vinish.dev (CC BY 4.0). Pass the GLB after --."""

from collections import defaultdict
from pathlib import Path
import sys

import bpy
from mathutils import Vector


assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
output = assets / "Content/Models/Items/EspressoMachine"
source_path = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source_path))
scene = bpy.context.scene
source = bpy.data.objects["Espresso_Machine"]
points = [source.matrix_world @ v.co for v in source.data.vertices]
center = Vector((.0088, -.0745, .206))


def material(name, color, roughness, metallic=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    return mat


shell = material("Satin case", (.39, .41, .397), .69, .24)
fittings = material("Steel fittings", (.49, .51, .48), .55, .38)
dark = material("Charcoal plastic", (.054, .061, .057), .80)
gauge = material("Gauge face", (.53, .49, .35), .76)
dirt = material("Coffee stains", (.177, .10, .050), .89)
wear = material("Steel wear", (.25, .26, .23), .84)


def mesh(name, vertices, faces, mat):
    data = bpy.data.meshes.new(name)
    data.from_pydata([Vector(p) - center for p in vertices], [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    data.materials.append(mat)
    return obj


def box(name, lower, upper, material):
    x0, y0, z0 = lower
    x1, y1, z1 = upper
    return mesh(name, [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                       (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)],
                [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
                 (2, 3, 7, 6), (3, 0, 4, 7)], material)


def part(face):
    name = source.data.materials[face.material_index].name
    if name in {"Ceramic", "Coffee"}:
        return None
    top = max(points[i].z for i in face.vertices)
    if name == "Plastic_Black" and top < .075:
        return "EspressoDripTray"
    if name == "Steel_Polished" and top < .075:
        return "EspressoTrayGrille"
    return {
        "Steel": "EspressoHousing",
        "Steel_Polished": "EspressoFittings",
        "Plastic_Black": "EspressoHandle",
        "Rubber": "EspressoFeet",
        "Gauge": "EspressoGauge",
    }[name]


parts = defaultdict(list)
for face in source.data.polygons:
    name = part(face)
    if name:
        parts[name].append(face)
materials = {
    "EspressoHousing": shell, "EspressoFittings": fittings, "EspressoHandle": dark,
    "EspressoFeet": dark, "EspressoGauge": gauge, "EspressoDripTray": dark,
    "EspressoTrayGrille": fittings,
}
assert set(parts) == set(materials)
for name, faces in parts.items():
    indices = sorted({i for face in faces for i in face.vertices})
    remap = {index: i for i, index in enumerate(indices)}
    vertices = [points[i].copy() for i in indices]
    if name == "EspressoDripTray":
        # Leave clearance over the fixed base while keeping the grille at source height.
        for point in vertices:
            point.z = max(point.z, .042)
    mesh(name, vertices, [tuple(remap[i] for i in face.vertices) for face in faces], materials[name])

tray = bpy.data.objects["EspressoDripTray"]
bpy.data.objects["EspressoTrayGrille"].parent = tray
box("EspressoTrayBase", (-.146, -.279, .028), (.146, -.089, .041), dark)
rails = box("EspressoTrayRails", (-.150, -.274, .040), (-.137, -.087, .060), dark)
box("EspressoRightRail", (.137, -.274, .040), (.150, -.087, .060), dark).parent = rails
box("EspressoBrandPlate", (-.042, -.2635, .377), (.042, -.258, .397), dark)


def front_marks(name, outlines, mat, offset):
    vertices = []
    faces = []
    inverse = source.matrix_world.inverted()
    direction = inverse.to_3x3() @ Vector((0, 1, 0))
    for outline in outlines:
        first = len(vertices)
        for x, z in outline:
            hit, point, _, _ = source.ray_cast(inverse @ Vector((x, -.40, z)), direction)
            if not hit:
                raise ValueError(f"Front detail misses the source shell at {x}, {z}")
            point = source.matrix_world @ point
            vertices.append((point.x, point.y - offset, point.z))
        face = tuple(range(first, len(vertices)))
        area = sum(x * other_z - other_x * z for (x, z), (other_x, other_z)
                   in zip(outline, outline[1:] + outline[:1]))
        faces.append(face if area > 0 else tuple(reversed(face)))
    return mesh(name, vertices, faces, mat)


light = front_marks("EspressoDirtLight", [
    [(-.130, .281), (-.096, .285), (-.087, .299), (-.108, .296), (-.115, .309), (-.127, .302)],
    [(.071, .128), (.092, .141), (.103, .163), (.093, .158), (.084, .145)],
], dirt, .0011)
heavy = front_marks("EspressoDirtHeavy", [
    [(.067, .278), (.121, .283), (.139, .307), (.121, .316), (.116, .304), (.087, .303), (.073, .314)],
    [(-.119, .145), (-.091, .132), (-.071, .114), (-.091, .119), (-.113, .126)],
], dirt, .0011)
front_marks("EspressoWear", [
    [(-.139, .382), (-.109, .377), (-.119, .374)],
    [(.091, .357), (.119, .351), (.123, .355)],
], wear, .0006)

bpy.data.objects.remove(source, do_unlink=True)
export = output / "Export"
export.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(export / "EspressoMachine.fbx"), use_selection=True,
                         object_types={"MESH"}, bake_anim=False, add_leaf_bones=False, path_mode="STRIP")
for obj in (tray, *tray.children, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/EspressoMachine.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

for obj in (tray, *tray.children):
    obj.hide_render = False
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.39, -.85, .31))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .65
scene.camera = camera
for position, power in [((-.36, -.52, .56), 32), ((.33, .16, .41), 18)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .47
scene.render.filepath = str(assets / "Resources/LootIcons/espresso-machine-a.png")
bpy.ops.render.render(write_still=True)
