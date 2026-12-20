using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorGP120Appliances
{
    private const string ScenePath = "Assets/TrashHunter/Scenes/Home.unity";
    private const string Items = "Assets/TrashHunter/Content/Models/Items/";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
            throw new InvalidOperationException("Close Home in Edit Mode before authoring.");
        var active = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var environment = scene.GetRootGameObjects().Single(root => root.name == "Environment").transform;
            var zone = environment.Find("Living Area");
            var kitchen = zone.Find("Kitchenette");
            var desk = zone.Find("Future Computer Desk");
            Add(kitchen, "Kettle", "electric-kettle-a", "ElectricKettle", new Vector3(-.69f, .945f, 0));
            Add(kitchen, "Mug", "ceramic-mug-a", "CeramicMug", new Vector3(-.23f, .945f, -.06f));
            Add(desk, "Lamp", "desk-lamp-a", "DeskLamp", new Vector3(.43f, .7925f, .02f));
            Add(desk, "Fan", "desk-fan-a", "DeskFan", new Vector3(-.44f, .7925f, .02f));
            Add(desk, "Clock", "alarm-clock-a", "AlarmClock", new Vector3(0, .7925f, -.04f));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { stations = zone.GetComponentsInChildren<HomeAppliance>().Length, saved = true };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    private static void Add(Transform parent, string name, string key, string folder, Vector3 position)
    {
        var path = Items + folder + "/Prefabs/" + folder + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new InvalidOperationException("Missing " + path);
        var anchor = parent.Find(name + " station");
        if (anchor == null)
        {
            anchor = new GameObject(name + " station").transform;
            anchor.SetParent(parent, false);
            anchor.gameObject.AddComponent<HomeAppliance>();
        }
        anchor.SetLocalPositionAndRotation(position, Quaternion.Euler(0, 180, 0));
        var serialized = new SerializedObject(anchor.GetComponent<HomeAppliance>());
        serialized.FindProperty("key").stringValue = key;
        serialized.FindProperty("prefab").objectReferenceValue = prefab;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
