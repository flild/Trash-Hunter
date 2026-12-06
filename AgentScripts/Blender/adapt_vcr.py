"""Adapt the Vinish VCR with a replaceable shutter and export an FBX and inventory icon.

From the project root, run Blender in background mode with --factory-startup
--python-exit-code 1 --python AgentScripts/Blender/adapt_vcr.py. The source GLB
must be in Logs/ITM-100 and match the hash in docs/THIRD_PARTY_NOTICES.md.
"""
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

project = Path.cwd()
items = project / 'Assets/TrashHunter/Content/Models/Items'
output = items / 'Vcr'
work = project / 'Logs/ITM-100'

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=str(work / 'vcr.glb'))
body = bpy.data.objects['VCR']
bpy.data.objects.remove(bpy.data.objects['Tape'], do_unlink=True)

names = {
    'VCR_Body': 'VcrHousing', 'Plastic_Dark': 'TapeSlot', 'Slot': 'VentSlots',
    'Metal': 'Controls', 'LED_Green': 'IndicatorGreen', 'LED_Red': 'IndicatorRed',
    'Rubber': 'Feet', 'VCR_Print': 'FrontPrint', 'Clock': 'Display',
    'Jack_Yellow': 'JackYellow', 'Jack_White': 'JackWhite', 'Jack_Red': 'JackRed',
}

bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.separate(type='MATERIAL')
bpy.ops.object.mode_set(mode='OBJECT')
parts = {}
for part in list(bpy.context.selected_objects):
    material = part.data.materials[part.data.polygons[0].material_index]
    # The loose AC lead is omitted from the carried model.
    if material.name not in names:
        bpy.data.objects.remove(part, do_unlink=True)
        continue
    part.name = names[material.name]
    part.data.materials.clear()
    part.data.materials.append(material)
    for polygon in part.data.polygons:
        polygon.material_index = 0
    parts[part.name] = part

# Give the 187 mm cassette clearance within the receiver opening.
for vertex in parts['TapeSlot'].data.vertices:
    vertex.co.x = -.015 + (vertex.co.x + .015) * 1.09


def material(name, color, roughness):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = next(n for n in result.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    return result


def mesh(name, vertices, faces, surface):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    data.materials.append(surface)
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    return obj


def plate(name, outline, front, depth, surface, bevel=0):
    loop = [Vector((x, front, z)) for x, z in outline]
    count = len(loop)
    points = loop + [v + Vector((0, depth, 0)) for v in loop]
    triangles = tessellate_polygon([loop])
    faces = [tuple(triangle) for triangle in triangles]
    faces += [tuple(count + i for i in reversed(triangle)) for triangle in triangles]
    faces += [(i, i + count, (i + 1) % count + count, (i + 1) % count) for i in range(count)]
    obj = mesh(name, points, faces, surface)
    if bevel:
        modifier = obj.modifiers.new('Molded edges', 'BEVEL')
        modifier.width = bevel
        modifier.segments = 2
    return obj


shutter = material('Shutter', (.081, .085, .087), .65)
closed = plate('ShutterRepaired', [
    (-.110, .0495), (.080, .0495), (.080, .0680), (-.110, .0680),
], -.1733, .0034, shutter, bevel=.0008)
broken = plate('ShutterBroken', [
    (-.110, .0500), (.027, .0484), (.050, .0572), (.066, .0510), (.072, .0657), (-.110, .0690),
], -.1750, .0038, shutter, bevel=.0006)
badge_surface = material('Badge Plate', (.035, .043, .048), .53)
badge = plate('VcrBadgePlate', [
    (-.195, .049), (-.120, .049), (-.120, .065), (-.195, .065),
], -.1711, .003, badge_surface, bevel=.00055)

dirt_surface = material('Dry Dirt', (.14, .094, .061), .95)
housing = parts['VcrHousing']


def dirt(name, outlines):
    points, faces = [], []
    for outline in outlines:
        area = [Vector((x, y, 0)) for x, y in outline]
        start = len(points)
        for x, y in outline:
            hit, position, normal, _ = housing.ray_cast(Vector((x, y, .20)), Vector((0, 0, -1)))
            if not hit:
                raise ValueError(f'{name} falls outside the housing at {x}, {y}')
            points.append(position + normal * .00045)
        for triangle in tessellate_polygon([area]):
            a, b, c = (start + i for i in triangle)
            faces.append((a, b, c) if (points[b] - points[a]).cross(points[c] - points[a]).z > 0 else (c, b, a))
    return mesh(name, points, faces, dirt_surface)


light = dirt('VcrDirtLight', [
    [(-.190, -.113), (-.171, -.119), (-.155, -.104), (-.164, -.089), (-.179, -.091)],
    [(-.166, -.136), (-.147, -.142), (-.140, -.128), (-.149, -.120)],
    [(.134, -.133), (.156, -.138), (.171, -.127), (.161, -.115), (.144, -.120)],
])
heavy = dirt('VcrDirtHeavy', [
    [(-.203, -.072), (-.184, -.087), (-.157, -.079), (-.147, -.058), (-.164, -.045), (-.198, -.043)],
    [(-.151, -.097), (-.132, -.114), (-.105, -.108), (-.095, -.095), (-.125, -.082)],
    [(.127, -.117), (.108, -.123), (.097, -.112), (.113, -.100), (.135, -.099)],
    [(.168, -.089), (.192, -.112), (.203, -.105), (.197, -.073), (.168, -.055), (.156, -.067)],
])

# Center the exported pivot within the closed, solid footprint used by SearchPile.
center = Vector((0, (-.175 + .171) / 2, .0925 / 2))
for obj in scene.objects:
    obj.location -= center

textures = output / 'Textures'
textures.mkdir(parents=True, exist_ok=True)
for input_name, filename in [
    ('plastic', 'VcrPlastic.jpg'), ('plastic_normal', 'VcrNormal.jpg'), ('vcrFront', 'VcrFront.png'),
]:
    (textures / filename).write_bytes(bpy.data.images[input_name].packed_file.data)

# Keep the display and lamps unpowered on a portable find.
parts['Display'].data.materials[0] = material('Display Glass', (.026, .050, .043), .34)
parts['IndicatorGreen'].data.materials[0] = material('Green Lens', (.058, .126, .083), .53)
parts['IndicatorRed'].data.materials[0] = material('Red Lens', (.157, .043, .032), .53)
hull = bpy.data.materials['VCR_Body']
hull_shader = next(n for n in hull.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
hull_shader.inputs['Roughness'].default_value = .70

bpy.ops.object.select_all(action='SELECT')
fbx = output / 'Export/Vcr.fbx'
fbx.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, bake_anim=False,
                         object_types={'MESH'}, add_leaf_bones=False, path_mode='STRIP')

for obj in [closed, light, heavy]:
    obj.hide_render = True
    obj.hide_set(True)
source = output / 'Source~/Vcr.blend'
source.parent.mkdir(parents=True, exist_ok=True)
bpy.data.libraries.write(str(source), {scene}, compress=True)

scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.view_settings.view_transform = 'AgX'
bpy.ops.object.camera_add(location=(-.36, -.62, .32))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .57
scene.camera = camera
for position, power, size in [((-.3, -.48, .46), 51, .5), ((.40, -.24, .33), 28, .65)]:
    bpy.ops.object.light_add(type='AREA', location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
    lamp.data.energy = power
    lamp.data.size = size
scene.render.filepath = str(project / 'Assets/TrashHunter/Resources/LootIcons/vcr-a.png')
bpy.ops.render.render(write_still=True)
