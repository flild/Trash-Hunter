"""Adapt Lewie's Speaker from the extracted Retro Props .blend.

Run Blender in background with retro_props.blend open and pass the sibling
Speaker_Texture.png after --. Export the game mesh, materials and inventory icon.
"""
from pathlib import Path
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

project = Path(__file__).resolve().parents[2]
assets = project / "Assets/TrashHunter"
output = assets / "Content/Models/Items/Speaker"
textures = output / "Textures"
textures.mkdir(parents=True, exist_ok=True)
atlas_path = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

source = bpy.data.objects["Speaker"]
housing = source.data.copy()
# Face 33 is the recessed grille. Its twelve vertices give both covers their outline.
cover = housing.polygons[33]
assert len(cover.vertices) == 12 and cover.normal.y < -.9
outline = [(housing.vertices[i].co.x, housing.vertices[i].co.z) for i in cover.vertices]
mesh = bmesh.new()
mesh.from_mesh(housing)
mesh.faces.ensure_lookup_table()
bmesh.ops.delete(mesh, geom=[mesh.faces[33]], context="FACES_ONLY")
mesh.to_mesh(housing)
mesh.free()

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scale = .18

def point(x, y, z):
    return (x * scale, (y + .60926342) * scale, (z - 1) * scale)

def front_y(z):
    return -.7 - .26 * z

def material(name, color, roughness, texture=None):
    surface = bpy.data.materials.new(name)
    surface.diffuse_color = (*color, 1)
    surface.use_nodes = True
    shader = next(node for node in surface.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    if texture:
        image = surface.node_tree.nodes.new("ShaderNodeTexImage")
        image.image = texture
        surface.node_tree.links.new(image.outputs["Color"], shader.inputs["Base Color"])
    return surface

atlas = bpy.data.images.load(str(atlas_path), check_existing=False)
atlas.pack()
(textures / "SpeakerCabinet.png").write_bytes(atlas_path.read_bytes())

# An original basket weave, distinct from the dotted metal print in the source atlas.
cloth_image = bpy.data.images.new("SpeakerCloth", width=256, height=256, alpha=False)
rng = random.Random(170)
pixels = []
for y in range(256):
    for x in range(256):
        across = (x // 4 + y // 4) % 2 == 0
        thread = (y if across else x) % 4
        value = (.14, .26, .30, .20)[thread] + rng.uniform(-.018, .018)
        pixels.extend((value * 1.12, value, value * .84, 1))
cloth_image.pixels.foreach_set(pixels)
cloth_image.file_format = "PNG"
cloth_image.filepath_raw = str(textures / "SpeakerCloth.png")
cloth_image.save()
cloth_image.pack()

wood = material("Cabinet", (.44, .31, .18), .78, atlas)
cloth = material("Woven Cloth", (.24, .20, .17), .96, cloth_image)
baffle = material("Black Baffle", (.033, .031, .027), .85)
cone = material("Paper Cone", (.063, .056, .046), .87)
surround = material("Rubber Surround", (.028, .028, .025), .72)
badge = material("Badge Plate", (.095, .080, .065), .48)
dirt = material("Dry Dirt", (.14, .092, .058), .94)

def link(name, data, surface):
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    data.materials.clear()
    data.materials.append(surface)
    return obj

for vertex in housing.vertices:
    vertex.co = point(*vertex.co)
link("SpeakerHousing", housing, wood)

def panel(name, points, faces, surface, depth=0, use_uv=False):
    data = bpy.data.meshes.new(name)
    data.from_pydata([point(x, front_y(z) + depth + offset, z) for x, z, offset in points], [], faces)
    data.update()
    if use_uv:
        uvs = data.uv_layers.new()
        for loop in data.loops:
            x, z, _ = points[loop.vertex_index]
            uvs.data[loop.index].uv = ((x + .88) / 1.76, (z - .12) / 1.76)
    return link(name, data, surface)

def flat(points):
    return [(x, z, 0) for x, z in points]

edge = list(range(len(outline)))
panel("GrilleIntact", flat(outline), [edge], cloth, -.001, True)
# The torn cloth follows the rim. Around the opening, curled edges sit forward
# of the cloth and expose the paper cone through a real hole in the mesh.
tear = [( .05, .70, -.023), (.31, .72, -.005), (.43, .79, -.030),
        (.35, .89, -.015), (.54, .99, -.033), (.43, 1.13, -.020),
        (.30, 1.20, -.038), (.18, 1.13, -.024), (.10, 1.17, -.030),
        (-.01, 1.07, -.057), (.06, .98, -.012), (-.10, .87, -.041)]
ring = [(i, (i + 1) % len(edge), (i + 1) % len(edge) + len(edge), i + len(edge)) for i in edge]
panel("GrilleTorn", flat(outline) + tear, ring, cloth, -.001, True)
panel("SpeakerBaffle", flat(outline), [edge], baffle, .15)

def driver(name, x, z, profiles, surface):
    steps = 32
    points = [(x + radius * math.cos(2 * math.pi * i / steps),
               z + radius * math.sin(2 * math.pi * i / steps), depth)
              for radius, depth in profiles for i in range(steps)]
    faces = []
    for row in range(len(profiles) - 1):
        for i in range(steps):
            here = row * steps + i
            following = row * steps + (i + 1) % steps
            faces.append((here, following, following + steps, here + steps))
    faces.append(tuple((len(profiles) - 1) * steps + i for i in range(steps)))
    panel(name, points, faces, surface)

driver("WooferSurround", .12, .91, [(.61, .148), (.57, .086), (.49, .105)], surround)
driver("WooferCone", .12, .91, [(.50, .104), (.20, .139), (.14, .086), (.035, .066)], cone)
driver("Tweeter", -.25, 1.55, [(.22, .148), (.19, .092), (.11, .13), (.04, .079)], cone)

def patch(name, outlines, surface, depth):
    points, faces = [], []
    for polygon in outlines:
        faces.append(tuple(range(len(points), len(points) + len(polygon))))
        points.extend(flat(polygon))
    return panel(name, points, faces, surface, depth)

patch("SpeakerBadgePlate", [[(-.77, .22), (-.34, .22), (-.34, .342), (-.77, .342)]], badge, -.015)
patch("SpeakerDirtLight", [
    [(-.72, .41), (-.55, .40), (-.50, .47), (-.59, .54), (-.72, .50)],
    [(.51, .38), (.73, .39), (.71, .47), (.56, .49)],
], dirt, -.006)
patch("SpeakerDirtHeavy", [
    [(-.74, 1.27), (-.67, 1.25), (-.59, 1.31), (-.66, 1.40), (-.76, 1.37)],
    [(.53, 1.43), (.76, 1.46), (.78, 1.62), (.72, 1.69), (.64, 1.57), (.54, 1.59)],
    [(.62, .53), (.78, .50), (.79, .64), (.74, .69), (.66, .64)],
], dirt, -.006)

bpy.ops.object.select_all(action="SELECT")
export = output / "Export/Speaker.fbx"
export.parent.mkdir(exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(export), use_selection=True, bake_anim=False,
                         object_types={"MESH"}, add_leaf_bones=False, path_mode="STRIP")
for name in ("GrilleTorn", "SpeakerDirtLight", "SpeakerDirtHeavy"):
    bpy.data.objects[name].hide_render = True
    bpy.data.objects[name].hide_set(True)

blend = output / "Source~/Speaker.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
bpy.ops.object.camera_add(location=(.38, -.85, .27))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .57
scene.camera = camera
for position, power in [((-.4, -.6, .65), 60), ((.45, -.25, .26), 30)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .7
scene.render.filepath = str(assets / "Resources/LootIcons/speaker-a.png")
bpy.ops.render.render(write_still=True)
