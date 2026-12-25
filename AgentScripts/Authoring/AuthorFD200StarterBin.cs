using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorFD200StarterBin
{
    private const string YardPath = "Assets/TrashHunter/Scenes/StarterYard.unity";
    private const string BinPath = "Assets/TrashHunter/Content/Models/Environment/StarterBin/";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Author the starter bin in Edit Mode.");

        AssetDatabase.Refresh();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(BinPath + "StarterBin.fbx");
        if (model == null) throw new InvalidOperationException("Import the starter bin model first.");

        var existing = SceneManager.GetSceneByPath(YardPath);
        var scene = existing.isLoaded ? existing : EditorSceneManager.OpenScene(YardPath, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty) throw new InvalidOperationException("Save pending StarterYard edits first.");
            var roots = scene.GetRootGameObjects();
            var session = roots.SelectMany(r => r.GetComponentsInChildren<SearchSession>(true)).Single();
            var settings = new SerializedObject(session);
            if (settings.FindProperty("compactStarterFloor").objectReferenceValue != null)
                throw new InvalidOperationException("StarterYard already has the compact bin.");

            var environment = roots.Single(r => r.name == "Environment").transform;
            var oldBag = (Collider)settings.FindProperty("starterBag").objectReferenceValue;
            var oldFood = (Collider)settings.FindProperty("starterFood").objectReferenceValue;
            var compact = new GameObject("Open starter bin");
            SceneManager.MoveGameObjectToScene(compact, scene);
            compact.transform.SetParent(environment, false);
            compact.transform.position = new Vector3(0, 0, .02f);

            var visuals = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            visuals.transform.SetParent(compact.transform, false);
            var shell = visuals.transform.Find("Shell");
            var fill = visuals.transform.Find("Waste surface");
            fill.position += Vector3.up * .065f;
            shell.gameObject.AddComponent<MeshCollider>();
            fill.gameObject.AddComponent<MeshCollider>();
            var metal = LoadMetal();
            var sack = AssetDatabase.LoadAssetAtPath<Material>("Assets/TrashHunter/Content/Search/Materials/SackWeave.mat");
            foreach (var renderer in visuals.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = renderer.transform == fill ? sack : metal;

            // The trigger describes the support footprint. The fill mesh supplies physical contact.
            var floor = compact.AddComponent<BoxCollider>();
            floor.isTrigger = true;
            floor.size = new Vector3(.432f, .02f, .656f);
            floor.center = new Vector3(0, .736f, 0);

            var bag = UnityEngine.Object.Instantiate(oldBag, compact.transform);
            bag.name = "Starter Waist Bag";
            PositionBag(bag);
            bag.gameObject.SetActive(true);

            var legacy = new GameObject("Previous starter layout");
            SceneManager.MoveGameObjectToScene(legacy, scene);
            legacy.transform.SetParent(environment, false);
            environment.Find("Small dumpster").SetParent(legacy.transform, true);
            environment.Find("Fixed Scrap").SetParent(legacy.transform, true);
            oldBag.transform.SetParent(legacy.transform, true);
            oldFood.transform.SetParent(legacy.transform, true);
            legacy.SetActive(false);

            settings.FindProperty("legacyStarterBin").objectReferenceValue = legacy;
            settings.FindProperty("compactStarterFloor").objectReferenceValue = floor;
            settings.FindProperty("compactStarterBag").objectReferenceValue = bag;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save StarterYard.");
            AssetDatabase.SaveAssets();
            return new { shell = shell.GetComponent<Renderer>().bounds.ToString("F3"), bag = bag.bounds.ToString("F3") };
        }
        finally
        {
            if (!existing.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void PositionBag(Collider bag)
    {
        bag.transform.localPosition = new Vector3(0, .99f, .33f);
        bag.transform.localRotation = Quaternion.Euler(-54, 0, 0);
        bag.transform.localScale = Vector3.one * .78f;
    }

    private static Material LoadMetal()
    {
        const string path = BinPath + "Galvanized Metal.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var mask = ImportTexture("metallic_ao_smoothness.png", TextureImporterType.Default, false);
        material.SetTexture("_BaseMap", ImportTexture("diff.jpg", TextureImporterType.Default, true));
        material.SetTexture("_BumpMap", ImportTexture("nor_gl.jpg", TextureImporterType.NormalMap, false));
        material.SetTexture("_MetallicGlossMap", mask);
        material.SetTexture("_OcclusionMap", mask);
        material.SetFloat("_Smoothness", 1f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Texture2D ImportTexture(string name, TextureImporterType type, bool srgb)
    {
        var path = BinPath + "Textures/" + name;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        importer.sRGBTexture = srgb;
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
