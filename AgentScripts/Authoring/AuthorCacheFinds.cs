using System;
using System.Collections.Generic;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AuthorCacheFinds
{
    private const string Root = "Assets/TrashHunter";
    private const string Folder = Root + "/Resources/CacheFinds";
    private const string Cash = "cache-cash";
    private const string Jewelry = "cache-jewelry";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(scene => scene.isDirty))
            throw new InvalidOperationException("Run in Edit Mode with saved scenes.");

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root + "/Resources", "CacheFinds");
        var preview = EditorSceneManager.NewPreviewScene();
        GameObject jewelry;
        try
        {
            SaveView(preview, Cash, new Vector3(.087f, .022f, .06f), BuildNotes);
            jewelry = SaveView(preview, Jewelry, new Vector3(.056f, .026f, .046f), BuildBrooch);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }

        AttachDisplay<Workbench>("Home", "stockModels", jewelry);
        AttachDisplay<CounterDisplay>("Trader", "models", jewelry);
        return new { cash = Folder + "/" + Cash + ".prefab", jewelry = Folder + "/" + Jewelry + ".prefab" };
    }

    private static GameObject SaveView(Scene scene, string id, Vector3 size, Action<Transform> build)
    {
        var root = new GameObject(id);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.SetActive(false);
        var item = new SerializedObject(root.AddComponent<SearchItem>());
        item.FindProperty("itemId").stringValue = id;
        item.FindProperty("bagLabel").stringValue = id == Cash ? "Деньги" : "Брошь";
        item.FindProperty("lampShell").arraySize = 0;
        item.ApplyModifiedPropertiesWithoutUndo();
        root.GetComponent<BoxCollider>().size = size;
        var body = root.GetComponent<Rigidbody>();
        body.mass = .045f;
        body.isKinematic = true;
        build(root.transform);
        return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{id}.prefab") ??
            throw new InvalidOperationException($"Could not save {id}.");
    }

    private static void BuildNotes(Transform root)
    {
        var paper = Finish("Notes", new Color(.57f, .69f, .56f), 0f, .18f);
        var ink = Finish("Note ink", new Color(.29f, .43f, .33f), 0f, .15f);
        for (var layer = 0; layer < 3; layer++)
            Layer("Folded banknote " + layer, new Vector3(0f, -.007f + layer * .006f, 0f),
                new Vector3(.077f, .006f, .05f), (layer - 1) * 7f, paper);
        Layer("Print left", new Vector3(-.021f, .00835f, 0f), new Vector3(.017f, .0007f, .033f), 7f, ink);
        Layer("Print right", new Vector3(.021f, .00835f, 0f), new Vector3(.016f, .0007f, .024f), 7f, ink);
        var band = Finish("Paper band", new Color(.80f, .73f, .57f), 0f, .2f);
        Layer("Paper band", Vector3.zero, new Vector3(.016f, .021f, .057f), 0f, band);

        void Layer(string name, Vector3 position, Vector3 size, float angle, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(root, false);
            part.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        }
    }

    private static void BuildBrooch(Transform root)
    {
        var metal = Finish("Brooch mount", new Color(.56f, .40f, .23f), .38f, .33f);
        var glass = Finish("Brooch glass", new Color(.12f, .48f, .44f), .04f, .62f);
        Facets("Pin mount", .027f, .021f, -.012f, -.001f, .8f, metal);
        Facets("Cut glass", .020f, .015f, -.001f, .012f, .56f, glass);

        void Facets(string name, float x, float z, float bottom, float top, float inset, Material material)
        {
            const int sides = 10;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i < sides; i++)
            {
                var angle = i * 2f * Mathf.PI / sides;
                var rim = new Vector3(Mathf.Cos(angle) * x, 0f, Mathf.Sin(angle) * z);
                vertices.Add(rim + Vector3.up * bottom);
                vertices.Add(rim * inset + Vector3.up * top);
                var a = i * 2;
                var b = (i + 1) % sides * 2;
                triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b, sides * 2, b + 1, a + 1 });
                triangles.AddRange(new[] { sides * 2 + 1, a, b });
            }
            vertices.Add(Vector3.up * top);
            vertices.Add(Vector3.up * bottom);
            var path = $"{Folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            else mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else
            {
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            var part = new GameObject(name);
            part.transform.SetParent(root, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }

    private static Material Finish(string name, Color color, float metallic, float smoothness)
    {
        var path = $"{Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void AttachDisplay<T>(string sceneName, string field, GameObject prefab) where T : Component
    {
        var path = $"{Root}/Scenes/{sceneName}.unity";
        var scene = SceneManager.GetSceneByPath(path);
        var wasLoaded = scene.isLoaded;
        if (!wasLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var station = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
            var serialized = new SerializedObject(station);
            var displays = serialized.FindProperty(field);
            if (Enumerable.Range(0, displays.arraySize).Select(displays.GetArrayElementAtIndex)
                .Any(entry => entry.FindPropertyRelative("key").stringValue == Jewelry)) return;
            var view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            view.transform.SetParent(station.transform, false);
            view.transform.localPosition = Vector3.up * .016f;
            var entry = displays.GetArrayElementAtIndex(displays.arraySize++);
            entry.FindPropertyRelative("key").stringValue = Jewelry;
            entry.FindPropertyRelative("view").objectReferenceValue = view;
            entry.FindPropertyRelative("lampShell")?.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Could not save {sceneName}.");
        }
        finally
        {
            if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
