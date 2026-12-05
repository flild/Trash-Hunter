using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorFlashlight
{
    private const string Id = "flashlight-a";
    private const string AssetRoot = "Assets/TrashHunter";
    private const string Items = AssetRoot + "/Content/Models/Items";
    private const string Folder = Items + "/Flashlight";
    private const string MeshPath = Folder + "/Export/Flashlight.fbx";
    private const string ViewPath = Folder + "/Prefabs/Flashlight.prefab";
    private const string MarksPath = Folder + "/Export/Lampochkin.fbx";
    private const string SharedMarks = Items + "/ItemBrandMarks/Export/ItemBrandMarks.fbx";

    public static object Probe()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MeshPath), scene);
            var marks = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath);
            var mark = (GameObject)Object.Instantiate(marks);
            SceneManager.MoveGameObjectToScene(mark, scene);
            return new
            {
                parts = model.GetComponentsInChildren<MeshRenderer>().Select(RendererInfo).ToArray(),
                mark = mark.GetComponentsInChildren<MeshRenderer>().Select(RendererInfo).ToArray(),
                sharedMaterials = AssetDatabase.LoadAllAssetsAtPath(SharedMarks).OfType<Material>().Select(material => material.name)
            };
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }

        static object RendererInfo(MeshRenderer part) => new
        {
            name = part.name, min = part.bounds.min.ToString("F4"), max = part.bounds.max.ToString("F4"),
            material = part.sharedMaterial?.name
        };
    }

    public static string[] Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureBrand();
        var prefab = BuildModel();
        var original = SceneManager.GetActiveScene();
        try
        {
            ApplyTo("ContainerSearch", scene =>
            {
                var session = Find<SearchSession>(scene);
                var items = new SerializedObject(session).FindProperty("items");
                if (FindEntry(items, item => ((SearchItem)item.objectReferenceValue).Id == Id) >= 0)
                    return;
                var reference = (SearchItem)items.GetArrayElementAtIndex(0).objectReferenceValue;
                var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                view.name = "Flashlight";
                view.transform.SetParent(reference.transform.parent, false);
                view.transform.position = reference.transform.position + new Vector3(.65f, .20f, .15f);
                view.layer = reference.gameObject.layer;
                var find = view.AddComponent<SearchItem>();
                var box = view.GetComponent<BoxCollider>();
                var body = view.GetComponent<Rigidbody>();
                body.mass = .32f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var bounds = GetBounds(view);
                box.size = 2f * Vector3.Max(-bounds.min + view.transform.position, bounds.max - view.transform.position);
                var data = new SerializedObject(find);
                data.FindProperty("itemId").stringValue = Id;
                data.FindProperty("bagLabel").stringValue = "Фонарь";
                data.FindProperty("lampShell").arraySize = 0;
                data.ApplyModifiedPropertiesWithoutUndo();
                items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = find;
                items.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            });
            ApplyTo("Home", scene => AddView(Find<Workbench>(scene), "stockModels", prefab));
            ApplyTo("Trader", scene => AddView(Find<CounterDisplay>(scene), "models", prefab));
        }
        finally
        {
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
        }
        return new[] { MeshPath, ViewPath, "ContainerSearch", "Home", "Trader" };
    }

    public static void ImportIcon()
    {
        const string path = AssetRoot + "/Resources/LootIcons/flashlight-a.png";
        System.IO.File.Copy("Logs/ITM-010/flashlight-icon.png", path, true);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static void ConfigureBrand()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(MarksPath);
        importer.preserveHierarchy = true;
        var source = AssetDatabase.LoadAllAssetsAtPath(SharedMarks).OfType<Material>().ToDictionary(material => material.name);
        foreach (var name in new[] { "Brand Satin Metal", "Brand Carbon" })
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), source[name]);
        importer.SaveAndReimport();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform.Find("Brand_lampochkin") == null)
            throw new InvalidOperationException("The Lampochkin library needs a brand root.");
    }

    private static GameObject BuildModel()
    {
        foreach (var folder in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + folder))
                AssetDatabase.CreateFolder(Folder, folder);

        var atlas = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Textures/FlashlightAlbedo.png");
        atlas.filterMode = FilterMode.Point;
        atlas.wrapMode = TextureWrapMode.Clamp;
        atlas.SaveAndReimport();

        var modelImporter = (ModelImporter)AssetImporter.GetAtPath(MeshPath);
        modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
        modelImporter.importAnimation = false;
        modelImporter.importCameras = false;
        modelImporter.importLights = false;
        modelImporter.SaveAndReimport();

        var plastic = Material("Plastic", Color.white, .31f);
        plastic.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlas.assetPath));
        EditorUtility.SetDirty(plastic);
        var well = Material("Battery Well", new(.14f, .12f, .10f), .14f);
        var contacts = Material("Battery Contacts", new(.62f, .49f, .30f), .55f, .68f);
        var dirt = Material("Dry Mud", new(.23f, .16f, .11f), .06f);

        MoveBlenderSource();
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(MeshPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterial = part.name switch
                {
                    "BatteryWell" => well,
                    "BatteryContact1" or "BatteryContact2" => contacts,
                    "DirtLight" or "DirtHeavy" => dirt,
                    _ => plastic
                };

            var renderers = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            var wellObject = renderers["BatteryWell"].gameObject;
            foreach (var part in new[] { "BatteryContact1", "BatteryContact2" })
                renderers[part].transform.SetParent(wellObject.transform, true);

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(model.transform, false);
            mount.transform.SetLocalPositionAndRotation(new(.063f, .01828f, 0), Quaternion.Euler(0, 180, 0));
            mount.transform.localScale = new Vector3(.48f, .70f, .48f);
            var mark = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            mark.FindProperty("library").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;
            mark.FindProperty("usePlate").boolValue = true;
            mark.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(model.AddComponent<LootVisualState>());
            state.FindProperty("damagedParts").objectReferenceValue = wellObject;
            state.FindProperty("repairedParts").objectReferenceValue = renderers["BatteryCover"].gameObject;
            state.FindProperty("lightDirt").objectReferenceValue = renderers["DirtLight"].gameObject;
            state.FindProperty("heavyDirt").objectReferenceValue = renderers["DirtHeavy"].gameObject;
            state.ApplyModifiedPropertiesWithoutUndo();
            renderers["BatteryCover"].gameObject.SetActive(false);
            renderers["DirtLight"].gameObject.SetActive(false);
            renderers["DirtHeavy"].gameObject.SetActive(false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(model, ViewPath);
            if (prefab == null)
                throw new InvalidOperationException("Could not save the flashlight prefab.");
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void MoveBlenderSource()
    {
        var source = Folder + "/Source";
        if (!AssetDatabase.IsValidFolder(source))
            return;

        var error = AssetDatabase.MoveAsset(source, Folder + "/Source~");
        if (!string.IsNullOrEmpty(error))
            throw new InvalidOperationException(error);
    }

    private static Material Material(string name, Color color, float smoothness, float metallic = 0f)
    {
        var path = $"{Folder}/UnityMaterials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void AddView(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        if (FindEntry(list, item => item.FindPropertyRelative("key").stringValue == Id) >= 0)
            return;

        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
        view.name = Id;
        view.transform.SetParent(station.transform, false);
        view.transform.localRotation = Quaternion.Euler(0, 20, 0);
        view.transform.position += Vector3.up * (station.transform.position.y - GetBounds(view).min.y);
        view.SetActive(false);

        var entry = list.GetArrayElementAtIndex(list.arraySize++);
        entry.FindPropertyRelative("key").stringValue = Id;
        entry.FindPropertyRelative("view").objectReferenceValue = view;
        var shell = entry.FindPropertyRelative("lampShell");
        if (shell != null)
            shell.arraySize = 0;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static int FindEntry(SerializedProperty list, Func<SerializedProperty, bool> matches)
    {
        for (var i = 0; i < list.arraySize; i++)
            if (matches(list.GetArrayElementAtIndex(i)))
                return i;
        return -1;
    }

    private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static Bounds GetBounds(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void ApplyTo(string name, Action<Scene> edit)
    {
        var path = $"{AssetRoot}/Scenes/{name}.unity";
        var scene = SceneManager.GetSceneByPath(path);
        var shouldClose = !scene.isLoaded;
        if (shouldClose)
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
            if (shouldClose)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
