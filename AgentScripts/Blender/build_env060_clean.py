"""Build the four ENV-060 furniture assets in a clean Blender process."""

from __future__ import annotations

import json
import math
import os
from pathlib import Path

import bpy


ROOT = Path(r"F:\UnityProjects\Trash-Hunter")
MODELS = ROOT / "Assets" / "TrashHunter" / "Content" / "Models"


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for block in list(datablocks):
            datablocks.remove(block)


def material(name: str, color: tuple[float, float, float, float]):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.72
    return mat


def cube(collection, name, location, dimensions, mat):
    bpy.ops.mesh.primitive_cube_add(location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for other in list(obj.users_collection):
        other.objects.unlink(obj)
    collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def cylinder(collection, name, location, radius, depth, mat, vertices=12, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    for other in list(obj.users_collection):
        other.objects.unlink(obj)
    collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def make_scene(asset_id: str, description: str):
    scene = bpy.data.scenes.new(f"ENV-060 | {description}")
    bpy.context.window.scene = scene
    collection = bpy.data.collections.new(asset_id)
    scene.collection.children.link(collection)
    return scene, collection


def common_materials():
    return {
        "steel": material("ENV060 Blackened Steel", (0.055, 0.065, 0.06, 1)),
        "timber": material("ENV060 Dark Timber", (0.16, 0.075, 0.035, 1)),
        "pine": material("ENV060 Worn Pine", (0.38, 0.22, 0.09, 1)),
        "green": material("ENV060 Painted Green", (0.12, 0.25, 0.19, 1)),
        "surface": material("ENV060 Scratched Work Surface", (0.23, 0.24, 0.20, 1)),
        "glass": material("ENV060 Dusty Glass", (0.16, 0.25, 0.24, 1)),
    }


def build_workbench(m):
    _, c = make_scene("HomeWorkbench", "Home workbench")
    # Exact envelope: X 2.35, Y 0.90, Z 0.85; open top remains usable.
    for i, x in enumerate((-1.04, 1.04)):
        for j, y in enumerate((-0.34, 0.34)):
            cube(c, f"HomeWorkbench_Leg_{i}_{j}", (x, y, 0.405), (0.13, 0.13, 0.81), m["steel"])
    cube(c, "HomeWorkbench_Apron_Front", (0, -0.385, 0.63), (2.10, 0.09, 0.20), m["timber"])
    cube(c, "HomeWorkbench_Apron_Back", (0, 0.385, 0.63), (2.10, 0.09, 0.20), m["timber"])
    cube(c, "HomeWorkbench_Top", (0, 0, 0.79), (2.35, 0.90, 0.12), m["surface"])
    cube(c, "HomeWorkbench_Drawer_Front", (0.42, -0.4275, 0.68), (0.63, 0.045, 0.13), m["pine"])
    for x in (0.16, 0.68):
        cube(c, f"HomeWorkbench_Drawer_Runner_{x:.2f}", (x, -0.02, 0.68), (0.035, 0.70, 0.045), m["steel"])
    for x in (-0.62, -0.50):
        cylinder(c, f"HomeWorkbench_Vise_Handle_{x:.2f}", (x, -0.30, 0.73), 0.018, 0.18, m["steel"], rotation=(math.pi / 2, 0, 0))


def build_storage(m):
    _, c = make_scene("HomeStorageCabinet", "Home storage cabinet")
    # Exact envelope: X 2.00, Y 0.80, Z 1.80; open shelves and doors are readable.
    cube(c, "HomeStorageCabinet_Carcass", (0, 0, 0.90), (2.00, 0.80, 1.80), m["green"])
    for i, z in enumerate((0.40, 0.78, 1.16, 1.54)):
        cube(c, f"HomeStorageCabinet_Shelf_{i}", (0, -0.015, z), (1.90, 0.70, 0.055), m["pine"])
    for i, x in enumerate((-0.49, 0.49)):
        cube(c, f"HomeStorageCabinet_Door_{i}", (x, -0.3775, 0.92), (0.88, 0.045, 1.55), m["timber"])
        cube(c, f"HomeStorageCabinet_Handle_{i}", (x + (0.18 if x < 0 else -0.18), -0.375, 0.92), (0.03, 0.03, 0.08), m["steel"])
    cube(c, "HomeStorageCabinet_Door_Rail_Top", (0, -0.38, 1.73), (1.74, 0.02, 0.035), m["steel"])
    cube(c, "HomeStorageCabinet_Door_Rail_Bottom", (0, -0.38, 0.07), (1.74, 0.02, 0.035), m["steel"])


def build_counter(m):
    _, c = make_scene("TraderCounter", "Trader counter")
    # Base envelope: 3.00 x 0.90 x 0.75. Separate top: 3.20 x 0.10 x 0.95.
    cube(c, "TraderCounter_Side_Left", (-1.38, 0, 0.375), (0.24, 0.90, 0.75), m["timber"])
    cube(c, "TraderCounter_Side_Right", (1.38, 0, 0.375), (0.24, 0.90, 0.75), m["timber"])
    cube(c, "TraderCounter_Back", (0, 0.39, 0.375), (2.52, 0.12, 0.75), m["green"])
    cube(c, "TraderCounter_Front_Lower", (0, -0.39, 0.14), (2.48, 0.12, 0.28), m["timber"])
    cube(c, "TraderCounter_Shelf", (0, 0.0, 0.27), (2.48, 0.62, 0.07), m["pine"])
    # The top is deliberately independent and establishes the specified overall width/depth/height.
    cube(c, "TraderCounter_Separate_Top", (0, 0, 0.90), (3.20, 0.95, 0.10), m["surface"])
    cube(c, "TraderCounter_Top_Edge_Front", (0, -0.45, 0.86), (3.20, 0.025, 0.10), m["steel"])


def build_stock(m):
    _, c = make_scene("TraderStockCabinet", "Trader stock cabinet")
    # Exact envelope: X 1.50, Y 0.65, Z 2.00; bays are open for displayed samples.
    cube(c, "TraderStockCabinet_Carcass", (0, 0, 1.0), (1.50, 0.65, 2.00), m["green"])
    for i, z in enumerate((0.36, 0.82, 1.28, 1.74)):
        cube(c, f"TraderStockCabinet_Shelf_{i}", (0, -0.02, z), (1.38, 0.54, 0.055), m["pine"])
    for i, x in enumerate((-0.48, 0, 0.48)):
        cube(c, f"TraderStockCabinet_Bay_Divider_{i}", (x, -0.015, 1.0), (0.035, 0.53, 1.82), m["timber"])
    cube(c, "TraderStockCabinet_Glass_Header", (0, -0.3125, 1.82), (1.38, 0.025, 0.24), m["glass"])
    for i, x in enumerate((-0.67, 0.67)):
        cube(c, f"TraderStockCabinet_Frame_{i}", (x, -0.31, 1.0), (0.035, 0.03, 1.35), m["steel"])


def select_collection(collection):
    bpy.ops.object.select_all(action="DESELECT")
    objects = [o for o in collection.objects if o.type == "MESH"]
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    return objects


def bounds(objects):
    corners = [obj.matrix_world @ v.co for obj in objects for v in obj.data.vertices]
    lo = tuple(min(v[i] for v in corners) for i in range(3))
    hi = tuple(max(v[i] for v in corners) for i in range(3))
    return lo, hi, tuple(hi[i] - lo[i] for i in range(3))


def save_export(asset_id, collection):
    asset_root = MODELS / asset_id
    (asset_root / "Source").mkdir(parents=True, exist_ok=True)
    (asset_root / "Export").mkdir(parents=True, exist_ok=True)
    (asset_root / "Materials").mkdir(parents=True, exist_ok=True)
    objects = select_collection(collection)
    blend = asset_root / "Source" / f"{asset_id}.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    fbx = asset_root / "Export" / f"{asset_id}.fbx"
    bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={"MESH"}, apply_unit_scale=True, axis_forward="-Z", axis_up="Y", bake_space_transform=False, path_mode="RELATIVE", embed_textures=False)
    materials = sorted({slot.material.name for obj in objects for slot in obj.material_slots if slot.material})
    manifest = {"asset_id": asset_id, "format": 1, "source_blend": str(blend.relative_to(ROOT)).replace("\\", "/"), "fbx": str(fbx.relative_to(ROOT)).replace("\\", "/"), "materials": materials, "textures": [], "unity_note": "Unity .mat assets are configured during integration; FBX material slots remain intact."}
    (asset_root / "Materials" / f"{asset_id}.materials.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return {"asset": asset_id, "mesh_count": len(objects), "bounds": bounds(objects), "names": [o.name for o in objects]}


def main():
    reset()
    m = common_materials()
    build_workbench(m)
    scenes = {"HomeWorkbench": bpy.context.scene}
    # Each build creates its own scene; retrieve collections by exact name below.
    build_storage(m)
    build_counter(m)
    build_stock(m)
    results = []
    for asset_id in ("HomeWorkbench", "HomeStorageCabinet", "TraderCounter", "TraderStockCabinet"):
        collection = bpy.data.collections[asset_id]
        bpy.context.window.scene = next(s for s in bpy.data.scenes if s.collection.children.get(asset_id))
        results.append(save_export(asset_id, collection))
    print(json.dumps(results, indent=2, default=list))


if __name__ == "__main__":
    main()