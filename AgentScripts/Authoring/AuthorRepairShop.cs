using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AuthorRepairShop
{
    private const string ScenePath = "Assets/TrashHunter/Scenes/RepairShop.unity";
    private const string Content = "Assets/TrashHunter/Content/";

    public static object Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            throw new InvalidOperationException("Create the repair shop once from Edit Mode.");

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

            var room = Group(null, "Repair Shop");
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

            var bench = Group(room, "Repair Bench", new(0, 0, .75f));
            var top = Model(bench, "Environment/HomeWorkbench/Export/HomeWorkbench.fbx", Vector3.zero, .96f);
            Box(bench, "Workbench footprint", bench.InverseTransformPoint(top.center), top.size, null);
            Model(bench, "Items/DeskLamp/Export/DeskLamp.fbx", new(-.68f, .97f, .07f), .42f, -35);
            Model(bench, "Items/PowerDrill/Export/PowerDrill.fbx", new(.64f, .97f, .04f), .20f, -25);
            Box(bench, "Rubber service mat", new(.04f, .967f, -.10f), new(.63f, .016f, .42f), steel, false);

            var storage = Group(room, "Parts and equipment", new(0, 0, 2.29f));
            var cabinet = Model(storage, "Environment/TraderStockCabinet/Export/TraderStockCabinet.fbx", new(-1.80f, 0, -.03f), 1.88f, 180);
            Box(storage, "Cabinet footprint", storage.InverseTransformPoint(cabinet.center), cabinet.size, null);
            foreach (var y in new[] { .54f, 1.08f, 1.58f })
                Box(storage, "Storage shelf", new(1.06f, y, 0), new(2.40f, .07f, .63f), wood);
            foreach (var x in new[] { -.10f, 2.22f })
                Box(storage, "Shelf upright", new(x, .92f, .24f), new(.06f, 1.84f, .07f), steel);
            Model(storage, "Items/Boombox/Export/Boombox.fbx", new(.32f, 1.12f, -.03f), .30f, -8);
            Model(storage, "Items/DeskFan/Export/DeskFan.fbx", new(1.70f, 1.115f, -.05f), .34f, 18);
            Model(storage, "Items/Toolbox/Prefabs/Toolbox.prefab", new(1.24f, .575f, -.04f), .23f, -7);
            Model(storage, "Items/Radio/Export/Radio.fbx", new(.76f, 1.62f, -.03f), .21f, 8);

            Box(room, "Task light housing", new(0, 2.43f, .64f), new(1.48f, .09f, .25f), steel, false);
            Box(room, "Task light diffuser", new(0, 2.38f, .64f), new(1.37f, .035f, .18f), opal, false);
            foreach (var x in new[] { -.51f, .51f })
                Box(room, "Pendant stem", new(x, 2.62f, .64f), new(.022f, .32f, .022f), steel, false);
            Box(room, "Entrance light", new(-.70f, 2.74f, -1.73f), new(.83f, .08f, .19f), opal, false);
            LightAt(room, "Entrance fill", new(-.66f, 2.60f, -1.68f), new(.83f, .91f, 1f), 3.4f, 5.5f);
            LightAt(room, "Service bench light", new(0, 2.29f, .64f), new(1f, .91f, .76f), 5.2f, 5.6f);
            LightAt(room, "Shelf fill", new(1.12f, 2.38f, 1.91f), new(.92f, .94f, 1f), 2.4f, 3.8f);
            FinishInterior(room);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.42f, .43f, .43f);
            RenderSettings.reflectionIntensity = .35f;

            var scope = Group(null, "Repair Shop Scope");
            var entry = Group(scope, "Repair Shop Entry", new(-.52f, .025f, -1.98f));
            entry.localRotation = Quaternion.Euler(0, 10, 0);
            var settlement = scope.gameObject.AddComponent<SettlementSession>();
            var targets = new SerializedObject(settlement);
            targets.FindProperty("repairShopExit").objectReferenceValue = exit;
            targets.FindProperty("repairShopBench").objectReferenceValue = bench;
            targets.ApplyModifiedPropertiesWithoutUndo();

            var configuration = new SerializedObject(scope.gameObject.AddComponent<SearchSceneScope>());
            configuration.FindProperty("location").intValue = (int)RunLocation.RepairShop;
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
            return new { scene = ScenePath, entrance = entry.position, workbenchSize = top.size };
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static object UpdateLayout()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
            throw new InvalidOperationException("Run the layout update in Edit Mode with the repair shop scene closed.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var room = scene.GetRootGameObjects().Single(root => root.name == "Repair Shop").transform;
            FinishInterior(room);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save " + ScenePath);
            return new { scene = ScenePath, benchLight = "downward", intakeSign = true };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void FinishInterior(Transform room)
    {
        var benchLight = room.Find("Service bench light").GetComponent<Light>();
        benchLight.type = LightType.Spot;
        benchLight.transform.localRotation = Quaternion.Euler(90, 0, 0);
        benchLight.spotAngle = 110f;
        benchLight.innerSpotAngle = 65f;
        benchLight.intensity = 4.2f;
        room.Find("Shelf fill").GetComponent<Light>().intensity = 1.7f;

        var shelves = room.Find("Parts and equipment");
        shelves.Find("Boombox").localRotation = Quaternion.Euler(0, 172, 0);
        shelves.Find("DeskFan").localRotation = Quaternion.Euler(0, 198, 0);
        var sign = room.Find("Intake sign");
        var plateSize = new Vector3(1.95f, .29f, .026f);
        if (sign != null)
        {
            sign.Find("Enamel plate").localScale = plateSize;
            return;
        }

        sign = Group(room, "Intake sign", new(.05f, 2.23f, 2.71f));
        Box(sign, "Enamel plate", Vector3.zero, plateSize,
            Load<Material>("Search/Materials/Dark_Metal.mat"), false);
        var text = Group(sign, "Intake lettering", new(0, 0, -.017f)).gameObject.AddComponent<TextMesh>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        text.text = "ПРИЁМ ТЕХНИКИ";
        text.anchor = TextAnchor.MiddleCenter;
        text.fontSize = 64;
        text.characterSize = .032f;
        text.color = new Color(.90f, .87f, .70f);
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
        throw new InvalidOperationException("Missing repair shop asset: " + path);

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
