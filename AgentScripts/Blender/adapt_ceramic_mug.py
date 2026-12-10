import math
import random
import struct
import sys
import zlib
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[2]
FOLDER = PROJECT / 'Assets/TrashHunter/Content/Models/Items/CeramicMug'
ATLAS = FOLDER / 'Textures/CeramicMugBaseColor.png'
SOURCE = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
CHIP_ANGLE = -3 * math.pi / 8
ZERO = ('111', '101', '101', '101', '111')
SEVEN = ('111', '001', '010', '010', '010')


def make_atlas():
    rng = random.Random(370)
    rows = []
    for y in range(255, -1, -1):
        row = bytearray([0])
        for x in range(256):
            if y < 128 or x < 128:
                inner = y >= 128
                u = x / (128 if inner else 256)
                height = (y % 128) / 127
                foot_wear = (1 - height) ** 4
                color = (215, 205, 182) if inner or height > .95 else (143, 78, 64)
                variation = -foot_wear * (13 if inner else 21) + 3 * math.sin(u * math.tau * 9 + height * 8)
                chip = abs(u - .3125) / .025 + (1 - height) / (.15 if inner else .10)
                if chip < 1:
                    color = (176, 150, 126)
                    variation = -5
            else:
                x_local, y_local = x - 128, y - 128
                radius = math.hypot(x_local - 64, y_local - 64)
                color = (208, 192, 165)
                variation = -28 if 47 < radius < 53 else -5
                pixel_row = (76 - y_local) // 5
                if 0 <= pixel_row < 5:
                    for offset, digit in [(46, ZERO), (66, SEVEN)]:
                        pixel_col = (x_local - offset) // 5
                        if 0 <= pixel_col < 3 and digit[pixel_row][pixel_col] == '1':
                            color = (105, 88, 74)
            noise = rng.uniform(-5, 5) + 2 * math.sin(x * .69 + y * .43)
            row.extend(max(0, min(255, round(channel + variation + noise))) for channel in color)
        rows.append(row)

    def chunk(name, data):
        return struct.pack('>I', len(data)) + name + data + struct.pack('>I', zlib.crc32(name + data))

    ATLAS.write_bytes(
        b'\x89PNG\r\n\x1a\n' +
        chunk(b'IHDR', struct.pack('>IIBBBBB', 256, 256, 8, 2, 0, 0, 0)) +
        chunk(b'IDAT', zlib.compress(b''.join(rows))) +
        chunk(b'IEND', b'')
    )


def unwrap_cup(body):
    mesh = body.data
    uv = mesh.uv_layers.active.data
    for face in mesh.polygons:
        loops = list(face.loop_indices)
        points = [mesh.vertices[mesh.loops[index].vertex_index].co for index in loops]
        max_z = max(point.z for point in points)
        if max_z <= .01001 and abs(face.normal.z) > .99:
            for index, point in zip(loops, points):
                uv[index].uv = ((192 + point.x * 1510) / 256, (192 - point.y * 1510) / 256)
            if face.normal.z > 0:
                for index, point in zip(loops, points):
                    uv[index].uv = ((64 + point.x * 850) / 256, (145 + point.y * 300) / 256)
            continue

        inner = max_z > .096 and min(math.hypot(point.x, point.y) for point in points) < .037
        angles = [((math.atan2(point.y, point.x) + math.pi) / math.tau) % 1 for point in points]
        wrapped = max(angles) - min(angles) > .5
        for index, point, angle in zip(loops, points, angles):
            # Keep the seam triangles on a single edge of their atlas tile.
            if wrapped and angle < .5:
                angle += 1
            if wrapped:
                angle = 1 if angle >= 1 else angle
            if inner:
                uv[index].uv = ((1 + angle * 125) / 256, (130 + point.z * 1220) / 256)
            else:
                uv[index].uv = ((1 + angle * 253) / 256, (2 + point.z * 1230) / 256)


def chip_rim(body):
    for vertex in body.data.vertices:
        point = vertex.co
        angle = math.atan2(point.y, point.x)
        corner = max(0.0, 1 - abs(angle - CHIP_ANGLE) / .22)
        near_lip = max(0.0, (point.z - .083) / .017)
        point.z -= .006 * corner * near_lip
    body.data.update()
    bpy.context.view_layer.objects.active = body
    bpy.ops.mesh.customdata_custom_splitnormals_clear()


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE))
body = bpy.data.objects['Hollow red ceramic body and white rim']
handle = bpy.data.objects['Large asymmetric D handle']
body.name = 'CupBody'
handle.name = 'CeramicHandle'
unwrap_cup(body)
chip_rim(body)
for loop in handle.data.uv_layers.active.data:
    loop.uv = (.13 + loop.uv.x * .65, .12 + loop.uv.y * .28)

make_atlas()
image = bpy.data.images.load(str(ATLAS))
image.pack()
material = bpy.data.materials.new('WornGlaze')
material.use_nodes = True
nodes = material.node_tree.nodes
shader = next(node for node in nodes if node.type == 'BSDF_PRINCIPLED')
shader.inputs['Roughness'].default_value = .46
texture = nodes.new('ShaderNodeTexImage')
texture.image = image
material.node_tree.links.new(texture.outputs['Color'], shader.inputs['Base Color'])
for obj in (body, handle):
    obj.data.materials.clear()
    obj.data.materials.append(material)

bpy.data.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(FOLDER / 'Source~/CeramicMug.blend'))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=str(FOLDER / 'Export/CeramicMug.fbx'), use_selection=True,
    object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False,
)

scene = bpy.context.scene
scene.render.film_transparent = True
scene.render.resolution_x = 128
scene.render.resolution_y = 128
scene.render.resolution_percentage = 100
focus = Vector((.018, 0, .051))
bpy.ops.object.camera_add(location=(.095, -.245, .177))
camera = bpy.context.object
camera.rotation_euler = (focus - camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .156
scene.camera = camera
for position, power, color in [((-.12, -.18, .24), 6, (.83, .91, 1)), ((.12, .04, .20), 3, (1, .84, .68))]:
    bpy.ops.object.light_add(type='AREA', location=position)
    bpy.context.object.data.energy = power
    bpy.context.object.data.color = color
    bpy.context.object.data.size = .23

scene.render.filepath = str(PROJECT / 'Assets/TrashHunter/Resources/LootIcons/ceramic-mug-a.png')
bpy.ops.render.render(write_still=True)
