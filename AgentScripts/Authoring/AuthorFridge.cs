using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorFridge
{
    private const string Root = "Assets/TrashHunter/";
    private const string Items = Root + "Content/Models/Items/";
    private const string Folder = Items + "Fridge/";
    private const string Id = "fridge-a";

    public static object Install()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        if (EditorApplication.isPlayingOrWillChangePlaymode || setup.Any(s => string.IsNullOrEmpty(s.path)) ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s => s.isDirty))
            throw new InvalidOperationException("Save all scenes and exit Play Mode first.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "Resources/LootIcons/" + Id + ".png");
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
                if (existing.Any(item => item.Id == Id)) continue;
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

    private static GameObject Build()
    {
        var enamel = Finish();
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Fridge");
            SceneManager.MoveGameObjectToScene(root, scene);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Export/Fridge.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Housing";
            model.transform.SetParent(root.transform, false);
            var doors = new SerializedObject(root.AddComponent<FridgeDoors>());
            var freezer = model.transform.Find("FreezerDoor");
            var cooler = model.transform.Find("CoolerDoor");
            var upper = freezer.GetComponent<Renderer>().bounds;
            var lower = cooler.GetComponent<Renderer>().bounds;
            var bounds = upper;
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
            {
                part.sharedMaterial = enamel;
                bounds.Encapsulate(part.bounds);
            }
            if (Vector3.Distance(bounds.size, new Vector3(.7083f, 1.63f, .6726f)) > .001f)
                throw new InvalidOperationException("Fridge scale: " + bounds);
            doors.FindProperty("freezer").objectReferenceValue = freezer;
            doors.FindProperty("cooler").objectReferenceValue = cooler;
            doors.FindProperty("dividerHeight").floatValue = (upper.min.y + lower.max.y) * .5f - bounds.center.y;
            doors.ApplyModifiedPropertiesWithoutUndo();
            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetPositionAndRotation(new Vector3(-.164f, 1.55f, .094f), Quaternion.identity);
            mount.transform.localScale = new Vector3(3.9f, 2.9f, 1f);
            mount.transform.SetParent(freezer, true);
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(Items + "Microwave/Export/MicrowaveMarks.fbx").transform;
            brand.ApplyModifiedPropertiesWithoutUndo();
            model.transform.localPosition -= bounds.center;
            root.AddComponent<BoxCollider>().size = bounds.size;
            var body = root.AddComponent<Rigidbody>();
            body.mass = 38f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = "Холодильник";
            item.FindProperty("lampShell").arraySize = 0;
            item.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, Folder + "Prefabs/Fridge.prefab") ??
                throw new InvalidOperationException("Failed to save Fridge.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static Material Finish()
    {
        var path = Folder + "Materials/FridgeEnamel.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Textures/Fridge.png"));
        material.SetFloat("_Smoothness", .24f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }
}