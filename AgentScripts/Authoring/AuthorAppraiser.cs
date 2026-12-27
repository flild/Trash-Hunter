using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AuthorAppraiser
{
    private const string ScenePath = "Assets/TrashHunter/Scenes/Appraiser.unity";
    private const string Content = "Assets/TrashHunter/Content/";

    public static object Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            throw new InvalidOperationException("Create the appraiser once from Edit Mode.");

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var plaster = Load<Material>("Home/Limewashed plaster.mat");
            var paint = Load<Material>("Home/Worn oil paint.mat");
            var concrete = Load<Material>("Home/Worn screed.mat");
            var wood = Load<Material>("Search/Materials/Weathered_Timber.mat");
            var steel = Load<Material>("Search/Materials/Dark_Metal.mat");
            var opal = Load<Material>("Home/Lit opal glass.mat");

            var room = Group(null, "Collector");
            Box(room, "Concrete floor", new(0, -.10f, 0), new(5.6f, .20f, 5.8f), concrete);
            Box(room, "Ceiling", new(0, 2.85f, 0), new(5.6f, .14f, 5.8f), plaster);
            foreach (var side in new[] { -1, 1 })
            {
                var x = side * 2.72f;
                Box(room, "Side wall", new(x, 1.40f, 0), new(.16f, 2.8f, 5.8f), plaster);
                Box(room, "Worn wall paint", new(x - side * .085f, .51f, 0), new(.025f, 1.02f, 5.60f), paint, false);
            }
            Box(room, "Rear wall", new(0, 1.40f, 2.82f), new(5.30f, 2.80f, .16f), plaster);
            Box(room, "Rear wall paint", new(0, .51f, 2.728f), new(5.25f, 1.02f, .025f), paint, false);
            Box(room, "Entrance wall", new(0, 1.40f, -2.82f), new(5.30f, 2.80f, .16f), plaster);

            var exit = Group(room, "Exit", new(-.85f, 0, -2.63f));
            Box(exit, "Frame", new(0, 1.08f, -.07f), new(1.25f, 2.16f, .18f), wood);
            Box(exit, "Door", new(0, 1.025f, .03f), new(1.08f, 2.05f, .08f), paint);
            Box(exit, "Push plate", new(-.34f, 1.00f, .08f), new(.12f, .22f, .025f), steel);
            Box(exit, "Handle", new(-.30f, 1.03f, .12f), new(.18f, .05f, .09f), wood);

            var felt = Load<Material>("Home/Patchwork green canvas.mat");
            var cloth = Load<Material>("Home/Faded brick canvas.mat");
            var paper = Load<Material>("Home/Old ticking.mat");
            Box(room, "Rug border", new(0, .003f, -.8f), new(1.95f, .006f, 2.82f), cloth, false);
            Box(room, "Woven runner", new(0, .008f, -.8f), new(1.82f, .006f, 2.69f), felt, false);
            foreach (var x in new[] { -.83f, .83f })
                Box(room, "Rug edging", new(x, .012f, -.8f), new(.02f, .005f, 2.66f), paper, false);

            var bench = Group(room, "Appraisal Desk", new(0, 0, .75f));
            var top = Model(bench, "Environment/HomeWorkbench/Export/HomeWorkbench.fbx", Vector3.zero, .96f);
            Box(bench, "Desk footprint", bench.InverseTransformPoint(top.center), top.size, null);
            Model(bench, "Items/DeskLamp/Export/DeskLamp.fbx", new(-.67f, .97f, .07f), .46f, -35);
            Model(bench, "Items/RotaryPhone/Export/RotaryPhone.fbx", new(.69f, .97f, .07f), .18f, 16);
            Box(bench, "Felt pad", new(0, .968f, -.05f), new(.96f, .016f, .53f), felt, false);
            Model(bench, "Items/Radio/Export/Radio.fbx", new(-.24f, .977f, -.02f), .16f, -18);
            var ledger = Group(bench, "Series register", new(.20f, .98f, -.07f));
            ledger.localRotation = Quaternion.Euler(0, 8, 0);
            Box(ledger, "Binding", Vector3.zero, new(.39f, .01f, .28f), cloth, false);
            foreach (var side in new[] { -1, 1 })
            {
                Box(ledger, "Paper", new(side * .095f, .013f, 0), new(.18f, .02f, .26f), plaster, false);
                for (int i = 0; i < 10; i++)
                    Box(ledger, "Ruled line", new(side * .095f, .024f, .10f - i * .021f), new(.145f, .001f, .002f), paint, false);
            }
            Box(ledger, "Pencil", new(.022f, .03f, 0), new(.009f, .009f, .18f), wood, false);

            var archive = Group(room, "Radio archive", new(0, 0, 2.36f));
            for (var bay = -1; bay <= 1; bay++)
            {
                var shelf = Group(archive, "Display bay", new(1.55f * bay, 0, 0));
                Box(shelf, "Backing", new(0, 1.09f, .27f), new(1.52f, 2.18f, .06f), paint);
                foreach (var side in new[] { -1, 1 })
                    Box(shelf, "Upright", new(.74f * side, 1.09f, 0), new(.055f, 2.18f, .55f), wood);
                foreach (var y in new[] { .12f, .62f, 1.12f, 1.62f, 2.14f })
                    Box(shelf, "Shelf", new(0, y, 0), new(1.48f, .05f, .54f), wood);
                for (var i = 0; i < 6; i++)
                {
                    var x = (i - 2.5f) * .23f;
                    Box(shelf, "Catalogue drawer", new(x, .37f, 0), new(.216f, .42f, .51f), wood, false);
                    Box(shelf, "Index card", new(x, .42f, -.26f), new(.135f, .071f, .01f), paper, false);
                    Box(shelf, "Pull", new(x, .29f, -.28f), new(.08f, .025f, .06f), steel, false);
                }
                var finds = new[] { "Radio", "RotaryPhone", "AlarmClock", "CassetteRecorder", "HandheldRadio", "PortableCassettePlayer" };
                for (int i = 0; i < 6; i++)
                {
                    var id = finds[(i + 2 * (bay + 1)) % finds.Length];
                    var x = i % 2 == 0 ? -.35f : .35f;
                    var y = .645f + .5f * (i / 2);
                    var height = id == "CassetteRecorder" ? .16f : id == "HandheldRadio" ? .34f : .22f;
                    Model(shelf, $"Items/{id}/Export/{id}.fbx", new(x, y, 0), height, bay * 7 + x * 10);
                    Box(shelf, "Label", new(x, y + .028f, -.244f), new(.17f, .056f, .014f), paper, false);
                }
                Box(shelf, "Shelf light", new(0, 2.10f, -.205f), new(1.38f, .025f, .05f), opal, false);
                LightAt(shelf, "Cabinet glow", new(0, 2.01f, -.39f), new(1,.79f,.50f), .8f, 1.4f);
            }
            foreach (var y in new[] { 1.04f, 2.32f })
                Box(room, "Window sill", new(-2.56f, y, -.2f), new(.15f,.07f,2.1f), wood, false);
            Box(room, "Cold window", new(-2.61f,1.68f,-.2f), new(.05f,1.24f,2.02f), opal, false);
            foreach (var z in new[] { -1.2f, -.53f, .13f, .8f })
                Box(room, "Mullion", new(-2.56f, 1.68f, z), new(.065f,1.24f,.05f), wood, false);
            Box(room, "Transom", new(-2.56f, 1.91f, -.2f), new(.06f,.04f,2.02f), wood, false);
            LightAt(room, "Overcast daylight", new(-2.23f,1.9f,-.2f), new(.57f,.74f,1), 3.2f, 5);
            LightAt(room, "Reading light", new(-.39f,1.44f,.56f), new(1,.78f,.51f), 1.35f, 2.1f);
            LightAt(room, "Entrance fill", new(-.64f,2.54f,-1.7f), new(.95f,.89f,.76f), 2.2f, 5);
            Model(room, "Items/WallClock/Export/WallClock.fbx", new(2.55f,1.45f,.34f), .52f, 90);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.42f, .43f, .43f);
            RenderSettings.reflectionIntensity = .35f;

            FaceCollection(room);
            var scope = Group(null, "Collector Scope");
            var entry = Group(scope, "Collector Entry", new(-.52f, .025f, -1.98f));
            entry.localRotation = Quaternion.Euler(0, 10, 0);
            var settlement = scope.gameObject.AddComponent<SettlementSession>();
            var targets = new SerializedObject(settlement);
            targets.FindProperty("appraiserExit").objectReferenceValue = exit;
            targets.FindProperty("appraiserDesk").objectReferenceValue = bench;
            targets.ApplyModifiedPropertiesWithoutUndo();

            var configuration = new SerializedObject(scope.gameObject.AddComponent<SearchSceneScope>());
            configuration.FindProperty("location").intValue = (int)RunLocation.Appraiser;
            configuration.FindProperty("entry").objectReferenceValue = entry;
            configuration.FindProperty("settlement").objectReferenceValue = settlement;
            configuration.FindProperty("playerPrefab").objectReferenceValue =
                Load<GameObject>("Search/Prefabs/SearchPlayer.prefab").GetComponent<SearchPlayer>();
            configuration.FindProperty("hudPrefab").objectReferenceValue =
                Load<GameObject>("Search/Prefabs/SearchHud.prefab").GetComponent<SearchHud>();
            configuration.ApplyModifiedPropertiesWithoutUndo();
            CopyInput(scope);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save " + ScenePath);
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            return new { scene = ScenePath, entrance = entry.position, deskSize = top.size };
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static void OrientExhibits()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
            throw new InvalidOperationException("Run in Edit Mode with the scene closed.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            FaceCollection(scene.GetRootGameObjects().Single(root => root.name == "Collector").transform);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(ScenePath);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private static void FaceCollection(Transform room)
    {
        foreach (var model in room.GetComponentsInChildren<Transform>().Where(t => t.name != "HomeWorkbench" && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)))
        {
            // Use the finished item materials, without adding gameplay components to exhibits.
            var id = model.name;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Content}Models/Items/{id}/Prefabs/{(id == "Radio" ? "RadioSV17" : id)}.prefab");
            var parts = prefab != null ? prefab.GetComponentsInChildren<MeshRenderer>(true) : Array.Empty<MeshRenderer>();
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var source = parts.FirstOrDefault(part => part.name == renderer.name);
                if (source == null) continue;
                renderer.sharedMaterials = source.sharedMaterials;
                renderer.enabled = source.enabled && source.gameObject.activeSelf &&
                    !renderer.name.Contains("Dirt") && !renderer.name.Contains("Broken") && !renderer.name.Contains("Fracture");
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            var center = RenderBounds(model.GetComponentsInChildren<Renderer>(true)).center;
            var yaw = model.name == "WallClock" ? -90 : model.name == "DeskLamp" ? 150 :
                model.parent.name == "Display bay" ? 180 + model.parent.localPosition.x * 6 :
                model.name == "Radio" ? 164 : 193;
            model.localRotation = Quaternion.Euler(0, yaw, 0);
            model.position += center - RenderBounds(model.GetComponentsInChildren<Renderer>(true)).center;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
        }
    }

    private static void CopyInput(Transform destination)
    {
        const string traderPath = "Assets/TrashHunter/Scenes/Trader.unity";
        var trader = SceneManager.GetSceneByPath(traderPath);
        var opened = !trader.isLoaded;
        if (opened)
            trader = EditorSceneManager.OpenScene(traderPath, OpenSceneMode.Additive);
        try
        {
            var source = trader.GetRootGameObjects().Single(root => root.TryGetComponent<EventSystem>(out _));
            var input = UnityEngine.Object.Instantiate(source, destination);
            input.name = source.name;
            input.transform.SetParent(null);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(trader, true);
        }
    }

    private static Bounds Model(Transform parent, string path, Vector3 bottomCenter, float height, float yaw = 0)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Models/" + path), parent);
        model.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        model.transform.localScale *= height / RenderBounds(renderers).size.y;
        var fitted = RenderBounds(renderers);
        model.transform.position += parent.TransformPoint(bottomCenter) - new Vector3(fitted.center.x, fitted.min.y, fitted.center.z);
        return RenderBounds(renderers);
    }

    private static Bounds RenderBounds(Renderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void LightAt(Transform room, string name, Vector3 position, Color color, float intensity, float range)
    {
        var light = Group(room, name, position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    private static T Load<T>(string path) where T : UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(Content + path) ??
        throw new InvalidOperationException("Missing appraiser asset: " + path);

    private static Transform Group(Transform parent, string name, Vector3 position = default)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        return group;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool collision = true)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = size;
        var renderer = cube.GetComponent<MeshRenderer>();
        if (material == null)
            UnityEngine.Object.DestroyImmediate(renderer);
        else
            renderer.sharedMaterial = material;
        if (!collision) UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
    }
}
