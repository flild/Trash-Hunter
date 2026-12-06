"""Adapt the Vinish typewriter in Blender and export the shared item meshes and icon."""

import hashlib
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

project = Path.cwd()
source = project / "Logs/ITM-160/typewriter.glb"
output = project / "Assets/TrashHunter/Content/Models/Items/Typewriter"
assert hashlib.sha256(source.read_bytes()).hexdigest() == (
    "9416d18230363811b153433f8f60c8c731910720de8065d4dde8b84f01f0883d"
)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=str(source))

body = bpy.data.objects["Typewriter"]
names = {
    "Slot": "RibbonSlot", "Metal": "Typebars", "Rubber": "FeetAndRoller",
    "Chrome": "ChromeTrim", "Knob": "CarriageKnobs", "Lacquer": "TypewriterHousing",
    "Key_Top": "Keyboard", "Paper": "TypedPage", "Ribbon": "Ribbon",
}


def is_return_lever(face, source_material):
    # The source merges the lever arm with the chrome and its grip with the knobs.
    if source_material == "Chrome":
        return all(v.co.x < -.186 and v.co.y < .039 and v.co.z > .166 for v in face.verts)
    if source_material == "Knob":
        return all(v.co.x < -.220 and v.co.y < -.032 and v.co.z > .19 for v in face.verts)
    return False


def extract(name, keep, surface):
    mesh = body.data.copy()
    topology = bmesh.new()
    topology.from_mesh(mesh)
    excluded = [face for face in topology.faces if not keep(face)]
    bmesh.ops.delete(topology, geom=excluded, context="FACES")
    bmesh.ops.delete(topology, geom=[v for v in topology.verts if not v.link_faces], context="VERTS")
    for face in topology.faces:
        face.material_index = 0
    assert len(topology.faces) > 0, name
    topology.to_mesh(mesh)
    topology.free()
    mesh.name = name
    mesh.materials.clear()
    mesh.materials.append(surface)
    part = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(part)
    return part


def material(name, color, roughness, metallic=0):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = next(node for node in result.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    return result


metal = material("Satin Steel", (.40, .42, .41), .42, .45)
lacquer = material("Charcoal Enamel", (.068, .081, .079), .65)
plate_surface = material("Aged Brass", (.51, .38, .20), .52, .28)
dirt = material("Dry Dirt", (.16, .099, .056), .94)

parts = {}
material_names = [surface.name for surface in body.data.materials]
for index, source_material in enumerate(material_names):
    surface = body.data.materials[index]
    if source_material == "Lacquer":
        surface = lacquer
    if source_material in {"Chrome", "Metal"}:
        surface = metal
    parts[source_material] = extract(
        names[source_material],
        lambda face: face.material_index == index and not is_return_lever(face, source_material),
        surface,
    )

intact = extract(
    "CarriageLeverIntact", lambda face: is_return_lever(face, material_names[face.material_index]), metal
)
assert len(intact.data.polygons) == 360, "Unexpected return lever topology"
bpy.data.objects.remove(body, do_unlink=True)

# Peel back tiny facets on the linkages; preserve the key caps, labels and shell.
for part in (parts["Metal"], parts["Chrome"]):
    modifier = part.modifiers.new("Simplify linkages", "DECIMATE")
    modifier.ratio = .76
    bpy.context.view_layer.objects.active = part
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def make_mesh(name, vertices, faces, surface):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    data.materials.append(surface)
    part = bpy.data.objects.new(name, data)
    scene.collection.objects.link(part)
    return part


# The snapped stump points forward from the original carriage hinge.
centers = [(-.195, .033, .173), (-.209, .007, .184), (-.217, -.008, .173)]
profile = [(-.004, -.003), (.004, -.003), (.004, .003), (-.004, .003)]
vertices = [(x + dx, y, z + dz) for x, y, z in centers for dx, dz in profile]
faces = [(3, 2, 1, 0), (8, 9, 10, 11)]
for start in (0, 4):
    for i in range(4):
        next_corner = (i + 1) % 4
        faces.append((start + i, start + next_corner, start + next_corner + 4, start + i + 4))
broken = make_mesh("CarriageLeverBroken", vertices, faces, metal)
broken.data.materials.append(parts["Knob"].data.materials[0])
broken.data.polygons[1].material_index = 1

bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -.1515, .029))
plate = bpy.context.object
plate.name = "TypewriterBadgePlate"
plate.dimensions = (.096, .004, .021)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
plate.data.materials.append(plate_surface)
bevel = plate.modifiers.new("Rounded edges", "BEVEL")
bevel.width = .0015
bevel.segments = 2


def mud(name, top, front):
    housing = parts["Lacquer"]
    points, faces = [], []

    def project(outlines, origin, direction):
        ray = Vector(direction)
        for outline in outlines:
            footprint = [Vector((x, y, 0)) for x, y in outline]
            offset = len(points)
            for x, y in outline:
                hit, location, _, _ = housing.ray_cast(origin(x, y), ray)
                if not hit:
                    raise ValueError(f"{name} misses the housing at {x}, {y}")
                points.append(location - ray * .0008)
            faces.extend(tuple(offset + i for i in triangle) for triangle in tessellate_polygon([footprint]))

    project(top, lambda x, y: (x, y, .30), (0, 0, -1))
    project(front, lambda x, z: (x, -.30, z), (0, 1, 0))
    return make_mesh(name, points, faces, dirt)


light = mud("TypewriterDirtLight", top=[
    [(-.174, .075), (-.157, .076), (-.152, .088), (-.167, .097), (-.177, .088)],
    [(.150, .080), (.169, .077), (.176, .083), (.168, .091), (.158, .089)],
], front=[
    [(-.125, .021), (-.098, .023), (-.089, .031), (-.108, .035), (-.133, .031)],
])
heavy = mud("TypewriterDirtHeavy", top=[
    [(-.154, .114), (-.142, .109), (-.132, .119), (-.138, .132), (-.151, .127)],
    [(.144, .097), (.173, .096), (.180, .104), (.152, .116), (.143, .108)],
    [(.131, .129), (.148, .131), (.149, .139), (.143, .144), (.133, .143)],
], front=[
    [(.076, .023), (.101, .020), (.128, .023), (.134, .030), (.111, .036), (.081, .033)],
    [(.058, .026), (.072, .023), (.068, .031), (.060, .032)],
])

# Center the complete silhouette, including the end of the lever and the paper.
for part in scene.objects:
    part.location -= Vector((-.01775, .005375, .1925))

textures = output / "Textures"
textures.mkdir(parents=True, exist_ok=True)
for input_name, filename in [("twKeys", "TypewriterKeys.jpg"), ("paper", "TypedPage.jpg")]:
    (textures / filename).write_bytes(bpy.data.images[input_name].packed_file.data)

bpy.ops.object.select_all(action="SELECT")
fbx = output / "Export/Typewriter.fbx"
fbx.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, bake_anim=False,
                         object_types={"MESH"}, add_leaf_bones=False, path_mode="STRIP")


# Export the Seikol artwork from the existing brand source for this item.
brand_source = output.parent / "ItemBrandMarks/Source~/ItemBrandMarks.blend"
with bpy.data.libraries.load(str(brand_source)) as (available, destination):
    assert "seikol · RU" in available.collections
    destination.collections = ["seikol · RU"]
brand_collection = destination.collections[0]
scene.collection.children.link(brand_collection)
brand = bpy.data.objects.new("Brand_seikol", None)
scene.collection.objects.link(brand)
brand_plate = next(part for part in brand_collection.objects if part.name.startswith("Plate"))
ink_parts = [part for part in brand_collection.objects if part != brand_plate]
bpy.ops.object.select_all(action="DESELECT")
for part in ink_parts:
    part.select_set(True)
bpy.context.view_layer.objects.active = next(part for part in ink_parts if part.type == "FONT")
bpy.ops.object.convert(target="MESH")
bpy.ops.object.join()
ink = bpy.context.object
ink.name = "Brand_seikol_Ink"
ink.parent = brand
bpy.ops.object.select_all(action="DESELECT")
for part in (brand, ink):
    part.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(fbx.with_name("TypewriterMark.fbx")), use_selection=True,
                         bake_anim=False, object_types={"MESH", "EMPTY"},
                         add_leaf_bones=False, path_mode="STRIP")
bpy.data.objects.remove(brand_plate, do_unlink=True)
brand.location = plate.location + Vector((0, -.003, 0))
brand.rotation_euler.x = 1.57079633
brand.scale = (1.18, .93, .93)

for part in (intact, light, heavy):
    part.hide_render = True
    part.hide_set(True)
blend = output / "Source~/Typewriter.blend"
blend.parent.mkdir(parents=True, exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.view_settings.view_transform = "AgX"
bpy.ops.object.camera_add(location=(-.36, -.78, .43))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .57
scene.camera = camera
for position, power, size in [((-.31, -.62, .55), 70, .65), ((.40, -.28, .40), 30, .65)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = size
scene.render.filepath = str(project / "Assets/TrashHunter/Resources/LootIcons/typewriter-a.png")
bpy.ops.render.render(write_still=True)
