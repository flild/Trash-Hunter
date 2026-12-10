import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


project = Path(__file__).resolve().parents[2]
source = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
folder = project / 'Assets/TrashHunter/Content/Models/Items/CoffeeTin'
texture = folder / 'Textures/CoffeeTinBaseColor.png'

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
lid = bpy.data.objects['Red plastic lid with shallow lip']
body = bpy.data.objects['Slightly waisted printed tin']
base = bpy.data.objects['Thin rolled silver base']
lid.name, body.name, base.name = 'DentedLid', 'PrintedBody', 'RolledBase'

# The depression runs through both sides of the lip where its split normals meet.
for vertex in lid.data.vertices:
    point = vertex.co
    along_dent = math.exp(-((point.x - .013) / .018) ** 2 - ((point.y + .034) / .023) ** 2)
    upper_lip = max(0.0, min(1.0, (point.z - .1115) / .012))
    point.z -= .006 * along_dent * upper_lip
    point.y += .002 * along_dent * upper_lip
lid.data.update()

uv = body.data.uv_layers.active.data
for face in body.data.polygons:
    ids = list(face.loop_indices)
    points = [body.data.vertices[body.data.loops[loop].vertex_index].co for loop in ids]
    if max(p.z for p in points) - min(p.z for p in points) < .0001:
        for loop, point in zip(ids, points):
            uv[loop].uv = (.5 + point.x, .052 + point.y * .18)
        continue
    angles = [(math.atan2(p.x, -p.y) / math.tau + 142 / 512) % 1 for p in points]
    if max(angles) - min(angles) > .5:
        angles = [angle + 1 if angle < .5 else angle for angle in angles]
    for loop, point, angle in zip(ids, points, angles):
        height = (point.z - .005) / .1065
        uv[loop].uv = (angle, (66 + 440 * height) / 512)

bpy.ops.object.select_all(action='SELECT')
# Clear imported split normals on the deformed lid so the new depression shades correctly.
bpy.context.view_layer.objects.active = lid
bpy.ops.mesh.customdata_custom_splitnormals_clear()
atlas = bpy.data.images.load(str(texture))
atlas.pack()
for obj, metallic, roughness in [(lid, 0.0, .63), (body, .0, .76), (base, .53, .42)]:
    material = bpy.data.materials.new(obj.name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = next(node for node in nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Metallic'].default_value = metallic
    shader.inputs['Roughness'].default_value = roughness
    image = nodes.new('ShaderNodeTexImage')
    image.image = atlas
    material.node_tree.links.new(image.outputs['Color'], shader.inputs['Base Color'])
    obj.data.materials.clear()
    obj.data.materials.append(material)

bpy.data.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'Source~/CoffeeTin.blend'))
bpy.ops.export_scene.fbx(
    filepath=str(folder / 'Export/CoffeeTin.fbx'), use_selection=True,
    object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False,
)

scene = bpy.context.scene
scene.render.film_transparent = True
scene.render.resolution_x = 128
scene.render.resolution_y = 128
scene.render.resolution_percentage = 100
focus = Vector((0, 0, .061))
bpy.ops.object.camera_add(location=(.053, -.205, .156))
camera = bpy.context.object
camera.rotation_euler = (focus - camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .164
scene.camera = camera
for position, power in [((-.12, -.18, .24), 6), ((.12, .04, .20), 3)]:
    bpy.ops.object.light_add(type='AREA', location=position)
    bpy.context.object.data.energy = power
    bpy.context.object.data.size = .23
scene.render.filepath = str(project / 'Assets/TrashHunter/Resources/LootIcons/coffee-tin-a.png')
bpy.ops.render.render(write_still=True)
