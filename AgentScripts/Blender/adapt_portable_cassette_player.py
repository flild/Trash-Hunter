"""Adapt the Poly Haven 1K Blend and diffuse map in Logs/ITM-060/upstream."""
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

project = Path.cwd()
logs = project / 'Logs/ITM-060'
output = project / 'Assets/TrashHunter/Content/Models/Items/PortableCassettePlayer'
scene = bpy.context.scene
housing = bpy.data.objects['portable_cassette_player']
lid = bpy.data.objects['portable_cassette_player_lid']
for obj in list(scene.objects):
    if obj not in (housing, lid):
        bpy.data.objects.remove(obj, do_unlink=True)

atlas = bpy.data.images['portable_cassette_player_diff.png']
atlas.filepath = str(logs / 'upstream/textures/portable_cassette_player_diff_1k.jpg')
atlas.reload()
pixels = np.empty(1024 * 1024 * 4, dtype=np.float32)
atlas.pixels.foreach_get(pixels)
pixels = pixels.reshape((1024, 1024, 4))[::-1].copy()

# Retouch the two maker stamps and clear the space for the game's front badge.
pixels[728:802, 736:745] = pixels[728:802, 746:755]
pixels[785:810, 750:763] = pixels[735:760, 750:763]
pixels[967:1024, 553:583] = pixels[907:964, 553:583]
pixels[337:509, 93:127] = pixels[337:509, 58:92]
frame = pixels[684:825, 731:960, :3]
blue = frame[..., 2] > frame[..., 0] + .10
frame[blue] = frame[blue] * .46 + np.array([.14, .19, .20], dtype=np.float32)
atlas.pixels.foreach_set(np.ascontiguousarray(pixels[::-1]).ravel())
atlas.scale(512, 512)
atlas_path = output / 'Textures/PortableCassetteAlbedo.png'
atlas_path.parent.mkdir(parents=True, exist_ok=True)
atlas.filepath_raw = str(atlas_path)
atlas.file_format = 'PNG'
atlas.save()
atlas.pack()

def surface(name, color, roughness, texture=None):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1)
    material.use_nodes = True
    shader = next(node for node in material.node_tree.nodes if node.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    if texture:
        image = material.node_tree.nodes.new('ShaderNodeTexImage')
        image.image = texture
        material.node_tree.links.new(image.outputs['Color'], shader.inputs['Base Color'])
    return material

plastic = surface('Cassette Plastic', (.23, .34, .33), .78, atlas)
seat = surface('Latch Recess', (.036, .045, .041), .81)
fracture = surface('Latch Fracture', (.21, .128, .075), .84)
replacement = surface('Latch Replacement', (.44, .47, .40), .60)
mud = surface('Cassette Dust', (.16, .105, .062), .96)
origin = Vector((-.014, -.003, .009))

def activate(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

for obj, name, ratio in [(housing, 'CassetteHousing', .29), (lid, 'CassetteLid', .75)]:
    activate(obj)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    obj.data.transform(Matrix.Translation(-origin))
    modifier = obj.modifiers.new('Reduce bevels and internal detail', 'DECIMATE')
    modifier.ratio = ratio
    modifier.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.name = name
    obj.data.materials.clear()
    obj.data.materials.append(plastic)
    for polygon in obj.data.polygons:
        polygon.material_index = 0

def prism(name, outline, front, depth, material):
    points = [Vector((x, y, z)) - origin for y in (front, front + depth) for x, z in outline]
    count = len(outline)
    faces = [tuple(range(count)), tuple(reversed(range(count, 2 * count)))]
    for i in range(count):
        j = (i + 1) % count
        faces.append((j, i, i + count, j + count))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    mesh.update()
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    return obj

# The separate source lid ends at the right seam. Model the catch across that seam.
prism('LatchSeat', [(.026,.044),(.0344,.044),(.0344,.064),(.026,.064)], -.02365, .0011, seat)
broken = prism('LatchBroken', [(.029,.0445),(.034,.0445),(.034,.052),(.031,.050),(.029,.054)], -.0245, .0015, fracture)
fixed = prism('LatchFixed', [(.027,.047),(.0325,.046),(.034,.048),(.034,.061),(.032,.063),(.027,.062)], -.0245, .0015, replacement)
def dirt_patch(name, outline):
    patch = prism(name, outline, -.024, .0002, mud)
    for vertex in patch.data.vertices:
        ray = Vector((vertex.co.x, -.04, vertex.co.z))
        hit, contact, _, _ = housing.ray_cast(ray, Vector((0, 1, 0)))
        if not hit:
            raise ValueError(f"{name} extends past the case: {vertex.co}")
        vertex.co.y = contact.y + (vertex.co.y + origin.y + .024) - .0005
    return patch

light = dirt_patch('CassetteDirtLight',
                   [(.009,-.045),(.014,-.049),(.022,-.048),(.026,-.045),(.023,-.040),(.013,-.042)])
heavy = dirt_patch('CassetteDirtHeavy',
                   [(.012,-.039),(.021,-.041),(.027,-.039),(.029,-.035),(.025,-.034),(.021,-.035),(.016,-.034)])

export = output / 'Export/PortableCassettePlayer.fbx'
export.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(export), use_selection=True, bake_anim=False,
                         object_types={'MESH'}, add_leaf_bones=False, path_mode='STRIP')
for obj in scene.objects:
    print(obj.name, sum(len(p.vertices) - 2 for p in obj.data.polygons))
source = output / 'Source~/PortableCassettePlayer.blend'
source.parent.mkdir(parents=True, exist_ok=True)
broken.hide_render = light.hide_render = heavy.hide_render = True
bpy.data.libraries.write(str(source), {scene}, compress=True)

scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.view_settings.view_transform = 'Standard'
bpy.ops.object.camera_add(location=(.16, -.56, .25))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat('-Z', 'Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = .156
scene.camera = camera
for position, power, size in [((-.31,-.42,.41), 14, .46), ((.40,-.26,.17), 9, .51)]:
    bpy.ops.object.light_add(type='AREA', location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat('-Z', 'Y').to_euler()
    lamp.data.energy = power
    lamp.data.size = size
scene.render.filepath = str(project / 'Assets/TrashHunter/Resources/LootIcons/portable-cassette-player-a.png')
bpy.ops.render.render(write_still=True)
