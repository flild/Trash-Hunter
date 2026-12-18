using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorFireExtinguisher
{
    private const string Id = "fire-extinguisher-a";
    private const string Label = "Огнетушитель";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/FireExtinguisher";
    private const string ModelPath = Folder + "/Export/FireExtinguisher.fbx";
    private const string PrefabPath = Folder + "/Prefabs/FireExtinguisher.prefab";
    private static readonly Vector3 Size = new(.20106f, .45262f, .11804f);

    public static object ShareAcrossYards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Edit Mode required.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) throw new InvalidOperationException("Missing extinguisher prefab.");
        foreach (var yard in new[] { "ContainerSearch", "ResidentialYard" })
        {
            var scene = SceneManager.GetSceneByName(yard);
            if (scene.isLoaded && scene.isDirty) throw new InvalidOperationException($"Unsaved {yard}.");
            EditScene(yard, target => AddFind(Find<SearchSession>(target), prefab));
        }
        return "Extinguisher available in all search yards.";
    }

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "/Resources/LootIcons/" + Id + ".png");
        icon.textureType = TextureImporterType.Sprite;
        icon.spriteImportMode = SpriteImportMode.Single;
        icon.alphaIsTransparency = true;
        icon.mipmapEnabled = false;
        icon.textureCompression = TextureImporterCompression.Uncompressed;
        icon.SaveAndReimport();

        BuildFoam();
        var prefab = BuildPrefab();
        EditScene("SecondYard", scene => AddFind(Find<SearchSession>(scene), prefab));
        EditScene("Home", scene => AddDisplay(Find<Workbench>(scene), "stockModels", prefab));
        EditScene("Trader", scene => AddDisplay(Find<CounterDisplay>(scene), "models", prefab));
        return new { prefab = PrefabPath, size = prefab.GetComponent<BoxCollider>().size.ToString("F5"),
            outlet = prefab.transform.Find("FireExtinguisherModel/Outlet").position.ToString("F5") };
    }

    private static void BuildFoam()
    {
        const string path = Root + "/Resources/ExtinguisherFoam.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Resources.Load<Material>("SearchDust"));
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.AddObjectToAsset(new Texture2D(64, 64, TextureFormat.RGBA32, true)
                { name = "Foam bubbles", wrapMode = TextureWrapMode.Clamp }, material);
        }
        var map = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Texture2D>().Single();
        for (var y = 0; y < map.height; y++)
        for (var x = 0; x < map.width; x++)
        {
            var uv = new Vector2(x - 31.5f, y - 31.5f) / 32f;
            var alpha = Mathf.InverseLerp(.98f, .67f, uv.magnitude);
            var shade = Mathf.Clamp01(.93f + .12f * uv.y - .17f * uv.sqrMagnitude);
            map.SetPixel(x, y, new Color(shade, shade + .035f, shade + .055f, alpha));
        }
        map.Apply();
        material.SetTexture("_BaseMap", map);
        material.SetTexture("_MainTex", map);
        EditorUtility.SetDirty(map);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
    }

    private static GameObject BuildPrefab()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        var material = BuildMaterial();
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("FireExtinguisher");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "FireExtinguisherModel";
            model.transform.SetParent(root.transform, false);
            var renderer = model.GetComponentsInChildren<MeshRenderer>().Single();
            renderer.sharedMaterial = material;
            var bounds = renderer.bounds;
            if (Vector3.Distance(bounds.size, Size) > .001f ||
                !renderer.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                throw new InvalidOperationException($"Unexpected extinguisher dimensions or UVs: {bounds.size:F5}.");

            model.transform.localPosition -= bounds.center;
            var tip = new GameObject("Outlet").transform;
            tip.SetParent(model.transform, false);
            // The outlet faces +X after FBX import. Average the welded rim, ignoring UV splits.
            var ring = renderer.GetComponent<MeshFilter>().sharedMesh.vertices
                .Select(renderer.transform.TransformPoint).Where(v => v.x > Size.x * .5f - .0001f)
                .Distinct().ToArray();
            if (ring.Length < 8)
                throw new InvalidOperationException("Missing outlet rim.");
            tip.position = ring.Aggregate(Vector3.zero, (sum, v) => sum + v) / ring.Length;
            var body = root.AddComponent<Rigidbody>();
            body.mass = 3f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var collider = root.AddComponent<BoxCollider>();
            collider.size = bounds.size;

            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = Label;
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ??
                throw new InvalidOperationException("Could not save the extinguisher prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material BuildMaterial()
    {
        const string texturePath = Folder + "/Textures/FireExtinguisherBaseColor.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();

        const string path = Folder + "/UnityMaterials/FireExtinguisher.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Smoothness", .24f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        var items = Entries(list).Select(entry => (SearchItem)entry.objectReferenceValue).ToArray();
        if (items.Any(item => item.Id == Id))
            return;

        var reference = items[0];
        var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
        view.transform.SetParent(reference.transform.parent, false);
        view.transform.position = reference.transform.position + new Vector3(.38f, .15f, .31f);
        view.layer = reference.gameObject.layer;
        view.SetActive(false);
        list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = view.GetComponent<SearchItem>();
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddDisplay(Component station, string field, GameObject prefab)
    {
        var session = new SerializedObject(Find<SettlementSession>(station.gameObject.scene));
        session.FindProperty("extinguisher").objectReferenceValue = prefab;
        session.ApplyModifiedPropertiesWithoutUndo();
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
        view.transform.SetLocalPositionAndRotation(Vector3.up * (Size.y * .5f), Quaternion.Euler(0f, 166f, 0f));
        var body = view.GetComponent<Rigidbody>();
        body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        body.isKinematic = true;
        var box = view.GetComponent<BoxCollider>();
        box.enabled = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(view.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        PrefabUtility.RecordPrefabInstancePropertyModifications(box);
    }

    private static IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static T Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static void EditScene(string name, Action<Scene> edit)
    {
        var path = $"{Root}/Scenes/{name}.unity";
        var original = SceneManager.GetActiveScene();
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
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
