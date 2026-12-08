"""Adapt Lewie's Wrench from the extracted Retro Props Blender source."""
from pathlib import Path
import math
import bpy
from mathutils import Vector

project = Path(__file__).resolve().parents[2]
source_path = project / "Logs/ITM-050/vendor/retro_props.blend"
output = project / "Assets/TrashHunter/Content/Models/Items/Wrench"
icons = project / "Assets/TrashHunter/Resources/LootIcons"
(output / "Export").mkdir(parents=True, exist_ok=True)
(output / "Source~").mkdir(parents=True, exist_ok=True)
icons.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.open_mainfile(filepath=str(source_path))
source = bpy.data.objects.get("Wrench")
if source is None:
    raise RuntimeError("Wrench object was not found in the Lewie source file.")

game = source.copy()
game.data = source.data.copy()
game.name = "WrenchGame"
bpy.context.scene.collection.objects.link(game)
game.scale = (0.35, 0.35, 0.35)
game.rotation_euler = (math.radians(90), 0, 0)
bpy.context.view_layer.update()
min_z = min((game.matrix_world @ vertex.co).z for vertex in game.data.vertices)
game.location = (0, 0, -min_z)
bpy.context.view_layer.update()

for obj in list(bpy.data.objects):
    obj.select_set(obj == game)
bpy.context.view_layer.objects.active = game
bpy.ops.wm.save_as_mainfile(filepath=str(output / "Source~/Wrench.blend"))
bpy.ops.export_scene.fbx(
    filepath=str(output / "Export/Wrench.fbx"),
    use_selection=True,
    bake_anim=False,
    object_types={"MESH"},
    path_mode="COPY",
    embed_textures=True,
    add_leaf_bones=False,
)

for obj in list(bpy.data.objects):
    if obj != game:
        bpy.data.objects.remove(obj, do_unlink=True)

bpy.ops.object.camera_add(location=(0.34, -0.48, 0.27))
camera = next(obj for obj in bpy.data.objects if obj.type == "CAMERA")
camera.rotation_euler = (Vector((0, 0, 0.10)) - camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = 0.34
bpy.context.scene.camera = camera

for location, energy, size in [((-0.25, -0.35, 0.45), 180, 0.5), ((0.3, 0.1, 0.2), 70, 0.4)]:
    bpy.ops.object.light_add(type="AREA", location=location)
    light = next(obj for obj in bpy.data.objects if obj.type == "LIGHT" and obj != game)
    light.data.energy = energy
    light.data.size = size
    light.rotation_euler = (Vector((0, 0, 0.08)) - light.location).to_track_quat("-Z", "Y").to_euler()

scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 192
scene.render.resolution_y = 192
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = str(icons / "wrench-a.png")
bpy.ops.render.render(write_still=True)
print("WRENCH_EXPORT", tuple(round(value, 4) for value in game.dimensions))