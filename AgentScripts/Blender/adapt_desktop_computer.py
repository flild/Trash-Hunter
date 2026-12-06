"""Adapt the CPU mesh from Retro Office Pack. Run Blender from the project root."""
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

project = Path.cwd()
vendor = project / 'Logs/ITM-130'
output = project / 'Assets/TrashHunter/Content/Models/Items/DesktopComputer'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def material(name, color, roughness, metallic=0):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = next(node for node in result.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    shader.inputs['Metallic'].default_value = metallic
    return result


shell = material('Case Plastic', (.29, .272, .232), .73)
paint = material('Side Cover', (.256, .239, .203), .77, .12)
steel = material('Recess and Ports', (.066, .070, .067), .8, .26)
badge = material('Badge Plate', (.068, .081, .085), .66)
dirt = material('Dry Dirt', (.14, .103, .070), .98)
print_surface = material('Drive Fascia', (.29, .272, .232), .75)

# Keep the original 80 x 25 pixel drive fascia. Other atlas regions belong to
# the companion models or the discarded monitor pedestal.
source = bpy.data.images.load(str(vendor / 'Pc Retro_texture.png'))
assert tuple(source.size) == (512, 512)
source_pixels = list(source.pixels)
front = bpy.data.images.new('Drive Fascia', width=80, height=25, alpha=False)
pixels = []
for y in range(391, 416):
    for x in range(216, 296):
        r, g, b, _ = source_pixels[(y * 512 + x) * 4:][:4]
        gray = .21 * r + .72 * g + .07 * b
        pixels.extend((.76 * (.63 * r + .37 * gray), .76 * (.63 * g + .37 * gray),
                       .76 * (.63 * b + .37 * gray), 1.0))
front.pixels.foreach_set(pixels)
texture = output / 'Textures/DriveFascia.png'
texture.parent.mkdir(parents=True, exist_ok=True)
front.filepath_raw = str(texture)
front.file_format = 'PNG'
front.save()
front.pack()
nodes = print_surface.node_tree.nodes
image_node = nodes.new('ShaderNodeTexImage')
image_node.image = front
image_node.interpolation = 'Closest'
print_surface.node_tree.links.new(image_node.outputs['Color'],
    next(node for node in nodes if node.type == 'BSDF_PRINCIPLED').inputs['Base Color'])


def shape(name, vertices, faces, surface):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    mesh.materials.append(surface)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    return obj


def normals(obj):
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(mesh, faces=list(mesh.faces))
    mesh.to_mesh(obj.data)
    mesh.free()


def bevel(obj, width):
    modifier = obj.modifiers.new('Molded edges', 'BEVEL')
    modifier.width = width
    modifier.segments = 2
    normal = obj.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
    normal.keep_sharp = True


def box(name, low, high, surface, radius):
    x, y, z = low
    a, b, c = high
    obj = shape(name, [(x, y, z), (a, y, z), (a, b, z), (x, b, z),
                       (x, y, c), (a, y, c), (a, b, c), (x, b, c)],
                [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
                 (2, 3, 7, 6), (3, 0, 4, 7)], surface)
    bevel(obj, radius)
    return obj


def side_cover(name, outline):
    count = len(outline)
    obj = shape(name, [(x, y, z) for x in (.220, .226) for y, z in outline],
                [tuple(range(count)), tuple(reversed(range(count, 2 * count)))] +
                [(i, i + count, (i + 1) % count + count, (i + 1) % count)
                 for i in range(count)], paint)
    normals(obj)
    bevel(obj, .0014)
    return obj


vertices, uv, faces = [], [], []
cpu = (vendor / 'PC_Retro.obj').read_text(encoding='utf-8').split('o CPU\n')[1].split('o Monitor')[0]
for line in cpu.splitlines():
    fields = line.split()
    if not fields:
        continue
    if fields[0] == 'v':
        x, y, z = map(float, fields[1:])
        vertices.append((x * .72, (z + .0671875) * .72, y * .72))
    elif fields[0] == 'vt':
        uv.append(tuple(map(float, fields[1:])))
    elif fields[0] == 'f':
        faces.append([tuple(int(index) - 1 for index in corner.split('/')) for corner in fields[1:]])

assert (len(vertices), len(faces)) == (16, 14)
width = vertices[0][0]
back = vertices[0][1]
front_edge = vertices[1][1]
height = vertices[0][2]
# Retain the source footprint and lower case. Rebuild the top at the original
# shoulder rather than retaining the raised plinth for the separate CRT.
housing = box('DesktopHousing', (-width, front_edge, 0),
              (.219, back, height), shell, .004)
front_face = list(reversed(faces[5]))
fascia = shape('DriveFascia', [(vertices[i][0] * .968, front_edge - .0006,
                               .004 + vertices[i][2] * .94) for i, _, _ in front_face],
               [(0, 1, 2, 3)], print_surface)
uv_map = fascia.data.uv_layers.new()
for index, (_, original_uv, _) in enumerate(front_face):
    u, v = uv[original_uv]
    u = (u * 512 - 216) / 80
    v = (v * 512 - 391) / 25
    uv_map.data[index].uv = (.006 + .988 * u, .02 + .96 * v)

box('CoverRecess', (.219, -.197, .017), (.221, .198, .125), steel, .0012)
for row, z in enumerate((.039, .057, .075)):
    box(f'ChassisRail{row + 1}', (.221, .060, z), (.223, .169, z + .006), paint, .001)
broken = side_cover('SideCoverBroken',
    [(-.206, .010), (.015, .010), (.041, .035), (-.004, .064),
     (.036, .092), (.010, .132), (-.206, .132)])
repaired = side_cover('SideCoverRepaired',
    [(-.206, .010), (.207, .010), (.207, .132), (-.206, .132)])

box('DesktopBadgePlate', (-.177, front_edge - .0032, .029),
    (-.095, front_edge - .0009, .052), badge, .0017)
for row, z in enumerate((.041, .056, .071, .086, .101)):
    box(f'RearVent{row + 1}', (-.143, back - .001, z),
        (-.052, back + .0013, z + .004), steel, .0007)
box('RearSocket', (.099, back - .001, .039), (.153, back + .0014, .078), steel, .002)


def stains(name, outlines):
    points, polygons = [], []
    for outline in outlines:
        start = len(points)
        points.extend((x, y, height + .00035) for x, y in outline)
        polygons.append(tuple(range(start, len(points))))
    return shape(name, points, polygons, dirt)


light = stains('DesktopDirtLight', [
    [(-.174, -.115), (-.142, -.153), (-.104, -.143), (-.117, -.099), (-.157, -.095)],
    [(.093, .074), (.115, .052), (.155, .062), (.172, .098), (.140, .118)],
])
heavy = stains('DesktopDirtHeavy', [
    [(-.191, .052), (-.150, .021), (-.101, .034), (-.120, .090), (-.183, .092)],
    [(.074, -.140), (.125, -.173), (.189, -.152), (.185, -.113), (.145, -.096), (.097, -.106)],
    [(-.028, -.045), (.013, -.067), (.049, -.050), (.056, -.018), (.016, .009), (-.013, -.007)],
])

center = Vector(((.226 - width) / 2, (front_edge - .0032 + back + .0014) / 2,
                 (height + .00035) / 2))
for part in scene.objects:
    part.location -= center

bpy.ops.object.select_all(action='SELECT')
fbx = output / 'Export/DesktopComputer.fbx'
fbx.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, bake_anim=False,
                         object_types={'MESH'}, add_leaf_bones=False, path_mode='STRIP')
for obj in (repaired, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
model = output / 'Source~/DesktopComputer.blend'
model.parent.mkdir(parents=True, exist_ok=True)
bpy.data.libraries.write(str(model), {scene}, compress=True)

broken.hide_render = True
repaired.hide_render = False
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
bpy.ops.object.camera_add(location=(.58, -.90, .58))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .68
scene.camera = camera
for position, power, size in [((-.48, -.8, .65), 130, .72), ((.58, -.20, .58), 65, .64)]:
    bpy.ops.object.light_add(type='AREA', location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
    lamp.data.energy = power
    lamp.data.size = size
scene.render.filepath = str(project / 'Assets/TrashHunter/Resources/LootIcons/desktop-computer-a.png')
bpy.ops.render.render(write_still=True)
