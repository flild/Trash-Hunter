using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class AuthorTypewriter
{
    private const string Id = "typewriter-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/Typewriter";
    private const string MeshPath = Folder + "/Export/Typewriter.fbx";
    private const string PrefabPath = Folder + "/Prefabs/Typewriter.prefab";
    private const string MarksPath = Folder + "/Export/TypewriterMark.fbx";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var prefab = BuildModel();
        var original = SceneManager.GetActiveScene();
        var size = Vector3.zero;
        try
        {
            EditScene("ContainerSearch", scene => size = AddFind(Find<SearchSession>(scene), prefab));
            EditScene("Home", scene => AddView(Find<Workbench>(scene), "stockModels", prefab));
            EditScene("Trader", scene => AddView(Find<CounterDisplay>(scene), "models", prefab));
        }
        finally
        {
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
        }
        ImportIcon();
        return new { path = PrefabPath, colliderMeters = size.ToString("F4") };
    }

    private static void ImportIcon()
    {
        const string path = Root + "/Resources/LootIcons/" + Id + ".png";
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

        ImportModel(MeshPath);
        ImportModel(MarksPath);
        var body = Material("Charcoal Enamel", new Color(.22f, .25f, .24f), .37f);
        var trim = Material("Dark Trim", new Color(.095f, .10f, .094f), .22f);
        var steel = Material("Satin Steel", new Color(.55f, .57f, .55f), .40f, .42f);
        var rubber = Material("Rubber", new Color(.11f, .103f, .095f), .12f);
        var keys = Material("Glass-Topped Keys", Color.white, .31f);
        keys.SetTexture("_BaseMap", LoadTexture("TypewriterKeys.jpg"));
        var paper = Material("Typed Page", new Color(.84f, .81f, .72f), .10f);
        paper.SetTexture("_BaseMap", LoadTexture("TypedPage.jpg"));
        var ribbon = Material("Ribbon", new Color(.24f, .095f, .075f), .12f);
        var badge = Material("Aged Brass", new Color(.60f, .50f, .33f), .31f, .20f);
        var dirt = Material("Dry Dirt", new Color(.42f, .31f, .22f), .06f);
        var library = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;
        if (library.Find("Brand_seikol") == null)
            throw new InvalidOperationException("The typewriter needs the Seikol mark.");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Typewriter");
            SceneManager.MoveGameObjectToScene(root, scene);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MeshPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);

            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
            {
                if (part.name == "CarriageLeverBroken")
                {
                    part.sharedMaterials = new[] { steel, trim };
                    continue;
                }

                part.sharedMaterial = part.name switch
                {
                    "TypewriterHousing" => body,
                    "CarriageKnobs" or "RibbonSlot" => trim,
                    "FeetAndRoller" => rubber,
                    "ChromeTrim" or "Typebars" or "CarriageLeverIntact" => steel,
                    "Keyboard" => keys,
                    "TypedPage" => paper,
                    "Ribbon" => ribbon,
                    "TypewriterBadgePlate" => badge,
                    "TypewriterDirtLight" or "TypewriterDirtHeavy" => dirt,
                    _ => throw new InvalidOperationException($"Unexpected typewriter mesh [{part.name}].")
                };
            }

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(root.transform, false);
            var plate = parts["TypewriterBadgePlate"].bounds;
            mount.transform.SetLocalPositionAndRotation(
                new Vector3(plate.center.x, plate.center.y, plate.max.z + .001f), Quaternion.Euler(90f, 0, 0));
            mount.transform.localScale = new Vector3(1.18f, .93f, .93f);
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = library;
            brand.FindProperty("usePlate").boolValue = false;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(root.AddComponent<LootVisualState>());
            Assign("damagedParts", "CarriageLeverBroken", true);
            Assign("repairedParts", "CarriageLeverIntact", false);
            Assign("lightDirt", "TypewriterDirtLight", false);
            Assign("heavyDirt", "TypewriterDirtHeavy", false);
            state.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("Could not save the typewriter prefab.");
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

    private static Vector3 AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var items = data.FindProperty("items");
        var find = Entries(items).Select(item => (SearchItem)item.objectReferenceValue).FirstOrDefault(item => item.Id == Id);
        if (find == null)
        {
            var reference = (SearchItem)items.GetArrayElementAtIndex(0).objectReferenceValue;
            var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
            view.transform.SetParent(reference.transform.parent, false);
            view.transform.position = reference.transform.position + new Vector3(.8f, .20f, .16f);
            view.layer = reference.gameObject.layer;
            find = view.AddComponent<SearchItem>();

            var findData = new SerializedObject(find);
            findData.FindProperty("itemId").stringValue = Id;
            findData.FindProperty("bagLabel").stringValue = "Печатная машинка";
            findData.FindProperty("lampShell").arraySize = 0;
            findData.ApplyModifiedPropertiesWithoutUndo();
            items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        var body = find.GetComponent<Rigidbody>();
        body.mass = 5.4f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var bounds = GetBounds(find.gameObject, includeInactive: true);
        var box = find.GetComponent<BoxCollider>();
        box.size = 2f * Vector3.Max(find.transform.position - bounds.min, bounds.max - find.transform.position);
        return box.size;
    }

    private static void AddView(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var rotation = Quaternion.Euler(0, 164, 0);
        var existing = Entries(list).SingleOrDefault(item => item.FindPropertyRelative("key").stringValue == Id);
        if (existing != null)
        {
            var existingView = (GameObject)existing.FindPropertyRelative("view").objectReferenceValue;
            PlaceOnSurface(existingView);
            return;
        }

        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
        view.name = Id;
        view.transform.SetParent(station.transform, false);
        PlaceOnSurface(view);
        view.SetActive(false);

        var entry = list.GetArrayElementAtIndex(list.arraySize++);
        entry.FindPropertyRelative("key").stringValue = Id;
        entry.FindPropertyRelative("view").objectReferenceValue = view;
        var shell = entry.FindPropertyRelative("lampShell");
        if (shell != null)
            shell.arraySize = 0;
        data.ApplyModifiedPropertiesWithoutUndo();

        void PlaceOnSurface(GameObject model)
        {
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = rotation;
            model.transform.position += Vector3.up * (station.transform.position.y - GetBounds(model, includeInactive: true).min.y);
        }
    }

    private static void ImportModel(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        if (path == MarksPath)
            importer.preserveHierarchy = true;
        else
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
    }

    private static Texture2D LoadTexture(string name)
    {
        var path = Folder + "/Textures/" + name;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material Material(string name, Color color, float smoothness, float metallic = 0)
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
