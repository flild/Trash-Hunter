"""Render a compact preview sheet for the four ENV-060 source assets."""

from __future__ import annotations

from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(r"F:\UnityProjects\Trash-Hunter")
MODELS = ROOT / "Assets" / "TrashHunter" / "Content" / "Models"
LOG = ROOT / "Logs" / "ENV-060"
ASSETS = ("HomeWorkbench", "HomeStorageCabinet", "TraderCounter", "TraderStockCabinet")


def look_at(camera, target):
    camera.rotation_euler = (Vector(target) - camera.location).to_track_quat("-Z", "Y").to_euler()


def main():
    LOG.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for asset_id in ASSETS:
        bpy.ops.wm.open_mainfile(filepath=str(MODELS / asset_id / "Source" / f"{asset_id}.blend"), load_ui=False)
        scene = bpy.context.scene
        scene.render.engine = "BLENDER_WORKBENCH"
        scene.render.resolution_x = 760
        scene.render.resolution_y = 520
        scene.render.resolution_percentage = 100
        scene.render.image_settings.file_format = "PNG"
        scene.display.shading.light = "STUDIO"
        scene.display.shading.studio_light = "paint.sl"
        scene.display.shading.color_type = "MATERIAL"
        meshes = [o for o in scene.objects if o.type == "MESH"]
        corners = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
        lo = Vector((min(v[i] for v in corners) for i in range(3)))
        hi = Vector((max(v[i] for v in corners) for i in range(3)))
        center = (lo + hi) * 0.5
        extent = max(hi - lo)
        bpy.ops.object.camera_add(location=(extent * 1.55, -extent * 1.75, extent * 1.15))
        camera = bpy.context.object
        camera.data.lens = 52
        look_at(camera, center)
        scene.camera = camera
        scene.render.filepath = str(LOG / f"{asset_id}.png")
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(camera, do_unlink=True)
    print(f"Rendered {len(ASSETS)} previews to {LOG}")


if __name__ == "__main__":
    main()