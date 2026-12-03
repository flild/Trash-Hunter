using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorI490
{
    const string Scenes = "Assets/TrashHunter/Scenes/";
    const string Content = "Assets/TrashHunter/Content/Search/";
    const string PrefabPath = Content + "Prefabs/YardExitFence.prefab";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i =>
            SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)))
            throw new InvalidOperationException("Save any open scenes before authoring.");
        var metal = AssetDatabase.LoadAssetAtPath<Material>(Content + "Materials/Dark_Metal.mat");
        var paint = AssetDatabase.LoadAssetAtPath<Material>(Content + "Materials/Safety_Paint.mat");
        if (!metal || !paint || AssetDatabase.LoadMainAssetAtPath(PrefabPath))
            throw new InvalidOperationException("Expected project materials and a new prefab path.");

        var root = new GameObject("Yard Exit Fence");
        GameObject prefab;
        try
        {
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.72f, 0);
            collider.size = new Vector3(3.12f, 1.44f, 0.12f);
            for (var side = -1; side <= 1; side += 2)
                Part(root.transform, "Fence post", new Vector3(side * 1.50f, 0.75f, 0),
                    new Vector3(0.12f, 1.50f, 0.12f), metal);
            foreach (var height in new[] { 0.28f, 1.12f, 1.38f })
                Part(root.transform, "Fence rail", new Vector3(0, height, 0),
                    new Vector3(2.94f, 0.07f, 0.08f), metal);
            for (var index = -7; index <= 7; index++)
                Part(root.transform, "Fence bar", new Vector3(index * 0.19f, 0.75f, 0),
                    new Vector3(0.032f, 1.33f, 0.032f), metal);
            foreach (var x in new[] { -0.51f, 0.51f })
                Part(root.transform, "Climb marking", new Vector3(x, 1.38f, 0.045f),
                    new Vector3(0.30f, 0.068f, 0.016f), paint);
            prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (!prefab)
                throw new InvalidOperationException("Fence prefab was not saved.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        try
        {
            var first = InstallIn("ContainerSearch", false, prefab);
            var second = InstallIn("SecondYard", true, prefab);
            return new { first, second, PrefabPath };
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }

    static object InstallIn(string sceneName, bool workshop, GameObject prefab)
    {
        var scene = EditorSceneManager.OpenScene(Scenes + sceneName + ".unity");
        var points = scene.GetRootGameObjects().Single(r => r.name == "Interaction Points");
        var exit = points.transform.Find("Yard Exit");
        if (!exit || exit.Find(prefab.name))
            throw new InvalidOperationException("Expected an unmodified exit marker in " + sceneName);
        if (workshop)
            exit.position += Vector3.forward * 0.36f;
        var fence = (GameObject)PrefabUtility.InstantiatePrefab(prefab, exit);
        fence.transform.localPosition = new Vector3(0, 0, -0.65f);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save " + sceneName);
        return new { sceneName, exit = exit.position.ToString(), fence = fence.transform.position.ToString() };
    }

    static void Part(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
    }
}