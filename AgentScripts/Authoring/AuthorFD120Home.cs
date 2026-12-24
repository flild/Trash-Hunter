using System;
using System.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class AuthorFD120Home
{
    private const string ScenePath = "Assets/TrashHunter/Scenes/Home.unity";
    private const string Content = "Assets/TrashHunter/Content/";

    public static object Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(ScenePath).isLoaded)
            throw new InvalidOperationException("Close Home in Edit Mode before authoring.");

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var roots = scene.GetRootGameObjects();
            var environment = roots.Single(root => root.name == "Environment").transform;
            var desk = environment.Find("Living Area/Future Computer Desk");
            var ivory = AssetDatabase.LoadAssetAtPath<Material>(Content + "Search/Materials/Ivory.mat");
            var cover = AssetDatabase.LoadAssetAtPath<Material>(Content + "Home/Patchwork green canvas.mat");
            if (!ivory || !cover) throw new InvalidOperationException("Missing desk prop materials.");

            Fixture(environment.Find("Storage Cabinet").gameObject, "Stock");
            Fixture(environment.Find("Room Shell/Front Wall").gameObject, "Expansion");
            Fixture(environment.Find("Home section 1/End Wall").gameObject, "Expansion");

            var journal = desk.Find("Shelter Journal")?.gameObject;
            if (journal == null)
            {
                journal = Prop(desk, "Shelter Journal", new Vector3(.26f, .813f, -.10f), -13, new Vector3(.225f, .036f, .288f));
                Block(journal.transform, "Page block", Vector3.zero, new Vector3(.216f, .029f, .273f), ivory);
                foreach (var y in new[] { -.016f, .016f })
                    Block(journal.transform, "Cover", new Vector3(0, y, 0), new Vector3(.225f, .004f, .288f), cover);
            }
            Fixture(journal, "Journal");

            var letter = desk.Find("Bank Letter")?.gameObject;
            if (letter == null)
            {
                letter = Prop(desk, "Bank Letter", new Vector3(-.25f, .801f, -.12f), 15, new Vector3(.238f, .014f, .148f));
                Block(letter.transform, "Envelope", Vector3.zero, new Vector3(.238f, .012f, .148f), ivory);
                Block(letter.transform, "Envelope flap", new Vector3(0, .006f, .035f), new Vector3(.222f, .004f, .062f), ivory);
            }
            Fixture(letter, "Debt");
            letter.SetActive(false);

            var scope = roots.Select(root => root.GetComponent<SearchSceneScope>()).Single(candidate => candidate != null);
            var entry = (Transform)new SerializedObject(scope).FindProperty("entry").objectReferenceValue;
            entry.SetPositionAndRotation(new Vector3(2.4f, .02f, 3.25f), Quaternion.Euler(0, 210, 0));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Home save failed.");
            return new { configuredFixtures = 5, saved = true };
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static GameObject Prop(Transform parent, string name, Vector3 position, float yaw, Vector3 size)
    {
        var prop = new GameObject(name);
        prop.transform.SetParent(parent, false);
        prop.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        prop.AddComponent<BoxCollider>().size = size;
        return prop;
    }

    private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mesh.name = name;
        mesh.transform.SetParent(parent, false);
        mesh.transform.localPosition = position;
        mesh.transform.localScale = size;
        mesh.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(mesh.GetComponent<Collider>());
    }

    private static void Fixture(GameObject target, string kind)
    {
        var fixture = new SerializedObject(target.GetComponent<HomeFixture>() ?? target.AddComponent<HomeFixture>());
        var property = fixture.FindProperty("kind");
        var index = Array.IndexOf(property.enumNames, kind);
        if (index < 0) throw new InvalidOperationException($"HomeFixtureKind.{kind} is missing from the loaded assembly.");
        property.enumValueIndex = index;
        fixture.ApplyModifiedPropertiesWithoutUndo();
    }
}
