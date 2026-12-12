using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorGasCan
{
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/GasCan";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/FuelFilm.shader");
        if (shader == null || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Check fuel film shader.");
        MaterialAt(Root + "/Resources/FuelFilm.mat", shader);
        var flame = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/FuelFlame.shader");
        if (flame == null || ShaderUtil.ShaderHasError(flame))
            throw new InvalidOperationException("Check fuel flame shader.");
        MaterialAt(Root + "/Resources/FuelFlame.mat", flame);
        BuildIcon();
        var can = BuildPrefab(false);
        var cube = BuildPrefab(true);
        foreach (var prefab in new[] { can, cube })
        {
            var id = prefab.GetComponent<SearchItem>().Id;
            var field = prefab == can ? "gasCan" : "lighter";
            foreach (var yard in new[] { "ContainerSearch", "SecondYard" })
                EditScene(yard, scene => AddFind(Find<SearchSession>(scene), prefab, id));
            EditScene("Home", scene => AddDisplay(Find<Workbench>(scene), "stockModels", prefab, id, field));
            EditScene("Trader", scene => AddDisplay(Find<CounterDisplay>(scene), "models", prefab, id, field));
        }
        return new { size = can.GetComponent<BoxCollider>().size.ToString("F5"),
            outlet = can.transform.Find("GasCanModel/Outlet").position.ToString("F5"),
            cube = cube.GetComponent<BoxCollider>().size.ToString("F5") };
    }

    private static void BuildIcon()
    {
        const string icons = Root + "/Resources/LootIcons/";
        var image = new Texture2D(96, 96);
        for (var y = 0; y < 96; y++)
        for (var x = 0; x < 96; x++)
        {
            var dx = x - 48;
            var top = 89 - Mathf.Abs(dx) * .5f;
            Color color = Mathf.Abs(dx) > 35 || y > top || y < top - 49 ? Color.clear :
                y > 54 + Mathf.Abs(dx) * .5f ? new Color32(255, 206, 91, 255) :
                dx < 0 ? new Color32(238, 142, 37, 255) : new Color32(170, 80, 18, 255);
            image.SetPixel(x, y, color);
        }
        System.IO.File.WriteAllBytes(icons + "lighter-a.png", image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
        AssetDatabase.ImportAsset(icons + "lighter-a.png");
        foreach (var name in new[] { "lighter-a", "gas-can-a" })
        {
            var icon = (TextureImporter)AssetImporter.GetAtPath(icons + name + ".png");
            icon.textureType = TextureImporterType.Sprite;
            icon.spriteImportMode = SpriteImportMode.Single;
            icon.alphaIsTransparency = true;
            icon.mipmapEnabled = false;
            icon.textureCompression = TextureImporterCompression.Uncompressed;
            icon.SaveAndReimport();
        }
    }

    private static Material MaterialAt(string path, Shader shader)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static GameObject BuildPrefab(bool lighter)
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var name = lighter ? "Lighter" : "GasCan";
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, preview);
            var material = MaterialAt($"{Folder}/UnityMaterials/{name}.mat", Shader.Find("Universal Render Pipeline/Lit"));
            Bounds bounds;
            if (lighter)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(cube, preview);
                cube.name = "LighterModel";
                UnityEngine.Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
                cube.transform.SetParent(root.transform, false);
                cube.transform.localScale = Vector3.one * .08f;
                material.color = new Color32(236, 142, 37, 255);
                cube.GetComponent<MeshRenderer>().sharedMaterial = material;
                bounds = new Bounds(Vector3.zero, cube.transform.localScale);
            }
            else
            {
                const string path = Folder + "/Export/GasCan.fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.importAnimation = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/GasCanBaseColor.png"));
                material.SetFloat("_Smoothness", .27f);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), preview);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.name = "GasCanModel";
                model.transform.SetParent(root.transform, false);
                var cap = model.transform.Find("Cap").GetComponent<Renderer>();
                bounds = cap.bounds;
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                {
                    renderer.sharedMaterial = material;
                    bounds.Encapsulate(renderer.bounds);
                }
                if (Vector3.Distance(bounds.size, new Vector3(.302f, .48f, .182f)) > .001f)
                    throw new InvalidOperationException($"Unexpected dimensions {bounds.size:F5}");
                model.transform.localPosition -= bounds.center;
                var outlet = new GameObject("Outlet").transform;
                outlet.SetParent(model.transform, false);
                outlet.position = cap.bounds.center - Vector3.up * .009f;
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            var body = root.AddComponent<Rigidbody>();
            body.mass = lighter ? .1f : 3f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<BoxCollider>().size = bounds.size;
            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = lighter ? "lighter-a" : "gas-can-a";
            item.FindProperty("bagLabel").stringValue = lighter ? "Зажигалка" : "Канистра";
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/Prefabs/{name}.prefab") ??
                throw new InvalidOperationException($"Cannot save {name}.");
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    private static void AddFind(SearchSession session, GameObject prefab, string id)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        var items = Entries(list).Select(entry => (SearchItem)entry.objectReferenceValue).ToArray();
        if (items.Any(item => item.Id == id))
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

    private static void AddDisplay(Component station, string field, GameObject prefab, string id, string tool)
    {
        var session = new SerializedObject(Find<SettlementSession>(station.gameObject.scene));
        session.FindProperty(tool).objectReferenceValue = prefab;
        session.ApplyModifiedPropertiesWithoutUndo();
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var entry = Entries(list).SingleOrDefault(value => value.FindPropertyRelative("key").stringValue == id);
        GameObject view;
        if (entry == null)
        {
            view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
            view.name = id;
            view.transform.SetParent(station.transform, false);
            view.SetActive(false);
            entry = list.GetArrayElementAtIndex(list.arraySize++);
            entry.FindPropertyRelative("key").stringValue = id;
            entry.FindPropertyRelative("view").objectReferenceValue = view;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            view = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;
        }
        view.transform.SetLocalPositionAndRotation(Vector3.up * (prefab.GetComponent<BoxCollider>().size.y * .5f), Quaternion.Euler(0f, 150f, 0f));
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
