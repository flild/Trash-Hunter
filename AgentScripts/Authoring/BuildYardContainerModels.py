"""Build the three steel container shells and finish maps with Blender.

Run with -- <project root>. AuthorYardContainers.Measure supplies the scene
dimensions in Logs/YardBinsGeometry.json. The Poly Haven inputs and their
checksums are listed in docs/THIRD_PARTY_NOTICES.md.
"""

import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Quaternion, Vector


ROOT = Path(sys.argv[sys.argv.index("--") + 1])
OUT = ROOT / "Assets/TrashHunter/Content/Models/Environment/YardContainers"
SOURCE = ROOT / "Logs/YardContainersPolish/Source"
PROFILES = {
    "ContainerSearch": ("Municipal", (.37, .44, .34), "17"),
    "SecondYard": ("Workshop", (.53, .42, .27), "04"),
    "ResidentialYard": ("Residential", (.32, .44, .53), "23"),
}
PANELS = ("Floor", "Left wall", "Right wall", "Back wall", "Access rim", "Front lip", "Side lip")
MATERIALS = ("Painted steel", "Exposed steel", "Stencil")
TEXTURE_PERIOD = 1.8


def read_map(name):
    image = bpy.data.images.load(str(SOURCE / name), check_existing=False)
    image.colorspace_settings.name = "Non-Color"
    pixels = np.empty(image.size[0] * image.size[1] * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    pixels = pixels.reshape(image.size[1], image.size[0], 4)
    bpy.data.images.remove(image)
    return pixels[:, :, :3]


def write_map(name, colors):
    width, height = colors.shape[1], colors.shape[0]
    image = bpy.data.images.new(name, width=width, height=height, alpha=True)
    image.colorspace_settings.name = "Non-Color"
    image.alpha_mode = "CHANNEL_PACKED"
    pixels = np.ones((height, width, 4), dtype=np.float32)
    pixels[:, :, :colors.shape[-1]] = colors
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = str(OUT / (name + ".png"))
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def finishes():
    color = read_map("paint.jpg")
    normal = read_map("normal.png")
    arm = read_map("arm.png")
    luminance = color @ np.array((.2126, .7152, .0722), dtype=np.float32)
    detail = luminance - np.median(luminance)
    rust = ((color[:, :, 0] - color[:, :, 2] - .075) * 2.7).clip(0, .75)[..., None]
    oxide = np.array((.40, .245, .145), dtype=np.float32) + detail[..., None] * .36
    for profile, paint, _ in PROFILES.values():
        coating = np.array(paint, dtype=np.float32) + detail[..., None] * .33
        mixed = coating * (1 - rust) + oxide * rust
        write_map(profile + " Steel", mixed.clip(.065, .79))

    exposed = np.array((.37, .39, .39), dtype=np.float32) + detail[..., None] * .57
    steel_rust = rust * .64
    write_map("Exposed Steel", (exposed * (1 - steel_rust) + oxide * steel_rust).clip(.09, .69))

    # Unity URP/Lit reads metallic from red, occlusion from green, and smoothness from alpha.
    # Intact coating is dielectric. Oxidized areas lose even more of their highlight.
    smoothness = (.19 + (1 - arm[:, :, 1]) * .49 - rust[:, :, 0] * .096).clip(.12, .57)
    metallic = (.06 + .18 * arm[:, :, 2]) * (1 - rust[:, :, 0])
    mask = np.stack((metallic, .48 + .52 * arm[:, :, 0], np.zeros_like(metallic), smoothness), axis=-1)
    write_map("Steel Mask", mask)
    write_map("Steel Normal", normal)


def point(value):
    return Vector((value[0], -value[2], value[1]))


class Shell:
    def __init__(self):
        self.parts = []
        self.materials = [bpy.data.materials.get(name) or bpy.data.materials.new(name) for name in MATERIALS]

    def add_mesh(self, name, bm, material, center, rotation, offset=None):
        if offset is None:
            offset = (.23 + len(self.parts) * .173, .41 + len(self.parts) * .117)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        uv = bm.loops.layers.uv.new("Steel UV")
        for face in bm.faces:
            face.material_index = material
            face.smooth = True
            axis = max(range(3), key=lambda i: abs(face.normal[i]))
            sign = 1 if face.normal[axis] >= 0 else -1
            for loop in face.loops:
                co = loop.vert.co
                if axis == 0:
                    u, v = co.y * sign, co.z
                elif axis == 1:
                    u, v = -co.x * sign, co.z
                else:
                    u, v = co.x * sign, co.y
                loop[uv].uv = (u / TEXTURE_PERIOD + offset[0], v / TEXTURE_PERIOD + offset[1])
        for vert in bm.verts:
            vert.co = rotation @ vert.co + center
        mesh = bpy.data.meshes.new(name)
        for slot in self.materials:
            mesh.materials.append(slot)
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        self.parts.append(obj)

    def box(self, name, center, size, bevel=.016, material=0, angle=0, taper=0):
        x, y, z = size[0], size[2], size[1]
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        for vert in bm.verts:
            scale = 1 - taper if vert.co.z < 0 else 1
            vert.co = Vector((vert.co.x * x * scale, vert.co.y * y * scale, vert.co.z * z))
        bmesh.ops.bevel(bm, geom=list(bm.edges) + list(bm.verts),
                       offset=min(bevel, min(size) * .22), segments=3, affect="EDGES")
        self.add_mesh(name, bm, material, point(center), Quaternion((0, -1, 0), math.radians(angle)))

    def cylinder(self, name, center, radius, length, axis, material=1, sides=18):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=sides,
                             radius1=radius, radius2=radius, depth=length)
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(.008, length * .18),
                       segments=2, affect="EDGES")
        rotation = Vector((0, 0, 1)).rotation_difference(point(axis).normalized())
        self.add_mesh(name, bm, material, point(center), rotation)

    def stamp(self, number):
        lettering = bpy.data.curves.new("Fleet number", type="FONT")
        lettering.body = number
        lettering.size = .26
        lettering.resolution_u = 3
        obj = bpy.data.objects.new("Painted fleet number", lettering)
        bpy.context.collection.objects.link(obj)
        obj.location = point((-.78, .68, -.273))
        obj.rotation_euler = (math.pi / 2, 0, math.pi)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.ops.object.convert(target="MESH")
        for material in self.materials:
            obj.data.materials.append(material)
        for poly in obj.data.polygons:
            poly.material_index = 2
        if obj.data.uv_layers.active:
            obj.data.uv_layers.active.name = "Steel UV"
        self.parts.append(obj)

    def export(self, profile):
        bpy.ops.object.select_all(action="DESELECT")
        for obj in self.parts:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = self.parts[0]
        bpy.ops.object.join()
        shell = bpy.context.object
        shell.name = profile + " search container"
        normals = shell.modifiers.new("Flat steel with rounded edges", type="WEIGHTED_NORMAL")
        normals.weight = 55
        bpy.ops.object.modifier_apply(modifier=normals.name)
        bpy.ops.export_scene.fbx(filepath=str(OUT / (profile + " Container.fbx")), use_selection=True,
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, add_leaf_bones=False)
        bpy.data.objects.remove(shell, do_unlink=True)


def basic_shell(shell, parts, profile):
    for part in parts:
        name, position, size = part["name"], part["p"], part["s"]
        if name in PANELS or name == "Rear upper flange":
            shell.box(name, position, size, bevel=.013 if name == "Floor" else .027,
                      material=1 if name == "Floor" else 0, angle=part["r"][2])
    if profile != "Residential":
        shell.box("Rear folded cap", (0, 1.53, 5.31), (4.50, .12, .29), .028)
    for sign in (-1, 1):
        flare = profile == "Residential"
        x = sign * (2.43 if flare else 2.26)
        # A narrow return below the painted rim catches the edge wear in profile.
        shell.box("Rolled upper return", (x, 1.47, 2.60), (.18, .066, 5.59), .014, material=1)
        inside_x = sign * (2.322 if flare else 2.089)
        shell.box("Inner hem", (inside_x, 1.46, 2.60), (.028, .053, 5.43), .007, material=1)
        post = sign * (2.27 if flare else 2.22)
        for z, height in ((-.188, 1.12), (5.37, 1.38)):
            shell.box("Folded corner", (post, .13 + height / 2, z), (.23, height, .22), .04,
                      angle=-sign * 10 if flare else 0, taper=.18)
        for y in (.22, 1.08):
            shell.cylinder("Corner rivet", (sign * 2.10, y, -.282), .031, .027, (0, 0, -1), sides=12)

    shell.box("Lower front channel", (0, .186, -.274), (4.32, .14, .113), .020, material=1)
    shell.box("Front rolled return", (0, 1.233, -.305), (4.27, .046, .044), .009, material=1)
    for x in (-1.36, 1.36):
        shell.box("Stamped front reinforcement", (x, .71, -.286), (.145, .92, .092), .023)
    for x in (-1.89, 1.89):
        shell.box("Rim tab", (x, 1.147, -.288), (.14, .16, .08), .015)
        shell.cylinder("Rim fastener", (x, 1.148, -.337), .024, .022, (0, 0, -1), sides=12)


def steps(shell, parts):
    for piece in parts:
        if piece["name"] not in ("Exterior step", "Interior step"):
            continue
        x, y, z = piece["p"]
        width, height, depth = piece["s"]
        top = y + height / 2
        shell.box("Folded foothold", (x, top - .039, z), (width, .078, depth), .015, material=1)
        for side in (-1, 1):
            brace_z = z + side * .06 if z > 0 else -.34
            shell.box("Welded foothold bracket", (x + .36 * side, top - .125, brace_z),
                      (.082, .19, depth * .66), .012, taper=.47)
        for strip in (-.26, 0, .26):
            shell.box("Raised tread", (x, top - .002, z + strip * depth), (width - .13, .023, .027), .005)


def reinforcements(shell, profile):
    for sign in (-1, 1):
        if profile == "Municipal":
            for z in (.38, 1.24, 2.14, 3.04, 3.94, 4.84):
                shell.box("Tapered hat channel", (sign * 2.305, .83, z), (.166, 1.23, .155), .028, taper=.37)
                shell.box("Welded channel flange", (sign * 2.292, .81, z), (.055, 1.33, .237), .013)
            shell.box("Roll-off rail", (sign * 1.44, .067, 2.60), (.21, .134, 5.66), .021, material=1)
        elif profile == "Workshop":
            for z in (.25, 2.59, 4.95):
                shell.box("Square steel post", (sign * 2.325, .82, z), (.225, 1.31, .224), .024)
                shell.box("Welded post foot", (sign * 2.34, .234, z), (.248, .143, .293), .018, material=1)
            shell.box("Side stiffener", (sign * 2.323, .59, 2.60), (.158, .17, 5.45), .025)
            shell.box("Box section skid", (sign * 1.58, .078, 2.61), (.34, .156, 5.72), .024, material=1)
        else:
            for z in (.69, 2.49, 4.29):
                shell.box("Tapered lifting gusset", (sign * 2.428, .83, z), (.174, 1.13, .25), .025,
                          angle=-sign * 10, taper=.35)
                shell.box("Gusset flange", (sign * 2.414, .82, z), (.063, 1.21, .34), .015, angle=-sign * 10)
            shell.box("Trunnion bracket", (sign * 2.51, 1.15, 2.49), (.105, .33, .36), .023)
            shell.cylinder("Lifting trunnion", (sign * 2.605, 1.15, 2.49), .092, .19, (sign, 0, 0))
            shell.cylinder("Trunnion stop", (sign * 2.70, 1.15, 2.49), .132, .05, (sign, 0, 0))
            shell.box("Pressed runner", (sign * 1.80, .075, 2.61), (.34, .15, 5.72), .023, material=1)


def build(record, profile, number):
    shell = Shell()
    basic_shell(shell, record["pieces"], profile)
    steps(shell, record["pieces"])
    reinforcements(shell, profile)
    shell.stamp(number)
    shell.export(profile)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    records = json.loads((ROOT / "Logs/YardBinsGeometry.json").read_text(encoding="utf-8-sig"))
    finishes()
    for record in records:
        name, _, number = PROFILES[record["yard"]]
        build(record, name, number)
