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
                var points = roots.Single(r=>r && r.name=="Interaction Points").transform;
                var entry = room=="SecondYard" ? roots.Single(r=>r && r.name=="Environment").transform.Find("Workshop Yard/Workshop Gate Entry")
                    : points.Find("Climb from yard");
                var exit = points.Find("Yard Exit");
                Photo(room,entry.position+Vector3.up*1.56f,entry.eulerAngles);
                Photo(room+"Wide",new(-3,1.56f,-3.4f),new(4,28,0));
                Photo(room+"Exit",new(exit.position.x,1.56f,-.85f),new(6,180,0));
                Photo(room+"Side",new(2.81f,1.59f,1.4f),new(1,78,0));
                report.Add($"{room}: {mesh.vertexCount} vertices, {mats.Length} materials, {set.GetComponentsInChildren<Light>().Length} lamps");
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
        m.SetColor("_BaseColor", tint);
        if (glow == 0)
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
        bark, water, paper, asphalt, plaster, panel, masonry;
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
        water = Finish("Rain","344153",.89f,.18f);
        water.SetColor("_BaseColor",new Color(.19f,.24f,.27f,.58f));
        Transparent(water);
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
        uv.Add(Vector2.zero); uv.Add(new(w,0)); uv.Add(new(w,h)); uv.Add(new(0,h));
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

    static void Rod(Material m,Vector3 a,Vector3 b,float r,float end=-1,int n=7)
    {
        if (end<0) end=r;
        var axis=(b-a).normalized;
        var v=Vector3.Cross(axis, Mathf.Abs(axis.y)>.9f ? Z : U).normalized;
        var turn=Quaternion.AngleAxis(360f/n,axis);
        for(int i=0;i<n;i++)
        {
            var w=turn*v;
            Quad(m,a+r*v,a+r*w,b+end*w,b+end*v);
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

    static void Batch(string room)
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
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=faces.Keys.ToArray();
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
        Rod(zinc,p,p-U*.04f,.36f,-1,16);
        Rod(cool?ice:bulb,p-U*.035f,p-U*.18f,.18f,.09f,12);
        Rod(iron,p-U*.18f,p-U*.21f,.1f,.01f,12);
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
        Cable(p+U*5.18f,V(-13,6.45f,z+1.6f),1.06f);
    }

    static void Window(Vector3 p,float yaw,bool lit,bool cold=false,float width=1.45f)
    {
        var q=Quaternion.Euler(0,yaw,0);
        var f=q*Vector3.back; var side=q*X;
        Box(iron,p,width+.16f,1.64f,.18f,yaw);
        Box(lit?(cold?ice:amber):glass,p+f*.102f,width,1.47f,.055f,yaw);
        Box(iron,p+f*.16f,.064f,1.49f,.07f,yaw);
        Box(iron,p+f*.16f+U*.35f,width,.065f,.07f,yaw);
        Box(zinc,p+f*.14f-U*.8f,width+.28f,.09f,.35f,yaw);
        if (lit)
        {
            for(int i=0;i<5;i++)
                Box(bark,p+f*.14f+side*(width*(i*.043f-.47f)),.045f,1.47f,.02f,yaw);
            Box(iron,p+f*.15f-U*.63f+side*.33f,.2f,.21f,.04f,yaw);
        }
    }

    static void Tenement(Vector3 basePoint,float yaw,int bays,int floors)
    {
        var q=Quaternion.Euler(0,yaw,0);
        Vector3 Pos(float x,float y,float z) => basePoint+q*V(x,y,z);
        float h=floors*2.85f+.6f,w=bays*2.5f;
        Box(render,Pos(0,h*.5f,3),w,h,6,yaw);
        Box(iron,Pos(0,h,3),w+.45f,.24f,6.5f,yaw);
        Box(brick,Pos(-w*.24f,h+.5f,2),1.2f,1.6f,.68f,yaw);
        Rod(iron,Pos(w*.21f,h,1),Pos(w*.21f,h+2.5f,1),.033f);
        for(int i=0;i<4;i++) Box(iron,Pos(w*.21f,h+2+i*.14f,1),1.6f-i*.25f,.03f,.03f,yaw);
        for(int j=0;j<floors;j++)
        for(int i=0;i<bays;i++)
        {
            var p=Pos((i+.5f)*2.5f-w*.5f,j*2.85f+1.66f,0);
            if(basePoint.magnitude<20) Window(p,yaw,R(0,1)<.19f,i%3==0);
            else Box(R(0,1)>.88f?amber:glass,p,1.23f,1.52f,.18f,yaw);
        }
    }

    // Seeded, tapering branches keep the tree silhouettes legible against the sky.
    static void Branch(Vector3 p,Vector3 dir,float r,int depth)
    {
        var tip=p+dir;
        Rod(bark,p,tip,r,r*.61f,depth>2?7:4);
        if(depth==0) return;
        for(int i=0;i<3;i++)
        {
            var fork=Quaternion.AngleAxis(120*i+R(-38,38),U)*X;
            var next=(dir.normalized+fork*R(.42f,1.28f)+U*R(-.27f,.43f)).normalized;
            Branch(p+dir*(i==0?1:R(.46f,.92f)),next*dir.magnitude*R(.58f,.92f),r*.52f,depth-1);
        }
    }

    static void Tree(float x,float z,float height,bool inside=false)
    {
        var p=V(x,0,z);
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
        Box(siding,mid,w,2.24f,.095f);
        Solid("Sheet fence",mid,w,2.24f,.13f);
        Box(iron,mid+U*1.12f,w,.085f,.17f);
        for(float x=left;x<right;x+=2.1f) Box(zinc,V(x,1.12f,z+.068f),.09f,2.36f,.105f);
    }


    static void Perimeter(bool flats,bool workshop,bool starter)
    {
        float right=flats?13.38f:workshop?5.08f:8.25f, exit=workshop?3.5f:0;
        float back=workshop?-6.42f:-4.48f;
        Fence(-8.5f,exit-1.54f,back);
        if(flats) PlayArea();
        else if(!workshop) Fence(exit+1.54f,right,back);
        else
        {
            right=5.59f;
            Box(brick,V(5.15f,1.57f,-3.86f),.68f,3.14f,.78f);
            Solid("Gate pier backing",V(5.2f,1.56f,-3.87f),.57f,3.12f,.8f);
        }
        Box(brick,V(right,1.62f,2),.34f,3.25f,17);
        Box(iron,V(right,3.25f,2),.58f,.15f,17);
        Solid("East wall",V(right,1.62f,2),.34f,3.25f,17);
        if(!flats)
        {
            float length=-2.5f-back;
            Box(brick,V(-5.5f,1.1f,back+length*.5f),.4f,2.2f,length);
            Solid("West return",V(-5.5f,1.1f,back+length*.5f),.4f,2.2f,length);
            Box(iron,V(-5.5f,2.2f,1.45f),.52f,.14f,12.25f);
            Box(iron,V(0,2.98f,7.5f),17,.16f,.58f);
            for(float x=-5.45f;x<8.5f;x+=2)
                Box(render,V(x,1.51f,7.3f),.19f,3.02f,.26f);
        }
        else
        {
            Fence(8.42f,13.4f,8.36f);
            Box(brick,V(-5.9f,4.6f,8.94f),1,9.2f,1.38f);
            Solid("Corner infill",V(-5.9f,4.6f,8.94f),1,9.2f,1.38f);
        }
        // Keep the original short exit fence, markings and interaction trigger clear.
        Box(asphalt,V(0,-.24f,0),60,.4f,60);
        foreach(int s in new[]{-1,1})
        {
            var p=V(exit+s*1.6f,0,back);
            Box(brick,p+U*1.31f,.34f,2.62f,.42f);
            Box(zinc,p+U*2.63f,.44f,.13f,.54f);
            Box(iron,p+U*2.18f+Z*.26f,.24f,.38f,.17f);
            Box(s==1?bulb:glass,p+U*2.18f+Z*.36f,.16f,.26f,.06f);
            if(s==1) Glow(p+U*2.09f+Z*.78f,false,4,4.25f);
        }
        Tenement(V(-2,0,-15),180,9,4);
        Tenement(V(18,0,1),90,10,5);
        Tenement(V(-13,0,2),-90,9,starter?5:3);
        Tree(exit-2.95f,back-2.3f,7.2f);
        Tree(right+1.4f,3,7);
        Cable(V(-12,6,-5),V(16,5.45f,-8),2.13f);
        Cable(V(-12,6.3f,-5),V(16,5.7f,-8),2.42f);
    }

    static void Alley()
    {
        Tenement(V(-1.5f,0,9),0,7,4);
        Tenement(V(8.15f,0,2.4f),90,5,3);
        // Coal shed and patched cellar doors at the end of the lane.
        Box(brick,V(-1.1f,1.68f,6.3f),8.35f,3.36f,2.1f);
        Solid("Shed",V(-1.1f,1.68f,6.19f),8.35f,3.36f,2.28f);
        Box(siding,V(-1.1f,3.42f,6.02f),8.65f,.14f,3.36f,0,0,-8);
        Box(iron,V(-1.1f,3.18f,4.35f),8.7f,.16f,.18f);
        for(int i=0;i<2;i++)
        {
            float x=i==0?-2.88f:1.55f;
            Box(iron,V(x,1.2f,5.2f),1.82f,2.46f,.17f);
            for(int j=0;j<10;j++) Box(j==2?blue:timber,V(x-.765f+.17f*j,1.17f,5.1f),.16f,2.32f,.11f);
            foreach(int s in new[]{-1,1})
            {
                Box(iron,V(x+s*.41f,1.16f,5.02f),.09f,2.23f,.06f,0,19*s);
                for(int j=0;j<2;j++) Box(zinc,V(x+s*.63f,.28f+j*1.72f,5),.44f,.083f,.085f);
            }
            Box(rust,V(x,1.15f,4.98f),.29f,.12f,.09f);
        }
        Window(V(-.68f,1.84f,5.23f),0,false, false,1.08f);
        for(int i=-2;i<=2;i++) Rod(iron,V(-.68f+i*.21f,1.05f,4.99f),V(-.68f+i*.21f,2.62f,4.99f),.022f);
        Rod(iron,V(-2.87f,3.24f,4.67f),V(-2.87f,2.83f,4.67f),.027f);
        Shade(V(-2.87f,2.8f,4.67f));
        Tree(4.19f,3.6f,6.6f,true);
        LampPost(6.7f,-1.7f,-1.2f,true);
        for(int i=0;i<2;i++)
        {
            float y=4.95f+i*.55f;
            Cable(V(-12.9f,y,1),V(8.1f,y,3),1.54f+i*.3f);
        }
        // Strips of old linen hung from the lower line.
        for(int i=0;i<6;i++)
        {
            float t=.69f+i*.035f, h=R(.38f,1.02f);
            var p=Vector3.Lerp(V(-12.9f,4.95f,1),V(8.1f,4.95f,3),t)-U*(6.16f*t*(1-t));
            Box(i%3==0?blue:i==1?rust:paper,p-U*h*.5f,.54f,h,.018f,-5,9,R(-15,8));
        }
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
            Rod(y>2.3f?rust:zinc,V(-5.28f,y,6.93f),V(7.96f,y,6.93f),.164f,-1,12);
            for(int i=0;i<7;i++)
            {
                float x=-4.5f+i*2;
                Rod(iron,V(x-.052f,y,6.93f),V(x+.052f,y,6.93f),.19f,-1,12);
                Box(iron,V(x,y-.19f,7.06f),.082f,.081f,.67f);
            }
        }
        for(int i=0;i<2;i++)
        {
            var p=V(i==0?-5.54f:4.7f,5.4f,7.55f);
            Rod(bark,p-U*5.4f,p+U*.36f,.134f,.076f);
            Box(iron,p,.14f,.12f,2.4f);
            for(int j=-1;j<=1;j++) Rod(paper,p+Z*j*.85f,p+Z*j*.85f+U*.24f,.069f);
        }
        for(int j=-1;j<=1;j++) Cable(V(-5.54f,5.64f,7.55f+j*.85f),V(4.7f,5.64f,7.55f+j*.85f),.77f+j*.11f);
        foreach(float t in new[]{.21f,.31f,.65f,.705f,.76f})
            Rook(V(-5.54f+10.24f*t,5.64f-3.08f*t*(1-t),7.55f),t>.7f?-1:1);
        Tree(-6.48f,1,6.9f);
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
            Tree(-3.55f,8.65f,7.3f);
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

    static void AutoTrim(Transform car)
    {
        float yaw=car.eulerAngles.y;
        Vector3 Pos(float x,float y,float z) => car.TransformPoint(V(x,y,z));
        void Part(Material m,float x,float y,float z,float w,float h,float d) =>
            Box(m,Pos(x,y,z),w,h,d,yaw);
        var paint=car.Find("Body").GetComponent<Renderer>().sharedMaterial;
        Part(iron,0,.78f,2.1f,.77f,.29f,.062f);
        for(int i=0;i<5;i++) Part(zinc,0,.68f+i*.052f,2.139f,.73f,.015f,.02f);
        Part(zinc,0,.79f,-2.085f,.59f,.16f,.028f);
        Part(iron,0,.92f,-2.087f,.68f,.053f,.033f);
        Part(iron,0,.39f,0,1.66f,.15f,3.8f);
        foreach(int s in new[]{-1,1})
        {
            // Raked windscreen and rear window over the original glass core.
            float top=-.22f+s*1.04f, bottom=top+s*.35f;
            var a=Pos(-.75f*s,1.01f,bottom); var b=Pos(.75f*s,1.01f,bottom);
            var c=Pos(.75f*s,1.48f,top); var d=Pos(-.75f*s,1.48f,top);
            Quad(glass,a,b,c,d);
            Quad(paint,a,d,Pos(-.75f*s,1,top),a);
            Quad(paint,c,b,Pos(.75f*s,1,top),c);
            Rod(paint,a,d,.051f); Rod(paint,b,c,.051f);
            Rod(zinc,a,b,.027f);
            Part(zinc,s*.884f,.85f,0,.035f,.039f,4.14f);
            Part(iron,s*.88f,.71f,-.21f,.022f,.6f,.016f);
            Part(zinc,s*.89f,.96f,.53f,.05f,.05f,.21f);
            Part(iron,s*.93f,1.12f,.72f,.24f,.13f,.106f);
            Part(zinc,s*.93f,1.12f,.66f,.2f,.09f,.025f);
            foreach(float z in new[]{-1.33f,1.33f})
            {
                Part(iron,s*1.07f,.38f,z,.02f,.11f,.11f);
                for(int i=0;i<8;i++)
                {
                    float t=i*Mathf.PI/4;
                    Part(iron,s*1.07f,.38f+.135f*Mathf.Sin(t),z+.135f*Mathf.Cos(t),.012f,.04f,.04f);
                }
            }
        }
        foreach(float z in new[]{-1.3f,0,1.3f})
        {
            var p=Pos(0,0,z);
            ShadeGround(p.x,p.z,1.64f,1.58f);
        }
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
        for(int i=0;i<98;i++)
        {
            var p=V(R(5,12.85f),.011f,R(-3.9f,7.99f));
            var d=Quaternion.AngleAxis(R(0,360),U)*X*.077f;
            var across=Vector3.Cross(d,U)*.49f;
            Quad(i%3==0?rust:ochre,p-d,p+across+U*.01f,p+d,p-across);
        }
    }

    static void Housing(Transform yard)
    {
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
                case "Body":
                    if (r.transform.parent.name=="Parked car") AutoTrim(r.transform.parent);
                    break;
                case "Building": r.sharedMaterial=plaster; break;
                case "Entrance door":
                    r.sharedMaterial=blue;
                    Box(iron,p+outwards*.09f,.07f,2.2f,.09f,yaw);
                    Box(zinc,p+outwards*.15f-along*.17f,.035f,.43f,.065f,yaw);
                    Box(bulb,p+outwards*.49f+U*1.21f,.54f,.08f,.23f,yaw);
                    Glow(p+outwards*.89f+U*.98f,false,5,4.7f);
                    break;
                case "Window glass":
                    bool lit=R(0,1)<.27f;
                    r.sharedMaterial=lit?(R(0,1)<.25f?ice:amber):glass;
                    Box(iron,p+outwards*.063f+U*.3f,1.3f,.04f,.05f,yaw);
                    if (lit)
                    {
                        for(int i=0;i<5;i++)
                            Box(bark,p+outwards*.047f+along*(i*.046f-.62f),.035f,1.32f,.03f,yaw);
                        Box(iron,p+outwards*.05f+along*.39f-U*.56f,.2f,.21f,.03f,yaw);
                    }
                    break;
                case "Balcony slab":
                    Box(siding,p+outwards*.56f+U*.46f,1.98f,.79f,.065f,yaw);
                    if(p.y<5)
                    {
                        Cable(p+U*1.89f-along,p+U*1.89f+along,.16f);
                        for(int s=-1;s<=1;s+=2)
                        {
                            Rod(iron,p+s*along,p+s*along+U*1.91f,.025f);
                            Box(s==1?paper:rust,p+along*s*.36f+U*1.3f,.63f,.94f,.03f,yaw,3*s);
                        }
                    }
                    break;
                case "Bench seat": case "Bench back": case "Sandbox border": r.sharedMaterial=timber; break;
                case "Cabin": r.sharedMaterial=glass; break;
            }
        }
        foreach(float x in new[]{-5.22f,.33f,6.69f})
        {
            Rod(zinc,V(x,.34f,8.05f),V(x,9.24f,8.05f),.087f);
            Rod(zinc,V(x,.34f,8.05f),V(x,.14f,7.8f),.091f);
            for(int j=0;j<6;j++) Rod(iron,V(x,j*1.5f+.5f,8.05f),V(x,j*1.5f+.57f,8.05f),.104f);
        }
        LampPost(4.72f,.68f,-1.37f,true);
        Tree(-4.33f,3.8f,7.37f,true);
        Tree(10.24f,6.88f,7.93f,true);
        Tenement(V(11,0,15),0,8,5);
        Cable(V(-6.19f,7,3),V(13,5.1f,6),1.87f);
        Cable(V(-6.19f,7.13f,3),V(13,5.1f,6),2.16f);
    }

    static void Roadside(bool small)
    {
        // Irregular shallow patches of water, leaves, kerb weeds and drain slots.
        for(int i=0;i<16;i++)
        {
            var p=V((i%2==0?1:-1)*R(small?.8f:2.9f,4.7f),.002f+i*.0002f,R(-3.64f,4.77f));
            var scale=V(R(.19f,.62f),0,R(.27f,1.03f));
            var a=p+X*scale.x;
            for(int j=1;j<=24;j++)
            {
                var b=j==24?p+X*scale.x:p+Vector3.Scale(Quaternion.Euler(0,j*15,0)*X,scale)*R(.77f,1.03f);
                Quad(water,p,a,b,p);
                a=b;
            }
        }
        for(int i=0;i<49;i++) Box(iron,V(-3.35f,.024f,-.19f+i*.12f),.21f,.009f,.057f);
        for(int i=0;i<260;i++)
        {
            float x=R(-5,5);
            float z=R(-4,6);
            if(Mathf.Abs(x)<(small?.47f:2.4f) && z>-.83f) continue;
            var p=V(x,.012f,z);
            var q=Quaternion.Euler(0,R(0,360),0);
            float s=R(.042f,.102f);
            Quad(i%8==0?paper:i%3==0?rust:ochre,p-q*X*s,p+q*Z*.039f+U*.011f,p+q*X*s,p-q*Z*.041f);
        }
        for(int i=0;i<54;i++)
        {
            var p=V(R(-5,-4.66f),0,R(-3.87f,6.96f));
            if(i%2==0) p=V(R(-4.9f,4.61f),0,R(6.34f,6.89f));
            for(int j=0;j<8;j++)
            {
                var tip=p+V(R(-.23f,.23f),R(.06f,.46f),R(-.19f,.19f));
                var edge=Quaternion.Euler(0,R(0,360),0)*X*.018f;
                Quad(j%5==1?ochre:bark,p-edge,p+edge,tip,tip);
            }
        }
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
            cam.transform.position=V(-2.78f,.42f,-.59f);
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
        float z=small?4.95f:6.73f, x=small?2.75f:-3.24f;
        var p=V(x,0,z);
        Rod(zinc,p+U*.31f,p+U*2.99f,.092f);
        Rod(zinc,p+U*.31f,p-Z*.31f+U*.11f,.093f);
        for(int j=0;j<4;j++) Rod(iron,p+U*(.36f+j*.79f),p+U*(.45f+j*.79f),.117f);
        var hub=p+U*1.35f-Z*.28f;
        Rod(iron,p+U*1.35f,hub,.052f);
        for(int i=0;i<12;i++)
        {
            var a=Quaternion.AngleAxis(i*30,Z)*U*.18f;
            Rod(rust,hub+a,hub+Quaternion.AngleAxis(30,Z)*a,.023f);
            if(i%3==0) Rod(rust,hub,hub+a,.016f);
        }
        // Old switch cabinet and surface wiring.
        p=V(small?-4.61f:3.58f,1.3f,small?5.08f:7.09f);
        Box(iron,p,.87f,1.16f,.32f);
        Box(blue,p-Z*.18f,.8f,1.08f,.055f);
        Box(iron,p-Z*.216f+U*.1f,.42f,.26f,.03f);
        Box(glass,p-Z*.237f+U*.1f,.38f,.22f,.01f);
        Box(red,p-Z*.245f+U*.06f+X*.115f,.047f,.023f,.02f);
        for(int i=0;i<5;i++) Box(iron,p-Z*.22f-U*(.25f+i*.045f),.55f,.019f,.035f);
        for(int i=0;i<3;i++)
        {
            var a=p+X*(i*.126f-.2f);
            Rod(zinc,a-U*.51f,a-U*1.3f,.024f);
            Cable(a+U*.53f,a+V(small?1.38f:-1.45f,1.54f,-.13f),.27f+i*.07f,.018f);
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
            if(r.name.Contains("wall panel")) r.sharedMaterial=panel;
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
        Roadside(starter);
        Batch(room);
    }
}
