using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Photograph the same room twice. The actors, lighting and camera never enter a saved scene.
public static class AuthorCrtBroadcast
{
    public static object Shoot()
    {
        const string home = "Assets/TrashHunter/Scenes/Home.unity";
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            SceneManager.GetActiveScene().isDirty || string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
            throw new InvalidOperationException("Needs a single saved, clean scene in Edit Mode.");

        var original = SceneManager.GetActiveScene();
        var materials = new List<Material>();
        var room = EditorSceneManager.OpenPreviewScene(home);
        try
        {
            var stage = new GameObject("Broadcast");
            SceneManager.MoveGameObjectToScene(stage, room);
            var camera = stage.AddComponent<Camera>();
            camera.scene = room;
            camera.enabled = false;
            camera.transform.position = new Vector3(3.65f, 3.13f, -.69f);
            camera.transform.LookAt(new Vector3(.3f, .97f, 2.36f));
            camera.fieldOfView = 43;
            camera.nearClipPlane = .05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/TrashHunter/Content/Models/Items/VintageCRT/Prefabs/VintageCRT.prefab");
            var tv = (GameObject)PrefabUtility.InstantiatePrefab(model, room);
            var bench = room.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name == "HomeWorkbench");
            bench.gameObject.SetActive(true);
            bench.parent.Find("Workbench notice").gameObject.SetActive(false);
            tv.transform.SetPositionAndRotation(new Vector3(.3f, 1.366f, 3.7f), Quaternion.Euler(0, 157, 0));
            tv.transform.localScale *= 1.45f;
            var glass = tv.transform.Find("Housing/CRT_Glass").GetComponent<Renderer>();
            glass.sharedMaterial = Paint("e1ffff", true);
            LightAt(glass.bounds.center + tv.transform.forward * .23f, new Color(.46f,.86f,1), 2.2f, 1.9f);
            LightAt(new Vector3(-1,2.7f,1.3f), new Color(1,.83f,.65f), 5f, 6);
            LightAt(new Vector3(2f,2.6f,1f), new Color(.64f,.81f,1), 3f, 5);
            Actor(new Vector3(.55f,0,2.32f), false);
            Photograph(camera, "CrtShelter");
            Actor(new Vector3(.73f,0,1.16f), true);
            Photograph(camera, "CrtVisitor");
            return new { center = glass.localBounds.center.ToString("F7"), size = glass.localBounds.size.ToString("F7"),
                world = glass.bounds.ToString(), bench = bench.gameObject.activeInHierarchy };
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(room);
            foreach (var m in materials) Object.DestroyImmediate(m);
            if (original.isDirty) throw new InvalidOperationException("Unexpected change to the original scene.");
        }

        Material Paint(string rgb, bool unlit = false)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/" + (unlit ? "Unlit" : "Lit")));
            materials.Add(m);
            ColorUtility.TryParseHtmlString("#" + rgb, out var color);
            m.color = color;
            if (!unlit) m.SetFloat("_Smoothness", .12f);
            return m;
        }

        void LightAt(Vector3 position, Color color, float intensity, float range)
        {
            var bulb = new GameObject("Key light");
            SceneManager.MoveGameObjectToScene(bulb, room);
            bulb.transform.position = position;
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
        }

        void Actor(Vector3 position, bool visitor)
        {
            var root = new GameObject(visitor ? "Visitor" : "Viewer");
            SceneManager.MoveGameObjectToScene(root, room);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0, -10, 0));
            if (visitor) root.transform.localScale = new Vector3(.96f,1.22f,.94f);
            var black = Paint("080b0f", visitor);
            var denim = visitor ? black : Paint("273346");
            var jacket = visitor ? black : Paint("b96a31");
            var face = visitor ? black : Paint("a47157");
            void Part(Vector3 p, Vector3 size, Material mat, float tilt = 0)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(obj, room);
                obj.transform.SetParent(root.transform, false);
                obj.transform.localPosition = p;
                obj.transform.localScale = size;
                obj.transform.localRotation = Quaternion.Euler(tilt,0,0);
                obj.GetComponent<Renderer>().sharedMaterial = mat;
            }
            void Limb(Vector3 a, Vector3 b, float width, Material mat)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                SceneManager.MoveGameObjectToScene(obj, room);
                obj.transform.SetParent(root.transform, false);
                obj.transform.localPosition = (a+b)/2;
                obj.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b-a);
                obj.transform.localScale = new Vector3(width, ((b-a).magnitude + width)/2, width);
                obj.GetComponent<Renderer>().sharedMaterial = mat;
            }
            Part(new(0,.92f,0), new(.38f,.31f,.29f), denim);
            Part(new(0,1.21f,.04f), new(.45f,.68f,.34f), jacket, 9);
            Part(new(0,1.06f,.022f), new(.42f,.29f,.33f), jacket);
            Part(new(0,1.41f,.08f), new(.51f,.24f,.32f), jacket);
            Part(new(0,1.51f,.11f), new(.19f,.22f,.2f), face);
            Part(new(0,1.64f,.14f), new(.192f,.26f,.233f), face, 17);
            Part(new(0,1.69f,.12f), new(.215f,.21f,.245f), denim, 17);
            if (!visitor)
            {
                Part(new(0,1.43f,-.04f), new(.41f,.19f,.29f), jacket, -24);
                Part(new(0,1.01f,0), new(.455f,.13f,.375f), denim);
                Part(new(0,1.25f,-.14f), new(.325f,.42f,.19f), denim, 9);
                Part(new(0,1.18f,-.208f), new(.3f,.21f,.1f), black, 9);
                foreach (var s in new[]{-1f, 1f})
                    Limb(new(.14f*s,1.33f,-.16f),new(.16f*s,1.5f,.087f),.055f,denim);
                Part(new(0,1.68f,.25f), new(.208f,.029f,.19f), denim, 18);
                Part(new(0,1.61f,.247f), new(.05f,.06f,.045f), face);
            }
            foreach (int side in new[] {-1,1})
            {
                float x = side * .11f, z = side * .065f;
                Limb(new(x,.93f,0), new(x,.52f,z+.023f), .19f, denim);
                Limb(new(x,.52f,z+.023f), new(x*1.17f,.12f,z), .15f, denim);
                Part(new(x*1.17f,.079f,z+.052f), new(.16f,.16f,.31f), black);
                var elbow = new Vector3(side*.255f, 1.12f, .04f);
                var hand = new Vector3(side*.255f, visitor ? .66f : .89f, visitor ? .02f : .19f);
                Limb(new(side*.21f,1.42f,.071f), elbow, .15f, jacket);
                Limb(elbow, hand, .124f, jacket);
                Part(hand + Vector3.down*.075f, new(.08f,.18f,.098f), face);
            }
        }
    }

    private static void Photograph(Camera camera, string name)
    {
        const int width = 512, height = 416;
        var target = RenderTexture.GetTemporary(width,height,24);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,width,height),0,0);
            var path = "Assets/TrashHunter/Resources/" + name + ".png";
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
        }
    }
}
