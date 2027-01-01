using System;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorShiftSheet
{
    const string Folder = "Assets/TrashHunter/Resources/ShiftSheet/";
    const string Id = "shift-sheet";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run in Edit Mode.");
        var print = Folder + "ShiftSheet.png";
        var icon = "Assets/TrashHunter/Resources/LootIcons/" + Id + ".png";
        foreach (var path in new[] { print, icon })
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            if (path == icon)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
            }
            importer.SaveAndReimport();
        }

        var pathMat = Folder + "Form.mat";
        var paper = AssetDatabase.LoadAssetAtPath<Material>(pathMat);
        if (!paper)
        {
            paper = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(paper, pathMat);
        }
        paper.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(print));
        paper.SetFloat("_Smoothness", .07f);
        EditorUtility.SetDirty(paper);
        AssetDatabase.SaveAssetIfDirty(paper);

        // A shallow centre crease, a lifted corner and a plain paper back.
        var pathMesh = Folder + "Fold.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(pathMesh);
        if (!mesh) AssetDatabase.CreateAsset(mesh = new Mesh { name = "Fold" }, pathMesh);
        var vertices = new Vector3[12];
        var uv = new Vector2[12];
        for (int i = 0; i < 6; ++i)
        {
            float u = (i / 2) * .5f, v = i % 2;
            vertices[i] = new Vector3((u - .5f) * .24f, u == .5f ? .004f : i == 5 ? .002f : -.005f, (v - .5f) * .15f);
            vertices[i + 6] = vertices[i];
            uv[i] = new Vector2(u, v);
            uv[i + 6] = new Vector2(.64f + .27f*u, .025f + .11f*v);
        }
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = new[] { 0,1,2, 1,3,2, 2,3,4, 3,5,4, 6,8,7, 7,8,9, 8,10,9, 9,10,11 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(Id);
            SceneManager.MoveGameObjectToScene(root, preview);
            root.SetActive(false);
            var item = new SerializedObject(root.AddComponent<SearchItem>());
            item.FindProperty("itemId").stringValue = Id;
            item.FindProperty("bagLabel").stringValue = "17-Б";
            item.FindProperty("lampShell").ClearArray();
            item.ApplyModifiedPropertiesWithoutUndo();
            root.GetComponent<BoxCollider>().size = new Vector3(.24f, .012f, .15f);
            var body = root.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = .025f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var fold = new GameObject("Shift form");
            fold.transform.SetParent(root.transform, false);
            fold.AddComponent<MeshFilter>().sharedMesh = mesh;
            fold.AddComponent<MeshRenderer>().sharedMaterial = paper;
            var path = Folder + Id + ".prefab";
            if (!PrefabUtility.SaveAsPrefabAsset(root, path) || !AssetDatabase.LoadAssetAtPath<Sprite>(icon))
                throw new InvalidOperationException("Missing sheet or icon.");
            return path;
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }
}
