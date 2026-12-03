using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorSettlementFurniture
{
    private const string UndoLabel = "Install settlement furniture";
    private const float Tolerance = 0.001f;

    public static object Preview() => Run(write: false, verify: false);
    public static object Apply() => Run(write: true, verify: false);
    public static object Verify() => Run(write: false, verify: true);

    private static object Run(bool write, bool verify)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Edit Mode required.");
        var active = SceneManager.GetActiveScene();
        var scenes = new List<Scene>();
        var opened = new List<Scene>();
        var checks = new List<string>();
        var group = -1;
        var saving = false;
        try
        {
            foreach (var name in new[] { "Home", "Trader" })
            {
                var path = $"Assets/TrashHunter/Scenes/{name}.unity";
                var scene = SceneManager.GetSceneByPath(path);
                Require(!scene.IsValid() || (scene.isLoaded && !scene.isDirty), $"Scene must be loaded and clean or closed: {path}");
                Require(verify || !scene.IsValid(), $"Close {scene.name} before grouped authoring.");
                if (!scene.IsValid())
                {
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    opened.Add(scene);
                }
                scenes.Add(scene);
            }

            var before = scenes.Select(Snapshot).ToArray();
            if (!verify)
            {
                Undo.IncrementCurrentGroup();
                group = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(UndoLabel);
            }

            foreach (var scene in scenes)
            {
                var room = Root(scene, "Environment");
                if (scene.name == "Home")
                {
                    Fit(room, "HomeWorkbench", "Bench", "Bench", "HomeWorkbench_Top", 12, verify, checks);
                    Fit(room, "HomeStorageCabinet", "Storage Cabinet", "Storage Cabinet", "HomeStorageCabinet_Carcass", 11, verify, checks);
                    var top = Box(room, "Storage Top");
                    Require(top.GetComponent<MeshRenderer>().enabled, "Storage Top cap must be visible.");
                    Near(top.bounds.min.y, Box(room, "Storage Cabinet").bounds.max.y, "Storage Top seam");
                }
                else
                {
                    Fit(room, "TraderCounter", "Counter Base", "Counter Top", "TraderCounter_Separate_Top", 7, verify, checks);
                    Fit(room, "TraderStockCabinet", "Stock Cabinet", "Stock Cabinet", "TraderStockCabinet_Carcass", 11, verify, checks);
                }
            }

            Require(scenes.Select(Snapshot).SequenceEqual(before), "A protected object, reference or collider changed.");
            if (verify)
                return new { checks, verified = true };

            Undo.FlushUndoRecordObjects();
            if (write)
            {
                Undo.CollapseUndoOperations(group);
                saving = true;
                foreach (var scene in scenes)
                    Require(EditorSceneManager.SaveScene(scene), $"Could not save {scene.path}.");
            }
            else
            {
                Undo.RevertAllDownToGroup(group);
                group = -1;
                Require(scenes.Select(Snapshot).SequenceEqual(before), "Undo changed a protected object.");
                foreach (var scene in scenes)
                {
                    var room = Root(scene, "Environment");
                    var names = scene.name == "Home" ? new[] { "Bench", "Storage Cabinet" } : new[] { "Counter Base", "Counter Top", "Stock Cabinet" };
                    var modelNames = scene.name == "Home" ? new[] { "HomeWorkbench", "HomeStorageCabinet" } : new[] { "TraderCounter", "TraderStockCabinet" };
                    Require(names.All(name => Box(room, name).GetComponent<MeshRenderer>().enabled) &&
                        modelNames.All(name => room.Find(name) == null), "Undo did not restore the block-outs.");
                }
            }
            return new { checks, saved = write, undoVerified = !write };
        }
        catch
        {
            if (group >= 0 && !saving)
                Undo.RevertAllDownToGroup(group);
            throw;
        }
        finally
        {
            foreach (var scene in opened.AsEnumerable().Reverse())
                EditorSceneManager.CloseScene(scene, true);
            if (active.IsValid() && active.isLoaded && SceneManager.GetActiveScene() != active)
                SceneManager.SetActiveScene(active);
        }
    }

    private static void Fit(Transform room, string asset, string baseName, string surfaceName,
        string topMesh, int meshCount, bool verify, List<string> checks)
    {
        var baseBox = Box(room, baseName);
        var surface = Box(room, surfaceName);
        var target = baseBox.bounds;
        target.Encapsulate(surface.bounds);
        var path = $"Assets/TrashHunter/Content/Models/Environment/{asset}/Export/{asset}.fbx";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Require(source != null, $"Missing {path}.");
        var existing = room.Find(asset);
        Require(verify == (existing != null), $"Unexpected model state for {asset}.");
        var model = existing == null ? (GameObject)PrefabUtility.InstantiatePrefab(source, room) : existing.gameObject;
        if (!verify)
        {
            Undo.RegisterCreatedObjectUndo(model, UndoLabel);
            // Blender's furniture fronts are on -Y. Face the room entrance on Unity -Z.
            var facePart = asset switch
            {
                "HomeWorkbench" => "HomeWorkbench_Apron_Front",
                "HomeStorageCabinet" => "HomeStorageCabinet_Door_0",
                "TraderCounter" => "TraderCounter_Front_Lower",
                _ => "TraderStockCabinet_Glass_Header"
            };
            var front = model.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == facePart);
            if (front.bounds.center.z > RenderBounds(model).center.z)
                model.transform.localRotation *= Quaternion.Euler(0, 180, 0);
            var initial = RenderBounds(model);
            Undo.RecordObject(model.transform, UndoLabel);
            model.transform.localScale = Vector3.Scale(model.transform.localScale, new Vector3(
                target.size.x / initial.size.x, target.size.y / initial.size.y, target.size.z / initial.size.z));
            model.transform.position += target.center - RenderBounds(model).center;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            foreach (var box in new[] { baseBox, surface }.Distinct())
            {
                var renderer = box.GetComponent<MeshRenderer>();
                Require(renderer.enabled, $"Block-out already hidden: {box.name}.");
                Undo.RecordObject(renderer, UndoLabel);
                renderer.enabled = false;
            }
        }

        Require(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(model) == path, $"Missing model connection: {asset}.");
        Require(model.GetComponentsInChildren<Collider>(true).Length == 0, $"Unexpected model collider: {asset}.");
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        Require(renderers.Length == meshCount && renderers.All(renderer => renderer.enabled &&
            renderer.sharedMaterials.Length == renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount &&
            renderer.sharedMaterials.All(material => material != null && material.shader != null &&
                material.shader.name == "Universal Render Pipeline/Lit" && material.shader.isSupported)),
            $"Invalid renderer or material slots: {asset}.");
        var bounds = RenderBounds(model);
        Require((target.min - bounds.min).magnitude < Tolerance && (target.max - bounds.max).magnitude < Tolerance,
            $"Furniture outside existing bounds: {asset}, actual {bounds}, expected {target}.");
        var top = renderers.Single(renderer => renderer.name == topMesh).bounds;
        Near(top.max.y, surface.bounds.max.y, $"Visual/collider surface height: {asset}");
        Require(!baseBox.GetComponent<MeshRenderer>().enabled && !surface.GetComponent<MeshRenderer>().enabled,
            $"Duplicate block-out geometry: {asset}.");
        checks.Add($"{asset}: {renderers.Length} renderers, {bounds.size.ToString("F3")}, surface Y={top.max.y:F3}, yaw={model.transform.eulerAngles.y:F0}");
    }

    private static string Snapshot(Scene scene)
    {
        var room = Root(scene, "Environment");
        var home = scene.name == "Home";
        var scope = Root(scene, scene.name + " Scope");
        var entry = scope.Find(scene.name + " Entry");
        var display = room.Find(home ? "Workbench Display" : "Counter Display");
        var interaction = home ? (Component)display.GetComponent<Workbench>() : display.GetComponent<CounterDisplay>();
        var session = scope.GetComponent<SettlementSession>();
        var sceneScope = scope.GetComponent<SearchSceneScope>();
        var surface = Box(room, home ? "Bench" : "Counter Top");
        Ref(sceneScope, "entry", entry);
        Ref(sceneScope, "settlement", session);
        Ref(session, home ? "workbench" : "counter", interaction);
        Ref(interaction, "surface", surface);
        foreach (var field in new[] { "playerPrefab", "hudPrefab" })
            Require(PrefabUtility.IsPartOfPrefabAsset(new SerializedObject(sceneScope).FindProperty(field).objectReferenceValue), field);
        Near(display.position.y, surface.bounds.max.y, display.name);
        Require(surface.Raycast(new Ray(display.position + Vector3.up, Vector3.down), out var hit, 2f), $"Surface ray missed: {display.name}.");
        Near(hit.point.y, display.position.y, $"Surface ray height: {display.name}");
        var colliders = home ? new[] { "Floor", "Bench", "Storage Cabinet", "Storage Top" } :
            new[] { "Floor", "Counter Base", "Counter Top", "Stock Cabinet" };
        return string.Join("\n", scope.GetComponentsInChildren<Component>(true)
            .Concat(display.GetComponentsInChildren<Component>(true))
            .Concat(colliders.SelectMany(name => new Component[] { Box(room, name), room.Find(name) }))
            .Select(component => component == null ? "Missing script" :
                component.GetEntityId() + ":" + EditorJsonUtility.ToJson(component)));
    }

    private static void Ref(Component owner, string field, Object expected)
    {
        Require(owner != null && expected != null &&
            new SerializedObject(owner).FindProperty(field)?.objectReferenceValue == expected,
            $"Invalid reference: {owner}.{field}.");
    }

    private static BoxCollider Box(Transform room, string name)
    {
        var box = room.Find(name)?.GetComponent<BoxCollider>();
        Require(box != null && box.enabled && !box.isTrigger && box.gameObject.activeInHierarchy, $"Missing active solid BoxCollider: {name}.");
        return box;
    }

    private static Transform Root(Scene scene, string name) => scene.GetRootGameObjects().Single(root => root.name == name).transform;

    private static Bounds RenderBounds(GameObject model) => model.GetComponentsInChildren<MeshRenderer>()
        .Select(renderer => renderer.bounds).Aggregate((bounds, next) => { bounds.Encapsulate(next); return bounds; });

    private static void Near(float actual, float expected, string label) =>
        Require(Mathf.Abs(actual - expected) < Tolerance, $"{label}: {actual} vs {expected}.");

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}