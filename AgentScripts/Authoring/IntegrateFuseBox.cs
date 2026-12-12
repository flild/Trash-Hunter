using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class IntegrateFuseBox
{
    private const string Asset = "Assets/TrashHunter/Content/Models/Environment/FuseBox";
    private const string Workshop = "Assets/TrashHunter/Scenes/SecondYard.unity";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt).Any(s => s.isDirty))
            throw new InvalidOperationException("Fuse box authoring requires clean scenes in Edit Mode.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Asset}/Export/FuseBox.fbx");
        var steel = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Asset}/Textures/Steel.png");
        if (!source || !steel)
            throw new InvalidOperationException("Import the fuse box FBX and steel texture first.");

        var materials = new[]
        {
            Finish("Steel", Color.white, steel),
            Finish("Bakelite", new Color32(49, 53, 57, 255)),
            Finish("Ceramic", new Color32(211, 198, 164, 255)),
            Finish("Ochre", new Color32(233, 172, 57, 255)),
            Finish("Oxide", new Color32(145, 83, 52, 255))
        }.ToDictionary(m => m.name);

        var original = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(Workshop, OpenSceneMode.Single);
            var box = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<WorkshopFuseBox>(true))
                .SingleOrDefault();
            if (!box)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                instance.name = "Workshop Fuse Box 27";
                box = instance.AddComponent<WorkshopFuseBox>();
            }
            // Back face at X = 4.800, flush with Workshop wall.
            box.transform.SetPositionAndRotation(new Vector3(4.710f, 1.030f, -2.500f), Quaternion.Euler(0, -90, 0));
            foreach (var part in box.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterials = part.sharedMaterials.Select(m => materials[m.name]).ToArray();

            var lid = box.transform.Find("Lid");
            var data = new SerializedObject(box);
            data.FindProperty("lid").objectReferenceValue = lid;
            data.ApplyModifiedPropertiesWithoutUndo();
            if (!box.TryGetComponent<BoxCollider>(out var bodyShape))
                bodyShape = box.gameObject.AddComponent<BoxCollider>();
            bodyShape.center = new Vector3(0, .32f, 0);
            bodyShape.size = new Vector3(.48f, .64f, .18f);
            if (!lid.TryGetComponent<BoxCollider>(out var shape))
                shape = lid.gameObject.AddComponent<BoxCollider>();
            var mesh = lid.GetComponent<MeshFilter>().sharedMesh.bounds;
            shape.center = mesh.center;
            shape.size = mesh.size;
            Physics.SyncTransforms();
            if (Vector3.Distance(shape.bounds.size, new Vector3(.055f, .56f, .42f)) > .001f ||
                Mathf.Abs(bodyShape.bounds.max.x - 4.8f) > .001f)
                throw new InvalidOperationException("Unexpected workshop box scale or orientation.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save SecondYard.");
            return new { body = bodyShape.bounds.ToString("F3"), lid = shape.bounds.ToString("F3") };
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(original);
        }
    }

    private static Material Finish(string name, Color tint, Texture texture = null)
    {
        var path = $"{Asset}/Materials/FuseBox{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", .22f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }
}
