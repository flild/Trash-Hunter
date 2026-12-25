using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorStoneIdol
{
    private const string Id = "stone-idol";
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Content/Models/Items/StoneIdol";
    private const string ModelPath = Folder + "/Export/StoneIdol.fbx";
    private const string PrefabPath = Folder + "/Prefabs/StoneIdol.prefab";
    private static readonly Vector3 Size = new(.186f, .228f, .161f);

    public static object Install()
    {
        var prefab = BuildModel();
        EditScene<SearchSession>("ContainerSearch", session =>
        {
            var data = new SerializedObject(session);
            var list = data.FindProperty("items");
            var item = Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex)
                .Select(element => (SearchItem)element.objectReferenceValue)
                .SingleOrDefault(candidate => candidate.Id == Id);
            if (item == null)
            {
                var reference = (SearchItem)list.GetArrayElementAtIndex(0).objectReferenceValue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
                instance.transform.SetParent(reference.transform.parent, false);
                instance.layer = reference.gameObject.layer;
                item = instance.AddComponent<SearchItem>();
                list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = item;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var serialized = new SerializedObject(item);
            serialized.FindProperty("itemId").stringValue = Id;
            serialized.FindProperty("bagLabel").stringValue = "Каменный идол";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            item.GetComponent<BoxCollider>().size = Size;
            item.GetComponent<Rigidbody>().mass = .48f;
            item.GetComponent<Rigidbody>().collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            item.gameObject.SetActive(false);
        });
        EditScene<Workbench>("Home", station => AddDisplay(station, "stockModels", prefab));
        EditScene<CounterDisplay>("Trader", station => AddDisplay(station, "models", prefab));
        return new { prefab = PrefabPath, meters = Size.ToString("F3") };
    }

    public static object RebuildPrefab()
    {
        BuildModel();
        return new { prefab = PrefabPath };
    }

    private static GameObject BuildModel()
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
        icon.SaveAndReimport();
        foreach (var name in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + name)) AssetDatabase.CreateFolder(Folder, name);

        var colors = new (string Name, Color Color, float Smoothness)[]
        {
            ("Slate", Color.white, .19f),
            ("Clouded cornea", Color.white, .72f),
            ("Limbal ring", new Color(.275f, .145f, .060f), .60f),
            ("Iris shadow", new Color(.47f, .22f, .088f), .62f),
            ("Amber iris", new Color(.71f, .415f, .16f), .67f),
            ("Iris filaments", new Color(.86f, .61f, .26f), .67f),
            ("Deep pupil", new Color(.025f, .015f, .012f), .74f),
            ("Eye glint", new Color(.85f, .76f, .61f), .81f)
        };
        var materials = colors.ToDictionary(color => color.Name,
            color => Material(color.Name, color.Color, color.Smoothness));
        var slate = materials["Slate"];
        slate.SetTexture("_BaseMap", ImportTexture("IdolStoneColor", TextureImporterType.Default));
        slate.SetTexture("_BumpMap", ImportTexture("IdolStoneNormal", TextureImporterType.NormalMap));
        slate.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(slate);
        AssetDatabase.SaveAssetIfDirty(slate);

        var corneaMaterial = materials["Clouded cornea"];
        corneaMaterial.SetTexture("_BaseMap", ImportTexture("IdolSclera", TextureImporterType.Default));
        EditorUtility.SetDirty(corneaMaterial);
        AssetDatabase.SaveAssetIfDirty(corneaMaterial);

        foreach (var name in new[] { "Amber iris", "Iris filaments", "Eye glint" })
        {
            var wet = materials[name];
            wet.SetColor("_EmissionColor", wet.GetColor("_BaseColor").linear * .095f);
            wet.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(wet);
            AssetDatabase.SaveAssetIfDirty(wet);
        }
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterials = part.sharedMaterials.Select(material => materials[material.name]).ToArray();

            var cornea = parts["Cornea"];
            var front = (parts["Pupil"].bounds.center - cornea.transform.position).normalized;
            var socket = Pivot("Eye socket", model.transform, cornea.transform.position, Quaternion.LookRotation(front, Vector3.up));
            var gaze = Pivot("Gaze", socket, socket.position, socket.rotation);
            foreach (var mesh in new[] { "Cornea", "Iris", "Pupil", "Glint" })
                parts[mesh].transform.SetParent(gaze, true);
            var upper = Pivot("Upper eyelid hinge", socket, socket.position, socket.rotation);
            parts["UpperLid"].transform.SetParent(upper, true);
            var lower = Pivot("Lower eyelid hinge", socket, socket.position, socket.rotation);
            parts["LowerLid"].transform.SetParent(lower, true);
            var effectType = typeof(SearchItem).Assembly.GetType("TrashHunter.StoneIdol", throwOnError: true);
            var effect = new SerializedObject(model.AddComponent(effectType));
            effect.FindProperty("socket").objectReferenceValue = socket;
            effect.FindProperty("gaze").objectReferenceValue = gaze;
            effect.FindProperty("upperLid").objectReferenceValue = upper;
            effect.FindProperty("lowerLid").objectReferenceValue = lower;
            effect.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(model, PrefabPath);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static Texture2D ImportTexture(string name, TextureImporterType type)
    {
        var path = $"{Folder}/Export/{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Transform Pivot(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        var pivot = new GameObject(name).transform;
        SceneManager.MoveGameObjectToScene(pivot.gameObject, parent.gameObject.scene);
        pivot.SetParent(parent);
        pivot.SetPositionAndRotation(position, rotation);
        return pivot;
    }

    private static Material Material(string name, Color color, float smoothness)
    {
        var path = Folder + "/UnityMaterials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AddDisplay(Component station, string field, GameObject prefab)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var existing = Enumerable.Range(0, list.arraySize).Select(list.GetArrayElementAtIndex)
            .SingleOrDefault(element => element.FindPropertyRelative("key").stringValue == Id);
        if (existing != null)
        {
            ((GameObject)existing.FindPropertyRelative("view").objectReferenceValue).transform.localPosition =
                Vector3.up * (Size.y * .5f);
            return;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
        instance.transform.SetParent(station.transform, false);
        instance.transform.localPosition = Vector3.up * (Size.y * .5f);
        instance.transform.localRotation = Quaternion.Euler(0, 165, 0);
        instance.SetActive(false);
        var entry = list.GetArrayElementAtIndex(list.arraySize++);
        entry.FindPropertyRelative("key").stringValue = Id;
        entry.FindPropertyRelative("view").objectReferenceValue = instance;
        var shell = entry.FindPropertyRelative("lampShell");
        if (shell != null) shell.arraySize = 0;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EditScene<T>(string name, Action<T> edit) where T : Component
    {
        var path = $"{Root}/Scenes/{name}.unity";
        var scene = SceneManager.GetSceneByPath(path);
        var opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            edit(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Could not save {name}.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
