using System;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectSettlementScenes
{
    public static object Summary()
    {
        var scenePaths = new[] { "Assets/TrashHunter/Scenes/Home.unity", "Assets/TrashHunter/Scenes/Trader.unity" };
        var assetPaths = new[]
        {
            "Assets/TrashHunter/Content/Models/HomeWorkbench/Export/HomeWorkbench.fbx",
            "Assets/TrashHunter/Content/Models/HomeStorageCabinet/Export/HomeStorageCabinet.fbx",
            "Assets/TrashHunter/Content/Models/TraderCounter/Export/TraderCounter.fbx",
            "Assets/TrashHunter/Content/Models/TraderStockCabinet/Export/TraderStockCabinet.fbx"
        };
        var assets = assetPaths.Select(path =>
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var renderers = root == null ? new Renderer[0] : root.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers.Where(renderer => renderer.enabled).Select(renderer => renderer.bounds)
                .Aggregate((Bounds?)null, (current, next) => { if (!current.HasValue) return next; var value = current.Value; value.Encapsulate(next); return value; });
            return new
            {
                path,
                renderers = renderers.Length,
                center = bounds.HasValue ? V3(bounds.Value.center) : null,
                size = bounds.HasValue ? V3(bounds.Value.size) : null,
                slots = renderers.SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null)
                    .Select(material => material.name).Distinct().ToArray()
            };
        }).ToArray();

        var scenes = scenePaths.Select(path =>
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var targets = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Where(transform => transform.parent == null || transform.parent.name == "Environment" || transform.parent.name.EndsWith("Scope"))
                    .Where(transform => new[] { "Workbench Display", "Storage Cabinet", "Storage Top", "Counter Base", "Counter Top", "Counter Display", "Stock Cabinet", "Home Entry", "Trader Entry" }.Contains(transform.name))
                    .Select(transform =>
                    {
                        var renderers = transform.GetComponentsInChildren<Renderer>(true);
                        var box = renderers.Where(renderer => renderer.enabled).Select(renderer => renderer.bounds)
                            .Aggregate((Bounds?)null, (current, next) => { if (!current.HasValue) return next; var value = current.Value; value.Encapsulate(next); return value; });
                        return new
                        {
                            name = transform.name,
                            path = GetPath(transform),
                            position = V3(transform.position),
                            rotation = V3(transform.eulerAngles),
                            scale = V3(transform.lossyScale),
                            rendererBounds = box.HasValue ? new { center = V3(box.Value.center), size = V3(box.Value.size) } : null,
                            renderers = renderers.Length,
                            colliders = transform.GetComponentsInChildren<Collider>(true).Select(collider => collider.GetType().Name + ":" + collider.name).ToArray(),
                            materials = renderers.SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null).Select(material => material.name).Distinct().ToArray()
                        };
                    }).ToArray();
                var refs = roots.SelectMany(root => root.GetComponentsInChildren<Component>(true)).Where(component => component != null)
                    .Where(component => component is TrashHunter.SearchSceneScope || component is TrashHunter.SettlementSession || component is TrashHunter.Workbench)
                    .Select(component =>
                    {
                        var so = new SerializedObject(component);
                        var values = new System.Collections.Generic.List<string>();
                        var prop = so.GetIterator();
                        while (prop.NextVisible(true))
                            if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue != null &&
                                (component is TrashHunter.SearchSceneScope || prop.propertyPath == "workbench" || prop.propertyPath == "counter"))
                                values.Add(prop.propertyPath + "=" + prop.objectReferenceValue.name);
                        return new { path = GetPath(component.transform), type = component.GetType().Name, refs = values.ToArray() };
                    }).ToArray();
                return new { path, dirty = scene.isDirty, targets, refs };
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }).ToArray();
        return JsonConvert.SerializeObject(new { assets, scenes }, Formatting.Indented);
    }

    public static object ValidateMaterials()
    {
        var materials = AssetDatabase.FindAssets("t:Material ENV060", new[] { "Assets/TrashHunter/Content/Models" })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .Select(path =>
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                return new { path, name = material == null ? "missing" : material.name, shader = material == null || material.shader == null ? "missing" : material.shader.name, supported = material != null && material.shader != null && material.shader.name == "Universal Render Pipeline/Lit" };
            }).ToArray();
        return JsonConvert.SerializeObject(materials, Formatting.Indented);
    }

    public static object Create()
    {
        var paths = new[] { "Assets/TrashHunter/Scenes/Home.unity", "Assets/TrashHunter/Scenes/Trader.unity" };
        var result = paths.Select(path =>
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var targets = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Where(transform => transform.parent == null || transform.parent.name == "Environment" || transform.parent.name.EndsWith("Scope"))
                    .Where(transform => new[] { "Workbench Display", "Workbench", "Storage Cabinet", "Storage Top", "Counter Base", "Counter Top", "Counter Display", "Stock Cabinet", "Home Entry", "Trader Entry", "Home Scope", "Trader Scope" }
                        .Contains(transform.name))
                    .Select(transform =>
                    {
                        var renderers = transform.GetComponentsInChildren<Renderer>(true);
                        var colliders = transform.GetComponentsInChildren<Collider>(true);
                        var serialized = transform.GetComponents<Component>().Where(component => component != null).Select(component =>
                        {
                            var so = new SerializedObject(component);
                            var properties = new System.Collections.Generic.List<object>();
                            var property = so.GetIterator();
                            while (property.NextVisible(true))
                            {
                                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue != null)
                                    properties.Add(new { name = property.propertyPath, value = property.objectReferenceValue.name, type = property.objectReferenceValue.GetType().FullName });
                            }
                            return new { type = component.GetType().FullName, references = properties };
                        }).ToArray();
                        var rendererBounds = renderers.Where(renderer => renderer.enabled).Select(renderer => renderer.bounds).ToArray();
                        var totalBounds = rendererBounds.Length == 0 ? (Bounds?)null : rendererBounds.Aggregate((a, b) => { a.Encapsulate(b); return a; });
                        return new
                        {
                            name = transform.name,
                            hierarchy = GetPath(transform),
                            position = V3(transform.position),
                            localPosition = V3(transform.localPosition),
                            rotation = V3(transform.eulerAngles),
                            scale = V3(transform.lossyScale),
                            renderers = renderers.Length,
                            rendererBounds = totalBounds.HasValue ? new { center = V3(totalBounds.Value.center), size = V3(totalBounds.Value.size) } : null,
                            colliderBounds = colliders.Select(collider => new { name = collider.name, type = collider.GetType().Name, center = V3(collider.bounds.center), size = V3(collider.bounds.size), enabled = collider.enabled }).ToArray(),
                            materials = renderers.SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null).Select(material => material.name).Distinct().ToArray(),
                            components = serialized
                        };
                    }).ToArray();
                var roots = scene.GetRootGameObjects().Select(root => new
                {
                    name = root.name,
                    components = root.GetComponents<Component>().Where(component => component != null)
                        .Select(component => component.GetType().FullName).ToArray(),
                }).ToArray();
                return new { path, dirty = scene.isDirty, scopes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TrashHunter.SearchSceneScope>(true)).Count(), targets, roots };
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }).ToArray();
        return JsonConvert.SerializeObject(result, Formatting.Indented);
    }

    private static string GetPath(Transform transform)
    {
        return transform.parent == null ? transform.name : GetPath(transform.parent) + "/" + transform.name;
    }

    private static object V3(Vector3 value) => new { x = value.x, y = value.y, z = value.z };
}