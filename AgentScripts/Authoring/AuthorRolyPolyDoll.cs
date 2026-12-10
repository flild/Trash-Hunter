using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorRolyPolyDoll
{
    private const string Id = "roly-poly-doll-a";
    private const string Label = "Неваляшка";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/RolyPolyDoll";
    private const string ModelPath = Folder + "/Export/RolyPolyDoll.fbx";
    private const string PrefabPath = Folder + "/Prefabs/RolyPolyDoll.prefab";
    private static readonly Vector3 Size = new(.142f, .2439f, .125f);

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
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        var plastic = BuildMaterial();
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("RolyPolyDoll");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "RolyPolyDollModel";
            model.transform.SetParent(root.transform, false);
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterial = plastic;
                if (!renderer.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(
                        UnityEngine.Rendering.VertexAttribute.TexCoord0))
                    throw new InvalidOperationException($"Missing UVs on {renderer.name}.");
                bounds.Encapsulate(renderer.bounds);
            }
            if (renderers.Length != 5 || Vector3.Distance(bounds.size, Size) > .001f)
                throw new InvalidOperationException($"Unexpected roly-poly doll dimensions: {bounds.size:F5}.");

            model.transform.localPosition += Vector3.up * bounds.extents.y - bounds.center;
            var body = root.AddComponent<Rigidbody>();
            body.mass = .24f;
            body.angularDamping = 3.2f;
            body.sleepThreshold = .00015f;
            body.solverIterations = 12;
            body.solverVelocityIterations = 4;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic = true;

            // The box describes the outline for pile generation. Only the rounded shape makes contact.
            var layoutBounds = root.AddComponent<BoxCollider>();
            layoutBounds.center = Vector3.up * bounds.extents.y;
            layoutBounds.size = bounds.size;
            layoutBounds.enabled = false;
            var rocker = root.AddComponent<CapsuleCollider>();
            rocker.center = layoutBounds.center;
            rocker.radius = bounds.extents.x;
            rocker.height = bounds.size.y;
            rocker.contactOffset = .003f;
            body.centerOfMass = Vector3.up * .014f;
            rocker.enabled = false;

            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = Label;
            item.FindProperty("physicsShape").objectReferenceValue = rocker;
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the roly-poly doll prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material BuildMaterial()
    {
        const string texturePath = Folder + "/Textures/RolyPolyDollBaseColor.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();

        const string path = Folder + "/UnityMaterials/WornRedPlastic.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Smoothness", .36f);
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
