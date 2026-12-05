"""Adapt the Vinish Retro Tech rotary phone GLB and export the phone, badge and sprite.

Run Blender in background mode with --python-exit-code 1 --python this_script.py
from the project root after downloading the source named in THIRD_PARTY_NOTICES.md.
"""
import json
import math
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

project = Path.cwd()
items = project / 'Assets/TrashHunter/Content/Models/Items'
output = items / 'RotaryPhone'
work = project / 'Logs/ITM-080'

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=str(work / 'rotary-phone.glb'))
phone = bpy.data.objects['Phone']
handset = bpy.data.objects['Handset']
handset_origin = handset.matrix_world.translation.copy()
handset.parent = None
handset.location = handset_origin


def select(objects, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = active


def separate_surfaces(obj, names):
    select([obj], obj)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.separate(type='MATERIAL')
    bpy.ops.object.mode_set(mode='OBJECT')
    surfaces = {}
    for part in bpy.context.selected_objects:
        material = part.data.materials[part.data.polygons[0].material_index]
        name = names.get(material.name)
        if name is None:
            bpy.data.objects.remove(part, do_unlink=True)
            continue
        part.name = name
        part.data.materials.clear()
        part.data.materials.append(material)
        for polygon in part.data.polygons:
            polygon.material_index = 0
        surfaces[name] = part
    return surfaces


body = separate_surfaces(phone, {
    'Phone_Body': 'PhoneHousing',
    'Chrome': 'FingerWheel',
    'Dial_Card': 'NumberCard',
    'Plastic_Trim': 'CradleTrim',
    'Rubber': 'Feet',
})
receiver = separate_surfaces(handset, {
    'Phone_Body': 'HandsetShell',
    'Plastic_Trim': 'HandsetCaps',
    'Slot': 'HandsetSlots',
})
handset = bpy.data.objects.new('Handset', None)
scene.collection.objects.link(handset)
handset.location = handset_origin
for part in receiver.values():
    part.parent = handset
    part.location -= handset_origin


def material(name, color, roughness):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = next(node for node in result.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    return result


cord = material('Cord Jacket', (.19, .145, .087), .70)
cores = material('Exposed Wire', (.48, .23, .102), .46)
dirt = material('Dry Dirt', (.19, .135, .083), .96)
def tune_source(name, color, roughness, metallic=0.):
    surface = bpy.data.materials[name]
    nodes = surface.node_tree.nodes
    links = surface.node_tree.links
    shader = next(node for node in nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Roughness'].default_value = roughness
    shader.inputs['Metallic'].default_value = metallic
    base = shader.inputs['Base Color']
    image = next((node for node in nodes if node.type == 'TEX_IMAGE'
                  and node.image.name in {'plastic', 'dial'}), None)
    if image is None:
        base.default_value = (*color, 1)
    else:
        multiply = nodes.new('ShaderNodeMixRGB')
        multiply.blend_type = 'MULTIPLY'
        multiply.inputs[0].default_value = 1.
        multiply.inputs[2].default_value = (*color, 1)
        links.new(image.outputs['Color'], multiply.inputs[1])
        links.new(multiply.outputs['Color'], base)


tune_source('Phone_Body', (.44, .34, .23), .67)
tune_source('Plastic_Trim', (.25, .17, .10), .75)
tune_source('Chrome', (.18, .19, .20), .48, .60)
tune_source('Dial_Card', (.70, .62, .51), .82)


def mesh_object(name, points, faces, surface):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    mesh.update()
    mesh.materials.append(surface)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    return obj


def tube(name, path, radius, sides, surface):
    points = []
    faces = []
    for i, center in enumerate(path):
        tangent = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        across = tangent.cross(Vector((0, 0, 1))).normalized()
        up = tangent.cross(across)
        points.extend(center + radius * (across * math.cos(angle) + up * math.sin(angle))
                      for angle in (math.tau * j / sides for j in range(sides)))
    for i in range(len(path) - 1):
        for j in range(sides):
            a = i * sides + j
            b = i * sides + (j + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.extend([tuple(reversed(range(sides))), tuple(range(len(points) - sides, len(points)))])
    obj = mesh_object(name, points, faces, surface)
    for polygon in list(obj.data.polygons)[:-2]:
        polygon.use_smooth = True
    return obj


# The original handset and the cradle are in the seated pose. Keep their socket
# locations while gathering the otherwise trailing cord along the left edge.
lead_in = [Vector(p) for p in [
    (-.116, .022, .124), (-.128, .024, .113), (-.138, .023, .087), (-.142, .010, .066)
]]
lead_out = [Vector(p) for p in [
    (-.142, -.081, .045), (-.136, -.088, .037), (-.121, -.074, .031),
    (-.109, -.052, .027), (-.102, -.041, .026)
]]
helix = []
samples = 96
for i in range(samples + 1):
    t = i / samples
    angle = t * math.tau * 12
    radius = .008 * min(1., t * 10., (1 - t) * 10.)
    helix.append(Vector((-.142 + radius * math.sin(angle),
                         .010 - .091 * t, .066 - .021 * t + radius * math.cos(angle))))
fixed = tube('CordRepaired', lead_in[:-1] + helix + lead_out[1:], .00255, 7, cord)
broken = [
    tube('CordBroken', lead_in[:-1] + helix[:34], .00255, 7, cord),
    tube('CordBodyEnd', helix[69:] + lead_out[1:], .00255, 7, cord),
]
for i, (tip, direction) in enumerate(((helix[33], helix[34] - helix[33]),
                                       (helix[69], helix[68] - helix[69]))):
    direction.normalize()
    splay = direction.cross(Vector((0, 0, 1))).normalized()
    for j in (-1, 1):
        root = tip + splay * (.0011 * j)
        end = root + direction * .006 + splay * (.0018 * j)
        broken.append(tube(f'Wire_{i}_{j}', [root, root.lerp(end, .55), end], .00063, 5, cores))
# A single root lets LootVisualState swap all damaged geometry together.
for part in broken[1:]:
    part.parent = broken[0]


def surface_patch(name, outlines):
    points = []
    faces = []
    for outline in outlines:
        # Project the triangulated edge onto the existing curved plastic.
        outline = [Vector((x, y, 0)) for x, y in outline]
        for triangle in tessellate_polygon([outline]):
            indices = []
            for index in triangle:
                x, y, _ = outline[index]
                hit, pos, normal, _ = body['PhoneHousing'].ray_cast(Vector((x, y, .30)), Vector((0, 0, -1)))
                if not hit:
                    raise ValueError(f'{name} falls outside the housing at {x}, {y}')
                indices.append(len(points))
                points.append(pos + normal * .0012)
            a, b, c = indices
            if (points[b] - points[a]).cross(points[c] - points[a]).z < 0:
                indices.reverse()
            faces.append(indices)
    return mesh_object(name, points, faces, dirt)


light = surface_patch('PhoneDirtLight', [
    [(.062,-.058),(.070,-.066),(.077,-.064),(.085,-.052),(.080,-.045),(.070,-.050)],
    [(-.075,-.061),(-.082,-.055),(-.081,-.044),(-.073,-.049)],
    [(.086,-.043),(.091,-.047),(.093,-.036),(.088,-.032)],
])
heavy = surface_patch('PhoneDirtHeavy', [
    [(.057,-.073),(.069,-.091),(.079,-.097),(.087,-.085),(.084,-.074),(.073,-.069)],
    [(-.062,-.083),(-.071,-.091),(-.080,-.084),(-.079,-.073),(-.071,-.069)],
    [(.084,-.026),(.095,-.027),(.097,-.015),(.086,-.014)],
    [(-.088,-.069),(-.094,-.074),(-.097,-.064),(-.090,-.061)],
])

bpy.context.view_layer.update()
objects = list(scene.objects)
vertices = [obj.matrix_world @ v.co for obj in objects if obj.type == 'MESH' for v in obj.data.vertices]
minimum = Vector(tuple(min(v[i] for v in vertices) for i in range(3)))
maximum = Vector(tuple(max(v[i] for v in vertices) for i in range(3)))
center = (minimum + maximum) / 2
for obj in objects:
    if obj.parent is None:
        obj.location -= center

textures = output / 'Textures'
textures.mkdir(parents=True, exist_ok=True)
for input_name, filename in [
    ('plastic', 'PhonePlastic.jpg'),
    ('plastic_normal', 'PhoneNormal.jpg'),
    ('dial', 'PhoneDial.jpg'),
]:
    (textures / filename).write_bytes(bpy.data.images[input_name].packed_file.data)


def export(path, objects):
    path.parent.mkdir(parents=True, exist_ok=True)
    select(objects)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, bake_anim=False,
                             object_types={'MESH', 'EMPTY'}, add_leaf_bones=False, path_mode='STRIP')


export(output / 'Export/RotaryPhone.fbx', objects)
print('MODEL', json.dumps({'center': list(center), 'size': list(maximum - minimum),
                          'triangles': sum(len(p.vertices) - 2 for o in objects
                                           if o.type == 'MESH' for p in o.data.polygons)}))
mark_source = items / 'ItemBrandMarks/Source~/ItemBrandMarks.blend'
with bpy.data.libraries.load(str(mark_source)) as (_, destination):
    destination.collections = ['zvonko · RU']
mark_collection = destination.collections[0]
scene.collection.children.link(mark_collection)
mark = bpy.data.objects.new('Brand_zvonko', None)
scene.collection.objects.link(mark)
plate = next(obj for obj in mark_collection.objects if obj.name.startswith('Plate'))
ink = [obj for obj in mark_collection.objects if obj != plate]
select(ink, next(obj for obj in ink if obj.type == 'FONT'))
bpy.ops.object.convert(target='MESH')
bpy.ops.object.join()
ink = bpy.context.object
for obj, name in [(plate, 'Brand_zvonko_Plate'), (ink, 'Brand_zvonko_Ink')]:
    matrix = obj.matrix_world.copy()
    obj.name = name
    obj.parent = mark
    obj.matrix_world = matrix
export(output / 'Export/RotaryPhoneMark.fbx', [mark, plate, ink])

for part in [*broken, light, heavy]:
    part.hide_render = True
mark.location = Vector((0, -.030, .1221)) - center
mark.scale = (.59, .59, .59)
source = output / 'Source~/RotaryPhone.blend'
source.parent.mkdir(parents=True, exist_ok=True)
bpy.data.libraries.write(str(source), {scene}, compress=True)

scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.view_settings.view_transform = 'AgX'
bpy.ops.object.camera_add(location=(-.36, -.56, .47))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .35
scene.camera = camera
for position, power, size in [((-.31,-.42,.51), 29, .47), ((.40,-.26,.27), 15, .55)]:
    bpy.ops.object.light_add(type='AREA', location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
    lamp.data.energy = power
    lamp.data.size = size
scene.render.filepath = str(project / 'Assets/TrashHunter/Resources/LootIcons/rotary-phone-a.png')
bpy.ops.render.render(write_still=True)
