using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AuthorPawnshop
{
    private const string ScenePath = "Assets/TrashHunter/Scenes/Pawnshop.unity";
    private const string Content = "Assets/TrashHunter/Content/";
    private const string GlassPath = Content + "Pawnshop/Showcase glass.mat";

    public static object Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the pawnshop authoring in Edit Mode.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            throw new InvalidOperationException("Pawnshop.unity already exists.");

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var room = Group(null, "Pawnshop");
            var wall = Material("Home/Limewashed plaster");
            var paint = Material("Home/Worn oil paint");
            var floor = Material("Home/Worn screed");
            var wood = Material("Search/Materials/Weathered_Timber");
            var metal = Material("Search/Materials/Dark_Metal");
            var paper = Material("Search/Materials/Ivory");
            var opal = Material("Home/Lit opal glass");
            var glass = ShowcaseGlass();

            Box(room, "Floor", new(0, -.10f, 0), new(6.6f, .20f, 7.6f), floor);
            Box(room, "Ceiling", new(0, 2.94f, 0), new(6.6f, .12f, 7.6f), wall);
            foreach (var side in new[] { -1, 1 })
            {
                float x = side * 3.25f;
                Box(room, "Side wall", new(x, 1.44f, 0), new(.16f, 2.88f, 7.60f), wall);
                Box(room, "Painted dado", new(x - side * .09f, .57f, 0), new(.04f, 1.14f, 7.44f), paint, false);
                Box(room, "Dado cap", new(x - side * .11f, 1.15f, 0), new(.07f, .05f, 7.44f), wood, false);
            }
            Box(room, "Rear wall", new(0, 1.44f, 3.74f), new(6.5f, 2.88f, .14f), wall);
            Box(room, "Rear dado", new(0, .56f, 3.65f), new(6.36f, 1.12f, .04f), paint, false);
            Box(room, "Entrance wall", new(0, 1.44f, -3.74f), new(6.5f, 2.88f, .14f), wall);
            Box(room, "Entrance dado", new(0, .55f, -3.65f), new(6.36f, 1.10f, .04f), paint, false);

            var exit = Group(room, "Exit", new(-.55f, 0, -3.57f));
            Box(exit, "Door frame", new(0, 1.12f, 0), new(1.28f, 2.24f, .14f), wood);
            Box(exit, "Door leaf", new(0, 1.075f, .075f), new(1.10f, 2.15f, .08f), paint);
            Box(exit, "Kick plate", new(0, .23f, .12f), new(.96f, .28f, .024f), metal);
            Box(exit, "Handle plate", new(-.40f, 1.01f, .13f), new(.095f, .23f, .033f), metal);
            Box(exit, "Handle", new(-.35f, 1.05f, .17f), new(.17f, .032f, .08f), wood);
            Box(room, "Entry mat", new(-.55f, .012f, -2.91f), new(1.23f, .024f, .75f),
                Material("Search/Materials/SackWeave"), false);

            var counter = Group(room, "Service counter", new(0, 0, 1.79f));
            Model(counter, "Environment/TraderCounter/Export/TraderCounter.fbx", new(0, 0, -.07f), 1.05f);
            Box(counter, "Counter collision", new(0, .52f, -.07f), new(3.41f, 1.04f, .82f), null);
            Box(counter, "Grille sill", new(0, 1.08f, .13f), new(3.44f, .09f, .14f), metal);
            Box(counter, "Grille header", new(0, 2.49f, .13f), new(3.44f, .12f, .15f), metal);
            foreach (float x in new[] { -1.68f, -.58f, .58f, 1.68f })
                Box(counter, "Grille upright", new(x, 1.79f, .13f), new(.065f, 1.37f, .09f), metal);
            for (int i = -10; i <= 10; i++)
            {
                if (Mathf.Abs(i) < 4) continue;
                Box(counter, "Security bar", new(i * .15f, 1.79f, .13f), new(.031f, 1.36f, .039f), metal, false);
            }
            foreach (float x in new[] { -1.13f, 1.13f })
            {
                Box(counter, "Crossbar", new(x, 1.74f, .13f), new(1.09f, .04f, .055f), metal, false);
                Box(counter, "Grille collision", new(x, 1.79f, .13f), new(1.09f, 1.36f, .05f), null);
            }
            Box(counter, "Service window glass", new(0, 1.80f, .13f), new(1.12f, 1.34f, .016f), glass);
            Box(counter, "Pass-through shelf", new(0, 1.13f, -.07f), new(.75f, .045f, .38f), wood);
            Box(counter, "Sign backing", new(0, 2.27f, .067f), new(1.14f, .30f, .09f), paint, false);
            Letter(counter, "Pawnshop lettering", "ЛОМБАРД", new(0, 2.27f, .016f), .031f,
                new Color(.96f, .89f, .71f));

            var stock = Group(room, "Back stock", new(0, 0, 3.16f));
            Model(stock, "Environment/TraderStockCabinet/Export/TraderStockCabinet.fbx", new(-1.83f, 0, 0), 2.02f);
            Model(stock, "Items/WallClock/Export/WallClock.fbx", new(.46f, 1.92f, .39f), .35f);
            Box(stock, "Stock shelf", new(1.42f, .96f, .08f), new(2.27f, .10f, .72f), wood);
            Box(stock, "Stock shelf support", new(2.38f, .455f, .08f), new(.085f, .92f, .64f), metal);
            Box(stock, "Stock shelf support", new(.45f, .455f, .08f), new(.085f, .92f, .64f), metal);
            Model(stock, "Items/Boombox/Export/Boombox.fbx", new(1.73f, 1.01f, .04f), .31f);
            Model(stock, "Items/Speaker/Export/Speaker.fbx", new(.98f, 1.01f, .05f), .26f);

            var left = Showcase(room, "Clock and cassette showcase", new(-2.39f, 0, -.26f),
                paint, wood, metal, glass, paper);
            Model(left, "Items/AlarmClock/Export/AlarmClock.fbx", new(-.42f, .78f, .02f), .245f);
            Model(left, "Items/PortableCassettePlayer/Export/PortableCassettePlayer.fbx", new(.42f, .78f, .015f), .16f);
            Price(left, -.42f, "450 ₽", paper);
            Price(left, .42f, "1 200 ₽", paper);

            var right = Showcase(room, "Radio showcase", new(2.40f, 0, -.17f),
                paint, wood, metal, glass, paper);
            Model(right, "Items/Radio/Export/Radio.fbx", new(-.42f, .78f, .035f), .225f);
            Model(right, "Items/HandheldRadio/Export/HandheldRadio.fbx", new(.42f, .78f, .015f), .19f);
            Price(right, -.42f, "850 ₽", paper);
            Price(right, .42f, "700 ₽", paper);
            FaceAisle(room);

            Box(room, "Ceiling light housing", new(0, 2.81f, -.51f), new(1.46f, .12f, .25f), metal, false);
            Box(room, "Ceiling light diffuser", new(0, 2.734f, -.51f), new(1.36f, .05f, .18f), opal, false);
            Box(room, "Counter light diffuser", new(0, 2.73f, 2.32f), new(1.38f, .07f, .18f), opal, false);
            LightAt(room, "Entrance fill", new(-.65f, 2.55f, -2.35f), new(.79f, .88f, 1f), 3.0f, 6.4f);
            LightAt(room, "Shop floor light", new(0, 2.53f, -.47f), new(1f, .90f, .74f), 5.2f, 7.4f);
            LightAt(room, "Counter and back stock light", new(.32f, 2.55f, 2.24f), new(1f, .83f, .61f), 3.2f, 5.0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .46f, .43f);
            RenderSettings.reflectionIntensity = .35f;

            var scope = Group(null, "Pawnshop Scope");
            var entry = Group(scope, "Pawnshop Entry", new(-.55f, .025f, -2.72f));
            entry.localRotation = Quaternion.Euler(0, 7, 0);
            var settlement = scope.gameObject.AddComponent<SettlementSession>();
            var targets = new SerializedObject(settlement);
            targets.FindProperty("pawnshopExit").objectReferenceValue = exit;
            targets.FindProperty("pawnshopCounter").objectReferenceValue = counter;
            targets.ApplyModifiedPropertiesWithoutUndo();

            var configuration = new SerializedObject(scope.gameObject.AddComponent<SearchSceneScope>());
            configuration.FindProperty("location").enumValueIndex = (int)RunLocation.Pawnshop;
            configuration.FindProperty("entry").objectReferenceValue = entry;
            configuration.FindProperty("settlement").objectReferenceValue = settlement;
            configuration.FindProperty("playerPrefab").objectReferenceValue =
                Load<GameObject>("Search/Prefabs/SearchPlayer.prefab").GetComponent<SearchPlayer>();
            configuration.FindProperty("hudPrefab").objectReferenceValue =
                Load<GameObject>("Search/Prefabs/SearchHud.prefab").GetComponent<SearchHud>();
            configuration.ApplyModifiedPropertiesWithoutUndo();
            CopySaleInput(scope);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save Pawnshop.unity.");
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            AssetDatabase.SaveAssets();
            return new { scene = ScenePath, showcases = 2, priceTags = 4 };
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static object AddSaleInput()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the pawnshop input update from Edit Mode.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (scene.isDirty)
            throw new InvalidOperationException("The pawnshop scene already has unsaved edits.");
        var opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (scene.GetRootGameObjects().Any(root => root.TryGetComponent<EventSystem>(out _)))
                return new { scene = ScenePath, added = false };

            var scope = scene.GetRootGameObjects().Single(root => root.TryGetComponent<SearchSceneScope>(out _));
            CopySaleInput(scope.transform);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the pawnshop input configuration.");
            return new { scene = ScenePath, added = true };
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void CopySaleInput(Transform destination)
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

    public static object UpdateLayout()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
            throw new InvalidOperationException("Run the pawnshop layout update from Edit Mode with the scene closed.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            FaceAisle(scene.GetRootGameObjects().Single(root => root.name == "Pawnshop").transform);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the pawnshop layout.");
            return new { scene = ScenePath };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void FaceAisle(Transform room)
    {
        room.Find("Clock and cassette showcase").localRotation = Quaternion.Euler(0, -69f, 0);
        room.Find("Radio showcase").localRotation = Quaternion.Euler(0, 69f, 0);
        FaceEntrance(room.Find("Service counter/TraderCounter"), "TraderCounter_Front_Lower");
        FaceEntrance(room.Find("Back stock/TraderStockCabinet"), "TraderStockCabinet_Glass_Header");
    }

    private static void FaceEntrance(Transform model, string front)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        var bounds = RenderBounds(renderers);
        if (renderers.Single(renderer => renderer.name == front).bounds.center.z <= bounds.center.z) return;
        model.localRotation *= Quaternion.Euler(0, 180f, 0);
        model.position += bounds.center - RenderBounds(renderers).center;
        PrefabUtility.RecordPrefabInstancePropertyModifications(model);
    }

    private static Transform Showcase(Transform room, string name, Vector3 position,
        Material paint, Material wood, Material metal, Material glass, Material paper)
    {
        var display = Group(room, name, position);
        Box(display, "Painted plinth", new(0, .35f, 0), new(1.64f, .70f, .70f), paint);
        Box(display, "Toe kick", new(0, .07f, -.31f), new(1.62f, .14f, .12f), metal, false);
        Box(display, "Wood rim", new(0, .728f, 0), new(1.71f, .065f, .75f), wood);
        Box(display, "Display lining", new(0, .769f, 0), new(1.56f, .02f, .62f), paper, false);
        Box(display, "Glass top", new(0, 1.23f, 0), new(1.70f, .019f, .72f), glass);
        foreach (float x in new[] { -.83f, .83f })
            Box(display, "Glass end", new(x, 1.00f, 0), new(.016f, .46f, .72f), glass);
        foreach (float z in new[] { -.355f, .355f })
        {
            Box(display, "Glass pane", new(0, 1.00f, z), new(1.67f, .46f, .015f), glass);
            Box(display, "Top rail", new(0, 1.232f, z), new(1.71f, .024f, .027f), metal, false);
            foreach (float x in new[] { -.842f, .842f })
                Box(display, "Corner post", new(x, 1.00f, z), new(.026f, .48f, .028f), metal, false);
        }
        return display;
    }

    private static void Price(Transform display, float x, string price, Material paper)
    {
        var tag = Group(display, "Price " + price, new(x, .925f, -.37f));
        Box(tag, "Card", Vector3.zero, new(.245f, .106f, .013f), paper, false);
        Letter(tag, "Price lettering", price, new(0, 0, -.008f), .011f, new Color(.14f, .10f, .075f));
    }

    private static void Letter(Transform parent, string name, string text, Vector3 position, float size, Color color)
    {
        var lettering = Group(parent, name, position).gameObject.AddComponent<TextMesh>();
        lettering.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lettering.GetComponent<MeshRenderer>().sharedMaterial = lettering.font.material;
        lettering.text = text;
        lettering.anchor = TextAnchor.MiddleCenter;
        lettering.fontSize = 72;
        lettering.characterSize = size;
        lettering.color = color;
    }

    private static void Model(Transform parent, string path, Vector3 bottomCenter, float height)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Models/" + path), parent);
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        model.transform.localScale *= height / RenderBounds(renderers).size.y;
        var fitted = RenderBounds(renderers);
        var anchor = new Vector3(fitted.center.x, fitted.min.y, fitted.center.z);
        model.transform.position += parent.TransformPoint(bottomCenter) - anchor;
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

    private static Material ShowcaseGlass()
    {
        var current = AssetDatabase.LoadAssetAtPath<Material>(GlassPath);
        if (current != null) return current;
        if (!AssetDatabase.IsValidFolder(Content + "Pawnshop")) AssetDatabase.CreateFolder(Content.TrimEnd('/'), "Pawnshop");
        var glass = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        glass.SetColor("_BaseColor", new Color(.54f, .70f, .66f, .14f));
        glass.SetFloat("_Surface", 1f);
        glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite", 0f);
        glass.SetFloat("_Smoothness", .83f);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(glass, GlassPath);
        return glass;
    }

    private static Material Material(string path) => Load<Material>(path + ".mat");

    private static T Load<T>(string path) where T : UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(Content + path) ??
        throw new InvalidOperationException("Missing pawnshop asset: " + path);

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
