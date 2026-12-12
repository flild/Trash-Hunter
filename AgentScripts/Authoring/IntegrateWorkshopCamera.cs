using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class IntegrateWorkshopCamera
{
    private const string Asset = "Assets/TrashHunter/Content/Models/Environment/WorkshopCamera";
    private const string Workshop = "Assets/TrashHunter/Scenes/SecondYard.unity";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt).Any(s => s.isDirty))
            throw new InvalidOperationException("Camera authoring requires clean scenes in Edit Mode.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Asset}/Export/WorkshopCamera.fbx");
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Asset}/Textures/CCTV_A_Texture.png");
        if (!source || !map)
            throw new InvalidOperationException("Missing CCTV model or texture.");
        var materials = new[]
        {
            Finish("WeatheredIvory", new Color32(221, 212, 188, 255), map),
            Finish("BracketSteel", new Color32(92, 97, 96, 255)),
            Finish("GlassDeposit", new Color32(109, 91, 68, 255))
        }.ToDictionary(m => m.name);

        var original = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(Workshop, OpenSceneMode.Single);
            var instance = scene.GetRootGameObjects().SingleOrDefault(o => o.name == "Workshop Camera");
            if (!instance)
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                instance.name = "Workshop Camera";
            }
            instance.transform.SetPositionAndRotation(new Vector3(4.8f, 2.55f, -2.5f), Quaternion.Euler(0, -90, 0));
            foreach (var part in instance.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterials = part.sharedMaterials.Select(m => materials[m.name]).ToArray();

            var mount = instance.GetComponents<BoxCollider>();
            var plate = mount.Length > 0 ? mount[0] : instance.AddComponent<BoxCollider>();
            plate.center = new Vector3(0, -.095f, .014f);
            plate.size = new Vector3(.166f, .238f, .028f);
            var arm = mount.Length > 1 ? mount[1] : instance.AddComponent<BoxCollider>();
            arm.center = new Vector3(0, -.075f, .213f);
            arm.size = new Vector3(.08f, .11f, .37f);

            var head = instance.transform.Find("Head").gameObject;
            if (!head.TryGetComponent<MeshCollider>(out var shape))
                shape = head.AddComponent<MeshCollider>();
            shape.convex = true;
            if (!head.TryGetComponent<Rigidbody>(out var body))
                body = head.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (!head.TryGetComponent<WorkshopCameraPan>(out _))
                head.AddComponent<WorkshopCameraPan>();

            Physics.SyncTransforms();
            if (Mathf.Abs(plate.bounds.max.x - 4.8f) > .001f ||
                Vector3.Distance(head.transform.position, new Vector3(4.455f, 2.55f, -2.5f)) > .001f ||
                shape.bounds.min.y < 2.5f || shape.bounds.max.y > 3.1f)
                throw new InvalidOperationException("Check the camera scale, orientation and pivot.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save SecondYard.");
            return new { plate = plate.bounds.ToString("F3"), head = shape.bounds.ToString("F3") };
        }
        finally
        {
            EditorSceneManager.RestoreSceneManagerSetup(original);
        }
    }

    private static Material Finish(string name, Color tint, Texture texture = null)
    {
        var path = $"{Asset}/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", tint);
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", .18f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }
}
