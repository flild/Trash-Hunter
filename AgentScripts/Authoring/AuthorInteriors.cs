using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorInteriors
{
    const string Content = "Assets/TrashHunter/Content/";
    const string Art = Content + "Interiors/";
    const string Log = "Logs/InteriorStudy/";
    static readonly string[] Rooms = { "Home", "Trader", "Pawnshop", "RepairShop" };

    public static object Survey() => Visit(false);
    public static object Apply() => Visit(true);

    static object Visit(bool apply)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            SceneManager.GetActiveScene().isDirty || string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
            throw new InvalidOperationException("Requires one saved, clean scene in Edit Mode.");
        Directory.CreateDirectory(Log);
        AssetDatabase.Refresh();
        var original = SceneManager.GetActiveScene().path;
        var report = new List<string>();
        try
        {
            foreach (var room in Rooms)
            {
                var scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/" + room + ".unity");
                var roots = scene.GetRootGameObjects();
                var all = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var summary = new List<string>();
                foreach (var t in all)
                {
                    if (t.TryGetComponent<Renderer>(out var r))
                        summary.Add($"{t.parent?.name}/{t.name}: {r.bounds.center:F3} {r.bounds.size:F3} {r.sharedMaterial?.name}");
                    else if (t.TryGetComponent<Light>(out var l)) summary.Add($"Light {t.name} {t.position} {l.intensity} {l.type}");
                    else if (t.name.Contains("Entry") || t.name.Contains("View"))
                        summary.Add($"{t.name} {t.position} {t.eulerAngles}");
                }
                File.WriteAllLines(Log + room + ".txt", summary);
                if (apply)
                {
                    Dress(room, all);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                }
                var entry = all.Single(t => t && t.name.EndsWith(" Entry"));
                Photo(room, entry.position + Vector3.up * 1.56f, entry.eulerAngles + Vector3.right * 5);
                if (room == "Pawnshop") Photo("Display",new(.73f,1.585f,-.55f),new(19,77,0));
                if (room == "Home") Photo("Bench", new(-.55f,1.58f,-.5f), new(7,3,0));
                if (room == "Pawnshop") Photo("Window", new(-.24f,1.58f,.05f), new(8,10,0));
                var fittings = scene.GetRootGameObjects().SingleOrDefault(r => r.name == "Interior fittings");
                if (fittings)
                {
                    var visible = fittings.GetComponentsInChildren<MeshRenderer>();
                    if (visible.Any(r => !r.GetComponent<MeshFilter>().sharedMesh ||
                            r.sharedMaterials.Any(m => !m || !m.shader.isSupported)))
                        throw new InvalidOperationException("Missing mesh or material in " + room);
                    report.Add($"{room}: {visible.Length} renderers, {fittings.GetComponentsInChildren<Light>().Length} new lights");
                }
            }
        }
        finally { if (SceneManager.GetActiveScene().path != original) EditorSceneManager.OpenScene(original); }
        return report;
    }

    static void Photo(string name, Vector3 eye, Vector3 angles)
    {
        var camera = new GameObject("Inspection").AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(960,540,24);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(960,540,TextureFormat.RGB24,false);
        try
        {
            camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(angles));
            camera.fieldOfView = 66;
            camera.nearClipPlane = .03f;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,960,540),0,0);
            File.WriteAllBytes(Log + name + ".png", pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(pixels);
        }
    }

    const string Plaster = "worn_plaster_wall";
    const string Boards = "weathered_brown_planks";
    const string Mosaic = "old_mosaic_floor";
    static Material iron, brass, paper, pine, crimson, ink, enamel, warm, cold, red, plaster, dado, floor, ceiling;
    static Transform decor;
    static readonly Dictionary<Material, List<CombineInstance>> Parts = new();
    static Mesh cube, cylinder, ball;

    static T Asset<T>(string path) where T : Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

    static Material Finish(string name, string color, float shine = .2f, float metal = 0,
        string texture = null, float u = 1, float v = 1, float glow = 0)
    {
        var path = Art + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        if (!ColorUtility.TryParseHtmlString("#" + color, out var tint)) throw new ArgumentException(color);
        m.SetColor("_BaseColor", tint);
        if (glow == 0)
        {
            m.SetFloat("_Smoothness", shine);
            m.SetFloat("_Metallic", metal);
        }
        if (texture != null)
        {
            var normal = Art + texture + "_nor_gl_2k.jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(normal);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            m.SetTexture("_BaseMap", Asset<Texture2D>(Art + texture + "_diff_2k.jpg"));
            m.SetTextureScale("_BaseMap", new Vector2(u, v));
            m.SetTexture("_BumpMap", Asset<Texture2D>(normal));
            m.SetFloat("_BumpScale", texture == Plaster ? .68f : .8f);
            m.EnableKeyword("_NORMALMAP");
        }
        if (glow > 0)
        {
            m.shader = Shader.Find("Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", new Color(tint.r*glow,tint.g*glow,tint.b*glow,1));
        }
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);
        return m;
    }

    static void Materials(string room)
    {
        bool home = room == "Home", trader = room == "Trader", shop = room == "Pawnshop";
        iron = Finish("Parkerized iron", "393D3B", .44f, .52f);
        brass = Finish("Tarnished brass", "BC884B", .46f, .58f);
        ink = Finish("Ebonite", "211E1C", .32f);
        enamel = Finish("Jade enamel", "28504B", .4f, .18f);
        paper = Finish("Ledger", "DFC696");
        crimson = Finish("Oxide", "84372A", .31f);
        warm = Finish("Tungsten", "FFCF83", glow: 1.12f);
        cold = Finish("Fluorescent", "B4DFE4", glow: .87f);
        red = Finish("Indicator", "FF3914", glow: 1.12f);
        pine = Finish("Reclaimed boards", "FAE2C2", .29f, 0, Boards);
        ceiling = Finish("Smoke stains", "9C978B", .08f, 0, Plaster, 3, 3);
        plaster = Finish(room + " render", shop ? "EED5BA" : trader ? "BBA583" : home ? "D8C6A7" : "BFCDCA",
            .14f, 0, Plaster, home ? .78f : 2.35f, home ? .78f : 1.15f);
        dado = Finish(room + " skirting", shop ? "7E3730" : home ? "57726A" : trader ? "A2825F" : "43626A",
            .26f, 0, trader ? Boards : Plaster, home ? .8f : 3, home ? .8f : .52f);
        floor = Finish(room + " floor", home || trader ? "FAE8CD" : "BDB9AC", .24f, 0,
            home || trader ? Boards : Mosaic, home || trader ? 4 : 3, home || trader ? 5 : 3);
    }

    static Mesh Primitive(PrimitiveType type)
    {
        var go = GameObject.CreatePrimitive(type);
        var mesh = go.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(go);
        return mesh;
    }

    // Only the fixed trim is batched. Item meshes keep their original UVs and materials.
    static void Part(Mesh mesh, Material m, Vector3 p, Vector3 size, Quaternion rotation)
    {
        if (!Parts.TryGetValue(m, out var group)) Parts[m] = group = new();
        group.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(p,rotation,size) });
    }

    static void Box(Material m, Vector3 p, Vector3 size, float yaw = 0, float roll = 0) =>
        Part(cube,m,p,size,Quaternion.Euler(0,yaw,roll));

    static void Rod(Material m, Vector3 a, Vector3 b, float radius) =>
        Part(cylinder,m,(a+b)*.5f,new(radius*2,(b-a).magnitude*.5f,radius*2),Quaternion.FromToRotation(Vector3.up,b-a));

    static void Orb(Material m, Vector3 p, Vector3 size) => Part(ball,m,p,size,Quaternion.identity);

    static void Cable(Material m, Vector3 a, Vector3 b, float sag, float radius = .009f)
    {
        var start = a;
        for (int i=1;i<=16;i++)
        {
            float t = i/16f;
            var end = Vector3.Lerp(a,b,t) + Vector3.down*(4*t*(1-t)*sag);
            Rod(m,start,end,radius);
            start = end;
        }
    }

    static Transform Child(string name, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }

    static void Batch(string room)
    {
        var merged = new Mesh { name = room, indexFormat = IndexFormat.UInt32 };
        var meshes = new List<CombineInstance>();
        foreach (var parts in Parts.Values)
        {
            var temp = new Mesh { indexFormat = IndexFormat.UInt32 };
            temp.CombineMeshes(parts.ToArray());
            meshes.Add(new CombineInstance { mesh = temp });
        }
        merged.CombineMeshes(meshes.ToArray(),false,false);
        foreach (var part in meshes) Object.DestroyImmediate(part.mesh);
        string path = Art + room + ".asset";
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!saved) AssetDatabase.CreateAsset(merged,path);
        else
        {
            EditorUtility.CopySerialized(merged,saved);
            Object.DestroyImmediate(merged);
            merged = saved;
            AssetDatabase.SaveAssetIfDirty(saved);
        }
        var go = Child("Fittings",decor).gameObject;
        go.AddComponent<MeshFilter>().sharedMesh = merged;
        go.AddComponent<MeshRenderer>().sharedMaterials = Parts.Keys.ToArray();
        Parts.Clear();
    }

    static Bounds BoundsOf(IEnumerable<Renderer> renderers)
    {
        var bounds = renderers.First().bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    // Copy visual components only. No loot, behaviours, lights or collision in the furnishings.
    static void Prop(string id, Vector3 basePoint, float maxSize, float yaw = 0)
    {
        var file = id == "Radio" ? "RadioSV17" : id;
        var source = Asset<GameObject>($"{Content}Models/Items/{id}/Prefabs/{file}.prefab");
        var root = Child(id,decor);
        foreach (var r in source.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
            bool visible = true;
            for (var t = r.transform; t && t != source.transform; t = t.parent)
                if (!t.gameObject.activeSelf) visible = false;
            if (!visible || r.name.Contains("Broken") || r.name.Contains("Dirt")) continue;
            var child = Child(r.name,root);
            child.localPosition = source.transform.InverseTransformPoint(r.transform.position);
            child.localRotation = Quaternion.Inverse(source.transform.rotation) * r.transform.rotation;
            child.localScale = r.transform.lossyScale;
            child.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            child.gameObject.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
        }
        var parts = root.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) throw new InvalidOperationException(id);
        var s = BoundsOf(parts).size;
        root.localScale *= maxSize/Mathf.Max(s.x,s.y,s.z);
        root.rotation = Quaternion.Euler(0,yaw,0);
        var b = BoundsOf(parts);
        root.position += basePoint - new Vector3(b.center.x,b.min.y,b.center.z);
    }

    static Light Lamp(string name, Vector3 p, Vector3 target, Color tint, float power, float range,
        float angle = 0, bool shadow = false)
    {
        var l = Child(name,decor).gameObject.AddComponent<Light>();
        l.transform.position = p;
        l.color = tint;
        l.intensity = power;
        l.range = range;
        l.type = angle > 0 ? LightType.Spot : LightType.Point;
        if (angle > 0)
        {
            l.transform.forward = target-p;
            l.spotAngle = angle;
            l.innerSpotAngle = angle*.56f;
        }
        if (shadow)
        {
            l.shadows = LightShadows.Soft;
            l.shadowStrength = .86f;
            l.shadowBias = .03f;
            l.shadowNormalBias = .18f;
        }
        return l;
    }

    static readonly Color Amber = new(1,.74f,.46f), Blue = new(.52f,.78f,1), Ice = new(.72f,.96f,1);
    static void Pendant(float x,float y,float z,float top)
    {
        Rod(ink,new(x,y,z),new(x,top,z),.014f);
        Rod(iron,new(x,y+.10f,z),new(x,y+.23f,z),.06f);
        Orb(enamel,new(x,y+.035f,z),new(.45f,.23f,.45f));
        Rod(brass,new(x,y-.012f,z),new(x,y+.01f,z),.231f);
        Rod(warm,new(x,y-.026f,z),new(x,y-.012f,z),.213f);
        Orb(warm,new(x,y-.038f,z),new(.12f,.12f,.12f));
    }

    static void Books(Vector3 p,int count)
    {
        for(int i=0;i<count;i++)
        {
            var c = p + new Vector3(i*.063f,.13f,0);
            var cover = i%3==0 ? crimson : i%2==0 ? enamel : ink;
            Box(cover,c,new(.058f,.26f,.21f));
            Box(paper,c-new Vector3(0,-.015f,.106f),new(.041f,.112f,.004f));
            Box(brass,c-new Vector3(0,.085f,.106f),new(.039f,.013f,.004f));
        }
    }

    static void Parcel(Vector3 p, float w, float h, float d, float yaw=0)
    {
        var turn = Quaternion.Euler(0,yaw,0);
        var kraft = Finish("Kraft","B38857",.09f);
        Box(kraft,p+Vector3.up*h*.5f,new(w,h,d),yaw);
        Box(paper,p+Vector3.up*(h-.026f),new(w+.008f,.055f,d+.01f),yaw);
        Box(ink,p+Vector3.up*(h*.5f),new(.012f,h+.01f,d+.012f),yaw);
        Box(paper,p+turn*new Vector3(-w*.24f,h*.43f,-d*.5f-.003f),new(w*.27f,h*.27f,.005f),yaw);
    }

    static void Stock(float x,float y,float z,float step)
    {
        Books(new(x-.62f,y,z),5);
        Parcel(new(x+.24f,y,z),.36f,.25f,.37f,4);
        Parcel(new(x-.26f,y+step,z),.35f,.2f,.34f,-4);
        Books(new(x+.07f,y+step,z),5);
        Prop("CoffeeTin",new(x-.55f,y+step*2,z),.21f,-10);
        Prop("Radio",new(x-.21f,y+step*2,z),.32f,9);
        Parcel(new(x+.22f,y+step*2,z),.34f,.23f,.32f);
    }

    static void Noticeboard(Vector3 p,float yaw)
    {
        var q = Quaternion.Euler(0,yaw,0);
        Box(pine,p,new(1.34f,.84f,.045f),yaw);
        Box(ink,p+q*new Vector3(0,0,-.026f),new(1.28f,.78f,.011f),yaw);
        for(int i=0;i<8;i++)
        {
            float tilt = (i*37%15)-7;
            var local = q*Quaternion.Euler(0,0,tilt);
            var a = p+q*new Vector3(-.44f+.291f*(i%4),.178f-.345f*(i/4),-.039f-i*.002f);
            Box(i==3 ? crimson : paper,a,new(.223f,.298f,.004f),yaw,tilt);
            for (int k=0;k<6;k++)
                Box(k==0 ? crimson : iron,a+local*new Vector3(0,.09f-k*.032f,-.004f),
                    new(k%3==0 ? .114f : .171f,k==0 ? .019f : .005f,.003f),yaw,tilt);
            Orb(brass,a+local*new Vector3(0,.132f,-.008f),Vector3.one*.019f);
        }
    }

    static void Dress(string room, Transform[] all)
    {
        var old = all.SingleOrDefault(t => !t.parent && t.name == "Interior fittings");
        if (old) Object.DestroyImmediate(old.gameObject);
        all = all.Where(t => t).ToArray();
        decor = new GameObject("Interior fittings").transform;
        cube = Primitive(PrimitiveType.Cube);
        ball = Primitive(PrimitiveType.Sphere);
        cylinder = Primitive(PrimitiveType.Cylinder);
        Materials(room);
        bool home = room == "Home", trader = room == "Trader", shop = room == "Pawnshop";
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = home ? new Color(.30f,.32f,.36f) : new Color(.26f,.29f,.34f);
        RenderSettings.reflectionIntensity = .25f;

        foreach (var t in all)
        {
            if (t.TryGetComponent<Light>(out var l))
            {
                if ((shop || room == "RepairShop") && (t.parent?.name is "Pawnshop" or "Repair Shop") ||
                    trader && t.name == "Room Light") l.enabled = false;
                if (home && t.name == "Room Light") { l.intensity = 4.2f; l.color = Amber; }
                if (home && t.name == "Bare Bulb") { l.intensity = 3.3f; l.color = Amber; }
                if (home && t.name == "Cool window fill") { l.intensity = 6; l.color = Blue; l.range = 7; }
            }
            if (!t.TryGetComponent<MeshRenderer>(out var r)) continue;
            Material m = null;
            var parent = t.parent?.name;
            if (parent == "Room Shell" || parent == "Pawnshop" || parent == "Repair Shop" ||
                parent != null && parent.StartsWith("Home section"))
            {
                if (t.name is "Floor" or "Concrete floor") m = floor;
                if (t.name == "Ceiling") m = ceiling;
                if (!home && (t.name.EndsWith(" Wall") || t.name.EndsWith(" wall"))) m = plaster;
                if (t.name.EndsWith("dado") || t.name.EndsWith("wall paint")) m = dado;
                if (t.name.Contains("diffuser") || t.name == "Entrance light") m = cold;
                if (t.name is "Dado cap" or "Storage shelf") m = pine;
            }
            if (home && t.name == "Limewashed wall") m = plaster;
            if (home && t.name == "Oil-painted dado") m = dado;
            if (home && t.name == "Frosted panes") m = Finish("Dusk", "76AACE", glow:.59f);
            if (home && parent is "Kitchenette" or "Future Computer Desk" or "Display Shelving" &&
                r.sharedMaterial.name == "Weathered_Timber") m = pine;
            if (parent is "HomeWorkbench" or "TraderCounter" or "TraderStockCabinet")
            {
                if (r.sharedMaterial.name.StartsWith("ENV060"))
                    m = r.sharedMaterial.name.Contains("Green") ? enamel :
                        r.sharedMaterial.name.Contains("Steel") ? iron : pine;
            }
            if (shop)
            {
                if (t.name is "Painted plinth" or "Sign backing") m = enamel;
                if (t.name is "Top rail" or "Corner post" or "Grille sill" or "Crossbar") m = brass;
                if (t.name is "Display lining") m = crimson;
                if (t.name is "Wood rim" or "Pass-through shelf") m = pine;
                if (t.name.StartsWith("Glass ") || t.name.Contains("window glass"))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (m && r.sharedMaterial != m)
            {
                r.sharedMaterial = m;
                if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
        }

        if (shop || room == "RepairShop")
        {
            foreach (var item in all.Where(t => t.parent && t.parent.name is "Clock and cassette showcase"
                        or "Radio showcase" or "Back stock" or "Repair Bench" or "Parts and equipment"))
            {
                if (item.name is "AlarmClock" or "PortableCassettePlayer" or "Radio" or "HandheldRadio"
                    or "WallClock" or "Boombox" or "Speaker" or "DeskLamp" or "DeskFan" or "PowerDrill")
                {
                    if (item.gameObject.activeSelf)
                    {
                        item.gameObject.SetActive(false);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(item.gameObject);
                    }
                }
            }
            Entry(shop ? -.55f : -.85f, shop ? -3.4f : -2.54f);
        }
        float width = home || trader ? 3.9f : shop ? 3.13f : 2.61f;
        float depth = home || trader ? 4.9f : shop ? 3.63f : 2.71f;
        float height = home || trader ? 3.2f : shop ? 2.88f : 2.78f;
        foreach (int side in new[]{-1,1})
        {
            float x = side*(width-.022f);
            Box(iron,new(x,.071f,0),new(.048f,.142f,depth*2));
            Box(pine,new(x,height-.068f,0),new(.117f,.136f,depth*2));
            if (!home && !shop) Box(iron,new(x,1.036f,0),new(.056f,.045f,depth*2));
            Rod(iron,new(x-side*.081f,height-.23f,-depth),new(x-side*.081f,height-.23f,depth),.042f);
            for (float z=-depth+.54f;z<depth;z+=1.46f)
            {
                Rod(brass,new(x-side*.081f,height-.23f,z),new(x-side*.081f,height-.23f,z+.038f),.055f);
                Box(iron,new(x,height-.23f,z),new(.17f,.033f,.03f));
            }
        }
        switch (room)
        {
            case "Pawnshop": Pawnshop(all); break;
            case "RepairShop": Electrician(); break;
            case "Trader": Trader(); break;
            case "Home": Home(); break;
        }
        Batch(room);
    }

    static void Entry(float x,float z)
    {
        foreach(float side in new[]{-1,1})
            Box(iron,new(x+side*.594f,1.04f,z),new(.075f,2.08f,.062f));
        Box(iron,new(x,2.09f,z),new(1.26f,.09f,.068f));
        Box(pine,new(x,1.53f,z),new(.78f,.51f,.056f));
        Box(cold,new(x,1.53f,z+.031f),new(.68f,.41f,.011f));
        for(int i=-2;i<=2;i++)
            Rod(iron,new(x+i*.128f,1.30f,z+.052f),new(x+i*.128f,1.76f,z+.052f),.012f);
        Box(iron,new(x,.21f,z),new(.955f,.26f,.034f));
        Lamp("Street spill",new(x,1.55f,z+.14f),new(x,.1f,z+1.6f),Blue,2.6f,4.7f,112);
    }

    static void Window(float x,float y,float z,float yaw, float width)
    {
        var rot = Quaternion.Euler(0,yaw,0);
        Vector3 Pos(float a,float b,float c) => new Vector3(x,y,z) + rot*new Vector3(a,b,c);
        Box(pine,Pos(0,0,0),new(width,1.26f,.071f),yaw);
        Box(Finish("Dusk", "76AACE", glow:.59f),Pos(0,0,-.041f),new(width-.13f,1.13f,.019f),yaw);
        Box(pine,Pos(0,-.63f,-.044f),new(width+.12f,.074f,.23f),yaw);
        for(int i=-4;i<=4;i++) Box(iron,Pos(width*.10f*i,0,-.07f),new(i==0?.058f:.017f,1.19f,.04f),yaw);
        for(int i=-1;i<=1;i++) Box(iron,Pos(0,i*.375f,-.085f),new(width,.027f,.036f),yaw);
        for(int i=0;i<8;i++) Box(iron,Pos(0,.54f-.079f*i,-.126f),new(width-.08f,.051f,.059f),yaw,i==7 ? -3 : 0);
        Lamp("Window spill",Pos(0,-.15f,-.18f),Pos(.22f,-1.47f,-3.1f),Blue,5,5.7f,98,true);
    }

    static void Pawnshop(Transform[] all)
    {
        const string cctv = Content + "Models/Environment/WorkshopCamera/";
        var camera = Object.Instantiate(Asset<GameObject>(cctv + "Export/WorkshopCamera.fbx"), decor);
        camera.name = "Security camera";
        camera.transform.SetPositionAndRotation(new Vector3(2.143f,2.38f,1.832f),Quaternion.Euler(0,180,0));
        var head = camera.transform.Find("Head");
        head.rotation = Quaternion.Euler(14,206,0) * head.localRotation;
        foreach (var r in camera.GetComponentsInChildren<MeshRenderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => Asset<Material>(cctv+"Materials/"+m.name+".mat")).ToArray();
        var originalGlass = Asset<Material>(Content+"Pawnshop/Showcase glass.mat");
        var glassPath = Art + "Worn safety glass.mat";
        var hatch = AssetDatabase.LoadAssetAtPath<Material>(glassPath);
        if (!hatch)
        {
            hatch = new Material(originalGlass);
            AssetDatabase.CreateAsset(hatch,glassPath);
        }
        hatch.SetFloat("_Smoothness",.48f);
        EditorUtility.SetDirty(hatch);
        AssetDatabase.SaveAssetIfDirty(hatch);
        all.Single(t => t.name == "Service window glass").GetComponent<Renderer>().sharedMaterial = hatch;
        Window(3.12f,1.88f,.09f,90,2.1f);
        Noticeboard(new(-3.13f,1.83f,-.2f),-90);
        Lamp("Book light",new(1.11f,2.39f,1.36f),new(.99f,1,1.53f),Amber,1.95f,2.6f,76,true);
        Lamp("Stock fill",new(-1.11f,2.27f,2.53f),new(-1.67f,1.24f,3.3f),Amber,1.72f,2.84f,114);
        Lamp("Stock return",new(1.65f,2.43f,2.46f),new(1.8f,1,3.21f),Ice,1.24f,2.86f,102);
        Stock(-1.83f,.392f,3.15f,.464f);
        Prop("WallClock",new(.32f,1.83f,3.59f),.45f,180);
        Prop("Boombox",new(1.66f,1.01f,3.16f),.61f,171);
        Prop("Speaker",new(.84f,1.01f,3.16f),.42f,180);
        Prop("Speaker",new(2.26f,1.01f,3.16f),.42f,180);
        Box(pine,new(1.77f,1.62f,3.42f),new(1.91f,.062f,.48f));
        Books(new(1.01f,1.651f,3.42f),7);
        Parcel(new(2.12f,1.651f,3.39f),.64f,.34f,.38f);
        // Locked side panels continue the grille down to the floor.
        foreach(int s in new[]{-1,1})
        {
            float x = 2.43f*s;
            Box(enamel,new(x,.54f,1.96f),new(1.45f,1.08f,.095f));
            Box(pine,new(x,1.06f,1.96f),new(1.46f,.09f,.125f));
            Box(iron,new(x,2.49f,1.92f),new(1.46f,.12f,.15f));
            Box(brass,new(x,1.74f,1.92f),new(1.44f,.039f,.058f));
            for(int i=-4;i<=4;i++) Rod(iron,new(x+i*.15f,1.08f,1.92f),new(x+i*.15f,2.48f,1.92f),.018f);
            var barrier = Child("Grille wing",decor).gameObject.AddComponent<BoxCollider>();
            barrier.center = new(x,1.24f,1.96f);
            barrier.size = new(1.446f,2.48f,.1f);
            Box(iron,new(x,.1f,1.9f),new(1.45f,.18f,.035f));
            for(int i=-3;i<=3;i++) Box(iron,new(x+i*.2f,.55f,1.897f),new(.025f,.934f,.04f));
        }
        Box(pine,new(0,2.68f,1.94f),new(6.32f,.38f,.135f));
        Box(brass,new(0,2.48f,1.833f),new(6.3f,.026f,.027f));
        Box(ink,new(0,2.315f,1.91f),new(1.28f,.42f,.086f));
        foreach(float y in new[]{2.097f,2.446f}) Box(brass,new(0,y,1.805f),new(1.21f,.022f,.026f));
        // Three suspended gilded pawnbroker's balls above the service hatch.
        for(int i=-1;i<=1;i++)
        {
            float y = i==0 ? 2.57f : 2.66f;
            Rod(brass,new(i*.156f,2.852f,1.78f),new(i*.156f,y,1.78f),.009f);
            Orb(brass,new(i*.156f,y,1.78f),Vector3.one*.137f);
        }
        // Glazed lower section, felt risers, vintage electronics.
        Box(ink,new(0,.622f,1.986f),new(2.75f,.578f,.052f));
        Box(crimson,new(0,.352f,1.673f),new(2.738f,.029f,.625f));
        Box(warm,new(0,.897f,1.42f),new(2.68f,.024f,.025f));
        Prop("VhsCamcorder",new(-.82f,.369f,1.65f),.456f,146);
        Prop("RotaryPhone",new(.01f,.369f,1.66f),.414f,161);
        Prop("Typewriter",new(.84f,.369f,1.65f),.483f,194);
        foreach (float x in new[]{-1.383f,-.43f,.43f,1.383f})
            Box(brass,new(x,.623f,1.347f),new(.024f,.59f,.034f));
        foreach(float x in new[]{-.86f,0,.86f})
            Lamp("Under counter",new(x,.849f,1.47f),new(x,.33f,1.72f),Amber,.31f,1.09f,115);
        var glass = Child("Counter glazing",decor).gameObject;
        glass.transform.position = new(0,.624f,1.362f);
        glass.transform.localScale = new(2.741f,.569f,.009f);
        glass.AddComponent<MeshFilter>().sharedMesh = cube;
        var pane = glass.AddComponent<MeshRenderer>();
        pane.sharedMaterial = Asset<Material>(Content+"Pawnshop/Showcase glass.mat");
        pane.shadowCastingMode = ShadowCastingMode.Off;
        foreach (var t in all.Where(t => t.name.EndsWith("showcase")))
        {
            bool left = t.name.StartsWith("Clock");
            Vector3 At(float x,float y,float z) => t.TransformPoint(new Vector3(x,y,z));
            float yaw = t.eulerAngles.y;
            Lamp("Card wash",At(0,1.48f,-.77f),At(0,.82f,-.32f),Amber,1.1f,1.62f,105);
            Box(warm,At(0,1.196f,-.315f),new(1.59f,.014f,.017f),yaw);
            Box(brass,At(0,.116f,-.355f),new(1.63f,.014f,.021f),yaw);
            foreach (int i in new[]{-1,1})
            {
                var p = At(i*.42f,.785f,.037f);
                Box(ink,p,new(.468f,.027f,.367f),yaw);
                string id = left ? (i<0 ? "AlarmClock" : "PortableCassettePlayer") : (i<0 ? "Radio" : "HandheldRadio");
                Prop(id,p+Vector3.up*.014f,id=="Radio"?.37f:.251f,yaw+(id=="HandheldRadio"?0:180)+i*9);
                Lamp("Case spot",At(i*.42f,1.17f,-.24f),p,Amber,.27f,.98f,95);
            }
            Prop(left ? "RetroMobile" : "VhsTape",At(0,.78f,.15f),.155f,yaw+156);
        }
        // Appraisal mat, brass pan balance, stamped slips and register.
        Box(enamel,new(-.934f,1.059f,1.537f),new(.844f,.017f,.468f));
        Rod(brass,new(-.91f,1.07f,1.58f),new(-.91f,1.105f,1.58f),.133f);
        Rod(brass,new(-.91f,1.105f,1.58f),new(-.91f,1.49f,1.58f),.018f);
        Orb(brass,new(-.91f,1.504f,1.58f),Vector3.one*.061f);
        Rod(brass,new(-1.2f,1.441f,1.58f),new(-.62f,1.441f,1.58f),.012f);
        foreach(float x in new[]{-1.175f,-.645f})
        {
            Orb(brass,new(x,1.192f,1.58f),new(.216f,.032f,.216f));
            for(int j=0;j<3;j++)
                Rod(brass,new(x,1.44f,1.58f),new(x+.099f*Mathf.Cos(j*2.094f),1.195f,1.58f+.099f*Mathf.Sin(j*2.094f)),.003f);
        }
        Prop("RotaryPhone",new(1.344f,1.051f,1.532f),.34f,152);
        Box(ink,new(.82f,1.071f,1.51f),new(.427f,.039f,.281f),-8);
        Box(paper,new(.82f,1.103f,1.51f),new(.402f,.026f,.276f),-8);
        for(int i=0;i<8;i++) Box(iron,new(.818f,1.118f,1.42f+i*.026f),new(.316f,.002f,.003f),-8);
        Rod(crimson,new(.62f,1.135f,1.39f),new(.76f,1.135f,1.49f),.008f);
        Box(brass,new(0,1.158f,1.68f),new(.657f,.012f,.254f));
        Box(ink,new(0,1.166f,1.68f),new(.612f,.009f,.204f));
        Pendant(-1.11f,2.35f,1.229f,2.88f);
        Lamp("Appraisal",new(-1.11f,2.211f,1.229f),new(-.62f,1,1.643f),Amber,3.35f,3.56f,98,true);
        Lamp("Clerk",new(.24f,2.54f,2.36f),new(.04f,1.36f,3.54f),Amber,2.7f,3.9f,114,true);
        Lamp("Counter wash",new(.37f,2.59f,-.52f),new(.22f,1.42f,1.72f),Ice,4.63f,5.6f,102,true);
        Lamp("Aisle",new(-.81f,2.32f,-.67f),new(-2,1,-.34f),Blue,2.25f,4.8f);
    }

    static void Electrician()
    {
        Window(-2.6f,1.82f,-.24f,-90,1.77f);
        Noticeboard(new(2.6f,1.84f,-.58f),90);
        Stock(-1.8f,.365f,2.22f,.433f);
        Prop("DeskLamp",new(-.78f,.962f,.808f),.51f,154);
        Prop("PowerDrill",new(.73f,.962f,.742f),.315f,-21);
        Prop("DeskFan",new(1.69f,1.115f,2.27f),.36f,186);
        Prop("Boombox",new(.35f,1.115f,2.27f),.63f,177);
        Prop("Radio",new(.74f,1.615f,2.27f),.35f,184);
        Prop("CrtMonitor",new(1.81f,1.615f,2.29f),.483f,194);
        Prop("Vcr",new(1.01f,1.115f,2.27f),.505f,174);
        Prop("DesktopComputer",new(.341f,.575f,2.26f),.42f,180);
        Parcel(new(1.96f,.575f,2.29f),.52f,.27f,.49f);
        // Parts drawers and the service drop on the right wall.
        Box(iron,new(2.58f,1.667f,1.17f),new(.109f,.945f,1.37f));
        for(int i=0;i<6;i++) for(int j=0;j<5;j++)
        {
            var c = new Vector3(2.493f,1.32f+j*.175f,.64f+i*.211f);
            Box((i+j)%5==0 ? crimson : enamel,c,new(.071f,.156f,.196f));
            Box(paper,c+new Vector3(-.037f,.031f,0),new(.007f,.045f,.108f));
            Box(brass,c+new Vector3(-.047f,-.035f,0),new(.024f,.018f,.094f));
        }
        Rod(ink,new(2.56f,.2f,2.13f),new(2.56f,2.61f,2.13f),.032f);
        Cable(ink,new(2.55f,2.58f,2.13f),new(.62f,2.47f,.61f),.24f,.014f);
        Cable(crimson,new(-2.53f,2.57f,2.13f),new(-.54f,2.46f,.65f),.17f);
        Box(iron,new(-1.66f,2.234f,2.65f),new(.61f,.41f,.15f));
        for(int i=0;i<6;i++) Box(i==2?crimson:paper,new(-1.863f+i*.08f,2.24f,2.55f),new(.054f,.109f,.073f));
        // Oscilloscope with a trace, range knobs and a pair of leads down to the board.
        Box(iron,new(.74f,1.163f,1.075f),new(.58f,.398f,.324f));
        Box(enamel,new(.649f,1.172f,.905f),new(.317f,.255f,.032f));
        Box(ink,new(.649f,1.172f,.884f),new(.285f,.229f,.014f));
        var trace = Finish("Phosphor","55E8A6",glow:1.55f);
        Vector3 Point(int i) => new(.521f+i*.008f,1.172f+.065f*Mathf.Sin(i*.53f),.875f);
        for(int i=0;i<32;i++) Rod(trace,Point(i),Point(i+1),.003f);
        for(int i=0;i<6;i++)
        {
            var p = new Vector3(.864f+i%2*.085f,1.077f+i/2*.093f,.918f);
            Rod(paper,p,p-Vector3.forward*.061f,.029f);
        }
        Box(enamel,new(.013f,.99f,.622f),new(.365f,.016f,.209f),-9);
        for(int i=0;i<5;i++)
        {
            Box(ink,new(-.102f+i*.044f,1.006f,.591f),new(.025f,.019f,.061f));
            Rod(i%2==0?crimson:brass,new(-.116f+i*.05f,1,.676f),new(-.116f+i*.05f,1.046f,.676f),.011f);
        }
        Cable(crimson,new(.892f,1.049f,.886f),new(.141f,1.031f,.664f),.026f,.006f);
        Cable(ink,new(.957f,1.043f,.886f),new(.159f,1.033f,.593f),.032f,.006f);
        Prop("DuctTape",new(-.431f,.961f,.514f),.124f,15);
        Prop("Toolbox",new(-.69f,0,.8f),.552f,175);
        Parcel(new(.88f,0,.784f),.462f,.31f,.433f,6);
        Lamp("Bench pool",new(-.09f,2.29f,.61f),new(.08f,.83f,.68f),Ice,3.8f,4.1f,105,true);
        Lamp("Solder light",new(-.616f,1.27f,.689f),new(-.28f,.95f,.645f),Amber,.73f,1.57f,119);
        Lamp("Stock light",new(1.26f,2.52f,1.22f),new(.96f,1.05f,2.49f),Amber,3.14f,3.9f,111,true);
        Lamp("Entrance",new(-.69f,2.58f,-1.7f),new(.54f,1,.76f),Ice,2.7f,5.4f,107);
        Lamp("Parts fill",new(-1.59f,2.18f,.998f),new(-1.81f,1.14f,2.38f),Ice,1.55f,3.2f,100);
        Lamp("Pilot",new(-1.67f,2.32f,2.41f),default,new(1,.32f,.11f),.22f,1.52f);
        Orb(red,new(-1.67f,2.366f,2.564f),Vector3.one*.047f);
    }

    static void Trader()
    {
        Box(ceiling,new(0,3.271f,0),new(8,.142f,10));
        Box(plaster,new(0,1.6f,-5),new(8,3.2f,.2f));
        var wall = Child("Front wall",decor).gameObject.AddComponent<BoxCollider>();
        wall.center = new(0,1.6f,-5);
        wall.size = new(8,3.2f,.2f);
        foreach (float x in new[]{-3.875f,3.875f}) Box(dado,new(x,.525f,0),new(.042f,1.05f,9.8f));
        foreach (float z in new[]{-3.77f,-1.47f,.83f,3.13f})
            Box(pine,new(0,3.109f,z),new(7.76f,.183f,.139f));
        foreach(float x in new[]{1.874f,3.225f}) Box(pine,new(x,1.136f,4.78f),new(.11f,2.27f,.15f));
        Box(pine,new(2.55f,2.25f,4.78f),new(1.46f,.129f,.16f));
        Box(iron,new(2.55f,.203f,4.78f),new(1.21f,.347f,.04f));
        Box(warm,new(2.55f,2.532f,4.754f),new(.53f,.106f,.182f));
        Window(3.83f,1.893f,-.58f,90,2.71f);
        Noticeboard(new(-3.82f,1.81f,-.38f),-90);
        Stock(-2.8f,.389f,4.32f,.46f);
        // Long sorting rack with individually strapped lots.
        foreach (float x in new[]{-1.855f,-.081f,1.465f})
            foreach(float z in new[]{4.092f,4.728f})
                Box(iron,new(x,1.2f,z),new(.058f,2.4f,.058f));
        foreach(float y in new[]{.17f,.81f,1.45f,2.09f})
            Box(pine,new(-.2f,y,4.41f),new(3.4f,.063f,.688f));
        var shelf = Child("Sorting rack",decor).gameObject.AddComponent<BoxCollider>();
        shelf.center = new(-.2f,1.2f,4.41f);
        shelf.size = new(3.4f,2.4f,.7f);
        for (int i=0;i<5;i++) Parcel(new(-1.51f+i*.643f,.202f,4.41f),.559f,.32f+i%3*.081f,.469f,i*4-7);
        Prop("VintageCRT",new(-1.286f,.842f,4.44f),.647f,181);
        Prop("Speaker",new(-.563f,.842f,4.37f),.501f,176);
        Prop("AlarmClock",new(.266f,.842f,4.38f),.274f,183);
        Prop("Boombox",new(.97f,.842f,4.38f),.625f,171);
        Books(new(-1.754f,1.482f,4.31f),7);
        Prop("DeskFan",new(-.931f,1.482f,4.382f),.476f,165);
        Prop("StoneIdol",new(-.397f,1.482f,4.35f),.321f,178);
        Parcel(new(.32f,1.482f,4.41f),.479f,.343f,.52f,-6);
        Prop("Typewriter",new(.988f,1.482f,4.417f),.571f,167);
        Parcel(new(-1.115f,2.122f,4.46f),.73f,.415f,.552f,6);
        Parcel(new(.761f,2.122f,4.45f),.68f,.36f,.51f,-7);
        Prop("Toolbox",new(-1.638f,.322f,1.365f),.571f,172);
        Parcel(new(-.725f,.322f,1.31f),.593f,.339f,.402f,-7);
        Books(new(-.214f,.322f,1.259f),6);
        Prop("RotaryPhone",new(-1.973f,1,1.42f),.381f,154);
        Prop("CeramicMug",new(.41f,1,1.31f),.132f,144);
        Prop("CoffeeTin",new(.181f,1,1.589f),.205f,170);
        Pendant(-1.3f,2.49f,.66f,3.19f);
        Pendant(.325f,2.641f,3.44f,3.19f);
        Cable(ink,new(-3.818f,2.943f,.654f),new(-1.3f,3.056f,.66f),.256f);
        Cable(ink,new(-1.3f,3.056f,.66f),new(.325f,3.07f,3.44f),.336f);
        Lamp("North fill",new(-2.74f,2.41f,2.54f),new(-2.45f,1,4.35f),Blue,2.9f,4.79f,122);
        Lamp("Rack fill",new(1.134f,2.21f,2.77f),new(-.8f,1.4f,4.31f),Ice,2.6f,4.89f,118);
        Lamp("Counter pendant",new(-1.3f,2.353f,.66f),new(-.9f,.61f,1.493f),Amber,5.4f,4.94f,119,true);
        Lamp("Sorting pool",new(.325f,2.5f,3.44f),new(-.31f,1.102f,4.332f),Amber,3.89f,4.08f,127,true);
        Lamp("Transom",new(2.55f,2.425f,4.56f),new(2.55f,.376f,4.325f),Amber,1.551f,3.78f,109);
        Lamp("Front fill",new(-1.56f,2.49f,-2.16f),new(-.848f,.48f,1.074f),Blue,6.2f,6.854f,122);
    }

    static void Home()
    {
        foreach(float x in new[]{-3.85f,3.85f})
            Box(pine,new(x,1.076f,0),new(.076f,.037f,9.79f));
        foreach(float z in new[]{-3.71f,-1.24f,1.25f,3.72f})
            Box(pine,new(0,3.133f,z),new(7.7f,.134f,.128f));
        Rod(iron,new(-3.8f,2.96f,-.41f),new(-3.8f,3.2f,-.41f),.021f);
        Cable(ink,new(-3.8f,2.968f,-.41f),new(-1.9f,3.081f,-.41f),.142f);
        Cable(ink,new(-1.9f,3.081f,-.41f),new(-.64f,3.14f,2.38f),.194f);
        for(int i=0;i<2;i++)
        {
            float x = -3.72f+i*.239f;
            Rod(iron,new(x,0,4.69f),new(x,3.19f,4.69f),.055f);
            for (int j=0;j<4;j++) Rod(brass,new(x,.36f+j*.745f,4.69f),new(x,.43f+j*.745f,4.69f),.069f);
        }
        // Striped flatweave beside the pallet. No collision or change to moveable furniture.
        var rug = Asset<Material>(Content+"Home/Faded brick canvas.mat");
        Box(rug,new(-1.074f,.004f,-1.612f),new(2.18f,.008f,3.09f));
        foreach(float side in new[]{-1,1})
        {
            for(int i=0;i<5;i++)
                Box(i%2==0?ink:dado,new(-1.074f,.009f,-1.612f+side*(1.421f-i*.082f)),
                    new(2.174f,.003f,i%2==0?.026f:.088f));
            for(int j=0;j<62;j++)
                Box(paper,new(-2.141f+j*.035f,.002f,-1.612f+side*1.578f),new(.011f,.004f,.084f));
        }
        // Keep the kitchen work surface, sockets and the expandable end wall free.
        foreach (float y in new[]{1.584f,2.146f})
        {
            Box(pine,new(-3.719f,y,-.398f),new(.33f,.049f,1.99f));
            foreach(float z in new[]{-1.182f,.369f})
                Rod(iron,new(-3.88f,y-.252f,z),new(-3.581f,y-.03f,z),.015f);
        }
        Prop("CeramicMug",new(-3.691f,1.609f,-.86f),.154f,104);
        Prop("CoffeeTin",new(-3.681f,1.609f,-1.138f),.213f,84);
        Prop("ElectricKettle",new(-3.696f,1.609f,.194f),.306f,112);
        Parcel(new(-3.71f,2.171f,-.356f),.411f,.287f,.273f,90);
        for(int i=0;i<5;i++)
        {
            float z = -.661f+i*.144f;
            Rod(i%2==0 ? paper:enamel,new(-3.694f,1.609f,z),new(-3.694f,1.784f,z),.059f);
            Rod(brass,new(-3.694f,1.784f,z),new(-3.694f,1.805f,z),.057f);
        }
        // Dried laundry on a crooked line at the foot of the bed.
        Cable(ink,new(-3.85f,2.55f,-2.208f),new(-1.93f,2.744f,-2.208f),.141f);
        Rod(ink,new(-1.93f,2.744f,-2.208f),new(-1.93f,3.198f,-2.208f),.01f);
        foreach (int i in new[]{0,1})
        {
            float x = -3.424f+i*.612f;
            float y = i==0 ? 2.496f : 2.52f;
            var cloth = i==0 ? rug : Asset<Material>(Content+"Home/Old ticking.mat");
            for(int j=0;j<19;j++)
            {
                float h = (i==0?.802f:.55f)+.018f*Mathf.Sin(j*.8f);
                Box(cloth,new(x+j*.026f-.236f,y-h*.5f,-2.208f+.014f*Mathf.Sin(j*1.1f)),
                    new(.033f,h,.021f),Mathf.Cos(j*1.1f)*-26f);
            }
            foreach(float side in new[]{-1,1}) Box(pine,new(x+side*.191f,y,-2.192f),new(.023f,.098f,.034f),0,side*7);
        }
        Noticeboard(new(3.841f,1.713f,-1.981f),90);
        Prop("CoffeeTin",new(-3.181f,1.883f,3.724f),.213f,179);
        Parcel(new(-2.816f,1.883f,3.892f),.386f,.297f,.44f,9);
        Box(pine,new(-2.073f,1.855f,4.691f),new(1.17f,.057f,.364f));
        for(int i=0;i<4;i++)
        {
            float x = -2.455f+i*.164f;
            Rod(i==2?crimson:enamel,new(x,1.884f,4.653f),new(x,2.089f,4.653f),.059f);
            Rod(paper,new(x,2.087f,4.653f),new(x,2.142f,4.653f),.035f);
        }
    }

}
