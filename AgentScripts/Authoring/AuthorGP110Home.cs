using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorGP110Home
{
    private const string ScenePath = "Assets/TrashHunter/Scenes/Home.unity";
    private const string MaterialPath = "Assets/TrashHunter/Content/Search/Materials/";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
        var active = SceneManager.GetActiveScene();
        if (SceneManager.GetSceneByPath(ScenePath).isLoaded) throw new InvalidOperationException("Close Home before authoring.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var environment = scene.GetRootGameObjects().Single(root => root.name == "Environment").transform;
            if (environment.Find("Living Area") != null) throw new InvalidOperationException("Living Area already authored.");
            var zone = Group(environment, "Living Area", Vector3.zero);
            var shell = environment.Find("Room Shell");
            var concrete = shell.Find("Back Wall").GetComponent<Renderer>().sharedMaterial;
            var wood = Material("Weathered_Timber");
            var cloth = Material("SackWeave");
            var metal = Material("Dark_Metal");
            var enamel = Material("CabinetEnamel");
            var ivory = Material("Ivory");
            var paint = Material("Safety_Paint");

            // Existing painted walls, floor, entry and work surfaces retain their transforms.
            Box(shell, "Front Wall", new Vector3(0, 1.6f, -5), new Vector3(8, 3.2f, .2f), concrete);
            var ceiling = Box(shell, "Ceiling", new Vector3(0, 3.27f, 0), new Vector3(8, .14f, 10), concrete);
            ceiling.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var bed = Group(zone, "Pallet Bed", new Vector3(-3.23f, 0, -3.4f));
            Pallet(bed, -.5f);
            Pallet(bed, .5f);
            Box(bed, "Thin Mattress", new Vector3(0, .22f, 0), new Vector3(.94f, .15f, 1.95f), cloth);
            Box(bed, "Makeshift Pillow", new Vector3(0, .34f, -.71f), new Vector3(.57f, .10f, .38f), cloth);
            Box(bed, "Folded Blanket", new Vector3(0, .32f, .48f), new Vector3(.91f, .05f, .91f), cloth);

            var kitchen = Group(zone, "Kitchenette", new Vector3(-3.22f, 0, -.35f), -90);
            Box(kitchen, "Countertop", new Vector3(0, .91f, 0), new Vector3(2.16f, .07f, .64f), wood);
            Box(kitchen, "Left Panel", new Vector3(-1.04f, .45f, 0), new Vector3(.06f, .86f, .57f), wood);
            Box(kitchen, "Divider", new Vector3(-.25f, .45f, 0), new Vector3(.055f, .86f, .57f), wood);
            Box(kitchen, "Right Panel", new Vector3(1.04f, .45f, 0), new Vector3(.06f, .86f, .57f), wood);
            Box(kitchen, "Back Panel", new Vector3(0, .45f, .265f), new Vector3(2.10f, .86f, .045f), wood);
            Box(kitchen, "Bottom", new Vector3(0, .11f, 0), new Vector3(2.10f, .06f, .57f), wood);
            Box(kitchen, "Supplies Shelf", new Vector3(.41f, .42f, 0), new Vector3(1.22f, .055f, .54f), wood);
            var supplies = Box(kitchen, "Supply Crate", new Vector3(.40f, .25f, -.04f), new Vector3(.62f, .21f, .42f), wood);
            Fixture(supplies, "Supplies");
            Box(supplies, "Handle", new Vector3(0, .19f, -.52f), new Vector3(.72f, .16f, .08f), metal, false);

            var door = Group(kitchen, "Cupboard Hinge", new Vector3(-1.01f, .42f, -.31f));
            Box(door, "Cupboard Door", new Vector3(.365f, 0, 0), new Vector3(.73f, .54f, .045f), enamel);
            Box(door, "Door Pull", new Vector3(.63f, 0, -.05f), new Vector3(.14f, .045f, .07f), metal);
            Fixture(door.gameObject, "Door", door, swing: 100);

            var drawer = Group(kitchen, "Drawer Slide", new Vector3(-.64f, .75f, -.06f));
            Box(drawer, "Drawer Front", new Vector3(0, 0, -.25f), new Vector3(.73f, .19f, .045f), enamel);
            Box(drawer, "Drawer Pull", new Vector3(0, 0, -.31f), new Vector3(.24f, .035f, .07f), metal);
            Box(drawer, "Drawer Base", new Vector3(0, -.085f, -.02f), new Vector3(.68f, .035f, .42f), wood);
            Box(drawer, "Drawer Left", new Vector3(-.325f, -.005f, -.02f), new Vector3(.035f, .16f, .42f), wood);
            Box(drawer, "Drawer Right", new Vector3(.325f, -.005f, -.02f), new Vector3(.035f, .16f, .42f), wood);
            Box(drawer, "Drawer Rear", new Vector3(0, -.005f, .19f), new Vector3(.68f, .16f, .035f), wood);
            Fixture(drawer.gameObject, "Drawer", drawer, travel: new Vector3(0, 0, -.33f));

            // A salvaged tabletop and empty shelving provide fixed future placement surfaces.
            var desk = Group(zone, "Future Computer Desk", new Vector3(3.21f, 0, -2.0f), 90);
            Box(desk, "Desk Top", new Vector3(0, .76f, 0), new Vector3(1.48f, .065f, .68f), wood);
            Legs(desk, 1.38f, .58f, .73f, wood);
            DeskOutlet(desk, ivory, metal, concrete);
            var shelf = Group(zone, "Display Shelving", new Vector3(3.30f, 0, 1.25f), 90);
            foreach (var x in new[] { -.74f, .74f })
                Box(shelf, "Upright", new Vector3(x, .92f, 0), new Vector3(.065f, 1.84f, .52f), wood);
            foreach (var y in new[] { .12f, .55f, .98f, 1.41f, 1.80f })
                Box(shelf, "Shelf", new Vector3(0, y, 0), new Vector3(1.52f, .055f, .5f), wood);

            var lighting = scene.GetRootGameObjects().Single(root => root.name == "Lighting").transform;
            var roomLight = lighting.Find("Room Light").GetComponent<Light>();
            var bulb = Group(zone, "Bare Bulb", new Vector3(-1.9f, 2.92f, -.4f));
            Box(bulb, "Socket", new Vector3(0, .16f, 0), new Vector3(.10f, .15f, .10f), metal, false);
            var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            globe.name = "Bulb";
            globe.transform.SetParent(bulb, false);
            globe.transform.localScale = new Vector3(.12f, .16f, .12f);
            globe.GetComponent<Renderer>().sharedMaterial = ivory;
            Object.DestroyImmediate(globe.GetComponent<Collider>());
            var lamp = bulb.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .86f, .68f);
            lamp.intensity = 4f;
            lamp.range = 6f;

            var lightSwitch = Box(zone, "Light Switch", new Vector3(1.77f, 1.30f, 4.86f), new Vector3(.105f, .15f, .055f), ivory);
            Box(lightSwitch, "Rocker", new Vector3(0, 0, -.58f), new Vector3(.55f, .58f, .2f), metal, false);
            Fixture(lightSwitch, "Light", lights: new[] { roomLight, lamp });
            var power = Group(kitchen, "Socket Strip", new Vector3(.4f, 1.18f, .645f));
            Box(power, "Socket Strip Body", Vector3.zero, new Vector3(.35f, .11f, .07f), ivory);
            for (int i = 0; i < 2; i++)
            {
                var x = -.1f + i * .105f;
                Box(power, "Socket", new Vector3(x, 0, -.038f), new Vector3(.08f, .08f, .012f), metal, false);
                foreach (var pin in new[] { -.018f, .018f })
                    Box(power, "Pin Hole", new Vector3(x + pin, 0, -.046f), new Vector3(.011f, .018f, .01f), concrete, false);
            }
            Box(power, "Power Switch", new Vector3(.12f, 0, -.04f), new Vector3(.075f, .08f, .025f), metal);
            var indicator = Box(power, "Power Indicator", new Vector3(.12f, 0, -.057f), new Vector3(.025f, .03f, .008f), paint, false).GetComponent<Renderer>();
            Fixture(power.gameObject, "Power", indicator: indicator);

            Fixture(environment.Find("Bench").gameObject, "Bench");
            Fixture(environment.Find("Entrance").gameObject, "Exit");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { fixtures = zone.GetComponentsInChildren<HomeFixture>().Length + 2, saved = true };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    private static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + name + ".mat")
        ?? throw new InvalidOperationException($"Missing material {name}");

    private static Transform Group(Transform parent, string name, Vector3 position, float yaw = 0)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        group.localRotation = Quaternion.Euler(0, yaw, 0);
        return group;
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = true) =>
        Box(parent.gameObject, name, position, size, material, solid);

    private static GameObject Box(GameObject parent, string name, Vector3 position, Vector3 size, Material material, bool solid = true)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent.transform, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }

    private static void Legs(Transform desk, float width, float depth, float height, Material material)
    {
        foreach (var x in new[] { -width / 2, width / 2 })
        foreach (var z in new[] { -depth / 2, depth / 2 })
            Box(desk, "Desk Leg", new Vector3(x, height / 2, z), new Vector3(.065f, height, .065f), material);
    }

    private static void DeskOutlet(Transform desk, Material ivory, Material metal, Material concrete)
    {
        var outlet = Group(desk, "Computer Outlet", new Vector3(.42f, 1.02f, .66f));
        Box(outlet, "Outlet Plate", Vector3.zero, new Vector3(.12f, .12f, .06f), ivory);
        Box(outlet, "Outlet Socket", new Vector3(0, 0, -.031f), new Vector3(.08f, .08f, .012f), metal, false);
        foreach (var pin in new[] { -.018f, .018f })
            Box(outlet, "Pin Hole", new Vector3(pin, 0, -.04f), new Vector3(.011f, .018f, .01f), concrete, false);
    }

    public static object FitOutlets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
            throw new InvalidOperationException("Close Home in Edit Mode before authoring outlets.");
        var active = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var environment = scene.GetRootGameObjects().Single(root => root.name == "Environment").transform;
            var zone = environment.Find("Living Area");
            zone.Find("Kitchenette/Socket Strip").localPosition = new Vector3(.4f, 1.18f, .645f);
            var desk = zone.Find("Future Computer Desk");
            if (desk.Find("Computer Outlet") == null)
                DeskOutlet(desk, Material("Ivory"), Material("Dark_Metal"), environment.Find("Room Shell/Back Wall").GetComponent<Renderer>().sharedMaterial);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { saved = true };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    private static void Pallet(Transform bed, float z)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TrashHunter/Content/Models/Environment/YardPallet/Export/YardPallet.fbx");
        if (asset == null) throw new InvalidOperationException("Missing pallet model.");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, bed);
        var bounds = BoundsOf(model);
        model.transform.localScale = Vector3.Scale(model.transform.localScale, new Vector3(.98f / bounds.size.x, .14f / bounds.size.y, .98f / bounds.size.z));
        model.transform.position += bed.TransformPoint(new Vector3(0, .07f, z)) - BoundsOf(model).center;
        var support = Group(bed, "Pallet Support", new Vector3(0, .07f, z));
        support.gameObject.AddComponent<BoxCollider>().size = new Vector3(.98f, .14f, .98f);
    }

    private static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void Fixture(GameObject target, string kind, Transform moving = null, Vector3 travel = default,
        float swing = 0, Light[] lights = null, Renderer indicator = null)
    {
        var fixture = new SerializedObject(target.AddComponent<HomeFixture>());
        var type = fixture.FindProperty("kind");
        type.enumValueIndex = Array.IndexOf(type.enumNames, kind);
        fixture.FindProperty("movingPart").objectReferenceValue = moving;
        fixture.FindProperty("travel").vector3Value = travel;
        fixture.FindProperty("swing").floatValue = swing;
        fixture.FindProperty("powerIndicator").objectReferenceValue = indicator;
        var array = fixture.FindProperty("lights");
        array.arraySize = lights?.Length ?? 0;
        for (int i = 0; i < array.arraySize; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
        fixture.ApplyModifiedPropertiesWithoutUndo();
    }
}
