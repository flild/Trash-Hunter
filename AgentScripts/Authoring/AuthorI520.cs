using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorI520
{
    private const string Scenes = "Assets/TrashHunter/Scenes/";

    public static object BindModels()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Model binding requires saved scenes in Edit Mode.");

        var original = SceneManager.GetActiveScene();
        var home = Open("Home", out var closeHome);
        var trader = EditorSceneManager.OpenPreviewScene(Scenes + "Trader.unity");
        var created = new List<GameObject>();
        var saved = false;
        try
        {
            var bench = Find<Workbench>(home);
            var data = new SerializedObject(bench);
            var models = data.FindProperty("stockModels");

            var counter = new SerializedObject(Find<CounterDisplay>(trader)).FindProperty("models");
            var sources = Enumerable.Range(0, counter.arraySize).Select(counter.GetArrayElementAtIndex)
                .ToDictionary(entry => entry.FindPropertyRelative("key").stringValue,
                    entry => (GameObject)entry.FindPropertyRelative("view").objectReferenceValue);
            var catalog = Resources.Load<TextAsset>("LootCatalog");
            var keys = JObject.Parse(catalog.text)["items"]
                .Where(entry => entry.Value<int>("baseValue") > entry.Value<int>("conditionDiscount"))
                .Select(entry => (string)entry["id"])
                .Where(key => key is not ("lamp-intact" or "lamp-cracked" or "lamp-a" or "turntable-rp07"))
                .ToArray();
            foreach (var key in keys)
                if (!sources.TryGetValue(key, out var source) || source.activeSelf ||
                    !source.GetComponentsInChildren<MeshRenderer>(true).Any())
                    throw new InvalidOperationException($"Missing inactive counter model for {key}.");

            var previous = Enumerable.Range(0, models.arraySize).Select(models.GetArrayElementAtIndex)
                .Select(entry => (GameObject)entry.FindPropertyRelative("view").objectReferenceValue).ToArray();
            if (previous.Any(view => view == null || view.transform.parent != bench.transform || !keys.Contains(view.name)))
                throw new InvalidOperationException("Unexpected existing stock model binding.");

            models.arraySize = keys.Length;
            for (var i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                var source = sources[key];
                var copy = GameObjectUtility.DuplicateGameObject(source, recordUndo: false);
                created.Add(copy);
                copy.transform.SetParent(null, false);
                SceneManager.MoveGameObjectToScene(copy, home);
                copy.transform.SetParent(bench.transform, false);
                copy.transform.SetLocalPositionAndRotation(source.transform.localPosition, source.transform.localRotation);
                copy.transform.localScale = source.transform.localScale;
                copy.name = key;
                var entry = models.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("key").stringValue = key;
                entry.FindPropertyRelative("view").objectReferenceValue = copy;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            foreach (var view in previous)
                Object.DestroyImmediate(view);
            if (!EditorSceneManager.SaveScene(home))
                throw new InvalidOperationException("Could not save Home.");
            saved = true;
            return new
            {
                scene = home.path, bound = keys, stockKeys = keys.Length + 4,
                prefabInstances = created.Sum(view => view.GetComponentsInChildren<Transform>(true)
                    .Count(part => PrefabUtility.IsAnyPrefabInstanceRoot(part.gameObject)))
            };
        }
        finally
        {
            if (!saved)
                foreach (var view in created)
                    Object.DestroyImmediate(view);
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
            EditorSceneManager.ClosePreviewScene(trader);
            if (closeHome)
                EditorSceneManager.CloseScene(home, true);
        }
    }

    private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static Scene Open(string name, out bool openedHere)
    {
        var path = Scenes + name + ".unity";
        var scene = SceneManager.GetSceneByPath(path);
        openedHere = !scene.isLoaded;
        return openedHere ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
    }
}
