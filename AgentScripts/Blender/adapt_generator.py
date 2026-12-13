"""Blender background. Pass Lewie's retro_props.zip and a working directory after --."""
import hashlib
import math
import sys
import zipfile
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_asset import material_manifest

archive, work = (Path(arg).resolve() for arg in sys.argv[sys.argv.index('--') + 1:])
root = Path(__file__).resolve().parents[2]
assets = root / 'Assets/TrashHunter'
folder = assets / 'Content/Models/Items/Generator'
paths = dict(source=folder/'Source~', export=folder/'Export', materials=folder/'Materials')
assert hashlib.sha256(archive.read_bytes()).hexdigest() == '0adc4fc66c2840ded23006929580be7402b6aad98f6358e0384f34277f7350a3'
for directory in (*paths.values(), folder/'Textures', folder/'Prefabs', work):
    directory.mkdir(parents=True, exist_ok=True)
texture = folder/'Textures/Generator.png'
with zipfile.ZipFile(archive) as pack:
    fbx = pack.extract('retro_props/Models/retro_props.fbx', work)
    texture.write_bytes(pack.read('retro_props/Textures/retro_props_texture/Generator_Texture.png'))

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
body = bpy.data.objects['Generator']
door = bpy.data.objects['GeneratorDoor']
for obj in list(bpy.context.scene.objects):
    if obj not in (body, door):
        bpy.data.objects.remove(obj, do_unlink=True)

# The shared FBX places the open panel perpendicular to the control recess.
origin = body.matrix_world.translation.copy()
for obj in (body, door):
    local = Matrix.Translation(-origin) @ obj.matrix_world
    if obj == door:
        pivot = local.translation
        local = Matrix.Translation(pivot) @ Matrix.Rotation(math.pi/2, 4, 'Z') @ Matrix.Translation(-pivot) @ local
    obj.data.transform(Matrix.Scale(.1, 4) @ local)
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    obj.data.materials.clear()
    obj.data.uv_layers.active.name = 'Atlas'
    obj.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
body.name = 'Case'
body.data.name = 'GeneratorCase'
bpy.ops.outliner.orphans_purge(do_recursive=True)

enamel = bpy.data.materials.new('GeneratorEnamel')
nodes = enamel.node_tree.nodes
sampler = nodes.new('ShaderNodeTexImage')
sampler.image = bpy.data.images.load(str(texture))
sampler.image.filepath_raw = '//../Textures/Generator.png'
shader = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
shader.inputs['Roughness'].default_value = .7
enamel.node_tree.links.new(sampler.outputs[0], shader.inputs[0])
body.data.materials.append(enamel)

# Sample existing rubber, painted steel and bare metal on the original atlas.
def block(center, size, pixel):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    part = bpy.context.object
    part.dimensions = size
    part.data.materials.append(enamel)
    part.data.uv_layers.active.name = 'Atlas'
    for loop in part.data.uv_layers.active.data:
        loop.uv = (pixel[0]/256, 1-pixel[1]/256)

steel, rubber, edge = (86, 145), (40, 16), (133, 18)
for x in (-.31, .31):
    for y in (-.117, .117):
        block((x, y, .484), (.058, .053, .012), steel)
        block((x, y, .513), (.023, .027, .063), steel)
    block((x, 0, .54), (.024, .256, .024), steel)
    block((x, 0, .54), (.031, .167, .031), rubber)
    for y in (-.087, .087):
        block((x, y, .54), (.029, .006, .029), edge)

# Dark plate for the in-game mark and a louvred vent underneath.
block((-.021, -.203, .406), (.186, .006, .048), rubber)
for x in (-.108, .066):
    block((x, -.207, .406), (.005, .003, .005), edge)
for z in (.123, .14, .157, .174):
    block((-.021, -.204, z), (.16, .009, .011), steel)
for x in (-.20, .20):
    block((x, 0, .019), (.067, .41, .033), rubber)
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(paths['source']/'Generator.blend'), relative_remap=False)
bpy.ops.export_scene.fbx(filepath=str(paths['export']/'Generator.fbx'), object_types={'MESH'},
                         apply_unit_scale=True, axis_forward='-Z', axis_up='Y', path_mode='RELATIVE', bake_anim=False)
material_manifest([body], 'Generator', paths, [{'source_name': texture.name,
                                              'project_path': texture.relative_to(root).as_posix()}])
print('Dimensions:', body.dimensions[:])

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 8
scene.render.film_transparent = True
scene.render.resolution_percentage = 100
scene.world = bpy.data.worlds.new('Sky')
scene.world.color = (.45, .45, .45)
bpy.ops.object.camera_add(location=(1.1, -2.35, 1.36))
camera = scene.camera = bpy.context.object
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 1.02
camera.rotation_euler = (Vector((0, 0, .26)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
bpy.ops.object.light_add(type='AREA', location=(-1, -2, 3))
lamp = bpy.context.object
lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
lamp.data.size = 3
lamp.data.energy = 220
for path, color, size in [(work/'cool.png', (.74,.86,1), 384), (work/'warm.png', (1,.77,.52), 384),
                          (assets/'Resources/LootIcons/generator-a.png', (1,1,1), 192)]:
    lamp.data.color = color
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
