using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorPadlock
{
    private const string Id = "padlock-a";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/Padlock";
    private const string ModelPath = Folder + "/Export/Padlock.fbx";
    private const string PrefabPath = Folder + "/Prefabs/Padlock.prefab";
    private static readonly Vector3 BlenderSize = new(.043482f, .064162f, .024355f);

    public static object Install()
    {
        var openScenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt);
        if (EditorApplication.isPlayingOrWillChangePlaymode || openScenes.Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run the installer in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var prefab = BuildPrefab();
        EditScene("ContainerSearch", scene => AddFind(Find<SearchSession>(scene), prefab));
        EditScene("Home", scene => AddDisplay(Find<Workbench>(scene), "stockModels", prefab));
        EditScene("Trader", scene => AddDisplay(Find<CounterDisplay>(scene), "models", prefab));

        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "/Resources/LootIcons/" + Id + ".png");
        icon.textureType = TextureImporterType.Sprite;
        icon.spriteImportMode = SpriteImportMode.Single;
        icon.alphaIsTransparency = true;
        icon.mipmapEnabled = false;
        icon.textureCompression = TextureImporterCompression.Uncompressed;
        icon.SaveAndReimport();
        return new { prefab = PrefabPath, colliderMeters = prefab.GetComponent<BoxCollider>().size.ToString("F5") };
    }

    private static GameObject BuildPrefab()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        const string texturePath = Folder + "/Textures/PadlockBaseColor.png";
        var textureImporter = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        textureImporter.wrapMode = TextureWrapMode.Clamp;
        textureImporter.filterMode = FilterMode.Point;
        textureImporter.SaveAndReimport();
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        var brass = Material("PadlockBrass", atlas, .62f, .32f);
        var steel = Material("PadlockSteel", atlas, .72f, .51f);

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Padlock");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "PadlockModel";
            model.transform.SetParent(root.transform, false);
            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(renderer => renderer.name);
            parts["PadlockBody"].sharedMaterial = brass;
            parts["PadlockShackle"].sharedMaterial = steel;

            var bounds = MeshBounds(model);
            if (Vector3.Distance(bounds.size, BlenderSize) > .0005f)
                throw new InvalidOperationException($"Unexpected padlock dimensions {bounds.size:F6}.");
            var bodyTop = MeshPoints(parts["PadlockBody"].gameObject).Max(point => point.y);
            var ends = MeshPoints(parts["PadlockShackle"].gameObject).ToLookup(point => point.x < bounds.center.x);
            var gap = ends[true].Min(point => point.y) - bodyTop;
            if (gap <= .005f || ends[false].Min(point => point.y) >= bodyTop)
                throw new InvalidOperationException($"The crooked shackle needs one seated end and a clear gap, measured {gap:F6} m.");

            model.transform.localPosition = Vector3.up * bounds.extents.y - bounds.center;
            var rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.mass = .12f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * bounds.extents.y;
            collider.size = bounds.size;

            var data = new SerializedObject(root.AddComponent<SearchItem>());
            data.FindProperty("itemId").stringValue = Id;
            data.FindProperty("bagLabel").stringValue = "Навесной замок";
            data.FindProperty("lampShell").arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the padlock prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material Material(string name, Texture2D texture, float metallic, float smoothness)
    {
        var path = $"{Folder}/UnityMaterials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        var items = Entries(list).Select(entry => (SearchItem)entry.objectReferenceValue).ToArray();
        if (items.Any(item => item.Id == Id))
            return;

        var reference = items[0];
        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
        view.transform.SetParent(reference.transform.parent, false);
        view.transform.position = reference.transform.position + new Vector3(.38f, .15f, .31f);
        view.layer = reference.gameObject.layer;
        list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = view.GetComponent<SearchItem>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddDisplay(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var entry = Entries(list).FirstOrDefault(candidate => candidate.FindPropertyRelative("key").stringValue == Id);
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
        view.transform.localRotation = Quaternion.Euler(0f, 215f, 0f);
        view.transform.position += Vector3.up * (station.transform.position.y - MeshBounds(view).min.y);
        PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
    }

    private static Bounds MeshBounds(GameObject model)
    {
        using var positions = MeshPoints(model).GetEnumerator();
        if (!positions.MoveNext())
            throw new InvalidOperationException("Missing padlock mesh vertices.");
        var bounds = new Bounds(positions.Current, Vector3.zero);
        while (positions.MoveNext())
            bounds.Encapsulate(positions.Current);
        return bounds;
    }

    private static IEnumerable<Vector3> MeshPoints(GameObject model) =>
        model.GetComponentsInChildren<MeshFilter>(true)
            .SelectMany(filter => filter.sharedMesh.vertices.Select(filter.transform.TransformPoint));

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
