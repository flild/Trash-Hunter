using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorResidentialYard
{
    private const string Source = "Assets/TrashHunter/Scenes/ContainerSearch.unity";
    private const string Destination = "Assets/TrashHunter/Scenes/ResidentialYard.unity";
    private const string SearchMaterials = "Assets/TrashHunter/Content/Search/Materials/";
    private const string Content = "Assets/TrashHunter/Content/ResidentialYard";

    public static string Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination) != null)
            throw new InvalidOperationException("Create requires Edit Mode and a new scene path.");
        var source = SceneManager.GetSceneByPath(Source);
        if (source.isLoaded && source.isDirty)
            throw new InvalidOperationException("Save the source scene before copying it.");
        var previous = SceneManager.GetActiveScene();
        if (!AssetDatabase.CopyAsset(Source, Destination))
            throw new InvalidOperationException("Could not duplicate the search scene.");
        var scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            AssetDatabase.CreateFolder("Assets/TrashHunter/Content", "ResidentialYard");
            var environment = scene.GetRootGameObjects().Single(root => root.name == "Environment").transform;
            var yard = environment.Find("Service Yard");
            yard.name = "Residential courtyard";
            var asphalt = yard.Find("Asphalt");
            asphalt.position = new Vector3(2.5f, -.18f, 2);
            asphalt.localScale = new Vector3(22, .35f, 17);
            foreach (var wall in yard.Cast<Transform>().Where(t => t.name.StartsWith("Concrete ")).ToArray())
                UnityEngine.Object.DestroyImmediate(wall.gameObject);

            var plaster = Finish("Plaster", "Concrete", new Color(.69f, .63f, .50f));
            var entrance = Finish("Entrance", "Container_Paint", new Color(.25f, .32f, .29f));
            var glass = Finish("Glass", "Dark_Metal", new Color(.17f, .24f, .28f), .45f);
            var frame = Finish("Window frame", "Ivory", new Color(.82f, .80f, .69f));
            var concrete = Material("Concrete");
            var steel = Finish("Skip steel", "Container_Paint", new Color(.23f, .37f, .43f));
            var dark = Material("Dark_Metal");
            var timber = Material("Weathered_Timber");
            var sand = Finish("Sand", "Concrete", new Color(.75f, .64f, .44f));
            var red = Finish("Faded red", "Container_Paint", new Color(.56f, .25f, .20f));
            var green = Finish("Faded green", "Container_Paint", new Color(.36f, .46f, .30f));

            var container = environment.Find("Roll-off Container");
            MakeSkip(container, steel, dark);
            Facade(yard, new Vector3(1.5f, 0, 8.3f), 0, plaster, entrance, glass, frame, concrete, dark);
            Facade(yard, new Vector3(-6.3f, 0, 2.5f), -90, plaster, entrance, glass, frame, concrete, dark);
            MakeCar(yard, new Vector3(5.5f, 0, 5.3f), 90, red, glass, dark, frame);
            MakeCar(yard, new Vector3(8.7f, 0, -2.6f), 0, green, glass, dark, frame);
            MakePlayground(yard, new Vector3(9.4f, 0, 3.2f), sand, red, entrance, timber, dark);
            for (var x = 4.1f; x < 12.5f; x += 2.6f)
                Box(yard, "Parking stripe", new Vector3(x, .012f, 6.0f), new Vector3(.075f, .018f, 3.7f), frame, false);
            Box(yard, "Boundary curb", new Vector3(12.9f, .1f, 2), new Vector3(.3f, .2f, 15), concrete);
            Box(yard, "Side boundary", new Vector3(13.45f, .75f, 2), new Vector3(.25f, 1.5f, 15), plaster);
            var light = scene.GetRootGameObjects().Single(root => root.name == "Lighting").GetComponentInChildren<Light>();
            light.transform.rotation = Quaternion.Euler(43, -30, 0);
            light.color = new Color(1f, .88f, .71f);
            light.intensity = 1.3f;

            var emitter = Group(yard, "Residential ambience", new Vector3(8, 2, 4));
            var audio = emitter.gameObject.AddComponent<AudioSource>();
            audio.clip = CreateAmbience();
            audio.loop = true;
            audio.playOnAwake = true;
            audio.spatialBlend = .25f;
            audio.volume = .35f;
            audio.dopplerLevel = 0;
            audio.minDistance = 5;
            audio.maxDistance = 24;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the residential yard.");
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Add(new EditorBuildSettingsScene(Destination, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            return $"Saved {Destination}, {yard.GetComponentsInChildren<Renderer>().Length} environment renderers, ambient {audio.clip.length:F1}s.";
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void MakeSkip(Transform container, Material steel, Material dark)
    {
        UnityEngine.Object.DestroyImmediate(container.Find("RollOffContainer").gameObject);
        container.name = "Flared lifting skip";
        foreach (var item in container.Cast<Transform>().Where(t => t.name.StartsWith("Wall rib")).ToArray())
            UnityEngine.Object.DestroyImmediate(item.gameObject);
        foreach (var part in container.Cast<Transform>())
        {
            var renderer = part.GetComponent<MeshRenderer>();
            if (renderer == null) continue;
            renderer.enabled = true;
            if (part.name.EndsWith("wall") || part.name == "Access rim" || part.name.Contains("lip"))
                renderer.sharedMaterial = steel;
        }
        foreach (var sign in new[] { -1, 1 })
        {
            var wall = container.Find(sign < 0 ? "Left wall" : "Right wall");
            wall.position += new Vector3(sign * .13f, 0, 0);
            wall.rotation = Quaternion.Euler(0, 0, -sign * 10);
            var lip = container.Cast<Transform>().Single(t => t.name == "Side lip" && Mathf.Sign(t.position.x) == sign);
            lip.position += new Vector3(sign * .25f, 0, 0);
            for (var index = 0; index < 3; index++)
                Box(container, "Reinforcing panel", new Vector3(sign * 2.37f, .8f, .75f + index * 1.75f),
                    new Vector3(.12f, 1.28f, .30f), dark, false).rotation = wall.rotation;
            var trunnion = Cylinder(container, "Lifting trunnion", new Vector3(sign * 2.51f, 1.14f, 2.6f),
                new Vector3(.32f, .22f, .32f), dark, false);
            trunnion.rotation = Quaternion.Euler(0, 0, 90);
            Box(container, "Skid", new Vector3(sign * 1.8f, .025f, 2.6f), new Vector3(.38f, .13f, 5.9f), dark, false);
        }
        Box(container, "Rear upper flange", new Vector3(0, 1.52f, 5.31f), new Vector3(4.85f, .14f, .31f), steel);
    }

    private static void Facade(Transform parent, Vector3 position, float angle, Material plaster, Material door,
        Material glass, Material frame, Material concrete, Material dark)
    {
        var house = Group(parent, "Apartment block", position);
        house.localRotation = Quaternion.Euler(0, angle, 0);
        Box(house, "Building", new Vector3(0, 4.6f, .7f), new Vector3(14, 9.2f, 1.4f), plaster);
        Box(house, "Foundation", new Vector3(0, .35f, -.07f), new Vector3(14.1f, .7f, .17f), concrete);
        Box(house, "Roof edge", new Vector3(0, 9.18f, .6f), new Vector3(14.25f, .26f, 1.7f), concrete);
        foreach (var x in new[] { -4.3f, 4.3f })
        {
            Box(house, "Entrance door", new Vector3(x, 1.12f, -.13f), new Vector3(1.35f, 2.24f, .12f), door);
            Box(house, "Door transom", new Vector3(x, 2.02f, -.205f), new Vector3(1.14f, .34f, .04f), glass, false);
            Box(house, "Entrance step", new Vector3(x, .1f, -.48f), new Vector3(1.9f, .2f, .9f), concrete);
            Box(house, "Canopy", new Vector3(x, 2.48f, -.55f), new Vector3(2.15f, .18f, 1.25f), concrete);
            Box(house, "Handle", new Vector3(x + .42f, 1.05f, -.24f), new Vector3(.05f, .25f, .07f), dark, false);
        }
        for (var storey = 0; storey < 3; storey++)
        {
            var y = 1.75f + storey * 2.7f;
            foreach (var x in new[] { -6f, -2f, 0f, 2f, 6f })
            {
                Box(house, "Window surround", new Vector3(x, y, -.075f), new Vector3(1.48f, 1.55f, .18f), frame, false);
                Box(house, "Window glass", new Vector3(x, y, -.18f), new Vector3(1.28f, 1.32f, .05f), glass, false);
                Box(house, "Window mullion", new Vector3(x, y, -.22f), new Vector3(.06f, 1.32f, .055f), frame, false);
                Box(house, "Window sill", new Vector3(x, y - .78f, -.15f), new Vector3(1.65f, .10f, .36f), concrete, false);
            }
            if (storey == 0) continue;
            foreach (var x in new[] { -3.1f, 3.1f })
            {
                Box(house, "Balcony slab", new Vector3(x, y - .92f, -.51f), new Vector3(2.05f, .16f, 1.23f), concrete);
                Box(house, "Balcony railing", new Vector3(x, y - .45f, -1.08f), new Vector3(2.05f, .07f, .06f), dark, false);
                for (var bar = -4; bar <= 4; bar++)
                    Box(house, "Balcony baluster", new Vector3(x + bar * .23f, y - .66f, -1.08f),
                        new Vector3(.042f, .45f, .05f), dark, false);
            }
            Box(house, "Panel seam", new Vector3(0, y - 1.27f, -.012f), new Vector3(14, .025f, .04f), concrete, false);
        }
    }

    private static void MakeCar(Transform parent, Vector3 position, float angle, Material paint, Material glass,
        Material dark, Material trim)
    {
        var car = Group(parent, "Parked car", position);
        car.localRotation = Quaternion.Euler(0, angle, 0);
        Box(car, "Body", new Vector3(0, .69f, 0), new Vector3(1.75f, .64f, 4.15f), paint);
        Box(car, "Cabin", new Vector3(0, 1.16f, -.22f), new Vector3(1.52f, .58f, 2.02f), glass);
        Box(car, "Roof", new Vector3(0, 1.51f, -.22f), new Vector3(1.58f, .14f, 1.86f), paint, false);
        foreach (var sign in new[] { -1, 1 })
        {
            Box(car, "Bumper", new Vector3(0, .52f, sign * 2.08f), new Vector3(1.85f, .19f, .18f), dark);
            Box(car, "Side pillar", new Vector3(sign * .78f, 1.17f, -.18f), new Vector3(.08f, .58f, .13f), paint, false);
            Box(car, "Door handle", new Vector3(sign * .89f, .96f, -.38f), new Vector3(.05f, .05f, .21f), trim, false);
            foreach (var z in new[] { -1.33f, 1.33f })
            {
                var wheel = Cylinder(car, "Tyre", new Vector3(sign * .9f, .38f, z), new Vector3(.68f, .13f, .68f), dark);
                wheel.localRotation = Quaternion.Euler(0, 0, 90);
                var cap = Cylinder(car, "Hubcap", new Vector3(sign * 1.04f, .38f, z), new Vector3(.38f, .022f, .38f), trim, false);
                cap.localRotation = wheel.localRotation;
            }
            Box(car, "Headlamp", new Vector3(sign * .61f, .81f, 2.09f), new Vector3(.41f, .21f, .09f), trim, false);
            Box(car, "Rear lamp", new Vector3(sign * .61f, .79f, -2.09f), new Vector3(.36f, .20f, .09f), paint, false);
        }
    }

    private static void MakePlayground(Transform parent, Vector3 position, Material sand, Material red, Material green,
        Material timber, Material dark)
    {
        var area = Group(parent, "Playground", position);
        Box(area, "Sand bed", new Vector3(1.7f, .05f, .1f), new Vector3(2.4f, .1f, 2.5f), sand);
        foreach (var side in new[] { -1, 1 })
        {
            Box(area, "Sandbox border", new Vector3(1.7f + side * 1.2f, .16f, .1f), new Vector3(.15f, .32f, 2.65f), timber);
            Box(area, "Sandbox border", new Vector3(1.7f, .16f, .1f + side * 1.25f), new Vector3(2.5f, .32f, .15f), timber);
            foreach (var z in new[] { -.85f, .85f })
                Box(area, "Swing leg", new Vector3(-1.3f + side * .76f, 1.08f, z * .68f),
                    new Vector3(.095f, 2.3f, .095f), red).localRotation = Quaternion.Euler(Mathf.Sign(z) * 18, 0, 0);
        }
        Box(area, "Swing beam", new Vector3(-1.3f, 2.16f, 0), new Vector3(1.75f, .12f, .12f), red);
        foreach (var x in new[] { -1.54f, -1.06f })
            Box(area, "Swing chain", new Vector3(x, 1.36f, 0), new Vector3(.025f, 1.5f, .025f), dark, false);
        Box(area, "Swing seat", new Vector3(-1.3f, .61f, 0), new Vector3(.64f, .09f, .32f), timber);
        Box(area, "Bench seat", new Vector3(.2f, .51f, -2.15f), new Vector3(2.1f, .10f, .5f), timber);
        Box(area, "Bench back", new Vector3(.2f, .84f, -2.39f), new Vector3(2.1f, .40f, .09f), timber);
        foreach (var x in new[] { -.57f, .97f })
            Box(area, "Bench leg", new Vector3(x, .27f, -2.15f), new Vector3(.12f, .54f, .42f), green);
    }

    private static Transform Group(Transform parent, string name, Vector3 localPosition)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = localPosition;
        return group;
    }

    private static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material,
        bool solid = true) => Primitive(PrimitiveType.Cube, parent, name, position, size, material, solid);

    private static Transform Cylinder(Transform parent, string name, Vector3 position, Vector3 size, Material material,
        bool solid = true) => Primitive(PrimitiveType.Cylinder, parent, name, position, size, material, solid);

    private static Transform Primitive(PrimitiveType type, Transform parent, string name, Vector3 position,
        Vector3 size, Material material, bool solid)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.isStatic = true;
        return obj.transform;
    }

    private static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(SearchMaterials + name + ".mat");

    private static Material Finish(string name, string source, Color tint, float smoothness = .2f)
    {
        var material = new Material(Material(source));
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, $"{Content}/{name}.mat");
        return material;
    }

    private static AudioClip CreateAmbience()
    {
        // A seamless low traffic bed with distant bird calls, authored for this courtyard.
        const int rate = 22050;
        const int seconds = 24;
        var samples = new short[rate * seconds];
        var random = new System.Random(387);
        var calls = new[] { 2.4f, 2.85f, 9.8f, 10.1f, 10.5f, 17f, 17.45f };
        float low = 0, high = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var t = (float)i / rate;
            var noise = (float)(random.NextDouble() * 2 - 1);
            low = .995f * low + .005f * noise;
            high = .94f * high + .06f * noise;
            float value = .19f * low + .045f * high;
            value += .022f * Mathf.Sin(2 * Mathf.PI * 53 * t) * (.5f + .5f * Mathf.Sin(2 * Mathf.PI * t / 12));
            foreach (var onset in calls)
            {
                var age = t - onset;
                if (age < 0 || age > .18f) continue;
                value += .04f * Mathf.Sin(Mathf.PI * age / .18f) *
                    Mathf.Sin(2 * Mathf.PI * (2100 * age + 1800 * age * age + .5f * Mathf.Sin(38 * age)));
            }
            var seamFade = Mathf.Clamp01(Mathf.Min(t, seconds - t) / .2f);
            samples[i] = (short)(Mathf.Clamp(value * seamFade, -1, 1) * short.MaxValue);
        }
        var path = Content + "/ResidentialAmbience.wav";
        using (var stream = File.Create(path))
        using (var writer = new BinaryWriter(stream))
        {
            void FourCC(string text) => writer.Write(System.Text.Encoding.ASCII.GetBytes(text));
            FourCC("RIFF"); writer.Write(36 + samples.Length * 2); FourCC("WAVE");
            FourCC("fmt "); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
            FourCC("data"); writer.Write(samples.Length * 2);
            foreach (var sample in samples) writer.Write(sample);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

}
