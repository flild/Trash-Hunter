using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorTireWrench
{
    private const string Id = "tire-wrench-a";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/TireWrench";
    private const string ModelPath = Folder + "/Export/TireWrench.fbx";
    private const string PrefabPath = Folder + "/Prefabs/TireWrench.prefab";
    private const string IconPath = Root + "/Resources/LootIcons/" + Id + ".png";
    private static readonly Vector3 Size = new(.350f, .02913f, .08383f);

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

        ConfigureIcon();
        return new { prefab = PrefabPath, colliderMeters = Size.ToString("F5"), scenes = new[] { "ContainerSearch", "SecondYard", "Home", "Trader" } };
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

        var steel = Material();
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("TireWrench");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "TireWrenchBody";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.up * (Size.y * .5f);

            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException("TireWrench FBX has no mesh renderers.");
            foreach (var renderer in renderers)
                renderer.sharedMaterial = steel;

            Physics.SyncTransforms();
            var bounds = Bounds(model);
            var colliderBounds = new Bounds(Vector3.up * (Size.y * .5f), Size + Vector3.one * .001f);
            if (!colliderBounds.Contains(bounds.min) || !colliderBounds.Contains(bounds.max))
                throw new InvalidOperationException($"Tire wrench mesh must fit its authored collider. Measured {bounds:F5}.");

            root.AddComponent<Rigidbody>().mass = .25f;
            var shape = root.AddComponent<BoxCollider>();
            shape.center = Vector3.up * (Size.y * .5f);
            shape.size = Size;
            var searchComponent = root.AddComponent<SearchItem>();
            searchComponent.name = "TireWrenchSearchItem";
            var searchItem = new SerializedObject(searchComponent);
            var componentName = searchItem.FindProperty("m_Name");
            if (componentName != null)
                componentName.stringValue = "TireWrenchSearchItem";
            searchItem.FindProperty("itemId").stringValue = Id;
            searchItem.FindProperty("bagLabel").stringValue = "Баллонный ключ";
            searchItem.FindProperty("lampShell").arraySize = 0;
            searchItem.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the tire wrench prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material Material()
    {
        const string path = Folder + "/UnityMaterials/Steel.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", new Color(.40f, .43f, .42f));
        material.SetFloat("_Smoothness", .32f);
        material.SetFloat("_Metallic", .66f);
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
            view.transform.position = reference.transform.position + new Vector3(.35f, .13f, .24f);
            view.layer = reference.gameObject.layer;
            find = view.GetComponent<SearchItem>();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var body = find.GetComponent<Rigidbody>();
        var componentData = new SerializedObject(find);
        var componentName = componentData.FindProperty("m_Name");
        if (componentName != null)
            componentName.stringValue = "TireWrenchSearchItem";
        componentData.ApplyModifiedPropertiesWithoutUndo();
        body.mass = .25f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var collider = find.GetComponent<BoxCollider>();
        collider.center = Vector3.up * (Size.y * .5f);
        collider.size = Size;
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

    private static void ConfigureIcon()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static Bounds Bounds(GameObject gameObject)
    {
        var renderers = gameObject.GetComponentsInChildren<MeshRenderer>(true);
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
