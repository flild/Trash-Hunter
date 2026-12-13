using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class CheckFuelPiles
{
    private const BindingFlags Members = BindingFlags.Static | BindingFlags.Instance |
        BindingFlags.Public | BindingFlags.NonPublic;

    public static object Run()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        if (EditorApplication.isPlayingOrWillChangePlaymode || setup.Any(s => string.IsNullOrEmpty(s.path)) ||
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s => s.isDirty))
            throw new InvalidOperationException("Use Edit Mode with saved scenes.");
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return new { start = Sample(false), workshop = Sample(true) };
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    private static object Sample(bool second)
    {
        var path = "Assets/TrashHunter/Scenes/" + (second ? "SecondYard" : "ContainerSearch") + ".unity";
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var search = scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<SearchSession>(true)).Single();
            var models = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true))
                .ToDictionary(view => view.Id);
            var bag = (Collider)new SerializedObject(search).FindProperty("starterBag").objectReferenceValue;
            if (models.Values.Any(view => view.gameObject.activeSelf) || bag.gameObject.activeSelf)
                throw new InvalidOperationException($"Visible loot in Edit Mode: {path}");
            Type Runtime(string name) => typeof(SearchSession).Assembly.GetType("TrashHunter." + name);
            object Load(string type, params object[] args) => Runtime(type).GetMethod("Load", Members).Invoke(null, args);
            var catalog = Load("LootCatalog");
            var rules = Load("PileRules", Load("StoryCatalog", catalog), catalog);
            typeof(SearchSession).GetMethod("StageSearch", Members).Invoke(search, null);
            var pile = typeof(SearchSession).GetMethod("PreparePile", Members).Invoke(search, new[] { catalog });
            var run = Runtime("RunSnapshot");
            var generate = pile.GetType().GetMethod("Generate", Members);
            var cans = new List<int>();
            var cubes = new List<int>();
            var fridges = new List<int>();
            var ovens = new List<int>();
            var washers = new List<int>();
            var lamps = new List<int>();
            var generators = new List<int>();
            var tools = new[] { "gas-can-a", "lighter-a", "fridge-a", "oven-a", "washer-a", "generator-a", "desk-lamp-a" };
            var seeds = Enumerable.Range(3027, 64).Concat(new[] { 3308, 636547, 1095849, 1642260, 2101562 }).ToArray();
            foreach (var seed in seeds)
            {
                var snapshot = JsonUtility.FromJson(JsonUtility.ToJson(new Seed
                    { story = second ? 7 : 0, secondYard = second, pileSeed = seed }), run);
                var world = (Array)generate.Invoke(pile, new object[] { snapshot, rules, null, second ? "batch-recorder" : null, -1 });
                var entries = world.Cast<object>().ToDictionary(row => (string)row.GetType().GetField("key").GetValue(row));
                if ((int)run.GetField("goodsCount").GetValue(snapshot) != (second ? 12 : 10) || entries.Count != (second ? 17 : 13))
                    throw new Exception($"Unexpected batch {seed}: {entries.Count}");
                foreach (var id in tools)
                {
                    if (!entries.TryGetValue(id, out var item)) continue;
                    var type = item.GetType();
                    if (!string.IsNullOrEmpty((string)type.GetField("package").GetValue(item)))
                    {
                        if (id != "lighter-a") throw new Exception("Packaged " + id);
                        continue;
                    }
                    if (id == "gas-can-a") cans.Add(seed);
                    else if (id == "fridge-a") fridges.Add(seed);
                    else if (id == "oven-a") ovens.Add(seed);
                    else if (id == "washer-a") washers.Add(seed);
                    else if (id == "generator-a") generators.Add(seed);
                    else if (id == "desk-lamp-a") lamps.Add(seed);
                    else cubes.Add(seed);
                    var half = models[id].GetComponent<BoxCollider>().size * .5f;
                    var position = (Vector3)type.GetField("position").GetValue(item);
                    var rotation = (Quaternion)type.GetField("rotation").GetValue(item);
                    var bounds = new Bounds(position, Vector3.zero);
                    for (var i = 0; i < 8; i++)
                        bounds.Encapsulate(position + rotation * new Vector3(
                            (i & 1) == 0 ? half.x : -half.x, (i & 2) == 0 ? half.y : -half.y,
                            (i & 4) == 0 ? half.z : -half.z));
                    if ((id is "fridge-a" or "oven-a" or "washer-a" or "generator-a") && (bounds.min.x < .94f || bounds.max.x > (second ? 2.015f : 1.69f) ||
                        bounds.min.z < 2.76f || bounds.max.z > (second ? 4.32f : 4.09f) ||
                        Vector3.Dot(rotation * Vector3.forward, Vector3.left) < .999f))
                        throw new Exception($"{id} outside side stack or facing away, seed {seed}");
                    if (bounds.min.x < -.571f || bounds.min.z < 2.539f)
                        throw new Exception($"Placement {id} {seed}: {bounds}");
                }
            }
            if (lamps.Count == 0) throw new Exception("Missing desk lamp for ITM-500.");
            if (generators.Count == 0 || second && !generators.Contains(3039))
                throw new Exception("Missing generator for ITM-490.");
            if (washers.Count == 0 || second && !washers.Contains(3040))
                throw new Exception("Missing washer for ITM-480.");
            if (ovens.Count == 0) throw new Exception("No ovens");
            if (fridges.Count == 0 || cans.Count == 0 || cubes.Count == 0) throw new Exception($"Missing items {second}: {cans.Count}/{cubes.Count}/{fridges.Count}");
            if (second && !ovens.Contains(3028)) throw new Exception("Missing oven for ITM-470.");
            if (second && !fridges.Contains(3066)) throw new Exception("Missing fridge for ITM-460.");
            if (second && (!cans.Contains(3048) || !cubes.Contains(3048)))
                throw new Exception("Route seed no longer provides both loose items.");
            return new { hidden = models.Count, samples = seeds.Length, canCount = cans.Count, cubeCount = cubes.Count, cans, cubes, fridges, ovens, washers, generators, lamps };
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Serializable]
    private sealed class Seed
    {
        public int story, pileSeed, expedition = 3;
        public bool secondYard;
    }
}
