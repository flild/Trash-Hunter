using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorFD110Home
{
    private const string ScenePath = "Assets/TrashHunter/Scenes/Home.unity";
    private const string Art = "Assets/TrashHunter/Content/Home/";
    private const string Shared = "Assets/TrashHunter/Content/Search/Materials/";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
            throw new InvalidOperationException("Close Home in Edit Mode before authoring.");
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var roots = scene.GetRootGameObjects();
            var env = roots.Single(r => r.name == "Environment").transform;
            var shell = env.Find("Room Shell");
            if (shell.Find("FD110 Finishes") != null) throw new InvalidOperationException("FD-110 is already authored.");
            AssetDatabase.Refresh();
            var wood = Load("Weathered_Timber");
            var iron = Load("Dark_Metal");
            var enamel = Load("Ivory");
            var plaster = Finish("Limewashed plaster", new Color(.86f, .82f, .72f), .12f, "PaintedPlaster");
            var dado = Finish("Worn oil paint", new Color(.33f, .47f, .43f), .25f, "PaintedPlaster");
            var floor = Finish("Worn screed", new Color(.52f, .49f, .44f), .11f, source: Load("Concrete"));
            floor.SetTextureScale("_BaseMap", new Vector2(6f, 7.5f));
            var blanket = Finish("Faded brick canvas", new Color(.50f, .23f, .17f), .08f, source: Load("SackWeave"));
            var curtain = Finish("Patchwork green canvas", new Color(.39f, .46f, .35f), .07f, source: Load("SackWeave"));
            var mattress = Finish("Old ticking", new Color(.78f, .74f, .64f), .08f, source: Load("SackWeave"));
            var glass = Finish("Frosted glass", new Color(.46f, .57f, .61f), .33f);
            glass.EnableKeyword("_EMISSION");
            glass.SetColor("_EmissionColor", new Color(.18f, .23f, .28f));
            var porcelain = Finish("Chipped sink enamel", new Color(.81f, .80f, .67f), .43f, source: Load("CabinetEnamel"));
            var shade = Finish("Lit opal glass", new Color(.91f, .78f, .52f), .3f);

            var finishes = Group(shell, "FD110 Finishes", Vector3.zero);
            shell.Find("Floor").GetComponent<Renderer>().sharedMaterial = floor;
            Wall(shell.Find("Back Wall"), Vector3.back, plaster, dado);
            Wall(shell.Find("Front Wall"), Vector3.forward, plaster, dado);
            Wall(shell.Find("Left Wall"), Vector3.right, plaster, dado);
            Wall(shell.Find("Right Wall"), Vector3.left, plaster, dado);
            for (int i = 1; i <= 2; i++)
            {
                var section = env.Find("Home section " + i);
                section.Find("Floor").GetComponent<Renderer>().sharedMaterial = floor;
                Wall(section.Find("Left Wall"), Vector3.right, plaster, dado);
                Wall(section.Find("Right Wall"), Vector3.left, plaster, dado);
                Wall(section.Find("End Wall"), Vector3.forward, plaster, dado);
            }

            var entrance = env.Find("Entrance");
            var door = entrance.Find("Door");
            door.GetComponent<Renderer>().sharedMaterial = wood;
            foreach (float x in new[] { 1.89f, 3.21f })
                Box(entrance, "Door jamb", new Vector3(x, 1.12f, 4.82f), new Vector3(.075f, 2.24f, .15f), iron);
            Box(entrance, "Lintel", new Vector3(2.55f, 2.24f, 4.82f), new Vector3(1.40f, .085f, .15f), iron);
            for (int i = 0; i < 2; i++)
                Box(entrance, "Reclaimed door rail", new Vector3(2.55f, .45f + 1.05f * i, 4.79f), new Vector3(1.20f, .09f, .035f), wood);

            var living = env.Find("Living Area");
            var bed = living.Find("Pallet Bed");
            bed.Find("Thin Mattress").GetComponent<Renderer>().sharedMaterial = mattress;
            bed.Find("Makeshift Pillow").GetComponent<Renderer>().sharedMaterial = mattress;
            bed.Find("Folded Blanket").GetComponent<Renderer>().sharedMaterial = blanket;
            // Keep the mattress collider available to sleep and retain the original floor footprint.
            AddFabric(bed, "Blanket hem", 18, 8, blanket, (u, v) =>
                BlanketPoint(u, v));
            Rod(bed, "Curtain track", new Vector3(-.57f, 2.51f, -.92f), new Vector3(-.57f, 2.51f, .99f), .018f, iron);
            AddFabric(bed, "Bedside curtain", 28, 12, curtain, (u, v) =>
                new Vector3(-.565f + .039f * Mathf.Cos(u * 48f), .19f + 2.28f * v, -.93f + 1.42f * u));
            for (int i = 0; i < 8; i++)
                Rod(bed, "Curtain loop", new Vector3(-.564f, 2.47f, -.91f + i * .194f),
                    new Vector3(-.564f, 2.52f, -.91f + i * .194f), .012f, iron);

            var wash = Group(env, "Wash alcove", new Vector3(-2.01f, 0, 3.80f));
            var locker = env.Find("HomeStorageCabinet");
            locker.SetParent(wash, true);
            locker.localPosition = new Vector3(-.96f, 0, 0);
            locker.localScale = new Vector3(.42f, 1f, 1f);
            var oldCabinet = env.Find("Storage Cabinet");
            oldCabinet.localPosition = new Vector3(-2.97f, .90f, 3.80f);
            oldCabinet.localScale = new Vector3(.84f, 1.8f, .8f);
            var oldTop = env.Find("Storage Top");
            oldTop.localPosition = new Vector3(-2.97f, 1.84f, 3.80f);
            oldTop.localScale = new Vector3(.88f, .08f, .9f);
            FitBasin(wash, iron, porcelain, wood, enamel);

            var desk = living.Find("Future Computer Desk");
            Box(desk, "Desk front edge", new Vector3(0, .738f, -.331f), new Vector3(1.48f, .048f, .02f), wood);
            var shelf = living.Find("Display Shelving");
            foreach (float x in new[] { -.64f, .64f })
                Rod(shelf, "Shelf wall brace", new Vector3(x, .12f, .257f), new Vector3(x, 1.83f, .257f), .016f, iron);
            var worktop = env.Find("HomeWorkbench");
            // Keep the presentation pivot, camera and bench collider paired with the current worktop.
            var workshop = Group(env, "Work bay", new Vector3(.30f, 0, 3.80f));
            worktop.SetParent(workshop, true);
            var toolRail = Box(workshop, "Empty mounting board", new Vector3(0, 1.57f, 1.055f),
                new Vector3(1.92f, .59f, .075f), wood);
            for (int i = 0; i < 6; i++)
                Box(workshop, "Reused mounting strip", new Vector3(-.78f + i * .312f, 1.73f, 1.009f),
                    new Vector3(.065f, .19f, .018f), iron);
            toolRail.transform.localRotation = Quaternion.Euler(0, 0, .65f);

            var window = Group(finishes, "High frosted window", new Vector3(1.52f, 2.42f, -4.87f));
            Box(window, "Frosted panes", Vector3.zero, new Vector3(1.60f, .70f, .045f), glass);
            foreach (var x in new[] { -.83f, 0f, .83f })
                Box(window, "Window upright", new Vector3(x, 0, .041f), new Vector3(.062f, .78f, .067f), wood);
            foreach (var y in new[] { -.375f, .375f })
                Box(window, "Window rail", new Vector3(0, y, .041f), new Vector3(1.73f, .060f, .067f), wood);
            Box(window, "Sill", new Vector3(0, -.426f, .068f), new Vector3(1.84f, .048f, .19f), wood);
            // The window dressing belongs to the barrier so it disappears when the first extension opens.
            window.SetParent(shell.Find("Front Wall"), true);

            var lights = roots.Single(r => r.name == "Lighting").transform;
            var room = lights.Find("Room Light").GetComponent<Light>();
            room.type = LightType.Point;
            room.transform.position = new Vector3(-.64f, 2.78f, 2.38f);
            room.color = new Color(1f, .80f, .57f);
            room.intensity = 5.2f;
            room.range = 7.1f;
            room.shadows = LightShadows.Soft;
            Lamp(finishes, room.transform.position, shade, iron);
            var original = living.Find("Bare Bulb");
            original.GetComponent<Light>().intensity = 3.7f;
            original.GetComponent<Light>().range = 6.7f;
            original.GetComponent<Light>().color = new Color(1, .77f, .55f);
            original.GetComponent<Light>().shadows = LightShadows.Soft;
            original.Find("Bulb").GetComponent<Renderer>().sharedMaterial = shade;
            var fill = Group(window, "Cool window fill", new Vector3(0, 0, .16f)).gameObject.AddComponent<Light>();
            fill.type = LightType.Spot;
            fill.spotAngle = 118f;
            fill.innerSpotAngle = 62f;
            fill.transform.localRotation = Quaternion.Euler(22f, 0, 0);
            fill.color = new Color(.64f, .78f, 1f);
            fill.range = 5.1f;
            fill.intensity = 2.4f;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.36f, .36f, .34f);
            EditorUtility.SetDirty(floor);
            EditorUtility.SetDirty(glass);
            EditorUtility.SetDirty(shade);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { scene = scene.path, saved = true };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    private static Vector3 BlanketPoint(float u, float v)
    {
        float overhang = Mathf.Clamp01(v * 7f);
        return new Vector3(.452f + (.039f + .010f * Mathf.Sin(u * 27f)) * overhang,
            .347f - .148f * v, .01f + .92f * u);
    }

    private static void FitBasin(Transform wash, Material iron, Material enamel, Material wood, Material ivory)
    {
        foreach (float x in new[] { -.40f, .40f })
        foreach (float z in new[] { -.27f, .27f })
            Box(wash, "Utility stand leg", new Vector3(x, .39f, z), new Vector3(.045f, .78f, .045f), iron, true);
        Box(wash, "Stand crosspiece", new Vector3(0, .33f, .27f), new Vector3(.83f, .07f, .045f), iron);
        Box(wash, "Basin support", new Vector3(0, .704f, 0), new Vector3(.94f, .09f, .65f), wood, true);
        var rings = new (float x, float z, float y, float radius)[]
        {
            (.47f, .33f, .748f, .049f), (.48f, .34f, .908f, .061f), (.44f, .30f, .923f, .059f),
            (.377f, .233f, .901f, .052f), (.302f, .168f, .757f, .065f)
        };
        var grid = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        const int round = 5;
        int stride = 4 * (round + 1);
        foreach (var ring in rings)
        {
            for (int corner = 0; corner < 4; corner++)
            for (int step = 0; step <= round; step++)
            {
                float angle = (corner + step / (float)round) * Mathf.PI * .5f;
                float x = (corner is 0 or 3 ? 1f : -1f) * (ring.x - ring.radius) + ring.radius * Mathf.Cos(angle);
                float z = (corner < 2 ? 1f : -1f) * (ring.z - ring.radius) + ring.radius * Mathf.Sin(angle);
                grid.Add(new Vector3(x, ring.y, z));
                uvs.Add(new Vector2(x + .5f, (z + .34f) / .68f));
            }
        }
        for (int row = 0; row < rings.Length - 1; row++)
        for (int i = 0; i < stride; i++)
        {
            int a = row * stride + i;
            int b = row * stride + (i + 1) % stride;
            indices.AddRange(new[] { a, a + stride, b, b, a + stride, b + stride });
        }
        int center = grid.Count;
        grid.Add(new Vector3(0, rings[^1].y, 0));
        uvs.Add(new Vector2(.5f, .5f));
        for (int i = 0; i < stride; i++)
            indices.AddRange(new[] { center, center - stride + (i + 1) % stride, center - stride + i });
        var bowl = MeshObject(wash, "Utility Basin", grid, uvs, indices, enamel);
        bowl.gameObject.AddComponent<MeshCollider>().sharedMesh = bowl.GetComponent<MeshFilter>().sharedMesh;
        Rod(wash, "Drain grille", new Vector3(0, .758f, .045f), new Vector3(0, .773f, .045f), .040f, iron);
        Rod(wash, "Exposed waste pipe", new Vector3(0, .73f, .045f), new Vector3(0, .28f, .045f), .027f, iron);
        Rod(wash, "Waste pipe return", new Vector3(0, .28f, .03f), new Vector3(0, .28f, 1.088f), .025f, iron);
        Rod(wash, "Water riser", new Vector3(.29f, .17f, .315f), new Vector3(.29f, 1.15f, .315f), .018f, iron);
        Rod(wash, "Tap spout", new Vector3(.29f, 1.15f, .32f), new Vector3(.29f, 1.15f, .10f), .025f, iron);
        Rod(wash, "Tap outlet", new Vector3(.29f, 1.15f, .10f), new Vector3(.29f, 1.098f, .10f), .026f, iron);
        Rod(wash, "Tap handle", new Vector3(.21f, 1.19f, .31f), new Vector3(.38f, 1.19f, .31f), .015f, iron);
        Box(wash, "Splash panel backer", new Vector3(0, 1.166f, .373f), new Vector3(1.09f, .55f, .046f), wood, true);
        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 6; col++)
            Box(wash, "Salvaged splash tile", new Vector3(-.45f + col * .18f, .99f + row * .18f, .350f),
                new Vector3(.174f, .174f, .017f), (row == 0 && col % 3 == 2) ? enamel : ivory);
    }

    private static void Lamp(Transform parent, Vector3 position, Material glass, Material iron)
    {
        Rod(parent, "Pendant lead", position + Vector3.up * .10f, new Vector3(position.x, 3.2f, position.z), .014f, iron);
        Rod(parent, "Pendant shade", position + Vector3.up * .094f, position + Vector3.up * .19f, .18f, iron);
        Rod(parent, "Opal diffuser", position + Vector3.up * .065f, position + Vector3.up * .108f, .142f, glass);
    }

    private static void Wall(Transform wall, Vector3 normal, Material plaster, Material dado)
    {
        // Finish on the existing collider plane. Paint uses that plane and sits above the finish.
        var bounds = new Bounds(wall.position, wall.lossyScale);
        var across = Vector3.Cross(Vector3.up, normal);
        float width = Vector3.Dot(new Vector3(Mathf.Abs(across.x), 0, Mathf.Abs(across.z)), bounds.size);
        var origin = bounds.center + normal * (Mathf.Abs(normal.x) * bounds.extents.x +
            Mathf.Abs(normal.z) * bounds.extents.z + .0002f) - Vector3.up * bounds.extents.y;
        Panel("Oil-painted dado", 0, 1.07f, dado);
        Panel("Limewashed wall", 1.07f, bounds.size.y, plaster);
        wall.GetComponent<Renderer>().enabled = false;

        void Panel(string name, float bottom, float top, Material material)
        {
            var a = wall.InverseTransformPoint(origin - across * (width * .5f) + Vector3.up * bottom);
            var b = wall.InverseTransformPoint(origin + across * (width * .5f) + Vector3.up * bottom);
            var c = wall.InverseTransformPoint(origin - across * (width * .5f) + Vector3.up * top);
            var d = wall.InverseTransformPoint(origin + across * (width * .5f) + Vector3.up * top);
            var mesh = MeshObject(wall, name, new[] { a, b, c, d },
                new[] { new Vector2(0, bottom / 2), new Vector2(width / 2, bottom / 2),
                    new Vector2(0, top / 2), new Vector2(width / 2, top / 2) },
                new[] { 0, 1, 2, 1, 3, 2 }, material);
            mesh.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
        }
    }

    private static void AddFabric(Transform parent, string name, int across, int down, Material material, Func<float, float, Vector3> point)
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        int stride = across + 1;
        for (int y = 0; y <= down; y++)
        for (int x = 0; x <= across; x++)
        {
            float u = x / (float)across;
            float v = y / (float)down;
            vertices.Add(point(u, v));
            uv.Add(new Vector2(u, v));
            if (x == across || y == down) continue;
            int a = y * stride + x;
            triangles.AddRange(new[] { a, a + 1, a + stride, a + 1, a + stride + 1, a + stride });
        }
        var obj = MeshObject(parent, name, vertices, uv, triangles, material);
        obj.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
    }

    private static Transform MeshObject(Transform parent, string name, IEnumerable<Vector3> vertices,
        IEnumerable<Vector2> uv, IEnumerable<int> indices, Material material)
    {
        var mesh = new Mesh { name = name, vertices = vertices.ToArray(), uv = uv.ToArray(), triangles = indices.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        string bundle = Art + "ShelterGeometry.asset";
        var existing = AssetDatabase.LoadMainAssetAtPath(bundle);
        if (existing == null) AssetDatabase.CreateAsset(mesh, bundle);
        else AssetDatabase.AddObjectToAsset(mesh, existing);
        var obj = Group(parent, name, Vector3.zero);
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return obj;
    }

    private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>(Shared + name + ".mat")
        ?? throw new InvalidOperationException("Missing project material " + name);

    private static Material Finish(string name, Color color, float smoothness, string texture = null, Material source = null)
    {
        var path = Art + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = source == null ? new Material(Shader.Find("Universal Render Pipeline/Lit")) : new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0f);
        if (texture != null)
        {
            var normalPath = Art + texture + "Normal.jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + texture + ".jpg"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.SetFloat("_BumpScale", .6f);
            material.EnableKeyword("_NORMALMAP");
        }
        if (name.EndsWith("canvas", StringComparison.Ordinal)) material.SetFloat("_Cull", (float)CullMode.Off);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Transform Group(Transform parent, string name, Vector3 position)
    {
        var obj = new GameObject(name).transform;
        obj.SetParent(parent, false);
        obj.localPosition = position;
        return obj;
    }

    private static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.transform.SetParent(parent, false);
        obj.name = name;
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj.transform;
    }

    private static void Rod(Transform parent, string name, Vector3 start, Vector3 end, float radius, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.SetLocalPositionAndRotation((start + end) / 2, Quaternion.FromToRotation(Vector3.up, end - start));
        obj.transform.localScale = new Vector3(radius * 2, Vector3.Distance(start, end) / 2, radius * 2);
        obj.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
    }
}
