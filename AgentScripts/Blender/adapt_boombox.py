"""Adapt the Vinish Boombox to the game's replaceable antenna and export the art.

Run from the project root using Blender in background mode. The verified source
is Logs/ITM-150/boombox.glb. See docs/THIRD_PARTY_NOTICES.md for attribution.
"""
import hashlib
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

project = Path.cwd()
source = project / "Logs/ITM-150/boombox.glb"
output = project / "Assets/TrashHunter/Content/Models/Items/Boombox"
assert hashlib.sha256(source.read_bytes()).hexdigest() == (
    "d84e68e5bf0f4fbca4edb6a2d9684c1be86bea92e5a00177623aa97e25d13e55"
)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=str(source))
body = bpy.data.objects["Boombox"]
names = {
    "Boom_Body": "BoomboxHousing", "Boom_Black": "BlackTrim", "Chrome": "ChromeTrim",
    "Plastic_Trim": "Switch", "Metal": "Keys", "Knob": "Knobs", "Rubber": "GripAndFeet",
    "Grille": "SpeakerGrilles", "Tape_Window": "CassetteWindow", "Panel_Print": "TunerScale",
    "Cassette": "Cassette", "Tape_Brown": "Tape", "Reel": "Reels", "Label": "CassetteLabel",
}
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.separate(type="MATERIAL")
bpy.ops.object.mode_set(mode="OBJECT")
parts = {}
for part in bpy.context.selected_objects:
    surface = part.data.materials[part.data.polygons[0].material_index]
    part.name = names[surface.name]
    part.data.materials.clear()
    part.data.materials.append(surface)
    parts[part.name] = part


def material(name, color, roughness):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = next(node for node in result.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    return result


chrome = parts["ChromeTrim"]
intact = chrome.copy()
intact.data = chrome.data.copy()
intact.name = "AntennaIntact"
scene.collection.objects.link(intact)

# The two folded telescopic segments are the only chrome geometry behind the handle.
for part, keep_antenna in [(chrome, False), (intact, True)]:
    topology = bmesh.new()
    topology.from_mesh(part.data)
    removed = [face for face in topology.faces
               if all((part.matrix_world @ vertex.co).y > .04 for vertex in face.verts) != keep_antenna]
    bmesh.ops.delete(topology, geom=removed, context="FACES")
    topology.to_mesh(part.data)
    topology.free()


def make_mesh(name, vertices, faces, surface):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    data.materials.append(surface)
    part = bpy.data.objects.new(name, data)
    scene.collection.objects.link(part)
    return part


# Keep the rear hinge. A shortened, bent tube with an irregular dark end
# distinguishes the break from the complete antenna folded along the handle.
broken_points = [(x, y + .05, z) for x, z in
                 [(.278, .314), (.213, .316), (.176, .345), (.168, .337)]
                 for y in (-.0038, .0038)]
broken = make_mesh("AntennaBroken", broken_points + [(x, y, z - .007) for x, y, z in broken_points],
                   [], intact.data.materials[0])
topology = bmesh.new()
topology.from_mesh(broken.data)
topology.verts.ensure_lookup_table()
for ring in range(3):
    i = ring * 2
    for face in [(i, i+2, i+3, i+1), (i+8, i+9, i+11, i+10),
                 (i, i+8, i+10, i+2), (i+1, i+3, i+11, i+9)]:
        topology.faces.new([topology.verts[j] for j in face])
for face in [(0, 1, 9, 8), (6, 14, 15, 7)]:
    topology.faces.new([topology.verts[j] for j in face])
bmesh.ops.recalc_face_normals(topology, faces=list(topology.faces))
topology.to_mesh(broken.data)
topology.free()

badge = material("Badge Plate", (.05, .06, .06), .62)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -.076, .156))
plate = bpy.context.object
plate.name = "BoomboxBadgePlate"
plate.dimensions = (.096, .006, .016)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
plate.data.materials.append(badge)
bevel = plate.modifiers.new("Rounded edges", "BEVEL")
bevel.width = .001
bevel.segments = 2

dirt = material("Dry Dirt", (.14, .09, .055), .95)
housing = parts["BoomboxHousing"]
to_local = housing.matrix_world.inverted()
to_world = housing.matrix_world


def mud(name, outlines):
    points, faces = [], []
    for outline in outlines:
        footprint = [Vector((x, y, 0)) for x, y in outline]
        offset = len(points)
        for x, y in outline:
            hit, local, normal, _ = housing.ray_cast(to_local @ Vector((x, y, .38)),
                                                    to_local.to_3x3() @ Vector((0, 0, -1)))
            if not hit:
                raise ValueError(f"{name} misses the housing at {x}, {y}")
            points.append(to_world @ local + Vector((0, 0, .0005)))
        faces.extend(tuple(offset + i for i in triangle) for triangle in tessellate_polygon([footprint]))
    return make_mesh(name, points, faces, dirt)


light = mud("BoomboxDirtLight", [
    [(-.30, -.049), (-.277, -.056), (-.256, -.045), (-.270, -.032), (-.293, -.033)],
    [(-.294, -.022), (-.277, -.028), (-.270, -.015), (-.280, -.009)],
    [(.264, -.050), (.289, -.051), (.298, -.040), (.283, -.029), (.270, -.034)],
])
heavy = mud("BoomboxDirtHeavy", [
    [(-.298, .003), (-.280, -.002), (-.269, .018), (-.286, .033), (-.301, .024)],
    [(-.251, .016), (-.230, .024), (-.239, .042), (-.264, .037), (-.268, .024)],
    [(.244, .018), (.269, .011), (.283, .027), (.273, .042), (.251, .037)],
    [(.276, -.018), (.297, -.025), (.301, -.003), (.293, .015), (.282, .008)],
])

# Use a centered pivot for the physical find: width .62, height .36, depth .16.
for part in scene.objects:
    part.location -= Vector((0, -.010, .180))

textures = output / "Textures"
textures.mkdir(parents=True, exist_ok=True)
for input_name, filename in [
    ("plastic", "BoomboxPlastic.jpg"), ("grille", "SpeakerGrille.jpg"),
    ("tuner", "TunerScale.jpg"), ("label", "CassetteLabel.jpg"),
]:
    (textures / filename).write_bytes(bpy.data.images[input_name].packed_file.data)

bpy.ops.object.select_all(action="SELECT")
fbx = output / "Export/Boombox.fbx"
fbx.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, bake_anim=False,
                         object_types={"MESH"}, add_leaf_bones=False, path_mode="STRIP")

for part in [intact, light, heavy]:
    part.hide_render = True
    part.hide_set(True)
blend = output / "Source~/Boombox.blend"
blend.parent.mkdir(parents=True, exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.view_settings.view_transform = "AgX"
bpy.ops.object.camera_add(location=(.29, -.83, .39))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .75
scene.camera = camera
for position, power, size in [((-.31, -.62, .55), 70, .65), ((.40, -.28, .40), 30, .65)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = size
scene.render.filepath = str(project / "Assets/TrashHunter/Resources/LootIcons/boombox-a.png")
bpy.ops.render.render(write_still=True)

