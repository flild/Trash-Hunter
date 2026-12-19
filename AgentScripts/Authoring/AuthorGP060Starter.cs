using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorGP060Starter
{
    private const string Source = "Assets/TrashHunter/Scenes/ContainerSearch.unity";
    private const string Destination = "Assets/TrashHunter/Scenes/StarterYard.unity";

    public static string Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) != null)
            throw new InvalidOperationException("Create requires Edit Mode and a new scene path.");
        var source = SceneManager.GetSceneByPath(Source);
        if (source.isLoaded && source.isDirty) throw new InvalidOperationException("Save the source scene before copying it.");
        var previous = SceneManager.GetActiveScene();
        if (!AssetDatabase.CopyAsset(Source, Destination)) throw new InvalidOperationException("Cannot copy search scene.");
        var scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var environment = scene.GetRootGameObjects().Single(r => r.name == "Environment").transform;
            var scale = new Vector3(.62f, .82f, .65f);
            var container = environment.Find("Roll-off Container");
            container.name = "Small dumpster";
            container.localScale = scale;
            environment.Find("Fixed Scrap").localScale = scale;
            environment.Find("Service Yard").name = "Starter alley";

            var session = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SearchSession>(true)).Single();
            var properties = new SerializedObject(session);
            var inside = (Transform)properties.FindProperty("inside").objectReferenceValue;
            inside.position = Vector3.Scale(inside.position, scale);
            var floor = (BoxCollider)properties.FindProperty("containerFloor").objectReferenceValue;
            Physics.SyncTransforms();
            var tin = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SearchItem>(true)).Single(i => i.Id == "tin-a");
            var food = UnityEngine.Object.Instantiate(tin.gameObject, environment);
            food.name = "Food tin";
            foreach (var behaviour in food.GetComponentsInChildren<MonoBehaviour>(true))
                UnityEngine.Object.DestroyImmediate(behaviour);
            UnityEngine.Object.DestroyImmediate(food.GetComponent<Rigidbody>());
            food.SetActive(true);
            var shape = food.GetComponent<BoxCollider>();
            food.transform.SetPositionAndRotation(new Vector3(-.84f, floor.bounds.max.y + shape.size.y * .5f + .012f, .47f), Quaternion.identity);
            Physics.SyncTransforms();
            properties.FindProperty("starterFood").objectReferenceValue = shape;
            properties.ApplyModifiedPropertiesWithoutUndo();

            var light = scene.GetRootGameObjects().Single(root => root.name == "Lighting").GetComponentInChildren<Light>();
            light.transform.rotation = Quaternion.Euler(35, -65, 0);
            light.color = new Color(.86f, .91f, 1f);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save starter yard.");
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Add(new EditorBuildSettingsScene(Destination, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            return $"Created {Destination}, floor {floor.bounds}, food {shape.bounds}, inside {inside.position}.";
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static object Inspect()
    {
        var existing = SceneManager.GetSceneByPath(Source);
        var scene = existing.isLoaded ? existing : EditorSceneManager.OpenScene(Source, OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SearchSession>(true)).Single();
            var properties = new SerializedObject(session);
            var environment = scene.GetRootGameObjects().Single(r => r.name == "Environment").transform;
            var container = environment.Find("Roll-off Container");
            var scrap = environment.Find("Fixed Scrap");
            var items = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SearchItem>(true));
            return new
            {
                container = new { container.position, container.localScale },
                parts = string.Join("; ", container.Cast<Transform>().Select(t => $"{t.name} {t.position} {t.localScale}")),
                scrap = string.Join("; ", scrap.Cast<Transform>().Select(t => $"{t.name} {t.position} {t.localScale}")),
                markers = string.Join("; ", new[] { "outside", "inside", "yardEntry", "exit" }.Select(name =>
                    $"{name} {((Transform)properties.FindProperty(name).objectReferenceValue)?.position}")),
                food = string.Join("; ", items.Where(i => i.Id == "tin-a").Select(i => $"{i.name} {i.transform.position} {string.Join(",", i.transform.Cast<Transform>().Select(t => t.name))} {i.GetComponent<BoxCollider>().size}")),
                floor = ((BoxCollider)properties.FindProperty("containerFloor").objectReferenceValue).bounds
            };
        }
        finally
        {
            if (!existing.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
