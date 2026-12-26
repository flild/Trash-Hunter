using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorLotteryTicket
{
    private const string Folder = "Assets/TrashHunter/Resources/LotteryTicket";
    private const string Id = "lottery-ticket";
    private static readonly string[] Conditions = { "Intact", "Used", "TornEdge", "TornField", "TornNumber" };
    private const float Width = .132f;
    private const float Depth = .078f;

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the ticket authoring script in Edit Mode.");

        var texturePath = Folder + "/TicketPrint.png";
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(texturePath) is not TextureImporter importer)
            throw new InvalidOperationException("Run BuildLotteryTicketTexture.py first.");
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        var materialPath = Folder + "/Ticket Paper.mat";
        var paper = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (paper == null)
        {
            paper = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(paper, materialPath);
        }
        paper.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        paper.SetFloat("_AlphaClip", 1f);
        paper.SetFloat("_Cutoff", .5f);
        paper.SetFloat("_Smoothness", .2f);
        paper.SetOverrideTag("RenderType", "TransparentCutout");
        paper.EnableKeyword("_ALPHATEST_ON");
        paper.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        EditorUtility.SetDirty(paper);

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(Id);
            SceneManager.MoveGameObjectToScene(root, preview);
            root.SetActive(false);
            var serialized = new SerializedObject(root.AddComponent<SearchItem>());
            serialized.FindProperty("itemId").stringValue = Id;
            serialized.FindProperty("bagLabel").stringValue = Id;
            serialized.FindProperty("lampShell").ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.GetComponent<BoxCollider>().size = new Vector3(Width, .012f, Depth);
            var body = root.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = .025f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var artwork = new GameObject("Ticket artwork").transform;
            artwork.SetParent(root.transform, false);
            var meshPath = Folder + "/Ticket faces.asset";
            for (var index = 0; index < Conditions.Length; index++)
            {
                var condition = Conditions[index];
                var face = new GameObject(condition);
                face.transform.SetParent(artwork, false);
                face.AddComponent<MeshFilter>().sharedMesh = SaveFace(meshPath, condition, index);
                face.AddComponent<MeshRenderer>().sharedMaterial = paper;
                AddNumber(face.transform);
                face.SetActive(index == 0);
            }

            var prefabPath = Folder + "/" + Id + ".prefab";
            if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                throw new InvalidOperationException("Could not save the lottery ticket.");
            AssetDatabase.SaveAssetIfDirty(paper);
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(meshPath));
            return new { prefabPath, variants = Conditions.Length };
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Mesh SaveFace(string path, string condition, int index)
    {
        var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(mesh => mesh.name == condition);
        var mesh = existing ?? new Mesh { name = condition };
        var corners = new[]
        {
            new Vector3(-Width / 2f, .001f, -Depth / 2f), new Vector3(-Width / 2f, .001f, Depth / 2f),
            new Vector3(Width / 2f, .001f, Depth / 2f), new Vector3(Width / 2f, .001f, -Depth / 2f)
        };
        mesh.vertices = corners.Concat(corners.Select(point => new Vector3(point.x, -point.y, point.z))).ToArray();
        mesh.uv = Tile(index).Concat(Tile(index + 6)).ToArray();
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (existing != null)
            EditorUtility.SetDirty(mesh);
        else if (index == 0)
            AssetDatabase.CreateAsset(mesh, path);
        else
            AssetDatabase.AddObjectToAsset(mesh, path);
        return mesh;

        static Vector2[] Tile(int tile)
        {
            var left = (tile % 3 + .5f / 256f) / 3f;
            var right = (tile % 3 + 1f - .5f / 256f) / 3f;
            var top = 1f - (tile / 3 + .5f / 144f) / 4f;
            var bottom = 1f - (tile / 3 + 1f - .5f / 144f) / 4f;
            return new[] { new Vector2(left, bottom), new Vector2(left, top),
                new Vector2(right, top), new Vector2(right, bottom) };
        }
    }

    private static void AddNumber(Transform face)
    {
        var marking = new GameObject("Ticket number");
        marking.transform.SetParent(face, false);
        marking.transform.SetLocalPositionAndRotation(new Vector3(.024f, .0017f, -.026f), Quaternion.Euler(90f, 0f, 0f));
        var serial = marking.AddComponent<TextMesh>();
        serial.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        serial.GetComponent<MeshRenderer>().sharedMaterial = serial.font.material;
        serial.anchor = TextAnchor.MiddleLeft;
        serial.fontSize = 48;
        serial.characterSize = .00205f;
        serial.color = new Color(.15f, .22f, .25f);
        serial.text = "000000";
    }
}
