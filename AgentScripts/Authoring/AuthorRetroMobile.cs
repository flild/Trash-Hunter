using System;
using System.IO;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorRetroMobile
{
    private const string Id = "retro-mobile-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/RetroMobile";
    private const string PrefabPath = Folder + "/Prefabs/RetroMobile.prefab";

    public static string Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        var prefab = BuildModel();
        foreach (var yard in new[] { "ContainerSearch", "SecondYard" })
            EditScene(yard, scene => AddFind(Find<SearchSession>(scene), prefab));
        EditScene("Home", scene => AddDisplay(Find<Workbench>(scene), "stockModels", prefab));
        EditScene("Trader", scene => AddDisplay(Find<CounterDisplay>(scene), "models", prefab));
        return PrefabPath;
    }

    private static GameObject BuildModel()
    {
        foreach (var name in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + name))
                AssetDatabase.CreateFolder(Folder, name);

        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/RetroPhone_texture.png");
        var label = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/RetroMobile_RepairLabel.png");
        var surfaces = new System.Collections.Generic.Dictionary<string, Material>
        {
            ["Mobile_Antenna"] = Surface("Antenna", new Color(.20f, .22f, .23f), .47f),
            ["Mobile_Battery_Polymer"] = Surface("Battery Polymer", new Color(.065f, .078f, .086f), .44f),
            ["Mobile_Key_Rubber"] = Surface("Key Rubber", Color.white, .22f, atlas),
            ["Mobile_LCD_Off"] = Surface("LCD Off", new Color(.055f, .075f, .067f), .68f),
            ["Mobile_Repair_Paper"] = Surface("Repair Paper", Color.white, .15f, label),
            ["Mobile_Shell"] = Surface("Shell", Color.white, .29f, atlas)
        };

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("RetroMobile");
            SceneManager.MoveGameObjectToScene(root, scene);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Export/RetroMobile.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterials = part.sharedMaterials.Select(material => surfaces[material.name]).ToArray();

            var antenna = model.GetComponentsInChildren<Transform>().Single(part => part.name == "Antenna");
            var animation = new SerializedObject(root.AddComponent<RetroMobileAntenna>());
            animation.FindProperty("antenna").objectReferenceValue = antenna;
            animation.FindProperty("extendedScale").vector3Value = antenna.localScale;
            animation.ApplyModifiedPropertiesWithoutUndo();

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(model.transform, false);
            mount.transform.SetLocalPositionAndRotation(new Vector3(0, .052f, .020f), Quaternion.Euler(0f, 180f, 0f));
            mount.transform.localScale = Vector3.one * .27f;
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(
                Items + "/ItemBrandMarks/Export/ItemBrandMarks.fbx").transform;
            brand.FindProperty("usePlate").boolValue = true;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the mobile phone prefab.");
            SaveIcon(root);
            return prefab;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static Material Surface(string name, Color color, float smoothness, Texture texture = null)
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
        material.SetTexture("_BaseMap", texture);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void SaveIcon(GameObject root)
    {
        const string path = Root + "/Resources/LootIcons/" + Id + ".png";
        const int size = 256;
        var preview = new PreviewRenderUtility();
        var previous = RenderTexture.active;
        var image = new Texture2D(size, size, TextureFormat.RGBA32, false);
        try
        {
            var model = Object.Instantiate(root);
            model.transform.rotation = Quaternion.Euler(0f, -20f, -16f);
            preview.AddSingleGO(model);
            var camera = preview.camera;
            camera.orthographic = true;
            camera.orthographicSize = .146f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, .034f, .65f), Quaternion.Euler(0f, 180f, 0f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            preview.lights[0].transform.rotation = Quaternion.Euler(30f, 160f, 0f);
            preview.lights[0].intensity = 1.4f;
            preview.lights[1].intensity = .55f;
            preview.ambientColor = new Color(.46f, .49f, .52f);
            preview.BeginPreview(new Rect(0f, 0f, size, size), GUIStyle.none);
            preview.Render(allowScriptableRenderPipeline: true);
            RenderTexture.active = (RenderTexture)preview.EndPreview();
            image.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(image);
            preview.Cleanup();
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var items = data.FindProperty("items");
        if (Enumerable.Range(0, items.arraySize).Any(i => ((SearchItem)items.GetArrayElementAtIndex(i).objectReferenceValue).Id == Id))
            return;

        var reference = (SearchItem)items.GetArrayElementAtIndex(0).objectReferenceValue;
        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
        view.name = Id;
        view.transform.SetParent(reference.transform.parent, false);
        view.transform.position = reference.transform.position;
        view.layer = reference.gameObject.layer;
        var find = view.AddComponent<SearchItem>();
        var body = view.GetComponent<Rigidbody>();
        body.mass = .28f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var box = view.GetComponent<BoxCollider>();
        box.center = new Vector3(0f, .0015f, -.002f);
        box.size = new Vector3(.048f, .198f, .054f);
        var fields = new SerializedObject(find);
        fields.FindProperty("itemId").stringValue = Id;
        fields.FindProperty("bagLabel").stringValue = "Телефон";
        fields.FindProperty("lampShell").arraySize = 0;
        fields.ApplyModifiedPropertiesWithoutUndo();
        items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = find;
        data.ApplyModifiedPropertiesWithoutUndo();
        view.SetActive(false);
    }

    private static void AddDisplay(Component display, string field, GameObject prefab)
    {
        var data = new SerializedObject(display);
        var models = data.FindProperty(field);
        if (Enumerable.Range(0, models.arraySize).Any(i => models.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue == Id))
            return;

        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, display.gameObject.scene);
        view.name = Id;
        view.transform.SetParent(display.transform, false);
        view.transform.SetLocalPositionAndRotation(new Vector3(0f, .097f, 0f), Quaternion.Euler(0f, 160f, 0f));
        view.SetActive(false);
        var entry = models.GetArrayElementAtIndex(models.arraySize++);
        entry.FindPropertyRelative("key").stringValue = Id;
        entry.FindPropertyRelative("view").objectReferenceValue = view;
        if (entry.FindPropertyRelative("lampShell") is { } shell)
            shell.arraySize = 0;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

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
