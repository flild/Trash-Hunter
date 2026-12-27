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

public static class AuthorCourtyards
{
    const string Content = "Assets/TrashHunter/Content/";
    const string Art = Content + "Courtyards/";
    const string Log = "Logs/YardStudy/";
    static readonly string[] Rooms = { "StarterYard","SecondYard","ResidentialYard","ContainerSearch" };

    public static object Survey() => Visit(false);
    public static object Apply() => Visit(true);
    public static object ApplyResidential() => Visit(true,"ResidentialYard");

    const string Root = "After the rain";
    static object Visit(bool apply,string only=null)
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
            if (apply) Palette();
            foreach (var room in Rooms)
            {
                if (only!=null && room!=only) continue;
                var scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/" + room + ".unity");
                var roots = scene.GetRootGameObjects();
                var old = roots.SingleOrDefault(r=>r.name==Root);
                if (apply)
                {
                    if (old) Object.DestroyImmediate(old);
                    Dress(room, roots.Single(r=>r && r.name=="Environment").transform);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                    // Reopen after replacing mesh data so the renderer sees the new submesh layout.
                    scene=EditorSceneManager.OpenScene(scene.path);
                    roots=scene.GetRootGameObjects();
                    Reflection(room);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                }
                var set = scene.GetRootGameObjects().Single(r=>r.name==Root);
                var mesh = set.GetComponent<MeshFilter>().sharedMesh;
                var mats = set.GetComponent<MeshRenderer>().sharedMaterials;
                if (!mesh || mats.Length != mesh.subMeshCount || mats.Any(m=>!m || !m.shader.isSupported))
                    throw new InvalidOperationException("Check " + room);
                if (!RenderSettings.fog || !RenderSettings.skybox || !RenderSettings.sun ||
                    RenderSettings.defaultReflectionMode != DefaultReflectionMode.Custom ||
                    RenderSettings.customReflectionTexture is not Cubemap reflection ||
                    Enumerable.Range(0,6).Any(i=>reflection.GetPixels((CubemapFace)i)
                        .Select(c=>(Color32)c).Distinct().Take(8).Count()<8))
                    throw new InvalidOperationException("Missing lighting or blank reflection face in " + room);
                var loose=set.GetComponentInChildren<TrashHunter.YardLeaves>();
                var blades=loose.GetComponent<MeshFilter>().sharedMesh;
                if(!blades || blades.vertexCount==0 || blades.vertexCount%TrashHunter.YardLeaves.VerticesPerLeaf!=0 ||
                    !loose.GetComponent<MeshRenderer>().sharedMaterial.shader.isSupported ||
                    !mats.Any(m=>m.shader.name=="TrashHunter/Courtyard/Puddle"))
                    throw new InvalidOperationException("Missing rain or foliage in "+room);
                var points = roots.Single(r=>r && r.name=="Interaction Points").transform;
                var entry = room=="SecondYard" ? roots.Single(r=>r && r.name=="Environment").transform.Find("Workshop Yard/Workshop Gate Entry")
                    : points.Find("Climb from yard");
                var exit = points.Find("Yard Exit");
                Photo(room,entry.position+Vector3.up*1.56f,entry.eulerAngles);
                Photo(room+"Wide",room=="StarterYard"?new(-1.37f,1.56f,-3.4f):new(-3,1.56f,-3.4f),new(4,28,0));
                Photo(room+"Exit",new(exit.position.x,1.56f,-.85f),new(6,180,0));
                Photo(room+"Water",room=="StarterYard"?new(-1.36f,1.5f,-2.62f):new(-3.92f,1.52f,-.74f),new(38,0,0));
                Photo(room+"West",room=="StarterYard"?new(.81f,1.6f,-.54f):new(-2.98f,1.6f,1.1f),new(4,-62,0));
                Photo(room+"Gate",new(exit.position.x,1.56f,exit.position.z-.28f),new(9,180,0));
                Photo(room+"Jump",new(exit.position.x,2.55f,exit.position.z-.28f),new(16,151,0));
                if(room=="StarterYard")
                    Photo(room+"Line",new(-.13f,1.56f,-2.61f),new(-24,0,0));
                else Photo(room+"Side",new(2.81f,1.59f,1.4f),new(1,78,0));
                if(room=="ResidentialYard")
                {
                    Photo(room+"Flats",new(3.55f,1.55f,1.87f),new(-29,-9,0));
                    Photo(room+"Corner",new(-3.2f,1.55f,5.3f),new(-21,-47,0));
                    Photo(room+"Parking",new(5.88f,1.59f,.36f),new(13,135,0));
                    Photo(room+"East",new(9.34f,1.59f,-.12f),new(4,58,0));
                    Photo(room+"Rear",new(11.02f,1.18f,-5.24f),new(14,-46,0));
                    Photo(room+"Lamp",new(3.39f,1.56f,.71f),new(-86,0,0));
                }
                report.Add($"{room}: {blades.vertexCount/TrashHunter.YardLeaves.VerticesPerLeaf} leaves, {mesh.vertexCount} vertices, {mats.Length} materials, {set.GetComponentsInChildren<Light>().Length} lamps");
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
        if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (glow == 0 && m.HasProperty("_Smoothness"))
        {
            m.SetFloat("_Smoothness", shine);
            m.SetFloat("_Metallic", metal);
        }
        if (texture != null)
        {
            var folder = texture == Plaster || texture=="weathered_brown_planks" ? Content+"Interiors/" : Art;
            var normal = folder + texture + "_nor_gl_2k.jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(normal);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            m.SetTexture("_BaseMap", Asset<Texture2D>(folder + texture + "_diff_2k.jpg"));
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
    static Transform root;
    static System.Random dice;
    static float R(float min,float max) => min + (max-min)*(float)dice.NextDouble();
    static Vector3 V(float x,float y,float z) => new(x,y,z);
    static readonly Vector3 U = Vector3.up, X = Vector3.right, Z = Vector3.forward;
    static Material brick, siding, render, iron, zinc, glass, timber, blue, rust, ochre, bulb, amber, ice, red,
        bark, water, paper, asphalt, plaster, panel, masonry, lime, smoke, moss, cloth, paint, rubber, shade;
    static readonly List<Vector3> verts = new();
    static readonly List<Vector2> uv = new();
    static readonly Dictionary<Material,List<int>> faces = new();

    static void Palette()
    {
        brick = Finish("Kiln brick","E1C1AA",.24f,0,"broken_brick_wall",.44f,.44f);
        siding = Finish("Corrugated iron","9BAAA4",.41f,.24f,"rusty_corrugated_iron",.46f,.46f);
        render = Finish("Water stains","969D96",.22f,0,Plaster,.34f,.34f);
        iron = Finish("Wire","25252A",.39f,.35f);
        zinc = Finish("Gutter","707674",.48f,.44f);
        glass = Finish("Cold glass","1B2934",.74f,.22f);
        timber = Finish("Sleepers","B69672",.25f,0,"weathered_brown_planks",.5f,.5f);
        blue = Finish("Verdigris","416864",.39f,.23f);
        rust = Finish("Madder","813D2A",.33f,.21f);
        ochre = Finish("Dry leaves","A5793E");
        bulb = Finish("Mantle","FFD99A",glow:1.13f);
        amber = Finish("Curtains","FFAF64",glow:.79f);
        ice = Finish("Mercury","A9DBE1",glow:.9f);
        red = Finish("Beacon","FF330F",glow:1.2f);
        bark = Finish("Poplar","372E2A");
        water = AssetDatabase.LoadAssetAtPath<Material>(Art+"Rain.mat") ?? Finish("Rain","FFFFFF");
        water.shaderKeywords=Array.Empty<string>();
        water.shader=Asset<Shader>(Art+"Puddle.shader");
        water.renderQueue=-1;
        water.SetTexture("_Grain",Asset<Texture2D>(Art+"worn_asphalt_diff_2k.jpg"));
        EditorUtility.SetDirty(water);
        AssetDatabase.SaveAssetIfDirty(water);
        cloth=AssetDatabase.LoadAssetAtPath<Material>(Art+"Windfall.mat") ?? Finish("Windfall","FFFFFF");
        cloth.shader=Asset<Shader>(Art+"Wind.shader");
        EditorUtility.SetDirty(cloth);
        AssetDatabase.SaveAssetIfDirty(cloth);
        lime=Finish("Limewash","D4BA8E",.17f,0,Plaster,.22f,.24f);
        smoke=Finish("Ash block","7A8380",.2f,0,"broken_brick_wall",.37f,.37f);
        moss=Finish("Green slate","506960",.31f,.13f,"rusty_corrugated_iron",.44f,.33f);
        shade=Finish("Cotton","82766B",.13f);
        paint=Finish("Bottle enamel","264B48",.73f,.34f);
        rubber=Finish("Tread","191B20",.19f);
        fade = Finish("Penumbra","FFFFFF");
        fade.shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        fade.SetFloat("_Cull",0);
        Transparent(fade);
        paper = Finish("Newsprint","C1BCA5");
        asphalt = Finish("Road","C8C5C0",.39f,0,"worn_asphalt",6,6);
        plaster = Finish("Tenement","CBC9B6",.16f,0,Plaster,4,3);
        panel = Finish("Retaining wall","AFB1A2",.2f,0,Plaster,.74f,1);
        masonry = Finish("Machine shop","C7AB98",.2f,0,"broken_brick_wall",2,1.42f);
        var sky = Asset<Material>(Content+"Search/Lighting/Yard Overcast.mat");
        sky.SetColor("_Tint",new Color(.38f,.46f,.51f));
        sky.SetFloat("_Exposure",.32f);
        EditorUtility.SetDirty(sky);
        AssetDatabase.SaveAssetIfDirty(sky);
    }

    // Fixed scenery only. Texture coordinates are in metres, independent of wall length.
    static void Quad(Material m, Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        if (!faces.TryGetValue(m,out var tris)) faces[m] = tris = new();
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        float w=(b-a).magnitude, h=(d-a).magnitude;
        var o=new Vector2(Mathf.Repeat(a.x*1.83f+a.z*.67f,3.8f),Mathf.Repeat(a.z*.713f+a.y*1.358f,2.4f));
        uv.Add(o); uv.Add(o+new Vector2(w,0)); uv.Add(o+new Vector2(w,h)); uv.Add(o+new Vector2(0,h));
        tris.Add(i); tris.Add(i+1); tris.Add(i+2); tris.Add(i); tris.Add(i+2); tris.Add(i+3);
    }

    static void Box(Material m,Vector3 p,float w,float h,float depth,float yaw=0,float roll=0,float pitch=0)
    {
        var q = Quaternion.Euler(pitch,yaw,roll);
        var x = q*X*(w/2); var y = q*U*(h/2); var z = q*Z*(depth/2);
        for(int s=-1;s<=1;s+=2)
        {
            var a=s*x; var b=s*z;
            Quad(m,p-a-y+b,p+a-y+b,p+a+y+b,p-a+y+b);
            Quad(m,p+a-y+b,p+a-y-b,p+a+y-b,p+a+y+b);
            Quad(m,p-a+s*y+z,p+a+s*y+z,p+a+s*y-z,p-a+s*y-z);
        }
    }

    static void Rod(Material m,Vector3 a,Vector3 b,float r,float end=-1,int n=7,bool caps=false)
    {
        if (end<0) end=r;
        var axis=(b-a).normalized;
        var v=Vector3.Cross(axis, Mathf.Abs(axis.y)>.9f ? Z : U).normalized;
        var turn=Quaternion.AngleAxis(360f/n,axis);
        for(int i=0;i<n;i++)
        {
            var w=turn*v;
            Quad(m,a+r*v,a+r*w,b+end*w,b+end*v);
            if(caps)
            {
                Quad(m,a,a+r*w,a+r*v,a);
                Quad(m,b,b+end*v,b+end*w,b);
            }
            v=w;
        }
    }

    static void Cable(Vector3 a,Vector3 b,float sag,float radius=.014f)
    {
        var prev=a;
        for(int i=1;i<=16;i++)
        {
            float t=i/16f;
            var p=Vector3.Lerp(a,b,t)-U*(4*t*(1-t)*sag);
            Rod(iron,prev,p,radius,-1,4);
            prev=p;
        }
    }

    static Transform Child(string name,Vector3 p)
    {
        var t=new GameObject(name).transform;
        t.SetParent(root,false);
        t.position=p;
        return t;
    }

    static void Solid(string name,Vector3 p,float w,float h,float d) =>
        Child(name,p).gameObject.AddComponent<BoxCollider>().size=V(w,h,d);

    static void Batch(string room,Transform target)
    {
        var path=Art+room+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) mesh = new Mesh {name=room,indexFormat=IndexFormat.UInt32};
        else mesh.Clear(false);
        mesh.SetVertices(verts);
        mesh.SetUVs(0,uv);
        while(colors.Count<verts.Count) colors.Add(Color.white);
        mesh.SetColors(colors);
        colors.Clear();
        mesh.subMeshCount=faces.Count;
        int s=0;
        foreach(var list in faces.Values) mesh.SetTriangles(list,s++,false);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        if (!AssetDatabase.Contains(mesh)) AssetDatabase.CreateAsset(mesh,path);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        target.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        target.gameObject.AddComponent<MeshRenderer>().sharedMaterials=faces.Keys.ToArray();
        verts.Clear(); uv.Clear(); faces.Clear();
    }

    static void Glow(Vector3 p,bool cool,float power,float reach)
    {
        var l=Child(cool?"Mercury lamp":"Sodium lamp",p).gameObject.AddComponent<Light>();
        l.type=LightType.Point;
        l.color=cool ? new Color(.42f,.83f,1) : new Color(1,.66f,.32f);
        l.range=reach;
        l.intensity=power;
        l.shadows=LightShadows.None;
    }

    static void Shade(Vector3 p,bool cool=false)
    {
        Rod(iron,p+U*.17f,p,.09f,.36f,16);
        Rod(zinc,p,p-U*.04f,.36f,-1,20,true);
        Rod(paper,p-U*.04f,p-U*.055f,.32f,.31f,20,true);
        Rod(cool?ice:bulb,p-U*.052f,p-U*.195f,.19f,.104f,20,true);
        Rod(iron,p-U*.195f,p-U*.21f,.108f,.085f,20,true);
        Rod(cool?ice:bulb,p-U*.21f,p-U*.23f,.077f,.036f,16,true);
        for(int i=0;i<6;i++)
        {
            var v=Quaternion.Euler(0,i*60,0)*X;
            Rod(iron,p+v*.21f,p-U*.19f+v*.095f,.009f);
        }
        Glow(p-U*.41f-Z*.1f,cool,12,6.8f);
        var tint=cool?new Color(.45f,.85f,1,.16f):new Color(1,.62f,.17f,.2f);
        SoftPatch(p-U*.13f,X*.96f,U*.96f,tint);
        SoftPatch(p-U*.13f,Z*.96f,U*.96f,tint);
        SoftPatch(p-U*.13f,X*.96f,Z*.96f,tint);
    }

    static void LampPost(float x,float z,float arm,bool cool=false)
    {
        var p=V(x,0,z);
        ShadeGround(x,z,.68f,.65f);
        Rod(iron,p,p+U*5.25f,.11f,.058f,10);
        Rod(blue,p,p+U*1.1f,.19f,.14f,10);
        Solid("Lamp footing",p+U*2.5f,.28f,5,.28f);
        for(int i=0;i<3;i++) Rod(zinc,p+U*(.9f+i*.13f),p+U*(.95f+i*.13f),.16f);
        var head=p+U*4.25f+X*arm;
        Rod(iron,p+U*4.25f,head,.052f);
        Rod(iron,p+U*3.47f,head-X*arm*.24f,.033f);
        Rod(zinc,head,head-U*.32f,.048f);
        Shade(head-U*.31f,cool);
        Rod(zinc,p+U*5.18f,p+U*5.31f,.09f,.008f,10,true);
    }

    static void Window(Vector3 p,float yaw,bool lit,bool cold=false,float width=1.45f)
    {
        var q=Quaternion.Euler(0,yaw,0);
        var f=q*Vector3.back; var side=q*X;
        Box(iron,p,width+.14f,1.64f,.17f,yaw);
        Box(lit?(cold?ice:amber):glass,p+f*.092f,width,1.47f,.03f,yaw);
        // Pleated drapes behind the glazing bars. The narrow opening varies per flat.
        float split=R(-.12f,.12f), gap=lit?R(.045f,.32f):R(.015f,.11f);
        var fabric=lit?shade:(R(0,1)<.5f?blue:bark);
        if(width>1.8f || R(0,1)<.22f)
        {
            float drop=R(.28f,.97f);
            Box(fabric,p+U*(.735f-drop*.5f)+f*.121f,width,drop,.019f,yaw);
            Box(zinc,p+U*(.735f-drop)+f*.129f,width,.042f,.028f,yaw);
            for(int i=0;i<3;i++) Box(iron,p+side*((i-1)*width*.25f)+f*.148f,.025f,1.47f,.04f,yaw);
        }
        else for(int sign=-1;sign<=1;sign+=2)
        {
            Vector3 Fold(int i,int j)
            {
                float t=i/10f, y=j*.369f-.738f;
                float arch=.56f+.47f*Mathf.Sin(2.84f*j/4f);
                float x=Mathf.Lerp(sign*.5f,split+sign*gap*arch,t);
                float wave=.5f+.5f*Mathf.Cos(i*1.82f+.54f*j);
                return p+side*(x*width)+U*y+f*(.114f+wave*.015f);
            }
            int dy=width<1.4f?1:4;
            for(int i=0;i<10;i++)
            for(int j=0;j<4;j+=dy)
            {
                int a=sign<0?i+1:i, b=sign<0?i:i+1;
                Quad(fabric,Fold(a,j),Fold(b,j),Fold(b,j+dy),Fold(a,j+dy));
            }
        }
        Box(iron,p+f*.16f,.064f,1.49f,.07f,yaw);
        Box(iron,p+f*.16f+U*.35f,width,.065f,.07f,yaw);
        Box(zinc,p+f*.14f-U*.8f,width+.24f,.09f,.35f,yaw);
    }

    static void Tenement(Vector3 basePoint,float yaw,int bays,int floors)
    {
        var q=Quaternion.Euler(0,yaw,0);
        Vector3 Pos(float x,float y,float z) => basePoint+q*V(x,y,z);
        float h=floors*2.85f+.6f,w=bays*2.5f;
        var wall=R(0,1)<.5f?render:lime;
        Box(wall,Pos(0,h*.5f,3),w,h,6,yaw);
        Box(smoke,Pos(0,.39f,-.05f),w,.78f,.1f,yaw);
        for(int j=1;j<floors;j++) Box(zinc,Pos(0,j*2.85f,-.02f),w,.066f,.094f,yaw);
        Box(iron,Pos(0,h,3),w+.45f,.24f,6.5f,yaw);
        Box(brick,Pos(-w*.24f,h+.5f,2),1.2f,1.6f,.68f,yaw);
        Rod(iron,Pos(w*.21f,h,1),Pos(w*.21f,h+2.5f,1),.033f);
        for(int i=0;i<4;i++) Box(iron,Pos(w*.21f,h+2+i*.14f,1),1.6f-i*.25f,.03f,.03f,yaw);
        for(int j=0;j<floors;j++)
        for(int i=0;i<bays;i++)
        {
            var p=Pos((i+.5f)*2.5f-w*.5f,j*2.85f+1.66f,0);
            if(i%5==2 && j==0)
            {
                var door=p-U*.49f;
                Box(blue,door,1.52f,2.35f,.2f,yaw);
                Box(zinc,door+q*V(0,1.27f,-.51f),2.3f,.14f,1.2f,yaw);
                Box(amber,door+q*V(0,.89f,-.11f),1.32f,.28f,.06f,yaw);
                Box(iron,door+q*V(0,0,-.12f),.055f,2.34f,.07f,yaw);
            }
            else Window(p,yaw,R(0,1)<.24f,i%3==0);
        }
    }

    // Seeded, tapering branches keep the tree silhouettes legible against the sky.
    static Vector3 trunk;
    static float crown;
    static void Branch(Vector3 p,Vector3 dir,float r,int depth)
    {
        var tip=p+dir;
        var radial=Vector3.ProjectOnPlane(tip-trunk,U);
        if(radial.magnitude>crown)
        {
            tip+=radial.normalized*crown-radial;
            dir=tip-p;
        }
        Rod(bark,p,tip,r,r*.61f,depth>2?7:4);
        if(depth==0) return;
        for(int i=0;i<3;i++)
        {
            var fork=Quaternion.AngleAxis(120*i+R(-38,38),U)*X;
            var next=(dir.normalized+fork*R(.42f,1.28f)+U*R(-.27f,.43f)).normalized;
            Branch(p+dir*(i==0?1:R(.46f,.92f)),next*dir.magnitude*R(.58f,.92f),r*.52f,depth-1);
        }
    }

    static void Tree(float x,float z,float height,bool inside=false,float spread=2.1f)
    {
        var p=V(x,0,z);
        trunk=p; crown=spread;
        if(inside) ShadeGround(x,z,1.3f,1.04f);
        if(inside) Solid("Poplar trunk",p+U*1.7f,.4f,3.4f,.4f);
        Branch(p,V(.08f,.32f,.03f)*height,.038f*height,4);
        Branch(p+U*height*.22f+X*height*.056f,V(-.18f,.22f,-.09f)*height,.021f*height,3);
        for(int i=0;i<6;i++) Rod(bark,p+U*.45f,p+Quaternion.Euler(0,i*60,0)*X*.52f,.12f,.025f);
    }

    static void Rook(Vector3 p,float side)
    {
        var d=X*side;
        Rod(iron,p+U*.14f-d*.14f,p+U*.27f+d*.078f,.032f,.10f);
        Rod(iron,p+U*.24f+d*.075f,p+U*.375f+d*.105f,.103f,.04f);
        Rod(iron,p+U*.322f+d*.15f,p+U*.31f+d*.27f,.033f,0);
        Box(iron,p+U*.118f-d*.187f,.25f,.033f,.078f,0,side*21);
        Rod(iron,p,p+U*.22f,.014f);
    }

    static void Fence(float left,float right,float z)
    {
        float w=right-left;
        var mid=V((left+right)*.5f,1.12f,z);
        int count=Mathf.CeilToInt(w/1.94f);
        for(int i=0;i<count;i++)
        {
            float x=left+(i+.5f)*w/count;
            var finish=i%4==0?moss:siding;
            Box(finish,V(x,1.12f,z),w/count,2.24f,.095f);
            Box(zinc,V(x-w/count*.5f,1.12f,z+.068f),.09f,2.36f,.105f);
            for(int j=0;j<3;j++)
            {
                var p=V(x,.28f+.82f*j,z+.06f);
                Box(iron,p,w/count,.046f,.028f);
                foreach(int s in new[]{-1,1})
                    Rod(zinc,p+X*s*w/count*.4f,p+X*s*w/count*.4f+Z*.034f,.019f,-1,6,true);
            }
        }
        Solid("Sheet fence",mid,w,2.24f,.13f);
        Box(iron,mid+U*1.12f,w,.085f,.17f);

    }


    static void Perimeter(bool flats,bool workshop,bool starter)
    {
        float right=flats?13.38f:workshop?5.08f:8.25f, exit=workshop?3.5f:0;
        float back=workshop?-6.42f:-4.48f;
        if(starter) right=2.65f;
        Fence(flats?-6.34f:starter?-2.65f:-5.5f,exit-1.54f,back);
        if(flats) PlayArea();
        else if(!workshop) Fence(exit+1.54f,right,back);
        else
        {
            right=5.59f;
            Box(brick,V(5.15f,1.57f,-3.86f),.68f,3.14f,.78f);
            Solid("Gate pier backing",V(5.2f,1.56f,-3.87f),.57f,3.12f,.8f);
        }
        if(!starter)
        {
            if(flats)
            {
                for(int j=0;j<7;j++)
                {
                    float z=-6.5f+j*2.43f;
                    Box(j==2 || j==5?render:smoke,V(right,1.62f,z+1.215f),.34f,3.25f,2.43f);
                    Box(brick,V(right-.06f,1.62f,z),.43f,3.25f,.269f);
                    Box(render,V(right-.04f,.33f,z+1.215f),.38f,.66f,2.43f);
                }
            }
            else Box(brick,V(right,1.62f,2),.34f,3.25f,17);
            Box(iron,V(right,3.25f,2),.58f,.15f,17);
            Solid("East wall",V(right,1.62f,2),.34f,3.25f,17);
        }
        if(!flats && !starter)
        {
            float length=-2.5f-back;
            Box(brick,V(-5.5f,1.1f,back+length*.5f),.4f,2.2f,length);
            Solid("West return",V(-5.5f,1.1f,back+length*.5f),.4f,2.2f,length);
            Box(iron,V(-5.5f,2.2f,(7.5f+back)/2),.52f,.14f,7.5f-back);
            Box(iron,V(0,2.98f,7.5f),17,.16f,.58f);
            for(float x=-5.45f;x<8.5f;x+=2)
                Box(render,V(x,1.51f,7.3f),.19f,3.02f,.26f);
        }
        if(flats)
        {
            Fence(8.42f,13.4f,8.36f);
            Box(brick,V(-5.9f,4.6f,8.94f),1,9.2f,1.38f);
            Solid("Corner infill",V(-5.9f,4.6f,8.94f),1,9.2f,1.38f);
        }
        // Continuous street and pavement beyond the climbable gate, with a lowered kerb at the drive.
        int streetStart=verts.Count;
        Box(asphalt,V(0,-.24f,0),156,.4f,156);
        for(int i=streetStart;i<verts.Count;i++) uv[i]/=17;
        for(int j=-7;j<=7;j++)
            Box(zinc,V(j*3.35f,-.036f,-11.23f),1.31f,.006f,.079f);
        for(int i=-12;i<=12;i++)
        {
            float x=exit+i*1.6f;
            if(Mathf.Abs(i)>1)
            {
                Box(render,V(x,.016f,-8.57f),1.59f,.116f,1.56f);
                Box(zinc,V(x,.025f,-9.39f),1.59f,.14f,.16f);
            }
            Box(render,V(x,.014f,-13.95f),1.59f,.11f,2.15f);
        }
        Box(smoke,V(0,1.09f,-24),69,2.25f,.53f);
        for(int i=-1;i<=1;i+=2)
        {
            Box(render,V(i*26,2,2),.5f,4,58);
            Box(smoke,V(i*13,1.65f,32),28,3.32f,.9f);
        }
        foreach(int s in new[]{-1,1})
        {
            var p=V(exit+s*1.6f,0,back);
            Box(brick,p+U*1.31f,.34f,2.62f,.42f);
            Box(zinc,p+U*2.63f,.44f,.13f,.54f);
            Box(iron,p+U*2.18f+Z*.26f,.24f,.38f,.17f);
            Box(s==1?bulb:glass,p+U*2.18f+Z*.36f,.16f,.26f,.06f);
            if(s==1) Glow(p+U*2.09f+Z*.78f,false,4,4.25f);
        }
        Tenement(V(flats?2.45f:workshop?-.94f:starter?1:3.26f,0,-15),180,11,4);
        Tenement(V(19,0,1),90,10,5);
        Tenement(V(-14,0,2),-90,9,starter?5:3);
        Tree(exit-4.1f,-8.28f,4.62f,false,1.31f);
        Tree(exit+5.25f,-13.62f,7.5f,false,1.04f);
        foreach(var bed in new[]{V(exit-4.1f,.086f,-8.28f),V(exit+5.25f,.086f,-13.62f)})
        {
            Box(bark,bed,1.17f,.035f,1.19f);
            for(int j=-1;j<=1;j+=2)
            {
                Box(smoke,bed+X*j*.6f,.079f,.14f,1.23f);
                Box(smoke,bed+Z*j*.6f,1.13f,.14f,.079f);
            }
        }
        // Power stays on the street side. Both conductors terminate at ceramic pins.
        foreach(int sign in new[]{-1,1})
        {
            var pole=V(sign*11,0,-9);
            Rod(bark,pole,pole+U*6.54f,.17f,.09f,10,true);
            Box(iron,pole+U*6.17f,.15f,.12f,1.37f);
            for(int j=-1;j<=1;j+=2)
                Rod(paper,pole+V(0,6.17f,j*.55f),pole+V(0,6.45f,j*.55f),.075f,-1,8,true);
            Cable(V(-11,6.42f,-9+sign*.55f),V(11,6.42f,-9+sign*.55f),.98f+sign*.08f);
        }
        LampPost(exit+2.86f,-8.61f,-1.08f,true);
    }

    static void Alley()
    {
        Tenement(V(-1.5f,0,9),0,7,4);
        Tenement(V(7.85f,0,1),90,5,3);
        Tree(-5.8f,1.3f,7.7f,false,1.98f);
        Tree(5.1f,-1.4f,7.42f,false,1.83f);
        foreach(int s in new[]{-1,1})
        {
            var p=V(s*2.65f,1.25f,-.95f);
            Box(s==1?lime:smoke,p,.32f,2.5f,7.35f);
            Box(zinc,p+U*1.25f,.42f,.11f,7.44f);
            Box(brick,p-U*.99f,.39f,.53f,7.32f);
            Solid("Alley wall",p,.38f,2.52f,7.35f);
            for(int j=0;j<4;j++) Box(render,V(s*2.47f,1.22f,-4.41f+j*2.26f),.14f,2.51f,.18f);
        }
        Box(brick,V(0,1.66f,3.45f),5.78f,3.32f,2.12f);
        Solid("Shed",V(0,1.66f,3.39f),5.78f,3.32f,2.28f);
        Box(siding,V(0,3.39f,3.16f),6,.14f,2.96f,0,0,-8);
        Box(iron,V(0,3.16f,1.69f),6.02f,.16f,.18f);
        Solid("Meter cabinet",V(-2.01f,1.32f,2.19f),.88f,1.18f,.48f);
        Solid("Drain pipe",V(2.04f,1.42f,1.86f),.24f,2.84f,.22f);
        float x=-1.05f;
        Box(iron,V(x,1.2f,2.34f),1.82f,2.46f,.17f);
        for(int j=0;j<10;j++) Box(j==2?blue:timber,V(x-.765f+.17f*j,1.17f,2.24f),.16f,2.32f,.11f);
        foreach(int s in new[]{-1,1})
        {
            Box(iron,V(x+s*.41f,1.16f,2.16f),.09f,2.23f,.06f,0,19*s);
            for(int j=0;j<2;j++) Box(zinc,V(x+s*.63f,.28f+j*1.72f,2.14f),.44f,.083f,.085f);
        }
        Box(rust,V(x,1.15f,2.12f),.29f,.12f,.09f);
        Window(V(.74f,1.84f,2.37f),0,false,false,1.08f);
        for(int i=-2;i<=2;i++) Rod(iron,V(.74f+i*.21f,1.05f,2.13f),V(.74f+i*.21f,2.62f,2.13f),.022f);
        for(int i=0;i<2;i++) Box(iron,V(.74f,1.14f+i*1.36f,2.19f),1.32f,.048f,.15f);
        Rod(iron,V(x,3.24f,1.89f),V(x,2.88f,1.89f),.027f);
        Shade(V(x,2.78f,1.89f));
        Laundry();
    }

    static void Fabric(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float pin=0,float hem=0)
    {
        Quad(cloth,a,b,c,d);
        while(colors.Count<verts.Count-4) colors.Add(Color.white);
        for(int i=0;i<4;i++)
        {
            colors.Add(tint);
            uv[uv.Count-4+i]=new Vector2(i<2?pin:hem,0);
        }
    }

    static void Laundry()
    {
        var a=V(-2.51f,3.98f,.54f);
        var b=V(2.51f,3.98f,.54f);
        foreach(var post in new[]{a,b})
        {
            Rod(iron,post-U*2.08f,post+U*.11f,.039f,-1,8,true);
            for(int j=0;j<2;j++) Box(zinc,post-U*(1.61f+j*.35f),.21f,.11f,.16f);
        }
        Cable(a,b,.30f,.011f);
        Vector3 Line(float x)
        {
            float t=(x-a.x)/(b.x-a.x);
            return Vector3.Lerp(a,b,t)-U*(1.2f*t*(1-t));
        }
        void Garment(float center,float width,float height,Color dye,bool pants)
        {
            Vector3 Stitch(int i,int j)
            {
                float u=i/16f-.5f, v=j/12f;
                float cut=pants?1-.19f*v:j<4?1.55f-j*.07f:1+.08f*v;
                float x=center+u*width*cut;
                float y=height*v+.078f*Mathf.Max(0,1-Mathf.Abs(u)*8)*(1-v)*(pants?0:1);
                float ripple=Mathf.Sin(i*1.72f+v*1.23f+center)*.025f+Mathf.Sin(v*3.1f)*.075f;
                return Line(x)+V(0,-y,v*ripple);
            }
            for(int i=0;i<16;i++)
            for(int j=0;j<12;j++)
            {
                if(pants && j>=4 && (i==7 || i==8)) continue;
                if(!pants && j>=4 && (i<2 || i>=14)) continue;
                Color color=dye*(.82f+.15f*Mathf.Cos(i*1.7f)+.05f*j/12);
                if(pants?j==0:j==10 || j==3) color*=.44f;
                Fabric(Stitch(i,j),Stitch(i+1,j),Stitch(i+1,j+1),Stitch(i,j+1),color,j/12f,(j+1)/12f);
            }
            foreach(int s in new[]{-1,1})
                Box(timber,Line(center+s*width*.4f),.04f,.123f,.045f,0,s*7);
        }
        Garment(-1.61f,.52f,.75f,new Color(.43f,.35f,.26f),false);
        Garment(-.78f,.51f,1.05f,new Color(.045f,.084f,.12f),true);
        Garment(.13f,.64f,.83f,new Color(.09f,.25f,.19f),false);
        Garment(1.02f,.43f,.61f,new Color(.41f,.112f,.068f),false);
        Garment(1.72f,.42f,.83f,new Color(.12f,.098f,.08f),true);
    }

    static void Tower()
    {
        var p=V(3.35f,0,12.6f);
        for(int i=0;i<6;i++)
        {
            var a=Quaternion.Euler(0,60*i,0)*X*1.38f;
            var b=Quaternion.Euler(0,60*i+60,0)*X*1.38f;
            Rod(iron,p+a,p+a+U*7,.11f);
            for(int j=0;j<2;j++)
            {
                Rod(rust,p+a+U*(j*3),p+b+U*(j*3+3),.055f);
                Rod(rust,p+b+U*(j*3),p+a+U*(j*3+3),.055f);
            }
        }
        Rod(iron,p+U*5.6f,p+U*7,.35f,2.07f,20);
        Rod(rust,p+U*7,p+U*10,2,-1,24);
        for(int j=0;j<5;j++) Rod(iron,p+U*(7+j*.73f),p+U*(7.1f+j*.73f),2.055f,-1,24);
        Rod(zinc,p+U*10,p+U*10.99f,2.22f,0,24);
        Rod(iron,p+U*10.9f,p+U*11.35f,.07f);
        Box(red,p+U*11.4f,.17f,.23f,.17f);
        for(int i=0;i<2;i++) Rod(zinc,p+V(-.4f+i*.46f,0,-2.16f),p+V(-.4f+i*.46f,10.48f,-2.16f),.042f);
        for(int j=0;j<30;j++) Box(iron,p+V(-.17f,.36f*j,-2.16f),.55f,.054f,.071f);
    }

    static void Utility(bool shop)
    {
        Tenement(V(-10,0,24),0,6,3);
        Tenement(V(11,0,26),0,6,2);
        // District heating main, with collars and steel supports along the party wall.
        foreach(float y in new[]{2.1f,2.57f})
        {
            float end=shop?4.94f:6.42f;
            Rod(y>2.3f?rust:zinc,V(-5.41f,y,6.93f),V(end,y,6.93f),.164f,-1,12,true);
            Rod(iron,V(-5.32f,y,6.93f),V(-5.19f,y,6.93f),.238f,-1,12,true);
            Rod(iron,V(end-.26f,y,6.93f),V(end-.09f,y,6.93f),.238f,-1,12,true);
            for(int i=0;i<7;i++)
            {
                float x=-4.5f+i*2;
                if(x>end-.27f) break;
                Rod(iron,V(x-.052f,y,6.93f),V(x+.052f,y,6.93f),.19f,-1,12);
                Box(iron,V(x,y-.19f,7.06f),.082f,.081f,.67f);
            }
        }
        for(int i=0;i<2;i++)
        {
            var p=V(i==0?-5.54f:4.22f,5.4f,7.55f);
            Rod(bark,p-U*5.4f,p+U*.36f,.134f,.076f);
            Box(iron,p,.14f,.12f,2.4f);
            for(int j=-1;j<=1;j++) Rod(paper,p+Z*j*.85f,p+Z*j*.85f+U*.24f,.069f);
        }
        for(int j=-1;j<=1;j++) Cable(V(-5.54f,5.64f,7.55f+j*.85f),V(4.22f,5.64f,7.55f+j*.85f),.77f+j*.11f);
        foreach(float t in new[]{.21f,.31f,.65f,.705f,.76f})
            Rook(V(-5.54f+9.76f*t,5.64f-3.08f*t*(1-t),7.55f),t>.7f?-1:1);
        Tree(-8.49f,1,7.92f);
        if(!shop)
        {
            Tower();
            LampPost(-4.37f,2.26f,1.32f);
            LampPost(5.42f,5.53f,-1.65f,true);
            Box(brick,V(7.29f,2.5f,1.4f),2,5,11);
            Solid("Substation",V(7.29f,2.5f,1.4f),2,5,11);
            for(int j=0;j<4;j++) Window(V(6.28f,3.38f,-2.7f+j*2.7f),90,j==1,true,1.99f);
            Box(iron,V(7.18f,5,1.4f),2.4f,.2f,11.5f);
            for(int i=0;i<3;i++)
            {
                var p=V(6.2f,1.38f,-2+i*3.1f);
                Box(blue,p,.12f,2.76f,2.35f);
                Box(iron,p+V(-.14f,.06f,0),.14f,2.88f,.08f);
                for(int j=0;j<8;j++) Box(iron,p+V(-.09f,.47f+j*.07f,0),.09f,.03f,1.69f);
            }
            Tree(-3.55f,11.38f,7.3f);
        }
        else
        {
            Box(brick,V(7.44f,5.06f,1.72f),5.24f,3.92f,10.65f);
            Box(iron,V(7.44f,7,1.72f),5.88f,.29f,11.26f);
            Box(siding,V(5.1f,3.26f,1.72f),3.12f,.12f,10.87f,0,7);
            Box(iron,V(3.53f,3.09f,1.72f),.14f,.18f,10.91f);
            for(int i=0;i<5;i++) Window(V(4.8f,5.14f,-2.56f+2.13f*i),90,i==1||i==2,true);
            for(int i=0;i<2;i++)
            {
                var p=V(3.92f,3.05f,.75f+i*4.2f);
                Box(iron,p,.28f,.14f,1.85f);
                Box(i==0?ice:bulb,p-U*.09f,.21f,.06f,1.69f);
                Glow(p-U*.31f,i==0,8,5.7f);
                var a=V(-4.1f+3.46f*i,0,13.2f+i*2);
                float h=13-i*2.71f;
                Rod(brick,a,a+U*h,1.2f,.64f,18);
                for(int j=0;j<4;j++) Rod(j%2==0?rust:paper,a+U*(h-4+j),a+U*(h-3+j),.86f-j*.05f,.81f-j*.05f,18);
                Rod(iron,a+U*h,a+U*(h+.17f),.82f,-1,18);
                Box(red,a+U*h-Z*.79f,.15f,.23f,.15f);
            }
            LampPost(-4.7f,4.61f,1.73f);
            Box(siding,V(5.44f,1.62f,-5),.25f,3.24f,3.16f);
        }
    }

    // One compact saloon in the gated bay. Arches are cut into the body profile.
    static void Saloon()
    {
        var origin=V(8.7f,0,-2.61f);
        Vector3 P(float x,float y,float z) => origin+V(x,y,z);
        var stations=new List<float>{-2.11f,-2.01f,-1.82f,-.5f,.07f,.72f,1.82f,2.01f,2.11f};
        foreach(float z in new[]{-1.31f,1.31f})
            for(int i=0;i<=12;i++) stations.Add(z-.387f*Mathf.Cos(i*Mathf.PI/12));
        stations.Sort();
        Vector3[] Hull(float z)
        {
            float end=Mathf.Clamp01((Mathf.Abs(z)-1.78f)/.33f);
            float w=.889f-.106f*end*end;
            float h=.988f-.108f*end*end-.054f*z;
            float d=Mathf.Abs(z)-1.31f;
            float sill=.318f+Mathf.Sqrt(Mathf.Max(0,.387f*.387f-d*d));
            return new[]{
                P(-.61f,.22f,z),P(.61f,.22f,z),P(.66f,sill,z),P(w-.054f,sill,z),
                P(w,.746f,z),P(w-.021f,h-.047f,z),P(w-.092f,h,z),P(0,h+.023f,z),
                P(-w+.092f,h,z),P(-w+.021f,h-.047f,z),P(-w,.746f,z),P(-w+.054f,sill,z),P(-.66f,sill,z)
            };
        }
        void Join(Vector3[] a,Vector3[] b,Func<int,Material> finish)
        {
            for(int i=0;i<a.Length;i++)
            {
                int j=(i+1)%a.Length;
                Quad(finish(i),a[i],a[j],b[j],b[i]);
            }
        }
        void Cap(Vector3[] loop,Vector3 center,Material m,bool reverse=false)
        {
            for(int i=0;i<loop.Length;i++)
            {
                int j=(i+1)%loop.Length;
                Quad(m,center,loop[reverse?j:i],loop[reverse?i:j],center);
            }
        }
        for(int i=1;i<stations.Count;i++)
            Join(Hull(stations[i-1]),Hull(stations[i]),k=>k<3||k>=11?rubber:paint);
        Cap(Hull(-2.11f),P(0,.67f,-2.11f),paint,true);
        Cap(Hull(2.11f),P(0,.56f,2.11f),paint);
        Vector3[] Cabin(float y,float w,float back,float front)
        {
            Vector3 Corner(float x,float z) => P(x,y-.054f*z,z);
            return new[]{Corner(-w+.096f,front),Corner(w-.096f,front),Corner(w,front-.096f),
                Corner(w,back+.096f),Corner(w-.096f,back),Corner(-w+.096f,back),
                Corner(-w,back+.096f),Corner(-w,front-.096f)};
        }
        var skirt=Cabin(.961f,.824f,-1.48f,1.19f);
        var belt=Cabin(1.043f,.811f,-1.42f,1.12f);
        var top=Cabin(1.482f,.676f,-.996f,.55f);
        var roof=Cabin(1.531f,.624f,-.946f,.5f);
        Join(skirt,belt,k=>paint);
        Join(belt,top,k=>k%2==0?glass:paint);
        Join(top,roof,k=>paint);
        Cap(roof,P(0,1.593f,-.21f),paint);
        for(int i=0;i<8;i++) Rod(zinc,belt[i],belt[(i+1)%8],.014f);
        foreach(int s in new[]{-1,1})
        {
            Rod(paint,P(s*.816f,1.03f,-.22f),P(s*.678f,1.5f,-.22f),.055f);
            Rod(iron,P(s*.816f,1.03f,-.95f),P(s*.678f,1.5f,-.83f),.021f);
            Rod(zinc,P(s*.817f,1.04f,.78f),P(s*.961f,1.063f,.78f),.032f);
            Rod(paint,P(s*.986f,1.076f,.74f),P(s*.986f,1.076f,.84f),.106f,.082f,12,true);
            Rod(zinc,P(s*.986f,1.076f,.732f),P(s*.986f,1.076f,.74f),.086f,-1,12,true);
            Box(iron,P(0,.436f,2.127f*s),1.69f,.167f,.138f);
            Box(zinc,P(0,.493f,2.197f*s),1.63f,.021f,.017f);
            Box(zinc,P(0,.581f,2.131f*s),.49f,.112f,.035f);
            for(int i=0;i<7;i++) Box(iron,P(i*.052f-.163f,.587f,2.152f*s),.027f,.061f,.009f);
            Box(iron,P(s*.89f,.728f,0),.018f,.052f,3.54f);
            Box(iron,P(s*.895f,.725f,-.22f),.012f,.51f,.017f);
            foreach(float z in new[]{-.87f,.035f}) Box(zinc,P(s*.89f,.831f,z),.034f,.046f,.178f);
            foreach(float z in new[]{-1.31f,1.31f})
            {
                Vector3 Axle(float x) => P(s*x,.331f,z);
                Rod(rubber,Axle(.664f),Axle(.851f),.331f,-1,28,true);
                Rod(rubber,Axle(.851f),Axle(.879f),.331f,.282f,28,true);
                Rod(zinc,Axle(.879f),Axle(.903f),.215f,.193f,24,true);
                Rod(iron,Axle(.903f),Axle(.914f),.088f,-1,12,true);
                for(int i=0;i<10;i++)
                {
                    var v=Quaternion.AngleAxis(i*36,X)*U*.15f;
                    Rod(rubber,Axle(.9f)+v,Axle(.907f)+v,.026f,-1,7,true);
                }
                for(int i=0;i<12;i++)
                {
                    var v=Quaternion.AngleAxis(-i*15,X)*Z*.388f;
                    Rod(iron,Axle(.851f)+v,Axle(.851f)+Quaternion.AngleAxis(-15,X)*v,.018f);
                }
            }
            Box(rust,P(s*.565f,.788f,-2.136f),.382f,.19f,.071f);
            Box(ochre,P(s*.705f,.79f,-2.176f),.093f,.15f,.022f);
            Rod(iron,P(s*.582f,.664f,2.102f),P(s*.582f,.664f,2.153f),.133f,-1,20,true);
            Rod(paper,P(s*.582f,.664f,2.153f),P(s*.582f,.664f,2.169f),.105f,.084f,20,true);
            Rod(iron,P(s*.12f,.991f,1.12f),P(s*.49f,1.049f,1.048f),.014f);
        }
        Box(rubber,P(0,.718f,2.131f),.812f,.139f,.052f);
        for(int j=0;j<4;j++) Box(zinc,P(0,.67f+j*.031f,2.161f),.78f,.011f,.023f);
        Solid("Saloon chassis",origin+U*.54f,1.83f,.99f,4.24f);
        Solid("Saloon roof",origin+V(0,1.23f,-.22f),1.46f,.58f,2.16f);
        for(int j=-1;j<=1;j++) ShadeGround(origin.x,origin.z+j*1.23f,1.53f,1.62f);
    }

    static void PlayArea()
    {
        foreach(float x in new[]{7.34f,8.86f})
        {
            Rod(zinc,V(x,.87f,2.64f),V(x,.87f,3.76f),.032f);
            Box(iron,V(x,2.14f,3.2f),.17f,.21f,.18f);
        }
        foreach(float x in new[]{8.83f,10.37f})
            Box(blue,V(x,.73f,.75f),.08f,.69f,.08f);
        for(int i=0;i<3;i++) Box(iron,V(9.6f,.85f+i*.09f,.76f),2.1f,.008f,.013f);
        // Set the east fence back around the parked estate car.
        Fence(1.54f,6.45f,-4.48f);
        Fence(6.45f,13.4f,-5.64f);
        Box(siding,V(6.45f,1.12f,-5.06f),.13f,2.24f,1.26f);
        Solid("Parking recess",V(6.45f,1.12f,-5.06f),.13f,2.24f,1.26f);
        LampPost(12.32f,.59f,-1.47f);
        // Sliding parking gate opens onto the street, away from the swing.
        foreach(float x in new[]{7.13f,8.7f,10.27f})
        {
            Box(iron,V(x,1.17f,-5.51f),.105f,2.34f,.13f);
            for(int j=0;j<2;j++) Box(zinc,V(x,.34f+j*1.57f,-5.42f),.24f,.08f,.055f);
        }
        for(int i=0;i<2;i++)
            Box(iron,V(7.92f+1.57f*i,1.12f,-5.51f),.077f,2.59f,.074f,0,i==0?35:-35);
    }

    static void Balcony(Vector3 floor,float yaw,int style)
    {
        var q=Quaternion.Euler(0,yaw,0);
        Vector3 P(float x,float y,float depth) => floor+q*V(x,y,-depth);
        void Part(Material m,float x,float y,float depth,float w,float h,float d) =>
            Box(m,P(x,y,depth),w,h,d,yaw);
        Part(render,0,-.093f,.6f,2.88f,.186f,1.36f);
        Part(iron,0,1.07f,1.22f,2.77f,.068f,.085f);
        Part(iron,0,.108f,1.22f,2.77f,.058f,.07f);
        for(int i=-8;i<=8;i++) Part(iron,i*.17f,.54f,1.22f,.033f,1.07f,.033f);
        if(style%2==0) Part(style==0?moss:siding,0,.476f,1.245f,2.76f,.78f,.057f);
        foreach(int s in new[]{-1,1})
        {
            Part(iron,s*1.36f,1.072f,.61f,.07f,.067f,1.23f);
            Part(iron,s*1.36f,.118f,.61f,.06f,.055f,1.23f);
            for(int j=0;j<7;j++) Part(iron,s*1.36f,.54f,j*.17f+.025f,.033f,1.07f,.033f);
            Part(style==0?moss:blue,s*1.38f,.46f,.61f,.035f,.74f,1.23f);
            Rod(iron,P(s*1.09f,-.09f,1.06f),P(s*1.09f,-.66f,0),.052f);
        }
        // Door threshold follows the slab. The adjacent sill is 85 cm higher.
        Part(iron,-.784f,1.16f,.059f,.892f,2.32f,.16f);
        Part(blue,-.784f,1.146f,.145f,.779f,2.22f,.07f);
        Part(style==1?amber:glass,-.784f,1.52f,.191f,.647f,1.25f,.024f);
        Part(zinc,-.46f,1.07f,.239f,.045f,.186f,.06f);
        Part(iron,-.784f,1.85f,.212f,.67f,.053f,.039f);
        Window(P(.515f,1.65f,0),yaw,style==1 || style==2,false,1.27f);
        if(style==1 || style==3)
        {
            var rear=P(-.68f,.339f,.76f); var front=P(.55f,.339f,.76f);
            foreach(var hub in new[]{rear,front})
            for(int j=0;j<22;j++)
            {
                var v=q*Quaternion.AngleAxis(j*360f/22,Z)*U*.32f;
                Rod(rubber,hub+v,hub+q*Quaternion.AngleAxis((j+1)*360f/22,Z)*U*.32f,.022f,-1,5);
                if(j%2==0) Rod(zinc,hub,hub+v,.005f,-1,3);
            }
            var pedal=P(-.17f,.34f,.76f); var saddle=P(-.35f,.86f,.76f);
            var head=P(.36f,.81f,.76f);
            Rod(rust,rear,pedal,.022f); Rod(rust,rear,saddle,.021f);
            Rod(rust,pedal,saddle,.027f); Rod(rust,saddle,head,.027f);
            Rod(rust,pedal,head,.027f); Rod(iron,front,head,.023f);
            Rod(zinc,head,head+U*.265f,.023f);
            Rod(zinc,P(.36f,1.075f,.57f),P(.36f,1.075f,.95f),.022f);
            Part(rubber,-.35f,.9f,.76f,.257f,.07f,.142f);
        }
        float center=style==3?-.79f:.66f;
        Part(style==0?rust:timber,center,1.02f,1.37f,1.02f,.21f,.242f);
        Part(bark,center,1.126f,1.37f,.94f,.023f,.206f);
        foreach(int s in new[]{-1,1}) Part(iron,center+s*.36f,.902f,1.34f,.048f,.047f,.37f);
        for(int j=0;j<14;j++)
        {
            var p=P(center+R(-.44f,.44f),1.12f,1.37f+R(-.09f,.09f));
            var bud=p+V(R(-.129f,.129f),R(.087f,.32f),R(-.106f,.106f));
            Rod(blue,p,bud,.012f,.026f,5);
            Rod(blue,p+U*.04f,bud+V(.086f,-.06f,.041f),.039f,.001f,5);
            if(j%3!=0) Rod(style%2==0?ochre:rust,bud,bud+U*.07f,.051f,.029f,6,true);
        }
    }

    static void Housing(Transform yard)
    {
        foreach(Transform t in yard)
        {
            if(t.name=="Parked car" || t.name=="Parking stripe") t.gameObject.SetActive(false);
            if(t.name!="Apartment block") continue;
            foreach(Transform old in t)
                if(old.name.StartsWith("Window ") || old.name.StartsWith("Balcony ") || old.name=="Panel seam")
                    old.gameObject.SetActive(false);
            bool west=t.position.x<0;
            float rotation=t.eulerAngles.y;
            for(int level=0;level<3;level++)
            {
                float floor=.23f+2.92f*level;
                if(level>0) Box(zinc,t.TransformPoint(V(0,floor-.13f,0)),13.95f,.062f,.086f,rotation);
                foreach(int s in new[]{-1,1})
                {
                    if(level==0) Window(t.TransformPoint(V(s*2.15f,floor+1.65f,0)),rotation,s==1);
                    else Balcony(t.TransformPoint(V(s*2.12f,floor,0)),rotation,(level+(west?2:0)+(s<0?1:0))%4);
                    // Leave the internal corner and the canopy clearance free.
                    if(!west || s<0) Window(t.TransformPoint(V(s*5.87f,floor+1.65f,0)),rotation,R(0,1)<.34f,false,1.27f);
                    if(level>0) Window(t.TransformPoint(V(s*4.38f,floor+1.65f,0)),rotation,R(0,1)<.24f,true,1.01f);
                }
                Window(t.TransformPoint(V(0,floor+1.65f,0)),rotation,level==1,false,.82f);
            }
        }
        Saloon();
        foreach(var r in yard.GetComponentsInChildren<MeshRenderer>())
        {
            var p=r.bounds.center;
            bool side=p.x<-5;
            var outwards=side?X:-Z;
            var along=side?Z:X;
            float yaw=side?-90:0;
            switch(r.name)
            {
                case "Swing leg":
                    var t=r.transform;
                    float sideZ=Mathf.Sign(p.z-3.2f);
                    t.position=V(p.x,1.08f,3.2f+sideZ*.46f);
                    t.rotation=Quaternion.Euler(-sideZ*23,0,0);
                    t.localScale=V(.095f,2.35f,.095f);
                    break;
                case "Building": r.sharedMaterial=side?plaster:lime; break;
                case "Entrance door":
                    r.sharedMaterial=blue;
                    Box(iron,p+outwards*.09f,.07f,2.2f,.09f,yaw);
                    Box(zinc,p+outwards*.15f-along*.17f,.035f,.43f,.065f,yaw);
                    Box(bulb,p+outwards*.49f+U*1.21f,.54f,.08f,.23f,yaw);
                    Glow(p+outwards*.89f+U*.98f,false,5,4.7f);
                    break;
                case "Bench seat": case "Bench back": case "Sandbox border": r.sharedMaterial=timber; break;

            }
        }
        foreach(float x in new[]{-5.42f,8.35f})
        {
            Rod(zinc,V(x,.34f,8.05f),V(x,9.24f,8.05f),.087f);
            Rod(zinc,V(x,.34f,8.05f),V(x,.14f,7.8f),.091f);
            for(int j=0;j<6;j++) Rod(iron,V(x,j*1.5f+.5f,8.05f),V(x,j*1.5f+.57f,8.05f),.104f);
        }
        LampPost(4.72f,.68f,-1.37f,true);
        Box(bark,V(10.47f,.012f,6.63f),1.58f,.022f,1.58f);
        foreach(int s in new[]{-1,1})
        {
            Box(render,V(10.47f+s*.81f,.069f,6.63f),.083f,.137f,1.66f);
            Box(render,V(10.47f,.069f,6.63f+s*.81f),1.55f,.137f,.083f);
        }
        Tree(10.47f,6.63f,7.63f,true,1.49f);
        Tree(-9.51f,-5.19f,7.14f,false,1.43f);
        Tenement(V(8,0,16),0,8,5);
    }

    static void Pool(float x,float z,float w,float h,float angle)
    {
        var q=Quaternion.Euler(0,angle,0);
        var a=q*X*w; var b=q*Z*h;
        var p=V(x,z< -6.5f?-.036f:.003f,z);
        Quad(water,p-a+b,p+a+b,p+a-b,p-a-b);
        uv[^4]=Vector2.zero; uv[^3]=Vector2.right; uv[^2]=Vector2.one; uv[^1]=Vector2.up;
    }

    static void Roadside(bool small,bool flats)
    {
        if(small)
        {
            Pool(-1.51f,-.41f,.85f,1.78f,9);
            Pool(1.53f,1.19f,.86f,1.35f,-19);
            Pool(.68f,-2.61f,1.12f,.58f,23);
        }
        else
        {
            Pool(-3.92f,1.85f,.86f,2.2f,-4);
            Pool(-3.13f,-2.15f,1.85f,1.32f,29);
            Pool(3.43f,.36f,1.46f,2.17f,17);
            Pool(3.23f,4.84f,1.05f,1.77f,3);
            Pool(-2.61f,6.45f,2.08f,.83f,-3);
            if(flats) Pool(6.23f,-1.98f,1.57f,1.19f,44);
            for(int i=0;i<49;i++) Box(iron,V(-3.35f,.024f,-.19f+i*.12f),.21f,.009f,.057f);
        }
        Pool(small?1.48f:.11f,-7.31f,2.95f,.71f,0);
        if(flats)
        {
            // Interrupted tyre prints on the wet approach, fading into the parking bay.
            foreach(int sign in new[]{-1,1})
            for(int i=0;i<59;i++)
            {
                float z=-8.51f+.099f*i;
                if(R(0,1)<.16f) continue;
                var p=V(8.7f+sign*.75f+.018f*Mathf.Pow(Mathf.Max(0,-5-z),2),z< -6.5f?-.033f:.005f,z);
                for(int j=-1;j<=1;j+=2)
                {
                    var v=V(.038f,0,j*.021f); var u=Z*.023f;
                    var m=p+X*(j*.041f);
                    Quad(fade,m-v+u,m+v+u,m+v-u,m-v-u);
                    while(colors.Count<verts.Count-4) colors.Add(Color.white);
                    var ink=new Color(.014f,.011f,.009f,R(.09f,.38f));
                    for(int k=0;k<4;k++) colors.Add(ink);
                }
            }
        }
        for(int i=0;i<(small?16:flats?12:54);i++)
        {
            var p=small?V(i%2==0?2.36f:-2.36f,0,R(-4,1.35f)):V(R(-5,-4.76f),0,R(-3.87f,6.96f));
            if(flats) p=V(R(10.24f,11.02f),0,R(6.26f,7.27f));
            else if(!small && i%2==0) p=V(R(-4.9f,4.61f),0,R(6.34f,6.89f));
            for(int j=0;j<8;j++)
            {
                var tip=p+V(R(-.23f,.23f),R(.06f,.46f),R(-.19f,.19f));
                var edge=Quaternion.Euler(0,R(0,360),0)*X*.018f;
                Quad(j%5==1?ochre:bark,p-edge,p+edge,tip,tip);
            }
        }
    }

    static void Windfall(string room,bool small,bool flats)
    {
        Physics.SyncTransforms();
        for(int i=0;i<(small?110:flats?410:270);i++)
        {
            float x=small?R(-2.24f,2.24f):R(-5.06f,flats?12.62f:4.64f);
            float z=R(-4.08f,small?1.76f:6.96f);
            if(i%4==0) x=small?R(1.88f,2.28f):R(-5,-4.4f);
            var p=V(x,.012f,z);
            if(flats && Mathf.Abs(x-10.47f)<.92f && Mathf.Abs(z-6.63f)<.92f) continue;
            if(Physics.CheckSphere(p+U*.094f,.088f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || (!small && Mathf.Abs(x+3.35f)<.19f && z>-.31f && z<5.69f)) continue;
            var q=Quaternion.Euler(0,R(0,360),0);
            var d=q*X*R(.054f,.103f); var w=q*Z*R(.027f,.051f);
            var color=Color.Lerp(new Color(.16f,.046f,.013f),new Color(.54f,.31f,.052f),R(0,1));
            Vector3 Rib(int j) => p+d*(j*.5f-1)+U*(j==2?.012f:.004f);
            Vector3 Edge(int j,int s) => Rib(j)+w*(s*(j==1?.8f:j==2?1:j==3?.62f:.01f))
                -U*(j==2?.012f:.003f);
            for(int j=0;j<4;j++)
            for(int s=-1;s<=1;s+=2)
                Fabric(Rib(j),Rib(j+1),Edge(j+1,s),Edge(j,s),color*(s>0?1:.64f));
            var vein=w*.046f;
            Fabric(Rib(0)-vein,Rib(0)+vein,p-1.42f*d+vein,p-1.42f*d-vein,color*.6f);
            Fabric(Rib(0)-vein+U*.002f,Rib(0)+vein+U*.002f,Rib(2)+vein+U*.002f,Rib(2)-vein+U*.002f,color*1.33f);
        }
        if(verts.Count==0 || verts.Count%TrashHunter.YardLeaves.VerticesPerLeaf!=0)
            throw new InvalidOperationException("Invalid leaf geometry");
        var leaves=Child("Loose leaves",Vector3.zero);
        Batch(room+"Leaves",leaves);
        leaves.gameObject.AddComponent<TrashHunter.YardLeaves>();
    }

    static Material fade;
    static readonly List<Color32> colors=new();

    static void Transparent(Material m)
    {
        m.SetFloat("_Surface",1);
        m.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite",0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType","Transparent");
        m.SetShaderPassEnabled("ShadowCaster",false);
        m.renderQueue=(int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);
    }

    static void SoftPatch(Vector3 p,Vector3 dx,Vector3 dy,Color tint)
    {
        for(int i=0;i<16;i++)
        {
            float angle=i*Mathf.PI/8, next=(i+1)*Mathf.PI/8;
            var a=dx*Mathf.Cos(angle)+dy*Mathf.Sin(angle);
            var b=dx*Mathf.Cos(next)+dy*Mathf.Sin(next);
            Quad(fade,p,p+a,p+b,p);
            while(colors.Count<verts.Count-4) colors.Add(Color.white);
            colors.Add(tint); colors.Add(Color.clear); colors.Add(Color.clear); colors.Add(tint);
        }
    }

    static void ShadeGround(float x,float z,float w,float d) =>
        SoftPatch(V(x,.009f,z),X*w,-Z*d,new Color(.01f,.018f,.024f,.83f));

    // One static environment map per scene. No runtime reflection cameras.
    static void Reflection(string room)
    {
        var path=Art+room+"Sky.cubemap";
        var map=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        if(!map) map=new Cubemap(128,TextureFormat.RGBA32,true);
        var cam=new GameObject("Rain study").AddComponent<Camera>();
        try
        {
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Skybox;
            cam.transform.position=room=="StarterYard"?V(-1.22f,.15f,-.45f):V(-2.78f,.16f,-.59f);
            cam.nearClipPlane=.1f;
            // Read each face from an explicit target. The D3D12 Editor can leave
            // the Game view active during Camera.RenderToCubemap readback.
            var target=RenderTexture.GetTemporary(map.width,map.width,24);
            var pixels=new Texture2D(map.width,map.width,TextureFormat.RGBA32,false);
            var previous=RenderTexture.active;
            try
            {
                cam.targetTexture=target;
                cam.fieldOfView=90;
                cam.aspect=1;
                Vector3[] axes={X,-X,U,-U,Z,-Z};
                for(int face=0;face<6;face++)
                {
                    cam.transform.rotation=Quaternion.LookRotation(axes[face],face==2?-Z:face==3?Z:U);
                    cam.Render();
                    RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,map.width,map.width),0,0);
                    var data=pixels.GetPixels();
                    for(int row=0;row<map.width/2;row++)
                    for(int x=0;x<map.width;x++)
                    {
                        int a=row*map.width+x,b=(map.width-1-row)*map.width+x;
                        (data[a],data[b])=(data[b],data[a]);
                    }
                    map.SetPixels(data,(CubemapFace)face);
                }
                map.Apply();
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
            }
            if(!AssetDatabase.Contains(map)) AssetDatabase.CreateAsset(map,path);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);
            RenderSettings.customReflectionTexture=map;
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        }
        finally { Object.DestroyImmediate(cam.gameObject); }
    }

    static void WallDetails(bool small)
    {
        // Cast-iron downspout, couplings and a wheel valve.
        float z=small?1.86f:6.73f, x=small?2.04f:-3.24f;
        var p=V(x,0,z);
        Rod(zinc,p+U*.31f,p+U*2.99f,.092f);
        Rod(zinc,p+U*.31f,p-Z*.31f+U*.11f,.093f);
        for(int j=0;j<4;j++) Rod(iron,p+U*(.36f+j*.79f),p+U*(.45f+j*.79f),.117f);
        if(small) Rod(zinc,p+U*2.97f,p+U*3.14f-Z*.16f,.092f);
        else
        {
            Rod(zinc,p+U*2.97f,p+U*3.07f+Z*.56f,.092f);
            Box(iron,p+U*3.04f+Z*.56f,.43f,.25f,.37f);
            Solid("Valve",p+U*1.35f-Z*.12f,.33f,2.7f,.36f);
        }
        for(int j=0;j<2;j++) Rod(iron,p+U*(.56f+j*1.74f),p+U*(.56f+j*1.74f)+Z*.59f,.04f);
        var hub=p+U*1.35f-Z*.28f;
        Rod(iron,p+U*1.35f,hub,.052f);
        for(int i=0;i<12;i++)
        {
            var a=Quaternion.AngleAxis(i*30,Z)*U*.18f;
            Rod(rust,hub+a,hub+Quaternion.AngleAxis(30,Z)*a,.023f);
            if(i%3==0) Rod(rust,hub,hub+a,.016f);
        }
        // Old switch cabinet and surface wiring.
        p=small?V(-2.01f,1.32f,2.19f):V(3.58f,1.3f,7.09f);
        Box(iron,p,.87f,1.16f,.32f);
        Box(zinc,p+Z*.185f,.73f,1.08f,.106f);
        if(!small)
        {
            Solid("Electrical cabinet",p,.9f,1.19f,.43f);
            Box(blue,p+V(-1.43f,.22f,.063f),.27f,.43f,.22f);
        }
        Box(blue,p-Z*.18f,.8f,1.08f,.055f);
        Box(iron,p-Z*.216f+U*.1f,.42f,.26f,.03f);
        Box(glass,p-Z*.237f+U*.1f,.38f,.22f,.01f);
        Box(red,p-Z*.245f+U*.06f+X*.115f,.047f,.023f,.02f);
        for(int i=0;i<5;i++) Box(iron,p-Z*.22f-U*(.25f+i*.045f),.55f,.019f,.035f);
        for(int i=0;i<3;i++)
        {
            var a=p+X*(i*.126f-.2f);
            Rod(zinc,a-U*.51f,a-U*1.3f,.024f);
            var end=small?a+V(.38f,1.54f,-.24f):p+V(-1.32f,.11f+i*.096f,0);
            var start=small?a+U*.53f:p+V(-.422f,.15f+i*.128f,0);
            if(small) Rod(iron,end,end+Z*.56f,.038f);
            Box(zinc,end,.109f,small?.143f:.064f,.09f);
            Cable(start,end,(small?.27f:.15f)+i*.041f,.018f);
        }
        if(!small)
        {
            // Fixed access ladder to the pipe run.
            foreach(float a in new[]{.72f,1.34f})
                Rod(zinc,V(a,.26f,6.56f),V(a,3.54f,6.56f),.045f);
            for(int i=0;i<10;i++) Rod(iron,V(.72f,.42f+i*.33f,6.56f),V(1.34f,.42f+i*.33f,6.56f),.032f);
            for(int i=0;i<2;i++)
            {
                var a=V(.72f+i*.62f,.72f,6.56f);
                Rod(iron,a,a+Z*.75f,.036f);
                Rod(iron,a+U*2.16f,a+U*2.16f+Z*.75f,.036f);
            }
            Solid("Fixed ladder",V(1.03f,1.76f,6.69f),.71f,3.5f,.36f);
            Solid("Pipework",V(-.06f,2.38f,6.97f),10.39f,1.02f,.46f);
        }
    }

    static void Dress(string room, Transform environment)
    {
        bool starter=room=="StarterYard", shop=room=="SecondYard", flats=room=="ResidentialYard";
        dice=new System.Random(712+Array.IndexOf(Rooms,room));
        root=new GameObject(Root).transform;
        var yard=environment.Cast<Transform>().Single(t=>t.Find("Asphalt"));
        foreach(var r in yard.GetComponentsInChildren<MeshRenderer>())
        {
            if(r.name.StartsWith("Vehicle_Gate_")) r.sharedMaterial=panel;
            if(r.name=="Asphalt") r.sharedMaterial=asphalt;
            if(r.name.StartsWith("Concrete ") && r.name.Contains("wall"))
            {
                r.enabled=false;
                if(!starter && r.name.Contains("wall panel"))
                {
                    var p=r.bounds.center;
                    bool side=r.name.Contains("side");
                    float w=side?r.bounds.size.z:r.bounds.size.x;
                    var m=side?(shop?lime:render):(shop?smoke:lime);
                    float yaw=side?-90:0;
                    Box(m,p,w,r.bounds.size.y,.4f,yaw);
                    var outwards=side?X:-Z;
                    Box(side?brick:smoke,p+outwards*.2f-U*(p.y-.27f),w-.012f,.54f,.087f,yaw);
                    if(side) Box(zinc,p+X*.216f+Z*(w/2),.069f,2.21f,.091f);
                }
            }
            if(r.name=="Drain" && starter) r.enabled=false;
            if(r.name.StartsWith("Facade_") && r.sharedMaterial.name.StartsWith("Workshop Concrete"))
                r.sharedMaterial=masonry;
            if(r.name=="Safety line" && starter) r.enabled=false;
        }
        var sun=RenderSettings.sun;
        sun.color=new Color(.69f,.83f,1);
        sun.intensity=.57f;
        sun.transform.rotation=Quaternion.Euler(58,-34,0);
        sun.shadowStrength=.85f;
        RenderSettings.ambientSkyColor=new Color(.48f,.55f,.6f);
        RenderSettings.ambientEquatorColor=new Color(.29f,.34f,.39f);
        RenderSettings.ambientGroundColor=new Color(.18f,.155f,.14f);
        RenderSettings.reflectionIntensity=.52f;
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogColor=new Color(.324f,.404f,.453f);
        RenderSettings.fogDensity=.041f;
        Perimeter(flats,shop,starter);
        if(flats) Housing(yard);
        else if(starter) Alley();
        else Utility(shop);
        if(!flats) WallDetails(starter);
        if(starter) ShadeGround(0,0,.76f,.86f);
        else
        {
            ShadeGround(0,2.52f,3.56f,4.52f);
            for(int i=0;i<5;i++)
            {
                ShadeGround(-2.01f,.4f+i*1.1f,.88f,1.55f);
                ShadeGround(2.01f,.4f+i*1.1f,.88f,1.55f);
                ShadeGround(-2+i,-.02f,1.24f,.72f);
            }
        }
        Roadside(starter,flats);
        Batch(room,root);
        Windfall(room,starter,flats);
    }
}
