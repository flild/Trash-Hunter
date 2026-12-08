using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorEspressoMachine
{
    private const string Id = "espresso-machine-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/EspressoMachine";
    private const string ModelPath = Folder + "/Export/EspressoMachine.fbx";
    private const string PrefabPath = Folder + "/Prefabs/EspressoMachine.prefab";
    private static readonly Vector3 Size = new(.338f, .4124f, .5494f);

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
        var shell = Material("Satin case", new Color(.39f, .41f, .397f), .31f, .24f);
        var fittings = Material("Steel fittings", new Color(.49f, .51f, .48f), .45f, .38f);
        var dark = Material("Charcoal plastic", new Color(.054f, .061f, .057f), .20f);
        var gauge = Material("Gauge face", new Color(.53f, .49f, .35f), .24f);
        var dirt = Material("Coffee stains", new Color(.177f, .10f, .050f), .11f);
        var wear = Material("Steel wear", new Color(.25f, .26f, .23f), .16f);

        const string marksPath = Items + "/Microwave/Export/MicrowaveMarks.fbx";
        var library = AssetDatabase.LoadAssetAtPath<GameObject>(marksPath).transform;
        var sourceMark = library.Find("Brand_samsunduk");
        if (sourceMark == null)
            throw new InvalidOperationException("The espresso machine needs the Samsunduk mark.");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterial = part.name switch
                {
                    "EspressoHousing" => shell,
                    "EspressoFittings" or "EspressoTrayGrille" => fittings,
                    "EspressoGauge" => gauge,
                    "EspressoDirtLight" or "EspressoDirtHeavy" => dirt,
                    "EspressoWear" => wear,
                    "EspressoHandle" or "EspressoFeet" or "EspressoDripTray" or "EspressoTrayBase" or
                        "EspressoTrayRails" or "EspressoRightRail" or "EspressoBrandPlate" => dark,
                    _ => throw new InvalidOperationException($"Unexpected espresso machine mesh [{part.name}].")
                };

            var colliderBounds = new Bounds(Vector3.zero, Size);
            var outside = parts.Values.Where(part =>
                !colliderBounds.Contains(part.bounds.min) || !colliderBounds.Contains(part.bounds.max)).ToArray();
            if (outside.Length > 0)
                throw new InvalidOperationException("Espresso machine meshes outside the collider: " +
                    string.Join(", ", outside.Select(part => $"{part.name} {part.bounds}")));

            var mark = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mark, scene);
            mark.transform.SetParent(model.transform, false);
            var badge = parts["EspressoBrandPlate"].bounds;
            mark.transform.localPosition = badge.center;
            var sample = UnityEngine.Object.Instantiate(sourceMark, mark.transform, false);
            var ink = sample.GetComponentsInChildren<MeshRenderer>().Single(part => part.name.EndsWith("_Ink", StringComparison.Ordinal));
            mark.transform.localScale = Vector3.one * (.062f / ink.bounds.size.x);
            mark.transform.position += new Vector3(badge.center.x - ink.bounds.center.x,
                badge.center.y - ink.bounds.center.y, badge.max.z - ink.bounds.min.z + .0002f);
            UnityEngine.Object.DestroyImmediate(sample.gameObject);
            var brand = new SerializedObject(mark.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = library;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(model.AddComponent<LootVisualState>());
            Assign("damagedParts", "EspressoTrayRails", true);
            Assign("repairedParts", "EspressoDripTray", false);
            Assign("lightDirt", "EspressoDirtLight", false);
            Assign("heavyDirt", "EspressoDirtHeavy", false);
            state.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(model, PrefabPath) ??
                throw new InvalidOperationException("Could not save the espresso machine prefab.");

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

    private static Material Material(string name, Color color, float smoothness, float metallic = 0)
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
            instance.transform.position = reference.transform.position + new Vector3(1.37f, .30f, .68f);
            instance.layer = reference.gameObject.layer;
            find = instance.AddComponent<SearchItem>();

            var item = new SerializedObject(find);
            item.FindProperty("itemId").stringValue = Id;
            item.ApplyModifiedPropertiesWithoutUndo();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var label = new SerializedObject(find);
        label.FindProperty("bagLabel").stringValue = "Кофеварка";
        label.ApplyModifiedPropertiesWithoutUndo();
        var body = find.GetComponent<Rigidbody>();
        body.mass = 3.2f;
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

        instance.transform.localRotation = Quaternion.Euler(0, 162, 0);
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
