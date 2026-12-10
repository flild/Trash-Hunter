using System;
using System.IO;
using System.Linq;
using UnityEditor;
using TrashHunter;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorSprayPaint
{
    private const string Folder = "Assets/TrashHunter/Content/Models/Items/SprayPaint";
    private const string ModelPath = Folder + "/Export/SprayPaint.fbx";
    private const string Scenes = "Assets/TrashHunter/Scenes/";
    private const string Icons = "Assets/TrashHunter/Resources/LootIcons/";

    private static readonly (string Id, string Suffix, string Label, Color32 Tint)[] Styles =
    {
        ("spray-paint-ochre", "", "Баллончик краски (охра)", new Color32(151, 110, 63, 255)),
        ("spray-paint-blue", "Blue", "Баллончик краски (синий)", new Color32(60, 109, 145, 255)),
        ("spray-paint-red", "Red", "Баллончик краски (красный)", new Color32(143, 64, 56, 255)),
    };

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run the spray paint authoring in Edit Mode with saved scenes.");

        Directory.CreateDirectory(Folder + "/Prefabs");
        Directory.CreateDirectory(Folder + "/UnityMaterials");
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        foreach (var resource in new[] { "LootCatalog", "Localization/ru", "Localization/en" })
            AssetDatabase.ImportAsset($"Assets/TrashHunter/Resources/{resource}.json",
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset("Assets/TrashHunter/Resources/SprayPaintMark.shader",
            ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var prefabs = Styles.Select(BuildCan).ToArray();
        EditScene("ContainerSearch", scene => AddFinds(scene, prefabs));
        EditScene("SecondYard", scene => AddFinds(scene, prefabs));
        EditScene("Home", scene => AddStock(Find<Workbench>(scene), "stockModels", prefabs));
        EditScene("Trader", scene => AddStock(Find<CounterDisplay>(scene), "models", prefabs));

        foreach (var style in Styles)
        {
            var path = Icons + style.Id + ".png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var icon = (TextureImporter)AssetImporter.GetAtPath(path);
            icon.textureType = TextureImporterType.Sprite;
            icon.spriteImportMode = SpriteImportMode.Single;
            icon.alphaIsTransparency = true;
            icon.mipmapEnabled = false;
            icon.SaveAndReimport();
        }

        return prefabs.Select(prefab => new
        {
            id = prefab.GetComponent<SearchItem>().Id,
            path = AssetDatabase.GetAssetPath(prefab),
            size = prefab.GetComponent<BoxCollider>().size.ToString("F5")
        }).ToArray();
    }

    private static GameObject BuildCan((string Id, string Suffix, string Label, Color32 Tint) style)
    {
        var name = "SprayPaint" + style.Suffix;
        var prefabPath = Folder + "/Prefabs/" + name + ".prefab";
        var color = ImportMap(name + "BaseColor", true);
        var surface = ImportMap("SprayPaintMetalSmoothness", false);
        var canMaterial = GetMaterial(name + "Body");
        canMaterial.SetTexture("_BaseMap", color);
        canMaterial.SetTexture("_MetallicGlossMap", surface);
        canMaterial.EnableKeyword("_METALLICSPECGLOSSMAP");
        canMaterial.SetFloat("_Smoothness", 1f);
        var capMaterial = GetMaterial(name + "Cap");
        capMaterial.SetColor("_BaseColor", style.Tint);
        capMaterial.SetFloat("_Smoothness", .19f);
        foreach (var material in new[] { canMaterial, capMaterial })
        {
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, preview);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "SprayPaintModel";
            model.transform.SetParent(root.transform, false);

            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length != 2)
                throw new InvalidOperationException("Expected one can body and one cap.");
            var can = renderers.Single(renderer => renderer.name == "CanBody");
            var cap = renderers.Single(renderer => renderer.name == "Cap");
            can.sharedMaterial = canMaterial;
            cap.sharedMaterial = capMaterial;
            var bounds = can.bounds;
            bounds.Encapsulate(cap.bounds);
            var expected = new Vector3(.06564f, .22864f, .06564f);
            if (Vector3.Distance(bounds.size, expected) > .001f ||
                cap.bounds.min.y > can.bounds.max.y + .001f ||
                cap.bounds.max.y <= can.bounds.max.y ||
                !can.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0))
                throw new InvalidOperationException($"Unexpected spray paint scale, UV or cap placement: {bounds.size:F5}.");

            model.transform.localPosition += Vector3.up * bounds.extents.y - bounds.center;
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * bounds.extents.y;
            collider.size = bounds.size;
            AddNozzle(model.transform, can.bounds.max.y);
            var physics = root.AddComponent<Rigidbody>();
            physics.mass = .34f;
            physics.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = style.Id;
            item.FindProperty("bagLabel").stringValue = style.Label;
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, prefabPath) ??
                throw new InvalidOperationException($"Could not save {prefabPath}.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void AddNozzle(Transform model, float top)
    {
        var nozzle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        SceneManager.MoveGameObjectToScene(nozzle, model.gameObject.scene);
        nozzle.name = "Nozzle";
        nozzle.transform.SetParent(model, false);
        nozzle.transform.position = new Vector3(0f, top + .006f, 0f);
        nozzle.transform.localScale = new Vector3(.018f, .006f, .018f);
        Object.DestroyImmediate(nozzle.GetComponent<Collider>());
        var material = GetMaterial("SprayPaintNozzle");
        material.SetColor("_BaseColor", new Color32(63, 64, 60, 255));
        material.SetFloat("_Smoothness", .25f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        nozzle.GetComponent<MeshRenderer>().sharedMaterial = material;
        nozzle.SetActive(false);
    }

    private static void AddFinds(Scene scene, GameObject[] prefabs)
    {
        var data = new SerializedObject(Find<SearchSession>(scene));
        var list = data.FindProperty("items");
        var reference = (SearchItem)list.GetArrayElementAtIndex(0).objectReferenceValue;
        foreach (var prefab in prefabs)
        {
            var id = prefab.GetComponent<SearchItem>().Id;
            if (Entries(list).Any(entry => ((SearchItem)entry.objectReferenceValue).Id == id))
                continue;
            var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            view.transform.SetParent(reference.transform.parent, false);
            view.layer = reference.gameObject.layer;
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = view.GetComponent<SearchItem>();
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddStock(Component station, string field, GameObject[] prefabs)
    {
        var scene = station.gameObject.scene;
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        foreach (var prefab in prefabs)
        {
            var id = prefab.GetComponent<SearchItem>().Id;
            var entry = Entries(list).FirstOrDefault(candidate => candidate.FindPropertyRelative("key").stringValue == id);
            GameObject view;
            if (entry == null)
            {
                view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                view.name = id;
                view.transform.SetParent(station.transform, false);
                entry = list.GetArrayElementAtIndex(list.arraySize++);
                entry.FindPropertyRelative("key").stringValue = id;
                entry.FindPropertyRelative("view").objectReferenceValue = view;
                entry.FindPropertyRelative("lampShell")?.ClearArray();
            }
            else
                view = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;

            view.transform.localRotation = Quaternion.Euler(0f, 160f, 0f);
            var body = view.GetComponent<Rigidbody>();
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            var collider = view.GetComponent<BoxCollider>();
            collider.enabled = false;
            foreach (var changed in new UnityEngine.Object[] { view.transform, body, collider })
                PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
            view.SetActive(false);
        }
        data.ApplyModifiedPropertiesWithoutUndo();

        var settlement = new SerializedObject(Find<SettlementSession>(scene));
        var cans = settlement.FindProperty("paintCans");
        cans.arraySize = prefabs.Length;
        for (var index = 0; index < prefabs.Length; index++)
            cans.GetArrayElementAtIndex(index).objectReferenceValue = prefabs[index];
        settlement.ApplyModifiedPropertiesWithoutUndo();
    }

    private static System.Collections.Generic.IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static void EditScene(string name, Action<Scene> edit)
    {
        var path = Scenes + name + ".unity";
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

    private static Texture2D ImportMap(string name, bool sRgb)
    {
        var path = $"{Folder}/Textures/{name}.png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = sRgb;
        importer.alphaSource = sRgb ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        importer.wrapModeU = TextureWrapMode.Repeat;
        importer.wrapModeV = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = 512;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material GetMaterial(string name)
    {
        var path = $"{Folder}/UnityMaterials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("URP Lit shader is unavailable.");
        var material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
