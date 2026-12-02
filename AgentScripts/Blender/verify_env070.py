"""Check saved Blender scenes and FBX exports, then render a preview sheet."""

import json
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(r"F:\UnityProjects\Trash-Hunter")
MODELS = ROOT / "Assets" / "TrashHunter" / "Content" / "Models"
PREVIEW = ROOT / "Logs" / "ENV-070" / "yard-props.png"
EXPECTED = {
    "YardPallet": (19, (1.45, 0.82, 0.13)),
    "YardBoardOffcuts": (5, (0.66, 2.42, 0.15)),
    "YardSheetMetal": (2, (0.82, 1.34, 0.07)),
    "YardWoodenCrate": (24, (0.83, 0.56, 0.53)),
    "YardMetalCabinet": (21, (0.70, 0.43, 1.08)),
}


def dimensions(objects):
    vertices = [obj.matrix_world @ v.co for obj in objects for v in obj.data.vertices]
    low = Vector([min(v[i] for v in vertices) for i in range(3)])
    high = Vector([max(v[i] for v in vertices) for i in range(3)])
    return low, high


def inspect(asset_id, mesh_count, size):
    objects = list(bpy.context.scene.objects)
    assert len(objects) == mesh_count, (asset_id, len(objects), mesh_count)
    signatures = {}
    for obj in objects:
        assert obj.type == "MESH" and obj.name.startswith(f"{asset_id}_"), obj.name
        uv = obj.data.uv_layers.active
        assert uv and len(uv.data) == len(obj.data.loops), obj.name
        assert len({tuple(loop.uv) for loop in uv.data}) >= 3, obj.name
        assert len(obj.material_slots) == 1 and obj.material_slots[0].material, obj.name
        obj.data.calc_loop_triangles()
        signatures[obj.name] = (obj.material_slots[0].material.name, len(obj.data.loop_triangles))
    low, high = dimensions(objects)
    for actual, target in zip((*low, *high), (-size[0] / 2, -size[1] / 2, 0, size[0] / 2, size[1] / 2, size[2])):
        # The bevel can remove the extremum of an angled cut corner.
        assert abs(actual - target) < 0.004, (asset_id, tuple(low), tuple(high))
    return signatures, (*low, *high)


def fbx(asset_id):
    return MODELS / asset_id / "Export" / f"{asset_id}.fbx"


def verify():
    for asset_id, (mesh_count, size) in EXPECTED.items():
        asset = MODELS / asset_id
        bpy.ops.wm.open_mainfile(filepath=str(asset / "Source" / f"{asset_id}.blend"), load_ui=False)
        scene = bpy.context.scene
        assert len(bpy.data.scenes) == 1 and list(scene.collection.children.keys()) == [asset_id], asset_id
        assert scene.unit_settings.system == "METRIC" and scene.unit_settings.scale_length == 1, asset_id
        source, source_bounds = inspect(asset_id, mesh_count, size)
        manifest = json.loads((asset / "Materials" / f"{asset_id}.materials.json").read_text(encoding="utf-8"))
        assert manifest["asset_id"] == asset_id and manifest["textures"] == [], asset_id
        assert set(manifest["materials"]) == {material for material, _ in source.values()}, asset_id
        assert ROOT / manifest["fbx"] == fbx(asset_id), asset_id
        assert (ROOT / manifest["source_blend"]).is_file(), asset_id
        bpy.ops.wm.read_factory_settings(use_empty=True)
        assert bpy.ops.import_scene.fbx(filepath=str(fbx(asset_id))) == {"FINISHED"}
        imported, imported_bounds = inspect(asset_id, mesh_count, size)
        assert imported == source, asset_id
        assert all(abs(a - b) < 1e-4 for a, b in zip(source_bounds, imported_bounds)), asset_id
        print(f"PASS {asset_id}: {mesh_count} meshes, {size} m, {sum(n for _, n in source.values())} triangles", flush=True)


def render_preview():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    # Separate the five props along the camera's image plane. Keep common scale.
    view = Vector((4, -6, 5)).normalized()
    rotation = view.to_track_quat("Z", "Y")
    right = rotation @ Vector((1, 0, 0))
    up = rotation @ Vector((0, 1, 0))
    for asset_id, (x, y) in zip(EXPECTED, ((-2.3, 0.9), (0, 0.9), (2.3, 0.9), (-1.2, -1.0), (1.2, -1.0))):
        before = set(scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(fbx(asset_id)))
        objects = set(scene.objects) - before
        low, high = dimensions(objects)
        offset = right * x + up * y - (low + high) * 0.5
        for obj in objects:
            obj.location += offset
    bpy.ops.object.camera_add(location=view * 10)
    camera = bpy.context.object
    camera.rotation_euler = rotation.to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 6.65
    scene.camera = camera
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
    scene.render.resolution_x = 1100
    scene.render.resolution_y = 650
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(PREVIEW)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    verify()
    render_preview()