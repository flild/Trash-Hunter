using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlaceItemBrandMarks
{
    private const string Models = "Assets/TrashHunter/Content/Models/Items/";
    private const string Radio = Models + "Radio/Prefabs/RadioSV17.prefab";
    private const string Marks = Models + "ItemBrandMarks/Export/ItemBrandMarks.fbx";

    public static object Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Exit Play Mode and save open scenes before authoring.");

        var library = AssetDatabase.LoadAssetAtPath<GameObject>(Marks).transform;
        var radio = PrefabUtility.LoadPrefabContents(Radio);
        try
        {
            Mount(radio.transform, new(.006f, .0772f, .022875f), Vector3.forward, Vector3.up, .31f, true, library);
            if (PrefabUtility.SaveAsPrefabAsset(radio, Radio) == null)
                throw new InvalidOperationException("Could not save the radio prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(radio);
        }

        var setup = EditorSceneManager.GetSceneManagerSetup();
        var coverage = new Dictionary<string, string[]>();
        try
        {
            foreach (var name in new[] { "ContainerSearch", "SecondYard", "Home", "Trader" })
            {
                var scene = EditorSceneManager.OpenScene($"Assets/TrashHunter/Scenes/{name}.unity");
                var roots = scene.GetRootGameObjects();
                var mounted = new List<string>();
                foreach (var item in roots.SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)))
                    Place(item.Id, item.gameObject);

                foreach (var bench in roots.SelectMany(root => root.GetComponentsInChildren<Workbench>(true)))
                {
                    var data = new SerializedObject(bench);
                    ReadModels(data.FindProperty("stockModels"));
                    Place("lamp-intact", ReadView(data.FindProperty("intactLamp")));
                    Place("lamp-cracked", ReadView(data.FindProperty("crackedLamp")));
                    Place("lamp-repaired", ReadView(data.FindProperty("repairedLamp")));
                    Place("turntable-rp07", ReadView(data.FindProperty("turntable")));
                }
                foreach (var counter in roots.SelectMany(root => root.GetComponentsInChildren<CounterDisplay>(true)))
                    ReadModels(new SerializedObject(counter).FindProperty("models"));

                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException($"Could not save {name}.");
                coverage.Add(name, mounted.ToArray());

                void Place(string key, GameObject view)
                {
                    if (PlaceForKey(key, view, library))
                        mounted.Add(key);
                }

                void ReadModels(SerializedProperty models)
                {
                    for (var i = 0; i < models.arraySize; i++)
                    {
                        var model = models.GetArrayElementAtIndex(i);
                        Place(model.FindPropertyRelative("key").stringValue, ReadView(model.FindPropertyRelative("view")));
                    }
                }
            }
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
        return coverage;
    }

    private static GameObject ReadView(SerializedProperty property) => (GameObject)property.objectReferenceValue;

    private static bool PlaceForKey(string key, GameObject view, Transform library)
    {
        var root = view.transform;
        switch (key)
        {
            case "motor-a" or "motor-b":
                Mount(root, new(-.062f, 0f, -.1164f), Vector3.back, Vector3.up, 1.73f, false, library);
                return true;
            case "adapter-a" or "adapter-b":
                Mount(root, new(.057f, .0679f, 0f), Vector3.up, Vector3.forward, 1.38f, false, library);
                return true;
            case "pack-a" or "pack-b":
                Mount(root, new(0f, .03f, -.14065f), Vector3.back, Vector3.up, 1.68f, false, library);
                return true;
            case "batch-recorder":
                Mount(root.Find("CassetteRecorder"), new(-.035f, .015f, .058f), Vector3.forward, Vector3.up, .72f, false, library);
                return true;
            case "turntable-rp07":
                Mount(root.Find("RecordPlayerRP07"), new(.00083f, -.00173f, -.00024f),
                    Vector3.down, Vector3.forward, .0119f, true, library, .01f);
                return true;
            case "lamp-a" or "lamp-intact" or "lamp-cracked" or "lamp-repaired":
                var shade = root.GetComponentsInChildren<MeshFilter>(true)
                    .Single(part => part.name.StartsWith("Shade_Enamel", StringComparison.Ordinal)).transform;
                // The imported shade mesh uses centimetre conversion and Blender's local mesh axes.
                Mount(shade, new(.00095f, -.001495f, 0f), Vector3.down, Vector3.forward, .0125f, true, library, .01f);
                return true;
            case "radio-a" or "radio-b" or "radio-c":
                if (root.GetComponentInChildren<ItemBrandMount>(true) == null)
                    throw new InvalidOperationException($"Missing radio prefab mount in {view.name}.");
                return true;
            default:
                return false;
        }
    }

    private static void Mount(Transform parent, Vector3 center, Vector3 normal, Vector3 up, float scale,
        bool plate, Transform library, float depthUnits = 1f)
    {
        if (parent == null)
            throw new InvalidOperationException("Brand mount body is missing.");
        var mount = parent.Find("Brand mount");
        if (mount == null)
        {
            mount = new GameObject("Brand mount").transform;
            mount.SetParent(parent, false);
            mount.gameObject.AddComponent<ItemBrandMount>();
        }
        mount.SetLocalPositionAndRotation(center, Quaternion.LookRotation(-up, normal));
        mount.localScale = new Vector3(scale, (plate ? .85f : .17f) * depthUnits, scale);
        var data = new SerializedObject(mount.GetComponent<ItemBrandMount>());
        data.FindProperty("library").objectReferenceValue = library;
        data.FindProperty("usePlate").boolValue = plate;
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(mount);
    }
}