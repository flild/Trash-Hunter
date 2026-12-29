using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorCrow
{
    const string Folder = "Assets/TrashHunter/Content/Models/Environment/Crow/";
    const string Model = Folder + "Export/Crow.fbx";
    const string Prefab = Folder + "Prefabs/Crow.prefab";
    const string Controller = Folder + "Crow.controller";
    const string MaterialPath = Folder + "Plumage.mat";

    public static object Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");

        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceSynchronousImport);
        var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        importer.animationRotationError = .1f;
        var clips = importer.defaultClipAnimations;
        var idle = clips.Single();
        idle.name = "Watch the yard";
        idle.loopTime = true;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();

        const string palette = Folder + "Textures/Crow.png";
        var texture = (TextureImporter)AssetImporter.GetAtPath(palette);
        texture.mipmapEnabled = false;
        texture.filterMode = FilterMode.Point;
        texture.textureCompression = TextureImporterCompression.Uncompressed;
        texture.SaveAndReimport();

        var plumage = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (!plumage)
        {
            plumage = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(plumage, MaterialPath);
        }
        plumage.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(palette));
        plumage.SetFloat("_Smoothness", .24f);
        EditorUtility.SetDirty(plumage);
        AssetDatabase.SaveAssetIfDirty(plumage);

        var clip = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Single(c => c.name == idle.name);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        if (!controller)
            controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(Controller, clip);
        AssetDatabase.SaveAssetIfDirty(controller);

        if (!AssetDatabase.IsValidFolder(Folder + "Prefabs"))
            AssetDatabase.CreateFolder(Folder.TrimEnd('/'), "Prefabs");
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var bird = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), preview);
            bird.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = plumage;
            var animator = bird.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            if (!PrefabUtility.SaveAsPrefabAsset(bird, Prefab))
                throw new InvalidOperationException("Failed to save crow prefab.");
            return new { clip.name, clip.length, clip.isLooping, avatar = animator.avatar.isValid };
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    // The test perch lies between the old silhouettes, entirely on the span from 7/16 to 8/16.
    static Vector3 Cable(int i)
    {
        float t = i / 16f;
        return new Vector3(-5.54f + 9.76f*t, 5.64f - 3.08f*t*(1-t), 7.55f);
    }

    public static object Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        var preview = EditorSceneManager.NewPreviewScene();
        var baked = new Mesh();
        try
        {
            var bird = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), preview);
            var animator = bird.GetComponent<Animator>();
            var skin = bird.GetComponentInChildren<SkinnedMeshRenderer>();
            var clip = animator.runtimeAnimatorController.animationClips.Single();
            if (!clip.isLooping || !animator.avatar.isValid || animator.applyRootMotion ||
                !skin.sharedMaterial.shader.isSupported || !skin.sharedMaterial.GetTexture("_BaseMap") ||
                bird.GetComponentInChildren<Collider>(true))
                throw new InvalidOperationException("Invalid idle, material or collider.");

            var head = skin.bones.Single(b => b.name == "Head");
            var feet = skin.bones.Single(b => b.name == "Feet");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0);
            skin.BakeMesh(baked);
            var vertices = baked.vertices;
            var toes = Enumerable.Range(0, vertices.Length)
                .Where(i => skin.transform.TransformPoint(vertices[i]).y < .035f).ToArray();
            if (toes.Length == 0)
                throw new InvalidOperationException("No toes near the wire.");
            var sample = new System.Collections.Generic.List<Vector3>(vertices.Length);
            var planted = feet.rotation;
            float twist = 0;
            var start = head.rotation;
            var last = start;
            float swing = 0, step = 0, drift = 0;
            int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
            for (int i = 0; i < frames; i++)
            {
                animator.Update(1f / clip.frameRate);
                swing = Mathf.Max(swing, Quaternion.Angle(start, head.rotation));
                step = Mathf.Max(step, Quaternion.Angle(last, head.rotation));
                skin.BakeMesh(baked);
                baked.GetVertices(sample);
                foreach (int j in toes)
                    drift = Mathf.Max(drift, Vector3.Distance(vertices[j], sample[j]));
                twist = Mathf.Max(twist, Quaternion.Angle(feet.rotation, planted));
                last = head.rotation;
            }
            float seam = Quaternion.Angle(start, last);
            if (swing < 35 || step > 18 || twist > .05f || drift > .0001f || seam > .5f)
                throw new InvalidOperationException($"Check idle: swing {swing}, step {step}, drift {drift}, twist {twist}, seam {seam}");
            return new { frames, swing, step, drift, twist, seam, toeVertices = toes.Length, bones = skin.bones.Length, size = skin.bounds.size.ToString("F4") };
        }
        finally
        {
            Object.DestroyImmediate(baked);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    const string Stand = "LY010 temporary perch";
    const string CameraName = "LY010Camera";

    public static void Restore()
    {
        var stand = GameObject.Find(Stand);
        if (stand && stand.hideFlags == HideFlags.DontSave && stand.transform.Find(CameraName))
            Object.DestroyImmediate(stand);
    }

    public static object Player() => Pose(0, false);
    public static object Look() => Pose(170, false);
    public static object Grip() => Pose(78, true);
    public static object Detail() => Pose(3, false, true);
    public static object Call() => Pose(116, false, true);

    static object Pose(int frame, bool close, bool detail = false)
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.name != "SecondYard" || scene.isDirty ||
            GameObject.Find(Stand))
            throw new InvalidOperationException("Open clean SecondYard in Edit Mode and restore any previous pose.");
        var yard = scene.GetRootGameObjects().Single(r => r.name == "After the rain");
        var wire = yard.GetComponent<MeshFilter>().sharedMesh.vertices.Select(yard.transform.TransformPoint).ToArray();
        var a = Cable(7);
        var b = Cable(8);
        var axis = (b-a).normalized;
        foreach (var end in new[] { a, b })
            foreach (var edge in new[] { Vector3.forward, Vector3.back, Vector3.Cross(Vector3.forward, axis), Vector3.Cross(axis, Vector3.forward) })
                if (!wire.Any(v => Vector3.Distance(v, end + edge * .014f) < .0001f))
                    throw new InvalidOperationException("Wire differs from Cable().");

        var stand = new GameObject(Stand) { hideFlags = HideFlags.DontSave };
        try
        {
            var bird = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), stand.transform);
            bird.transform.SetPositionAndRotation((a+b)*.5f,
                Quaternion.LookRotation(Vector3.back, Vector3.Cross(Vector3.forward, axis)));
            var animator = bird.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0);
            animator.Update(frame / 30f);
            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.transform.SetParent(stand.transform);
            camera.enabled = false;
            camera.fieldOfView = 66;
            camera.nearClipPlane = .04f;
            camera.farClipPlane = 70;
            camera.transform.position = close ? bird.transform.position + new Vector3(.135f,.058f,-.16f) :
                detail ? bird.transform.position + new Vector3(.465f,.24f,-.225f) :
                new Vector3(3.2f,1.56f,4.3f);
            var target = bird.transform.position + Vector3.up * (close ? .035f : .18f);
            camera.transform.LookAt(target);
            return new { frame, perch = bird.transform.position.ToString("F5"), scene.isDirty,
                sight = Physics.Linecast(camera.transform.position, target, out var hit) ? hit.collider.name : "clear" };
        }
        catch
        {
            Object.DestroyImmediate(stand);
            throw;
        }
    }
}
