using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorSpringToy
{
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/SpringToy";
    private const string Label = "Игрушка-пружинка";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var plastic = BuildMaterial();
        var variants = new[] { (Id: "spring-toy-a", Name: "SpringToy"), (Id: "spring-toy-crushed", Name: "SpringToyCrushed") };
        var prefabs = new Dictionary<string, GameObject>();
        foreach (var (id, name) in variants)
        {
            var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "/Resources/LootIcons/" + id + ".png");
            icon.textureType = TextureImporterType.Sprite;
            icon.spriteImportMode = SpriteImportMode.Single;
            icon.alphaIsTransparency = true;
            icon.mipmapEnabled = false;
            icon.textureCompression = TextureImporterCompression.Uncompressed;
            icon.SaveAndReimport();
            prefabs.Add(id, BuildPrefab(id, name, plastic, id == "spring-toy-a"));
        }

        EditScene("ContainerSearch", scene =>
        {
            var session = Find<SearchSession>(scene);
            foreach (var (id, prefab) in prefabs)
                AddFind(session, id, prefab);
        });
        EditScene("Home", scene => AddDisplays(Find<Workbench>(scene), "stockModels", prefabs));
        EditScene("Trader", scene => AddDisplays(Find<CounterDisplay>(scene), "models", prefabs));
        return prefabs.Select(entry => new { id = entry.Key, size = entry.Value.GetComponent<BoxCollider>().size.ToString("F5") }).ToArray();
    }

    private static GameObject BuildPrefab(string id, string name, Material plastic, bool flexible)
    {
        var path = $"{Folder}/Export/{name}.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.importAnimation = false;
        importer.importBlendShapes = flexible;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Ribbon";
            model.transform.SetParent(root.transform, false);
            var renderer = model.GetComponentsInChildren<Renderer>().Single();
            renderer.sharedMaterial = plastic;
            if (flexible)
            {
                var ribbon = renderer as SkinnedMeshRenderer;
                if (ribbon == null || ribbon.sharedMesh.blendShapeCount != 1)
                    throw new InvalidOperationException("The whole ribbon needs a compression blend shape.");
                ribbon.SetBlendShapeWeight(0, 0f);
                var spring = new SerializedObject(root.AddComponent<SqueezableLoot>());
                spring.FindProperty("mesh").objectReferenceValue = ribbon;
                spring.ApplyModifiedPropertiesWithoutUndo();
            }

            var bounds = renderer.bounds;
            if (bounds.size.x is < .21f or > .24f || bounds.size.y is < .08f or > .16f || bounds.size.z is < .09f or > .14f)
                throw new InvalidOperationException($"Unexpected spring dimensions: {bounds.size:F5}.");
            model.transform.localPosition += Vector3.up * bounds.extents.y - bounds.center;
            var body = root.AddComponent<Rigidbody>();
            body.mass = .10f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * bounds.extents.y;
            collider.size = bounds.size;

            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = id;
            item.FindProperty("bagLabel").stringValue = Label;
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/Prefabs/{name}.prefab") ??
                throw new InvalidOperationException($"Could not save {name}.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material BuildMaterial()
    {
        const string texturePath = Folder + "/Textures/SpringToyBaseColor.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();

        const string path = Folder + "/UnityMaterials/WornRainbowPlastic.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Smoothness", .34f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AddFind(SearchSession session, string id, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        if (Entries(list).Any(entry => ((SearchItem)entry.objectReferenceValue).Id == id))
            return;

        var reference = (SearchItem)list.GetArrayElementAtIndex(0).objectReferenceValue;
        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
        view.transform.SetParent(reference.transform.parent, false);
        view.transform.position = reference.transform.position + new Vector3(.54f, .15f, .31f);
        view.layer = reference.gameObject.layer;
        list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = view.GetComponent<SearchItem>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddDisplays(Component station, string field, Dictionary<string, GameObject> prefabs)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        foreach (var (id, prefab) in prefabs)
        {
            if (Entries(list).Any(entry => entry.FindPropertyRelative("key").stringValue == id))
                continue;

            var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
            view.name = id;
            view.transform.SetParent(station.transform, false);
            view.SetActive(false);

            var entry = list.GetArrayElementAtIndex(list.arraySize++);
            entry.FindPropertyRelative("key").stringValue = id;
            entry.FindPropertyRelative("view").objectReferenceValue = view;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static void EditScene(string name, Action<Scene> edit)
    {
        var path = $"{Root}/Scenes/{name}.unity";
        var original = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(path);
        var opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            edit(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Could not save {name}.");
        }
        finally
        {
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
