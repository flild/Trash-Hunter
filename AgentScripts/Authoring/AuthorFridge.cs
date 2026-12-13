using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorFridge
{
    public static object Install() => new ApplianceBuilder("Fridge", "fridge-a").Install();
}

public static class AuthorOven
{
    public static object Install() => new ApplianceBuilder("Oven", "oven-a").Install();
}

public static class AuthorWasher
{
    public static object Install() => new ApplianceBuilder("Washer", "washer-a").Install();
}

public static class AuthorGenerator
{
    public static object Install() => new ApplianceBuilder("Generator", "generator-a").Install();
}

internal sealed class ApplianceBuilder
{
    private const string Root = "Assets/TrashHunter/";
    private const string Items = Root + "Content/Models/Items/";
    private readonly string modelName;
    private readonly string folder;
    private readonly string id;
    private bool IsGenerator => id == "generator-a";
    private bool IsOven => id == "oven-a";
    private bool IsWasher => id == "washer-a";
    private bool IsFridge => id == "fridge-a";

    internal ApplianceBuilder(string modelName, string id)
    {
        this.modelName = modelName;
        this.id = id;
        folder = Items + modelName + "/";
    }

    internal object Install()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        if (EditorApplication.isPlayingOrWillChangePlaymode || setup.Any(s => string.IsNullOrEmpty(s.path)) ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s => s.isDirty))
            throw new InvalidOperationException("Save all scenes and exit Play Mode first.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "Resources/LootIcons/" + id + ".png");
        icon.textureType = TextureImporterType.Sprite;
        icon.spriteImportMode = SpriteImportMode.Single;
        icon.alphaIsTransparency = true;
        icon.mipmapEnabled = false;
        icon.textureCompression = TextureImporterCompression.Uncompressed;
        icon.SaveAndReimport();
        var prefab = Build();
        try
        {
            foreach (var yard in new[] { "ContainerSearch", "SecondYard" })
            {
                var scene = EditorSceneManager.OpenScene(Root + "Scenes/" + yard + ".unity");
                var session = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SearchSession>()).Single();
                var data = new SerializedObject(session);
                var items = data.FindProperty("items");
                var existing = Enumerable.Range(0, items.arraySize)
                    .Select(i => (SearchItem)items.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                if (existing.Any(item => item.Id == id)) continue;
                var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                view.transform.SetParent(existing[0].transform.parent, false);
                view.layer = existing[0].gameObject.layer;
                view.SetActive(false);
                items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = view.GetComponent<SearchItem>();
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(yard);
            }
            return prefab.GetComponent<BoxCollider>().size.ToString("F5");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    private GameObject Build()
    {
        var enamel = Finish();
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(modelName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Export/" + modelName + ".fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);
            var door = model.transform.Find(IsFridge ? "FreezerDoor" : "Door");
            var bounds = model.GetComponentInChildren<MeshRenderer>().bounds;
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (!IsFridge && part.transform == door)
                {
                    var glass = AssetDatabase.LoadAssetAtPath<Material>(Items + "Microwave/UnityMaterials/Door Glass.mat");
                    if (!glass) throw new InvalidOperationException("Missing door glass.");
                    part.sharedMaterials = new[] { enamel, glass };
                }
                else part.sharedMaterial = enamel;
                bounds.Encapsulate(part.bounds);
            }
            var size = IsGenerator ? new Vector3(.808f, .5555f, .44f) :
                IsWasher ? new Vector3(.68976f, .86879f, .72618f) :
                IsOven ? new Vector3(.8028f, .7945f, .6142f) : new Vector3(.7083f, 1.63f, .6726f);
            if (Vector3.Distance(bounds.size, size) > .001f)
                throw new InvalidOperationException(modelName + " scale: " + bounds);
            if (IsOven || IsWasher)
            {
                var hinge = new SerializedObject(IsWasher ? (GlassApplianceDoor)root.AddComponent<WasherDoor>() :
                    root.AddComponent<OvenDoor>());
                hinge.FindProperty("door").objectReferenceValue = door;
                hinge.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (IsFridge)
            {
                var doors = new SerializedObject(root.AddComponent<FridgeDoors>());
                var cooler = model.transform.Find("CoolerDoor");
                var upper = door.GetComponent<Renderer>().bounds;
                var lower = cooler.GetComponent<Renderer>().bounds;
                doors.FindProperty("freezer").objectReferenceValue = door;
                doors.FindProperty("cooler").objectReferenceValue = cooler;
                doors.FindProperty("dividerHeight").floatValue = (upper.min.y + lower.max.y) * .5f - bounds.center.y;
                doors.ApplyModifiedPropertiesWithoutUndo();
            }
            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetPositionAndRotation(IsGenerator ? new Vector3(.021f, .406f, .207f) :
                IsWasher ? new Vector3(.229f, .788f, .3395f) :
                IsOven ? new Vector3(-.19f, .043f, .009f) :
                new Vector3(-.164f, 1.55f, .094f), Quaternion.identity);
            mount.transform.localScale = IsGenerator ? new Vector3(2.5f, 2.2f, 1f) :
                IsWasher ? new Vector3(3.1f, 2.4f, 1f) : new Vector3(3.9f, 2.9f, 1f);
            mount.transform.SetParent(IsFridge ? door : model.transform, true);
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(Items + "Microwave/Export/MicrowaveMarks.fbx").transform;
            brand.ApplyModifiedPropertiesWithoutUndo();
            model.transform.localPosition -= bounds.center;
            root.AddComponent<BoxCollider>().size = bounds.size;
            var body = root.AddComponent<Rigidbody>();
            body.mass = IsGenerator ? 32f : IsWasher ? 55f : IsOven ? 32f : 38f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = id;
            item.FindProperty("bagLabel").stringValue = IsGenerator ? "Переносной генератор" :
                IsWasher ? "Стиральная машина" : IsOven ? "Духовка" : "Холодильник";
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, folder + "Prefabs/" + modelName + ".prefab") ??
                throw new InvalidOperationException("Failed to save " + modelName);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private Material Finish()
    {
        var path = folder + "Materials/" + modelName + "Enamel.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Textures/" + modelName + ".png"));
        material.SetTexture("_MainTex", material.GetTexture("_BaseMap"));
        material.SetFloat("_Smoothness", .24f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }
}