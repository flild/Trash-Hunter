using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorRotaryPhone
{
    private const string Id = "rotary-phone-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/RotaryPhone";
    private const string MeshPath = Folder + "/Export/RotaryPhone.fbx";
    private const string PrefabPath = Folder + "/Prefabs/RotaryPhone.prefab";
    private const string MarksPath = Folder + "/Export/RotaryPhoneMark.fbx";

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

        var body = Material("Ivory Plastic", new Color(.70f, .61f, .47f), .28f);
        var trim = Material("Cradle Plastic", new Color(.49f, .39f, .28f), .21f);
        var dark = Material("Dark Rubber", new Color(.16f, .15f, .13f), .10f);
        var wheel = Material("Satin Dial", new Color(.40f, .40f, .38f), .55f);
        wheel.SetFloat("_Metallic", .60f);
        var card = Material("Number Card", new Color(.72f, .68f, .60f), .12f);
        var cord = Material("Cord Jacket", new Color(.39f, .29f, .19f), .25f);
        var core = Material("Exposed Wire", new Color(.68f, .38f, .19f), .42f);
        var dirt = Material("Dry Dirt", new Color(.32f, .24f, .15f), .05f);
        var plasticMap = Texture("PhonePlastic.jpg");
        var normalMap = Texture("PhoneNormal.jpg", TextureImporterType.NormalMap);
        foreach (var surface in new[] { body, trim })
        {
            surface.SetTexture("_BaseMap", plasticMap);
            surface.SetTexture("_BumpMap", normalMap);
            surface.SetFloat("_BumpScale", .30f);
            surface.EnableKeyword("_NORMALMAP");
        }
        card.SetTexture("_BaseMap", Texture("PhoneDial.jpg"));

        var badge = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;
        var mark = badge.Find("Brand_zvonko");
        if (mark == null)
            throw new InvalidOperationException("The phone needs the Zvonko mark.");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("RotaryPhone");
            SceneManager.MoveGameObjectToScene(root, scene);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MeshPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);

            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterial = part.name switch
                {
                    "PhoneHousing" or "HandsetShell" => body,
                    "CradleTrim" or "HandsetCaps" => trim,
                    "Feet" or "HandsetSlots" => dark,
                    "FingerWheel" => wheel,
                    "NumberCard" => card,
                    "CordBroken" or "CordBodyEnd" or "CordRepaired" => cord,
                    "PhoneDirtLight" or "PhoneDirtHeavy" => dirt,
                    _ when part.name.StartsWith("Wire_", StringComparison.Ordinal) => core,
                    _ => throw new InvalidOperationException($"Unexpected phone mesh [{part.name}].")
                };

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(model.transform, false);
            // The badge sits on the narrow ledge between the cradle and number disk.
            mount.transform.localPosition = new Vector3(-.00937f, .03053f, .02107f);
            mount.transform.localScale = Vector3.one * .59f;
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = badge;
            brand.FindProperty("usePlate").boolValue = true;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(root.AddComponent<LootVisualState>());
            Assign("damagedParts", "CordBroken", true);
            Assign("repairedParts", "CordRepaired", false);
            Assign("lightDirt", "PhoneDirtLight", false);
            Assign("heavyDirt", "PhoneDirtHeavy", false);
            state.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("Could not save the rotary phone prefab.");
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
            findData.FindProperty("bagLabel").stringValue = "Телефон";
            findData.FindProperty("lampShell").arraySize = 0;
            findData.ApplyModifiedPropertiesWithoutUndo();
            items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        var body = find.GetComponent<Rigidbody>();
        body.mass = 1.15f;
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
        var rotation = Quaternion.Euler(0, 150, 0);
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
        if (path == MeshPath)
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
        else
            importer.preserveHierarchy = true;
        importer.SaveAndReimport();
    }

    private static Texture2D Texture(string name, TextureImporterType type = TextureImporterType.Default)
    {
        var path = Folder + "/Textures/" + name;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        importer.maxTextureSize = 512;
        importer.filterMode = FilterMode.Bilinear;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
