using System;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class CheckExtinguisherPile
{
    private const BindingFlags Members = BindingFlags.Static | BindingFlags.Instance |
        BindingFlags.Public | BindingFlags.NonPublic;

    public static object Run()
    {
        const string path = "Assets/TrashHunter/Scenes/SecondYard.unity";
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(path).isLoaded)
            throw new InvalidOperationException("Use Edit Mode with SecondYard closed.");
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var search = scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<SearchSession>(true)).Single();
            Type Runtime(string name) => typeof(SearchSession).Assembly.GetType("TrashHunter." + name);
            object Load(string type, params object[] args) => Runtime(type).GetMethod("Load", Members).Invoke(null, args);
            var catalog = Load("LootCatalog");
            var rules = Load("PileRules", Load("StoryCatalog", catalog), catalog);
            typeof(SearchSession).GetMethod("StageSearch", Members).Invoke(search, null);
            var pile = typeof(SearchSession).GetMethod("PreparePile", Members).Invoke(search, new[] { catalog });
            var run = Runtime("RunSnapshot");
            var generate = pile.GetType().GetMethod("Generate", Members);
            const string id = "fire-extinguisher-a";
            var half = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true))
                .Single(item => item.Id == id).GetComponent<BoxCollider>().size * .5f;
            var samples = Enumerable.Range(0, 32).Select(index =>
            {
                var seed = 3027 + index;
                var snapshot = JsonUtility.FromJson($"{{\"story\":7,\"expedition\":3,\"secondYard\":true,\"pileSeed\":{seed}}}", run);
                var world = (Array)generate.Invoke(pile, new object[] {snapshot, rules, null, "batch-recorder", -1});
                var entries = world.Cast<object>().ToDictionary(row => (string)row.GetType().GetField("key").GetValue(row));
                if ((int)run.GetField("goodsCount").GetValue(snapshot) != 12 || entries.Count != 17)
                    throw new Exception("Unexpected batch " + seed);
                if (!entries.TryGetValue(id, out var item))
                    return -1;
                var type = item.GetType();
                var position = (Vector3)type.GetField("position").GetValue(item);
                var rotation = (Quaternion)type.GetField("rotation").GetValue(item);
                var bounds = new Bounds(position, Vector3.zero);
                for (var i = 0; i < 8; i++)
                    bounds.Encapsulate(position + rotation * new Vector3(
                        (i & 1) == 0 ? half.x : -half.x, (i & 2) == 0 ? half.y : -half.y,
                        (i & 4) == 0 ? half.z : -half.z));
                if (!string.IsNullOrEmpty((string)type.GetField("package").GetValue(item)) ||
                    bounds.min.x < -.571f || bounds.min.z < 2.539f)
                    throw new Exception($"Placement {seed}: {bounds}");
                return seed;
            }).ToArray();
            var matches = samples.Where(seed => seed >= 0).ToArray();
            if (!matches.Contains(3029))
                throw new Exception("Missing route extinguisher. Available seeds: " + string.Join(", ", matches));
            return new { samples = samples.Length, matches };
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
}
