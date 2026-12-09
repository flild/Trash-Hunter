"""Adapt the Horror Items padlock meshes and their shared 256 px atlas."""
import math
from pathlib import Path

import bpy
from mathutils import Matrix, Vector, noise


project = Path(__file__).resolve().parents[2]
vendor = project / "Logs/ITM-020/vendor/HorrorKit-V2.0"
output = project / "Assets/TrashHunter/Content/Models/Items/Padlock"
for folder in ("Export", "Prefabs", "Source~", "Textures", "UnityMaterials"):
    (output / folder).mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(vendor / "Mesh/GLB_GLTF/HorrorKit-2.0.glb"))
body = bpy.data.objects["Lock_Body-V2.0"]
shackle = bpy.data.objects["Lock_Bar-V2.0"]
parts = (body, shackle)
for obj in list(bpy.context.scene.objects):
    if obj not in parts:
        bpy.data.objects.remove(obj, do_unlink=True)

# Put the case on the ground, with the broad faces perpendicular to Blender Y.
source_origin = Vector((-1.65244, -3.04955, -0.41623))
scale = 0.031
to_game = Matrix(((0, 1, 0), (-1, 0, 0), (0, 0, 1))) * scale
for part, name in zip(parts, ("PadlockBody", "PadlockShackle")):
    source_matrix = part.matrix_world.copy()
    part.matrix_world = Matrix.Identity(4)
    part.name = name
    part.data.name = name
    for vertex in part.data.vertices:
        vertex.co = to_game @ (source_matrix @ vertex.co - source_origin)

# One leg stays in the socket. The opposite leg lifts and twists out of line.
pivot = to_game @ (Vector((-1.65556, -3.457, 0.48)) - source_origin)
tilt = Matrix.Rotation(math.radians(-18), 3, "Y") @ Matrix.Rotation(math.radians(13), 3, "Z")
for vertex in shackle.data.vertices:
    vertex.co = tilt @ (vertex.co - pivot)
shackle.location = pivot
bpy.context.view_layer.update()

source_atlas = bpy.data.images.load(str(project / "Logs/ITM-330/LockBake-V2.0_256.png"))
width, height = source_atlas.size
pixels = list(source_atlas.pixels)
for y in range(height):
    for x in range(width):
        i = 4 * (y * width + x)
        red, green, blue = pixels[i:i + 3]
        if red < 0.025 and green < 0.025 and blue < 0.025:
            continue
        brightness = 0.3 * red + 0.6 * green + 0.1 * blue
        grain = noise.noise_vector(Vector((x / 7, y / 12, 0.5)))[0]
        if red - blue > 0.13 and green - blue > 0.10:
            stain = max(0, noise.noise_vector(Vector((x / 17, y / 32, 1.7)))[0])
            value = brightness * (1.13 + 0.1 * grain - 0.22 * stain)
            pixels[i:i + 3] = (value, value * .76, value * .43)
        else:
            value = brightness * (1.04 + .14 * grain)
            pixels[i:i + 3] = (value * .94, value * .98, value)

atlas = bpy.data.images.new("PadlockBaseColor", width, height, alpha=False)
atlas.pixels.foreach_set(pixels)
atlas.filepath_raw = str(output / "Textures/PadlockBaseColor.png")
atlas.file_format = "PNG"
atlas.save()
atlas.pack()

for part, name, metallic, roughness in (
    (body, "PadlockBrass", .62, .68),
    (shackle, "PadlockSteel", .72, .49),
):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    node = material.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = atlas
    node.interpolation = "Closest"
    material.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])
    part.data.materials.clear()
    part.data.materials.append(material)

bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
for part in parts:
    part.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(output / "Source~/Padlock.blend"))
bpy.ops.export_scene.fbx(
    filepath=str(output / "Export/Padlock.fbx"),
    use_selection=True,
    object_types={"MESH"},
    bake_anim=False,
    add_leaf_bones=False,
)

scene = bpy.context.scene
target = Vector((0, 0, .030))
def face_target(obj):
    obj.rotation_euler = (target - obj.location).to_track_quat("-Z", "Y").to_euler()

bpy.ops.object.camera_add(location=(.084, -.153, .098))
camera = bpy.context.object
face_target(camera)
camera.data.type = "ORTHO"
camera.data.ortho_scale = .083
scene.camera = camera
for location, energy, size, color in (
    ((-.105, -.12, .17), 5, .15, (1, .95, .88)),
    ((.105, -.08, .08), 2, .12, (.75, .85, 1)),
    ((.035, .12, .14), 3.5, .09, (1, .94, .8)),
):
    bpy.ops.object.light_add(type="AREA", location=location)
    light = bpy.context.object
    face_target(light)
    light.data.energy = energy
    light.data.shape = "DISK"
    light.data.size = size
    light.data.color = color

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 128
scene.render.resolution_y = 128
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = str(project / "Assets/TrashHunter/Resources/LootIcons/padlock-a.png")
bpy.ops.render.render(write_still=True)

points = [part.matrix_world @ vertex.co for part in parts for vertex in part.data.vertices]
size = [round(max(point[i] for point in points) - min(point[i] for point in points), 6) for i in range(3)]
print("PADLOCK_SIZE_BLENDER", size)
