"""Blender background, pass the extracted Retro Kitchen folder after --."""
import hashlib
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_asset import material_manifest

root = Path(__file__).resolve().parents[2]
folder = root / 'Assets/TrashHunter/Content/Models/Items/Fridge'
source = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
paths = dict(source=folder/'Source~', export=folder/'Export', materials=folder/'Materials')
for directory in (*paths.values(), folder/'Textures', folder/'Prefabs'):
    directory.mkdir(parents=True, exist_ok=True)
fbx = source/'FREE_KitchenProps.fbx'
atlas = source/'Kitchen Texture Atlas.png'
assert hashlib.sha256(fbx.read_bytes()).hexdigest() == '406613dc69365ff286d29e7fd4df821ed1c63ce47d74cfe575f000ec6de7af04'
assert hashlib.sha256(atlas.read_bytes()).hexdigest() == 'ed3746859db4f0781f6abd19d9cb9f34e20560594f4b17c8d75f9ca7f497de53'

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx))
parts = {'Fridge': 'Case', 'Refrigerator Door': 'FreezerDoor', 'Refrigerator Door.001': 'CoolerDoor'}
objects = []
# Bake only the appliance UV region. Replace the shared oven rack planes with wire shelves.
src = bpy.data.images.load(str(atlas))
pixels = np.empty(len(src.pixels), dtype=np.float32)
src.pixels.foreach_get(pixels)
image = bpy.data.images.new('Fridge', 560, 320, alpha=False)
# Use two unused islands inside the lower compartment for the badge and metal.
# One material keeps the trim dark when SearchItem tints the entire renderer.
region = pixels.reshape(1080, 1720, 4)[500:820, 1090:1650]
region[45:105, 452:492, :3] = (.025, .048, .055)
region[45:105, 492:532, :3] = (.51, .49, .42)
image.pixels.foreach_set(region.flatten())
texture = folder/'Textures/Fridge.png'
image.filepath_raw = str(texture)
image.file_format = 'PNG'
image.save()
image.filepath_raw = '//../Textures/Fridge.png'


def finish(name, color):
    mat = bpy.data.materials.new('Fridge' + name)
    mat.diffuse_color = (*color, 1)
    shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = mat.diffuse_color
    shader.inputs['Roughness'].default_value = .68
    return mat


enamel = finish('Enamel', (.74, .71, .62))
nodes = enamel.node_tree.nodes
sampler = nodes.new('ShaderNodeTexImage')
sampler.image = image
enamel.node_tree.links.new(sampler.outputs[0], next(n for n in nodes if n.type == 'BSDF_PRINCIPLED').inputs[0])


def block(material, x, y, z, width, depth, height):
    verts = bmesh.ops.create_cube(mesh, size=1)['verts']
    for v in verts:
        v.co = Vector((x + v.co.x * width, y + v.co.y * depth, z + v.co.z * height))
    for face in {f for v in verts for f in v.link_faces}:
        for loop in face.loops:
            loop[uv].uv = ((472 if material == 1 else 512) / 560, 75 / 320)


for obj in list(bpy.context.scene.objects):
    if obj.name not in parts:
        bpy.data.objects.remove(obj, do_unlink=True)
        continue
    name = parts[obj.name]
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    mesh.transform(obj.matrix_world)
    mesh.transform(Matrix.Scale(.25, 4) @ Matrix.Translation((7.17277, -6.54893, .08552)))
    uv = mesh.loops.layers.uv.active
    if name == 'Case':
        bmesh.ops.delete(mesh, geom=[f for f in mesh.faces if f.index >= 31], context='FACES')
    for face in mesh.faces:
        for loop in face.loops:
            u, v = loop[uv].uv
            loop[uv].uv = ((u * 1720 - 1090) / 560, (v * 1080 - 500) / 320)
    pivot = Vector((0, 0, 0))
    if name == 'Case':
        for z in (.461, .777):
            for y in (.021, .388):
                block(1, 0, y, z, .616, .016, .014)
            for i in range(-10, 11):
                block(2, i * .029, .204, z + .008, .006, .38, .005)
        for z in (.33, .65, .96):
            block(2, 0, .402, z, .45, .012, .024)
    else:
        top = name == 'FreezerDoor'
        # Leave a narrow gasket line at the divider and bring both handles off the enamel.
        for v in mesh.verts:
            if abs(v.co.z - 1.184) < .002:
                v.co.z += .003 if top else -.003
        pivot = Vector((.352, -.004, 1.406 if top else .65))
        z = 1.386 if top else .96
        for end in (-.147, .147):
            block(1, -.315, -.102, z + end, .035, .042, .029)
        block(2, -.315, -.126, z, .033, .025, .325)
        if top:
            block(1, .164, -.087, 1.55, .298, .012, .061)
        for z in ((1.21, 1.6) if top else (.151, 1.15)):
            block(1, .346, -.02, z, .021, .034, .045)
    mesh.transform(Matrix.Translation(-pivot))
    data = bpy.data.meshes.new(name)
    data.materials.append(enamel)
    mesh.to_mesh(data)
    mesh.free()
    obj.parent = None
    obj.data = data
    obj.name = name
    obj.matrix_world = Matrix.Translation(pivot)
    objects.append(obj)

assert len(objects) == 3
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(paths['source']/'Fridge.blend'), relative_remap=False)
bpy.ops.export_scene.fbx(filepath=str(paths['export']/'Fridge.fbx'), object_types={'MESH'},
                         apply_unit_scale=True, axis_forward='-Z', axis_up='Y', path_mode='RELATIVE', bake_anim=False)
material_manifest(objects, 'Fridge', paths, [{'source_name': atlas.name,
                                           'project_path': texture.relative_to(root).as_posix()}])