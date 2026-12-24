using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorFD130Kiosk
{
    private const string Home = "Assets/TrashHunter/Scenes/Home.unity";
    private const string Content = "Assets/TrashHunter/Content/";
    private const string Shared = "Search/Materials/";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(Home).isLoaded)
            throw new InvalidOperationException("Close Home in Edit Mode before authoring.");

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(Home, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var environment = scene.GetRootGameObjects().Single(root => root.name == "Environment").transform;
            var kiosk = environment.Find("Kiosk forecourt/Grocery kiosk");
            if (kiosk == null)
            {
                var plaster = Material("Home/Limewashed plaster");
                OpenEntrance(environment, plaster);
                kiosk = BuildForecourt(environment, plaster);
            }
            var fixture = kiosk.GetComponent<HomeFixture>() ?? kiosk.gameObject.AddComponent<HomeFixture>();
            var serialized = new SerializedObject(fixture);
            var kind = serialized.FindProperty("kind");
            var shop = Array.IndexOf(kind.enumNames, "Shop");
            if (shop < 0) throw new InvalidOperationException("Recompile HomeFixtureKind before authoring the kiosk.");
            kind.enumValueIndex = shop;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { Scene = Home, Fixture = "Grocery kiosk", DoorClearWidth = 1.15f };
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void OpenEntrance(Transform environment, Material plaster)
    {
        var shell = environment.Find("Room Shell");
        var wall = shell.Find("Back Wall");
        wall.localPosition = new Vector3(-1.05f, 1.6f, 5f);
        wall.localScale = new Vector3(5.9f, 3.2f, .20f);
        Part(shell, "Entrance wall return", new Vector3(3.60f, 1.6f, 5f), new Vector3(.80f, 3.20f, .20f), plaster);
        Part(shell, "Above entrance", new Vector3(2.55f, 2.71f, 5f), new Vector3(1.30f, .98f, .20f), plaster);
        Part(shell, "Exterior plaster", new Vector3(-1.05f, 1.60f, 5.105f), new Vector3(5.90f, 3.20f, .01f), plaster, false);

        var entrance = environment.Find("Entrance");
        var door = entrance.Find("Door");
        var hinge = Group(entrance, "Open entrance leaf", new Vector3(3.175f, 0, 4.85f));
        var leaf = new[] { door, entrance.Find("Door Handle") }
            .Concat(entrance.Cast<Transform>().Where(child => child.name == "Reclaimed door rail")).ToArray();
        foreach (var piece in leaf) piece.SetParent(hinge, true);
        // Keep the travel interaction on the propped-open door and its handle.
        hinge.Find("Door Handle").SetParent(door, true);
        hinge.localRotation = Quaternion.Euler(0, -90, 0);
    }

    private static Transform BuildForecourt(Transform environment, Material plaster)
    {
        var yard = Group(environment, "Kiosk forecourt", new Vector3(2.55f, 0, 5f));
        var pavement = Material(Shared + "Concrete");
        var asphalt = Material(Shared + "Asphalt");
        var metal = Material(Shared + "Dark_Metal");
        var lacquer = Material("Home/Worn oil paint");
        var pine = Material(Shared + "Weathered_Timber");
        var ivory = Material(Shared + "Ivory");
        var cloth = Material("Home/Faded brick canvas");
        var water = Material("Home/Frosted glass");
        var cardboard = Material(Shared + "Cardboard");

        Part(yard, "Courtyard paving", new Vector3(-.70f, -.15f, 2.35f), new Vector3(6.10f, .30f, 4.70f), asphalt);
        Part(yard, "Approach slabs", new Vector3(0, -.047f, 1.42f), new Vector3(1.58f, .096f, 2.84f), pavement, false);
        Part(yard, "Left boundary wall", new Vector3(-3.65f, 1.13f, 2.30f), new Vector3(.20f, 2.26f, 4.60f), plaster);
        Part(yard, "Right boundary wall", new Vector3(2.25f, 1.13f, 2.30f), new Vector3(.20f, 2.26f, 4.60f), plaster);
        Part(yard, "Back boundary wall", new Vector3(-.70f, 1.13f, 4.60f), new Vector3(6.10f, 2.26f, .20f), plaster);
        Part(yard, "Side closure", new Vector3(1.87f, 1.13f, .10f), new Vector3(.84f, 2.26f, .20f), plaster);

        var kiosk = Group(yard, "Grocery kiosk", new Vector3(0, 0, 3.52f));
        Part(kiosk, "Plinth", new Vector3(0, .06f, 0), new Vector3(2.30f, .12f, 1.44f), metal);
        Part(kiosk, "Kiosk counter", new Vector3(0, .50f, -.56f), new Vector3(2.20f, .88f, .22f), lacquer);
        Part(kiosk, "Countertop", new Vector3(0, .97f, -.54f), new Vector3(2.25f, .08f, .42f), pine);
        Part(kiosk, "Rear panel", new Vector3(0, 1.12f, .65f), new Vector3(2.20f, 2.12f, .10f), lacquer);
        foreach (var x in new[] { -1.05f, 1.05f })
        {
            Part(kiosk, "Side panel", new Vector3(x, 1.12f, 0), new Vector3(.10f, 2.12f, 1.30f), lacquer);
            Part(kiosk, "Window jamb", new Vector3(x, 1.54f, -.64f), new Vector3(.12f, 1.14f, .12f), pine, false);
        }
        for (int i = 0; i < 13; i++)
            Part(kiosk, "Counter cladding", new Vector3(-1.02f + .17f * i, .50f, -.675f), new Vector3(.158f, .83f, .022f), pine, false);
        Part(kiosk, "Display shelf", new Vector3(0, 1.04f, .35f), new Vector3(1.97f, .05f, .51f), pine);
        Part(kiosk, "Display shelf", new Vector3(0, 1.44f, .35f), new Vector3(1.97f, .05f, .51f), pine);
        Part(kiosk, "Sign board", new Vector3(0, 2.09f, -.61f), new Vector3(2.24f, .33f, .12f), lacquer);
        var lettering = Group(kiosk, "Grocery lettering", new Vector3(0, 2.09f, -.676f)).gameObject.AddComponent<TextMesh>();
        lettering.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lettering.GetComponent<MeshRenderer>().sharedMaterial = lettering.font.material;
        lettering.text = "ПРОДУКТЫ";
        lettering.anchor = TextAnchor.MiddleCenter;
        lettering.fontSize = 72;
        lettering.characterSize = .032f;
        lettering.color = new Color(.93f, .88f, .72f);

        var roof = Part(kiosk, "Pitched awning", new Vector3(0, 2.36f, -.15f), new Vector3(2.60f, .10f, 1.98f), metal);
        roof.transform.localRotation = Quaternion.Euler(-7, 0, 0);
        Part(kiosk, "Canvas valance", new Vector3(0, 2.19f, -1.12f), new Vector3(2.60f, .13f, .036f), cloth, false);

        for (int i = 0; i < 5; i++)
        {
            float x = -.76f + i * .135f;
            Part(kiosk, "Cracker box", new Vector3(x, 1.54f, .37f), new Vector3(.11f, .15f, .10f), cardboard, false);
            Part(kiosk, "Cracker box label", new Vector3(x, 1.55f, .319f), new Vector3(.077f, .08f, .003f), ivory, false);
            Part(kiosk, "Tin", new Vector3(x, 1.123f, .26f), new Vector3(.095f, .06f, .095f), metal, false, PrimitiveType.Cylinder);
            Part(kiosk, "Tin paper band", new Vector3(x, 1.123f, .26f), new Vector3(.098f, .044f, .098f), cloth, false, PrimitiveType.Cylinder);

            x = .18f + i * .145f;
            Part(kiosk, "Water bottle", new Vector3(x, 1.159f, .28f), new Vector3(.092f, .094f, .092f), water, false, PrimitiveType.Cylinder);
            Part(kiosk, "Bottle cap", new Vector3(x, 1.267f, .28f), new Vector3(.045f, .016f, .045f), ivory, false, PrimitiveType.Cylinder);
        }
        for (int i = 0; i < 4; i++)
            Part(kiosk, "Tea carton", new Vector3(.20f + i * .16f, 1.526f, .26f), new Vector3(.14f, .12f, .08f), cloth, false);

        var daylight = Group(yard, "Courtyard daylight", new Vector3(-.7f, 5.1f, 2.55f)).gameObject.AddComponent<Light>();
        daylight.type = LightType.Point;
        daylight.color = new Color(.82f, .89f, 1f);
        daylight.range = 10f;
        daylight.intensity = 4f;
        daylight.shadows = LightShadows.Soft;
        var displayLight = Group(kiosk, "Display light", new Vector3(0, 1.97f, -.29f)).gameObject.AddComponent<Light>();
        displayLight.type = LightType.Point;
        displayLight.color = new Color(1f, .86f, .64f);
        displayLight.range = 2.15f;
        displayLight.intensity = 1.5f;
        return kiosk;
    }

    private static Material Material(string path) => AssetDatabase.LoadAssetAtPath<Material>(Content + path + ".mat")
        ?? throw new InvalidOperationException("Missing material: " + path);

    private static Transform Group(Transform parent, string name, Vector3 position)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        return group;
    }

    private static GameObject Part(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool solid = true, PrimitiveType primitive = PrimitiveType.Cube)
    {
        var part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(part.GetComponent<Collider>());
        return part;
    }
}
