using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class AuthorRadioPrefab
{
    private const string Radio = "Assets/TrashHunter/Content/Models/Items/Radio";
    private const string ModelPath = Radio + "/Export/Radio.fbx";
    private const string TexturePath = Radio + "/Textures/Radio_Face_BaseColor.png";
    private const string PrefabPath = Radio + "/Prefabs/RadioSV17.prefab";
    private const string Face = "MAT_Radio_Face_Painted_Steel";
    private const string Knob = "Tuning_Knob_REMOVABLE";
    private const string Spindle = "Tuning_Spindle";
    private const float Tolerance = 0.0001f;

    // Blender (x, y, z) maps to Unity (-x, z, -y) in this FBX.
    private static readonly Vector3 BodyCenter = new(0f, 0.0475f, 0.0049625f);
    private static readonly Vector3 BodySize = new(0.140f, 0.095f, 0.058375f);
    private static readonly Vector3 TuningPoint = new(-0.039f, 0.0365f, 0.0275f);

    // Blender Principled base colors (linear), metallic and roughness from B-020.
    private static readonly (string Slot, Color Linear, float Metallic, float Roughness)[] Finishes =
    {
        ("MAT_Aged_Paper", new Color(.620f, .480f, .290f), 0f, .82f),
        ("MAT_Dark_Rubber", new Color(.035f, .045f, .042f), 0f, .90f),
        ("MAT_Dirty_Glass", new Color(.083f, .142f, .118f), 0f, .32f),
        ("MAT_Function_Accent", new Color(.460f, .190f, .075f), .10f, .50f),
        ("MAT_Old_Matte_Plastic.001", new Color(.180f, .250f, .240f), 0f, .72f),
        ("MAT_Own_Markings", new Color(.710f, .550f, .310f), 0f, .62f),
        ("MAT_Painted_Steel", new Color(.145f, .183f, .160f), .35f, .55f),
        (Face, Color.white, .35f, .55f),
        ("MAT_Speaker_Grille", new Color(.028f, .039f, .037f), .15f, .72f)
    };

    public static object Create()
    {
        RequireEditMode();
        var model = Load<GameObject>(ModelPath);
        var texture = Load<Texture2D>(TexturePath);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        Require(shader != null && shader.isSupported, "URP/Lit is unavailable.");
        Require(Finishes.Select(finish => finish.Slot).ToHashSet().SetEquals(
            model.GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(renderer => renderer.sharedMaterials).Select(material => material.name)),
            "The FBX slots differ from the B-020 material list.");
        var materialPaths = Finishes.Select(finish => MaterialPath(finish.Slot)).ToArray();
        foreach (string path in materialPaths.Append(PrefabPath))
            Require(!System.IO.File.Exists(path) && !System.IO.File.Exists(path + ".meta"),
                "Refusing to overwrite " + path);

        var preview = EditorSceneManager.NewPreviewScene();
        var created = new Stack<string>();
        try
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
            var root = new GameObject("RadioSV17");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
            visual.transform.SetParent(root.transform, false);
            var box = root.AddComponent<BoxCollider>();
            box.center = BodyCenter;
            box.size = BodySize;

            var points = AddPoint(root.transform, "InteractionPoints", Vector3.zero);
            AddPoint(points, "TuningKnob", TuningPoint);
            AddPoint(points, "TuningKnobMount", Part(visual, Spindle).position);

            if (!AssetDatabase.IsValidFolder(Radio + "/Prefabs"))
            {
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Radio, "Prefabs")),
                    "Could not create the prefab directory.");
                created.Push(Radio + "/Prefabs");
            }

            var materials = new Dictionary<string, Material>(StringComparer.Ordinal);
            foreach (var finish in Finishes)
            {
                var material = new Material(shader) { name = finish.Slot };
                material.SetColor("_BaseColor", finish.Linear.gamma);
                material.SetFloat("_Metallic", finish.Metallic);
                material.SetFloat("_Smoothness", 1f - finish.Roughness);
                if (finish.Slot == Face)
                    material.SetTexture("_BaseMap", texture);
                string path = MaterialPath(finish.Slot);
                created.Push(path);
                AssetDatabase.CreateAsset(material, path);
                materials.Add(finish.Slot, material);
            }

            foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(slot => materials[slot.name]).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }

            created.Push(PrefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
            Require(saved, "Could not save the radio prefab.");
            return new { prefab = PrefabPath, materials = materialPaths.Length };
        }
        catch
        {
            foreach (string path in created)
                AssetDatabase.DeleteAsset(path);
            throw;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    public static object Verify()
    {
        RequireEditMode();
        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var active = EditorSceneManager.GetActiveScene();
        bool dirty = active.isDirty;
        int previewCount = EditorSceneManager.previewSceneCount;
        var preview = EditorSceneManager.NewPreviewScene();
        object result;
        try
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(PrefabPath), preview);
            result = Inspect(root);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }

        Require(active == EditorSceneManager.GetActiveScene() && active.isDirty == dirty &&
            EditorSceneManager.previewSceneCount == previewCount, "Editor scene state changed.");
        return new { prefab = PrefabPath, activeScenePreserved = true, previewClosed = true, result };
    }

    private static object Inspect(GameObject root)
    {
        var visual = root.transform.Find("Radio");
        Require(visual != null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(visual.gameObject) ==
            Load<GameObject>(ModelPath), "The prefab lost its nested FBX instance.");
        foreach (var transform in new[] { root.transform, visual })
            Require(transform.localPosition == Vector3.zero && transform.localRotation == Quaternion.identity &&
                transform.localScale == Vector3.one, "The native model pose changed.");
        var box = root.GetComponentsInChildren<Collider>(true).Single() as BoxCollider;
        Require(box != null && box.gameObject == root && box.enabled && !box.isTrigger &&
            Near(box.center, BodyCenter) && Near(box.size, BodySize), "Incorrect body collider.");

        var sourceRenderers = Load<GameObject>(ModelPath).GetComponentsInChildren<MeshRenderer>(true)
            .ToDictionary(renderer => renderer.name);
        var filters = root.GetComponentsInChildren<MeshFilter>(true);
        var texture = Load<Texture2D>(TexturePath);
        var materials = Finishes.ToDictionary(finish => finish.Slot, finish => Load<Material>(MaterialPath(finish.Slot)));
        foreach (var finish in Finishes)
        {
            var material = materials[finish.Slot];
            Require(material.shader.name == "Universal Render Pipeline/Lit" && material.shader.isSupported &&
                material.GetColor("_BaseColor") == finish.Linear.gamma &&
                Mathf.Abs(material.GetFloat("_Metallic") - finish.Metallic) < Tolerance &&
                Mathf.Abs(material.GetFloat("_Smoothness") - (1f - finish.Roughness)) < Tolerance &&
                material.GetTexture("_BaseMap") == (finish.Slot == Face ? texture : null),
                "Incorrect material profile " + finish.Slot);
        }
        Require(texture.width == 512 && texture.height == 512 &&
            ((TextureImporter)AssetImporter.GetAtPath(TexturePath)).sRGBTexture, "Incorrect face texture import.");

        var measured = new Bounds(BodyCenter, Vector3.zero);
        int slots = 0;
        long triangles = 0;
        Bounds padded = new(box.center, box.size + Vector3.one * (2f * Tolerance));
        foreach (var filter in filters)
        {
            var mesh = filter.sharedMesh;
            var renderer = filter.GetComponent<MeshRenderer>();
            var source = sourceRenderers[filter.name];
            var expected = source.sharedMaterials.Select(slot => materials[slot.name]);
            Require(renderer.sharedMaterials.Length == mesh.subMeshCount && renderer.sharedMaterials.SequenceEqual(expected),
                "Changed material slot order on " + filter.name);
            slots += mesh.subMeshCount;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                triangles += mesh.GetIndexCount(submesh) / 3;

            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            data[0].GetVertices(vertices);
            foreach (var vertex in vertices)
            {
                var world = filter.transform.TransformPoint(vertex);
                var local = root.transform.InverseTransformPoint(world);
                Require(padded.Contains(local), "Collider misses geometry on " + filter.name);
                measured.Encapsulate(local);
            }
        }
        Require(filters.Length == 41 && triangles == 9804 && slots == 43 &&
            Near(measured.center, BodyCenter) && Near(measured.size, BodySize), "Unexpected model geometry or bounds.");

        var knob = Part(root, Knob);
        var spindle = Part(root, Spindle);
        var tuning = root.transform.Find("InteractionPoints/TuningKnob");
        var mount = root.transform.Find("InteractionPoints/TuningKnobMount");
        Require(tuning != null && mount != null && Near(tuning.position, TuningPoint) &&
            Near(mount.position, spindle.position) && Near(mount.position, new Vector3(-.039f, .0365f, .0256f)) &&
            Near(tuning.forward, Vector3.forward) && Near(mount.forward, Vector3.forward) &&
            Near(tuning.position, knob.position + Vector3.back * .00025f), "Interaction markers do not align with B-020.");

        Require(knob.gameObject.activeInHierarchy, "The assembled prefab must show the knob.");
        knob.gameObject.SetActive(false);
        Require(filters.Where(filter => !filter.gameObject.activeInHierarchy).Select(filter => filter.name)
            .SequenceEqual(new[] { Knob }) && spindle.GetComponent<MeshRenderer>().enabled &&
            tuning.gameObject.activeInHierarchy && mount.gameObject.activeInHierarchy,
            "Removing the knob must leave the spindle and both points available.");
        knob.gameObject.SetActive(true);

        return new { meshes = filters.Length, triangles, slots, materials = materials.Count,
            colliderContainsAllVertices = true, markersAligned = true, knobRemovable = true };
    }

    private static string MaterialPath(string slot) => Radio + "/Materials/" + slot + ".mat";

    private static Transform Part(GameObject root, string name) => root.GetComponentsInChildren<Transform>(true)
        .Single(part => part.name == name);

    private static Transform AddPoint(Transform parent, string name, Vector3 localPosition)
    {
        var point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.localPosition = localPosition;
        return point;
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        Require(asset != null, "Missing asset " + path);
        return asset;
    }

    private static bool Near(Vector3 left, Vector3 right) => (left - right).sqrMagnitude <= Tolerance * Tolerance;

    private static void RequireEditMode() => Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
        UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,
        "The URP project must be in Edit Mode.");

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}