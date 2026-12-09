using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorWoodenHammer
{
    private const string Id = "wooden-hammer-a";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/WoodenHammer";
    private const string ModelPath = Folder + "/Export/WoodenHammer.fbx";
    private const string PrefabPath = Folder + "/Prefabs/WoodenHammer.prefab";
    private const string IconPath = Root + "/Resources/LootIcons/" + Id + ".png";
    private static readonly Vector3 Size = new(.112f, .280f, .024f);

    public static object BuildMaterial()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var material = Material(
            Texture("WoodenHammer_Diffuse.jpg", false, false),
            Texture("WoodenHammer_Metal.jpg", false, true),
            Texture("WoodenHammer_Normal.jpg", true, false),
            Texture("WoodenHammer_Roughness.jpg", false, true));
        return new { material = AssetDatabase.GetAssetPath(material), metallicSmoothness = AssetDatabase.GetAssetPath(material.GetTexture("_MetallicGlossMap")) };
    }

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

        return new { prefab = PrefabPath, colliderMeters = Size.ToString("F3"), scenes = new[] { "ContainerSearch", "SecondYard", "Home", "Trader" } };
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

        var diffuse = Texture("WoodenHammer_Diffuse.jpg", false, false);
        var metal = Texture("WoodenHammer_Metal.jpg", false, true);
        var normal = Texture("WoodenHammer_Normal.jpg", true, false);
        var roughness = Texture("WoodenHammer_Roughness.jpg", false, true);

        var material = Material(diffuse, metal, normal, roughness);
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("WoodenHammer");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "WoodenHammerBody";
            model.transform.SetParent(root.transform, false);

            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException("Wooden hammer FBX has no mesh renderers.");
            foreach (var renderer in renderers)
                renderer.sharedMaterial = material;

            model.transform.localPosition = new Vector3(.00184f, .12434f, 0f);
            model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Physics.SyncTransforms();
            var visualBounds = Bounds(model);
            var allowedBounds = new Bounds(Vector3.up * (Size.y * .5f), Size + Vector3.one * .002f);
            if (!allowedBounds.Contains(visualBounds.min) || !allowedBounds.Contains(visualBounds.max))
                throw new InvalidOperationException($"Wooden hammer mesh must fit its authored collider. Measured {visualBounds:F4}.");

            root.AddComponent<Rigidbody>().mass = .3f;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * (Size.y * .5f);
            collider.size = Size;
            var searchItem = new SerializedObject(root.AddComponent<SearchItem>());
            searchItem.FindProperty("itemId").stringValue = Id;
            searchItem.FindProperty("bagLabel").stringValue = "Молоток";
            searchItem.FindProperty("lampShell").arraySize = 0;
            searchItem.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the wooden hammer prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material Material(Texture2D diffuse, Texture2D metal, Texture2D normal, Texture2D roughness)
    {
        const string path = Folder + "/UnityMaterials/WoodenHammer.mat";
        var metallicSmoothness = BuildMetallicSmoothness(metal, roughness);
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", .22f);
        material.SetFloat("_Metallic", 0f);
        material.SetTexture("_BaseMap", diffuse);
        material.SetTexture("_BumpMap", normal);
        material.SetTexture("_MetallicGlossMap", metallicSmoothness);
        material.SetFloat("_Smoothness", .22f);
        material.SetFloat("_GlossMapScale", 1f);
        material.EnableKeyword("_NORMALMAP");
        material.DisableKeyword("_METALLICGLOSSMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static Texture2D BuildMetallicSmoothness(Texture2D metal, Texture2D roughness)
    {
        var path = Folder + "/UnityMaterials/WoodenHammer_MetallicSmoothness.png";
        var metalImporter = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(metal));
        var roughnessImporter = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(roughness));
        metalImporter.isReadable = true;
        roughnessImporter.isReadable = true;
        metalImporter.SaveAndReimport();
        roughnessImporter.SaveAndReimport();
        metal = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(metal));
        roughness = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(roughness));
        var metalPixels = metal.GetPixels32();
        var roughnessPixels = roughness.GetPixels32();
        if (metal.width != roughness.width || metal.height != roughness.height || metalPixels.Length != roughnessPixels.Length)
            throw new InvalidOperationException("Wooden hammer metal and roughness maps must have matching dimensions.");
        for (var i = 0; i < metalPixels.Length; i++)
            metalPixels[i].a = (byte)(255 - roughnessPixels[i].r);
        metalImporter.isReadable = false;
        roughnessImporter.isReadable = false;
        metalImporter.SaveAndReimport();
        roughnessImporter.SaveAndReimport();
        var packed = new Texture2D(metal.width, metal.height, TextureFormat.RGBA32, true, true);
        try
        {
            packed.SetPixels32(metalPixels);
            packed.Apply(true, false);
            File.WriteAllBytes(Path.GetFullPath(path), packed.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(packed);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Texture2D Texture(string name, bool normal, bool linear)
    {
        var path = Folder + "/Textures/" + name;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !linear;
        if (normal)
            importer.flipGreenChannel = true;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
            view.transform.position = reference.transform.position + new Vector3(.25f, .15f, .32f);
            view.layer = reference.gameObject.layer;
            find = view.GetComponent<SearchItem>();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        find.GetComponent<Rigidbody>().mass = .3f;
        find.GetComponent<Rigidbody>().collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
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
