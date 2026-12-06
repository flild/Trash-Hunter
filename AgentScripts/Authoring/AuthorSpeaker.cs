using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;


public static class AuthorSpeaker
{
    private const string Id = "speaker-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/Speaker";
    private const string MeshPath = Folder + "/Export/Speaker.fbx";
    private const string PrefabPath = Folder + "/Prefabs/Speaker.prefab";
    private const string MarksPath = Items + "/ItemBrandMarks/Export/ItemBrandMarks.fbx";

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
        var cabinet = Material("Cabinet", new Color(.56f, .43f, .31f), .22f);
        cabinet.SetTexture("_BaseMap", LoadTexture("SpeakerCabinet.png"));
        var cloth = Material("Woven Cloth", new Color(.67f, .64f, .58f), .04f);
        cloth.SetTexture("_BaseMap", LoadTexture("SpeakerCloth.png"));
        var baffle = Material("Baffle", new Color(.038f, .034f, .032f), .08f);
        var cone = Material("Paper Cone", new Color(.16f, .14f, .11f), .12f);
        var badge = Material("Badge Plate", new Color(.77f, .65f, .47f), .43f, .08f);
        var dirt = Material("Dry Dirt", new Color(.34f, .265f, .19f), .06f);
        var library = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;
        if (library.Find("Brand_radioolly") == null)
            throw new InvalidOperationException("The speaker needs the Radioolly mark.");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Speaker");
            SceneManager.MoveGameObjectToScene(root, scene);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MeshPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);

            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterial = part.name switch
                {
                    "SpeakerHousing" => cabinet,
                    "GrilleTorn" or "GrilleIntact" => cloth,
                    "SpeakerBaffle" or "WooferSurround" => baffle,
                    "WooferCone" or "Tweeter" => cone,
                    "SpeakerBadgePlate" => badge,
                    "SpeakerDirtLight" or "SpeakerDirtHeavy" => dirt,
                    _ => throw new InvalidOperationException($"Unexpected speaker mesh [{part.name}].")
                };

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(root.transform, false);
            var plate = parts["SpeakerBadgePlate"].bounds;
            mount.transform.SetLocalPositionAndRotation(
                new Vector3(plate.center.x, plate.center.y, plate.center.z + .0015f), Quaternion.Euler(105f, 0, 0));
            mount.transform.localScale = new Vector3(1f, 1f, .85f);
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = library;
            brand.FindProperty("usePlate").boolValue = false;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(root.AddComponent<LootVisualState>());
            Assign("damagedParts", "GrilleTorn", true);
            Assign("repairedParts", "GrilleIntact", false);
            Assign("lightDirt", "SpeakerDirtLight", false);
            Assign("heavyDirt", "SpeakerDirtHeavy", false);
            state.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("Could not save the speaker prefab.");
            foreach (var material in new[] { cabinet, cloth, baffle, cone, badge, dirt })
                AssetDatabase.SaveAssetIfDirty(material);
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
            findData.FindProperty("bagLabel").stringValue = "Акустическая колонка";
            findData.FindProperty("lampShell").arraySize = 0;
            findData.ApplyModifiedPropertiesWithoutUndo();
            items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        var body = find.GetComponent<Rigidbody>();
        body.mass = 3.2f;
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
        var rotation = Quaternion.Euler(0, 171, 0);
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
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
    }

    private static Texture2D LoadTexture(string name)
    {
        var path = Folder + "/Textures/" + name;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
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
