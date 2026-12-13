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
folder = root / 'Assets/TrashHunter/Content/Models/Items/Oven'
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
parts = {'Oven': 'Case', 'Oven Door': 'Door', 'Baking Tray': 'Tray'}
objects = []
# Keep the appliance islands, plus a narrow strip of swatches for metal and enamel.
src = bpy.data.images.load(str(atlas))
pixels = np.empty(len(src.pixels), dtype=np.float32)
src.pixels.foreach_get(pixels)
image = bpy.data.images.new('Oven', 992, 320, alpha=False)
region = pixels.reshape(1080, 1720, 4)[:320, 728:].copy()
region[:, :24, :3] = (.065, .055, .046)
for i, color in enumerate(((.10, .09, .08), (.46, .43, .38), (.28, .25, .22), (.16, .16, .15))):
    region[80*i:80*(i+1), :24, :3] = color

# Heat staining around burners and small enamel chips along the plinth and side seams.
rng = np.random.default_rng(470)
y, x = np.indices(region.shape[:2])
for cx, cy in ((72, 63), (187, 63), (72, 139), (187, 139), (140, 104)):
    ring = np.hypot(x-cx, y-cy)
    wear = np.exp(-((ring-29)/7)**2) * rng.uniform(.25, .75, ring.shape)
    region[:, :, :3] *= 1 - wear[:, :, None] * (.36, .57, .75)
for left, right, bottom, height in ((285, 477, 25, 29), (562, 720, 59, 165)):
    for _ in range(115):
        u = rng.integers(left, right)
        v = bottom + int(rng.random()**3 * height)
        region[v:v+1, u:u+rng.integers(1, 5), :3] *= (.57, .39, .23)
image.pixels.foreach_set(region.flatten())
texture = folder/'Textures/Oven.png'
image.filepath_raw = str(texture)
image.file_format = 'PNG'
image.save()
image.filepath_raw = '//../Textures/Oven.png'


def finish(name, color):
    mat = bpy.data.materials.new('Oven' + name)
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


glass = finish('Glass', (.16, .21, .22))


def block(material, x, y, z, width, depth, height):
    verts = bmesh.ops.create_cube(mesh, size=1)['verts']
    for v in verts:
        v.co = Vector((x + v.co.x * width, y + v.co.y * depth, z + v.co.z * height))
    for face in {f for v in verts for f in v.link_faces}:
        for loop in face.loops:
            loop[uv].uv = (12 / 992, (40 + 80 * material) / 320)


for obj in list(bpy.context.scene.objects):
    if obj.name not in parts:
        bpy.data.objects.remove(obj, do_unlink=True)
        continue
    name = parts[obj.name]
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    mesh.transform(obj.matrix_world)
    # Rotate the original -X front to -Y. One pack unit is 25 cm.
    mesh.transform(Matrix.Scale(.25, 4) @ Matrix.Rotation(1.570796327, 4, 'Z')
                   @ Matrix.Translation((1.0398, .0263, .0855)))
    uv = mesh.loops.layers.uv.active
    for face in mesh.faces:
        window = name == 'Door' and face.index in (20, 36)
        if window:
            face.material_index = 1
        for loop in face.loops:
            u, v = loop[uv].uv
            if window or u * 1720 < 728 or v * 1080 > 320:
                loop[uv].uv = (12 / 992, (280 if name == 'Case' else 40) / 320)
            else:
                loop[uv].uv = ((u * 1720 - 728) / 992, v * 1080 / 320)
    pivot = Vector((0, 0, 0))
    if name == 'Case':
        block(0, .19, -.003, .043, .296, .009, .058)
        for side in (-1, 1):
            for z in (.23, .337, .445):
                block(1, side * .374, .242, z, .014, .382, .009)
    elif name == 'Tray':
        # Give the original two-sided plane a lip, thickness and clearance at the back.
        for v in mesh.verts:
            v.co.x *= .985
            v.co.y = .24 + (v.co.y - .24) * .94
            v.co.z = .351
        bmesh.ops.delete(mesh, geom=[f for f in mesh.faces if f.index == 1], context='FACES_ONLY')
        block(2, 0, .252, .347, .751, .375, .007)
        for y in (.064, .44):
            block(1, 0, y, .357, .752, .008, .025)
        for x in (-.372, .372):
            block(1, x, .252, .357, .008, .376, .025)
    else:
        pivot = Vector((0, 0, .0835))
        for v in mesh.verts:
            v.co.z = min(.582, v.co.z)
        for x in (-.337, .337):
            block(0, x, -.019, .535, .033, .041, .027)
        block(1, 0, -.045, .535, .752, .023, .031)
    mesh.transform(Matrix.Translation(-pivot))
    data = bpy.data.meshes.new(name)
    data.materials.append(enamel)
    if name == 'Door':
        data.materials.append(glass)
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
bpy.ops.wm.save_as_mainfile(filepath=str(paths['source']/'Oven.blend'), relative_remap=False)
bpy.ops.export_scene.fbx(filepath=str(paths['export']/'Oven.fbx'), object_types={'MESH'},
                         apply_unit_scale=True, axis_forward='-Z', axis_up='Y', path_mode='RELATIVE', bake_anim=False)
material_manifest(objects, 'Oven', paths, [{'source_name': atlas.name,
                                           'project_path': texture.relative_to(root).as_posix()}])