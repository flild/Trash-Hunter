using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorGP130Home
{
    private const string Scenes = "Assets/TrashHunter/Scenes/";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(Scenes + "Home.unity").isLoaded)
            throw new InvalidOperationException("Close Home in Edit Mode before authoring.");
        var active = SceneManager.GetActiveScene();
        var home = EditorSceneManager.OpenScene(Scenes + "Home.unity", OpenSceneMode.Additive);
        try
        {
            var environment = home.GetRootGameObjects().Single(root => root.name == "Environment").transform;
            if (environment.GetComponent<HomePlacement>() is { } existing)
            {
                Object.DestroyImmediate(existing);
                foreach (var name in new[] { "Placement templates", "Home section 1", "Home section 2" })
                    if (environment.Find(name) is { } authored) Object.DestroyImmediate(authored.gameObject);
            }
            var shell = environment.Find("Room Shell");
            var zone = environment.Find("Living Area");
            var placement = environment.gameObject.AddComponent<HomePlacement>();
            var data = new SerializedObject(placement);
            var sources = data.FindProperty("sources");
            var sourceRoot = Group(environment, "Placement templates", Vector3.zero);
            sourceRoot.gameObject.SetActive(false);
            var keys = new HashSet<string>();
            foreach (var appliance in zone.GetComponentsInChildren<HomeAppliance>())
            {
                var serialized = new SerializedObject(appliance);
                AddSource(serialized.FindProperty("key").stringValue,
                    (GameObject)serialized.FindProperty("prefab").objectReferenceValue);
            }
            foreach (var name in new[] { "ContainerSearch", "SecondYard", "ResidentialYard", "StarterYard" })
            {
                var path = Scenes + name + ".unity";
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    foreach (var item in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)))
                    {
                        if (keys.Contains(item.Id) || item.GetComponent<BoxCollider>() == null) continue;
                        var prefab = PrefabUtility.GetCorrespondingObjectFromSource(item.gameObject);
                        if (prefab != null && AssetDatabase.GetAssetPath(prefab).Contains("/Items/") &&
                            AssetDatabase.GetAssetPath(prefab).EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                        {
                            var box = item.GetComponent<BoxCollider>();
                            AddSource(item.Id, prefab, item.transform.lossyScale, box.center, box.size);
                            continue;
                        }
                        var clone = Object.Instantiate(item.gameObject, sourceRoot, false);
                        clone.name = item.Id;
                        clone.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                        clone.transform.localScale = item.transform.lossyScale;
                        clone.SetActive(true);
                        foreach (var behaviour in clone.GetComponentsInChildren<MonoBehaviour>(true))
                            if (behaviour is not LootVisualState and not ItemBrandMount and not DeskLamp) Object.DestroyImmediate(behaviour);
                        foreach (var body in clone.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
                        foreach (var collider in clone.GetComponentsInChildren<Collider>(true))
                            if (collider != clone.GetComponent<BoxCollider>()) Object.DestroyImmediate(collider);
                        clone.GetComponent<BoxCollider>().enabled = true;
                        clone.GetComponent<BoxCollider>().isTrigger = false;
                        foreach (var light in clone.GetComponentsInChildren<Light>(true)) light.enabled = false;
                        AddSource(item.Id, clone);
                    }
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }

            var surfaces = new List<Collider> { shell.Find("Floor").GetComponent<Collider>(),
                zone.Find("Kitchenette/Countertop").GetComponent<Collider>(),
                zone.Find("Future Computer Desk/Desk Top").GetComponent<Collider>() };
            var shelf = zone.Find("Display Shelving");
            surfaces.AddRange(shelf.Cast<Transform>().Where(child => child.name == "Shelf").Select(child => child.GetComponent<Collider>()));
            var sections = new List<GameObject>();
            var barriers = new List<GameObject> { shell.Find("Front Wall").gameObject };
            var lights = new List<Light>();
            var floor = shell.Find("Floor");
            var wall = shell.Find("Front Wall");
            var ceiling = shell.Find("Ceiling");
            for (int i = 0; i < 2; i++)
            {
                var z = -7.5f - 5f * i;
                var section = Group(environment, "Home section " + (i + 1), new Vector3(0, 0, z));
                sections.Add(section.gameObject);
                surfaces.Add(Clone(floor, section, "Floor", new Vector3(0, -.15f, 0), new Vector3(8, .3f, 5)).GetComponent<Collider>());
                Clone(ceiling, section, "Ceiling", new Vector3(0, 3.27f, 0), new Vector3(8, .14f, 5));
                Clone(wall, section, "Left Wall", new Vector3(-4, 1.6f, 0), new Vector3(.2f, 3.2f, 5));
                Clone(wall, section, "Right Wall", new Vector3(4, 1.6f, 0), new Vector3(.2f, 3.2f, 5));
                var end = Clone(wall, section, "End Wall", new Vector3(0, 1.6f, -2.5f), new Vector3(8, 3.2f, .2f));
                if (i == 0) barriers.Add(end.gameObject);
                var furniture = Object.Instantiate(i == 0 ? shelf : zone.Find("Future Computer Desk"), section, false);
                furniture.name = i == 0 ? "Additional shelving" : "Additional table";
                furniture.SetLocalPositionAndRotation(new Vector3(3.21f, 0, 0), Quaternion.Euler(0, 90, 0));
                foreach (var appliance in furniture.GetComponentsInChildren<HomeAppliance>(true)) Object.DestroyImmediate(appliance.gameObject);
                surfaces.AddRange(furniture.Cast<Transform>().Where(child => child.name is "Shelf" or "Desk Top").Select(child => child.GetComponent<Collider>()));
                var lamp = Object.Instantiate(zone.Find("Bare Bulb"), section, false);
                lamp.SetLocalPositionAndRotation(new Vector3(0, 2.92f, 0), Quaternion.identity);
                lights.Add(lamp.GetComponent<Light>());
                section.gameObject.SetActive(false);
            }
            SetArray("surfaces", surfaces.Cast<Object>().ToArray());
            SetArray("sections", sections.Cast<Object>().ToArray());
            SetArray("barriers", barriers.Cast<Object>().ToArray());
            SetArray("sectionLights", lights.Cast<Object>().ToArray());
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(home);
            if (!EditorSceneManager.SaveScene(home)) throw new InvalidOperationException("Home save failed.");
            return new { sources = keys.Count, sceneTemplates = sourceRoot.childCount, surfaces = surfaces.Count, sections = sections.Count, saved = true };

            void AddSource(string key, GameObject prefab, Vector3 scale = default, Vector3 center = default, Vector3 size = default)
            {
                if (!keys.Add(key)) return;
                var entry = sources.GetArrayElementAtIndex(sources.arraySize++);
                entry.FindPropertyRelative("key").stringValue = key;
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                entry.FindPropertyRelative("scale").vector3Value = scale;
                entry.FindPropertyRelative("center").vector3Value = center;
                entry.FindPropertyRelative("size").vector3Value = size;
            }
            void SetArray(string property, Object[] objects)
            {
                var array = data.FindProperty(property);
                array.arraySize = objects.Length;
                for (int i = 0; i < objects.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = objects[i];
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(home, true);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    private static Transform Group(Transform parent, string name, Vector3 position)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        return group;
    }

    private static Transform Clone(Transform source, Transform parent, string name, Vector3 position, Vector3 size)
    {
        var clone = Object.Instantiate(source, parent, false);
        clone.name = name;
        clone.SetLocalPositionAndRotation(position, Quaternion.identity);
        clone.localScale = size;
        return clone;
    }
}
