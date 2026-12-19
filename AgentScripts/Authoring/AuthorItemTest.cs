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

// Regenerate the Editor-only test layout from the real search inventories.
public static class AuthorItemTest
{
    private const string Scenes = "Assets/TrashHunter/Scenes/";
    private const string Destination = Scenes + "ItemTest.unity";

    public static object Install()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        if (EditorApplication.isPlayingOrWillChangePlaymode || setup.Any(s => string.IsNullOrEmpty(s.path)) ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s => s.isDirty))
            throw new InvalidOperationException("Use Edit Mode with saved scenes.");
        try
        {
            var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var yard = EditorSceneManager.OpenScene(Scenes + "ContainerSearch.unity", OpenSceneMode.Additive);
            var workshop = EditorSceneManager.OpenScene(Scenes + "SecondYard.unity", OpenSceneMode.Additive);
            var residential = EditorSceneManager.OpenScene(Scenes + "ResidentialYard.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(test);
            var sources = Items(yard).Concat(Items(workshop)).Concat(Items(residential)).GroupBy(item => item.Id)
                .ToDictionary(group => group.Key, group => group.First());
            var keys = JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text)["items"]
                .Select(entry => (string)entry["id"]).Where(id => !id.StartsWith("supply-", StringComparison.Ordinal)).ToList();
            if (!sources.Keys.ToHashSet().SetEquals(keys))
                throw new InvalidOperationException("Missing model: " + string.Join(", ", keys.Except(sources.Keys)));
            keys.Remove("fridge-a");
            keys.Remove("oven-a");
            keys.Remove("washer-a");
            keys.Remove("generator-a");
            keys.Remove("vintage-crt-a");
            var tools = new[] { "gas-can-a", "lighter-a", "fire-extinguisher-a" };
            keys.RemoveAll(tools.Contains);
            keys.InsertRange(3, tools);

            int firstCount = HideLoot(yard), secondCount = HideLoot(workshop), residentialCount = HideLoot(residential);
            // Work in the temporary, already saved scenes. Move complete instances
            // (including scene-only colliders and scripts) and discard the source copies.
            var scope = Object.Instantiate(Root(yard, "Search Scope"));
            scope.name = "Search Scope";
            Object.Instantiate(Root(yard, "EventSystem")).name = "EventSystem";
            Object.Instantiate(Root(yard, "Lighting")).name = "Lighting";
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.61f, .66f, .66f);
            var session = new SerializedObject(scope.GetComponent<SearchSession>());
            var spawn = new GameObject("Player entry").transform;
            spawn.SetPositionAndRotation(new Vector3(0, .05f, -1.65f), Quaternion.Euler(24, 0, 0));
            session.FindProperty("yardEntry").objectReferenceValue = spawn;
            var unused = new GameObject("Unused yard interactions");
            unused.transform.position = Vector3.one * -100;
            unused.SetActive(false);
            foreach (var field in new[] { "outside", "inside", "exit" })
                session.FindProperty(field).objectReferenceValue = unused.transform;
            session.FindProperty("starterBag").objectReferenceValue = unused.AddComponent<BoxCollider>();
            var depth = 3 * ((keys.Count + 8) / 9) + 10;
            var center = new Vector3(0, -.1f, depth / 2f - 8);
            var floor = Box("Asphalt", "Asphalt", center, new Vector3(20, .2f, depth));
            session.FindProperty("containerFloor").objectReferenceValue = floor;
            foreach (var side in new[] { -1, 1 })
            {
                Box("Boundary", "Concrete", center + new Vector3(side * 9.9f, .8f, 0), new Vector3(.2f, 1.6f, depth));
                Box("Boundary", "Concrete", center + new Vector3(0, .8f, side * (depth / 2f - .1f)), new Vector3(20, 1.6f, .2f));
            }

            var items = session.FindProperty("items");
            items.arraySize = keys.Count;
            Transform row = null;
            for (int i = 0; i < keys.Count; i++)
            {
                int col = i % 9;
                float z = i / 9 * 3;
                if (col == 0)
                {
                    row = new GameObject($"Row {i / 9 + 1:00}").transform;
                    var width = Mathf.Min(9, keys.Count - i) * 1.25f;
                    var x = (width - 11.25f) / 2;
                    Box("Worktop", "Weathered_Timber", new Vector3(x, .79f, z), new Vector3(width, .1f, 1.1f), row);
                    for (float dx = .28f; dx < width; dx += (width - .56f) / 2)
                        Box("Support", "Dark_Metal", new Vector3(-5.625f + dx, .37f, z), new Vector3(.16f, .74f, .91f), row);
                }
                var source = sources[keys[i]];
                var model = source.gameObject;
                model.transform.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(model, test);
                model.name = keys[i];
                model.transform.SetParent(row, false);
                model.SetActive(true);
                var item = source;
                var data = new SerializedObject(item);
                foreach (var field in new[] { "alternatePose", "thirdPose" })
                    data.FindProperty(field).objectReferenceValue = null;
                data.FindProperty("packageContents").ClearArray();
                data.ApplyModifiedPropertiesWithoutUndo();
                var box = model.GetComponent<BoxCollider>();
                var flat = box.size.z < .06f && box.size.y > 2 * box.size.z;
                var rotation = flat ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
                var height = flat ? box.size.z : box.size.y;
                var centerPoint = new Vector3((col - 4) * 1.25f, .846f + height * .5f, z);
                model.transform.SetPositionAndRotation(centerPoint - rotation * box.center, rotation);
                if (PrefabUtility.IsPartOfPrefabInstance(model))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(model);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                }
                items.GetArrayElementAtIndex(i).objectReferenceValue = item;
            }
            PlaceAppliance(test, items, "Fridge", "fridge-a", 6.8f);
            PlaceAppliance(test, items, "Oven", "oven-a", 8.1f);
            PlaceAppliance(test, items, "Washer", "washer-a", 9.2f);
            PlaceAppliance(test, items, "Generator", "generator-a", -6.8f);
            PlaceAppliance(test, items, "VintageCRT", "vintage-crt-a", -8.1f);
            session.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.CloseScene(residential, true);
            EditorSceneManager.CloseScene(workshop, true);
            EditorSceneManager.CloseScene(yard, true);
            if (test.GetRootGameObjects().Sum(root => root.GetComponentsInChildren<SearchItem>().Length) != sources.Count ||
                !EditorSceneManager.SaveScene(test, Destination))
                throw new InvalidOperationException("Incomplete ItemTest scene.");

            return new { count = sources.Count, firstYard = firstCount, workshop = secondCount, residential = residentialCount };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    private static void PlaceAppliance(Scene test, SerializedProperty items, string model, string id, float x)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            $"Assets/TrashHunter/Content/Models/Items/{model}/Prefabs/{model}.prefab");
        var appliance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, test);
        appliance.name = id;
        var height = appliance.GetComponent<BoxCollider>().size.y;
        appliance.transform.SetPositionAndRotation(new Vector3(x, height * .5f + .006f, 0), Quaternion.Euler(0, 180, 0));
        PrefabUtility.RecordPrefabInstancePropertyModifications(appliance);
        PrefabUtility.RecordPrefabInstancePropertyModifications(appliance.transform);
        items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = appliance.GetComponent<SearchItem>();
    }

    private static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().Single(root => root.name == name);
    private static SearchItem[] Items(Scene scene) => Root(scene, "Search Items").GetComponentsInChildren<SearchItem>(true);

    private static int HideLoot(Scene scene)
    {
        var session = new SerializedObject(Root(scene, "Search Scope").GetComponent<SearchSession>());
        var bag = (Collider)session.FindProperty("starterBag").objectReferenceValue;
        var items = Items(scene);
        if (items.Length != session.FindProperty("items").arraySize)
            throw new InvalidOperationException("Unexpected search item count.");
        foreach (var view in items.Select(item => item.gameObject).Append(bag.gameObject))
        {
            if (!view.activeSelf) continue;
            view.SetActive(false);
            if (PrefabUtility.IsPartOfPrefabInstance(view))
                PrefabUtility.RecordPrefabInstancePropertyModifications(view);
            EditorSceneManager.MarkSceneDirty(scene);
        }
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Failed to save " + scene.path);
        return items.Length;
    }

    private static BoxCollider Box(string name, string material, Vector3 position, Vector3 size, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            $"Assets/TrashHunter/Content/Search/Materials/{material}.mat");
        return go.GetComponent<BoxCollider>();
    }
}
