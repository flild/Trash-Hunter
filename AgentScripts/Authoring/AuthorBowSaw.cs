using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorBowSaw
{
    private const string Id = "bow-saw-a";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/BowSaw";
    private const string ModelPath = Folder + "/Export/BowSaw.fbx";
    private const string PrefabPath = Folder + "/Prefabs/BowSaw.prefab";
    private static readonly Vector3 Size = new(.358f, .175f, .016f);

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var prefab = BuildModel();
        var original = SceneManager.GetActiveScene();
        try
        {
            EditScene("ContainerSearch", scene => AddFind(Find<SearchSession>(scene), prefab));
            EditScene("SecondYard", scene => AddFind(Find<SearchSession>(scene), prefab));
            EditScene("Home", scene => AddDisplay(Find<Workbench>(scene), "stockModels", prefab));
            EditScene("Trader", scene => AddDisplay(Find<CounterDisplay>(scene), "models", prefab));
        }
        finally
        {
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
        }

        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "/Resources/LootIcons/" + Id + ".png");
        icon.textureType = TextureImporterType.Sprite;
        icon.spriteImportMode = SpriteImportMode.Single;
        icon.alphaIsTransparency = true;
        icon.mipmapEnabled = false;
        icon.textureCompression = TextureImporterCompression.Uncompressed;
        icon.SaveAndReimport();
        return new { prefab = PrefabPath, colliderMeters = Size.ToString("F3") };
    }

    private static GameObject BuildModel()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.globalScale = 1f;
        importer.SaveAndReimport();

        var material = Material();
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("BowSaw");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "BowSawBody";
            model.transform.SetParent(root.transform, false);
            model.transform.localRotation = Quaternion.identity;
            model.transform.localPosition = Vector3.up * (Size.y * .5f);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                renderer.sharedMaterial = material;

            var bounds = Bounds(model);
            var allowed = new Bounds(Vector3.up * (Size.y * .5f), Size + Vector3.one * .001f);
            if (!allowed.Contains(bounds.min) || !allowed.Contains(bounds.max))
                throw new InvalidOperationException($"Bow saw mesh must fit its collider. Measured {bounds:F5}.");

            root.AddComponent<Rigidbody>().mass = .3f;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * (Size.y * .5f);
            collider.size = Size;
            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = "Лучковая пила";
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the bow saw prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material Material()
    {
        const string texturePath = Folder + "/Textures/BowSawPalette.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        const string path = Folder + "/UnityMaterials/BowSaw.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetColor("_BaseColor", new Color(.72f, .70f, .66f));
        material.SetFloat("_Smoothness", .18f);
        material.SetFloat("_Metallic", .25f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        var items = Entries(list).Select(element => (SearchItem)element.objectReferenceValue).ToArray();
        var find = items.SingleOrDefault(item => item.Id == Id);
        if (find == null)
        {
            var reference = items[0];
            var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
            view.transform.SetParent(reference.transform.parent, false);
            view.transform.position = reference.transform.position + new Vector3(.3f, .15f, .28f);
            view.layer = reference.gameObject.layer;
            find = view.GetComponent<SearchItem>();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        find.GetComponent<Rigidbody>().collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private static void AddDisplay(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var entry = Entries(list).SingleOrDefault(value => value.FindPropertyRelative("key").stringValue == Id);
        GameObject view;
        if (entry == null)
        {
            view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
            view.name = Id;
            view.transform.SetParent(station.transform, false);
            view.SetActive(false);
            entry = list.GetArrayElementAtIndex(list.arraySize++);
            entry.FindPropertyRelative("key").stringValue = Id;
            entry.FindPropertyRelative("view").objectReferenceValue = view;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            view = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;
        }
        view.transform.localPosition = Vector3.zero;
        view.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
        view.transform.position += Vector3.up * (station.transform.position.y - Bounds(view).min.y);
    }

    private static Bounds Bounds(GameObject view)
    {
        var renderers = view.GetComponentsInChildren<MeshRenderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static void EditScene(string name, Action<Scene> edit)
    {
        var path = $"{Root}/Scenes/{name}.unity";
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
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
