"""Build the original FD-230 stone idol and export its separate moving parts."""

import math
import random
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT / "Assets/TrashHunter/Content/Models/Items/StoneIdol"
random.seed(230)


def material(name, color, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.roughness = roughness
    mat.use_nodes = True
    surface = next(node for node in mat.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    surface.inputs["Base Color"].default_value = (*color, 1)
    surface.inputs["Roughness"].default_value = roughness
    return mat


def mesh(name, vertices, faces, materials, weathered=False, origin=(0, 0, 0)):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.validate()
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = origin
    for mat in materials:
        data.materials.append(mat)
    if weathered:
        for polygon in data.polygons:
            polygon.material_index = random.choices((0, 1, 2), weights=(74, 19, 7))[0]
    return obj


def carved_mass(name, layers, center=(0, 0), sides=9):
    vertices = []
    for z, width, depth in layers:
        for index in range(sides):
            angle = 2 * math.pi * index / sides
            grain = random.uniform(.90, 1.10)
            vertices.append((center[0] + math.cos(angle) * width * grain,
                             center[1] + math.sin(angle) * depth * grain, z))
    count = len(vertices)
    faces = [tuple(reversed(range(sides))), tuple(range(count - sides, count))]
    for start in range(0, count - sides, sides):
        for index in range(sides):
            a, b = start + index, start + (index + 1) % sides
            faces.extend(((a, b, b + sides), (a, b + sides, a + sides)))
    return mesh(name, vertices, faces, stone, weathered=True)


def carved_fold(name, points):
    vertices = []
    for point, radius in points:
        for side in range(6):
            angle = side * math.tau / 6
            vertices.append((point[0] + math.cos(angle) * radius,
                             point[1] + math.sin(angle) * radius, point[2]))
    faces = [(5, 4, 3, 2, 1, 0), tuple(range(len(vertices) - 6, len(vertices)))]
    for row in range(len(points) - 1):
        for side in range(6):
            a, b = row * 6 + side, row * 6 + (side + 1) % 6
            faces.append((a, b, b + 6, a + 6))
    mesh(name, vertices, faces, stone, weathered=True)


def eye_surface(name, bearings, elevations, radius, materials, mirrored=False):
    vertices = []
    for elevation in elevations:
        for bearing in bearings:
            phi, theta = math.radians(elevation), math.radians(bearing)
            vertices.append((radius[0] * math.cos(phi) * math.sin(theta),
                             -radius[1] * math.cos(phi) * math.cos(theta),
                             radius[2] * math.sin(phi)))
    cols = len(bearings)
    faces = []
    for row in range(len(elevations) - 1):
        for col in range(cols - 1):
            start = row * cols + col
            face = (start, start + 1, start + cols + 1, start + cols)
            faces.append(face[::-1] if mirrored else face)
    return mesh(name, vertices, faces, materials, origin=eye_center)


bpy.ops.wm.read_factory_settings(use_empty=True)
stone = [material("Slate", (.135, .160, .142), .88),
         material("Worn edges", (.207, .211, .177), .91),
         material("Oxidized pits", (.077, .103, .091), .94)]
eye_white = material("Clouded cornea", (.46, .41, .28), .26)
iris = material("Amber iris", (.36, .147, .036), .28)
pupil = material("Deep pupil", (.009, .008, .005), .20)
glint = material("Eye glint", (.65, .57, .41), .22)

carved_mass("Plinth", [(-.089, .059, .043), (-.078, .065, .049),
                      (-.060, .060, .044), (-.055, .048, .038)], sides=8)
carved_mass("Torso", [(-.060, .048, .038), (-.031, .047, .035), (-.007, .057, .041),
                     (.025, .042, .035), (.038, .034, .028)], sides=10)
carved_mass("Cowl", [(.008, .036, .037), (.027, .048, .044), (.050, .049, .043),
                    (.069, .040, .035), (.086, .022, .021), (.091, .009, .013)],
            center=(0, .009), sides=10)

for sign in (-1, 1):
    carved_mass(f"Shoulder {sign}", [(-.051, .012, .012), (-.018, .020, .025),
                (.010, .025, .026), (.034, .017, .020), (.052, .006, .009)],
                center=(sign * .046, .022), sides=6)
    for index in range(3):
        x = sign * (.010 + index * .013)
        carved_fold(f"Carved fold {sign} {index}", [((x, -.043, -.054 + .009 * index), .004),
                    ((x + sign * .013, -.054, -.034 + .005 * index), .008),
                    ((x - sign * .004, -.055, -.006), .010),
                    ((x, -.046, .021 + .004 * index), .007)])

eye_center = (0, -.040, .038)
eye_surface("Cornea", list(range(-100, 101, 10)), list(range(-70, 71, 10)),
            (.028, .023, .023), [eye_white])
iris_obj = eye_surface("Iris", list(range(-29, 30, 5)), list(range(-29, 30, 5)),
                       (.0284, .0243, .0234), [iris])
# Crop the iris past the round corneal outline.
for vertex in iris_obj.data.vertices:
    direction = Vector((vertex.co.x, 0, vertex.co.z))
    if direction.length > .012:
        factor = .012 / direction.length
        vertex.co.x *= factor
        vertex.co.z *= factor
eye_surface("Pupil", list(range(-9, 10, 3)), list(range(-15, 16, 5)),
            (.029, .0253, .0238), [pupil])
eye_surface("Glint", list(range(-12, -3, 2)), list(range(8, 17, 2)),
            (.029, .0259, .024), [glint])
eye_surface("UpperLid", list(range(-86, 87, 8)), list(range(0, 83, 8)),
            (.032, .027, .027), stone)
eye_surface("LowerLid", list(range(-86, 87, 8)), list(range(0, -83, -8)),
            (.032, .027, .027), stone, mirrored=True)

for folder in ("Source~", "Export"):
    (ASSET / folder).mkdir(parents=True, exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ASSET / "Source~/StoneIdol.blend"))
bpy.ops.export_scene.fbx(filepath=str(ASSET / "Export/StoneIdol.fbx"),
                         object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                         bake_anim=False, add_leaf_bones=False)

# Render the inventory image from the closed model. The studio rig is only used
# for the icon and stays out of the source model and FBX.
scene = bpy.context.scene
camera_data = bpy.data.cameras.new("Inventory camera")
camera = bpy.data.objects.new("Inventory camera", camera_data)
scene.collection.objects.link(camera)
camera.location = (.20, -.58, .25)
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera_data.type = "ORTHO"
camera_data.ortho_scale = .239
camera_data.clip_start = .01
scene.camera = camera
for name, location, energy, size in [
    ("Key", (-.24, -.25, .31), 10, .25),
    ("Fill", (.15, -.31, .06), 4, .30),
    ("Rim", (.11, .26, .21), 9, .18),
]:
    light = bpy.data.lights.new(name, "AREA")
    light.energy, light.shape, light.size = energy, "DISK", size
    obj = bpy.data.objects.new(name, light)
    scene.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (-obj.location).to_track_quat("-Z", "Y").to_euler()

scene.render.engine = "CYCLES"
scene.cycles.samples = 12
scene.cycles.use_denoising = True
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = 160
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.filepath = str(ROOT / "Assets/TrashHunter/Resources/LootIcons/stone-idol.png")
bpy.ops.render.render(write_still=True)
