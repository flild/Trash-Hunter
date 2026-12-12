"""Adapt Lowbit Lab's CC0 teddy bear and export the playable mesh and icon."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[2]
CONTENT = PROJECT / 'Assets/TrashHunter'
FOLDER = CONTENT / 'Content/Models/Items/TeddyBear'
SOURCE = Path(sys.argv[sys.argv.index('--') + 1]).resolve()


def math_node(tree, operation, left, right=0):
    node = tree.nodes.new('ShaderNodeMath')
    node.operation = operation
    for socket, value in zip(node.inputs, (left, right)):
        if isinstance(value, bpy.types.NodeSocket):
            tree.links.new(value, socket)
        else:
            socket.default_value = value
    return node.outputs[0]


def mix(tree, factor, original, tint, mode='MIX'):
    node = tree.nodes.new('ShaderNodeMixRGB')
    node.blend_type = mode
    for socket, value in zip(node.inputs, (factor, original, tint)):
        if isinstance(value, bpy.types.NodeSocket):
            tree.links.new(value, socket)
        else:
            socket.default_value = value
    return node.outputs[0]


def bake_cloth(obj):
    uv = obj.data.uv_layers.active
    uv.name = 'SourceUV'
    atlas = obj.data.uv_layers.new(name='ClothUV')
    obj.data.uv_layers.active = atlas
    atlas.active_render = True
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(70), island_margin=.016,
                             margin_method='FRACTION')
    bpy.ops.object.mode_set(mode='OBJECT')

    image = bpy.data.images.new('TeddyBearBaseColor', 512, 512, alpha=False)
    for material in obj.data.materials:
        tree = material.node_tree
        source = next(node for node in tree.nodes if node.type == 'TEX_IMAGE')
        source.interpolation = 'Linear'
        source_uv = tree.nodes.new('ShaderNodeUVMap')
        source_uv.uv_map = 'SourceUV'
        tree.links.new(source_uv.outputs[0], source.inputs['Vector'])

        coords = tree.nodes.new('ShaderNodeTexCoord').outputs['Generated']
        split = tree.nodes.new('ShaderNodeSeparateXYZ')
        tree.links.new(coords, split.inputs[0])
        x, y, z = (split.outputs[axis] for axis in 'XYZ')
        noise = tree.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 15
        noise.inputs['Detail'].default_value = 2
        tree.links.new(coords, noise.inputs['Vector'])
        edge = math_node(tree, 'ADD', .23, math_node(tree, 'MULTIPLY', noise.outputs['Fac'], .17))
        dirt = math_node(tree, 'MULTIPLY', math_node(tree, 'SUBTRACT', edge, z), 5.2)
        dirt.node.use_clamp = True
        color = mix(tree, .14, source.outputs['Color'], (.34, .27, .21, 1),
                    'MULTIPLY')
        color = mix(tree, dirt, color, (.36, .29, .21, 1), 'MULTIPLY')

        if material.name == 'M_fur_brown':
            curve = math_node(tree, 'SINE', math_node(tree, 'MULTIPLY', z, 17))
            center = math_node(tree, 'ADD', .5, math_node(tree, 'MULTIPLY', curve, .009))
            distance = math_node(tree, 'ABSOLUTE', math_node(tree, 'SUBTRACT', x, center))
            rear = math_node(tree, 'GREATER_THAN', y, .65)
            height = math_node(tree, 'MULTIPLY', math_node(tree, 'GREATER_THAN', z, .24),
                               math_node(tree, 'LESS_THAN', z, .57))
            panel = math_node(tree, 'MULTIPLY', rear, height)
            groove = math_node(tree, 'MULTIPLY', panel, math_node(tree, 'LESS_THAN', distance, .011))
            color = mix(tree, groove, color, (.27, .21, .17, 1), 'MULTIPLY')
            stripe = math_node(tree, 'FRACT', math_node(tree, 'MULTIPLY', z, 25))
            stitch = math_node(tree, 'MULTIPLY', math_node(tree, 'LESS_THAN', stripe, .32),
                               math_node(tree, 'LESS_THAN', distance, .023))
            color = mix(tree, math_node(tree, 'MULTIPLY', panel, stitch),
                        color, (.36, .22, .13, 1))

        emission = tree.nodes.new('ShaderNodeEmission')
        tree.links.new(color, emission.inputs['Color'])
        output = next(node for node in tree.nodes if node.type == 'OUTPUT_MATERIAL')
        tree.links.new(emission.outputs[0], output.inputs['Surface'])
        bake_target = tree.nodes.new('ShaderNodeTexImage')
        bake_target.image = image
        tree.nodes.active = bake_target

    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 1
    bpy.ops.object.bake(type='EMIT', margin=5)
    image.filepath_raw = str(FOLDER / 'Textures/TeddyBearBaseColor.png')
    image.file_format = 'PNG'
    image.save()
    image.pack()

    obj.data.uv_layers.remove(obj.data.uv_layers['SourceUV'])
    material = bpy.data.materials.new('WornPlush')
    material.use_nodes = True
    tree = material.node_tree
    material_shader = next(node for node in tree.nodes if node.type == 'BSDF_PRINCIPLED')
    material_shader.inputs['Roughness'].default_value = .94
    texture = tree.nodes.new('ShaderNodeTexImage')
    texture.image = image
    tree.links.new(texture.outputs['Color'], material_shader.inputs['Base Color'])
    obj.data.materials.clear()
    obj.data.materials.append(material)


def add_compression(obj):
    obj.shape_key_add(name='Basis')
    pressed = obj.shape_key_add(name='Compressed')
    pressed.value = 0.0
    for vertex in pressed.data:
        x, y, z = vertex.co
        torso = math.exp(-((z - .090) / .064) ** 2)
        vertex.co.x = x * (.94 - .22 * torso)
        vertex.co.y = y * (1 + .105 * torso)
        vertex.co.z = z * (.963 - .030 * torso)


def render_icon():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 16
    scene.render.film_transparent = True
    scene.render.resolution_x = 128
    scene.render.resolution_y = 128
    scene.render.resolution_percentage = 100
    focus = Vector((0, 0, .112))
    bpy.ops.object.camera_add(location=(.19, -.58, .26))
    camera = bpy.context.object
    camera.rotation_euler = (focus - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = .268
    scene.camera = camera

    for location, power, color in [
        ((-.28, -.36, .49), 17, (.90, .95, 1)),
        ((.23, .36, .32), 13, (1, .84, .70)),
    ]:
        bpy.ops.object.light_add(type='AREA', location=location)
        light = bpy.context.object
        light.rotation_euler = (focus - light.location).to_track_quat('-Z', 'Y').to_euler()
        light.data.energy = power
        light.data.color = color
        light.data.size = .35

    scene.render.filepath = str(CONTENT / 'Resources/LootIcons/teddy-bear-a.png')
    bpy.ops.render.render(write_still=True)


for subfolder in ('Export', 'Source~', 'Textures', 'UnityMaterials', 'Prefabs'):
    (FOLDER / subfolder).mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE))
bear, = [obj for obj in bpy.context.selected_objects if obj.type == 'MESH']
assert len(bear.data.polygons) == 340
bear.name = bear.data.name = 'TeddyBear'
bear.scale = (0.23 / bear.dimensions.z,) * 3
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
bake_cloth(bear)
add_compression(bear)

bpy.data.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(FOLDER / 'Source~/TeddyBear.blend'))
bpy.ops.export_scene.fbx(
    filepath=str(FOLDER / 'Export/TeddyBear.fbx'), use_selection=True,
    object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False,
)

render_icon()
