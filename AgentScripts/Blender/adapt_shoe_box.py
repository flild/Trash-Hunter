"""Fit the separate CC0 GLB parts to the workshop carton and export to Unity."""

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

ASSET = Path(__file__).resolve().parents[2] / 'Assets/TrashHunter/Content/Models/Items/ShoeBox'
SOURCE = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_asset import material_manifest


def bounds(mesh):
    coordinates = [vertex.co for vertex in mesh.vertices]
    return (Vector(min(point[axis] for point in coordinates) for axis in range(3)),
            Vector(max(point[axis] for point in coordinates) for axis in range(3)))


def open_tray(mesh, minimum, maximum):
    """Keep the source exterior and replace its solid top with a rim and interior."""
    edit = bmesh.new()
    edit.from_mesh(mesh)
    bmesh.ops.remove_doubles(edit, verts=list(edit.verts), dist=0.00001)
    top = [face for face in edit.faces if all(v.co.z > maximum.z - 0.00001 for v in face.verts)]
    bmesh.ops.delete(edit, geom=top, context='FACES')
    edge = sorted((v for v in edit.verts if v.is_boundary and v.co.z > maximum.z - 0.00001),
                  key=lambda vertex: math.atan2(vertex.co.y, vertex.co.x))
    if not top or len(edge) != 12:
        raise RuntimeError('The source tray no longer has the expected beveled top.')

    width, depth = maximum.x - minimum.x, maximum.y - minimum.y
    inset = [edit.verts.new((v.co.x * (1 - 0.008 / width),
                            v.co.y * (1 - 0.008 / depth), v.co.z)) for v in edge]
    floor = [edit.verts.new((v.co.x, v.co.y, minimum.z + 0.005)) for v in inset]
    for i in range(len(edge)):
        previous = i - 1
        edit.faces.new((edge[previous], edge[i], inset[i], inset[previous]))
        edit.faces.new((inset[previous], inset[i], floor[i], floor[previous]))
    edit.faces.new(floor)
    edit.normal_update()
    edit.to_mesh(mesh)
    edit.free()


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE))
parts = {}
for obj in list(bpy.context.scene.objects):
    if obj.type != 'MESH':
        continue
    obj.data.transform(obj.matrix_world)
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    source_material = obj.data.materials[0].name
    parts[source_material] = obj

for obj in list(bpy.context.scene.objects):
    if obj.type == 'EMPTY':
        bpy.data.objects.remove(obj, do_unlink=True)

tray, tissue, lid = (parts[name] for name in ('carcass', 'soft', 'accent'))
tray_min, tray_max = bounds(tray.data)
open_tray(tray.data, tray_min, tray_max)
tissue.data.transform(Matrix.Diagonal(Vector((0.96, 0.91, 1, 1))))
lid_min, lid_max = bounds(lid.data)
lid_center = (lid_min + lid_max) / 2
lid.data.transform(Matrix.Translation(-lid_center))
lid.location.z = tray_max.z - 0.026 + (lid_max.z - lid_min.z) / 2

closed_top = lid.location.z + (lid_max.z - lid_min.z) / 2
stretch = Matrix.Diagonal(Vector((0.536 / (lid_max.x - lid_min.x),
                                  0.395 / (lid_max.y - lid_min.y),
                                  0.277 / (closed_top - tray_min.z), 1)))
for obj, name, color in (
    (tray, 'Tray', (0.32, 0.245, 0.16, 1)),
    (tissue, 'Tissue', (0.53, 0.48, 0.40, 1)),
    (lid, 'Lid', (0.33, 0.095, 0.061, 1)),
):
    obj.name = name
    obj.data.name = name
    obj.data.transform(stretch)
    obj.location = stretch @ (obj.location - Vector((0, 0, tray_min.z)))
    material = obj.data.materials[0]
    material.name = f'ShoeBox{name}'
    material.diffuse_color = color
    shader = next(node for node in material.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = color
    shader.inputs['Roughness'].default_value = 0.9

bpy.context.preferences.filepaths.save_version = 0
paths = {'source': ASSET / 'Source~', 'export': ASSET / 'Export', 'materials': ASSET / 'Materials'}
for path in paths.values():
    path.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(paths['source'] / 'ShoeBox.blend'))
bpy.ops.export_scene.fbx(filepath=str(paths['export'] / 'ShoeBox.fbx'),
                         object_types={'MESH'}, apply_unit_scale=True, axis_forward='-Z', axis_up='Y')
material_manifest([tray, tissue, lid], 'ShoeBox', paths, [])
