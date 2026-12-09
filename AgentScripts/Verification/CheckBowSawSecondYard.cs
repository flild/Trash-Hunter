using System;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class CheckBowSawSecondYard
{
    public static object Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/SecondYard.unity", OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            var cache = typeof(SearchItem).GetMethod("CacheLayout", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var item in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)))
                cache.Invoke(item, null);
            var prepare = typeof(SearchSession).GetMethod("PreparePile", BindingFlags.Instance | BindingFlags.NonPublic);
            var catalogType = typeof(SearchSession).Assembly.GetType("TrashHunter.LootCatalog");
            var catalog = catalogType.GetMethod("Load", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
            var pile = prepare.Invoke(session, new[] { catalog, (object)true });
            var generate = pile.GetType().GetMethod("Generate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var keys = (System.Collections.Generic.HashSet<string>)catalogType.GetProperty("SecondYardKeys").GetValue(catalog);
            var packages = (System.Collections.Generic.HashSet<string>)catalogType.GetProperty("PackageKeys").GetValue(catalog);
            var expectedKeys = keys.Union(packages).ToHashSet();
            var firstYardV30 = ((System.Collections.Generic.IEnumerable<string>)catalogType
                .GetMethod("FirstYardKeys", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(catalog, new object[] { 30 })).ToHashSet();
            var firstYardV31 = ((System.Collections.Generic.IEnumerable<string>)catalogType
                .GetMethod("FirstYardKeys", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(catalog, new object[] { 31 })).ToHashSet();
            var entry = catalogType.GetProperty("Item").GetValue(catalog, new object[] { "bow-saw-a" });
            var entryType = entry.GetType();
            var storyVersion = (int)entryType.GetField("introducedInStoryPile").GetValue(entry);
            var yardVersion = (int)entryType.GetField("introducedInPile").GetValue(entry);
            var oldStorySet = keys.Where(id => (int)entryType.GetField("introducedInStoryPile")
                .GetValue(catalogType.GetProperty("Item").GetValue(catalog, new object[] { id })) <= 5).ToHashSet();
            var currentStorySet = keys.Where(id => (int)entryType.GetField("introducedInStoryPile")
                .GetValue(catalogType.GetProperty("Item").GetValue(catalog, new object[] { id })) <= 6).ToHashSet();
            if (!keys.Contains("bow-saw-a") || storyVersion != 6 || yardVersion != 31 ||
                firstYardV30.Contains("bow-saw-a") || !firstYardV31.Contains("bow-saw-a") ||
                oldStorySet.Contains("bow-saw-a") || !currentStorySet.Contains("bow-saw-a"))
                throw new InvalidOperationException("Bow saw must be excluded from story v5 and first-yard v30.");

            var seeds = new[] { -19341, 12, 102, 2027, 3036, 6073, 9004, 50050 };
            var counts = seeds.Select((seed, index) =>
            {
                var items = (Array)generate.Invoke(pile, new object[] { seed, index + 1, null, null });
                var found = items.Cast<object>().Count(item =>
                    (string)item.GetType().GetField("key").GetValue(item) == "bow-saw-a");
                var generatedKeys = items.Cast<object>().Select(item =>
                    (string)item.GetType().GetField("key").GetValue(item)).ToArray();
                if (found != 1 || items.Length != expectedKeys.Count || !expectedKeys.SetEquals(generatedKeys))
                    throw new InvalidOperationException($"SecondYard seed {seed}: bow saw count {found}, total {items.Length}, expected {expectedKeys.Count}; missing {string.Join(",", expectedKeys.Except(generatedKeys))}; extra {string.Join(",", generatedKeys.Except(expectedKeys))}.");
                return items.Length;
            }).ToArray();
            return new
            {
                storyVersion,
                yardVersion,
                firstYardV30ExcludesBowSaw = !firstYardV30.Contains("bow-saw-a"),
                storyV5ExcludesBowSaw = !oldStorySet.Contains("bow-saw-a"),
                storyV6IncludesBowSaw = currentStorySet.Contains("bow-saw-a"),
                seeds,
                itemCounts = counts,
                bowSawPresentOnce = true
            };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
