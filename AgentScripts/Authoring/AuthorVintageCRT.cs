using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using Object = UnityEngine.Object;

public static class AuthorVintageCRT
{
    private const string Id = "vintage-crt-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/VintageCRT";
    private const string ModelPath = Folder + "/Export/VintageCRT.fbx";
    private const string PrefabPath = Folder + "/Prefabs/VintageCRT.prefab";
    private const string FilmPath = Folder + "/Video/BigBuckBunny_320x180.mp4";
    private const string MarksPath = Items + "/ItemBrandMarks/Export/ItemBrandMarks.fbx";
    private static readonly Vector3 ColliderSize = new(.476f, .641f, .331f);

    public static object Install()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        if (EditorApplication.isPlayingOrWillChangePlaymode || setup.Any(s => string.IsNullOrEmpty(s.path)) ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var prefab = BuildModel();
        try
        {
            foreach (var yard in new[] { "ContainerSearch", "SecondYard" })
                EditScene(yard, scene => AddFind(Find<SearchSession>(scene), prefab));
            ImportIcon(prefab);
            return new { prefab = PrefabPath, colliderMeters = ColliderSize.ToString("F4") };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    private static GameObject BuildModel()
    {
        foreach (var name in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + name))
                AssetDatabase.CreateFolder(Folder, name);

        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.SaveAndReimport();

        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/VintageCRT_BaseColor.png");
        var surfaces = new Dictionary<string, Material>
        {
            ["Antenna_Base"] = Surface("Antenna Metal", new Color(.20f, .22f, .22f), .38f, .62f),
            ["Antenna_Left"] = Surface("Antenna Metal", new Color(.20f, .22f, .22f), .38f, .62f),
            ["Antenna_Right"] = Surface("Antenna Metal", new Color(.20f, .22f, .22f), .38f, .62f),
            ["Cabinet"] = Surface("Wood Cabinet", new Color(.27f, .13f, .055f), .30f, 0f, atlas),
            ["Channel_Knob"] = Surface("Controls Phenolic", new Color(.16f, .105f, .065f), .32f, 0f, atlas),
            ["CRT_Glass"] = Surface("Smoked Glass", new Color(.015f, .022f, .024f), .68f),
            ["Rear_Service_Panel"] = Surface("Back Phenolic", new Color(.08f, .065f, .055f), .32f, 0f, atlas),
            ["Rear_Vent_Grille"] = Surface("Vents And Feet", new Color(.06f, .055f, .05f), .27f),
            ["Repair_Label"] = Surface("Repair Paper", Color.white, .18f, 0f, atlas),
            ["Rubber_Feet"] = Surface("Vents And Feet", new Color(.06f, .055f, .05f), .27f),
            ["Volume_Knob"] = Surface("Controls Phenolic", new Color(.16f, .105f, .065f), .32f, 0f, atlas)
        };
        var screenMaterial = ScreenSurface();
        var film = AssetDatabase.LoadAssetAtPath<VideoClip>(FilmPath);
        if (film == null)
            throw new InvalidOperationException("Missing VintageCRT video clip: " + FilmPath);
        var library = AssetDatabase.LoadAssetAtPath<GameObject>(MarksPath).transform;

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("VintageCRT");
            SceneManager.MoveGameObjectToScene(root, scene);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);
            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterial = surfaces[part.name];
            parts["CRT_Glass"].sharedMaterial = screenMaterial;

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(model.transform, false);
            mount.transform.SetLocalPositionAndRotation(new Vector3(-.145f, -.13f, .158f),
                Quaternion.Euler(0f, 180f, 0f));
            mount.transform.localScale = Vector3.one * .62f;
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = library;
            brand.FindProperty("usePlate").boolValue = false;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var label = new GameObject("Common find label", typeof(TextMesh));
            SceneManager.MoveGameObjectToScene(label, scene);
            label.transform.SetParent(model.transform, false);
            label.transform.SetLocalPositionAndRotation(new Vector3(.11f, -.145f, .157f),
                Quaternion.Euler(0f, 180f, 0f));
            label.transform.localScale = Vector3.one * .006f;
            var labelText = label.GetComponent<TextMesh>();
            labelText.text = "ОБЩИЙ";
            labelText.fontSize = 96;
            labelText.characterSize = 1f;
            labelText.anchor = TextAnchor.MiddleCenter;
            labelText.alignment = TextAlignment.Center;
            labelText.color = new Color(.9f, .82f, .56f);

            var display = new SerializedObject(root.AddComponent<VintageCRTDisplay>());
            display.FindProperty("screen").objectReferenceValue = parts["CRT_Glass"];
            display.FindProperty("screenMaterial").objectReferenceValue = screenMaterial;
            display.FindProperty("film").objectReferenceValue = film;
            display.ApplyModifiedPropertiesWithoutUndo();

            var body = root.AddComponent<Rigidbody>();
            body.mass = 28f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = ColliderSize;
            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = "ЭЛТ-телевизор";
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            model.transform.localPosition = new Vector3(0f, -.13596f, -.00131f);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save VintageCRT prefab.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static Material Surface(string name, Color color, float smoothness, float metallic = 0, Texture texture = null)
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
        material.SetTexture("_BaseMap", texture);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static Material ScreenSurface()
    {
        var material = Surface("Screen", new Color(.012f, .016f, .018f), .70f);
        material.SetColor("_EmissionColor", new Color(.004f, .006f, .007f));
        material.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var items = data.FindProperty("items");
        if (Entries(items).Select(entry => (SearchItem)entry.objectReferenceValue).Any(item => item.Id == Id))
            return;
        var reference = (SearchItem)items.GetArrayElementAtIndex(0).objectReferenceValue;
        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
        view.name = Id;
        view.transform.SetParent(reference.transform.parent, false);
        view.transform.position = reference.transform.position;
        view.layer = reference.gameObject.layer;
        var find = view.GetComponent<SearchItem>();
        items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = find;
        data.ApplyModifiedPropertiesWithoutUndo();
        view.SetActive(false);
    }

    private static void ImportIcon(GameObject prefab)
    {
        const string path = Root + "/Resources/LootIcons/" + Id + ".png";
        var preview = new PreviewRenderUtility();
        var image = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        try
        {
            var model = Object.Instantiate(prefab);
            model.transform.rotation = Quaternion.Euler(0f, -25f, -8f);
            preview.AddSingleGO(model);
            preview.camera.orthographic = true;
            preview.camera.orthographicSize = .38f;
            preview.camera.transform.SetPositionAndRotation(new Vector3(0f, .2f, -.9f), Quaternion.identity);
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = Color.clear;
            preview.lights[0].transform.rotation = Quaternion.Euler(30f, 150f, 0f);
            preview.lights[0].intensity = 1.5f;
            preview.lights[1].intensity = .5f;
            preview.BeginPreview(new Rect(0f, 0f, 256f, 256f), GUIStyle.none);
            preview.Render(allowScriptableRenderPipeline: true);
            RenderTexture.active = (RenderTexture)preview.EndPreview();
            image.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0);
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
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static void EditScene(string name, Action<Scene> edit)
    {
        var path = $"{Root}/Scenes/{name}.unity";
        var original = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(path);
        var opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            edit(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(name);
        }
        finally
        {
            if (original.isLoaded) SceneManager.SetActiveScene(original);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
