"""Export the currently opened Blender asset directly into Trash-Hunter.

Run from Blender, for example:
    blender --background --python AgentScripts/Blender/export_asset.py -- \
        --asset-id Radio --project-root F:\\UnityProjects\\Trash-Hunter

The script deliberately does not create geometry. It saves the current .blend,
exports the selected collection/scene to FBX, copies referenced images into the
asset's Textures folder, and writes a material manifest for the later Unity U-*
stages. All generated paths are constrained to the project root.
"""

from __future__ import annotations

import argparse
import json
import re
import shutil
import sys
from pathlib import Path

import bpy


PROJECT_ROOT = Path(r"F:\UnityProjects\Trash-Hunter")
MODELS_ROOT = PROJECT_ROOT / "Assets" / "TrashHunter" / "Content" / "Models"
ASSET_ID_PATTERN = re.compile(r"^[A-Za-z][A-Za-z0-9_-]*$")


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--asset-id", required=True)
    parser.add_argument("--project-root", type=Path, default=PROJECT_ROOT)
    parser.add_argument(
        "--collection",
        help="Optional collection to export; otherwise all visible mesh objects in the scene.",
    )
    parser.add_argument(
        "--validate-only",
        action="store_true",
        help="Validate the project/asset paths without saving or exporting anything.",
    )
    return parser.parse_args(sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else [])


def project_path(path: Path) -> Path:
    """Return a normalized path and reject paths outside the project root."""
    root = PROJECT_ROOT.resolve()
    candidate = path.resolve()
    try:
        candidate.relative_to(root)
    except ValueError as exc:
        raise RuntimeError(f"Path escapes the project root: {candidate}") from exc
    return candidate


def validate_configuration(args: argparse.Namespace) -> tuple[str, Path]:
    requested_root = args.project_root.resolve()
    if requested_root != PROJECT_ROOT.resolve():
        raise RuntimeError(
            f"--project-root must be exactly {PROJECT_ROOT}; got {requested_root}"
        )
    if not ASSET_ID_PATTERN.fullmatch(args.asset_id):
        raise RuntimeError(
            "--asset-id must start with a letter and contain only letters, digits, '_' or '-'."
        )
    asset_root = project_path(MODELS_ROOT / args.asset_id)
    return args.asset_id, asset_root


def ensure_directories(asset_root: Path) -> dict[str, Path]:
    paths = {
        "source": asset_root / "Source",
        "export": asset_root / "Export",
        "materials": asset_root / "Materials",
        "textures": asset_root / "Textures",
    }
    for path in paths.values():
        project_path(path).mkdir(parents=True, exist_ok=True)
    return paths


def objects_to_export(collection_name: str | None) -> list[bpy.types.Object]:
    if collection_name:
        collection = bpy.data.collections.get(collection_name)
        if collection is None:
            raise RuntimeError(f"Collection not found: {collection_name}")
        objects = [obj for obj in collection.all_objects if obj.type == "MESH"]
    else:
        objects = [obj for obj in bpy.context.scene.objects if obj.type == "MESH" and obj.visible_get()]
    if not objects:
        raise RuntimeError("No visible mesh objects to export; B-010 does not create a model.")
    return objects


def copy_texture_images(objects: list[bpy.types.Object], texture_root: Path, source_blend: Path) -> list[dict[str, str]]:
    copied: dict[str, dict[str, str]] = {}
    seen_images = set()
    for obj in objects:
        for slot in obj.material_slots:
            material = slot.material
            if material is None or not material.use_nodes:
                continue
            for node in material.node_tree.nodes:
                if node.type != "TEX_IMAGE" or node.image is None:
                    continue
                image = node.image
                if image in seen_images:
                    continue
                seen_images.add(image)
                if image.packed_file:
                    image.unpack(method="USE_LOCAL")
                source = Path(bpy.path.abspath(image.filepath)).resolve()
                if not source.is_file():
                    raise RuntimeError(f"Texture does not exist: {source}")
                destination = project_path(texture_root / source.name)
                if source != destination:
                    shutil.copy2(source, destination)
                image.filepath = bpy.path.relpath(str(destination), start=str(source_blend.parent))
                copied[str(source)] = {
                    "source_name": source.name,
                    "project_path": destination.relative_to(PROJECT_ROOT.resolve()).as_posix(),
                }
    return sorted(copied.values(), key=lambda item: item["project_path"])


def material_manifest(objects: list[bpy.types.Object], asset_id: str, paths: dict[str, Path], textures: list[dict[str, str]]) -> None:
    names = sorted(
        {
            slot.material.name
            for obj in objects
            for slot in obj.material_slots
            if slot.material is not None
        }
    )
    manifest = {
        "asset_id": asset_id,
        "format": 1,
        "source_blend": (paths["source"] / f"{asset_id}.blend").relative_to(PROJECT_ROOT).as_posix(),
        "fbx": (paths["export"] / f"{asset_id}.fbx").relative_to(PROJECT_ROOT).as_posix(),
        "materials": names,
        "textures": textures,
        "unity_note": "Unity .mat assets are created/configured during U-* integration; FBX material slots remain intact.",
    }
    output = project_path(paths["materials"] / f"{asset_id}.materials.json")
    output.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def export(asset_id: str, asset_root: Path, collection_name: str | None) -> dict[str, str]:
    paths = ensure_directories(asset_root)
    objects = objects_to_export(collection_name)
    source_blend = project_path(paths["source"] / f"{asset_id}.blend")
    textures = copy_texture_images(objects, paths["textures"], source_blend)
    bpy.ops.wm.save_as_mainfile(filepath=str(source_blend), relative_remap=False)

    fbx_path = project_path(paths["export"] / f"{asset_id}.fbx")
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        apply_unit_scale=True,
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        path_mode="RELATIVE",
        embed_textures=False,
    )
    material_manifest(objects, asset_id, paths, textures)
    return {
        "source": str(source_blend),
        "fbx": str(fbx_path),
        "materials": str(paths["materials"] / f"{asset_id}.materials.json"),
        "textures": str(paths["textures"]),
    }


def main() -> None:
    args = parse_args()
    asset_id, asset_root = validate_configuration(args)
    if args.validate_only:
        print(json.dumps({"valid": True, "asset_root": str(asset_root)}, indent=2))
        return
    result = export(asset_id, asset_root, args.collection)
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()