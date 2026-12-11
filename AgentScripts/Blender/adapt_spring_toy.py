"""Adapt Flipperside's Rainbow Spring and export both conditions and bag icons."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[2]
CONTENT = PROJECT / 'Assets/TrashHunter'
FOLDER = CONTENT / 'Content/Models/Items/SpringToy'
SOURCE = Path(sys.argv[sys.argv.index('--') + 1]).resolve()


def weathered_plastic():
    image = bpy.data.images.load(str(SOURCE / 'RainbowSpring_BaseColor.png'))
    colors = list(image.pixels)
    width, height = image.size
    for y in range(height):
        for x in range(width):
            offset = 4 * (y * width + x)
            red, green, blue = colors[offset:offset + 3]
            luminance = .2126 * red + .7152 * green + .0722 * blue
            scuff = .065 if (x + 3 * y) % 31 == 0 else 0
            colors[offset:offset + 3] = [
                min(1, .77 * (luminance + .67 * (channel - luminance)) + tint + scuff)
                for channel, tint in zip((red, green, blue), (.075, .066, .054))
            ]
    image.pixels[:] = colors
    image.filepath_raw = str(FOLDER / 'Textures/SpringToyBaseColor.png')
    image.file_format = 'PNG'
    image.save()
    image.pack()

    material = bpy.data.materials.new('WornRainbowPlastic')
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = next(node for node in nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Roughness'].default_value = .59
    texture = nodes.new('ShaderNodeTexImage')
    texture.image = image
    material.node_tree.links.new(texture.outputs['Color'], shader.inputs['Base Color'])
    return material


def radius_weight(x, center, width):
    fraction = min(1, abs(x - center) / width)
    return .5 + .5 * math.cos(math.pi * fraction)


def export(obj):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(FOLDER / f'Export/{obj.name}.fbx'), use_selection=True,
        object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False,
    )


for subfolder in ('Export', 'Source~', 'Textures', 'UnityMaterials', 'Prefabs'):
    (FOLDER / subfolder).mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE / 'RainbowSpring.glb'))
parts = [obj for obj in bpy.context.selected_objects if obj.type == 'MESH']
assert len(parts) == 3 and sum(len(obj.data.polygons) for obj in parts) == 1796
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.join()
intact = bpy.context.object
intact.name = 'SpringToy'
intact.data.name = 'Ribbon'
material = weathered_plastic()
intact.data.materials.clear()
intact.data.materials.append(material)

crushed = intact.copy()
crushed.data = intact.data.copy()
crushed.name = 'SpringToyCrushed'
crushed.data.name = 'CrushedRibbon'
bpy.context.collection.objects.link(crushed)
for vertex in crushed.data.vertices:
    x, y, z = vertex.co
    fold = radius_weight(x, .033, .067)
    height = min(1, max(0, (z - .035) / .070))
    vertex.co.x = x - .011 * fold * height
    vertex.co.y = y * (1 + .31 * fold * height) + .021 * fold * height
    vertex.co.z = z - .061 * fold * height
crushed.data.update()

intact.shape_key_add(name='Basis')
pressed = intact.shape_key_add(name='Compressed')
for vertex in pressed.data:
    x, y, z = vertex.co
    inward = max(-1, min(1, x / .075))
    arch = max(0, 1 - abs(x) / .099)
    vertex.co.x = x - .036 * inward
    vertex.co.y = y
    vertex.co.z = z - .024 * arch * min(1, z / .080)

bpy.data.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(FOLDER / 'Source~/SpringToy.blend'))

for variant in (intact, crushed):
    export(variant)

scene = bpy.context.scene
scene.render.film_transparent = True
scene.render.resolution_x = 128
scene.render.resolution_y = 128
scene.render.resolution_percentage = 100
focus = Vector((0, 0, .068))
bpy.ops.object.camera_add(location=(.16, -.55, .28))
camera = bpy.context.object
camera.rotation_euler = (focus - camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .259
scene.camera = camera
for position, power, color in [((-.3, -.35, .50), 15, (.88, .94, 1)), ((.27, .12, .31), 10, (1, .84, .71))]:
    bpy.ops.object.light_add(type='AREA', location=position)
    bpy.context.object.data.energy = power
    bpy.context.object.data.color = color
    bpy.context.object.data.size = .35

for obj, other, key in ((intact, crushed, 'spring-toy-a'), (crushed, intact, 'spring-toy-crushed')):
    obj.hide_render = False
    other.hide_render = True
    scene.render.filepath = str(CONTENT / f'Resources/LootIcons/{key}.png')
    bpy.ops.render.render(write_still=True)
