"""Sculpt the FD-230 idol and export its articulated eye, lids and inventory icon."""

import math
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector, noise


ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT / "Assets/TrashHunter/Content/Models/Items/StoneIdol"
EYE = Vector((0, -.048, .042))
RADIUS = .050
TAU = math.tau


def material(name, color, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    surface = next(node for node in mat.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    surface.inputs["Base Color"].default_value = (*color, 1)
    surface.inputs["Roughness"].default_value = roughness
    return mat


def mesh(name, vertices, faces, materials, origin=(0, 0, 0)):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = origin
    for mat in materials:
        data.materials.append(mat)
    for polygon in data.polygons:
        polygon.use_smooth = True
    return obj


def select(objects, active):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = active


def mass(name, position, size, rotation=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=32, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    obj.rotation_euler.y = rotation
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return obj


def tube(name, knots, sides=12, ellipse=1.0, materials=()):
    """Tapered Catmull-Rom stroke with sections perpendicular to its centreline."""
    points = [Vector((*position, radius)) for position, radius in knots]
    samples = []
    for index in range(len(points) - 1):
        a, b, c, d = (points[min(max(index + step, 0), len(points) - 1)] for step in (-1, 0, 1, 2))
        for step in range(7):
            t = step / 7
            samples.append(.5 * (2*b + (c-a)*t + (2*a-5*b+4*c-d)*t*t + (d-a+3*b-3*c)*t*t*t))
    samples.append(points[-1])
    vertices = []
    for index, point in enumerate(samples):
        tangent = (samples[min(index + 1, len(samples)-1)].xyz - samples[max(index-1, 0)].xyz).normalized()
        normal = tangent.cross(Vector((0, 1, 0))).normalized()
        if normal.length_squared < .01:
            normal = tangent.cross(Vector((0, 0, 1))).normalized()
        binormal = tangent.cross(normal)
        for side in range(sides):
            angle = side * TAU / sides
            vertices.append(point.xyz + max(.00015, point.w) *
                            (normal * math.cos(angle) + binormal * (ellipse * math.sin(angle))))
    faces = [tuple(reversed(range(sides)))]
    for row in range(len(samples) - 1):
        for side in range(sides):
            a = row*sides + side
            b = row*sides + (side + 1) % sides
            faces.append((a, b, b+sides, a+sides))
    faces.append(tuple(range(len(vertices)-sides, len(vertices))))
    return mesh(name, vertices, faces, materials)


def ring(name, center, width, depth, height, bevel, sides=12):
    vertices = []
    for z, inset in ((-height/2, bevel), (-height/2 + bevel, 0),
                     (height/2 - bevel, 0), (height/2, bevel)):
        for idx in range(sides):
            angle = (idx + .5) * TAU / sides
            weather = .0013 * math.sin(idx * 7.17 + z * 520)
            vertices.append((center[0] + (width-inset+weather)*math.cos(angle),
                             center[1] + (depth-inset+weather)*math.sin(angle), center[2]+z))
    faces = [tuple(reversed(range(sides)))]
    for row in range(3):
        for idx in range(sides):
            a, b = row*sides + idx, row*sides + ((idx+1) % sides)
            faces.append((a, b, b+sides, a+sides))
    faces.append(tuple(range(3*sides, 4*sides)))
    return mesh(name, vertices, faces, [])


def sculpt(name, objects, voxel, erosion):
    select(objects, objects[0])
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    obj.data.remesh_voxel_size = voxel
    bpy.ops.object.voxel_remesh()
    modifier = obj.modifiers.new("Soften fused carving", "SMOOTH")
    modifier.factor = .62
    modifier.iterations = 4
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    normals = [vertex.normal.copy() for vertex in obj.data.vertices]
    for vertex, normal in zip(obj.data.vertices, normals):
        pos = vertex.co.copy()
        weather = noise.noise_vector(pos * 104, noise_basis="PERLIN_ORIGINAL").x
        grains = noise.noise_vector(pos * 480, noise_basis="PERLIN_ORIGINAL").y
        vertex.co += normal * erosion * (weather + .27*grains)
    decimate = obj.modifiers.new("Conform to carved planes", "DECIMATE")
    decimate.ratio = min(1, 22000 / len(obj.data.polygons))
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    obj.data.materials.clear()
    for mat in stone:
        obj.data.materials.append(mat)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return obj


def latitudes(name, longitude, latitude, radius, materials):
    """Spherical strip. The eye points down Blender -Y."""
    vertices = []
    for phi in latitude:
        for theta in longitude:
            vertices.append((radius*math.cos(phi)*math.sin(theta),
                             -radius*math.cos(phi)*math.cos(theta), radius*math.sin(phi)))
    faces = []
    cols = len(longitude)
    for row in range(len(latitude)-1):
        for col in range(cols-1):
            idx = row*cols+col
            faces.append((idx, idx+1, idx+cols+1, idx+cols))
    return mesh(name, vertices, faces, materials, EYE)


def pigment(name, rings, materials, shade, steps=144):
    """Fit the iris and its slit to one sphere so the pupil turns with the globe."""
    vertices = []
    for r in rings:
        for index in range(steps):
            angle = index * TAU / steps
            u, v, lift = r(angle)
            vertices.append((u, -math.sqrt(RADIUS*RADIUS-u*u-v*v)-lift, v))
    faces = []
    for ring_index in range(len(rings)-1):
        for index in range(steps):
            a = ring_index*steps + index
            b = ring_index*steps + (index+1) % steps
            faces.append((a, a+steps, b+steps, b))
    obj = mesh(name, vertices, faces, materials, EYE)
    for index, polygon in enumerate(obj.data.polygons):
        polygon.material_index = shade(index // steps, index % steps, steps)
    return obj


def eyelid(name, upper):
    # Both lids share the corneal pivot; their open angles are driven in Unity.
    start, stop = (0, 89) if upper else (-89, 0)
    obj = latitudes(name, [math.radians(-135+i*4.5) for i in range(61)],
                    [math.radians(start + (stop-start)*i/28) for i in range(29)], .0514, stone)
    for vert in obj.data.vertices:
        x, y, z = vert.co
        seam = 1 - min(1, abs(z) / .025)
        amplitude = .00034 if y < 0 else .00012
        vert.co *= 1 + amplitude / RADIUS * noise.noise_vector(vert.co*325).x
        vert.co.z += .0013 * seam * (math.sin(x * 91 + .5) + .36 * math.sin(x * 313))
    for poly in obj.data.polygons:
        absolute_z = abs(poly.center.z)
        poly.material_index = 1 if absolute_z < .0035 else (
            2 if noise.noise_vector(poly.center * 144).x < -.18 else 0)
    thickness = obj.modifiers.new("Thickness of the shutter edge", "SOLIDIFY")
    thickness.thickness = .00065
    select([obj], obj)
    bpy.ops.object.modifier_apply(modifier=thickness.name)
    return obj


def carve_faults(obj):
    paths = [
        [(-.060, .070), (-.049, .066), (-.046, .075), (-.039, .083), (-.036, .098)],
        [(-.048, .073), (-.057, .082), (-.060, .089)],
        [(.051, .067), (.049, .080), (.056, .089), (.051, .098)],
        [(.061, -.017), (.064, -.024), (.057, -.032), (.066, -.047)],
        [(-.064, -.092), (-.047, -.096), (-.041, -.090), (-.025, -.087), (-.019, -.096)],
        [(.026, -.103), (.034, -.095), (.034, -.088), (.045, -.081)],
    ]
    edges = [(Vector(start), Vector(end)-Vector(start)) for path in paths for start, end in zip(path, path[1:])]
    normals = [vert.normal.copy() for vert in obj.data.vertices]
    for vert, normal in zip(obj.data.vertices, normals):
        if vert.co.y > -.022:
            continue
        p = Vector((vert.co.x, vert.co.z))
        edge_distance = min((p-start-edge*min(1, max(0, (p-start).dot(edge)/edge.length_squared))).length
                            for start, edge in edges)
        width = .0022 + .0007 * math.sin(p.x*260 + p.y*172)
        if edge_distance < width:
            vert.co -= normal*.0036*(1-edge_distance/width)**1.5


def paint_sclera(mat):
    """Paint the blood vessels directly into the UV surface of the moving globe."""
    folder = ASSET / "Export"
    folder.mkdir(parents=True, exist_ok=True)
    width, height = 1024, 512
    longitude = ((np.arange(width, dtype=np.float32)+.5)/width-.5)*TAU
    latitude = ((np.arange(height, dtype=np.float32)+.5)/height-.5)*math.pi
    phi, theta = np.meshgrid(latitude, longitude, indexing="ij")
    x = RADIUS * np.cos(phi) * np.sin(theta)
    z = RADIUS * np.sin(phi)
    front = np.cos(theta) >= 0
    radial = np.hypot(x, z)
    tint = .91 + .09*np.cos(phi)*np.cos(theta)
    tint += .025*np.sin(225*x + 390*z)*np.sin(381*x - 199*z)
    rim = np.clip((radial-.034)/.017, 0, 1)
    color = tint[..., None] * np.array([.78, .692, .568], dtype=np.float32)
    color -= rim[..., None] * [.012, .036, .045]
    mask = np.zeros_like(radial)

    def branch(points, strength):
        knots = [np.array((*point, size), dtype=np.float32) for point, size in points]
        curve = []
        for index in range(len(knots)-1):
            a, b, c, d = (knots[min(max(index+step, 0), len(knots)-1)] for step in (-1, 0, 1, 2))
            for t in (0, 1/3, 2/3):
                curve.append(.5*(2*b + (c-a)*t + (2*a-5*b+4*c-d)*t*t + (d-a+3*b-3*c)*t*t*t))
        curve.append(knots[-1])
        for start, end in zip(curve, curve[1:]):
            dx, dz, dw = end-start
            t = np.clip(((x-start[0])*dx + (z-start[1])*dz)/(dx*dx+dz*dz), 0, 1)
            distance = np.hypot(x-start[0]-dx*t, z-start[1]-dz*t)
            radius = np.maximum(.00007, start[2] + dw*t)
            core = np.clip(1.0-(distance-radius)/.00027, 0, 1)
            stain = np.clip(1.0-distance/(radius+.0010), 0, 1)*.23
            mask[:] = np.maximum(mask, (core*.85 + stain*.15)*strength)

    def polar(radius, angle, width):
        return ((radius*math.cos(angle), radius*math.sin(angle)), width)

    for index, angle in enumerate((.17, .68, 1.53, 2.45, 2.91, 3.64, 4.77, 5.34, 5.90)):
        radii = (.052, .047, .043, .039, .035, .031)
        widths = (.00091, .00077, .00063, .00055, .00038, .00013)
        stem = [polar(r, angle + .105*math.sin(.96*j + 2.1*index), w)
                for j, (r, w) in enumerate(zip(radii, widths))]
        branch(stem, .73 + .16*math.cos(1.83*index))
        sign = -1 if index % 2 else 1
        branch([stem[2], polar(.040, angle + sign*.17, .00034),
                polar(.036, angle + sign*.27, .00025),
                polar(.033, angle + sign*.33, .00009)], .65)
        if index % 3 != 1:
            branch([stem[3], polar(.037, angle - sign*.16, .00026),
                    polar(.033, angle - sign*.21, .00009)], .48)

    coverage = (mask * front)[..., None]
    color += coverage * (np.array([.46, .187, .163], dtype=np.float32)-color)
    rgba = np.ones((height, width, 4), dtype=np.float32)
    rgba[..., :3] = color
    img = bpy.data.images.new("IdolSclera", width, height, alpha=False)
    img.colorspace_settings.name = "sRGB"
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = str(folder / "IdolSclera.png")
    img.file_format = "PNG"
    img.save()
    img.pack()
    tree = mat.node_tree
    tex = tree.nodes.new("ShaderNodeTexImage")
    tex.image = img
    surface = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    tree.links.new(tex.outputs["Color"], surface.inputs["Base Color"])


def bake_stone(objects):
    folder = ASSET / "Export"
    folder.mkdir(parents=True, exist_ok=True)
    mat = stone[0]
    tree = mat.node_tree
    surface = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    local = tree.nodes.new("ShaderNodeTexCoord")

    def noise_texture(scale, detail, roughness):
        node = tree.nodes.new("ShaderNodeTexNoise")
        node.inputs["Scale"].default_value = scale
        node.inputs["Detail"].default_value = detail
        node.inputs["Roughness"].default_value = roughness
        tree.links.new(local.outputs["Object"], node.inputs["Vector"])
        return node.outputs["Fac"]

    def remap(value, source_min, source_max, low, high):
        node = tree.nodes.new("ShaderNodeMapRange")
        node.interpolation_type = "SMOOTHSTEP"
        node.inputs["From Min"].default_value = source_min
        node.inputs["From Max"].default_value = source_max
        node.inputs["To Min"].default_value = low
        node.inputs["To Max"].default_value = high
        tree.links.new(value, node.inputs["Value"])
        return node.outputs["Result"]

    def combine(a, b, mode, amount):
        node = tree.nodes.new("ShaderNodeMixRGB")
        node.blend_type = mode
        node.inputs[0].default_value = amount
        tree.links.new(a, node.inputs[1])
        tree.links.new(b, node.inputs[2])
        return node.outputs[0]

    broad = noise_texture(74, 3, .67)
    grain = noise_texture(296, 3, .73)
    pores = tree.nodes.new("ShaderNodeTexVoronoi")
    pores.inputs["Scale"].default_value = 418
    tree.links.new(local.outputs["Object"], pores.inputs["Vector"])
    pore_shading = remap(pores.outputs["Distance"], .095, .30, .34, 1.0)
    flakes = remap(grain, .42, .61, .30, .78)
    stone_height = combine(broad, flakes, "MIX", .59)
    stone_height = combine(stone_height, pore_shading, "MULTIPLY", .64)

    ramp = tree.nodes.new("ShaderNodeValToRGB")
    palette = [(0.15, (.020, .025, .023)), (.30, (.041, .050, .043)),
               (.46, (.068, .076, .065)), (.59, (.107, .109, .093)),
               (.70, (.148, .146, .122))]
    for element, (position, color) in zip(list(ramp.color_ramp.elements), (palette[0], palette[-1])):
        element.position, element.color = position, (*color, 1)
    for position, color in palette[1:-1]:
        ramp.color_ramp.elements.new(position).color = (*color, 1)
    tree.links.new(stone_height, ramp.inputs["Fac"])
    tree.links.new(ramp.outputs[0], surface.inputs["Base Color"])
    bump = tree.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = .69
    bump.inputs["Distance"].default_value = .0018
    tree.links.new(stone_height, bump.inputs["Height"])
    tree.links.new(bump.outputs["Normal"], surface.inputs["Normal"])

    for obj in objects:
        obj.data.materials.clear()
        obj.data.materials.append(mat)
    select(objects, objects[0])
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(70), island_margin=.006)
    bpy.ops.object.mode_set(mode="OBJECT")

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 12
    scene.render.bake.margin = 12
    target = tree.nodes.new("ShaderNodeTexImage")
    tree.nodes.active = target
    for kind, filename, space in [
        ("DIFFUSE", "IdolStoneColor", "sRGB"),
        ("NORMAL", "IdolStoneNormal", "Non-Color"),
    ]:
        img = bpy.data.images.new(filename, 2048, 2048, alpha=False)
        img.colorspace_settings.name = space
        target.image = img
        if kind == "DIFFUSE":
            bpy.ops.object.bake(type=kind, pass_filter={"COLOR"})
        else:
            bpy.ops.object.bake(type=kind)
        img.filepath_raw = str(folder / (filename + ".png"))
        img.file_format = "PNG"
        img.save()
        img.pack()
    tree.nodes.remove(target)


bpy.ops.wm.read_factory_settings(use_empty=True)
stone = [
    material("Slate", (.074, .089, .079), .85),
    material("Worn edges", (.138, .144, .115), .79),
    material("Oxidized pits", (.040, .047, .039), .92),
]
white = material("Clouded cornea", (.37, .30, .208), .21)
limbus = material("Limbal ring", (.115, .052, .017), .29)
iris_shadow = material("Iris shadow", (.23, .065, .018), .26)
iris_main = material("Amber iris", (.49, .177, .038), .24)
iris_fiber = material("Iris filaments", (.61, .331, .084), .25)
pupil = material("Deep pupil", (.011, .006, .004), .16)
glint = material("Eye glint", (.86, .74, .53), .13)

# Build one closed, asymmetric sculpture rather than leave overlapping primitives.
body = [
    ring("Foot", (0, .009, -.102), .073, .058, .026, .004),
    ring("Foot collar", (0, .011, -.085), .062, .050, .020, .003),
    mass("Trunk", (.002, .010, -.037), (.056, .044, .066), -.08),
    mass("Hood", (0, .004, .048), (.070, .053, .066), .07),
    mass("Crest", (.006, .017, .085), (.041, .041, .031), -.30),
]
for side in (-1, 1):
    s = side
    body.extend([
        mass("Shoulder", (.046*s, .017, -.016), (.033, .045, .059), -.21*s),
        tube("Hood ridge", [((.010*s, -.016, .107), .010),
             ((.042*s, -.022, .094), .016), ((.067*s, -.030, .067), .014),
             ((.069*s, -.048, .036), .011), ((.052*s, -.052, .009), .010),
             ((.035*s, -.042, -.017), .008)]),
        tube("Fold of the back", [((.008*s, .034, .108), .012), ((.029*s, .052, .074), .011),
             ((.055*s, .053, .034), .012), ((.065*s, .047, -.013), .011),
             ((.043*s, .052, -.066), .008), ((.040*s, .044, -.083), .004)]),
        tube("Outer hooked tentacle", [((.042*s, -.034, .003), .015), ((.057*s, -.050, -.025), .013),
             ((.071*s, -.054, -.051 + s*.005), .010), ((.069*s, -.053, -.073), .008),
             ((.053*s, -.061, -.084), .006), ((.043*s, -.065, -.071), .005),
             ((.050*s, -.065, -.065), .002)]),
        tube("Inward hooked tentacle", [((.023*s, -.035, .006), .013), ((.030*s, -.058, -.016), .012),
             ((.025*s, -.075, -.037), .010), ((.011*s, -.076, -.058 - s*.004), .008),
             ((.012*s, -.067, -.076), .005), ((.024*s, -.063, -.079), .0025)]),
        tube("Jaw tendon", [((.041*s, -.049, .010), .008), ((.050*s, -.070, -.016), .008),
             ((.054*s, -.071, -.039), .005), ((.045*s, -.066, -.052), .0025)]),
    ])
    for index in range(4):
        z = -.024 - index*.009
        x = s*(.028 - index*.003)
        body.append(tube("Tentacle sucker ring", [
            ((x + .004*math.cos(i*TAU/12), -.078 + .004*math.cos(index*.65),
              z + .0034*math.sin(i*TAU/12)), .00145) for i in range(13)], sides=7, ellipse=1.1))
for index in range(5):
    z = .061 - index*.020
    body.append(mass("Back vertebra", (.003*math.sin(index), .053-index*.0009, z),
                     (.011, .009, .008), index*.09))

sculpture = sculpt("Carved basalt", body, .00115, .00175)
carve_faults(sculpture)
# Cut away the face recess so the eyelids can close over the globe without clipping.
cutter = mass("Socket cutter", EYE + Vector((0, -.013, 0)), (.058, .064, .052))
select([sculpture], sculpture)
socket = sculpture.modifiers.new("Hollow orbital socket", "BOOLEAN")
socket.operation = "DIFFERENCE"
socket.solver = "EXACT"
socket.object = cutter
bpy.ops.object.modifier_apply(modifier=socket.name)
bpy.data.objects.remove(cutter, do_unlink=True)

rim_strokes = []
for k in range(2):
    rim_strokes.append(tube("Orbital ridge", [
        ((.057*math.cos(i*TAU/32), -.056 + .016*abs(math.cos(i*TAU/32)) + .005*k,
          EYE.z+(.043+.010*k)*math.sin(i*TAU/32)+.002*math.cos(i*TAU/16)),
         .0058-.0015*k+.0023*max(0, math.sin(i*TAU/32))) for i in range(33)],
         sides=10, ellipse=.85))
brow = sculpt("Stone brow and socket rim", rim_strokes, .0008, .00085)
carve_faults(brow)

longitude = [-math.pi + TAU*i/96 for i in range(97)]
latitude = [-math.pi/2 + math.pi*i/48 for i in range(49)]
cornea = latitudes("Cornea", longitude, latitude, RADIUS, [white])
uv = cornea.data.uv_layers.new(name="Sclera").data
for loop in cornea.data.loops:
    row, col = divmod(loop.vertex_index, len(longitude))
    uv[loop.index].uv = (col / 96, row / 48)
paint_sclera(white)

iris_radii = [.0001, .003, .0055, .008, .010, .013, .016, .0185, .021, .023, .025, .0265, .028]
pigment("Iris", [lambda a, r=r: (r*math.cos(a), r*math.sin(a), .00038)
                 for r in iris_radii], [limbus, iris_shadow, iris_main, iris_fiber],
        lambda ring, index, steps: 0 if ring == len(iris_radii)-2 else
        (1 if (texture := math.sin(index*TAU/steps*47 + ring*.62) +
                      .58*math.sin(index*TAU/steps*13 - ring*.31) +
                      .34*math.sin(index*TAU/steps*71 + ring*.14)) < -.4
         else (3 if texture > .77 else 2)))
pigment("Pupil", [lambda a, r=r: (r*.0056*math.cos(a)*(.72+.28*abs(math.cos(a))),
                                 r*.0245*math.sin(a), .00079)
                  for r in (.005, .55, 1)], [pupil], lambda *_: 0)
pigment("Glint", [lambda a, r=r: (-.011+r*.0036*math.cos(a), .014+r*.0015*math.sin(a), .0010)
                  for r in (.02, 1)], [glint], lambda *_: 0, 40)

upper = eyelid("UpperLid", True)
lower = eyelid("LowerLid", False)
bake_stone([sculpture, brow, upper, lower])

for folder in ("Source~", "Export"):
    (ASSET / folder).mkdir(parents=True, exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ASSET / "Source~/StoneIdol.blend"))
bpy.ops.export_scene.fbx(filepath=str(ASSET / "Export/StoneIdol.fbx"),
                         object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                         bake_anim=False, add_leaf_bones=False)

# Small neutral studio setup for the inventory image and a full-size sculpt proof.
scene = bpy.context.scene
camera_data = bpy.data.cameras.new("Inventory camera")
camera = bpy.data.objects.new("Inventory camera", camera_data)
scene.collection.objects.link(camera)
camera.location = (.13, -.64, .22)
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera_data.type = "ORTHO"
camera_data.ortho_scale = .298
camera_data.clip_start = .01
scene.camera = camera
for name, location, energy, size in [
    ("Key", (-.24, -.25, .31), 10, .25),
    ("Fill", (.15, -.31, .06), 1.65, .32),
    ("Rim", (.11, .26, .21), 9, .18),
]:
    light = bpy.data.lights.new(name, "AREA")
    light.energy, light.shape, light.size = energy, "DISK", size
    obj = bpy.data.objects.new(name, light)
    scene.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (-obj.location).to_track_quat("-Z", "Y").to_euler()

scene.render.engine = "CYCLES"
scene.cycles.samples = 28
scene.cycles.use_denoising = True
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = 256
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.filepath = str(ROOT / "Assets/TrashHunter/Resources/LootIcons/stone-idol.png")
bpy.ops.render.render(write_still=True)

bpy.data.objects["UpperLid"].rotation_euler.x = math.radians(-61)
bpy.data.objects["LowerLid"].rotation_euler.x = math.radians(42)
scene.render.resolution_x = scene.render.resolution_y = 720
preview = ROOT / "Logs/FD230"
preview.mkdir(parents=True, exist_ok=True)
scene.render.filepath = str(preview / "sculpt-open.png")
bpy.ops.render.render(write_still=True)
