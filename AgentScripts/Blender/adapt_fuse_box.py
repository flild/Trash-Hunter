"""Adapt the CC0 Industrial Props fuse_box.glb in a separate background Blender."""
import hashlib
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_asset import material_manifest

root = Path(__file__).resolve().parents[2]
asset = root / 'Assets/TrashHunter/Content/Models/Environment/FuseBox'
source = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
paths = {'source': asset / 'Source~', 'export': asset / 'Export', 'materials': asset / 'Materials'}
for directory in (*paths.values(), asset / 'Textures'):
    directory.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
original, = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
original.data.transform(original.matrix_world)
steel = original.data.materials[0]
steel.name = 'FuseBoxSteel'
image = next(n.image for n in steel.node_tree.nodes if n.type == 'TEX_IMAGE')
texture = asset / 'Textures/Steel.png'
data = bytes(image.packed_file.data)
assert hashlib.sha256(data).hexdigest() == '41bb1f83c8cf95878add895e5dc606e190a4d79f653dfcc1196d7cc8e4798a39'
texture.write_bytes(data)
image.filepath_raw = str(texture)
image.unpack(method='REMOVE')
image.filepath_raw = '//../Textures/Steel.png'


def finish(name, rgb):
    mat = bpy.data.materials.new('FuseBox' + name)
    if bpy.app.version < (5, 0, 0):
        mat.use_nodes = True
    shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (*rgb, 1)
    shader.inputs['Roughness'].default_value = .72
    mat.diffuse_color = (*rgb, 1)
    return mat


dark = finish('Bakelite', (.028, .032, .036))
ivory = finish('Ceramic', (.64, .56, .39))
rust = finish('Oxide', (.31, .105, .043))
brass = finish('Ochre', (.84, .44, .054))


def island(lid):
    mesh = bmesh.new()
    mesh.from_mesh(original.data)
    # Only case corners extend to +/-240 mm. Keep the handle with the cover.
    remove = [v for v in mesh.verts if (abs(v.co.x) > .23) == lid]
    bmesh.ops.delete(mesh, geom=remove, context='VERTS')
    # The texture includes a latch and vents. Use plain steel on case and handle.
    uv = mesh.loops.layers.uv.active
    for face in mesh.faces:
        if not lid or all(abs(v.co.x) < .19 for v in face.verts):
            for loop in face.loops:
                loop[uv].uv = Vector((.065, .065)) + loop[uv].uv * .59
    for v in mesh.verts:
        if lid:
            if abs(v.co.x) < .19:
                v.co.x -= .045
                v.co.z += .024
            v.co.y -= .018
        elif v.co.y < 0:
            v.co.y = -.008  # recess the original front face behind the fuses
    return mesh


def block(mesh, mat, x, depth, z, width, thickness, height):
    # Coordinates in millimetres from bottom centre. Front is Blender -Y.
    verts = bmesh.ops.create_cube(mesh, size=1)['verts']
    for v in verts:
        v.co = Vector((x + v.co.x * width, -depth + v.co.y * thickness, z + v.co.z * height)) * .001
    for face in {f for v in verts for f in v.link_faces}:
        face.material_index = materials.index(mat)
        for loop in face.loops:
            loop[mesh.loops.layers.uv.active].uv = (.5, .5)


def mark(mesh, mat, depth, outline):
    verts = [mesh.verts.new((x * .001, -depth * .001, z * .001)) for x, z in outline]
    face = mesh.faces.new(verts)
    face.normal_update()
    if face.normal.y > 0:
        face.normal_flip()
    face.material_index = materials.index(mat)


def part(mesh, name, pivot):
    mesh.transform(Matrix.Translation(-Vector(pivot)))
    mesh.normal_update()
    data = bpy.data.meshes.new(name)
    mesh.to_mesh(data)
    mesh.free()
    for material in materials:
        data.materials.append(material)
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = pivot
    return obj


materials = [steel, dark, ivory, rust, brass]
body = island(False)
for side in (-1, 1):
    block(body, dark, side * 224, 49, 320, 32, 82, 640)
    block(body, dark, 0, 49, 320 + side * 302, 416, 82, 36)
    block(body, rust, -218, 103, 320 + side * 202, 20, 34, 75)
for row in (205, 412):
    block(body, dark, 0, 17, row, 367, 14, 134)
    for x in (-126, -42, 42, 126):
        block(body, ivory, x, 38, row, 64, 28, 110)
        block(body, dark, x, 62, row, 48, 20, 53)
        block(body, rust if x == -126 else brass, x, 76, row + 7, 31, 11, 14)
        for z in (row - 41, row + 41):
            block(body, dark, x, 54, z, 10, 4, 8)
    block(body, ivory, 0, 26, row - 83, 305, 5, 18)
    for x in (-126, -42, 42, 126):
        block(body, dark, x, 30, row - 83, 40, 3, 4)

lid = island(True)
# Enamel number plate and stencilled 27.
block(lid, ivory, -96, 126, 143, 152, 6, 83)
for dx in (-64, 64):
    block(lid, dark, -96 + dx, 131, 143, 6, 3, 6)
for x, z, width, height in [(-123, 170, 41, 10), (-107, 157, 10, 27), (-123, 143, 41, 10),
                            (-139, 129, 10, 28), (-123, 116, 41, 10), (-69, 170, 41, 10)]:
    block(lid, dark, x, 131, z, width, 3, height)
mark(lid, dark, 132, [(-58, 167), (-48, 167), (-72, 111), (-85, 111)])
mark(lid, brass, 124, [(-89,230),(89,230),(0,377)])
mark(lid, dark, 125, [(-1,350),(-31,286),(-4,294),(-15,245),(30,311),(3,303),(20,350)])
rng = random.Random(27)
for i in range(44):
    x = rng.uniform(-205, 205)
    z = 41 + rng.random() ** 3 * 45 if i < 30 else rng.uniform(229, 384)
    if i >= 30:
        x = rng.uniform(120, 194)
    length = min(206 - x, rng.uniform(4, 43))
    mark(lid, rust if i % 4 else ivory, 123.5,
         [(x,z), (x+length,z+1), (x+length*.3,z+rng.uniform(2,9))])
objects = [part(body, 'Panel', (0,0,0)), part(lid, 'Lid', (-.212,-.124,.320))]
bpy.data.objects.remove(original, do_unlink=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(paths['source'] / 'FuseBox.blend'), relative_remap=False)
bpy.ops.export_scene.fbx(filepath=str(paths['export'] / 'FuseBox.fbx'), object_types={'MESH'},
                         apply_unit_scale=True, axis_forward='-Z', axis_up='Y', path_mode='RELATIVE')
material_manifest(objects, 'FuseBox', paths, [{'source_name': 'tex_dark_steel.png',
                                            'project_path': texture.relative_to(root).as_posix()}])
