"""Verify ENV-060 source blends and FBX round-trips in a clean process."""

from __future__ import annotations

import json
from pathlib import Path

import bpy


ROOT = Path(r"F:\UnityProjects\Trash-Hunter")
MODELS = ROOT / "Assets" / "TrashHunter" / "Content" / "Models"
LOG = ROOT / "Logs" / "ENV-060"
EXPECTED = {
    "HomeWorkbench": (2.35, 0.90, 0.85),
    "HomeStorageCabinet": (2.00, 0.80, 1.80),
    "TraderCounter": (3.20, 0.95, 0.95),
    "TraderStockCabinet": (1.50, 0.65, 2.00),
}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def inspect_objects(objects):
    meshes = [o for o in objects if o.type == "MESH"]
    corners = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    lo = tuple(min(v[i] for v in corners) for i in range(3))
    hi = tuple(max(v[i] for v in corners) for i in range(3))
    dimensions = tuple(hi[i] - lo[i] for i in range(3))
    return {
        "mesh_count": len(meshes),
        "dimensions": dimensions,
        "min": lo,
        "max": hi,
        "uv_count": sum(bool(o.data.uv_layers) for o in meshes),
        "material_slot_count": sum(len(o.material_slots) > 0 for o in meshes),
        "names": [o.name for o in meshes],
    }


def close_dimensions(actual, expected, tolerance=1e-4):
    return all(abs(actual[i] - expected[i]) <= tolerance for i in range(3))


def main():
    results = []
    LOG.mkdir(parents=True, exist_ok=True)
    for asset_id, expected in EXPECTED.items():
        source = MODELS / asset_id / "Source" / f"{asset_id}.blend"
        fbx = MODELS / asset_id / "Export" / f"{asset_id}.fbx"
        bpy.ops.wm.open_mainfile(filepath=str(source), load_ui=False)
        source_info = inspect_objects(bpy.context.scene.objects)
        reset()
        bpy.ops.import_scene.fbx(filepath=str(fbx), use_custom_normals=True)
        roundtrip_info = inspect_objects(bpy.context.scene.objects)
        source_ok = close_dimensions(source_info["dimensions"], expected)
        roundtrip_ok = close_dimensions(roundtrip_info["dimensions"], expected)
        mesh_names_ok = all(name.startswith(asset_id + "_") for name in source_info["names"] + roundtrip_info["names"])
        result = {
            "asset": asset_id,
            "expected_dimensions": expected,
            "source": source_info,
            "roundtrip": roundtrip_info,
            "checks": {
                "source_bounds": source_ok,
                "roundtrip_bounds": roundtrip_ok,
                "mesh_count_preserved": source_info["mesh_count"] == roundtrip_info["mesh_count"],
                "source_uv": source_info["uv_count"] == source_info["mesh_count"],
                "roundtrip_uv": roundtrip_info["uv_count"] == roundtrip_info["mesh_count"],
                "source_material_slots": source_info["material_slot_count"] == source_info["mesh_count"],
                "roundtrip_material_slots": roundtrip_info["material_slot_count"] == roundtrip_info["mesh_count"],
                "asset_mesh_names": mesh_names_ok,
            },
        }
        result["pass"] = all(result["checks"].values())
        results.append(result)
    output = LOG / "roundtrip.json"
    output.write_text(json.dumps(results, indent=2, default=list), encoding="utf-8")
    print(json.dumps(results, indent=2, default=list))
    if not all(r["pass"] for r in results):
        raise RuntimeError("ENV-060 round-trip verification failed")


if __name__ == "__main__":
    main()