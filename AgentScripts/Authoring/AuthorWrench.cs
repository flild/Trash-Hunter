using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorWrench
{
    private const string Id = "wrench-a";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/Wrench";
    private const string MeshPath = Folder + "/Export/Wrench.fbx";
    private const string PrefabPath = Folder + "/Prefabs/Wrench.prefab";
    private const string MarksPath = Root + "/Content/Models/Items/ItemBrandMarks/Export/ItemBrandMarks.fbx";
    private static readonly Vector3 Size = new(.048f, .2404f, .012f);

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
            EditScene("Home", scene => AddView(Find<Workbench>(scene), "stockModels", prefab));
            EditScene("Trader", scene => AddView(Find<CounterDisplay>(scene), "models", prefab));
        }
        finally { if (original.isLoaded) SceneManager.SetActiveScene(original); }
        ImportIcon();
        return new { prefab = PrefabPath, colliderMeters = Size.ToString("F4") };
    }

    private static GameObject BuildModel()
    {
        foreach (var name in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + name)) AssetDatabase.CreateFolder(Folder, name);
        var importer = (ModelImporter)AssetImporter.GetAtPath(MeshPath);
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
        var steel = Material("Wrench steel", new Color(.43f, .46f, .45f), .45f, .45f);
        var stamp = Material("Worn jaw", new Color(.08f, .09f, .09f), .65f, .05f);
        var dirt = Material("Grip dirt", new Color(.23f, .115f, .051f), .90f, 0f);
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Wrench");
            SceneManager.MoveGameObjectToScene(root, scene);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MeshPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "WrenchBody";
            model.transform.SetParent(root.transform, false);
            var jawDamaged = SetFinish(model, "WrenchJawDamaged", steel);
            var jawRepaired = SetFinish(model, "WrenchJawRepaired", steel);
            var lightDirt = SetFinish(model, "WrenchDirtLight", dirt);
            var heavyDirt = SetFinish(model, "WrenchDirtHeavy", dirt);
            SetFinish(model, "WrenchSizeStamp", stamp);
            jawRepaired.SetActive(false);
            heavyDirt.SetActive(false);

            var visualBounds = Bounds(model);
            var allowedBounds = new Bounds(Vector3.up * (Size.y * .5f), Size + Vector3.one * .0002f);
            if (!allowedBounds.Contains(visualBounds.min) || !allowedBounds.Contains(visualBounds.max))
                throw new InvalidOperationException($"Wrench meshes must fit the authored collider. Measured {visualBounds:F4}.");

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(root.transform, false);
            mount.transform.SetLocalPositionAndRotation(new Vector3(0f, .155f, .0022f), Quaternion.Euler(90f, 0, 90f));
            mount.transform.localScale = Vector3.one * .19f;
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;
            brand.FindProperty("usePlate").boolValue = false;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(root.AddComponent<LootVisualState>());
            state.FindProperty("damagedParts").objectReferenceValue = jawDamaged;
            state.FindProperty("repairedParts").objectReferenceValue = jawRepaired;
            state.FindProperty("lightDirt").objectReferenceValue = lightDirt;
            state.FindProperty("heavyDirt").objectReferenceValue = heavyDirt;
            state.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Could not save the wrench prefab.");
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static GameObject SetFinish(GameObject model, string name, Material material)
    {
        var renderer = model.GetComponentsInChildren<MeshRenderer>(true).Single(part => part.name == name);
        renderer.sharedMaterial = material;
        return renderer.gameObject;
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        var find = Entries(list).Select(x => (SearchItem)x.objectReferenceValue).FirstOrDefault(x => x.Id == Id);
        if (find == null)
        {
            var reference = (SearchItem)list.GetArrayElementAtIndex(0).objectReferenceValue;
            var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
            view.transform.SetParent(reference.transform.parent, false);
            view.transform.position = reference.transform.position + new Vector3(.55f, .13f, .18f);
            view.layer = reference.gameObject.layer;
            find = view.AddComponent<SearchItem>();
            var item = new SerializedObject(find);
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = "Гаечный ключ";
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var body = find.GetComponent<Rigidbody>();
        body.mass = .18f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var box = find.GetComponent<BoxCollider>();
        box.center = new Vector3(0f, Size.y * .5f, 0f);
        box.size = Size;
    }

    private static void AddView(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var entry = Entries(list).SingleOrDefault(x => x.FindPropertyRelative("key").stringValue == Id);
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
            var shell = entry.FindPropertyRelative("lampShell");
            if (shell != null) shell.arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else view = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;
        view.transform.localPosition = Vector3.zero;
        view.transform.localRotation = Quaternion.Euler(0, 155, 0);
        view.transform.position += Vector3.up * (station.transform.position.y - Bounds(view).min.y);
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

    private static Material Material(string name, Color color, float smoothness, float metallic)
    {
        var path = $"{Folder}/UnityMaterials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path) ?? new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (AssetDatabase.GetAssetPath(material) == "") AssetDatabase.CreateAsset(material, path);
        material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", smoothness); material.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(material); AssetDatabase.SaveAssetIfDirty(material); return material;
    }

    private static Bounds Bounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
    private static IEnumerable<SerializedProperty> Entries(SerializedProperty list) => Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);
    private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<T>(true)).Single();
    private static void EditScene(string name, Action<Scene> edit)
    {
        var path = $"{Root}/Scenes/{name}.unity";
        var scene = SceneManager.GetSceneByPath(path);
        var opened = !scene.isLoaded; if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try { SceneManager.SetActiveScene(scene); edit(scene); EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Could not save {name}."); }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
