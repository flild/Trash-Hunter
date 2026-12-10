"""Adapt Flipperside's CC0 doll, and export the model and inventory icon."""

import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[2]
FOLDER = PROJECT / 'Assets/TrashHunter/Content/Models/Items/RolyPolyDoll'
SOURCE = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
PARTS = ('Shell', 'Hood', 'Face', 'LeftHand', 'RightHand')


def weather_atlas():
    image = bpy.data.images.load(str(SOURCE / 'RolyPolyDoll_BaseColor.png'))
    width, height = image.size
    colors = list(image.pixels)
    randomizer = random.Random(380)
    scrapes = [(x, y, randomizer.uniform(2, 8), randomizer.uniform(1, 3))
               for x, y in [(41, 287), (85, 279), (153, 282), (226, 290),
                            (267, 281), (308, 278), (346, 299), (424, 284), (473, 294)]]
    for y in range(height):
        for x in range(width):
            offset = 4 * (y * width + x)
            red, green, blue = colors[offset:offset + 3]
            if red < green * 1.65 or red < blue * 1.75:
                continue
            # Keep the face and the cream trim. Shift the red plastic toward aged lacquer.
            red, green, blue = .82 * red, .92 * green + .040, .90 * blue + .035
            if .501 * height < y < .75 * height:
                # The shell's circumferential mould line follows the UV ring at V=.624.
                seam = y - .624 * height - .35 * math.sin(x * .085)
                relief = -.12 * math.exp(-((seam + .9) / .95) ** 2)
                relief += .09 * math.exp(-((seam - 1.15) / 1.1) ** 2)
                rub = .08 * max(0, 1 - (y - .501 * height) / 29)
                rub *= .65 + .35 * math.sin(x * .12) ** 2
                for cx, cy, rx, ry in scrapes:
                    if abs(x - cx) >= rx or abs(y - cy) >= ry:
                        continue
                    mark = 1 - ((x - cx) / rx) ** 2 - ((y - cy) / ry) ** 2
                    rub += max(0, mark) * randomizer.uniform(.17, .29)
                red += relief * .72 - rub * .25
                green += relief * .40 + rub * .48
                blue += relief * .35 + rub * .34
            colors[offset:offset + 3] = [min(1, max(0, value)) for value in (red, green, blue)]
    image.pixels[:] = colors
    image.filepath_raw = str(FOLDER / 'Textures/RolyPolyDollBaseColor.png')
    image.file_format = 'PNG'
    image.save()
    image.pack()
    return image


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE / 'RolyPolyDoll.glb'))
parts = sorted((obj for obj in bpy.context.selected_objects if obj.type == 'MESH'), key=lambda obj: obj.name)
assert len(parts) == len(PARTS) and sum(len(obj.data.polygons) for obj in parts) == 908
for obj, name in zip(parts, PARTS):
    obj.name = name
    obj.data.name = name

image = weather_atlas()
material = bpy.data.materials.new('WornRedPlastic')
material.use_nodes = True
nodes = material.node_tree.nodes
shader = next(node for node in nodes if node.type == 'BSDF_PRINCIPLED')
shader.inputs['Roughness'].default_value = .59
texture = nodes.new('ShaderNodeTexImage')
texture.image = image
material.node_tree.links.new(texture.outputs['Color'], shader.inputs['Base Color'])
for obj in parts:
    obj.data.materials.clear()
    obj.data.materials.append(material)

bpy.data.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(FOLDER / 'Source~/RolyPolyDoll.blend'))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=str(FOLDER / 'Export/RolyPolyDoll.fbx'), use_selection=True,
    object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False,
)

scene = bpy.context.scene
scene.render.film_transparent = True
scene.render.resolution_x = 128
scene.render.resolution_y = 128
scene.render.resolution_percentage = 100
focus = Vector((0, 0, .121))
bpy.ops.object.camera_add(location=(.17, -.68, .285))
camera = bpy.context.object
camera.rotation_euler = (focus - camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .275
scene.camera = camera
for position, power, color in [((-.3, -.35, .50), 15, (.88, .94, 1)), ((.27, .12, .31), 10, (1, .84, .71))]:
    bpy.ops.object.light_add(type='AREA', location=position)
    bpy.context.object.data.energy = power
    bpy.context.object.data.color = color
    bpy.context.object.data.size = .35

scene.render.filepath = str(PROJECT / 'Assets/TrashHunter/Resources/LootIcons/roly-poly-doll-a.png')
bpy.ops.render.render(write_still=True)
