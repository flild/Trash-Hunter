"""Build the five yard props from a clean Blender background session."""

from pathlib import Path
import sys

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from export_asset import MODELS_ROOT, export


PALETTE = {
    "Timber": ((0.24, 0.136, 0.067), 0.85, 0.0),
    "Dark Timber": ((0.12, 0.070, 0.037), 0.9, 0.0),
    "Split Timber": ((0.36, 0.23, 0.12), 0.86, 0.0),
    "Dark Metal": ((0.073, 0.084, 0.081), 0.72, 0.65),
    "Sheet Steel": ((0.24, 0.31, 0.30), 0.59, 0.55),
    "Oxide": ((0.29, 0.112, 0.058), 0.91, 0.15),
    "Cabinet Enamel": ((0.15, 0.24, 0.20), 0.7, 0.25),
}


class Prop:
    def __init__(self, asset_id):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.preferences.filepaths.save_version = 0
        scene = bpy.context.scene
        scene.name = f"ENV-070 | {asset_id}"
        scene.unit_settings.system = "METRIC"
        self.collection = bpy.data.collections.new(asset_id)
        scene.collection.children.link(self.collection)
        self.asset_id = asset_id

    def finish(self, obj, name, finish, bevel):
        for collection in tuple(obj.users_collection):
            collection.objects.unlink(obj)
        self.collection.objects.link(obj)
        obj.name = f"{self.asset_id}_{name}"
        obj.data.name = obj.name
        material_name = f"ENV070 {finish}"
        mat = bpy.data.materials.get(material_name)
        if mat is None:
            color, roughness, metallic = PALETTE[finish]
            mat = bpy.data.materials.new(material_name)
            mat.diffuse_color = (*color, 1)
            mat.use_nodes = True
            bsdf = mat.node_tree.nodes.get("Principled BSDF")
            bsdf.inputs["Base Color"].default_value = mat.diffuse_color
            bsdf.inputs["Roughness"].default_value = roughness
            bsdf.inputs["Metallic"].default_value = metallic
        obj.data.materials.append(mat)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        modifier = obj.modifiers.new("Worn edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 1
        bpy.ops.object.modifier_apply(modifier=modifier.name)

    def box(self, name, at, size, finish, bevel=0.004):
        bpy.ops.mesh.primitive_cube_add(size=1, location=at)
        obj = bpy.context.object
        obj.dimensions = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        self.finish(obj, name, finish, bevel)

    def prism(self, name, outline, bottom, top, finish, bevel=0.003):
        """Extrude a counter-clockwise convex XY outline and unwrap the cut faces."""
        n = len(outline)
        vertices = [(x, y, z) for z in (bottom, top) for x, y in outline]
        faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
        faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        self.finish(obj, name, finish, bevel)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(island_margin=0.02)
        bpy.ops.object.mode_set(mode="OBJECT")
        obj.select_set(False)


def pallet(p):
    for i, y in enumerate((-0.335, 0.0, 0.335)):
        p.box(f"Skid_{i}", (0, y, 0.012), (1.45, 0.15, 0.024), "Dark Timber")
        for j, x in enumerate((-0.59, 0.0, 0.59)):
            p.box(f"Block_{i}_{j}", (x, y, 0.063), (0.20, 0.13, 0.078), "Dark Timber")
    for i, x in enumerate((-0.632, -0.418, -0.207, 0.0, 0.211, 0.42, 0.632)):
        p.box(f"Deck_{i}", (x, 0, 0.116), (0.186, 0.82, 0.028),
              "Split Timber" if i in (2, 5) else "Timber")


def boards(p):
    p.prism("Long_Split", [(-0.33, -1.21), (-0.14, -1.16), (-0.13, 0.98),
                          (-0.18, 1.12), (-0.33, 1.21)], 0, 0.047, "Timber")
    p.prism("Dark_Plank", [(-0.105, -1.00), (0.032, -1.07), (0.074, 0.99),
                          (-0.072, 1.13)], 0, 0.061, "Dark Timber")
    p.prism("Short_Plank", [(0.14, -0.86), (0.33, -0.76), (0.31, 0.60),
                           (0.17, 0.72)], 0, 0.055, "Timber")
    p.prism("Broken_Offcut", [(-0.16, -0.52), (-0.07, -0.62), (0.18, 0.36),
                              (0.13, 0.56), (0.047, 0.50)], 0.045, 0.099, "Split Timber")
    p.prism("Cross_Offcut", [(-0.26, 0.24), (0.26, 0.34), (0.29, 0.46),
                             (-0.23, 0.41)], 0.097, 0.15, "Timber")


def sheet(p):
    # Extrude the connected fold profile along the length, with a clipped far corner.
    profile = [(-0.41, 0.066), (-0.28, 0.018), (0.30, 0.013), (0.41, 0.004)]
    thickness = 0.004
    vertices = [(x, y if index != 3 else min(y, 0.55), z + dz)
                for y in (-0.67, 0.67) for dz in (-thickness, thickness)
                for index, (x, z) in enumerate(profile)]
    faces = []
    for i in range(3):
        faces += [(i, i + 8, i + 9, i + 1), (i + 4, i + 5, i + 13, i + 12),
                  (i, i + 1, i + 5, i + 4), (i + 8, i + 12, i + 13, i + 9)]
    faces += [(0, 4, 12, 8), (3, 11, 15, 7)]
    mesh = bpy.data.meshes.new("FoldedProfile")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new("FoldedProfile", mesh)
    p.finish(obj, "FoldedProfile", "Sheet Steel", 0.001)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.smart_project(island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    p.box("Oxidized_Crease", (0.285, -0.18, 0.0183), (0.018, 0.72, 0.003), "Oxide", 0.001)


def crate(p):
    p.box("Base", (0, 0, 0.024), (0.83, 0.56, 0.048), "Dark Timber")
    for i, z in enumerate((0.102, 0.225, 0.348, 0.471)):
        for side in (-1, 1):
            p.box(f"Side_{side}_{i}", (side * 0.389, 0, z), (0.052, 0.45, 0.118), "Timber")
            p.box(f"End_{side}_{i}", (0, side * 0.229, z), (0.826, 0.047, 0.118),
                  "Split Timber" if i == 2 and side == -1 else "Timber")
    for x in (-0.321, 0.321):
        for side in (-1, 1):
            p.box(f"Batten_{x}_{side}", (x, side * 0.264, 0.28), (0.073, 0.032, 0.50), "Dark Timber")
    for x in (-0.12, 0.12):
        p.box(f"Grip_Mount_{x}", (x, -0.263, 0.39), (0.035, 0.027, 0.065), "Dark Metal")
    p.box("Grip", (0, -0.273, 0.375), (0.24, 0.014, 0.017), "Dark Metal")


def cabinet(p):
    p.box("Back", (0, 0.199, 0.54), (0.70, 0.032, 1.08), "Cabinet Enamel")
    for side in (-1, 1):
        p.box(f"Side_{side}", (side * 0.336, 0.015, 0.54), (0.028, 0.354, 1.052), "Cabinet Enamel")
    for z in (0.017, 1.063):
        p.box(f"Cap_{z}", (0, 0.001, z), (0.70, 0.386, 0.034), "Cabinet Enamel")
    p.box("Jamb_Shadow", (0, -0.163, 0.54), (0.655, 0.023, 0.997), "Dark Metal")
    for side in (-1, 1):
        x = side * 0.165
        p.box(f"Door_{side}", (x, -0.182, 0.543), (0.322, 0.025, 0.977), "Cabinet Enamel")
        for i in range(4):
            p.box(f"Vent_{side}_{i}", (x, -0.196, 0.906 - i * 0.024),
                  (0.177, 0.004, 0.011), "Dark Metal", 0.001)
        p.box(f"Latch_Plate_{side}", (side * 0.052, -0.198, 0.552),
              (0.043, 0.007, 0.118), "Dark Metal", 0.002)
        p.box(f"Pull_{side}", (side * 0.052, -0.208, 0.552), (0.019, 0.014, 0.076), "Sheet Steel")
    p.box("Oxidized_Kickplate", (0.08, -0.196, 0.047), (0.49, 0.008, 0.026), "Oxide")


BUILDERS = {
    "YardPallet": pallet,
    "YardBoardOffcuts": boards,
    "YardSheetMetal": sheet,
    "YardWoodenCrate": crate,
    "YardMetalCabinet": cabinet,
}


def main():
    if not bpy.app.background:
        raise RuntimeError("Run this builder in a background Blender process.")
    for asset_id in BUILDERS:
        path = MODELS_ROOT / asset_id
        if path.exists():
            raise FileExistsError(path)
    for asset_id, build in BUILDERS.items():
        prop = Prop(asset_id)
        build(prop)
        print(export(asset_id, MODELS_ROOT / asset_id, asset_id), flush=True)


if __name__ == "__main__":
    main()