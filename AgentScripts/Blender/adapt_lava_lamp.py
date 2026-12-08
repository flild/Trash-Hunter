"""Adapt Grab3D's CC0 lava-lamp.glb. Pass the downloaded GLB after --."""

from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector


assets = Path(__file__).resolve().parents[2] / "Assets/TrashHunter"
output = assets / "Content/Models/Items/LavaLamp"
source_path = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source_path))
scene = bpy.context.scene
# Center on the vessel axis and halfway up the original lamp.
center = Vector((-.029720966, -.169415474, .2155))


def material(name, color, roughness, metallic=0, alpha=1):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, alpha)
    shader = next(node for node in mat.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Alpha"].default_value = alpha
    return mat


enamel = material("Plum enamel", (.21, .145, .20), .73, .12)
glass = material("Smoky teal glass", (.18, .38, .36), .35, alpha=.48)
wax = material("Terracotta wax", (.57, .18, .09), .65)
dark = material("Charcoal fittings", (.067, .060, .055), .80)
badge = material("Tarnished brass", (.48, .385, .245), .67, .25)
dirt = material("Dried mud", (.145, .092, .049), .91)
wear = material("Exposed enamel edge", (.38, .30, .31), .62)


def mesh(name, vertices, faces, mat):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    data.materials.append(mat)
    return obj


def islands(source):
    bm = bmesh.new()
    bm.from_mesh(source.data)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00001)
    pending = set(bm.verts)
    result = []
    for start in bm.verts:
        if start not in pending:
            continue
        pending.remove(start)
        vertices = [start]
        faces = set()
        for vertex in vertices:
            faces.update(vertex.link_faces)
            for edge in vertex.link_edges:
                neighbor = edge.other_vert(vertex)
                if neighbor in pending:
                    pending.remove(neighbor)
                    vertices.append(neighbor)
        remap = {vertex: i for i, vertex in enumerate(vertices)}
        result.append((
            [source.matrix_world @ v.co - center for v in vertices],
            [tuple(remap[v] for v in face.verts) for face in sorted(faces, key=lambda face: face.index)],
        ))
    bm.free()
    return result


def simplify(obj, ratio):
    bpy.context.view_layer.objects.active = obj
    modifier = obj.modifiers.new("Simplify source mesh", "DECIMATE")
    modifier.ratio = ratio
    bpy.ops.object.modifier_apply(modifier=modifier.name)


body = bpy.data.objects["lava-lamp_body"]
body_islands = islands(body)
base_vertices, base_faces = next(part for part in body_islands if -.10 < max(v.z for v in part[0]) < 0)
cap_vertices, cap_faces = max(body_islands, key=lambda part: max(v.z for v in part[0]))
base = mesh("LavaBase", base_vertices, base_faces, enamel)
cap = mesh("LavaCap", cap_vertices, cap_faces, enamel)
simplify(base, .23)
simplify(cap, .24)
vertices, faces = [], []
for component, triangles in islands(bpy.data.objects["lava-lamp_glass"]):
    first = len(vertices)
    vertices.extend(component)
    faces.extend(tuple(index + first for index in face) for face in triangles)
simplify(mesh("LavaVessel", vertices, faces, glass), .14)

wax_parts = sorted(islands(bpy.data.objects["lava-lamp_wax"]),
                   key=lambda part: min(vertex.z for vertex in part[0]))
names = ("LavaWaxPool", "LavaWaxLower", "LavaWaxMiddle", "LavaWaxUpper", "LavaWaxTip")
if len(wax_parts) != len(names):
    raise ValueError(f"Expected {len(names)} wax islands, found {len(wax_parts)}")
for name, (vertices, faces) in zip(names, wax_parts):
    pivot = Vector((0, 0, 0))
    for axis in range(3):
        bounds = [vertex[axis] for vertex in vertices]
        pivot[axis] = (min(bounds) + max(bounds)) / 2
    part = mesh(name, [vertex - pivot for vertex in vertices], faces, wax)
    part.location = pivot
    simplify(part, .12)


def box(name, lower, upper, mat):
    x0, y0, z0 = lower
    x1, y1, z1 = upper
    return mesh(name, [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                       (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)],
                [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
                 (2, 3, 7, 6), (3, 0, 4, 7)], mat)


# An enclosed bottle remains visible while its decorative cone is missing.
bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=.019, depth=.008,
                                   location=(0, 0, .147))
stopper = bpy.context.object
stopper.name = "LavaStopper"
stopper.data.materials.append(dark)
box("LavaBrandPlate", (-.030, -.071, -.185), (.030, -.047, -.164), badge)


def scuffs(name, outlines, mat, offset):
    vertices, faces = [], []
    for outline in outlines:
        first = len(vertices)
        # Dividing the patch around a projected center keeps it close to the curved enamel.
        outline = [(sum(x for x, _ in outline) / len(outline),
                    sum(z for _, z in outline) / len(outline)), *outline]
        for x, z in outline:
            hit, point, normal, _ = base.ray_cast(Vector((x, -.10, z)), Vector((0, 1, 0)))
            if not hit:
                raise ValueError(f"Surface detail misses the enamel at {x}, {z}")
            vertices.append(point + normal * offset)
        count = len(outline) - 1
        faces.extend((first, first + i + 1, first + (i + 1) % count + 1) for i in range(count))
    return mesh(name, vertices, faces, mat)


light = scuffs("LavaDirtLight", [
    [(-.041, -.154), (-.030, -.153), (-.020, -.149), (-.025, -.144), (-.035, -.143)],
    [(.030, -.198), (.053, -.195), (.048, -.188), (.035, -.190)],
], dirt, .0015)
heavy = scuffs("LavaDirtHeavy", [
    [(-.055, -.200), (-.039, -.198), (-.032, -.190), (-.053, -.192)],
    [(.016, -.152), (.039, -.160), (.047, -.154), (.036, -.145), (.030, -.137), (.022, -.144)],
], dirt, .0015)
scuffs("LavaWear", [
    [(-.045, -.207), (-.024, -.207), (-.019, -.205), (-.041, -.204)],
    [(.009, -.121), (.029, -.124), (.031, -.122), (.014, -.119)],
], wear, .0010)

for source in list(bpy.data.objects):
    if source.name.startswith("lava-lamp"):
        bpy.data.objects.remove(source, do_unlink=True)

export = output / "Export"
export.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=str(export / "LavaLamp.fbx"), use_selection=True,
                         object_types={"MESH"}, bake_anim=False, add_leaf_bones=False, path_mode="STRIP")
for obj in (stopper, light, heavy):
    obj.hide_render = True
    obj.hide_set(True)
blend = output / "Source~/LavaLamp.blend"
blend.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(blend), {scene}, compress=True)

if "--skip-icon" in sys.argv:
    sys.exit(0)

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.film_transparent = True
scene.world = bpy.data.worlds.new("Icon world")
scene.world.color = (.23, .23, .23)
bpy.ops.object.camera_add(location=(.20, -.78, .18))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .49
scene.camera = camera
for position, power in [((-.32, -.51, .58), 33), ((.33, .20, .41), 23)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    lamp = bpy.context.object
    lamp.rotation_euler = (-lamp.location).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = power
    lamp.data.size = .47
scene.render.filepath = str(assets / "Resources/LootIcons/lava-lamp-a.png")
bpy.ops.render.render(write_still=True)
