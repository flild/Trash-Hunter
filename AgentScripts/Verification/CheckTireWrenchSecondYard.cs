using System;
using System.Linq;
using System.Reflection;
using TrashHunter;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class CheckTireWrenchSecondYard
{
    public static object Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/SecondYard.unity", OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            var prepare = typeof(SearchSession).GetMethod("PreparePile", BindingFlags.Instance | BindingFlags.NonPublic);
            var catalogType = typeof(SearchSession).Assembly.GetType("TrashHunter.LootCatalog");
            var catalog = catalogType.GetMethod("Load", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
            var pile = prepare.Invoke(session, new[] { catalog, (object)true });
            var generate = pile.GetType().GetMethod("Generate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var secondYardKeys = (System.Collections.Generic.HashSet<string>)catalogType
                .GetProperty("SecondYardKeys").GetValue(catalog);
            var indexer = catalogType.GetProperty("Item");
            var storyVersion = catalogType.GetNestedType("Entry", BindingFlags.NonPublic)
                .GetField("introducedInStoryPile");
            var legacyContainsNewItem = secondYardKeys.Any(id => id == "tire-wrench-a" &&
                (int)storyVersion.GetValue(indexer.GetValue(catalog, new object[] { id })) <= 3);
            var currentContainsNewItem = secondYardKeys.Any(id => id == "tire-wrench-a" &&
                (int)storyVersion.GetValue(indexer.GetValue(catalog, new object[] { id })) <= 4);
            if (legacyContainsNewItem || !currentContainsNewItem)
                throw new InvalidOperationException("The story-pile key versions do not preserve the earlier yard set.");
            var seeds = new[] { -19341, 12, 102, 2027, 3036, 6073, 9004, 50050 };
            var counts = seeds.Select((seed, index) =>
            {
                var items = (Array)generate.Invoke(pile, new object[] { seed, index + 1, null, null });
                var found = items.Cast<object>().Any(item =>
                    (string)item.GetType().GetField("key").GetValue(item) == "tire-wrench-a");
                if (!found)
                    throw new InvalidOperationException($"SecondYard seed {seed} omitted the wheel wrench.");
                return items.Length;
            }).ToArray();

            return new
            {
                scene = scene.name,
                storyPileVersion = 4,
                legacyVersion3OmitsNewItem = !legacyContainsNewItem,
                currentVersion4IncludesNewItem = currentContainsNewItem,
                seeds,
                itemCounts = counts,
                wheelWrenchPresent = true
            };
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
