using System;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorMechanicalFinds
{
    private const string Parent = "Assets/TrashHunter/Resources";
    private const string Folder = Parent + "/MechanicalFinds";

    public static object Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Author mechanical finds in Edit Mode.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Parent, "MechanicalFinds");

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var rubber = Material("Charcoal rubber", new Color(.09f, .10f, .095f), 0f, .2f);
            var orange = Material("Worn ochre", new Color(.65f, .24f, .045f), 0f, .26f);
            var blade = Material("Yellow blade", new Color(.88f, .65f, .13f), .18f, .36f);
            var steel = Material("Brushed steel", new Color(.47f, .48f, .47f), .55f, .42f);
            var ink = Material("Scale ink", new Color(.06f, .045f, .03f), 0f, .2f);
            var cream = Material("Counter drums", new Color(.76f, .70f, .56f), 0f, .28f);
            var red = Material("Oxide red", new Color(.38f, .09f, .06f), 0f, .27f);
            var shell = RoundedSlab();

            var tape = Find(preview, "tape-measure-a", new Vector3(.080f, .039f, .082f), .18f);
            var root = tape.transform;
            Slab(root, "Rubber bumper", shell, rubber, Vector3.back * .003f, new Vector3(.080f, .034f, .076f));
            Slab(root, "Top moulding", shell, orange, new Vector3(0f, .015f, -.004f), new Vector3(.072f, .009f, .067f));
            Box(root, "Blade mouth", new Vector3(0f, 0f, .031f), new Vector3(.028f, .011f, .008f), rubber);
            Box(root, "Thumb stop", new Vector3(0f, .011f, .026f), new Vector3(.017f, .013f, .014f), rubber);
            for (var i = 0; i < 4; i++)
                Box(root, "Stop ridge", new Vector3(0f, .018f, .022f + .0024f * i), new Vector3(.015f, .001f, .001f), steel);
            Box(root, "Clip", new Vector3(0f, -.0176f, -.001f), new Vector3(.019f, .003f, .043f), steel);
            Text(root, "Case marking", "3 m", new Vector3(0f, .0197f, -.008f), .007f, Color.black);

            var movingBlade = Box(root, "Sliding blade", Vector3.forward * .035f, new Vector3(.018f, .0016f, .0005f), blade);
            var hook = Child(root, "End hook");
            hook.localPosition = Vector3.forward * .035f;
            Box(hook, "Hook lip", Vector3.down * .003f, new Vector3(.020f, .008f, .003f), steel);
            Box(hook, "Hook plate", Vector3.zero, new Vector3(.018f, .0018f, .006f), steel);
            var graduations = Child(root, "Centimetre graduations");
            for (var i = 1; i <= 30; i++)
            {
                var mark = Child(graduations, $"{i} cm");
                mark.localPosition = new Vector3(0f, .001f, .035f + i * .01f);
                Box(mark, "Tick", Vector3.left * .0049f, new Vector3(i % 5 == 0 ? .0073f : .0047f, .00025f, .0006f), ink);
                if (i % 5 == 0)
                    Text(mark, "Number", i.ToString(), new Vector3(.0032f, .0003f, -.0035f), .0032f, Color.black);
                mark.gameObject.SetActive(false);
            }
            var tapeFields = new SerializedObject(tape.AddComponent<MechanicalFind>());
            tapeFields.FindProperty("blade").objectReferenceValue = movingBlade;
            tapeFields.FindProperty("hook").objectReferenceValue = hook;
            tapeFields.FindProperty("graduations").objectReferenceValue = graduations;
            tapeFields.ApplyModifiedPropertiesWithoutUndo();

            var counter = Find(preview, "hand-counter-a", new Vector3(.072f, .050f, .080f), .095f);
            root = counter.transform;
            Slab(root, "Pressed steel shell", shell, steel, new Vector3(0f, -.006f, -.004f), new Vector3(.064f, .029f, .070f));
            Slab(root, "Ivory face", shell, cream, new Vector3(0f, .010f, -.019f), new Vector3(.062f, .023f, .036f));
            Box(root, "Window well", new Vector3(0f, -.001f, .009f), new Vector3(.053f, .008f, .026f), rubber);
            Box(root, "Window rim front", new Vector3(0f, .014f, .023f), new Vector3(.060f, .013f, .005f), steel);
            foreach (var side in new[] { -.028f, .028f })
                Box(root, "Window rim side", new Vector3(side, .014f, .010f), new Vector3(.005f, .013f, .022f), steel);
            Box(root, "Side cap", new Vector3(.033f, -.0005f, -.011f), new Vector3(.005f, .013f, .011f), rubber);
            var plunger = Child(root, "Press button");
            Box(plunger, "Button cap", new Vector3(0f, .022f, -.018f), new Vector3(.021f, .006f, .014f), red);

            var counterFields = new SerializedObject(counter.AddComponent<MechanicalFind>());
            counterFields.FindProperty("plunger").objectReferenceValue = plunger;
            var drums = counterFields.FindProperty("drums");
            drums.arraySize = 4;
            for (var i = 0; i < drums.arraySize; i++)
            {
                var wheel = Child(root, "Number drum " + (i + 1));
                wheel.localPosition = new Vector3((i - 1.5f) * .0124f, .007f, .009f);
                var drum = Primitive(wheel, "Drum", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.020f, .0055f, .020f), cream);
                drum.localRotation = Quaternion.Euler(0f, 0f, 90f);
                for (var digit = 0; digit < 10; digit++)
                {
                    var face = Child(wheel, "Digit " + digit);
                    face.localRotation = Quaternion.Euler(digit * 36f, 0f, 0f);
                    Text(face, "Numeral", digit.ToString(), Vector3.up * .0103f, .0034f, Color.black);
                    face.gameObject.SetActive(digit == 0);
                }
                drums.GetArrayElementAtIndex(i).objectReferenceValue = wheel;
            }
            counterFields.ApplyModifiedPropertiesWithoutUndo();

            foreach (var find in new[] { tape, counter })
                if (PrefabUtility.SaveAsPrefabAsset(find, Folder + "/" + find.name + ".prefab") == null)
                    throw new InvalidOperationException("Could not save " + find.name);
            AssetDatabase.SaveAssets();
            return new { folder = Folder, prefabs = new[] { tape.name, counter.name } };
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static GameObject Find(Scene scene, string id, Vector3 size, float mass)
    {
        var root = new GameObject(id);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.SetActive(false);
        var fields = new SerializedObject(root.AddComponent<SearchItem>());
        fields.FindProperty("itemId").stringValue = id;
        fields.FindProperty("bagLabel").stringValue = id;
        fields.FindProperty("lampShell").ClearArray();
        fields.ApplyModifiedPropertiesWithoutUndo();
        root.GetComponent<BoxCollider>().size = size;
        var body = root.GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.mass = mass;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        return root;
    }

    private static Material Material(string name, Color color, float metal, float smooth)
    {
        var path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metal);
        material.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Transform Child(Transform parent, string name)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
        Primitive(parent, name, PrimitiveType.Cube, position, size, material);

    private static Transform Primitive(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        return part.transform;
    }

    private static void Text(Transform parent, string name, string label, Vector3 position, float size, Color color)
    {
        var part = Child(parent, name);
        part.SetLocalPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
        var text = part.gameObject.AddComponent<TextMesh>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        part.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        text.text = label;
        text.anchor = TextAnchor.MiddleCenter;
        text.fontSize = 48;
        text.characterSize = size;
        text.color = color;
    }

    private static void Slab(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 size)
    {
        var part = Child(parent, name);
        part.localPosition = position;
        part.localScale = size;
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Mesh RoundedSlab()
    {
        var path = Folder + "/Rounded slab.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;

        const int steps = 20;
        var points = new Vector3[4 * steps + 2];
        var indices = new System.Collections.Generic.List<int>();
        for (var ring = 0; ring < 4; ring++)
        {
            var height = new[] { -.5f, -.33f, .33f, .5f }[ring];
            var bevel = ring is 0 or 3 ? .045f : 0f;
            for (var i = 0; i < steps; i++)
            {
                var corner = i / 5;
                var angle = (corner * 90f + (i % 5) * 22.5f) * Mathf.Deg2Rad;
                var x = corner is 0 or 3 ? .35f : -.35f;
                var z = corner < 2 ? .35f : -.35f;
                points[ring * steps + i] = new Vector3(x + Mathf.Cos(angle) * (.15f - bevel), height,
                    z + Mathf.Sin(angle) * (.15f - bevel));
            }
        }
        points[^2] = Vector3.down * .5f;
        points[^1] = Vector3.up * .5f;
        for (var i = 0; i < steps; i++)
        {
            var next = (i + 1) % steps;
            for (var ring = 0; ring < 3; ring++)
            {
                var lower = ring * steps;
                var upper = lower + steps;
                indices.AddRange(new[] { lower + i, upper + i, lower + next, lower + next, upper + i, upper + next });
            }
            indices.AddRange(new[] { points.Length - 2, i, next, points.Length - 1, 3 * steps + next, 3 * steps + i });
        }
        mesh = new Mesh { name = "Bevelled rounded case", vertices = points, triangles = indices.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
