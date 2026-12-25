using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorYardContainers
{
    private const string Models = "Assets/TrashHunter/Content/Models/Environment/YardContainers/";
    private const string GeometryPath = "Logs/YardBinsGeometry.json";
    private const string Visuals = "Search container shell";
    private static readonly (string Scene, string Root, string Model)[] Yards =
    {
        ("ContainerSearch", "Roll-off Container", "Municipal"),
        ("SecondYard", "Workshop Skip", "Workshop"),
        ("ResidentialYard", "Flared lifting skip", "Residential")
    };

    public static object Measure()
    {
        var records = Yards.Select(yard => InYard(yard, (scene, root) => new
        {
            yard = yard.Scene,
            pieces = root.Cast<Transform>().Select(t => new
            {
                t.name, p = Coordinates(t.localPosition), r = Coordinates(t.localEulerAngles), s = Coordinates(t.localScale)
            }).Where(t => t.name != Visuals).ToArray(),
            physics = PhysicsSignature(root)
        })).ToArray();
        Directory.CreateDirectory("Logs");
        File.WriteAllText(GeometryPath, JsonConvert.SerializeObject(records, Formatting.Indented));
        return records.Select(r => new { r.yard, parts = r.pieces.Length, colliders = r.physics.Length });
    }

    public static object Install()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var modelAssets = Yards.ToDictionary(y => y.Model, y =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Models + y.Model + " Container.fbx") ??
            throw new InvalidOperationException("Missing model for " + y.Scene));
        var normal = ImportTexture("Steel Normal", TextureImporterType.NormalMap, false);
        var mask = ImportTexture("Steel Mask", TextureImporterType.Default, false, alpha: true);
        var exposed = Finish("Exposed Steel", normal, mask);
        var stencil = LoadMaterial("Fleet Stencil");
        stencil.color = new Color(.57f, .55f, .46f);
        stencil.SetFloat("_Smoothness", .20f);
        EditorUtility.SetDirty(stencil);
        var results = Yards.Select(yard => InYard(yard, (scene, root) =>
        {
            var before = JsonConvert.SerializeObject(PhysicsSignature(root));
            var existing = root.Find(Visuals);
            var asset = modelAssets[yard.Model];
            var model = existing != null ? existing.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            if (existing == null)
            {
                model.name = Visuals;
                model.transform.SetParent(root, false);
            }
            try
            {
                var renderers = model.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length != 1 || model.GetComponentsInChildren<Collider>().Length != 0)
                    throw new InvalidOperationException(yard.Scene + " expected one render mesh and no FBX colliders.");

                var renderer = renderers.Single();
                var bounds = renderer.bounds;
                if (bounds.min.z > -.24f || bounds.max.z < 5.38f || bounds.max.z > 5.60f ||
                    bounds.size.x < 4.65f || bounds.size.x > 5.50f || bounds.max.y < 1.53f || bounds.max.y > 1.63f)
                    throw new InvalidOperationException(yard.Scene + " FBX does not align with the container: " + bounds.ToString("F3"));
                var body = Finish(yard.Model + " Steel", normal, mask);
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var materials = asset.GetComponentInChildren<MeshRenderer>().sharedMaterials.Select(slot => slot.name.Split('.')[0] switch
                {
                    "Painted steel" => body,
                    "Exposed steel" => exposed,
                    "Stencil" => stencil,
                    _ => throw new InvalidOperationException("Unknown FBX material " + slot.name)
                }).ToArray();
                if (materials.Length != mesh.subMeshCount || materials.Distinct().Count() != 3)
                    throw new InvalidOperationException(yard.Scene + " expected paint, exposed steel and stencil.");
                var uvError = MainPanelUvError(mesh);
                if (uvError > .025f)
                    throw new InvalidOperationException(yard.Scene + " main panel UV dimensions are distorted.");
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);

                foreach (var old in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (old == renderer || KeepRenderer(old.name))
                        continue;
                    old.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(old);
                }
                var after = PhysicsSignature(root);
                if (JsonConvert.SerializeObject(after) != before)
                    throw new InvalidOperationException(yard.Scene + " collider signature changed.");

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save " + yard.Scene);

                return new
                {
                    yard = yard.Scene,
                    bounds = bounds.ToString("F3"),
                    triangles = mesh.triangles.Length / 3,
                    maxFlatPanelUvError = uvError,
                    colliders = after.Length
                };
            }
            catch
            {
                if (existing == null)
                    Object.DestroyImmediate(model);
                throw;
            }
        })).ToArray();
        AssetDatabase.SaveAssets();
        return results;
    }

    private static bool KeepRenderer(string name) =>
        name == "Access marking" || name.StartsWith("Access stripe", StringComparison.Ordinal) ||
        name.StartsWith("Exit_Sign_", StringComparison.Ordinal);

    private static Material Finish(string name, Texture2D normal, Texture2D mask)
    {
        var material = LoadMaterial(name);
        material.SetTexture("_BaseMap", ImportTexture(name, TextureImporterType.Default, true));
        material.SetTexture("_BumpMap", normal);
        material.SetTexture("_MetallicGlossMap", mask);
        material.SetTexture("_OcclusionMap", mask);
        material.SetFloat("_BumpScale", .56f);
        material.SetFloat("_Smoothness", 1f);
        material.SetFloat("_OcclusionStrength", .72f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material LoadMaterial(string name)
    {
        var path = Models + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static Texture2D ImportTexture(string name, TextureImporterType type, bool srgb, bool alpha = false)
    {
        var path = Models + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null)
            throw new InvalidOperationException("Missing steel map " + path);
        importer.textureType = type;
        importer.sRGBTexture = srgb;
        importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static float MainPanelUvError(Mesh mesh)
    {
        const float metersPerTile = 1.8f;
        var positions = mesh.vertices;
        var uv = mesh.uv;
        var triangles = mesh.triangles;
        float error = 0;
        var largePanels = 0;
        for (var i = 0; i < triangles.Length; i += 3)
        {
            var a = triangles[i];
            var b = triangles[i + 1];
            var c = triangles[i + 2];
            if (Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]).magnitude < 1f)
                continue;
            largePanels++;
            error = Mathf.Max(error, EdgeError(a, b), EdgeError(b, c), EdgeError(c, a));
        }
        if (largePanels < 12)
            throw new InvalidOperationException("The section mesh is missing its main plate triangles.");
        return error;

        float EdgeError(int a, int b) =>
            Mathf.Abs(Vector2.Distance(uv[a], uv[b]) * metersPerTile / Vector3.Distance(positions[a], positions[b]) - 1f);
    }

    private static T InYard<T>((string Scene, string Root, string Model) yard, Func<Scene, Transform, T> action)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the container scenes in Edit Mode.");

        var path = "Assets/TrashHunter/Scenes/" + yard.Scene + ".unity";
        var existing = SceneManager.GetSceneByPath(path).isLoaded;
        var scene = existing ? SceneManager.GetSceneByPath(path) : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Save pending edits in " + yard.Scene + " first.");
            var root = scene.GetRootGameObjects().Single(r => r.name == "Environment").transform.Find(yard.Root);
            return action(scene, root != null ? root : throw new InvalidOperationException("Missing " + yard.Root));
        }
        finally
        {
            if (!existing)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static object[] PhysicsSignature(Transform root) => root.GetComponentsInChildren<Collider>(true)
        .Select(c => (object)new
        {
            c.name, id = GlobalObjectId.GetGlobalObjectIdSlow(c).ToString(),
            p = Coordinates(c.transform.position), r = Coordinates(c.transform.eulerAngles),
            c.enabled, c.isTrigger, center = Coordinates(c.bounds.center), size = Coordinates(c.bounds.size)
        }).ToArray();

    private static float[] Coordinates(Vector3 v) => new[] { v.x, v.y, v.z };
}
