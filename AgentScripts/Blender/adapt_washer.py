"""Blender background. Pass the original Household Goods archive and a working directory after --."""
import hashlib
import math
import sys
import zipfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_asset import material_manifest

archive, work = map(Path, sys.argv[sys.argv.index('--') + 1:])
root = Path(__file__).resolve().parents[2]
folder = root / 'Assets/TrashHunter/Content/Models/Items/Washer'
paths = dict(source=folder/'Source~', export=folder/'Export', materials=folder/'Materials')
with zipfile.ZipFile(archive) as pack:
    original = pack.read('gltf/washing_machine_01.glb')
assert hashlib.sha256(original).hexdigest() == 'baf91b0dbbabdf8a02b665d074dcc3bcd1361f317cf68f97b0a63547b303bc70'
for directory in (*paths.values(), folder/'Textures', folder/'Prefabs', work):
    directory.mkdir(parents=True, exist_ok=True)
glb = work.resolve()/'washing_machine_01.glb'
glb.write_bytes(original)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(glb))
source = bpy.data.objects['Cube']

# Front and side UVs share enamel. Reserve the right strip for trim and the perforated drum.
rng = np.random.default_rng(480)
y, x = np.indices((512, 512))
rgb = np.ones((512, 512, 3)) * (.805, .80, .737)
rgb *= (1 - .19 * np.exp(-y/55) + rng.normal(0, .012, y.shape))[:, :, None]
for cx, cy in [(12, 42), (387, 106), (21, 409), (364, 15), (122, 114), (306, 147)]:
    for _ in range(38):
        u, v = rng.normal((cx, cy), (6, 8))
        r = rng.uniform(.25, 3.2)
        chip = (x-u)**2 + (y-v)**2 * 1.8
        rgb[chip < (r+1)**2] = (.51, .33, .21)
        rgb[chip < r*r] = (.24, .215, .194)
palette = [(.15,.16,.16), (.31,.34,.34), (.55,.58,.56), (.74,.74,.68),
           (.10,.13,.14), (.75,.41,.19), (.4,.54,.51), (.21,.23,.22)]
for i, color in enumerate(palette):
    rgb[i*64:(i+1)*64, 404:448] = color
rgb[:, 448:] = (.38,.41,.41)
holes = (x >= 448) & (((x-455)%14-7)**2 + ((y-4)%15-7)**2 < 9)
rgb[holes] = (.13,.15,.15)
image = bpy.data.images.new('Washer', 512, 512, alpha=False)
image.pixels.foreach_set(np.dstack((rgb, np.ones_like(y))).astype(np.float32).ravel())
texture = folder/'Textures/Washer.png'
image.filepath_raw = str(texture)
image.file_format = 'PNG'
image.save()
image.filepath_raw = '//../Textures/Washer.png'
enamel = bpy.data.materials.new('WasherEnamel')
nodes = enamel.node_tree.nodes
sampler = nodes.new('ShaderNodeTexImage')
sampler.image = image
shader = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
shader.inputs['Roughness'].default_value = .68
enamel.node_tree.links.new(sampler.outputs[0], shader.inputs[0])
glass = bpy.data.materials.new('WasherGlass')
glass.diffuse_color = (.12, .18, .19, .45)
shader = next(n for n in glass.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
shader.inputs['Base Color'].default_value = glass.diffuse_color
shader.inputs['Alpha'].default_value = .45


class Part:
    def __init__(self):
        self.faces = []

    def face(self, points, finish, uv=None):
        self.faces.append((points, finish, uv))

    def block(self, x, y, z, w, d, h, finish):
        v = [(x + a*w/2, y + b*d/2, z + c*h/2)
             for c in (-1, 1) for a, b in ((-1,-1), (1,-1), (1,1), (-1,1))]
        for indices in [(3,2,1,0), (4,5,6,7), (0,1,5,4), (1,2,6,5), (2,3,7,6), (3,0,4,7)]:
            self.face([v[i] for i in indices], finish)

    def build(self, name, pivot):
        mesh = bpy.data.meshes.new(name)
        points = [Vector(v)-pivot for face, _, _ in self.faces for v in face]
        indices = iter(range(len(points)))
        mesh.from_pydata(points, [], [[next(indices) for _ in face] for face, _, _ in self.faces])
        mesh.materials.append(enamel)
        if name == 'Door':
            mesh.materials.append(glass)
        layer = mesh.uv_layers.new()
        for polygon, (face, finish, uv) in zip(mesh.polygons, self.faces):
            polygon.material_index = int(finish == 'glass')
            for i, index in enumerate(polygon.loop_indices):
                x, y, z = face[i]
                if uv:
                    u, v = uv[i]
                elif finish == 'paint':
                    side = abs(polygon.normal.x) > .9
                    u = 200 + (y if side else x)*550
                    v = 256 + y*550 if abs(polygon.normal.z) > .9 else 4 + z*580
                else:
                    u, v = 426, 32 + 64*(0 if finish == 'glass' else finish)
                layer.data[index].uv = (u/512, v/512)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        obj.location = pivot
        return obj


body, door = Part(), Part()
# Preserve the pack's housing, feet, control panel, bevelled rim and glazing.
# Remove the solid sheet behind the glass and the cylinder which crossed it.
for poly in source.data.polygons:
    points = [source.matrix_world @ source.data.vertices[i].co for i in poly.vertices]
    low, high = min(p.y for p in points), max(p.y for p in points)
    if high < -.35:
        door.face(points, 'glass' if low > -.353 else 2 if high < -.36 else 0)
    elif abs(high-.1245) < .001:
        continue
    elif low > -.337 and high < -.335 and min(p.z for p in points) < .74:
        continue
    else:
        for p in points:
            # Recess the service back and rear feet together, retaining full-size fascia and hatch.
            if p.y > .29:
                p.y -= .055
        body.face(points, 0 if high < -.336 or max(p.z for p in points) < .02 else 'paint')
bpy.data.objects.remove(source, do_unlink=True)

cx, cz = -.002006, .410345
angles = [math.tau*i/28 for i in range(28)]


def ring(radius, depth):
    return [(cx + radius*math.cos(a), depth, cz + radius*math.sin(a)) for a in angles]


def strip(part, outer, inner, finish, perforated=False):
    for i in range(len(outer)):
        j = (i+1) % len(outer)
        uv = [(454,5), (510,5), (510,507), (454,507)] if perforated else None
        part.face([outer[i], outer[j], inner[j], inner[i]], finish, uv)


# The square-to-round front follows the corners of the fascia.
border = []
for i in range(28):
    a = math.tau*i/28
    dx, dz = math.cos(a), math.sin(a)
    k = min(((.3438 if dx > 0 else -.34596)-cx)/dx if abs(dx) > .001 else 1,
            ((.750 if dz > 0 else .018)-cz)/dz if abs(dz) > .001 else 1)
    border.append((cx+k*dx, -.3358, cz+k*dz))
for index, x, z in [(3,.3438,.750), (11,-.34596,.750), (18,-.34596,.018), (24,.3438,.018)]:
    border[index] = (x, -.3358, z)
strip(body, border, ring(.244, -.3358), 'paint')
previous = ring(.244, -.3358)
for radius, depth, finish in [(.236,-.343,2), (.205,-.343,0), (.187,-.318,1),
                              (.18,-.29,0), (.205,-.26,1), (.205,.11,2), (.16,.12,1),
                              (.12,.12,2), (.10,.105,1)]:
    current = ring(radius, depth)
    strip(body, previous, current, finish, depth == .11)
    previous = current
body.face(previous, 7)
strip(door, ring(.24266,-.346), ring(.24266,-.3608), 1)
strip(door, ring(.19895,-.346), ring(.24266,-.346), 0)
strip(door, ring(.19895,-.3525), ring(.19895,-.346), 7)
door.face(list(reversed(ring(.19895,-.3525))), 'glass')
body.block(-.25,-.347,.41,.035,.023,.10,1)
door.block(.217,-.369,.41,.028,.022,.132,0)
body.block(0,-.337,.087,.686,.003,.004,1)
body.block(0,-.337,.75,.686,.003,.006,1)
body.block(-.229,-.337,.788,.215,.003,.045,4)
body.block(.003,-.349,.823,.004,.003,.018,5)
for i in range(5):
    body.block(.14+i*.031,-.343,.79,.02,.004,.008,2 if i else 5)
body.block(.202,-.343,.822,.155,.004,.019,7)
objects = [body.build('Case', Vector()), door.build('Door', Vector((-.248,-.353,cz)))]
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(paths['source']/'Washer.blend'), relative_remap=False)
bpy.ops.export_scene.fbx(filepath=str(paths['export']/'Washer.fbx'), object_types={'MESH'},
                         apply_unit_scale=True, axis_forward='-Z', axis_up='Y', path_mode='RELATIVE', bake_anim=False)
material_manifest(objects, 'Washer', paths, [{'source_name': texture.name,
                                             'project_path': texture.relative_to(root).as_posix()}])
