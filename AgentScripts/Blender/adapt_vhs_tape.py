"""Adapt Dimon Wolf's CC0 VHS cassette. Pass the extracted archive folder after --."""

import shutil
import sys
from pathlib import Path

import bpy
from mathutils import Vector


project = Path(__file__).resolve().parents[2]
vendor = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
output = project / "Assets/TrashHunter/Content/Models/Items/VhsTape"
textures = output / "Textures"
textures.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(vendor / "glb/psx_vhs_tape_1.glb"))
case, = bpy.context.scene.objects
case.name = "TapeCase"
center = sum((Vector(v) for v in case.bound_box), Vector()) / 8
dimensions = case.dimensions.copy()
for vertex in case.data.vertices:
    x, y, z = vertex.co - center
    # Turn the side with the reel windows upwards, preserving all six UV islands.
    vertex.co = (x * .187 / dimensions.x, -y * .103 / dimensions.y, -z * .025 / dimensions.z)
case.data.update()


def surface(name, color, roughness, image=None):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*color, 1)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    if image:
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = image
        material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    return material


atlas_file = textures / "VhsCase.png"
shutil.copyfile(vendor / "textures/vhsTape.png", atlas_file)
atlas = bpy.data.images.load(str(atlas_file))
atlas.pack()
case.data.materials.clear()
case.data.materials.append(surface("VHS case", (.24, .24, .23), .79, atlas))

# Draw a neutral paper label. Pixel positions here use a top-left origin.
label_image = bpy.data.images.new("VhsLabel", width=128, height=64, alpha=False)
glyphs = {
    "V": ("10001", "10001", "10001", "10001", "01010", "01010", "00100"),
    "H": ("10001", "10001", "10001", "11111", "10001", "10001", "10001"),
    "S": ("01111", "10000", "10000", "01110", "00001", "00001", "11110"),
}
pixels = []
for y in reversed(range(64)):
    for x in range(128):
        fleck = ((x * 53 + y * 29) % 17 - 8) / 650
        rgb = (.80, .74, .59)
        if y >= 54:
            rgb = (.53, .28, .15)
        elif x < 67 and 14 <= y < 49:
            glyph, column = divmod((x - 9) // 3, 6)
            if 0 <= glyph < 3 and column < 5 and y < 35 and glyphs["VHS"[glyph]][(y - 14) // 3][column] == "1":
                rgb = (.13, .15, .16)
        elif 71 <= x < 120 and (y in (25, 26, 40, 41)):
            rgb = (.48, .43, .34)
        if x + y < 5 or 127 - x + 63 - y < 6:
            rgb = (.48, .39, .28)
        pixels.extend((*[channel + fleck for channel in rgb], 1))
label_image.pixels.foreach_set(pixels)
label_image.filepath_raw = str(textures / "VhsLabel.png")
label_image.file_format = "PNG"
label_image.save()
label_image.pack()


def quads(name, polygons, material):
    mesh = bpy.data.meshes.new(name)
    vertices = [vertex for polygon in polygons for vertex in polygon]
    mesh.from_pydata(vertices, [], [tuple(range(i, i + 4)) for i in range(0, len(vertices), 4)])
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(material)
    return obj


z = .01265
label = quads("PaperLabel", [[(-.042, -.017, z), (.042, -.017, z), (.042, .020, z), (-.042, .020, z)]],
              surface("VHS label", (.80, .74, .59), .92, label_image))
for loop, coords in zip(label.data.uv_layers.new().data, [(0, 0), (1, 0), (1, 1), (0, 1)]):
    loop.uv = coords


def scratch(x, y, dx, dy, width):
    return [
        (x, y, z), (x + dx, y + dy, z),
        (x + dx, y + dy + width * .20, z), (x + dx * .16, y + width, z),
    ]


wear = quads("CaseWear", [
    scratch(-.092, -.043, .020, .003, .0014),
    scratch(-.091, -.038, .013, .001, .0007),
    scratch(.072, .041, .019, -.004, .0012),
], surface("Scuffed ABS", (.29, .28, .25), .91))

export = output / "Export/VhsTape.fbx"
export.parent.mkdir(exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(export), object_types={"MESH"},
                         bake_anim=False, add_leaf_bones=False, path_mode="STRIP")
source = output / "Source~/VhsTape.blend"
source.parent.mkdir(exist_ok=True)
bpy.data.libraries.write(str(source), {bpy.context.scene}, compress=True)

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.view_settings.view_transform = "AgX"
bpy.ops.object.camera_add(location=(-.13, -.23, .36))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = .227
scene.camera = camera
for position, power, size in [((-.17, -.22, .32), 5, .28), ((.18, -.08, .28), 2, .32)]:
    bpy.ops.object.light_add(type="AREA", location=position)
    light = bpy.context.object
    light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
    light.data.energy = power
    light.data.size = size
scene.render.filepath = str(project / "Assets/TrashHunter/Resources/LootIcons/vhs-tape-a.png")
bpy.ops.render.render(write_still=True)
