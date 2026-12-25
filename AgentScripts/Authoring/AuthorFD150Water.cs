using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorFD150Water
{
    private const string Home = "Assets/TrashHunter/Scenes/Home.unity";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(Home).isLoaded)
            throw new InvalidOperationException("Close Home in Edit Mode before authoring.");

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(Home, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var roots = scene.GetRootGameObjects();
            var wash = roots.Single(root => root.name == "Environment").transform.Find("Wash alcove");
            var assembly = wash.Find("Water supply");
            if (assembly == null) assembly = BuildWaterSupply(wash);
            ConfigureHose(assembly);
            var session = roots.SelectMany(root => root.GetComponentsInChildren<SettlementSession>(true)).Single();
            var binding = new SerializedObject(session);
            binding.FindProperty("homeWater").objectReferenceValue = assembly.GetComponent<HomeWater>();
            binding.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { Scene = Home, Fixture = assembly.name };
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static Transform BuildWaterSupply(Transform wash)
    {
        var root = Child(wash, "Water supply", Vector3.zero);
        var handle = wash.Find("Tap handle");
        var iron = handle.GetComponent<Renderer>().sharedMaterial;
        var ivory = AssetDatabase.LoadAssetAtPath<Material>("Assets/TrashHunter/Content/Search/Materials/Ivory.mat");
        var valve = Child(root, "Valve pivot", handle.localPosition);
        handle.SetParent(valve, true);
        Piece(valve, "Valve grip", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.045f, .013f, .045f), iron);
        var inlet = Child(root, "Hose inlet", new Vector3(.29f, 1.058f, .10f));
        var coupling = Piece(root, "Loose union", PrimitiveType.Cylinder, inlet.localPosition,
            new Vector3(.062f, .018f, .062f), iron);
        Target(root, "Water tap", "Tap", new Vector3(.29f, 1.153f, .188f), new Vector3(.22f, .21f, .29f));

        var dock = Child(root, "Hose dock pose", new Vector3(.67f, 1.09f, .08f));
        dock.localRotation = Quaternion.Euler(90, 0, 0);
        Piece(root, "Hose hanger", PrimitiveType.Cube, new Vector3(.67f, 1.15f, .24f),
            new Vector3(.087f, .056f, .29f), iron);
        Target(root, "Hose dock", "HoseDock", dock.localPosition, new Vector3(.18f, .28f, .18f));

        var nozzle = Child(root, "Hose nozzle", dock.localPosition);
        nozzle.localRotation = dock.localRotation;
        var body = Piece(nozzle, "Grip", PrimitiveType.Cylinder, Vector3.zero,
            new Vector3(.058f, .065f, .058f), iron);
        body.localRotation = Quaternion.Euler(90, 0, 0);
        var tip = Piece(nozzle, "Tip collar", PrimitiveType.Cylinder, new Vector3(0, 0, .068f),
            new Vector3(.071f, .018f, .071f), ivory);
        tip.localRotation = body.localRotation;

        var hose = Child(root, "Hose line", Vector3.zero).gameObject.AddComponent<LineRenderer>();
        hose.generateLightingData = true;
        hose.widthMultiplier = .033f;
        hose.numCapVertices = 4;

        var serialized = new SerializedObject(root.gameObject.AddComponent<HomeWater>());
        serialized.FindProperty("valve").objectReferenceValue = valve;
        serialized.FindProperty("coupling").objectReferenceValue = coupling;
        serialized.FindProperty("inlet").objectReferenceValue = inlet;
        serialized.FindProperty("dock").objectReferenceValue = dock;
        serialized.FindProperty("nozzle").objectReferenceValue = nozzle;
        serialized.FindProperty("hose").objectReferenceValue = hose;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    private static void ConfigureHose(Transform root)
    {
        var guide = root.Find("Hose guide") ?? Child(root, "Hose guide", new Vector3(.64f, 1.014f, .084f));
        var inlet = root.Find("Hose inlet");
        var nozzle = root.Find("Hose nozzle");
        var hose = root.Find("Hose line").GetComponent<LineRenderer>();
        var rubber = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/TrashHunter/Content/Models/Items/PowerDrill/UnityMaterials/Grip Rubber.mat");
        hose.sharedMaterial = rubber;
        root.Find("Valve pivot/Valve grip").GetComponent<Renderer>().sharedMaterial = rubber;
        nozzle.Find("Grip").GetComponent<Renderer>().sharedMaterial = rubber;

        var path = new Vector3[60];
        path[0] = inlet.position;
        path[1] = guide.position;
        for (int i = 2; i < path.Length - 1; i++)
        {
            var t = (i - 2) / (float)(path.Length - 4);
            var angle = Mathf.PI * (.72f + 3.80f * t);
            path[i] = root.TransformPoint(.80f + .153f * Mathf.Cos(angle), .78f + .235f * Mathf.Sin(angle), .075f - .09f * t);
        }
        path[^1] = nozzle.TransformPoint(0, 0, -.076f);
        hose.positionCount = path.Length;
        hose.SetPositions(path);

        var serialized = new SerializedObject(root.GetComponent<HomeWater>());
        serialized.FindProperty("guide").objectReferenceValue = guide;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Target(Transform parent, string name, string kind, Vector3 position, Vector3 size)
    {
        var target = Child(parent, name, position).gameObject;
        target.AddComponent<BoxCollider>().size = size;
        var fixture = new SerializedObject(target.AddComponent<HomeFixture>());
        var property = fixture.FindProperty("kind");
        property.enumValueIndex = Array.IndexOf(property.enumNames, kind);
        fixture.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform Piece(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 size, Material material)
    {
        var item = GameObject.CreatePrimitive(shape);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = size;
        item.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(item.GetComponent<Collider>());
        return item.transform;
    }

    private static Transform Child(Transform parent, string name, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }
}
