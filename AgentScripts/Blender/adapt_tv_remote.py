"""Adapt Ghinem's TVREMOTE.glb. Run Blender in background and pass the GLB after --."""

from pathlib import Path
import sys

import bmesh
import bpy

assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
output = assets / "Content/Models/Items/TvRemote"
source_path = Path(sys.argv[sys.argv.index("--") + 1]).resolve()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source_path))
scene = bpy.context.scene
housing = bpy.data.objects["TVREMOTE"]
housing.name = "RemoteHousing"
atlas = bpy.data.images["TVREMOTE_TEXTURE"]
atlas_path = output / "Textures/RemoteAtlas.png"
atlas_path.parent.mkdir(parents=True, exist_ok=True)
atlas_path.write_bytes(atlas.packed_file.data)

# Keep the original silhouette and button UVs. Replace the flat rear surface
# with the same UV strips cut around a 2-cell battery well.
mesh = bmesh.new()
mesh.from_mesh(housing.data)
back = [face for face in mesh.faces if face.normal.z < -.99]
assert len(back) == 10
bmesh.ops.delete(mesh, geom=back, context="FACES_ONLY")
mesh.to_mesh(housing.data)
mesh.free()

plastic = housing.data.materials[0]

def material(name, color, roughness=.6, metallic=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    return mat

rear = material("Rear plastic", (.067, .069, .077))
cavity = material("Battery cavity", (.026, .027, .031))
contact = material("Battery contacts", (.53, .37, .19), .35, .55)
label = material("Rear label", (.027, .027, .031))
dirt = material("Dry dirt", (.17, .124, .085))

# At each source cross-section: length, half-width, lower/upper U and V.
stations = [
    (-.09, .01763, .6647, .8353, .0016),
    (-.06, .01845, .6607, .8393, .1260),
    (0, .01845, .6607, .8393, .3750),
    (.05, .02009, .6528, .8472, .5825),
    (.078, .02091, .6488, .8512, .6986),
    (.09, .02050, .6508, .8492, .7484),
]
half_well = .0164
well_start, well_end = -.053, .004

def section(y):
    for left, right in zip(stations, stations[1:]):
        if left[0] <= y <= right[0]:
            t = (y - left[0]) / (right[0] - left[0])
            return tuple(a + (b - a) * t for a, b in zip(left[1:], right[1:]))
    raise ValueError(f"No rear cross-section at {y}")

def rear_uv(x, y, _):
    width, u_min, u_max, v = section(y)
    return (u_min + (u_max - u_min) * ((width - x) / (2 * width)), v)

def panels(name, faces, mat, uv=None, parent=None):
    data = bpy.data.meshes.new(name)
    vertices = [point for face in faces for point in face]
    start = 0
    indices = []
    for face in faces:
        indices.append(range(start, start + len(face)))
        start += len(face)
    data.from_pydata(vertices, [], indices)
    data.materials.append(mat)
    if uv:
        layer = data.uv_layers.new()
        for loop in data.loops:
            layer.data[loop.index].uv = uv(*vertices[loop.vertex_index])
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.parent = parent
    return obj

strips = []
breaks = sorted([row[0] for row in stations] + [well_start, well_end])
for front, back in zip(breaks, breaks[1:]):
    fw, bw = section(front)[0], section(back)[0]
    if front >= well_start and back <= well_end:
        strips.append([(-fw, front, 0), (-bw, back, 0), (-half_well, back, 0), (-half_well, front, 0)])
        strips.append([(half_well, front, 0), (half_well, back, 0), (bw, back, 0), (fw, front, 0)])
    else:
        strips.append([(-fw, front, 0), (-bw, back, 0), (bw, back, 0), (fw, front, 0)])
panels("RemoteRear", strips, plastic, rear_uv)

def outline(x, y0, y1, z, bevel):
    return [(-x + bevel, y0, z), (-x, y0 + bevel, z), (-x, y1 - bevel, z),
            (-x + bevel, y1, z), (x - bevel, y1, z), (x, y1 - bevel, z),
            (x, y0 + bevel, z), (x - bevel, y0, z)]

opening = [(-half_well, well_start, 0), (-half_well, well_end, 0),
           (half_well, well_end, 0), (half_well, well_start, 0)]
bottom = [(x * .9, y + (.002 if y == well_start else -.002), .008) for x, y, _ in opening]
walls = [[opening[i], opening[(i + 1) % 4], bottom[(i + 1) % 4], bottom[i]] for i in range(4)]
well = panels("RemoteBatteryWell", [bottom, *walls], cavity)
cover = panels("RemoteBatteryCover", [outline(half_well - .0005, well_start + .0005, well_end - .0005, .0003, .002)], rear)
panels("RemoteCoverGrip", [
    outline(.008, y, y + .0013, .00008, .0005) for y in (-.042, -.038, -.034)
], cavity, parent=cover)
panels("RemoteContacts", [
    [(x - .0035, y - .0015, .0076), (x - .0035, y + .0015, .0076),
     (x + .0035, y + .0015, .0076), (x + .0035, y - .0015, .0076)]
    for x in (-.0074, .0074) for y in (-.043, -.006)
], contact, parent=well)
panels("RemoteRearLabel", [outline(.016, .025, .049, -.00030, .0017)], label)

def stain(points):
    # All stains on the face lie between the nose ramp at 50 mm and the tail bevel.
    area = sum(x0 * y1 - x1 * y0 for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]))
    ordered = points if area > 0 else reversed(points)
    return [(x, y, .01815 + (.02 * y if y > 0 else 0)) for x, y in ordered]

panels("RemoteDirtLight", [stain(points) for points in [
    [(-.018, -.055), (-.015, -.06), (-.013, -.056), (-.014, -.044), (-.018, -.041)],
    [(.013, -.051), (.016, -.058), (.018, -.055), (.018, -.033), (.015, -.035)],
]], dirt)
panels("RemoteDirtHeavy", [stain(points) for points in [
    [(-.018, -.023), (-.009, -.019), (-.006, -.028), (-.01, -.037), (-.018, -.033)],
    [(.009, .021), (.015, .015), (.018, .020), (.018, .041), (.013, .043), (.01, .034)],
]], dirt)

# Origin at the box center for search physics and screen-space inspection.
for obj in scene.objects:
    for vertex in obj.data.vertices:
        vertex.co.z -= .012
export = output / "Export/TvRemote.fbx"
export.parent.mkdir(exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(export), use_selection=True, bake_anim=False,
                         object_types={"MESH"}, add_leaf_bones=False, path_mode="STRIP")
for name in ("RemoteBatteryWell", "RemoteDirtLight", "RemoteDirtHeavy"):
    bpy.data.objects[name].hide_render = True
    bpy.data.objects[name].hide_set(True)

blend = output / "Source~/TvRemote.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.09, -.12, .31))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.rotation_euler.rotate_axis("Z", -.45)
camera.data.type = "ORTHO"
camera.data.ortho_scale = .21
scene.camera = camera
for position, power in [((-.16, -.22, .29), 4), ((.16, .08, .15), 2)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .24
scene.render.filepath = str(assets / "Resources/LootIcons/tv-remote-a.png")
bpy.ops.render.render(write_still=True)
