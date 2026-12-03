using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    internal enum BenchCheck { None, Working, LampHinge, Specialist, RadioDial }

    internal sealed class LootCatalog
    {
        [Serializable]
        internal sealed class Entry
        {
            public string id;
            public string name;
            public int tier;
            public int baseValue;
            public int conditionDiscount;
            public int lightDirtDiscount;
            public int heavyDirtDiscount;
            public BenchCheck benchCheck;
            public string repairPart;
            public int specialistFee;
            public int specialistSaleValue;
            public string specialistCondition;
            public string condition;
            public Vector2Int size;
            public bool legacyLayoutOnly;
            public bool optionalLayout;
            public bool firstYardOnly;
            public string[] contents = Array.Empty<string>();

            public LootDefinition Definition => new(name, tier, baseValue, conditionDiscount, condition, size);

            public int DirtDiscount(DirtLevel dirt) => dirt switch
            {
                DirtLevel.Light => lightDirtDiscount,
                DirtLevel.Heavy => heavyDirtDiscount,
                _ => 0
            };
        }

        [Serializable]
        private sealed class Data
        {
            public Entry[] items = Array.Empty<Entry>();
        }

        private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);

        public HashSet<string> LayoutKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> SecondYardKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> OptionalLayoutKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> PackageKeys { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> InitialPackages { get; } = new(StringComparer.Ordinal);

        private LootCatalog(Entry[] items)
        {
            foreach (var item in items)
            {
                entries.Add(item.id, item);
                if (item.contents.Length > 0)
                {
                    PackageKeys.Add(item.id);
                    foreach (var id in item.contents)
                        InitialPackages.Add(id, item.id);
                }
                else if (item.optionalLayout)
                    OptionalLayoutKeys.Add(item.id);
                else if (!item.legacyLayoutOnly)
                {
                    LayoutKeys.Add(item.id);
                    if (!item.firstYardOnly)
                        SecondYardKeys.Add(item.id);
                }
            }

            foreach (var id in InitialPackages.Keys)
                if (!SecondYardKeys.Contains(id))
                    throw new InvalidOperationException($"Invalid package content in LootCatalog: '{id}'.");
        }

        public static LootCatalog Load() => Parse(Resources.Load<TextAsset>("LootCatalog")?.text);

        internal static LootCatalog Parse(string json)
        {
            var data = json != null ? JsonUtility.FromJson<Data>(json) : null;
            if (data?.items is not { Length: > 0 })
                throw new InvalidOperationException("LootCatalog is missing or empty.");

            return new LootCatalog(data.items);
        }

        public Entry this[string id] => entries[id];

        internal static bool IsRadioDial(string id) => id is "dial-a" or "dial-b";

        public bool TryGetDefinition(string id, out LootDefinition definition)
        {
            var found = entries.TryGetValue(id, out var item);
            definition = found ? item.Definition : default;
            return found;
        }
    }
}
