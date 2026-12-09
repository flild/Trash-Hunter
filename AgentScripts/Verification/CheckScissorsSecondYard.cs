using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CheckScissorsSecondYard
{
    private const string Id = "scissors-a";
    private const string Path = "Assets/TrashHunter/Scenes/SecondYard.unity";
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Run()
    {
        var scene = SceneManager.GetSceneByPath(Path);
        var opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(Path, OpenSceneMode.Additive);

        try
        {
            var roots = scene.GetRootGameObjects();
            var session = roots.SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            var items = roots.SelectMany(root => root.GetComponentsInChildren<SearchItem>(true)).ToArray();
            var cache = typeof(SearchItem).GetMethod("CacheLayout", Instance);
            foreach (var item in items)
                cache.Invoke(item, null);

            var catalogType = typeof(SearchSession).Assembly.GetType("TrashHunter.LootCatalog");
            var catalog = catalogType.GetMethod("Load").Invoke(null, null);
            var secondYardKeys = (HashSet<string>)catalogType.GetProperty("SecondYardKeys").GetValue(catalog);
            var packageKeys = (HashSet<string>)catalogType.GetProperty("PackageKeys").GetValue(catalog);
            var expectedKeys = secondYardKeys.Union(packageKeys).ToHashSet();
            var itemIndexer = catalogType.GetProperty("Item");
            var entry = itemIndexer.GetValue(catalog, new object[] { Id });
            var storyVersionField = entry.GetType().GetField("introducedInStoryPile");
            var storyVersion = (int)storyVersionField.GetValue(entry);
            var firstYard = catalogType.GetMethod("FirstYardKeys", Instance);
            var yardVersion = (int)entry.GetType().GetField("introducedInPile").GetValue(entry);
            var oldFirstYardKeys = (IEnumerable<string>)firstYard.Invoke(catalog, new object[] { yardVersion - 1 });
            var currentFirstYardKeys = (IEnumerable<string>)firstYard.Invoke(catalog, new object[] { yardVersion });
            var oldStoryKeys = secondYardKeys.Where(key => (int)storyVersionField
                .GetValue(itemIndexer.GetValue(catalog, new object[] { key })) <= storyVersion - 1);
            var currentStoryKeys = secondYardKeys.Where(key => (int)storyVersionField
                .GetValue(itemIndexer.GetValue(catalog, new object[] { key })) <= storyVersion);
            if (yardVersion != 32 || storyVersion != 7 ||
                !currentFirstYardKeys.Except(oldFirstYardKeys).SequenceEqual(new[] { Id }) ||
                !currentStoryKeys.Except(oldStoryKeys).SequenceEqual(new[] { Id }))
                throw new InvalidOperationException("The new pile versions must add exactly the scissors.");

            var pile = typeof(SearchSession).GetMethod("PreparePile", Instance).Invoke(session, new[] { catalog, (object)true });
            var pileType = pile.GetType();
            var generate = pileType.GetMethod("Generate");
            var area = (Rect)pileType.GetField("pileArea", Instance).GetValue(pile);
            var horizontalExtents = pileType.GetMethod("HorizontalExtents", BindingFlags.Static | BindingFlags.NonPublic);
            var halfSize = items.Single(item => item.Id == Id).GetComponent<BoxCollider>().size * .5f;
            var seeds = new[] { -19341, 12, 102, 2027, 3036, 6073, 9004, 50050 };
            var counts = seeds.Select((seed, index) =>
            {
                var layout = (Array)generate.Invoke(pile, new object[] { seed, index + 1, null, null });
                var rowType = layout.GetType().GetElementType();
                var key = rowType.GetField("key");
                var generatedKeys = layout.Cast<object>().Select(row => (string)key.GetValue(row)).ToArray();
                if (generatedKeys.Length != expectedKeys.Count || !expectedKeys.SetEquals(generatedKeys))
                    throw new InvalidOperationException($"SecondYard seed {seed}: layout differs from the catalog.");

                var find = layout.Cast<object>().Single(row => (string)key.GetValue(row) == Id);
                var position = (Vector3)rowType.GetField("position").GetValue(find);
                var rotation = (Quaternion)rowType.GetField("rotation").GetValue(find);
                var half = (Vector2)horizontalExtents.Invoke(null, new object[] { halfSize, rotation });
                if (position.x - half.x < area.xMin - .001f || position.z - half.y < area.yMin - .001f)
                    throw new InvalidOperationException($"SecondYard seed {seed}: scissors obstruct the aisle or entry.");

                return generatedKeys.Length;
            }).ToArray();

            return new { yardVersion, storyVersion, seeds, itemCounts = counts, scissorsPresentOnce = true, entryAndAisleClear = true };
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
