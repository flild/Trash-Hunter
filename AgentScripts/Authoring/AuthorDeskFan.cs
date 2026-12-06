using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorDeskFan
{
    private const string Id = "desk-fan-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/DeskFan";
    private const string ModelPath = Folder + "/Export/DeskFan.fbx";
    private const string PrefabPath = Folder + "/Prefabs/DeskFan.prefab";
    private static readonly Vector3 Size = new(.282f, .348f, .220f);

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

        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "/Resources/LootIcons/" + Id + ".png");
        icon.textureType = TextureImporterType.Sprite;
        icon.spriteImportMode = SpriteImportMode.Single;
        icon.alphaIsTransparency = true;
        icon.mipmapEnabled = false;
        icon.textureCompression = TextureImporterCompression.Uncompressed;
        icon.SaveAndReimport();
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
        importer.SaveAndReimport();
        const string atlasPath = Folder + "/Textures/DeskFanBaseColor.png";
        var textureImporter = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
        textureImporter.filterMode = FilterMode.Bilinear;
        textureImporter.wrapMode = TextureWrapMode.Clamp;
        textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
        textureImporter.SaveAndReimport();

        var surface = Material("Circulator", Color.white, .28f);
        surface.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath));
        AssetDatabase.SaveAssetIfDirty(surface);
        var dirt = Material("Dry dirt", new Color(.30f, .22f, .15f), .10f);
        var ink = Material("Badge ink", new Color(.84f, .83f, .68f), .12f);
        var plate = Material("Badge plate", new Color(.23f, .25f, .20f), .22f);
        var latch = Material("Guard latch", new Color(.18f, .19f, .17f), .26f);
        var fracture = Material("Fresh break", new Color(.58f, .57f, .51f), .15f);

        const string marksPath = Folder + "/Export/DeskFanMarks.fbx";
        var markImporter = (ModelImporter)AssetImporter.GetAtPath(marksPath);
        markImporter.importAnimation = false;
        markImporter.preserveHierarchy = true;
        markImporter.materialImportMode = ModelImporterMaterialImportMode.None;
        markImporter.SaveAndReimport();

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterials = Enumerable.Repeat(part.name switch
                {
                    "FanDirtLight" or "FanDirtHeavy" => dirt,
                    "FanLatch" or "FanLatchStub" => latch,
                    "FanLatchFracture" => fracture,
                    "FanBrandPlate" => plate,
                    _ => surface
                }, part.sharedMaterials.Length).ToArray();

            var colliderBounds = new Bounds(Vector3.zero, Size + Vector3.one * .001f);
            if (parts.Values.Any(part =>
                !colliderBounds.Contains(part.bounds.min) || !colliderBounds.Contains(part.bounds.max)))
                throw new InvalidOperationException("The fan collider needs to enclose both grille states.");

            var markAsset = AssetDatabase.LoadAssetAtPath<GameObject>(marksPath);
            var markLibrary = (GameObject)PrefabUtility.InstantiatePrefab(markAsset, scene);
            PrefabUtility.UnpackPrefabInstance(markLibrary, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            markLibrary.GetComponentsInChildren<MeshRenderer>().Single().sharedMaterial = ink;
            var shurup = markLibrary.GetComponentsInChildren<Transform>().Single(part => part.name == "Brand_shurup");
            if (shurup.parent != markLibrary.transform)
                shurup.SetParent(markLibrary.transform, true);
            if (shurup.childCount != 1)
                throw new InvalidOperationException("The desk fan needs the Shurup base mark.");
            var libraryPrefab = PrefabUtility.SaveAsPrefabAsset(markLibrary, Folder + "/Prefabs/DeskFanMarks.prefab");
            if (libraryPrefab == null)
                throw new InvalidOperationException("Could not save the base mark library.");

            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(model.transform, false);
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = libraryPrefab.transform;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(model.AddComponent<LootVisualState>());
            Assign("damagedParts", "FanGrilleLoose", true);
            Assign("repairedParts", "FanGrilleIntact", false);
            Assign("lightDirt", "FanDirtLight", false);
            Assign("heavyDirt", "FanDirtHeavy", false);
            state.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(model, PrefabPath) ??
                throw new InvalidOperationException("Could not save the desk fan prefab.");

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

    private static Material Material(string name, Color color, float smoothness)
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
        material.SetFloat("_Metallic", 0f);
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
            instance.transform.position = reference.transform.position + new Vector3(.94f, .20f, .44f);
            instance.layer = reference.gameObject.layer;
            find = instance.AddComponent<SearchItem>();

            var item = new SerializedObject(find);
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = "Настольный вентилятор";
            item.ApplyModifiedPropertiesWithoutUndo();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var body = find.GetComponent<Rigidbody>();
        body.mass = 1.65f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        find.GetComponent<BoxCollider>().size = Size;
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
            if (shell != null)
                shell.arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else
            instance = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;

        instance.transform.localRotation = Quaternion.Euler(0, 154, 0);
        instance.transform.localPosition = Vector3.up * (Size.y * .5f);
    }

    private static System.Collections.Generic.IEnumerable<SerializedProperty> Entries(SerializedProperty list) =>
        Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex);

    private static void EditScene<T>(string name, Action<T> edit) where T : Component
    {
        var path = $"{Root}/Scenes/{name}.unity";
        var scene = SceneManager.GetSceneByPath(path);
        var opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            edit(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single());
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
