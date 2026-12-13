using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorLavaLamp
{
    private const string Id = "lava-lamp-a";
    private const string Root = "Assets/TrashHunter";
    private const string Items = Root + "/Content/Models/Items";
    private const string Folder = Items + "/LavaLamp";
    private const string ModelPath = Folder + "/Export/LavaLamp.fbx";
    private const string PrefabPath = Folder + "/Prefabs/LavaLamp.prefab";
    private static readonly Vector3 Size = new(.148f, .432f, .148f);

    public static object UpdatePrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return new { prefab = AssetDatabase.GetAssetPath(BuildModel()) };
    }

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return InstallLamp(BuildModel(), Id, Size, "Лавовая лампа", .86f, false);
    }

    internal static object InstallLamp(GameObject prefab, string id, Vector3 size, string label, float mass, bool bothYards)
    {
        var original = SceneManager.GetActiveScene();
        try
        {
            void Place(SearchSession session) => AddFind(session, prefab, id, label, mass, size);
            EditScene<SearchSession>("ContainerSearch", Place);
            if (bothYards)
                EditScene<SearchSession>("SecondYard", Place);
            EditScene<Workbench>("Home", station => AddDisplay(station, "stockModels", prefab, id, size));
            EditScene<CounterDisplay>("Trader", station => AddDisplay(station, "models", prefab, id, size));
        }
        finally
        {
            if (original.isLoaded)
                SceneManager.SetActiveScene(original);
        }

        var icon = (TextureImporter)AssetImporter.GetAtPath(Root + "/Resources/LootIcons/" + id + ".png");
        icon.textureType = TextureImporterType.Sprite;
        icon.spriteImportMode = SpriteImportMode.Single;
        icon.alphaIsTransparency = true;
        icon.mipmapEnabled = false;
        icon.textureCompression = TextureImporterCompression.Uncompressed;
        icon.SaveAndReimport();
        return new { prefab = AssetDatabase.GetAssetPath(prefab), colliderMeters = size.ToString("F4") };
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
        var enamel = Material("Plum enamel", new Color(.21f, .145f, .20f), .27f, .12f);
        var glass = Material("Smoky teal glass", new Color(.18f, .38f, .36f, .48f), .65f);
        glass.SetFloat("_Surface", 1);
        glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite", 0);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        glass.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(glass);
        AssetDatabase.SaveAssetIfDirty(glass);
        var wax = Material("Terracotta wax", new Color(.57f, .18f, .09f), .35f);
        var hotWax = Material("Glowing amber wax", new Color(.90f, .27f, .055f), .32f);
        hotWax.SetColor("_EmissionColor", new Color(1.02f, .24f, .035f));
        hotWax.EnableKeyword("_EMISSION");
        // URP validates the emission keyword against the material's emissive flags.
        hotWax.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        EditorUtility.SetDirty(hotWax);
        AssetDatabase.SaveAssetIfDirty(hotWax);
        var dark = Material("Charcoal fittings", new Color(.067f, .060f, .055f), .20f);
        var brass = Material("Tarnished brass", new Color(.48f, .385f, .245f), .33f, .25f);
        var dirt = Material("Dried mud", new Color(.145f, .092f, .049f), .09f);
        var wear = Material("Exposed enamel edge", new Color(.38f, .30f, .31f), .38f);

        const string marksPath = Items + "/Flashlight/Export/Lampochkin.fbx";
        var library = AssetDatabase.LoadAssetAtPath<GameObject>(marksPath).transform;
        var sourceMark = library.Find("Brand_lampochkin");
        if (sourceMark == null)
            throw new InvalidOperationException("The lava lamp needs the Lampochkin mark.");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(part => part.name);
            foreach (var part in parts.Values)
                part.sharedMaterial = part.name switch
                {
                    "LavaBase" or "LavaCap" => enamel,
                    "LavaVessel" => glass,
                    "LavaWaxPool" or "LavaWaxLower" or "LavaWaxMiddle" or "LavaWaxUpper" or "LavaWaxTip" => wax,
                    "LavaStopper" => dark,
                    "LavaBrandPlate" => brass,
                    "LavaDirtLight" or "LavaDirtHeavy" => dirt,
                    "LavaWear" => wear,
                    _ => throw new InvalidOperationException($"Unexpected lava lamp mesh [{part.name}].")
                };

            var colliderBounds = new Bounds(Vector3.zero, Size);
            var outside = parts.Values.Where(part =>
                !colliderBounds.Contains(part.bounds.min) || !colliderBounds.Contains(part.bounds.max)).ToArray();
            if (outside.Length > 0)
                throw new InvalidOperationException("Lava lamp meshes outside the collider: " +
                    string.Join(", ", outside.Select(part => $"{part.name} {part.bounds}")));

            var mark = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mark, scene);
            mark.transform.SetParent(model.transform, false);
            var badge = parts["LavaBrandPlate"].bounds;
            mark.transform.localPosition = badge.center;
            var sample = UnityEngine.Object.Instantiate(sourceMark, mark.transform, false);
            var ink = sample.GetComponentsInChildren<MeshRenderer>().Single(part => part.name.EndsWith("_Ink", StringComparison.Ordinal));
            mark.transform.localScale = Vector3.one * (.050f / ink.bounds.size.x);
            mark.transform.position += new Vector3(badge.center.x - ink.bounds.center.x,
                badge.center.y - ink.bounds.center.y, badge.max.z - ink.bounds.min.z + .0002f);
            UnityEngine.Object.DestroyImmediate(sample.gameObject);
            var brand = new SerializedObject(mark.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = library;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var cap = parts["LavaCap"].gameObject;
            var bulb = new GameObject("Lava bulb");
            SceneManager.MoveGameObjectToScene(bulb, scene);
            bulb.transform.SetParent(cap.transform, false);
            bulb.transform.position = model.transform.TransformPoint(new Vector3(0, -.055f, 0));
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.shadows = LightShadows.None;
            light.color = new Color(1f, .55f, .28f);
            light.intensity = .22f;
            light.range = .48f;

            var effect = new SerializedObject(cap.AddComponent<LavaLampEffect>());
            effect.FindProperty("hotWax").objectReferenceValue = hotWax;
            var blobs = effect.FindProperty("wax");
            var motion = new (string Name, Vector3 Travel, float Period, float Phase)[]
            {
                ("LavaWaxPool", Vector3.zero, 0, 0),
                ("LavaWaxLower", new Vector3(.003f, .024f, .003f), 9, .06f),
                ("LavaWaxMiddle", new Vector3(.003f, .017f, .003f), 11, .33f),
                ("LavaWaxUpper", new Vector3(.001f, .013f, .001f), 8, .63f),
                ("LavaWaxTip", Vector3.zero, 0, 0)
            };
            blobs.arraySize = motion.Length;
            for (var index = 0; index < motion.Length; index++)
            {
                var entry = motion[index];
                var blob = blobs.GetArrayElementAtIndex(index);
                blob.FindPropertyRelative("renderer").objectReferenceValue = parts[entry.Name];
                blob.FindPropertyRelative("travel").vector3Value = entry.Travel;
                blob.FindPropertyRelative("period").floatValue = entry.Period;
                blob.FindPropertyRelative("phase").floatValue = entry.Phase;
            }
            effect.ApplyModifiedPropertiesWithoutUndo();

            var state = new SerializedObject(model.AddComponent<LootVisualState>());
            Assign("damagedParts", "LavaStopper", true);
            Assign("repairedParts", "LavaCap", false);
            Assign("lightDirt", "LavaDirtLight", false);
            Assign("heavyDirt", "LavaDirtHeavy", false);
            state.ApplyModifiedPropertiesWithoutUndo();

            return PrefabUtility.SaveAsPrefabAsset(model, PrefabPath) ??
                throw new InvalidOperationException("Could not save the lava lamp prefab.");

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

    private static void AddFind(SearchSession session, GameObject prefab, string id, string name, float mass, Vector3 size)
    {
        var data = new SerializedObject(session);
        var list = data.FindProperty("items");
        var items = Entries(list).Select(item => (SearchItem)item.objectReferenceValue).ToArray();
        var find = items.SingleOrDefault(item => item.Id == id);
        if (find == null)
        {
            var reference = items[0];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, session.gameObject.scene);
            instance.transform.SetParent(reference.transform.parent, false);
            instance.transform.position = reference.transform.position + new Vector3(1.10f, .28f, .66f);
            instance.layer = reference.gameObject.layer;
            find = instance.AddComponent<SearchItem>();

            var item = new SerializedObject(find);
            item.FindProperty("itemId").stringValue = id;
            item.ApplyModifiedPropertiesWithoutUndo();
            list.GetArrayElementAtIndex(list.arraySize++).objectReferenceValue = find;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var label = new SerializedObject(find);
        label.FindProperty("bagLabel").stringValue = name;
        find.gameObject.SetActive(false);
        label.ApplyModifiedPropertiesWithoutUndo();
        var body = find.GetComponent<Rigidbody>();
        body.mass = mass;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        find.GetComponent<BoxCollider>().size = size;
    }

    private static void AddDisplay(Component station, string field, GameObject prefab, string id, Vector3 size)
    {
        var data = new SerializedObject(station);
        var list = data.FindProperty(field);
        var entry = Entries(list).SingleOrDefault(item => item.FindPropertyRelative("key").stringValue == id);
        GameObject instance;
        if (entry == null)
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station.gameObject.scene);
            instance.name = id;
            instance.transform.SetParent(station.transform, false);
            instance.SetActive(false);
            entry = list.GetArrayElementAtIndex(list.arraySize++);
            entry.FindPropertyRelative("key").stringValue = id;
            entry.FindPropertyRelative("view").objectReferenceValue = instance;
            var shell = entry.FindPropertyRelative("lampShell");
            if (shell != null)
                shell.arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        else
            instance = (GameObject)entry.FindPropertyRelative("view").objectReferenceValue;

        instance.transform.localRotation = Quaternion.Euler(0, 165, 0);
        instance.transform.localPosition = Vector3.up * (size.y * .5f);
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

public static class AuthorDeskLamp
{
    private const string Items = "Assets/TrashHunter/Content/Models/Items/";
    private const string Folder = Items + "DeskLamp/";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Any(scene => scene.isDirty || string.IsNullOrEmpty(scene.path)))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var name in new[] { "UnityMaterials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder(Folder + name))
                AssetDatabase.CreateFolder(Folder.TrimEnd('/'), name);

        const string modelPath = Folder + "Export/DeskLamp.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        importer.importAnimation = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
        const string path = Folder + "Textures/DeskLamp.png";
        var atlas = (TextureImporter)AssetImporter.GetAtPath(path);
        atlas.filterMode = FilterMode.Point;
        atlas.textureCompression = TextureImporterCompression.Uncompressed;
        atlas.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var enamel = Finish("Mustard enamel", texture, Color.black);
        var glow = Finish("Warm bulb", null, new Color(3f, 1.65f, .52f));
        var bounce = Finish("Warm reflector", texture, new Color(.78f, .39f, .10f));
        var scene = EditorSceneManager.NewPreviewScene();
        GameObject prefab;
        Vector3 size;
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), scene);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(r => r.name);
            var bounds = parts["Enamel"].bounds;
            foreach (var part in parts.Values)
            {
                part.sharedMaterial = enamel;
                bounds.Encapsulate(part.bounds);
            }
            size = bounds.size;
            if (bounds.center.magnitude > .001f || Vector3.Distance(size, new Vector3(.262f, .448f, .4216f)) > .001f)
                throw new InvalidOperationException("Unexpected lamp bounds " + bounds);

            var plate = parts["Nameplate"];
            plate.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Items + "LavaLamp/UnityMaterials/Tarnished brass.mat");
            var mount = new GameObject("Brand mount");
            SceneManager.MoveGameObjectToScene(mount, scene);
            mount.transform.SetParent(plate.transform, false);
            mount.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var library = AssetDatabase.LoadAssetAtPath<GameObject>(Items + "Flashlight/Export/Lampochkin.fbx").transform;
            var sample = UnityEngine.Object.Instantiate(library.Find("Brand_lampochkin"), mount.transform, false);
            var ink = sample.GetComponentsInChildren<MeshRenderer>().Single(r => r.name.EndsWith("_Ink", StringComparison.Ordinal));
            mount.transform.localScale = Vector3.one * (.049f / ink.bounds.size.x);
            mount.transform.position += plate.bounds.center - ink.bounds.center + plate.transform.up * .0014f;
            UnityEngine.Object.DestroyImmediate(sample.gameObject);
            var brand = new SerializedObject(mount.AddComponent<ItemBrandMount>());
            brand.FindProperty("library").objectReferenceValue = library;
            brand.ApplyModifiedPropertiesWithoutUndo();

            var spot = new GameObject("Desk light");
            SceneManager.MoveGameObjectToScene(spot, scene);
            spot.transform.SetParent(model.transform, false);
            spot.transform.localPosition = parts["Bulb"].bounds.center;
            spot.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -.883f, .469f));
            var beam = spot.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.lightmapBakeType = LightmapBakeType.Realtime;
            beam.spotAngle = 108f;
            beam.innerSpotAngle = 46f;
            beam.color = new Color(1f, .79f, .51f);
            beam.intensity = .55f;
            beam.range = 2.2f;
            beam.shadows = LightShadows.None;
            beam.enabled = false;
            var lever = parts["Switch"].transform;
            lever.localRotation = Quaternion.Euler(-28, 0, 0);
            var lamp = new SerializedObject(model.AddComponent<DeskLamp>());
            void Link(string key, UnityEngine.Object value) => lamp.FindProperty(key).objectReferenceValue = value;
            Link("beam", beam);
            Link("lever", lever);
            Link("bulb", parts["Bulb"]);
            Link("reflector", parts["Reflector"]);
            Link("enamel", enamel);
            Link("litBulb", glow);
            Link("litReflector", bounce);
            lamp.ApplyModifiedPropertiesWithoutUndo();
            prefab = PrefabUtility.SaveAsPrefabAsset(model, Folder + "Prefabs/DeskLamp.prefab") ??
                throw new InvalidOperationException("Could not save DeskLamp.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        return AuthorLavaLamp.InstallLamp(prefab, "desk-lamp-a", size, "Настольная лампа", 1.2f, true);
    }

    private static Material Finish(string name, Texture texture, Color emission)
    {
        var path = Folder + "UnityMaterials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        material.SetFloat("_Smoothness", .26f);
        if (emission != Color.black)
        {
            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }
}
