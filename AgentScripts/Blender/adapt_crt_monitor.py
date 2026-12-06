"""Adapt the CC0 crt_monitor.glb, export the game mesh and render its inventory icon.

Run Blender from the project root. Put the verified source in Logs/ITM-120.
"""
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector

project = Path.cwd()
output = project / 'Assets/TrashHunter/Content/Models/Items/CrtMonitor'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=str(project / 'Logs/ITM-120/crt_monitor.glb'))
original = bpy.data.objects['crt_monitor']
original.data.transform(original.matrix_world)
original.matrix_world.identity()
bpy.context.view_layer.objects.active = original
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=.000001)
bpy.ops.mesh.separate(type='LOOSE')
bpy.ops.object.mode_set(mode='OBJECT')


def material(name, color, roughness):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = next(node for node in result.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    return result


shell = material('Case Plastic', (.31, .285, .23), .69)
stand = material('Stand Plastic', (.235, .218, .184), .76)
trim = material('Socket and Trim', (.057, .054, .048), .76)
glass = material('Screen Glass', (.031, .051, .043), .34)
badge = material('Badge Plate', (.068, .081, .085), .62)
dirt = material('Dry Dirt', (.146, .105, .070), .96)


def bevel(obj, width):
    modifier = obj.modifiers.new('Molded edges', 'BEVEL')
    modifier.width = width
    modifier.segments = 2
    normal = obj.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
    normal.keep_sharp = True


# The original parts are distinct volumes. Preserve their dimensions and the complete stand.
for part in list(bpy.context.selected_objects):
    low = min(v.co.z for v in part.data.vertices)
    front = min(v.co.y for v in part.data.vertices)
    if front < -.175:
        part.name, surface, radius = 'ScreenGlass', glass, .011
        # A low-profile insert leaves clearance for the lower bezel and its badge.
        for vert in part.data.vertices:
            vert.co.x *= .92
            vert.co.z = .30 + (vert.co.z - .30) * .89
            if vert.co.y < -.17:
                vert.co.y -= .004
    elif low < .01:
        part.name, surface, radius = 'StandBase', stand, .008
    elif low < .05:
        part.name, surface, radius = 'StandPivot', stand, .007
    elif front > .07:
        part.name, surface, radius = 'RearHousing', shell, .012
    else:
        part.name, surface, radius = 'CrtBezel', shell, .010
    part.data.materials.clear()
    part.data.materials.append(surface)
    for polygon in part.data.polygons:
        polygon.material_index = 0
    bevel(part, radius)


def shape(name, vertices, faces, surface):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    mesh.materials.append(surface)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    return obj


def plate(name, outline, start, end, surface, radius):
    size = len(outline)
    obj = shape(name, [(x, y, z) for y in (start, end) for x, z in outline],
                [tuple(range(size)), tuple(reversed(range(size, size * 2)))] +
                [(i, i + size, (i + 1) % size + size, (i + 1) % size) for i in range(size)],
                surface)
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(mesh, faces=list(mesh.faces))
    mesh.to_mesh(obj.data)
    mesh.free()
    bevel(obj, radius)
    return obj


def rectangle(left, right, bottom, top):
    return [(left, bottom), (right, bottom), (right, top), (left, top)]


plate('CrtBadgePlate', rectangle(-.164, -.046, .111, .143), -.173, -.165, badge, .002)
plate('PowerButton', rectangle(.147, .177, .116, .140), -.175, -.165, trim, .003)
plate('ConnectorSocket', rectangle(-.082, .084, .185, .241), .278, .283, trim, .002)
broken = plate('ConnectorCoverBroken', [(-.087, .180), (-.023, .180), (-.034, .201),
              (-.015, .212), (-.026, .246), (-.087, .246)], .282, .289, stand, .001)
repaired = plate('ConnectorCoverRepaired', rectangle(-.087, .089, .180, .246),
                 .282, .289, stand, .002)
for index in range(6):
    x = -.112 + index * .038
    plate(f'Vent{index + 1}', rectangle(x, x + .008, .330, .400), .278, .281, trim, .001)


def stains(name, outlines):
    points, faces = [], []
    for outline in outlines:
        start = len(points)
        points.extend((x, y, .5004) for x, y in outline)
        faces.append(tuple(range(start, len(points))))
    return shape(name, points, faces, dirt)


light = stains('CrtDirtLight', [
    [(-.17, -.12), (-.14, -.137), (-.11, -.123), (-.133, -.09), (-.165, -.093)],
    [( .08,  .02), ( .097,  -.018), ( .136, -.025), ( .159, .002), ( .133, .031)],
])
heavy = stains('CrtDirtHeavy', [
    [(-.205, .032), (-.188, .008), (-.143, .007), (-.125, .034), (-.158, .068), (-.197, .062)],
    [( .139, -.13), ( .159, -.145), ( .194, -.14), ( .208, -.116), ( .184, -.088), ( .150, -.092)],
    [(-.072, -.060), (-.056, -.101), (-.017, -.107), ( .014, -.072), (-.027, -.046)],
])

# Center the pivot on the bounds of the stand, screen and repaired cover for pile placement.
center = Vector((0, (-.184 + .289) / 2, .2502))
for part in scene.objects:
    part.location -= center

bpy.ops.object.select_all(action='SELECT')
fbx = output / 'Export/CrtMonitor.fbx'
fbx.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, bake_anim=False,
                         object_types={'MESH'}, add_leaf_bones=False, path_mode='STRIP')
for obj in (repaired, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
source = output / 'Source~/CrtMonitor.blend'
source.parent.mkdir(parents=True, exist_ok=True)
bpy.data.libraries.write(str(source), {scene}, compress=True)

# Render the clean silhouette for the inventory grid.
broken.hide_render = True
repaired.hide_render = False
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
bpy.ops.object.camera_add(location=(-.65, -.96, .52))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .755
scene.camera = camera
for position, power, size in [((-.48, -.8, .65), 130, .72), ((.58, -.20, .58), 65, .64)]:
    bpy.ops.object.light_add(type='AREA', location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
    lamp.data.energy = power
    lamp.data.size = size
scene.render.filepath = str(project / 'Assets/TrashHunter/Resources/LootIcons/crt-monitor-a.png')
bpy.ops.render.render(write_still=True)