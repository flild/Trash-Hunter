using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorGP050Cargo
{
    private const string Root = "Assets/TrashHunter";
    private static readonly (string Id, string Model)[] Appliances =
    {
        ("fridge-a", "Fridge"), ("oven-a", "Oven"), ("washer-a", "Washer"),
        ("generator-a", "Generator"), ("vintage-crt-a", "VintageCRT")
    };

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Bind cargo displays in Edit Mode with saved scenes.");
        var prefabs = Appliances.ToDictionary(item => item.Id, item => AssetDatabase.LoadAssetAtPath<GameObject>(
            $"{Root}/Content/Models/Items/{item.Model}/Prefabs/{item.Model}.prefab"));
        if (prefabs.Values.Any(prefab => prefab == null))
            throw new InvalidOperationException("Missing appliance prefab.");
        Edit<Workbench>("Home", "stockModels");
        Edit<CounterDisplay>("Trader", "models");
        return new { models = prefabs.Keys, scenes = new[] { "Home", "Trader" } };

        void Edit<T>(string name, string field) where T : Component
        {
            var path = $"{Root}/Scenes/{name}.unity";
            var original = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(path);
            var opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var station = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
                var data = new SerializedObject(station);
                var models = data.FindProperty(field);
                foreach (var (id, _) in Appliances)
                {
                    var entry = Enumerable.Range(0, models.arraySize).Select(models.GetArrayElementAtIndex)
                        .SingleOrDefault(item => item.FindPropertyRelative("key").stringValue == id);
                    if (entry != null) continue;
                    var view = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[id], scene);
                    view.name = id;
                    view.transform.SetParent(station.transform, false);
                    view.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 160f, 0f));
                    view.transform.localScale = Vector3.one;
                    view.SetActive(true);
                    var bounds = BoundsOf(view);
                    // The station uses a framed tabletop preview; fit the existing full-size mesh uniformly.
                    var size = bounds.size;
                    var scale = Mathf.Min(.66f / size.x, .58f / size.y, .48f / size.z, 1f);
                    view.transform.localScale = Vector3.one * scale;
                    bounds = BoundsOf(view);
                    view.transform.position += new Vector3(station.transform.position.x - bounds.center.x,
                        station.transform.position.y - bounds.min.y, station.transform.position.z - bounds.center.z);
                    foreach (var body in view.GetComponentsInChildren<Rigidbody>(true))
                    {
                        body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                        body.isKinematic = true;
                        body.detectCollisions = false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
                    }
                    foreach (var collider in view.GetComponentsInChildren<Collider>(true))
                    {
                        collider.enabled = false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                    }
                    view.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(view);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
                    entry = models.GetArrayElementAtIndex(models.arraySize++);
                    entry.FindPropertyRelative("key").stringValue = id;
                    entry.FindPropertyRelative("view").objectReferenceValue = view;
                    if (entry.FindPropertyRelative("lampShell") is { } shell) shell.arraySize = 0;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Could not save {name}.");
            }
            finally
            {
                if (original.isLoaded) SceneManager.SetActiveScene(original);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    private static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<MeshRenderer>(true).Where(renderer => renderer.gameObject.activeInHierarchy).ToArray();
        if (renderers.Length == 0) throw new InvalidOperationException($"No visible meshes for {model.name}.");
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
}
