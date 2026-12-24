using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorFD140Workbench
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
            var environment = roots.Single(root => root.name == "Environment").transform;
            var bay = environment.Find("Work bay");
            var bench = bay.Find("HomeWorkbench").gameObject;
            var footprint = environment.Find("Bench").GetComponent<BoxCollider>();
            var display = environment.Find("Workbench Display");
            var light = display.Find("Workbench Light").gameObject;
            var notice = bay.Find("Workbench notice")?.GetComponent<TextMesh>() ?? CreateNotice(bay);
            var paper = notice.transform.GetChild(0);
            paper.name = "Workbench notice paper";
            paper.localPosition = new Vector3(0, -.024f, .006f);
            paper.localScale = new Vector3(.63f, .29f, .005f);
            notice.characterSize = .022f;
            notice.color = new Color(.075f, .055f, .04f);
            var session = roots.SelectMany(root => root.GetComponentsInChildren<SettlementSession>(true)).Single();
            var bindings = new SerializedObject(session);
            var furniture = bindings.FindProperty("workbenchFurniture");
            var pieces = new[] { bench, light };
            furniture.arraySize = pieces.Length;
            for (int i = 0; i < pieces.Length; i++)
            {
                furniture.GetArrayElementAtIndex(i).objectReferenceValue = pieces[i];
                pieces[i].SetActive(false);
            }
            footprint.gameObject.SetActive(true);
            footprint.isTrigger = true;
            bindings.FindProperty("workbenchFootprint").objectReferenceValue = footprint;
            bindings.FindProperty("workbenchNotice").objectReferenceValue = notice;
            bindings.ApplyModifiedPropertiesWithoutUndo();
            notice.gameObject.SetActive(true);

            var layout = roots.SelectMany(root => root.GetComponentsInChildren<HomePlacement>(true)).Single();
            var placement = new SerializedObject(layout);
            placement.FindProperty("workbenchFootprint").objectReferenceValue = footprint;
            placement.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { Scene = Home, Notice = notice.name, Furniture = pieces.Select(piece => piece.name).ToArray() };
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static TextMesh CreateNotice(Transform bay)
    {
        var notice = new GameObject("Workbench notice");
        notice.transform.SetParent(bay, false);
        notice.transform.localPosition = new Vector3(0, 1.52f, .995f);
        notice.transform.localRotation = Quaternion.Euler(0, 0, -2f);

        var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paper.transform.SetParent(notice.transform, false);
        paper.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/TrashHunter/Content/Search/Materials/Ivory.mat");

        var fixture = new SerializedObject(notice.AddComponent<HomeFixture>());
        var kind = fixture.FindProperty("kind");
        kind.enumValueIndex = Array.IndexOf(kind.enumNames, "WorkbenchOffer");
        fixture.ApplyModifiedPropertiesWithoutUndo();

        var lettering = notice.AddComponent<TextMesh>();
        lettering.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        notice.GetComponent<MeshRenderer>().sharedMaterial = lettering.font.material;
        lettering.anchor = TextAnchor.MiddleCenter;
        lettering.alignment = TextAlignment.Center;
        lettering.fontSize = 48;
        return lettering;
    }
}
