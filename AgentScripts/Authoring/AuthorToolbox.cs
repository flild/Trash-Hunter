using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorToolbox
{
    private const string Id = "toolbox-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/Toolbox";
    private const string ModelPath = Folder + "/Export/Toolbox.obj";
    private const string PrefabPath = Folder + "/Prefabs/Toolbox.prefab";
    private static readonly Vector3 Size = new(.48f, .27f, .22f);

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
            EditScene<SearchSession>("ContainerSearch", session => AddFind(session, prefab));
            EditScene<Workbench>("Home", station => AddDisplay(station, "stockModels", prefab));
            EditScene<CounterDisplay>("Trader", station => AddDisplay(station, "models", prefab));
        }
        finally
        {
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
        }

        var iconPath = Root + "/Resources/LootIcons/" + Id + ".png";
        if (AssetImporter.GetAtPath(iconPath) is TextureImporter icon)
        {
            icon.textureType = TextureImporterType.Sprite;
            icon.spriteImportMode = SpriteImportMode.Single;
            icon.alphaIsTransparency = true;
            icon.mipmapEnabled = false;
            icon.textureCompression = TextureImporterCompression.Uncompressed;
            icon.SaveAndReimport();
        }
        return new { prefab = PrefabPath, colliderMeters = Size.ToString("F4") };
    }

    private static GameObject BuildModel()
    {
        foreach (var name in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + name))
                AssetDatabase.CreateFolder(Folder, name);

        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.importAnimation = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.globalScale = 1f;
        importer.SaveAndReimport();

        var red = Material("Hazard red enamel", new Color(.48f, .025f, .018f), .52f, .18f);
        var latch = Material("Latch steel", new Color(.20f, .22f, .21f), .34f, .65f);
        var wear = Material("Exposed red edge", new Color(.30f, .045f, .025f), .72f, .10f);
        var dirt = Material("Dried dirt", new Color(.16f, .085f, .035f), .90f, 0f);

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), preview);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var renderers = model.GetComponentsInChildren<MeshRenderer>().ToArray();
            if (renderers.Length == 0)
                throw new InvalidOperationException("Toolbox OBJ has no renderers.");
            foreach (var renderer in renderers)
                renderer.sharedMaterial = red;

            var bounds = new Bounds(new Vector3(0f, Size.y * .5f, 0f), Size);
            var outside = renderers.Where(part => !bounds.Contains(part.bounds.min) || !bounds.Contains(part.bounds.max)).ToArray();
            if (outside.Length > 0)
                throw new InvalidOperationException("Toolbox meshes outside collider: " + string.Join(", ", outside.Select(x => x.name)));

            var latchObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            latchObject.name = "ToolboxLatchBroken";
            SceneManager.MoveGameObjectToScene(latchObject, preview);
            latchObject.transform.SetParent(model.transform, false);
            latchObject.transform.localPosition = new Vector3(0, .128f, -.112f);
            latchObject.transform.localScale = new Vector3(.07f, .035f, .012f);
            latchObject.GetComponent<MeshRenderer>().sharedMaterial = wear;
            UnityEngine.Object.DestroyImmediate(latchObject.GetComponent<BoxCollider>());

            var repaired = GameObject.CreatePrimitive(PrimitiveType.Cube);
            repaired.name = "ToolboxLatchRepaired";
            SceneManager.MoveGameObjectToScene(repaired, preview);
            repaired.transform.SetParent(model.transform, false);
            repaired.transform.localPosition = new Vector3(0, .128f, -.112f);
            repaired.transform.localScale = new Vector3(.07f, .035f, .012f);
            repaired.GetComponent<MeshRenderer>().sharedMaterial = latch;
            UnityEngine.Object.DestroyImmediate(repaired.GetComponent<BoxCollider>());
            repaired.SetActive(false);

            var lightDirt = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lightDirt.name = "ToolboxDirtLight";
            SceneManager.MoveGameObjectToScene(lightDirt, preview);
            lightDirt.transform.SetParent(model.transform, false);
            lightDirt.transform.localPosition = new Vector3(0f, .12f, -.113f);
            lightDirt.transform.localScale = new Vector3(.28f, .075f, .002f);
            lightDirt.GetComponent<MeshRenderer>().sharedMaterial = dirt;
            UnityEngine.Object.DestroyImmediate(lightDirt.GetComponent<BoxCollider>());

            var heavyDirt = GameObject.CreatePrimitive(PrimitiveType.Cube);
            heavyDirt.name = "ToolboxDirtHeavy";
            SceneManager.MoveGameObjectToScene(heavyDirt, preview);
            heavyDirt.transform.SetParent(model.transform, false);
            heavyDirt.transform.localPosition = new Vector3(0f, .12f, -.114f);
            heavyDirt.transform.localScale = new Vector3(.34f, .12f, .002f);
            heavyDirt.GetComponent<MeshRenderer>().sharedMaterial = dirt;
            UnityEngine.Object.DestroyImmediate(heavyDirt.GetComponent<BoxCollider>());
            heavyDirt.SetActive(false);

            var state = new SerializedObject(model.AddComponent<LootVisualState>());
            state.FindProperty("damagedParts").objectReferenceValue = latchObject;
            state.FindProperty("repairedParts").objectReferenceValue = repaired;
            state.FindProperty("lightDirt").objectReferenceValue = lightDirt;
            state.FindProperty("heavyDirt").objectReferenceValue = heavyDirt;
            state.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(model, PrefabPath) ??
                throw new InvalidOperationException("Could not save toolbox prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material Material(string name, Color color, float smoothness, float metallic)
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
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AddFind(SearchSession session, GameObject prefab)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        var items = Entries(list).Select(item => (SearchItem)item.objectReferenceValue).ToArray();
        var find = items.SingleOrDefault(item => item.Id == Id);
        if (find == null)
        {
            var reference = items[0];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
            instance.transform.SetParent(reference.transform.parent, false);
            instance.transform.position = reference.transform.position + new Vector3(1.25f, .18f, .64f);
            instance.layer = reference.gameObject.layer;
            find = instance.AddComponent<SearchItem>();
            var item = new SerializedObject(find);
            item.FindProperty("itemId").stringValue = Id;
            item.ApplyModifiedPropertiesWithoutUndo();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var label = new SerializedObject(find);
        label.FindProperty("bagLabel").stringValue = "Металлический ящик";
        label.ApplyModifiedPropertiesWithoutUndo();
        var body = find.GetComponent<Rigidbody>();
        body.mass = 1.1f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var collider = find.GetComponent<BoxCollider>();
        collider.center = new Vector3(0f, Size.y * .5f, 0f);
        collider.size = Size;
    }

    private static void AddDisplay(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var entry = Entries(list).SingleOrDefault(item => item.FindPropertyRelative("key").stringValue == Id);
        GameObject instance;
        if (entry == null)
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
            instance.name = Id;
            instance.transform.SetParent(station.transform, false);
            instance.SetActive(false);
            entry = list.GetArrayElementAtIndex(list.arraySize++);
            entry.FindPropertyRelative("key").stringValue = Id;
            entry.FindPropertyRelative("view").objectReferenceValue = instance;
            var shell = entry.FindPropertyRelative("lampShell");
            if (shell != null) shell.arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else instance = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;
        instance.transform.localRotation = Quaternion.Euler(0, 165, 0);
        instance.transform.localPosition = Vector3.up * (Size.y * .5f);
    }

    private static IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static void EditScene<T>(string name, Action<T> edit) where T : Component
    {
        var path = $"{Root}/Scenes/{name}.unity";
        var scene = SceneManager.GetSceneByPath(path);
        var opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            edit(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Could not save {name}.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}