using System;
using System.IO;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class AuthorMicrowave
{
    private const string Id = "microwave-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/Microwave";
    private const string MeshPath = Folder + "/Export/Microwave.fbx";
    private const string PrefabPath = Folder + "/Prefabs/Microwave.prefab";
    private const string MarksPath = Folder + "/Export/MicrowaveMarks.fbx";

    public static string Install()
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
            EditScene("Home", scene => AddView(Find<Workbench>(scene), "stockModels", prefab));
            EditScene("Trader", scene => AddView(Find<CounterDisplay>(scene), "models", prefab));
        }
        finally
        {
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
        }
        return PrefabPath;
    }

    public static void ImportIcon()
    {
        const string path = Root + "/Resources/LootIcons/" + Id + ".png";
        File.Copy("Logs/ITM-040/microwave-icon.png", path, true);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static GameObject BuildModel()
    {
        foreach (var name in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + name))
                AssetDatabase.CreateFolder(Folder, name);

        var atlas = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Textures/MicrowaveAlbedo.png");
        atlas.filterMode = FilterMode.Bilinear;
        atlas.wrapMode = TextureWrapMode.Clamp;
        atlas.SaveAndReimport();

        var importer = (ModelImporter)AssetImporter.GetAtPath(MeshPath);
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();

        var plastic = Material("Enamel", Color.white, .17f);
        plastic.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlas.assetPath));
        EditorUtility.SetDirty(plastic);
        var dirt = Material("Dry Mud", new Color(.26f, .18f, .12f), .06f);
        var glass = Material("Door Glass", new Color(.26f, .34f, .37f, .16f), .37f);
        glass.SetFloat("_Surface", 1f);
        glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite", 0f);
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.SetShaderPassEnabled("ShadowCaster", false);
        glass.renderQueue = (int)RenderQueue.Transparent;
        var drive = Material("Turntable Drive", new Color(.19f, .16f, .12f), .16f);
        var turntable = Material("Turntable Glass", new Color(.43f, .62f, .60f), .48f);
        var display = Material("Display Trim", new Color(.12f, .17f, .14f), .34f);
        var plate = Material("Badge Plate", new Color(.24f, .26f, .27f), .22f);

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Microwave");
            SceneManager.MoveGameObjectToScene(root, scene);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MeshPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);

            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterials = part.name switch
                {
                    "MicrowaveBody" => new[] { plastic, display },
                    "MicrowaveDoor" => new[] { plastic, glass },
                    "TurntableMissing" => new[] { drive },
                    "TurntableInstalled" => new[] { turntable },
                    "MicrowaveBadgePlate" => new[] { plate },
                    "MicrowaveDirtLight" or "MicrowaveDirtHeavy" => new[] { dirt },
                    _ => new[] { plastic }
                };

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(model.transform, false);
            mount.transform.SetLocalPositionAndRotation(new Vector3(-.159f, .094f, .154f), Quaternion.identity);
            mount.transform.localScale = new Vector3(.81f, .65f, 1.08f);
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            var library = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;
            if (library.Find("Brand_samsunduk") == null)
                throw new InvalidOperationException("The shared library needs the Samsunduk mark.");
            var ink = Material("Brand Ink", new Color(.86f, .84f, .78f), .18f);
            ink.SetFloat("_Cull", (float)CullMode.Off);
            var marksImporter = (ModelImporter)AssetImporter.GetAtPath(MarksPath);
            // Preserve the dimensions of the source mark through the FBX empty hierarchy.
            marksImporter.globalScale = 100f;
            marksImporter.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Badge Ink"), ink);
            marksImporter.SaveAndReimport();
            brand.FindProperty("library").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;
            brand.FindProperty("usePlate").boolValue = false;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(root.AddComponent<LootVisualState>());
            Assign("damagedParts", "TurntableMissing", true);
            Assign("repairedParts", "TurntableInstalled", false);
            Assign("lightDirt", "MicrowaveDirtLight", false);
            Assign("heavyDirt", "MicrowaveDirtHeavy", false);
            state.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("Could not save the microwave prefab.");
            AssetDatabase.SaveAssets();
            return prefab;

            void Assign(string field, string part, bool active)
            {
                var obj = parts[part].gameObject;
                state.FindProperty(field).objectReferenceValue = obj;
                obj.SetActive(active);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var items = data.FindProperty("items");
        if (Entries(items).Any(item => ((SearchItem)item.objectReferenceValue).Id == Id))
            return;

        var reference = (SearchItem)items.GetArrayElementAtIndex(0).objectReferenceValue;
        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
        view.transform.SetParent(reference.transform.parent, false);
        view.transform.position = reference.transform.position + new Vector3(.8f, .20f, .16f);
        view.layer = reference.gameObject.layer;
        var find = view.AddComponent<SearchItem>();
        var body = view.GetComponent<Rigidbody>();
        body.mass = 6.5f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var bounds = GetBounds(view, includeInactive: true);
        view.GetComponent<BoxCollider>().size = 2f * Vector3.Max(view.transform.position - bounds.min, bounds.max - view.transform.position);

        var findData = new SerializedObject(find);
        findData.FindProperty("itemId").stringValue = Id;
        findData.FindProperty("bagLabel").stringValue = "Печь";
        findData.FindProperty("lampShell").arraySize = 0;
        findData.ApplyModifiedPropertiesWithoutUndo();
        items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = find;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddView(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var rotation = Quaternion.Euler(0, 160, 0);
        var existing = Entries(list).SingleOrDefault(item => item.FindPropertyRelative("key").stringValue == Id);
        if (existing != null)
        {
            var existingView = (GameObject)existing.FindPropertyRelative("view").objectReferenceValue;
            existingView.transform.localRotation = rotation;
            return;
        }

        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
        view.name = Id;
        view.transform.SetParent(station.transform, false);
        view.transform.localRotation = rotation;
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

    private static Material Material(string name, Color color, float smoothness)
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
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Bounds GetBounds(GameObject model, bool includeInactive = false)
    {
        var renderers = model.GetComponentsInChildren<MeshRenderer>(includeInactive);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static System.Collections.Generic.IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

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
