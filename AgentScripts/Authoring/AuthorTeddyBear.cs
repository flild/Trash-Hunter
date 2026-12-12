using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorTeddyBear
{
    private const string Id = "teddy-bear-a";
    private const string Label = "Плюшевый медведь";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/TeddyBear";
    private const string ModelPath = Folder + "/Export/TeddyBear.fbx";
    private const string PrefabPath = Folder + "/Prefabs/TeddyBear.prefab";
    private static readonly Vector3 Size = new(.19283f, .230f, .18373f);

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "/Resources/LootIcons/" + Id + ".png");
        icon.textureType = TextureImporterType.Sprite;
        icon.spriteImportMode = SpriteImportMode.Single;
        icon.alphaIsTransparency = true;
        icon.mipmapEnabled = false;
        icon.textureCompression = TextureImporterCompression.Uncompressed;
        icon.SaveAndReimport();

        var prefab = BuildPrefab();
        EditScene("ContainerSearch", scene => AddFind(Find<SearchSession>(scene), prefab));
        EditScene("Home", scene => AddDisplay(Find<Workbench>(scene), "stockModels", prefab));
        EditScene("Trader", scene => AddDisplay(Find<CounterDisplay>(scene), "models", prefab));
        return new { prefab = PrefabPath, size = prefab.GetComponent<BoxCollider>().size.ToString("F5") };
    }

    private static GameObject BuildPrefab()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importAnimation = false;
        importer.importBlendShapes = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        var cloth = BuildMaterial();
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("TeddyBear");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "TeddyBearModel";
            model.transform.SetParent(root.transform, false);
            var renderer = model.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
            renderer.sharedMaterial = cloth;
            var mesh = renderer.sharedMesh;
            renderer.SetBlendShapeWeight(0, 0f);
            // Imported renderer bounds also include the squeezed pose.
            var neutral = new Mesh();
            Bounds bounds;
            try
            {
                renderer.BakeMesh(neutral);
                var vertices = neutral.vertices;
                bounds = new Bounds(renderer.transform.TransformPoint(vertices[0]), Vector3.zero);
                foreach (var vertex in vertices)
                    bounds.Encapsulate(renderer.transform.TransformPoint(vertex));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(neutral);
            }
            if (mesh.blendShapeCount != 1 || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) ||
                Vector3.Distance(bounds.size, Size) > .001f)
                throw new InvalidOperationException($"Unexpected teddy bear mesh or dimensions: {bounds.size:F5}.");

            var squeeze = new SerializedObject(root.AddComponent<SqueezableLoot>());
            squeeze.FindProperty("mesh").objectReferenceValue = renderer;
            squeeze.FindProperty("controlsKey").stringValue = "search.teddyBearControls";
            squeeze.ApplyModifiedPropertiesWithoutUndo();

            model.transform.localPosition += Vector3.up * bounds.extents.y - bounds.center;
            var body = root.AddComponent<Rigidbody>();
            body.mass = .11f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * bounds.extents.y;
            collider.size = bounds.size;

            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = Label;
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the teddy bear prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material BuildMaterial()
    {
        const string texturePath = Folder + "/Textures/TeddyBearBaseColor.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();

        const string path = Folder + "/UnityMaterials/WornPlush.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Smoothness", .06f);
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
        view.transform.position = reference.transform.position + new Vector3(.54f, .15f, .31f);
        view.layer = reference.gameObject.layer;
        list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = view.GetComponent<SearchItem>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddDisplay(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        if (Entries(list).Any(entry => entry.FindPropertyRelative("key").stringValue == Id))
            return;

        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
        view.name = Id;
        view.transform.SetParent(station.transform, false);
        view.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        view.SetActive(false);

        var entry = list.GetArrayElementAtIndex(list.arraySize++);
        entry.FindPropertyRelative("key").stringValue = Id;
        entry.FindPropertyRelative("view").objectReferenceValue = view;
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
